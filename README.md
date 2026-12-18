# Demolition

Portrait mobile physics puzzle (Android first). Plant a few charges, hit DETONATE, bring the whole building below the
yellow line, and keep the rubble off anything marked PROTECT.

- Unity **6000.6.11f1**, URP 2D, Input System, uGUI. Portrait, 720 x 1280 design resolution plus a 150 px button bar.
- Reference: `Docs/demolition-test.html` (the HTML prototype) and `Docs/demolition-levels.md` (the 20 job designs).
- Status and what is left: `Docs/unity-status.md`.

## Run it

Open the folder in Unity Hub, open `Assets/Scenes/Main.unity`, set the Game view to a portrait size (e.g. 720x1280)
and press Play. Progress and tutorial flags are in PlayerPrefs (`demoBest`, `demoTut_Basic`, `demoTut_House`).

## How the code is laid out

| Folder | What |
|---|---|
| `Assets/Demolition/Scripts/Core` | `SimWorld` (physics world for one job, no visuals), `SimTuning` (all physics constants), `Rng` (port of the prototype's seeded mulberry32), materials. |
| `Assets/Demolition/Scripts/Data` | `JobData` / `JobCatalog` ScriptableObjects, `JobLibrary` (the 20 jobs in code, used once to create the assets). |
| `Assets/Demolition/Jobs` | `Job01..Job20.asset` and `JobCatalog.asset`. These are the source of truth; the harness writes tuned lines here. |
| `Assets/Demolition/Scripts/View` | Placeholder art drawn in code (`Painter`, `Art`), `JobView`, `Hud`, `Tutorial`, `Fx`, `Sfx`. `ArtSet` / `SoundSet` assets override any placeholder with real art or audio. |
| `Assets/Demolition/Scripts/Game` | `GameController` (flow, input, countdown, slow-mo, juice) and `DemoDriver` (scripted play-through for builds). |
| `Assets/Demolition/Editor` | `JobHarness` (verifier / tuner / explorer), `ProjectSetup`, `BuildScript`. |
| `Assets/Demolition/Tests/Editor` | EditMode tests: RNG matches the prototype, jobs 1-5 are solved and tight. |

## Determinism rules

- Physics runs only through `SimWorld.Step()`: exactly 1/60 s per step, `Physics2D.simulationMode = Script`.
- Every attempt builds the job in a **fresh scene with its own 2D physics world**, so earlier attempts cannot change the result.
- Anything that affects physics uses the seeded `Rng` (layout seed `9173 * job number`, blast seed from the charge plan, as in the prototype). Cosmetics use `UnityEngine.Random`.
- Blasts are queued by step number (10 steps apart, lowest charge first).
- Slow-mo only changes how many steps run per real second, never the step itself.
- The game and the harness share `SimWorld`, so the harness result is the game result (checked: the Windows build gives the harness's exact rubble heights for jobs 1-5).

## Harness

Menu **Demolition > Harness**, or batch mode:

```
Unity.exe -batchmode -nographics -projectPath . -executeMethod Demolition.EditorTools.JobHarness.Batch -jobs 1-5 [-tune] [-count] [-out Docs/harness-report.md]
```

For each job it checks that (1) the documented solution gives 3 stars, also when gravity is nudged by up to 0.1 %
(a stand-in for float differences on other CPUs), (2) the same plan replays bit-identically, (3) the building stands
on its own, and (4) every plan with one charge fewer fails. `-tune` moves the line to just above the worst-case
solution rubble (25 px margin) while staying below the best fewer-charge result. `-count` also counts how many
par-charge plans give 3 stars (difficulty).

Other tools: `JobHarness.Explore -job N [-k charges]` ranks every plan by rubble height,
`JobHarness.Dump -job N` prints every block's final pose, and `-sweep "Name=a,b;Name2=c,d"` tries `SimTuning` values over many jobs.

Tests: `Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode`.

## Builds

**Demolition > Build > Windows test build** / **Android test APK**. A Windows build run with
`-demoshots <folder>` plays the tutorial and jobs 1-5 by itself, saves screenshots and writes `results.txt`.
