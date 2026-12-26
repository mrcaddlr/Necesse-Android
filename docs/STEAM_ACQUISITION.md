# Steam acquisition design

## Required product behavior

Necesse-Android is a client-only app. There is no project backend, credential relay, or cloud build service. Steam authentication, entitlement checks, depot metadata, content downloads, package verification, and Android compatibility work must run on the user's device.

The intended flow is:

1. The user signs in through Steam's supported authentication flow in the app.
2. The local Steam client communicates directly with Steam.
3. Steam Guard challenges are completed by the user.
4. The client checks that the account is entitled to Necesse and obtains depot metadata and decryption material through normal Steam protocols.
5. Game files are downloaded directly from Steam's content delivery network to app-managed storage.
6. The app verifies downloaded files against Steam depot manifests, inspects the package, and starts the Android compatibility/build pipeline.

No project server is involved at any stage.

## Steam client implementation

[SteamKit](https://github.com/SteamRE/SteamKit) is the leading candidate because it implements Steam authentication and content APIs. It is a .NET library, not a Kotlin/Java library, and the current upstream repository requires the .NET 10 runtime. Its license is LGPL-2.1-only.

The separate `steam-probe/` project is a .NET 10 Android app that attempts a real Steam CM connection without signing in. This is an isolated runtime test, not the final app. CI builds it as a separate APK artifact.

The NuGet package's computed Android compatibility label alone is not proof that SteamKit works on Android. A successful CI build is also not proof of network compatibility. The probe must connect successfully on a physical Android device before the Steam login UI or downloader is implemented.

## Integration decision gate

After the probe works on-device, consolidate the app around an in-process .NET for Android integration. Do not add a separate remote service or credential relay. Avoid maintaining two independently installed apps as a permanent design.

## Credential and session rules

- Credentials are entered only into the local app and sent only to Steam's authentication endpoints by the client library.
- Never send passwords, Steam Guard codes, refresh tokens, depot keys, or Steam configuration to a project server, GitHub Actions, analytics, logs, or crash reports.
- Do not persist the account password. Keep it transient in memory and clear references after authentication.
- Persist a refresh token only when the user explicitly chooses to stay signed in. Protect it with Android Keystore-backed encryption and provide a sign-out / clear-session action.
- Never log authentication payloads or CDN authorization headers.
- Do not bypass Steam entitlement checks or Steam's access restrictions.
- Never bundle or redistribute Necesse game files, proprietary assets, or a prebuilt game APK.

## Download requirements

- Resolve the correct Necesse app and platform depot metadata through Steam.
- Prefer the Linux game depot only where its file layout and native dependencies are useful to the Android runtime.
- Download only files required for the Android port; avoid storing unnecessary platform launchers and duplicate depots.
- Verify depot manifests and each downloaded chunk before marking files complete.
- Support pause, resume, cancellation, low-storage detection, and process-death recovery.
- Keep the source game files in app-managed storage and never upload them.

## Current implementation status

The Kotlin app can inspect a folder selected by the user. It does not yet authenticate with Steam or download depots. The .NET Android SteamKit probe has been added to CI but still requires build verification and a physical-device connection test. No Steam login form or download button is exposed until those checks pass.

## References

- [SteamKit repository and license](https://github.com/SteamRE/SteamKit)
- [SteamKit2 NuGet package](https://www.nuget.org/packages/SteamKit2/)
- [SteamKit authentication samples](https://github.com/SteamRE/SteamKit/tree/master/Samples/000_Authentication)
- [SteamKit QR authentication sample](https://github.com/SteamRE/SteamKit/tree/master/Samples/001_AuthenticationWithQrCode)
- [Steamworks: User Authentication and Ownership](https://partner.steamgames.com/doc/features/auth)
