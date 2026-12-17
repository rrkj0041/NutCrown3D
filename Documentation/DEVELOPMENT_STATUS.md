# Development Status

_Last updated: 16 Dec 2026_

## Summary

All code, configuration and documentation for phases 1 to 10 have been written. The **game logic is built and fully tested**. The **Unity code compiles** against Unity reference assemblies. **Nothing has been run inside the Unity editor or on an Android device yet**, because the development environment (a Linux cloud container) has no Unity installation. Unity's package server and installers are not reachable from that environment.

## Verification performed

| Check | How | Result |
|---|---|---|
| Logic unit tests (rules, solver, generator, validator, session, undo, stars, economy, daily rewards, ad policy, save/migration) | `Assets/Tests/EditMode` compiled with NUnit on .NET 8 against `Assets/Scripts/Logic` (C# 9, netstandard2.1 rules) | **37 / 37 pass** |
| All 50 levels generate, are structurally valid and are solver-proven solvable | Part of the test suite and a dump tool | Pass. All 50 generate in about 60 ms. Par ranges from 3 moves (L1) to 31 moves (L50) |
| Hint on the hardest level | Solver from the start state of L50 | About 5 ms |
| Runtime scripts compile | All `Assets/Scripts` except Logic and Editor, compiled against `UnityEngine.*` 2021.3 reference DLLs and UnityEngine.UI 2020.3, with a TextMeshPro stub | 0 errors (default defines and `UNITY_ANDROID`) |
| Editor scripts and PlayMode tests compile | Against UnityEditor reference DLLs | 0 errors |
| Procedural UI icons and sprites | The texture generator was run outside Unity and the 34 outputs inspected visually | Look correct |

## Not yet verified (needs Unity 6.3 or a device)

| Area | Risk | How to verify |
|---|---|---|
| Opening the project in Unity 6.3 and `ProjectSetup` auto-run (URP asset, TMP import, scene creation) | Medium. URP setup code (`NUTCROWN_URP`) and the TMP import reflection were not compiled | Open the project and watch the Console |
| Compiling against Unity 6.3 APIs, real TextMeshPro and URP 17 | Low to medium. Checked against 2021.3 reference DLLs only. Unity 6 may report obsolete-API warnings | Open the project. Errors would show in the Console |
| Rendering: materials, lighting, reflections, shadows, particles, glow | Medium. Never seen on screen | Play mode |
| Gameplay feel: animation timing, camera framing on different aspect ratios, input on touch screens | Medium | Play mode and device |
| PlayMode smoke tests | Not run | Test Runner > PlayMode |
| Procedural audio quality and volume balance | Not heard | Play mode |
| Android build (Gradle, IL2CPP), haptics via JNI, safe area, back button, performance | Not built | Build And Run on a phone |
| AdMob provider (`NUTCROWN_ADMOB`) | High. Never compiled. The plugin is not installed | Follow ANDROID_RELEASE_GUIDE.md section 4 |
| Real ads, consent (UMP) | **Not implemented or tested.** Only simulated test ads work | Needs an AdMob account, plugin and IDs |

## Rewards update (17 Dec 2026)
- Gems (second currency): +1 for a first 3-star clear, +2 per daily challenge, +5 on day 7 of the daily streak, +2 from the treasure chest, plus achievement rewards. Capped at 999,999; every grant uses a claim key so it can't be paid twice.
- Lives: max 9, one regenerates every hour (also while the app is closed). A life is lost when a level reaches GAME OVER (tutorial levels are free). At 0 lives the Lives popup opens: refill all for 6 gems, or +1 life from a rewarded ad (simulated test ad).
- Treasure chest every 5 levels: +50 coins and +2 gems, shown on the victory card.
- 10 achievements (levels, stars, perfect clears, streaks, daily challenge) with gem rewards, a Trophies screen and unlock toasts.
- Save format v3 (v2 saves migrate to 0 gems and 9 lives). Logic covered by LivesGemsAchievementTests (46/46 pass); the new UI is compile-checked in the cloud and still needs a look on a device.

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

1. Open in Unity 6.3, fix any compile warnings or errors, and run both test suites.
2. Play through levels 1 to 10 and tune the animation timings in GameConfig.
3. Build and run on a phone, then check performance and the safe area.
4. Add the app icon, store art and final legal texts.
5. If you want ads: install the AdMob plugin, add UMP consent, and test with test units.
