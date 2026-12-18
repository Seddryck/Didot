using System.Reflection;

namespace Didot.Core;

public sealed class PipelineExtensionStep : IPipelineExtensionHook
{
    public string Id { get; }
    public string Name { get; }
    public IPipelineExtensionHook Hook { get; }
    public IReadOnlyDictionary<string, string>? Configuration { get; }
    public string? SourcePath { get; }

    public PipelineExtensionStep(string id, string name, IPipelineExtensionHook hook,
        IReadOnlyDictionary<string, string>? configuration = null, string? sourcePath = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(hook);
        Id = id.Trim();
        Name = name.Trim();
        Hook = hook;
        Configuration = configuration;
        SourcePath = sourcePath;
    }

    public object Apply(object model)
    {
        try
        {
            return Hook.Apply(model, Configuration)
                ?? throw new InvalidOperationException("The extension returned a null model.");
        }
        catch (Exception ex)
        {
            throw new ExtensionExecutionException(Id, Name, SourcePath, ex);
        }
    }

    public static PipelineExtensionStep FromHook(IPipelineExtensionHook hook,
        IReadOnlyDictionary<string, string>? configuration = null, string? sourcePath = null)
    {
        var metadata = hook.GetType().GetCustomAttribute<DidotExtensionAttribute>()
            ?? throw new ArgumentException("The hook must declare DidotExtensionAttribute.", nameof(hook));
        return new PipelineExtensionStep(metadata.Id, metadata.Name, hook, configuration, sourcePath);
    }
}
