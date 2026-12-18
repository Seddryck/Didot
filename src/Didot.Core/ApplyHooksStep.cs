namespace Didot.Core;

public class ApplyHooksStep : IPipelineStep<RenderPipelineContext>
{
    private readonly IReadOnlyList<PipelineExtensionStep>? selectedSteps;

    public ApplyHooksStep() { }

    public ApplyHooksStep(PipelineExtensionRegistry registry, IEnumerable<string>? identifiers = null)
        => selectedSteps = registry.Select(identifiers);

    public void Execute(RenderPipelineContext context)
    {
        var model = context.Model;
        IEnumerable<IPipelineExtensionHook> hooks = selectedSteps is null ? context.Hooks : selectedSteps;
        foreach (var hook in hooks)
        {
            var step = hook as PipelineExtensionStep;
            if (step is null && hook.GetType().IsDefined(typeof(DidotExtensionAttribute), false))
                step = PipelineExtensionStep.FromHook(hook);

            model = (step ?? hook).Apply(model!)
                ?? throw new InvalidOperationException($"Hook '{hook.GetType().Name}' returned a null model.");
        }

        context.Model = model;
    }
}
