# Sorcerer sandbox fix 7 (Codex): Glacier Heart and Blood Ray

Same rules as `docs/codex_sorc_brief.md` and `docs/briefs/sorcerer_fix5_design.md`. The owner chose the Spellblade
olive palette (now the default, `palette=3`); keep it. Keep everything else from fix 6.

1. **Glacier Heart reads as a white plastic die.** In the player it is a flat, near-white, faceted block that looks
   like a d20 or a snowman, not ice. Make it read as heavy glacial ice:
   - Use translucent or refractive-looking ice: deep blue-teal at the core (`#1F5E7A` family), pale only at the
     facet edges and frost rim, a fresnel rim and a subtle inner glow. Use the Hovl ice material the design named, or
     the best owned ice shader. No flat white albedo.
   - Make the silhouette irregular: a cluster of jagged ice shards around a core, not one faceted polyhedron.
   - Add an owned frost-mist trail and small ice fragments shedding as it rolls. Keep it at 1.6–1.8 m.
   - None of these assets may be used by another skill or by the Knight.
2. **Blood Ray reads as a bright red line.** Red is reserved. The beam must be the design's dark wine (`#5A1426`
   family): a thick, wet-looking, darker beam with a lighter core and soft edges, plus texture scroll. The hit splats
   also go dark wine. Keep the beam readable over a crowd at 22 m.
3. Capture both again in the look test (Glacier Heart mid-drift in the crowd, Blood Ray mid-hold over the crowd) at
   22 m and 12 m.

Write the code so it compiles (the lead builds and runs it). Add the causes in one line each to
`docs/sorc_commands.md` and report.
