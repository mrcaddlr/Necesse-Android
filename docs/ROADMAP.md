# Roadmap

## Phase 0 — Build foundation

- [x] Create Kotlin / Jetpack Compose Android application.
- [x] Configure Gradle and AndroidX.
- [x] Add GitHub Actions debug APK build and artifact retention.
- [x] Verify Kotlin debug APK build and inspector tests.
- [x] Add a bounded local package inspector.
- [x] Add ABI path-classification unit tests.
- [ ] Verify the latest runtime installer and native JVM bridge in CI.

## Phase 1 — Package inspection

- [x] Add Storage Access Framework directory selection.
- [x] Enumerate JAR and native library files without modifying them.
- [x] Read JAR manifest metadata and identify LWJGL modules.
- [x] Classify native libraries by exact ABI path segment.
- [x] Preserve full relative paths so duplicate filenames remain distinct.
- [x] Bound directory traversal and JAR entry scanning.
- [ ] Generate an exportable diagnostic report.
- [ ] Add synthetic JAR/native-library fixture tests.

## Phase 2 — Steam client and game acquisition

- [x] Identify SteamKit as a maintained Steam network/authentication/content library.
- [x] Add a .NET 10 Android SteamKit application.
- [x] Implement local Steam QR authentication.
- [x] Implement local username/password authentication using SteamKit's RSA-encrypted credentials flow.
- [x] Add local Steam Guard email and authenticator-code prompts.
- [x] Avoid password persistence and secret logging.
- [x] Check Necesse ownership through Steam.
- [x] Resolve the current public Linux depot manifest through PICS metadata.
- [x] Request the depot decryption key through Steam.
- [x] Download the Linux depot manifest and chunks directly from Steam CDN.
- [x] Verify downloaded files by SHA-1 before moving them into place.
- [x] Add per-chunk resume and CDN failover.
- [x] Add low-storage checks, progress feedback, and cancellation.
- [x] Add an OpenGL ES 2.0 capability probe.
- [ ] Verify sign-in and depot download on a physical Android device.
- [ ] Consolidate Steam client and Kotlin inspector into one Android app.

## Phase 3 — Java runtime and native launch

- [x] Identify a Pojav-derived Android Java runtime architecture.
- [x] Add a verified, on-demand Java 17 runtime installer.
- [x] Detect the device ABI and validate runtime version and architecture.
- [x] Add a native JNI bridge and build it for four Android ABIs.
- [x] Add a minimal Java 17 smoke-test class and runtime test UI.
- [ ] Pass CI for runtime installer and native bridge.
- [ ] Verify Java 17 VM startup on a physical Android device.
- [ ] Integrate Android linker namespace/class-loader hooks if required.
- [ ] Add Android GLFW surface and input backend.
- [ ] Integrate Android-compatible LWJGL bindings.
- [ ] Add OpenAL/audio compatibility.
- [ ] Add graphics translation only if Necesse's GL requirements need it.

## Phase 4 — Game integration

- [ ] Filter and stage the Linux depot files needed by the Android runtime.
- [ ] Replace desktop windowing, graphics, audio, and input APIs where required.
- [ ] Implement lifecycle-safe pause/resume and surface recreation.
- [ ] Add touch controls and controller mapping.
- [ ] Verify save location and backup/export behavior.
- [ ] Launch the full user-owned Necesse game build on Android.

## Phase 5 — Release quality

- [ ] Add APK signing configuration that keeps signing secrets out of Git.
- [ ] Retain APK artifacts for successful builds.
- [ ] Add incremental update support.
- [ ] Add crash diagnostics and recovery.
- [ ] Test on multiple Android devices and GPU vendors.

A phase is complete only after implementation and a verifiable test or device result. A successful CI compile does not substitute for a physical-device test.
