# Android Java runtime and LWJGL research

## Reference launchers

### MojoLauncher

[MojoLauncher](https://github.com/MojoLauncher/MojoLauncher) is an actively maintained Pojav-derived Android launcher and the strongest current architecture reference for running desktop Java applications on Android.

Relevant implementation pieces inspected:

- JavaRunner.java locates an ABI-compatible libjvm.so, prepares the Java runtime environment and library paths, and passes VM arguments into a native JVM launcher.
- jre_launcher.c loads libjvm.so with dlopen, resolves JNI_CreateJavaVM, creates the Java VM, installs native library-loading hooks, and invokes a Java main class.
- GLFWBackend.java forwards Android surface lifecycle and pointer/key input into the Android GLFW implementation.
- app_mojo/src/main/jni/CMakeLists.txt builds the native JVM bridge, Android GLFW, SDL, and related native components.
- .gitmodules references separately maintained GLFW, SDL, and mojoexec repositories.

MojoLauncher also documents separate runtime, LWJGL, OpenAL Soft, Mesa/GL4ES, and native-component dependencies. This is a full compatibility stack, not simply a JRE copied into an APK.

### Amethyst and PojavLauncher

- [Amethyst Android](https://github.com/AngelAuraMC/Amethyst-Android) is the successor identified by the original PojavLauncher project.
- [PojavLauncher](https://github.com/PojavLauncherTeam/PojavLauncher) is discontinued, but its source and documentation remain useful historical references.
- [LWJGL-Pojav](https://github.com/FCL-Team/LWJGL-Pojav) documents a modified LWJGL 3.3.3 build for Android and iOS. It is an archived fork, so prefer actively maintained MojoLauncher/Amethyst components when their APIs fit.

## Java 17 runtime installer

The app's runtime installer obtains the jre17-pojav.zip asset from the public rolling release of [MojoLauncher/android-openjdk-build-multiarch](https://github.com/MojoLauncher/android-openjdk-build-multiarch/releases/tag/rolling).

The installer:

- Reads the current GitHub release metadata and asset SHA-256 digest.
- Downloads the runtime directly from the upstream GitHub release, not from a project server.
- Verifies the full archive digest before extraction.
- Rejects archive paths that attempt to escape the app's private runtime directory.
- Validates Java major version 17 and the runtime architecture against Android's reported ABI.
- Checks for an ABI-compatible libjvm.so.
- Installs into app-private storage and writes a non-secret runtime marker.
- Preserves a previous installed runtime if a replacement install fails.

The runtime package is downloaded on demand and is not bundled into the APK.

## Native JVM smoke test

The project now includes an original, minimal native JNI bridge:

- CMake builds libnecessejvm.so for arm64-v8a, armeabi-v7a, x86, and x86_64.
- The bridge loads the Android-built libjvm.so from app-private storage with dlopen.
- It resolves JNI_CreateJavaVM, configures Java home, classpath, native library paths, user home, and temporary directory.
- It invokes a tiny Java 17 main class that writes a result marker.
- The managed app verifies that the result marker reports Java 17.

This is intentionally a small proof of concept inspired by the architecture used by MojoLauncher. It does not copy MojoLauncher's native launcher source. It also does not yet install the Android linker hooks that a full mobile JVM may require. A successful smoke test on a physical Android device is still required.

## Runtime requirements for Necesse

Necesse is a Java desktop game. Its Linux Steam depot supplies the game JARs, assets, and desktop native dependencies. The Android port needs:

1. A mobile OpenJDK 17 runtime for the device ABI.
2. A native launcher that loads libjvm.so and invokes the game entry point.
3. An Android-compatible GLFW/window/input implementation that binds to an Android Surface.
4. An LWJGL build with Android-compatible native bindings.
5. A graphics translation path where required by the game's OpenGL usage.
6. An Android audio backend for the game's OpenAL calls.
7. Correct extraction and loading of native libraries from app-private storage.
8. Lifecycle integration for surface loss, pause/resume, orientation, and controller/touch input.

A regular Linux .so from the Steam depot cannot be loaded into an Android process. Only Android-built native libraries with the correct ABI and Android NDK/API compatibility can be used.

## Current project status

The .NET Android prototype includes a Java 17 runtime installer, a native JNI launch bridge, a Java main-class smoke test, and a basic OpenGL ES 2.0 surface probe. These pieces still require CI and physical-device verification.

The Kotlin package inspector can inventory the downloaded JAR and native library layout. The Steam downloader acquires the user's Linux depot, but the runtime still needs Android GLFW/LWJGL and audio integration.

## Recommended implementation sequence

1. Pass CI for Steam QR/credential authentication, ownership, depot download, runtime installation, native JVM bridge, and OpenGL ES probe.
2. Verify Steam sign-in and the depot download on a physical Android device.
3. Install the Java 17 runtime and run the native JVM smoke test on the device.
4. If Android's linker rejects the basic dlopen path, integrate the required Android linker namespace/class-loader hooks based on MojoLauncher.
5. Build a minimal Android GLFW surface/input test with the selected LWJGL Android bindings.
6. Add OpenAL/audio and graphics translation only after inspecting Necesse's actual native calls and required GL version.
7. Launch a minimal Necesse bootstrap from the user's downloaded files, then address game-specific failures.

The first target is arm64-v8a because it is the primary Android ABI on modern Snapdragon devices. Runtime and native selection code detects the actual device ABI rather than hardcoding one model or GPU. Additional ABIs are included in CI builds.

## Licensing review

MojoLauncher is LGPLv3. Its README lists third-party components with separate licenses, including:
- OpenJDK mobile runtime: GPLv2 with the applicable Classpath Exception.
- GLFW fork: zlib.
- SDL fork: zlib.
- LWJGL: BSD-3-Clause.
- mojoexec: MIT.
- Mesa/GL4ES: MIT.
- OpenAL Soft: LGPL with an additional PFFFT license notice.

The Java 17 runtime package is downloaded from the MojoLauncher OpenJDK build release and must retain its included license notices. Any additional component adopted by this project must be reviewed individually. Keep source notices, license texts, and corresponding-source obligations for the exact versions actually shipped.

## References

- [MojoLauncher source](https://github.com/MojoLauncher/MojoLauncher)
- [MojoLauncher Android OpenJDK release](https://github.com/MojoLauncher/android-openjdk-build-multiarch/releases/tag/rolling)
- [MojoLauncher JavaRunner](https://github.com/MojoLauncher/MojoLauncher/blob/v3_openjdk/app_mojo/src/main/java/git/artdeell/mojo/utils/jre/JavaRunner.java)
- [MojoLauncher native JVM launcher](https://github.com/MojoLauncher/MojoLauncher/blob/v3_openjdk/app_mojo/src/main/jni/jre_launcher/jre_launcher.c)
- [MojoLauncher GLFW backend](https://github.com/MojoLauncher/MojoLauncher/blob/v3_openjdk/app_mojo/src/main/java/git/artdeell/mojo/game/platform/backend/GLFWBackend.java)
- [Amethyst Android](https://github.com/AngelAuraMC/Amethyst-Android)
- [PojavLauncher](https://github.com/PojavLauncherTeam/PojavLauncher)
- [LWJGL-Pojav](https://github.com/FCL-Team/LWJGL-Pojav)
