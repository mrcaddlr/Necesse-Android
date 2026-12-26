# Roadmap

## Phase 0 — Build foundation

- [x] Create Kotlin / Jetpack Compose Android application.
- [x] Configure Gradle and AndroidX.
- [x] Add GitHub Actions debug APK build and artifact retention.
- [x] Verify a successful debug APK build and artifact upload.
- [x] Add a bounded local package inspector.
- [x] Add ABI path-classification unit tests.
- [ ] Verify the expanded CI workflow after adding the SteamKit probe.

## Phase 1 — Package inspection

- [x] Add Storage Access Framework directory selection.
- [x] Enumerate JAR and native library files without modifying them.
- [x] Read JAR manifest metadata and identify LWJGL modules.
- [x] Classify native libraries by exact ABI path segment.
- [x] Preserve full relative paths so duplicate filenames remain distinct.
- [x] Bound directory traversal and JAR entry scanning.
- [ ] Generate an exportable diagnostic report.
- [ ] Add synthetic JAR/native-library fixture tests.

## Phase 2 — Steam client proof

- [x] Identify SteamKit as a maintained Steam network/authentication/content library.
- [x] Confirm SteamKit is .NET-based and requires the .NET 10 runtime.
- [x] Add a separate .NET 10 Android Steam CM connection probe.
- [ ] Pass the .NET Android probe build in CI.
- [ ] Verify a Steam CM connection on a physical Android device.
- [ ] Verify modern authentication and Steam Guard flows on-device.
- [ ] Consolidate the client into the main app without a project server.
- [ ] Implement entitlement checks and local depot metadata retrieval.
- [ ] Implement resumable CDN downloads and manifest/chunk verification.

## Phase 3 — Runtime proof of concept

- [ ] Select and integrate a maintained Android-compatible Java runtime.
- [ ] Validate Java 17 compatibility.
- [ ] Identify the minimum LWJGL API surface used by Necesse.
- [ ] Create a minimal graphics/audio/input compatibility test.
- [ ] Measure startup memory and sustained runtime memory.

## Phase 4 — Game integration

- [ ] Load an imported, user-owned game build.
- [ ] Resolve native libraries only from trusted, compatible sources.
- [ ] Implement lifecycle-safe pause/resume and surface recreation.
- [ ] Add touch controls and controller mapping.
- [ ] Verify save location and backup/export behavior.

## Phase 5 — Release quality

- [ ] Add APK signing configuration that keeps signing secrets out of Git.
- [ ] Retain APK artifacts for successful builds.
- [ ] Add incremental update support.
- [ ] Add crash diagnostics and recovery.
- [ ] Test on multiple Android devices and GPU vendors.

A phase is complete only after implementation and a verifiable test or device result. A successful CI compile does not substitute for a physical-device test.
