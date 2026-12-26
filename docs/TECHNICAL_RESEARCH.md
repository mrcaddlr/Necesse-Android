# Technical research

## Confirmed starting facts

- Necesse is distributed for Windows, macOS, and Linux.
- Steam's Linux launch configuration starts a bundled Java runtime and invokes `Necesse.jar`.
- The Linux depot contains many JAR files and native shared libraries; the game package is not just one portable JAR.
- Public modding documentation identifies Java 17 as the development JDK and Java language level 8 for mod compatibility.
- PortMaster's feasibility tracker describes Necesse as Java/JVM with LWJGL dependencies and flags memory use as a concern.

## Questions that must be answered with an actual user-owned build

1. Which LWJGL modules and exact versions are shipped?
2. Which APIs are loaded during startup and during gameplay?
3. Are graphics calls OpenGL 2.x/3.x, OpenGL ES-compatible, or dependent on desktop-only behavior?
4. Which native libraries are loaded eagerly versus lazily?
5. Does the game use AWT/Swing or any other desktop-only Java APIs?
6. How are audio, filesystem paths, window sizing, clipboard, and controller input implemented?
7. Can the game be run against an Android Java runtime without patching core game logic?
8. If not, can a narrow compatibility shim cover the required API surface, or is a source-level port required?

## Candidate technical directions

### A. Android Java runtime + LWJGL compatibility layer

This is the preferred investigation path because it may preserve the original game bytecode and most game logic. It is viable only if the required Java APIs and LWJGL native functionality can be supplied on Android.

### B. Port the required game/platform layer

If the game code can be legally and technically adapted, replace desktop windowing, graphics, audio, and input integration with Android implementations. This may require source access or a substantial compatibility layer. Do not assume source access exists.

### C. Remote/desktop-assisted acquisition

If Steam's supported desktop client is required to acquire the user's game files, let the user import a local installation or use a clearly documented desktop-assisted transfer. Do not ask the user to disclose a Steam password to this app. Do not bypass Steam entitlement checks or DRM.

## First experiment

Build a package inspector that accepts a user-selected game directory through Android's Storage Access Framework and produces a local report containing:

- detected Necesse version/build metadata, when available;
- JAR inventory and manifest metadata;
- native library names and ABI classification;
- LWJGL module/version detection;
- referenced native library dependencies;
- missing or unsupported files.

The inspector must not upload game files or proprietary assets. It should report metadata only.

## Sources

- [Steam store page](https://store.steampowered.com/app/1169040/Necesse/)
- [SteamDB app configuration](https://steamdb.info/app/1169040/config/)
- [SteamDB Linux depot manifest](https://steamdb.info/depot/1169045/manifests/)
- [Necesse modding documentation](https://necessewiki.com/Modding)
- [PortMaster feasibility record](https://suggestions.portmaster.games/suggestion-details?id=c55fb1a838ad4e10a4291fca609eeb92)
