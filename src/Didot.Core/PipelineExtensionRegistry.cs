namespace Didot.Core;

public sealed class PipelineExtensionRegistry
{
    private readonly Dictionary<string, PipelineExtensionStep> steps = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<PipelineExtensionStep> orderedSteps = [];

    public IReadOnlyList<string> Identifiers => orderedSteps.Select(x => x.Id).ToArray();

    public void Register(PipelineExtensionStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        if (!steps.TryAdd(step.Id, step))
            throw new ExtensionStepRegistrationException(step.Id);

        orderedSteps.Add(step);
    }

    public PipelineExtensionStep Resolve(string id)
        => steps.TryGetValue(id, out var step)
            ? step
            : throw new ExtensionStepNotFoundException(id);

    public IReadOnlyList<PipelineExtensionStep> Select(IEnumerable<string>? identifiers = null)
        => identifiers is null ? orderedSteps.ToArray() : identifiers.Select(Resolve).ToArray();
}
