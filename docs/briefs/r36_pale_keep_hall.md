# Round 36: the Pale Keep becomes the Regent's throne hall (Fable, 2026-11-26)

_For the Keep lane (Codex + Opus). Owner note 9: "it looks the same as the keep terrace... needs more castle-like...
maybe a throne room and not outside". Design only. Prefab names were checked to exist under `Assets/Synty`; I did not
see them rendered, so sizes are **start values** and the stills decide. I read `TerraceBuilder.cs` (the boss variant),
`BattleRegent.cs` and the round 35 Pale Keep shots._

## The idea in one line
**The great hall of the Pale Keep, its roof long fallen in: you fight the dead king in his own throne room, under the
moon, in front of a huge window, between two rows of pillars and the statues of the kings before him.**

Why roofless: the camera is high (12 to 17 m up), the low camera turns freely, and the rain ending flies up and out
through the clouds. An open roof makes all three work and gives moon shafts across the floor.

## How it differs from Keep Terrace at a glance
| | Keep Terrace (Arena) | Pale Keep hall (boss) |
|---|---|---|
| Place | open rampart, parapets, siege gear, sky all round | **inside**: walls 14 m high on three sides, pillars, a window |
| Floor | teal-green slate, moss | **dark plum marble flags, gold inlay, a royal-blue runner** |
| Light | cool moon, torch pools | **warm candlelight below, cold moon shafts from above and the window** |
| Skyline | towers, battlements | **the great window with the moon in it, behind the throne** |
| Dressing | stores, gantries | chandeliers, king statues, banners, fallen feast tables, tomb slabs |

## What must not change (the fight keeps working)
Keep every marker exactly where `TerraceBuilder` (boss variant) put it, and `BattleMarkers` as is:
- Play floor: the 45 x 45 m square with cut corners, flat at y = 0, centre (0, 0, 0), `radius` 21, `halfExtents` (22.5, 22.5).
- `HeroStart` (south), `BossSeat` (0, dais height, 19.5), `Throne` (0, dais height, 26.9),
  `OathSpot_Left` (-13, 0, 4), `OathSpot_Right` (13, 0, 4), `OathSpot_Near` (0, 0, -6).
- The three stairs the banner-bearers and the court use (east, south, west; 8 m wide, heads on the floor's edge), the
  grave spawns, the ward boxes, the ground collider and the blockers' rule (see Collision below).
- **Do not run `TerraceBuilder`** (standing rule). Write a new editor script (suggest `World/Editor/R36KeepHall.cs`)
  that opens `Battle_PaleKeep.unity`, removes the outdoor dressing groups (bailey, keep towers, parapet, siege props,
  the outboard sentinels and urns) and builds the hall around the kept floor, dais, stairs and markers. Back the scene
  up first.

## Layout (north is +z, the throne end)

```
                 N wall, 14 m, the Great Window (9 m wide) behind the throne
        +-----------------[ WINDOW ]-----------------+   z = +33
        |  apse:  throne on its pedestal, 2 braziers  |
        |=========== dais (as today) ================|   z = +13 .. +27
   W    o   .                                   .    o    E
  wall  o   .        PLAY FLOOR 45 x 45         .    o   wall
  14 m  o   .   (nothing taller than 0.5 m)     .    o   14 m
 [arch] o   .        royal-blue runner          .    o [arch]   <- E and W stair heads under great arches
        o   .                                   .    o
        o   .                                   .    o
        +----  broken S wall, waist high  [ARCH] ----+   z = -31   <- S stair head under the main door arch
            aisles 6 m wide, pillars (o) at x = +/-25.5
```

- **Hall inside size:** 62 m wide (x = -31 to +31) by 64 m long (z = -31 to +33). The play floor sits in the middle;
  a **6 m side aisle** runs down each long side behind a row of pillars.
- **Pillars:** two rows of seven, at x = +/-25.5 (3 m outside the play edge), every 7.5 m from z = -22.5 to +22.5.
  Dark Fortress `Buildings/SM_Bld_L_Pillar_01..03` with `SM_Bld_L_Pillar_Top_01`, fitted to **12 m** high. Two of the
  fourteen are broken: `SM_Bld_L_Pillar_Half_01/02` with the fallen drum lying in the aisle
  (Dungeon Realms `SM_Bld_Ruin_Pillar_Broken_01..03`).
- **East and west walls** (x = +/-31): Dark Fortress `SM_Bld_Wall_L_01..03` alternating with tall windows
  `SM_Bld_Wall_L_Window_01..04`, 14 m to the wall head, `SM_Bld_Wall_L_Trim_01..04` on top. Three bays per side are
  ruined (`SM_Bld_Wall_L_Damaged_01..06`) so night sky shows through. At mid-wall on each side the stair head comes up
  through a great arch: `SM_Bld_Wall_L_Arch_01` with `SM_Bld_Door_Large_01` standing open.
- **North wall and apse** (z = +33): solid `SM_Bld_Wall_L_*`, and in the centre **the Great Window**: Dark Fantasy
  `Building/SM_Bld_Wall_Window_Huge_01` (fallback `_Huge_02`, or three `SM_Bld_Wall_Window_Tall_Double_01` side by
  side), fitted to an opening about **9 m wide and 12 m tall, sill at 3 m**. No glass colour: the painted sky and the
  moon show through. This is the picture of the field.
- **South wall** (z = -31): **broken down to waist height** along its whole length (`SM_Bld_Wall_L_Rubble_01`,
  `SM_Bld_Wall_Rubble_Flat_01/02`, `SM_Bld_Wall_L_Damaged_Double_01..03` for two taller stumps at the corners), with
  only the main door arch still standing over the south stair head (`SM_Bld_Wall_L_Gate_01` or `SM_Bld_Wall_L_Arch_01`,
  `SM_Bld_Door_Large_02` hanging open). The camera's default place is south of here, so nothing tall stands on this
  side.
- **Roof:** none over the play floor. **Nothing may cross above the play floor below 20 m.** Broken rafter stubs
  (`SM_Bld_Rafters_Half_01/02`) stick 3 m out from the east and west wall heads, and whole rafters
  (`SM_Bld_Rafters_01/02`) still cover the two side aisles and the apse behind the throne.
- **Corner towers** outside the north corners (`SM_Bld_Corner_Tower_01/02`), so the low camera sees "castle" above
  the walls. The far skyline of the old scene (the keep's towers beyond) can stay where it shows above the walls.

## The throne end
- The dais and its steps stay as built. The pedestal and `SM_Prop_Throne_01` stay at `Throne`; swap to
  `SM_Prop_Throne_02` only if it is clearly grander in the still. Scale so the throne's back stands **4.5 m** (today
  3 m): the new Regent is 3.3 m tall.
- **Stair rug** up the dais steps: Dark Fantasy `Props/SM_Prop_Rug_Stairs_01`, royal blue, joining the existing runner.
- Either side of the throne: a king statue on a base (Dark Fortress `SM_Prop_Statue_01` and `SM_Prop_Statue_03` on
  `SM_Prop_Statue_Base_01`, 5 m), and one tall brazier each (`SM_Prop_Brazier_03`), **pale gold fire, not green**.
- Above and behind the throne, on the wall each side of the window: two long black Court banners with the green sigil
  (the existing `SM_Prop_Banner_0x` look), 8 m long.
- The dais rune ring stays (it is part of his ward), at its round 35 strength.

## Dressing (all outside the play floor, or flat)
| Where | What | Pieces |
|---|---|---|
| Between the pillars, facing in | 10 statues of dead kings, some broken | Dark Fantasy `SM_Prop_Statue_People_01..03`, `_Damaged_01/02`; Dark Fortress `SM_Prop_Statue_02`, `SM_Prop_Statue_04_Damaged_01`, on `SM_Prop_Statue_Base_01` |
| Hanging in the aisles from the rafters | 6 chandeliers with candles | Dark Fortress `SM_Prop_Chandelier_01`, chains `SM_Prop_Chain_05..08` |
| On the aisle floor | 2 fallen chandeliers | `SM_Prop_Chandelier_01_Damaged_01` |
| At every pillar foot | a candle stand | Dark Fortress `SM_Prop_Candle_Stand_01..03`; Dark Fantasy `SM_Prop_Candelabra_01..03` |
| On the pillars, 6 m up | wall torches, every second pillar | `SM_Prop_Torch_03..06` |
| On the walls between windows | 8 Court banners | Dark Fortress `SM_Prop_Banner_01..05`; two torn ones from Dungeon Realms `SM_Prop_Banner_Damaged_01..05` |
| In the aisles | the last feast, overturned | `SM_Prop_Table_01_Damaged_01`, `SM_Prop_Table_02`, `SM_Prop_Chair_01_Damaged_01`, `SM_Prop_Chair_03..05`, `SM_Prop_Bench_01` |
| In the aisles, by the walls | coffins of the court, some open | `SM_Prop_Coffin_01`, `SM_Prop_Coffin_01_Damaged_01`, `SM_Prop_Skull_Pile_01..03`, `SM_Prop_Bone_Pile_01` |
| Under the open roof, in the aisles and corners | fallen roof | `SM_Bld_Rafters_Half_01`, `SM_Bld_Floor_Destroyed_01..03`, brick rubble already in use |
| Inside the play floor | **only flat things**: the runner, 2 side rugs (`SM_Prop_Rug_02`, `SM_Prop_Rug_03_Alt_01`, royal blue and plum), cracks, scattered bones under 0.2 m | |
| Grave spawns | **brass-edged tomb slabs set flush in the floor** in place of today's green hatches; each still has its faint green light so the player knows where the court rises | painted into the floor + the existing grave light |

## Floor
- New painted floor for the hall (the round 35 Pale Keep ground material is replaced; keep the woven runner and the
  dais cloth):
  - flags of dark plum marble, about 2 x 2 m, joints offset row to row (no checkerboard: that failed in round 35 pass 3);
    colours `#3A2C3D` to `#4A3848`, a few cracked flags `#2E2230`, pale veining `#6C5A6E` at low contrast;
  - a **gold inlay line** (`#B8923C`, 12 cm wide) round the whole play floor 1.5 m inside its edge, and a second round
    the dais foot: the player's boundary cue, in place of the terrace's parapet;
  - the runner stays royal blue (`#1F2F72` to `#2A3F8A`) from the south arch to the dais;
  - broad wear paths, candle-soot and wax stains near the pillars, damp streaks under the open roof.
- Aisle floors: Dark Fortress `SM_Bld_Floor_Tile_01..04` with `SM_Bld_Floor_Damaged_01/02`, as they come.
- Detail layer and texel density as the other fields (the shared 6 m detail, at least 18 px a metre).

## Light
| Light | Setting | Why |
|---|---|---|
| Moon (the only shadow caster) | colour `#B1C9E3`, power 1.75 as today, **direction changed to pitch 38, yaw 172** (shining south through the Great Window) | throws the window's shape and the pillar shadows down the hall toward the hero, and lights the side of bodies the camera sees (helps note 5) |
| The window shaft | must land on the dais and the throne: with the opening above, the lit patch runs from about z = +12 to +27. Tune sill and height until the Regent on `BossSeat` stands in moonlight. Dust motes in the shaft (`FX_Dust_Spots_01`, tint `#CFE0FF`, alpha 0.25) | he is found at once |
| Rim / fill directionals | as today (`#83BBD7` 0.39, `#F1BD7A` 0.27) | |
| Ambient | sky `#3E5382`, equator `#4A3A52`, ground `#2A2030` | a touch warmer than the terrace: it is indoors |
| Chandeliers (6) | point lights `#FFD18B`, range 14, power about 2.4, no shadows | warm pools on the aisle floor and the pillar backs |
| Candle stands (14) and torches (7) | `#FFCA80`, range 6 to 8, power 1.6 to 2.3 | pale gold on the floor edge: "lit ground" |
| Throne braziers (2) | `#FFD18B`, range 10, power 2.6 | **replace the two green `Light_Throne`**: the green made him mint |
| Grave slabs | the existing green `#3DFF8A` grave lights, unchanged | the only green on the floor besides the rune ring |
| Fog | `#36496C`, start 70 m (it is a room; fog only softens the sky beyond the walls) | |
| Post | keep `R35_PaleKeep_Post.asset` (+0.18 EV, saturation +21) | |

Colour rules: no red in the scenery (red is his ring and the elites'), no magenta (the enrage), pale gold only where
candle or brazier light falls on the floor. Stone is never grey: cold blue-violet where the moon hits, warm plum where
candles do.

## Camera and collision
- Play floor: nothing taller than **0.5 m** (the round 35 Seat rule; the builder should run the same bounds check).
- Pillars, walls and statues stand outside the play edge. `CameraOccluders` already fades scenery between the lens and
  the hero; check it picks up the new pillars and the east/west walls when the player turns the camera, and that the
  low camera never ends up inside a wall (the south side is open for this reason).
- Blockers: the existing boundary boxes stay on the play edge, so bodies never enter the aisles. The three stair
  mouths stay open exactly as today. No collider on any hall prop.
- The court's spawn rules, the bearers' walk up the stairs and the Regent's path from `BossSeat` down the dais steps
  are untouched; walk each once in the player to be sure no arch or door leaf clips the 8 m stair width.

## The Regent's ending
- The dust that leaves his body goes **up through the open roof and out north over the Great Window**, as the round 35
  ending brief wrote ("up and north... over the wall and away"). The rain variant now has a reason to fall inside.
- The "fly up through the clouds" transition (note 12) starts by rising out of the roofless hall: the Ending lane
  should know the roof is open and the walls are 14 m.

## Budget
Target as the other fields: 500 to 800 visible mesh renderers, under 900,000 LOD0 triangles, one shadow-casting light,
`WorldKit.MergeShadows` for the casters. The 27 small lights are unshadowed.

## Proof (player build)
1. High camera: the start (south arch behind, the runner, pillars both sides, the window and throne far ahead); the
   fight at the dais foot with the Regent in the moon shaft; a bearer coming up the west stair through its arch.
2. Low camera: looking north from the start (the money shot: pillars, window, moon, the king before it); looking
   east across the hall; looking south from the dais (the open broken wall).
3. Side by side with Keep Terrace from the same two cameras: they must not be mistaken for each other at thumbnail size.
4. A full Regent autotest to the kill and through the rain ending: three banners, three duels, 0 exceptions, bearers
   never stuck on a door or arch.
