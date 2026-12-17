# Nut Crown 3D: Game Design Document

## 1. Overview

| | |
|---|---|
| Genre | Casual 3D color sorting puzzle |
| Platform | Android first (portrait 9:16). Windows editor for development |
| Engine | Unity 6.3 LTS, C#, Universal Render Pipeline (Built-in pipeline also supported) |
| Session | 1 to 3 minutes per level |
| Audience | All ages, casual puzzle players |
| Monetization | Optional rewarded ads, frequency-capped interstitials, menu-only banner |

**Pitch:** Glossy toy-like plastic nuts are jumbled across threaded metal bolts. Spin them off and screw them onto other bolts until every bolt holds a single color, and claim the golden crown.

## 2. Core rules

- The board has N bolts. Each bolt holds up to **capacity** nuts (3 on tutorial levels, 4 afterwards).
- **Selecting:** tapping a bolt (or a nut on it) lifts its **top group**, meaning all contiguous nuts of the same color at the top.
- **Moving:** tapping a second bolt moves as many nuts of that group as fit. The destination must be **empty** or have a **top nut of the same color**.
- **Invalid moves:** same bolt, empty source, full destination or color mismatch. The game plays a shake, a buzz sound and a short vibration, and the move counter does not change.
- **Win:** every bolt is either empty or full of a single color. A full single-color bolt is "crowned" with a mini crown as soon as it completes.
- **Stuck:** if no legal move remains, the No Moves Left panel offers Retry, Use Hint or Menu.
- Drag and drop works the same way: drag from a bolt and release over another.

## 3. Assists

| Assist | Behaviour |
|---|---|
| Undo | Unlimited. Reverts the last move and lowers the move counter. |
| Restart | Resets the level and the counter. |
| Hint | The A* solver runs from the current state and highlights the next move with glowing rings. Free on tutorial levels, otherwise 25 coins. If the current state cannot be solved, the hint suggests undoing or restarting instead. |

## 4. Levels

### 4.1 Generation

Levels are not hand placed. A seeded generator builds each one from a **LevelSpec** (colors, capacity, empty bolts, layout, target move window):

1. A deterministic PRNG (SplitMix64-seeded xorshift64*, identical on every device) is seeded from `globalSeed` and the level number.
2. All nuts are shuffled and dealt onto the bolts, either filling the first bolts (Full layout) or spread unevenly (Scattered layout).
3. Structural checks reject boards that are already solved, have wrong counts or have an already-complete bolt.
4. A weighted A* solver must find a solution. Its length (the **par**) must fall inside the band's move window.
5. The solution is replayed and verified. Up to 60 attempts are made with derived seeds.

The same seed always produces the same level, so all 50 levels are identical for every player and need no level files. The test suite generates and validates all 50 (about 60 ms in total).

### 4.2 Difficulty bands (from `LevelCatalogDefinition.CreateDefaultBands`)

| Levels | Tier | Colors | Capacity | Empty bolts | Par window | Coins | 3-star bonus |
|---|---|---|---|---|---|---|---|
| 1 to 5 | Tutorial | 2 to 3 | 3 | 1 | 2 to 8 | 30 | 10 |
| 6 to 10 | Beginner | 3 to 4 | 4 | 2 | 5 to 14 | 30 | 10 |
| 11 to 20 | Easy | 4 to 5 | 4 | 2 | 8 to 22 | 30 | 15 |
| 21 to 30 | Medium | 5 to 6 | 4 | 2 | 12 to 30 | 35 | 15 |
| 31 to 40 | Advanced | 6 to 7 | 4 | 2 | 16 to 40 | 40 | 20 |
| 41 to 50 | Challenging | 7 to 9 | 4 | 2 | 20 to 60 | 50 | 25 |

Actual results: level 1 has 2 colors and a par of 3 moves. Level 50 has 9 colors on 11 bolts and a par of 31. Each level also gets a difficulty rating from 1 to 10.

**Scaling:** raise `LevelCount` in `Assets/Resources/NutCrown/LevelCatalog.asset`. Levels past the last band extrapolate (more colors, longer windows). New bands can be added in the inspector.

### 4.3 Tutorial (levels 1 to 5)

An overlay with a pointing hand, a glowing target bolt and a short message guides the first moves. Level 1 teaches tap to lift, then tap the glowing bolt. Level 2 teaches that nuts only stack on the same color. Level 3 teaches that empty bolts accept any color. Level 4 pulses the Undo button and level 5 pulses the Hint button and mentions drag and drop. Tutorial progress is stored in the save.

### 4.4 Daily challenge

One extra level per calendar day (6 to 7 colors), seeded from the date. Completing it grants 100 coins once per day.

## 5. Stars

| Stars | Condition |
|---|---|
| 3 | moves ≤ par + max(1, par / 8) |
| 2 | moves ≤ par + max(3, par / 2) |
| 1 | any completion |

`StarThresholds.TimeBonusSeconds` can lift a 2-star result to 3 stars when the level is finished fast. It is off (0) by default. Only the best result per level is kept.

## 6. Economy

| Source / Sink | Amount | Guard |
|---|---|---|
| Starting balance | 100 | New save only |
| Level completion | 30 to 50 | Claim key `level:N:complete` (once per level) |
| 3-star bonus | 10 to 25 | Claim key `level:N:star3` |
| Double reward (rewarded ad) | +base again | Key `level:N:double`, only after a verified ad reward |
| Daily login | 20, 30, 40, 50, 60, 80, 150 (streak day 1 to 7, day 7 repeats) | Once per local date. The streak resets after a missed day. Rejected if the clock moved backwards |
| Daily challenge | 100 | Key `challenge:YYYY-MM-DD` |
| Watch ad for coins | 50 | 5 per day |
| Hint | −25 | Fails without enough coins |

Every grant goes through `CurrencyManager.Earn`, which rejects non-positive amounts, amounts above `MaxSingleGrant` (1000) and repeated claim keys. UI code can only ask the reward managers. It cannot add coins directly. Save files carry a checksum, so hand-edited files fall back to the backup.

## 7. Screens and flow

```
Splash → Main Menu ─┬→ Gameplay → Level Cleared → (next level | menu)
                    │            └→ No Moves Left → (retry | hint | menu)
                    ├→ Level Select (4 columns, locks, 3 stars per level, current level glow)
                    ├→ Daily Challenge → Gameplay
                    ├→ Daily Reward popup (7-day strip)
                    └→ Settings (music, sound, vibration, language, privacy, terms)
```

- **Gameplay HUD:** level number and tier, coin pill, home and settings buttons, move counter with the 3-star target, and Undo, Hint (with price) and Restart buttons.
- **Level Cleared:** a 3D showcase of the golden crown floating above a mound of colorful nuts, with light rays and sparkles. Shows a yellow "LEVEL CLEARED!" title on a ribbon, 1 to 3 animated stars, coins flying into the coin counter, an optional "x2 COINS" rewarded-ad button and a big green Continue button.
- **Android back button:** closes the top popup, otherwise goes back one screen. A double press on the main menu quits.

## 8. Art direction (all procedural)

- **Background:** a vertical navy-to-purple gradient with slow drifting dust particles.
- **Nuts:** hexagonal with beveled edges and a chamfered threaded hole. Glossy plastic material (high smoothness) in a 12-color saturated palette, editable in the NutColorPalette asset.
- **Bolts:** a metallic shaft with analytic thread normals, a dome cap and a white rounded base disc on a rounded board.
- **Crown:** a gold band with spikes, ball tips and colored gems, plus a mini crown on completed bolts.
- **UI:** chunky rounded buttons with gradients and drop shadows, SDF-rendered icons, TextMeshPro text with outlines.
- **Effects:** selection glow rings, arc-and-spin nut flights, landing squash, sparkles on bolt completion, confetti and coin bursts on victory.

The reference screenshots supplied during development were used only for general mood (glossy toy plastic, bright palette, celebratory win panel). No assets, names or layouts were copied.

## 9. Audio (procedural)

Sound effects are synthesized at startup at 22,050 Hz: click, select, drop, move, place, invalid, bolt complete, coin, star, undo and victory. The music is a relaxed 16-second loop at 90 BPM with soft pad chords and a plucked arpeggio. Music and sound effects have separate toggles and volumes.

## 10. Ads policy

- Never during active gameplay.
- Interstitial: only on the Level Cleared → Continue transition, only after the player has completed 8 levels, then at most once every 4 levels and at least 180 s apart.
- Rewarded: player-initiated only (x2 coins on Level Cleared, +50 coins from the main menu), 5 per day.
- Banner: main menu and level select only.
- Default mode is **SimulatedTest**, an on-screen fake ad with no network use. A real AdMob integration requires the official plugin and your own IDs (see ANDROID_RELEASE_GUIDE.md).

## 11. Technical architecture

- **`NutCrown.Logic`** (no engine references): rules, solver, generator, validator, session, economy, save, progression. It is fully unit-tested on plain .NET.
- **`NutCrown.Runtime`:** Unity behaviours. `GameBootstrapper` is the single composition root. It creates the services and passes them to `GameManager`, which drives `GameStateManager`. Singletons are avoided except for the bootstrapper's self-creation hook.
- **Config:** ScriptableObjects `GameConfig`, `LevelCatalog`, `NutColorPalette`, `SoundSettings` and `AdsConfig` live in `Resources/NutCrown/`. Code defaults apply if an asset is missing.
- **Save:** JSON envelope {version, checksum, payload} written atomically to `persistentDataPath`, with backup rotation and v1 to v2 migration.
