# Redwater Ford, round 36

## The crossing

The river flows east over shingle and a thin layer of clay. The old bridge crosses upstream on a straight axis at −5.7°. From south to north its six bays are standing, fallen, standing alone, broken in two, missing and held by the Host. All seven piers survive. The sixth pier counting from the south is broken short. Nine smaller masonry pieces trail downstream. The original blocked wagon and a second tipped cart sit on opposite sides of the gravel bar.

The bridgeheads are at (−30, −4) and (−47, 166) in XZ metres. Both moved 2 m west of Fable’s nominal line. Reconstructing the curved March rails gave about 1.4 m between the fourth interior pier and the outside face of the west rail at the nominal position, and 3.4 m after the move. The south fork has a blocked paved approach, a crimson standard and shingle ruts between two marker posts. Both canoes lie east of the track. The northern ruts join the Host’s paved road near (10, 174). Both bridgeheads have ramps. The approach on the Host’s side has its own barricade and fire.

The walkable ground box still tops out at y = 0. The nine route markers define the 228.1 m curved road guide. Core measures 230 m through its route and site. The field has 17 ambushes, four edge spawns and three graves. The 11 m road, 10 m shelves, centreline offsets of 18 m for the rails, wagon blocker, captain spot, site and both road ends use the round 35 layout. The builder checks the ground below each marker, capsule clearance and the original 86 colliders before saving.

## Bed and surface

The level surface is at y = +0.06 m. Its 96 transparent tiles span 288 m across the river. The tile edges follow the banks, and neighbouring tiles share metre-based texture coordinates. In midstream the road bed is 8–12 cm below the surface through the middle of the track. Depth reaches 16 cm at the edge of the 11 m road, 49 cm at 8.5 m from the centreline, 67 cm at 15.5 m, 1.66 m at 30 m and 2.56 m in the channel. The wet grooves and gravel bar locally vary that profile. The gravel bar rises above the water. A shallow inlet reaches the north abutment. The wheel grooves hold water inland of the ordinary shore.

The bed paint mixes muted warm shingle (#786F61 to #978A75) with #827969 sand. Grain spacing and size vary across the current. Smaller pebbles sit in the gaps. The drowned kerb runs in broken lengths 6.10–6.45 m from the centreline. A feathered band of blue-green indirect light follows the individual stones on the tread and fades across the kerb into #34494A shelf silt. Pass 5 scales the submerged shingle’s RGB by (0.38, 0.98, 1.10) in the tread’s indirect-light texture before mixing in local lantern light. The depth profile and the warm pools at each lantern carry through from pass 4. Submerged lantern pools use #FFCA92. Deep sediment is #1A2A2E. A 1.5 m wet band and reeds mark the shore. The existing ColdShard crystals use #3E8F8A underlights. Amber and #4FA7A0 lights pick out the piers.

The builder copies the owned Water_Swamp material to `World/Generated/R36_RedwaterFord_Water.mat` and generates its shader at `World/Generated/R36_RedwaterFord_WaterSurface.shadergraph` from `Assets/Synty/PNB_Core/Shaders/Water.shadergraph`. On each rebuild it disconnects refraction, caustics, global foam and ocean displacement before shader import. It then removes nodes unreachable from the vertex and fragment outputs. This eliminates the Scene Color texture sample and the disabled features’ noise calculations from the Ford graph. The shore and depth gradient still sample scene depth.

| Function | Properties and values |
| --- | --- |
| Depth colour | `_Shallow_Color` #33666D, `_Deep_Color` #0A2630, `_Very_Deep_Color` #061820 |
| Depth and opacity | `_Deep_Height` 0.72, `_Very_Deep_Height` 3.2, `_Shallows_Opacity` 0.72, `_Base_Opacity` 0.92 |
| Highlights | `_Smoothness` 0.68, `_Enable_Normals` 1, `_Normal_Intensity` 0.63, `_Normal_Noise_Tiling` 0.5, `_Normal_Noise_Intensity` 0.11 |
| Normal motion | `_Normal_Tiling` 6, `_Normal_Pan_Speed` -1.4. `_Normal_Texture` uses the generated RippleNormal map |
| Surface current | `_Enable_Top_Scrolling_Texture` 1, `_Scrolling_Texture` uses the generated RippleCrests map, `_Scrolling_Texture_Tint` #90ADB2, `_Scrolling_Texture_Opacity` 0.16 |
| Current scale and direction | `_Scrolling_Texture_Tiling` (2, 3), `_Scrolling_Texture_Direction` (1.3/12, 0). A repeat measures 12 by 8 m and travels east at 1.3 m/s |
| Refraction | `_Enable_Distortion` 0. The generated graph has no refraction path or opaque-colour dependency |
| Foam | `_Enable_Shore_Foam`, `_Enable_Shore_Wave_Foam` and `_Enable_Shore_Animation` all 1. Both `_Shore_Foam_Color_Tint` and `_Shore_Wave_Color_Tint` use #C9D6D2 |
| Foam edge | `_Shore_Edge_Thickness` 0.085, `_Shore_Edge_Opacity` 0.16, `_Shore_Small_Foam_Opacity` 0.16, `_Shore_Wave_Speed` 0.12 |
| Other switches | `_Enable_Ocean_Wave`, `_Enable_Caustics` and `_Enable_Global_Foam` all 0. Terrain shoreline keyword off. Transparent queue 2980, shadow casting off |

The builder generates two 256×256 maps from continuous ripple slopes and feathered wave tips warped by owned PNB noise. Both maps repeat across tile edges and use filtered mipmaps. The graph samples two normal scales. A separate crest texture travels east and the obstacle wakes use the owned foam texture.

Before foam, surface opacity starts at 0.64 and reaches about 0.646 at 0.30 m of eye-depth difference. The PNB Fresnel input controls normal strength. A weak, unshadowed directional light follows the moon on the 96 water renderers using URP rendering layer 2. The combined direct light in open water before grading is approximately #95C0C5. URP evaluates this light in the existing clustered lighting pass. Removing it would risk returning the approved pale highlights to lavender.

The graph has no connected slots named `_Depth_Distance`, `_Water_Deep_Color`, `_Water_Near_Color`, `_Water_Far_Color`, `_Distant_Water_Color`, `_Top_Scroll_Color` or `_Shore_Foam_Intensity`. Several of those names survive in the serialized swamp material. The graph declares `_Foam_Color` with no outgoing connection. `_Fade_Distance` drives Fresnel power and retains the source value of 4.

## Counts and evidence

Pass 5 authors 96 water tiles, 48 shelf stones, 52 broken kerb stones and 15 larger channel rocks. The stones share the kit meshes and instancing-enabled materials. One unlit wake mesh carries the 25 short foam arms accepted in pass 4. The builder tests each downstream contact against the waterline and road. Arms taper from 0.26 m wide over 1.65 m, or 2.15 m at pier feet, with maximum alpha 0.29.

The 31 contact ripple emitters cover 24 shelf stones and all seven piers. They pause while culled and allow three particles each. Pass 4 had 43 emitters and a five-particle cap. The aggregate cap drops from 215 to 93. Six low fog patches sit under the standing bays. The full-width moving normals and crests run independently of these emitters.

| Scene count | Pass 4 measured | Pass 5 expected from the builder |
| --- | ---: | ---: |
| LOD0 mesh renderers before shadow proxies | 702 | 702 |
| LOD0 mesh triangles before shadow proxies | 540,251 | 540,251 |
| Lights | 69 | 69 |
| Particle systems | 88 | 76 |
| Colliders | 86 | 86 |

Each build writes measured counts, marker checks, missing assets and water settings to `docs/shots/round36/ford/ford_report.txt`. Pass 4 had zero missing prefabs and all 17 ambush markers walkable. Its player won at 194 s. The fixed-camera pair was 0.502 s apart, with mean RGB difference 14.134/255 and 95.31% of sampled pixels changed.

The RX 9070 XT crowd runs used 1600×900, uncapped rendering, a 300-enemy target and `-quitat 200`.

| Ford player | Average FPS | 1% low FPS | Mean GPU time with 100+ alive |
| --- | ---: | ---: | ---: |
| Round 35 | 216 | 132 | 1.9 ms |
| Round 36 pass 3 | 170 | 102 | 2.3 ms |

Pass 3 lost 21.3% of average FPS against round 35. Its worst heavy frame was 14 FPS at 34 s with 276 enemies alive. The 10% average-FPS budget corresponds to at least 194.4 FPS. Pass 5 still needs the matched player benchmark and the March win.

## Ward-three stall

The pass 1 log ends after the third ward screenshot at about 77 battle seconds. Both the before and pass 1 logs report 8,640 square metres of walkable ground, zero March gap walls and identical opening widths at all three wards. Ward three measured 22.3 m left and 17.8 m right. Core sizes the grid from eligible colliders, excluding the large ground slab. Its scenery scan added 11 automatic capsules before and one in pass 1. That accounts for the drop from 96 to 86 eligible colliders and changes the exterior bounds from 110 to 70 cells wide. Both grids were 245 cells long. Reconstructing Core's third-ward selection against the saved pass 1 scene gives ambush markers 13, 14 and 15. Their centres are 4.88 to 4.92 m from the nearest authored blocker, including clearance for Core's 2 m spawn jitter. The minimum clearance across all 17 centres is 4.31 m.

The water and wake shaders animate on the GPU. Ripple particles use Unity's capped emitter. The pass 1 proof finished at 20.500 s. The available log contains neither an exception nor a thread stack at the freeze. Its cause is open. The pass 2 proof logs the live grid result for every ambush marker and the names and positions of Core's automatic blockers.

## Run from the project root

The runtime and editor assemblies were checked offline against the project's cached Unity references.

```powershell
$env:GM_R36_FORD_PASS = 'pass5'
New-Item -ItemType Directory -Force docs/shots/round36/ford | Out-Null
.\Tools\RunUnity.ps1 -Method R36Ford.BuildRenderPlayer -Log docs/shots/round36/ford/pass5_build.log
```

The combined entry calls `R35FieldFord.Build()`, `R36Ford.Render()`, then `R36Ford.LanePlayer()`. All names are in the global namespace. Rebuilds reuse the Ford’s asset paths and retire the old painted-water assets after the replacement scene saves. The player entry uses the existing Core library.

The pass directory contains nine 1920×1080 stills, `ford_sheet.png` and `render_inputs.txt`. The four high views cover the fork, moving shallows, gravel bar and northern join. `ford_water_bands.txt` records median RGB and luma from the mid-ford high PNG within 4 m of the centreline and on each shelf 7.5–11.5 m out. Pass 4 median luma measured 88/255 on the tread, 34 on the west shelf and 26 on the east shelf. The pass 5 tread target is 70–75/255. The shallow material input has 17.4% lower HSV value and 19% lower relative HSV saturation. The player and the high-camera PNG establish the final visible colour. Two third-person views look north and back across the bar. Two red-rank views stage the elite in the water at (8.3, 61.5). The high shot also writes `ford_rank_colour.txt`. It counts saturated red and magenta samples around the figures before drawing the HUD rank glyph and counts visible red samples on the elite ring separately. The whole-bridge view completes the set. The review simulates particles and uses the game camera poses and post-processing. The Ford review camera requests depth and disables its opaque-colour copy. It records the observed depth binding in `render_inputs.txt`. Core’s persistent player camera inherits the shared PC opaque-texture setting. Registered combat effects, including Sword Slash 10 and Spikes attack, use scene colour for their own distortion. The shared player copy continues to serve those effects.

```powershell
$playerShots = 'docs/shots/round36/ford/pass5/player'
New-Item -ItemType Directory -Force $playerShots | Out-Null
& .\Builds\Player_r36_ford\Gravemarch.exe -autotest $playerShots -savedir docs/shots/round36/ford/save_pass5 -battles 1 -seed 1 -autotestProvince redwater -fordpair -logFile "$playerShots/player.log"
```

With `-fordpair`, frame A uses the live high camera at 20 battle seconds. The first frame at least 0.5 battle seconds later uses the same position, rotation, FOV and projection for frame B. The proof immediately restores the camera. Both PNGs include the HUD. The comparison reads the two actual screenshots. It excludes the top-left objective panel and bottom HUD belt, and reports the remaining pixel count, mean absolute RGB channel difference out of 255 and percentage of pixels with any RGB change. Moving actors, floating combat text and lighting contribute.

## Final result (dispatcher, pass 5, checked in the player)

Pass 5 is the shipping state. The lane player is `Builds/Player_r36_ford`. The before and after sheet is
`docs/shots/round36/ford/ford_before_after.png`: round 35 player against round 36 player, high and third-person cameras,
the fixed-camera pair, the bridge line and the elite in the shallows.

- **Reads as water.** From the high camera the 11 m ford is a paler, shallow blue-teal band. The channel on either side
  is dark blue-green. Moving ripples and amber lantern glints cover the whole surface. From the third-person camera it
  reads as a river at once. Demons separate well against it.
- **It moves.** With the camera frozen, 96.3% of pixels change in 0.5 s (mean 13.4/255).
- **The bridge story.** From the landing, the broken bridge line runs bank to bank on the left. The wide view shows both
  bridgeheads, the standing, fallen and missing bays, and the stone washed down to the ford. From the high camera the
  story is told by the fork, the barricade and the strewn bridge stone.
- **March contract.** The autopilot March was won in 219 s with 17 of 17 ambush markers walkable. Passes 2 to 5 all won.
  Pass 1 froze once at about 77 s; the cause was not found and the freeze did not happen again.
- **Colour rules.** Crystals and lights stay teal. There is no red or magenta on the water. Lantern pools stay warm.
- **Frame rate.** 300-horde runs at 1600×900, uncapped, `-quitat 200`, run the same day: the round 35 test player
  averaged 178 fps (1% low 107, GPU 1.9 ms) and the round 36 pass 5 player 176 fps (1% low 109, GPU 2.4 ms). The cost is
  within run-to-run noise. The game is CPU-bound, so the extra 0.5 ms of GPU time does not show. The round 35 figure of
  216 fps was measured on a quieter machine. Refraction is off.
- **Not done this round.** The wading splashes under bodies (they need Core's `Horde.cs`/`Enemy.cs`).
