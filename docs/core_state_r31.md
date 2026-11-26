# Core A state, round 31: the owner's review of round 30 (2026-11-24)

Brief: `docs/briefs/r31_round.md` (Core A section); the owner's words: `docs/briefs/r31_owner_review.md`.
Test player: `Builds/Player_r31_corea` (`GMCoreBuild.PlayerR31Test` / `PlayerR31Quick`). **`Build/` and
`Build_previous/` are not touched** (still r30, 16:02) until the lead says go.
Shots: `docs/shots/round31/corea/run1..run5/`. Every test ran from the player, windowed 1600x900, with `-savedir`
(`Builds/testsave_corea/`) from run3 on; the autotest and the clip capture never write a save anyway. 0 exceptions in
every log. Test runner: `docs/shots/round31/corea/run_r31.sh`.

## Notes 1 and 2: the Regent's arm and his glow
- **Root cause, note 1 (the arm):** his round-30 two-hand grip (`TwoHandGrip`, the left hand laid on the sword's grip)
  ran in every state. In his walk (`k_walk`) the clip carries the sword low at the right hip, so the solve pulled the
  left arm across and *inside* his bulky torso: from the front and the left side there was no left arm (`run1/body/
  zoom_walk_front.png`, left hand logged at x +0.2 m, on his right side). No mesh was missing or hidden (both skinned
  meshes on and visible in every frame, all arm bones 1.6 scale, lengths unchanged).
- **Fix (`Horde.cs`):** the left hand takes the grip only while he stands or swings (wind-up and follow-through of the
  sweep and the lunge); walking, staggering and casting, it is the clip's own arm (eased in 0.17 s). Now the left hand
  swings at x -0.56 m, his left side (`run3/body/body_sheet.png`).
- **Root cause, note 2 (body glows, head does not):** the Colossus prefab's head is a separate static mesh
  (`SM_Chr_Attach_Helmet_04`, a MeshRenderer on the head bone). `GMCoreBuild.BuildModel` only re-materialed skinned
  meshes, so the helmet kept Synty's own character material (wrong colours on URP, no self-light, no hit flash, no
  fade on death), while the body got URP Lit plus round 30's flat 0.05 ivory self-light, which lay over the body as a
  grey film.
- **Fix (`Editor/GMCoreBuild.cs`, `SkinAttachments`):** every bone-attached static mesh in a source prefab becomes a
  one-bone skinned mesh on its bone (meshes in `Core/Generated/Meshes/`), so it is part of the body set everywhere
  (normal, tell, flash, frost, fade). The Regent's self-light is now the texture's own colour (emission map = base map,
  x0.07) on every part. This also fixed the same mismatch on 12 other models: Colossus, Lord, LordHex, Necromancer(+Staff:
  collar, hair, mask), PaleChampion, PaleWarden, Wraith (`docs/core_r31_build.log`).
- Proof (player, Pale Keep, `-clips <dir> -clipset regentbody -clipprovince pale_keep`), `run3/body/` and `run4/body/`:
  - walk front and both sides, six phases each: `31_body_walk_front_0..5`, `31_body_walk_side_0..5`,
    `31_body_walk_side_l_0..5`; idle from four sides `31_body_idle_*`; cast `31_body_cast_front/side`; sweep
    `31_body_sweep_side`; hit `31_body_hit_side`; death `31_body_death_front/late`.
  - Sheet: `run3/body/body_sheet.png` (walk front x2, walk side, walk left side, idle, cast).
  - Before/after material: `run1/body/compare_r30_r31_idle.png` (right: round 30's olive film and black helmet;
    left: round 31, one material, helmet matching).
  - Log of every renderer, its material and the arm bones per shot: `run4/body/regentbody.txt`.

## Notes 3 and 4: enemies at all times in the Pale Keep (`BattleRegent.cs`)
- **Root cause:** the court came only as a wave every 20 s (12 growing to 24 bodies). The hero kills a wave in about
  5 s, then had nothing to fight until the next wave or bearer (round 30: peak alive 25).
- **Fix:** `CourtTrickle`, every 0.5 s: if fewer than `CourtNearWant` (12) court bodies are within 20 m of the hero, up to
  8 rise from the graves and stair mouths 8-18 m from him (else any reachable ground 10-16 m away). It runs from 0:06
  to the Regent's death: with a bearer on his way, during bearers, the duels and the final fight. The 20 s waves stay.
- The trickle is melee only (skeletons, runners from 1:30, armoured from 4:15): with archers in it, arrows did 864 of
  1871 damage and the hero died in the final fight (run1).
- **XP:** both the waves and the trickle pay from one budget, `CourtBudget`: the XP the clock asks for (level 13 at
  `CourtXpUntil` 190 s, as round 30), minus what the hero has, minus what the living court already carries. After 190 s
  the court gives none and carries the pursuit wisp, as before.
- **The Regent's health:** 4.2 Lords (round 30: 5.2). With the court never letting up, 5.2 ran the battle to 6:38 and
  7:40 (run3). Numbers below.
- Tuning runs: 14 wanted / 3 a tick dipped to 7 near the hero (refill too slow); 15 / 8 killed a level-4 hero at bearer
  1 (seed 2, run4); 12 / 8 is the setting.
- Proof: `run5/regent_s*/r31.txt` (the living court every 5 s for the whole run, total and within 20 m, with the phase);
  shots (in each `run5/regent_s*/`) at the three moments that were quiet in round 30: `31_quiet_1_at_0020`, `31_quiet_2_bearer_coming` (4 s after
  a duel, the next bearer on his way), `31_quiet_3_duel` (12 s into duel 1). Sheet: `run5/regent_s1/quiet_sheet.png` (0:20, 1:20, 0:58).

Final setting (run5, `Builds/Player_r31_corea`, display 60 Hz with vsync; 0 exceptions):

| Run (seed) | Result | Total | Bearers' banners fell | Final fight | Level 13 at | Court within 20 m, 5 s samples from 0:10: mean / fewest / samples under 10 | Damage taken | fps avg / 1% low |
|---|---|---|---|---|---|---|---|---|
| run5 s1 | won | **5:38** | 3rd at 2:45 | 170 s | final fight | 13.4 / 7 / 2 of 66 | 618 | 60 / 54 |
| run5 s2 | won | **6:54** | 3rd at 3:01 | 230 s | banner 3 | 13.0 / 7 / 5 of 81 | 1663 | 60 / 54 |
| run5 s3 | won | **8:25** | 3rd at 2:49 | 333 s | final fight | 13.5 / 7 / 6 of 99 | 1569 | 60 / 54 |
| round 30 run5 s1, for comparison | won | 5:46 | 3rd at 2:41 | 183 s | 3:03 | peak alive 25 in the whole battle | about 600 | 165 / 161 |

- The court never empties now: about 13 bodies round the hero on average, a short dip to 7 at most once or twice a
  run (right after a big area kill, refilled within a second).
- The XP curve holds: level 11-13 when the third banner falls, 13 in the final fight, as round 30.
- **Lead's call (after this table): Regent stays at 4.2 Lords; no archers in his waves (or the trickle) once the third
  banner falls** (`CourtWave`: archer picks become skeletons when `regentAlone`). Seed 3 again (`run6/regent_s3/`):
  **won in 6:05** (was 8:25), third banner at 2:40 (level 11), final fight 203 s (was 333), level 13; damage 987 (arrows
  0 in the final fight; the Regent's own spells 699); court within 20 m mean 12.6, fewest 6 (once), 4 of 71 samples under
  10; 60 / 54 fps; 0 exceptions; bosses moved 0.00 m.
- **For the lead:** s3's final fight ran 333 s (arrows from the 20 s waves' archers did 849 damage while the autopilot
  kited them), so that battle took 8:25. If 6:00 must hold for every seed, the next steps are fewer archers in the
  waves after the third banner, or the Regent at 3.6 Lords. Not changed without a call.
- Earlier settings, for the record: run3 (14 / 3 a tick, Regent 5.2 Lords) won 6:38 and 7:40, fewest 7 and 11; run4
  (15 / 8) won 5:28 on seed 1 and lost on seed 2 at 0:49 (level 4, at bearer 1).


## Note 5: hits never move the Regent, any boss or Lord
- **Root cause:** two pushes. (1) `Enemy.Flinch` set a knockback velocity on every stagger, bosses included
  (an explicit stagger from Cleave, shockwaves, ward bursts). (2) `Horde`'s separation pushed every body out of the
  hero ("never inside the hero"), bosses included: the hero's swing drives him forward 1.6-2.2 m/s into the big
  Regent, and the separation shoved the Regent back each frame. That is the "pushing him" the owner saw.
- **Fix:** `Enemy.Immovable` = the Pale Regent, every boss and Lord (Rank 3+: the Furnace King, Lords, Wardens) and the
  Champion / Tyrant. For them: no knockback (the stagger animation plays in place), no separation (the horde steps round
  them), and the hero is kept out of them instead (`Hero.KeepOutOfBosses`).
- Proof: every run logs `BOSSES: metres moved by hits or bodies` = **0.00** (all Pale Keep, Hold-with-Lord, March and
  archer runs); `run4/body/regentbody.txt`: a staggering hit with knockback 3 moved him 0.00 m.

## Note 7: the Sigil needs several presses (`Hero.cs`)
- **Root cause:** the press was read for one frame (`wasPressedThisFrame`) and dropped unless the hero was Free or past
  his swing's hit frame (`state == Free || state != Dodge && fired`). With auto-fire the hero is winding up a swing most
  of the time, so most presses were swallowed; presses during a dodge or the duel's Sigil step were lost too. Not the UI:
  `GameInput` reads the devices directly, no UI raycast is involved.
- Also: a roll (or any new action) during the Sigil's own 0.3 s cast cut it with its 28 s cooldown spent.
- **Fix:** the press is read every frame (also during the Sigil step) and queued for 1.5 s; the Sigil cuts any sword
  swing at once, and waits only for a skill cast's hit frame or a roll's end (under 0.5 s). A Sigil cast cut by a roll
  goes off at once. A press while not ready sets `GameState.SigilDeniedAt` (UI flashes the cooldown ring) and
  `SigilCooldownLeft` says how long.
- Proof (`-sigilpress 110 -sigilcd 2` on Cold Harrow, 165 Hz window, the full HUD and banners on): R pressed through a
  test keyboard device and every fifth press on the right button of a test mouse device, both inside the game (Unity's
  input queue; never the OS, never another window). **75 of 75 presses made while ready fired the Sigil**; the slowest
  0.98 s (a press made mid-roll); 35 presses made on cooldown flashed the ring; 4 casts cut by a roll went off at once.
  Log: `run3/sigil/r31.txt`; shots `run3/sigil/31_sigil_press_01/55.png`. Before the "went off at once" change (run1):
  35 of 35.

## Note 8: archers leave the field (`Horde.cs`)
- **Root cause:** the archer (and the necromancer) kited with `move = -dir` (straight away from the hero). The walk grid
  stopped them at walls, but a body that stood off the grid (spawned at an edge mouth, or slid off) was not held at
  all, and its retreat carried it further out.
- **Fix:** `Horde.Kite`: back away or circle only onto walk-grid ground (the hero's own bound) with 2.5 m to spare;
  else turn along the edge; with no room, stand and shoot (the next shot comes sooner). A kiting body off the grid walks
  back in along its way to the hero. Same for the necromancer and the Ash Witch.
- Proof (`-archertest`: two waves of 20 Skeleton Archers round the hero, x3 health, 12 at 8-13 m, 8 at 18-30 m):
  - Cold Harrow (`run2/archers_coldharrow/`): 1978 archer-seconds, **0 off the walk grid**; 524 frames cornered (stood
    and shot).
  - Gallows Heath (Blackfen, `run2/archers_gallows/`): 1510 archer-seconds, 16 off the grid (at most 3 at once, at most
    12.5 m out), all of them walking back in (737 frames of "walk back in", none retreating outward).
  - High views 6 and 14 s after each wave: `run2/archers_sheet.png` (files `31_archers_wave1/2_high_a/b.png`).

## Note 16: the demon elite stuck in scenery at a March's end (`BattleMarch.cs`)
- **Root cause:** at the site the elite was spawned 5 m *past* the road's end and the captain 2 m to its side, with no
  check at all. On Redwater Ford (Battle_Rimewatch) and the Sanguine Stair (Battle_Cinderwick) that spot is inside the
  end scenery (the gate wall, the forge).
- **Fix:** `OpenSpot`: the nearest point within 12 m on the walk grid with 2 m of walkable ground all round and no
  solid-looking prop (any renderer 0.6-30 m, collider or not) within the body's box, ties going toward the road.
- Proof (`-marchend`: the walls open and the hero is carried 14 m short of the site at 0:04), every March province:

| March (scene) | Elite | Wanted spot | Placed |
|---|---|---|---|
| Redwater Ford (Rimewatch) | Ash Witch | **blocked** | 3.0 m toward the road, open; moved and fought |
| The Sanguine Stair (Cinderwick) | Ash Witch | **blocked** | 5.5 m toward the road, open; moved and fought |
| Scorchmoor (Cinderwick) | Ash Witch | open | as wanted |
| Mirewake (Blackfen) | Necromancer | open | as wanted |
| Marrowgate (Blackfen) | Necromancer | open | as wanted |
| Hoarfell (Rimewatch) | Necromancer | open | as wanted |

  Each elite was logged every 2 s for 10 s: all on the grid, moving and attacking. High view and a close view of each:
  `run2/march_sheet_a.png`, `run2/march_sheet_b.png` (files `run2/march_*/31_march_end_high.png`, `31_march_end_elite.png`).
  The level-1 test hero then loses at the site; that is the test, not the game.

## Note 17: taking a Lord's Sigil while carrying one (`Battle.cs`, `GM.cs`)
- **Root cause:** the Lord's Sigil was always added to the collection; it was carried only if none was carried, so
  with one carried "take his Sigil" changed nothing you could see.
- **Rules now** (when the orb reaches the hero):
  - none carried: it is taken; banner "<SIGIL> IS YOURS", "R or right mouse casts it.";
  - the same carried: "YOU ALREADY CARRY <SIGIL>";
  - another carried: "Choose your Sigil" opens (UI's panel). The battle is paused (timeScale 0, input locked, Esc does
    not open the pause menu, the cursor is free) and nothing changes until a button is pressed.
    - **Take**: the Lord's Sigil is carried from now on (also in the campaign), its cooldown ready.
    - **Keep**: yours stays carried; the Lord's goes into your collection (you can pick it on the map later).
    - Then "<SIGIL> IS YOURS" and the battle's win, as before.
- Proof: `run1/choice/choice_sheet.png` (the panel in a real Lord kill on Cold Harrow, `-endkind Lord -holdtime 45
  -carrysigil frost`, then "BONE STORM IS YOURS"); `run4/choice_keep/r31.txt` (Keep: carried stays iron).

### The data for UI (in `Contracts/GameContract.cs`, additive; the names UI's `GMSigilChoice` already reads)
- `GameState.SigilChoiceOpen` (bool)
- `GameState.SigilOfferId`, `SigilCurrentId` (strings: bone, frost, hex, blood, iron)
- `GameState.SigilOfferName`, `SigilCurrentName`, `SigilOfferLine`, `SigilCurrentLine` (plain player text)
- `GameRequests.ResolveSigilChoice` (`Action<bool>`: true = Take the Lord's, false = Keep yours)
- Note 7: `GameState.SigilCooldownLeft` (seconds, 0 = ready) and `GameState.SigilDeniedAt` (Time.time of the last press
  made while not ready, -1 = none).

## Test flags (all autotest; `AutoPilotR31.cs`)
`-sigilpress N`, `-sigilcd S`, `-carrysigil id`, `-sigilchoice take|keep`, `-archertest`, `-marchend`, `-savedir <folder>`
(GM: the campaign and gear files go there), and the clip set `-clipset regentbody`.

## Files changed (Core A)
- `Hero.cs` (Sigil input, keep-out of bosses), `Enemy.cs` (Immovable, lastMove), `Horde.cs` (grip rule, boss
  separation, Kite), `BattleRegent.cs` (trickle, budget, Regent health), `BattleMarch.cs` (OpenSpot, DebugMarchEnd),
  `Battle.cs` (Sigil choice), `GM.cs` (choice pause and cursor, SigilCarry, -carrysigil, -savedir), `AutoPilot.cs`
  (now `partial`, R31 hooks), `AutoPilotR31.cs` (new), `ClipCapture.cs` (regentbody), `Editor/GMCoreBuild.cs`
  (SkinAttachments, Regent self-light, PlayerR31Test/Quick), `Contracts/GameContract.cs` (additive: the Sigil fields
  above; the Domain toggle comment; The Rounds fields, see below).
- Other lanes' files: none edited. UI's three "round 31" edits in `GM.cs` (Domain toggle) reviewed: fine; one note
  below.

## Not done / notes
- During the run a Core C file broke the compile for a few minutes (`World/Editor/WorldRounds31.cs(135)`:
  `HeathBuilder.TrackMid` missing); Core C added it at 18:12, nothing to do.
- The display reported 60 Hz for some runs (vsync caps at 60), 165 Hz for others; fps notes per run in its report.
- UI's panel: the heading's sub-line sits over "Choose your Sigil" in `choice_sheet.png` (UI's lane).
- UI's Domain toggle: once "set", a pool that later lacks a chosen Domain shows fewer than three on; if none is on the
  battle falls back to the filled three. Fine by the toggle rule; flagging only.
- The "LORD'S SIGIL / SLAY THE LORD" caption under the locked Sigil slot (UI) shows in Hold and March shots.

## The Rounds (queued by the lead after round 31; not built yet)
Contract added now, as agreed with UI through the lead (`Contracts/GameContract.cs`, additive; nothing fills it yet):
- `GroundView` { kind, state ("lit" / "done" / "dark"), pos, metres, main }; `GameState.Grounds` (List<GroundView>),
  `GroundsDone`, `GroundsTotal`, `NearLitGround`; `GameEvents.GroundLit` (Action<string kind, string text>; empty text =
  UI's spec line). Kinds: shrine1, captain, reliquary, warden, altar, shrine2, shrine_extra, gate, gate_open,
  captain_ignored, warden_ignored, elites_ignored, shrine_failed, opening.

Answers to `docs/briefs/r31_rounds_spec.md` section 8 (checked 2026-11-24):
1. **Cold Harrow's path:** yes. World's README section 4: "Road from south gate to north gate", painted with cobbles
   (`Battle_ColdHarrow`), so the gates sit at its two ends (Core C has since placed the south cemetery gate and the
   north Wight Gate).
2. **Vesper Abbey's circle:** a Hold on `Battle_VesperAbbey` (markers kind "March") is fought in a **30 m** circle round
   the hero's start (`GM.cs`, the old-march-as-hold rule), not the markers' radius (16 m, the site island at z 210).
   So the gates belong about 30 m each way along the road, not 35 (Core C placed them at z -11.2 and z 24).
3. **The captain's escort today:** none. He rises alone at a ring point near the hero at 1:00 (`Battle.Rise`), and a
   second at 3:45 (depth 4+). The Warden has 6 guards at threat step 0 and 8 otherwise (the spec says 12).
4. **The field the owner played for note 10:** the owner's `Player.log` (read only) for this session shows Holds on
   Graven Hollow (Battle_VesperAbbey, start corner 0, twice), Blackfen and Hollowfane (both Battle_GallowsHeath). "A road
   that leads nowhere" fits Vesper Abbey's pilgrim road best (Gallows Heath has a cart track), but the log cannot say
   which one he meant: ask him.

## Final build (lead's GO, 2026-11-24)
- Before: no Unity batch process and no Gravemarch.exe running (none from Build/ or Build_previous/).
- Build/ (r30, Assembly-CSharp 16:02:37) mirrored into Build_previous/ first (robocopy exit 1 = copied).
- Built with `GMCoreBuild.PlayerR31Final` (new; r30's final steps, GM_DEBUG on): all lanes' round 31 work (Core B's
  ground-keep and fade, Core C's scenes as saved by `GMR21C.PlayerR31b` / `WorldRounds31.Patch`, UI's Domain toggle and
  Sigil panel with its two fixes, VFX's GMFxGround and gold altar). Log `docs/core_r31_final_build.log`: Succeeded,
  1952.3 MB, 0 errors.
- **Build/**: Assembly-CSharp 2026-11-24 **19:16:28**. **Build_previous/**: r30, **16:02:37**.
- **Smoke test from `Build/Gravemarch.exe`** (`docs/shots/round31/corea/final_build/`, script `run_final.sh`; saves in
  `Builds/testsave_corea/final/`, never LocalLow). **0 exceptions** in all five logs. Sheet: `final_build/final_sheet.png`.

| Run | Result | Notes |
|---|---|---|
| The Pale Regent (seed 1) | won 4:50, level 13 | court within 20 m never under 8 (`regent/r31.txt`); bosses moved 0.00 m |
| Gallows Heath Hold (Blackfen, seed 1) | lost at 4:01, level 8 | bolts 647 of 1121 damage; the same field was lost the same way in round 30's runs (UI's card runs: Blackfen 3:17, Hollowfane 3:05-3:16, level 6-7), so not new; the field renders, places and shrine run |
| March, Redwater Ford (seed 1) | won 3:25, level 12 | reached the site at 2:00; elite and captain on open ground (`march_redwater/07m_site.png`) |
| Lord kill, Cold Harrow (`-carrysigil iron -sigilchoice keep`) | won | the choice opened paused, Keep: carried stays Iron Oath; UI's panel with its fixed sub-line |
| Full camera tilt, Gallows Heath (`-camtilt -camzoom 0`, 40 s) | ran (stopped by the 40 s timer) | 0 of 1738 frames below the ground; lowest 0.50 m over it; tilt limit -10 degrees |
