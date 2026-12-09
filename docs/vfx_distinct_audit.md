# Gravemarch distinct skill effects audit

2026-12-07 · Unity 6000.6.5f1 · URP · Knight, Sorcerer, shared skills, enemies and bosses

## 2026-12-07 owner review rebuild

The acceptance criterion is a distinct **rendered look per skill**. A skill can keep its own base layers, and different skills can use the same owned prefab when their shape, palette, timing and layering make them read differently. The tables below this section record the earlier path-collision audit.

The active bindings are listed here by effect key and owned source prefab stem. Knight catalogue installation prepares role-specific variants and material copies under `Assets/Gravemarch/FX/Knight/PathRebuild/`. The installed catalogue records those variant paths and GUIDs. Every enabled renderer on these variants is checked for an owned texture on its rendered material. Installation logs the count with `[Knight FX texture check]` and names the key and layer if the check fails. The variant allow-lists also exclude the original trail materials, light effects, distortion and unused emitters. Synty copies retain their shader and render state. Ice and rock copies use the owned Hovl `Ice4.png` and `Stone1_Albedo.png` with the Synty shader's albedo input. The bone copies use the textured URP bone shader with the owned `T_Noise` and the base bone meshes.

| # | Skill and rendered beat | Key and owned prefab source |
| --- | --- | --- |
| 1 | Sundering Blow. Upright steel wave, gold lip, dirt wake and hit sparks. The existing wave reach and Verdict fan remain in use. | `cleave.b.wave` → Hovl `Slash wave` (1d), `cleave.b.wake` → Sigil `gs_dust_wave`, `cleave.b.contact` → Hovl `Sword Slash 3`. Weapon contact layers use Hovl `Sword Slash 1` and Toolkit `Blue Impact`. |
| 2 | Blood Tide. Dark-blood slashes spiral toward the hero before contact and again on the spin. Drops travel inward on both beats, including casts on an empty field. | `harvest.a.drag` → Hovl `Sword Slash 10` root mesh, `harvest.a.drops` → Sigil `hit_axe_blood`, `harvest.foe` → Synty `FX_Explosion_Body_Bloody_01` textured drops. |
| 3 | Flying Blades. Steel crescents spin outward, shed short streaks and fade at the endpoint in sparks. Homecoming's existing return hit logic still runs. | `harvest.b.blade` → Hovl `Sword Slash 12`, `harvest.b.trail` → Sigil `sword_thrust`, `harvest.b.spark` → Hovl `Sword Slash 3`. |
| 4 | Rime Wake. Staggered pale frost arcs trace the sweep. The fragment emitter that produced gold flecks is absent from the cast. | `rimesweep.ground` → Hovl `Sword Slash 10` slash layer. |
| 5 | Avalanche. Five large rolling bursts, with textured rock in alternating bursts. Authored frozen contacts still get their own shard bursts. | `shatterblow.b.spray` → Synty `FX_ShardIce_Explosion_01`, `shatterblow.b.rock` → Synty `FX_ShardRock_Explosion_01`, `shatterblow.b.powder` → Synty `FX_Explosion_01` textured root billboard (5a). `shatterblow.blade` → Hovl `Sword Slash 8`, `shatterblow.primary` / `shatterblow.frozen` → Synty `FX_ShardIce_Shooting_01` / `FX_ShardIce_Explosion_01`. |
| 6 | Frost Road. Five terrain-seated tiles lay a roughly 1.2 m wide strip of blue ice with white fracture ridges to the full 8 m mark. Continuous UVs join the tiles as they arrive. Glints alternate along the edges, and cold spray marks the tip at 0.24 s. The completed strip holds for at least 1 s before fading, or 3 s with Cold Trail. | `rimestomp.b.road` → Sigil `crack` container with mesh tiles using Synty `IceWall_01 copy.png`, `rimestomp.b.trail` → Sigil `hit_spark` flash, `rimestomp.spray` → Synty `FX_Impact_Water_01` droplets. |
| 7 | Marking Thrust base. A blade-height burst extends 4 m in 0.055 s. A broad brass edge and a narrower steel-white spine taper together over 0.30 s. A brass pierce star and short forward spray of steel sparks mark full extension. Each foe hit receives a brass mark flash at 1.20× the previous scale. | `markingthrust.primary` → Sigil `sword_thrust` using two layers of `T_Streak` in the additive Sprite shader. `markingthrust.tip` → Hovl `Prick 5` Glow and Sparks with their owned mask and shader. `markingthrust.foe` → Sigil `sword_thrust` brass streak and tip. |
| 8 | Black Lane. The thrust brands roughly 6 m of ground with seven terrain-seated scorch sections. A brass seam, low translucent soot flames and sparse cinders linger for 4 s. | `markingthrust.b.soot` → Sigil `spawn_rift` char, glow, licks and embers. The Path cast has retired the Hovl teardrop and floating `markingthrust.b.core` streak. |
| 9 | Final Stroke. An upright steel and soot slash with a brass edge falls over 0.12 s, 1.2 m ahead of the hero. Its roughly 2.6 m visible height tilts toward Camera C. It holds for 0.48 s after landing and fades over 0.19 s. A low crack and dust land with the half-size gold shard burst. | `headsmansleap.a.cut` → Hovl `Sword Slash 5` root with Hovl `Slash3.png`, `headsmansleap.primary` → Hovl `Spikes attack`, `gravequake.ground` → Synty `FX_GroundCrack_Blast_01` crack, `cleave.b.wake` → Sigil `gs_dust_wave`, `headsmansleap.foe` → Toolkit `Fire Impact` sparks. |
| 10 | Long Leap. The forward landing keeps its broken dust ring. The flight streak is retired. | `headsmansleap.b.dust` → Sigil `gs_dust_wave`. |
| 11 | Dooming Blow base. Heavy gold contact flash and a held glyph above the foe. | `doomingblow.blade` → Hovl `Sword Slash 5`, `doomingblow.star` → Toolkit `Fire Impact`, `doomingblow.strand` → Sigil `regent_hexed`. Retired `doomingblow.feet`. |
| 12 | Spreading Doom. Gold tether and travelling streak from the falling foe, with a flash at the receiver and held gold Sigil. | `doomingblow.a.mark` → Sigil `missile_hex`, `doomingblow.spread` → Sigil `sword_thrust`, `doomingblow.star` → Toolkit `Fire Impact`. |
| 13 | Death Sentence. A roughly 4.25 m vertical steel cut with a gold edge falls onto the target and ends in a heavy local impact. The strike plays at the mark and on detonation. | `doomingblow.b.mark` → Sigil `hex_cast`, `doomingblow.b.cut` → Hovl `Sword Slash 5` root mesh, `doomingblow.b.end` → Toolkit `Fire Impact` mark and sparks. |
| 14 | Planted Circle. The ground mark plants at the hero's feet at the skill's normal radius, with worn brass segments and two rows of small diamond glyphs. Four unevenly spaced obelisks rise to 1.5 m over 0.15 s, each with a translucent brass light rising about 1 m from its foot. They hold through the zone's life and sink over 0.2 s. Two Circles retains the old markers with the old zone. | `gravecircle.b.rim` → Step 8 `FX_Sigil_Step8_zone_hex_t3_original` (14a), `gravecircle.b.stakes` → Synty `SM_Env_Dwarf_Obelisk_01` (14c), `gravecircle.b.rise` → Synty `FX_Heal_02` root cylinder (14g). |
| 15 | Bloodlust. Dark-blood streaks rise on opening and on kills. Kills in the same frame share one flare. | `warcry.a.flame` → Toolkit `Fire Muzzle Flash` (cone and sparks), with the shape debug keyword disabled and the dark-blood tint applied in the normal shader pass. |
| 16 | Commanding Roar. Low steel-gold shockwaves fan forward, with short dust bursts along the forward ground arc. | `warcry.b.mouth` / `warcry.b.streaks` → Hovl `Slash wave` flattened, `warcry.b.dust` → Sigil `gs_dust_wave`. |
| 17 | Grave Quake and Aftershock. Ground fracture and bone teeth, with dust at contacts. | `gravequake.ground` → Synty `FX_GroundCrack_Blast_01` crack, `gravequake.spikes` → Step 8 `FX_Sigil_Step8_bone_burst_t3_original`, `gravequake.foe` → Synty `FX_Impact_Stone_01` dust. Retired `gravequake.primary`; clods and crumbs are disabled. |
| 18 | Bone Garden. Each of the four sites raises the base skill's textured bone meshes above its fracture and holds them in place. | `gravequake.b.spikes` → Step 8 `FX_Sigil_Step8_bone_burst_t3_original`, `gravequake.b.fall` → Step 8 `FX_Sigil_Step8_bone_chips_original`, `gravequake.ground` → Synty `FX_GroundCrack_Blast_01`. |
| 19 | Second Ward. One shield per charge orbits outward at chest height, 1.1 m from the hero. The shield tilts up 45° at rest and leans farther up as needed for the camera to see the face. Two shields sit opposite each other. Third Ward spaces three shields 120° apart. Each shield drops in over 0.15 s with landing sparks at 0.4 scale. The shield nearest the blow flashes, sheds sparks and tumbles out over 0.2 s. | `bulwark.a.plate` → Synty `SM_Wep_Shield_06` (19c) at 1.6× prefab scale with its shipped material and a faint textured additive steel rim. `bulwark.break` supplies the sparks. The last plate leaves the small `ward_iron_end` floor pulse at its landing spot. |
| + | War Cry base. Six pale-steel slash arcs expand in a low, broken ring around the hero. Additive texture streaks and a separate dust ring leave the hero visible. | `warcry.base.arc` → Hovl `Trail71.png` on expanding arc meshes, `warcry.foe` → Sigil `gs_dust_wave` in a dedicated pool variant for the dust ring. |

### Marking Thrust base follow-up to the 09:20 Camera C playtest

- The empty-field and standing-skeleton stills at `Logs/forkplaytest/20261208_092023` showed a thin streak late in its fade. The Base burst seats its broad end at weapon contact, with an approximately 0.55 m visible width targeted near the base. The steel spine overlaps the translucent brass edge at blade height. The point and sparks stay forward of the hero.
- The Base tip reuses the Prick 5 `Glow1.png` texture on two crossed, camera-facing rays. The star and sparks start at 0.055 s. The Base Fork Play still now lands at 0.115 s after contact, inside the full-extension hold in both crowd modes. Black Lane retains its existing shared streak and foe flash settings.
- Unity's bundled Roslyn compiled `Assembly-CSharp` and `Assembly-CSharp-Editor` from copies of the `Library/Bee/artifacts/1900b0aE.dag` responses. All four commands exited 0 with zero errors. Runtime and Editor warning counts were 117 and 113 with `GM_SANDBOX` off, and 116 and 113 with it on.
- Fresh Camera C stills and shader playback remain unverified. This pass used source and prefab inspection and Roslyn.

### Follow-up to V5 Camera C playtest

- The 09:05 stills in `Logs/forkplaytest/20261208_090515` show Planted Circle centred on a gravestone and the Second Ward shields nearly edge-on. Fork Play now uses the same hero-centred cast origin as the base circle. Planted Circle still stays at that spot until replanted.
- The installed Planted Circle materials and catalogue generator use a segmented brass rim mask with the existing erosion noise. Symmetric diamond glyphs replace the pointed runes. The rim targets roughly 75% of the base circle's apparent brightness. The four obelisks and the rising brass cylinders retain their shipped Synty materials.
- Second Ward adds the grain-textured steel glint as a separate additive material on Shield 06. The charge drop-in and spent-shield tumble use the same timing and cues as V5.
- Unity's bundled Roslyn compiled `Assembly-CSharp` and `Assembly-CSharp-Editor` from copies of the `Library/Bee/artifacts/1900b0aE.dag` responses. All four commands exited 0 with zero errors. Runtime and Editor warning counts were 117 and 113 with `GM_SANDBOX` off, and 116 and 113 with it on.
- Camera C playback, the apparent brightness target and shader rendering remain to be verified in Unity.

### Follow-up to the 22:38 fork playtest

- Reviewed the standing-skeleton Camera C stills at `Logs/forkplaytest/20261207_223837`. Planted Circle's old HDR rim and seven Hovl trails produced the bright halo. Its Path-specific material now limits opacity and erodes the thin rim with the owned noise texture. The Step 8 rune rows remain, and the two masks with outward points are disabled. The base-size rim remains easy to distinguish by the four physical markers. The zone keeps its tick pulse and plays its ground fade after the stakes sink.
- The candidate sheet shows red accents on Shield 07 and Shield 08. Shield 06 supplies the brass-and-iron shape with its shipped Synty shader and texture. The obelisks and the rising light also retain their shipped Synty materials. The light uses a brass particle colour and low alpha on the existing cylinder, with the heal symbol and sparkles disabled.
- Fork Play Test grants both Second Ward charges and waits for both plates to settle before the still in each crowd mode. Fork Review uses the same held setup before the scripted soak, then captures the falling plate and the surviving plate. Planted Circle's action still is timed at 0.30 s, after the markers finish rising.
- The static asset audit resolved the three retained rim renderers and the shipped textures for the obelisk, cylinder and shield. Roslyn compiled `Assembly-CSharp` and `Assembly-CSharp-Editor` from the `1900b0aE.dag` Bee responses with `GM_SANDBOX` off and on. All four compiles returned exit 0 with zero errors. Runtime warning counts matched baseline at 117 and 116. Editor warning counts matched baseline at 113 in both modes.
- Fresh Camera C renders and URP playback of these changes remain pending. Unity and player build commands were outside this pass.

### Follow-up to the 22:24 fork playtest

- The V3 run at `Logs/forkplaytest/20261207_222410` finished with `failed=0`. Its Camera C stills showed the gold burst after the 0.28 s Final Stroke expired, a narrow rift mask for Frost Road, and a cream forward fan for base War Cry. This pass targets those three effects. Marking Thrust base, Black Lane, Long Leap, Bloodlust and Commanding Roar keep their V3 cast art.
- Static checks resolved each edited prefab's enabled renderer, installed material, URP sprite shader and owned texture, and matched the texture and material settings to the catalogue generator. The review stills now target Final Stroke at 0.24 s and 0.59 s, Frost Road at 0.30 s and 1.17 s, and base War Cry at 0.24 s and 0.43 s. The existing playtest still at 0.30 s falls inside each revised effect's configured visible window.
- Roslyn compiled `Assembly-CSharp` and `Assembly-CSharp-Editor` from `Library/Bee/artifacts/1900b0aE.dag` with `GM_SANDBOX` off and on. All four compiles returned exit 0 with zero errors. Runtime warning counts were 117 and 116. Editor warning counts were 113 in both modes.
- Fresh Camera C stills and shader playback in the empty field and with standing skeletons remain unverified. Unity and player build commands were outside this pass.

### Follow-up to the 22:04 fork playtest

- The supplied V2 player run finished with `failed=0`. The shots at `Logs/forkplaytest/20261207_220450` are the before reference for this pass.
- Static checks resolved the 10 scoped variant bindings, 16 enabled renderers, their material and texture references, and the four updated review cues. Named particle lookups matched the enabled child names. Final Stroke resolves the renamed prefab root by component. The installed variants and the catalogue generator use the same source prefabs and retained layers.
- Roslyn compiled the runtime and Editor assemblies from the Bee responses in `Library/Bee/artifacts/1900b0aE.dag`, with and without `GM_SANDBOX`. All four invocations exited 0 with zero errors. Runtime warning counts were 101 and 100. Editor warning counts were 111 in both modes.
- Camera C playback in the empty field and against standing skeletons remains the visual check for this pass.

### Follow-up to the 21:43 fork playtest

- The empty-field and standing-skeleton run logged 123 `PathLayer` exceptions and 10 failed casts. Pooled instances rename their root to the variant asset name. Root layers now resolve by component, child layers resolve by their authored names, and a missing or disabled renderer logs one warning per prefab and layer. Each call skips the missing layer and continues the rest of the effect.
- The static hierarchy audit resolved 46 lookup bindings, covering 37 unique prefab/layer pairs across 31 installed variants. It followed the variant GUIDs to the source objects, then applied the serialized renderer enabled overrides. The material edits are installed in `PathRebuild` and mirrored in the catalogue generator. The Frost Road mask was inspected directly and matches the irregular fissure artwork.
- All nine edited materials resolve from their installed variants to their existing shaders and owned textures. Roslyn compiled `Assembly-CSharp` and `Assembly-CSharp-Editor` from the Bee responses in `Library/Bee/artifacts/1900b0aE.dag` with `GM_SANDBOX` off and on. All four runs returned exit 0 with zero errors. Runtime warning counts were 117 and 116. Editor warning counts were 113 in both modes.
- The Death Sentence Fork Review cue starts at the second descending cut to capture the detonation after the new opening strike. Fresh playback and camera stills remain pending.

### Initial rebuild validation

- Static prefab/material check resolved 55 bindings and 99 retained renderers against the owned source YAML, including the texture assignments the variant preparation adds. Ten effective shaders have URP targets or passes. The Toolkit variants use its URP-capable SRP Batch shader.
- The Fork Review cues now use `warcry.a.flame` and `gravecircle.b.rim`. The `-forkplaytest` list iterates skill IDs and sides from `Forks.Defs`.
- Roslyn compiled the Bee `Assembly-CSharp` and `Assembly-CSharp-Editor` responses with zero errors in each of the two symbol configurations, with and without `GM_SANDBOX`.
- Unity was left closed. Variant generation, shader import and camera C playback therefore await the next Unity session. The source YAML audit is separate from the installation-time renderer log.

## Previous audit

The first pass found **14 Knight A collisions by prefab path** and **one inherited-layer A collision**. The B audit found **9 collisions in fork effects** and **20 additional prefab reuses in inherited layers across both forks**. The first pass made 27 prefab replacements and removed or masked the extra inherited layers. Camera C review of `Logs/forkreview/20261207_164154` prompted a second pass that restores six player bindings and moves their six competing users. The last Camera C pass addresses the lead's review of `Logs/forkreview/20261207_172145`.

## What was checked

- Indexed 71 original Knight catalogue keys, 83 current Knight keys, 74 Sorcerer prefab keys, 202 serialized shared library keys, and 9 directly bound enemy variant effects. Resolved prefab paths through the YAML GUIDs and matched runtime use in the skill, weapon, zone, spawn and boss handlers. `FxPool.Remap` is empty. Its tier selection can resolve an evolution, then tier 3 or tier 2, then the base key.
- Read the Gravemarch hub and Skill VFX Design in the game development wiki and reviewed the supplied camera C frame 2 stills, with Dooming Blow B as a comparison. The cast map distinguishes skill effects from ordinary weapon actions and enemy status effects around the cast.
- Compared the current serialized `GMCoreLibrary` with `GMCoreBuild.FxAndIcons` and `GMStep8Fx.Bind`. The latter two have staged writes. The Core fallback keys in the inverse table document the initial write. The matching Sigil or Step 8 mapping takes precedence when its registration runs.
- Checked the replacement paths and file names in project source, docs and serialized assets, including GUID references to enemy variant assets. Excluded package demos, historical design proposals and editor-only catalog probes when deciding whether art was already in use. Checked retained emitter names, materials, meshes and shader references against the checked-in assets. Synty references resolve to URP Particles/Unlit and the Synty URP Generic Basic graph. Hovl mesh and mask graphs and the retained All In 1 effects use their existing shader assets. No material or shader assets were edited.
- The generic contact exception covers `hit_puff`, `hit_spark`, `hit_spark_lordly`, `spark`, `bonebreaker.boot`, `bleed_drip`, `bloodstones.drip` and the small metal contact sparks on `shards.splinters` / `shieldBlockFx`. These are brief, local feedback for a hit or Bleed. Persistent marks, projectiles, large plumes, full blood fans and spawn effects count toward collisions.

## A collisions involving the Knight

These are the original collisions. The six restored Knight bindings now own their effects in the live catalogues. Their competing users and replacement layers are listed in the second ledger.

| Knight role | Other binding | Original prefab | Use |
| --- | --- | --- | --- |
| `markingthrust.primary` | `swing_sword_thrust` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_swing_sword_thrust_original.prefab` | Weapon heavy thrust |
| `rendingflurry.foe` | `hit_sword_crit` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_hit_sword_crit_original.prefab` | Sword critical finishing stroke |
| `bonebreaker.primary` | `gate_open` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_gate_open_original.prefab` | Gate opening burst |
| `bonebreaker.foe` | `bone_chips` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bone_chips_original.prefab` | Grave Spikes fallback impact |
| `gravequake.ground` | `slam` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_GroundCrack_Blast_01.prefab` | Enemy and boss slams |
| `gravequake.primary` | `sentinelShardsFx` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardRock_Explosion_01.prefab` | Sentinel wake |
| `gravequake.foe` | `sentinelDustFx` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Stone_01.prefab` | Sentinel wake |
| `gravequake.spikes` | `bone_burst_t3` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bone_burst_t3_original.prefab` | Tier-3 Grave Spikes fallback |
| `markingthrust.b.soot` | `altar_pact_due` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_altar_pact_due.prefab` | Due altar |
| `headsmansleap.b.dust` | `spawn_grave_fast` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_spawn_grave_fast.prefab` | Fast grave spawn |
| `rendingflurry.a.spatter` | `hit_axe_blood` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_axe_blood.prefab` | Axe weapon impact |
| `gravecircle.a.pulse` | `chest_fade` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_chest_fade.prefab` | Chest fade |
| `gravecircle.b.columns` | `spawn_rift_fast` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_spawn_rift_fast.prefab` | Fast demon spawn |
| `bulwark.break` | `burst_iron` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_burst_iron.prefab` | Iron Oath Sigil and generic Iron burst |
| `rimestomp.b.trail` | `shatterblow.frozen` | `Assets/Gravemarch/FX/Knight/StompIce.prefab` | Shared ice chips through the StompIce prefab variant |

## B collisions in fork effects

These rows record the original overlaps. Avalanche, Frost Road and Bone Garden have the final sources listed in the second ledger.

| New key | Original key | Original prefab | What repeated |
| --- | --- | --- | --- |
| `rimesweep.a.crystals` | `rimesweep.foe` | `Assets/Gravemarch/FX/Hewn/FX_Hewn_frost_hit.prefab` | Frost Wake used the base contact mesh as its persistent fringe. |
| `rimesweep.b.crescent` | `rimesweep.primary` | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 13.prefab` | Winter Crescent flew the same mesh as the base blade sweep. |
| `shatterblow.b.spray` | `shatterblow.primary` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardIce_Shooting_01.prefab` | Avalanche repeated the base ice row in the chain. |
| `rimestomp.b.road` | `rimestomp.tongue` | `Assets/Synty/PolygonGeneric/Prefabs/FX/FX_Waterfall_Foam_01.prefab` | Frost Road tiled the base foam. |
| `doomingblow.a.mark` | `doomingblow.a.mark` | `Assets/Gravemarch/FX/Step8/FX_Step8_t_doom_hit_primary.prefab` | Spreading Doom and Death Sentence used the same dust emitter. |
| `rendingflurry.a.cut / rendingflurry.b.cut` | `rendingflurry.primary` | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 11.prefab` | Both forks used the base slash for their contact cuts. |
| `gravequake.b.spikes` | `gravequake.spikes` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bone_burst_t3_original.prefab` | Bone Garden paused the same spike prefab as the base and Aftershock. |
| `warcry.b.mouth` | `warcry.mouth` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_CannonShot_01.prefab` | Commanding Roar and Bloodlust drew the same mouth burst. |
| `aegis.b.break` | `aegis.break` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_burst_blood_original.prefab` | Blood Debt and the other sides used the same visible release. |

### Additional B collisions in inherited layers

The keys in this table resolved to the same prefab for both forks before the pass. Their full prefab paths are in the inverse table.

| Skill | Reused keys | Current presentation |
| --- | --- | --- |
| Red Harvest | `harvest.primary`, `harvest.foe` | B uses the wine blade for its opening and projectiles. A keeps its spin and splatter. |
| Shatterblow | `shatterblow.blade`, `shatterblow.foe`, `shatterblow.frozen` | B uses an airborne fan of faceted ice chips at the plant and along the avalanche. |
| Rime Stomp | `rimestomp.boot`, `rimestomp.spray`, `rimestomp.foe` | B lays raised crystal clusters along the road and at its end, with an optional trail of frost glints. |
| Marking Thrust | `markingthrust.primary`, `markingthrust.tip`, `markingthrust.foe` | B shows the advancing soot lane. A keeps the needle, contact and lead-target star. |
| Headsman’s Leap | `headsmansleap.primary`, `headsmansleap.foe` | A uses its upright slash at the selected foe and a contact. B uses its flight streak and landing dust. |
| Dooming Blow | `doomingblow.blade`, `doomingblow.feet` | B shows the accumulating sentence and its detonation. A keeps the feet impact and carries the spreading mark. |
| Bonebreaker | `bonebreaker.primary`, `bonebreaker.foe` | B uses the flying splinters and their dust. The small boot sparks remain generic contact. |
| Grave Quake | `gravequake.ground`, `gravequake.primary`, `gravequake.foe` | B opens directly on the standing garden. A keeps the initial crack and chips for its Aftershock. |

## Sorcerer findings for the lead

| Flag | Sorcerer role | Other key | Prefab | Where it appears |
| --- | --- | --- | --- | --- |
| A | `glacierheart.hit` | `frost_hit` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_frost_hit.prefab` | Rime Lance and Hoarfrost fallback, plus the shared freeze trigger. Glacier uses its short stamp. |
| A | `spikes.hit` | `bone_hit` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_hit.prefab` | Regent Marrow volley on impact and legacy player Marrow Shards. |
| A | `shards.needle` | `missile_bone` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_bone.prefab` | Regent Marrow volley in flight. |
| A | `glyph.splinters` | `coffinSplintersFx` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Wood_01.prefab` | Coffin Rise. |
| A | `charnelskull.bounce` | `halberdTipFx` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Dirt_01.prefab` | Halberd Reach. |
| A | `redtide.skid` | `hasteTrailFx` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Trail_Dust_01.prefab` | Bell Toll speed trail. |
| Generic | `shards.splinters` | `shieldBlockFx` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Metal_01.prefab` | Small metal contact sparks. Generic exception. |

- `curse_hit` is also shared by the Regent’s Witchbolt and the legacy Witchmark/Hex projectile contact. The dedicated Sorcerer `witchmark.hit` and `witchmark.chip` use other prefabs. `frost_hit`, `frozen_snap`, `frozen_crust` and `curse_mark` can also be started by status handling in `Enemy.cs`. These are status or fallback bindings. The Knight’s Doom spread and Black Lane now use their dedicated effects for new applications.
- `spikes.row` / `bone_burst` serve the same Grave Spikes skill in different routes. The Bolt Step 8 aliases likewise serve one skill. `k_ice_hit` and `k_ice_proj` are table entries for the prior kit. `charnelskull.break` also aliases `urn_break`, an urn preview key, so a future urn gameplay hook would share the Skull’s shatter.
- The shared Sorcerer and legacy Bulwark/Grave Circle paths still use the library Iron and Hex bursts where their mastery or fallback code calls them. The current Knight Bulwark release uses `bulwark.break`, and the current Knight Grave Circle pulse uses `gravecircle.a.pulse`.

## Knight cast map

A fork column lists its own effect keys and names the base layers it still draws. Generic contacts and status rails are listed above or in the inverse map. The original fork-review captures also record ordinary swings around the skill request.

| Skill | Base | Path A | Path B |
| --- | --- | --- | --- |
| Cleave | `cleave.base.slash` on blade arcs, `weapon.hit` for ordinary contacts | `cleave.primary`, `cleave.foe`, `cleave.ground` for Earthshaker | `cleave.b.wave` for Sundering. The weapon swing precedes it. |
| Red Harvest | `harvest.primary`, `harvest.foe` | Base plus `harvest.a.drag`. | `harvest.b.blade` on the opening spin and in flight. |
| Rime Sweep | `rimesweep.primary`, `rimesweep.foe` | `rimesweep.ground` and `rimesweep.a.crystals`. Base slash is masked. | Blade sweep and contact, then `rimesweep.b.crescent`, `rimesweep.b.trail`. |
| Shatterblow | `shatterblow.blade`, `shatterblow.primary`, `shatterblow.foe`, `shatterblow.frozen` | Base opener plus `shatterblow.a.snap` on freeze. | `shatterblow.b.spray` at the slam and along the avalanche. Base slash is masked. |
| Rime Stomp | `rimestomp.boot`, `rimestomp.spray`, `rimestomp.tongue`, `rimestomp.foe` | Base stomp plus `rimestomp.a.pillar`. | `rimestomp.b.road`, `rimestomp.b.trail`. |
| Marking Thrust | `markingthrust.primary`, `markingthrust.tip`, `markingthrust.foe` | Thrust and contact plus `markingthrust.a.star` on the lead target. | `markingthrust.b.soot` along the lane. Base thrust is masked. |
| Headsman’s Leap | `headsmansleap.primary`, `headsmansleap.foe` | `headsmansleap.a.cut` on the selected foe, plus the Leap contact. | `headsmansleap.b.streak`, `headsmansleap.b.dust`. |
| Dooming Blow | `doomingblow.blade`, `doomingblow.star`, `doomingblow.feet`, `doomingblow.strand` | Blade and foot impact, then `doomingblow.a.mark`, `doomingblow.spread`. | `doomingblow.b.mark`, `doomingblow.b.end`. Base blade is masked. |
| Rending Flurry | `rendingflurry.primary`, `rendingflurry.foe` | Dedicated `rendingflurry.a.cut`, `rendingflurry.a.spatter`. | Dedicated `rendingflurry.b.cut`. |
| Grave Circle | `zone_hex`, `zone_hex_t2`, `zone_hex_t3`, `zone_hex_tick`, `zone_hex_end` | Held circle rim plus `gravecircle.a.pulse`. | `gravecircle.b.rim` and `gravecircle.b.columns`. Legacy zone renders are masked. |
| War Cry | `warcry.mouth`, `warcry.air`, `warcry.foe` | Base cry and recurring `warcry.mouth` on kills. | Dedicated `warcry.b.mouth`, `warcry.b.streaks`, `warcry.b.dust`. |
| Bonebreaker | `bonebreaker.primary`, `bonebreaker.boot`, `bonebreaker.foe` | Boot sparks and bone-chip contacts, then `bonebreaker.a.land` mesh chunks where thrown foes land. | `bonebreaker.b.needles`, `bonebreaker.b.dust` and small boot sparks. |
| Grave Quake | `gravequake.ground`, `gravequake.primary`, `gravequake.spikes`, `gravequake.foe` | Initial quake and repeated crack/spike effects for Aftershock. | `gravequake.b.spikes`, `gravequake.b.fall`. |
| Bulwark | `ward_iron`, `ward_iron_end`, `bulwark.break` | Dedicated `bulwark.a.plate` for each held charge and its release. | Held `ward_iron`, then `bulwark.b.shock`. |
| Crimson Aegis | `aegis.shell`, `aegis.break` | Dedicated shell and seep `aegis.a.shell`, `aegis.a.seep`, with the normal release. | Heavy shell tiers and distinct release `aegis.b.shell`, `aegis.b.thickshell`, `aegis.b.break`. |

One-sided inheritance remains where the fork brief explicitly calls for the base action with an additional effect. Examples include the base stomp plus Deep Freeze’s pillars and the base Red Harvest spin plus the inward pull. An ordinary weapon swing and an enemy status effect can also appear in a skill capture.

## Replacement ledger, first pass

| Current effect key | Old prefab | New prefab |
| --- | --- | --- |
| `markingthrust.primary` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_swing_sword_thrust_original.prefab` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_SwordStab_01.prefab` |
| `rendingflurry.foe` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_hit_sword_crit_original.prefab` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_SwordSlash_01.prefab` |
| `bonebreaker.primary` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_gate_open_original.prefab` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Water_Ripple_01.prefab` |
| `bonebreaker.foe` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bone_chips_original.prefab` | `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Dust_Embers_Small_01.prefab` |
| `gravequake.ground` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_GroundCrack_Blast_01.prefab` | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 15.prefab` |
| `gravequake.primary` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardRock_Explosion_01.prefab` | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Explosion Bomb.prefab` |
| `gravequake.spikes` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bone_burst_t3_original.prefab` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Grenade_Explosive_Toss_01.prefab` |
| `gravequake.foe` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Stone_01.prefab` | `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Dust_Large_01.prefab` |
| `rimesweep.a.crystals` | `Assets/Gravemarch/FX/Hewn/FX_Hewn_frost_hit.prefab` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardMagic_Shooting_01.prefab` |
| `rimesweep.b.crescent` | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 13.prefab` | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 2.prefab` |
| `shatterblow.b.spray` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardIce_Shooting_01.prefab` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Steam_02.prefab` |
| `rimestomp.b.road` | `Assets/Synty/PolygonGeneric/Prefabs/FX/FX_Waterfall_Foam_01.prefab` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Steam_01.prefab` |
| `rimestomp.b.trail` | `Assets/Gravemarch/FX/Knight/StompIce.prefab` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_WaterRipple_01.prefab` |
| `markingthrust.b.soot` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_altar_pact_due.prefab` | `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_hex_cast.prefab` |
| `headsmansleap.b.dust` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_spawn_grave_fast.prefab` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Smoke_Trail_Large_01.prefab` |
| `doomingblow.a.mark` | `Assets/Gravemarch/FX/Step8/FX_Step8_t_doom_hit_primary.prefab` | `Assets/Gravemarch/FX/Hewn/FX_Hewn_curse_mark.prefab` |
| `rendingflurry.a.cut` | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 11.prefab` | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 14.prefab` |
| `rendingflurry.a.spatter` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_axe_blood.prefab` | `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_burst_blood.prefab` |
| `rendingflurry.b.cut` | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 11.prefab` | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 6.prefab` |
| `gravecircle.a.pulse` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_chest_fade.prefab` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Wind_Soft_01.prefab` |
| `gravecircle.b.columns` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_spawn_rift_fast.prefab` | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Ghost Trail.prefab` |
| `warcry.b.mouth` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_CannonShot_01.prefab` | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Digital Muzzle Flash.prefab` |
| `bonebreaker.b.needles` | `Assets/Synty/PolygonDarkFortress/Prefabs/Props/SM_Prop_Bone_02.prefab` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardVine_Shooting_01.prefab` |
| `gravequake.b.spikes` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bone_burst_t3_original.prefab` | `Assets/Gravemarch/FX/Hewn/FX_Hewn_zone_hex_end.prefab` |
| `bulwark.a.plate` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_ward_iron_t2_original.prefab` | `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_zone_hex_end.prefab` |
| `bulwark.break` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_burst_iron.prefab` | `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Sparks_02.prefab` |
| `aegis.b.break` | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_burst_blood_original.prefab` | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Explosion_Body_01.prefab` |

Camera C tuning also increased the Dooming Blow base wisp and transfer trail, extended and brightened the Marking Thrust A star, strengthened the broken bands of Bulwark A, widened the highlight and hold on Rending Flurry A, and gave the Rime Sweep A wake a standing crystal fringe.

## Replacement ledger, second pass

| Effect key or field | First-pass source | Second-pass source and visible layer |
| --- | --- | --- |
| `gravequake.ground` | Hovl `Sword Slash 15` | Synty `FX_GroundCrack_Blast_01`, textured `FX_GroundCrack_01` layer |
| `gravequake.primary` | Toolkit `Explosion Bomb` | Synty `FX_ShardRock_Explosion_01`, large and small rock layers |
| `gravequake.foe` | Dungeon Realms `FX_Dust_Large_01` | Synty `FX_Impact_Stone_01` |
| `gravequake.spikes` | Synty `FX_Grenade_Explosive_Toss_01` | Step 8 `FX_Sigil_Step8_bone_burst_t3_original`, main and side spikes with crack and clods |
| `gravequake.b.spikes` | Hewn `FX_Hewn_zone_hex_end` | Hewn `FX_Hewn_missile_hex`, `dart` mesh planted in three ivory spikes per cluster and held until collapse |
| `bonebreaker.primary` | Synty `FX_Impact_Water_Ripple_01` | Step 8 `FX_Sigil_Step8_gate_open_original`, low dust and glints |
| `bonebreaker.foe` | Dungeon Realms `FX_Dust_Embers_Small_01` | Step 8 `FX_Sigil_Step8_bone_chips_original` |
| `bonebreaker.b.needles` | Synty `FX_ShardVine_Shooting_01` | Same debris mesh layer, with 20 larger, longer-lived tumbling splinters in a forward fan |
| `shatterblow.b.spray` | Synty `FX_Steam_02` | Hewn `FX_Hewn_zone_hex`, `chips` mesh layer with a frost palette |
| `rimestomp.b.road` | Synty `FX_Steam_01` | `Knight/FrostRoadCrystals`, a Hewn frost prefab variant with clustered `M_SpikeBurstSmall` geometry |
| `rimestomp.b.trail` | Synty `FX_WaterRipple_01` | Synty `FX_Sparkles_Small_01`, low ice-blue glints |
| `rendingflurry.b.cut` | Hovl `Sword Slash 6`, cyan tint over the coloured emission texture | Same slash, with desaturated emission and separate dark blood and steel layers |
| `slam` | Synty `FX_GroundCrack_Blast_01` | Dungeon Realms `FX_Dust_Large_01`, short radial impact burst for enemies and bosses |
| `sentinelShardsFx` | Synty `FX_ShardRock_Explosion_01` | Synty `FX_Grenade_Explosive_Toss_01`, stone debris child |
| `sentinelDustFx` | Synty `FX_Impact_Stone_01` | Dungeon Realms `FX_FallingDust_01`, falling stone dust |
| `gate_open` | Step 8 `FX_Sigil_Step8_gate_open_original` | Synty `FX_Sparkles_Large_01`, a warm burst across the gate opening |
| `bone_chips` | Step 8 `FX_Sigil_Step8_bone_chips_original` | Toolkit `Explosion Bomb`, `Stones` child for the Grave Spikes fallback contact |
| `bone_burst_t3` | Step 8 `FX_Sigil_Step8_bone_burst_t3_original` | Hewn `FX_Hewn_zone_hex_end`, an earth-toned compact stone eruption for the Grave Spikes fallback |

The Bonebreaker B fan and Bone Garden opening remain separate from the restored base effects. The three frost fork layers are a moving chip fan, raised crystal clusters and low glints. Their materials retain the source shaders, with colour overrides applied to the live instances. Hit and first-cast paths, timing and capture keys remain in their existing callers.

## Camera C follow-up

| Effect key | Before | Revised effect |
| --- | --- | --- |
| `bonebreaker.primary` | Step 8 `FX_Sigil_Step8_gate_open_original`, low dust and glints | Previously unused Synty `FX_Grenade_Flash_01`, with its root smoke mesh and sparks in a forward ivory impact. Scale (.43, .50, .59) → (1.05, 1.10, 1.45), lift .86 m, .65–.86 s particles. |
| `bonebreaker.a.land` | Dungeon Realms `FX_Dust_Large_Soft_01`, low three-puff burst | Same source, rising soft ivory dust on landing. Scale .42 → 1.05, lift .86 m, .66–.88 s particles. |
| `bonebreaker.b.needles` | Synty `FX_ShardVine_Shooting_01`, `FX_ShardVine_Debris_02` | Same debris mesh layer. Doubled splinter dimensions, 70° → 90° visual fan, launch offset .16 → .40 m above the existing elevated origin, .68–.92 s particles. |
| `bonebreaker.b.dust` | Synty `FX_Smoke_Black_Large_01`, low smoke | Same source, softer wake at .70 m. Scale .80 → (1.70, 1.05, 1.70), .52 → .72 s. |
| `rendingflurry.primary` | Hovl `Sword Slash 11`, stock layers at scale 1.15 | Same source, isolated textured steel arc at scale (2.24, 1.58, 2.24), raised and held .54 s for each mirrored cut. |
| `rendingflurry.foe` | Synty `FX_SwordSlash_01`, tinted contact sparks | Same `FX_SwordSlash_Sparks_Sideways_01` child, steel palette at the existing .70 scale. |
| `rendingflurry.b.cut` | Hovl `Sword Slash 6`, dark blood and two steel accents at scale 1.15 | Same source, raised dark blood arc and one smaller steel accent, with desaturated emission. Scale (2.10, 1.55, 2.10), accent uses .54× its former local particle size, .62 s. |
| `gravequake.b.spikes` | Hewn `FX_Hewn_missile_hex`, warm gold-brown facets | Same `dart` mesh and material at scale 1. Existing material colour properties give it warm-grey shadows, ivory midtones and pale highlights. |

## Final Camera C fixes

| Effect key | Before | Current effect |
| --- | --- | --- |
| `rendingflurry.primary` | Raised `Sword Slash 11` arc at (2.24, 1.58, 2.24), .54 s | One textured steel edge per cut, with alternating shallow sweep planes. Scale (.98, .52, .98), about 2.45 m radius, .31 s. |
| `rendingflurry.b.cut` | Displaced `Sword Slash 6` at (2.10, 1.55, 2.10), .62 s | The prefab's `Slashes` and `Slashes2` mesh layers form crossing blood-steel cuts centred on the hero. Scale (.94, .63, .94), about 2.35 m radius and 2.94 m on first cast, .34 s. |
| `doomingblow.b.end` | `FX_Explosion_Large_Dark_01` debris with an added ash puff | Synty `FX_Pickup_Death_01`, a brass skull and gold streak burst fixed to the doomed foe's spot. Scale 1× (1.25× first cast), skull width .68 m before the first-cast boost, .64 s burst. Sentence wisps expire at detonation. |
| `cleave.base.slash` | Ordinary `weapon.slash` blade trace | Dedicated Hovl `Sword Slash 4`, retaining its textured `Slash` mesh. Scale .94–1.24 across the swing, .72 in height and .80–1.05 in depth, .29 s. |
| `cleave.b.wave` | `FX_ShardVine_Explosion_01`, main row .61–.86 m | Same moving two-row shard wall with taller, narrow shards and brighter warm steel facets. Main row 1.56–2.42 m, second row .66–1.12 m, with a 6% first-cast height boost. |
| `bonebreaker.a.land` | `FX_Dust_Large_Soft_01`, five soft ivory puffs at 1.05× | Dark Fortress `SM_Prop_Bone_02`, four shaded ivory chunks with ballistic motion. Scale .71–1.01×, .64 s. The A opening uses boot sparks and contact chips. |
| `headsmansleap.b.streak` / `headsmansleap.b.dust` | Review horde had 12 lead targets at 12–16 m | The B review fixture packs up to 28 reachable lead foes at 6.5–10.5 m in a ±27° forward sector. Effect scale and cue keys are unchanged. |

## Camera C review of 174926

The capture log recorded all four expected keys. The changes below are limited to those four looks and the Dooming Blow B follow-through still.

| Key | Visibility issue | Current effect |
| --- | --- | --- |
| `rendingflurry.primary` | Each wind-up emitted one low-opacity edge at 1.16 m. Its .31 s lifetime expired before the next cut. | `Sword Slash 11` emits three staggered steel arcs per base wind-up. Their centres rise from 1.56 to 1.94 m. The mesh footprint is about 3 m, with a .57 s lifetime per arc and 55 ms between launches. |
| `rendingflurry.b.cut` | The blood layer's emission was .20 and both arcs faded early from the 1.23 m cut plane. | `Sword Slash 6` crosses two dark blood mesh cuts on raised opposing planes at 1.67 m. Both carry a brighter desaturated steel edge. They hold for .60 s at roughly a 3 m footprint, including the first-cast boost. |
| `bonebreaker.a.land` | Four narrow scenery bones at .71–1.01× started below the crowd's heads and blended with the surrounding skeletons. | Five shaded `SM_Prop_Bone_02` meshes per landing. They launch from 1.35 m at 1.27–1.67× plus the first-cast boost. The brighter ivory retains the atlas and shading, and the chunks hold their size through .51 s before shrinking away. |
| `doomingblow.b.end` | The pickup fed most of the visible read into a rising skull. The last review still was timed 2.2 s after the detonation. | Dedicated Synty `FX_Fire_Explosion_01` emits a compact gold flash, radial mesh shards and streaks at the doomed foe's position, 1.56 m above the ground. Shards last .54–.64 s. The last follow-through still now samples +.46 s from the same cue. |

## Prefab → effect keys

Paths below are project-relative. Each row gathers the current keys, prior uses, direct enemy asset bindings, optional audition keys and initial Core fallback writes. The selected child renderers still use the parent prefab’s path and GUID.

| Prefab path | Bound keys and prior uses | Finding |
| --- | --- | --- |
| `Assets/Gravemarch/Core/Generated/Prefabs/FX_e_tell_glint.prefab` | Library `e_tell_glint` | — |
| `Assets/Gravemarch/Core/Generated/Prefabs/FX_k_frost_field.prefab` | Library `k_frost_field` | — |
| `Assets/Gravemarch/Core/Generated/Prefabs/FX_k_slash_blood.prefab` | Core generated `k_slash_blood` | — |
| `Assets/Gravemarch/Core/Generated/Prefabs/GM_Arrow.prefab` | Library `arrow` | — |
| `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_burst_blood.prefab` | Knight `rendingflurry.a.spatter` | — |
| `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_curse_hit.prefab` | Sorcerer `witchmark.hit` | — |
| `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_curse_mark.prefab` | Sorcerer `witchfall.mark` | — |
| `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_frost_hit.prefab` | Knight `shatterblow.foe` | — |
| `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_frozen_crust.prefab` | Sorcerer `hoarfrost.tick` | — |
| `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_frozen_snap.prefab` | Sorcerer `hoarfrost.end` | — |
| `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_hex_cast.prefab` | Knight `markingthrust.b.soot` | — |
| `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_lance_cast.prefab` | Knight `rimestomp.foe` | — |
| `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_missile_frost.prefab` | Sorcerer `lance.evolved` | — |
| `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_ward_blood.prefab` | Knight `aegis.a.seep` | — |
| `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_zone_hex_end.prefab` | Knight `bulwark.a.plate` | — |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_burst_blood.prefab` | Sorcerer `bloodray.burst` | — |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_curse_hit.prefab` | Knight `markingthrust.foe` | — |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_curse_mark.prefab` | Knight `doomingblow.a.mark` | — |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_frost_hit.prefab` | Knight `rimesweep.foe` | B fixed |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_frozen_crust.prefab` | Sorcerer `hoarfrost.crust` | — |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_frozen_snap.prefab` | Sorcerer `lance.hit` | — |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_hex_cast.prefab` | Sorcerer `witchmark.cast` | — |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_lance_cast.prefab` | Sorcerer `lance.cast` | — |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_missile_hex.prefab` | Knight `gravequake.b.spikes` | Ivory dart meshes in standing triads |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_missile_frost.prefab` | Sorcerer `lance.spear` | — |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_ward_blood.prefab` | Sorcerer `bloodstones.stone` | — |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_zone_hex.prefab` | Knight `shatterblow.b.spray` | Airborne frost chips |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_zone_hex_end.prefab` | Library `bone_burst_t3` ? Before `gravequake.b.spikes` | Grave Spikes fallback stones and chips |
| `Assets/Gravemarch/FX/Hewn/FX_Hewn_zone_hex_tick.prefab` | Sorcerer `glyph.thorns` | — |
| `Assets/Gravemarch/FX/Knight/CleaveContact.prefab` | Knight `cleave.foe` | — |
| `Assets/Gravemarch/FX/Knight/CleaveWave.prefab` | Knight `cleave.ground` | — |
| `Assets/Gravemarch/FX/Knight/RimeWake.prefab` | Knight `rimesweep.ground` | — |
| `Assets/Gravemarch/FX/Knight/FrostRoadCrystals.prefab` | Knight `rimestomp.b.road` | Hewn frost material with alternate cluster mesh |
| `Assets/Gravemarch/FX/Knight/StompIce.prefab` | Before `rimestomp.b.trail` | A inherited layer fixed |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_altar_awake.prefab` | Library `altar_awake` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_altar_pact.prefab` | Library `altar_pact` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_altar_pact_due.prefab` | Before `markingthrust.b.soot` · Library `altar_pact_due` | A fixed |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_altar_wake.prefab` | Library `altar_wake` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_archer_aim.prefab` | Library `archer_aim` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_archer_aim_cinder.prefab` | Library `archer_aim_cinder` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_arena_wave_cue.prefab` | Library `arena_wave_cue` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_bleed_drip.prefab` | Sorcerer `bloodstones.drip` · Library `bleed_drip` | Generic contact |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_blood_cast.prefab` | Core Sigil initial `blood_cast` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_burst.prefab` | Sorcerer `spikes.row` · Library `bone_burst` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_burst_t2.prefab` | Library `bone_burst_t2` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_burst_t3.prefab` | Core Sigil initial `bone_burst_t3` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_cast.prefab` | Library `bone_cast` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_chips.prefab` | Core Sigil initial `bone_chips` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_hit.prefab` | Sorcerer `spikes.hit` · Library `bone_hit` | A Sorcerer |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_burst.prefab` | Library `burst` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_burst_blood.prefab` | Core Sigil initial `burst_blood` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_burst_frost.prefab` | Library `burst_frost` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_burst_hex.prefab` | Core Sigil initial `burst_hex` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_burst_iron.prefab` | Library `burst_iron` | A fixed |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_chest_fade.prefab` | Before `gravecircle.a.pulse` · Library `chest_fade` | A fixed |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_chest_open.prefab` | Library `chest_open` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_crack.prefab` | Library `crack` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_crack_evo.prefab` | Library `crack_evo` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_curse_hit.prefab` | Core Sigil initial `curse_hit` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_curse_mark.prefab` | Core Sigil initial `curse_mark` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_dash.prefab` | Library `dash` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_demon_portal.prefab` | Library `demon_portal` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_demon_portal_close.prefab` | Library `demon_portal_close` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_duel_ring.prefab` | Library `duel_ring` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_duel_ring_end.prefab` | Library `duel_ring_end` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_fissure.prefab` | Library `fissure` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_frost_cast.prefab` | Library `frost_cast` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_frost_hit.prefab` | Sorcerer `glacierheart.hit` · Library `frost_hit` | A Sorcerer |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_frozen_crust.prefab` | Library `frozen_crust` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_frozen_snap.prefab` | Library `frozen_snap` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_gate_lit.prefab` | Library `gate_lit` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_gate_lit_out.prefab` | Library `gate_lit_out` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_gate_open.prefab` | Core Sigil initial `gate_open` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_ground_column_out.prefab` | Library `ground_column_out` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_ground_done.prefab` | Library `ground_done` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_ground_lit.prefab` | Library `ground_lit` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_ground_lit_column.prefab` | Library `ground_lit_column` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_ground_ring_out.prefab` | Library `ground_ring_out` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_gs_dust_wave.prefab` | Library `gs_dust_wave` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_harvest.prefab` | Core Sigil initial `harvest` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_harvest_t2.prefab` | Core Sigil initial `harvest_t2` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_harvest_t3.prefab` | Core Sigil initial `harvest_t3` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_hex_cast.prefab` | Library `hex_cast` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_axe_blood.prefab` | Before `rendingflurry.a.spatter` · Library `hit_axe_blood` | A fixed |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_gs_push.prefab` | Library `hit_gs_push` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_mace_stagger.prefab` | Library `hit_mace_stagger` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_puff.prefab` | Library `hit_puff` | Generic contact |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_spark.prefab` | Library `hit_spark` | Generic contact |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_spark_lordly.prefab` | Library `hit_spark_lordly` | Generic contact |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_sword_crit.prefab` | Core Sigil initial `hit_sword_crit` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_horde_recede.prefab` | Library `horde_recede` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_iron_cast.prefab` | Library `iron_cast` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_lance_cast.prefab` | Library `lance_cast` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_loot_beam.prefab` | Library `loot_beam` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_loot_item_default.prefab` | Library `loot_item_default` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_loot_land.prefab` | Library `loot_land` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_loot_pickup.prefab` | Library `loot_pickup` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_loot_streak.prefab` | Library `loot_streak` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_lord_bone.prefab` | Library `lord_bone` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_lord_bone_cast.prefab` | Library `lord_bone_cast` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_lord_sigil_drop.prefab` | Library `lord_sigil_drop` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_lord_sigil_orb.prefab` | Library `lord_sigil_orb` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_lord_sigil_take.prefab` | Library `lord_sigil_take` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_lord_spikes.prefab` | Library `lord_spikes` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_mace_blow.prefab` | Library `mace_blow` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_mace_blunt.prefab` | Library `mace_blunt` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_mace_ring.prefab` | Library `mace_ring` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_mace_shock.prefab` | Library `mace_shock` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_bone.prefab` | Sorcerer `shards.needle` · Library `missile_bone` | A Sorcerer |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_frost.prefab` | Library `missile_frost` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_frost_evo.prefab` | Library `missile_frost_evo` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_frost_t2.prefab` | Library `missile_frost_t2` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_frost_t3.prefab` | Library `missile_frost_t3` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_hex.prefab` | Library `missile_hex` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_hex_t2.prefab` | Library `missile_hex_t2` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_hex_t3.prefab` | Library `missile_hex_t3` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_nova_frost.prefab` | Library `nova_frost` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_oath_unward.prefab` | Library `oath_unward` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_oath_ward.prefab` | Library `oath_ward` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_pursuit_wisp.prefab` | Library `pursuit_wisp` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_pursuit_wisp_enraged.prefab` | Library `pursuit_wisp_enraged` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_rank_ring_captain.prefab` | Library `rank_ring_captain` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_rank_ring_champion.prefab` | Library `rank_ring_champion` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_rank_ring_elite.prefab` | Library `rank_ring_elite` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_rank_ring_warden.prefab` | Library `rank_ring_warden` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_regent_blade.prefab` | Library `regent_blade` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_regent_circle.prefab` | Library `regent_circle` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_regent_hexed.prefab` | Library `regent_hexed` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_regent_lunge.prefab` | Library `regent_lunge` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_regent_marrow_hand.prefab` | Library `regent_marrow_hand` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_regent_marrow_tell.prefab` | Library `regent_marrow_tell` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_regent_runes.prefab` | Library `regent_runes` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_regent_spikes.prefab` | Library `regent_spikes` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_regent_sweep.prefab` | Library `regent_sweep` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_regent_ward.prefab` | Library `regent_ward` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_regent_witchbolt.prefab` | Library `regent_witchbolt` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_reliquary_guard.prefab` | Library `reliquary_guard` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_shrine_circle.prefab` | Library `shrine_circle` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_shrine_circle_end.prefab` | Library `shrine_circle_end` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_shrine_circle_fade.prefab` | Library `shrine_circle_fade` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_shrine_dark.prefab` | Library `shrine_dark` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_spark.prefab` | Library `spark` | Generic contact |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_spawn_edge_banner.prefab` | Library `spawn_edge_banner` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_spawn_edge_banner_cinder.prefab` | Library `spawn_edge_banner_cinder` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_spawn_grave.prefab` | Library `spawn_grave` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_spawn_grave_fast.prefab` | Before `headsmansleap.b.dust` · Library `spawn_grave_fast` | A fixed |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_spawn_rift.prefab` | Library `spawn_rift` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_spawn_rift_fast.prefab` | Before `gravecircle.b.columns` · Library `spawn_rift_fast` | A fixed |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_swing_axe.prefab` | Library `swing_axe` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_swing_axe_chop.prefab` | Library `swing_axe_chop` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_swing_greatsword.prefab` | Library `swing_greatsword` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_swing_sword.prefab` | Library `swing_sword` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_swing_sword_thrust.prefab` | Core Sigil initial `swing_sword_thrust` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_sword_thrust.prefab` | Library `sword_thrust` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_trim_eyes_cinder.prefab` | Library `trim_eyes_cinder` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_trim_eyes_pale.prefab` | Library `trim_eyes_pale` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_trim_weapon_captain.prefab` | Library `trim_weapon_captain` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_trim_weapon_champion.prefab` | Library `trim_weapon_champion` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_trim_weapon_elite.prefab` | Library `trim_weapon_elite` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_trim_weapon_warden.prefab` | Library `trim_weapon_warden` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_urn_break.prefab` | Sorcerer `charnelskull.break` · Library `urn_break` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_ward_blood.prefab` | Core Sigil initial `ward_blood` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_ward_blood_t2.prefab` | Core Sigil initial `ward_blood_t2` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_ward_blood_t3.prefab` | Core Sigil initial `ward_blood_t3` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_ward_iron.prefab` | Core Sigil initial `ward_iron` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_ward_iron_end.prefab` | Core Sigil initial `ward_iron_end` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_ward_iron_t2.prefab` | Core Sigil initial `ward_iron_t2` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_warden_enter_cinder.prefab` | Library `warden_enter_cinder` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_warden_enter_pale.prefab` | Library `warden_enter_pale` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_frost.prefab` | Library `zone_frost` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_frost_end.prefab` | Library `zone_frost_end` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_frost_t2.prefab` | Library `zone_frost_t2` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_frost_t3.prefab` | Library `zone_frost_t3` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_frost_tick.prefab` | Library `zone_frost_tick` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_hex.prefab` | Core Sigil initial `zone_hex` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_hex_end.prefab` | Core Sigil initial `zone_hex_end` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_hex_t2.prefab` | Core Sigil initial `zone_hex_t2` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_hex_t3.prefab` | Core Sigil initial `zone_hex_t3` | — |
| `Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_hex_tick.prefab` | Core Sigil initial `zone_hex_tick` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_blood_cast_wine.prefab` | Library `blood_cast` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_burst_primary.prefab` | Sorcerer `bolt.burst` · Library `bolt_burst` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_cast_primary.prefab` | Sorcerer `bolt.cast` · Library `bolt_cast` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_hit_primary.prefab` | Sorcerer `bolt.hit` · Library `bolt_hit` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_primary.prefab` | Sorcerer `bolt.dart` · Library `bolt` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bone_burst_t3_original.prefab` | Knight `gravequake.spikes` | Tier-3 fallback moved ? Bone Garden split |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bone_chips_original.prefab` | Knight `bonebreaker.foe` | Fallback contact moved |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_burst_blood_original.prefab` | Knight `aegis.break` | B fixed |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_burst_hex_original.prefab` | Library `burst_hex` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_curse_hit_original.prefab` | Library `curse_hit` | A legacy Witchmark / Regent Witchbolt |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_curse_mark_original.prefab` | Library `curse_mark` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_gate_open_original.prefab` | Before `bonebreaker.primary` and Library `gate_open` | Both bindings moved |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_harvest_t2_wine.prefab` | Library `harvest_t2` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_harvest_t3_wine.prefab` | Library `harvest_t3` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_harvest_wine.prefab` | Library `harvest` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_hit_sword_crit_original.prefab` | Before `rendingflurry.foe` · Library `hit_sword_crit` | A fixed |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_swing_sword_thrust_original.prefab` | Before `markingthrust.primary` · Library `swing_sword_thrust` | A fixed |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_ward_blood_original.prefab` | Knight `aegis.shell` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_ward_blood_t2_wine.prefab` | Knight `aegis.b.shell` · Library `ward_blood_t2` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_ward_blood_t3_wine.prefab` | Knight `aegis.b.thickshell` · Library `ward_blood_t3` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_ward_blood_wine.prefab` | Knight `aegis.a.shell` · Library `ward_blood` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_ward_iron_end_original.prefab` | Library `ward_iron_end` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_ward_iron_original.prefab` | Library `ward_iron` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_ward_iron_t2_original.prefab` | Library `ward_iron_t2` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_zone_hex_end_original.prefab` | Library `zone_hex_end` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_zone_hex_original.prefab` | Library `zone_hex` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_zone_hex_t2_original.prefab` | Library `zone_hex_t2` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_zone_hex_t3_original.prefab` | Library `zone_hex_t3` | — |
| `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_zone_hex_tick_original.prefab` | Library `zone_hex_tick` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_burst_blood_wine.prefab` | Library `burst_blood` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_glyph_go_primary.prefab` | Library `glyph_go` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_glyph_set_fallback.prefab` | Library `glyph_set` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_k_slash_blood_wine.prefab` | Library `k_slash_blood` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_ray_blood_primary.prefab` | Library `ray_blood` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_bone_kick_primary.prefab` | Library `t_bone_kick` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_cry_aura_fallback.prefab` | Library `t_cry_aura` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_cry_ring_sigil.prefab` | Library `t_cry_ring` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_doom_hit_primary.prefab` | Knight `doomingblow.b.mark` · Before `doomingblow.a.mark` · Library `t_doom_hit` | B fixed |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_leap_dash_primary.prefab` | Knight `headsmansleap.b.streak` · Library `t_leap_dash` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_leap_slash_fallback.prefab` | Library `t_leap_slash` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_mark_prick_prick2.prefab` | Library `t_mark_prick`, `t_mark_prick_prick2` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_quake_ring_fallback.prefab` | Library `t_quake_ring_fallback` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_quake_ring_primary.prefab` | Library `t_quake_ring`, `t_quake_ring_primary` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_rime_arc_primary.prefab` | Library `t_rime_arc`, `t_rime_arc_primary` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_shatter_chop_primary.prefab` | Library `t_shatter_chop`, `t_shatter_chop_primary` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_shatter_ice_fallback.prefab` | Library `t_shatter_ice` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_shatter_ice_primary.prefab` | Library `t_shatter_ice_primary` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_t_stomp_ring_primary.prefab` | Library `t_stomp_ring` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_tide_pull_sigil.prefab` | Library `tide_pull` | — |
| `Assets/Gravemarch/FX/Step8/FX_Step8_tide_push_fallback.prefab` | Library `tide_push` | — |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Prick 3.prefab` | Knight `markingthrust.a.star` | — |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Prick 5.prefab` | Knight `markingthrust.tip` | — |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Slash wave.prefab` | Library `k_wave` | — |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Spatial section.prefab` | Audition `sunder_audition_1` | — |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Spikes attack.prefab` | Knight `headsmansleap.primary` · Library `k_spikes` | Previous kit table |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 1.prefab` | Knight `weapon.slash` | — |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 10.prefab` | Library `k_slash` | — |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 11.prefab` | Knight `rendingflurry.primary` | Three staggered, raised steel arcs per wind-up |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 12.prefab` | Knight `harvest.b.blade` | — |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 13.prefab` | Knight `rimesweep.primary` | B fixed |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 14.prefab` | Knight `rendingflurry.a.cut` | — |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 15.prefab` | Before `gravequake.ground` | ? |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 2.prefab` | Knight `rimesweep.b.crescent` | — |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 4.prefab` | Knight `cleave.base.slash` | Textured steel `Slash` mesh |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 5.prefab` | Knight `doomingblow.blade` | — |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 6.prefab` | Knight `rendingflurry.b.cut` | Raised crossing dark blood cuts with steel edges |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 7.prefab` | Knight `harvest.primary` · Library `k_slash_fin` | Previous kit table |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 8.prefab` | Knight `shatterblow.blade` | — |
| `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 9.prefab` | Knight `headsmansleap.a.cut` | — |
| `Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Spellcasting Animations/Prefabs/Spells/Human_Spell_Ice.prefab` | Sorcerer `glacierheart.ice` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Air Column.prefab` | Knight `rimestomp.a.pillar` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Beam Blue.prefab` | Sorcerer `bloodray.beam` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Blue Impact.prefab` | Knight `weapon.hit` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Dark Magic Orb.prefab` | Library `k_hex_orb` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Digital Muzzle Flash.prefab` | Knight `warcry.b.mouth` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Digital Proj Impact.prefab` | Sorcerer `witchmark.dart` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Digital Projectile.prefab` | Sorcerer `bolt.tail` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Evil Aura.prefab` | Library `k_aura_evil` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Explosion Bomb.prefab` | Library `bone_chips` ? Before `gravequake.primary` | Stones child |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Ghost Trail.prefab` | Knight `gravecircle.b.columns` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Gun Bullet.prefab` | Sorcerer `lance.streak` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Gun Impact.prefab` | Knight `bulwark.b.shock` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Gun Muzzle Flash.prefab` | Knight `doomingblow.star` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Holy Aura.prefab` | Library `k_aura_gold` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Ice Impact.prefab` | Sorcerer `lance.fracture` · Library `k_ice_hit` | Previous kit table |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Ice Muzzle Flash.prefab` | Sorcerer `glacierheart.burst` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Ice Projectile.prefab` | Sorcerer `glacierheart.dart` · Library `k_ice_proj` | Previous kit table |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Purple Area.prefab` | Library `k_area_hex` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Purple Impact.prefab` | Knight `headsmansleap.foe` · Library `k_hex_hit` | Previous kit table |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Red Area.prefab` | Library `k_area_red` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Red Impact.prefab` | Library `k_hit` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Slash Blue.prefab` | Knight `cleave.primary` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Slash Venom.prefab` | Knight `harvest.a.drag` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Thick Smoke.prefab` | Sorcerer `glacierheart.steam` | — |
| `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Water Splash.prefab` | Sorcerer `redtide.splash` | — |
| `Assets/Synty/PNB_Core/Prefabs/SM_Env_Fog_Ring_01.prefab` | Knight `gravecircle.b.rim` | — |
| `Assets/Synty/PolygonDarkFantasy/Prefabs/Environment/SM_Env_Tree_Dead_01.prefab` | Sorcerer `glyph.tree1` | — |
| `Assets/Synty/PolygonDarkFantasy/Prefabs/Environment/SM_Env_Tree_Dead_02.prefab` | Sorcerer `glyph.tree2` | — |
| `Assets/Synty/PolygonDarkFantasy/Prefabs/Environment/SM_Env_Tree_Dead_03.prefab` | Sorcerer `glyph.tree3` | — |
| `Assets/Synty/PolygonDarkFantasy/Prefabs/Environment/SM_Env_Tree_Dead_04.prefab` | Sorcerer `glyph.tree4` | — |
| `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Incense_01.prefab` | Knight `doomingblow.strand` | — |
| `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Leaves_01.prefab` | Sorcerer `glyph.ash` | — |
| `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Rockslide_01.prefab` | Knight `gravequake.b.fall` | — |
| `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Wind_Streaks_01.prefab` | Knight `warcry.b.streaks` | — |
| `Assets/Synty/PolygonDarkFantasy/Prefabs/Props/SM_Prop_Skull_01.prefab` | Sorcerer `charnelskull.skull` | — |
| `Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_01.prefab` | Sorcerer `glyph.briar1` | — |
| `Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_02.prefab` | Sorcerer `glyph.briar2` | — |
| `Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_03.prefab` | Sorcerer `glyph.briar3` | — |
| `Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_04.prefab` | Sorcerer `glyph.briar4` | — |
| `Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_05.prefab` | Sorcerer `glyph.briar5` | — |
| `Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_06.prefab` | Sorcerer `glyph.briar6` | — |
| `Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_07.prefab` | Sorcerer `glyph.briar7` | — |
| `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_SpiritFire_01.prefab` | Library `summon_tell` | — |
| `Assets/Synty/PolygonDarkFortress/Prefabs/Props/SM_Prop_Bone_02.prefab` | Knight `bonebreaker.a.land` · Before `bonebreaker.b.needles` | Five lobbed ivory mesh chunks on landing |
| `Assets/Synty/PolygonDarkFortress/Prefabs/Props/SM_Prop_Chest_01.prefab` | Library `chest` | — |
| `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Dust_Embers_Small_01.prefab` | Before `bonebreaker.foe` | ? |
| `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Dust_Large_01.prefab` | Library `slam` ? Before `gravequake.foe` | Enemy and boss impact dust |
| `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Dust_Large_Soft_01.prefab` | Before `bonebreaker.a.land` | — |
| `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Electric_01.prefab` | Sorcerer `witchfall.fork` | — |
| `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_FallingDust_01.prefab` | Enemy `sentinelDustFx` | Default dust starts at lower torso height |
| `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_FallingDust_Small_01.prefab` | Knight `warcry.foe` | — |
| `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Sparks_02.prefab` | Knight `bulwark.break` | — |
| `Assets/Synty/PolygonDungeonRealms/Prefabs/Props/SM_Prop_Crystal_02.prefab` | Sorcerer `glacierheart.orb` | — |
| `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_BloodSplat_FX.prefab` | Sorcerer `bloodray.splat` | — |
| `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_EnergyPull_01.prefab` | Sorcerer `bloodray.heal` | — |
| `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_EnergyPush_01.prefab` | Knight `warcry.air` | — |
| `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Magic_Missile_01.prefab` | Sorcerer `witchmark.wake` | — |
| `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Smoke_Small_Dark_01.prefab` | Sorcerer `glyph.earth` | — |
| `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Sparks_01.prefab` | Knight `bonebreaker.boot` | — |
| `Assets/Synty/PolygonGeneric/Prefabs/FX/FX_Blood_Splatter_01.prefab` | Sorcerer `redtide.drops` | — |
| `Assets/Synty/PolygonGeneric/Prefabs/FX/FX_Waterfall_Foam_01.prefab` | Knight `rimestomp.tongue` | B fixed |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Blizzard_Snow_01.prefab` | Library `blizzard` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_BloodSplat_01.prefab` | Sorcerer `redtide.splat` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_BloodSplat_Small_01.prefab` | Sorcerer `bloodstones.cut` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_CannonShot_01.prefab` | Knight `warcry.mouth` | B fixed |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Dust_Big_01.prefab` | Enemy `bellDustFx` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Dust_Blowing_Soft_01.prefab` | Knight `warcry.b.dust` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Dust_Small_01.prefab` | Library `rise` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Electricity_02.prefab` | Sorcerer `witchfall.arc` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Embers_01.prefab` | Enemy `pyreEmbersFx` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Explosion_Body_01.prefab` | Knight `aegis.b.break` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Explosion_Body_Bloody_01.prefab` | Knight `harvest.foe` · Core initial `burst_blood` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Explosion_Large_Dark_01.prefab` | Before `doomingblow.b.end` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Fire_Explosion_01.prefab` | Knight `doomingblow.b.end` | Compact gold flash with radial shards and streaks |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Fire_Small_01.prefab` | Core initial `fissure` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Fire_Small_02.prefab` | Enemy `pyreFireFx` · Core initial `spawn_rift` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_GlowSpot_02.prefab` | Sorcerer `staff.glow` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Grenade_Explosive_01.prefab` | Audition `sunder_audition_3` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Grenade_Explosive_Toss_01.prefab` | Enemy `sentinelShardsFx` ? Before `gravequake.spikes` | Stone debris child |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Grenade_Flash_01.prefab` | Knight `bonebreaker.primary` | Root smoke mesh and `FX_Grenade_Flash_Ember_01` only |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_GroundCrack_Blast_01.prefab` | Knight `gravequake.ground` ? Core initial `crack` | Slam moved |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Gunshot_Heavy_Repeating_Tracers_Impact_01.prefab` | Knight `doomingblow.feet` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Heal_01.prefab` | Library `heal` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Healing_Cirle_01.prefab` | Core initial `ward_blood` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Healing_Cirle_02.prefab` | Core initial `zone_frost` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Hexagon_01.prefab` | Core initial `ward_iron` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Dirt_01.prefab` | Sorcerer `charnelskull.bounce` · Enemy `halberdTipFx` · Core initial `spawn_grave` | A Sorcerer |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Large_01.prefab` | Sorcerer `charnelskull.fragments` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Metal_01.prefab` | Sorcerer `shards.splinters` · Enemy `shieldBlockFx` · Core initial `spark` | Generic contact |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Small_01.prefab` | Sorcerer `shards.hit` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Stone_01.prefab` | Knight `gravequake.foe` | Sentinel dust moved |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Water_01.prefab` | Knight `rimestomp.spray` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Water_Ripple_01.prefab` | Before `bonebreaker.primary` | ? |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Wood_01.prefab` | Sorcerer `glyph.splinters` · Enemy `coffinSplintersFx` | A Sorcerer |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_LevelUp_01.prefab` | Library `levelup` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_LightningStrike_01.prefab` | Sorcerer `witchfall.strike` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Magic_Lights_01.prefab` | Sorcerer `staff.motes` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_MagicBlast_01.prefab` | Core initial `burst` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_MagicBlast_02.prefab` | Library `elite_death` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_MagicBug_Trails_01.prefab` | Core initial `missile_hex` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Missile_01.prefab` | Sorcerer `charnelskull.trail` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Pickup_Death_01.prefab` | Before `doomingblow.b.end` | Brass skull and gold streaks |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Poison_Purple_01.prefab` | Sorcerer `glyph.smoke` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_PowerDraw_01.prefab` | Sorcerer `redtide.pull` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Ritual_Circle_01.prefab` | Library `slam_tell` · Core initial `zone_hex` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardIce_Explosion_01.prefab` | Knight `shatterblow.frozen` · Core initial `frost_hit`, `nova_frost` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardIce_Shooting_01.prefab` | Knight `shatterblow.primary` | B fixed |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardMagic_Explosion_01.prefab` | Sorcerer `witchmark.chip` · Core initial `curse_hit` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardMagic_Shooting_01.prefab` | Knight `rimesweep.a.crystals` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardRock_Explosion_01.prefab` | Knight `gravequake.primary` ? Core initial `bone_burst`, `bone_hit` | Sentinel shards moved |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardRock_Shooting_01.prefab` | Sorcerer `spikes.debris` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardVine_Explosion_01.prefab` | Knight `cleave.b.wave` · Audition `sunder_audition_2` | Sundering audition alias |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardVine_Shooting_01.prefab` | Knight `bonebreaker.b.needles` | Debris child, larger forward fan |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Slash_01.prefab` | Library `slash` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Slash_Large_01.prefab` | Library `slash_big` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Smoke_Black_01.prefab` | Knight `doomingblow.spread` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Smoke_Black_Large_01.prefab` | Knight `bonebreaker.b.dust` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Smoke_Black_Small_01.prefab` | Sorcerer `glyph.wither` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Smoke_Trail_Large_01.prefab` | Knight `headsmansleap.b.dust` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Smoke_Trail_Small_01.prefab` | Knight `rimesweep.b.trail` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Snow_01.prefab` | Sorcerer `hoarfrost.flurry` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Sparkles_Large_01.prefab` | Library `gate_open` | Warm gate sparkles |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Sparkles_Small_01.prefab` | Knight `rimestomp.b.trail` | Ice-blue ground-level glints |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Sparkle_Orbit_01.prefab` | Library `bolt_tell` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Sparkles_Trail_01.prefab` | Core initial `missile_bone`, `missile_frost` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Sparks_01.prefab` | Sorcerer `bolt.contact` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Steam_01.prefab` | Before `rimestomp.b.road` | ? |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Steam_02.prefab` | Before `shatterblow.b.spray` | ? |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Steam_03.prefab` | Knight `shatterblow.a.snap` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_SwordSlash_01.prefab` | Knight `rendingflurry.foe` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_SwordStab_01.prefab` | Knight `markingthrust.primary` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Trail_Debris_01.prefab` | Sorcerer `shards.wakechips` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Trail_Dust_01.prefab` | Sorcerer `redtide.skid` · Enemy `hasteTrailFx` · Core initial `dash` | A Sorcerer |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Trail_Exhaust_01.prefab` | Knight `rimestomp.boot` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Trail_Fire_01.prefab` | Library `missile_enemy` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_WaterRipple_01.prefab` | Before `rimestomp.b.trail` | ? |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Wind_Hard_01.prefab` | Audition `sunder_audition_4` | — |
| `Assets/Synty/PolygonParticleFX/Prefabs/FX_Wind_Soft_01.prefab` | Knight `gravecircle.a.pulse` | — |

### Dynamic users and aliases

- **Shared skills** · Bulwark uses the Iron ward keys in the cast map. The older two-charge shell is `ward_iron_t2` and its release uses `burst_iron`. Grave Circle uses `zone_hex*` and `curse_mark`, with `burst_hex` on its mastery fallback. Crimson Aegis uses the three shell keys and break in the cast map. Legacy casting and look routes can also use `ward_blood*` and `burst_blood`. Domain/Sigil bursts select `burst_iron`, `burst_hex`, `burst_frost` and `burst_blood` through `Skills.BurstKey`.
- **Sorcerer fallback** · Bolt `bolt_cast`, `bolt`, `bolt_hit`, `bolt_burst`. Rime Lance `lance_cast`, `missile_frost*`, `frost_hit`, `nova_frost`, `frozen_snap`, `frozen_crust`. Hoarfrost `k_frost_field`, `zone_frost*`, `frost_hit`, `blizzard`. Witchmark `hex_cast`, `missile_hex*`, `curse_hit`, `curse_mark`. Glyph `glyph_set`, `glyph_go`. Blood Ray `ray_blood`. Red Tide `tide_push`, `tide_pull`. Grave Spikes `bone_cast`, `bone_burst*`, `bone_chips`. Marrow Shards `missile_bone`, `bone_hit`. The dot-prefixed Sorcerer key families in the prefab table include their live projectile, field, tick, hit and alternate art.
- **Enemies and bosses** · Horde and Enemy select `missile_enemy`, `arrow`, `rise`, `spawn_grave*`, `spawn_rift*`, `spawn_edge_banner*`, `archer_aim*`, `summon_tell`, `bolt_tell`, `slam_tell`, `slam`, `e_tell_glint` and `elite_death`. Boss routes add `lord_bone_cast`, `lord_bone`, `lord_spikes`, `duel_ring*`, `regent_*`, `oath_*`, `missile_bone`, `bone_hit` and `curse_hit`. Rank and pursuit bindings include `rank_ring_*`, `trim_*`, `warden_enter_*` and `pursuit_wisp*`. The direct enemy variant fields above are also used by Sentinel Wake, Coffin Rise, Bell Toll, Shield Block, Halberd Reach and Pyre Fire.
- **Generated and alternate art** · `GM_Arrow` wraps Synty’s medieval arrow prefab. `e_tell_glint`, `k_frost_field` and `k_slash_blood` have generated Core versions. The Step 8 `t_*` and `*_primary` library aliases include the gate-selected audition variants. `sunder_audition_2` is the same source as `cleave.b.wave` in the optional audition. In the Sorcerer catalogue, `bloodray.body_mask`, `bloodray.core_mask`, `glacierheart.blue_crystal`, `glacierheart.crust_mesh` and `glacierheart.fallback_mesh` are texture, material and mesh bindings. Glacier Heart reads its extra meshes from Dungeon Realms Crystal 01/03/04/05, and the optional skull comparison can read Dark Fortress Skull 02 or the skeleton model. Those options do not add another production effect key.

## Verification

- Ran `dotnet exec …/Roslyn/bincore/csc.dll @<temporary response file>` with Unity’s bundled Roslyn and the Bee Editor-target response files in `Library/Bee/artifacts/1900b0aE.dag`. Compiled `Assembly-CSharp` and `Assembly-CSharp-Editor` with and without `GM_SANDBOX`, redirecting both DLL and reference DLL outputs to temporary directories. The Editor assembly used the matching newly compiled runtime reference. All four compiles returned exit 0 with zero errors. Warning counts matched the pre-edit baseline.
- Verified every current catalogue prefab path exists, each Knight path is unique within its catalogue, no Knight path matches a Sorcerer catalogue or enemy variant path, and the replaced runtime bindings do not resolve to their previous conflicting sources. The prefab path, layer, material and shader inspection was static. Camera C after-shots and runtime shader/particle behavior were outside the no-Unity check.


- The second pass used the same Bee response-file pair for runtime and Editor compilation. Both ran with and without `GM_SANDBOX`. Exit codes were 0 with zero errors in all four cases. Warning counts were 117 and 113 with the symbol off, and 116 and 113 with it on, in runtime and Editor order.
- Resolved the scoped prefab GUIDs and retained layers, checked the production catalogue and fallback registrations, and checked the existing capture cues against their keys. The supplied Camera C stills are from before the second pass. Camera C playback and shader appearance await an in-engine check.

- The Camera C follow-up reused the Bee response files for both assemblies with and without `GM_SANDBOX`. All four Roslyn compiles returned exit 0 with zero errors and the same warning counts as the second pass. The scoped catalogue, prefab GUIDs, rendered layer names and capture cues passed static checks. A first-party scan found no other binding for `FX_Grenade_Flash_01`. Visual verification of the follow-up at Camera C remains open.

- The final Camera C fixes passed all four Roslyn compiles from the same Bee response files. Warning counts matched the baseline. Static checks resolved all 84 Knight prefab registrations to unique GUIDs and verified the retained render layers, URP shader references and review cue keys for the scoped changes. The bone source also appears as scenery in the Ford and Vesper arena builders. Camera C playback and new stills remain open.

- The 174926 follow-up passed Roslyn for runtime and Editor with and without `GM_SANDBOX`. All four runs returned exit 0 with zero errors and the same warning counts as the baseline. Static checks resolved 84 distinct Knight prefab GUIDs, found no competing first-party registration for `FX_Fire_Explosion_01`, and verified the scoped layers, URP references and cue keys. Camera C playback and fresh stills remain open.
