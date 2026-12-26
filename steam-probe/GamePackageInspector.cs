using System.IO.Compression;

namespace Necesse.SteamProbe;

public sealed record InspectedJar(
    string Name,
    string RelativePath,
    long SizeBytes,
    string? Title,
    string? Version,
    string? MainClass,
    IReadOnlyCollection<string> LwjglModules
);

public sealed record InspectedNativeLibrary(
    string Name,
    string RelativePath,
    long SizeBytes,
    string Abi
);

public sealed record GamePackageReport(
    string RootPath,
    int TotalFiles,
    long TotalBytes,
    IReadOnlyList<InspectedJar> Jars,
    IReadOnlyList<InspectedNativeLibrary> NativeLibraries,
    IReadOnlyList<string> Warnings
)
{
    public bool HasNecesseJar =>
        Jars.Any(jar => string.Equals(jar.Name, "Necesse.jar", StringComparison.OrdinalIgnoreCase));

    public IReadOnlyCollection<string> LwjglModules =>
        Jars.SelectMany(jar => jar.LwjglModules).Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(module => module, StringComparer.OrdinalIgnoreCase).ToArray();
}

public static class GamePackageInspector
{
    private const int MaxDepth = 12;
    private const int MaxFiles = 20_000;
    private const int MaxDirectories = 5_000;
    private const int MaxJarEntries = 100_000;
    private const long MaxJarExpandedBytes = 128L * 1024L * 1024L;
    private const int MaxManifestBytes = 1_048_576;

    public static Task<GamePackageReport> InspectAsync(
        string rootPath,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Inspect(rootPath, cancellationToken), cancellationToken);
    }

    private static GamePackageReport Inspect(string rootPath, CancellationToken cancellationToken)
    {
        var root = new DirectoryInfo(rootPath);
        if (!root.Exists)
            throw new DirectoryNotFoundException("The downloaded game directory is unavailable.");

        var jars = new List<InspectedJar>();
        var natives = new List<InspectedNativeLibrary>();
        var warnings = new List<string>();
        var pending = new Stack<(DirectoryInfo Directory, int Depth, string RelativePath)>();
        pending.Push((root, 0, string.Empty));

        var totalFiles = 0;
        var totalDirectories = 0;
        long totalBytes = 0;

        while (pending.Count > 0 && totalFiles < MaxFiles && totalDirectories < MaxDirectories)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = pending.Pop();

            if (current.Depth > MaxDepth)
            {
                warnings.Add("Some deeply nested directories were skipped.");
                continue;
            }

            totalDirectories++;
            IEnumerable<FileSystemInfo> children;
            try
            {
                children = current.Directory.EnumerateFileSystemInfos().ToArray();
            }
            catch (Exception)
            {
                warnings.Add("A directory could not be read: " + current.RelativePath);
                continue;
            }

            foreach (var child in children)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if ((child.Attributes & FileAttributes.ReparsePoint) != 0)
                    continue;

                var relative = string.IsNullOrEmpty(current.RelativePath)
                    ? child.Name
                    : current.RelativePath + "/" + child.Name;

                if ((child.Attributes & FileAttributes.Directory) != 0)
                {
                    if (current.Depth < MaxDepth)
                        pending.Push((new DirectoryInfo(child.FullName), current.Depth + 1, relative));
                    continue;
                }

                if (totalFiles >= MaxFiles)
                    break;

                totalFiles++;
                long size;
                try
                {
                    size = new FileInfo(child.FullName).Length;
                }
                catch (Exception)
                {
                    warnings.Add("A file size could not be read: " + relative);
                    continue;
                }

                totalBytes = long.MaxValue - totalBytes < size ? long.MaxValue : totalBytes + size;

                if (child.Name.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        jars.Add(InspectJar(child.FullName, child.Name, relative, size, cancellationToken));
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException)
                    {
                        warnings.Add("A JAR could not be inspected: " + relative);
                    }
                }
                else if (child.Name.EndsWith(".so", StringComparison.OrdinalIgnoreCase))
                {
                    var directory = Path.GetDirectoryName(relative)?.Replace('\\', '/') ?? string.Empty;
                    natives.Add(new InspectedNativeLibrary(
                        child.Name,
                        relative,
                        size,
                        DetectAbi(directory)
                    ));
                }
            }
        }

        if (totalFiles >= MaxFiles)
            warnings.Add("The scan reached the " + MaxFiles + "-file safety limit.");
        if (totalDirectories >= MaxDirectories)
            warnings.Add("The scan reached the " + MaxDirectories + "-directory safety limit.");
        if (jars.All(jar => !string.Equals(jar.Name, "Necesse.jar", StringComparison.OrdinalIgnoreCase)))
            warnings.Add("Necesse.jar was not found in this depot folder.");
        if (natives.Count == 0)
            warnings.Add("No native .so libraries were found.");

        return new GamePackageReport(
            root.FullName,
            totalFiles,
            totalBytes,
            jars.OrderBy(jar => jar.RelativePath, StringComparer.OrdinalIgnoreCase).ToArray(),
            natives.OrderBy(native => native.RelativePath, StringComparer.OrdinalIgnoreCase).ToArray(),
            warnings.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
        );
    }

    private static InspectedJar InspectJar(
        string path,
        string name,
        string relativePath,
        long size,
        CancellationToken cancellationToken)
    {
        using var archive = ZipFile.OpenRead(path);
        var modules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string? manifestText = null;
        long expandedBytes = 0;

        if (archive.Entries.Count > MaxJarEntries)
            throw new InvalidDataException("JAR entry limit exceeded.");

        foreach (var entry in archive.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            expandedBytes = checked(expandedBytes + entry.Length);
            if (expandedBytes > MaxJarExpandedBytes)
                throw new InvalidDataException("JAR expanded-size limit exceeded.");

            if (entry.FullName.StartsWith("org/lwjgl/", StringComparison.Ordinal))
            {
                var module = entry.FullName["org/lwjgl/".Length..].Split('/')[0];
                if (!string.IsNullOrWhiteSpace(module))
                    modules.Add(module);
            }

            if (string.Equals(entry.FullName, "META-INF/MANIFEST.MF", StringComparison.OrdinalIgnoreCase) &&
                entry.Length <= MaxManifestBytes)
            {
                using var stream = entry.Open();
                using var reader = new StreamReader(stream);
                manifestText = reader.ReadToEnd();
            }
        }

        var attributes = ParseManifest(manifestText);
        attributes.TryGetValue("Implementation-Title", out var title);
        attributes.TryGetValue("Implementation-Version", out var version);
        if (string.IsNullOrWhiteSpace(version))
            attributes.TryGetValue("Bundle-Version", out version);
        attributes.TryGetValue("Main-Class", out var mainClass);

        return new InspectedJar(
            name,
            relativePath,
            size,
            title,
            version,
            mainClass,
            modules.OrderBy(module => module, StringComparer.OrdinalIgnoreCase).ToArray()
        );
    }

    private static Dictionary<string, string> ParseManifest(string? text)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrEmpty(text))
            return values;

        string? currentKey = null;
        foreach (var rawLine in text.Replace("\r\n", "\n").Split('\n'))
        {
            if (rawLine.StartsWith(' ') && currentKey is not null)
            {
                values[currentKey] += rawLine[1..];
                continue;
            }

            var separator = rawLine.IndexOf(": ", StringComparison.Ordinal);
            if (separator <= 0)
            {
                currentKey = null;
                continue;
            }

            currentKey = rawLine[..separator];
            values[currentKey] = rawLine[(separator + 2)..];
        }

        return values;
    }

    private static string DetectAbi(string directoryPath)
    {
        var segments = directoryPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Contains("arm64-v8a", StringComparer.OrdinalIgnoreCase)) return "arm64-v8a";
        if (segments.Contains("armeabi-v7a", StringComparer.OrdinalIgnoreCase)) return "armeabi-v7a";
        if (segments.Contains("x86_64", StringComparer.OrdinalIgnoreCase)) return "x86_64";
        if (segments.Contains("x86", StringComparer.OrdinalIgnoreCase)) return "x86";
        return "unknown";
    }

    public static string CreateSummary(GamePackageReport report)
    {
        var summary = new List<string>
        {
            "Files: " + report.TotalFiles,
            "Size: " + FormatBytes(report.TotalBytes),
            "JARs: " + report.Jars.Count,
            "Native libraries: " + report.NativeLibraries.Count,
            "Necesse.jar: " + (report.HasNecesseJar ? "found" : "missing"),
            "LWJGL modules: " + (report.LwjglModules.Count == 0
                ? "none detected"
                : string.Join(", ", report.LwjglModules))
        };

        var mainClasses = report.Jars
            .Where(jar => !string.IsNullOrWhiteSpace(jar.MainClass))
            .Select(jar => jar.Name + ": " + jar.MainClass)
            .Take(8)
            .ToArray();
        if (mainClasses.Length > 0)
            summary.Add("Main classes: " + string.Join(" | ", mainClasses));

        var abis = report.NativeLibraries.Select(native => native.Abi)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(abi => abi, StringComparer.OrdinalIgnoreCase);
        summary.Add("Native ABIs: " + (report.NativeLibraries.Count == 0
            ? "none"
            : string.Join(", ", abis)));

        foreach (var warning in report.Warnings.Take(8))
            summary.Add("Note: " + warning);

        return string.Join("\n", summary);
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes >= 1_073_741_824L) return (bytes / 1_073_741_824d).ToString("0.0") + " GB";
        if (bytes >= 1_048_576L) return (bytes / 1_048_576d).ToString("0") + " MB";
        if (bytes >= 1_024L) return (bytes / 1_024d).ToString("0") + " KB";
        return bytes + " B";
    }
}
