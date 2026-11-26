# Core A state, round 33: Holds back to how they were, owner notes 1-5, swords (2026-11-25)

Briefs: `docs/briefs/r33_owner_review.md`, `docs/briefs/r33_round.md` (Core A items 1-3, and "Owner notes 1-5, same build"),
plus the lead's later note on swords with the edge sideways. Test player: `Builds/Player_r33_corea`
(`GMCoreBuild.PlayerR33Test`, scripts only: `PlayerR33Quick`). **`Build/` and `Build_previous/` are not touched**;
`GMCoreBuild.PlayerR33Final` is ready for the lead's go (same steps as r32's final). No Gravemarch.exe ran from Build/ or
Build_previous/ during this work (checked before every build and run; the runner refuses to start if any Gravemarch.exe
runs). Every test run used `-savedir` under `Builds/testsave_corea/`. Runner: `docs/shots/round33/corea/run_r33.ps1`
(one run at a time, stops only its own process). Contact sheets: `docs/shots/round33/corea/sheet.py`.

## 1. The Rounds is off by default
- `Core/Scripts/BattleRounds.cs`: `NoRounds` is now `!RoundsOptIn`; `RoundsOptIn` = the game runs with **`-rounds`** (and not
  `-norounds`). Nothing else in The Rounds changed; its code stays for tests. Battle's opening line (`Battle.cs`) reads
  `NoRounds`, so it is the old one again ("Hold the field until the dead stop rising.").
- `UI/Scripts/GMMapScreen.cs` (`RoundsHold`): the province card shows the Rounds line only with `-rounds`; otherwise the old
  kind hint, as before round 31.
- Everything else of The Rounds keys off `Battle.rounds` / `GameState.GroundsTotal > 0`, which are false / 0 when off, so
  with no further edits: no GMFxGround rings, beams or gate lines (only `BattleRounds.cs` calls them); no ground lines
  (`GMGrounds` shows a line only on a `GroundLit` event, sent only by BattleRounds); no "+25% XP" plate (`NearLitGround`
  false); no Grounds markers (`GMPlaceMarkers` Rounds pass off), the Reliquary / shrine / altar Places markers back;
  the objective diamond back (`GMObjectiveMarker`); rank-marker edge arrows back (`GMRankMarkers`); no "Grounds N / M" on
  the end screen (Core does not add it, UI only when `Total > 0`); FieldPlaces' "THE RELIQUARY'S GUARD", "THE ALTAR WAKES"
  and Battle's "THE SHRINE FADES" banners back (`RoundsQuiet` stays false); the clock's captain (1:00), shrines (1:45,
  4:30), Warden (3:00) and Act III elites (5:15) are back on the event bar. Each run's `r31.txt` logs "grounds data: total
  0, lit 0, near lit False" and every banner with its time.
- **Checked in the shots** (all four Holds, below): the old banners at their times (THE CAPTAIN RISES, A SHRINE WAKES, THE
  WARDEN RISES, THE RELIQUARY'S GUARD, THE ALTAR WAKES, ACT II / III, THE REAPING ...), the old event bar ("A captain in
  0:29", "The Warden in 1:10"), the Reliquary marker from 0:00, the shrine marker and "Shrine: 0 / 25 kills" plate, the
  old shrine circle; no gold ground rings or beams, no ground arrows, no gate lines, no "+25%" plate, no "Grounds".

## 2. Vesper Abbey's Hold field back to round 30
- `BattleRounds.cs` `HoldFieldR30()` (called first in `Battle.Begin`, before the walk grid and `NavGrid.Solidify`): with The
  Rounds off, on `Battle_VesperAbbey`, World's round 31 `Rounds` group under BattleMarkers (both barred fence lines with
  their gates, barricades and line colliders, and the fences on both rails) is switched off: "round 31's Rounds group off
  (89 renderers, 4 colliders): the round 30 field" in every Vesper log. The scene file is not changed (World's file;
  `-rounds` still gets the gates). No March uses Battle_VesperAbbey (Marches23: Rimewatch, Blackfen, Cinderwick), so no
  March changes; the group is off for any battle on that scene with The Rounds off, which is round 30's scene.
- The round 31 `placeSlots` there are only read by The Rounds; FieldPlaces plans its own spots as in round 30 (same seed:
  shrines 25 / 23 m, Reliquary 39 m up the road, altar 15 m).
- Proof: `docs/shots/round33/corea/vesper_r30_r32_r33.png` (round 30 / round 32 / round 33 at 0:46 and the first shrine; the r33 images are from an earlier r33 run on the same field and spots, won, the Lord killed, level 17 at 6:00, whose folder was cleared for a rerun):
  r33 matches r30 (the road open to the Reliquary 39 m up it; no fence line, gate or barricade across it), r32 shows the
  barred line. High view: `hold_vesper_graven_s2/33_0200_high.png`, sheet `vesper_s2_sheet.png` (0:30, 2:00, the Lord; third person and high).
- **Cold Harrow and Gallows Heath** keep their gates as shut scenery (`HoldGate` only opens when BattleRounds calls it). They
  stand on each field's edge line, with the edge barrier behind them (World's note, r31 section 6), so they close nothing that
  was open: Cold Harrow's south gate replaced the old cemetery gate in the same place; its north gate is the Wight Gate's own
  door in the wall; the heath's are in its edge wall. The walk grids are the same size as before (report "walk grid"):
  Gallows Heath 4401 m2 (r31 final 4401), Cold Harrow 4139 m2 (r31 final 4139), Vesper Abbey **7806 m2 (r30 final 7806;
  round 31's fences cut it to the 36 x 35 m field)**; 0 enemies off the grid in every run.

## 3. Round 31 / 32 fixes kept; what depended on The Rounds
- The 17 round 31 fixes do not touch The Rounds: kept. Round 32's Gallows Heath tune (`openField`, `-noopentune`: crowd
  x0.75 / x0.65 at depth 3+, enemy damage x0.85, ranged shots x1.35 slower) works on the old Hold too: kept.
- **Depended on The Rounds:** the lead's "the Warden's guard 6 at depth 3+ on the heath" was only in the Rounds Warden
  (BattleRounds). Ported to the clock's Warden (`Battle.cs`: `DK < 0.5f || openField && depth >= 3 ? 6 : 8`). The
  Reliquary's 1:30 floor, the extra shrines, standing guards and the gate are Rounds-only and are off with it (the Reliquary
  camp stands from 0:00 as in round 31). UI's round 32 "no doubled texts" (`RoundsQuiet`) is moot when off: the two banners
  are back, as asked.

## Owner notes 1-5 (same build)
1. **Emberford's shrine near the start** (`Core/Scripts/FieldPlaces.cs`). Emberford is the Blackfen March road fought as a
   Hold; its seeded spots were 25 / 23 m out, both in the start's bowl. Every Hold's spots are now logged with their
   distance from the start; a spot nearer than 20 m (28 m on a March road fought as a Hold, i.e. Emberford) moves to the
   most open spot that far out by path, 12 m+ from the other shrine and 16 m+ from the Reliquary (a first try at 30 m put a
   shrine beside the Reliquary's camp and the run was lost at 3:16: `hold_emberford_try_30m_lost/`). Emberford now: **30 /
   28 m** (places map `hold_emberford/places_map_Emberford.png`; the shrine shots `hold_emberford/33_shrine_inside_*.png`).
   Other fields, unchanged: Cold Harrow 29 / 26 m, Gallows Heath (Blackfen) 34 / 30 m, Vesper Abbey 25 / 23 m (kept at round
   30's, as the brief asks for its Hold). Note: runs lost there with the spots moved (3:24, `hold_vesper_graven_try_moved_lost/`)
   and with round 30's spots (seed 1, 2:33): both times the bot woke the Reliquary's camp early (0:52, 2:58) and its
   necromancer's bolts killed it. That camp stands at full strength from 0:00 in the old Hold (round 31 rules); round 32's
   1:30 floor was a Rounds rule. Not changed (no call made).
2. **The Warden's weapon on the back of his hand** (`Core/Editor/GMCoreBuild.cs`, enemies only; the hero's seats are
   untouched). Both Wardens' rigs (and the Lords, the Regent, the champion, the runner, the necromancer, most Cinder bodies)
   have no finger bones; round 21's fallback put the fist 7 cm past the wrist on the bone's axis. `EnemyGrip`: the fist is
   now the middle of the hand's own skinned vertices (hand bone and its unmapped claws). The Cinder Warden also held the
   cleaver by its blade: the hafted seat took the widest slice as the head and it sat just under the middle; the head is now
   the far end from the prop's pivot (Synty pivots at the hand), slice width = its own extent. Shots: `grips_after/`
   (`grips33/cinder_CinderWarden_*`, `pale_PaleWarden_*`), in play `hold_emberford/33_warden_close.png` (the cleaver's
   handle in his fist) and `hold_coldharrow/33_warden_close.png` (the Pale Warden's mace). Before: `before_grips/`
   (r32 player), sheet `weapons_before_after_cinder_warden.png`.
3. **Banners higher** (`UI/Scripts/GMBannerView.cs`, `GMGrounds.cs`): the banner band's centre moves from 680 to 400 of 2160
   reference units down (the band covers about 14-23% of the screen height, under the timer and the boss bar; was 27-36%).
   The canvas matches height, so 16:10 keeps the same share. Every banner kind uses this one band (title + line, the small
   line-only banner). At that height the band is beside the top-left objective plate, so it is drawn at 0.82 (1200 units
   wide; titles stay large): it clears the plate at 16:9 and at 16:10 (1920x1200), sheet `banners_169_1610.png`.
   The four Hold runs were shot before the 0.82 (full size); the final look: `banner_169/` and `banner_1610/`. Shots: every `33_banner_*.png` in the four Hold folders (1600x900), e.g.
   `hold_coldharrow/33_banner_thecaptainrises.png`, `hold_emberford/33_warden_close.png` (under the boss bar). 16:10: `banner_1610/`. The Rounds' line plate (test only) moves under it (-580).
4. **The altar** (`FieldPlaces.cs`, `UI/Scripts/GMPlaceMarkers.cs`, `GMGrounds.cs`): the altar is solid to the hero (a box on
   its mesh, layer Ignore Raycast so ground rays and the horde ignore it) and you stand **by** it: the stand zone and its ring
   go round the box, 1 m out. Texts: "Stand by it to make a pact", "Stand by the altar". Shot: `altar_coldharrow_1610/
   33_altar_stand.png` and `_wide.png` (3:46, the hero 2.9 m from its centre, in front of the slab, the "Stand by the altar"
   ring; the pact was made: `33_banner_thepactismade.png`). (The gold rune ring round the hero in these shots is his
   Bulwark skill.)
5. **The shrine ring's glow on bodies** (`FX/Shaders/GMFxGround.shader`, its 8 shrine / ground materials, `FX/Editor/
   GMFxKit.cs`; VFX's files). Not a light: the ring is a projected decal (it paints any up-facing surface inside a tall box),
   so heads, shoulders and arms of everyone standing in it took the ring's colour. New material switch `_BodyClip` (off by
   default, so no other effect changes) on Shrine_Dark / Fill / Pulse / Ring / Runes / Track and Ground_Glow / Ring: only
   ground within 0.3 m of the ring's height at its centre (+0.1 m per metre out, at most 1 m) is painted. GMFxKit sets it for
   those names, so a VFX rebuild keeps it. Shots: `hold_*/33_shrine_inside_*.png` (bodies keep their colours inside the
   circle), e.g. `hold_gallows_blackfen/33_shrine_inside_2.png`.

## The lead's note: swords with the edge sideways
- Same root as note 2: on every rig with no finger bones the fallback turned the edge square to the forearm (sideways in a
  chop). `EnemyGrip` now runs the edge with the forearm (as the knuckles of a fist); the blade still leaves the fist forward
  and up. Each seat also measures its blade: the wide side leads (the Pale Regent's Dark Fortress sword is wide in X: turned
  90 degrees; axes are wide in Z already; the cleaver's blade side leads; round heads keep their turn). The build log lists
  each seat (`docs/core_r33_test_build.log`, "weapon SM_...").
- Finger-rig skeletons (SkeletonSpecies, FantasySkeletons, BoneCaptain) measured "edges on Z already": unchanged.
- Proof: `grips_after/grips33/` (each armed body alone, at rest and four stills through its attack, front-right and right
  side; harness `-clips <dir> -clipset grips33`), sheets `weapons_after_attack_side.png`, `weapons_after_attack_front.png`,
  `grips_after/sheet_regent.png`, `grips_after/sheet_warden_cinder.png`; before (r32 player): `weapons_before_lords_pale.png`
  (the Lords' blades flat-up in the wind-up), `before_grips/grips_*`.

## Proof runs (player `Builds/Player_r33_corea`, seed 1, 1600x900 windowed, the default autopilot)
Shots per run: `33_0030_third/_high`, `33_0200_third/_high`, the Lord (`33_lord_third/_high`) or the end (`33_end_third/
_high`), every banner (`33_banner_*`), `33_shrine_inside_*`, `33_warden_close*`. Timeline: `<run>/r31.txt` ("HOLD").

| Hold (province, field) | Result | Level at 6:00 | Exceptions |
|---|---|---|---|
| Cold Harrow (Cold Harrow, Treasure) | won, the vault at 6:03 | 13 | 0 |
| Gallows Heath (Blackfen, Elite) | won, the champion fell at 6:38 | 13 | 0 |
| Vesper Abbey (Graven Hollow, Lord), seed 2 (`hold_vesper_graven_s2/`) | won, the Lord fell at 6:34 | 17 | 0 |
| Vesper Abbey, seed 1 (`hold_vesper_graven_s1/`) | **lost at 2:33**, level 5: the bot walked into the Reliquary camp at 0:52 and its necromancer's bolts (523 damage) killed it | - | 0 |
| Emberford (Blackfen road) | won, the vault at 6:03 | 18 | 0 |
| (altar check) Cold Harrow, `-field explore` | won, pact made at the altar | 16 | 0 |

## Files (Core A unless noted)
- `Core/Scripts/BattleRounds.cs` (off by default, `HoldFieldR30`), `Core/Scripts/Battle.cs` (the call, the heath Warden
  guard), `Core/Scripts/FieldPlaces.cs` (Core C's: shrine distance, the solid altar, texts, log), `Core/Scripts/
  AutoPilotR31.cs` (round 33 proof shots and log), `Core/Scripts/ClipCapture.cs` (`-clipset grips33`),
  `Core/Editor/GMCoreBuild.cs` (`EnemyGrip`, hafted / sword seats, `HaftProbe`, `PlayerR33Test/Quick/Final`),
  `Core/Editor/GMR33Grips.cs` (new: weapon props alone with their slice widths, `docs/shots/round33/corea/weapons/`).
- UI's: `UI/Scripts/GMMapScreen.cs`, `GMBannerView.cs`, `GMGrounds.cs`, `GMPlaceMarkers.cs`.
- VFX's: `FX/Shaders/GMFxGround.shader`, `FX/Editor/GMFxKit.cs`, `FX/Materials/Shrine_*.mat` (6), `Ground_Glow.mat`,
  `Ground_Ring.mat`.

## Not done / notes
- The Rounds is only off, not removed (`-rounds` for tests; untested this round).
- Emberford's shrines moved 5 m (30 / 28 m): the road is narrow and the Reliquary holds its top end; farther spots sat in
  its camp and lost the run. If the owner still finds them close, the next step is World's Shrine_A / Shrine_B markers on
  that road.
- The altar's box is not in the walk grid (built before the places): the horde may still walk through its mesh, as before.
- **Open (lead, not fixed):** `banner_1610/33_banner_thecaptainrises.png` is all teal: at 1:00 on Cold Harrow the camera sat
  inside the big statue (the game camera clipping a prop, not the banner).

## Final build (lead's GO, 2026-11-25)
- Before: no Gravemarch.exe running (tasklist), no Unity on this project. Build/ (r32, Assembly-CSharp 2026-11-25 12:58:44)
  mirrored into Build_previous/ (robocopy /MIR, exit 1 = copied, 54 files changed).
- Built with `GMCoreBuild.PlayerR33Final`. Log `docs/core_r33_final_build.log`: Succeeded, 1952.4 MB, 0 errors.
- **Build/**: Assembly-CSharp **2026-11-25 16:48:18**. **Build_previous/**: r32, **12:58:44**.
- Smoke test from `Build/Gravemarch.exe`, one run at a time (`docs/shots/round33/final_build/`, script `run_final.ps1`,
  saves in `Builds/testsave_corea/final33_*`), seed 1, 1600x900. Per run: a mid-battle third-person shot (`04_battle_126s.png`)
  and the result screen (`08_result_1.png`).

| Run | Result | Level | Exceptions |
|---|---|---|---|
| Cold Harrow Hold (Treasure) | won (the vault) | 15 at 6:00 | 0 |
| Gallows Heath Hold (Blackfen) | **lost**: died at 4:39 on the battle clock (result screen 3:50), level 8 | 7 at 4:00 | 0 |
| Vesper Abbey Hold, Graven Hollow (Lord) | **lost**: died at 3:13 (result screen 2:39), level 7 | 6 at 3:00 | 0 |
| Emberford Hold | won (the vault) | 17 at 6:00 | 0 |
| March, Redwater Ford | won at 2:59 | 12 | 0 |
| The Pale Regent | won, the Regent fell at 4:45 | 13 | 0 |

Both losses look the same as the Vesper seed-1 test loss: the bot woke the Reliquary's camp (Blackfen at 3:19, Graven Hollow at
1:34) and its elite's slams and the necromancer's bolts did most of the damage (Blackfen: elite slam 440, bolt 423; Graven
Hollow: bolt 346, elite slam 262). In the old Hold the camp stands at full strength from 0:00 (round 32's 1:30 floor was a
Rounds rule). The same seed and province won in the test player (`corea/hold_gallows_blackfen/`, the seed 2 Vesper run), so
it is the bot's path, not this build. Not changed: the lead's call (e.g. bring back a 1:30 floor on the camp's wake).
Shots: `final_sheet.png` (mid-battle at 2:06 and the result screen per run); the won Holds' result screens are covered by the
vault picker, as in round 32. All test exes stopped.