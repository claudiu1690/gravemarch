Implemented Look 12 for all 13 Sorcerer skills in the inventory lane. The effects now retain authored pack layers, gradients and timing. The props use battle shading, and the Blood Ray keeps its fix-11 wine band and colour proofs.

All five C# configurations compiled with zero errors. DXC compiled all six vertex and fragment entry points across the three changed shaders. The asset audit found no shared GUIDs between the 62 Sorcerer sources and 34 Knight sources.

I documented all 24 explicit layer exclusions and the Glacier Heart steam replacement, alongside the per-skill changes and complete file list. [Skill changes](E:/Projects/Gravemarch_lanes/inventory/docs/sorc_commands.md:5) · [Layer cuts](E:/Projects/Gravemarch_lanes/inventory/docs/sorc_commands.md:25) · [Changed files](E:/Projects/Gravemarch_lanes/inventory/docs/sorc_commands.md:43)

**Visual acceptance remains pending the lead’s player run.** The look test now saves paired 22 m peak frames and logs coverage, white pixels, enemy readability and played layers. No new in-game measurements were produced in this pass.