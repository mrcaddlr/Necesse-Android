# Third-party notices

## SteamKit

- Project: [SteamRE/SteamKit](https://github.com/SteamRE/SteamKit)
- NuGet package: [SteamKit2](https://www.nuget.org/packages/SteamKit2/)
- License: LGPL-2.1-only
- Use: Steam authentication, entitlement checks, SteamPipe metadata, and CDN content APIs.

SteamKit is not authored by this project. Refer to the upstream repository for the complete license text and source. Any distributed integration must comply with the LGPL-2.1-only terms.

## QRCoder

- Project: [codebude/QRCoder](https://github.com/codebude/QRCoder)
- NuGet package: [QRCoder](https://www.nuget.org/packages/QRCoder/)
- License: MIT
- Use: render the Steam QR authentication challenge locally.

QRCoder is not authored by this project. Refer to the upstream repository for the complete license text.

## MojoLauncher OpenJDK runtime

- Source: [MojoLauncher/android-openjdk-build-multiarch](https://github.com/MojoLauncher/android-openjdk-build-multiarch)
- Runtime asset: jre17-pojav.zip, downloaded on demand from the upstream rolling release.
- License: OpenJDK GPLv2 with the applicable Classpath Exception.
- Use: optional Java 17 runtime installed into app-private storage after SHA-256 verification.

The runtime is not bundled into this repository or APK. The upstream runtime archive's own license and notice files are retained during extraction. Refer to the upstream repository and the downloaded archive for the exact source and license text.

## Original native JVM bridge

The small steam-probe/native/jvm_bridge.c JNI launcher in this repository is original project code. It is inspired by the general architecture documented by MojoLauncher but does not copy its implementation source.
