# Sorcerer sandbox fix 10 (Codex): Blood Ray is a thin pink laser

Same rules as `docs/codex_sorc_brief.md`. Touch only the Blood Ray beam (`SorcererFx.cs` `bloodray.beam` and
anything it alone uses).

After fix 9 the beam shows, but in `docs\shots\sorc\skill_07_bloodray*.png` it is a **thin, bright hot-pink
lightsaber line**, about 0.25 m wide on screen. Two things are wrong:
- **Pink or magenta is reserved for the enrage.** The HDR `#B0304A` core blooms into hot pink.
- **It's too thin** for the design's "one thick, dark, wet-looking bar".

Fix:
- **Width:** the visible beam must be 0.9–1.2 m wide along its whole 10 m length (outer body), with a core about 0.35 m
  wide.
- **Colour:**
  - Outer body: `#5A1426` at about 70% opacity in the middle, soft edges. It must actually render; check that it isn't
    culled or fully transparent.
  - Core: `#8A2236`, emission low enough that bloom doesn't shift it toward pink. Measure the rendered core pixel in
    the capture: hue between 340° and 355°, and saturation under 75%. Log `[RayColour] core hue=… sat=… val=…`.
  - No pink or magenta anywhere.
- **Look:** wet and heavy. Keep the scroll, pulse, droplets and splashes.
- Capture `skill_07_bloodray.png` and `_close.png` again.

Write the code so it compiles (the lead builds and runs it). Add the cause in one line to `docs/sorc_commands.md`
and report.
