# Step 8A fix 2 | Camera occlusion and Inventory

## Cold Harrow

The archived sword run took `04_battle_046s.png` before its first resolved Rime Sweep at **46.4949 battle seconds**. Shortly before the shot, pack 7 woke with its home at `(-28.16, 0, 30.98)`. The west swamp includes `SM_Env_Tree_Swamp_03` at world `(-45.91, 1.51, 36.24)` and another at `(-50.17, 1.38, 57.75)`. Their LOD0 meshes use `Tree_Swamp_Mat_01` with the `Synty/Foliage` shader. The shader cuts the leaves from cards and uses separate `_Leaf_Texture` and `_Trunk_Texture` inputs.

The old `FadeCopy` could install a transparent URP Lit material even when it found no usable colour texture. Its texture search missed both foliage inputs, and the replacement had alpha clipping disabled. Under the field lights, the unmasked polygons could fill the view in pale blue. The fade template already specifies back-face culling (`_Cull = 2`). This mechanism fits the shard shapes visible in the archived image. The exact renderer instances and LODs in that frame remain unconfirmed because its log contains no renderer dump. There is also a crystal at world `(-39.29, -0.01, 45.34)`. The new capture records affected renderers and nearby mesh bounds intersecting the sightline at the requested time.

The north-gate and statue cases have separate causes.

- **Gate.** The barrier uses `SM_Bld_Wall_L_*` and battlement meshes. The beacon is a separate object at world `(0, 6, 70.71)` with three crossed `Lighting/Wightlight/Card_*` meshes, each 31.43 m wide and 120 m tall after the round 40 field scaling. Its Cold Harrow material uses additive blending at queue 3000. The old code could fade the wall while leaving the cards drawn beyond its 2 m lens cutoff.
- **Statue.** The old code explicitly classified statues as set pieces and left their overlapping surfaces at 45% alpha. The archived greatsword proof selected the leap contact at **273.5201 s**. The hero is hard to distinguish through the carving in the first contact image.
- **Rescan.** The two-second scan exposes newly placed scenery to the same material conversion. The named swamp trees and beacon already exist in the authored scene. The round 40 `R40_Edge/Distance shade` has field-wide bounds and sits on excluded layer 2. Its bounds can cross the ray even while the fade system leaves it alone.

## Runtime changes

- Textured landmarks use the original colour texture, UV scale, UV offset and tint on the back-face-culled fade material. A direct camera-to-hero hit caps opacity at **12% on the first affected frame**. It falls to zero as the mesh reaches the near plane. The expanded sight test covers the hero's feet and head. Once clear, the material returns over 0.25 s and the renderer gets its original slots back.
- Statues, crystal clusters, leaf-mapped foliage, and materials that cannot be represented by the fade shader hide while obstructing the view. A hidden shadow caster keeps its shadow. Renderers with authored property blocks take the same hide path to preserve their overrides.
- The three beacon cards switch off together when a gate within one card width plus 2 m of the beacon foot is occluded or recovering, or when a card reaches the sightline or lens. Attached glows also follow their owning renderer. Each resumes its original drawing when clear.
- The scan still picks up late scenery. Initial and repeat scans apply the same enemy, hero and layer exclusions. The battle-scene filter and effects-pool exclusion keep persistent helpers and pooled effects out of the scenery list.

## Inventory

The value column ends at x = 513 in card coordinates. Rotating the 30-unit down arrow around its former top-left pivot at x = 520 moved the left edge to x = 490, inside the right-aligned value. Both directions now rotate around the icon centre at x = 542. Its left edge stays at x = 527, leaving **14 canvas units** of clearance. The row retains its existing art and `+6% → none` wording. The full Inventory proof measures the gap between the rendered Damage glyphs and the rotated icon at both resolutions.

## Verification and handoff

The standalone Roslyn compiler accepted the player sources using the project's cached Unity 6000.6.5f1 references, with `GM_DEBUG` enabled and disabled. The PowerShell block parses, and its receipt and image-comparison helpers passed checks with fixture data and archived player PNGs. I also compared the compiled `CameraOccluders` methods in the installed owner player, the frozen inventory-lane seam player, and the pre-rebuild `Player_8A`. All three have the same IL instructions and resolved operands. The frozen player contains `-camshots` and `-camshotat`. Its stock battle bot takes the 6 s and 46 s pictures.

The player-build visual pass is pending Opus. The commands produce synchronized `[Fade]` diagnostics and PNGs, Inventory before/after sheets, and the round 40 comparison. Each renderer row gives its hierarchy, instance, bounds, discovery scan, source and applied materials, shaders, populated texture slots, opacity and rendering state. Rows marked `original` include untouched mesh bounds on the camera-to-hero segment, so a large ground mesh can be distinguished from a changed renderer. [PowerShell commands and pass criteria](step8a_fix2_commands.md)
