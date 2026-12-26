# Steam acquisition design

## Product behavior

Necesse-Android is a client-only app. There is no project backend, credential relay, or cloud build service. Steam authentication, entitlement checks, depot metadata, content downloads, package verification, and compatibility work run on the user's device.

The intended flow is:

1. The user connects to Steam using the QR approval flow.
2. Steam Mobile approves the session. The app never requests the account password or Steam Guard codes.
3. The local SteamKit client checks the Necesse entitlement.
4. Steam product metadata supplies the current public Linux depot manifest.
5. The client requests the depot key and downloads directly from Steam's content delivery network.
6. SteamKit processes and validates downloaded chunks. The app verifies each completed file's SHA-1 hash.
7. The files remain in app-private storage for package inspection and future Android runtime integration.

No project server is involved.

## Steam client implementation

The .NET Android prototype uses [SteamKit](https://github.com/SteamRE/SteamKit) 3.5.0 on .NET 10. SteamKit is LGPL-2.1-only. The Kotlin app does not link SteamKit directly; consolidation into one APK remains future work.

### Authentication

- Uses SteamKit's QR authentication session.
- Steam Mobile handles approval and Steam Guard.
- The app does not request or store a password.
- The refresh token is passed directly to SteamKit's login call and is not persisted.
- Sign-out disconnects the Steam client and clears local references.

### Necesse identifiers

- App ID: 1169040
- Linux client depot: 1169045

The Linux depot is resolved from current Steam product metadata. Manifest IDs are not hardcoded because Steam updates them.

## Download implementation

The prototype:
- requests a Steam ownership ticket before downloading;
- requests PICS app metadata and resolves the public manifest for depot 1169045;
- requests the depot decryption key;
- discovers SteamPipe content servers and obtains a CDN auth token;
- downloads and decrypts the depot manifest;
- downloads depot chunks with SteamKit's CDN client;
- writes files to temporary paths;
- verifies whole-file SHA-1 hashes;
- moves verified files into app-private storage.

The downloader checks available storage before starting and supports cancellation. It currently downloads sequentially. Interrupted partial files are discarded rather than resumed, and symlink entries are skipped. Resume support, parallel chunk downloads, and physical-device verification are still outstanding.

The full Linux depot includes desktop runtime and native files that cannot simply run on Android. The downloader is an acquisition stage, not an Android recompilation or playable game port.

## Credential and session rules

- No password entry field.
- No Steam Guard code entry field.
- Authentication traffic goes directly from the device to Steam.
- Do not persist refresh tokens or depot keys.
- Never log authentication payloads, refresh tokens, depot keys, or CDN authorization headers.
- Do not upload game files to GitHub Actions or any other service.
- Do not bypass Steam entitlement checks or restrictions.
- Never bundle or redistribute Necesse game files or proprietary assets.

## Current status

The QR sign-in and depot downloader are implemented in the .NET Android prototype. The Kotlin package inspector remains separate. The new implementation still needs a clean CI build and physical-device verification. It is not yet a complete Android port.

## References

- [SteamKit repository and license](https://github.com/SteamRE/SteamKit)
- [SteamKit QR authentication sample](https://github.com/SteamRE/SteamKit/tree/master/Samples/001_AuthenticationWithQrCode)
- [SteamKit CDN client](https://github.com/SteamRE/SteamKit/blob/master/SteamKit2/SteamKit2/Steam/CDN/Client.cs)
- [SteamKit SteamContent handler](https://github.com/SteamRE/SteamKit/blob/master/SteamKit2/SteamKit2/Steam/Handlers/SteamContent/SteamContent.cs)
- [SteamRE DepotDownloader](https://github.com/SteamRE/DepotDownloader)
- [SteamDB Linux depot](https://steamdb.info/depot/1169045/)
