# Round 36 · The Pale Regent

The Blackened King uses the Library key `PaleRegent`. He wears Knight 03's closed crowned helm, soot-black plate with gunmetal facets, dark bronze fittings and the owner's selected A half-cloak in violet-black. Short, dark bone points mark his outer pauldrons. The normal visor and sword edge glow cold violet. [Pass 6 dispatch](#pass-6-dispatch)

## Earlier crowned knight

In passes 2–4 he wore warm bone plate (#D8CFB8), deep royal cloth (#1F2F72), blue-black mail and tarnished gold trim. The two visor lights used Court green. The dispatcher approved royal blue beside the Lordly Frost C hero after reviewing the difference in height, crown, cape and weapon. The pass 2 high view resolved the stock crown points clearly. [High comparison](shots/round36/regent/pass2/high.png)

The encounter root keeps the Colossus combat scale. A child rig sets the visible size. The Dark Fortress Sword_01 retains its original blue-violet edge mask, right-hand seat and 0.22 m two-hand grip. The plate emits 0.07 of its texture. In the final fight, the enrage tint applies to the two visor lights and sword edge. Bone dust follows the cape hem.

## Measured in pass 2

| Standing guard, world metres | Hero | Old Regent | Crowned Knight |
| --- | ---: | ---: | ---: |
| Crown or head above root | 1.671 | 3.034 | 3.200 |
| Shoulder midpoint above root | 1.157 | 1.866 | 2.201 |
| Grip to sword tip | — | 2.942 | 2.700 |

The knight's visual scale was 1.932. At sweep contact (0.317 s), the blade travelled edge-first to within the report's 0.1° precision, with 0.013 m left-hand residual. The guard cape hung to 0.098 m above the root. Its centre relative to the anatomical shoulder and hip axes measured +0.107 m at the collar and +0.032 m at the hem. The rear sheet showed the right side of his back exposed. [Measurements](shots/round36/regent/pass2/measurements.txt) · [Rear view](shots/round36/regent/pass2/back.png)

The dispatcher's seed 1 fight broke banners at 48, 109 and 157 s. The Regent fell at 299 s, level 13, with zero exceptions. His live dais crown and shoulder measured 3.16 m and 2.21 m. The rain ending recorded 69 frames, the Keep held, the boss reward paid and three choices on the conquest map. The hidden player's PNGs were black. The visible rerun subsequently produced a warded frame showing the knight, blade, ward and boss bar. [Fight log](shots/round36/regent/pass2/fight/player.log) · [Rain log](shots/round36/regent/pass2/rain/player.log) · [Visible dais](shots/round36/regent/pass2b/fight/01_warded.png)

## Pass 3 cape and capture

At 0.355 s into the visible pass 2 fall, the player logged `Dead,mat0,-,chill0,-,-,-,slots1`. The normal cape was drawn. The generic boss death effect at waist height uses `FX_MagicBlast_02`, whose cyan particles also streak across the floor. Pass 3 retires that burst on the crowned Regent's combat fall. The cloth uses neutral emission sampled from its own blue texture in flash and fade, with a blue-violet frost rim when frozen. The material sheet shows all five states from front and rear. The dispatcher verified the knight and cape dissolve into bone dust during the rain ending and reach the map with zero exceptions. [Fall](shots/round36/regent/pass2b/fight/04_fall.png) · [Captured material state](shots/round36/regent/pass2b/fight/player.log)

The generated outfit replaces the stock back cloth with the owned Dark Lord cape. Inspection of the merged Knight 03 mesh found 666 stock drape triangles on two dedicated colour cells. The gold shoulder clasps, front tabard, armour and crown stay on the outfit. The cape uses the two-handed guard as its bind pose. The outer collar follows the two clavicles, the upper fold follows the chest and the lower cloth follows the hips. Its lowest point targets 0.50 m above the root in guard. The rear sweep sheet uses the same 0.317 s contact as the front sweep. The lineup reports rear-view and anatomical offsets for the collar and hem, their projected widths, and the minimum hem clearance over 24 samples of the equipped walk. [Pass 3 measurements](shots/round36/regent/pass3/measurements.txt) · [Guard from behind](shots/round36/regent/pass3/back.png) · [Sweep from behind](shots/round36/regent/pass3/sweep_back.png)

<!-- pass3-fit -->

- PaleRegentColossus: world body height 3.038 m, crown/top 3.034 m above root, shoulder 1.866 m above root, sole -0.005 m. Grip to tip 2.942 m. TwoHandGrip residual 0.000 m.
- PaleRegent: world body height 3.199 m, crown/top 3.200 m above root, shoulder 2.201 m above root, sole 0.001 m. Grip to tip 2.700 m. TwoHandGrip residual 0.000 m. Visual scale 1.9320.
- Cape in guard. Lowest hem 0.484 m above root, height 2.236 m. Collar (rear-view offset -0.152 m, width 1.070 m, anatomical offset 0.325 m). Hem (rear-view offset 0.007 m, width 1.223 m, anatomical offset 0.522 m).
- Cape in k_walk. Minimum hem clearance across 24 walk samples 0.603 m at 4 % of the cycle.
- Cape in sweep contact. Lowest hem 0.009 m above root, height 2.398 m. Collar (rear-view offset -0.024 m, width 1.057 m, anatomical offset -0.111 m). Hem (rear-view offset 0.018 m, width 1.044 m, anatomical offset -0.035 m).

<!-- /pass3-fit -->

With `-regentshots`, the player captures the warded dais, duel sweep, final fight, fall and a dedicated enrage frame 5–8 battle seconds after the third banner, preferring a frame clear of frost, hit flash and attack tell. Each event renders the live game camera into a texture after hand IK. A valid end-of-frame screen image includes the HUD. If presentation returns a blank or skips the callback, the camera texture supplies the same pose and may omit screen-space overlay UI. Both paths check the pixels before writing. Each saved shot logs its source and mean sRGB brightness on a 0–1 scale. Rejected frames are logged and can be retried. The rain ending uses its own visible-player capture driver.

## Integration and fallback

The pass 3 image check was replayed offline on the previous captures. It rejected all four hidden fight images at mean brightness 0.00000. The four visible counterparts passed at 0.17290 (dais), 0.16211 (sweep), 0.16666 (final) and 0.19596 (fall).

Run `R36Regent.Build` after `GMCoreBuild.Generate` and before the final player build. Generate reconstructs the original Colossus entry. `R36Regent.Player` runs the Regent step and writes `Builds/Player_r36_regent/Gravemarch.exe`.

The dressed Colossus remains under `PaleRegentColossus` at its own prefab path. If the active entry is missing, the encounter requests that model and then the base Colossus. If Generate has restored a dressed Colossus under the active key, its original scale applies directly. The builder reuses the Core seat, yaw and material states because calling Core's model writer with this key would overwrite the original wrapper. The owned Dark Lord cape, integral crown and royal blue option all shipped in the pass 2 test player. The pass 3 fit and capture paths await dispatcher validation.

## Pass 3 verified in the player (dispatcher, 2026-11-26)

Player `Builds/Player_r36_regent` (R36Regent.Player), visible window, saves under `Builds/testsave_r36_regent/`.
- **Autopilot boss win**, Pale Keep, seed 1: banners at 47 / 109 / 169 s, duels cost him 8% and 11%, the Regent fell at
  299 s (level 13), 0 exceptions. Shots: `pass3/fight/01_warded`, `02_duel_sweep` (blade in both fists, edge leading,
  violet flame), `03_final`, `05_enraged` (visor slit magenta; the sword's magenta edge is mostly hidden by its violet
  flame), `04_fall` (no cyan/teal on the cape any more). Sheet: `sheet_fight_pass3.jpg`.
- **Rain ending** (`-endingtest rain`): 72 frames, the knight and cape turn to bone dust on the dais, clouds, map,
  "The Pale Keep has fallen", Keep held, boss paid, three choices, 0 exceptions. Sheet: `sheet_rain_pass3.jpg`.
- Line-up: `sheet_lineup_pass3.jpg` (front, back, high, high silhouette): 3.20 m crowned knight beside a 1.67 m hero,
  cape centred across both shoulders, hem 0.48 m above the ground in guard.
- Judgement: reads as an epic knight-king (crown points, ivory plate, royal blue tabard and cape, greatsword longer than
  the hero); not mistakable for the hero (twice the height, crown, cape, greatsword). No teal or mint on him.

## Open / for the lead
1. **Integration:** `GMCoreBuild.Generate()` rebuilds `PaleRegent` as the old Colossus. Run `R36Regent.Build()` after
   every `Generate()` (lead's integration / final build step), or the game silently falls back to the old body
   (BattleRegent then uses the old scale; nothing breaks).
2. Under the hall's moon-blue light his ivory reads pale silver (e.g. `05_enraged`); warm under the braziers. That is
   the hall lighting (Hall/Light lanes), not his colours.
3. In the death fade (38% opacity) the head inside the closed helm shows faintly; brief, reads as a ghostly dead king.
4. The cape is a skinned rigid drape (no cloth sim): from the side in a sweep it reads as a flat panel.
5. The hero look "Lordly Frost C" is ivory plate with a light blue skirt; royal blue was kept (size, crown, cape and
   sword separate them). If the owner disagrees, the fallback is #3A1F5E deep violet cloth.

## Pass 4 shoulder attachment

The owner rejected the daylight gap behind the pass 3 collar. Candidate A restores Knight 03's original 666 drape triangles at their authored length. B uses the 1,888 fabric and mantle triangles from Knight 02's back attachment, including its longer auxiliary bone chains. The fitted upper rims follow actual vertices on the chest armour and clasps. A source-mesh check identified 38 distinct collar positions on A and 26 on B. At 1.932× scale, the maximum bind-space gaps went from 77.5 and 84.9 mm to 5.8 mm on both. The animated distances come from the dispatcher's comparison. The adjacent fold tapers into the seam and the lower cloth keeps its native weights. Both fabrics use royal blue with a pale-gold hem. D exposes the outfit's back plate and rear tabard and omits hem dust. C was omitted after the Dark Lord cape failed the side-view review.

`R36Regent.CapeCompare` uses temporary rigs and meshes and writes eight labelled sheets and `compare.txt`. The side view and mid-fall side view show the fastening in profile. The report gives the maximum collar-to-body vertex distance in guard, sweep contact, mid-walk and both mid-fall directions. Ground checks sample the walk, sweep and both falls at the source clip frame rate. `CapeChoice` in `R36Regent.cs` defaults to `Back.Auto`. Build repeats the measurements, accepts a cape below 3 cm in every measured pose with nonnegative sampled ground clearance, and chooses the smallest worst gap. A wins ties within 1 mm. If neither qualifies, it equips D. The dispatcher can set `Back.A`, `Back.B` or `Back.D` after reviewing the sheets. [Pass 4 comparison](shots/round36/regent/pass4/compare.txt)

From the project root, run these editor methods in order and review the comparison before Build. Then run both players visibly.

```powershell
$rel = 'docs\shots\round36\regent\pass4'
$fight = Join-Path $PWD "$rel\fight"
$rain = Join-Path $PWD "$rel\rain"
New-Item -ItemType Directory -Force -Path $fight,$rain | Out-Null
.\Tools\RunUnity.ps1 -Method R36Regent.CapeCompare -Log "$rel\CapeCompare.log"
.\Tools\RunUnity.ps1 -Method R36Regent.Build -Log "$rel\Build.log"
.\Tools\RunUnity.ps1 -Method R36Regent.LineupPass4 -Log "$rel\Lineup.log"
.\Tools\RunUnity.ps1 -Method R36Regent.Player -Log "$rel\PlayerBuild.log"
$exe = '.\Builds\Player_r36_regent\Gravemarch.exe'
$save = Join-Path $PWD 'Builds\testsave_r36_regent'
& $exe -savedir "$save\pass4_fight" -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile "$fight\player.log" -autotest $fight -battles 1 -seed 1 -autotestProvince pale_keep -regentshots $fight | Out-Null
& $exe -savedir "$save\pass4_rain" -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile "$rain\player.log" -endingtest rain -endingshots $rain -endinginterval 0.25 | Out-Null
```

## Pass 4: cape fix after owner feedback ("the cape is detached")
- Pass 3's Dark Lord cape was a rigid drape that floated ~0.4 m off his back in the side view (`pass3/side.png`).
- `R36Regent.CapeCompare` (`pass4/compare_*.png`, `compare.txt`) rendered A (Knight 03's own skinned half-cloak),
  B (Knight 02's cloak) and D (no cape, back plate). The Dark Lord cape (C) was dropped. A and B both have a 5.8 mm collar
  gap; B sticks out sideways and drags on the ground, so it was rejected. A's only "fail" was cloth going under the floor
  while he lies dead (hidden by the floor).
- **Shipped: A** (`CapeChoice = Back.A` in `R36Regent.cs`), deep royal blue with pale gold edge, held at the gold shoulder
  clasps and skinned to his rig, so it follows him in every pose. Hem 0.65 m in guard, 0.31 m at sweep contact.
- Player (pass 4, seed 1): banners at 46 / 109 / 167 s, the Regent fell at 309 s, 0 exceptions; the enrage now shows the
  magenta blade. Rain ending: 0 exceptions. Sheets: `sheet_lineup_pass4.jpg`, `sheet_fight_pass4.jpg`.
- Fallback if the owner still dislikes it: set `CapeChoice = Back.D` and run `R36Regent.Build` (clean back plate, no cape).
- Note: in the pass 4 player his plate reads cooler/whiter than in pass 3 (pass 3 was warmer). The model colours are
  unchanged, so this comes from the hall/light lanes' lighting changes.

## Pass 5 dispatch

All 48 occupied Knight 03 atlas cells were checked against the native mesh. Build verifies all 256 cells of the replacement colour and finish maps. The broad plate faces use #1C1A20 and the lighter facets use #3A3842. Metallic is 0.60, smoothness 0.66. Normal plate self-light is zero so the light direction reads on the lacquer. Crown and fittings use #6B5230 bronze at 0.50 smoothness. Cape A and the tabard use #1E1430 with #3A2456 binding. The slit and the original sword-edge mask use #7C5CFF before the final magenta enrage.

Each pauldron carries the Dark Fortress `Prefabs/Props/SM_Prop_Skull_01.prefab` in #7A6D56 aged bone, embedded at the base and skinned to the outfit's own shoulder attachment. Both use the plate renderer material set, with matte bone in the finish atlas. Build retains the 3.20 m guard crown and 2.70 m grip-to-tip checks. The lineup samples each frame of the sweep and its contact time against both skull envelopes. The measured clearance, posed crown and reach are written to `measurements.txt`.

Run from the project root. Compare `high.png` with `high_keep.png` for the lacquer and silhouette under neutral and Pale Keep lighting. `material_states.png` shows the normal violet and enraged magenta in separate columns alongside tell, hit, frost and fade. The editor writes these files under `docs/shots/round36/regent/pass5/`. Player writes `Builds/Player_r36_regent/Gravemarch.exe`. The two visible runs below write fight stills, rain ending frames and a player log in their respective proof directories.

```powershell
$rel = 'docs\shots\round36\regent\pass5'
$fight = Join-Path $PWD "$rel\fight"
$rain = Join-Path $PWD "$rel\rain"
New-Item -ItemType Directory -Force -Path $fight,$rain | Out-Null
.\Tools\RunUnity.ps1 -Method R36Regent.Build -Log "$rel\Build.log"
.\Tools\RunUnity.ps1 -Method R36Regent.LineupPass5 -Log "$rel\Lineup.log"
.\Tools\RunUnity.ps1 -Method R36Regent.Player -Log "$rel\PlayerBuild.log"
$exe = '.\Builds\Player_r36_regent\Gravemarch.exe'
$save = Join-Path $PWD 'Builds\testsave_r36_regent'
& $exe -savedir "$save\pass5_fight" -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile "$fight\player.log" -autotest $fight -battles 1 -seed 1 -autotestProvince pale_keep -regentshots $fight | Out-Null
& $exe -savedir "$save\pass5_rain" -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile "$rain\player.log" -endingtest rain -endingshots $rain -endinginterval 0.25 | Out-Null
```

## Pass 6 dispatch

The pass 5 front and hall views established the approved lacquer and cloth. The shoulder skulls read as second heads, and their bounding box touched the sword at 0.033 s in the sweep. Pass 6 fits two outward-facing teeth from the owned Dark Fantasy `SM_Chr_Attach_Priest_Fangs_01.prefab` to each outer shoulder. They use the reserved aged-bone swatch at #5E5444. At the calibrated scale, the longer tooth measures 0.199 m end to end before embedding its base.

Build checks each tooth against the helmet silhouette in the front and high guard views. It also tests each seat against the full posed sword mesh through `l_sweep`, `l_leap` and `l_cleave` after two-hand IK. A seat that overlaps the helm or falls below 0.010 m from the sword is excluded. A shorter rear tooth can take its place. The lineup repeats the triangle measurements on the published spikes at 240 Hz or finer, with eightfold subdivision near the weapon. `measurements.txt` records each clip's closest point, time and world-space separation, plus the combined shoulder ornament height in guard.

Run these commands from the project root. The lineup writes its sheets and measurements into `pass6/`. The visible player runs write five fight captures and the rain ending frames to separate directories with their logs.

```powershell
$rel = 'docs\shots\round36\regent\pass6'
$fight = Join-Path $PWD "$rel\fight"
$rain = Join-Path $PWD "$rel\rain"
New-Item -ItemType Directory -Force -Path $fight,$rain | Out-Null
.\Tools\RunUnity.ps1 -Method R36Regent.Build -Log "$rel\Build.log"
.\Tools\RunUnity.ps1 -Method R36Regent.LineupPass6 -Log "$rel\Lineup.log"
.\Tools\RunUnity.ps1 -Method R36Regent.Player -Log "$rel\PlayerBuild.log"
$exe = '.\Builds\Player_r36_regent\Gravemarch.exe'
$save = Join-Path $PWD 'Builds\testsave_r36_regent'
& $exe -savedir "$save\pass6_fight" -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile "$fight\player.log" -autotest $fight -battles 1 -seed 1 -autotestProvince pale_keep -regentshots $fight | Out-Null
& $exe -savedir "$save\pass6_rain" -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile "$rain\player.log" -endingtest rain -endingshots $rain -endinginterval 0.25 | Out-Null
```

## Pass 5-6: the Blackened King (owner: "very white and angelic... it's the king of the demons and undead")
- Same model, cape A, 3.20 m size, sword, attacks. Recoloured in `R36Regent.Build`: plate #1C1A20 with #3A3842 bevels,
  metallic 0.60 / smoothness 0.66 (lacquer highlights), plate self-light removed (0); crown/trims tarnished bronze #6B5230;
  cape and cloth #1E1430 with #3A2456 edge; visor and sword edge cold violet #7C5CFF; the enrage magenta is unchanged.
- Pass 5 put Dark Fortress `SM_Prop_Skull_01` on both shoulders: too big and pale, read as a second head, touched the
  sword. Pass 6 replaced them with two short Dark Fantasy `SM_Chr_Attach_Priest_Fangs_01` points (#5E5444, longest
  0.199 m) on the left pauldron only (the right fit was unsafe and was dropped). Sword clearance: 0.33 m in l_sweep,
  0.49 m in l_leap.
- Player (pass 6, seed 1): banners at 49 / 108 / 157 s, the Regent fell at 282 s, 0 exceptions; rain ending 72 frames,
  0 exceptions. Sheets: `sheet_lineup_pass6.jpg` (front, side, back, sweep, high, high on a plum floor under moon and
  brazier light), `sheet_fight_pass6.jpg`, `sheet_rain_pass6.jpg`.
