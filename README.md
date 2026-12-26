# Necesse Android

An Android compatibility and packaging project for running a user-owned copy of **Necesse** on Android.

> **Status: research / foundation stage.** This repository does not yet contain a playable Android port. The first milestone is a verified technical path for the game's Java runtime and desktop graphics/audio dependencies. No proprietary Necesse game files are included.

## Project goals

- Let users authenticate with Steam through an official, user-controlled flow and obtain only game content they are entitled to access.
- Inspect the installed Necesse build and its runtime dependencies.
- Reuse the original game logic wherever technically and legally possible.
- Replace desktop-only platform services with Android-compatible implementations.
- Provide touch controls, keyboard/controller input, configurable performance settings, and reliable save handling.
- Produce and retain a signed Android APK and build diagnostics.
- Support repeatable builds and incremental updates.

## Important technical reality

Necesse is a Java game, but that does **not** make it an Android app automatically. The Linux Steam launch configuration runs a bundled Java runtime and launches `Necesse.jar`; the game depends on LWJGL and desktop-oriented native functionality. Android needs a compatible Java runtime plus working Android graphics, window/input, and audio backends. A normal desktop JAR cannot simply be renamed or wrapped into an APK.

The project will use a staged compatibility investigation rather than assume that a complete source recompilation is possible. We will first inventory the exact Steam build and native libraries, identify the LWJGL APIs actually used, and prove the smallest viable Android rendering/audio path.

## Steam and game files

- Never ask users to paste their Steam password into this app or into an issue.
- Do not store Steam credentials in the project.
- Do not bundle, publish, or redistribute Necesse game files, proprietary assets, or a prebuilt game APK.
- Steam authentication and game-content acquisition must use a user-authorized, supported method and respect Steam's terms and entitlement checks.
- The app should support selecting an existing local Steam installation as a fallback if direct Android acquisition is not technically supported.

Steam's Linux depot currently lists `Necesse.jar` and bundled native libraries. The exact manifest and ABI requirements must be detected at build time rather than hardcoded.

## Planned milestones

1. **Repository and build foundation** — Android app shell, CI, architecture notes, diagnostics.
2. **Game package inspection** — safe local import, version detection, JAR/native-library inventory, dependency report.
3. **Runtime proof of concept** — Android Java runtime and a minimal LWJGL compatibility experiment.
4. **Graphics and audio compatibility** — validate a viable backend before attempting full game startup.
5. **Input and lifecycle** — touch mapping, controllers, pause/resume, orientation, storage and saves.
6. **Game integration** — launch a user-provided, entitled Necesse build without redistributing it.
7. **Packaging and updates** — APK signing, artifact retention, incremental game updates and regression checks.

## Development

The Android application is in `app/`. The project uses Kotlin, Jetpack Compose, and Gradle. GitHub Actions runs the Android build on pushes and pull requests to `main`.

See [docs/TECHNICAL_RESEARCH.md](docs/TECHNICAL_RESEARCH.md) for the current investigation and [docs/ROADMAP.md](docs/ROADMAP.md) for acceptance criteria.

## References

- [Necesse on Steam](https://store.steampowered.com/app/1169040/Necesse/)
- [Necesse modding documentation](https://necessewiki.com/Modding)
- [SteamDB Necesse configuration](https://steamdb.info/app/1169040/config/)
- [PortMaster Necesse feasibility suggestion](https://suggestions.portmaster.games/suggestion-details?id=c55fb1a838ad4e10a4291fca609eeb92)

## License

Project source licensing will be finalized after the compatibility implementation and dependency licenses are reviewed. This repository does not grant rights to Necesse or its assets.