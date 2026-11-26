# GRAVEMARCH: Map Spec, "Cold Harrow" (proof of concept)

_Written 2026-11-16 by the creative director for the engineer. One Pale Court province battlefield,
meant to be built by an editor script in phase 2. Palette and light intent are in
`CREATIVE_BRIEF.md` sections 2.1 and 3._

**What I verified and what I did not.** Every prefab path below was checked against the catalogues
in `docs/synty_catalog/`. I have **not seen any of these models**: the packs were still importing,
Unity had to stay closed, and the catalogues hold names only. So I do not know any prefab's size,
pivot or facing. The spec is written so that this does not matter: every placement says what the
piece is for and how big it should end up, and section 5 tells the builder how to measure and fit
each prefab. Where a named prefab turns out not to suit its job, swap it for a neighbour from the
same list and keep the layout.

---

## 1. The place

Cold Harrow is a parish grave-field below a gate of the Pale Court. The hero comes in through the
cemetery gates on the south side, up a mud road. The road runs north across an open field, between
four plots of leaning headstones, to a causeway lined with statues and the **Lich Gate**: a fortress
gatehouse with two towers, dark against a pale dawn sky. The dead come out of the gate, through
breaches in a ruined chapel wall to the east, down gullies in the western cliff, and out of the
graves themselves.

**Warm behind you, cold ahead:** the south gate and the two crypts carry tallow torches. The gate
and the causeway burn pale wightfire. The player can always tell which way is "theirs" by the colour
of the fire.

Why this shape:

- A third-person camera sits 5.2 m behind the hero. It sees a wedge of ground, not the whole arena.
  The map therefore has one tall landmark that is visible from everywhere (the gate), four mid-height
  markers at the compass points (gate, chapel ruin, cemetery gates, cliff), and an open middle.
- A horde reads best on plain ground. The middle 23 m is empty.
- Karrowfell's enemies move with a `CharacterController` straight at the hero, with no path-finding
  (`Enemy.cs` has no NavMesh). So nothing inside the field is a long wall. Every obstacle is a small
  round blocker that a body slides around.

---

## 2. Size, axes, units

- Playable area: 70 x 70 m with cut corners. x from -35 (west) to +35 (east); z from -35 (south) to
  +35 (north). Origin (0, 0, 0) is the banner in the middle of the field. y is up; the playable
  ground is flat at y = 0.
- Hero start: (0, 0, -30), facing north (+z).
- Arena for the existing spawn code: centre (0, 0, 0), radius 33.
- Widest clear sight line: 64 m from the south gate to the Lich Gate. Fog takes about 45% of the gate
  at that distance (section 9), so it reads as a shape, not a detail.

---

## 3. Top-down plan

One character is 1 m east-west; one row is 2 m north-south. North is up.

```
        x = -35       -25       -15        -5    0    5        15        25        35
z=+35  ^################################GGGGG################################^
z=+33  ^@@@@@@@     0                 o   1   o                 2     @@@@@@@^
z=+31  ^@@@@@@@                        . . . .                        @@@@@@@^
z=+29  ^@@@@@@@                     T           T                     @@@@@@@^
z=+27  ^        *             t        . . . .          t                    ^
z=+25  ^                            o           o                            %
z=+23  ^       t                       . . . .                               %
z=+21  ^                            T           T                     t      %
z=+19  ^                +              . . . .              +                %
z=+17  ^                  +                               +                  %
z=+15  ^              +     +          . . . .          +     +              %
z=+13  ^            +   +*+   +       :: ::: ::       +   +*+   +            %
z=+11  ^              +     +     :: : . . . . :: :     +     +             3%
z= +9  ^                +       ::                 ::       +                %
z= +7  ^9                 +    :       . . . .       :    +                  %
z= +5  ^                      :                       :                      %
z= +3  ^                     :         . . . .         :         RRR         %
z= +1  ^          RRR        :                         :                     %
z= -1  ^                     :         . .P. .         :                    4%
z= -3  ^                     :                         :                     %
z= -5  ^                      W        . . . .        A                      %
z= -7  ^                       :                     :                       %
z= -9  ^      t           +     ::     . . . .     ::     +          t       %
z=-11  ^                +   +     :: :         :: :     +   +                ^
z=-13  ^8           + +  *+           :. .:. .:           +*  + +            ^
z=-15  ^                +   + +                       + +   +                ^
z=-17  ^              +   +            . . . .            +   +              ^
z=-19  ^                +                                   +                ^
z=-21  ^                          o    . . . .    o                 *        ^
z=-23  ^                                                                     ^
z=-25  ^        t                CCC   . . . .   CCC               t         ^
z=-27  ^                                                                     ^
z=-29  ^@@@@@@@           t            . .H. .            t           @@@@@@@^
z=-31  ^@@@@@@@                                                       @@@@@@@^
z=-33  ^@@@@@@@     7                 o. .6. .o                 5     @@@@@@@^
z=-35  ^================================SSSSS================================^
```

| Mark | Meaning |
|---|---|
| `#` `G` | North fortress wall; `G` the Lich Gate |
| `%` | East side: ruined chapel wall (z -8 to +26) |
| `^` | Cliff (west side; east side outside the chapel wall) |
| `=` `S` | South cemetery fence; `S` the cemetery gates |
| `@` | Corner rock masses |
| `.` | Mud road and causeway |
| `:` | The hold ring, radius 13 (a ground marking, not an obstacle) |
| `P` | The hero's banner |
| `H` | Hero start |
| `+` | Headstone |
| `C` | Crypt |
| `T` | Statue on a base |
| `R` | Ruin island |
| `A` `W` | Gallows; well |
| `t` | Large dead tree |
| `o` | Fire with a light (south: tallow; north: wightfire) |
| `1`-`9`, `0` | Spawn mouths S1 to S10 |
| `*` | Grave-burst spawn points |

---

## 4. Coordinate table

All positions are (x, z) in metres at y = 0. "Blocker" is the collision the builder adds (section
6); the prefab itself carries none. Prefab groups (the letters in the Prefab column) are listed in
section 5 with full paths.

### 4.1 Perimeter

| Id | What | From / at | To | Prefab group | Target size | Notes |
|---|---|---|---|---|---|---|
| P-N | North fortress wall | (-35, 35.5) | (35, 35.5) | WALL | About 9 m high | Tiled run with a 7 m opening centred on x = 0 for the gate piece. Two posterns: door pieces centred at x = -22 and x = +22. Use 2 or 3 damaged pieces among the plain ones, not next to the gate |
| P-GATE | The Lich Gate | (0, 35.5) | | GATE | Opening about 6 m wide, 7 m high | Faces south. The portcullis (GRATE) fills the opening; it is the breakable part in objective B |
| P-TW | Gate towers | (-8.5, 36.5), (8.5, 36.5) | | TOWER | 15 to 17 m high | 1 m behind the wall face so the joints are hidden. They must be the tallest things on the map |
| P-BATT | Battlements | On top of P-N | | BATTLEMENT | | Only if the wall pieces have a flat top; skip otherwise |
| P-E | Ruined chapel wall | (35.5, -8) | (35.5, 26) | CHAPEL | 5 to 8 m high, uneven | Two breaches 6 m wide centred at z = +12 and z = -2 (leave gaps; put a ruin-end piece each side) |
| P-E2 | East cliff | (36.5, -35) to (36.5, -8), and (36.5, 26) to (36.5, 35) | | CLIFF | 8 to 12 m high | Also runs behind the chapel wall, 5 m further out, so the breaches look into rock and fog, not sky |
| P-S | Cemetery fence | (-35, -35.5) | (35, -35.5) | FENCE | About 2.2 m high | A pillar every fence length. Gaps 5 m wide centred at x = -22 and x = +22 (bent, missing railings) |
| P-SGATE | Cemetery gates | (0, -35.5) | | CEMGATE | Opening about 5 m | Open inward. The hero enters here |
| P-W | West cliff | (-36.5, -35) | (-36.5, 35) | CLIFF | 8 to 12 m high | Two gullies 6 m wide centred at z = +8 and z = -14: gaps between cliff pieces with a rubble ramp and fog behind |
| P-C1..4 | Corner rock masses | (-31, 31), (31, 31), (-31, -31), (31, -31) | | ROCK | Each mass about 12 m across, 5 to 9 m high | 3 or 4 rocks per corner, overlapping. They cut the corners so the arena has no dead pockets |

### 4.2 Inside the field: things with a blocker

| Id | What | Position (x, z) | Yaw | Prefab group | Target size | Blocker radius |
|---|---|---|---|---|---|---|
| F-BAN | The hero's banner | (0, 0) | Flag faces south | FLAGPOLE + HEROFLAG | 6 m high | 0.4 |
| F-CR1 | West crypt | (-8, -25) | Door faces east (toward the road) | CRYPT | About 5 x 6 m, 4.5 m high | 3.2 |
| F-CR2 | East crypt | (8, -25) | Door faces west | CRYPT (the other variant) | Same | 3.2 |
| F-ST1 | Statue | (-6.5, 21) | Faces east (toward the causeway) | STATUE on STATUEBASE | 5 m high in total | 1.6 |
| F-ST2 | Statue | (6.5, 21) | Faces west | STATUE on STATUEBASE | 5 m | 1.6 |
| F-ST3 | Statue, damaged | (-6.5, 29) | Faces east | STATUE (damaged variant) on STATUEBASE | 5 m | 1.6 |
| F-ST4 | Statue | (6.5, 29) | Faces west | STATUE on STATUEBASE | 5 m | 1.6 |
| F-RU1 | West ruin island | (-23, 1) | Any | RUIN (2 or 3 pieces clustered) | About 5 m across, 3 to 5 m high | 2.8 |
| F-RU2 | East ruin island | (24, 2) | Any | RUIN | Same | 2.8 |
| F-GAL | Gallows | (12, -5.5) | Beam runs north-south | GALLOWS | About 4.5 m high | 1.4 |
| F-WEL | Well | (-12.5, -4.5) | Any | WELL | About 2.2 m across | 1.2 |
| F-TR1..10 | Large dead trees | (-27, 22), (-12, 27), (14, 26), (28, 21), (-28, -8), (-26, -25), (27, -10), (25, -26), (-16, -30), (16, -30) | Random | TREE | 7 to 10 m high | 0.6 each |
| F-HS | Headstones, 4 plots of 12 | See 4.3 | See 4.3 | HEADSTONE | 1.0 to 1.6 m high | 0.45 each |

Checked by script: the smallest gap between any two blockers is 1.7 m (between headstones in a
plot); every spawn mouth has at least 6 m of clear ground around it; nothing but the banner stands
within 11.5 m of the centre.

### 4.3 Headstone plots

Four plots, centred at NW (-17, 13), NE (17, 13), SW (-17, -14), SE (17, -14). In each plot the
stones stand in 3 files of 4, and **the files point at the centre of the field**, so the lanes
between them are 3.4 m wide and lead the eye (and the horde) inward.

For a plot centred at C: let r = C / |C| (the unit vector from the origin to the plot) and
k = (r.z, -r.x) (r turned 90 degrees). The twelve stones are at

```
C + a * r + b * k     for a in {-3.9, -1.3, +1.3, +3.9} and b in {-3.4, 0, +3.4}
```

Each stone faces the origin (yaw = atan2(-x, -z)), then gets a random yaw offset of up to 12 degrees
and a random lean of up to 8 degrees, with a fixed random seed. Pick the prefab at random from
HEADSTONE with the same seed. For a check, the NW plot comes out as: (-16.0, 7.9), (-13.9, 10.6),
(-11.8, 13.3), (-18.0, 9.5), (-16.0, 12.2), (-13.9, 14.9), (-20.1, 11.1), (-18.0, 13.8),
(-16.0, 16.5), (-22.2, 12.7), (-20.1, 15.4), (-18.0, 18.1).

In each plot, replace one stone (the one nearest the plot centre is fine) with a TOMB (a stone
chest, blocker radius 1.1) and lay one COFFIN beside an open GRAVE at the plot centre. The open
grave is where that plot's grave-burst spawn comes out.

### 4.4 Lights and fires

| Id | Position (x, y, z) | Prop | Flame | Light |
|---|---|---|---|---|
| L-S1, L-S2 | (-3.5, 2.2, -33), (3.5, 2.2, -33) | TORCH on the cemetery gate pillars | FIRE_WARM | Tallow `#E0A050`, range 9, intensity 2.2 |
| L-S3, L-S4 | (-8, 2.4, -21.5), (8, 2.4, -21.5) | LANTERN hung on the north face of each crypt | (none, emissive) | Tallow, range 7, intensity 1.6 |
| L-N1, L-N2 | (-4.5, 1.4, 33), (4.5, 1.4, 33) | BRAZIER each side of the gate | FIRE_COLD | Wightfire `#9FD3E6`, range 10, intensity 2.5 |
| L-N3, L-N4 | (-6.5, 1.4, 25), (6.5, 1.4, 25) | BRAZIER on the causeway, between the statue pairs | FIRE_COLD | Wightfire, range 8, intensity 2.0 |

Point lights, no shadows, with a 6% brightness flicker (smooth noise at about 6 Hz). Braziers get a
blocker of radius 0.5. Eight point lights in total; do not add more.

### 4.5 Dressing with no blocker (all optional, all cheap)

Nothing here is taller than 0.4 m inside the hold ring.

| What | Where | Prefab group | Count |
|---|---|---|---|
| Road stones | Along x = 0 from z = -34 to z = +34, scattered within 3.5 m of the axis, denser on the causeway (z > 14) | PATHTILE | 50 to 70 |
| Grunge patches on the ground | Under the plots, around the crypts, at each spawn mouth | GRUNGE | 20 |
| Bones and skulls | Inside the plots, at the foot of the gate, along the chapel wall. A few in the open field, lying flat | BONES | 40 |
| Dead grass tufts | Everywhere outside the road and the hold ring, sparse; denser along fence and cliff | GRASS | 120 to 160 |
| Dead bushes and thorns | Against the cliffs and the fence only | BUSH | 25 |
| Small rocks | Foot of the cliffs, around the ruin islands | SMALLROCK | 30 |
| Rubble | Each breach, each gully, foot of damaged wall pieces | RUBBLE | 12 |
| Tattered Pale Court banners | Hanging on the north wall, one each side of the gate at x = -14 and x = +14, y = 6 | COURTBANNER | 2 to 4 |
| A broken wagon | (4.5, -31), just inside the south gate, off the road | WAGON | 1 (blocker radius 1.8) |
| Hold ring | Circle of radius 13 round the origin | Not a prefab: a ring decal or a strip mesh 0.25 m wide, colour `#C9D3DA` at 25% alpha (frost-white, like a line scratched in the rime). Brass `#C8A45A` at 50% while objective A is running | 1 |

### 4.6 Backdrop (outside the play area; no blockers, no shadows)

| What | Position (x, z) | Prefab group | Size |
|---|---|---|---|
| Far towers of the Pale Court | (-18, 56), (4, 64), (21, 53) | TOWER | Scaled up 1.6 times; they sit in fog as silhouettes |
| Wall continuing east and west of the arena | (-35 to -60, 35.5), (35 to 60, 35.5) | WALL | Same as P-N |
| Mountain line to the north | (0, 150) | MOUNTAINS | Scaled to span the horizon; its base hidden by fog |
| Hills east and west | (-95, 0), (95, 10) | HILL | |
| Dead tree line outside the fence | z = -40 to -48, x from -30 to 30, random | TREE | 14 trees, no blockers |
| Ground mist | Six cards, outside the hold ring only: at (-30, 20), (30, 18), (-30, -18), (30, -20), (0, 44), (0, -42) | MIST | Never inside 20 m of the origin |
| Frost fall | One emitter following the camera | SNOW | Sparse: about a third of the prefab's default rate |

---

## 5. Prefabs

Paths are relative to `Assets/Synty/` and were all found in the catalogues. Where a group lists
several, they are interchangeable variants: mix them with a fixed seed.

| Group | Paths |
|---|---|
| WALL | `PolygonDarkFortress/Prefabs/Buildings/SM_Bld_Wall_L_01.prefab`, `SM_Bld_Wall_L_02.prefab`, `SM_Bld_Wall_L_03.prefab` (same folder); damaged: `SM_Bld_Wall_L_Damaged_01.prefab`, `SM_Bld_Wall_L_Damaged_02.prefab`, `SM_Bld_Wall_L_Damaged_03.prefab`; posterns: `SM_Bld_Wall_L_Door_01.prefab` |
| GATE | `PolygonDarkFortress/Prefabs/Buildings/SM_Bld_Wall_L_Gate_01.prefab` (try `SM_Bld_Wall_L_Gate_02.prefab` and `SM_Bld_Wall_L_Gate_03.prefab` and keep the one with the widest opening) |
| GRATE | `PolygonDarkFortress/Prefabs/Buildings/SM_Bld_Drawbridge_Grate_01.prefab`; if it does not fit the opening, `PolygonDarkFortress/Prefabs/Buildings/SM_Bld_Door_Large_01.prefab` |
| GATE_BROKEN | `PolygonDarkFortress/Prefabs/Buildings/SM_Bld_Wall_L_Rubble_01.prefab` plus RUBBLE, shown when the gate breaks |
| TOWER | `PolygonDarkFortress/Prefabs/Buildings/SM_Bld_Corner_Tower_01.prefab`, `SM_Bld_Corner_Tower_02.prefab`, `SM_Bld_Corner_Tower_03.prefab` |
| BATTLEMENT | `PolygonDarkFortress/Prefabs/Buildings/SM_Bld_Battlements_01.prefab`, `SM_Bld_Battlements_02.prefab`, `SM_Bld_Battlements_03.prefab`, `SM_Bld_Battlements_Damaged_01.prefab` |
| CHAPEL | `PolygonDarkFantasy/Prefabs/Building/SM_Bld_Wall_Ruin_01.prefab` to `SM_Bld_Wall_Ruin_07.prefab`; ends at the breaches: `SM_Bld_Wall_Ruin_End_01.prefab` to `SM_Bld_Wall_Ruin_End_04.prefab`; one or two whole bays for contrast: `SM_Bld_Wall_Window_Tall_01.prefab` |
| FENCE | `PolygonDarkFantasy/Prefabs/Building/SM_Bld_Fence_Cemetary_01.prefab`, `SM_Bld_Fence_Cemetary_02.prefab`; pillars: `SM_Bld_Fence_Pillar_Cemetary_01.prefab` |
| CEMGATE | `PolygonDarkFantasy/Prefabs/Building/SM_Bld_Gates_Cemetary_01.prefab` (or `SM_Bld_Gates_Cemetary_02.prefab`) |
| CLIFF | `PolygonDarkFantasy/Prefabs/Environment/SM_Env_Cliff_Basalt_01.prefab` to `SM_Env_Cliff_Basalt_04.prefab`; `SM_Env_Rock_Cliff_01.prefab` to `SM_Env_Rock_Cliff_06.prefab` |
| ROCK | `PolygonDarkFantasy/Prefabs/Environment/SM_Env_Rock_01.prefab`, `SM_Env_Rock_02.prefab`, `SM_Env_Rock_03.prefab`; `SM_Env_Basalt_01.prefab` to `SM_Env_Basalt_05.prefab` |
| SMALLROCK | `PolygonDarkFantasy/Prefabs/Environment/SM_Env_Rocks_Small_01.prefab`, `SM_Env_Rocks_Small_02.prefab` |
| CRYPT | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Crypt_01.prefab`, `SM_Prop_Crypt_02.prefab`; door if the crypt has an open doorway: `SM_Prop_Crypt_Door_Chained_01.prefab` |
| STATUE | `PolygonDarkFortress/Prefabs/Props/SM_Prop_Statue_01.prefab`, `SM_Prop_Statue_02.prefab`, `SM_Prop_Statue_04.prefab`; damaged: `SM_Prop_Statue_03_Damaged_01.prefab` |
| STATUEBASE | `PolygonDarkFortress/Prefabs/Props/SM_Prop_Statue_Base_01.prefab` |
| RUIN | `PolygonDarkFortress/Prefabs/Environment/SM_Env_Ruin_01.prefab` to `SM_Env_Ruin_05.prefab`; or `PolygonDarkFantasy/Prefabs/Building/SM_Bld_Ruin_01.prefab` to `SM_Bld_Ruin_05.prefab` |
| GALLOWS | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gallows_01.prefab` (without the body pieces) |
| WELL | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Well_01.prefab` |
| TREE | `PolygonDarkFantasy/Prefabs/Environment/SM_Env_Tree_Dead_01.prefab` to `SM_Env_Tree_Dead_04.prefab`; `PolygonDarkFortress/Prefabs/Environment/SM_Env_Tree_Dead_01.prefab`, `SM_Env_Tree_Dead_02.prefab` |
| HEADSTONE | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Tomb_Stone_01.prefab` to `SM_Prop_Tomb_Stone_06.prefab`; `SM_Prop_Tomb_Stone_Basic_01.prefab`, `SM_Prop_Tomb_Stone_Basic_02.prefab` |
| TOMB | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Tomb_01.prefab`, `SM_Prop_Tomb_02.prefab` |
| GRAVE | `PolygonDarkFortress/Prefabs/Props/SM_Prop_Grave_01.prefab` |
| COFFIN | `PolygonDarkFortress/Prefabs/Props/SM_Prop_Coffin_01_Damaged_01.prefab` |
| FLAGPOLE | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Flag_Pole_01.prefab` |
| HEROFLAG | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Flag_Hero_01.prefab` (or `SM_Prop_Flag_Hero_02.prefab`, `SM_Prop_Flag_Hero_03.prefab`) |
| COURTBANNER | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Flag_Dark_Damaged_01.prefab` to `SM_Prop_Flag_Dark_Damaged_04.prefab`; or `PolygonDarkFortress/Prefabs/Props/SM_Prop_Banner_01.prefab` to `SM_Prop_Banner_05.prefab` |
| TORCH | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Torch_01.prefab` |
| LANTERN | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Lantern_01.prefab` |
| BRAZIER | `PolygonDarkFortress/Prefabs/Props/SM_Prop_Brazier_01.prefab` (variants `SM_Prop_Brazier_03.prefab`, `SM_Prop_Brazier_05.prefab`) |
| FIRE_WARM | `PolygonDarkFantasy/Prefabs/FX/FX_Fire_01.prefab` |
| FIRE_COLD | `PolygonDarkFortress/Prefabs/FX/FX_Fire_Blue_Small_01.prefab`; if it is too small or too blue, `PolygonDarkFortress/Prefabs/FX/FX_SpiritFire_01.prefab` |
| PATHTILE | `PolygonDarkFortress/Prefabs/Environment/SM_Env_Path_Tiles_01.prefab` to `SM_Env_Path_Tiles_05.prefab` |
| GRUNGE | `PolygonDarkFantasy/Prefabs/Environment/SM_Env_Grunge_01.prefab` to `SM_Env_Grunge_12.prefab` |
| BONES | `PolygonDarkFortress/Prefabs/Environment/SM_Env_Bones_01.prefab` to `SM_Env_Bones_06.prefab`, `SM_Env_Bones_Skull_01.prefab`, `SM_Env_Bones_Skull_02.prefab`; `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Bone_Pile_01.prefab`, `SM_Prop_Skull_Pile_01.prefab` |
| GRASS | `PolygonDarkFantasy/Prefabs/Environment/SM_Env_Plant_Grass_01.prefab`, `SM_Env_Plant_Grass_02.prefab`, `SM_Env_Plant_Grass_Patch_01.prefab` |
| BUSH | `PolygonDarkFortress/Prefabs/Environment/SM_Env_Bush_Dead_01.prefab` to `SM_Env_Bush_Dead_04.prefab`; `SM_Env_Thorns_01.prefab` to `SM_Env_Thorns_07.prefab` |
| RUBBLE | `PolygonDarkFortress/Prefabs/Environment/SM_Env_Rubble_Pile_01.prefab` to `SM_Env_Rubble_Pile_03.prefab`, `SM_Env_Rubble_Brick_01.prefab` to `SM_Env_Rubble_Brick_04.prefab` |
| WAGON | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Wagon_01_Damaged_01.prefab` |
| MOUNTAINS | `PolygonDarkFortress/Prefabs/Environment/SM_Env_MountainRange_01.prefab` |
| HILL | `PolygonDarkFantasy/Prefabs/Environment/SM_Env_BackgroundHill_01.prefab`, `SM_Env_BackgroundHill_02.prefab` |
| MIST | `PolygonDarkFantasy/Prefabs/FX/FX_Fog_01.prefab` |
| SNOW | `PolygonDarkFantasy/Prefabs/FX/FX_Snow_01.prefab` |
| SPAWNDUST | `PolygonDarkFantasy/Prefabs/FX/FX_Dust_Spots_01.prefab` |

Characters (for reference; the character build is the engineer's):

| Role | Path |
|---|---|
| Hero | One of `SidekickCharacters/Characters/FantasyKnights/FantasyKnights_01/FantasyKnights_01.prefab` to `FantasyKnights_06` |
| Horde | `SidekickCharacters/Characters/SkeletonSpecies/SkeletonSpecies_01/SkeletonSpecies_01.prefab` to `SkeletonSpecies_05`; `SidekickCharacters/Characters/FantasySkeletons/FantasySkeletons_01/FantasySkeletons_01.prefab` to `FantasySkeletons_04` |
| Captain (objective B) | `SidekickCharacters/Characters/FantasySkeletons/FantasySkeletons_05/FantasySkeletons_05.prefab` at 1.3 scale, or `PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Skeleton_HeavyArmor_01.prefab` at 1.3 scale |

I have not seen which Sidekick preset looks most like a marshal or a captain. Pick by eye in phase 2.

### 5.1 How the builder should place things it has never measured

1. **Measure first.** Instantiate the prefab, take the combined `Renderer.bounds`, and place it by
   the bounds: bottom centre on the target point. Do not trust the pivot.
2. **Fit to the target size.** If the table gives a height or width, scale uniformly so the bounds
   match it. Log any scale outside 0.7 to 1.5; that means the wrong prefab was chosen.
3. **Tile runs** (walls, fence, cliffs, chapel): measure each variant's length along the run; lay
   pieces end to end from A to B, choosing variants with the fixed seed; stretch the last few by up
   to 10% so the run ends exactly at B. Leave the listed openings empty.
4. **Facing.** Walls and fence face into the arena. If a piece comes out backwards, flip the whole
   group by 180 degrees (one constant per group at the top of the script).
5. **Log a report** (prefab, final scale, bounds) to `docs/import/` so the layout can be reviewed
   without opening the scene.
6. **Seed.** One integer seed for all random choices, so the map is the same on every build.

---

## 6. Ground, collision and camera

### 6.1 Ground

- One procedural mesh, 140 x 140 m, 2 m quads, centred on the origin. Flat at y = 0 for |x| and |z|
  up to 37. Beyond that it rises gently (up to 2.5 m at the edge, plus low noise) to meet the cliffs.
- One material using vertex colours (reuse Karrowfell's ground builder if it does this already).
  Three tones blended by masks: frosted dead grass `#5C6660` as the base; mud `#46403A` along the
  road (within 3.5 m of x = 0, with a wavy edge) and in a 4 m circle at every spawn mouth; grave soil
  `#3B3632` under each headstone plot (a soft 9 x 10 m patch) and around the crypts. Smoothness low
  (0.15) except the mud (0.35).
- No Unity Terrain. No Synty ground pieces for the main surface (their sizes are unknown and the
  joins would show); Synty supplies the stones, bones and tufts on top.

### 6.2 Collision

Props carry no colliders and no rigidbodies. After instantiating each Synty prefab, remove every
`Collider` and `Rigidbody` on it. Collision is a separate, small set of primitives under one
`Blockers` object:

- **Boundary:** four boxes, 1.5 m thick and 6 m high, with their inner faces at x = +/-35 and
  z = +/-35; and four more across the corners, from (+/-35, +/-27) to (+/-27, +/-35). The playable
  shape is an octagon. No gaps: the breaches, gullies, posterns and gates are sealed by the boundary
  (enemies spawn just inside it; see 7).
- **Interior:** one vertical `CapsuleCollider` per row in 4.2 with the listed radius, 4 m high
  (trees 6 m). Round, so bodies slide around them.
- **Why round and small:** the enemies have no path-finding. A long flat wall between an enemy and
  the hero would hold a crowd against it. If phase 2 finds enemies still catching on the crypts
  (radius 3.2), add a simple sideways steer when an enemy's forward probe hits a blocker; do not add
  walls.
- **Layers:** boundary, crypts, statues and ruin islands on the layer the camera sphere-cast uses, so
  the camera cannot pass through them. Trees, headstones, well, gallows, braziers and wagon on a
  layer the camera ignores; `CameraOccluders` already hides small meshes that come between the
  camera and the hero.

### 6.3 Readability from Karrowfell's camera

Camera: orbit, 5.2 m back, pivot 1.55 m up, FOV 60.

- Nothing inside the field is wider than 6.4 m, so the camera never loses the hero behind a prop for
  more than a moment.
- The four sides look different at a glance: north is a wall with towers and cold fire; east is a
  broken wall with window shapes; south is a low fence with warm fire; west is bare cliff and trees.
- From the centre, the tops of the gate towers must be visible above the fog. If they are not, raise
  the towers before thinning the fog.

---

## 7. Spawns

### 7.1 Spawn mouths (the horde walks in)

Positions are 1.5 to 2 m inside the boundary. Each mouth has 6 m or more of clear ground.

| Id | Position (x, z) | What the player sees | Used in |
|---|---|---|---|
| S1 | (0, 33) | The Lich Gate. The main mouth | A from the start; B only after the gate breaks |
| S2 | (22, 33) | East postern in the north wall | A, B |
| S3 | (34, 12) | North chapel breach | A, B |
| S4 | (34, -2) | South chapel breach | A, B |
| S5 | (22, -34) | Gap in the fence, south-east | A, B, from 0:45 |
| S6 | (0, -34) | The cemetery gates, behind the hero's start | A, B, from 1:30. Never while the hero is within 14 m |
| S7 | (-22, -34) | Gap in the fence, south-west | A, B, from 0:45 |
| S8 | (-34, -14) | South gully in the west cliff | A, B |
| S9 | (-34, 8) | North gully | A, B |
| S10 | (-22, 33) | West postern | A, B |

### 7.2 Grave bursts (the horde climbs out)

| Id | Position (x, z) | Where |
|---|---|---|
| G1 | (-17, 13) | NW plot, the open grave |
| G2 | (17, 13) | NE plot |
| G3 | (-17, -14) | SW plot |
| G4 | (17, -14) | SE plot |
| G5 | (-26, 26) | Lone grave under the north-west tree |
| G6 | (26, -22) | Lone grave in the south-east |

A grave burst gives a 0.8 s warning: a wightfire glow on the ground (a soft additive disc 3 m
across, `#9FD3E6`) and SPAWNDUST; then 4 to 8 skeletons rise with Karrowfell's `Entrance.Rise`.
Bursts are for surprise and are used sparingly: at most one every 12 s, and never at a plot the hero
is standing in.

### 7.3 Rules

- Target population, objective A: 40 alive at 0:00 rising to 300 at 3:00. (These are the design
  targets; the real ceiling is whatever the crowd test allows. Scale the curve, keep the shape.)
- A group is 6 to 14 skeletons at one mouth, spawned over about 1.5 s so they come through as a file,
  not a pop.
- Choose mouths at least 18 m from the hero. Prefer mouths outside the camera's view for ordinary
  groups, and **inside** the view for the big moments (the first wave, each elite, the final surge
  all come through the Lich Gate, where the player is meant to be looking).
- Use at least three mouths at once from 1:00, so the horde arrives as a ring, not a line.
- The existing code picks a random point on a circle (`center + ... * (radius - 4f)`). Replace that
  with this list. Keep the circle as a fallback only.

### 7.4 Flow check

Every mouth has a straight run toward the middle with no blocker wider than a tree in a 4 m
corridor. The pinches, with their clear widths (blocker edge to blocker edge):

| Pinch | Between | Clear width |
|---|---|---|
| South road | The two crypts (F-CR1, F-CR2) | 9.6 m |
| Causeway | The statue pairs (F-ST1/2, F-ST3/4) | 9.8 m |
| West side | The ruin island F-RU1 and the NW plot; F-RU1 and the SW plot | 6.6 m; 8.9 m |
| East side | F-RU2 and the NE plot; F-RU2 and the gallows | 6.4 m; 9.9 m |
| Plot lanes | Between files of headstones | 3.4 m (about three skeletons abreast) |

How the player uses them: with the back to a crypt or a ruin island, the horde can only come from
two thirds of the circle; standing in a plot thins the crowd into files, which is where line and
piercing skills pay off; the open middle is where area skills pay off. None of it is needed to win.
It is there so that an overpowered build has shapes to play with.

---

## 8. Objectives: two variants on the same map

Selected by one setting, `Objective = HoldTheField | BreakTheGate`, so the owner can try both. For
the POC, expose it as a stepper on the Hero select screen under the primary action ("OBJECTIVE:
Hold the Field / Break the Gate"), styled like an Options stepper (UI_SPEC 5.5).

### 8.1 A. Hold the Field (the default)

The plainest version of a province battle: plant the banner and outlast them.

| Time | What happens |
|---|---|
| 0:00 | The hero stands at (0, -30). Banner line: "HOLD THE FIELD". The hold ring turns brass. The first group comes through the Lich Gate (S1), in view |
| 0:00 to 3:30 | Population follows 7.3. HUD objective: "HOLD THE FIELD" with the time left, the bar filling |
| 1:10 | First elite, from S1. Elite bar |
| 2:20 | Second elite, from a chapel breach (S3 or S4) |
| 3:00 | Final surge: every mouth and two grave bursts at once. Banner line: "THE COURT EMPTIES ITS GRAVES" |
| 3:30 | Spawning stops. Every skeleton still standing collapses over 1.5 s (staggered, nearest first). Banner line: "THE FIELD IS YOURS". Result screen, "won", after 2 s |

Fail: the hero dies. The banner itself cannot be lost and standing in the ring is not required; the
ring is there to say "this is the place", and to give the owner something to react to.

> [!note] Inference
> Making the player stay inside the ring (progress only counts in the ring) would turn this into a
> real "hold" and would use the map's pinches more. It is one condition in code. I left it off by
> default because the owner's playtest praised free movement; it is worth one test run.

HUD timer: counts up from 0:00. The objective line shows the time left.

### 8.2 B. Break the Gate, then kill the captain

A battle with a direction: fight up the road and take the gate.

| Phase | What happens |
|---|---|
| Start | The portcullis (GRATE) is down. Banner line: "BREAK THE LICH GATE". The horde comes from every mouth except S1, and from the graves. Population rises to about 200 by 2:00 |
| The gate | The gate is a target with its own health, shown on the boss bar as "THE LICH GATE". It takes damage from the hero's attacks and skills like an enemy that does not move. HUD objective: "BREAK THE GATE" with the percentage left. Tune its health so a mid-strength build needs about 60 to 75 s of attention on it |
| Gate at 50% | An elite comes through the west postern (S10). Banner line: "THE GATE BUCKLES" |
| Gate at 0% | GRATE is swapped for GATE_BROKEN with one dust burst and a short camera shake. Banner line: "THE GATE IS BROKEN". S1 opens |
| The captain | The captain walks out of S1 with 12 guards. Boss bar: the captain's name. HUD objective: "KILL THE CAPTAIN". The horde keeps coming at about half rate |
| Captain dead | Spawning stops, everything standing collapses, banner line "COLD HARROW IS YOURS", result screen "won" |
| Pressure | No fail timer. From 4:00 the spawn rate rises by half ("THE COURT RALLIES"), so a slow build is squeezed rather than cut off |

Fail: the hero dies.

Engineering note: the simplest gate is a stationary `Enemy` with no AI, a large collider across the
opening, and no stagger or knockback. If the hero's hit detection only tests `Enemy`, that avoids a
second damage path.

A third setting, `KillTheCaptain`, costs nothing extra: start B with the gate already broken and the
captain already out at (0, 26). List it in the stepper if phase 2 has time.

### 8.3 Which to show the owner first

A. It needs no new systems and shows the horde, the build and the map. B shows what "a province
battle is a map with an objective" would mean, which is the open question in the hub.

---

## 9. Lighting, fog, sky, post-processing

All realtime; nothing baked, so the builder script can produce the whole scene.

| Setting | Value |
|---|---|
| Key light (directional, shadows on) | Rotation (28, 160, 0): light travels from north-north-west to south-south-east, 28 degrees above the horizon. Colour `#C4D2E4`, intensity 1.25. Soft shadows |
| Fill light (directional, **no shadows**) | Rotation (35, -15, 0): from the south, behind the default camera. Colour `#D8C2A0`, intensity 0.35. This is the "warm behind you" light: it keeps the hero's back and the enemies' fronts readable |
| Ambient (gradient) | Sky `#5A6A80`, equator `#414A56`, ground `#262A2F` |
| Fog | Exponential squared, colour `#6C7A88`, density 0.013. That is about 19% at 35 m and 46% at 60 m |
| Sky | A plain gradient: zenith `#2C3440`, horizon `#8C99A6`, with the horizon band brightest in the north. Use Karrowfell's sky if it can take these colours; otherwise `PolygonDarkFantasy/Prefabs/Environment/SM_Env_Skydome_01.prefab` with its material colours overridden (its properties are unverified). No moon, no stars |
| Camera | Far clip 260. Clear to the fog colour |
| Shadows | Distance 45 m, 2 cascades, 2048 map. Small dressing (4.5) casts none. Backdrop casts none |
| Point lights | The eight in 4.4, no shadows |

Post-processing (one global URP volume):

| Effect | Value |
|---|---|
| Tonemapping | ACES |
| Colour adjustments | Post exposure +0.1; contrast +10; saturation -15; colour filter `#EEF2F8` |
| Shadows, midtones, highlights | Shadows pushed slightly blue (0.94, 0.97, 1.06); highlights very slightly warm (1.02, 1.00, 0.98) |
| Bloom | Threshold 1.1, intensity 0.35, scatter 0.6, tint `#DCEBFF`. Only fire, eyes and skill effects should cross the threshold |
| Vignette | Intensity 0.22, smoothness 0.4 |
| Film grain | Thin, intensity 0.08 |
| Off | Chromatic aberration, motion blur, lens distortion. Depth of field off in play; on for the title and hero select (focus on the hero) |

Material grade. Synty's atlases are more saturated than this palette. In order of preference:

1. Each pack ships alternative materials (for example `PolygonDarkFantasy/Materials/Alts/PolygonDarkFantasy_01_A.mat`,
   `_B`, `_C`, and `PolygonDarkFortress/Materials/Alts/PolygonDarkFortress_Mat_01_A.mat`, `_B`,
   `_C`). Look at them in phase 2 and use the coldest, greyest set for each pack.
2. If the material has a base colour property, make **one** copy per pack (`GM_PaleCourt_Fantasy`,
   `GM_PaleCourt_Fortress`) multiplied toward `#C9CED4`, and assign it to every piece from that pack.
3. Otherwise leave the materials alone; the saturation cut in the post volume carries it.

Never tint per object: it breaks batching (section 11).

Enemy readability: skeletons keep their bone colour (the lightest thing on the ground) and get
wightfire eyes (emissive, above the bloom threshold). Elites and the captain add a wightfire rim.
Enemy attack tells stay red, as in Karrowfell: red is danger in the world and in the HUD.

---

## 10. Title and hero-select shots (same scene)

Starting values; adjust by eye.

| Shot | Camera position (x, y, z) | Looks at | Hero stands at | Notes |
|---|---|---|---|---|
| Title | (-2.4, 1.5, -34.2) | (1.5, 3.2, 10) | (1.4, 0, -29.5), facing north, three quarters from behind | The banner is moved to (3.0, -28.6) for this shot so it stands beside him. The gate towers should sit in the upper middle of the frame; the left third stays empty fog and ground for the title text. Ten idle skeletons at the causeway (z = 24 to 30) if it is cheap |
| Hero select | (0.6, 1.5, -26.0) | (0.9, 1.2, -30) | (1.0, 0, -30), facing the camera (south) | The camera now looks south: the hero is lit from behind by the dawn key (a rim) and from the front by the south torches. The hero sits just right of centre, between the roster and the detail column |

---

## 11. Performance

The crowd is the cost. The map must be nearly free.

- **Static batching:** every environment object is marked static (batching static at least). If the
  scene is assembled at runtime, call `StaticBatchingUtility.Combine` on the environment root once.
- **Few materials:** each Synty pack draws from one or two atlas materials. Keep it that way: at most
  one material variant per pack for this map, shared by every instance. No `MaterialPropertyBlock`
  and no per-instance colour, or the SRP Batcher stops batching those objects.
- **No physics on props:** no colliders, no rigidbodies (6.2). The whole map has about 80 primitive
  colliders (8 boundary, 11 large, 10 trees, 48 headstones, a few small).
- **Shadows:** casters are the walls, towers, crypts, statues, ruins, trees, headstones and
  characters. Dressing (4.5) and backdrop (4.6) have shadow casting off. With 300 skinned enemies,
  consider letting only those within about 20 m of the hero cast shadows.
- **Budgets for the environment alone** (to check in the frame debugger once it exists; I could not
  measure triangle counts): about 450 renderers, under 150 batches, under 300,000 triangles in view.
- **Particles:** at most 16 systems: 8 fires, 6 mist cards, 1 frost fall, 1 spare. Mist cards are
  large transparent quads; that is why there are only six and none near the fight.
- **Lights:** 2 directional (one with shadows) and 8 point lights without shadows. If the project
  uses URP Forward rather than Forward+, check the per-object light limit against the crypt and gate
  areas where three lights overlap.
- **Draw distance:** the backdrop is a handful of large static meshes in fog. Nothing else exists
  beyond 60 m.
- **No LOD work** for the POC; keep any `LODGroup` the prefabs already have.

---

## 12. Acceptance

1. Standing anywhere in the field and turning once, the player can name which way is north (the
   gate) without a map or compass.
2. Warm fire is only on the south side; cold fire only on the north.
3. With the horde at its cap, no enemy stays stuck on a prop for more than 2 s, and groups from any
   mouth reach the hero.
4. From the default camera the hero is never fully hidden for more than about half a second.
5. The picture is cold grey-blue: no green cast, no moon.
6. The environment adds under 150 batches with the crowd switched off.
7. Both objectives can be started from the hero-select stepper and both reach the result screen.

---

## 13. As built (phase 2, 2026-11-16)

Cold Harrow now exists: `Assets/Game/Editor/BuilderProvince.cs` builds
`Assets/Game/Generated/Prefabs/Province_ColdHarrow.prefab` and the preview scene
`Assets/Scenes/Province_Preview.unity`. Renders are in `docs/shots/map/`. The build report
(counts per group, materials, the gate's measured size) is `docs/import/province_report.txt`, and
the measurements of all 1,314 Dark Fantasy and Dark Fortress prefabs (size, pivot offset,
triangles, materials) are in `docs/import/province_survey.tsv`, with a thumbnail of each in
`docs/shots/survey/`.

The layout, the coordinates in section 4, the spawn lists and the light directions are as
specified. Where the real models forced a change, the build wins and this section records it.

### 13.1 What changed from sections 1 to 12, and why

| Spec | As built | Why |
|---|---|---|
| North wall about 9 m high | Fortress wall modules are 5 x 6 m. All of them are scaled 1.25, so the wall is 7.5 m plus battlements, about 10 m | One scale for every fortress piece keeps the brick size consistent |
| GATE: `SM_Bld_Wall_L_Gate_01` | `SM_Bld_Wall_L_Gate_02` at 1.25: 18.75 m wide, 15.7 m high, 8.5 m deep, portcullis face on the wall line | It is the widest of the three and already has a portcullis. The portcullis is its own child renderer, `SM_Bld_Wall_L_Gate_02_Door_01` (8.2 x 9.8 m): hide or swap that object when the gate breaks. GRATE and `SM_Bld_Door_Large_01` are not used |
| TOWER: `SM_Bld_Corner_Tower_01..03` | Towers are assembled from wall modules: a 6.25 m square, three levels (22.5 m), battlements, and the Dark Fantasy spire `PolygonDarkFantasy/Prefabs/Building/SM_Bld_Roof_Cap_Large_01.prefab`. About 34 m to the tip | The Corner Tower prefabs turned out to be small turrets that hang on a wall corner, not towers. The far towers in the backdrop use the same construction, larger |
| Posterns and spawn mouths S2, S10 at x = +/-22 | x = +/-19 | Where the door module falls in the wall run |
| CHAPEL: `SM_Bld_Wall_Ruin_01..07` | Bays of `SM_Bld_Wall_Window_Tall_01`, `_02`, `_03` (2.5 m wide, 3 to 6 m high), one rose window `SM_Bld_Wall_Window_Huge_01`, buttresses `SM_Bld_Buttress_Pillar_02`, and fallen arches `SM_Bld_Ruin_01` and `SM_Env_Ruin_03` at the breaches | The Wall_Ruin pieces are timber-and-plaster house walls, not church stone |
| STATUE: Dark Fortress statues on `SM_Prop_Statue_Base_01` | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Statue_02.prefab` (a winged mourning angel) three times and `SM_Prop_Statue_01.prefab` (a kneeling angel) once, scaled about 1.7, on plinths made from `PolygonDarkFantasy/Prefabs/Building/SM_Bld_Pillar_03.prefab` | The Dark Fortress statues are life-size soldiers and a helmet bust; the angels suit a graveyard and read at distance |
| HEROFLAG: `SM_Prop_Flag_Hero_01` | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Flag_Light_02.prefab`: bone-white cloth with a brass wreath | The Hero flags are bright blue. Bone and brass is the interface's "yours" colour (brief 2.4), so the banner and the HUD now agree |
| COURTBANNER | `PolygonDarkFortress/Prefabs/Props/SM_Prop_Banner_01.prefab`, `_02`, `_05`: black with a pale sigil | The Flag_Dark set is red with a skull sunburst, which reads as demons, not the Pale Court |
| South torches on the gate pillars; lanterns on the crypts | Four standing braziers (`SM_Prop_Brazier_04` with its coal insert, flame `PolygonDarkFantasy/Prefabs/FX/FX_Fire_01.prefab`) at (+/-4.6, -33.4) and (+/-5.0, -21.2) | The torch and lantern prefabs are hand-held or wall-mounted; a standing brazier reads better from behind the hero |
| North braziers | `SM_Prop_Brazier_03` with `FX_Fire_Blue_Small_01` at (+/-5.2, 33.2) and (+/-6.5, 25) | As specified, positions nudged to clear the gatehouse |
| GRAVE: an open grave | No open-grave prefab exists (`SM_Prop_Grave_01` is a small wooden cross). Each grave-burst point is a dark soil patch painted in the ground, with a broken coffin beside it in the four plots | |
| Well at (-12.5, -4.5), radius 1.2 | (-13.5, -5), radius 1.7 | The well is 3.6 m across |
| Gallows: one blocker, radius 1.4 | (12.5, -6): two blockers of radius 0.7, one per post. Bodies pass under the beam | The gallows is 6 m wide with nothing in the middle |
| Wagon at (4.5, -31) | (6.2, -31.2), radius 1.9 | Clear of the road |
| Ground: vertex colours | One 1024 x 1024 painted texture on a 160 x 160 m mesh (URP Lit) | URP Lit ignores vertex colours; a baked texture needs no custom shader |
| Grunge decals, thorns, mountain range | Not used | The mountains are invisible behind this fog; six background hills (scaled 5 to 7) give the far silhouette instead. Decals and thorns added nothing at gameplay distance |
| Six mist cards at the field edges | Four, outside the walls at about (+/-47, +/-20) | Inside the arena they washed out the horde at 15 m. Outside, they drift in through the breaches and gullies, so the spawn mouths are where the mist is |
| Frost fall follows the camera | One emitter over the whole field, in the prefab | The prefab is placed at a world offset by the game builder, so everything positional lives inside it |
| Material grade (alternative material sets, or one tinted copy per pack) | Synty's own materials, untouched | They render correctly in URP 17 and are already grey and muted; the post volume does the rest. A URP Lit copy (SyntyFix) breaks the tiling brick materials, so SyntyFix is **not** applied to the environment |
| Key 1.25, fill 0.35, post exposure +0.1 | Key 2.2, fill 0.55, post exposure +1.0 (colours and angles as specified) | Tuned by render; the first numbers were guesses at Unity's units |
| Small blockers on a layer the camera ignores | All blockers on Default | The game's ground and hit queries use Default. If the camera pops forward near headstones, exclude objects named `B_Stone_*` and `B_Tree_*` from the camera sphere-cast |

### 13.2 What is in the prefab

Root `Province_ColdHarrow` (with `ProvinceMarkers`, radius 33), origin at the banner, +z north.

| Child | Contents |
|---|---|
| `Ground` | The ground mesh with a `MeshCollider`, layer Default |
| `HoldRing` | The 13 m ring: its own unlit transparent material (`Assets/Game/Generated/Province/ColdHarrow_HoldRing.mat`); set `_BaseColor` to brass at about 50% alpha while Hold the Field runs |
| `Architecture` | North wall, gatehouse, towers, chapel wall, cliffs, corner rocks, fence and cemetery gates |
| `Props` | Banner, crypts, statues, ruins, gallows, well, trees, headstones, tombs, braziers, wagon |
| `Dressing` | Road stones, grass, bushes, bones, small rocks, rubble. No shadows |
| `Backdrop` | Far towers, hills, the tree line and rocks beyond the fence. No shadows |
| `Blockers` | 8 boundary boxes and the capsules, all named `B_*`, layer Default, static |
| `Lights` | 8 point lights, no shadows: `Light_Tallow_S1..S4`, `Light_Wight_N1..N4`. They do not flicker yet; a 6% flicker is a runtime script |
| `Fx` | 8 flames (`Flame_S1..N4`), `FrostFall`, 4 `Mist` |
| `Markers` | `HeroStart` (0, -30, facing north), `Banner` (0, 0), `Gate` (0, 35.1, facing south), `CaptainSpot` (0, 27), `Spawn_Edge_01..10`, `Spawn_Grave_01..06`. Each spawn marker faces the centre |

Spawn markers as built (x, z): Edge 01 (0, 32.5) the gate; 02 (19, 33) east postern; 03 (33, 12) and
04 (33, -2) chapel breaches; 05 (22, -33) fence gap; 06 (0, -33.5) cemetery gates; 07 (-22, -33)
fence gap; 08 (-33, -14) and 09 (-33, 8) gullies; 10 (-19, 33) west postern. Grave 01 to 04 are
the plot centres; 05 (-26, 26); 06 (26, -22).

### 13.3 Lighting

`BuilderProvince.ApplyLighting(Scene)` creates one root object, `Province_Lighting`, holding the
key light, the fill light and a global post volume, and sets ambient, fog and the sky material on
the scene. It deletes any earlier `Province_Lighting` first, so it can be called again. It sets
only global things; the eight fires are in the prefab. Assets it writes:
`Assets/Game/Generated/Province/ColdHarrow_Sky.mat` and `ColdHarrow_PostProfile.asset`.

### 13.4 Performance, measured

Counts from `docs/import/province_report.txt` (whole prefab, not "in view"):

| Group | Renderers | Shadow casters | Triangles |
|---|---|---|---|
| Architecture | 171 | 139 | 124,757 |
| Props | 106 | 94 | 110,927 |
| Dressing | 259 | 0 | 154,684 |
| Backdrop | 87 | 0 | 57,936 |
| Ground and hold ring | 2 | 0 | 12,992 |
| **Total** | **625** | **233** | **461,296** |

- 90 colliders: 89 blockers (8 boundary boxes, 81 capsules) and the ground mesh. No rigidbodies.
  Every collider that shipped on a Synty prefab was removed.
- 8 point lights without shadows; 13 effect objects (17 particle systems).
- Every environment object is flagged batching-static. Almost everything draws from three shared
  materials: `PolygonDarkFantasy_01_A` (Dark Fantasy atlas), `Brick_Large_01` and
  `PolygonDarkFortress_Mat_01_A` (fortress). 20 materials in total, most used a handful of times; no per-object tinting.
- Against the section 11 budgets: renderers are 625 against a budget of 450, and triangles are
  461,000 in total against 300,000 "in view". Both are over on paper. The whole map is never in
  view at once and static batching merges the renderers, so I have left it; if the frame debugger
  shows a problem, the cheap cuts are the grass (130 tufts, about 50,000 triangles) and the bone
  and skeleton props in Dressing (about 50,000).

### 13.5 Known gaps

- The renders use posed stand-ins for the hero and the horde; nothing was tested in play. Whether
  three hundred enemies flow round the crypts and through the plots (acceptance 3) is still open.
- Synty's fire and snow effects use the built-in `Particles/Standard Unlit` shader for some layers.
  They render in the editor under URP; check them once in a player build.
- Neither the flames' lights nor anything else flickers yet.
- No LOD groups exist on any of these prefabs, and none were added.
- Batch counts were not measured (that needs the frame debugger in a running editor).
