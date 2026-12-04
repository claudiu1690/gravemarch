# Next round: put every pack asset back on its own shaders and materials

Owner's rule (2026-12-03): never strip, swap or replace the shaders or materials that Synty or other bought packs ship with.
That covers characters, props, environment, effects and UI. Install the pack's own tools first. If a pack can't be used as
shipped, ask the owner.

**Sources:**
- `docs/audits/pack_materials_audit.md`: everything except the UI; 8,519 matches reviewed.
- `docs/audits/ui_pack_audit.md`: the UI; 7,580 matches reviewed.
- The lead's own checks: 389 material or shader assignments in 116 code files, and scene counts.

Both audits are static (code and assets): no build was run. Before and after each part, check in the player with the bot.

**Spot-checked by the lead (2026-12-03):**
- Cold Harrow: 429 of about 2,050 material slots point at our own generated `World/Generated/R35Scenery` materials.
- Blackfen: 163 of about 1,370.
- Of those 104 scenery materials, 23 use plain URP Lit and 20 URP Unlit. Others are copies on Synty's PolygonGeneric graphs,
  with our colours.

## What is already right
- Skeleton and knight **bodies** in normal play are on the Sidekick shader (since the port).
- The knight's **hit flash** and the skeletons' hit/tell **overlays** draw on top of the body without swapping it.
- **Skill effects** play the pack prefabs as authored (today's rounds), apart from items 11–13 below.
- **Scenes** have no direct material overrides on pack prefab instances.
  - The swaps come from our builders. The battle scenes alone hold 4,959 bindings from pack meshes to our materials.

## Left to fix, in order

### Part 1: characters and enemies (seen all the time)
| # | What | Today | Fix |
|---|---|---|---|
| 1 | Enemy **death fade** (Sidekick and POLYGON) | swaps to our `SidekickFade` shader or a URP Lit fade copy | the Sidekick shader's own opacity, or an overlay; body slots stay |
| 2 | **POLYGON enemies** (Big Rig creatures and other non-Sidekick roster) | whole body rebuilt on URP Lit, plus Lit tell, flash and frost copies | their pack materials, with cues as overlays (as skeletons already do) |
| 3 | Enemy **weapons, accessories, capes** and extra parts | URP Lit copies | the pack materials |
| 4 | **Cinder roster** (generated bodies) | recoloured atlases, merged meshes, extra bindings | keep pack slots through the mesh merge, using the original atlas colours |
| 5 | **Round 35 roster merge** | packed atlases merged into one skin; some held props re-materialed | keep the original slots per submesh |
| 6 | **Knight Regent** (boss) | plate, cape and sword re-materialed, plus an added visor and edge geometry | pack plate and sword materials; visor glow and edges as separate overlays |
| 7 | **Regent ending** | every slot swapped to a dust skin | an overlay dissolve or a pack effect; body stays |
| 8 | **Hero armour and sword**: the four knight looks | a pack material copy with our recoloured colour map (today's fix) | **owner decision**: see question 1 |

### Part 2: effects
| # | What | Today | Fix |
|---|---|---|---|
| 9 | **Step 8 effects** (older skill and status VFX) | generated materials, including our Ink shader; pack masks inside home-made Sigil effects | pack materials and textures as shipped; home-made effects use our own masks |
| 10 | **Hovl slash palettes** | some slash layers recoloured, plus our opacity fix for the black disc | the pack's native tint inputs only |
| 11 | **Crystal and shard props** in skills (Dungeon Realms crystals, Ford shards) | re-materialed | pack materials |
| 12 | **Grave Circle, Bulwark, Crimson Aegis** | not checked yet (home-made Sigil effects; allowed if no pack art is inside) | bot check, then fix only what uses pack art |

### Part 3: battle scenes (seen everywhere)
| # | What | Today | Fix |
|---|---|---|---|
| 13 | **Field dressing** across the 12 battles: masonry, cloth, flags, glass, statues, lanterns, graves, timber, paving | bound to our generated `R35Scenery` copies (URP Lit, Unlit, recoloured Generic graphs) | rebind the original pack materials; the look comes from lighting and fog, not repainting |
| 14 | **Pale Keep and Redwater Gate** architecture and fires | same | same |
| 15 | **Water**: the Ford water graph, the Cinderwick soul pool, the PNB swamp plane | our wave and shore data on pack water, or a basic water material | the pack water material; our wake as a separate layer |
| 16 | **Burned props, straw and forge lava** | recoloured prop copies, hot triangles cut out of pack meshes | pack variants, or separate overlay sheets |
| 17 | **Sky dome** at dusk and in the ending | the pack sky material swapped | keep it; use fog and light |
| 18 | **Camera fade on props** that block the view | every slot swapped to a fade material | the pack's own fade support, or an owner-approved treatment |

### Part 4: UI (seen on every screen)
| # | What | Today | Fix |
|---|---|---|---|
| 19 | **Menu dressing shader**: frames, plates, rules, icons (title, create hero, options, credits, loading, pause, tooltips) | pack sprites drawn through our `Menu Dressing` shader, which removes their colour and paints ours (iron, brass) | the sprite's own Image material; our effects as separate layers |
| 20 | **Rebuilt pack controls**: slider, toggles, buttons, boss bar, goal banner, herald banner | pack visuals hidden and rebuilt | keep the pack visual parts; change only layout, text and binding |
| 21 | **Coloured pack art repainted**: metal frames, the red gem, `Frame_Ring_07`, `Flag_02`, crossed swords | greyscaled, then tinted per Domain or rarity | stock colours; Domain colour only on sprites made to be tinted |
| 22 | **Rune stones** | our `Rune Stone Tint` shader turns red jewels into four Domain colours | stock jewel icons per colour, or owner choice (question 3) |
| 23 | **Card faces and card motion** | pack backing, frames and banner neutralised; our additive on pack glows, gradients and particle textures | stock materials; the approved leather stays as its own layer |
| 24 | **Font presets** (title logo, numbers) | our cloned TMP materials (`GM_Logo`, `GM_Number`) | the pack's shipped font presets |
| 25 | **Copied panel rim** `GM_PanelRim.png` | a copy of a pack sprite with new slicing | a pack sliced rim, or owner approval |
| 26 | **March map** plates, frames and sweep | recoloured and additive | the shipped plates and gradient material |

**Already fine in the UI** (audit group B): tinting the grey banner cloth, white sigil rings, glows and gradients, tint-ready
backings and clean glyphs; the pack fonts; the pack particles on the map and cards.

**Our own art** stays: the approved leather, grain and wear textures, marker PNGs, field photos and route lines.

## Questions for the owner (before the round)
1. **Hero armour colours.** The knight looks use the pack's material with our recoloured colour map (dark iron and so on).
   The shader is the pack's own, but the colours are repainted. Is that allowed, or must each look use Synty's own colour
   sets from the Sidekick Character Tool? The tool's colour sets would be the clean way: you could make them yourself.
2. **Packs that don't render as shipped under URP.** The audit found:
   - 20 pack materials on Unity's old built-in shader, 3 with no shader, and 8 on a distortion shader URP can't run;
   - plus 189 legacy particle or unlit materials to check on screen.

   The one you'd see is the **skeleton archer's bow** (AnimationBowCombat ships built-in Standard and shows magenta).
   Allow URP conversion of those materials (Unity's converter, or the pack's URP version), or keep our swap there?
3. **Domain colours on pack art that already has colour** (the red gem, the coloured ring, `Flag_02`): use the pack's colour
   variants where they exist, or allow a tint?
4. **Hidden helpers:** the bar fill masks baked from pack frames, and the post-processing on the Runes sword and the hero
   preview. Keep or remove?

## Order and size (estimate)
- Part 1: about 1.5 rounds.
- Part 3: the biggest by volume, about 2 rounds. Rebind first, then a light and fog pass per battle, since the look changes.
- Part 4: about 2 rounds.
- Part 2: about 1 round.

Each part ends with bot shots of every battle and screen, the lead's check, and then Build\ (only main and one sandbox at a
time).

## Owner's answers (2026-12-03)
1. **Armour:** each knight look uses Synty's own colour sets from the Sidekick Character Tool. No recoloured maps.
2. **Packs that don't render under URP:** convert them to URP (Unity's converter or the pack's URP version), so they render
   with the pack's own art. That includes the archer's bow.
3. **UI pack art that already has colour:** use the pack's own colour variants. Grey, tint-ready sprites keep their tint.
4. **Hidden helpers:** keep both: the bar fill masks, and the after-effects on the Runes sword and hero previews.
