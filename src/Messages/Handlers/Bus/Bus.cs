using ABox.Messages.Contracts;

namespace ABox.Messages.Handlers;

public sealed class Bus: IBus, IDisposable
{
    private readonly object gate = new();
    private readonly IServiceProvider services;
    private readonly Pipelines hub;
    private readonly ScopeContext context;
    private Task routed = Task.CompletedTask;
    private PostedRun[] posts = [];

    internal Bus(IServiceProvider services, Pipelines hub, ScopeContext context)
    {
        this.services = services;
        this.hub = hub;
        this.context = context;
    }

    internal IServiceProvider Services => services;

    public Task<Result<TResponse>> Publish<TResponse>(IMessage<TResponse> message, CancellationToken ct = default)
    {
        if(message is null)
        {
            throw new ArgumentNullException(nameof(message));
        }
        return OnContext(() => hub.PublishAsync(message, this, ct));
    }

    public Task<Result> Publish(IMessage message, CancellationToken ct = default)
    {
        if(message is null)
        {
            throw new ArgumentNullException(nameof(message));
        }
        return OnContext(() => hub.PublishAsync(message, this, ct));
    }

    public Task<IMessageResult> PublishObject(object message, CancellationToken ct = default)
    {
        if(message is null)
        {
            throw new ArgumentNullException(nameof(message));
        }
        return OnContext(() => hub.PublishObjectAsync(message, this, ct));
    }

    public void Dispose()
    {
        hub.Router.Leave(this);
    }

    internal IDisposable Join()
    {
        return hub.Router.Join(this);
    }

    internal Task<TResult> InOwnContext<TResult>(Func<Task<TResult>> run)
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
        PostedRun[] waiting;
        lock(gate)
        {
            waiting = posts;
            posts = [];
        }
        foreach(PostedRun posted in waiting)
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
        PostedRun posted = new PostedRun(() => done.TrySetCanceled());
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
