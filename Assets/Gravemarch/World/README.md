# Gravemarch World: art direction, scenes and the contract with Core

_Written 2026-11-17 by the world builder. Replaces the grey "pre-dawn, brass accent" direction, which is
archived in `docs/superseded/`. Nothing here comes from Karrowfell._

## 1. The look in one paragraph

**A moonlit night in saturated colour.** The world is dark in value and rich in hue: a violet-indigo
sky with a great pale moon, lavender moonlight on mossy ground, the Court's green beacon standing
over its gate, and pools of coloured firelight that tell you whose ground you are standing on. **Our fire is orange.
The Pale Court's wightfire is green. Hexcraft is violet. Blood crystal is red.** Fog exists only far
away, for depth, and it is deep teal, never grey. The tone is serious: no pastel, no candy, no
cartoon shapes; colour comes from light sources that exist in the scene.

Rules that keep it that way:

- Nothing in the play area is lit by a neutral or white light. The key is lavender, the rim is
  wight-green, the fill is ember plum, and every point light is one of the palette fires.
- Values stay low (the stills average about 25% brightness) and saturation high (about 60%). If a
  change makes the picture brighter than Synty's plates, turn the light down, not the saturation.
- Fog starts 55 m from the camera. Mist particles stand only beyond the walls and over the far water.
- Synty environment materials are used as they are. The only materials of our own are the painted
  ground, the sky, glows and seals (all in `World/Generated/`, rebuilt by the builders).

## 2. Palette

| Role | Hex | Where |
|---|---|---|
| Torch (ours) | `#FF8A2B`, deep `#FF5A1F` | braziers at the south gate, the lych-house, the camp; held-province seal `#FF8A24` |
| Wightfire (Pale Court) | `#3DFF8A`, deep `#12C46B` | gate, causeway, grave pools, marsh mouths, far towers; enemy seal |
| Hexfire | `#B45CFF` | chapel windows, ritual circle, Blackfen |
| Blood crystal | `#D11F3A` | crystals at the wall's foot, Redwater |
| Frost | `#7FD4FF` | Rimewatch |
| Gold | `#FFC24A` | Vesper Abbey, Iron provinces |
| Moonlight (key) | `#A99BFF` | directional `Moon`, 1.45, from the north-west, the only shadow caster |
| Wight rim | `#3DFF8A` | directional `WightRim`, 0.42, low from the north (the beacon's light), no shadows |
| Ember fill | `#C8527A` | directional `EmberFill`, 0.24, from the south behind the player, no shadows |
| Ambient (trilight, x0.8) | sky `#33299A`, equator `#1A4C6C`, ground `#301644` | |
| Fog | `#122C54` | linear, 55 m to 300 m |
| Sky | zenith `#07051C`, high `#200B52`, north `#0A3E5E` to horizon `#17A07C`, south `#3A1450` to horizon `#B8452A`, clouds `#120A36`, moon `#F1ECFF` / `#A9A2DC` | painted panorama, `WorldSky.cs` |
| Grass | `#1D3A1A`, `#2C5821`, `#44702A` | battlefield ground |
| Earth | mud `#46301F` / `#5A3F27`, grave soil `#281A17`, camp `#563822`, ash `#2C2532` | |
| Stone | slate `#3F4459` / `#2B3044` | causeway, hold ring |
| Marsh | peat `#22251A`, algae `#285C36`, pools `#0E3A3E`, water `#0C4B46` | west side |
| Our cloth | crimson (Synty `SM_Prop_Flag_Dark_*`) | standards, held banners |
| Their cloth | pale white-and-gold (Synty `SM_Prop_Flag_Light_02`) on the map; black with a green sigil (`SM_Prop_Banner_0x`) on walls | |

Domain colours on the conquest map (one small light per province): Bone `#B9FFB0`, Frost `#7FD4FF`,
Hex `#B45CFF`, Ash `#FF6A2B`, Blood `#E0203A`, Iron `#FFC24A`.

**Post-processing (battlefield):** Neutral tonemapping (ACES would drain the colour), exposure +0.2,
contrast +22, saturation +12, shadows pushed to blue `(0.95, 0.98, 1.10)`, highlights to warm
`(1.04, 1.00, 0.96)`, bloom 0.7 at threshold 1.0, vignette 0.3 in `#05030F`. No film grain.
**Conquest map:** the same, with exposure +0.18, contrast +20, saturation +10, vignette 0.42.

## 3. Scenes and how they are built

| Scene | Builder | Run |
|---|---|---|
| `Scenes/Battle_ColdHarrow.unity` | `Editor/BattleBuilder.cs` | `Tools\RunUnity.ps1 -Method WorldBuild.Battle` |
| `Scenes/Battle_Blackfen.unity` (the march) | `Editor/MarchBuilder.cs` | `Tools\RunUnity.ps1 -Method WorldBuild.March` |
| `Scenes/Conquest_Harrowmark_Wide.unity` (the game's map, 20 provinces) | `Editor/ConquestBuilder.cs` | `Tools\RunUnity.ps1 -Method WorldBuild.Step3` |
| `Archive/Conquest_Harrowmark.unity`, `_C`, `_D` (not used) | `Editor/ConquestBuilder.cs` | `Tools\RunUnity.ps1 -Method WorldBuild.Maps` (all four) |
| `Scenes/Title_WightGate.unity` + `Renders/title_backdrop.png` | `BattleBuilder.BuildTitle` | `Tools\RunUnity.ps1 -Method WorldBuild.TitleOnly` |
| both, with stills | | `Tools\RunUnity.ps1 -Method WorldBuild.All` (stills only: `WorldBuild.RenderOnly`) |
| Round 15: five battlefields with the ground detail, after-stills, line-up | `Editor/BattleBuilder.cs`, `Editor/MarchBuilder.cs` | `WorldBuild.Round15` (stills only: `WorldBuild.Round15Shots`; line-up only: `WorldBuild.Round15LineUp`) |
| Round 15b: the seven Cinder Host demons (one renderer each) and the line-ups | `Editor/EnemyBuilder.cs` | `WorldBuild.Round15b` |
| Round 15c: five battlefields with merged shadow casters, `shadowcheck` stills, height line-up, shadow report, title scene and backdrop | `Editor/ConquestBuilder.cs`, `WorldKit.MergeShadows` | `WorldBuild.Round15c` |

Do not re-run `WorldBuild.Round15a`: it would overwrite the approved "before" ground stills.

The scenes are generated: **edit the builders, not the scenes**, or the next build overwrites the
change. Stills go to `docs/shots/world/`, reports to `docs/import/battle_report.txt` and
`conquest_report.txt`, step failures to `docs/import/world_errors.txt`. `Editor/WorldKit.cs` holds the
shared helpers and the palette, `Editor/WorldSky.cs` paints the sky, `Editor/WorldSurvey.cs` measures
prefabs and renders Synty's demo scenes for reference (`docs/shots/world/ref/`).

Lighting and post-processing live **in each scene** (object `Lighting`: `Moon`, `WightRim`,
`EmberFill`, the `Wightlight` beacon and `PostFX` with a global Volume; RenderSettings hold sky, ambient and fog). Neither scene contains a camera
that Core must use for play; the conquest scene's `ConquestCamera` is a pose for Core's camera.

## 4. Battlefield: Cold Harrow

A parish grave-field under a gate of the Pale Court. +z is north.

- **North:** the Wight Gate, a gatehouse between two towers, green fire behind its portcullis, and
  behind it the **Wightlight**: a 120 m column of green light, visible from the whole field.
- **East:** a ruined chapel wall with two breaches; hexfire behind the glass.
- **West:** the Blackfen marsh (Synty Swamp Marshland): a wall of swamp cypress with two open
  mouths where the dead wade in, rushes across the last 8 m of the field, water beyond.
- **South:** the cemetery gates, our crimson standards and the camp behind them.
- **Field:** 70 x 70 m with cut corners, flat at y = 0. Road from south gate to north gate, a worn
  stone ring of radius 13 round our standard in the centre, four headstone plots, the two roofless
  halves of the lych-house flanking the south road, statues along the causeway, two ruin islands,
  gallows, well, a hex circle.

### Ground (round 15, owner-approved 2026-11-19)
- Painted ground texture at 4096 x 4096 for Cold Harrow (18.6 px a metre); the four march fields 4080 px long (about 14 px a metre).
- Painted in: slabs with joints on paved ground (causeway, hold ring, march roads, site paving), cobbles in Cold Harrow's
  road, light and dark flecks on grass, soil, snow and ash.
- A shared tiling detail layer on every ground material (URP Lit detail albedo + normal, repeats every 6 m):
  `Generated/World_GroundDetail.png`, `World_GroundDetail_N.png`. Ground meshes carry tangents.
- Cold Harrow: 150 pieces of low clutter (small flat stones, grass tufts), no colliders, none in the hold ring or on the road.
- Code: `WorldKit.GroundDetail`, `WorldKit.Slab`, `BattleBuilder.GroundColor/Ground/Dressing`, `MarchBuilder.GroundColor/Ground`.

### Marker contract (what Core reads)

All markers are empty Transforms under `Battle_ColdHarrow/Markers`, on the ground (y = 0). The root
also carries a `BattleMarkers` component with the same things as fields.

| Name | Meaning | Forward (+z of the marker) |
|---|---|---|
| `HeroStart` | (0, 0, -30) | the way the hero faces: north, at the gate |
| `Spawn_Edge_01` .. `Spawn_Edge_10` | mouths on the rim: 01 gate, 02 east postern, 03 and 04 chapel breaches, 05 south-east fence gap, 06 south gate, 07 south-west fence gap, 08 and 09 marsh mouths, 10 west postern | into the field |
| `Spawn_Grave_01` .. `Spawn_Grave_06` | burst points inside the field (four plots, two lone graves), each marked by a green spirit pool and light | toward the centre |
| `CaptainSpot` | (0, 0, 27), on the causeway before the gate | south, at the hero start |
| `Gate` | (0, 0, 35.1), the portcullis face | south, into the field |
| `Banner` | (0, 0, 0), our standard and the centre of the hold ring | |

`BattleMarkers`: `provinceId`, `provinceName`, `centre` (0,0,0), `radius` 33, `halfExtents` (35, 35),
`heroStart`, `gate`, `captainSpot`, `edgeSpawns[]`, `graveSpawns[]`.

### Collision

- `Ground`: one BoxCollider, **Default layer**, static, top face at y = 0, 240 x 240 m. The visible
  ground (`GroundVisual`) has no collider.
- `Blockers`: 105 simple colliders named `B_*`, **Default layer**, static. Capsules (radius 0.35 to
  2.8 m) for stones, tombs, trees, statues, braziers and ruins; two boxes for the lych-house halves
  (7.1 x 9.75 m each); eight boxes for the boundary (the square with cut corners, 6 m high). Nothing else in the scene has a collider: every Synty prefab
  is stripped of its own.
- Lanes kept open for the horde: the road, and the whole hold ring (26 m across; only our standard
  stands inside it). Inside a headstone plot the stones stand in three files that point at the
  centre of the field, 3.4 m between files and 2.6 m between stones in a file (blocker radius
  0.45 m), so bodies funnel toward the hero instead of jamming. The gaps between other blockers
  were not measured one by one: see the red discs in `docs/shots/world/battle_00_top_down_markers.png`.
- Rushes, grass, bones, flagstones and spirit pools have no collider: bodies walk through them.

## 4b. March battlefield: Blackfen (`Scenes/Battle_Blackfen.unity`)

Built by `Editor/MarchBuilder.cs` (`WorldBuild.March`). A 219 m causeway through the fen, from our
landing in the south (z = 0) to the Drowned Shrine, Blackfen's Hex Shrine, in the north (z = 196).
Three bends, two pockets where fights bunch up, and the shrine's island at the end.

**How the player knows the way:** the road is warm stone and earth through green fen and dark water;
orange corpse-candle lanterns stand every 17 m on alternate sides; and the shrine's violet hexlight
(a 120 m column) stands over the trees from the first step. Green pools beside the road are where
the dead come up. Orange leads, green threatens, violet is the goal.

| Stretch | What is there |
|---|---|
| Landing (0, 0), pocket r 10 | our boats, crimson standards, two braziers: the last orange fire |
| Road north, first bend left | lanterns, a broken wagon, ambush pools on both sides |
| The drowned hamlet (-18, 80), pocket r 13 | shack ruins, a well taken by wightfire, one dying hearth |
| Bend right across the fen | the longest open stretch, four ambush pools |
| The effigy ring (22, 150), pocket r 12 | a ring of swamp effigies with violet lights |
| Last bend left | the basalt needles rise ahead |
| The Drowned Shrine (0, 196), island r 17 | the shrine (15.8 m) in a horseshoe of basalt, hex circle, violet braziers |

**Markers** (root `Battle_Blackfen` has `BattleMarkers` with `kind = "March"`, `provinceId = "blackfen"`):

- `HeroStart` (0, 0, 0), facing north.
- `Route_01` .. `Route_09`: the road's waypoints in order, forward along the road. 01 is the hero
  start, 04 the hamlet, 07 the effigy ring, 09 the shrine island's centre.
- `Site` (0, 0, 199.5): before the shrine, facing back down the road. `gate` points at the same marker.
- `CaptainSpot` (0, 0, 195), on the hex circle.
- `Spawn_Ambush_01` .. `Spawn_Ambush_13`: on the mud shelf 12.5 m from the road's centre line,
  alternate sides, about every 11 m, facing the road. Each has a green spirit pool and light.
- `Spawn_Edge_01..04` (the island's rim) and `Spawn_Grave_01..03` (on the paving) for the last stand
  at the shrine. `centre` = the island (0, 0, 196), `radius` 16.

**Collision:** `Ground` is one flat BoxCollider on Default, top at y = 0. Walkable: the road (11 m
wide), the pockets, and a 10 m mud shelf each side that the ambushers cross. Invisible box walls
(`B_Rail`) run 18 m either side of the road's centre line with caps behind the landing and the
shrine, so nobody reaches deep water. Other blockers are capsules for lanterns, shacks, effigies,
basalt and the shrine. 91 colliders in all.

**Budget** (builder counts, not frame times): 675 mesh renderers and 862,195 triangles at the
highest LOD (Cold Harrow has 1.25 M), 60 lights (3 directional, 57 point, none of the points cast
shadows), 23 particle systems. Not profiled with 150 enemies.

Lighting is its own: a bluer moon than Cold Harrow's so the fen stays green, a faint violet rim from
the shrine's direction, the ember fill from behind. Same sky panorama, fog `#14304E` from 50 m.

### The other three marches (same builder, same skeleton)

`MarchBuilder` builds all four from one skeleton, so Core's pacing holds on every one: 9 route
waypoints (`Route_04` and `Route_07` are the pockets, `Route_09` the site's pocket), an 11 m road,
a 10 m walkable shelf each side, rails 18 m from the centre line, the same marker names, and
`Spawn_Ambush_*` every 11 m on alternate sides from 20 m in to 22 m before the end. Rebuild all
with `WorldBuild.Round4`, the three new ones with `WorldBuild.Marches3`.

| Scene | Province (Domain, site) | Road | Ambush spawns | The place | The light over the site |
|---|---|---|---|---|---|
| `Battle_Blackfen` | Blackfen (Hex, Shrine) | 219 m | 13 | causeway through fen and dark water; warm stone road, green fen | violet hexlight over the Drowned Shrine |
| `Battle_Cinderwick` | Cinderwick (Ash, Forge) | 223 m | 15 | the burning street of a forge-town: soot cracked with ember, house shells on both sides, two in three alight | ember glow over the Great Forge (a furnace between two chimney stacks) |
| `Battle_Rimewatch` | Rimewatch (Frost, Armoury) | 230 m | 16 | a pass between snow slopes and crags; blue and lilac snow, a dark wet road, orange watch-fires | frost-light over the watch-tower armoury |
| `Battle_VesperAbbey` | Vesper Abbey (Iron, Shrine) | 220 m | 14 | the pilgrim road at dusk: gold stone through heath and heather, a cemetery fence along both sides, graves beyond | gold vesper-light over the abbey's west front |

Pockets: Cinderwick has the market square and the pyre yard; Rimewatch a frozen camp and the
ballista ledge; Vesper Abbey a wayside shrine and the court of saints.

Each has its own lighting rig (three directional lights) and fog colour: Cinderwick a copper
smoke-moon, the forge's glare from ahead and indigo from behind, fog `#3C1614`; Rimewatch a hard
cold moon and a teal rim, fog `#183A62`; Vesper Abbey a low gold sun from the west and violet from
the east, fog `#40245A`, with the sky turned so the ember horizon lies behind the abbey.

Budgets (builder counts at highest LOD, not frame times): Blackfen 667 renderers / 830,055
triangles / 60 lights; Cinderwick 455 / 419,608 / 58 (95 particle systems: the fires);
Rimewatch 406 / 340,896 / 56; Vesper Abbey 605 / 564,427 / 69. No point light casts shadows.

**The Rimewatch route is level.** The brief asked for a switchback up to the tower; the road bends
like one and the slopes rise 6 to 17 m on both sides, but the walkable ground is flat at y = 0 like
every other battlefield, because all of them share one flat ground collider.

## 5a. THE GAME'S MAP: `Scenes/Conquest_Harrowmark_Wide.unity` (2026-11-18)

The owner asked for 8 to 10 provinces per enemy faction. The wide map is map B's war-hide grown to
**20 provinces**: the board is 57 x 40 units, flat dark leather with jewel washes, gilt borders and
roads, pieces standing on it. It is the only conquest scene in `World/Scenes`; map B and maps A, C,
D are in `World/Archive/` and nothing lists them. Sections 5 onward describe the 8-province maps
and are kept for reference. Build and stills: `WorldBuild.Step3` (stills in `docs/shots/world/step3/`).

**Shape.** Home at the bottom edge; the Pale Court (undead: Bone, Frost, Hex) holds the west and the
top; the Cinder Host (Blood, Iron) holds the east; the river between them is the factions' border;
the Pale Keep stands at the top. Five rows, about 11.5 units between banners in a row.

| id | Name | Faction | Kind | Pays in | Battle scene | Neighbours |
|---|---|---|---|---|---|---|
| `gallowgate` | Gallowgate | Marshal's Host | Home | Iron/Iron | `Battle_Blackfen` | cold_harrow, redwater |
| `cold_harrow` | Cold Harrow | Pale Court | Treasure | Bone/Frost | `Battle_ColdHarrow` | gallowgate, blackfen, graven_hollow, emberford |
| `blackfen` | Blackfen | Pale Court | Elite | Hex/Bone | `Battle_Blackfen` | cold_harrow, mirewake, graven_hollow |
| `redwater` | Redwater Ford | Cinder Host | Treasure | Blood/Iron | `Battle_Rimewatch` | gallowgate, cinderwick, emberford, brandholt |
| `cinderwick` | Cinderwick | Cinder Host | Elite | Iron/Blood | `Battle_Cinderwick` | redwater, brandholt, scorchmoor |
| `mirewake` | Mirewake | Pale Court | Treasure | Hex/Frost | `Battle_Cinderwick` | blackfen, rimewatch, hoarfell |
| `graven_hollow` | Graven Hollow | Pale Court | Lord | Bone/Hex | `Battle_VesperAbbey` | blackfen, cold_harrow, rimewatch, hollowfane |
| `emberford` | Emberford | Cinder Host | Treasure | Blood/Iron | `Battle_Blackfen` | cold_harrow, redwater, hollowfane, vesper_abbey |
| `brandholt` | Brandholt | Cinder Host | Lord | Iron/Blood | `Battle_ColdHarrow` | redwater, cinderwick, vesper_abbey, ironmaw |
| `scorchmoor` | Scorchmoor | Cinder Host | Treasure | Blood/Iron | `Battle_Rimewatch` | cinderwick, ironmaw, cinder_seat |
| `rimewatch` | Rimewatch | Pale Court | Elite | Frost/Bone | `Battle_Rimewatch` | mirewake, graven_hollow, hoarfell, marrowgate |
| `hollowfane` | Hollowfane | Pale Court | Elite | Hex/Frost | `Battle_Cinderwick` | graven_hollow, emberford, marrowgate, pale_causeway |
| `vesper_abbey` | Vesper Abbey | Cinder Host | Elite | Iron/Blood | `Battle_VesperAbbey` | emberford, brandholt, pale_causeway, sanguine_stair |
| `ironmaw` | Ironmaw | Cinder Host | Treasure | Iron/Blood | `Battle_VesperAbbey` | brandholt, scorchmoor, sanguine_stair, cinder_seat |
| `hoarfell` | Hoarfell | Pale Court | Treasure | Frost/Hex | `Battle_ColdHarrow` | mirewake, rimewatch, marrowgate |
| `marrowgate` | Marrowgate | Pale Court | Lord | Bone/Frost | `Battle_Blackfen` | rimewatch, hollowfane, hoarfell, pale_causeway, pale_keep |
| `pale_causeway` | The Pale Causeway | Pale Court | Lord | Bone/Hex | `Battle_Rimewatch` | hollowfane, vesper_abbey, marrowgate, pale_keep |
| `sanguine_stair` | The Sanguine Stair | Cinder Host | Lord | Blood/Iron | `Battle_Cinderwick` | vesper_abbey, ironmaw, cinder_seat, pale_keep |
| `cinder_seat` | The Cinder Seat | Cinder Host | Elite | Iron/Blood | `Battle_ColdHarrow` | scorchmoor, ironmaw, sanguine_stair |
| `pale_keep` | The Pale Keep | Pale Court | Boss | Bone/Hex | `Battle_ColdHarrow` | marrowgate, pale_causeway, sanguine_stair |

- **Counts:** 1 Home, 1 Boss, 5 Lord, 6 Elite, 7 Treasure; 10 Pale Court (with the Keep), 9 Cinder
  Host, 1 ours.
- **Routes:** home borders one province of each faction (Cold Harrow, Redwater Ford). The Pale Keep
  borders exactly three provinces and all three are Lords (Marrowgate, The Pale Causeway, The
  Sanguine Stair), so every route to the boss meets a lord; Graven Hollow and Brandholt are the
  mid-map lords, one per faction.
- **Neighbours are derived from the painted borders** (two provinces are neighbours when they share
  enough border) and a gilt road is painted for each pair, so data and picture agree.
- **Battle scenes:** the five battlefields are spread so no two neighbours share one (checked on the
  saved scene). Every `battle` is "Hold". The Pale Keep is fought at `Battle_ColdHarrow`, before the
  Wight Gate.

**New anchor fields** (additive on `ProvinceAnchor`): `kind` ("Home", "Lord", "Treasure", "Elite",
"Boss"), `pointsA` and `pointsB` (the two Domains the province can pay in; Core rolls the amounts),
`lordName` (left empty: Core assigns lords). `ToView()` copies them. `domain` is set to `pointsA`;
`isStart` is the Home, `isStronghold` the Boss; `site` is not meaningful on this map.

**Three colours of ownership** (two enemy factions needed a third):

| | Banner cloth | Seal and light | Territory |
|---|---|---|---|
| Ours | blue and silver (`SM_Prop_Flag_Hero_02`), two planted blue standards, a campfire | orange | ember wash with a bright ember border |
| Pale Court | pale white and gold | wight green | faint green border line |
| Cinder Host | crimson (`SM_Prop_Flag_Dark_02`) | blood red | faint red border line |

Our cloth changed from crimson (maps A to D) to blue on this map, because crimson is now the Cinder
Host's. `SetOwner` drives all of it as before.

**For the UI's tags:** every province's landmark kit stands south of its banner (lower on screen), so
the space above each banner is clear, except at the Pale Keep, whose castle stands behind its
banner. From `ConquestCamera` (position (0, 55.46, -18.52), rotation (72, 0, 0), FOV 40, tagged
`MainCamera`) banners in a row are about 300 px apart at 1920 x 1080 and rows about 160 px apart.

**Counts:** 626 renderers, 747,665 triangles, 77 point lights, 21 colliders (terrain + 20 pick
triggers). Not profiled.

## 5. Conquest map: The Harrowmark

A war table. The board is a painted miniature landscape, 42 x 26 units (x -21..21, z -13..13, +z
north), with terrain relief, a river with a ford, a marsh lake, snow peaks, and scaled-down Synty
buildings. It stands in an oak frame on a dark table with candles.

These are the real values in every map scene (UI mocks should use exactly these):

| id | Display name | Faction | Domain | Site | Neighbours |
|---|---|---|---|---|---|
| `gallowgate` | Gallowgate | Pale Court | Iron | Muster | cold_harrow, blackfen. **Start** (ours from the first turn) |
| `cold_harrow` | Cold Harrow | Pale Court | Bone | Crypt | gallowgate, blackfen, redwater, cinderwick |
| `blackfen` | Blackfen | Pale Court | Hex | Shrine | gallowgate, cold_harrow, rimewatch |
| `redwater` | Redwater Ford | Pale Court | Blood | Muster | cold_harrow, cinderwick, rimewatch, vesper_abbey |
| `cinderwick` | Cinderwick | Pale Court | Ash | Forge | cold_harrow, redwater, vesper_abbey |
| `rimewatch` | Rimewatch | Pale Court | Frost | Armoury | blackfen, redwater, pale_keep |
| `vesper_abbey` | Vesper Abbey | Pale Court | Iron | Shrine | redwater, cinderwick, pale_keep |
| `pale_keep` | The Pale Keep | Pale Court | Bone | Keep | rimewatch, vesper_abbey. **Stronghold** |

`faction` is who holds the province before the player takes it: the whole region is the Pale Court's.
No province uses the Cinder Host.

### March or Hold (owner's choice 2026-11-17: a mix, no siege format)

`ProvinceAnchor.battle` and `battleScene` are set by the builder from this table. A MARCH is a fight
along a road to the province's site; a HOLD is the arena battle.

| Province | Battle | Scene (for now) | Why |
|---|---|---|---|
| Gallowgate | Hold | `Battle_ColdHarrow` | It is our camp: if the Court comes for it, we stand and defend. |
| Cold Harrow | Hold | `Battle_ColdHarrow` | A grave-field under a gate: the dead come from every side, so you hold the ring. |
| Blackfen | **March** | `Battle_Blackfen` | The shrine lies deep in the fen and one causeway leads to it. |
| Redwater Ford | Hold | `Battle_ColdHarrow` | A ford is a place you take and keep: the killing ground at the crossing. |
| Cinderwick | **March** | `Battle_Cinderwick` | The forge is at the far end of a burning town: you fight up its one street. |
| Rimewatch | **March** | `Battle_Rimewatch` | The armoury sits at the top of the pass: a climb under the watchtower. |
| Vesper Abbey | **March** | `Battle_VesperAbbey` | The pilgrim road to the abbey's shrine, lined with the Court's dead. |
| The Pale Keep | Hold | `Battle_ColdHarrow` | The stronghold: the last stand before the gate, with the Colossus. |

Four and four. From the start the player's first choice is already one of each (Cold Harrow is a
Hold, Blackfen a March), and both ways to the Keep alternate formats. Every March province has its
own battlefield; every Hold still loads `Battle_ColdHarrow`.

The links are a fixed list (`ConquestBuilder.Links`), the same on every map, and a road is painted
for each. A painted border with no road across it is drawn as a dark ridge without gold dashes:
there is no way across. The shortest way from the start to the stronghold is three battles (Blackfen, Rimewatch,
the Pale Keep).

### Anchor contract (what Core reads)

Each province is a GameObject `Province_<id>` under `Conquest_Harrowmark/Provinces`, standing on its
paved round. Its position is the banner anchor (`ProvinceView.mapPosition`). It carries:

- **`ProvinceAnchor`** (`World/ProvinceAnchor.cs`): `id`, `displayName`, `domain` (`Domain` from
  `GameContract.cs`), `faction` ("Pale Court"), `site` (enum `ProvinceSite`: Forge, Crypt, Shrine,
  Armoury, Muster, Keep; `SiteName` gives the string), `neighbours` (ids), `isStronghold`, `isStart`,
  `battleScene` (scene name).
  - `SetOwner(bool held)`: shows the province as ours or theirs. It swaps the banner cloth (crimson
    for ours, pale white-and-gold for the Court), swaps the seal ring's material
    (`Harrowmark_Seal_Ours` orange, `Harrowmark_Seal_Theirs` green) and recolours the small light.
  - `SetSelected(bool)`: shows a pale-gold ring round the seal.
  - `Held`, `MapPosition`, `ToView(attackable)` (fills a `ProvinceView`), `cameraFocus` (a Transform
    a close-up camera can look at).
- a trigger **SphereCollider** (radius 1.7) for mouse picking by raycast.

The root carries **`ConquestMap`** (`World/ConquestMap.cs`): `regionName`, `faction`,
`conquestCamera`, `provinces[]`, `Find(id)`, `StartProvince`, `Stronghold`, `IsAttackable(anchor)`
(not held and touching a held province), `ToViews()` (for `GameState.Provinces`),
`ResetOwnership()` (only the start province held: the saved state of the scene).

`MapTerrain` has a MeshCollider (Default layer) so the map itself can be raycast.

**`ConquestCamera`**: fixed, tagged `MainCamera`, post-processing on. On map A: position
(0, 42.47, -29.14), rotation (56, 0, 0), FOV 30, solid background `#05040C`. Each variant has its
own pose (read it from the scene, do not hard-code it).

### Whose land is it (all four maps)

`ProvinceAnchor.SetOwner(held)` now changes five things at once, so a held province cannot be missed:

1. **The whole territory**: a mesh draped over the province's ground (`territory`). Ours: a warm
   ember wash with a bright ember band along the border (`World_Territory_Ours`). Theirs: no wash,
   only a faint green line (`World_Territory_Theirs`).
2. **The banner cloth**: crimson for ours, pale white-and-gold for the Court.
3. **Planted round the banner** (`oursOnly` / `theirsOnly`): two crimson standards and a campfire
   for ours; two spiked heads and a small wightfire for theirs.
4. **The seal ring** under the banner: orange for ours, green for theirs.
5. **The banner light**: ember and brighter (9) for ours, green and dim (3.5) for theirs.

Core only has to keep calling `SetOwner`; nothing else changed in the contract.

### The four presentations

Map B, the war-hide, was the owner's choice of style (2026-11-17); the game's map is now its wide
version (section 5a). Maps A, B, C and D are kept in `World/Archive/`: same 8 provinces and contract,
but nothing lists or loads them. `WorldBuild.Conquest` builds the wide map.

| Scene | Pitch |
|---|---|
| `Conquest_Harrowmark` (A) | **The war table.** A relief diorama in an oak frame, candle-lit, seen from a marshal's chair. |
| `Conquest_Harrowmark_B` | **The war-hide.** The march burnt and gilded on dark leather, pinned with daggers; flat, read from above like a campaign map, with the pieces standing on it. |
| `Conquest_Harrowmark_C` | **The long march.** No table: the land itself at night, seen from behind our camp, running north to the Pale Keep and its Wightlight. Your conquests creep up the screen toward the beacon. |
| `Conquest_Harrowmark_D` | **The reliquary.** Each province is a slab of carved stone standing in a sea of wightfire; brass roads and beam bridges join them. Taking a province lights its whole slab ember. |

Layout: A, B and D share the west-to-east land; C lays the same graph out south to north.
Comparison stills: `docs/shots/world/maps_v2/map_<A-D>_01_start.png`,
`_02_mid_2held_1selected.png`, `_03_close_held_vs_enemy.png`. Build: `WorldBuild.Maps`.

`isStart` means: the player's foothold, held from the first turn. `battleScene` is
`Battle_ColdHarrow` for every province until more battlefields exist.

## 5b. Title backdrop

For the title, options and credits screens:

- **Still (use this):** `Assets/Gravemarch/World/Renders/title_backdrop.png`, 3840 x 2160. The Wight
  Gate and the Wightlight stand at the right edge (the beam is about 80% across), the upper middle
  is open night sky for the logo, graves and the marsh fill the lower left. No stand-in figure, no
  fire across the gate, no moon in frame.
- **Live scene (optional):** `Scenes/Title_WightGate.unity`, the battlefield without gameplay parts
  (no markers, blockers, ground collider or `BattleMarkers`), with a fixed camera `TitleCamera` at
  the same pose (position (-10, 3, -20), rotation (-7, -22, 0), FOV 55, post-processing on).
- Rebuild both with `WorldBuild.TitleOnly` (needs `Battle_ColdHarrow` built first). Alternative
  framings are rendered to `docs/shots/world/title/`.

## 5c. The Cinder Host (round 15)

Seven demon prefabs in `Enemies/`, recoloured from owned models to the Host's ramp `#120A0C`, `#5A1410`, `#B8301A`,
`#F08A3A`, each **one skinned renderer and one material** (`EnemyBuilder.MergeToOne`; horns and wings are part of the
mesh, so Core's hit flash, frost and death fade cover them). Every source model has a humanoid avatar; no new
animation is needed (Core plays its enemy clips on them).

| Prefab | Role (Core) | Source | Height at Core's scale (walk pose; with horns/wings) |
|---|---|---|---|
| `CH_Thrall_A` | horde | Generic Charred body + Dungeon Realms horns | 1.59 m (1.77) |
| `CH_Thrall_B` | horde | Dark Fantasy Demon Male (antlered) | 1.59 m (2.02) |
| `CH_Gargoyle` | heavy ("Cinder Brute") | Dark Fantasy Gargoyle | 1.97 m (2.66) |
| `CH_Fiend` | heavy ("Cinder Brute") | Dark Fantasy Demon (winged) | 1.97 m |
| `CH_Witch` | elite caster (the necromancer's role) | Fantasy Rivals Spirit Demon | 1.76 m (2.03) |
| `CH_Captain` | captain | Fantasy Rivals Red Demon | 2.10 m (2.50) |
| `CH_Tyrant` | Elite-province champion | Dungeon Realms Big Demon | 2.69 m (3.47) |

The hero's head is at 1.64 m. Line-ups: `docs/shots/world/round15/enemies_0*.png`; heights in `docs/import/enemy_heights.txt`.

## 6. What Core must do

1. Load `Battle_ColdHarrow` and `Conquest_Harrowmark` as they are (lighting and post are inside).
   Core's camera needs **post-processing on**, HDR on, and a far clip of at least 400 m in battle.
2. Put the hero at `HeroStart` with its rotation. Spawn from the `Spawn_*` markers; forward points
   into the field.
3. Keep enemies and the hero on the `Ground` collider; steer round `B_*` colliders.
4. Call `ProvinceAnchor.SetOwner` when ownership changes and `SetSelected` for the selection.
5. Do not add a global light or volume of its own to these scenes: a second directional light or a
   colour-grading volume would wash the picture out again.
6. Character materials: the world lights are strong and coloured. Characters on URP Lit read well
   under them; keep their smoothness low (below 0.3) or the moon gives them a plastic highlight.

## 7. Performance (measured by the builders, 2026-11-17)

| | Battle_ColdHarrow | Conquest_Harrowmark |
|---|---|---|
| Mesh renderers (highest LOD) | 1,015 | 542 |
| Triangles (highest LOD) | 1,215,476 | 547,002 |
| of which | Swamp 663,089; Dressing 149,947; Backdrop 143,602; Architecture 118,405; Props 110,851; ground 24,200 | Miniatures 454,177; terrain 54,800 |
| Shadow casters | 314 | 421 |
| Lights | 44 (3 directional, 41 point, none of the points cast shadows) | 45 (2 directional, 43 point) |
| Particle systems | 68 | 8 |
| Colliders | 106 (1 ground, 105 blockers) | 9 (terrain mesh, 8 province triggers) |
| LOD groups | 261 | 0 (miniatures are fixed at one low level) |

These are counts from the builders, **not frame times**: nothing has been profiled in a player yet.
Triangle counts are for the highest LOD of every object, which is the worst case; the swamp trees
carry LOD groups and draw far less at distance. Full tables: `docs/import/battle_report.txt` and
`docs/import/conquest_report.txt`. The scenes rely on Forward+ (the PC renderer's setting): with
plain Forward the 41 point lights would exceed the per-object limit and the ground would lose most
of its coloured pools.

**Shadow casters (round 15, measured in a player).** Under 60 Hz vsync the GPU timer includes the wait for the display,
so 11-13 ms at 60 Hz is not load (the same scenes read 2.0-2.3 ms at 165 Hz); compare only at the same refresh rate.
`WorldKit.MergeShadows` merges each battlefield's static, opaque shadow casters into shadow-only meshes per 40 m cell
(`Generated/<scene>_ShadowProxy_<n>.asset`, group `Shadows`) and stops lower LODs casting. Synty materials all clip
alpha at queue 2450, so only foliage shaders and textures with a real alpha channel count as cut-out cards.
Scene casters: Cold Harrow 342 -> 90 (81 foliage and cut-outs left), Blackfen 139 -> 127, Cinderwick 216 -> 31,
Rimewatch 122 -> 26, Vesper Abbey 227 -> 39. The `shadowcheck` stills match the approved ground stills.
In a player at The Cinder Seat (Cold Harrow scene, 110 alive, 60 Hz): 756 -> **315** shadow casters, GPU 13.2 / 16.6 ms
(average / max) -> 12.6 / 14.3 ms, 0 frames over 25 ms (`docs/shots/world/round15/perf_before`, `perf_after`).

## 8. Ours, not Synty's (checked 2026-11-17)

The owner's rule: nothing may look exactly like Synty's examples. The scenes were checked against
Synty's demo scenes (rendered to `docs/shots/world/ref/`, rigs dumped to
`docs/import/world_demo_dump.txt` and `world_demo_dump_map.txt`) and the plates in the Menus pack.

| | Synty's demos | Gravemarch |
|---|---|---|
| Key light | one directional: cyan `#84D0FF` (Graveyard), pale green `#C7F1D8` (Fortress), warm `#FFE6BA` (Swamp), white (Dwarven map) | three directionals with a meaning each: lavender moon, green Wightlight rim from the north, ember-plum fill from the south |
| Sky | Unity's default procedural skybox in all four | our own painted panorama: violet night, green northern horizon, ember southern horizon |
| Grade | lift/gamma/gain, white balance, lens dirt, bloom up to 5.5 | Neutral tonemap, shadows/midtones/highlights split, no lens dirt, bloom 0.7 |
| Layout | islands of props shown off from a fly-by camera | a 70 m arena laid out for a third-person horde fight: four edges with four characters, open ring in the middle |
| Conquest map | none: no Synty demo is a tabletop (the Dwarven Dungeon Map demo is a full-size dungeon) | the war table |

What was changed for this rule:

- **The first rig was too close to Synty's graveyard demo** (a cyan moon key of almost the same
  colour and a blue ambient). It was replaced by the three-light rig above.
- **The stock crypts are gone.** The first build framed the start with Synty's two crypt prefabs,
  the same picture as their graveyard demo and plate. In their place stands the lych-house, a
  roofless ruin assembled from wall modules, buttresses and beams. The crypt miniatures on the
  conquest map were replaced the same way.
- **The Wightlight** was added: the Court's beacon behind the gate. No Synty scene has it; it is the
  thing to recognise a Gravemarch screenshot by.

Signature elements to keep in every future map: the Wightlight (or its glow on the horizon), the
colour rule (orange is ours, green is theirs, violet is hexcraft), the two-sided sky, landmarks
assembled from modules instead of single hero prefabs, and the war table for every strategic view.

Still stock, and said so: the gatehouse is one Synty piece (`SM_Bld_Wall_L_Gate_02`) with our
towers, banners, braziers and fire built round it; tombs, statues, trees and props are Synty's
models used as props, which is what the packs are for.

## 9. Open issues

- The marsh water reads only as dark teal with green glows; it is mostly hidden by rushes and
  trees. It uses Synty's `Water_Swamp` material over a dark bed plane and was not checked in motion.
- The battlefield is the heavier scene (1.2 M triangles at the highest LOD, two thirds of it swamp
  vegetation). If a 100+ horde needs the budget, thin the Swamp group first (`BattleBuilder.Swamp`).
- Fire particles and `FireFlicker` have only been seen as stills (batch renders simulate particles
  for six seconds); their motion in a player is unchecked.
- Cinderwick's furnace is a small landmark for a "Great Forge"; the two chimney stacks carry it.
