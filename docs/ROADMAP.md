# Roadmap

## Phase 0 — Build foundation

- [x] Create Kotlin / Jetpack Compose Android application.
- [x] Configure Gradle and AndroidX.
- [x] Add GitHub Actions debug APK build and artifact retention.
- [x] Verify Kotlin debug APK build and inspector tests.
- [x] Add a bounded local package inspector.
- [x] Add ABI path-classification unit tests.
- [ ] Verify the latest credential, graphics, and downloader changes in CI.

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
- [x] Add low-storage checks, progress feedback, and cancellation.
- [x] Add an OpenGL ES 2.0 capability probe.
- [ ] Pass CI for the latest sign-in, graphics, and downloader implementation.
- [ ] Verify sign-in and depot download on a physical Android device.
- [ ] Add per-chunk resume and process-death recovery.
- [ ] Add safe retry/failover for chunk downloads across CDN servers.
- [ ] Consolidate Steam client and Kotlin inspector into one Android app.

## Phase 3 — Runtime proof of concept

- [ ] Select and integrate a maintained Android-compatible Java runtime.
- [ ] Validate Java 17 compatibility.
- [ ] Identify the minimum LWJGL API surface used by Necesse.
- [ ] Replace desktop GLFW/windowing calls with an Android-compatible backend.
- [ ] Prove OpenGL rendering through the selected LWJGL bridge.
- [ ] Add audio and input compatibility tests.
- [ ] Measure startup memory and sustained runtime memory.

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
