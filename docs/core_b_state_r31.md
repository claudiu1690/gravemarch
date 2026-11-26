# Core B state, round 31: the camera under the ground (note 9), the gallows tree (note 14)

Brief: `docs/briefs/r31_round.md` (Core B), owner's notes 9 and 14 in `r31_owner_review.md`. Status: **done, proven in the
player** `Builds/Player_r31_coreb` (`GMCoreBuild.PlayerR31CoreBTest` / `Quick`). Never `Build/`. Shots and logs:
`docs/shots/round31/coreb/` (test script `run.sh`: `tilt`, `tree`, `one NAME ARGS`).

## Note 9: "if i tilt the camera way up, i can see under the ground"
**Root cause (two parts).**
1. The tilt limit was -25 degrees (looking up). Third person sits 5.2-6.9 m behind a pivot 1.55 m up, so at -25 the lens
   was 0.65-1.4 m **below** the hero's feet on flat ground. Measured with `-oldtilt` (round 30's camera) at full tilt:
   the lens 0.6-1.7 m under the ground, in **every** frame of the run on all four fields (Cold Harrow 1735 / 1735 frames,
   Gallows Heath 1738 / 1738, Pale Keep 1040 / 1148, Rimewatch road 641 / 641).
2. The camera's collision ray could never see the ground: it counts a `TerrainCollider`, but no battlefield and not the
   map has one. Their ground is a mesh collider (on an object with no renderer, e.g. Gallows Heath's `Ground`) or floor
   pieces, so the ray passed straight through.

**Fix (`Core/Camera/CameraRig.cs`).**
- The tilt stops at **-10 degrees** (`R31MinPitch`): the lens stays about 0.4-0.65 m above the hero's feet on flat ground.
- **Ground keep** (`KeepAboveGround`, every frame, every zoom): the ground under the camera is found with a ray from 4 m
  above it straight down (from 4 m, so an arch or a gibbet beam overhead is never taken for the ground); ground means a
  `TerrainCollider`, any collider at least 12 m across both ways, or one named ground / floor / road / step / stair / dais
  / land, never World's invisible `B_*` blockers or the camera-only wall boxes. The camera is lifted to at least 0.5 m
  above it; the lift rises at once and eases back down over 0.25 s (no snap where a step passes under). Rotation is
  untouched, so the hero stays framed.
- **Conquest map** (`Core/Camera/MapPan.cs`): the map has no tilt; its eye is now also kept 1.5 m above the land under it.
  Measured: after the test drag and the closest zoom the eye is 33 m over the land (`map_drag.log`), so the map never came
  near the ground; the guard is there for future maps.
- `-oldtilt` keeps round 30 for before / after tests.

**Proof: full tilt up, third person, the camera turning 30 degrees a second** (`-camtilt -camzoom 0`, 25 s each):

| Field | Round 30 (`-oldtilt`) | Round 31 |
|---|---|---|
| Cold Harrow | lowest -1.10 m, 1735 / 1735 frames under | lowest **0.50 m**, 0 frames under |
| Gallows Heath | lowest -1.72 m, 1738 / 1738 under | lowest **0.50 m**, 0 under |
| The Pale Keep | lowest -1.09 m, 1040 / 1148 under | lowest **0.50 m**, 0 under |
| Rimewatch road (March, Redwater Ford) | lowest -1.10 m, 641 / 641 under | lowest **0.50 m**, 0 under |

- Shots: `tilt_<field>_new/shot_*.png` (4 headings each) and `tilt_<field>_old/`; side by side at 0:07:
  `tilt_<field>_old_left_new_right.png`. Per-shot numbers: `tilt_*/shots.txt`; whole-run numbers: `tilt_*/cam.txt`.
- Checked myself: old shots look up from under the ground (field undersides, enemies seen from below); new shots stand at
  the hero's knee height looking up at the field, ground everywhere under the view.
- Cold Harrow's shot at 0:07 has the camera beside a gate pillar (the hero at the edge); it is above the ground, but at
  that heading the pillar fills the left of the view. That is the wall collision as in round 21, not the ground.

## Note 14: "gallow heath - if i get close to the tree, it disappears"
**Root cause: the camera's occluder fade (`CameraOccluders`).** Not the near clip plane (0.1 m; the camera is never
closer than 8 m to the tree) and not LOD culling (`SM_Env_Tree_Dead_03` has no LODGroup). The tree is a "big" piece
(over 9 m), so from 30% zoom up it was switched off (shadow only) whenever its box, about 10 x 11 x 10 m and widened
0.9 m, touched the line from the camera to the hero. Walking up to it, the whole tree went off at once. Measured with
`-oldfade` (round 30), hero walking north to the trunk: with the round-30 tree it went off from 4.4 m; with Core C's
re-seated tree of this round from 2.5 m, and it stays off under its arms (the hanged bodies are left floating in the
air). At zoom 0 (third person) big pieces never fade, so there the tree stays either way.

**Fix (`Core/Camera/CameraOccluders.cs`).** A big set piece (a mesh renderer at least 5 m tall or 9 m long, not a shadow
proxy) now **fades to 45% over 0.25 s** instead of switching off, and fades back over 0.25 s when clear. Its materials
are swapped for see-through copies (same texture and tint; `Core/Camera/Resources/GM_OccluderFade.mat`, URP Lit
transparent, made by `GMR31CoreB.FadeMaterial`) and swapped back when it is clear. This applies to every big piece on
every field (towers, gates and the Keep's walls too), since the brief's rule is that big set pieces never pop out.
Smaller dressing switches off as before. 30% was tried first and read as a faint ghost on the rust ground; 45% keeps the
trunk and limbs readable while the hero shows through. `-oldfade` keeps round 30.

**Proof: the camera coming up to the tree** (`-camtree`: the hero walks from 18 m south of the trunk to 2.4 m from it,
camera facing north), Core C's re-seated tree of this round:
- **Three frames, round 30 on top, round 31 below** (hero 6.6, 2.5 and 2.4 m from the trunk):
  `tree_z1_three_frames_top_old_bottom_new.png` (zoom 1, the default) and `tree_z0.5_three_frames_top_old_bottom_new.png`.
  Checked myself: on top the tree is gone in frames 2 and 3; below it stays as a see-through tree, trunk and limbs
  readable, the hero and the horde visible through it.
- Full frames: `tree_z1_new/shot_10.0s.png`, `shot_12.5s.png`, `shot_13.5s.png` (and `tree_z1_old/`), the same for
  `tree_z0.5_*`.
- Third person (no change, the tree stays): `tree_z0_new/`.
- The tree's state per frame is in each `shots.txt`.

## Files changed (all Core B's)
- `Core/Camera/CameraRig.cs`: tilt limit, ground keep, `GroundBelow` / `IsGround`, test flags `-camtilt`, `-camtree`,
  `-camshots DIR`, `-camshotat`, `-oldtilt`; the ground line in `-camlog`.
- `Core/Camera/CameraOccluders.cs`: the partial fade, `-oldfade`, `StateOf` (test).
- `Core/Camera/MapPan.cs`: the map's ground guard, one log line after the test drag.
- New: `Core/Editor/GMR31CoreB.cs`, `Core/Camera/Resources/GM_OccluderFade.mat`.
- `Core/Editor/GMCoreBuild.cs` (shared): two lines, `PlayerR31CoreBTest` / `PlayerR31CoreBQuick`.

## For the lead / other lanes
- **Core A (final build):** the fade material is an asset now, so `PlayerR31Final` needs nothing new; if it is ever
  deleted, `GMR31CoreB.FadeMaterial` recreates it (without it the occluders fall back to switching off).
- **Core C:** no scene change was needed for note 14. The tree is named `GallowsTree` now; the camera does not depend on
  the name. The `B_GallowsTree` blocker does not affect the fade.
- Big walls on Cold Harrow and the Keep now fade to 45% in the high view instead of vanishing; worth a look in the
  lead's pass.

## Open
- The transparent copy writes no depth, so a faded tree can show its own far limbs through its near ones; at 45% this
  reads as a ghost of the tree, which is the intent.
