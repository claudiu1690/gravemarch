# Gravemarch round 36 ground

Pass 4 targets `Battle_VesperAbbey/GroundVisual` and `Battle_Cinderwick/GroundVisual`. Each uses one URP Lit ground material with a 2048 × 4096 albedo and normal bake. The lane adds decorative foliage only in Vesper. Both fields use their round 35 pass 8 lighting, post profiles, fire effects and spawn cues.

## Vesper Abbey

Pass 2 supplies the green turf palette, blade contrast, tiling and sampling coordinates. Smaller, irregular olive patches soften its brightest areas. The bake uses open grass as the pass 2 value reference for the midtones. Pass 3 supplies the road-following warm setts, darker joints, occasional sunken or missing stones, and rounded shoulders. Dirt follows cart tracks, doors and the low road verge.

| Owned source directory | Files | World repeat |
| --- | --- | --- |
| `Assets/Synty/PolygonGeneric/Textures/` | `Generic_Grass.png`, `Generic_Grass_Normals.png` | 2.8 m |
| `Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Terrain/` | `Grass_Swamp_Texture_01.png`, `Ground_Normals_Swamp_01.png` | 6.4 m, rotated |
| Same terrain directory | `Mud_Debris_Texture_01.png`, `Mud_Debris_Normals_01.png` | 3.7 m |
| `Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Textures/Plants/` | `Grass_Swamp_01.tga` blade silhouettes | 5.3 m tuft pattern |
| `Assets/Synty/PolygonDarkFortress/Textures/Env/` | `Brick_Medium_Texture_01.png`, `Brick_Medium_Normals_01.png`, `Chipped_Stone_Normals_01.png` | 4.48 m courses, 2.2 m surface grain |

The saved pass 3 scene has **138 grass clumps and 45 ferns** on the shoulders, at fences and around graves. Pass 4 uses the same placement seed and rules. Meshes come from `Assets/Synty/PolygonDarkFantasy/Prefabs/Environment/` (`SM_Env_Plant_Grass_02.prefab` and `SM_Env_Plant_Fern_01.prefab`). They share an instancing-enabled material and cast no shadows.

## Cinderwick

The central 8 m blends soot-umber and slate towards a common dark brown. Rare rust stains sit on the outer paving. Cart lines receive a small wear lift. The broken shoulders lead into burnt soil, with grit at ruined walls and rubble. Pyres and house fires anchor char and amber seams. Burnt rubble collects warm ash in its lee. Raised braziers have an offset soot blot and narrow, non-emissive ash flecks downwind. Cinderwick has **zero added clumps**.

| Owned source directory | Files | World repeat |
| --- | --- | --- |
| `Assets/Synty/PolygonDarkFortress/Textures/Env/` | `Brick_Small_Texture_01.png`, `Brick_Small_Normals_01.png` | 5.6 m, with matching 1024² tiled street detail |
| Same masonry directory | `Chipped_Stone_01.png`, `Chipped_Stone_Normals_01.png` | 2.6 m grit |
| `Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Terrain/` | `Mud_Texture_01.png`, `Mud_Normals_01.png` | 5.4 m burnt soil |
| Same terrain directory | `Mud_Rocks_Texture_01.png`, `Pebbles_Swamp_Normals.png` | 3.25 m rubble grit |
| Same terrain directory | `Mud_Debris_Texture_01.png`, `Mud_Debris_Normals_01.png` | 3.7 m base, 2.1 × 6.8 m ash streaks, 0.92 × 3.6 m brazier flecks |

## Verification and entry points

Counts in the two player columns come from `docs/shots/round36/ground/<tag>/player/<field>/player.log`. Each triple gives walkable m² / Solidify capsules / colliders. The fixed-view tool records its navigation probe and the pre-staging collider count separately in `raw/stats.txt`. Its Vesper capture keeps the authored Rounds colliders active.

| Field | Player before | Player passes 1, 2, 3 and 4, each | Fixed-view passes 1–3, m² / capsules | Authored colliders |
| --- | --- | --- | --- | --- |
| Vesper Abbey | 7806 / 14 / 95 | 7806 / 14 / 95 | 1063 / 13 | 81 |
| Cinderwick | 7834 / 11 / 89 | 7834 / 11 / 89 | 7834 / 8 | 76 |

Pass 4 is the accepted state (dispatcher, 2026-11-26). Player runs: `Builds/Player_r36_ground/Gravemarch.exe -autotest <dir> -savedir <dir> -battles 1 -seed 1 -autotestProvince vesper_abbey|cinderwick -highshots -hordefill 60 -quitat 75`; the BEFORE runs used `Builds/Player_r35_scenery`. No exceptions in any player log. Pass 4 colour check: Vesper 4_third magenta 0.0000%; Cinderwick 4_third red-hue pixels 0.83% (pass 8: 0.21%), all warm brown street under amber brazier light, with no red-reading surface on inspection. The Vesper tent cloth renders magenta only on the editor capture's first draw and is brown on the second and in the player.

Known limits: at the closest third-person zoom the Cinderwick street texture softens near the lens (grazing-angle mip). The gold discs on Cinderwick are the authored ambush/grave spawn cues and were left as they are.

### Shot sheets

- Fixed views, BEFORE (round 35 pass 8) vs pass 4: [VesperAbbey_before_after.png](shots/round36/ground/VesperAbbey_before_after.png) · [Cinderwick_before_after.png](shots/round36/ground/Cinderwick_before_after.png)
- Player, mid-battle, BEFORE vs pass 4: [player_before_after.png](shots/round36/ground/player_before_after.png)
- Pass history: [vesper_passes_player.png](shots/round36/ground/vesper_passes_player.png) (player high view, passes 1–4; pass 3 grass went dark and was reverted in pass 4) · [cinderwick_passes_wide.png](shots/round36/ground/cinderwick_passes_wide.png) (3_wide, passes 1–4)
- Raw captures: `docs/shots/round36/ground/<before|pass1..pass4>/{raw,player}/`

Run `Gravemarch.WorldEditor.R36Ground.Pass4AndPlayer()` to apply the two scenes, capture the eight fixed views under `docs/shots/round36/ground/pass4/raw/`, and build `Builds/Player_r36_ground/Gravemarch.exe`. `Pass1AndPlayer()`, `Pass2AndPlayer()` and `Pass3AndPlayer()` reproduce the earlier recipes. For individual steps, use `ApplyPass4()`, `Render("pass4")` or `LanePlayer()`. The Vesper third-person shot records its first-draw canopy check in `stats.txt`.

## Revert to round 35 pass 8

The dispatcher holds pass 8 backups for both scenes in `Assets/Gravemarch/World/Scenes/`. To revert just the ground, remove the top-level `R36_Ground` object from each scene. Restore the single `GroundVisual` material slot using the matching asset from `Assets/Gravemarch/World/Generated/R35Scenery/`.

| Scene | Original ground material |
| --- | --- |
| `Battle_VesperAbbey.unity` | `R35M_GroundVesperAbbey_161a144369a1b9a4e8182f3c5b96f304.mat` |
| `Battle_Cinderwick.unity` | `R35M_GroundCinderwick_90f09b497f4678b4aa5f18f58fd24c0a.mat` |

After saving both scenes, the lane's generated materials and maps (`VesperAbbey*` and `Cinderwick*` in `Assets/Gravemarch/World/Generated/R36Ground/`) can be removed once unreferenced. Rebuild with `LanePlayer()` to package the reverted scenes.
