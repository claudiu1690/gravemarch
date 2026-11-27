# Round 38 combat and map

Core A accepted the after2 mace finisher (0.474% torso alternation, 0.705% on light swing 1), Redwater Gate and the defeat rules.

## 2. Mace impact on the hero

In the Phase 2 player the shirt retains its texture through frame 685. On frame 686 (image 014), the black pattern crosses skin, cloth and the figures behind. The ledger places a Cleave ring at the hero’s feet (15.62, 0.06, 18.23), plus a blow and another ring at (15.58, 0.00, 19.56). In the before player an earlier ring was still alive when the skeleton on the right showed the same pattern before this swing landed. The torso kept its URP/Lit textures and emission maps. [Impact](shots/round38/combat/after/finisher/20261127_104000_61db0ec6/finisher_01_014.png) · [Recovery](shots/round38/combat/after/finisher/20261127_104000_61db0ec6/finisher_01_023.png) · [Frame ledger](shots/round38/combat/after/finisher/20261127_104000_61db0ec6/swing_frames.log) · [Skeleton](shots/round38/combat/before/finisher/20261127_094446_60d09efd/finisher_01_012.png)

`FX_Sigil_mace_blow` and `FX_Sigil_mace_ring` both draw `crater` with `Mace_Crater`. The ring also draws `crack` with `Spawn_Grave_Crack`. `Gravemarch/FX/Ground` used `ZTest Always`, reconstructed the visible surface from camera depth and accepted it inside the particle box using a normal estimated from adjacent depth pixels. The 3.2 m Cleave doubles the box. The dark crater and crack colours could therefore land on the hero and break up along facets and silhouettes. The airborne `dust` renderer uses `Spawn_Grave_Dust` on the continuously alpha-blended `Gravemarch/FX/Sprite` shader.

`GMFxGround.shader`, `GMFxKit.cs`, `FxPool.cs` and `GMFxSwing.cs` now draw the crater, cracks, flash and shock ring as depth-tested sheets aligned to the floor hit. Opaque characters and scenery occlude the marks. The airborne dust has a softer edge and less erosion. The heavy blow retains its shock front, particle counts, debris, shake and hit timing. The five owned FX materials carry these values. The FX generator and `GMCombatR38.Player` both apply the material settings. Shared consumers include mace shock and Cleave, both grave spawns and the Pale Warden entrance. The dust also appears in axe chop, greatsword wave/push, mace blunt/stagger, edge-banner spawn and urn break.

`Hero.cs` and `HeroBody.cs` restore the authored recovery. The sleeve passes in front of the beard in the before images. Those frames establish screen overlap only. The Phase 2 hit-flash property-block restoration stays in place.

`run_finisher.ps1` uses `-finishershots 30 -gear ossuary_mace:3` at Cold Harrow. `AutoPilotR38Swings.cs` waits for a real finisher with a live enlarged Cleave crater overlapping the hero, records emitter/material/depth-test evidence and captures through 0.65 s after contact. `finisher_pixels.ps1` projects the torso into each PNG and counts dark cells with bright pixels on opposite sides. On Phase 2, light swing 1 peaked at **0.446%**, the contact frame reached **5.219%**, and the three worst contact frames averaged **3.772%**. The check rejected that sequence and passed the light frames used as a control. After2 writes every score and crop rectangle to `swing_pixels.csv`. Inspect the hero, skeleton, dust plume and ground ring together in the full frames.

## 6. Defeat notice and skulls

The opening Redwater loss restored **1 → 12 → 1**, XP 0, and raised Emberford from 0 to 1 skull. The old map flashed the lost tag for 0.60 s, ended the skull drop at 2.6 s or on a click, reset the camera and selected the first attackable province. The Phase 2 player verified both outcomes. Cold Harrow restored **12 → 13 → 12** and gave Graven Hollow a skull. Graven Hollow restored **13 → 14 → 13** with no eligible neighbour. Across reachable holdings on Harrowmark for seeds 1, 37 and 12345, eligible loss choices on battles 1–5 were **2/2, 6/8, 17/33, 68/120 and 262/432**, counting each reachable holdings-and-target pair once per seed. [Opening death](shots/round38/combat/before/loss_emberford/20261127_094518_e2d1d415/player.log) · [Gain](shots/round38/combat/after/loss_gain/20261127_104023_aa30f81e/loss_02_cold_harrow/loss_map_15s.png) · [Zero gain](shots/round38/combat/after/loss_none/20261127_104611_5a856ced/loss_02_graven_hollow/loss_map_5s.png)

Phase 3 changes `GMMapScreen.cs` and `GMSkillTip.cs`. The report fits its text and shares the title row with a labelled Close sized from the map’s Armoury button. Placement uses the live HUD rectangles, minimises the number of covered tags and their covered area, and favours the bottom centre. The skull tip clears the whole province plate and badge. `AutoPilotR38.cs` and `run_loss.ps1` check the panel against the HUD and each open skull tip against its province name. The runner uses fresh `-letdie gain` and `-letdie none` conquests, accepts real opening defeats and records the result, return, flash, 5 s, 15 s, badges and hover.

## 8. Redwater Gate approach and flanks

The original road ended at z = −32 m. Phase 2 closed the horizon, but the cap rose steeply, paving continued onto the slope and wide cliff pieces sat at a single analytic elevation despite eight-metre mesh rows. The rear view shows exposed rock undersides above the camp. [Original approach](shots/round38/combat/before/edges/20261127_095052_874abed5/edge_walking_back.png) · [Phase 2 approach](shots/round38/combat/after/edges/20261127_105532_e3da097b/edge_walking_back.png) · [Phase 2 field report](shots/round38/combat/after/gate_report.txt)

`R37GateGround.cs`, `R37GateDressing.cs` and `R37Gate.cs` move the rear skyline behind two lower terraces, vary the painted umber soil and increase distant haze. Rear paving breaks up between z = −34 and −46 m at pickets, rubble and wagon bays. Smaller outcrops cover the foot and face. Upright trees occupy separate positions farther upslope. The builder fits the lower mesh vertices of each ridge rock and tree to the actual painted triangles and checks for exposed roots, suspended bases and buried pieces. The survey covers both flanks and the far cap.

Original **1,852,938** LOD0 triangles. Phase 2 **2,043,160**, an increase of **190,222 (10.27%)**. `GMCombatR38.Player` writes the Phase 3 total and both deltas to `after2/gate_report.txt`. `run_edges.ps1` passes `-edgeshots`, captures 40 views and checks the crest against every camera height, seated props, tile bounds, 17/17 reachable ambushes and material luminance. Inspect `edge_walking_back`, both flanks’ close views, and rear/keep maximum zoom.

## Core A after2 run

Run from the lane with the protected main-copy player closed. The lane’s Unity wrapper rebuilds the shared impact materials and Redwater Gate, checks the UI prefabs and builds `Builds/Player_r38_combat/Gravemarch.exe` through `GMCombatR38.Player`.

~~~powershell
Set-Location 'E:\Projects\Gravemarch_lanes\carry'
$lane = (Get-Location).Path
$proof = Join-Path $lane 'docs\shots\round38\combat'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Tools\RunUnity.ps1 -projectPath $lane -Method Gravemarch.CoreEditor.GMCombatR38.Player -Log "$proof\build_after2.log" -SaveDir 'Temp\saves_r38\combat_editor_after2'
if ($LASTEXITCODE) { throw 'After2 build failed' }
$exe = Join-Path $lane 'Builds\Player_r38_combat\Gravemarch.exe'
$failed = @()
foreach ($name in 'run_finisher.ps1','run_loss.ps1','run_edges.ps1') {
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $proof $name) -Exe $exe -Tag after2
    if ($LASTEXITCODE) { $failed += $name }
}
if ($failed.Count) { throw ("Failed runners: " + ($failed -join ', ')) }
~~~

Phase 4 gives the defeat text 28 design units inside the oak rails and reserves 32 units around the full frame and shadow at 1600×900 and 1920×1080. The player render is pending.

## Core A measured (2026-11-27, `Builds/Player_r38_combat`, runners `-Tag after2`; every frame looked at by Core A)

- **Note 2:** before (`before/finisher/20261127_094446_60d09efd`, and the first after run) the mace's ground impact put a
  coarse black screen-door pattern on the hero, nearby enemies and grass for as long as the dust lasted: the crater and
  crack marks of `mace_blow` / `mace_ring` were `Gravemarch/FX/Ground` volume decals drawn with `ZTest Always` over
  anything standing in their box. Fix: contact mode (`_ReceiverTest` 4, floor plane from a ground raycast in `FxPool`),
  softer `Spawn_Grave_Dust`; the shoulder pose change was dropped, the hit-flash property block is restored after a
  flash. after2 frames clean; torso alternation at impact 0.474% vs light swing 0.705% (limit 1.455%). 0 exceptions.
- **Note 6:** real deaths (no `-loseat`). Before: Redwater March lost at 311.8 s, level 1 -> 12 -> 1, Emberford 0 -> 1.
  after2: Cold Harrow lost, level 12 -> 13 -> 12, Graven Hollow 0 -> 1, panel + persistent skull badge + hover tip;
  Graven Hollow lost (no Bone neighbour unheld), level 12 -> 13 -> 12, panel line "No bordering Bone province
  qualified, so no province gained a skull." Panel padding/placement polish (phase 4) verified in the merged build.
- **Note 8:** before `edge_walking_back.png` = road and earth end in a straight edge against an empty sky. after2: rear
  camp, lower terraced ridge with seated rocks and upright trees, road ends at the camp gate; 40/40 views verified;
  LOD0 triangles 1,852,938 -> 2,050,444 (+10.66%).
