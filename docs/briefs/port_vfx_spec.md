# Knight VFX retune spec: port the authored look into the game

Design only. Scope: every row of "Knight effects and source mapping" in `looks_codex_report.md`.
Goal: the game shows the pack effects close to how they were authored (layered streaks, shards, sparks, a little mist) instead of one flat-coloured band, while every enemy stays readable.

**What this is based on.** `FxPool.cs`, `KnightFx.cs`, `KnightFxBuild.cs`, the report table, and the three before/after pairs in `Builds/Sandbox_Looks/Shots2` (Rime Sweep, Shatterblow, Marking Thrust). I did not open the prefabs, so layer names are the ones registered in `KnightFxBuild`; any other layer is handled by its class (section 1.1). The other 16 rows have no shots: their numbers come from the class rules and need one sandbox pass each before they ship.

**What the shots show.**
- Rime Sweep AFTER: layered white streaks, shards and sparks read far better than the flat blue band. The frost mist is the problem: it hangs at chest height over all five skeletons and washes them to about half contrast.
- Shatterblow AFTER: same shape as BEFORE, paler. The slash column is about 14% of the frame and crosses the hero. No mist problem.
- Marking Thrust AFTER: the streak is white and the tip sparkle is blue. The violet curse identity is gone, so this one needs its tint.

---

## 1. Global rules

### 1.1 Layer classes

Sort every layer of every source prefab into one class. The class sets the default; the skill sections only list exceptions.

| Class | How to recognise | Default |
|---|---|---|
| Blade / streak | mesh slash, trail, `Slash*`, `Cut`, `Trail`, `fin_streak`, `fin_line` | Keep as authored: colour gradient, emission, size, lifetime |
| Shard / debris / chips | mesh or small sprite pieces, `Shard*`, `Debris*`, `chips`, `clods`, `crumbs`, `Spikes` | Keep as authored, including burst counts and sub-emitters |
| Sparks | `Sparks*`, `fin_sparks` | Keep as authored |
| Flash / glow | additive billboard at the contact point, `fin_flash`, `burst`, `star` | Keep, under the flash limits in 1.4 |
| Smoke / mist / dust | soft alpha-blended billboards, `*Smoke*`, `*Mist*`, `*Dust*`, `*Fog*` | Keep, under the smoke limits in 1.3 |
| Ground mark | flat on the floor, `FX_GroundCrack_01`, `*_Ground_*` | Keep if it passes `DisallowedGroundLayer` |
| Light | `Light` component or particle Lights module | Off, except the three named in 1.4 |

### 1.2 FxPool and KnightFx trims: remove or keep

**Remove (these make the flat look):**

| Trim | Where | New rule |
|---|---|---|
| Layer whitelist | `KnightFxBuild.Kits` layers + `Configure` | Turn into a blacklist. All layers play unless the skill section cuts them or `DisallowedGroundLayer` rejects them. The build check still fails on a missing prefab. |
| Material replacement | `PaintRenderer` swaps pack materials for `GMFxSprite` / `GMFxFacet` | Pack layers keep their own pack material. Only the home-made Sigil / Hewn / Brushwork layers keep the GM shaders, because their colour is shader data. |
| Forced `_Emission` .65 / .18 | `PaintRenderer`, Hovl meshes | Authored emission, capped at 1.0. Slash smoke keeps the .18 cap. |
| White start colour + own gradient | `KnightFade`, `SetData`, `Gradient` | Authored start colour and colour-over-lifetime on pack layers. Stays only on the Sigil arc (`PlayKnightArc`) and Sigil sprites, where the colour channels carry sweep data. |
| Single forced burst | `KnightBurst`, `ConfigureParticles` (rate over time 0, bursts moved to t=0) | Authored bursts, burst times and rate over time. Only `loop = false` and rate-over-distance 0 stay. |
| Lifetime and size override | `KnightParticle`, `startLifetime = span` | Authored lifetime and size curves, clamped by 1.3 and by each skill's cap. Never raised. |
| Trails and sub-emitters off | `Configure` | On, as authored. Sub-emitters are where the shard and debris layers come from. |
| Flat tint on every system | `FxPool.PlayInstance` tint, `Palette` | See 1.5. No tint unless the skill section says so. |
| Small-mask size divide | `Configure`, masks at or under 256 px | Remove. Authored sizes scale with the prefab. |

**Keep:**

- `DisallowedGroundLayer` exactly as is (no arrows, chevrons, runes, glyphs, ritual circles). Owner rule.
- Scripts, audio, colliders and pack animators removed; `playOnAwake` off; `loop` off; `prewarm` off.
- Lights off by default (exceptions in 1.4).
- Pool life per call, `scaleCap` per kit, `Size` (k_wave 0.9), `KeepScale`, the budget of 220, hit caps (10 foes, 8 for Red Harvest), mute rules, floor seating of ground marks, blade seating and sweep timing in `KnightFxMotion`.
- `Dim` 0.9 on `k_slash` and `k_hit` only. Do not add new entries; brightness is handled by 1.4.
- `WineInk` for blood on Sigil sources.
- Local simulation space on the layers seated on the blade (they must follow the swing). Other layers use the authored space.

### 1.3 Smoke, mist and dust limits (the enemy-readability rule)

A layer counts as "high" if any particle rises above 0.5 m (skeleton knee). Otherwise "low".

| | High (can cross a body) | Low (ground-hugging) |
|---|---|---|
| Peak alpha | 0.22 | 0.45 |
| Lifetime | 0.30 s | 0.60 s |
| Particle size | 0.9 m | 1.6 m |
| Particles alive | 6 per emitter | 12 per emitter |
| Fade-out starts by | 40% of life | 50% of life |
| Top of the cloud | no limit, but see alpha | 0.5 m |

- Colour stays as authored (or tinted per 1.5). Value is capped at 0.75 so mist never reads as a white sheet.
- Mist sits on the path of the motion (the arc edge, the crack line, the landing ring). It never fills the inside of an arc or zone.
- A skill that hits more than one enemy gets one mist emitter for the cast, not one per enemy.
- If a layer cannot meet the high limits, lower it to the ground or cut it.

### 1.4 Brightness, flashes and lights

- Pure-white pixels: at most 2% of the frame at the peak (same target as the lighting spec).
- Flash / glow billboard: at most 1.2 m across, 0.12 s, peak alpha 0.6. One per contact point.
- Lights: off for everything except three single-moment events, each one point light, no shadows, range 3 m, on for 0.12 s, intensity no higher than gives +15% luminance on the ground at 1 m:
  Shatterblow frozen burst, Headsman's Leap landing, Grave Quake plant. If any of them lifts the frame's white pixels above 2%, turn it off.
- No lens flares, no camera shake from pack scripts.

### 1.5 Tint rule

- Default: pack colours, untouched.
- A tint is used only where the section says "Tint: yes". Identity colours:
  - Ice: highlight `#CFEFFF`, body `#4A90C4`, shadow `#1E4E7A`
  - Curse: highlight `#D9CCFF`, body `#7B4FD6`, shadow `#2E1A5C`
  - Blood: highlight `#F0D9DE`, body `#8A2A40`, shadow `#4A1022`
- A tint is a hue shift, not a repaint: multiply the authored colour gradient by the body colour and keep the authored value and alpha curves. The brightest 15% of a blade core stays near white (the steel edge). Sparks take the highlight colour. Smoke takes the shadow colour.
- Never one flat colour for all systems of an effect.

### 1.6 Screen-cover limits and how to measure

Measure in the looks sandbox at 1920x1080, gameplay camera, on the peak frame, against the same frame from `FxPool.CaptureWithoutEffects`.

- **Touched**: pixels whose colour changes by more than 10%.
- **Solid**: pixels where the effect hides more than half of what is behind it.
- **Enemy test (applies to every skill)**: for each enemy inside the effect, at least 70% of its pixels change by less than 25% in luminance. No enemy may fail for longer than 0.10 s.
- Default caps unless the section says otherwise: touched 25%, solid 8%, time above half the peak 0.20 s.
- The hero may be crossed by a blade layer for at most 0.10 s.

### 1.7 Owner rules restated

One effect per skill, never shared between two skills (the duplicate-GUID check in `KnightFx.Begin` stays). Slashes follow the real blade path. No ground arrows or chevrons. Serious tone: no rainbow sparks, no star sprites, no bounce. A rejected look is replaced by a new idea, not enlarged.

---

## 2. Per skill

Format: **Keep** (as authored) / **Limit or cut** / **Tint** / **Cover** (touched, solid, time).

### Rime Sweep: `rimesweep.primary / .foe / .ground`
- **Keep**: all `Sword Slash 13` streak layers (`Sword Slash 13`, `Slash2`), its `Sparks` and its ice-shard layers, authored colours, emission (cap 1.0) and sizes. Life .34 s, scale 1.2 (cap 1.4). `frost_hit` burst and chips per foe, .55 s.
- **Limit**: `SlashSmoke` and any other mist is the layer that hid the skeletons. High-smoke limits, tightened: alpha 0.18, life 0.25 s, size 0.8 m, 5 particles, only on the outer 25% of the arc radius, trailing the blade by at most 20 degrees. `gs_dust_wave` wake: low-smoke limits, 9 pieces, alpha 0.40, top at 0.4 m, .50 s.
- **Tint**: yes, ice, light touch. The authored white streaks already read as frost; only the body and shadow tones shift to ice-blue. Do not bring back the saturated blue band.
- **Cover**: touched 30%, solid 8%, 0.20 s.

### Shatterblow: `shatterblow.blade / .primary / .foe / .frozen`
- **Keep**: `Sword Slash 8` with `Trail`, `Cut`, `Sparks` as authored, life .18 s. All `ShardIce_Shooting_01` shard and debris layers along the ground row (the row placement stays; the travelling carrier stays replaced). `frost_hit` `star` and `spikes`, .16 s. Full `ShardIce_Explosion_01` on a frozen target, .70 s, sub-emitters on.
- **Limit**: slash body peak alpha 0.70 so the hero shows through; column no wider than 0.9 m in the world (about 10% of the frame). `Dust_Trail` and `Blast_Trail`: low smoke, alpha 0.35, life .38 s, size 0.6 m. Explosion mist: high smoke, alpha 0.20, 0.25 s. Shards fly no higher than 1.6 m.
- **Tint**: yes, ice. Synty ice is already ice-blue: tint the Hovl slash only; leave the Synty shards in pack colours.
- **Light**: allowed on the frozen burst (1.4).
- **Cover**: touched 20%, solid 10%, 0.15 s (blade); frozen burst touched 6% per target.

### Marking Thrust: `markingthrust.primary / .tip / .foe`
- **Keep**: `swing_sword_thrust` `fin_streak` (Sigil, shader colours), life .20 s. Hovl `Prick 5` with all layers (`Prick 5`, `Trail`, `Sparks`) at the wrapper's 0.65 size, replacing the flat purple disc of the Step8 wrapper. `curse_hit` burst and chips per foe, .50 s.
- **Limit**: no smoke in this skill. Tip flash 0.8 m, 0.10 s. The mark left on the foe must not cover the head or ribcage: 0.35 m, alpha 0.6.
- **Tint**: yes, curse violet, on streak, tip and sparks. Untinted it reads white and blue (ice). Streak core stays near white.
- **Cover**: touched 6%, solid 2%, 0.12 s.

### Headsman's Leap: `headsmansleap.primary / .foe` (`.ground` stays omitted)
- **Keep**: `Spikes attack` radial `Spikes`, `SparksLong` and any shard layers as authored, life .45 s, scale 1.4 (cap 1.5). All In 1 `Purple Impact` with `Sparks` per foe in pack colours, .20 s, scale .60, 30 ms delay.
- **Limit**: `SmokeDark`: low smoke only, alpha 0.40, life 0.45 s, size 1.2 m, top at 0.5 m, in a ring at the landing radius, not a filled disc. Spikes no taller than 1.1 m so skulls stay above them.
- **Tint**: yes, curse violet, on the Hovl spikes and sparks only (pack default would not read as curse). `Purple Impact` is already purple: no tint.
- **Light**: allowed on landing (1.4).
- **Cover**: touched 22%, solid 6%, 0.20 s.

### Rending Flurry: `rendingflurry.primary / .foe`
- **Keep**: `Sword Slash 11` with all streak layers and `Sparks`, two opposed cuts on their own blade seats and times (first cut held .74 s then faded, second .24 s; the hold stays, it is the skill's signature). `hit_sword_crit` `fin_line` and `fin_sparks`, .20 s.
- **Limit**: `SlashSmoke`: high smoke, alpha 0.20, life 0.25 s, 4 particles per cut, emission .18. During the held first cut the streak drops to alpha 0.5 after 0.20 s.
- **Tint**: yes, blood. Pale steel core, wine body. Sparks dark crimson, not bright red.
- **Cover**: touched 18%, solid 6%, 0.20 s per cut; held cut solid 3%.

### Bonebreaker: `bonebreaker.primary / .boot / .foe`
- **Keep**: `gate_open` `dust` and `fall` as the low sliding kick dust (flatten and slide stay: they match the verb). Fantasy Rivals `FX_Sparks_01` in pack colours with authored count, 30 degree cone, .30 s. `bone_chips` at double burst, .60 s.
- **Limit**: dust is low smoke: alpha 0.40, top at 0.45 m, life 0.55 s, size 1.0 m. Chips fly no higher than 1.4 m.
- **Tint**: no. Bone and dust colours as authored.
- **Cover**: touched 10%, solid 3%, 0.25 s.

### Grave Quake: `gravequake.ground / .primary / .spikes / .foe`
- **Keep**: `FX_GroundCrack_01` held 1.48 s. Full `ShardRock_Explosion_01` (all shard and debris layers, sub-emitters on) at the plant, .50 s, scale .5. `bone_burst_t3` `main`, `sides`, `clods`, `crumbs` at the five delayed sites (three for the aftershock) with the rise-hold-sink motion. `Impact_Stone_01` per foe, .40 s.
- **Limit**: `FX_GroundCrack_Dust_01` and `FX_Impact_Dust_01`: low smoke, alpha 0.40, life 0.55 s, size 1.2 m, top at 0.5 m. At most 3 dust emitters alive at once across the whole skill; the per-foe dust is dropped beyond the 3 nearest foes. Rock debris no higher than 1.5 m.
- **Tint**: no. Synty rock and dust browns as authored; bone spikes keep the bone colour.
- **Light**: allowed at the plant (1.4).
- **Cover**: touched 25%, solid 6%, 0.25 s; the held crack counts as ground mark, not cover.

### Red Harvest: `harvest.primary / .foe`
- **Keep**: `Sword Slash 7` with `Slash` and `Slashes` on the blade for the spin, .50 s. `Explosion_Body_Bloody_01` blood spray and droplet layers per foe, .35 s, scale .60, timed around the spin.
- **Limit**: cut any body-chunk mesh layer in the Synty explosion (blood only). Blood mist: high smoke, alpha 0.22, life 0.25 s, size 0.6 m. Slash emission cap .35 (dark finish stays darker than the ice and steel slashes). Max 8 foe bursts.
- **Tint**: yes, blood, on the Hovl slash. The Synty blood keeps pack colours if its peak is no brighter than `#8A2A40`; otherwise multiply down to it.
- **Cover**: touched 25% (full circle), solid 8%, 0.20 s at any one angle.

### Weapon Attack / Cleave: `cleave.primary / .foe / .ground`
- **Keep**: All In 1 `Slash Blue` `Core` mesh and `Sparks` as authored shape, wipe and timing, .30 s. `hit_spark` `fin_flash` and `fin_sparks`, .20 s. `hit_gs_push` `dust` and `streaks` for the three evolved ground waves.
- **Limit**: the stock `Slash` container billboard stays off (it has no slash mask). Ground wave dust: low smoke, alpha 0.35, top at 0.4 m, .30 s, 7 pieces per wave.
- **Tint**: yes, the one exception outside ice / curse / blood. The pack colour is blue and would read as an ice skill. Keep steel white with the warm gold edge (`#FFF4DC`, `#C9D2D6`, `#D9A441`).
- **Cover**: touched 15%, solid 5%, 0.15 s.

### Rime Stomp: `gs_dust_wave`, `t_shatter_ice_primary`
- **Keep**: complete `FX_ShardIce_Explosion_01` (shards, smaller shards, end debris, sub-emitters) instead of four chips. `gs_dust_wave` as the frost ring.
- **Limit**: frost dust is low smoke: 12 particles, alpha 0.40, top at 0.4 m, life 0.45 s. Explosion mist: high smoke, alpha 0.18, 0.25 s. Shards no higher than 1.2 m (lower than Shatterblow's, so the two do not look alike).
- **Tint**: yes, ice, on the dust only. Synty ice in pack colours.
- **Cover**: touched 15%, solid 4%, 0.20 s.

### Dooming Blow: `curse_hit` (flash and mark variants)
- **Keep**: the complete Sigil `curse_hit` played once, with the eye mark held for the skill's own mark time. Authored colours (already violet).
- **Limit**: flash under the 1.4 flash limits. Mark 0.35 m, alpha 0.6, above the head, never over the ribcage.
- **Tint**: no (authored violet).
- **Cover**: touched 4%, solid 1%, 0.12 s for the flash.

### War Cry: `burst_hex` with the blood finish
- **Keep**: all layers of Sigil `burst_hex` (not one core layer), single play at the hero's chest.
- **Limit**: ring expands to the skill radius in 0.25 s and is gone by 0.40 s; ring band no thicker than 0.35 m; alpha 0.5. Any mist layer: high smoke.
- **Tint**: yes, blood (`WineInk`). The source is a hex effect; without the finish it reads as curse.
- **Cover**: touched 18%, solid 3%, 0.20 s.

### Grave Circle: `zone_hex`, `zone_hex_tick`, `zone_hex_end`
- **Keep**: all three Sigil prefabs as authored, following the hero, scaled by radius, pulse and end layers on their schedule.
- **Limit**: this one is on screen for seconds, so the limits are standing ones: floor fill alpha 0.30, rim alpha 0.6, nothing rising above 0.4 m except tick sparks (max 8, 0.3 s). No rune or glyph ring (already blocked). Enemy test must pass for the whole duration.
- **Tint**: no (authored violet).
- **Cover**: solid 0% above the floor; pulse touched 10% for 0.15 s.

### Bulwark: `ward_iron`, `ward_iron_end`, `burst_iron`
- **Keep**: all three Sigil prefabs as authored: held ward, break, radius-scaled impact.
- **Limit**: held ward shell alpha 0.25 with a rim up to 0.6, so the hero's body and weapon stay readable. Break burst 0.30 s, shards no farther than the skill radius.
- **Tint**: no (authored steel).
- **Cover**: held ward no larger than 1.3 times the hero's height; break touched 12%, solid 3%, 0.15 s.

### Crimson Aegis: `ward_blood`, `burst_blood`
- **Keep**: the original Sigil `ward_blood` and `burst_blood` with all layers, replacing the Step8 wine copies.
- **Limit**: same shell limits as Bulwark (alpha 0.25, rim 0.6). Shape must differ from Bulwark at a glance: keep the authored blood motion (drip / flow), no iron plates.
- **Tint**: no extra tint if the originals peak at or below `#8A2A40`; otherwise `WineInk`.
- **Cover**: as Bulwark.

### Greatsword light 1, light 2, finisher, heavy: `WeaponFx.Swing`, `swing_greatsword`, `gs_dust_wave`
- **Keep**: the procedural blade ribbon sampled from the real swing (no stock prefab exists; nothing to restore). `KnightFade` stays here: the Sigil shader needs the white start colour.
- **Limit**: ribbon alpha 0.8 falling to 0 in 0.18 s; ribbon width no more than the blade length. Heavy dust: low smoke, alpha 0.35, top at 0.4 m, 0.45 s.
- **Tint**: no (weapon finish colour as now).
- **Cover**: touched 10%, solid 4%, 0.15 s.

### Skeleton contact: `WeaponFx.Hit`, `hit_spark`, `hit_gs_push`
- **Keep**: both Sigil prefabs with all layers, authored colours.
- **Limit**: chest mark 0.3 m, 0.10 s. Push dust: low smoke, alpha 0.30, 0.25 s, 4 particles. At most 10 on screen at once.
- **Tint**: no.
- **Cover**: 1% per hit, 0.10 s.

### Fallback slash and impact: `k_slash`, `k_hit`
- **Keep**: Hovl `Sword Slash 10` and All In 1 `Red Impact` with all layers; `Dim` 0.9 stays.
- **Limit**: life cap as now. Any smoke: high-smoke limits. These must never play for a Knight skill that has its own kit.
- **Tint**: keep the steel / ember start colours. `Red Impact` untinted would read as blood.
- **Cover**: touched 12%, solid 4%, 0.15 s.

### Fallback full-circle finisher: `k_wave`
- **Keep**: Hovl `Slash wave` with all layers, pack colours, size factor 0.9.
- **Limit**: pool life down from 0.9 s to 0.45 s; band alpha below 0.3 after 0.20 s.
- **Tint**: no.
- **Cover**: touched 25%, solid 6%, 0.20 s.

---

## 3. Acceptance

1. One sandbox before/after pair per row, peak frame, plus the no-effects frame, checked against 1.6.
2. Every enemy passes the enemy test in every pair.
3. No two skills share a prefab; no arrow, chevron, rune or glyph layer is visible.
4. Tinted skills are named by colour alone by someone who has not seen the list: ice, curse, blood, steel.
5. Player-build check after the sandbox pass (owner rule: verify in the player).
