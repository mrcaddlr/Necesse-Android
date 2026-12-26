using System.Security.Cryptography;
using SteamKit2;
using SteamKit2.CDN;

namespace Necesse.SteamProbe;

public sealed record DepotDownloadProgress(
    long CompletedBytes,
    long TotalBytes,
    int CompletedFiles,
    int TotalFiles,
    string CurrentFile
);

public sealed record DepotDownloadResult(
    string InstallDirectory,
    ulong BuildId,
    ulong ManifestId,
    long TotalBytes,
    int FileCount
);

public static class SteamDepotDownloader
{
    public const uint NecesseAppId = 1169040;
    public const uint LinuxDepotId = 1169045;

    public static async Task<DepotDownloadResult> DownloadNecesseLinuxDepotAsync(
        SteamClient steamClient,
        string installDirectory,
        IProgress<DepotDownloadProgress>? progress = null,
        Action<string>? status = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(steamClient);
        cancellationToken.ThrowIfCancellationRequested();

        var apps = steamClient.GetHandler<SteamApps>()
            ?? throw new InvalidOperationException("Steam Apps handler is unavailable.");
        var content = steamClient.GetHandler<SteamContent>()
            ?? throw new InvalidOperationException("Steam Content handler is unavailable.");

        status?.Invoke("Checking your Necesse license…");
        var ownership = await apps.GetAppOwnershipTicket(NecesseAppId);
        cancellationToken.ThrowIfCancellationRequested();
        if (ownership.Result != EResult.OK)
            throw new InvalidOperationException("Steam did not confirm ownership of Necesse (" + ownership.Result + ").");

        status?.Invoke("Getting the latest public Linux depot manifest…");
        var tokenResult = await apps.PICSGetAccessTokens(NecesseAppId, null);
        cancellationToken.ThrowIfCancellationRequested();
        var accessToken = tokenResult.AppTokens.TryGetValue(NecesseAppId, out var token) ? token : 0UL;
        var productResult = await apps.PICSGetProductInfo(
            new SteamApps.PICSRequest(NecesseAppId, accessToken),
            null
        );
        cancellationToken.ThrowIfCancellationRequested();

        var product = productResult.Results?
            .SelectMany(result => result.Apps.Values)
            .FirstOrDefault();
        if (product is null)
            throw new InvalidOperationException("Steam did not return Necesse product metadata.");

        var depotNode = product.KeyValues["depots"][LinuxDepotId.ToString()];
        var manifestText = depotNode["manifests"]["public"].AsString();
        if (!ulong.TryParse(manifestText, out var manifestId) || manifestId == 0)
            throw new InvalidOperationException("Steam did not provide a public manifest for the Linux depot.");

        var branchNode = product.KeyValues["depots"]["branches"]["public"];
        _ = ulong.TryParse(branchNode["buildid"].AsString(), out var buildId);

        status?.Invoke("Requesting the Linux depot decryption key…");
        var depotKeyResult = await apps.GetDepotDecryptionKey(LinuxDepotId, NecesseAppId);
        cancellationToken.ThrowIfCancellationRequested();
        if (depotKeyResult.Result != EResult.OK || depotKeyResult.DepotKey is not { Length: 32 })
            throw new InvalidOperationException("Steam did not provide the Linux depot key (" + depotKeyResult.Result + ").");

        status?.Invoke("Finding Steam content servers…");
        var servers = await content.GetServersForSteamPipe(maxNumServers: 20)
            .WaitAsync(cancellationToken);
        var candidates = servers
            .Where(server => !string.IsNullOrWhiteSpace(server.Host) && !string.IsNullOrWhiteSpace(server.VHost))
            .Where(server => server.AllowedAppIds.Length == 0 || server.AllowedAppIds.Contains(NecesseAppId))
            .OrderBy(server => server.WeightedLoad)
            .ToList();

        if (candidates.Count == 0)
            throw new InvalidOperationException("Steam did not return an available content server for Necesse.");

        using var cdn = new Client(steamClient);
        var authTokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        async Task<string?> GetAuthTokenAsync(Server server)
        {
            var host = server.Host!;
            if (authTokens.TryGetValue(host, out var cached))
                return cached;

            var auth = await content.GetCDNAuthToken(NecesseAppId, LinuxDepotId, host)
                .WaitAsync(cancellationToken);
            if (auth.Result != EResult.OK || string.IsNullOrEmpty(auth.Token))
                return null;

            authTokens[host] = auth.Token;
            return auth.Token;
        }

        DepotManifest? manifest = null;
        Exception? lastServerError = null;

        foreach (var server in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                status?.Invoke("Requesting the depot manifest from Steam…");
                var authToken = await GetAuthTokenAsync(server);
                if (authToken is null)
                    continue;

                var requestCode = await content.GetManifestRequestCode(
                    LinuxDepotId,
                    NecesseAppId,
                    manifestId,
                    "public"
                ).WaitAsync(cancellationToken);

                manifest = await cdn.DownloadManifestAsync(
                    LinuxDepotId,
                    manifestId,
                    requestCode,
                    server,
                    depotKeyResult.DepotKey,
                    cdnAuthToken: authToken
                ).WaitAsync(cancellationToken);

                break;
            }
            catch (System.OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                lastServerError = exception;
            }
        }

        if (manifest?.Files is null)
            throw new InvalidOperationException(
                "Could not retrieve the Necesse depot manifest from available Steam servers.",
                lastServerError
            );

        Directory.CreateDirectory(installDirectory);
        var root = Path.GetFullPath(installDirectory);
        var rootPrefix = root.EndsWith(Path.DirectorySeparatorChar)
            ? root
            : root + Path.DirectorySeparatorChar;

        var totalBytes = checked((long)manifest.TotalUncompressedSize);
        var completedBytes = 0L;
        var completedFiles = 0;
        var totalFiles = manifest.Files.Count;

        long existingBytes = 0;
        foreach (var existingFile in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var length = new FileInfo(existingFile).Length;
            existingBytes = long.MaxValue - existingBytes < length
                ? long.MaxValue
                : existingBytes + length;
        }

        var stat = new Android.OS.StatFs(root);
        var requiredBytes = checked(totalBytes + 128L * 1024L * 1024L);
        var availableWithExisting = stat.AvailableBytes > long.MaxValue - existingBytes
            ? long.MaxValue
            : stat.AvailableBytes + existingBytes;
        if (availableWithExisting < requiredBytes)
            throw new IOException(
                "Not enough free space. The Linux depot needs about " +
                FormatBytes(requiredBytes) + " including working space."
            );

        foreach (var file in manifest.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!string.IsNullOrEmpty(file.LinkTarget))
            {
                completedFiles++;
                continue;
            }

            var relative = file.FileName.Replace('\\', '/');
            if (string.IsNullOrWhiteSpace(relative) ||
                relative.StartsWith('/') ||
                Path.IsPathRooted(relative) ||
                relative.Split('/').Any(segment => segment is ".." or "." or ""))
                throw new InvalidDataException("Steam manifest contains an unsafe file path.");

            var destination = Path.GetFullPath(
                Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar))
            );
            if (!destination.StartsWith(rootPrefix, StringComparison.Ordinal))
                throw new InvalidDataException("Steam manifest path escaped the install directory.");

            var directory = Path.GetDirectoryName(destination)
                ?? throw new InvalidDataException("Invalid file destination.");
            Directory.CreateDirectory(directory);

            var expectedLength = checked((long)file.TotalSize);
            if (File.Exists(destination) &&
                new FileInfo(destination).Length == expectedLength &&
                file.FileHash is { Length: > 0 })
            {
                await using var existing = File.OpenRead(destination);
                var existingHash = await SHA1.HashDataAsync(existing, cancellationToken);
                if (CryptographicOperations.FixedTimeEquals(existingHash, file.FileHash))
                {
                    completedBytes += expectedLength;
                    completedFiles++;
                    progress?.Report(new DepotDownloadProgress(
                        completedBytes, totalBytes, completedFiles, totalFiles, relative
                    ));
                    continue;
                }
            }

            var temporary = destination + ".necesse-part";
            var statePath = temporary + ".chunks";
            try
            {
                var completedChunks = new HashSet<int>();
                if (File.Exists(temporary) &&
                    File.Exists(statePath) &&
                    new FileInfo(temporary).Length == expectedLength)
                {
                    foreach (var line in await File.ReadAllLinesAsync(statePath, cancellationToken))
                    {
                        if (int.TryParse(line, out var index) && index >= 0 && index < file.Chunks.Count)
                            completedChunks.Add(index);
                    }
                }
                else
                {
                    if (File.Exists(temporary)) File.Delete(temporary);
                    if (File.Exists(statePath)) File.Delete(statePath);
                }

                await using (var output = new FileStream(
                    temporary,
                    FileMode.OpenOrCreate,
                    FileAccess.ReadWrite,
                    FileShare.None,
                    64 * 1024,
                    FileOptions.Asynchronous | FileOptions.RandomAccess))
                {
                    output.SetLength(expectedLength);

                    for (var chunkIndex = 0; chunkIndex < file.Chunks.Count; chunkIndex++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var chunk = file.Chunks[chunkIndex];

                        if (completedChunks.Contains(chunkIndex))
                        {
                            completedBytes += checked((long)chunk.UncompressedLength);
                            continue;
                        }

                        var buffer = new byte[checked((int)chunk.UncompressedLength)];
                        var downloaded = false;
                        Exception? lastChunkError = null;
                        var written = 0;

                        foreach (var server in candidates)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            try
                            {
                                var authToken = await GetAuthTokenAsync(server);
                                if (authToken is null)
                                    continue;

                                written = await cdn.DownloadDepotChunkAsync(
                                    LinuxDepotId,
                                    chunk,
                                    server,
                                    buffer,
                                    depotKeyResult.DepotKey,
                                    cdnAuthToken: authToken
                                ).WaitAsync(cancellationToken);

                                downloaded = true;
                                break;
                            }
                            catch (System.OperationCanceledException)
                            {
                                throw;
                            }
                            catch (Exception exception)
                            {
                                lastChunkError = exception;
                            }
                        }

                        if (!downloaded)
                            throw new IOException(
                                "Steam CDN could not provide a required depot chunk.",
                                lastChunkError
                            );

                        output.Seek(checked((long)chunk.Offset), SeekOrigin.Begin);
                        await output.WriteAsync(buffer.AsMemory(0, written), cancellationToken);
                        await output.FlushAsync(cancellationToken);
                        await File.AppendAllTextAsync(
                            statePath,
                            chunkIndex + Environment.NewLine,
                            cancellationToken
                        );

                        completedChunks.Add(chunkIndex);
                        completedBytes += written;
                        progress?.Report(new DepotDownloadProgress(
                            completedBytes, totalBytes, completedFiles, totalFiles, relative
                        ));
                    }

                    await output.FlushAsync(cancellationToken);
                }

                if (file.FileHash is { Length: > 0 })
                {
                    await using var verifyStream = File.OpenRead(temporary);
                    var actualHash = await SHA1.HashDataAsync(verifyStream, cancellationToken);
                    if (!CryptographicOperations.FixedTimeEquals(actualHash, file.FileHash))
                        throw new InvalidDataException("File verification failed for " + relative + ".");
                }

                File.Move(temporary, destination, true);
                if (File.Exists(statePath)) File.Delete(statePath);
                completedFiles++;
                progress?.Report(new DepotDownloadProgress(
                    completedBytes, totalBytes, completedFiles, totalFiles, relative
                ));
            }
            catch (System.OperationCanceledException)
            {
                // Keep the verified chunk map and partial file for the next attempt.
                throw;
            }
            catch
            {
                if (File.Exists(temporary)) File.Delete(temporary);
                if (File.Exists(statePath)) File.Delete(statePath);
                throw;
            }
        }

        return new DepotDownloadResult(
            root,
            buildId,
            manifestId,
            totalBytes,
            completedFiles
        );
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes >= 1_073_741_824L)
            return (bytes / 1_073_741_824d).ToString("0.0") + " GB";
        return (bytes / 1_048_576d).ToString("0") + " MB";
    }
}
