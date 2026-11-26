# Core C state, round 31: the Pale Keep dais, Gallows Heath (pools, sky, the gallows tree), and The Rounds' slots and gates (World)

Briefs: `docs/briefs/r31_round.md` ("Core C"), owner notes 6 and 11–13 in `docs/briefs/r31_owner_review.md`; then the lead's
follow-up, `docs/briefs/r31_rounds_spec.md` sections 2, 4 and 8 (World's part). Test player: `Builds/Player_r31_corec`
(`GMR21C.PlayerR31` built Gallows Heath, Keep Terrace and the Pale Keep; `GMR21C.PlayerR31b` rebuilt Gallows Heath and ran
`WorldRounds31.Patch`, then built again). Nothing went into `Build/` or `Build_previous/`; no save touched.

## 1. Note 6: the Pale Keep dais "missing textures on the side and on the last step"

**What it was.** Not a missing texture: the dais (and every other box `TerraceBuilder.BoxMesh` makes: Keep Terrace's stairs,
cheeks, landings, the terrace core, plinths, kerbs, the throne's pedestal) had its four side faces wound inside out. From
outside, a side face was culled and the camera saw through it to the far face's dark back, lit from the wrong side; the
"last step" was the dais's own front face above the top step (0.75 to 1.0 m), invisible the same way. The three steps were
also stacked blocks whose sides lay in one plane and flickered.

**Changed** (`World/Editor/TerraceBuilder.cs`):
- `BoxMesh`: each face is wound to face its own normal; textures are laid in world metres (across and up on the sides, so
  the stone courses lie flat; across and along on tops). Applies to both Keep Terrace and the Pale Keep.
- The dais's steps are each their own tread (no shared planes).
- The dais uses `PaleKeep_DaisStone`: the Keep's stone tile (`KeepTerrace_StoneTile`) with a faint self-light of the same
  texture, so its shaded sides still read as stone courses, not black.
- The dais's green rune glow was a flat rectangle; it is now a soft, ragged pool (`WorldKit.SoftPoolTex`).

## 2. Note 11: Gallows Heath "square green stuff on the ground ... perfectly square"

**What it was.** The six grave-spawn pools at the cairns (`GravePool`): untextured additive quads, 2.2 x 1.4 m, flat green.
**Changed:** the pools use a soft pool texture with a ragged, uneven rim and a mottled inside (alpha clear well before the
quad's border), 3.4–4.0 x 2.6–3.2 m, a little stronger. Same green, same lights.

## 3. Note 12: "a seam in the sky"

**What it was.** Two things. (a) The sky material (`GallowsHeath_Sky`, Skybox/Panoramic) had `_Mapping = 0`, which is the
**6 Frames Layout**: the panorama was cut into cube faces with hard edges, and the material's keyword was on
(`_MAPPING_6_FRAMES_LAYOUT`). (b) The cloud noise did not wrap at the image's two edges, and the texture had mip maps, which
draw a dotted line where the panorama's u wraps.
**Changed** (`HeathBuilder.SunsetSky`): latitude-longitude mapping set by value and keyword; clouds read round a circle in
the noise plane (no edge, no fold); no mip maps on the panorama. The amber glow sits in the west, behind the low key light;
indigo above. Only this sky had the 6-frames keyword (checked every `.mat` in the project).

## 4. Note 13: "the tree in the middle is floating. there's no strings to hold the items"

**What it was.** `Put` places a prefab by its bounds: the dead tree's roots run 1.03 m (1.5 m at its scale) below its pivot, so
the trunk stood 1.5 m up in the air; and the bounds' centre (the crown, which leans 7 m to one side) was put on the rise, not
the trunk. The nooses, bodies, cages and lanterns were placed at fixed offsets in the air, with nothing above them.
**Changed** (`HeathBuilder.Gallows`):
- The tree stands by its own pivot (the trunk's foot) on the rise's top, 0.12 m sunk; its roots run on under the ground.
  Crown 9.6 m above the ground. The blocker `B_GallowsTree` is now on the trunk (it was 5 m away).
- Every hanging piece is hung from a real point: an upward probe (a 0.3 m sphere and a ray) against the host's own mesh finds
  a limb or arm with a clear drop under it; the piece's highest point goes under it and an owned strand joins them:
  - the tree: 2 bodies (`SM_Prop_Gallows_01_Body_01/02`) and 2 empty nooses (`SM_Prop_Noose_01`) on ropes
    (`SM_Prop_Rope_Hanging_01`) from limbs 5.6–6.9 m up, feet 2.3 m and loops 2.9 m above the ground; 2 hanging lamps
    (`SM_Prop_Lamp_Hanging_01`) on chains (`SM_Prop_Chain_01`);
  - the gibbets: the cage (`SM_Prop_Gibbet_01_Cage_01` / `SM_Prop_Cage_Small_01`) on a chain (`SM_Prop_Chain_02`) from the
    arm's far end (7.2 m up), floor 2.8 m above the ground; the third "gibbet" was a broken cage lying on the ground with a
    cage floating over it: it stays a broken cage on the ground, nothing over it;
  - the gallows: the body on a rope from the beam's middle (5.7 m up), feet 1.8 m above the ground;
  - lanterns on the gibbets and gallows are bracket lanterns fixed to the post's face (found by a level ray), not floating.
  All Dark Fantasy pieces. 10 ropes and chains. Report: `docs/import/heath_report.txt`.

## 5. For Core B (note 14, the tree vanishing up close)

- The gallows tree is **one MeshRenderer** (`GallowsTree`, `SM_Env_Tree_Dead_03` x1.5), **no LODGroup**, **no collider of its
  own**; the only collider is the capsule `B_GallowsTree` (r 1.1 m, 6 m) on the trunk at (0, 4) (until this round it stood 5 m
  from the trunk).
- Its bounds are **14.9 x 11.2 x 12.8 m** (the crown leans far to one side). `MergeShadows` sets its own shadow casting
  **Off** (its shadow is in a merged `ShadowProxy`).
- In `CameraOccluders` that makes it a candidate (under 30 m) and `big` (shadow Off), so it fades only when zoom > 0.3, and
  then by its **bounds** (expanded 0.9 m) against the camera-to-hero line; with shadow Off, "hide" is `forceRenderingOff`, so
  the whole tree goes. With bounds that large, a hero anywhere near the tree hides it in the high view. Round 27's
  `01_high_set_gallows_tree.png` shows exactly this: the tree gone, its hanging bodies left in the air.
- The hanging pieces (ropes, bodies, lamps, cages) are separate small renderers; they fade on their own bounds.
- Suggestion (Core B's call): test the tree by its mesh, not its bounds (a ray against a temporary mesh collider, as
  `TerraceProof`'s sweep does), or leave trees of this size out of the fade.

## 6. The Rounds: slots and gates (spec r31_rounds_spec sections 2, 4, 8; `World/Editor/WorldRounds31.cs`, report `docs/import/rounds_r31.txt`)

New, additive, in `World/BattleMarkers.cs`: `placeMiddle`, `gateA`, `gateB`, `holdGateA`, `holdGateB`. New runtime component
`World/HoldGate.cs`: `Open(seconds = 2)` / `Close()`, `IsOpen`, `inside` (1.5 m in from the line, forward into the field),
`outside` (8 m out), `block` (its collider on the line, switched off when open). Leaves swing outward on their own hinges,
or a door lifts. **The field's edge barrier behind each gate stays** (the hero never leaves); spawn the Lord or the last
surge at `gateA/gateB` (`inside`) or walk them in from `outside`, as Core A prefers.

Gate piece everywhere: Dark Fantasy **`SM_Bld_Gates_Cemetary_02`** (barred double gate; its two leaves are their own meshes,
hinged at their pivots). No red or magenta on any gate. Cold Harrow's north gate is the existing Wight Gate (Dark Fortress
`SM_Bld_Wall_L_Gate_02`), whose own door slab lifts. Extra pieces: Dark Fantasy `SM_Bld_Fence_Cemetary_01/02`,
`SM_Bld_Fence_Pillar_Cemetary_01`, `SM_Prop_Barricade_02/03` (Vesper Abbey).

| Field | Slots (8; middle) | Gates |
|---|---|---|
| Gallows Heath | closest pair 22.0 m, all 8.0 m+ inside; middle (-6, 0) on the cart track's midpoint | A: south wall (15.1, -35), B: north wall (-23.5, 35); the dry-stone course and ruins open for them; 3.4 m high |
| Cold Harrow | closest pair 19.5 m, all 8.0 m+ inside; middle (0, -2.5), on the road 2.5 m south of the standard's pole | A: the south cemetery gates (swapped for `_02`, x1.55, 5.3 m, as before), B: the Wight Gate (its door lifts 5 m into the masonry; 4.5 m clear) |
| Vesper Abbey | closest pair **14.0 m**, **3.0 m** inside (the field is too small for 18 m / 8 m); middle (0, 6.4) on the road | A: across the road's foot on the south cap (z -11.2), B: across the road on the circle's line (z 24); each a cemetery fence rail to rail with the gate on the road, a barricade either side outside, and a box on the line. Fences now stand on both rails between the two lines too |

**Section 8 answers.**
- *Cold Harrow's path:* **yes.** A cobbled road (BattleBuilder `RoadX`) runs the whole field from the cemetery gates in the
  south fence (z -35.5) to the Wight Gate in the north wall (z 35.5), x about 0. Gates at its two ends; nothing painted.
- *Vesper Abbey's circle:* **30 m** round the hero's start (`GM.cs`: a March scene fought as a Hold gets `fieldRadius = 30`).
  But the field is really the road between the rails, 18 m either side, and the south cap is only **11.2 m** behind the
  start, so "about 35 m each way" cannot hold: the south gate is on the cap (z -11.2), the north gate on the line z 24 (where
  the 30 m circle meets the rails). Field 36 x 35 m.
- *Gallows Heath:* the spec says "SW and NE cut corners"; the cart track as built meets the wall at the **south wall**
  (x 15.1) and at the **north-west corner's end** (x -27, z 35). The gates are where the track meets the wall: south wall,
  and the north wall 3.5 m east of the corner (on one straight run).

## 7. Proof in the player (`docs/shots/round31/corec/`, harness `-terraceproof r31|rounds`; the HUD says "Cold Harrow" because the test swaps only the scene)

Final player: `Builds/Player_r31_corec` (second build). Checked myself, zoomed in on each fix. 0 exceptions in every run.

| What | Shots | Result |
|---|---|---|
| Dais from four sides at game camera height (front, east, west, south-east corner; mid zoom too; from its top down the steps) | `Battle_PaleKeep/r31_dais_*.png`, `sheet_palekeep_dais_r31.png`, zoom `Battle_PaleKeep/zoom_r31_dais_east_side.png` | every face shows the Keep's stone courses; the top step's riser and both sides solid; no flicker |
| Before (editor, old scene) | `editor/before_dais_*.png` | sides see-through, steps' sides green-tinted ghosts |
| Gallows Heath from high | `Battle_GallowsHeath/r31_heath_whole_high.png`, `r31_heath_top.png` | pools soft and ragged, tree on the rise, gates in the wall |
| Third person at the tree (south, east, south-west), game high | `Battle_GallowsHeath/r31_tree_*.png` | trunk on the ground; every body, noose and lamp on a rope or chain from a limb |
| Gibbets, gallows | `r31_gibbets_third.png`, `r31_gallows_third.png` | cages on chains from the arms, bodies on ropes from the beam, lanterns on the posts; broken cage on the ground |
| Grave pools | `r31_grave_pool_mid.png` | no square edge |
| Sky at the old seam (yaw 226, up 12 and 30 degrees; and in third person) | `r31_sky_old_seam_y226*.png`, zoom `zoom_r31_sky_old_seam_centre.png`, `r31_sky_old_seam_game_third.png`; editor sheets `editor/sheet_sky3.png` (8 views) vs `editor/before_sky_y260.png` | no line, no cube-face wedge, no fold |
| Sheet | `sheet_heath_r31.png` | |
| The Rounds, each field: high view with the 8 slots (white columns, middle cyan) and both gates; each gate from inside (third and mid); pushed against each gate; each gate opening and open | `rounds_GallowsHeath/`, `rounds_ColdHarrow/`, `rounds_VesperAbbey/` (`rounds_01..04_*`), sheets `sheet_rounds_{GallowsHeath,ColdHarrow,VesperAbbey}.png`, logs `*/terrace_proof.txt` | **6 of 6 pushes held** (0.88–1.23 m inside the gate's line), no collider between camera and hero at any gate; all 6 gates opened in 2 s, their colliders off |
| Vesper Abbey's road barred at both ends, from the centre | `rounds_VesperAbbey/rounds_05_vesper_from_centre_{north,south}.png` | fence rail to rail at both ends, gate on the road; the road and abbey seen beyond the north gate |
| Cold Harrow's path (exists; nothing painted) | `rounds_ColdHarrow/rounds_01_high_slots_gates.png` | the cobbled road runs gate to gate |

## 8. Shared code touched (owners told)
- `World/Editor/TerraceBuilder.cs`, `HeathBuilder.cs`, `WorldKit.cs` (+`SoftPoolTex`), new `CoreCR31.cs`, `WorldRounds31.cs` (mine).
- `World/BattleMarkers.cs` (additive), new `World/HoldGate.cs` (runtime; Core A calls `Open`).
- `Core/Scripts/TerraceProof.cs` (mine): modes `r31` and `rounds`. `Core/Editor/GMR21C.cs` (mine): `PlayerR31`, `PlayerR31b`.
- Scenes rebuilt: Battle_GallowsHeath, Battle_KeepTerrace, Battle_PaleKeep. Patched in place: Battle_ColdHarrow, Battle_VesperAbbey
  (a `Rounds` group, new slots; Cold Harrow's south gate swapped).

## 9. Open points
- **Core B (note 14):** the gallows tree still vanishes in the high camera near it (`Battle_GallowsHeath/r31_tree_game_high.png`:
  hero 10 m south, zoom 1, tree gone, its ropes and bodies left). Cause in section 5. Not changed by me.
- **Core A:** read `placeSlots` / `placeMiddle` / `gateA` / `gateB` / `holdGateA` / `holdGateB`; call `holdGate.Open()` at 5:50.
  The edge barrier behind a gate stays: spawn the Lord and the surge at the gate's `inside` marker (or walk them from `outside`
  only if you also lift the barrier there).
- **Vesper Abbey** cannot hold 8 slots 18 m apart and 8 m inside: best fit is 14.0 m apart, 3.0 m inside (field 36 x 35 m).
  Lead's call: accept, or fewer slots there.
- **Gallows Heath's gates** are on the south wall and the north wall by the north-west corner (where the track really meets
  the wall), not the SW and NE cut corners the spec names.
- **Cold Harrow:** the red standards beside the south gate are round 15's camp colours, not on the gate. The Wight Gate's
  door keeps its merged shadow when lifted (night, faint). A rebuild of Cold Harrow by `BattleBuilder` must be followed by
  `WorldRounds31.Patch` (as `PlayerR31b` does).
- **Gallows Heath's sky** is now true latitude-longitude: the amber glow sits in the west, with more indigo elsewhere than the
  old cube-face sky showed. The tree carries 2 hanging lamps (4 floating before; only 2 limbs had room); 3 lights fewer round it.
- **Keep Terrace** also changed (same `BoxMesh`): its stairs, cheeks and retaining walls now show their outer faces.
