Phase 3: Core A ran `GMCombatR38.Player` and your three runners with `-Tag after`
(`docs\shots\round38\combat\after\...`). Core A looked at every frame. Two notes are not fixed yet; one needs polish.

## Note 2 is NOT fixed: the real break is a dither over the hero, from the impact
`after\finisher\20261127_104000_61db0ec6\finisher_01_014.png` to `_023.png` (open them; also compare
`before\finisher\...\finisher_01_012.png`, where the skeleton at the right shows the same pattern): from the frame the
mace hits the ground, the hero's shirt, arms and legs are covered in a coarse black screen-door / dither pattern
(pixel blocks, like a dissolve or alpha-clip dither). The same pattern sits on the skeleton and even on the grass
behind, exactly inside the brown dust cloud of the mace ground impact; it lasts as long as the dust does (to _023 and
beyond). The arm/beard overlap you fixed is a minor thing next to this. Find what draws it: the impact dust/debris
particles' material or shader (dithered transparency, alpha-to-coverage, a depth/opaque-texture effect, soft particles,
a "fade near camera"/occlusion dither, the URP decal or the Gravemarch FX Ground shader that reads camera depth), or a
dissolve applied to renderers in radius. Your frame ledger already lists nearby FX: name the exact effect, prefab and
material. Fix it so the dust reads as soft dust and the hero's body is never dithered. Keep the impact, ring and dust
looking like a heavy mace blow. If the same effect is used by other weapons/skills, fix it there too and say where.
Add an automatic check to the runner (e.g. count high-frequency dark/light pixel alternation inside the hero's screen
box between the light swing and the finisher) so the after run proves it, and keep the frames for Core A to look at.
Also say whether the recovery-pose change is still needed; if the dither was the whole complaint, prefer removing the
procedural shoulder rotation (less risk) unless the frames show the sleeve really breaks through the face.

## Note 8: the new rear ridge is not acceptable yet
`after\edges\20261127_105532_e3da097b\edge_walking_back.png`: the hard edge is gone and the rear camp is good, but:
- the dark rock masses along the ridge crest FLOAT in the air above the ridge, and the dead trees hang upside-down
  under them; every rock and tree must sit on the ground (sample the ridge height under each piece, sink rocks into the
  slope, trees upright on the crest or slope);
- the ridge reads as one smooth flat brown wall filling half the screen; break it up: lower and farther back or terraced,
  rock outcrops and rubble embedded along its face and foot, the same umber earth finishes with variation, fog/haze so
  it recedes, more camp dressing at its foot;
- the brick road continues straight up the ridge face; end the road at a believable point (a camp gate, a broken road
  turning off, rubble) instead of painting it up the slope.
Check the side views too (`edge_west_*_close`, `edge_east_*_close`) for the same floating pieces. Keep the triangle growth
reported (now +190,222, 10.27%).

## Note 6: works; one layout fix
`after\loss_gain\...\loss_02_cold_harrow\loss_map_15s.png` and `after\loss_none\...\loss_map_5s.png`: rollback and
skulls are right and the panel reads well. But the panel overlaps the province sheet at the right (it cuts its lower
half, e.g. "Taking it switches on...", "LOOT HERE") and covers province tags (Brandholt, Scorchmoor). Place it where it
covers no HUD element and as few province tags as possible (e.g. bottom centre, above/right of the legend, clear of the
right sheet), sized to its text, with the Close button the game's normal button size and clearly labelled. In
`loss_tag_graven_hollow.png` the "One skull" tip covers the province's own name; offset it.

Then rebuild nothing yourself; update `docs/combat_state_r38.md` and stop. Core A runs `GMCombatR38.Player` and the
three runners with `-Tag after2`.
