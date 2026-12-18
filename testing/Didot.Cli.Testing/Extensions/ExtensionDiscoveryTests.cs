using System.Reflection;
using NUnit.Framework;

namespace Didot.Cli.Testing.Extensions;

[NonParallelizable]
public class ExtensionDiscoveryTests
{
    [Test]
    public void Resolver_ExplicitDirectoryAndCustomLocation_IgnoreNonExtensions()
    {
        var directory = Directory.CreateTempSubdirectory("didot-discovery-");
        var originalDirectory = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(directory.FullName);
            var custom = directory.CreateSubdirectory("custom");
            var extension = Path.Combine(custom.FullName, "Extension.dll");
            File.Copy(Assembly.GetExecutingAssembly().Location, extension);
            File.Copy(typeof(Cli.Program).Assembly.Location, Path.Combine(custom.FullName, "Dependency.dll"));
            File.WriteAllText(Path.Combine(custom.FullName, "Invalid.dll"), "not an assembly");
            var inaccessible = directory.CreateSubdirectory("inaccessible").FullName;
            var resolver = new AccessDeniedResolver(directory.FullName, [inaccessible, custom.FullName,
                Path.Combine(directory.FullName, "missing")], inaccessible);

            Assert.That(resolver.ResolveAssemblyPath(custom.FullName), Is.EqualTo(extension));
            Assert.That(resolver.ResolveAssemblyPath("didot.cli.testing.extension"), Is.EqualTo(extension));
            Assert.That(() => resolver.ResolveAssemblyPath("missing-extension"),
                Throws.TypeOf<InvalidOperationException>().With.Message.Contains("missing"));
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDirectory);
            directory.Delete(true);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Resolver_AmbiguityListsPathsInDeterministicOrder(bool lookupById)
    {
        var directory = Directory.CreateTempSubdirectory("didot-discovery-");
        var originalDirectory = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(directory.FullName);
            var last = Path.Combine(directory.FullName, "z.dll");
            var first = Path.Combine(directory.FullName, "a.dll");
            File.Copy(Assembly.GetExecutingAssembly().Location, last);
            File.Copy(Assembly.GetExecutingAssembly().Location, first);
            var resolver = new Cli.ExtensionReferenceResolver(new Cli.ExtensionMetadataReader(),
                directory.FullName, [directory.FullName]);

            var reference = lookupById ? "didot.cli.testing.extension" : directory.FullName;
            var error = Assert.Throws<InvalidOperationException>(() => resolver.ResolveAssemblyPath(reference));
            Assert.That(error!.Message, Does.Contain(first).And.Contain(last));
            Assert.That(error!.Message.IndexOf(first, StringComparison.Ordinal),
                Is.LessThan(error.Message.IndexOf(last, StringComparison.Ordinal)));
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDirectory);
            directory.Delete(true);
        }
    }

    [Test]
    public void Resolver_DefaultConstructorReadsEnvironmentProbeLocations()
    {
        const string variable = "DIDOT_EXTENSION_PATH";
        var previousValue = Environment.GetEnvironmentVariable(variable);
        var originalDirectory = Directory.GetCurrentDirectory();
        var directory = Directory.CreateTempSubdirectory("didot-discovery-env-");
        try
        {
            Directory.SetCurrentDirectory(directory.FullName);
            var custom = directory.CreateSubdirectory("custom");
            var extension = Path.Combine(custom.FullName, "Extension.dll");
            File.Copy(Assembly.GetExecutingAssembly().Location, extension);
            Environment.SetEnvironmentVariable(variable, string.Join(Path.PathSeparator,
                Path.Combine(directory.FullName, "missing"), custom.FullName));

            var resolver = new Cli.ExtensionReferenceResolver(new Cli.ExtensionMetadataReader());

            Assert.That(resolver.ResolveAssemblyPath("didot.cli.testing.extension"), Is.EqualTo(extension));
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, previousValue);
            Directory.SetCurrentDirectory(originalDirectory);
            directory.Delete(true);
        }
    }

    private sealed class AccessDeniedResolver(string installationDirectory, IEnumerable<string> locations, string inaccessible)
        : Cli.ExtensionReferenceResolver(new Cli.ExtensionMetadataReader(), installationDirectory, locations)
    {
        protected override string[] GetDlls(string directory, EnumerationOptions options)
            => directory == inaccessible
                ? throw new UnauthorizedAccessException("Access denied")
                : base.GetDlls(directory, options);
    }
}
