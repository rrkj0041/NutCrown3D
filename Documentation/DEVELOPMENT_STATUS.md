# Development Status

_Last updated: 17 Dec 2026_

## Summary

The project has been opened, compiled, tested and built on a real Windows PC with **Unity 6000.3.30f1 (6.3 LTS)** and Android Build Support. It compiles with 0 errors, all automated tests pass, and a debug-signed Android APK builds. The game has **not yet been installed and played on an Android phone**, and real ads are not integrated.

## Verification performed

| Check | Where | Result |
|---|---|---|
| C# compile (runtime, editor, tests) | Unity 6000.3.30f1, Windows | **0 errors** |
| ProjectSetup auto-run (URP asset, materials, configs, Main scene) | Unity 6000.3.30f1 | Worked. The TMP Essentials import did not finish in batch mode (fixed afterwards, see below) |
| EditMode tests (rules, solver, generator, all 50 levels, session, undo, stars, economy, daily rewards, ad policy, save/migration) | Unity Test Runner, and .NET 8 + NUnit | **37 / 37 pass** |
| PlayMode tests (boot, play level 1 to completion, invalid move + undo) | Unity Test Runner | **4 / 4 pass** (after importing TMP Essentials) |
| Android APK build | Unity 6000.3.30f1, IL2CPP | **Succeeded:** 51.4 MB, targetSdk 36, minSdk 25, arm64-v8a + armeabi-v7a, debug keystore, about 23 minutes for the first build |
| All 50 levels solver-proven | Test suite | Pass. Par 3 (L1) to 31 (L50) |

### Fixes after the first real Unity run

- **TMP Essentials auto-import:** TMP's importer is asynchronous, so a batch-mode `-quit` run exited before it finished, and the setup marker stopped any retry. ProjectSetup (setup version 2) now retries the import on every editor launch until `Assets/TextMesh Pro/Resources/TMP Settings.asset` exists. BUILD_GUIDE explains the `-importPackage` step for a first CI run.
- **Package name:** the first APK used Unity's derived id `com.NutCrownStudio.NutCrown3D`, because the setup only replaced `com.DefaultCompany...` ids. Setup now also replaces the derived id with `com.nutcrownstudio.nutcrown3d`, but never replaces an id you chose yourself.
- Both fixes were re-run in Unity 6000.3.30f1: 0 compile errors, and the rebuilt APK has package `com.nutcrownstudio.nutcrown3d`. The TMP retry path has not been exercised on a fresh checkout yet.

### Build environment notes

- On the development PC, the first Android builds hung while copying DLLs into `Library/Bee/PlayerScriptAssemblies`. Adding antivirus exclusions for the project folder and the Unity editor folder fixed it.
- A batch-mode build fails right away if the same project is open in the Unity editor. Build from the editor menu (**Nut Crown > Build Android APK (test)**) or close the editor first.

## Not yet verified

| Area | How to verify |
|---|---|
| Playing on an Android phone: touch feel, frame rate, safe area, back button, haptics, audio | Install the APK on a phone (see BUILD_GUIDE section 5) |
| Visual polish and animation timing judged by eye | Play in the editor and on a device |
| Release-signed AAB and Play Console upload | ANDROID_RELEASE_GUIDE sections 2 to 5 |
| AdMob provider (`NUTCROWN_ADMOB`), real ads, UMP consent | **Not implemented or tested.** Only simulated test ads work |

## Completed by phase

1. **Architecture:** folder structure, assembly definitions (`NutCrown.Logic` with no engine references, `NutCrown.Runtime`, `NutCrown.Editor`, tests), composition root, ScriptableObject configs.
2. **Core puzzle:** state model, move rules with reasons, undo, session, completion and stuck detection.
3. **Solver and generator:** weighted A* with canonical states, deterministic xorshift PRNG, validated seeded generation with a move window.
4. **Levels:** 50 levels in 6 bands, tutorial levels 1 to 5, daily challenge, star thresholds, difficulty ratings, scaling by `LevelCount`.
5. **3D presentation:** procedural nut, bolt, board, crown and gem meshes, glossy materials (URP or Built-in), environment, camera framing, nut flight animation, selection glow, drag and drop.
6. **UI:** all screens from the brief, safe area, responsive scaling, localization in 5 languages, toasts, transitions, flying coins.
7. **Economy and progression:** coins, claim-keyed rewards, daily login streak with clock protection, 3-star bonus, hints, level unlocks.
8. **Save:** versioned and checksummed JSON with atomic writes, backup rotation and migration.
9. **Audio and effects:** synthesized sound effects and music, sparkles, confetti, coin bursts, the crown showcase, haptics.
10. **Ads, tests and docs:** ads abstraction, policy and simulated provider, AdMob provider (opt-in), EditMode and PlayMode tests, build script, documentation.

## Known limitations

- Single local save. No cloud save or account system.
- No app icon image or store art is included. See the release guide.
- Privacy policy and terms are **templates** and must be replaced.
- No consent flow (UMP) for ads.
- Uses the classic Input Manager. ProjectSetup switches Active Input Handling to "Both" if needed.
- Localization covers UI strings only. Text was written by hand without a native-speaker review.
- The default font is Unity's built-in TMP font (LiberationSans SDF). No custom display font is bundled.

## Suggested next steps

1. Install the APK on a phone and play through levels 1 to 10.
2. Play through levels 1 to 10 and tune the animation timings in GameConfig.
3. Build and run on a phone, then check performance and the safe area.
4. Add the app icon, store art and final legal texts.
5. If you want ads: install the AdMob plugin, add UMP consent, and test with test units.
