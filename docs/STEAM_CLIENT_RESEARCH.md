# Steam client implementation research

## Architecture decision

The existing Kotlin/Jetpack Compose app cannot reference SteamKit2 as a Gradle dependency. SteamKit2 is a .NET library and its current runtime requires .NET 10 or higher.

The repository therefore contains a separate .NET 10 Android application under `steam-probe/`. This is an engineering prototype for the Steam integration. The Kotlin inspector remains a separate app for now; consolidation into one APK is still required.

## Implemented Steam flow

The .NET Android prototype now contains:

1. SteamKit connection management and callback processing.
2. QR-based authentication using Steam's supported authentication session.
3. QR rendering in a JavaScript-disabled, file-access-disabled local WebView.
4. In-memory Steam session use only. The password is never requested. Steam Guard approval happens in Steam Mobile. The refresh token is passed directly to SteamKit for login and is not persisted by the prototype.
5. A Steam ownership-ticket request for Necesse AppID 1169040.
6. Public Linux depot metadata lookup using PICS.
7. A direct Steam CDN download path for Linux depot 1169045.
8. File hash verification before moving completed files into the install directory.

The QR implementation follows the maintained SteamKit authentication sample. The downloader uses SteamKit's own SteamContent and CDN client APIs rather than copying DepotDownloader source code.

## Download path

The downloader resolves the current public manifest dynamically from authenticated Steam product metadata. It does not hardcode a manifest ID, because public manifests change as the game updates.

The current flow is:

- Verify the user is signed in and Steam issues an ownership ticket.
- Request PICS access tokens and product metadata for AppID 1169040.
- Resolve the public manifest for Linux depot 1169045.
- Request the depot decryption key through SteamKit.
- Discover content servers and request a CDN authorization token.
- Download and decrypt the depot manifest.
- Download each chunk through SteamKit's CDN client.
- Write each file to a temporary path, verify its SHA-1 file hash, then atomically move it into the app-private install directory.

SteamKit validates downloaded chunk lengths and processes/decompresses chunks when the depot key is supplied. The application performs an additional whole-file SHA-1 check before marking each file complete.

### Current limitations

- Downloads are sequential, not parallel.
- Cancellation removes the current incomplete file. Per-chunk resume is not implemented yet.
- Symlink entries are skipped.
- The prototype downloads the complete Linux depot, including files that will not be usable on Android.
- CI compilation does not prove Steam login or CDN downloads work on a physical device.
- The Steam client is not yet consolidated with the Kotlin package inspector.

## Compatibility gate

The Steam client prototype must pass CI and then be exercised on a physical Android device. Test cases include:

- Steam CM connection and QR challenge refresh.
- Steam Mobile approval and successful login.
- Account without Necesse ownership.
- Owned account and successful ownership-ticket request.
- Dynamic Linux depot manifest lookup.
- CDN server authorization, manifest retrieval, chunk downloads, and file hash verification.
- Cancellation, low-storage handling, and network interruption.

## Runtime research

Necesse is a Java game distributed for Windows, macOS, and Linux. Its Linux Steam depot includes a bundled runtime and desktop-oriented native libraries. The actual Android port requires a compatible Java runtime and replacements for the desktop graphics, window, audio, and input APIs.

[PojavLauncher](https://github.com/PojavLauncherTeam/PojavLauncher) and [LWJGL-Pojav](https://github.com/FCL-Team/LWJGL-Pojav) are useful architectural references. Their components are not assumed to be drop-in replacements. The exact LWJGL calls and native dependencies in the Necesse build must be inventoried first.

## Security requirements

- No backend, credential relay, or cloud account session.
- Never request or persist the Steam password.
- Never log Steam Guard codes, refresh tokens, depot keys, or CDN authorization headers.
- Keep refresh tokens and depot keys in memory only until secure persistence is implemented and explicitly opted into.
- Never upload user game files.
- Do not bypass Steam entitlement checks or restrictions.
- Do not bundle or redistribute Necesse game files or proprietary assets.
- Preserve SteamKit's LGPL-2.1-only license obligations.

## References

- [SteamKit repository](https://github.com/SteamRE/SteamKit)
- [SteamKit QR authentication sample](https://github.com/SteamRE/SteamKit/tree/master/Samples/001_AuthenticationWithQrCode)
- [SteamKit CDN client](https://github.com/SteamRE/SteamKit/blob/master/SteamKit2/SteamKit2/Steam/CDN/Client.cs)
- [SteamKit SteamContent handler](https://github.com/SteamRE/SteamKit/blob/master/SteamKit2/SteamKit2/Steam/Handlers/SteamContent/SteamContent.cs)
- [SteamRE DepotDownloader](https://github.com/SteamRE/DepotDownloader) — architectural reference only; no GPL source is copied into this project.
- [SteamDB Linux depot](https://steamdb.info/depot/1169045/)
- [PojavLauncher](https://github.com/PojavLauncherTeam/PojavLauncher)
