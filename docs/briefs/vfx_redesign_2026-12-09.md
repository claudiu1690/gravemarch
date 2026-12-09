# VFX redesign brief: Bone Storm, all Sigils, rune weapons (2026-12-09)

Creative brief for Codex. Design only: nothing in `Assets/` was changed to write this.
Reference sheets of the owned art named below: `docs/briefs/vfx_redesign/owned_sheet_1_skulls_flames_trails.png`,
`docs/briefs/vfx_redesign/owned_sheet_2_ground_splash_smoke.png`.

## 0. Owner notes this answers (verbatim)

- "the bone glow on the weapon is fucking shit!"
- "bone storm skills looks extremely bad.. this wasn't worked on at all. put fable on it"
- "the fire on the sword looks like multiple little flames.. it's awful.. also combining runes should give a nice effect.. it doesn't. also the bone effect is fucking ridiculous. it should have a white - pale glow and maybe some small skulls / souls that are fading from it"
- "also check every sigil skill. i don't think we looked at them at all"

## 1. What is wrong today (found in code and captures)

| Piece | What it is now | Why it fails |
|---|---|---|
| Blood fire on the weapon | `RuneWeaponFire.Draw` (`Assets/Gravemarch/FX/Runtime/GMFxWeaponHook.cs`) spawns 5 (battle), 8 (reward picture) or 3 (staff) separate copies of AllIn1 `Real Fire.prefab` at stations along the blade, 12 particles/s each. | Each station is its own little bonfire, so the blade reads as a row of campfires (`Logs/knightmarch/20261209_125534/40_reward_p2_line8.png`). In battle the plumes are 0.37 m sprites that hide the sword (`Logs/runeshots/20261208_201118/two/42_bloodfire_weapon_two_close.png`). |
| Bone / Frost / Hex glow | Two `LineRenderer` half-bands using the `fin_flash` material of `FX_Sigil_chest_open`, one flat colour each (`RuneTint`). Bone is `#E5D8B3`. | A flat painted stripe. Bone reads beige-yellow, not pale white; nothing moves, nothing leaves the blade (`43_runes_socketed_2.png`, `hex/42_hex_weapon_close.png`). |
| Combinations | Hilt half one colour, tip half the other, 12% blend. Any Blood rune turns the bands down to 24% and puts the bonfires on top. | Two effects stacked. No pair has its own look. |
| Staff | Blood: 3 bonfire stations shaft to head. Others: Synty `FX_GlowSpot_02` + `FX_Magic_Lights_01` on the head. | A thin torch flame behind the head; a generic glow spot. |
| All five Sigils | Line-art stamps from the Sigil kit (`pulse`, `stamp`, `spokes`, `cross`). See section 3. | Four of the five reuse an effect that belongs to another skill, and four are drawn smaller than the area they hit. |

Owned packs actually in the project (checked on disk): AllIn1 VFX Toolkit (58 prefabs, about 750 textures, 80 meshes, the `AllIn1Vfx` shader),
Hovl Studio Sword slash VFX (35 prefabs + `HSFiles`), Synty PolygonParticleFX (180 prefabs) and the FX folders of the other Synty packs,
the game's own `Assets/Gravemarch/FX`. There is only one Hovl pack, so there are no Hovl skull textures.
**Skull art we own:** Synty sprite `Assets/Synty/InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Greeble_Skull_04.png` (grey low-poly skull, front view),
`..._Skull_05.png` (bone-coloured), the meshes `Assets/Synty/PolygonDarkFortress/Models/SM_Prop_Skull_01..06.fbx`, and `Assets/Synty/PolygonParticleFX/Models/FX_Skull_02.fbx`.
Nothing needs to be bought.

Path shorthand used below:

- `A1` = `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets`
- `A1/Textures/...`, `A1/Demo/Materials/...`, `A1/Demo/Prefabs/...`, `A1/Meshes/...`
- `HOVL` = `Assets/Hovl Studio`
- `PFX` = `Assets/Synty/PolygonParticleFX`
- `GFX` = `Assets/Gravemarch/FX`

Rules that apply to everything here: owned art only; new materials are **new instances** of the `AllIn1Vfx` shader or copies of AllIn1/Hovl materials saved under `GFX/Materials/`
(never edit pack files, never change a Synty material or shader: Synty meshes keep the material their prefab ships with); no ring lines, no solid-colour discs, no arrows;
no text. Red is not used: Blood is wine (`#65253E`, highlight `#8A2228`, shadow `#2A0A14`) plus fire on the Blood runes. Violet appears only where a Hex rune or the Hex Sigil is involved.

---

## 2. Bone Storm (Bone Sigil) — new concept: "The Charnel Gale"

**One line:** the ground gives up its dead: bones are torn out of the earth and whipped round the hero in four rings that are thrown outward one after another, each landing with a wall of dust.

**Why it is different from every other skill:** it is the only effect in the game whose pieces **orbit**. Grave Spikes stand still, Marrow Shards fly straight, Gravequake cracks the ground, Charnel Skull bounces. Here the read is tangential speed: bone moving sideways at 10 to 14 m/s.

### 2.1 Gameplay it must match (unchanged, `Hero.SigilResolve`, `Assets/Gravemarch/Core/Scripts/Hero.cs` line 762)

Four damage pulses centred on the hero's **current** position: radius 3, 5, 7, 9 m at 0.10, 0.45, 0.80, 1.15 s after release. Each staggers and knocks back 2 m.

### 2.2 What to remove

Everything in the current `FX_Sigil_lord_bone` (`dark`, `seal`, `inner`, `edge`, three `wave` ring lines, `spikes` of "bone light", `stamp`) and all of `FX_Sigil_lord_bone_cast` (ring + box sign at chest). No line rings remain.

### 2.3 Build: one prefab, key stays `lord_bone` (`GFX/Sigil/FX_Sigil_lord_bone.prefab`), life 2.6 s

Play it **following the hero** (`follow: transform`) so the storm stays centred as the pulses do; all debris systems simulate in **World** space so they lag behind a moving hero.
Times are seconds after release. Wave k = 1..4: start `d` = 0.10, 0.45, 0.80, 1.15; start radius `r0` = 1.2, 3, 5, 7 m; end radius `R` = 3, 5, 7, 9 m; spin `w` = +3.6, -2.6, +2.0, -1.6 rad/s (alternating direction; edge speed 10.8, 13, 14, 14.4 m/s).

**Layer A, "uproot" (t = 0)**

| Name | Source | Settings |
|---|---|---|
| `crack` | Texture `A1/Textures/Shapes/GroundCrack10.png` on a new ground-decal material `GFX/Materials/BoneStorm_Crack.mat` (same decal route the Sigil kit's `Ground` layers use, shader `GFX/Shaders/GMFxGround.shader`) | Radius 2.4 m. Crack lines `#15130F`, pale lip `#CFC7B2` at 35%. Appears in 0.05 s, holds to 1.9 s, fades over 0.4 s. Random yaw per cast. |
| `eruption` | Mesh particles, meshes `Assets/Synty/PolygonDarkFortress/Models/SM_Prop_Bone_01.fbx`, `SM_Prop_Bone_02.fbx`, `SM_Prop_Bone_03.fbx`, `SM_Env_Bones_Ribs_01.fbx`; material = the one on `Assets/Synty/PolygonDarkFortress/Prefabs/Props/SM_Prop_Bone_01.prefab`, unchanged | Burst 30 at t = 0. Emit from a circle edge, radius 0.6 to 1.6 m, at ground level. Longest side 0.18 to 0.40 m. Speed up 5 to 8 m/s, outward 1 to 2 m/s, gravity 1.6. Random 3D rotation, spin 360 to 900 deg/s. Life 0.7 to 0.9 s; size 0 to 1 in 0.05 s, 1 to 0 in the last 0.15 s (Synty material is opaque: fade by shrinking, never by alpha). |
| `eye` | One mesh particle (as the Sigil kit does single meshes), mesh `A1/Meshes/Tornado1.mesh` (local radius 1.725, height 7 along its Z), material `GFX/Materials/BoneStorm_Gale.mat` = copy of `A1/Demo/Materials/13_tornado_Ext.mat` | Stood upright (mesh Z to world up). Radius 1.3 m, height 3.4 m. Colour `#CFC6AE`, alpha 0.32, spin 500 deg/s. In over 0.1 s, holds to 1.6 s, out over 0.4 s. The hero must stay readable through it: if he does not, lower alpha before anything else. |
| `eye_dust` | Billboards, new material `GFX/Materials/BoneStorm_Dust.mat` = copy of `A1/Demo/Materials/SmokeDiablo3.mat` (textured, eroding puffs: `A1/Textures/Shapes/Smoke17_1.png`) | Burst 14 at t = 0 from a 1.2 m circle at y 0.2. Size 0.9 to 1.4 m growing x1.5. Colour `#B5AA92` to `#6E6757`, alpha 0.45 to 0. Life 0.7 to 1.0 s. Outward 1.5 m/s, damped. |

**Layer B, one set per wave k (start delay `d`)**

| Name | Source | Settings |
|---|---|---|
| `bones_k` | Mesh particles, same four Dark Fortress bone meshes and Synty material as `eruption` | Burst 26 / 36 / 46 / 56. Emit on a circle of radius `r0`, height 0.3 to 2.2 m. Velocity over lifetime: radial `(R - r0) / 0.25` m/s for the first 0.25 s, then 0; orbital Y = `w`. Life 1.9 / 1.55 / 1.2 / 0.9 s (+0 to 0.15), so everything ends near 2.05 s. Longest side 0.20 to 0.45 m. Spin 500 to 1100 deg/s on a random axis. In the last 0.2 s: downward 3 m/s and size 1 to 0. Particle **Trails** on: lifetime 0.12 s, width 0.05 m, material `GFX/Materials/BoneStorm_Streak.mat` = copy of `A1/Demo/Materials/GhostTrail2.mat` tinted `#E9E4D4`, alpha 0.5 to 0. The streaks are what make the speed read. |
| `skulls_k` | Mesh particles, meshes `Assets/Synty/PolygonDarkFortress/Models/SM_Prop_Skull_01.fbx`, `SM_Prop_Skull_03.fbx`, `SM_Prop_Skull_05.fbx`, material from `.../PolygonDarkFortress/Prefabs/Props/SM_Prop_Skull_01.prefab`, unchanged | Burst 4 / 6 / 8 / 10. Same motion as `bones_k`, height 0.8 to 2.0 m, size 0.22 to 0.30 m, spin 200 to 400 deg/s (slow enough to read as a skull). |
| `splinters_k` | Mesh particles, meshes `GFX/Meshes/M_BoneChip.asset`, `GFX/Meshes/M_Shard.asset`, material `GFX/Materials/RegentBone_SpikeIvory.mat` | Burst 50 / 70 / 90 / 110. Same motion, speed +/-20%, height 0 to 2.6 m, size 0.05 to 0.12 m. Life as `bones_k` x0.8. |
| `gale_k` | One mesh particle, `A1/Meshes/Tornado1.mesh`, `BoneStorm_Gale.mat` | Upright. Radius grows `r0` to `R` in 0.25 s (ease out), height 2.6 m. Alpha 0.30 / 0.27 / 0.24 / 0.22. Spin in the direction of `w`, 300 deg/s. Out over its last 0.35 s; ends with `bones_k`. |
| `slam_k` | Billboards, `BoneStorm_Dust.mat` | At `d + 0.25` (the ring has arrived): burst 18 / 26 / 34 / 42 on a circle edge of radius `R`, y 0.3. Size 1.1 to 1.8 m, growing x1.5. Outward 2 m/s, up 0.6 m/s, damped. Life 0.6 to 0.9 s. Colour as `eye_dust`, alpha 0.5 to 0. This is the "weight": a wall of dust kicked up where the ring lands. |
| `grit_k` | Billboards, `A1/Demo/Materials/RandomBrokenPieces.mat` copied to `GFX/Materials/BoneStorm_Grit.mat`, tinted `#D8D0BA` | With `slam_k`: burst 30 / 40 / 50 / 60 on the same circle. Size 0.03 to 0.07 m. Up 2 to 4 m/s, outward 1 to 3, gravity 2. Life 0.5 to 0.8 s. |

**Layer C, the end (t = 1.9 to 2.4)**

| Name | Source | Settings |
|---|---|---|
| `clatter` | Mesh particles, `M_BoneChip`, `RegentBone_SpikeIvory.mat` | Burst 40 at t = 1.9 over a 9 m disc, from 1.2 to 2.2 m up, falling with gravity 2.5, one bounce on a ground plane (collision, bounce 0.3), size to 0 after 0.5 s. The storm visibly drops. |

**Hit feedback (code, small):** each pulse plays the existing `bone_chips` on up to 10 enemies it hit (nearest first), and the camera shake moves from one `Shake(2)` at release to `Shake(1)` on pulses 1 to 3 and `Shake(2)` on pulse 4.

**Colour summary:** bone `#E9E4D4` (pale, never yellow), dust `#B5AA92` to `#6E6757`, cracks `#15130F`. No glow, no light, no violet.

**Budget:** about 165 bone meshes, 28 skulls, 320 splinters, 4 + 1 funnel meshes, about 135 dust puffs over 2 s. GPU instancing on for the mesh particle renderers. If it costs more than 1.5 ms on the test machine, halve `splinters_k` first.

**Fallback if `Tornado1.mesh` reads as a cone and not a wall of wind at these proportions:** use the `SandWaves` particle layer of `A1/Demo/Prefabs/Sand Shield.prefab` (material `A1/Demo/Materials/SandWaves.mat`, copied and tinted `#CFC6AE`), scaled to the ring radius and flattened to 2.6 m high. Decide by looking at both in the sandbox; keep one.

**Acceptance (check in a player build, press R yourself):**
1. On empty ground with no enemies it still looks like a storm (rings of whipping bone, dust walls), not a UI ring.
2. A still frame at 0.6 s shows two rings turning opposite ways and at least four skulls.
3. The fourth ring's dust wall is at 9 m, where the last enemies are thrown.
4. The hero is visible through the eye for the whole cast.
5. Nothing is left on screen at 2.6 s except the fading crack.

---

## 3. All Sigils, worst first

Common findings (from `Hero.SigilResolve` and the prefab builder `GFX/Editor/GMFxBuild.cs`):

- Only Bone has its own effect. Frost plays `nova_frost` (Winter's Spear's ending and the Frost dominion), Hex plays `burst_hex` (the generic Collapse / dominion burst), Iron plays `burst_iron` + `crack` (Marshal's Muster, Sundering Verdict), Blood plays the Crimson Aegis break (`aegis.break` for the Knight, `burst_blood` otherwise).
- Sizes do not match the hit area: Frost draws about 4.5 m three times while it hits 4, 6 and 8 m; Hex draws about 4.5 m and hits 8 m; Blood draws 4 m for 0.3 s and hits 7 m; Iron draws about 4.5 m and hits 7 m.
- All four are thin line stamps (ring, cross, spokes) from the Sigil kit: the same language as curse marks and zone edges, so a once-per-28-seconds ultimate reads like a status tick.
- No Sigil capture exists in `Logs/knightmarch/20261209_125534`; the verdicts are from the prefabs and code.

New keys (all `GFX/Sigil/FX_Sigil_<key>.prefab`, authored at real size, scale 1, no tint): `lord_bone` (section 2), `lord_blood`, `lord_hex`, `lord_iron`, `lord_frost`. `Hero.SigilResolve` plays these instead of the borrowed ones; the borrowed prefabs stay untouched for their own skills. The four cast flashes (`frost_cast`, `hex_cast`, `blood_cast`, `iron_cast` at chest height) are dropped from the Sigils: each new effect has its own first beat.

| Rank | Sigil | Verdict |
|---|---|---|
| 1 | Bone Storm | Rejected by the owner. Section 2. |
| 2 | Red Tide (Blood) | Worst of the rest: another skill's effect, 0.3 s long, 4 m for a 7 m hit, nothing shows the heal. |
| 3 | Black Verdict (Hex) | The generic burst scaled x3: about half the hit radius, and nothing says "everything here is now Cursed". |
| 4 | Iron Oath (Iron) | Generic burst + a 2 m crack mark for the hardest hit in the set (x5 damage, 3 m throw). Ember-orange colour on a steel Domain. |
| 5 | Winter's Breath (Frost) | Best of the five because it already pulses three times, but it is Winter's Spear's ring replayed at one size while the hits grow. |

### 3.1 Red Tide — new concept: "Heartbeat"

Gameplay: at +0.15 s, 7 m radius, knock 1.5 m, Bleed, heal 20%.
Two beats, like a pulse: blood is wrenched **up** out of the ground round the hero, then thrown **out**, and a moment later a little of it runs **back** to him (the heal). Vertical first, so it cannot be mistaken for the Sorcerer's Red Tide skill (a ground wave that uses `Water Splash`) or the Aegis shell.

| t | Layer | Source | Settings |
|---|---|---|---|
| 0.00 | `well` | Ground decal, `A1/Textures/Shapes/Splash23.png` on new `GFX/Materials/RedTide_Pool.mat` (GMFxGround decal route) | Radius 2.6 m under the hero, `#2A0A14` with `#65253E` centre, alpha 0.8. In 0.06 s, holds to 1.2 s, fades 0.5 s. |
| 0.00 | `geysers` | Billboards stretched vertically, texture `A1/Textures/Shapes/Splash5.png` + `Splash7.png` (2x2 sheet), new `GFX/Materials/RedTide_Spout.mat` (AllIn1Vfx, alpha blended, erosion fade) | Burst 10, evenly on a 2.4 m circle. Each 0.7 m wide, rises to 2.4 m tall in 0.12 s, holds 0.05 s. Colour `#65253E`, lit edge `#8A2228`, shadow `#2A0A14`. |
| 0.15 | `spray` | Stretched billboards, `A1/Textures/Shapes/WaterSplash.png` (2x2 droplets) on `GFX/Materials/RedTide_Drops.mat` | Burst 120 from the top of the geysers (y 1.2 to 2.4). Outward 14 to 22 m/s, up 1 to 3, gravity 3, so they land between 4 and 7 m. Size 0.08 to 0.16 m, length scale 2.5. Life 0.35 to 0.5 s. Wine colours as above. |
| 0.15 | `collapse` | Same as `geysers` | The 10 columns fall to 0 height in 0.15 s. |
| 0.30 to 0.50 | `splats` | Ground decals, `A1/Textures/Shapes/Splash23.png` and `Splash11.png`, `RedTide_Pool.mat` | 22 splats at random points between 3.5 and 7 m, appearing over 0.2 s as the spray lands. Size 0.6 to 1.3 m, random yaw. Hold 1.8 s, fade 0.6 s. This is what marks the 7 m edge. |
| 0.35 to 0.85 | `return` | Stretched billboards, `A1/Textures/Shapes/Drop.png`, `RedTide_Drops.mat` | 28 drops, starting 3 to 6 m out at y 0.8 to 1.4, flying **inward** to the hero's chest at 9 m/s, each dying on arrival. Size 0.07 m. Only if the heal did something (hero was below full life). |
| per foe | existing `bleed_drip` | | On every foe hit, as now. |

Flag for the owner (not decided here): the Blood Sigil and the Sorcerer's Blood skill are both called "Red Tide".

### 3.2 Black Verdict — new concept: "The sentence falls"

Gameplay: at +0.15 s, 8 m radius, stagger, knock 1.5 m, Curse 10 s.
Light is pulled in for a breath, then a dark dome drops over 8 m, and a tongue of grave-light stands up on **every** foe it cursed before settling into the usual curse mark. The per-foe flames are the point: you see the verdict land on each of them.

| t | Layer | Source | Settings |
|---|---|---|---|
| 0.00 to 0.15 | `draw` | Layers `AbosrbMagicChargeUpLines` and `AbosrbMagicPieces` cut from `A1/Demo/Prefabs/Magic Explosive Spell.prefab` (their materials `AbosrbMagicChargeUpLines.mat`, `AbsorbMagicStreaks.mat`, `AbsorbMagicPieces.mat` copied to `GFX/Materials/Verdict_Draw*.mat`); cut the flares, the circle and `AbosrbMagicPiecesExplosion` | Streaks run inward from 5 m to the hero's raised weapon hand, 0.15 s. Colour `#8454CF` to `#2A163F`. |
| 0.15 | `dome` | Layers `DarkBackground` and `WaveBig` cut from `A1/Demo/Prefabs/Dark Magic Orb.prefab` (materials `A1/Demo/Materials/DarkBG.mat`, `WavePurple.mat` copied) | A dark half-sphere grows from 1 m to 8 m radius in 0.25 s and is gone by 0.5 s. Body near-black `#120A1C` at alpha 0.45, rim `#8454CF`. It must dim the ground inside, not hide the enemies. |
| 0.15 | `ground` | Ground decal, `A1/Textures/Shapes/Magic13.png` (veined) on new `GFX/Materials/Verdict_Ground.mat` | Radius 8 m. Veins `#8454CF` at 55% on `#0E0816`. Spreads with the dome (0.25 s), holds 0.6 s, fades 0.5 s. A texture, not a ring line. |
| 0.20 | `gravelight` (per foe, max 14, nearest first) | `A1/Demo/Prefabs/Blue Fire.prefab`, layers `BackgroundFire`, `FireSparks`, `Glow` only (cut `Smoke`, `StylizedSparks`, `DistortionSmoke`), materials copied and re-inked | At each cursed foe's feet: one flame 0.7 m tall (scale by foe height / 1.9), 0.7 s, core `#E6DCFF`, body `#B79AF0`, base `#5B3A9E`. Then the existing `curse_mark` takes over. |

### 3.3 Iron Oath — new concept: "Anvil"

Gameplay: at +0.15 s, 7 m radius, x5 damage, stagger, knock 3 m.
One instant, heavy blow: no spreading waves, no magic. A white-steel flash where the blade meets the ground, a sheet of sparks skimming out along the ground, slabs of dust thrown up behind it, cracks left in the floor.
Note: no Iron runes or Iron lords are in the current build data I read (`Domain.Iron` is the "no Domain" colour of Weapon Attack, Bulwark and Staff Bolt). If the Iron Sigil can no longer drop, skip this one.

| t | Layer | Source | Settings |
|---|---|---|---|
| 0.15 | `flash` | Billboard, `A1/Textures/Shapes/Impact20.png`, new `GFX/Materials/Oath_Flash.mat` (additive) | At the ground in front of the hero (0.8 m along the aim). Size 0.4 to 2.6 m in 0.08 s, gone by 0.14 s. `#F2F4F7`. |
| 0.15 | `cracks` | Ground decal, `A1/Textures/Shapes/GroundCrack9.png`, new `GFX/Materials/Oath_Crack.mat` | Radius 3.5 m, `#121316` lines. Instant, holds 2.5 s, fades 0.6 s. |
| 0.15 | `sparks` | Layer `Sparks` cut from `A1/Demo/Prefabs/Explosion Bomb.prefab` (materials `ExplosionSparks.mat`, `ExplosionStreaks.mat` copied to `GFX/Materials/Oath_Sparks*.mat`) | Flattened to the ground plane (y velocity x0.15). The front reaches 7 m in 0.22 s. Colour `#F4E3B8` to `#E8C98A` to `#6B5A3A` (pale gold; no orange, no red). |
| 0.17 | `stones` | Layer `Stones` from the same prefab (`A1/Demo/Materials/Stones.mat` copied, tinted `#8C8778`) | Burst 40 between 1 and 5 m, up 3 to 6 m/s, gravity 2.5, life 0.6 to 0.9 s. |
| 0.20 | `dustwall` | Billboards, `GFX/Materials/BoneStorm_Dust.mat` re-tinted as `Oath_Dust.mat` (`#9AA3AE` to `#5C6068`, steel grey, cooler than the bone dust) | Burst 40 on a 6.5 m circle, size 1.4 to 2.2 m, outward 3 m/s, life 0.7 to 1.0 s. |
| 0.15 | camera | | `Shake(3)` as now. |

Cut from `Explosion Bomb`: `GlowSphere`, `LightRays`, `LateEmbers`, `xShapeImpact`, `LateSmoke`, `ShockwaveDistortion`, `Burnmark`, `Shockwave`, `SmokeFlame`, `Glow`, `SmokeSide`, `SmokeTop` (only `Sparks` and `Stones` are kept).

### 3.4 Winter's Breath — new concept: "Three breaths"

Gameplay: three pulses at 0.10, 0.40, 0.70 s, radius 4, 6, 8 m, Chill 4.
Nothing orbits and nothing spikes (that is Bone Storm and Rime Stomp). A breath goes **straight out**: a low white front of freezing air rolls to the ring's edge, snow is driven flat along the ground with it, and the floor behind it is left white with hoarfrost. Three breaths, each further.

Per breath k (start `d` = 0.10, 0.40, 0.70; radius `R` = 4, 6, 8):

| Layer | Source | Settings |
|---|---|---|
| `front_k` | Billboards, texture `A1/Textures/Shapes/Smoke13.png` (2x2) on new `GFX/Materials/Breath_Fog.mat` (AllIn1Vfx, alpha blended, erosion) | Burst 24 / 34 / 44 on a 1 m circle at y 0.3, outward at `R / 0.28` m/s with strong damping so they stop at `R`. Size 1.0 to 1.6 m, growing x1.6. `#EAF6FF` to `#A9D2F0`, alpha 0.38 to 0. Life 0.7 to 0.9 s. |
| `snow_k` | `PFX/Prefabs/FX_Blizzard_Snow_01.prefab`, layer `FX_Blizzard_Snow_01` only (cut `FX_Blizzard_Cloud_01`), Synty material unchanged | Re-shaped to emit from the hero outward in all directions, 60 flakes per breath, 14 to 20 m/s, flat (y within +/-0.4 m of 0.8), life `R / 17` s. |
| `rime_k` | Ground decal, `A1/Textures/Shapes/GroundCrack5.png` (reads as frost cells) on new `GFX/Materials/Breath_Rime.mat` | Radius `R`. `#DDF0FF` at alpha 0.5 on nothing (no dark disc). Spreads from the previous radius to `R` in 0.28 s; all three hold until 2.6 s, then fade over 0.8 s. Random yaw each. |
| `glint_k` | Billboards, `A1/Textures/Shapes/Glitter.png`, new `GFX/Materials/Breath_Glint.mat` (additive) | 12 / 18 / 24 short twinkles (0.25 s) scattered on the newly frosted band, `#FFFFFF`. |

Chilled enemies keep the existing FrostSkin; nothing new per foe.

---

## 4. Rune effects on the weapon

### 4.1 Structure (replaces the two LineRenderer bands and the 8-station fire)

Everything hangs off the measured blade that `RuneBladeGlow.Blade.Measure` already gives: `a` = blade start (30% up from the pommel, i.e. just above the guard), `b` = tip, `L` = |b - a|, `W` = blade width (keep the 0.08 to 0.32 m clamp). The staff uses `Blade.FromStaffSockets` (shaft socket to head socket, 0.25 m) with `W` = 0.065 m. One set of parts per weapon:

1. **Sheath**: up to two ribbon meshes (reuse the `Ribbon` mesh code in `RuneBladeGlow`), 12 segments from `a` to `b`, camera-facing, `u` along the blade, `v` across. Material = an `AllIn1Vfx` instance that scrolls along the blade. This is what makes the effect **continuous**: one strip of flame or light, not sprites.
2. **Shed**: ONE particle system per particle kind, shape **Single Sided Edge** of length `L` laid along the blade, parented to the weapon, simulation space **World** (so embers and souls are left behind on a swing). Emission is rate over time + rate over distance.
3. **Seat glow**: one soft billboard (`A1/Textures/Shapes/Glow4.png`, additive) of 1.5 x `W` at each socketed rune's place (hilt socket at 15% of the blade, tip socket at 85%), in that rune's colour, alpha 0.5.

Budget per weapon: 2 ribbons, at most 3 particle systems, at most 90 live particles, at most one point light.
`PrepareWeaponFire`, `RuneWeaponFire` and `FxPool.PlayRuneWeaponFire` go away; the `Real Fire.prefab` reference in `RuneTabArt.weaponFire` is no longer used on weapons.

Where two runes differ, the sheath of the hilt rune owns the lower part and the tip rune's the upper part, with a 30% cross-fade in the middle (vertex alpha), **plus** the pair's own fusion layer and rules in 4.4, which run the whole length. Hilt/tip order only decides which end is which.

New materials are saved under `GFX/Materials/RuneBlade_*.mat`, new shed prefabs under `GFX/Runes/`.

### 4.2 Single runes

**Blood — "Pyre edge" (one continuous flame)**

| Part | Source | Settings |
|---|---|---|
| Sheath 1, `flame_body` | `GFX/Materials/RuneBlade_Flame.mat` = copy of `A1/Demo/Materials/FireTrail.mat` (texture `A1/Textures/Trails/FlameTrail4.png` + its two scrolling noises) | Width 2.4 x `W` (at least 0.20 m), centred on the blade so flame licks out of both edges. Texture tiles 1.5 times along `L`, scrolls hilt to tip at 1.1 tiles/s. Colours keep today's approved grading: hot `(1.5, 1.08, 0.42)` on the blade line, body `(1.0, 0.45, 0.055)`, dark edge `(0.62, 0.075, 0.012)`. Alpha 0.9. Starts at `a`, tapers to 0.6 x width at the tip and overshoots the tip by 0.10 x `L` as a pointed tongue. |
| Sheath 2, `flame_lick` | Same material, second instance `RuneBlade_FlameLick.mat` with texture `A1/Textures/Trails/FlameTrail1.png` | Width 3.6 x `W`, alpha 0.45, scroll 1.7 tiles/s. Every vertex is pushed 0.5 x `W` along **world up**, so the outer flame always rises whatever way the blade points. This is the flicker; body + lick together read as one fire. |
| Shed, `embers` | `GFX/Materials/RuneBlade_Ember.mat` = copy of `A1/Demo/Materials/EmberSparks.mat` | 14 per second + 6 per metre moved. Size 0.015 to 0.035 m. Up 0.6 to 1.2 m/s, noise 0.3. Life 0.5 to 0.9 s. `(0.9, 0.25, 0.08)` to `(0.5, 0.07, 0.035)` to clear. Max 30. |
| Heat | One point light on the blade's middle | `#FF8A2A`, range 2.2 m, intensity 0.8, flicker +/-15% at 9 Hz. Battle and map only, never in the UI picture. If the URP asset has no spare per-object light, drop it; do not raise the limit. A heat-haze layer is only allowed if the URP Opaque Texture is already on (check `Assets/Settings`); do not turn it on for this. |

The sword stays visible: the hot line sits on the steel and the flame is at most about 2.4 blade-widths wide, where today's plumes were wider than the hero's head.

**Bone — "Ossuary light" (white–pale glow, small skulls fading off it)**

| Part | Source | Settings |
|---|---|---|
| Sheath 1, `pale_glow` | New `GFX/Materials/RuneBlade_Pale.mat` (AllIn1Vfx, additive): main texture `A1/Textures/Trails/GlowTrail.png`, distortion noise from `A1/Textures/Trails/SmokeTrail7.png` scrolling at 0.25 tiles/s | Width 1.9 x `W`. Core `#F4F1E6`, edge `#C9D3D6` (white going cold grey: **no yellow**; the old `#E5D8B3` is retired for weapons). Alpha 0.55, breathing between 0.8 and 1.0 of that at 0.5 Hz. |
| Sheath 2, `grave_mist` | New `GFX/Materials/RuneBlade_Mist.mat` (alpha blended), texture `A1/Textures/Trails/SmokeTrail9.png` | Width 3.0 x `W`, alpha 0.22, scroll toward the tip at 0.4 tiles/s, pushed 0.3 x `W` along world up. `#DDE3E0`. |
| Shed, `skull_souls` | New `GFX/Materials/RuneBlade_Skull.mat` (AllIn1Vfx, alpha blended with a little glow, erosion fade using `A1/Textures/Noise/Noise11.png`), texture `Assets/Synty/InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Greeble_Skull_04.png` (use it as it is imported; do not change its import settings) | 1.6 per second, max 8 alive. Billboard, upright (start rotation within +/-12 degrees, no spin). Size 0.09 to 0.14 m in battle. Leaves the blade along world up at 0.35 to 0.55 m/s with 0.1 m/s sideways drift, noise 0.15. Life 1.4 to 2.0 s. Size x0.7 to x1.15 over life. Alpha 0 to 0.85 by 12% of life, 0.6 at 60%, 0 at the end, eroding as it goes. Tint `#EEF0EA`. Particle Trails on: lifetime 0.45 s, width half the skull, material `GFX/Materials/RuneBlade_SoulTail.mat` = copy of `A1/Demo/Materials/GhostTrail.mat` tinted `#D9E4E6`, alpha 0.5 to 0. Each skull is a small soul with a tail, drifting up and thinning out. |
| Shed, `bone_motes` | `RuneBlade_Ember.mat` re-tinted as `RuneBlade_Mote.mat` `#F4F1E6` | 6 per second, size 0.01 to 0.02 m, up 0.2 m/s, life 0.8 s. Max 12. |

If the skulls are not readable as skulls at battle distance in a player screenshot, raise their size toward 0.18 m before raising their number.

**Frost — "Rime edge" (fix)**: today's flat blue band has no cold in it. Frost is the one that **falls**.

| Part | Source | Settings |
|---|---|---|
| Sheath 1, `rime` | `GFX/Materials/RuneBlade_Rime.mat` = copy of `A1/Demo/Materials/IceShotTrail.mat` | Width 1.6 x `W`. Core `#E8F6FF`, body `#74BFF4`, edge `#2E6FA8`. Scroll 0.15 tiles/s (almost still: it is ice). Alpha 0.6. |
| Shed, `vapour` | New `GFX/Materials/RuneBlade_Vapour.mat`, texture `A1/Textures/Shapes/Smoke4.png` | 7 per second. Size 0.10 to 0.18 m. World **down** 0.25 to 0.40 m/s. Life 0.9 to 1.3 s. `#CFE9FA`, alpha 0.22 to 0. Max 12. |
| Shed, `glints` | `A1/Textures/Shapes/Glitter.png`, additive | 5 per second on the blade, no velocity, 0.3 to 0.5 s twinkle, size 0.05 m. |

**Hex — "Witch-light" (fix, stays violet)**: today's flat violet band. Hex becomes a dark-cored flame that crawls along the steel and does not rise.

| Part | Source | Settings |
|---|---|---|
| Sheath 1, `shadow` | New `GFX/Materials/RuneBlade_HexShadow.mat` (alpha blended), texture `A1/Textures/Trails/SmokeTrail12.png` | Width 2.0 x `W`, `#1A0F2B`, alpha 0.5, scroll 0.3 tiles/s. Drawn under the next one. |
| Sheath 2, `witchlight` | New `GFX/Materials/RuneBlade_HexLight.mat` (additive), texture `A1/Textures/Trails/FlameTrail7.png` (bright outline, empty middle) | Width 2.2 x `W`, scroll 0.45 tiles/s hilt to tip. Rim `#8454CF`, hot spots `#B79AF0`. Alpha 0.8. |
| Shed, `motes` | `RuneBlade_Mote.mat` tinted `#9B6BE0` to `#4A2A5E` | 5 per second, size 0.015 to 0.03 m, slide toward the tip at 0.4 m/s then curl off, life 1.0 s. |
| Shed, `glyph` | Texture `GFX/Textures/T_Runes.asset` (the game's own rune glyphs), additive | One glyph every 1.2 s beside the socketed rune's seat, 0.06 m, 0.5 s, `#B79AF0`. |

Black Draught (the 6 s after a flask): keep the existing behaviour, driven by `draughtGlow`: `witchlight` width x1.3 and alpha up to 1.0, motes x3.

### 4.3 Same-Domain doubles

| Pair | Look |
|---|---|
| Blood + Blood, "Bonfire blade" | `flame_body` width x1.35, `flame_lick` width x1.6 and pushed 0.9 x `W` up, tip tongue 0.18 x `L`. Hot colour x1.25. Embers 28/s + 12/m, max 50. Add ONE edge emitter of flame cards along the whole blade: texture `A1/Textures/Shapes/Fire21.png` (2x2), material copy of `A1/Demo/Materials/FireReal.mat`, 26 per second, size 0.22 to 0.34 m, life 0.35 to 0.55 s, rising 0.8 m/s. At that rate and overlap they merge into one crown of fire; if separate flames can be counted in a still frame, raise the rate and lower the size. Light intensity 1.2. |
| Bone + Bone, "Ossuary" | `pale_glow` alpha 0.75, width 2.3 x `W`. Skulls 3 per second, max 14. Every 4 s one large skull (0.24 m, life 2.4 s, alpha peak 0.5) forms above the tip and fades. |
| Frost + Frost, "Deep winter" | `rime` alpha 0.8 and run down over the guard (start at 15% instead of 30%). Vapour 14/s, glints 10/s. Add snowflakes: `A1/Demo/Materials/SnowFlakes.mat` copy, 3 per second falling at 0.5 m/s, size 0.03 m. |
| Hex + Hex, "Black verdict" | `shadow` alpha 0.7, `witchlight` width 2.8 x `W`, glyph at both seats every 0.8 s, motes 10/s. |

### 4.4 Mixed pairs (each has one fusion idea)

| Pair | Name | The combined look |
|---|---|---|
| Blood + Bone | **Pyre of souls** | The flame sheath runs the **whole** blade (both halves), with `pale_glow` under it at alpha 0.4. The flame's hot colour becomes bone-white `#F4F1E6` (white-hot crown, orange body). Skull souls rise **through the fire**: born warm `#FFB36B`, cooled to `#EEF0EA` by 40% of life, rising faster (0.7 to 1.0 m/s, lifted by the heat), 2 per second. Half the embers become white ash (`A1/Demo/Materials/Ash.mat` copy, `#E9E4D4`). |
| Frost + Blood | **Quenched steel** | Fire on the Blood rune's half, rime on the Frost rune's half. Where they meet (the middle 30%) the blade **steams**: `RuneBlade_Vapour.mat`, 10 per second, size 0.12 to 0.22 m, rising 0.5 m/s, life 0.8 to 1.2 s, white `#F2F6F8` at alpha 0.3. Flame height x0.8. Frost glints run the whole blade. |
| Frost + Bone | **Grave frost** | The whitest, coldest weapon. `pale_glow` whole blade with its edge colour changed to `#74BFF4`. Skull souls tinted `#D6ECFA`, rising slowly (0.25 m/s), while vapour falls: the two directions are the look. Glints 5/s. |
| Hex + Blood | **Witchfire** | Flame sheath the whole blade, re-graded: base `#3A1A5E` (violet), body `#B03A2E`, tips `#FF9A3C`; scroll slowed to 0.8 tiles/s; `shadow` ribbon under it. Embers alternate violet `#9B6BE0` and orange. Rune glyph flickers at the Hex seat. |
| Hex + Bone | **Hexed relic** | `pale_glow` whole blade with `witchlight` (alpha 0.5) drawn over it as violet veins. Skull souls keep their pale faces but their tails go violet (`#EEF0EA` to `#8454CF` to clear). Glyph at the Hex seat. |
| Frost + Hex | **Black ice** | `rime` whole blade over the `shadow` ribbon, so the ice has a dark heart. Vapour is born `#CFE9FA` and turns `#6E4FB0` as it falls. Glints and violet motes alternate. |

Seating the second rune (the moment a pair is made, `Change.SeatHilt` / `SeatTip` with the other socket full): the new rune's sheath sweeps in as today, then a 0.35 s brightening (x1.8) runs hilt to tip across both, and each shed system bursts 20 particles once. No ring, no text.

### 4.5 Sorcerer staff

The same parts, on the staff's head segment (shaft socket to head socket). Sheath widths use `W` = 0.065 m, so sheaths are 0.12 to 0.25 m wide and 0.25 m long: on a staff that reads as the **head** being wrapped. Add one more part so the staff has presence in battle:

- `crown`: the Blood flame, Bone glow, Hex witch-light or Frost rime also stands 0.34 m (one rune) or 0.50 m (two of the same) above the head socket along world up, as one extra ribbon 0.16 / 0.22 m wide with the same material. Mixed pairs: the head rune owns the crown, the shaft rune owns the wrap, the pair's fusion rule from 4.4 applies to the shed particles.
- Skull souls on a Bone staff leave from the head, 1.2 per second, size 0.08 to 0.12 m.
- This replaces `staff.glow` (`FX_GlowSpot_02`) and `staff.motes` (`FX_Magic_Lights_01`) and the three fire stations in `RuneStaffFire`. The gem tint on the head and the shaft stone (`_Gem`, `_Edge`) stay.

### 4.6 The rune window and the reward picture

Used by `GMRunesScreen.Sword.cs` (`SwordView`) and `GMRewardScreen.Weapon.cs` through `RuneBladeGlow.SetPreviewBlade` / `SetPreviewStaff` and `Draw(camera, previewFaceZ)`.

- Same parts and numbers; particle systems run on **unscaled time** (the game is paused there).
- The weapon lies horizontal and the camera is orthographic: "world up" is screen up, so flames rise up the picture and vapour falls down it. Lay the sheaths in the picture plane (`previewFaceZ`) as the fire is today.
- The picture is drawn into a render texture for a `RawImage`. Additive layers must not write alpha (keep the existing `_ColorMask` trick used for the fire); the alpha-blended ones (skulls, mist, vapour, Hex shadow) must be checked against the panel: if they punch holes or vanish, give those materials the same colour-only write in the picture and accept them as additive there.
- Framing already ignores particle bounds (`RewardWeaponStage.Frame` uses mesh renderers only): keep it that way so effects never change the zoom.
- Skulls in the picture: size 0.5 x `W` of the pictured weapon, max 6.

### 4.7 Acceptance for the weapons (player build, own screenshots, each pair)

1. Blood, one rune: in a still frame nobody can count flames. One strip of fire from guard to tip.
2. Blood, two runes: clearly taller than one, still one fire, sword still visible.
3. Bone: white–pale, not beige. At least one skull visible in any one-second window in battle, readable as a skull in the rune window.
4. All six mixed pairs and four doubles captured in the rune window and in battle, Knight greatsword and Sorcerer staff: 20 looks, 40 shots. Each pair can be told from its two singles at a glance.
5. No violet anywhere unless a Hex rune is socketed.
6. Swing the sword: embers, souls and vapour trail behind; the sheath stays on the blade.
7. Frame time: no measurable change with the hero alone (under 0.2 ms).

---

## 5. Build order suggested

1. Rune weapons: Blood single (the owner's sharpest note), then Bone single, then the pairs, then Frost / Hex fixes, then the staff, then the two UI pictures.
2. Bone Storm.
3. Red Tide, Black Verdict, Winter's Breath, Iron Oath (in that order; skip Iron if it cannot drop).

Put each in the sandbox exe on its own first (the sandbox opens straight on the piece under review), test by pressing the keys yourself with and without skeletons, and check in a player build before showing.

## 6. Open points for the owner

1. "Red Tide" names both the Blood Sigil and a Sorcerer skill; "Bone Storm" is also the name of Marrow Shards' mastery in `SkillTracks.cs`.
2. Is the Iron Sigil still obtainable? If not, Iron Oath is not built.
3. Bone on weapons moves from beige `#E5D8B3` to white–pale `#F4F1E6`. Swing trails and UI rune stones keep their current colour unless asked.

## 7. Owned files used (index)

- AllIn1 materials copied: `FireTrail.mat`, `FireReal.mat`, `EmberSparks.mat`, `Ash.mat`, `GhostTrail.mat`, `GhostTrail2.mat`, `IceShotTrail.mat`, `SnowFlakes.mat`, `SmokeDiablo3.mat`, `RandomBrokenPieces.mat`, `13_tornado_Ext.mat`, `Stones.mat`, `DarkBG.mat`, `WavePurple.mat`, `SandWaves.mat` (fallback), all in `A1/Demo/Materials/`.
- AllIn1 textures: `Trails/FlameTrail1.png`, `FlameTrail4.png`, `FlameTrail7.png`, `GlowTrail.png`, `SmokeTrail7.png`, `SmokeTrail9.png`, `SmokeTrail12.png`; `Shapes/Fire21.png`, `Glow4.png`, `Glitter.png`, `Smoke4.png`, `Smoke13.png`, `Smoke17_1.png`, `GroundCrack5.png`, `GroundCrack9.png`, `GroundCrack10.png`, `Splash5.png`, `Splash7.png`, `Splash11.png`, `Splash23.png`, `WaterSplash.png`, `Drop.png`, `Impact20.png`, `Magic13.png`; `Noise/Noise11.png`, all in `A1/Textures/`.
- AllIn1 prefabs (layers cut out of them): `Magic Explosive Spell.prefab`, `Dark Magic Orb.prefab`, `Blue Fire.prefab`, `Explosion Bomb.prefab`, `Sand Shield.prefab` (fallback), in `A1/Demo/Prefabs/`. Mesh `A1/Meshes/Tornado1.mesh`.
- Synty: `Assets/Synty/InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Greeble_Skull_04.png`; `Assets/Synty/PolygonDarkFortress/Models/SM_Prop_Bone_01..03.fbx`, `SM_Env_Bones_Ribs_01.fbx`, `SM_Prop_Skull_01.fbx`, `SM_Prop_Skull_03.fbx`, `SM_Prop_Skull_05.fbx` (with their prefabs' own materials); `PFX/Prefabs/FX_Blizzard_Snow_01.prefab`.
- The game's own: `GFX/Meshes/M_BoneChip.asset`, `M_Shard.asset`; `GFX/Materials/RegentBone_SpikeIvory.mat`; `GFX/Textures/T_Runes.asset`; `GFX/Shaders/GMFxGround.shader`; existing keys `bone_chips`, `bleed_drip`, `curse_mark`.
- Nothing from Hovl is needed for these pieces, and nothing has to be bought.
