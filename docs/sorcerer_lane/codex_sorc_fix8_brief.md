# Sorcerer sandbox fix 8 (Codex): Glacier Heart and Blood Ray, second pass

Same rules as `docs/codex_sorc_brief.md`. Keep everything else from fix 7 (Spellblade olive and the rest of the kit).
The owner asked for these two to be fixed.

1. **Glacier Heart is too small at the battle camera.** The jagged blue ice cluster looks right up close, but at 22 m
   it is a small blue speck lost among the skeletons.
   - Raise it to about 2.4 m across, taller than a skeleton.
   - Give it a cold glow that reads from above: an emissive core, a pale fresnel rim and a point light that lights the
     ground and nearby skeletons ice-blue.
   - Leave a short frost trail on the ground where it rolls: owned frost crust pieces that fade after about 1.5 s.
     No disc, ring or decal circle.
   - Make the ice darts it spits visible at 22 m.
   - It must read as the biggest, heaviest object in the crowd shot.
2. **Blood Ray looks like a solid tube.** It is now an opaque dark-wine cylinder, like a sausage. Make it a beam,
   not geometry:
   - Translucent, soft-edged layers: a wide dark-wine outer layer that fades to transparent at the edges, plus a
     narrower, brighter wine core (still dark wine, never pure red), both with scrolling noise so it ripples and
     flows away from the staff.
   - Droplets spray off along its length, with wet splashes where it passes through foes.
   - A slight width pulse, and a flare at the staff head.
   - No hard silhouette edges and no opaque mesh.
3. Capture both again in the look test (Glacier Heart mid-drift in the crowd, Blood Ray mid-hold over the crowd) at
   22 m and 12 m. Make Glacier's capture moment the one with the most darts in flight.

Write the code so it compiles (the lead builds and runs it). Add the causes in one line each to
`docs/sorc_commands.md` and report.
