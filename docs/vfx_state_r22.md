# VFX state, round 22 (FX lane): "what happened to the slash VFX??"

Owner, after playing the round-21 build. Status: cause found and fixed on the FX side; **proved in the player** (Core A's `Builds/Player_r22`, built
with this fix), all four types, third person and the war-table zoom. This lane did not build the player.

## What was wrong (checked one by one)

| Suspect | Result |
|---|---|
| Hook not installed | **No.** `GMFxWeaponHook` fills `WeaponFx.Swing` / `Hit` before the first scene; `Hero.ResolveTyped` calls it on every typed swing. The owner's log (`AppData/LocalLow/Gravemarch/Gravemarch/Player.log`, 2026-11-21 17:19) has no errors, and `GMFxWarmup` drew 147 effects. |
| Keys missing from the library | **No.** `swing_sword`, `swing_axe`, `swing_greatsword`, `swing_sword_thrust`, `mace_blow`, `mace_ring`, `hit_spark` are all in `GMCoreLibrary.asset` after the final regeneration. |
| Core A's `dir` / stab change | **Not the cause of "gone".** `dir` only picks the sweep direction. The stab rule turns a swing into the thrust line only for clips measured as stabs: of the clips the typed movesets use, only `w_sword_thrust` (the sword's heavy, already a thrust) is flagged; `h_a3` / `h_stab` are round-19 clips. Every combo swing of the four types still draws its arc. |
| Arcs drawn but invisible | **Yes: seen edge-on.** The arcs are flat bands in the ground plane, authored and approved from the war-table camera (pitch 50). The round-21 build's default camera is third person (pitch 14, 6.4 m behind): from there a flat band is seen almost edge-on and shrinks to a thin hairline. Proof: `docs/shots/round22/vfx/player_before_r21_sword/combo_after_game/` and `..._axe/` (frames from the round-21 PLAYER, `-clipset combo -weapon sword|axe`): the arcs are there, as faint lines. The approved preview takes were all from the war-table and a 32-degree close camera, so this never showed in the shots. |

## The fix (FX side only; no Core change needed)

`FX/Runtime/GMFxSwing.cs`: the arc's plane now **leans toward the camera** by as much as the view is low:
`lean = clamp(52 - camera pitch, 0, 48)` degrees, about the axis across the line to the camera. From the war-table camera
(pitch 50+) nothing changes (the approved look); from third person (pitch 14) the band leans 38 degrees and reads as the
same crescent the owner approved. The camera is `GM.I.cam` (else `Camera.main`); the shape, reach and arc angle are
unchanged, so what is drawn still matches what hits (seen from above it is the same footprint, slightly foreshortened).
Applies to the sword crescent, the axe sweep and the greatsword half-ring and turn. The mace has no arc (its ground ring and
blunt burst read from any angle) and the thrust is a crossed streak; both unchanged. Also: Worn swings 0.65 -> 0.75 opacity.

## Proof so far (editor, the game's third-person camera: 6.4 m, pitch 14, FOV 62, shoulder 0.35)
- `docs/shots/round22/vfx/game_camera_before_after.png`: rows in pairs (before = flat arcs as in the round-21 build, after =
  leaning), sword, axe, greatsword; three swings each.
- Frame sequences: `docs/shots/round22/vfx/editor/<type>_combo_game_flat/` (before) and `<type>_combo_game/` (after);
  `<type>_combo_high_r22/` (the war-table camera, unchanged from the approved look).

## Player proof (`Builds/Player_r22`, `docs/shots/round22/vfx/`)
- **Close (third-person game camera)**, `-clipset combo -weapon <type>` (three dummies, the combo then the heavy):
  `player_close_sheet.png` (rows sword, axe, mace, greatsword), clips `clip_player_<type>_close.mp4`, frames
  `player_<type>_combo/combo_after_game/`. The sword's crescent, the axe's wide band, the greatsword's half-ring read as arcs;
  the mace's ground ring, crack and stagger rings as before.
- **War-table zoom**, `-clipset abilities -weapon <type>` (the Cleave take: 45 skeletons, auto-aim, the hero circling):
  `player_high_sheet.png`, clips `clip_player_<type>_high.mp4`, frames `player_<type>_high/ability_cleave/`. Same look as the
  approved round-20 takes (the lean is 0 at this pitch).
- **Before (the round-21 player)**: `player_before_r21_close_sheet.png`, `clip_player_before_r21_sword_close.mp4` /
  `_axe_close.mp4`: the same clip with edge-on hairline arcs.
- Note: the first sword and axe combo runs exited before the battle (logs stop after the Mono lines, while other agents'
  Gravemarch players were running); a re-run recorded normally.
- No war-table "combo" clipset exists, so the high proof uses the abilities clipset (auto-attack in a crowd); the zoom clipset
  does not swing.

## For Core A
- Nothing to change in Core: the fix is entirely in `FX/Runtime/GMFxSwing.cs` and is already in `Builds/Player_r22`.
- Optional: a `-clipset combo` variant with the war-table camera would make the high proof direct.
- `ClipCapture.cs` (lines ~600-607) did not compile at 18:20 (`Intent` used outside the scope where it is declared). It blocked
  one of my editor runs; it is your file, so I left it.
