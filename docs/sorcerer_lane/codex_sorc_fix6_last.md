Implemented all six fix requests in the Sorcerer sandbox source.

- Hanging Tree is the default Glyph. **B** switches to Witherbriar. Both use their props’ cutout textures and normal maps, with violet veins, smoke, motes, and a spring pulse.
- Glacier Heart now fits a **1.70 m** envelope and uses glossy, internally lit ice. Its capture waits for the crust to regrow mid-drift. Charnel Skull is **0.70 m** wide, and its 12 m capture checks the applied bone material and both teal eyes.
- The capture harness keeps the best reachable formation and accepts **24 living foes**. Red Tide reserves positions for the captain and Lord, records the push from a fixed camera, and uses dark-wine skid trails.
- The palette sheet now renders four unobstructed portraits above four labelled 12 m battle views.

**Validation passed** for all five standalone C# compilation configurations and the shader’s forward, shadow, and depth passes. No cast clips were added. I inspected the fix-5 PNGs and log. Fresh player captures and visual sign-off remain pending the lead’s Unity run.

The one-line causes, changed files, and exact run commands are in [sorc_commands.md](</E:/Projects/Gravemarch_lanes/inventory/docs/sorc_commands.md>).