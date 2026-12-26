# Roadmap

## Phase 0 — Foundation

- [x] Create Android application shell.
- [x] Establish Kotlin/Compose and Gradle project structure.
- [x] Document Steam/game-file boundaries.
- [x] Add CI build workflow.
- [ ] Verify CI build on GitHub Actions.

## Phase 1 — Package inspection

- [ ] Add Storage Access Framework directory selection.
- [ ] Enumerate JAR and native library files without modifying them.
- [ ] Detect game version and LWJGL module versions.
- [ ] Classify native libraries by ABI.
- [ ] Generate an exportable diagnostic report.
- [ ] Add tests with synthetic JAR/native-library fixtures.

## Phase 2 — Runtime proof of concept

- [ ] Select and integrate a maintained Android-compatible Java runtime.
- [ ] Validate Java 17 compatibility.
- [ ] Identify the minimum LWJGL API surface used by Necesse.
- [ ] Create a minimal graphics/audio/input compatibility test.
- [ ] Measure startup memory and sustained runtime memory.

## Phase 3 — Game integration

- [ ] Load an imported, user-owned game build.
- [ ] Resolve native libraries only from trusted, compatible sources.
- [ ] Implement lifecycle-safe pause/resume and surface recreation.
- [ ] Add touch controls and controller mapping.
- [ ] Verify save location and backup/export behavior.

## Phase 4 — Release quality

- [ ] Add APK signing configuration that keeps signing secrets out of Git.
- [ ] Retain APK artifacts for successful builds.
- [ ] Add incremental update support.
- [ ] Add crash diagnostics and recovery.
- [ ] Test on multiple Android devices and GPU vendors.

A phase is not complete merely because its UI exists. Each item needs implementation and a verifiable test or device result.
