# Steam client implementation research

## Architecture decision

The existing Kotlin/Jetpack Compose app cannot reference SteamKit2 as a Gradle dependency. SteamKit2 is a .NET library and its current runtime requires .NET 10 or higher.

The repository therefore contains a separate .NET 10 Android application under `steam-probe/`. This is an engineering prototype for the Steam integration. The Kotlin inspector remains a separate app for now; consolidation into one APK is still required.

## Implemented Steam flow

The .NET Android prototype contains:

1. SteamKit connection management and callback processing.
2. QR authentication using Steam Mobile.
3. Optional local username/password authentication through SteamKit's modern credentials flow.
4. Steam Guard email-code and authenticator-code prompts using an Android `IAuthenticator` implementation.
5. Local sign-in state only. The password is cleared from the UI after the authentication request, is not persisted, and is never logged. SteamKit encrypts the password using the RSA public key returned by Steam before sending the credentials request directly to Steam.
6. A Steam ownership-ticket request for Necesse AppID 1169040.
7. Public Linux depot metadata lookup using PICS.
8. A direct Steam CDN download path for Linux depot 1169045.
9. File hash verification before moving completed files into the install directory.
10. An OpenGL ES 2.0 context probe that reports the device GPU vendor, renderer, and GL version.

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
- Write each file to a temporary path, verify its SHA-1 file hash, then move it into the app-private install directory.

SteamKit processes and validates downloaded chunks when the depot key is supplied. The application performs an additional whole-file SHA-1 check before marking each file complete.

### Current limitations

- Downloads are sequential, not parallel.
- Cancellation removes the current incomplete file. Per-chunk resume is not implemented yet.
- Symlink entries are skipped.
- The prototype downloads the complete Linux depot, including files that will not be usable on Android.
- CI compilation does not prove Steam login or CDN downloads work on a physical device.
- The Steam client is not yet consolidated with the Kotlin package inspector.

## Graphics and runtime research

The prototype includes a small Android OpenGL ES 2.0 surface test. It reports the device's GL vendor, renderer, and version. This is a basic device capability check, not an LWJGL compatibility test.

For the actual Java runtime and platform bridge, [MojoLauncher](https://github.com/MojoLauncher/MojoLauncher) and [Amethyst Android](https://github.com/AngelAuraMC/Amethyst-Android) are the current Pojav-derived references. The original PojavLauncher repository states that it has been discontinued and points users to Amethyst. [LWJGL-Pojav](https://github.com/FCL-Team/LWJGL-Pojav) documents a modified LWJGL 3.3.3 build for Android/iOS. These projects demonstrate the need for a mobile JRE, native GLFW/windowing integration, graphics translation, and audio support. Their source is not being copied wholesale.

Necesse's exact LWJGL API calls and native dependencies still need to be inventoried from the downloaded depot before choosing which compatibility components are necessary.

## Security requirements

- No backend, credential relay, or cloud account session.
- Passwords are entered only into the local app, encrypted by SteamKit, and sent directly to Steam.
- Never persist the account password.
- Never log Steam Guard codes, refresh tokens, depot keys, or CDN authorization headers.
- Refresh tokens and depot keys remain in memory only.
- Never upload user game files.
- Do not bypass Steam entitlement checks or restrictions.
- Do not bundle or redistribute Necesse game files or proprietary assets.
- Preserve SteamKit's LGPL-2.1-only license obligations.

## References

- [SteamKit repository](https://github.com/SteamRE/SteamKit)
- [SteamKit QR authentication sample](https://github.com/SteamRE/SteamKit/tree/master/Samples/001_AuthenticationWithQrCode)
- [SteamKit credentials authentication implementation](https://github.com/SteamRE/SteamKit/blob/master/SteamKit2/SteamKit2/Steam/Authentication/SteamAuthentication.cs)
- [SteamKit authenticator interface](https://github.com/SteamRE/SteamKit/blob/master/SteamKit2/SteamKit2/Steam/Authentication/IAuthenticator.cs)
- [SteamKit CDN client](https://github.com/SteamRE/SteamKit/blob/master/SteamKit2/SteamKit2/Steam/CDN/Client.cs)
- [SteamKit SteamContent handler](https://github.com/SteamRE/SteamKit/blob/master/SteamKit2/SteamKit2/Steam/Handlers/SteamContent/SteamContent.cs)
- [SteamRE DepotDownloader](https://github.com/SteamRE/DepotDownloader) — architectural reference only; no GPL source is copied into this project.
- [MojoLauncher](https://github.com/MojoLauncher/MojoLauncher)
- [Amethyst Android](https://github.com/AngelAuraMC/Amethyst-Android)
- [LWJGL-Pojav](https://github.com/FCL-Team/LWJGL-Pojav)
