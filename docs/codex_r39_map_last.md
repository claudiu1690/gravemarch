The Risks row now uses the Domains framed chip and check mark. Both states stay framed, and On/Off uses the same font and size as the Domain labels. The layout reserves space above Attack’s spikes. The launcher keeps `-WindowStyle Normal` and requires a positive pixel gap above the Attack art in every risk capture.

**Expected wording from Plan:**

- “No shrine wakes here. Pays +50% Grave-iron from this battle.”
- “Two more captains rise. Pays +50% Grave-iron from this battle.”

**Changed files:** `GMConquestClassicCard.cs`, `GMMapFake.cs`, `GMMapShots.cs`, `GMMapShotsR39.cs`, `RunR39Map.ps1`, and [r39_map_commands.md](E:/Projects/Gravemarch_lanes/domains/docs/r39_map_commands.md).

**Validation:** Roslyn compiled all three assemblies with zero errors. The launcher rejected black, below-threshold, and flat-colour test images, accepted a non-flat image at exactly 8/255, and accepted all 48 existing pass 2 captures. The clearance check rejected zero and negative gaps.

**Pending:** Core A’s `GMR39Map.Player` rebuild and Shots-only rerun at both resolutions. The pass 2 Before frames are ready to reuse.