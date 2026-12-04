# Sorcerer look 14 (Codex): redo the look pass on main's converted pack materials

Same rules as `docs/codex_sorc_look13_brief.md`, `docs/codex_sorc_look12_brief.md` and `docs/codex_sorc_brief.md`:
- Work only in this lane. You may read main (`E:\Projects\Gravemarch`) but never write there.
- No junctions.
- Don't run Unity or the player. The lead builds and captures.

## What changed since look 13

The lead synced main's finished pack-materials round into this lane (2026-12-03, about 20:30):
- Every pack particle material is now on a URP shader. Before, `PolygonParticleFX` and the other packs were on legacy
  built-in shaders that URP can't draw, which is the most likely reason so many Sorcerer layers rendered invisibly in
  looks 12 and 13.
- Main also has new versions of `FxPool.cs`, `KnightFxLimits.cs`, `KnightFxBuild.cs`, `GMStep8Fx.cs`, the Round 3 FX
  masks (`docs/audits/round3_fx.md`, `GMFxMasks.cs`, `GMRound3Fx.cs`) and `GMPackUrpConvert.cs`. Read them to see how main
  now plays pack effects for the Knight.

## The owner's rule: it overrides anything in older briefs

The owner's rule (2026-12-03), from main's `docs/briefs/round_pack_materials.md`: never strip, swap or replace the shaders
or materials that Synty or other bought packs ship with.

For the Sorcerer that means:
- **Pack effect layers** play on their own pack materials, as shipped.
  - No material swaps and no `Flat` or `Ink` repaint.
  - Colour comes only through the pack's native tint inputs: the particle start colour or colour-over-life, or the pack
    material's own tint or colour property on a per-instance copy of that same pack material. The same rule covers
    Hovl slashes (item 10 in the round).
  - Keep the identity colours from look 12 as the target for those native inputs.
- **Pack meshes** used as skill props get their pack materials. That covers crystals, shards, bones, skulls and trees
  (item 11 in the round).
  - If the Glacier Heart cluster, the tusks, the Hanging Tree, Witherbriar or the skull are pack meshes, put them on the
    pack's own material and drop `SorcererSurface` and `SorcererCrystal` from them.
  - A glow the design needs (the Glacier Heart's cold glow, the violet veins on the Glyph tree) becomes a separate
    overlay layer or a pack glow effect, never a shader swap on the pack mesh.
- **Our own masks and meshes** may use our own shaders, as home-made Step 8 effects do. That covers the `BloodRay*`
  textures, the Round 3 `T_Round3_*` masks and procedurally built meshes. Say in the report which props are home-made
  and which are pack.
- The Sorcerer's robe: armour in main now uses Synty's own Sidekick colour sets, with no recoloured maps. Put the robes
  on a Sidekick colour set from the Sidekick Character Tool data in `Assets/Synty/SidekickCharacters/Database` and stop
  repainting the robe maps in `HeroBody.Sorcerer.cs`. The look should still read olive or dark. If no shipped set comes
  close, say so and keep the current robe.

## What the lead saw after look 13, before this sync

In the player shots at 22 m, `[LookPass]` gave `visible=false` for every skill except Glacier Heart and Blood Ray:

| Skill | touched | Shot |
|---|---|---|
| Staff Bolt | 0.06% | Almost invisible. |
| Rime Lance | 0.14% | A thin spear. |
| Hoarfrost | 1.17% | Crystals. |
| Witchmark | 0.09% | Still a bare flat violet diamond. |
| Glyph | 0.3% | |
| Witchfall | 0.10% | The close capture is still a wide battle view, so fix the framing. |
| Red Tide | 0.59% | |
| Bloodstones | 0.23% | |
| Grave Spikes | 0.06% | |
| Marrow Shards | 0.07% | |
| Charnel Skull | 0.02% | |

## Do this

1. **Re-check every Sorcerer source layer against the now-converted pack materials**, following the owner's rule above.
   - Remove any Sorcerer code that swaps pack shaders or materials, or forces them to a fallback. Look for `Flat`,
     `Ink`, `new Material(Shader.Find(...))` on pack layers, and `SorcererMask` on pack layers.
   - Find out why each skill is under the visibility floor and fix it, without enlarging past the approved sizes. Check:
     - authored start delays pushing the effect past the capture moment;
     - `scaleCap` set too low;
     - `excludedLayers` catching the main layers;
     - capture timing.
   - Every skill must clear the look-13 visibility floor at 22 m (touched ≥ 0.4% single-target, ≥ 1.5% area, effect
     pixels within 3 m of the target) and stay under the look-12 caps.
2. **Fix Witchmark.** It must read as a glowing violet seeker with its orbit or chips, not a flat diamond mesh.
3. **Fix Staff Bolt.** It must read as a violet bolt with a trail and a hit, clearly visible at 22 m.
4. **Fix Witchfall's close capture framing**, at the same distance as the other skills.
5. **No pink, magenta or pure red.** Bloodstones stay wine and blood.
6. **Compile and report.**
   - Compile in all five configurations, and make sure the changed shaders compile.
   - Edit only Sorcerer files (the list in look 13), plus the two optional fields in `KnightFxSources.cs`. Never edit
     `FxPool.cs`, `KnightFx*.cs`, `GMCoreBuild*.cs`, `GMStep8Fx.cs` or any other main file. Copy logic into a Sorcerer
     file instead.
   - Add one line per skill to `docs/sorc_commands.md`.
   - Report the files you changed, every pack material you stopped swapping, and every layer you cut, with the reason.
