# Sorcerer sandbox fix 3 (Codex): the lead's second review of the rebuilt player

Same rules as `docs/codex_sorc_brief.md`. The new shots are in `docs\shots\sorc\` and the log is
`Temp\saves_sorc\SorcererLookTest\player.log`. View the PNGs yourself before and after each change. Improved and to
keep: the Lance, Hoarfrost, Witchfall bolt, Glyph thorns, Spikes, Red Tide splats, bolt rune-colour trails in
`bolt_crowd_*`, and the hero-pick layout and text.

## Still wrong
1. **Missing captures:** `[SorcCapture] bolt frame: No live bolt.dart` and `shards frame: No live shards.needle`, so
   `skill_00_*` and `skill_11_*` are missing, and so are the peaks sheets. Capture when the dart or needle is alive
   (hook the spawn, or poll each frame until it exists, with a timeout). Don't use a fixed delay.
2. **Charnel Skull:** invisible in both its frames. The skull prop must read in flight and when it bounces.
3. **Blood Ray:** now a flat, opaque, saturated crimson polygon blade. It should be a beam with texture, scroll and
   soft edges in the design's dark wine (`#5A1426`-family), not a solid red shape.
4. **Glacier Heart:** the orb is tiny. It must read at the 22 m camera as the design sizes it.
5. **Withering Glyph:** the thorns show, but the drawn rune letters don't read. Check `glyph_letters_armed.png` and
   make the `Runes_Inner` letters legible from 22 m (size, emission and ground offset so they don't z-fight).
6. **Close frames (`*_close.png`):** the camera is tilted oddly and the hero sits at the edge or out of frame (see
   `skill_06_witchfall_close.png` and `skill_01_lance_close.png`). Use the game camera's own pitch and yaw at 12 m,
   centred between the hero and the effect.
7. **`look_1.png`:** the camera is blocked by skeletons and a large pale blob. Clear the crowd and any near-camera
   props for look shots.
8. **Looks 2–4** render as near-black robes. The owner hates grey and washed-out looks. Check the outfit materials
   and tints against design section 2 (the start robe is the "plainest indigo"). Keep each look's own colour,
   readable under the arena light.
9. **Hero-pick screen:**
   - The portrait wells are flat pale grey, which looks washed out. Use the iron kit's dark textured backing, as the
     RUNES display bay does.
   - The Sorcerer's socketed rune icons are bright red, and red is reserved. Show each rune in its Domain's in-game
     tint.
   - Fix the repeated `NullReferenceException at GMSelectMark.LateUpdate`.
10. **Exit code:** an incomplete run returns nonzero, which is fine. After these fixes the run should complete with
    every capture present.

Write the code so it compiles (the lead builds and runs it). Add the causes in one line each to
`docs/sorc_commands.md` and report.
