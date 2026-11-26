# Gravemarch spell effects (2026-11-18)

Step 1 built three style directions on Rime Lance, Witchmark, Grave Circle and Crimson Aegis; the owner chose Sigil.
Step 2 built the whole spell set in Sigil. Core repoints its FxPool keys to the table below.
Nothing in Core/, UI/ or World/ is touched by this folder.

## The directions

| Folder | Pitch | Rules |
|---|---|---|
| `Hewn/` | Spells are carved objects: faceted ice, obsidian and garnet that thrust out, lock and shatter. | Solid low-poly meshes only, three flat tones and a rim (shader `Gravemarch/FX/Facet`), no glows or sprites. Things snap in over about 0.1 s, hold still, then break into chips that fall. |
| `Sigil/` | Spells are written: thorned rings, runes and an eye from the Synty Dark Fantasy kit, with near-black cores. | Thin line work in one Domain colour, drawn on with a radial wipe, slowly turning, stamped on impact. Dark discs under the lines instead of bright fills, so a crowd never whites out. |
| `Brushwork/` | Spells are painted: opaque brush shapes in three cel bands with an ink edge, eaten away instead of faded. | Opaque paint (no additive light), shapes erode through noise, stepped sizes, ink-dark outlines. |

Colours live in the materials (`Materials/`), written as sRGB and saturated: Frost ice-blue, Hex violet, Blood deep
crimson. Play the prefabs WITHOUT an FxPool tint: the particle colour is data for the shaders (see below).

## Chosen direction: Sigil (owner, 2026-11-18)

Sigil is the game's spell look. `Hewn/` and `Brushwork/` are kept only as the rejected comparisons and can be deleted.
The full Sigil set is below; preview clips are in `docs/shots/fx_sigil/<name>/`.

### Key to prefab table for Core

Every prefab is `Sigil/FX_Sigil_<key>.prefab`. Play each with NO tint and at scale 1 unless the table says otherwise
(drop FxPool's `Remap`, `Size` and `Dim` entries for these keys). "New" = a hook Core does not have yet.

| Spell / use | Key | Moment | Where, scale |
|---|---|---|---|
| Rime Lance | `lance_cast` (new) | cast flash | off hand, +Z along the aim |
| | `missile_frost` | travel | +Z forward; stop with linger 0 |
| | `frost_hit` | each enemy hit; also freeze and Hoarfrost ticks | struck point |
| | `nova_frost` | Winter's Spear end, Frost dominion | where Core spawns it now (ground ring finds the ground up to about 2.4 m below); about 4.5 m radius |
| Hoarfrost Field | `frost_cast` (new) | cast flash | off hand |
| | `zone_frost` (replaces `k_frost_field`) | open + hold | ground; radius 4, scale = radius / 4. No Core mesh fitting or crystal animation needed |
| | `zone_frost_tick` (new, optional) | each tick, with `frost_hit` at the random point | same place and scale as the zone |
| | `zone_frost_end` (new) | close | same; stop `zone_frost` with linger 0 |
| Witchmark | `hex_cast` (new) | cast flash | off hand, +Z along the aim |
| | `missile_hex` | travel | +Z forward; stop with linger 0 |
| | `curse_hit` | impact | struck point |
| | `curse_mark` (new) | while cursed: a thin violet ring and sign painted at the feet (about 0.7 m), nothing over the head, so 20 to 30 at once do not hide the fight | enemy's feet, follow; scale = height / 1.9; stop with linger 0 |
| Grave Circle | `zone_hex` | open + hold | ground; scale = radius / 4 |
| | `zone_hex_tick` (new) | each tick | same |
| | `zone_hex_end` (new) | close | same; stop `zone_hex` with linger 0 |
| Marrow Shards | `bone_cast` (new) | cast flash | off hand |
| | `missile_bone` | travel (5 or 9 at once: two systems each) | +Z forward; stop with linger 0 |
| | `bone_hit` | impact | struck point |
| Grave Spikes, Charnel Crown ring, bone lord leap | `bone_burst` (`_t2`, `_t3`) | each spike point: solid bone spikes erupt, hold, sink by 1.05 s, all gone by 1.35 s (round 17) | ground, +Z along the line; scale 1; footprint about 1.4 m |
| Grave Spikes hit (new, optional) | `bone_chips` | each foe a spike point hits: 8 bone chips, 0.6 s | foe's chest (feet + 1 m), +Z away from the spike point |
| Bulwark | `iron_cast` (new) | cast flash | off hand |
| | `ward_iron` | raise + hold | hero's feet, follow |
| | `ward_iron_end` (new) | end | hero's feet; stop `ward_iron` with linger 0 |
| Crimson Aegis | `blood_cast` (new) | cast flash | off hand |
| | `ward_blood` | raise + hold | hero's feet, follow |
| | `burst_blood` | end | hero + 0.8 m (as now); stop `ward_blood` with linger 0 |
| Collapse, Shattering, dominions | `burst_frost`, `burst_hex`, `burst_iron` (new), `burst` (= iron) | burst | as now; about 1.5 m radius at scale 1, so Core's 1.1 to 2.4 scales still fit. Pick the key by Domain instead of passing a tint |
| Sundering Verdict, Marshal's Muster | `crack` | shockwave mark painted along the aim, 0.6 s | ground, +Z along the aim; about 2 m long at Core's scale 1.1 (Muster plays it at 2.2 with `burst_iron`) |
| Sundering rune | `fissure` | burning ember seal, fades itself out after 2.6 s | ground; round, radius 4 at scale 1, so ZoneFx's radius / 4 (0.325) gives 1.3 m; needs no rotation and no end prefab |
| Thorned rune | `spark` | hit-back on an attacker (two systems, two particles) | attacker + 1.2 m, Core's scale 0.7 |
| Onslaught rune | `dash` | streak and three gates along the 4 m lunge, under 0.3 s | hero + 1 m, +Z along the lunge, scale 1; stays where it was spawned |
| Lords: horde clears | `horde_recede` (new) | per skeleton, 0.5 s (two systems, five particles, no ground sampling) | skeleton's feet |
| Lords: duel arena | `duel_ring` (new) | start flourish + hold; ivory thorn ring, violet edge, runes | ground at the arena centre; 14 m radius at scale 1 |
| | `duel_ring_end` (new) | end, 0.7 s | same; stop `duel_ring` with linger 0 |
| Lord's Sigil (player) | `lord_bone_cast` (new) | cast flash | hero, chest height |
| | `lord_bone` (new) | bone storm, 9 m radius, about 1.7 s, ends itself | hero's feet |
| Lord's special | `lord_spikes` (new) | one lane, 12 m long and 1.4 m wide: violet tell for 0.7 s, then the strike. Apply damage 0.7 s after spawning | lord's feet, +Z along the lane; one prefab per lane |
| Lord dies | `lord_sigil_drop` (new) | the Sigil rises from him, 1.2 s | lord's feet |
| | `lord_sigil_orb` (new) | the Sigil flies to the hero | moved by Core like a missile, +Z forward; stop with linger 0 |
| | `lord_sigil_take` (new) | taken | hero, chest height |
| Frozen enemy | `frozen_snap` (new) | on freeze (with `frost_hit`) | enemy's feet |
| | `frozen_crust` (new) | while frozen | enemy's feet, follow |

Held effects (missiles, zones, wards, mark, crust) are single particles that live 30 s; the pool's own life ends them.
Their raise or open animation is in the first 0.3 s, their ending is the separate end prefab.

Not replaced, on purpose: the sword strike skills (Cleave's `k_wave`, Harvest's `k_slash_blood`, the Hovl arcs) were
approved and stay. Grave Spikes keeps its strike; only its ground bursts (`bone_burst`) are Sigil.

### Round 18: spawn tells, archer aim line, shrine circle (`Editor/GMFxSpawn.cs`)

All at scale 1 (FxPool's forced scale is right for them). Details, timings and what Core passes: `docs/vfx_state_r18.md`.

| Key | Use | Where, rotation | Pool life |
|---|---|---|---|
| `spawn_grave`, `spawn_grave_fast` | Pale Court spawn: crack, heave, green glint, bone dust; ground bursts at 0.8 s (fast: 0.6 s) | ground at the spawn point, random yaw | 2.4 s (fast 2.2) |
| `spawn_rift`, `spawn_rift_fast` | Cinder Host spawn: fire rift tears open, embers; flare at 0.8 s (fast: 0.6 s); scar fades by +1.5 s | ground, +Z = the way the demon steps out (tear runs along X) | 2.4 s (fast 2.2) |
| `spawn_edge_banner`, `spawn_edge_banner_cinder` | surge / Warden's guard at a map edge: 16 m low dust wall (Cinder: ash and a line of low flames) | ground at the edge, +Z into the field | 4.2 s |
| `archer_aim`, `archer_aim_cinder` | the draw: a LineRenderer driven every frame by `Gravemarch.FX.GMFxDrive.Aim(go, bow, target, draw01)` | any (the call sets it) | tell + 0.1 s; stop with linger 0 at release |
| `shrine_circle` | 6 m shrine: gold rim, runes, dark track, progress ring set by `GMFxDrive.ShrineFill(go, kills / need)` | ground at the centre, +Z = where the fill starts | as now (47 s) |
| `shrine_circle_end`, `shrine_circle_fade` | taken / timed out (stop `shrine_circle` with linger 0) | same place and rotation | 1.5 s / 1.2 s |
| `rank_ring_captain`, `_elite`, `_warden`, `_champion` | subtle ring under a special (brief D); shape and colour by rank | enemy's feet, FOLLOW (scale = enemy scale) | 3600 s; stop with linger 0 on death |
| `warden_enter_pale` | the Warden's entrance: 6 m crack, heave, six bone spikes erupt at 1.0 s | ground, any yaw | 3.6 s |
| `warden_enter_cinder` | the Warden's entrance: 4.8 m great rift, flare at 1.2 s | ground, +Z = step-out direction | 3.6 s |
| `trim_eyes_pale`, `trim_eyes_cinder` | eye glints on specials, placed every frame by `GMFxDrive.Eyes` | set by the call | 3600 s; stop with linger 0 |
| `trim_weapon_<rank>` | NOT played: holds the weapon-edge overlay material (`GMFxDrive.AddWeaponTrim` / `TrimMaterial`) | - | - |

- `Gravemarch/FX/Aim` (round 18): the aim line. Vertex colour ALPHA = the draw (0..1); RGB unused. Dark edge, thin core, dashed
  where it is still slack, solid where taut, brighter and tighter in the last 15% of the draw; drawn at 40% behind bodies
  (reads the camera depth texture).
- `Runtime/GMFxDrive.cs`: the two per-frame calls above (no allocation; safe on null or recycled objects).
- Preview: `Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxR18Preview.All` (build these prefabs, then shots in Vesper Abbey and
  Cinderwick to `docs/shots/round18/vfx/`); `GMFxSpawn.BuildOnly` builds only these prefabs.

### Round 21: the Warden's chest as loot (`Editor/GMFxLootBuild.cs`, `Runtime/GMFxLoot.cs`)

One call, `GMFxLoot.Loot(chestPos, rot, hero, rarity, domain, itemModel, land, onPickedUp)`: the chest (part of the effect)
bursts open, the item rises, lands with a rarity beam, streaks to the hero (automatic pickup), the chest dissolves.
Keys: `chest_open`, `chest_fade`, `loot_land`, `loot_beam`, `loot_streak`, `loot_pickup`, `loot_item_default`. Shader
`Gravemarch/FX/PropDissolve` (a Synty prop as mesh particles, particle R = dissolve). Details: `docs/vfx_state_r21.md`.

### Round 20: weapon types (`Editor/GMFxWeapons.cs`, `Runtime/GMFxSwing.cs`, `Runtime/GMFxWeaponHook.cs`)

The hero's swings per weapon type, subscribed automatically to Core's `WeaponFx.Swing` / `WeaponFx.Hit` hooks (no Core call).
Keys: `swing_sword`, `swing_sword_thrust`, `hit_sword_crit`, `swing_axe`, `swing_axe_chop`, `hit_axe_blood`, `bleed_drip`,
`mace_blow`, `mace_ring`, `hit_mace_stagger`, `swing_greatsword`, `gs_dust_wave`, `hit_gs_push`, `hit_spark`,
`hit_spark_lordly`, `hit_puff`. Arcs use `Gravemarch/FX/Swing` (scale = reach, `_ArcDeg` = arc, set per swing); rarity
recolours the `fin_*` parts by property block. Details: `docs/vfx_state_r20.md`.

### Rank tiers (round 15)

An ability's level shows in the effect. Core already drives radius (scale) and count (how many it spawns); what a
level adds in structure is a tier prefab: `<key>` for levels 1-2, `<key>_t2` for levels 3-4, `<key>_t3` for level 5,
`<key>_evo` when evolved. Tiers stack (each is the one below plus more rings, signs, bands or spikes).

| Ability | Tiered key | What the tiers add | Core also drives |
|---|---|---|---|
| Rime Lance | `missile_frost`, `_t2`, `_t3`, `_evo` | second ring set; head sign and sign wake; evo = pale outer spear and halo | number of lances, fire rate |
| Hoarfrost Field | `zone_frost`, `_t2`, `_t3` | second inner ring; second rune ring and rim line | scale = radius / 4, life |
| Witchmark | `missile_hex`, `_t2`, `_t3` | second halo; triangle sign | bolt speed, curse jumps |
| Grave Circle | `zone_hex`, `_t2`, `_t3` | as Hoarfrost | scale = radius / 4; level-4 pulse = `burst_hex` |
| Red Harvest | `harvest`, `_t2`, `_t3` (new; replaces the `k_slash_blood` pair) | inner counter-sweep; rune ring and second band; more spokes | scale = radius / 4, at the hero's feet, no rotation |
| Crimson Aegis | `ward_blood`, `_t2`, `_t3` | 2, 3, 4 bands; second ground ring | burst scale |
| Bulwark | `ward_iron`, `ward_iron_t2` | second band = the second charge (pick by charges, not level) | burst scale |
| Grave Spikes | `bone_burst`, `_t2`, `_t3` | main spike 1.8 / 2.2 / 2.6 m with 3 / 4 / 6 side spikes; t3 adds six teeth round the base | line length, V at level 5 |
| Marrow Shards | `missile_bone` (no tiers) | the count is the level | number of shards |
| Marshal's Cleave | `crack`, `crack_evo` | level-3 shockwave is `crack`; Sundering Verdict uses `crack_evo` (double-struck, pale-gold core) | `k_wave` scale |

Sword combo thrust (second swing): `Sigil/FX_Sigil_sword_thrust.prefab`, +Z along the thrust, about 2.4 m at scale 1.

### Frozen enemies

Add `Materials/FrostSkin_Sigil.mat` (shader `Gravemarch/FX/FrostSkin`) as an extra material on the enemy's renderers
and drive `_Amount` 0 to 1 over about 0.12 s with a MaterialPropertyBlock. The enemy's own URP Lit material and texture
stay. Three strengths exist; the owner found the first version too blue, so the default is the subtle one:

- `FrostSkin_Sigil` (default, subtle): bone colour dominant; near-white frost on up-facing surfaces, a thin pale rim,
  a 6% near-white wash.
- `FrostSkin_Sigil_Medium`: more crust, 13% pale wash.
- `FrostSkin_Sigil_Strong`: the first version (34% blue wash), kept for comparison only.

Do not tint the albedo blue: under the warm battle lights it goes near-black. Clip: `docs/shots/fx_sigil/frozen_strengths`
(left to right: subtle, medium, strong).

### Ground sigils follow the ground (shallow projection)

Every ground ring, sign, dark disc and pulse uses the shader `Gravemarch/FX/Ground`: a shallow box (1.5 m deep) that
reads the camera depth texture and paints the sigil onto whatever up-facing ground is inside it. Slopes, steps and
paving are followed with no mesh fitting and no Core call. Requirements and limits:

- the camera must have the depth texture (on in `PC_RPAsset`; or `UniversalAdditionalCameraData.requiresDepthTexture`);
- ground more than 0.75 m above or below the effect's origin is not painted;
- tops of low props and grass inside the box are painted too, and near-vertical faces (legs, walls) are skipped;
- edges can stair-step slightly at grazing angles with MSAA.

## How they are built

- ParticleSystems only: no scripts, no lights (FxPool strips scripts from pooled effects). Shaped pieces (shield ring,
  stone ring, thorn crown, ice crust, rune band) are one baked mesh drawn as one mesh particle.
- `Gravemarch/FX/Sprite`: one greyscale mask mapped to three colour bands. Particle colour is data:
  R = erosion, G = brightness, B = radial wipe, A = opacity.
- `Gravemarch/FX/Bone` (round 17): opaque solid lit by the scene (main light with shadows, Forward+ lights, ambient, fog), flat facets. Mesh UV.y = height (root stain to tip), particle R = the warm eruption flash, G = brightness. Materials `Bone_Spike`, `Bone_Earth`. Meshes `M_BoneSpike_*`, `M_BoneClod`, `M_BoneChip` are built in `Editor/GMFxSpikes.cs`.
- `Gravemarch/FX/Facet`: flat-shaded solids, three tones from a camera-relative key light. Particle G = brightness,
  A = dissolve.
- Textures: rings, runes and the eye are Synty INTERFACE Dark Fantasy sprites; the rune glyphs are lifted from the kit's
  rune-stone icons into `Textures/T_Runes` and `T_RuneBand`; Brushwork masks are All In 1 Vfx Toolkit textures; the rest
  (`T_Radial`, `T_Ring`, `T_Streak`, `T_Noise`, `T_BrushBand`) and every mesh in `Meshes/` are made in code.
- `Gravemarch/FX/Ground`: the Sprite look projected onto the ground (Sigil only; see above). Hewn and Brushwork ground
  pieces are still flat quads 5 cm up.

## Tools

- `Editor/GMFxKit.cs`: textures, meshes, materials and the particle description class.
- `Editor/GMFxBuild.cs`: the three directions. Everything under this folder except the shaders, Editor code and this
  file is generated; change the code and rebuild.
  `Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxBuild.Build`
- `Editor/GMFxPreview.cs`: opens `Battle_ColdHarrow` (never saved), stands the hero and skeletons at the hero start,
  frames them like the battle camera (6.4 m behind, pitch 14, FOV 62) and plays each spell's moments, simulating the
  particles in 1/120 s steps. Writes 90 frames at 30 fps, 1280x720, to
  `docs/shots/fx_directions/<Direction>_<spell>/f_0000.png` and particle counts to `stats.txt`.
  `Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxPreview.All` (build, then the three-direction clips) or `.ClipsOnly`.
  `Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxPreview.SigilSet` (build, then every Sigil spell to
  `docs/shots/fx_sigil/<name>/`) or `.SigilClipsOnly`.
  Set the environment variable `GMFX_ONLY` (for example `Sigil` or `lance`) to render a subset.
