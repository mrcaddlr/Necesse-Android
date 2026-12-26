# Necesse Android

A client-only Android compatibility and packaging project for running a user's own Steam copy of **Necesse** on Android.

> **Status: foundation and compatibility research.** This repository does not yet contain a playable Android port or a working Steam downloader. The current app can inspect a locally selected game folder.

## Project direction

- No project server or cloud build service.
- Steam sign-in and Steam Guard handled locally on the Android device.
- Game files downloaded directly from Steam's content delivery network after normal account entitlement checks.
- Game package inspection, compatibility work, and build steps performed locally.
- User-owned game files remain on the device and are never uploaded to this repository.
- Generated APKs and diagnostics are retained rather than silently deleted.

## Technical reality

Necesse is a Java game, but that does not make it an Android app automatically. Its Steam Linux build uses a bundled Java runtime and desktop-oriented LWJGL functionality. Android needs a compatible Java runtime plus working Android graphics, window/input, and audio backends. A desktop JAR cannot simply be renamed or wrapped into an APK.

The work is staged: first validate the Steam client library on Android, then prove the runtime and graphics/audio path, then integrate the actual game.

## Steam client

The current candidate is [SteamKit2](https://github.com/SteamRE/SteamKit), whose NuGet package advertises a computed Android target. It is not integrated yet. The first task is a real Android compatibility spike. The app must not show a fake login or download success state.

Steam credentials must stay on-device and be sent only to Steam by the local client implementation. Passwords must not be persisted. Optional session tokens must be protected by Android Keystore. No project backend is required.

See [docs/STEAM_ACQUISITION.md](docs/STEAM_ACQUISITION.md) for the design and security requirements.

## Current features

- Android app shell using Kotlin and Jetpack Compose.
- Local folder picker using Android's Storage Access Framework.
- Recursive inventory of JAR files and native .so libraries.
- JAR manifest and LWJGL module inspection.
- No game files uploaded or bundled.

## Roadmap

1. **Build foundation**: reliable Android CI and retained APK artifacts.
2. **Steam client proof**: build and exercise SteamKit2 on Android.
3. **Local Steam flow**: authentication, Steam Guard, ownership check, depot metadata, resumable downloads, and manifest verification.
4. **Package inspection**: exact Necesse version and native dependency inventory.
5. **Runtime proof**: Android Java runtime and minimal LWJGL graphics/audio compatibility.
6. **Game integration**: launch the user-owned Necesse build with Android-compatible platform services.
7. **Polish**: touch/controller input, lifecycle, saves, performance settings, signing, and update handling.

## Development

The Android application is in app/. It uses Kotlin, Jetpack Compose, and Gradle. GitHub Actions builds the debug APK on pushes and pull requests to main.

## References

- [Necesse on Steam](https://store.steampowered.com/app/1169040/Necesse/)
- [Necesse modding documentation](https://necessewiki.com/Modding)
- [SteamDB Necesse configuration](https://steamdb.info/app/1169040/config/)
- [SteamKit2](https://github.com/SteamRE/SteamKit)
- [PojavLauncher](https://github.com/PojavLauncherTeam/PojavLauncher)

## License

Project source licensing will be finalized after the compatibility implementation and dependency licenses are reviewed. This repository does not grant rights to Necesse or its assets.
