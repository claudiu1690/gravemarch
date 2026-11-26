# Core C state, round 27: Gallows Heath, the Pale Keep, start corners and road ends (World)

Brief: `docs/briefs/r27_round3.md` ("Core C") and `docs/briefs/r27_round3_spec.md` sections 2 and 3, plus `r23_step5_spec.md`
section 4 (start corners, road direction). Test player: `Builds/Player_r27_corec` (`GMR21C.PlayerR27` builds all three
scenes, patches the markers, regenerates the core library, then builds). Nothing went into `Build/`; Core A does the final
build. Status: **done** (results in section 5).

## 1. Gallows Heath (`World/Scenes/Battle_GallowsHeath.unity`, built by `World/Editor/HeathBuilder.cs`)

- **Field:** a 70 x 70 m Hold, a square with 8 m corners cut, like Cold Harrow. The moor is painted at 4096 px over 200 m.
  - Rust grass with patches of purple heather, a broken two-rut cart track from the south-west to the north-east, and
    a bare ring under the gallows tree.
  - Swamp Marshland grass tufts and brambles (no colliders), rocks.
- **Three rises:** the middle one at (0,4) is 2.0 m high; the west (-17,-11) is 1.5 m; the east (18,-9) is 1.6 m.
  - The steepest 1 m step is 0.19 m, so all of it is walkable (walk grid steps up to 1.1 m).
  - The ground's collider is a mesh following the rises.
- **The set** (Dark Fantasy):
  - an 11 m gallows tree on the middle rise, with nooses and hanging bodies and a lantern;
  - three gibbets with cages and a large cage on the west rise;
  - two gallows with bodies and a cage on the east rise;
  - a broken cart on the track;
  - 40 dead trees in a band 2–7 m beyond the wall. They frame the field; none stands inside it.
  - six Pale Court cairns with green pools (the grave spawns).
- **Light, just after sunset:**
  - a painted panorama sky, amber at the west horizon through a dusky violet band to deep indigo above, with orange-lit
    cloud bands;
  - a warm low key from the west (amber, 9 degrees up); a cool indigo fill;
  - a lantern with a warm light on every gibbet and gallows;
  - warm brown fog, kept away from magenta (the enrage colour).
- **Crows:** no crow asset is owned. Two flocks of Synty's bats (`FX_Bats_01`) tinted near-black circle over the tree
  and the west rise.
- **Edge:** an unbroken dry-stone course, 0.55 m high and 0.8 m deep (exactly the barrier's footprint), following the ground
  on the field's line.
  - Ruined wall pieces (Dark Fantasy `SM_Bld_Wall_Ruin_01..05`, up to 1.2 m) stand on it for height.
  - The barrier is a 0.8 m box on the same line.
  - The moor, rocks and tall backdrop start 12 m beyond the wall.
- **Markers:**
  - `startCorners`: SW (-25,-25), SE (25,-25), N (0,27), each facing the centre; `heroStart` = SW;
  - `placeSlots`: 8 slots for the shrines, Warden, Reliquary and altar;
  - 10 edge spawns; 6 cairn graves.

## 2. The Pale Keep: Keep Terrace's boss dressing (`World/Scenes/Battle_PaleKeep.unity`, `TerraceBuilder.BuildBoss`)

- The same terrace, with a **dais 1 m high** where the far (north) stair was: 12 m wide, z 16.2 to 22.2, three steps
  across its front.
  - Its back edge carries the parapet standing on the dais. The barrier there rises from 0 to 2.4 m.
  - A faint green rune glow lies on its top.
- **The throne** (Dark Fortress `SM_Prop_Throne_01`) on a pedestal from the courtyard below, measured by the build:
  **front face 3.00 m beyond the edge, top 3.00 m above the terrace.** Two green wightfire bowls stand before it.
- **Markers:**
  - `bossSeat` (0,1,19.5) on the dais, facing south; `throne` (0,1,26.9);
  - `oathSpots` left (-13,0,4), right (13,0,4), near (0,0,-6);
  - `heroStart` (0,0,-16);
  - `stairSpawns` 3 (east, south, west); archer spots 4; the same six graves.
- **Camera rule:** 482 renderers rise above the terrace, 0 break it. The dais's parapet counts as parapet; shadow-only
  proxies are excluded. Report: `docs/import/palekeep_report.txt`.

## 3. Start corners and road ends (all fields; `World/Editor/WorldMarkers27.cs`, report `docs/import/markers_r27.txt`)

New `BattleMarkers` fields: `startCorners`, `roadEndStart`, `roadEndSite`, `placeSlots`, `bossSeat`, `throne`, `oathSpots`.
Every point is checked clear of blockers (1.6 m) and on the ground.

| Field | Markers |
|---|---|
| Cold Harrow (Hold) | SW (-22,-24), SE (22,-24), N (0,20), facing the centre; the original start (0,-30) unchanged |
| Gallows Heath (Hold) | SW (-25,-25), SE (25,-25), N (0,27) |
| Vesper Abbey (a Hold as a circle) | the original start (0,0,0) and two beside it at (11,6) and (-11,6). Keep the circle's centre at the original start |
| Blackfen, Cinderwick, Rimewatch (Marches) | `roadEndStart` on the site's island (Route_09: (0,196), (0,204), (6,186)), facing down the road; `roadEndSite` at the landing (Route_01), facing up the road. Reverse `route` for the waypoints |

Core A has all of these (messages sent).

## 4. Shared code touched (owners told)
- `World/BattleMarkers.cs`: the fields above (additive).
- `Core/Scripts/TerraceProof.cs` (mine): Gallows Heath steps (the high view from each start corner, third person facing the
  sunset, wall runs); the Pale Keep's dais spots in the camera sweep; shadow-only meshes left out of the sweep.
- `Core/Editor/GMR21C.cs` (mine): `PlayerR27`.

## 5. Proof in the player (`docs/shots/round27/core_c/`, harness `-terraceproof`, a still battle; the HUD says "Cold Harrow" because the test swaps only the scene)

| What | Shots | Result |
|---|---|---|
| Gallows Heath, the high view from each start corner | `heath/01_high_from_StartCorner_{SW,SE,N}.png`, `heath/01_heath_whole_high.png`, `sheet_heath_corners.png` | all three corners on the walk grid (4,330 m²) |
| Third person facing the sunset | `heath/02_third_facing_sunset.png`, `heath/02_mid_facing_sunset.png` | amber horizon, gallows and cages against it, indigo above |
| Gallows Heath beside Cold Harrow and Blackfen | `sheet_heath_vs_coldharrow_blackfen.png` | warm rust and amber moor; Cold Harrow green and grey stone; Blackfen warm road and teal fen |
| Gallows Heath wall runs (8 sides + 4 more) | `heath/03_edge_*`, `sheet_heath_wall_runs_third.png` | **12 of 12 held at the visible line**, each 0.88 m inside it; the first collider ahead is the wall's own box at 0.48 m |
| The Pale Keep: high view, four sides, edge runs incl. up the dais | `palekeep/*`, `sheet_palekeep.png`, `sheet_palekeep_edge_runs_third.png` | **12 of 12 held**; the run up the dais steps stops on the dais (y 1.06) 0.78 m from its parapet; no collider between camera and hero on any side |
| The Pale Keep 360° sweep (20 spots incl. the dais, its corner, before the steps; zooms 0, 0.5, 1; 24 turns) | — | **1,440 views, 0 cut** |
| Keep Terrace re-check (same builder) | `keepterrace/*` | 12 of 12 held; 1,224 views, 0 cut |

0 exceptions in every run.

### Fixes made from the shots (before the final build)
- **Gallows Heath: gaps in the wall.** The ruin pieces are thin and holed, so in some runs the hero stood in a gap with
  nothing visible ahead. Fixed with the unbroken dry-stone course on the barrier's footprint.
- **Gallows Heath: trees by the camera.** Dead trees inside the field stood between the camera and a hero at the wall.
  They now stand 2–7 m beyond it. The backdrop moved from 4 to 12 m beyond the wall.
- **Gallows Heath: sky and fog.** The first sunset glow was painted into the south: Unity's lat-long panorama has the
  west at u = 0. Fog and ambient read magenta, which is the enrage colour; they are now warm brown and amber.
- **The Pale Keep: the camera-rule check.** It flagged merged shadow-only proxies, which are not seen. They are now left
  out of the check and of the sweep.

### Lead's look notes on Gallows Heath (fixed; shots re-taken)

The first version's high view was one dim maroon sheet, and red ground fights the red kept for elites and bosses.

- **Ground:** golden rust and ochre grass (`A87A3C` / `CFA458`), not maroon. The heather patches are larger and
  readable from the high view, a muted mauve (`5E4A6E`) because bright purple turned magenta in the warm light. Darker
  peat bands cross the moor, and the cart track is lighter.
- **Light:** the warm low key from the west is stronger (2.3, 13 degrees up), so the rises cast long shadows. The
  ambient and the exposure are brighter. Fog starts at 95 m in warm amber-brown. The sky is unchanged (amber to indigo).
- **Set:** gibbets and gallows at 1.45–1.5x, cages at 1.35x. Three more lanterns round the gallows tree. Every lantern
  light is stronger (range 12 m, intensity 4.5), so each makes a warm pool.
- **Shots:**
  - the corners again: `sheet_heath_corners.png`;
  - the set at full zoom-out, the game camera beside the gallows tree, the gibbets and the gallows, plus the whole field
    from high: `sheet_heath_set_high.png`;
  - beside Cold Harrow and Blackfen: `sheet_heath_vs_coldharrow_blackfen.png`.
- **Re-check:** 12 of 12 wall runs still held; 0 exceptions.

## 6. Open points
- Holds now start in any of three corners (Core A seeds them). The places (FieldPlaces) still lay themselves out from the
  scene's start marker; `placeSlots` exist on Gallows Heath but FieldPlaces does not read them yet.
- Gallows Heath's crows are tinted bats; no crow asset is owned.
- The Vesper Abbey circle keeps its centre at the original start (Core A told).
