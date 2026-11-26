# VFX state, round 17 (FX lane): Grave Spikes as solid bone

Owner note 3: "i don't like the grave spikes animation.. i think we need actual spikes". Brief: `docs/briefs/r17_cards_and_skills.md`
section B. Status: built and rendered in the editor; **waiting for the owner's yes or no on the stills**; frame time at
110 alive not measured yet (needs Core's player autotest).

## What changed

- `bone_burst`, `bone_burst_t2`, `bone_burst_t3` (same keys, so Core needs no change): the glowing sign and streaks of light
  are gone. Each spike point is now solid, opaque, lit bone that erupts from the ground:
  - t1: one main spike 1.8 m plus 3 side spikes (0.7 to 1.1 m) leaning 15 to 30 degrees outward, random yaw;
    t2: main 2.2 m plus 4 sides; t3: main 2.6 m plus 6 sides and a ring of six 0.5 m teeth round the base;
  - the main spike rakes 12 degrees forward along the line (+Z of the effect) and bends further in its top third;
  - spikes are 6-sided faceted tusks with two notch rings, ivory tip, ochre body, a dark earth stain at the root;
  - timing (all inside the 1.4 s pool life): up to 112% at 0.09 s (side spikes 0.03 s later), 100% at 0.16 s, hold,
    sink straight down from 0.70 s (slow start, fast end), gone at 1.05 s; a faint warm flash for the first 0.15 s only;
  - at the base: a dark radial crack on the ground (1.6 / 1.9 / 2.3 m, fades 1.05 to 1.35 s), a low ring of brown dust,
    9 to 12 dirt clods thrown 0.5 to 1 m, and 4 dirt crumbs while it sinks.
- Charnel Crown (Bone 9 dominion) and the bone lord's leap use `bone_burst`, so they changed with it.
- `lord_spikes`: the violet tell and the strike mark stay; the streaks are replaced by 16 bone spikes along the 12 m lane
  that erupt at 0.7 s (when Core deals the damage), rippling away from the lord over 0.12 s, plus clods and dust; they sink
  by 1.95 s (pool life 2.4 s).
- New, optional for Core: `bone_chips` (8 bone chips, 0.6 s) for the brief's "every foe hit gets bone chips". Play it at
  each hit foe's feet + 1 m, rotation looking away from the spike point, scale 1, life 0.8. It is a new prefab in
  `Sigil/`, so the Library picks it up on Core's next library build. No Core change is required for the spikes themselves.

## Which mesh

None of the Synty candidates fit (sheets: `docs/shots/round17/spikes/survey/A_hell_spikes.png`, `B_ribs_horns.png`,
`C_thorns.png`, numbers in `survey.txt`):
- `SM_Prop_Hell_Spike_01` and `SM_Prop_Hell_Spikes_01/02`: thin wooden-looking stakes (0.1 m wide, 3.2 m long);
- `SM_Env_Hell_Spikes_01..06`: rock crags 5 to 7 m tall (01 and 06 are whole 16 to 23 m fields): stone, not bone;
- `SM_Env_Bone_Rib_01..06`: good bone shapes but 12 to 24 m arches; a spike would need the mesh cut;
- `SM_Prop_HornSmall/BigHorn`: drinking horns with metal bands; `SM_Env_Thorns_01..07`: flat cards.

So the spikes are the brief's fallback: bone tusks built in code (`GMFxSpikes.Tusk`), 6 sides, curved top third, two
notch rings, root buried 16% below the origin so the sink never shows a cut end. One change from the brief: the main
spike's root is 0.46 m wide, not 0.35 m, because 0.35 m read as a thin needle from the 19 m war-table camera.

## Files

- `Assets/Gravemarch/FX/Editor/GMFxSpikes.cs` (new): survey, meshes, materials, the crack texture, `BuildBursts()`
  (bone_burst tiers and bone_chips), `LaneSpikes()` (lord_spikes), `Perf()`.
- `Assets/Gravemarch/FX/Shaders/GMFxBone.shader` (new): `Gravemarch/FX/Bone`. Opaque, lit by the scene (main light with
  shadows, Forward+ additional lights, ambient, fog), flat facets, passes ForwardLit, ShadowCaster, DepthOnly,
  DepthNormals. Mesh UV.y = height (root stain to tip); particle colour R = the eruption flash, G = brightness.
- `Assets/Gravemarch/FX/Editor/GMFxBuild.cs`: the old bone_burst and its tiers removed; calls `GMFxSpikes.BuildBursts()`
  and `GMFxSpikes.LaneSpikes()`.
- `Assets/Gravemarch/FX/Editor/GMFxPreview.cs`: round-17 shots (`Round17Before`, `Round17`, `Round17ClipsOnly`), any
  battle scene, the high war-table camera (pitch 50, FOV 40, 19 m; duel 13.5 m at pitch 44), still frames by time.
- Generated: `Materials/Bone_Spike.mat`, `Bone_Earth.mat`, `Sigil_Bone_Crack_Ground.mat`, `Sigil_Bone_Dust.mat`;
  `Textures/T_BoneCrack.asset`; `Meshes/M_BoneSpike_Main_a..c`, `M_BoneSpike_Side3_a..c`, `M_BoneSpike_Side4_a..c`,
  `M_BoneSpike_Side6Teeth_a..b`, `M_BoneClod`, `M_BoneChip`; prefabs `Sigil/FX_Sigil_bone_burst*.prefab`,
  `FX_Sigil_bone_chips.prefab`, `FX_Sigil_lord_spikes.prefab`.
- `Assets/Gravemarch/FX/README.md`: key table and shader notes updated.

Run: `Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxPreview.Round17` (full FX build, then every round-17 shot).

## Perf notes

- Per spike point: 6 particle systems (main, sides, crack, dust, clods, crumbs); 2 solid particles for the spikes (the side
  spikes of a point are one baked mesh), about 15 to 18 mesh particles with the clods. Triangles: t1 812, t2 1030,
  t3 1982 (`docs/shots/round17/spikes/perf.txt`). Brief's worst case (two lines of 8 points at t3, all alive): about
  32,000 triangles and 96 particle systems for about one second. Old effect: 3 to 7 systems per point.
- One shared material per kind (`Bone_Spike`, `Bone_Earth`, crack, dust): no per-instance materials, no property blocks,
  no scripts. Mesh variants are picked per particle by the renderer (3 per kind), not by extra prefabs.
- No shadows cast (the shader has a ShadowCaster pass, so it can be turned on if the owner wants grounded shadows).
- New shader variants are warmed by `GMFxWarmup` automatically, since the prefabs are in Core's library.
- **Still to do (Core):** the 110-crowd autotest in a player with Grave Spikes at level 5, compare frame time and the
  hitch lines against round 16.

## Shots for the owner (`docs/shots/round17/spikes/`)

- Before/after: `before_after_high_camera.png` (same shot, dark province), `before_after_close.png` (third-person; the
  after lines are off to the sides so the hero does not hide them).
- After stills at 0.1 s, 0.4 s and 0.9 s, war-table camera with a crowd: `after/s17_line_<scene>/still_*.png`
  (one line of 6), `after/s17_tiers_<scene>/` (t1, t2, t3 left to right), `after/s17_crown_<scene>/` (Charnel Crown),
  `after/s17_lord_<scene>/` (lord_spikes; `still_tell.png` is the tell before the strike), `after/s17_close_<scene>/`
  (third-person). Scenes: ColdHarrow (dark), VesperAbbey (bright).
- Clips: `clip_tiers_ColdHarrow.mp4`, `clip_close_VesperAbbey.mp4`; full frame sequences in each folder (`f_0000.png`..).
- The old effect from the same cameras: `before/` (ColdHarrow and Rimewatch).

## Open points

- In the dark province from the war-table camera, the bone spikes are quieter than the old glowing sign (they take the
  scene's night light, as the skeletons do). In Vesper Abbey and from the third-person camera they read clearly. If the
  owner wants them louder at night: raise the eruption flash (`Bone_Spike` `_EmissionStrength`, now 0.3) or lighten the
  body colour; both are one-line changes in `GMFxSpikes.Prepare`.
- The magenta blades on some skeletons in the close shots are not part of the spikes: they are on the skeletons' weapons,
  appeared after Core regenerated the enemy materials at 19:38-19:40, and are not in the earlier before shots. Core should check.
- Sound cue (brief: thump, bone crack, gravel tail) and the 2 s standing version for Standing Graves are not done.
