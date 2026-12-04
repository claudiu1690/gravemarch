Implemented Sorcerer fix 5 in the `round37` sandbox. **B** switches between Witherbriar and The Hanging Tree. Glacier Heart rolls and breaks apart, Blood Ray uses the new hold sequence, Charnel Skull uses textured lit bone, and playable look 1 wears the Stormcoast robe, wide hat and beard. Red Tide now explicitly staggers targets and applies full, 35%, or zero travel according to enemy rank.

**Verification passed.** Five C# configurations compiled against Unity 6000.6.5f1, all three sandbox shaders passed vertex and fragment compilation, and all 94 audited asset GUIDs were distinct.

The lead’s Unity run is still pending. It will produce the palette sheet, crowd captures, Red Tide clip and measured landing distances. It will also confirm Blood Ray’s hand clearance and whether the preview warm-up resolves the first wizard render. The optional strafe fallback uses six owned strafe clips plus the pack’s forward and backward run clips.

[Exact lead commands, gate criteria, causes and fixes, and changed-file list](E:/Projects/Gravemarch_lanes/inventory/docs/sorc_commands.md) · [Combined asset audit](E:/Projects/Gravemarch_lanes/inventory/docs/sorc_fx_unique.tsv)