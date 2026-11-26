# Gravemarch scenery, round 35

Pass 8 restores the authored fire effects across the eight fields and the title, and resolves the extra Solidify capsule beyond Rimewatch's north cap. The six Cold Harrow grave cues retain their pass 7 material. The dated results below identify the last completed capture.

| Unity entry point for `-executeMethod` | Result |
|---|---|
| `Gravemarch.WorldEditor.R35SceneryShots.RenderPass8` | Captures the saved scenes and writes pass 8 measurements. |
| `Gravemarch.WorldEditor.R35SceneryShots.LanePlayer` | Builds the saved game into `Builds/Player_r35_scenery/Gravemarch.exe` using `GMCoreBuild.BuildExe(false, path)`. |
| `Gravemarch.WorldEditor.R35Scenery.ApplyPass8AndLanePlayer` | Applies all nine scenes, renders the 34 pass 8 views, then builds the verification player. |

## Pass history

1. Pass 1 removed neon spill and the shoulder-camera glare, but went grey. Pass 2 imposed a strong colour filter. Pass 3 restored local lighting and introduced conspicuous checkerboard tiles.
2. Pass 4 replaced the checkerboard with broad wear but lost saturation. Pass 5 brought colour back through tinted stone and coloured light. Pass 6 refined the causeway and both terraces, and hid the northwest grave pool. Pass 7 restores the six matching grave cues.
3. Pass 8 restores the original flame sheets, particle gradients and screen sizes, and gives one outboard Rimewatch prop a Solidify-safe name.

## Per-field state

Each field has its own Neutral tonemapping profile. EV is post exposure in stops. Saturation is the Unity Color Adjustments value. Fog distances are linear start and end in metres. Added lights are unshadowed points. The comparison links use the dispatcher's sheet filenames under `docs/shots/round35/scenery/pass8/`. The Unity capture writes the underlying 1600 × 900 PNGs and stats into `raw/`.

| Field | Lighting and fog | Private profile · EV / saturation | Ground, dressing and effects | Comparison sheet |
|---|---|---|---|---|
| ColdHarrow | Blue-green moonlight (#94CCD6) with indigo fill, amber braziers and an emerald gate. Fog #24485E, 48–230 m. | [R35_ColdHarrow_Post.asset](../Assets/Gravemarch/World/Generated/R35Scenery/R35_ColdHarrow_Post.asset) · −0.08 / +21 | Deep teal grass, weathered blue-green statues and a slightly darker blue-green causeway at the start. Six enabled grave pools share one blue-green water material. Urns, ferns, shingle and perimeter sentinels frame the path. One camp spark system and one grave lantern. | [ColdHarrow_before_after.png](shots/round35/scenery/pass8/ColdHarrow_before_after.png) |
| GallowsHeath | Low sunset key (#FFDC9C), blue shadows, existing tree lantern as the focal light. Fog #AA8149, 66–255 m. | [R35_GallowsHeath_Post.asset](../Assets/Gravemarch/World/Generated/R35Scenery/R35_GallowsHeath_Post.asset) · −0.20 / +16 | Ochre wheel track, olive heath and heather tufts. Stones, timber and gantries break up the edges. No added particle systems or lights. | [GallowsHeath_before_after.png](shots/round35/scenery/pass8/GallowsHeath_before_after.png) |
| VesperAbbey | Dusk key (#B9C6DF). Existing candles and braziers cast honey pools. Fog #484D79, 53–235 m. | [R35_VesperAbbey_Post.asset](../Assets/Gravemarch/World/Generated/R35Scenery/R35_VesperAbbey_Post.asset) · +0.10 / +20 | Green churchyard and warm brown cobbles with broad wear. Ferns, shingle and weathered statues cluster along the edges. No added particle systems or lights. | [VesperAbbey_before_after.png](shots/round35/scenery/pass8/VesperAbbey_before_after.png) |
| Blackfen | Cool fen key (#98CACE) with a restrained shrine and warm roadside pools. Fog #24595A, 36–192 m. | [R35_Blackfen_Post.asset](../Assets/Gravemarch/World/Generated/R35Scenery/R35_Blackfen_Post.asset) · +0.03 / +21 | Wet, blue-green slate and dark marsh banks. Reeds and verge debris anchor three local mist systems. Two added lanterns. | [Blackfen_before_after.png](shots/round35/scenery/pass8/Blackfen_before_after.png) |
| Cinderwick | Cool key (#B8C4DE) against an amber smoke horizon and warm fires. Fog #986830, 46–185 m. | [R35_Cinderwick_Post.asset](../Assets/Gravemarch/World/Generated/R35Scenery/R35_Cinderwick_Post.asset) · −0.07 / +22 | Soot-brown street, dark ash and amber ember fissures leave the red demons legible. Charred planks, rubble and gantries sit at the edges. One ash system and two lanterns. | [Cinderwick_before_after.png](shots/round35/scenery/pass8/Cinderwick_before_after.png) |
| Rimewatch | Cold moon key (#A3CDE9), pale-blue banks and warm braziers. Fog #446C95, 49–227 m. | [R35_Rimewatch_Post.asset](../Assets/Gravemarch/World/Generated/R35Scenery/R35_Rimewatch_Post.asset) · +0.12 / +20 | Wet blue-slate road through softly varied snow. Loose shingle, planks and a perimeter gantry mark the approach. Three local snow systems and two lanterns. | [Rimewatch_before_after.png](shots/round35/scenery/pass8/Rimewatch_before_after.png) |
| PaleKeep | Blue moon key (#B1C9E3), blue rim and warm fill. Fog #36496C, 55–239 m. | [R35_PaleKeep_Post.asset](../Assets/Gravemarch/World/Generated/R35Scenery/R35_PaleKeep_Post.asset) · +0.18 / +21 | Deep blue slate around a royal-blue woven runner. Low-frequency flagstone wear, cracks, urns and paired sentinels lead to the dais. Exposed stone under the bowls takes pale-gold light. No added particle systems. Four added lanterns. | [PaleKeep_before_after.png](shots/round35/scenery/pass8/PaleKeep_before_after.png) |
| KeepTerrace | Cool garrison key (#ADC9D4) and pale-gold torch pools. Fog #365666, 49–225 m. | [R35_KeepTerrace_Post.asset](../Assets/Gravemarch/World/Generated/R35Scenery/R35_KeepTerrace_Post.asset) · +0.16 / +22 | Deep teal-green slate, jade moss, wear and cracks. The stone around a bowl exposes a warmer mineral colour. Stores, gantries and outboard siege dressing distinguish the garrison from the throne terrace. No added particle systems. Three added lanterns. | [KeepTerrace_before_after.png](shots/round35/scenery/pass8/KeepTerrace_before_after.png) |
| Title_WightGate | Blue night key (#B2CBE5), emerald gate beam, warm tomb lantern. Fog #324462, 43–216 m. | [R35_Title_WightGate_Post.asset](../Assets/Gravemarch/World/Generated/R35Scenery/R35_Title_WightGate_Post.asset) · +0.18 / +18 | Darker grass, worn approach and a readable foreground tomb preserve the open logo area. One camp spark system and one lantern. | [Title_before_after.png](shots/round35/scenery/pass8/Title_before_after.png) |

## Targeted corrections

- **Fire in the player.** Pass 7 still bound the R35 flame material variants, disabled the fire shader's view-edge compensation, replaced the particle start colour and lifetime alpha, and capped flame renderers at 0.08 of the screen. Pass 8 reads the normal, large, huge, candle, spark and spectral effects from their respective owned prefabs. The ordinary brazier uses its original warm fire-frame material, both flame layers and their original size limit of 5. The gate keeps its authored spirit effect. Lantern beads that need amber use the project's existing warm core material. Particle renderers bypass the surface-colour pass. The accepted grade and lighting continue to apply to the scene.
- **Rimewatch navigation.** Both shipped snapshots contain the same 137 keyword-matching renderers, the same baked bounds and the same 81 authored colliders. Of the 76 renderers that pass the size filters, seven probes already hit the ground. Among the remaining 69, only the dead tree at (11.968, 7.581, 226.304) can be skipped based on visit order. Its probe hits the capsule of `SM_Env_Basalt_04` at (7.741, 3.914, 224.292) when the basalt is visited first. The reverse probe misses. Pass 8 names that decorative renderer `Surround/R35_Dress_NorthSnag`. Its mesh is over 20 m beyond the north cap. The packed-scene replay gives 68 capsules with either order.
- **Player verification.** The BEFORE and pass 7 logs agree on walkable area on all eight fields and on capsule count for seven. Rimewatch reported 7,867 m² in both players, with 68 and 69 capsules respectively. The pass 8 render records the editor counts beside the original player counts for every field. The rebuilt player's log and zoom 0.35 flame captures provide the final runtime check. [Pass 7 player comparisons, fields 1–4](shots/round35/scenery/pass7/player_before_after_1.png) · [fields 5–8](shots/round35/scenery/pass7/player_before_after_2.png)

- **Cold Harrow.** The pass 5 wide PNG contains 1,371 intensely red pixels at the northwest tomb and 191 at the northeast tomb. Projecting the owned pool mesh into the saved camera places over 98% of each patch inside the corresponding pool footprint. Both patches disappeared in pass 6, including the one at the northeast pool, which remained enabled. The pass 6 northwest on/off test measured zero red both ways. This locates the affected surfaces, but the captures do not establish the cause of the transient red output.
- **Grave material and lights.** All six meshes referenced the same `R35M_PoolColdHarrow_*` copy of `Soul_Water_05`. The active Synty PolygonShader multiplies greyscale water textures by `_Color_Tint` and `_Emission_Color_Tint`. The legacy water near/far colour fields are unused by this graph. In the northwest box the only point-light origin is `Light_Wight_Grave_1`, the same #598793 as its five peers. Its motes use cool colours. The retinted western Blood light is near the gate, 19.8 m away horizontally, with a 6.5 m range.
- **Pass 7 correction.** A private `R35M_GraveCuesColdHarrow_*` material keeps the owned shader, water textures and #172F3E diffuse tint. Its emissive tint is #005E51 and smoothness is 0.24. The six enabled pool renderers share this binding. The darkened causeway, six grave lights, motes, spawn positions and tomb colliders retain their authored or accepted settings. The wide-view audit reports all six centred grave crops, replays the pass 5 materials on/off/on, and measures how many archived red pixels fall on the visible pool silhouettes.
- **Pale Keep.** The paving endpoints are #335473 and #414D70. The ambient sky, equator and ground are #3E5382, #304A63 and #262F49. Bowls and lamps use #FFCA80, with #FFD18B at the throne. Source positions drive broad wear in the stone under the practicals. The approach keeps its woven royal-blue pattern and the dais retains its matching cloth. The saturated-pixel check can miss pastel pink below its saturation cutoff, so the start and third-person images also matter.
- **Keep Terrace.** The paving endpoints are #255650 and #345356. Jade moss recedes near practical lamps to expose warm-receptive stone. The torch and lantern centres keep the authored, visible sources and their soft falloff. Pass 6 adds no light, collider or particle component on any field.

## Measured results

<!-- r35-render-results -->

Pass 8 captured all 34 views. Counts below are BEFORE → Pass 8 (delta), taken before staging the review characters. Renderers and particle systems include inactive components. Lights count active realtime and mixed lights.

| Scene | Renderers | Particle systems | Lights | Shadow-casting lights |
|---|---:|---:|---:|---:|
| Battle_ColdHarrow | 1781 → 1805 (+24) | 70 → 71 (+1) | 54 → 55 (+1) | 1 → 1 (0) |
| Battle_GallowsHeath | 1528 → 1561 (+33) | 5 → 5 (0) | 14 → 14 (0) | 1 → 1 (0) |
| Battle_VesperAbbey | 743 → 773 (+30) | 18 → 18 (0) | 69 → 69 (0) | 1 → 1 (0) |
| Battle_Blackfen | 1332 → 1371 (+39) | 23 → 26 (+3) | 60 → 62 (+2) | 1 → 1 (0) |
| Battle_Cinderwick | 573 → 610 (+37) | 95 → 96 (+1) | 58 → 60 (+2) | 1 → 1 (0) |
| Battle_Rimewatch | 478 → 517 (+39) | 50 → 53 (+3) | 56 → 58 (+2) | 1 → 1 (0) |
| Battle_PaleKeep | 729 → 771 (+42) | 93 → 93 (0) | 38 → 42 (+4) | 1 → 1 (0) |
| Battle_KeepTerrace | 726 → 770 (+44) | 99 → 99 (0) | 40 → 43 (+3) | 1 → 1 (0) |
| Title_WightGate | 1743 → 1759 (+16) | 61 → 62 (+1) | 51 → 52 (+1) | 1 → 1 (0) |

Each pair gives red % / magenta % of all image pixels, with S > 0.45 and V > 0.25. The inclusive hue bands are 345°–15° through zero for red and 285°–335° for magenta. The full frames include the champion ring and demons when present. The last column hides the review enemies and their attached effects and lights. The hero stays visible.

| View | BEFORE full | Pass 5 full | Pass 6 full | Pass 8 full | Pass 8 without enemies |
|---|---:|---:|---:|---:|---:|
| Battle_ColdHarrow_1_start | 0.1303 / 0.0005 | 0.1890 / 0.0000 | 0.1952 / 0.0000 | 0.2222 / 0.0000 | 0.0909 / 0.0000 |
| Battle_ColdHarrow_2_landmark | 0.1442 / 0.0346 | 0.1223 / 0.0001 | 0.1223 / 0.0001 | 0.1223 / 0.0001 | 0.0003 / 0.0000 |
| Battle_ColdHarrow_3_wide | 0.0911 / 0.0379 | 0.2345 / 0.0000 | 0.0753 / 0.0000 | 0.0753 / 0.0000 | 0.0000 / 0.0000 |
| Battle_ColdHarrow_4_third | 0.0006 / 0.0000 | 0.1380 / 0.0000 | 0.1389 / 0.0165 | 0.1495 / 0.0169 | 0.1495 / 0.0169 |
| Battle_PaleKeep_1_start | 0.2969 / 0.1785 | 0.1694 / 0.0380 | 0.1279 / 0.0083 | 0.1505 / 0.0108 | 0.0381 / 0.0024 |
| Battle_PaleKeep_2_landmark | 0.1235 / 0.0867 | 0.1660 / 0.0187 | 0.1380 / 0.0182 | 0.1380 / 0.0182 | 0.0246 / 0.0000 |
| Battle_PaleKeep_3_wide | 0.0693 / 0.0717 | 0.1013 / 0.0153 | 0.0858 / 0.0141 | 0.0858 / 0.0141 | 0.0183 / 0.0000 |
| Battle_PaleKeep_4_third | 0.1729 / 0.0637 | 0.2128 / 0.0019 | 0.0918 / 0.0000 | 0.0978 / 0.0000 | 0.0978 / 0.0000 |

<!-- /r35-render-results -->

The [pass 7 stats](shots/round35/scenery/pass7/raw/stats.txt) record the grave diagnostics and component counts. The [pass 7 colour table](shots/round35/scenery/pass7/raw/colour.md) compares the full views against earlier captures and repeats them with the review enemies hidden. Historical measurements remain in the [BEFORE stats](shots/round35/scenery/before/raw/stats.txt), [pass 5 stats](shots/round35/scenery/pass5/raw/stats.txt) and [pass 6 stats](shots/round35/scenery/pass6/raw/stats.txt).

## Reversion

- **Pass 8 → exact pass 7.** Restore the pass 7 saved scenes from a verified snapshot if available. The older numbered capture entry points render the current source recipes. The archived pass 7 player sheets and logs preserve the visual and navigation references.
- **Pass 7 → pass 6.** Run `-executeMethod Gravemarch.WorldEditor.R35Scenery.ApplyAndRenderPass6` to restore the original grave-pool material and the pass 6 northwest renderer state.
- **Pass 6 or 7 → pass 5.** Run `-executeMethod Gravemarch.WorldEditor.R35Scenery.RestorePass5OnFinalFields`. It re-enables the verified northwest decoration and restores the three original pass 5 ground assignments, Pale Keep's previous ambient, fog and directional colours, and the previous terrace practical colours. The pass 5 material and texture assets remain available.
- **Full round → BEFORE.** Restore the nine scene files from a verified pre-round-35 project backup for an exact rollback. A complete pre-round scene backup has not been verified here. The original-rig comment table in [R35Scenery.cs](../Assets/Gravemarch/World/Editor/R35Scenery.cs) records original keys, fills, ambient, fog, named point lights and shared profile names. The original profiles and material assets are preserved. A manual reconstruction also needs the original renderer slots and particle settings from the authored scenes/builders in the [scene survey](scenery_research_r35.md). Removing the generated root alone leaves those scene assignments in place. Restore scene references before retiring any private generated assets.
