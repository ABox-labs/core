using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers.Lookup;

namespace ABox.Messages.Pipelines.Stages;

internal sealed class PipelineRun(Pipeline pipeline, IReadOnlyList<HandlerMatch> handlers, HandlerMatch? responder, bool alone)
{
    internal const string NoHandlerCode = "message.no_handler";

    private readonly ThrowStop throwStop = pipeline.Definition.ThrowStop ?? ThrowStop.Handler;
    private bool stopped;
    private bool responded;

    internal async Task ExecuteAsync(Envelope envelope)
    {
        CurrentEnvelope.Value = envelope;
        envelope.State = EnvelopeState.Running;
        FirstFault fault = new FirstFault(envelope);
        IReadOnlyList<IAfterHook> wideAfterHooks = [];
        try
        {
            ScopedStages scoped = pipeline.ScopedOf(envelope);
            StageLists wideLists = alone ? scoped.AloneWide : scoped.At(TriggerScope.EachPipeline);
            StageBehaviours wide = StageBehaviours.Of(wideLists, envelope, made => wideAfterHooks = made);
            StageBehaviours narrow = StageBehaviours.Of(scoped.At(TriggerScope.EachHandler), envelope, _ => { });
            await UntilHandledAsync(envelope, wide, narrow, fault);
        }
        catch(Exception e)
        {
            fault.Add(e);
        }
        envelope.Stage = EnvelopeStage.AfterHooks;
        await EachAfterAsync(wideAfterHooks, envelope, fault);
        envelope.Stage = EnvelopeStage.Done;
        fault.ThrowIfAny();
    }

    private async Task UntilHandledAsync(Envelope envelope, StageBehaviours wide, StageBehaviours narrow, FirstFault fault)
    {
        envelope.Stage = EnvelopeStage.Validate;
        if(!Passes(wide.Validators, envelope))
        {
            return;
        }
        envelope.Stage = EnvelopeStage.BeforeHooks;
        if(!await BeforeAsync(wide.BeforeHooks, envelope))
        {
            return;
        }
        if(await HandleAsync(envelope, narrow, fault) is { } outcome)
        {
            Accept(envelope, outcome, responded);
        }
    }

    internal static bool Passes(IEnumerable<IValidator> validators, Envelope envelope)
    {
        foreach(IValidator validator in validators)
        {
            if(validator.Validate(envelope) is { } error)
            {
                envelope.Reject(error);
                return false;
            }
        }
        return true;
    }

    internal static async Task<bool> BeforeAsync(IEnumerable<IBeforeHook> calls, Envelope envelope)
    {
        foreach(IBeforeHook call in calls)
        {
            object message = await call.CallAsync(envelope);
            if(envelope.State == EnvelopeState.Rejected)
            {
                return false;
            }
            envelope.Replace(message);
        }
        return true;
    }

    private async Task<IMessageResult?> HandleAsync(Envelope envelope, StageBehaviours narrow, FirstFault fault)
    {
        Type type = envelope.Message.GetType();
        IMessageResult? response = null;
        IMessageResult result = EnvelopeResults.Done(type);
        foreach(PlacedHandler handler in ByPriority(envelope))
        {
            IMessageResult? handled = await AroundAsync(handler, envelope, narrow, fault);
            if(handled is null)
            {
                return null;
            }
            if(stopped)
            {
                responded = handler.Match == responder;
                return responded ? handled : EnvelopeResults.Failed(type, handled.Error!);
            }
            if(handler.Match == responder)
            {
                response = handled;
            }
            else if(!handled.IsSuccess && result.IsSuccess)
            {
                result = EnvelopeResults.Failed(type, handled.Error!);
            }
        }
        responded = response is not null;
        return response ?? result;
    }

    private static void Accept(Envelope envelope, IMessageResult outcome, bool ofResponder)
    {
        if(ofResponder)
        {
            envelope.AcceptResponse(outcome);
        }
        else
        {
            envelope.Accept(outcome);
        }
    }

    private IEnumerable<PlacedHandler> ByPriority(Envelope envelope)
    {
        return StageBehaviours.HighestFirst(handlers.Select(h => PlacedHandler.Of(h, envelope)));
    }

    private async Task<IMessageResult?> AroundAsync(
        PlacedHandler handler, Envelope envelope, StageBehaviours narrow, FirstFault fault)
    {
        IMessageResult? handled = null;
        try
        {
            envelope.Stage = EnvelopeStage.Validate;
            if(Passes(narrow.Validators, envelope))
            {
                envelope.Stage = EnvelopeStage.BeforeHooks;
                if(await BeforeAsync(narrow.BeforeHooks, envelope))
                {
                    envelope.Stage = EnvelopeStage.Handle;
                    handled = ThrowsToCaller(handler)
                        ? await pipeline.CallAsync(handler.Match, handler.Resolved, envelope)
                        : await OneOfManyAsync(handler, envelope);
                    if(narrow.AfterHooks.Count > 0)
                    {
                        Accept(envelope, handled, handler.Match == responder);
                    }
                }
            }
        }
        catch(Exception e)
        {
            fault.Add(e);
        }
        if(narrow.AfterHooks.Count > 0)
        {
            envelope.Stage = EnvelopeStage.AfterHooks;
            await EachAfterAsync(narrow.AfterHooks, envelope, fault);
        }
        return envelope.State is EnvelopeState.Rejected or EnvelopeState.Faulted ? null : handled;
    }

    private async Task<IMessageResult> OneOfManyAsync(PlacedHandler handler, Envelope envelope)
    {
        try
        {
            return await pipeline.CallAsync(handler.Match, handler.Resolved, envelope);
        }
        catch(Exception e)
            when(e is not OperationCanceledException || !envelope.Cancellation.IsCancellationRequested)
        {
            envelope.AddHandlerException(e);
            stopped = throwStop == ThrowStop.Pipeline;
            return EnvelopeResults.Failed(
                envelope.Message.GetType(), new Error(EnvelopeResults.FaultCode, $"{handler.Match.Handler.Name} failed: {e.Message}"));
        }
    }

    private bool ThrowsToCaller(PlacedHandler handler)
    {
        return throwStop == ThrowStop.Message || (throwStop == ThrowStop.Handler && handler.Match == responder);
    }

    internal static async Task EachAfterAsync(IEnumerable<IAfterHook> calls, Envelope envelope, FirstFault fault)
    {
        foreach(IAfterHook call in calls)
        {
            try
            {
                await call.CallAsync(envelope);
            }
            catch(Exception e)
            {
                fault.Add(e);
            }
        }
    }
}
