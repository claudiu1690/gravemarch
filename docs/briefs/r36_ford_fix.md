# Round 36: Redwater Ford, real water and a bridge that makes sense (Fable, 2026-11-26)

_For Codex Ford (`World/Editor/R35FieldFord.cs`, `Battle_RedwaterFord.unity`). Owner notes 1 and 2. Design only. I read
the builder and the round 35 shots; I did not render anything. Sizes, positions and shader values are **start values**:
the player-build shot decides. Shader property names are read from `Water_Swamp.mat`; check each one does what its name
says before trusting my number._

## What is wrong today (seen in `docs/shots/round35/corea/high_ford/35_high_060s.png`, `fields/pass5/ford_wide.png`)
1. **The water is a painted, still texture** (`Current` and `ShallowCurrent`, both `f.Paint`). Nothing moves. It is
   umber on an umber road, so road and river are one brown. The painted ripple rings and foam dashes read as chalk marks.
2. **The ground under it is flat**, so there is no depth, no shore and no darker deep water.
3. **The bridge runs the wrong way.** `DrownedBridge` lays it at yaw 80, along the river and *across* our road. A bridge
   crosses a river bank to bank. Ours crosses nothing, so it is just big blocks standing in water.

## The story the field must tell (one sentence)
**The old bridge crossed this river beside us; the Host broke it; its fallen stone and the gravel it trapped made a
shoal just downstream, and that shoal is the ford we wade.**

## Part 1: layout (note 2)

**Do not move the route.** `Way[]`, the 9 `Route_*` markers, the ambush/edge/grave spawns, `Site`, `CaptainSpot`, both
`RoadEnd_*`, the 11 m road, 10 m shelves, rails at 18 m, the gravel bar (radius 16) and the far-bank site all stay. The
river still flows east (+X) and the banks stay where `SouthBank`/`NorthBank` put them (about z = 0 and z = 162).

### The bridge: one straight line, bank to bank, upstream of the ford
- Axis: from south abutment **A = (-28, -4)** to north abutment **B = (-45, 166)**. Yaw about **-5.7°** (was 80°).
  It runs alongside our road on the west (upstream) side, never closer than 2 m to the west rail (tightest at
  `Route_05`, z = 108: bridge inner face x ≈ -35, rail x = -33). If the marker/obstruction check complains, slide the
  whole line 2 m further west; do not bend it.
- **Six bays** of 27.2 m (`SM_Bld_Bridge_L_01`, same fit as today), seven piers (`SM_Bld_Bridge_L_Pillar_01`):

| Bay (from the south) | z about | State | Pieces |
|---|---|---|---|
| 1 | -4 to 23 | **Standing.** Its south end sits on the bank; its north end is a broken edge over the water. | `SM_Bld_Bridge_L_01`, railings as today; the last 6 m of railing use `SM_Bld_Bridge_Railing_01_Damaged_01` |
| 2 | 23 to 50 | **Fallen.** The span lies in the river, tipped 18°, its east end 8 m downstream of the line (toward our road, but outside the rail). | `SM_Bld_Bridge_L_Broken_01` + `SM_Bld_Ruin_Bridge_02` |
| 3 | 50 to 77 | **Standing alone** on two piers in mid-river: the landmark. No way up, no fire on it. Moonlit only. | `SM_Bld_Bridge_L_01`, `SM_Bld_Ruin_Bridge_Pillar_Large_01` on one end |
| 4 | 77 to 104 | **Fallen**, in two pieces, one against the pier, one washed 10 m downstream to the edge of the gravel bar. | `SM_Bld_Bridge_L_Broken_01`, `SM_Bld_Ruin_Bridge_02` |
| 5 | 104 to 131 | **Gone.** Only the two piers remain, the northern one broken short (sink it 6 m so 6 m stands). | piers only |
| 6 | 131 to 166 | **Standing**, held by the Host: their banner on each parapet end, one brazier bowl on the deck. | `SM_Bld_Bridge_L_01`, Dark Fantasy flag as the site uses, `f.Bowl` |

- All seven piers stand (pier 5 short). Each keeps its teal crystal at the foot and its light under the arch, as today.
- The washed-down blocks (bays 2 and 4) and 8 to 10 smaller pieces (`SM_Bld_Ruin_Bridge_02`, brick rubble already in
  use) lie **between the bridge and our road and a few just east of the road**, all outside the rails, thinning with
  distance from the bridge. This is what the high camera sees: bridge stone strewn downstream, getting smaller.
- Blockers: one `f.Wall` per standing pier only if it stands inside the walkable strip (none should).

### The two bridgeheads: where the high camera reads the story
The high camera shows about 12 m each side of the hero, so the bridge itself is mostly seen from the low camera. The
**forks** must tell it in the high view.

**South bank (the first screen):**
- The paved road (existing flagstone paint, slate `#71544B`) comes up from the south edge to `HeroStart` and **forks 6 m
  behind the hero** at about (0, -10):
  - the **paved** arm keeps its flagstones and curves north-west to abutment A, where it climbs a 10 m ramp onto bay 1.
    Three flagstone rows are visible on the hero's left in the first screen.
  - the **ford track** is what the hero stands on: flagstones stop, replaced by wheel ruts in shingle (`#966E48`) that
    run straight north down a gentle bank into the water at z ≈ 4.
- Across the paved arm, 8 m from the fork: a barricade (two of the existing planks/crate wreckage, one of our crimson
  standards beside it) so nobody wonders why we don't walk onto the bridge.
- At the water's edge on the track: two tall marker posts (existing towpath posts), one each side of the road, the
  first pair of the lantern line. The two canoes stay on the east side.

**North bank:**
- The track climbs out of the water at z ≈ 162 (`Route_07`, the stake line) as ruts in shingle and **joins the paved
  road coming down from abutment B** about 12 m north of the bank, at about (10, 174), before `Route_08`. From the join
  to the site the road is paved. The pyre stakes stay.
- The Host's barricade faces us across the *bridge* end too (planks, two stakes), with a brazier: they guard both ways
  in.

**Mid-river:** the gravel bar and wagon stay. Add one more wreck on the bar's west (upstream) edge: a second wagon or
cart tipped against the washed-down half of bay 4, so the bar reads as "where things that fell off the bridge end up".

### Names and text
No text change needed. If the lead wants one line under the field name: "The bridge is down. Wade the shoal."

## Part 2: water that reads as water from the high camera (note 1)

**Use the owned Synty water shader**, already in the game on Cold Harrow and Blackfen:
`Assets/Synty/PNB_Core/Shaders/Water.shadergraph`, starting from a **copy** of
`Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Materials/Water_Swamp.mat` saved as
`World/Generated/R36_RedwaterFord_Water.mat`. `PC_RPAsset` already has the depth and opaque textures on, which this
shader needs. **Delete both painted water layers** (`Wine-dark current`, `Running water over the ford stones`), the
painted ripple rings, painted wakes and painted reflections. Nothing that is meant to be water may be a still picture.

### 2.1 Colour: cold water over warm stone
Red is reserved, and brown-on-brown is what failed. The river becomes **dark blue-green**; the "red" of Redwater is the
rust clay of its bed, seen only in the shallows.

| Part | Hex | Shader slot (check the name) |
|---|---|---|
| Shallow water (over the ford, 0 to 0.3 m deep) | `#2F6F78` at about 45% opacity | `_Shallow_Color`, `_Shallows_Opacity` 0.45 |
| Deep water (0.8 m and more) | `#0A2630` | `_Deep_Color`, `_Water_Deep_Color` |
| Very deep (mid-channel, beyond the rails) | `#061820` | `_Very_Deep_Color` |
| Near / far tint | `#123A46` / `#1D5560` | `_Water_Near_Color` / `_Water_Far_Color` |
| Far water toward the horizon | `#0C2F4A` | `_Distant_Water_Color` |
| Foam (shore, stones, piers) | `#C9D6D2` | `_Foam_Color`, `_Shore_Foam_Color_Tint`, `_Shore_Wave_Color_Tint` |
| Moving streaks on top | `#9FC4CC` at 35% | `_Scrolling_Texture_Tint`, `_Top_Scroll_Color` |
| River bed under the ford (ground paint) | rust clay `#7A4630`, stones `#966E48` to `#B08A60`, gaps `#4A2A20` | ground texture, not the shader |
| River bed in deep water (ground paint) | `#1A2A2E` | ground texture |

`_Base_Opacity` 0.92. `_Smoothness` 0.9 so the moon and the lanterns glint on it.

### 2.2 Depth: lower the visible river bed (the collider stays flat)
The shader darkens with real depth and draws foam where things cut the surface, so the **visible** ground must dip.
`Ground` (the BoxCollider, top at y = 0) does not change: bodies walk as today.

| Zone (distance from the road centreline) | Visible bed height | What it gives |
|---|---|---|
| Road, 0 to 5.5 m | -0.06 to -0.14 m, stone crowns up to -0.02 | ankle-deep, stones clearly seen through pale water |
| Shelves, 5.5 to 15.5 m | falls from -0.14 to -0.30 m | a little darker, still see-through |
| 15.5 to 30 m | falls from -0.30 to -1.6 m | the water turns dark here: the ford's edge is drawn by depth alone |
| Beyond 30 m, and the main channel | -2.5 m | near-black blue-green |
| Gravel bar (radius 9 from its centre) | +0.05 to +0.12 m, dry | an island with a foam line round it |
| Banks | rise from -0.10 at the waterline to +0.4 m over 4 m | a real shore, the track cutting down through it |

- **Water surface: one flat mesh at y = +0.06 m** over the whole river (about 290 x 175 m), cut into tiles of about
  24 m so each tile picks up its own nearby point lights. Queue transparent, no shadow casting.
- Depth settings to start: `_Depth_Distance` 1.6, `_Deep_Height` 0.9, `_Very_Deep_Height` 2.2, `_Fade_Distance` 0.25
  (so the water edge on the bank is soft, not a hard line).
- Because feet stand at y = 0 and the water is at +0.06, every body is in to the ankle. Good.

### 2.3 Movement: the river flows east, visibly
- **Surface normals:** on (`_Enable_Normals` 1), `_Normal_Tiling` 0.12 (ripples about 1 m wide from the high camera:
  0.04 is far too big), `_Normal_Pan_Speed` 0.6, `_Normal_Intensity` 0.8, the noise layer at `_Normal_Noise_Tiling` 0.5.
  Direction +X.
- **Top scrolling texture:** `_Enable_Top_Scrolling_Texture` 1, direction (1, 0), tiling so one streak is about 0.4 m
  wide and 3 m long, opacity 0.35. A streak should cross the screen (about 24 m) in about 18 s: **1.3 m/s**.
- **Refraction wobble:** `_Enable_Distortion` 1, `_Distortion_Strength` 0.35, `_Distortion_Speed` 0.5. The ford stones
  must shimmer under the water. This is the single strongest "it's water" cue from above.
- `_Enable_Ocean_Wave` 0 (no vertex waves: feet must not pop in and out). `_Enable_Caustics` 0.
- **The test:** a still frame must show a colour and depth difference; two frames 0.5 s apart must differ everywhere
  on the water. If either fails, it is not done.

### 2.4 Foam and ripples at stones
- **Shore foam from depth** (`_Enable_Shore_Foam` 1, `_Enable_Shore_Wave_Foam` 1, `_Shore_Edge_Thickness` 0.25,
  `_Shore_Foam_Intensity` 0.8, `_Shore_Wave_Speed` 0.12): this draws a moving white line along both banks, round the
  gravel bar, and round **everything that breaks the surface**. So give it things to break on:
- **Real stones that stand out of the water** (no colliders, none inside the 11 m road):
  - on the two shelves, about one every 7 m each side, random: `PolygonDungeonRealms/.../SM_Env_Rock_Round_01..05` and
    `SM_Env_Rock_Flat_01..02`, scaled so 0.10 to 0.30 m shows above the water, 0.5 to 1.2 m across;
  - along both road edges (5.5 to 7 m out), a broken line of `SM_Env_Rock_Flat_01/02` and
    `PolygonDarkFantasy/.../SM_Env_Rocks_Small_01/02`: the ford's kerb. This is also the player's path guide.
  - beyond the rails, 12 to 15 bigger ones (`SM_Env_Rock_Medium_01..07`, 1.5 to 3 m), mostly upstream, between the
    bridge and the road.
- **A wake behind each big obstacle** (7 piers, the fallen spans, the wagon, the marker posts, the 15 big rocks): one
  flat quad 1.2 m wide by 6 m long on the downstream (+X) side at y = +0.07, same foam colour at 55% alpha, soft-edged,
  its texture scrolling +X at 1.3 m/s (the owned `PolygonGeneric/Textures/Generic_Water_Texture_02.png` or
  `WaterFallMask.png` on a simple unlit transparent scrolling material). Two quads in a narrow V behind the piers.
- **Ripple particles:** `PNB_Swamp_Marshland/FX/FX_Prefabs/FX_Water_Ripples_01` at 30 to 40 of the shelf stones and at
  every pier foot; tint `#C9D6D2`, alpha about 0.5. Fallback: `PolygonParticleFX/Prefabs/FX_WaterRipple_01`.
- **Could (Core's file, lead decides):** a small splash ring under the hero and enemies while their position is over
  water (`FX_Impact_Water_Ripple_01`, pooled, one per body per 0.4 s, hero always, enemies only within 15 m). It sells
  wading more than anything else, but it is not needed for the note.

### 2.5 Shoreline
- A **wet band** 1.5 m wide on the bank above the waterline: ground paint darkened 35% and shifted to `#5A3A2A`, with
  the shader's soft edge and foam line lapping over it.
- Reeds (existing `PNB` reed beds) in clumps on both banks outside the road, standing **in** the first metre of water.
- The track where it enters the water: ruts fill with water (two narrow strips of shallow colour reaching 3 m up the
  bank).

### 2.6 Light on the water
- Keep `MoonOverRedwater` as it is. The moon and the 14 road lanterns must make moving glints through the normals: this
  is why the surface is tiled (a single huge mesh loses most point lights to URP's per-object limit).
- No fake painted reflections. If the lantern glints are too weak, raise `_Smoothness` to 0.95 before adding anything.
- Mist stays beyond the rails. Add 6 low `FX_Fog_01` patches hugging the water under the standing bays, tint
  `#3E6A72`, alpha 0.12.

## Colour rules check
- No red anywhere in the water or the crystals (they stay teal `#3E9A93`). Rust clay `#7A4630` is orange-brown; if a
  shot shows it reading red beside an elite's mark, push it to `#70482E`.
- Never grey: the foam is green-white `#C9D6D2`, the deep water is blue-green, not black.
- Lit ground stays pale gold: the lantern pools now fall on warm stones seen through pale water, which should look
  better than today.
- Demons are red-brown; on blue-green water they separate far better than on umber. This helps note 5 on this field.

## Proof (player build, looked at by the lane)
1. High camera, four stills: the start (fork, barricade, track into the water), mid-ford about z = 60 (bay 3 in the
   top-left, stones with foam, depth edge), the gravel bar, the north bank (track out, join with the paved road).
2. Low camera, two stills: from the start looking north (the whole broken bridge line in profile on the left); from
   the bar looking back.
3. Two high-camera frames 0.5 s apart, side by side, to show the water moves.
4. One red-mark check: an elite with its red ring standing in the ford.
5. March autotest passes as before (`-autotestProvince redwater`): 9 route marks, 17 ambush spawns, both road ends.
6. Frame rate against round 35's `fps_ford` log. If the transparent water costs more than 10%, drop distortion first.
