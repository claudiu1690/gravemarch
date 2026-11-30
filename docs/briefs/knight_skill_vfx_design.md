# Knight skill effects: design brief (greatsword)

**Design only. Written 2026-11-30 by Fable for Codex to build. No code or assets were changed.**
It replaces the layer picks in `docs/research/knight_vfx_assignment.md` for the nine greatsword casts.

## Why the last pass failed (from `current_<skill>.png`)

I looked at all nine captures of the rejected pass and at every contact sheet except the fire sheets.

- Seven of nine skills show the same thing: a flat, banded disc or fan, 6–8 m wide, drawn at full white. Rime
  Sweep is a blue-white striped half-disc, Grave Quake three orange-white bands, Red Harvest a pink-red target,
  Headsman's Leap a lilac target, Cleave a white doughnut, Bonebreaker a yellow striped fan with an arrow-like
  mark. The colour changes; the shape does not. That is the "rings for every skill".
- They look low-res because one soft sprite is stretched to 6–8 m and pushed past white, so the texture's
  gradient steps show as bands.
- The owned art that already has a strong, different silhouette (spiked slash meshes, crystal and bone-spike
  meshes, the crater crack) was not used, or was buried under the disc.

**The fix in one rule: shape comes from meshes and many small pieces at native size, never from one big sprite.**
Each skill below has one silhouette no other skill has. The primary rides the real blade or boot at native
scale. Where the damage reach is wider than the blade, the reach is shown by small crisp pieces thrown outward
(shards, chips, spikes), not by scaling the primary up.

## The nine reads at a glance

| # | Skill | Shape language | Colour |
|---|---|---|---|
| 1 | Rime Sweep | open, spiked frost crescent at waist height | glacier blue |
| 2 | Shatterblow | straight row of ice shards erupting forward from the chop | glacier blue, white core |
| 3 | Marking Thrust | one thin needle with a barbed head | violet |
| 4 | Headsman's Leap | radial burst of dark spikes out of the landing point | ink violet |
| 5 | Rending Flurry | two thin cuts that cross in an X | dark wine, pale edge |
| 6 | Bonebreaker | low wall of bone dust pushed away from the boot | ivory and dust |
| 7 | Grave Quake | the branching crack, with bone spikes breaking out along it | ivory, dark fissure |
| 8 | Red Harvest | double spiral of dark blade trail around the hero | dark wine and black |
| 9 | Marshal's Cleave | one big tapered steel crescent | white steel, gold edge |

No skill uses a ring. Harvest's spiral is open-ended and follows the blade; if the owner still reads it as a
ring, swap to its first runner-up.

## How to read the layer specs

- **Path** is the exact `prefab_path` from `docs/fx_preview/index.tsv` (inventory lane).
- **Native** is what I read off the contact sheet next to the 1.8 m capsule, plus the index's max particle size
  and texture resolution. The visible sizes are my estimates from the sheets: **Codex measures the real visible
  extent in the preview scene and keeps the scale inside the stated cap.** If a target can't be reached inside
  the cap, keep the cap and leave the effect smaller.
- **Contact** is the gameplay contact frame from `docs/fx_preview/current_casts.tsv`. Times are relative to it.
- Sub-emitter names are the child GameObject names in the prefab. "Keep" lists are complete: disable every
  child not listed.
- All Hovl and several Synty prefabs are saved looping (demo setting). Every layer plays **once**.

---

## 1. Rime Sweep (Frost) — 200° sweep, reach 3.4 m, contact +500 ms (`w_gs_turn`)

**Read:** a cold, spiked crescent tears across the front and leaves ice crystals standing on every foe it
touched. The only skill with a wide open arc that has a jagged outer edge.

| Layer | Spec |
|---|---|
| **Primary** | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 13.prefab`. Mesh slash, no main texture (native max 3.67 m; visible arc about 2.0 m radius, about 200°). **Keep:** root `Sword Slash 13`, `Slash2`, `SlashSmoke`, `Sparks`. **Disable:** `Hit` (4 m flash), `Flare`, `Flash`, `Flashes`, `SparksCore`, `Smoke`, `Distortion(Delete for Mobile)`. **Scale 1.2×** (cap 1.4×) so the bright edge sits on the blade tip path, about 2.4 m. **Tint:** edge `#CFEFFF`, body `#4A90C4`, trailing shadow `#1E4E7A`; `Sparks` `#DDF4FF`. Placed at the hero, waist height (1.0 m), rotated so the arc's middle is the aim direction and its sweep direction matches the swing. Starts at contact −120 ms, brightest at contact, gone by contact +220 ms. |
| **Impact on foes** | `Assets/Gravemarch/FX/Hewn/FX_Hewn_frost_hit.prefab`. Mesh crystals (native 1.66 m, about 1 m visible). **Keep:** `burst`, `chips`. **Scale 1.0×.** Tint as authored (`#3496EA` body, `#B2EFF9` facets). One per foe hit, at chest height, crystal points facing away from the hero. Spawn at contact, staggered along the sweep direction by up to 60 ms so the crystals pop in a wave. Life 0.55 s. Cap 10 per cast, nearest first. |
| **Ground (Rime Wake mastery only)** | `Assets/Gravemarch/FX/Sigil/FX_Sigil_gs_dust_wave.prefab` (512×512, native 0.93 m). **Keep:** `dust`. **Scale 1.0×**, emitters spread along the same 200° at the wake band; raise the count rather than the size. Tint `#8FC4E0` at 55% alpha, no emission. Held for the wake's 3 s, fading over the last 0.5 s. |

**Why it reads in a crowd:** the spiked outer edge is a silhouette nothing else has, and the row of standing
crystals marks exactly who was hit out to 3.4 m. Only the thin leading edge is bright.

**Runners-up:** (a) `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash Combo 7.prefab`: spiked ice arc
with frost mist, but it's a combo prefab that peaks late (0.67 s), so its first beat must be cut out.
(b) `Assets/Hovl Studio/Sword slash VFX/Prefabs/Slash wave.prefab`: a blue crescent that travels forward with
a feathered wake (1024×1024); softer and less jagged.

---

## 2. Shatterblow (Frost) — overhead chop, reach 2.8 m, contact +500 ms (`k_st_cleave`)

**Read:** the blade comes down and the ground answers: a straight row of ice shards bursts up and forward from
the impact point. On a frozen foe, that foe breaks apart in a bigger crystal burst. The only skill whose main
shape is a short straight line of solid pieces. This solves the top-down problem: the read is on the ground,
not in the vertical slash.

| Layer | Spec |
|---|---|
| **Primary (ground burst)** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardIce_Shooting_01.prefab` (1024×1024; native travels about 5–6 m and is about 1.5 m wide). **Keep:** root `FX_ShardIce_Shooting_01`, `FX_ShardIce_Smaller_Trail_01`, `FX_ShardIce_Debris_02`, `FX_ShardIce_Blast_Trail_01` (the ground streaks), `FX_ShardIce_Dust_Trail_01`. **Disable:** the end burst (`FX_ShardIce_Explosion_01`, `FX_ShardIce_Blast_01`, `FX_ShardIce_Smaller_01` and every `*_End_*` child), all `*_Embers_*`, `FX_ShardIce_Dust_01`, `FX_ShardIce_Dust_03`. **Scale 0.5×** so the row ends at 2.8 m (a downscale, so it stays crisp). Shard lifetime cut to 0.6 s, dust to 0.5 s. Tint: native ice blue kept, facets `#BFE9FF`, dust `#7FB4D6`. Spawned on the ground where the blade lands (about 1.2 m ahead of the hero), pointing along the aim. Starts **at contact**, front reaches 2.8 m by contact +120 ms. |
| **Blade** | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 8.prefab` (256×256; native max 5 m, visible arc about 2 m). **Keep:** root `Sword Slash 8`, `Trail`, `Cut`, `Sparks`. **Disable:** `Flash1`, `Flash2`, `Flash3`, `Glow`, `Fire`, `Smoke`, `Dissolve`, `GroundCrack`, both `Derbis`, `Derbis2`, `Distortion(Delete fro HD and LW)`. **Scale 1.0×** (256 px texture: do not go above native). Tint edge `#E6F7FF`, body `#5CA7D4`. Rotated into the vertical swing plane on the aim line, so from above it is a thin bright streak that points down the shard row. Contact −100 ms to contact +80 ms. |
| **Impact on foes** | `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_frost_hit.prefab` (256×512, native 2.56 m). **Keep:** `star`, `spikes`. **Disable:** `puffs`. **Scale 0.5×** (about 1.0 m star). Tint as authored (white core, `#3D8DDE` rim). One per foe at contact, 0.16 s. |
| **Frozen foe shatters** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardIce_Explosion_01.prefab` (1024×1024; visible about 2.5 m wide). **Keep:** root `FX_ShardIce_Explosion_01`, `FX_ShardIce_Smaller_01`, `FX_ShardIce_Debris_End_01`, `FX_ShardIce_Debris_End_02`. **Disable:** `FX_ShardIce_Blast_01` (the white ground flare), all `*_Embers_*`, all `*_Dust_*`. **Scale 1.0×**, crystal lifetime cut to 0.7 s. Centred on the frozen foe at contact +40 ms (one beat after the hit, so the two read as cause and effect). |

**Why it reads in a crowd:** solid, lit ice meshes standing above the skeletons in a line straight ahead of the
hero. The frozen shatter is the only big burst and only happens on the payoff.

**Runners-up:** (a) `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 15.prefab` (2048×2048): a long
straight ground line that splits and throws stone; retint ice and cut its length to 0.3×; it peaks at 0.5 s, so
it must be sped up. (b) `Assets/Gravemarch/FX/Step8/FX_Step8_t_shatter_ice_primary.prefab`: the existing blue
shard burst at the impact point, with its stamped ring layer disabled; reads as a burst, not a line.

---

## 3. Marking Thrust (Hex) — stab through a 4.5 m × 1 m lane, contact +250 ms (`k_atk2h`)

**Read:** a single violet needle snaps out to full length through the line, and a three-point shard pops on each
foe it pierced, in order, like beads on a thread. The only skill that is one thin straight line.

| Layer | Spec |
|---|---|
| **Primary (needle)** | `Assets/Gravemarch/FX/Sigil/FX_Sigil_swing_sword_thrust.prefab` (512×128; native streak about 3.4 m). **Keep:** `fin_streak`. **Disable:** `fin_tip`. **Scale Z 1.3×** to reach 4.5 m, **width 1.0×** (stays about 0.35 m). Tint: spine `#D9CCFF`, body `#7B4FD6`, tail fading to `#2E1A5C`. Starts at the crossguard, lies on the blade line and extends along the aim. Appears at contact −30 ms, full length at contact, gone by contact +170 ms. |
| **Tip (barbed head)** | `Assets/Gravemarch/FX/Step8/FX_Step8_t_mark_prick_prick5.prefab` (512×512; native about 1.5 m visible). **Keep:** `Prick 5`, `Trail`, `Sparks`. **Disable:** `Glow` (3.6 m), `Flowers`, `RoseTrail`, `Smoke`, `Distortion`. **Scale 1.0×.** Tint: white-violet core `#E8E0FF`, barbs `#8A5BE0`; check every gradient for pink and remove it. At the real blade tip at contact, pointing along the aim. 0.2 s. |
| **Impact on foes** | `Assets/Gravemarch/FX/Hewn/FX_Hewn_curse_hit.prefab`. Mesh shards (native 2.13 m, about 0.8 m visible). **Keep:** `burst`, `chips`. **Scale 1.0×.** Tint `#8F42D2` with facets `#C9A8FF`. One per pierced foe at chest height. Spawn in lane order: contact + 25 ms per metre from the hero. 0.5 s. The Cursed status mark itself is unchanged and not part of this brief. |

**Why it reads in a crowd:** the needle is thin, so it never covers the hero or the foes, but it is the longest
straight thing on screen for 0.15 s. The beads popping outward show the pierce.

**Runners-up:** (a) `Assets/Synty/PolygonParticleFX/Prefabs/FX_PowerBeam_01.prefab` (1024×1024): a lance with
a pointed head and side flecks, retinted violet, length scaled down to 4.5 m and life cut to 0.25 s; heavier and
more "spell" than "stab". (b) `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardMagic_Shooting_01.prefab`: a
lane of violet crystal spikes; strong, but it is the same family as Shatterblow's ice row, and its stock colour
has magenta (`#D52CF8`) that must be retinted.

---

## 4. Headsman's Leap (Hex) — leap and slam, landing radius 3.2 m, contact +367 ms (`w_gs_heavy`)

**Read:** he lands and the ground throws dark spikes outward in every direction, like a struck anvil. The only
radial burst made of long, hard spikes. No travel ribbon: the leap is sold by the hero's own motion and the
existing weapon glow trail.

| Layer | Spec |
|---|---|
| **Primary (landing burst)** | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Spikes attack.prefab`. Mesh spikes, no main texture (native max 7.5 m; visible burst about 4 m across). **Keep:** root `Spikes attack`, `Spikes`, `SparksLong`, `SmokeDark`. **Disable:** `ShockWave`, `ShockWave2`, `ShockWaveDis`, `ShockWaveDark`, `ShockWaveDarkGroud` (all five are discs), `Fire`, `Smoke`, `Sparks`, `Distortion`. **Scale 1.4×** (cap 1.5×) so the spike tips reach about 2.8–3.0 m. Tint: spikes `#2A1B52` with lit edges `#9B7DF0`; `SparksLong` `#D9CCFF`; `SmokeDark` `#241A3D` at 60% alpha. Centred on the blade's ground contact point, not on the hero, so the hero stands at its near edge and is not covered. Starts **at contact**; spikes out by +80 ms, falling back by +450 ms. |
| **Impact on foes** | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Purple Impact.prefab` (512×512). **Keep:** root `Purple Impact` (the spoke burst), `Sparks`. **Disable:** `ImpactSmoke` (10 m), `ImpactCenterFlare` (8 m), `ImpactSpirals` (10 m), `CenterGlowSparkExplosion`. **Scale 0.6×** (about 0.9 m spokes). Tint spokes `#B79CFF`, base `#5A36B8`; remove any pink in the gradients. One per foe at contact +30 ms, spokes pointing away from the landing point. 0.2 s. Cap 10. |
| **Ground (optional)** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_MagicBlast_02.prefab` (1024×1024). **Keep:** `FX_MagicBlast_Ground_02` only (the low, spiky ground skirt). **Disable:** the root column emitter. **Scale 0.8×** XZ, height squashed to 0.4 m. Tint `#3C2A6B` at 50% alpha, no emission. Contact to +400 ms. Drop this layer first if the landing looks busy. |

**Why it reads in a crowd:** long dark spikes with a thin lit edge cut across the pale skeletons; contrast does
the work, so brightness can stay low.

**Runners-up:** (a) `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardMagic_Explosion_01.prefab`: a cluster of
crystals bursting up at the landing point, retinted from magenta to `#6A3FD0`; reads as "eruption" more than
"blast". (b) `Assets/Gravemarch/FX/Hewn/FX_Hewn_zone_hex_end.prefab`: about twenty violet shards flying
outward; lighter, and its even spacing can read as a ring.

---

## 5. Rending Flurry (Blood) — two cuts in opposite directions, reach 2.6 m, contacts +400 ms and +850 ms (`t_flurry_gs`)

**Read:** two fast, thin cuts, the second crossing the first, leaving an X hanging in front of him for a blink.
The only skill with two separate marks and the only one that is thin and sharp.

| Layer | Spec |
|---|---|
| **Primary (each cut)** | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 11.prefab`. Mesh slash with a rough brushed edge and a dark backing (native max 3.67 m; visible arc about 2 m radius, about 120°). **Keep:** root `Sword Slash 11`, `SlashSmoke`, `Sparks`. **Disable:** `Hit`, `Flare`, `SparksCore`, `Smoke`, `Distortion(Delete for Mobile)`. **Scale 1.15×** (cap 1.3×), edge at the blade tip path, about 2.3 m. Tint: edge `#F0D9DE`, body `#6B1A2E`, backing `#1A0A10`; `Sparks` `#8C3A4E`. **Two instances:** cut 1 at the first contact, tilted +25° from horizontal; cut 2 at the second contact, mirrored and tilted −25°, so the two cross. Each: contact −80 ms to contact +160 ms. Cut 1 fades to 40% and holds until cut 2 lands, then both go. |
| **Impact on foes** | `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_sword_crit.prefab` (512×128; native line 1.5 m). **Keep:** `fin_line`, `fin_sparks`. **Scale 0.7×** (about 1.0 m line). Tint line `#F5E6E9`, sparks `#7A2338`. One per foe per contact, at chest height, angled to match that cut's tilt (so a foe hit twice wears a small X). 0.2 s. |
| **Ground** | None. |

**Why it reads in a crowd:** the pale hairline edge against its own near-black backing stays sharp over any
background. Two tilted cuts read as an X even at a glance.

**Runners-up:** (a) `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 12.prefab`: thicker paint stroke
with tick marks at the end. (b) `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash Combo 5.prefab`: a
white-and-black cut with a darker smear, but it is a combo prefab that peaks at 0.67 s and needs its timing cut.

---

## 6. Bonebreaker (Bone) — heavy kick, reach 2.4 m, contact +267 ms (`t_kick`)

**Read:** the boot lands and a low wall of bone dust jumps away from it, with white streaks off the boot and
bone chips flying off every foe as they are thrown back. The only skill that is soft, low and moving away.
The foes flying back are half the effect, so nothing here hides them.

| Layer | Spec |
|---|---|
| **Primary (dust front)** | `Assets/Gravemarch/FX/Sigil/FX_Sigil_gate_open.prefab` (512×512; native about 3 m wide band, puffs 2.6 m). **Keep:** `dust`, `fall`. **Disable:** `glints`. **Scale 0.8×** (about 2.4 m wide, puffs about 2 m: a downscale). `dust` lifetime cut from 1.9 s to 0.6 s. Tint dust `#B9AD92`, rubble `#E9DFC6`, no emission. Spawned 0.6 m ahead of the boot, band lying across the kick direction, height under 0.7 m. The whole object slides forward 1.6 m over 200 ms from contact, then fades by contact +600 ms. |
| **Boot streaks** | `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Sparks_01.prefab` (512×512; thin line sparks in a forward cone, about 1.5 m throw). This is the **Rivals** prefab, not the two other `FX_Sparks_01` files. **Scale 1.0×.** Tint `#F4EAD2` (the hot core of this skill: emission up to 2.0 for 80 ms). At the real boot at contact, cone 60° along the kick. One burst, 0.3 s. |
| **Impact on foes** | `Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_chips.prefab`. Mesh chips (native 0.18 m each). **Keep:** `chips`. **Scale 1.3×**, count ×2. Tint as authored (`#C2C1AD`, `#B2AD94`). One per foe at contact, thrown along that foe's knockback direction. 0.6 s. |

**Why it reads in a crowd:** it is the only pale, soft shape that moves, and it moves in the same direction as
the bodies. Ivory on the dark ground has enough contrast without glow.

**Runners-up:** (a) `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardRock_Shooting_01.prefab`: a line of rock
and dust shooting forward, retinted bone; hits harder, but it is a straight row like Shatterblow's. (b)
`Assets/Gravemarch/FX/Sigil/FX_Sigil_spawn_edge_banner.prefab`: a looser line of dust puffs; quieter.

---

## 7. Grave Quake (Bone) — greatsword driven into the ground, reach 3.5 m, contact +500 ms (`w_axe_hew`)

**Read:** the blade goes in, the ground breaks into the branching crack the owner picked, and a beat later bone
spikes break out along the crack's arms. The only skill that leaves a mark on the ground and the only one with
a second beat.

| Layer | Spec |
|---|---|
| **Ground (the crack, signature)** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_GroundCrack_Blast_01.prefab` (1024×1024; crack quad 5 m native). **Keep:** `FX_GroundCrack_01` (the crack), `FX_GroundCrack_Dust_01`. **Disable:** the root `FX_GroundCrack_Blast_01` emitter (the 6 m orange radial flare). **Scale 1.3×** XZ (cap 1.4×: 6.5–7 m across on a 1024 px texture is the limit before it softens). Tint fissures `#1E1914`, crack edge glow `#E0CFA6` for the first 150 ms only, dust `#B9AD92`. Centred on the blade's entry point, random yaw each cast. Appears **at contact**, grows from 60% to full size in 80 ms, holds 0.9 s, fades over 0.5 s (cut the stock 4 s life). **No rings or bands on top of it.** |
| **Blade plant** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardRock_Explosion_01.prefab` (1024×1024; visible about 2.5 m). **Keep:** `FX_ShardRock_Smaller_01`, `FX_ShardRock_Debris_End_01`, `FX_ShardRock_Debris_End_02`. **Disable:** root `FX_ShardRock_Explosion_01` (the large rocks), `FX_ShardRock_Blast_01` (white ground flare), all `*_Embers_*`, all `*_Dust_*`. **Scale 0.5×** (about 1.2 m kick of stone). Tint rock `#6B6255`, lit faces `#CFC1A4`. At the blade's entry point at contact. Rock life cut to 0.5 s. |
| **Second beat (bone spikes)** | `Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_burst_t3.prefab` (512×512; mesh spikes about 1 m wide, 1.2 m tall). **Keep:** `main`, `sides`, `clods`, `crumbs`. **Disable:** `crack` (its own radial decal would stamp five small cracks over the big one), `dust`. **Scale 1.0×.** Tint as authored (ivory `#AAAEA3` reads slightly green-grey: warm it to `#D8CDB4`). **Five instances** per cast along the crack's arms at uneven angles (random within five 72° sectors, ±20°) and uneven distances 1.8–3.2 m, each spike leaning outward. Spawn at contact +90 ms to +170 ms, nearest first. Spikes hold 0.5 s and sink by +1.0 s. Where a foe stands within 0.6 m of a chosen spot, put the spike under that foe. |
| **Impact on foes** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Stone_01.prefab` (256×256, native 0.7 m). **Keep:** both emitters. **Scale 1.0×.** Tint `#CFC1A4`. One per foe at the feet at contact. 0.4 s. Cap 10. |
| **Aftershock mastery** | Replay the bone spikes only (three instances, new spots). Do not stamp a second crack. |

**Why it reads in a crowd:** the dark crack is under the foes and survives any pile of bodies; the ivory spikes
stand taller than a skeleton and arrive on their own beat. Nothing here is brighter than ivory.

**Runners-up:** (a) `Assets/Gravemarch/FX/Sigil/FX_Sigil_mace_ring.prefab`: the organic `T_GraveCrack` crater
with dust, with its white ring emitter disabled; smaller (512×512, 3.7 m), so it only works as a tight crater.
(b) `Assets/Gravemarch/FX/Step8/FX_Step8_t_quake_ring_fallback.prefab`: a bone-coloured crater with a raised
dust rim; only 256×256, so native size only (about 1.2 m).

---

## 8. Red Harvest (Blood) — one 360° spin, reach 3.5 m, contact at cast start (`BodySpin`), fires every 12 kills

**Read:** a dark double spiral of blade trail whips around him once, wine at the edge and near-black behind it.
The only shape that wraps the hero. It fires often, so it is the darkest and shortest of the big effects.

| Layer | Spec |
|---|---|
| **Primary (spiral)** | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 7.prefab`. Mesh slash, no main texture (native max 2.96 m; the two loops open to about 3.5 m radius at 0.23 s **at native scale**). **Keep:** root `Sword Slash 7`, `Slash`, `Slashes`. **Disable:** `Sparks`, `Distortion(Delete for Mobile)`. **Scale 1.0×** (already covers the reach). Tint: edge `#8A2A40`, body `#4A1022`, backing `#12080C`. The stock gradients hold red (`#924045`) and a magenta-red (`#AF194D`): replace both, nothing may stay above 45% saturation toward pink. Centred on the hero at sword height (1.1 m), spin direction and start angle matched to `BodySpin`, playback speed fitted so the trail's head stays on the blade tip for the 0.35 s spin. Gone by 0.5 s. The inner 0.8 m around the hero stays empty. |
| **Impact on foes** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Explosion_Body_Bloody_01.prefab` (mesh spatter; visible about 1 m). **Keep:** root `FX_Explosion_Body_Bloody_01`, `FX_Explosion_Body_Blood_01`. **Disable:** `FX_Explosion_Body_Body_Fire_01`, `FX_Explosion_Body_Chunk_01`. **Scale 0.6×**, life cut to 0.35 s. Tint `#5A1426` (stock `#720E0F` is too red), no emission. One per foe as the blade passes it (delay = that foe's angle around the spin × 0.35 s). Cap 8 per cast. |
| **Ground** | None. Every-12-kills effects must not leave anything behind. |

**Why it reads in a crowd:** it is the only effect that circles the hero, and it is dark with a thin wine edge,
so it shows up against pale skeletons without adding light. The spatter moving around the circle shows the
spin direction.

**Runners-up:** (a) `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 6.prefab`: two clean crescents
that stack and rise; cleaner, but only about 1.7 m radius, so 1.5× still leaves it short of the reach, and its
stock pink (`#D8327C`) must go. (b) `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 3.prefab`: a single
thin 300° trail, retinted from orange to wine; the lightest option if Harvest feels too loud at this fire rate.

---

## 9. Marshal's Cleave — wide swing on every 3rd basic attack, contact +433 ms (`w_gs_a`)

**Read:** one broad, heavy crescent of steel, wider and slower than a basic swing, thick at the middle and
tapering to points. The only smooth, clean-edged arc (Rime's is spiked, Flurry's are hairlines, Harvest's is a
spiral). No Domain colour: it is the sword itself.

| Layer | Spec |
|---|---|
| **Primary** | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Slash Blue.prefab` (256×256 gradient mask on a mesh; native visible radius about 3.3 m, the `Slash` child is already scaled 1.63 in the prefab). **Keep:** `Slash`, `Core`, `Sparks`. **Disable:** `SmokeDark`. **Scale 1.0×, never higher** (256 px mask). Tint: core `#FFF4DC`, body `#C9D2D6`, outer edge `#D9A441`, fading tail `#4A4034`; `Sparks` `#FFE2A0`. `Slash` particle life cut from 5 s to 0.3 s. Placed at the hero at chest height (1.3 m), arc angle clipped to the real swing angle of the greatsword cleave (if the lane's form is the 360° turn, let it run the full turn; do not close it into a ring: leave a 40° gap at the start). Contact −120 ms to contact +180 ms. |
| **Impact on foes** | `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_spark.prefab` (256×256, native 0.4 m). **Keep:** `fin_flash`, `fin_sparks`. **Scale 1.5×** (0.6 m, the cap). Tint flash `#FFF4DC`, sparks `#D9A441`. One per foe at contact. 0.2 s. |
| **Ground (Shockwave or Verdict mastery only)** | `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_gs_push.prefab` (512×512, native 1.15 m). **Keep:** `dust`, `streaks`. **Scale 1.0×**, six to eight instances spread along the blast's front edge and thrown outward, not one scaled copy. Tint `#8F8672`. 0.3 s. |

**Why it reads in a crowd:** it is big at native size, so it needs no scaling, and the gold outer edge keeps the
steel from going grey against the ground. It happens every third swing, so it stays under the skills in
brightness.

**Runners-up:** (a) `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 5.prefab`: a thick bronze-and-black
arc, about 150°; heavier and darker; disable its orange ground stroke and debris (256×256, native only). (b)
`Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 10.prefab`: a pale gold near-full arc; disable its pink
end flare.

---

## Duplicate table

Every prefab used, and the one skill that uses it. 27 prefabs, 27 different paths. Runners-up (18 more) are
also all different from each other and from the picks.

| Prefab | Skill | Layer |
|---|---|---|
| Hovl `Sword Slash 13` | Rime Sweep | primary |
| Hewn `FX_Hewn_frost_hit` | Rime Sweep | foes |
| Sigil `FX_Sigil_gs_dust_wave` | Rime Sweep | wake (mastery) |
| ParticleFX `FX_ShardIce_Shooting_01` | Shatterblow | primary |
| Hovl `Sword Slash 8` | Shatterblow | blade |
| Brushwork `FX_Brushwork_frost_hit` | Shatterblow | foes |
| ParticleFX `FX_ShardIce_Explosion_01` | Shatterblow | frozen shatter |
| Sigil `FX_Sigil_swing_sword_thrust` | Marking Thrust | primary |
| Step8 `FX_Step8_t_mark_prick_prick5` | Marking Thrust | tip |
| Hewn `FX_Hewn_curse_hit` | Marking Thrust | foes |
| Hovl `Spikes attack` | Headsman's Leap | primary |
| Toolkit `Purple Impact` | Headsman's Leap | foes |
| ParticleFX `FX_MagicBlast_02` | Headsman's Leap | ground (optional) |
| Hovl `Sword Slash 11` | Rending Flurry | primary (two instances) |
| Sigil `FX_Sigil_hit_sword_crit` | Rending Flurry | foes |
| Sigil `FX_Sigil_gate_open` | Bonebreaker | primary |
| Rivals `FX_Sparks_01` | Bonebreaker | boot |
| Sigil `FX_Sigil_bone_chips` | Bonebreaker | foes |
| ParticleFX `FX_GroundCrack_Blast_01` | Grave Quake | ground crack |
| ParticleFX `FX_ShardRock_Explosion_01` | Grave Quake | blade plant |
| Sigil `FX_Sigil_bone_burst_t3` | Grave Quake | bone spikes (five instances) |
| ParticleFX `FX_Impact_Stone_01` | Grave Quake | foes |
| Hovl `Sword Slash 7` | Red Harvest | primary |
| ParticleFX `FX_Explosion_Body_Bloody_01` | Red Harvest | foes |
| Toolkit `Slash Blue` | Marshal's Cleave | primary |
| Sigil `FX_Sigil_hit_spark` | Marshal's Cleave | foes |
| Sigil `FX_Sigil_hit_gs_push` | Marshal's Cleave | ground (mastery) |

Notes for the check:
- Three different files are named `FX_Sparks_01` (Rivals, Dungeon Realms, ParticleFX). Only the Rivals one is used.
- `Sword Slash 7` is also the source of `FX_Step8_t_rime_arc_fallback`. That Step8 prefab must not be on any cast.
- The generic hit flash, the old disc/band layers and every `GroundCracks` helper call on Leap and Cleave are
  removed from these nine casts. Only Grave Quake cracks the ground.
- Check by asset GUID, not by name, as the previous pass did.

## Global rules for Codex

1. **Scale.** Native scale by default. Never above 1.5× a prefab's native size, and only up to the per-layer cap
   written above. Anything with a 256 px texture stays at or below native (the one exception is the 0.4 m
   `FX_Sigil_hit_spark` at 1.5×). When a layer needs to cover more ground, spawn more instances or raise the
   particle count; never scale one sprite.
2. **No single additive sprite larger than 1.5 m on screen.** Every child listed under "Disable" as a flash,
   flare, glow, shockwave or distortion stays off.
3. **Brightness.** One hot core per skill, at contact, for at most 80 ms, emission no higher than 2.0. Everything
   else at 1.0 or below. In a player-build screenshot at the peak frame, the effect must show its tint: no area
   wider than 0.3 m may be clipped to white, and bloom from the effect must not reach the screen edge.
4. **No rings, discs, bands, arrows, chevrons, rune circles or glyphs.** If a kept child turns out to draw one
   (check each in the preview scene), disable it and report it. No effect may close a full circle.
5. **Colour.** Frost `#4A90C4`/`#CFEFFF`. Hex violet `#7B4FD6`/`#2A1B52`, never pink. Blood dark wine
   `#6B1A2E`/`#4A1022`, never brighter or redder than `#8A2A40`. Bone ivory `#D8CDB4`/`#B9AD92`. Cleave steel
   `#C9D2D6` with gold `#D9A441`. No red and no magenta anywhere: check every gradient and every sub-emitter,
   not only the main colour. Nothing desaturated to grey.
6. **Timing.** Impact layers spawn on the gameplay contact frame from `current_casts.tsv` (same frame as the
   damage), never on cast start. Swing layers start before contact as written so their brightest frame is the
   contact frame. Flurry has two contacts and two cuts.
7. **Placement.** Slash layers are parented to the hero and aligned to the real swing plane and direction; tip
   and boot layers sit on the real blade tip or foot bone at contact. Ground layers are placed on the ground at
   the real impact point, not at the hero's feet.
8. **Never cover the hero.** Nothing opaque within 0.8 m of the hero's centre. Burst layers are centred on the
   impact point in front of him.
9. **Play once, clean up.** Turn looping off on every used emitter. Each layer's last particle is gone by the
   lifetime written above. Only Grave Quake's crack and Rime Wake outlast 1 s.
10. **Crowd caps.** Per-foe layers cap at 10 per cast (8 for Harvest), nearest first.
11. **One prefab, one skill.** Don't reuse any listed prefab on another cast, layer or fallback. If one fails,
    use that skill's runner-up and say so.
12. **Proof.** For each skill: player-build shots at the high battle camera at contact +0, +50, +150 and +300 ms,
    alone and in a crowd of 15, next to the rejected `current_<skill>.png`. Then one sheet with all nine peaks
    side by side: the nine silhouettes must be told apart with the colour removed (check it in greyscale).

## Questions for the owner

1. **Marshal's Cleave colour.** White steel with a gold edge (as written), or should the Cleave arc take the
   colour of the socketed runes, like the weapon glow?
2. **Grave Quake's second beat.** Bone spikes breaking out along the crack (as written), or the crack alone with
   only stone kicked up?
3. **Red Harvest.** A dark double spiral that wraps the hero (as written), or should it be a lighter single
   trail because it fires every 12 kills?


## Owner answers (2026-11-30)
1. Cleave: white steel with a gold edge. 2. Grave Quake: bone spikes along the crack. 3. Red Harvest: dark wine double spiral. Owner: "build it".

## Owner verdict (2026-11-30)
Built in the sandbox (lane commit c8df52a). The owner: "yes this is perfect !"
