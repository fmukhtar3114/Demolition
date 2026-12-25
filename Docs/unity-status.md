# Unity version: status (2026-12-24)

## Ready

- **All 35 jobs** pass the harness (`Docs/harness-report.md`) and give 3 stars with their documented solution in a real build.
- **Screens**: title, job map (seven districts, scrolls, stars, locks), settings (sound, music, vibration, reset progress), pause, result cards. The Android back button works on every screen.
- **Tutorial**, steel no-sign and `?` replay.
- **Look**: seven district themes, detailed facades, houses, cars and crowd, shaded buttons, icons. All art is original and drawn in code (`View/Art.cs`, `View/Icons.cs`); an `ArtSet` asset can override it.
- **Sound**: 15 original effects and 2 looping music tracks (menu, game), made by `Tools/make_sounds.py`. `Assets/Demolition/Audio/SoundSet.asset` links them; swap any clip there. Sound, music and vibration have quick buttons on the title screen.
- **Vibration** on taps, blasts and heavy impacts.
- **App**: icon (adaptive on Android), no Unity splash, IL2CPP, ARM64, min Android 8 (API 26), version 1.0.2 (code 3).
- **Build profiles** (File > Build Profiles): `Android - Phone test` (APK), `Android - Google Play` (bundle), `Windows - Test` (development).
- `DemoDriver` is compiled only into the editor and development builds.

## Jobs changed from the original designs

Box2D stacks blocks more rigidly than the prototype's Matter.js, so these jobs have new layouts, solutions or both. The idea behind each job is unchanged. `Docs/demolition-levels.md` still describes the prototype.

| Job | Layout now | 3-star solution (floor 1 = ground) |
|---|---|---|
| 2 Low and wide | one floor beam per bay | ground floor: left + middle leg |
| 6 Old warehouse | wood and brick towers, 4 floors each | floor 2: right leg of the wood tower + left leg of the brick tower |
| 8 Parking lot | 4 floors, wider | both ground-floor legs |
| 13 Chimney row | 6, 10 and 9 blocks | bottom block of the tall middle chimney |
| 14 Tall and thin | 7 floors | ground floor left + floor 2 right |
| 15 Tight squeeze | 4 floors | ground floor left + floor 3 right |
| 17 Glass giant | 7 floors, steel on floors 1 and 5 | both floor 2 legs |
| 18 Neighbours | 4 floors | ground floor right + floor 2 left |
| 19 Downtown | 3, 3 and 4 floors | ground floor left (brick), ground floor left (concrete), floor 2 right (wood) |
| 20 Grand finale | 4 floors each, steel on floor 2 | ground floor left leg of each tower |

Job 14 has the smallest safety margin (10 px between the worst solution replay and the line).

## Jobs 21-35 (new in 1.0.2)

Three districts, one new mechanic each, then mixed. Rules are in `SimWorld` (search for gas, glass, crane) and the constants in `SimTuning`; jobs 1-20 do not use them and give exactly the same results as before.

- **Gas Works (21-25)**: a gas tank cannot take a charge. A blast in reach or a hard hit sets it off 9 steps later. It breaks every non-steel leg within 118 px and lights other tanks in reach.
- **Glass Quarter (26-30)**: glass legs cannot take a charge. Any blast in reach or a hard knock shatters them.
- **Crane Yard (31-35)**: blasting the anchor lets the wrecking ball swing. The ball never counts for the target line.

| Job | 3-star solution (floor 1 = ground) |
|---|---|
| 21 Gas works | floor 2 left leg |
| 22 Pass it on | ground floor left leg of the first building |
| 23 Leaky pipe | floor 2 middle leg |
| 24 Boiler room | floor 3 right leg |
| 25 Refinery | floor 2 right leg of the water tower + floor 2 right leg of the building |
| 26 Glass house | ground floor left leg |
| 27 Shop window | floor 2: third + fourth leg |
| 28 Glass corner | ground floor middle leg |
| 29 Twin mirrors | ground floor left leg (left tower) + floor 2 right leg (right tower) |
| 30 Crystal palace | ground floor left leg |
| 31 Swing time, 32 Domino day, 34 Glass and iron | the anchor |
| 33 Swing and blast | the anchor + ground floor right leg of the brick building |
| 35 Last one standing | the anchor + floor 2 left leg of the brick building |

To try new layouts quickly: add them to `JobLibrary` and run `JobHarness.Search -lib -jobs N`, then `JobHarness.Batch -create -tune -jobs N`.

## Left before the Play Store

1. **Play it on real phones.** Physics can differ slightly on ARM. The harness's nudged replays cover small differences, but check every job's solution on a device.
2. **Sign it.** Create a release keystore (Project Settings > Player > Publishing Settings), keep it safe, then run **Demolition > Build > Android bundle (Google Play)**.
3. **Store listing**: description, screenshots, feature graphic, content rating, data safety form, and the privacy policy (all drafted in `Store/`).
4. **Ads** (Unity Ads through LevelPlay, `Scripts/Game/Ads.cs`). Real ads have not been tested yet.
   - `Demolition_Rewarded`: the +1 charge button. The charge is free when no ad is available.
   - `Demolition_Interstitial`: after every 5 completed jobs (replays count), when leaving the win card.
   - `Demolition_Banner`: bottom of the Jobs and Settings screens, never during a job.
   - Put the LevelPlay app key and the ad unit ids in `Assets/Demolition/Resources/AdSettings.asset`. An empty id turns that ad off; without the app key no ad code starts.
   - There is no consent screen, so players are treated as not having agreed to personalized ads.
   - Version 1.0.1 adds **Firebase** Analytics and Crashlytics 14.3.0 (`Scripts/Game/Track.cs`): `level_start`, `level_end`, `extra_charge`, `full_screen_ad` and crash reports. Not tested on a phone yet. The packages are not in the repository: run `Tools/get_firebase.ps1` after cloning. `Packages/com.google.external-dependency-manager` is Unity's empty stand-in, so that Firebase and LevelPlay share one dependency manager.
5. **Listen to the audio** on a phone speaker and adjust volumes in `Sfx.cs` or swap clips.
6. **Font** (optional): text uses Unity's built-in font. `ArtSet.font` accepts a display font.
