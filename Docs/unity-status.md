# Unity version: status (2026-12-18)

## Done in this first session

- **Project**: Unity 6000.6.11f1 (same as SortTheShapes), URP 2D renderer from the built-in 2D template. Portrait only, Android app id `com.zhstudio.demolition`, Input System, git initialised with a Unity `.gitignore` (nothing committed yet). Packages are the 2D/URP set plus the same MCP for Unity bridge that SortTheShapes uses.
- **Core port**:
  - Blocks are static until detonation.
  - Materials: concrete, brick, wood, steel (cannot take charges), water tank. Cracked weak-spot blocks blast harder.
  - Tap a block to place or remove a charge; it snaps to the block centre, with finger tolerance. Charge limit per job.
  - DETONATE runs a 3-2-1 countdown, then staggered blasts.
  - Target line; settle detection; stars; SCRATCHED (-1 star) and HIT (fail) on protected houses and cars, with PROTECT badges.
  - Reset, next job, replay, and the "+1 charge" button (a fake 3-second ad until AdMob is added).
- **Determinism**:
  - Fixed 1/60 s steps through one code path.
  - A fresh 2D physics world for every attempt.
  - Seeded RNG ported bit-exactly from the prototype (a test checks this), so crack placement matches the prototype's seeds.
  - Blasts queued by step.
  - The Windows build reproduces the harness's exact rubble heights for jobs 1-5.
- **Harness** (editor and batch mode): it verifies the solution, checks for an identical replay, a building that stands on its own, and that one charge fewer fails, then suggests or tunes a safe line. It also has robustness replays (gravity nudged by up to 0.1 %), a plan explorer, a pose dump and a parameter sweep. EditMode tests cover the RNG and jobs 1-5.
- **Jobs 1-5**: tuned and verified (`Docs/harness-report.md`).
- **Jobs 6-20**: data-driven assets, all playable (see their status below).
- **No-words tutorial**:
  - Job 1: goal zone (red too-high zone, green target zone, chevrons, pulsing line), then a hand tapping the key leg, then a glowing DETONATE with a hand pointing at it.
  - First job with a house: a ghost tower falls onto the house (red X), then away from it (green check).
  - Tapping steel shows a red no-sign. The `?` button replays the tutorial. Seen flags are saved.
- **Juice**: explosion fire, sparks, shock ring, glow, dust, glass shards from facades, screen shake, white flash, slow-mo on collapse (visual only), cheering crowd, procedural sounds (boom, thud, glass, clicks, countdown beeps, fanfare).
- **Art**:
  - All placeholder art is drawn in code from the prototype's look (`View/Art.cs`).
  - An `ArtSet` asset overrides background, house, car, charge, hand, crowd person and font.
  - A `SoundSet` asset overrides every sound.
  - Blocks, facades and the UI are separate sprites, ready for real art.

## Changes from the prototype (physics is different)

Unity's 2D physics (Box2D) stacks blocks much more rigidly than Matter.js. With default settings, wide buildings and the chimney did not collapse at all.

- **Global solver**: 4 velocity iterations, 1 position iteration, Baumgarte 0.1. This was the best of about 90 settings swept over 19 jobs. Softer settings made untouched towers sag on their own.
- **Settle rule**: everything must stay still, spin included, for 0.5 s before the job is judged. The prototype judged too early when a block was slowly toppling.
- **Job 2 "Low and wide"**:
  - Floors are now one beam per bay, with seams over the inner legs.
  - The 3-star plan is now **bottom-left + bottom-middle leg**. The prototype's "2nd-floor middle leg" plan leaves a slab propped up at an angle in rigid physics.
  - The idea ("knock out enough legs") is unchanged. Please update `demolition-levels.md` if you agree.
- **Lines**: the rubble piles are taller in Unity, so lines moved up:

| Job | Prototype line | Unity line |
|---|---|---|
| 1 | 960 | 912 |
| 2 | 1030 | 965 |
| 3 | 950 | 902 |
| 4 | 1020 | 914 |
| 5 | 1050 | 1030 |

## Jobs 6-20

All 15 are ScriptableObject assets, built by the same code and playable now. Full table: `Docs/harness-report-6-20.md`.

**Verified after automatic line tuning (6):**

| Job | New line |
|---|---|
| 7 | 923 |
| 9 | 893 |
| 10 | 973 |
| 11 | 913 |
| 12 | 946 |
| 16 | 913 |

**Need design work (9):**

| Job | Problem in Unity physics |
|---|---|
| 6 Old warehouse | The brick tower does not come down far enough with the documented plan. |
| 8 Parking lot | The documented plan hits a car. |
| 13 Chimney row | The middle chimney does not topple into the others. |
| 14 Tall and thin | The 9-floor tower is not stable on its own with the softer solver, and single charges already pass. |
| 15 Tight squeeze | The documented plan hits the houses. |
| 17 Glass giant | The documented plan (both floor-3 legs) leaves the tower standing. |
| 18 Neighbours | The documented plan hits the house or car and leaves the tower up. |
| 19 Downtown | Rubble too high; 2 two-charge plans already pass. |
| 20 Grand finale | Rubble too high. |

Their lines are still the prototype values until they are reworked.

## What remains

1. **Tune jobs 6-20**. For each job that fails above, use `Explore` to see which plans Unity physics supports. Then change the layout (split beams, width, floors), the line, or (as a last resort) the documented solution, and re-run the harness. Several prototype ideas relied on Matter's soft stacking, such as "one leg holds it all up" on wide buildings, and need a Unity-native take.
2. **Cross-device check**. Box2D is deterministic on one machine, but ARM phones can differ from the x86 editor in the last float bits. The harness's nudged replays guard against that, but run the `-demoshots` driver (or a small on-device self-test) on a real Android phone before release.
3. **Real art**. Fill an `ArtSet`: sky, houses, cars, block and facade sprites (block and facade art can replace `Art.Block` / `Art.Facade` the same way), crowd, hand and the Lilita One font (OFL).
4. **Audio**. Fill a `SoundSet` with real explosion, debris, glass, crowd cheer and UI sounds; add music.
5. **Ads**. Swap the fake ad in `GameController.FakeAd` for an AdMob rewarded ad (+1 charge, once per job), as planned for SortTheShapes.
6. **Meta and UI**: job select map, star totals, settings (sound and vibration), haptics on blasts, pause.
7. **Store build**: release keystore, `.aab`, app icon, splash, Play listing and screenshots, privacy policy (needed with ads), target API level check.
8. **Unity MCP**: it was not connected in this session. Open the project in Unity and start the bridge (**Window > MCP for Unity**) to allow in-editor play testing from Claude.
