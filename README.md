# Necesse Android

A client-only Android compatibility project for running a user's own Steam copy of **Necesse** on Android.

> **Status: early implementation.** The repository contains a Kotlin package inspector and a .NET Android Steam client prototype. The Steam prototype includes QR and local credential sign-in, Steam Guard prompts, a Necesse ownership check, and a direct Linux-depot download pipeline. It also includes an OpenGL ES compatibility probe. The newest changes still need a clean CI build and physical-device testing. This is not a playable port yet.

## Project direction

- No project server, credential relay, or cloud build service.
- Steam authentication and Steam network traffic run locally on the Android device.
- Users can sign in with Steam QR approval or enter their account credentials locally.
- Steam passwords are encrypted by SteamKit using Steam's returned RSA public key before the authentication request is sent directly to Steam.
- Passwords and verification codes are never written to project services, logs, or persistent storage.
- Refresh tokens and depot keys are not persisted by this prototype.
- Game files download directly from Steam after normal account entitlement checks.
- Downloaded files stay in app-private storage and are never uploaded to this repository.

## Current implementation

### Kotlin package inspector

- Jetpack Compose Android app shell.
- Local folder picker using Android's Storage Access Framework.
- Recursive inventory of JAR files and native .so libraries.
- JAR manifest and LWJGL module inspection.
- Full relative paths to distinguish duplicate filenames and identify ABI folders.
- Bounded directory and archive scanning with unit tests.

### .NET Android Steam client prototype

- SteamKit2 3.5.0 and .NET 10 for Android.
- QR sign-in using Steam Mobile.
- Local username/password sign-in using SteamKit's RSA-encrypted authentication flow.
- Steam Guard authenticator and email-code prompts.
- Transient credential handling with no password persistence.
- Steam ownership-ticket check for Necesse AppID 1169040.
- Dynamic PICS lookup of the public Linux depot manifest.
- Depot decryption key request through the authenticated Steam session.
- Steam CDN manifest and chunk downloads for Linux depot 1169045.
- Per-file SHA-1 verification before completed files are moved into place.
- Free-space check, progress reporting, and cancellation.
- OpenGL ES 2.0 context probe reporting GPU vendor, renderer, and version.

The downloader currently restarts an interrupted file rather than resuming individual chunks. It downloads the Linux depot as supplied by Steam, not a prebuilt Android game package.

## Technical reality

Necesse is a Java game, but that does not make it an Android app automatically. Its Steam Linux build uses a bundled Java runtime and desktop-oriented LWJGL functionality. Android needs a compatible Java runtime plus working Android graphics, window/input, and audio backends. A desktop JAR cannot simply be renamed or wrapped into an APK.

The remaining work is to consolidate the Steam client into the main app, validate the downloader and graphics probe on a physical device, then integrate a mobile Java runtime and Android-compatible LWJGL backend before attempting to launch the game.

## Build outputs

GitHub Actions builds and retains:
- `necesse-android-debug`: Kotlin package-inspector APK.
- `steamkit-android-probe`: .NET Android Steam client prototype APK.

The .NET APK is the current Steam integration prototype. It is not the finished game launcher.

## Development

The Kotlin application is in `app/`. The .NET Android Steam client is in `steam-probe/`. GitHub Actions builds both on pushes and pull requests to `main`.

## References

- [Necesse on Steam](https://store.steampowered.com/app/1169040/Necesse/)
- [SteamDB Linux depot 1169045](https://steamdb.info/depot/1169045/)
- [SteamKit](https://github.com/SteamRE/SteamKit)
- [SteamKit QR authentication sample](https://github.com/SteamRE/SteamKit/tree/master/Samples/001_AuthenticationWithQrCode)
- [MojoLauncher](https://github.com/MojoLauncher/MojoLauncher)
- [Amethyst Android](https://github.com/AngelAuraMC/Amethyst-Android)
- [LWJGL-Pojav](https://github.com/FCL-Team/LWJGL-Pojav)

## License

Project source licensing will be finalized after the compatibility implementation and dependency licenses are reviewed. SteamKit is LGPL-2.1-only and QRCoder is MIT. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). This repository does not grant rights to Necesse or its assets.
