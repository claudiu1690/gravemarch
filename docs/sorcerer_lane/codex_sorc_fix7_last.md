Implemented Sorcerer fix 7 and kept Spellblade olive as the default palette.

- **Glacier Heart** now fits a 1.70 m cluster of jagged ice around a deep blue-teal Hovl core, with a frost rim, trailing mist and falling chips. I replaced the former fallback mesh after confirming the Knight also uses it.
- **Blood Ray** now fills its hit width with a dark-wine `#5A1426` body, a lighter scrolling core and soft edges. Its hit splats use the same wine palette.

All five C# configurations and both changed shaders passed standalone compilation. The asset audit found no overlap between Glacier Heart’s designated art and the other skill kits. No cast clips were added.

**The four fresh PNGs are pending the lead’s Unity build and player run.** The look test is wired to capture Glacier Heart mid-drift and Blood Ray mid-hold in the crowd at 22 m and 12 m. The causes, changed files, commands and capture filenames are in [sorc_commands.md](E:/Projects/Gravemarch_lanes/inventory/docs/sorc_commands.md:5).