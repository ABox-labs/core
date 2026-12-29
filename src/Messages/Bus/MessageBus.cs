using ABox.Messages.Bus.Scopes;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;

namespace ABox.Messages.Bus;

public sealed class MessageBus: IBus, IDisposable
{
    private readonly object gate = new();
    private readonly IServiceProvider services;
    private readonly MessageSender sender;
    private readonly ScopeRouter scopes;
    private readonly ScopeContext context;
    private Task routed = Task.CompletedTask;
    private PostedMessage[] posts = [];

    internal MessageBus(IServiceProvider services, MessageSender sender, ScopeRouter scopes, ScopeContext context)
    {
        this.services = services;
        this.sender = sender;
        this.scopes = scopes;
        this.context = context;
    }

    internal IServiceProvider Services => services;

    public Task<Result<TResponse>> Send<TResponse>(IMessage<TResponse> message, CancellationToken ct = default)
    {
        if(message is null)
        {
            throw new ArgumentNullException(nameof(message));
        }
        return OnContext(() => sender.SendAsync(message, this, ct));
    }

    public Task<Result> Send(IMessage message, CancellationToken ct = default)
    {
        if(message is null)
        {
            throw new ArgumentNullException(nameof(message));
        }
        return OnContext(() => sender.SendAsync(message, this, ct));
    }

    public Task<IMessageResult> SendObject(object message, CancellationToken ct = default)
    {
        if(message is null)
        {
            throw new ArgumentNullException(nameof(message));
        }
        return OnContext(() => sender.SendObjectAsync(message, this, ct));
    }

    public void Dispose()
    {
        scopes.Leave(this);
    }

    internal string? User { get; private set; }

    internal Task<Envelope> RunFromAsync(ScopeRun run)
    {
        return InOwnContext(() => sender.RunFromAsync(run, this));
    }

    internal void Join(string user)
    {
        User = user;
        scopes.Join(this);
    }

    private Task<TResult> InOwnContext<TResult>(Func<Task<TResult>> run)
    {
        SynchronizationContext? target = context.Context;
        if(target is null)
        {
            lock(gate)
            {
                Task<TResult> next = routed
                    .ContinueWith(
                        _ => run(), CancellationToken.None, TaskContinuationOptions.DenyChildAttach, TaskScheduler.Default)
                    .Unwrap();
                routed = next;
                return next;
            }
        }
        return Post(target, run);
    }

    public void CancelPosts()
    {
        PostedMessage[] waiting;
        lock(gate)
        {
            waiting = posts;
            posts = [];
        }
        foreach(PostedMessage posted in waiting)
        {
            posted.Cancel();
        }
    }

    private Task<TResult> OnContext<TResult>(Func<Task<TResult>> run)
    {
        SynchronizationContext? target = context.Context;
        if(target is null || SynchronizationContext.Current == target)
        {
            return run();
        }
        return Post(target, run);
    }

    private Task<TResult> Post<TResult>(SynchronizationContext target, Func<Task<TResult>> run)
    {
        TaskCompletionSource<TResult> done = new TaskCompletionSource<TResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        PostedMessage posted = new PostedMessage(() => done.TrySetCanceled());
        lock(gate)
        {
            posts = [.. posts, posted];
        }
        target.Post(_ =>
        {
            lock(gate)
            {
                posts = [.. posts.Where(p => p != posted)];
            }
            if(posted.Claim())
            {
                RunPosted(run, done);
            }
        }, null);
        return done.Task;
    }

    private static async void RunPosted<TResult>(Func<Task<TResult>> run, TaskCompletionSource<TResult> done)
    {
        try
        {
            done.TrySetResult(await run());
        }
        catch(OperationCanceledException e)
        {
            done.TrySetCanceled(e.CancellationToken);
        }
        catch(Exception e)
        {
            done.TrySetException(e);
        }
    }
}
