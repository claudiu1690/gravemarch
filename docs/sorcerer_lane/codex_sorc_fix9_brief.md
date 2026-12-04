# Sorcerer sandbox fix 9 (Codex): Blood Ray is invisible

Same rules as `docs/codex_sorc_brief.md`. Keep everything else from fix 8. Glacier Heart is now right, so don't
touch it.

**Blood Ray:** after fix 8 the beam is effectively invisible in the player at 22 m and 12 m. Only dark-wine splats
on the skeletons show; there is no visible beam from the staff through the crowd. Fix 7's opaque tube was visible,
but it looked like a solid sausage. Land between the two.

- The beam must clearly show as a continuous band from the staff head to its 10 m end, over the top of the crowd. It
  must render above the skeletons: check its sorting and depth test, raise it to chest or head height, and use
  additive or premultiplied blending so it glows rather than darkens.
- Core: a bright wine-crimson centre (`#B0304A` family, glowing: emission or HDR so bloom picks it up). It must not be
  pure red and must stay clearly in the wine family.
- Body: a wider dark-wine layer (`#5A1426`) at about 60% opacity in the middle, fading to transparent at the edges.
- Flow: noise scroll and a slight width pulse. Keep the droplets and splashes.
- Check visibility yourself by sampling the beam's screen-space footprint in the capture (for example, mean
  brightness or colour difference along the beam line compared with a frame without it), and log the number.
- Capture `skill_07_bloodray.png` and `_close.png` again mid-hold.

Write the code so it compiles (the lead builds and runs it). Add the cause in one line to `docs/sorc_commands.md`
and report.
