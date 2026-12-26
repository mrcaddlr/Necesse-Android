# Steam acquisition design

## Required product behavior

Necesse-Android is a client-only app. There is no project backend, no credential relay, and no cloud build service. Steam authentication, entitlement checks, depot metadata, content downloads, package verification, and Android compatibility work must run on the user's device.

The intended flow is:

1. The user enters their Steam account details in the app's Steam sign-in screen, or uses a supported Steam QR/device confirmation flow.
2. The Steam client implementation communicates directly with Steam.
3. Steam Guard challenges are completed by the user.
4. The client checks that the account is entitled to Necesse and obtains the required depot metadata and decryption material through the normal Steam protocol.
5. Game files are downloaded directly from Steam's content delivery network to app-managed storage.
6. The app verifies downloaded files against Steam depot manifests, inspects the package, and starts the Android compatibility/build pipeline.

No server is involved at any stage.

## Candidate implementation

[SteamKit2](https://github.com/SteamRE/SteamKit) is an established open-source Steam network library. Its NuGet package advertises a computed Android target, and its source includes authentication and content client components. This makes it a stronger initial candidate than implementing Steam's private protocols from scratch.

Before adopting it, the project must prove all of the following in a small Android-only spike:

- The library and its transitive dependencies actually build and run on the target Android runtime.
- Username/password authentication and Steam Guard challenge handling work without forwarding credentials outside the device.
- Refresh tokens can be stored using Android Keystore-backed encryption and cleared by the user.
- App ownership, depot manifests, depot keys, chunk downloads, decryption, decompression, and manifest verification work for Necesse.
- Downloads can resume safely after process death, low storage, or network interruption.

The library is LGPL-2.1. Any integration must preserve its license obligations and keep its source notices.

## Credential and session rules

- Credentials are entered only into the local app and sent only to Steam's authentication endpoints by the client library.
- Never send passwords, Steam Guard codes, refresh tokens, depot keys, or Steam configuration to our own services, GitHub Actions, analytics, logs, or crash reports.
- Do not persist the account password. Keep it transient in memory and clear references after authentication.
- Persist a refresh token only when the user explicitly chooses to stay signed in. Protect it with Android Keystore-backed encryption and provide a sign-out / clear-session action.
- Never log authentication payloads or CDN authorization headers.
- Never bypass Steam entitlement checks, DRM, or client restrictions.
- Never bundle or redistribute Necesse game files, proprietary assets, or a prebuilt game APK.

## Current implementation status

The Android app does not yet contain Steam authentication or depot downloading. The current package inspector only imports and scans a folder selected by the user. The next implementation milestone is a proof-of-compatibility build for SteamKit2 on Android, followed by a local authentication and depot-download vertical slice. The candidate library's Android target metadata is not proof that its Steam networking stack works on Android, so the app must not present a fake working login or download button before that test passes.

## References

- [SteamKit2 repository and license](https://github.com/SteamRE/SteamKit)
- [SteamKit2 NuGet package and target frameworks](https://www.nuget.org/packages/SteamKit2/)
- [Steamworks: User Authentication and Ownership](https://partner.steamgames.com/doc/features/auth)
