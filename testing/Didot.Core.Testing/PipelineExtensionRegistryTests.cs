using Moq;
using NUnit.Framework;

namespace Didot.Core.Testing;

public class PipelineExtensionRegistryTests
{
    [Test]
    public void RegisterAndSelect_UsesStableIdsAndExplicitOrder()
    {
        var registry = new PipelineExtensionRegistry();
        registry.Register(new PipelineExtensionStep("first", "First", new AppendHook("A")));
        registry.Register(new PipelineExtensionStep("second", "Second", new AppendHook("B")));

        Assert.That(registry.Identifiers, Is.EqualTo(new[] { "first", "second" }));
        Assert.That(registry.Resolve("FIRST").Name, Is.EqualTo("First"));
        Assert.That(() => registry.Register(new PipelineExtensionStep("FIRST", "Duplicate", new AppendHook("C"))),
            Throws.TypeOf<ExtensionStepRegistrationException>());
        Assert.That(() => registry.Resolve("missing"), Throws.TypeOf<ExtensionStepNotFoundException>());

        var context = new RenderPipelineContext { TemplateEngine = Mock.Of<ITemplateEngine>(), Model = "" };
        new ApplyHooksStep(registry, ["second", "first"]).Execute(context);
        Assert.That(context.Model, Is.EqualTo("BA"));
        Assert.That(registry.Select([]), Is.Empty);
    }

    [TestCase(null, "ABC")]
    [TestCase("third,first", "CA")]
    [TestCase("", "")]
    public void RenderPipeline_WithNamedSteps_ExecutesSelectedStepsInOrder(string? selection, string expected)
    {
        var registry = new PipelineExtensionRegistry();
        registry.Register(new PipelineExtensionStep("first", "First", new AppendHook("A")));
        registry.Register(new PipelineExtensionStep("second", "Second", new AppendHook("B")));
        registry.Register(new PipelineExtensionStep("third", "Third", new AppendHook("C")));

        var engine = new Mock<ITemplateEngine>();
        engine.Setup(x => x.Render("template", It.IsAny<object>()))
            .Returns((string _, object model) => model.GetType().GetProperty("model")!.GetValue(model)!.ToString()!);
        var context = new RenderPipelineContext { TemplateEngine = engine.Object, Template = "template", Model = "" };
        var identifiers = selection?.Split(',', StringSplitOptions.RemoveEmptyEntries);

        new RenderPipeline(registry, identifiers).Execute(context);

        Assert.That(context.Output, Is.EqualTo(expected));
    }

    [Test]
    public void Step_FromAttributedHook_UsesDeclaredMetadataAndLegacyApply()
    {
        var step = PipelineExtensionStep.FromHook(new LegacyHook());

        Assert.That(step.Id, Is.EqualTo("legacy-extension"));
        Assert.That(step.Name, Is.EqualTo("Legacy Extension"));
        Assert.That(step.Apply("model"), Is.EqualTo("model-legacy"));
    }

    [Test]
    public void Step_NullResultIsTypedExecutionFailure()
    {
        var hook = new Mock<IPipelineExtensionHook>();
        hook.Setup(x => x.Apply(It.IsAny<object>(), null)).Returns(null!);
        var step = new PipelineExtensionStep("null-extension", "Null Extension", hook.Object);

        var error = Assert.Throws<ExtensionExecutionException>(() => step.Apply("model"));

        Assert.That(error!.ExtensionId, Is.EqualTo("null-extension"));
        Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
    }

    [Test]
    public void Step_UsesConfigurationWhenProvided()
    {
        var hook = new AppendHook("default");
        var unconfigured = new PipelineExtensionStep("append", "Append", hook);
        var configured = new PipelineExtensionStep("append", "Append", hook,
            new Dictionary<string, string> { ["suffix"] = "configured" });

        Assert.That(unconfigured.Apply("prefix-"), Is.EqualTo("prefix-default"));
        Assert.That(configured.Apply("prefix-"), Is.EqualTo("prefix-configured"));
    }

    [Test]
    public void Step_ExecutionFailureRetainsIdentityAndCause()
    {
        var cause = new ArgumentException("bad model");
        var mock = new Mock<IPipelineExtensionHook>();
        mock.Setup(x => x.Apply(It.IsAny<object>(), null)).Throws(cause);
        var step = new PipelineExtensionStep("broken", "Broken", mock.Object, sourcePath: "extension.dll");

        var error = Assert.Throws<ExtensionExecutionException>(() => step.Apply("model"));
        Assert.That(error!.ExtensionId, Is.EqualTo("broken"));
        Assert.That(error.ExtensionName, Is.EqualTo("Broken"));
        Assert.That(error.SourcePath, Is.EqualTo("extension.dll"));
        Assert.That(error.InnerException, Is.SameAs(cause));
    }

    [DidotExtension("legacy-extension", "Legacy Extension")]
    private sealed class LegacyHook : IPipelineExtensionHook
    {
        public object Apply(object model) => $"{model}-legacy";
    }

    private sealed class AppendHook(string suffix) : IPipelineExtensionHook
    {
        public object Apply(object model) => Apply(model, null);

        public object Apply(object model, IReadOnlyDictionary<string, string>? configuration)
            => $"{model}{configuration?.GetValueOrDefault("suffix") ?? suffix}";
    }
}
