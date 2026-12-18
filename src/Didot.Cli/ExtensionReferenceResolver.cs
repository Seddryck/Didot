namespace Didot.Cli;

public class ExtensionReferenceResolver
{
    private ExtensionMetadataReader MetadataReader { get; }
    private string InstallationDirectory { get; }
    private IReadOnlyList<string> CustomLocations { get; }

    public ExtensionReferenceResolver(ExtensionMetadataReader metadataReader)
        : this(metadataReader, AppContext.BaseDirectory,
            Environment.GetEnvironmentVariable("DIDOT_EXTENSION_PATH")?.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
    { }

    public ExtensionReferenceResolver(ExtensionMetadataReader metadataReader, string installationDirectory)
        : this(metadataReader, installationDirectory, null)
    { }

    public ExtensionReferenceResolver(ExtensionMetadataReader metadataReader, string installationDirectory,
        IEnumerable<string>? customLocations)
    {
        MetadataReader = metadataReader;
        InstallationDirectory = Path.GetFullPath(installationDirectory);
        CustomLocations = customLocations?.Select(Path.GetFullPath).ToArray() ?? [];
    }

    public virtual string ResolveAssemblyPath(string reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
            throw new InvalidOperationException("The extension reference cannot be empty.");

        reference = reference.Trim();
        return IsExplicitPath(reference) || Directory.Exists(reference) || File.Exists(reference)
            ? ResolveFromExplicitPath(reference)
            : ResolveFromLookup(reference);
    }

    private static bool IsExplicitPath(string reference)
        => Path.IsPathRooted(reference)
            || reference.Contains(Path.DirectorySeparatorChar)
            || reference.Contains(Path.AltDirectorySeparatorChar)
            || reference.StartsWith('.');

    private string ResolveFromDirectory(string directory)
    {
        var assemblies = EnumerateDlls(directory, SearchOption.TopDirectoryOnly)
            .Where(path => MetadataReader.TryRead(path, out _, out _))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ThenBy(path => path, StringComparer.Ordinal)
            .ToList();

        if (assemblies.Count == 0)
            throw new InvalidOperationException($"No valid extension assembly found in '{directory}'. The directory may be inaccessible.");

        if (assemblies.Count > 1)
            throw new InvalidOperationException(
                $"Multiple extension assemblies were found in '{directory}'.{Environment.NewLine}"
                + string.Join(Environment.NewLine, assemblies.Select(x => $"- {x}")));

        return assemblies[0];
    }

    private string ResolveFromExplicitPath(string reference)
    {
        var fullPath = Path.GetFullPath(reference);
        if (File.Exists(fullPath))
        {
            if (!fullPath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Only .dll files can be registered as extensions.");
            return fullPath;
        }

        if (Directory.Exists(fullPath))
            return ResolveFromDirectory(fullPath);

        throw new InvalidOperationException($"No accessible file or directory found for reference '{reference}'.");
    }

    private string ResolveFromLookup(string reference)
    {
        var locations = ProbeLocations().ToArray();
        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var candidates = locations
            .SelectMany(location => EnumerateDlls(location.Directory, location.SearchOption))
            .Distinct(comparer)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ThenBy(path => path, StringComparer.Ordinal)
            .Where(path => Matches(path, reference))
            .ToList();

        if (candidates.Count == 0)
            throw new InvalidOperationException($"No extension matches '{reference}'. Searched: "
                + string.Join(", ", locations.Select(x => x.Directory).Distinct(comparer)));

        if (candidates.Count > 1)
            throw new InvalidOperationException(
                $"Multiple extensions match '{reference}'.{Environment.NewLine}{Environment.NewLine}"
                + "Found:" + Environment.NewLine
                + string.Join(Environment.NewLine, candidates.Select(x => $"- {x}"))
                + Environment.NewLine + Environment.NewLine
                + "Register one explicitly:" + Environment.NewLine
                + $"didot extensions register \"{candidates[0]}\"");

        return candidates[0];
    }

    private bool Matches(string path, string reference)
        => MetadataReader.TryRead(path, out var metadata, out _) && metadata is not null
            && (metadata.Id.Equals(reference, StringComparison.OrdinalIgnoreCase)
                || metadata.Name.Equals(reference, StringComparison.OrdinalIgnoreCase)
                || metadata.AssemblyName.Equals(reference, StringComparison.OrdinalIgnoreCase));

    private IEnumerable<(string Directory, SearchOption SearchOption)> ProbeLocations()
    {
        var current = Directory.GetCurrentDirectory();
        yield return (current, SearchOption.TopDirectoryOnly);
        yield return (Path.Combine(current, "extensions"), SearchOption.AllDirectories);
        yield return (Path.Combine(InstallationDirectory, "extensions"), SearchOption.AllDirectories);
        yield return (Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".didot", "extensions"), SearchOption.AllDirectories);
        foreach (var location in CustomLocations)
            yield return (location, SearchOption.AllDirectories);
    }

    private IEnumerable<string> EnumerateDlls(string directory, SearchOption searchOption)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = searchOption == SearchOption.AllDirectories,
            IgnoreInaccessible = true,
        };

        // Materialize inside the catch because enumeration can fail lazily.
        try
        {
            return GetDlls(directory, options);
        }
        catch (IOException)
        {
            return [];
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
    }

    protected virtual string[] GetDlls(string directory, EnumerationOptions options)
        => Directory.GetFiles(directory, "*.dll", options);
}
