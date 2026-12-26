# Steam acquisition design

## What Steam authentication does and does not provide

Steam's official browser-based OpenID flow can identify a user by SteamID. It is an identity/linking mechanism, not a game-content download session. Steamworks documents a separate ownership-check API, but that requires a publisher Web API key associated with the relevant AppID. This community Android project does not have a Necesse publisher key.

SteamCMD is Valve's official command-line client for SteamPipe content operations. Its documented login flow may require the account password and Steam Guard confirmation. That interaction must stay inside the official Steam client/SteamCMD environment controlled by the user.

## Security requirements

- Never display a custom password form that asks for Steam credentials.
- Never send Steam passwords, Steam Guard codes, refresh tokens, or Steam client config files to our servers or GitHub Actions.
- Never place Steam credentials in app preferences, logs, crash reports, or exported diagnostics.
- Never use a shared/cloud Steam account session to download game files.
- Do not attempt to bypass Steam entitlement checks, DRM, or client restrictions.
- Keep all imported game content local to the user's device or their own computer.

## Candidate user flow

1. The Android app explains the available import methods.
2. Preferred path: the user selects an existing Necesse installation from local storage.
3. Optional desktop-assisted path: a companion running on the user's own computer invokes the official Steam client/SteamCMD. The user completes any Steam login and Steam Guard prompt directly in that official tool.
4. The companion transfers the resulting user-owned game folder to the Android device over a user-approved local transfer.
5. Android runs the package inspector and verifies the expected files before any compatibility build begins.

A future Steam sign-in button may use Steam's official OpenID flow for identity display, but it must not imply that OpenID alone can download game content or prove entitlement without an authorized ownership-check mechanism.

## References

- [Steamworks: User Authentication and Ownership](https://partner.steamgames.com/doc/features/auth)
- [Steamworks: Uploading to Steam / SteamPipe and SteamCMD](https://partner.steamgames.com/doc/sdk/uploading)
