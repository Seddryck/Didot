namespace Didot.Core;

public interface IPipelineExtensionHook
{
    object Apply(object model);

    object Apply(object model, IReadOnlyDictionary<string, string>? configuration)
        => Apply(model);
}
