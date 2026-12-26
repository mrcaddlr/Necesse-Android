# Necesse Android

A client-only Android compatibility project for running a user's own Steam copy of **Necesse** on Android.

> **Status: early implementation.** The repository contains a Kotlin package inspector and a .NET Android Steam/runtime prototype. The prototype includes QR and local credential sign-in, Steam Guard prompts, ownership verification, direct Linux-depot downloads, a Java 17 runtime installer, and native JVM/OpenGL compatibility probes. The newest runtime changes still need a clean CI build and physical-device testing. This is not a playable port yet.

## Project direction

- No project server, credential relay, or cloud build service.
- Steam authentication and Steam network traffic run locally on the Android device.
- Users can sign in with Steam QR approval or enter their account credentials locally.
- Passwords are encrypted by SteamKit and sent directly to Steam. Passwords and verification codes are never written to project services, logs, or persistent storage.
- Refresh tokens and depot keys are not persisted by this prototype.
- Game files download directly from Steam after normal account entitlement checks.
- Downloaded files stay in app-private storage and are never uploaded to this repository.
- The Java runtime is downloaded directly from its open-source upstream release, verified by SHA-256, and installed locally.

## Current implementation

### Kotlin package inspector

- Jetpack Compose Android app shell.
- Local folder picker using Android's Storage Access Framework.
- Recursive inventory of JAR files and native .so libraries.
- JAR manifest and LWJGL module inspection.
- Full relative paths to distinguish duplicate filenames and identify ABI folders.
- Bounded directory and archive scanning with unit tests.

### .NET Android Steam and runtime prototype

- SteamKit2 3.5.0 and .NET 10 for Android.
- QR sign-in using Steam Mobile.
- Local username/password sign-in using SteamKit's RSA-encrypted authentication flow.
- Steam Guard authenticator and email-code prompts.
- Transient credential handling with no password persistence.
- Steam ownership-ticket check for Necesse AppID 1169040.
- Dynamic PICS lookup of the public Linux depot manifest.
- Depot decryption key request through the authenticated Steam session.
- Steam CDN manifest and chunk downloads for Linux depot 1169045.
- Per-file SHA-1 verification, CDN failover, per-chunk resume, and cancellation.
- Free-space checks and download progress.
- Java 17 runtime installer from MojoLauncher's public upstream release, with SHA-256 verification and ABI detection.
- Native JNI bridge that attempts to load libjvm.so and run a tiny Java 17 smoke-test class.
- OpenGL ES 2.0 context probe reporting GPU vendor, renderer, and version.

The Java VM smoke test is a proof of runtime startup only. The Android GLFW surface bridge, LWJGL backend, audio integration, and actual Necesse launch are still outstanding.

## Technical reality

Necesse is a Java game, but that does not make it an Android app automatically. Its Steam Linux build uses a bundled Java runtime and desktop-oriented LWJGL functionality. Android needs a compatible Java runtime plus working Android graphics, window/input, and audio backends. A desktop JAR cannot simply be renamed or wrapped into an APK.

The remaining work is to consolidate the Steam client and package inspector, verify the Steam and Java runtime flows on a physical device, integrate Android GLFW/LWJGL and audio, and then address game-specific compatibility.

## Build outputs

GitHub Actions builds and retains:
- necesse-android-debug: Kotlin package-inspector APK.
- steamkit-android-probe: .NET Android Steam/runtime prototype APK.

The .NET APK is the current integration prototype. It is not the finished game launcher.

## Development

The Kotlin application is in app/. The .NET Android Steam/runtime prototype is in steam-probe/. GitHub Actions builds both on pushes and pull requests to main.

## References

- [Necesse on Steam](https://store.steampowered.com/app/1169040/Necesse/)
- [SteamDB Linux depot 1169045](https://steamdb.info/depot/1169045/)
- [SteamKit](https://github.com/SteamRE/SteamKit)
- [MojoLauncher Android OpenJDK builds](https://github.com/MojoLauncher/android-openjdk-build-multiarch/releases/tag/rolling)
- [MojoLauncher](https://github.com/MojoLauncher/MojoLauncher)
- [Amethyst Android](https://github.com/AngelAuraMC/Amethyst-Android)
- [LWJGL-Pojav](https://github.com/FCL-Team/LWJGL-Pojav)

## License

Project source licensing will be finalized after the compatibility implementation and dependency licenses are reviewed. SteamKit is LGPL-2.1-only, QRCoder is MIT, and the optional OpenJDK runtime package is GPLv2 with the Classpath Exception. See THIRD_PARTY_NOTICES.md. This repository does not grant rights to Necesse or its assets.
