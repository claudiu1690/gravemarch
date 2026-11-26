# Pale Keep throne hall · round 36

The Regent holds court in a ruined, roofless great hall. Two rows of seven pillars frame the north dais. The moon shines through an unglazed rose window onto the throne steps. East and west stairs descend into torchlit vaults. A broken south wall and a dark stone entrance leave the low camera a clear view north. The hall is 62 × 64 m inside. The walls reach about 14 m and the rose crown reaches 17.85 m.

## Pass history

**Pass 1.** The terrace became a roofless throne hall with pillar rows, an open rose window and a stepped dais.  
The low camera established the room. The high camera showed pale flags and little candlelight on the floor.

**Pass 2.** Carved tomb lids, a woven runner, stronger candle pools and enclosed side stairwells gave the high view more detail.  
Removing the rafter shadows cleared the stripes. The brighter floor reached 15.0324% magenta in the south view.

**Pass 3 · accepted.** Dark plum flags, sparse calcite and a seven-metre brass-lined stone compass restored contrast under the fighters.  
All seven views passed the magenta limit. The darker south arch and rubble cleared the stair and camera proofs.

**Final.** The runner’s blue dyes are about 28% lower in value and 15% lower in saturation, with the original gold thread.  
The six tomb lids use a plum inner panel near `#4A3848`, framed by the brass edge and carved relief.

## Building and reviewing

Run Unity 6000.6.5f1 with `-executeMethod` and one of these entry points. The working scene is `Assets/Gravemarch/World/Scenes/Battle_PaleKeep.unity`.

| Method | Result |
| --- | --- |
| `Gravemarch.WorldEditor.R36Hall.Build` | Replaces `R36_Hall`, regenerates its assets, checks clearance, markers, colliders and navigation, then saves the scene. Defaults to `final`. |
| `Gravemarch.WorldEditor.R36HallShots.RenderFinal` | Captures Pale Keep and Keep Terrace from the same six game cameras and a separate whole-hall camera at 1600 × 900. Keep Terrace is opened read-only. |
| `Gravemarch.WorldEditor.R36HallShots.LanePlayer` | Builds the debug lane player at `Builds/Player_r36_hall/Gravemarch.exe` with `GM_DEBUG`. |
| `Gravemarch.WorldEditor.R36Hall.BuildRenderAndPlayer -hallpass final` | Builds, renders and produces the lane player in one Unity run. |

`RenderPass1`, `RenderPass2` and `RenderPass3` select the earlier shot directories. The final build report is `docs/shots/round36/hall/final/build_report.txt`. Matched PNGs and `stats.txt` are in `docs/shots/round36/hall/final/editor/`.

## Source and assets

The seven scripts are under `Assets/Gravemarch/World/Editor/`.

| Script | Responsibility |
| --- | --- |
| `R36Hall.cs` | Scene build, output paths, removal of the old exterior, protected state and merged shadows |
| `R36HallArchitecture.cs` | Masonry, aisles, stairwells, court furnishings, throne and lights |
| `R36HallFloor.cs` | Flagstones, veins, inlay and woven runner texture |
| `R36HallLedgers.cs` | Carved grave lids, memorial slabs and wax |
| `R36HallSurfaces.cs` | Private materials and atlases, textile meshes, vault masonry and moon sky |
| `R36HallChecks.cs` | Geometry, sightlines, renderer and light counts |
| `R36HallShots.cs` | Matched renders, colour measurements and lane player |

Ship the scene with `Assets/Gravemarch/World/Generated/R36Hall/` and its Unity metadata. This is an ordinary project folder. It holds `Hall_Marble.png` and `Marble.mat`, the damask texture/material and runner meshes, carved lids and their materials, wax, corner paving, vault meshes and masonry, `WindowNight.png`, `WindowSky.mat`, private Synty atlas/material copies and the A/B shadow proxy meshes. The shared post profile is `Assets/Gravemarch/World/Generated/R35Scenery/R35_PaleKeep_Post.asset` (+0.18 EV, saturation +21). All hall outputs use ordinary project directories.

## Fight and ending contracts

- Keep the 45 × 45 m cut-corner floor at world origin and y = 0, its `Ground` collider, all `B_*` blockers, wards, dais steps, pedestal and `DaisRune`. Keep the three stair mouths 8 m wide. New hall scenery has zero colliders. Floor dressing stays under 0.2 m. Keep the camera and rain flight clear above the play floor through 20 m.
- Preserve every serialized `BattleMarkers` field and every marker transform. Names include `HeroStart`, `CaptainSpot`, `Banner`, `BossSeat`, `Throne`, `OathSpot_Left`, `OathSpot_Right`, `OathSpot_Near`, `Spawn_Stair_E/S/W`, `StairFoot_E/S/W`, `ArcherSpot_01` through `04` and `Spawn_Grave_01` through `06`. Keep the `SM_Prop_Throne_01` seat. The disabled renderers named `Grave emergence` under `Court emergence sockets` preserve the former bailey spawn-source positions used by `Battle.FindSources`.
- Keep `Moon`, `WightRim`, `EmberFill`, `Light_Grave`, `Light_Throne`, `Light_Bowl`, `Light_Wall`, `Light_Landing_0`, `Light_Landing_2`, `Light_Landing_6`, `Light_Stairwell` and `R35_Dress_Lamplight`. Only `Moon` casts shadows. Keep every grave light and the dais ward at their authored strength.
- The rain ending cools the directional and `Light_*` lamps and `R35_Dress_Lamplight`. It uses `B_Dais` for wet stone, `DaisRune`, `Light_Throne` and `ThroneFlame` for the throne cues, and `FX_Fog_01` for fog visibility. Wind uses `*_Flag`, `Flame_Bowl`, `GraveFlame` and `FX_Fire_*`. The Regent's dust travels north toward the window. Rain falls through the open roof and the camera rises vertically into cloud. The removed bailey and keep towers supplied no required ending sockets.

## Proof

Pass 3 is the accepted baseline. The authored collider census includes the three ward colliders on the ignored layer. [Build report](shots/round36/hall/pass3/build_report.txt) · [Editor stats](shots/round36/hall/pass3/editor/stats.txt) · [Terrace proof](shots/round36/hall/pass3/palekeep_proof/terrace_proof.txt) · [Regent autotest](shots/round36/hall/pass3/boss/report.txt)

| Measure | Accepted pass 3 |
| --- | --- |
| Visible LOD0 mesh renderers / triangles | 658 / 428,382 |
| Shadow proxies / proxy triangles | 6 / 207,716 |
| Lights / shadow lights | 48 / 1 |
| Bounds and 8 m stair clearance / vault eye rays | Pass / 18 of 18 each side |
| Unblocked BossSeat moon samples | 7 of 12 |
| Authored colliders / colliders used by NavGrid | 25 / 22 |
| Walkable area / solid prop capsules | 2,358 m² / 0 |
| Edge runs held / camera views cut | 12 of 12 / 0 of 1,440 |
| Regent autotest | Won in 287 s, three banners |
| Full-frame magenta across seven views | 0.0000–0.0051%, highest in view 1 |
| Full-frame red, views 1–7 (%) | 0.0922, 0.1218, 0.0022, 0.3364, 0.0628, 0.0690, 0.0002 |

**Final measurements**

<!-- final numbers -->
Measured by the dispatcher on the final build (`R36Hall.Build`, `RenderFinal`, `LanePlayer`, then the player proofs on
`Builds/Player_r36_hall`, saves under `Builds/testsave_r36_hall/`). [Before/after sheet](shots/round36/hall/PaleKeep_before_after.png)

| Measure | Final |
| --- | --- |
| Visible LOD0 mesh renderers / triangles | 658 / 428,382 |
| Lights / shadow lights | 48 / 1 |
| Bounds and 8 m stair clearance | Pass |
| Player NavGrid (before r35 → final) | 22 colliders, 2,358 m², 0 capsules → 22 colliders, 2,358 m², 0 capsules |
| Edge runs held / camera views cut | 12 of 12 / 0 of 1,440 |
| Regent autotest (`-autotestProvince pale_keep -seed 1`) | Won in 310 s (before: 291 s), three banners, 0 exceptions |
| Full-frame magenta, views 1–7 (%) | 0.0019, 0.0006, 0.0000, 0.0002, 0.0000, 0.0024, 0.0000 |
| Full-frame red, views 1–7 (%) | 0.0976, 0.1216, 0.0022, 0.3376, 0.0632, 0.0687, 0.0002 |
| Mean saturation, views 1–7 | 0.388, 0.365, 0.371, 0.403, 0.409, 0.456, 0.545 |

The colour test counts pixels with S > 0.45 and V > 0.25 in the saved PNG. Magenta spans 285–335° and red spans 345–15°. Percentages use the whole frame. Mean saturation is descriptive. Check skeletons, the hero and spell edges in the player boss shot, the small compass in view 3 and the south jambs in view 6.

## Integration and rollback

Never run `TerraceBuilder` or `R35Scenery` on this scene. Use the Hall entry points for subsequent rebuilds. The player navigation baseline is 2,358 m² with zero solid prop capsules.

To revert the hall, close the scene and restore the dispatcher's **round-35** `Battle_PaleKeep.unity` to `Assets/Gravemarch/World/Scenes/Battle_PaleKeep.unity`, preserving the scene's original `.meta` GUID, `bd646a3d3f3c6444198a1f80ad904421`. Use `docs/shots/round36/hall/r35_scene_backup/Battle_PaleKeep.unity` (a copy of the dispatcher's backup). It contains `R35_Scenery` and `Bailey` and has SHA-256 `E58E97846706C7C54C660BFC5001CC78649F6CE1E2C81B5D255DFE33A8BEC95A`. Reopen the restored scene and verify the navigation baseline. [Verified round-35 scene backup](shots/round36/hall/r35_scene_backup/Battle_PaleKeep.unity)
