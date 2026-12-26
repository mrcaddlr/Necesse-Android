# Necesse Android

A client-only Android compatibility and packaging project for running a user's own Steam copy of **Necesse** on Android.

> **Status: active engineering.** The Kotlin app can inspect a locally selected game folder. A separate .NET Android probe is being built to validate SteamKit's networking runtime. Neither is a playable game port yet.

## Project direction

- No project server, credential relay, or cloud build service.
- Steam sign-in and Steam Guard handled locally on the Android device.
- Game files downloaded directly from Steam after normal account entitlement checks.
- Package inspection, compatibility work, and build steps performed locally.
- User-owned game files remain on the device and are never uploaded to this repository.
- Generated APKs and diagnostics are retained rather than silently deleted.

## Technical reality

Necesse is a Java game, but that does not make it an Android app automatically. Its Steam Linux build uses a bundled Java runtime and desktop-oriented LWJGL functionality. Android needs a compatible Java runtime plus working Android graphics, window/input, and audio backends. A desktop JAR cannot simply be renamed or wrapped into an APK.

The work is staged: validate SteamKit on Android, prove the Java/LWJGL runtime and graphics/audio path, then integrate the actual game.

## Steam client

[SteamKit](https://github.com/SteamRE/SteamKit) is a .NET library and currently requires the .NET 10 runtime. It cannot be called directly from the Kotlin app as an ordinary Gradle dependency. The repository therefore includes a separate `steam-probe/` .NET for Android app that tests an actual connection to Steam without logging in or asking for credentials.

The probe is a compatibility test, not the final product UI. Once it is verified on a physical Android device, the app's architecture can be consolidated around the proven in-process integration path. No project backend is part of the design.

Steam credentials must stay on-device and be sent only to Steam by the local client implementation. Passwords must not be persisted. Optional session tokens must be protected by Android Keystore. No credentials or game files are sent to GitHub Actions.

See [docs/STEAM_ACQUISITION.md](docs/STEAM_ACQUISITION.md) and [docs/STEAM_CLIENT_RESEARCH.md](docs/STEAM_CLIENT_RESEARCH.md).

## Current features

- Kotlin / Jetpack Compose Android app shell.
- Local folder picker using Android's Storage Access Framework.
- Recursive inventory of JAR files and native .so libraries.
- JAR manifest and LWJGL module inspection.
- Full relative paths to distinguish duplicate filenames and identify ABI folders.
- Bounded directory and archive scanning with unit tests.
- Separate .NET 10 Android SteamKit connection probe.
- No game files uploaded or bundled.

## Build outputs

GitHub Actions builds and retains:
- `necesse-android-debug`: the Kotlin app APK.
- `steamkit-android-probe`: the separate SteamKit runtime probe APK.

The probe APK is temporary engineering tooling. It is not the finished Necesse app.

## Roadmap

1. **Build foundation**: Android CI, inspector tests, and retained APK artifacts.
2. **Steam client proof**: build the .NET Android probe and verify a Steam CM connection on a physical device.
3. **Local Steam flow**: authentication, Steam Guard, ownership check, depot metadata, resumable downloads, and manifest verification.
4. **Package inspection**: exact Necesse version and native dependency inventory.
5. **Runtime proof**: Android Java runtime and minimal LWJGL graphics/audio compatibility.
6. **Game integration**: launch the user-owned Necesse build with Android-compatible platform services.
7. **Polish**: touch/controller input, lifecycle, saves, performance settings, signing, and update handling.

## Development

The Kotlin application is in `app/`. The SteamKit Android compatibility probe is in `steam-probe/`. GitHub Actions builds both on pushes and pull requests to `main`.

## References

- [Necesse on Steam](https://store.steampowered.com/app/1169040/Necesse/)
- [Necesse modding documentation](https://necessewiki.com/Modding)
- [SteamDB Necesse configuration](https://steamdb.info/app/1169040/config/)
- [SteamKit](https://github.com/SteamRE/SteamKit)
- [SteamKit NuGet package](https://www.nuget.org/packages/SteamKit2/)
- [PojavLauncher](https://github.com/PojavLauncherTeam/PojavLauncher)

## License

Project source licensing will be finalized after the compatibility implementation and dependency licenses are reviewed. SteamKit is LGPL-2.1-only; see its upstream repository for license terms. This repository does not grant rights to Necesse or its assets.
