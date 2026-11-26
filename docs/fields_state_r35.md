# Round 35 battlefields

Redwater Ford is a 228 m March through a drowned bridge. The Cinder Seat is a 60 m Arena around a forge seal. Both are authored in editor builders. The campaign now assigns Option A across Harrowmark.

The dispatcher built and rendered both pass-4 scenes and built the lane player. Its autopilot won the Redwater Ford March and loaded the Cinder Seat Arena with four stairs, six archer spots and six graves. Pass 5 revises the Ford shallows and landing and the repaired slabs in the Seat. Pass-5 renders await the dispatcher.

## Redwater Ford

The landing has two canoes, crimson Dark Fantasy standards, a broken towpath and two orange fires. Three standing spans rise about 12 m above the water. The crystals light their piers, two fallen bays lie in the current, and the pyre stands in the opening between the spans. A canted wagon marks the radius-16 gravel-bar pocket. At the site, the tent and catapult flank a clearing of ash and scorched earth with branching ember cracks. The high camera can see the braziers, burnt stakes, standards, sacks and loaded halberd rack along its edges.

On the centreline the river starts 4 m ahead of the hero and reaches the stake line about 162 m north of the landing. The oxblood surface sits at 4.8 cm. In the shallows it reveals uneven river stones, shingle and silt puddles. Worn flagstones survive on the banks. The water uses ordinary alpha blending. Its broken horizontal reflections follow local fires and crystals outside the road, and travelling moon glints sit over deeper water. A wet shingle rim and interrupted foam trace the banks and the exposed gravel bar. Foam divides around the wreck, piers and posts. Reed beds, stranded hulls, dropped masonry and small debris mark the shelves. A single Default-layer ground box has its top at zero. The road is 11 m wide, with a 10 m shelf on each side, joined rails at 18 m, two end caps and a blocker fitted to the wagon.

| March contract | Builder output |
|---|---|
| Root and start | `Battle_RedwaterFord`, `BattleMarkers.kind = "March"`, province `redwater`, `HeroStart` facing north |
| Route | `Route_01` through `Route_09`, in order. The bar is 04, stakes are 07, and the last stand is 09. The waypoint polyline is 226.5 m and the sampled road is 228.1 m. |
| Endpoints | `Site` also supplies `gate`. `CaptainSpot` faces south. `RoadEnd_Start` and `RoadEnd_Site` supply the reverse March. |
| Spawns | 17 `Spawn_Ambush_*` points, one every 11 m, alternating sides at 12.5 m and facing the road. Four `Spawn_Edge_*` and three `Spawn_Grave_*` points serve the site. |

Three adjoining 2048 × 4096 texture pairs cover the 64 m strip containing the road and pockets. They resolve about 32 texels per metre across and 43 along the road. The shared close-up detail repeats every 6 m continuously across their joins. Loose shingle leads from the landing into 0.3–0.6 m ford stones. A transparent film follows the wet crossing, using the stone footprints to leave thin sheen on the crowns and deeper wine colour in the gaps. Broken ripple rings and streaks pick out the current. Small glints travel east across the road, and foam catches on its western lip. The film fades at both banks and the crown of the gravel bar. Individual scorch beds mark the site braziers.

`R35FieldFord.MoonOverRedwater` sets the moon to 0.76, exposure to −0.12 EV and bloom to 0.20 at threshold 1.32. Fourteen lanterns alternate along the shoulders at 17 m intervals. Their 9.5 m light range and 6 m painted pools leave darker intervals. Indigo fog begins at 55 m. Water mist stays beyond the rails.

## The Cinder Seat

The clipped corners of a basalt court meet an eight-sided slag channel. Four casting bridges carry the waves across it. Each deck has 27 bevelled basalt plates with slag stains, riveted iron straps and ember-lit edges. Eight sunken iron braziers expose shallow beds of coals around the court. Gold pools pick out soot, wheel grooves and scattered clinker. Branching fissures carry ember light across the paving and the six grave scars. At the centre, two thin brass lips enclose twelve glowing cuts in a flush iron ring. Three smelters, ore carts, a crane, siphon, turning wheel and raised northern throne form the skyline. The wheel turns once every 32 seconds above a molten fall that feeds the north channel.

| Arena contract | Builder output |
|---|---|
| Root and court | `Battle_CinderSeat`, `BattleMarkers.kind = "Arena"`, province `cinder_seat`. Centre at the origin, half extents 30 m, field radius 28.5 m. |
| Start and captain | `HeroStart` faces north from (0, 0, −18). `CaptainSpot` faces south. `Banner` marks the centre. |
| Entries | `Spawn_Stair_N/E/S/W`, in that order, at the bridge mouths. Both `stairSpawns` and `edgeSpawns` reference these four markers. `gate` references the northern mouth. `StairFoot_N/E/S/W` mark the outer bridge landings. Both ends are level here. |
| Other spawns | Six north-side `ArcherSpot_*` markers face the hero. Six inward-facing `Spawn_Grave_*` markers coincide with the fire scars. |
| Collision and camera | Flat court box, Default-layer bridge decks and landings, perimeter blockers and four layer-2 player wards. The builder checks renderer bounds against a 0.50 m interior height limit and the Terrace setback rule for the first 15 m outside. It reports offending objects before saving. |

`R35FieldSeat.FurnaceNight` sets the moon to 0.70, exposure to −0.16 EV and bloom to 0.12 at threshold 1.52. Deep teal fog begins at 68 m. Three small plumes rise directly from the furnaces. The channel carries floating scale and bubbles. Compact Fortress flames cast pale-gold pools at the bridges. Amber sidelights pick out the throne and wheel against two low saddles in the ridge.

Eleven larger replacement slabs interrupt the brick courses in five places. Their unequal broken corners merge into the surrounding paving, with dark basalt centres and branching hairline fractures. Five soot stains follow the coal bowls. All of this detail is painted into the existing court. The southeast yard stands at (52, −52). In pass 4 the Seat checked 351 above-floor renderer bounds with zero violations. The highest point inside the court was 0.36 m.

`BattleArena` and `BattleMarch` start their own directors before the Hold rounds branch. The saved Keep Terrace and Rimewatch reference scenes have empty place-slot arrays and no Hold gate components. The new fields follow those contracts.

## Kit, generated assets and budgets

| Source under `Assets/Synty` | Pieces used |
|---|---|
| PolygonDarkFortress | Large bridge, broken bay, pier and railing. Three iron-red crystal shards, catapult, throne, fire siphon, braziers and open iron bowls, flames, chain piles, planks, crate wreckage, flooring and brick rubble. |
| PolygonDarkFantasy | Wagon, bridge bases and damaged railings, campfire, flags, pyre stakes, sacks, weapon rack and halberds, basalt cliffs, dead trees, fire, smoke and embers. |
| PolygonDungeonRealms | Ruin bridge and pillar, tents, shingle, camp lanterns and stores. Forge beams, lava plane and flow, lava duct and pillars, wheel and bracket, both smelters, crane, carts, anvil, tongs, hammer, Hell fountains, slag bubbles and steam. |
| PolygonNatureBiomes / PNB_Swamp_Marshland | Landing canoes, boat wreckage, logs, reeds and low fog. |

The reports enumerate the selected prefabs. The Fortress crystal meshes sample an iron-red atlas swatch. The Dark Fantasy landing flags sample crimson cloth. The Seat builder gives the molten faces of the owned smelters and outlets their own projected surface coordinates and a crusted orange glow. The casings and hardware retain their original Synty atlas.

Generated meshes, textures, materials, the volume profiles, wheel clip and shadow meshes use the prefixes `World/Generated/R35_RedwaterFord_` and `World/Generated/R35_CinderSeat_`. Both fields reuse the WorldSky panorama and the existing ground-detail textures at roughly one repeat per 6 m. The sole shadow-casting light is the moon. Each builder records visible LOD0 geometry before calling `WorldKit.MergeShadows`, then appends the shadow-proxy counts separately.

The target per field is roughly 400–700 visible mesh renderers and under 900,000 LOD0 triangles. Both pass-4 reports recorded zero missing prefabs.

| Pass-4 field | Visible renderers | LOD0 triangles | Lights | Particle systems | Colliders |
|---|---:|---:|---:|---:|---:|
| Redwater Ford | 625 | 472,346 | 60 | 54 | 86 |
| The Cinder Seat | 479 | 380,317 | 42 | 60 | 25 |

Each high view logs mean HSV value and saturation from the finished PNG under `[R35Fields]`. The measurement includes the stand-in and vignette. Pass-4 Ford values ranged from 26.9% to 35.2%. Saturation measured 56.8% at the bar and 60.6% on the return road. The Seat high views ranged from 26.9% to 42.2% value and 45.4% to 57.1% saturation.

## Province assignment

| Province ID | Battle | Scene | Round-34 fallback for a new scene |
|---|---|---|---|
| gallowgate | Home | Battle_Blackfen | |
| cold_harrow | Hold | Battle_ColdHarrow | |
| blackfen | March | Battle_Blackfen | |
| mirewake | Hold | Battle_ColdHarrow | |
| graven_hollow | Hold | Battle_VesperAbbey | |
| rimewatch | Arena | Battle_KeepTerrace | |
| hollowfane | Hold | Battle_GallowsHeath | |
| hoarfell | March | Battle_Rimewatch | |
| marrowgate | March | Battle_Blackfen | |
| pale_causeway | Arena | Battle_KeepTerrace | |
| redwater | March | Battle_RedwaterFord | Battle_Rimewatch |
| cinderwick | March | Battle_Cinderwick | |
| emberford | Hold | Battle_Cinderwick | |
| brandholt | Hold | Battle_GallowsHeath | |
| scorchmoor | Hold | Battle_GallowsHeath | |
| vesper_abbey | Hold | Battle_VesperAbbey | |
| ironmaw | Hold | Battle_VesperAbbey | |
| sanguine_stair | March | Battle_RedwaterFord | Battle_Cinderwick |
| cinder_seat | Arena | Battle_CinderSeat | Battle_KeepTerrace |
| pale_keep | Boss | Battle_PaleKeep | Existing Regent handling in GM |

The 18 contested provinces total nine Holds, six Marches and three Arenas. All 36 distinct borders in the saved wide map join different scenes under Option A. Heath and Abbey are the shared neutral fields. The three new-scene assignments check `Application.CanStreamedLevelBeLoaded`. Map sync prints the resolved assignments on one `[Campaign] fields` line and warns on same-scene neighbours. `-oldbattles` keeps the anchor assignments. `-noarena` keeps the three would-be Arenas on their anchor battles and skips the Arena kind swap.

**Debug panel owner** — update the ten changed rows in `DebugPanel.Provinces` (Blackfen, Mirewake, Redwater, Cinderwick, Emberford, Brandholt, Scorchmoor, Ironmaw, Sanguine Stair and Cinder Seat). Add Redwater Ford / March and Cinder Seat / Arena to `DebugPanel.Fields`. Campaign attacks use the live assignments.

## Dispatcher run

Run from `E:\Projects\Gravemarch`. The commands below use project-relative paths for the reports, stills, test player and its saves.

```powershell
New-Item -ItemType Directory -Force -Path '.\docs\shots\round35\fields' | Out-Null
$env:GM_R35_PASS = 'pass5'
.\Tools\RunUnity.ps1 -Method R35FieldFord.Build -Log docs\shots\round35\fields\fields-r35-ford.log
.\Tools\RunUnity.ps1 -Method R35FieldSeat.Build -Log docs\shots\round35\fields\fields-r35-seat.log
.\Tools\RunUnity.ps1 -Method R35FieldShots.All -Log docs\shots\round35\fields\fields-r35-shots.log
.\Tools\RunUnity.ps1 -Method R35FieldShots.LanePlayer -Log docs\shots\round35\fields\fields-r35-player.log
```

The builders save `Battle_RedwaterFord.unity` and `Battle_CinderSeat.unity` under `Assets/Gravemarch/World/Scenes`. Reports go to `docs/shots/round35/fields`. Review frames go in its pass subdirectory, default `pass1`, with labelled `ford_sheet.png` and `seat_sheet.png`. Every individual still is 1920 × 1080. The Ford has 14 views and the Seat has 10. Each set includes both game camera endpoints, the red-rank comparison, an establishing view and an annotated marker map. The mark comparison uses the HUD’s red champion glyph and dark backing at game pixel size, plus a world-space red ring. Captures use the quiet-game camera poses. Particles are simulated before capture and the hero and marked capsules exist only during review.

The lane player uses the round-34 test preparation, refreshes the Core library, checks for both scene names, then invokes the private `BuildExe(bool, string)` with the fields test path. Run the player proofs one at a time with their own saves.

```powershell
$player = '.\Builds\Player_r35_fields\Gravemarch.exe'
$shots = 'docs/shots/round35/fields'
Start-Process $player -ArgumentList "-autotest $shots/auto_ford -savedir $shots/testsave_ford -battles 1 -seed 1 -autotestProvince redwater" -WindowStyle Hidden -Wait
Start-Process $player -ArgumentList "-autotest $shots/auto_seat -savedir $shots/testsave_seat -battles 1 -seed 1 -autotestProvince cinder_seat" -WindowStyle Hidden -Wait
```

The expected player evidence is a March on `Battle_RedwaterFord` and an Arena on `Battle_CinderSeat` reporting four stair mouths, six archer spots and six graves. Review the two rank views at full resolution, the bridge silhouette from the landing, the moving wheel in the player and the separation between the bright slag and the court paving. Use the next pass name when rendering revisions.
