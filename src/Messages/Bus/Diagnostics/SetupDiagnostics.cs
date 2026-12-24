using ABox.Messages.Bus.Routes;
using ABox.Messages.Catalog;
using ABox.Messages.Handlers.Lookup;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines.Stages;
using ABox.TypeScan.Types;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ABox.Messages.Bus.Diagnostics;

public sealed class SetupDiagnostics
{
    private readonly IServiceProvider services;
    private readonly Router router;
    private readonly DiagnosticSettings settings;
    private readonly ILogger? log;

    internal SetupDiagnostics(IServiceProvider services, Router router)
    {
        this.services = services;
        this.router = router;
        settings = services.GetService<DiagnosticSettings>() ?? new DiagnosticSettings();
        log = services.GetService<ILoggerFactory>()?.CreateLogger("Messages");
    }

    public void Check()
    {
        if(services.GetService<TypesOf>() is not { } types)
        {
            return;
        }
        ThrowIfAny([.. MessageTypes.UnclosedErrors(types)]);
        List<Type> messages = [.. MessageTypes.MessagesIn(types)];
        ThrowIfAny([.. PlacementErrors(types), .. OrphanErrors(types, messages), .. ResponseErrors(messages)]);
        services.GetRequiredService<MessageCatalog>();
        ThrowIfAny([.. messages.Select(router.RouteOf).Select(route => route.Tie).OfType<string>()]);
        ThrowIfAny([.. messages.SelectMany(NoHandlerErrors), .. messages.SelectMany(OnlyDefaultErrors)]);
    }

    private static void ThrowIfAny(IReadOnlyList<string> errors)
    {
        if(errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }
    }

    private IEnumerable<string> PlacementErrors(TypesOf types)
    {
        return router.ClosedHandlers
            .Where(types.Scope.InNamespaces)
            .SelectMany(handler => MessageTypes.OfHandler(handler).Select(message => new HandlerMatch(message, handler)))
            .Select(PlacementError)
            .OfType<string>();
    }

    private string? PlacementError(HandlerMatch handler)
    {
        try
        {
            return router.OwnerOf(handler) == router.Fallback && router.Fallback.Definition.Removed
                ? OrphanBehaviours.HandlerText(handler.Handler, handler.Message)
                : null;
        }
        catch(InvalidOperationException tie)
        {
            return tie.Message;
        }
    }

    private IEnumerable<string> OrphanErrors(TypesOf types, List<Type> messages)
    {
        return router.Fallback.Definition.Removed ? new OrphanBehaviours(types, router.Pipelines, messages).Hooks() : [];
    }

    private static IEnumerable<string> ResponseErrors(List<Type> messages)
    {
        return messages.Select(ResponseError).OfType<string>();
    }

    private static string? ResponseError(Type message)
    {
        try
        {
            MessageResponses.ResponseOf(message);
            return null;
        }
        catch(InvalidOperationException twoResponses)
        {
            return twoResponses.Message;
        }
    }

    private IEnumerable<string> NoHandlerErrors(Type message)
    {
        return router.RouteOf(message).NoHandler is { } text
            ? Report(settings.NoHandler, $"{text} Each send of it gives the error {PipelineRun.NoHandlerCode}.")
            : [];
    }

    private IEnumerable<string> OnlyDefaultErrors(Type message)
    {
        IReadOnlyList<RouteStep> steps = router.RouteOf(message).Steps;
        return steps.Count > 0 && steps.All(step => step.Pipeline == router.Fallback)
            ? Report(settings.OnlyDefault,
                $"{message.FullName} has handlers only in the default pipeline: "
                + string.Join(", ", steps.SelectMany(step => step.Handlers).Select(handler => handler.Handler.Name).Distinct())
                + ". Its kind has no pipeline of its own.")
            : [];
    }

    private IEnumerable<string> Report(DiagnosticLevel level, string text)
    {
        switch(level)
        {
            case DiagnosticLevel.Error:
                return [text];
            case DiagnosticLevel.Warning:
                log?.LogWarning("{Diagnostic}", text);
                break;
            case DiagnosticLevel.Info:
                log?.LogInformation("{Diagnostic}", text);
                break;
        }
        return [];
    }
}
