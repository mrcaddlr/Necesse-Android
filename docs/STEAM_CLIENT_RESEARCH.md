# Steam client implementation research

## Decision

The existing Android application is Kotlin/Jetpack Compose. SteamKit2 is a .NET library, not a Java/Kotlin dependency, so it cannot be called directly from the current app merely by adding a Gradle dependency.

SteamKit's current repository states that its runtime requires .NET 10 or higher. The package is LGPL-2.1-only. See [SteamKit](https://github.com/SteamRE/SteamKit).

## Compatibility spike

The `steam-probe/` project is a separate, deliberately minimal .NET for Android application. It references SteamKit2 3.5.0 and tests a real connection to Steam's CM network without asking for credentials or logging in.

This isolates the key unknown: whether SteamKit's network stack and dependencies work under Android's .NET runtime. It is built independently from the Kotlin app and uploaded as a separate CI artifact. It is not the final product UI and does not yet download game content.

## Integration gate

Do not add a username/password form to the Kotlin app until the implementation path is proven. After the probe works on a physical Android device, choose one coherent integration architecture:

- Replatform the Android app to .NET for Android so SteamKit can run in-process; or
- Build a carefully scoped local IPC bridge if a single-process integration proves impractical.

A project server is not part of either option. All credentials, authentication challenges, tokens, depot metadata, downloads, and file verification remain on the device.

## Authentication and download sequence

SteamKit's maintained samples include modern authentication and QR authentication flows. The eventual sign-in UI must use those flows, support Steam Guard, and never persist the account password. Optional refresh tokens must be protected with Android Keystore-backed encryption.

The download path must use SteamKit's content APIs and normal account entitlements. It must verify depot manifests and downloaded chunks, support interruption/resume, and never upload or redistribute the user's game files.

## Security

- No backend, credential relay, analytics payloads, or crash-report secrets.
- Never log passwords, Steam Guard codes, refresh tokens, depot keys, or CDN authorization headers.
- Do not bypass entitlement checks or Steam restrictions.
- Keep the SteamKit LGPL-2.1 license and notices with any shipped integration.
