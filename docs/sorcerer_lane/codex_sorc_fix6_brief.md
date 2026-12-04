# Sorcerer sandbox fix 6 (Codex): the lead's review of the fix-5 player build

Same rules as `docs/codex_sorc_brief.md` and `docs/briefs/sorcerer_fix5_design.md`. Shots: `docs\shots\sorc\`
(player) and `docs\shots\sorc_options\` (editor gates). Log: `Temp\saves_sorc\SorcererLookTest\player.log`. Look at
the PNGs yourself before and after each change. You can't run Unity; the lead builds and runs it.

**Keep:** the wizard figure (outfit 01, wide hat, beard, Stormcoast cloth), Grave Spikes, the Red Tide knockback
logic, and the stripped sandbox.

## Still wrong
1. **Withering Glyph (A and B) looks crude.** In `skill_05_glyph*.png` and `glyph_*`, Witherbriar reads as flat,
   untextured lavender planks, and the Hanging Tree as a flat black trunk with a flat lavender cap. Both look like
   placeholder geometry, not a spell. Give each its prop's own textured, lit material (bark or thorn texture, normal
   shading), darkened. Put the violet only in emissive veins or tips and in particles (wither smoke, drifting motes,
   a pulse when it springs) from owned effects not used elsewhere. Keep the **B** key switch. Make **B (the Hanging
   Tree) the default**, because its silhouette reads best in the crowd.
2. **Glacier Heart barely shows.** In `skill_03_glacierheart*.png` the boulder isn't visible in the crowd, and the
   gate renders show a roughly 1 m spiky ball. Make it the specced 1.6–1.8 m in the player, with a lit, glossy ice
   material and an inner glow or point light so it reads against the dark ground. Capture it mid-drift inside the
   crowd, when it is at full size.
3. **Charnel Skull still looks flat and small.** Raise it to about 0.7 m in flight. Check in the player that the lit,
   textured bone material is actually applied (sockets dark, teal eye points visible at 12 m).
4. **The test harness fails before capturing:**
   - `InvalidOperationException: Red Tide requires 30 horde, a captain and a Lord in reach`
   - `bloodray frame: Only 24 living in bloodray`

   Use the same best-attempt approach as the Glyph crowd (`SpawnGlyphCrowd`, search widely, keep the best spot, never
   throw). Lower the minimum to 24 live foes. Spawn the captain and the Lord next to the crowd. Red Tide must capture
   before and after the push, so the knockback distance is visible.
5. **Red Tide skid trails** show as a red streak. Red is reserved; use the dark wine (`#5A1426` family).
6. **The palette sheet is unusable:** in the front views, skeletons stand in front of the hero, and the 22 m views are
   tiny. Render `palette_sheet.png` like `wizard_sheet.png`: 4 clean front three-quarter portraits (no enemies
   between camera and hero), plus a 12 m battle-angle view of each with a few skeletons beside him, labelled.

Write the code so it compiles. Add the causes in one line each to `docs/sorc_commands.md` and report.
