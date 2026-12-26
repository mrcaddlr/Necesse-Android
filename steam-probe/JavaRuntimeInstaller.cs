using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Android.OS;

namespace Necesse.SteamProbe;

public sealed record JavaRuntimeInstallResult(
    string RuntimeHome,
    string Architecture,
    string JavaVersion,
    string SourceDigest
);

public static class JavaRuntimeInstaller
{
    private const string ReleaseApi =
        "https://api.github.com/repos/MojoLauncher/android-openjdk-build-multiarch/releases/tags/rolling";
    private const string RuntimeAssetName = "jre17-pojav.zip";
    private const long MaximumExpandedBytes = 512L * 1024L * 1024L;
    private const int MaximumEntries = 100_000;

    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(15)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Necesse-Android/0.2");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    public static async Task<JavaRuntimeInstallResult> InstallAsync(
        string appFilesDirectory,
        Action<string>? status = null,
        IProgress<long>? downloadProgress = null,
        CancellationToken cancellationToken = default)
    {
        var runtimeParent = Path.Combine(appFilesDirectory, "runtimes");
        Directory.CreateDirectory(runtimeParent);

        var zipPath = Path.Combine(runtimeParent, "jre17-pojav.download");
        var staging = Path.Combine(runtimeParent, "jre17-staging");
        var final = Path.Combine(runtimeParent, "jre17");

        try
        {
            status?.Invoke("Checking the published Java 17 runtime package…");
            using var releaseResponse = await Http.GetAsync(
                ReleaseApi,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken
            );
            releaseResponse.EnsureSuccessStatusCode();

            await using var releaseStream = await releaseResponse.Content.ReadAsStreamAsync(cancellationToken);
            using var releaseJson = await JsonDocument.ParseAsync(
                releaseStream,
                cancellationToken: cancellationToken
            );

            if (!releaseJson.RootElement.TryGetProperty("assets", out var assets))
                throw new InvalidDataException("The runtime release has no asset list.");

            JsonElement runtimeAsset = default;
            var foundAsset = false;
            foreach (var asset in assets.EnumerateArray())
            {
                if (asset.TryGetProperty("name", out var name) &&
                    name.GetString() == RuntimeAssetName)
                {
                    runtimeAsset = asset;
                    foundAsset = true;
                    break;
                }
            }

            if (!foundAsset)
                throw new FileNotFoundException("The published Java 17 runtime package was not found.");

            var downloadUrl = runtimeAsset.GetProperty("browser_download_url").GetString()
                ?? throw new InvalidDataException("The runtime download URL is missing.");
            var digest = runtimeAsset.GetProperty("digest").GetString()
                ?? throw new InvalidDataException("The runtime package has no published SHA-256 digest.");
            if (!digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The runtime package digest is not SHA-256.");
            var expectedHash = digest["sha256:".Length..].ToLowerInvariant();

            status?.Invoke("Downloading the open-source Java 17 runtime from GitHub…");
            using var downloadResponse = await Http.GetAsync(
                downloadUrl,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken
            );
            downloadResponse.EnsureSuccessStatusCode();

            var contentLength = downloadResponse.Content.Headers.ContentLength ?? 0;
            await using (var input = await downloadResponse.Content.ReadAsStreamAsync(cancellationToken))
            await using (var output = new FileStream(
                zipPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                128 * 1024,
                FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                var buffer = new byte[128 * 1024];
                long received = 0;
                while (true)
                {
                    var read = await input.ReadAsync(buffer.AsMemory(), cancellationToken);
                    if (read == 0) break;
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                    received += read;
                    downloadProgress?.Report(received);
                }
                await output.FlushAsync(cancellationToken);

                if (contentLength > 0 && received != contentLength)
                    throw new IOException("The Java runtime download ended before all bytes arrived.");
            }

            status?.Invoke("Verifying the Java runtime package…");
            await using (var verify = File.OpenRead(zipPath))
            {
                var actualHash = Convert.ToHexString(
                    await SHA256.HashDataAsync(verify, cancellationToken)
                ).ToLowerInvariant();
                if (!CryptographicOperations.FixedTimeEquals(
                    Convert.FromHexString(actualHash),
                    Convert.FromHexString(expectedHash)))
                    throw new InvalidDataException("The Java runtime package failed SHA-256 verification.");
            }

            if (Directory.Exists(staging))
                Directory.Delete(staging, true);
            Directory.CreateDirectory(staging);

            status?.Invoke("Extracting and checking the Java 17 runtime…");
            using (var archive = ZipFile.OpenRead(zipPath))
            {
                if (archive.Entries.Count > MaximumEntries)
                    throw new InvalidDataException("The Java runtime archive contains too many entries.");

                long expandedBytes = 0;
                foreach (var entry in archive.Entries)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    expandedBytes = checked(expandedBytes + entry.Length);
                    if (expandedBytes > MaximumExpandedBytes)
                        throw new InvalidDataException("The Java runtime archive exceeds the extraction safety limit.");

                    var relative = entry.FullName.Replace('\\', '/');
                    if (string.IsNullOrWhiteSpace(relative) ||
                        relative.StartsWith('/') ||
                        relative.Contains(':') ||
                        relative.Split('/').Any(segment => segment is ".." or "."))
                        throw new InvalidDataException("The Java runtime archive contains an unsafe path.");

                    var destination = Path.GetFullPath(
                        Path.Combine(staging, relative.Replace('/', Path.DirectorySeparatorChar))
                    );
                    var stagingPrefix = staging.EndsWith(Path.DirectorySeparatorChar)
                        ? staging
                        : staging + Path.DirectorySeparatorChar;
                    if (!destination.StartsWith(stagingPrefix, StringComparison.Ordinal))
                        throw new InvalidDataException("The Java runtime archive escaped its install directory.");

                    var unixMode = (entry.ExternalAttributes >> 16) & 0xF000;
                    var isSymlink = unixMode == 0xA000;

                    if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
                    {
                        Directory.CreateDirectory(destination);
                        continue;
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);

                    if (isSymlink)
                    {
                        using var reader = new StreamReader(entry.Open());
                        var target = (await reader.ReadToEndAsync(cancellationToken)).Trim();
                        if (string.IsNullOrWhiteSpace(target) || Path.IsPathRooted(target))
                            throw new InvalidDataException("The Java runtime contains an unsafe symbolic link.");

                        var resolvedTarget = Path.GetFullPath(
                            Path.Combine(Path.GetDirectoryName(destination)!, target)
                        );
                        if (!resolvedTarget.StartsWith(stagingPrefix, StringComparison.Ordinal))
                            throw new InvalidDataException("A Java runtime symbolic link escapes the install directory.");

                        if (File.Exists(destination) || Directory.Exists(destination))
                            File.Delete(destination);
                        File.CreateSymbolicLink(destination, target);
                        continue;
                    }

                    await using var source = entry.Open();
                    await using var targetStream = new FileStream(
                        destination,
                        FileMode.Create,
                        FileAccess.Write,
                        FileShare.None,
                        64 * 1024,
                        FileOptions.Asynchronous | FileOptions.SequentialScan
                    );
                    await source.CopyToAsync(targetStream, cancellationToken);
                }
            }

            var deviceArch = GetDeviceRuntimeArchitecture();
            var runtimeHome = FindJava17Runtime(staging, deviceArch);
            if (runtimeHome is null)
                throw new InvalidDataException(
                    "The downloaded runtime does not contain a Java 17 VM for this device architecture (" +
                    deviceArch + ")."
                );

            var relativeHome = Path.GetRelativePath(staging, runtimeHome);
            var marker = new
            {
                source = "MojoLauncher/android-openjdk-build-multiarch",
                asset = RuntimeAssetName,
                sha256 = expectedHash,
                architecture = deviceArch,
                javaVersion = "17",
                runtimeHome = relativeHome
            };
            await File.WriteAllTextAsync(
                Path.Combine(staging, "necesse-runtime.json"),
                JsonSerializer.Serialize(marker, new JsonSerializerOptions { WriteIndented = true }),
                cancellationToken
            );

            var backup = final + ".previous";
            if (Directory.Exists(backup))
                Directory.Delete(backup, true);
            if (Directory.Exists(final))
                Directory.Move(final, backup);

            try
            {
                Directory.Move(staging, final);
                if (Directory.Exists(backup))
                    Directory.Delete(backup, true);
            }
            catch
            {
                if (!Directory.Exists(final) && Directory.Exists(backup))
                    Directory.Move(backup, final);
                throw;
            }

            var installedHome = Path.Combine(final, relativeHome);
            status?.Invoke("Java 17 runtime installed and verified.");
            return new JavaRuntimeInstallResult(
                installedHome,
                deviceArch,
                "17",
                expectedHash
            );
        }
        catch
        {
            if (Directory.Exists(staging))
                Directory.Delete(staging, true);
            throw;
        }
        finally
        {
            if (File.Exists(zipPath))
                File.Delete(zipPath);
        }
    }

    public static string GetDeviceRuntimeArchitecture()
    {
        var abi = Build.SupportedAbis?.FirstOrDefault()
            ?? throw new PlatformNotSupportedException("Android did not report a supported ABI.");

        return abi switch
        {
            "arm64-v8a" => "aarch64",
            "armeabi-v7a" => "arm",
            "x86" => "i386",
            "x86_64" => "x86_64",
            _ => throw new PlatformNotSupportedException("Unsupported Android ABI: " + abi)
        };
    }

    public static string? GetInstalledRuntimeHome(string appFilesDirectory)
    {
        try
        {
            var runtimeRoot = Path.Combine(appFilesDirectory, "runtimes", "jre17");
            var markerPath = Path.Combine(runtimeRoot, "necesse-runtime.json");
            if (!File.Exists(markerPath))
                return null;

            using var marker = JsonDocument.Parse(File.ReadAllText(markerPath));
            var relativeHome = marker.RootElement.GetProperty("runtimeHome").GetString();
            if (string.IsNullOrWhiteSpace(relativeHome) ||
                Path.IsPathRooted(relativeHome) ||
                relativeHome.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .Any(segment => segment is ".." or "."))
                return null;

            var home = Path.GetFullPath(Path.Combine(runtimeRoot, relativeHome));
            var prefix = runtimeRoot.EndsWith(Path.DirectorySeparatorChar)
                ? runtimeRoot
                : runtimeRoot + Path.DirectorySeparatorChar;
            if (!home.StartsWith(prefix, StringComparison.Ordinal))
                return null;

            return FindJvmPath(home, GetDeviceRuntimeArchitecture()) is null ? null : home;
        }
        catch
        {
            return null;
        }
    }

    public static string? FindJvmPath(string runtimeHome, string deviceArch)
    {
        var candidates = new[]
        {
            Path.Combine(runtimeHome, "lib", deviceArch, "server", "libjvm.so"),
            Path.Combine(runtimeHome, "lib", deviceArch, "client", "libjvm.so"),
            Path.Combine(runtimeHome, "lib", "server", "libjvm.so"),
            Path.Combine(runtimeHome, "lib", "client", "libjvm.so")
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    private static string? FindJava17Runtime(string root, string deviceArch)
    {
        foreach (var releaseFile in Directory.EnumerateFiles(root, "release", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(releaseFile);
            var version = Regex.Match(text, "(?m)^JAVA_VERSION=\"([^\"]+)\"");
            var arch = Regex.Match(text, "(?m)^OS_ARCH=\"([^\"]+)\"");
            if (!version.Success || !version.Groups[1].Value.StartsWith("17", StringComparison.Ordinal))
                continue;
            if (!arch.Success || !string.Equals(arch.Groups[1].Value, deviceArch, StringComparison.OrdinalIgnoreCase))
                continue;

            var home = Path.GetDirectoryName(releaseFile);
            if (home is null) continue;

            if (FindJvmPath(home, deviceArch) is not null)
                return home;
        }

        return null;
    }
}
