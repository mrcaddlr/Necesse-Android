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

## Existing Android Java-game port research

### PojavLauncher / custom LWJGL

PojavLauncher is the strongest architectural reference found so far. Its Android work demonstrates that a desktop Java game's runtime can be hosted on Android when the project supplies a mobile Java runtime and platform replacements for desktop APIs.

Useful pieces to study:

- [PojavLauncher](https://github.com/PojavLauncherTeam/PojavLauncher) — Android Java runtime and game-launcher architecture.
- [LWJGL-Pojav](https://github.com/FCL-Team/LWJGL-Pojav) — Android-oriented LWJGL fork and native build approach.
- [lwjgl3-glfw-java](https://github.com/PojavLauncherTeam/lwjgl3-glfw-java) — Java-side GLFW compatibility/stub approach. This repository is archived and points to newer source in PojavLauncher.
- [MojoLauncher](https://github.com/MojoLauncher/MojoLauncher) — active Pojav-derived project worth checking for maintained runtime practices.

Pojav's documented stack includes mobile OpenJDK runtimes, an Android GLFW bridge, OpenGL ES translation/rendering options, and OpenAL support. It also documents real limitations and device-dependent behavior. These are useful patterns, not drop-in proof that Necesse will work.

### Important compatibility warning

Necesse's actual LWJGL usage must be traced before selecting a Pojav component. A GLFW shim alone does not automatically replace every LWJGL subsystem. We must check the exact versions and calls for GLFW, OpenGL, OpenAL, STB, jemalloc, and any other modules found in the imported game package. The game's graphics code may depend on desktop OpenGL behavior or APIs that a GLES translation layer does not provide.

Pojav's Android runtime work also highlights that Android's ART is not a desktop JVM. If the game relies on desktop JVM internals or JNI behavior, a mobile Java runtime packaged with the app may be necessary. This needs a minimal proof-of-concept before committing to a full runtime architecture.

### Proposed experiment order

1. Use the package inspector to inventory the user's exact Necesse build and identify the actual LWJGL artifacts.
2. Build a separate Android test activity that creates a graphics context through the candidate GLFW bridge.
3. Test the precise OpenGL calls and shader versions used by Necesse.
4. Test audio initialization and playback with the candidate OpenAL path.
5. Test filesystem, threads, timers, input, and Java runtime compatibility.
6. Only then attempt to start the full Necesse client.

Do not import a large launcher codebase wholesale. Isolate only the required, license-compatible runtime components and keep the Necesse-specific adapter small.
