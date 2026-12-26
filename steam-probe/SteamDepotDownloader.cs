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
        if (!steamClient.IsConnected)
            throw new InvalidOperationException("Steam is disconnected. Sign in again before downloading.");

        var apps = steamClient.GetHandler<SteamApps>()
            ?? throw new InvalidOperationException("Steam Apps handler is unavailable.");
        var content = steamClient.GetHandler<SteamContent>()
            ?? throw new InvalidOperationException("Steam Content handler is unavailable.");

        status?.Invoke("Checking your Necesse license…");
        var ownership = await apps.GetAppOwnershipTicket(NecesseAppId).WaitAsync(cancellationToken);
        if (ownership.Result != EResult.OK)
            throw new InvalidOperationException("Steam did not confirm ownership of Necesse (" + ownership.Result + ").");

        status?.Invoke("Getting the latest public Linux depot manifest…");
        var tokenResult = await apps.PICSGetAccessTokens(NecesseAppId, null).WaitAsync(cancellationToken);
        var accessToken = tokenResult.AppTokens.TryGetValue(NecesseAppId, out var token) ? token : 0UL;
        var productResult = await apps.PICSGetProductInfo(
            new SteamApps.PICSRequest(NecesseAppId, accessToken),
            null
        ).WaitAsync(cancellationToken);

        var product = productResult.Results
            .SelectMany(result => result.Apps.Values)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("Steam did not return Necesse product metadata.");

        var depotNode = product.KeyValues["depots"][LinuxDepotId.ToString()];
        var manifestText = depotNode["manifests"]["public"].AsString();
        if (!ulong.TryParse(manifestText, out var manifestId) || manifestId == 0)
            throw new InvalidOperationException("Steam did not provide a public manifest for the Linux depot.");

        var branchNode = product.KeyValues["depots"]["branches"]["public"];
        _ = ulong.TryParse(branchNode["buildid"].AsString(), out var buildId);

        status?.Invoke("Requesting the Linux depot decryption key…");
        var depotKeyResult = await apps.GetDepotDecryptionKey(LinuxDepotId, NecesseAppId)
            .WaitAsync(cancellationToken);
        if (depotKeyResult.Result != EResult.OK || depotKeyResult.DepotKey is not { Length: 32 })
            throw new InvalidOperationException("Steam did not provide the Linux depot key (" + depotKeyResult.Result + ").");

        status?.Invoke("Finding a Steam content server…");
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
        DepotManifest? manifest = null;
        Server? selectedServer = null;
        string? selectedAuthToken = null;
        Exception? lastServerError = null;

        foreach (var server in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                status?.Invoke("Connecting to a Steam content server…");
                var auth = await content.GetCDNAuthToken(NecesseAppId, LinuxDepotId, server.Host!)
                    .WaitAsync(cancellationToken);
                if (auth.Result != EResult.OK)
                    throw new InvalidOperationException("CDN authorization failed (" + auth.Result + ").");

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
                    cdnAuthToken: auth.Token
                ).WaitAsync(cancellationToken);

                selectedServer = server;
                selectedAuthToken = auth.Token;
                break;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                lastServerError = exception;
            }
        }

        if (manifest?.Files is null || selectedServer is null)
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

        var stat = new Android.OS.StatFs(root);
        var requiredBytes = checked(totalBytes + 128L * 1024L * 1024L);
        if (stat.AvailableBytes < requiredBytes)
            throw new IOException(
                "Not enough free space. The Linux depot needs about " +
                FormatBytes(requiredBytes) + " including working space."
            );

        using var semaphore = new SemaphoreSlim(3, 3);
        var progressLock = new object();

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

            var temporary = destination + ".necesse-part";
            try
            {
                await using (var output = new FileStream(
                    temporary,
                    FileMode.Create,
                    FileAccess.ReadWrite,
                    FileShare.None,
                    64 * 1024,
                    FileOptions.Asynchronous | FileOptions.SequentialScan))
                {
                    output.SetLength(checked((long)file.TotalSize));

                    foreach (var chunk in file.Chunks)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var capacity = checked((int)chunk.UncompressedLength);
                        var buffer = new byte[capacity];

                        await semaphore.WaitAsync(cancellationToken);
                        try
                        {
                            var written = await cdn.DownloadDepotChunkAsync(
                                LinuxDepotId,
                                chunk,
                                selectedServer,
                                buffer,
                                depotKeyResult.DepotKey,
                                cdnAuthToken: selectedAuthToken
                            ).WaitAsync(cancellationToken);

                            output.Seek(checked((long)chunk.Offset), SeekOrigin.Begin);
                            await output.WriteAsync(buffer.AsMemory(0, written), cancellationToken);

                            lock (progressLock)
                            {
                                completedBytes += written;
                                progress?.Report(new DepotDownloadProgress(
                                    completedBytes,
                                    totalBytes,
                                    completedFiles,
                                    totalFiles,
                                    relative
                                ));
                            }
                        }
                        finally
                        {
                            semaphore.Release();
                        }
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
                completedFiles++;
                progress?.Report(new DepotDownloadProgress(
                    completedBytes,
                    totalBytes,
                    completedFiles,
                    totalFiles,
                    relative
                ));
            }
            catch
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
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
