# Android Java runtime and LWJGL research

## What the reference launchers prove

### MojoLauncher

[MojoLauncher](https://github.com/MojoLauncher/MojoLauncher) is an actively maintained Pojav-derived Android launcher. Its source is the strongest current architecture reference for running desktop Java applications on Android.

Relevant implementation pieces inspected:

- `JavaRunner.java` locates an ABI-compatible `libjvm.so`, prepares the Java runtime environment and library paths, and passes VM arguments into a native JVM launcher.
- `jre_launcher.c` loads `libjvm.so` with `dlopen`, resolves `JNI_CreateJavaVM`, creates the Java VM, installs native library-loading hooks, and invokes a Java main class.
- `GLFWBackend.java` forwards Android surface lifecycle and pointer/key input into the Android GLFW implementation.
- `app_mojo/src/main/jni/CMakeLists.txt` builds the native JVM bridge, Android GLFW, SDL, and related native components.
- `.gitmodules` references separately maintained GLFW, SDL, and mojoexec repositories.

MojoLauncher also documents separate runtime, LWJGL, OpenAL Soft, Mesa/GL4ES, and native-component dependencies. This is a full compatibility stack, not simply a JRE copied into an APK.

### Amethyst and PojavLauncher

- [Amethyst Android](https://github.com/AngelAuraMC/Amethyst-Android) is the successor identified by the original PojavLauncher project.
- [PojavLauncher](https://github.com/PojavLauncherTeam/PojavLauncher) is discontinued, but its source and documentation remain useful historical references.
- [LWJGL-Pojav](https://github.com/FCL-Team/LWJGL-Pojav) documents a modified LWJGL 3.3.3 build for Android and iOS. It is an archived fork, so prefer actively maintained MojoLauncher/Amethyst components when their APIs fit.

## Runtime requirements for Necesse

Necesse is a Java desktop game. The Linux Steam depot supplies the game JARs, assets, and desktop native dependencies. The Android port needs:

1. A mobile OpenJDK 17 runtime for the device ABI.
2. A native launcher that loads `libjvm.so` and invokes the game entry point.
3. An Android-compatible GLFW/window/input implementation that binds to an Android Surface.
4. An LWJGL build with Android-compatible native bindings.
5. A graphics translation path where required by the game's OpenGL usage.
6. An Android audio backend for the game's OpenAL calls.
7. Correct extraction and loading of native libraries from app-private storage.
8. Lifecycle integration for surface loss, pause/resume, orientation, and controller/touch input.

A regular Linux `.so` from the Steam depot cannot be loaded into an Android process. Only Android-built native libraries with the correct ABI and Android NDK/API compatibility can be used.

## Current project status

The .NET Android prototype now has a basic OpenGL ES 2.0 context probe. This reports the device GL vendor, renderer, and version. It does not run LWJGL or create a Java VM.

The Kotlin package inspector can inventory the downloaded JAR and native library layout. The Steam downloader is intended to acquire the user's Linux depot, but the runtime still needs a dedicated Android-compatible JRE and native layer.

## Recommended implementation sequence

1. Finish CI for Steam QR/credential authentication, ownership, depot download, and the OpenGL ES probe.
2. Verify Steam sign-in and the depot download on a physical Android device.
3. Build or obtain an Android OpenJDK 17 runtime for arm64-v8a and validate it with a tiny Java main-class smoke test.
4. Integrate a native JVM launcher based on the architecture of MojoLauncher, preserving license notices and avoiding unreviewed bulk copying.
5. Build a minimal Android GLFW surface/input test with the selected LWJGL Android bindings.
6. Add OpenAL/audio and graphics translation only after inspecting Necesse's actual native calls and required GL version.
7. Launch a minimal Necesse bootstrap from the user's downloaded files, then address game-specific failures.

The first target is arm64-v8a because that is the primary Android ABI on modern Snapdragon devices. The runtime selection code must still detect the actual device ABI rather than hardcode one model or GPU. Additional ABIs can be added after the arm64 path is stable.

## Licensing review

MojoLauncher is LGPLv3. Its README lists third-party components with separate licenses, including:
- OpenJDK mobile runtime: GPLv2 with the applicable Classpath Exception.
- GLFW fork: zlib.
- SDL fork: zlib.
- LWJGL: BSD-3-Clause.
- mojoexec: MIT.
- Mesa/GL4ES: MIT.
- OpenAL Soft: LGPL with an additional PFFFT license notice.

Any component adopted by this project must be reviewed individually. Keep source notices, license texts, and corresponding-source obligations for the exact versions actually shipped. This project currently references these repositories for research only and has not copied their implementation source.

## References

- [MojoLauncher source](https://github.com/MojoLauncher/MojoLauncher)
- [MojoLauncher Android OpenJDK build scripts](https://github.com/MojoLauncher/android-openjdk-build-multiarch)
- [MojoLauncher JavaRunner](https://github.com/MojoLauncher/MojoLauncher/blob/v3_openjdk/app_mojo/src/main/java/git/artdeell/mojo/utils/jre/JavaRunner.java)
- [MojoLauncher native JVM launcher](https://github.com/MojoLauncher/MojoLauncher/blob/v3_openjdk/app_mojo/src/main/jni/jre_launcher/jre_launcher.c)
- [MojoLauncher GLFW backend](https://github.com/MojoLauncher/MojoLauncher/blob/v3_openjdk/app_mojo/src/main/java/git/artdeell/mojo/game/platform/backend/GLFWBackend.java)
- [Amethyst Android](https://github.com/AngelAuraMC/Amethyst-Android)
- [PojavLauncher](https://github.com/PojavLauncherTeam/PojavLauncher)
- [LWJGL-Pojav](https://github.com/FCL-Team/LWJGL-Pojav)
