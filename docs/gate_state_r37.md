# Redwater Gate · round 37

Redwater Gate is the March through a siege camp and into a captured border fort. Both Redwater Gate and The Sanguine Stair use `Battle_RedwaterGate`. The road runs along world +Z for 230 m. Gate towers flank a 24 m opening at 151 m. The player crosses the dry ditch on the fallen drawbridge before reaching that opening.

## Pass 1 field layout

| Metres from HeroStart | Ground and landmarks |
| --- | --- |
| 0–40 | An 11 m road of worn limestone slabs. Two standards and orange fires stand behind the start. Rows of pickets point north, with low timber ends along the verge. The standards use indigo cloth to reserve red for ranked opponents. |
| 40–110 | Wheel tracks and short straw stems cut through trampled brown earth. Two rows of tents on each flank lead to the engine yard. Its 16 m radius apron centres on 94 m. The catapult and lifting crane face the ballista, cannon and stacked shot across the road. |
| 110–170 | Scorched earth leads to a ditch centred at 141 m and cut 2.55 m into the visual ground. The 11.6 × 15.4 m timber deck spans the ditch. Its chains lie on its edges. Spikes fill both wings. Broken wall toes mark the opening at 151 m. The tower axes are 22 m either side of the road, with nominal nearest faces at 17.2 m. The 15 m radius court centres on 164 m. |
| 170–230 | Violet-brown flagstones and paired store walls enclose the yard. Two stacks of stores burn on each flank. The captain stands at 229 m by the first worn keep tread. The taller flight and the black banner with its ember mark stand behind the north cap. |

The road shoulders extend to joined collision rails. The rails flare from 16 to 18 m either side at the fighting pockets and last stand. Separate blockers close the ditch beside the deck. The flat Default-layer ground box has its top at zero. Core supplies the three rune-wall encounters, enemy movement and the last stand. The authored return markers also support a reverse March.

## Parts and light

| Owned source | Parts used |
| --- | --- |
| POLYGON Dark Fortress | Damaged large walls 01–08, rubble wall 01, corner towers 01–03, damaged battlements 02, drawbridge 01 and chains 01. Siege catapult, ballista, cannon, cannonballs, scaffolds 01/03 and crane 01. Tents 01–03, crates, braziers, corpse spikes, rubble piles, bricks and planks, stairs 01, banner 02 and fire 01. |
| POLYGON Dark Fantasy | Dark flag 02 and barricades 02/03 for the pickets and ditch. |
| POLYGON Dungeon Realms | Camp tents 01–04 in the outer ranks. |
| Existing Gravemarch field tools | Metric slab painting, ground detail and normals, panorama sampling, URP night grade, shadow merging, game-camera poses, animated pose baking and HDR-to-sRGB capture. |

The recipe paints the ground and sky, and derives field-specific finishes from the owned material maps. A lavender moon lights the road under an indigo sky. Far fog is deep teal. Friendly fire is orange. Enemy flames have deeper amber cores and a muted rose edge. Arrow slits glow ember and the fire pools use pale-gold light. The battlefield has its own global volume and a lavender BodyLight key. Audio uses the existing Cinder fire and wind ambience with gravel steps.

The campaign keeps the Rimewatch fallback for `redwater` and the Cinderwick fallback for `sanguine_stair`. Previously baked Harrowmark anchors acquire the new province name when loaded. The current map builder also authors the new name. The autotest already selects by province ID. `GMGrounds` reads the Hold objective contract and has no scene-name table.

## Dispatcher

From `E:\Projects\Gravemarch_lanes\quick`, use Unity 6000.6.5f1 with graphics available. For the full pass the player method builds and checks the scene, runs the audio audit, then writes the quick-lane executable. Capture the saved field and run the two player checks against that executable.

```powershell
.\Tools\RunUnity.ps1 -Method Gravemarch.WorldEditor.R37Gate.Player -Log docs\shots\round37\quick\gate\build.log
.\Tools\RunUnity.ps1 -Method Gravemarch.WorldEditor.R37Gate.ShotsPass1 -Log docs\shots\round37\quick\gate\shots.log
.\docs\shots\round37\quick\gate\run_gate.ps1
```

For a scene-only build, run `Gravemarch.WorldEditor.R37Gate.Build()`. It saves `Assets/Gravemarch/World/Scenes/Battle_RedwaterGate.unity`, registers the scene in the build settings and existing Core scene catalogue, and writes `docs/shots/round37/quick/gate/gate_report.txt`. Generated field assets use the prefix `Assets/Gravemarch/World/Generated/R37_RedwaterGate_`.

`Gravemarch.WorldEditor.R37Gate.Shots("pass1")` is the parameterized editor entry point. The parameterless `ShotsPass1` wrapper works with Unity's `-executeMethod`. The pass folder receives 14 PNGs at 1600 × 900 and a camera and colour ledger. Images 01–06 each have a high and a close view. Images 03 and 05 stage a hero, two soldiers and a ring-marked captain. Image 07 looks along the breach from the side. Image 08 is the overhead plan.

The runner opens two visible, windowed 1600 × 900 sessions with VSync. Each uses `-autotestProvince redwater -battles 1 -seed 1` and a fresh save folder under `gate/player/<timestamp>/`.

- `win` uses `-autozoom 1 -rankshots` and plays to the result. The runner checks the reported March victory, the audio log's loaded scene, exceptions and screenshots.
- `cameras` uses `-autozoom 0 -bodyshots 105`. The regular `04_battle_*` shots use the close camera. The existing body-shot routine then stages nearby enemies, includes a ranked target, pauses the same fight and writes `body_high.png` and `body_low.png` with the HUD hidden. It exits after writing its scene receipt. The runner prints the battle time, wall time, exceptions and shot paths.

## Pass 1 verification

Standalone Roslyn compilation against the lane's Unity Bee references passed for the player, editor-runtime and editor assemblies with zero errors. They emitted 115, 115 and 113 warnings respectively. None identified a new Gate source. All 47 distinct dressing and fire prefab paths and the three enemy review prefabs exist. An independent one-metre flood of the authored collider layout found all 17 ambush positions reachable with 0.4 m clearance, a continuous centreline and a closed perimeter. The PowerShell runner accepted synthetic win and capture records and rejected missing evidence.

The Unity build report measures the gap and both tower setbacks from placed renderer bounds. It checks overhead geometry, the driveable deck, colliders, water objects/materials, light hues and road-side heights. It checks marker counts and names, each marker's support and capsule clearance, reachability in Core's actual NavGrid, pocket flanks and the road centreline. It lists ambush results individually, dressing counts, source paths, missing prefabs, collider and light counts, and renderer and triangle totals.

The dispatcher built the pass 1 player and captured all 14 frames. The build measured 17.20 m to each tower face and a 24.00 m breach, with zero overhead violations, zero water findings and 17 of 17 ambushes reachable. The plan and engine-yard frames showed large empty stretches. The breach side view showed smooth tower faces, and the last-stand close view showed a sideways flight in front of two panels.

## Pass 2

| Stretch | What to look for from the game cameras |
| --- | --- |
| Start and tent streets | Loaded bedrolls and supply bays mark the verge. Pickets run past two ranks of ochre and indigo tents, guy lines, weapon racks, barrels and wagons. Fences follow the raised outer bank. Round tents and a broken rock skyline stand behind it. |
| Engine yard | The catapult wheels and a reload bay frame the west edge of view 03. The ballista and cannon occupy the opposite rim. Separate work platforms, a crane, ammunition wagons and pyramids of shot surround the open pocket. Cart ruts cross broad straw and ochre mud patches. |
| Ditch and breach | The original Dark Fortress drawbridge sits at its native width and length. Its timber uses the pack's jointed plank texture, with the original ironwork, two lengths of fallen chain per side and grated ends. Two staggered rows of spikes line the 3.15 m dry cut. Low rubble fans spread from the 24 m opening. |
| Curtain and keep | The towers use two storeys of native 5 m wall bays with window openings, corner pieces, parapets and roofs. Pillars and damaged battlements articulate the curtain. The courtyard has wagon bays, burning stores, braziers and a stone tread at the captain's marker. Eight adjoining stair runs climb to a gatehouse on a masonry base. A charred banner with an ember mark hangs on the west pier within the last-stand close frame. |

The pass 1 field copy of `Brick_Large_01` had empty base and normal map slots. Its source uses the Synty brick shader with separate base, normal and triplanar inputs. Pass 2 binds the original masonry materials. Where fabric, timber or iron needs a local palette, it copies the source material with its shader and maps, then replaces the colour atlas. The lavender moon and indigo sky carry through to the courtyard. Pale-gold point lights illuminate the ground around the amber flames.

### Counts and validation

An offline run of the placement code resolved 82 distinct scenery prefab paths and counted 1,297 instances. The bounds check found zero road-height or overhead conflicts. An independent one-metre grid flood with 0.4 m clearance reached all 17 ambushes and both pocket flanks, with a sealed perimeter and a clear 230 m centreline. The engine-yard band from 80 to 120 m contains 78 pieces west and 80 east. Of those, 51 west and 53 east lie within 25 m of the centreline. The report includes the other bands and the approach behind the start.

Each Unity build writes a fresh density line per 40 m band to `docs/shots/round37/quick/gate/gate_report.txt`. It counts each placed prefab once at its final renderer-bounds centre. It reports west, east and centre separately, with a near-road subtotal for each side. Lights, window backings, particle systems and shadow proxies do not contribute.

Roslyn compiled the player, editor-runtime and editor assemblies against this copy's Unity 6000.6.5f1 Bee references with zero errors. Warning counts were 115, 115 and 113, with none in the changed sources. The dispatcher subsequently moved the two ditch fires to x = ±12.8 m at z = 150.8 m and built the player. Its report records 1,454 renderers, 1,701,968 LOD0 triangles, a 17.20 m setback on both towers, a 24.00 m opening, zero overhead or water findings and 17 of 17 reachable ambushes. All 14 pass 2 frames were captured.

### Dispatcher run

Run the player build before capturing so the saved scene contains the pass 2 dressing. The capture wrapper uses the original 14 camera poses and writes the PNGs and colour ledger under `docs/shots/round37/quick/gate/pass2/`.

```powershell
.\Tools\RunUnity.ps1 -Method Gravemarch.WorldEditor.R37Gate.Player -Log docs\shots\round37\quick\gate\build_pass2.log
.\Tools\RunUnity.ps1 -Method Gravemarch.WorldEditor.R37Gate.ShotsPass2 -Log docs\shots\round37\quick\gate\shots_pass2.log
.\docs\shots\round37\quick\gate\run_gate.ps1
```

## Pass 3

The review covered all 14 pass 2 images. The start, breach approach and keep facade supply the close-camera landmarks. The high camera showed the gaps between the inner supplies and the tent streets, the white square fire bases, and the painted border and diamond beneath the captain.

| Place | Pass 3 dressing |
| --- | --- |
| Road and siege camp | Low groups on both shoulders include split timbers, torn-down crates, sacking, spent bolts and face-up shields. The soil shifts between umber, churned clay and dark mud caught in cart ruts. Short straw stems gather on the dry edges. The two standards behind the start use dark indigo. The Host’s tent roofs, including the outer ranks and fort barracks, carry amber ember marks on dark brown canvas. |
| Engine yard and breach | A flat cart wheel, chain, broken ammunition box and spilled shot identify a repair or reload site. Bricks, fallen barricade sections and bones take over toward the wall. Local groups follow the outer arcs of both fighting pockets, with 9 m of radius reserved at their centres. The fallen bridge and its two flanking fires at x = ±12.8 m retain their pass 2 positions. |
| Courtyard and keep | Irregular warm flagstones continue beneath the captain to the stair foot. Cracks, moss in the joints and ash break up their faces. Foot traffic leaves a gently worn approach through the same paving. The pass 2 brass lines, diamond and separate mesh strip have been removed. |
| Fires | The camp uses the owned Dark Fortress octagonal coal brazier. The fort uses the Dark Fantasy open iron basket. Their legs sit below grade where the road requires a low rim. Scorch and windblown ash follow the actual hearth positions. Amber flames and pale-gold light pick out the dark rims against the ground. |

### Counts and checks

An offline replay of the placement recipe using prefab footprints placed 287 new low pieces, 141 west and 146 east. Their highest top was 0.438 m. The replay kept their footprints in the 6–15.5 m band, clear of the dry crossing and the two inner fighting circles. Projecting their centres into the saved pass 2 high-camera poses put 14 inside the camp frame, 16 inside the engine-yard frame and 20 inside the last-stand frame. These are geometric estimates before rendering and occlusion.

| Metres from HeroStart | New shoulder pieces west | New shoulder pieces east |
| --- | ---: | ---: |
| −40 to 0 | 5 | 4 |
| 0 to 40 | 17 | 18 |
| 40 to 80 | 25 | 24 |
| 80 to 120 | 33 | 32 |
| 120 to 160 | 11 | 12 |
| 160 to 200 | 21 | 24 |
| 200 to 240 | 23 | 29 |
| 240 to 280 | 6 | 3 |

The dispatcher build writes the complete per-band census to `gate_report.txt`. Each west and east line includes a `verge` subtotal for **all** placed prefab centres 6–15.5 m from the centreline, including pass 2 dressing. The adjacent `near` subtotal still covers 25 m. Counts use final renderer bounds and exclude roof ink, lights, particles and shadow proxies.

Standalone Roslyn compilation against this copy’s Bee references passed for the player, editor-runtime and editor assemblies. Warning counts were 115, 115 and 113, with zero errors and no warnings in the Gate sources. A separate one-metre flood with 0.4 m clearance reached all 17 ambushes, all four pocket flanks and the full centreline inside a sealed perimeter. The five light hues passed the existing colour rule. All nine tent models supplied roof faces for the ember stencil. The actual pass 3 renderer census, NavGrid result, seed-1 player checks and visual review await the dispatcher run.

### Dispatcher run

Build the player first so the capture uses the rebuilt scene. `ShotsPass3` uses the same 14 poses, staged figures and colour ledger as pass 2. It writes to `docs/shots/round37/quick/gate/pass3/`.

```powershell
.\Tools\RunUnity.ps1 -Method Gravemarch.WorldEditor.R37Gate.Player -Log docs\shots\round37\quick\gate\build_pass3.log
.\Tools\RunUnity.ps1 -Method Gravemarch.WorldEditor.R37Gate.ShotsPass3 -Log docs\shots\round37\quick\gate\shots_pass3.log
.\docs\shots\round37\quick\gate\run_gate.ps1
```

### Changed files

The editor files are in `Assets/Gravemarch/World/Editor/`.

- `R37Gate.cs`
- `R37GateDressing.cs`
- `R37GateFinish.cs`
- `R37GateGround.cs`
- `R37GateShots.cs`
- `R37GateVerge.cs` and `R37GateVerge.cs.meta`

The handoff record is `docs/gate_state_r37.md`.

## Pass 4

The dispatcher built pass 3 and captured all 14 views. In `01_start_close` and `08_plan`, the blown-out tents still had their brown albedo atlases bound. The brightest channel in each of the three saved atlases was 82/255 sRGB. Three of the four tent materials had Synty emission enabled and an empty saved `_Emission_Map`. Pass 3 had assigned `Texture2D.blackTexture` to that slot. After reopening, the Basic and Standard graphs sampled their white default across the whole mesh. The Dungeon Realms variant multiplied it by 4.594794.

Pass 4 turns off the Synty emission switches, clears the emission colours and disables the emission keyword on the tent materials. The owned shaders shade the charred atlas with their existing normals and cutouts. Each roof keeps its separate amber ink mesh. The Dungeon Realms fences, poles, string and spikes also drop the inherited emission gain. All five models' UV bounds sample black in the pass 3 emission mask. The builder updates the same obsolete HDR value on the two cached pass 2 tent variants if present.

The courtyard basket uses one Dark Fantasy mesh whose emission was already off. Its fire and spread particles shared an additive flipbook with a neutral RGB multiplier of 3. The courtyard baskets now use a matte umber tint for the solid mesh. Their particles use RGB (1.0, 0.43, 0.085) and 72% of the original start alpha so overlapping cards retain an amber core. This treatment applies to the 14 baskets in the courtyard and at the keep steps.

### Build check and verification

`Build` and `Player` now check every material named `R37_*` in the generated asset folder. The report records the material count and violations. Failures identify the asset, shader property, measured luminance and limit, and stop the build before the scene is saved or the player is packaged.

| Input | Build limit |
| --- | --- |
| Base colour | Rec. 709-weighted RGB of 0.9. An exact unit-white multiplier is valid with a bound albedo texture asset. |
| Emission colour | 1.5, including any gain above one. The two original fire particle materials and the ember-window material may use finite HDR values. |
| Tent canvas | Zero emission, emission switches off and a saved HostCanvas albedo atlas. The atlas bake also rejects any RGB channel above 102/255 sRGB. |

Standalone Roslyn compilation against this copy’s Unity 6000.6.5f1 Bee references completed with zero errors and no Gate warnings. An offline replay of the report code found 10 violations in the 43 saved pass 3 materials and zero in the 46 projected pass 4 materials. Eleven injected faults were rejected, including bright base and emission colours, a missing roof atlas, an enabled tent emission switch and a material with a misleading fire name.

### Dispatcher run

The pass 4 player build and visual confirmation are pending. Build first, then capture the saved field. `ShotsPass4` writes the original 14 views and colour ledger to `docs/shots/round37/quick/gate/pass4/`. Inspect `01_start_close` and `08_plan` for shaded brown roofs with small amber marks, `02_camp_high` for the upper-right rope and pole, and `06_last_stand_close` for distinct flame and solid basket detail.

```powershell
.\Tools\RunUnity.ps1 -Method Gravemarch.WorldEditor.R37Gate.Player -Log docs\shots\round37\quick\gate\build_pass4.log
.\Tools\RunUnity.ps1 -Method Gravemarch.WorldEditor.R37Gate.ShotsPass4 -Log docs\shots\round37\quick\gate\shots_pass4.log
.\docs\shots\round37\quick\gate\run_gate.ps1
```

### Changed files

- `Assets/Gravemarch/World/Editor/R37Gate.cs`
- `Assets/Gravemarch/World/Editor/R37GateDressing.cs`
- `Assets/Gravemarch/World/Editor/R37GateFinish.cs`
- `Assets/Gravemarch/World/Editor/R37GateShots.cs`
- `docs/gate_state_r37.md`

## Dispatcher review and proof (2026-11-27)

Codex (gpt-6.2-astra) wrote the builder; the dispatcher ran every Unity step and reviewed every image.
- Pass 1 (`gate/pass1/`): rules passed but the field was empty brown ground and the fort read as blank slabs.
- Pass 2 (`gate/pass2/`): dense camp, real Dark Fortress masonry, keep facade; the build first failed its own
  "emitter in gate opening" check (two ditch fires at x = ±8.9 m), moved by the dispatcher to ±12.8 m. Left: bare
  ground in the high camera, mustard earth, a lavender "sports court" yard with yellow lines, flat white fire bases,
  bright blue enemy tents.
- Pass 3 (`gate/pass3/`): low clutter within the 6-15.5 m band, umber ground, flagstone yard, coal baskets, charred
  canvas. Regression: every tent rendered pure white (canvas emission with an empty mask).
- Pass 4 (`gate/pass4/`): canvas emission off; a luminance check on every R37 material now fails the build. Accepted.
- Final build `R37Gate.Player`: `GMAudio check OK`, player Succeeded into `Builds/Player_r37_quick` (A+B+gate), report:
  1,749 renderers, 1.85 M LOD0 triangles, towers 17.2 m from the road centre, gap 24.0 m, 0 overhead, 0 water,
  17/17 ambushes reachable.
- Player (`run_gate.ps1`, `gate/player/20261127_023442_2876919/`): bot **March won in 169 s**, 0 exceptions;
  camera pair at 111 s: `cameras/body_high.png` (high) and `cameras/body_low.png` (close), plus `win/04_battle_*`.
- Git: the scene `Battle_RedwaterGate.unity` is tracked like the other fields; the generated `R37_RedwaterGate_*`
  materials, meshes and textures are ignored (store-derived) and come back by running `R37Gate.Build()` (Core A after
  merging). The Ford scene stays in the project and in the build list, unused by the campaign.
- Not verified: frame rate (1.85 M triangles vs the Ford's 0.54 M; no FPS run), Sanguine Stair played on this field,
  the conquest map label rendered in the player (code and anchors renamed; not screenshotted).
