# Sorcerer sandbox fix 5 (Codex): build Fable's fix-5 design

Same rules as `docs/codex_sorc_brief.md`. Build exactly `docs/briefs/sorcerer_fix5_design.md` (read all of it).
You can't run Unity: write code that compiles. The lead builds, runs and checks the shots.

1. **Withering Glyph:** remove the drawn rune and its letters completely. Build Concept A (Witherbriar). Also add
   Concept B as a sandbox-only alternative, switchable with a labelled key, so the lead can capture both.
2. **Glacier Heart:** the new rolling ice boulder, as specced.
3. **Blood Ray:** the new hold clip, with the design's fallback order and pass rule. Register any new cast key the
   way the earlier fixes did (`RegisterSorcererCasts` plus the generator; no hand-made `.anim`).
4. **Red Tide:** a real knockback, as specced. Fix the `stagger: false` cause. Elites and captains take 35%, and
   bosses and Lords take 0. Add the hit-stop, shake and skid trails. Shared game code may change only as far as the
   spec needs, and the Knight must behave exactly as before.
5. **Charnel Skull:** the textured, lit bone material, as specced.
6. **Robe:** the playable look 1 becomes outfit 01 with the wide wizard hat, long robe and beard (wizard option 7).
   No purple or indigo anywhere on him. Add an editor method `SorcererSandboxBuild.RenderPaletteOptions` that
   renders that figure in the 4 palettes (front 3/4 view and battle camera, plus a labelled `palette_sheet.png`) into
   `docs\shots\sorc_options\`. Until the owner picks, the sandbox uses palette 1 (Stormcoast cobalt). His Hex spells
   stay violet; only his clothes change. Also fix option 1's broken render from fix 4 (red cloth, black background):
   find the cause. The look picker's other looks (2–4) follow the chosen palette family; don't spend time on them
   beyond keeping them non-purple.
7. **Captures:** `SorcererLookTest` must capture the Glyph (A and B), Glacier Heart, Blood Ray, Red Tide (before and
   after the push, so the knockback is visible) and the Charnel Skull, each in a 30+ skeleton crowd at the battle
   camera and at 12 m. Extend the wrapper's expected-file list to match.
8. Every gate render the design asks for: add the editor methods and list them.

Add the causes and fixes, one line each, plus the exact lead commands, to `docs/sorc_commands.md`. Report files
changed, deviations from the design, and anything you couldn't do.
