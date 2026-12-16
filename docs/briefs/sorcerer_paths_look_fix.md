# Sorcerer Paths: look fix brief, version 3 (12 Dec 2026)

Replaces versions 1 and 2. Answers `sorcerer_paths_look_audit_12dec.md` and three owner notes of 12 Dec:
"we keep repeating the same few effects"; Staff Bolt must home in and fly on curves; and "more emphasis on
particles and explosions: dynamic, fast paced and rich". Docs only.

**The bar.** A player tells Base, Path A and Path B apart in one second at the battle camera with 20 enemies
on screen. Shape, count and motion carry the difference; colour only says which Domain it is.

## 0. The 27 looks and their main effects

One main effect per look, used by no other look. Tile = sheet / row, column in `Logs/fxcat`.

| Spell | Base | Path A | Path B |
|---|---|---|---|
| Staff Bolt | `FX_Fireball_01` comet (Synty ParticleFX_1 / 6,1) | Forked Bolt: `FX_Confetti_01` (ParticleFX_1 / 3,2) | Grave Bolt: `Plasma Ball` (AllIn1_1 / 7,2) |
| Hoarfrost Field | `Blue Pixel Portal` frost glare (AllIn1_1 / 1,6) | Deep Frost: `FX_MagicBlast_01` (ParticleFX_2 / 8,5) | Creeping Frost: `FX_Swirl_01` (ParticleFX_4 / 4,3) |
| Glacier Heart | `Ice Muzzle Flash` (AllIn1_1 / 5,6) | Deep Winter: `FX_Fireworks_Medium_Blue_01` (ParticleFX_1 / 7,2) | Still Heart: `FX_Healing_Cirle_02` (ParticleFX_2 / 5,3) |
| Witchmark | `Purple Impact` (AllIn1_1 / 7,4) | Second Mark: `Holy Aura` (AllIn1_1 / 5,4) | Plague Mark: `Evil Aura` (AllIn1_1 / 3,1) |
| Witchfall | `FX_LightningStrike_01` (ParticleFX_2 / 8,2) | Forked Fall: `FX_Electricity_02` (ParticleFX_1 / 4,5) | Black Sky: `Toon Beam Orange` (AllIn1_2 / 1,5) |
| Red Tide | `Red Area` (AllIn1_1 / 7,6) | Undertow: `FX_Dripping_Wall_01` (DarkFortress_1 / 1,3) | Riptide: `FX_Explosion_Body_Bloody_01` (ParticleFX_1 / 5,4) |
| Bloodstones | `FX_BloodSplat_01` (ParticleFX_1 / 1,4) | Blood Price: `Digital Muzzle Flash` (AllIn1_1 / 2,3) | Hurled Stones: `Red Impact` (AllIn1_1 / 8,1) |
| Grave Spikes | `FX_GroundCrack_Blast_01` (ParticleFX_2 / 3,4) | Forked Grave: `FX_Fire_Circle_01` (FantasyRivals_1 / 2,2) | Marching Graves: `FX_Hell_Rocks_Floating_01` (DungeonRealms_1 / 3,4) |
| Charnel Skull | `FX_Wind_Soft_01` (ParticleFX_4 / 6,5) | Last Laugh: `FX_GlowSpot_01` (ParticleFX_2 / 2,1) | Twin Skulls: `Pixel Fire` (AllIn1_1 / 7,1) |

**Distinct effects: 71** (27 mains, 41 supporting, 3 on the staff). Version 2 had 54; the three-layer
explosions add 17. That is above the 50–60 target, on purpose: every explosion layer is a different owned
effect, not the same spark again.

**Repeats: 1 across looks** — `FX_BloodSplat_Small_01`, the small blood spark, in two looks (Red Tide base,
Hurled Stones). **One thing to rule on:** a spell's base hit (its flash, spray and after-cloud) still plays
when a Path side lands an ordinary base hit, because a Path adds to the base (design rule). I count that as
the same event, not a repeat. A Path's own event always has its own flash and its own spray. If inherited
base hits count as repeats, nine sprays and nine after-clouds are each seen under three looks of their own
spell, never under another spell.

Look-alikes are treated as repeats and removed: one swirl look (Hoarfrost only), no `Ice Impact`, one
`GlowSpot` in spells, one `RainbowGlow`. Hovl stays with the Knight. The folder holds 12 sheets and
`fxcat.tsv` lists 374 effects; Nature Biomes has two (end of the Generic sheet), neither usable. Picks by
pack: AllIn1 17, Synty ParticleFX 43, Dungeon Realms 4, Fantasy Rivals 3, Dark Fortress 1, Dark Fantasy 1,
Generic 2 (72 with the one spare).

## 0.1 Rules for this pass

1. **Every hit is an explosion in three layers** (owner, 12 Dec):
   - **Flash:** a bright core, 0.05–0.1 s, pale centre in the Domain colour, 1.5–3 m.
   - **Spray:** a burst (all at once, not a stream) of sparks or debris thrown outward at 8–15 m/s, with
     gravity 1.5–2.5 and drag so they arc and settle, each living 0.35–0.6 s. Sparks 0.08–0.2 m; debris
     chunks 0.15–0.4 m.
   - **After-cloud:** frost, blood, bone or motes that hang 0.4–0.8 s.
   The hit must read inside 0.2 s (flash + spray). The after-cloud and the meshes keep the 0.8 s rule.
2. **Projectiles carry a dense trail** of sparks, embers or motes (40–80 a second), never a bare orb.
3. **Bursty, many, short.** Prefer burst emitters with high counts and short lives over slow soft ones.
   Looping pieces used as bursts are started part-way into their cycle.
4. **Budget.** Live particles per cast: about 300 (Base), 450 (Path side); about 1,500 on screen with 20
   enemies. Mesh debris counts. Per-spell caps are in section 12. If the screen total passes 1,500, sprays
   halve their counts first, then after-clouds; flashes and meshes are never cut.
5. **Debris from the spell's own meshes.** Ice chips, Heart fragments, bone chips and gem chips are small
   copies of meshes the spell already owns, thrown as spray. They are textured and cost no new effect.
6. Size: new pieces 1.5 m or more, or a mesh. Time: something stays on screen at least 0.8 s per cast.
7. Synty pieces keep their shaders; recolour on a material copy. No ground arrows, no solid or untextured
   rings, **no untextured Synty smoke** (so after-clouds are snow, motes, droplets, chips or the one
   textured smoke we own, AllIn1 `Thick Smoke`, never Synty puff clouds). First-cast emphasis stays, except
   on the Bloodstones gems.
8. Colours: bolt teal `#28C7A5` / core `#0B3A32`; Frost `#4A90C4` / `#CFEFFF`; Hex violet `#7B4FD6` /
   `#2A1B52`; Blood `#6B1A2E`, bright end `#8A2A40`; Bone ivory `#D8CDB4`, corpse-light `#C9D6B8`.
   Violet only on Hex. Red only on Blood. Flash cores may be near-white in every Domain.

Tags: **(count)** = the effect needs its spawn count, speed or size raised from what it ships with (listed
in section 12). **(library)** = named in `GMCoreBuild.cs` or the old Step-8 bake; the lane confirms nothing
live plays it. **(parked)** = bound to a parked Sorcerer spell; it moves here. **(audition)** = weak tile;
show it on the effects sheet first, and its replacement must also be an effect no other look uses.

---

## 1. Staff Bolt

Flight (homing and curves) is section 10.

| Cell | Concept | Flash | Spray | After-cloud | Trail and other pieces | Size and time |
|---|---|---|---|---|---|---|
| Base | **A teal comet on a gentle arc, bursting on each foe.** Heavy third cast: the same at 1.6× with the existing burst. | Existing baked `bolt.hit`, core raised to white, 1.5 m, 0.08 s | `FX_Sparks_01` (existing `bolt.contact`) **(count)**: 40 teal sparks, 10–14 m/s, gravity 2 | `FX_Portal_Thin_01` (ParticleFX_3 / 4,4) **(count)**: 25 teal motes hanging, 0.6 s | Main `FX_Fireball_01`, teal with a white core, round the dart; tail `Digital Projectile` (AllIn1_1 / 2,5) **(count)**: 60 sparks a second shed behind it | Comet 1.5 m long. Sparks settle by 0.5 s. |
| A Forked Bolt (FAIL) | **A burst at the kill, then three splinters hunting.** Thin streaks, not comets, so a split is never taken for a cast. | Main `FX_Confetti_01` core, forced teal → white, 1.8 m, 0.08 s | The same effect's streak layer **(count)**: 50 straight teal streaks, 12–15 m/s, drag high so they stop short | Its chip layer, teal-white, falling under gravity, 0.6 s | Splinters: `Gun Bullet` (AllIn1_1 / 5,1; parked) with 40 sparks a second each | Splinters 1.2 m long; each line hangs 0.35 s |
| B Grave Bolt (colour fault; lob) | **A mortar.** The orb climbs over the pack shedding sparks, hangs, drops, and blows a cone of debris out of the ground. **Fault:** the orb renders lavender today; every layer goes teal with the dark core. | `FX_RainbowGlow_01` (ParticleFX_3 / 5,2), white-teal, 3 m, 0.1 s | `FX_ArtilleryStrike_01` (ParticleFX_1 / 1,2; audition): 60 chunks thrown up and out, 9–13 m/s, gravity 2.5 | `FX_Portal_Sphere_01` (ParticleFX_3 / 4,3) **(count)**: 40 teal motes drifting down, 0.8 s | Main `Plasma Ball`, teal, core `#0B3A32`. Under it a steady rain of sparks: `FX_PowerBeam_01` (ParticleFX_3 / 4,5; library) **(count)**, 70 a second, falling to the ground track | Orb 1.4 m. Burst 3 m (4.5 m with Deep Grave). |

---

## 2. Hoarfrost Field

| Cell | Concept | Flash | Spray | After-cloud | Trail and other pieces | Size and time |
|---|---|---|---|---|---|---|
| Base (was ok; now with a real landing) | **The field lands with a crack of frost.** Crystals punch up as today; the landing and every freeze get a burst. | Main `Blue Pixel Portal`, blue-white glare at the centre, 3 m, 0.06 s | Ice chips: 40 small copies of the field's crystal mesh, 8–12 m/s outward, gravity 2 | `FX_Snow_01` (ParticleFX_4 / 2,1) **(count ×3)**, a thick flurry over the field, 0.8 s, then its usual light fall | Each tick: 8 chips hop off the crystals | Field 4 m radius as today |
| A Deep Frost | **White column, foes locked in ice.** Each pulse throws ice. | Main `FX_MagicBlast_01` core, its own blue-white, 0.08 s | Its spark layer **(count)**: 50 sparks up and out, 10–14 m/s; plus 6 shell shards off every foe as it freezes | Base flurry | Breaking Ice: each frozen foe's shell bursts into 12 mesh shards, 10 m/s | Column 2.5 m tall, disc 5 m, once a second |
| B Creeping Frost | **The one swirl, on the ground, throwing ice off its rim.** Lay it flat at 0.1 m, Frost blue (it floats and is saturated today). | A small glare where each foe is Chilled, from the base flash at 0.4× | Chips flung off the swirl's rim along its turn, 20 a second, 8 m/s | Frozen Wake patches: `FX_Swirl_Fast_01` (ParticleFX_4 / 4,6), 2 m curls, 2 s | Main `FX_Swirl_01`, `#4A90C4` with `#CFEFFF` highlights | 5 m across, looping |

---

## 3. Glacier Heart

| Cell | Concept | Flash | Spray | After-cloud | Trail and other pieces | Size and time |
|---|---|---|---|---|---|---|
| Base (was ok; richer burst) | **The boulder rolls, spits darts, and blows apart.** | Main `Ice Muzzle Flash` core, white-blue, 3 m, 0.08 s | 30 of the Heart's own fragment meshes, 10–14 m/s, gravity 2, tumbling; plus the effect's snowflake layer **(count ×2)** | `Thick Smoke` as cold steam (existing `glacierheart.steam`), pale blue, 0.6 s | Darts: `Ice Projectile` (AllIn1_1 / 6,1), snowflake layer **(count)** 50 a second, on short curves. Dart hit: 10 ice chips | Burst 3 m |
| A Deep Winter (FAIL) | **A white Heart that leaves ice behind it; its burst builds a cage.** Rimed white, a quarter bigger, planting a 0.4 m spike every half metre. At the burst a ring of 8 crystal clusters punches up round the frozen foes and stays while they are frozen. | Main `FX_Fireworks_Medium_Blue_01` (start 3 s in), white core, 3 m, 0.1 s | Its spark shower **(count)**: 60 blue-white sparks, 12–15 m/s; plus the Heart's 12 spikes flying out (Heart Shards makes them real hits) | `FX_Confetti_Falling_01` (ParticleFX_1 / 3,3) **(count)**: frost glitter falling inside the cage, 0.8 s | Cage: `SM_Env_Crystals_Cluster_Large_02` mesh ×8, each throwing 6 chips as it punches up. Heart on a pale `#CFEFFF` material copy | Cage clusters 1.8 m at the burst radius, up for the freeze (at least 1.2 s) |
| B Still Heart (FAIL) | **An ice turret.** The Heart lobs in and slams down; four 2.2 m ice spikes punch up round it in a cross; a thin steady pillar of frost light marks it inside the pack. No swirl. | `FX_Gold_Sparkle_01` (DungeonRealms_1 / 3,2; audition) **(brightness ×2)**, 3 m, 0.1 s | 40 Heart fragments and ice chips in a ring along the ground, 10–13 m/s | Base cold steam, at the foot of the crown | Main `FX_Healing_Cirle_02` (library), looped, `#4A90C4`, base ring layer off if it shows as a plain ring. Each spear: a 20-spark kick at the crown and the base dart trail | Pillar 0.8 × 3.5 m and crown for the stay (4 s; 6 s) |

---

## 4. Witchmark

| Cell | Concept | Flash | Spray | After-cloud | Trail and other pieces | Size and time |
|---|---|---|---|---|---|---|
| Base (FAIL) | **One violet wisp, a burst, a mark that stays.** | Main `Purple Impact`, its own violet with a white core, 1.6 m, 0.08 s | `FX_ShardMagic_Explosion_01` (existing `witchmark.chip`) **(count, size ×3)**: 40 violet shards, 9–13 m/s, gravity 2 | The mark forming: `FX_Sparkle_Orbit_01` (ParticleFX_4 / 2,5; library), violet lights circling the foe for the Curse | Wisp `FX_Fairy_01` (ParticleFX_1 / 5,6), violet, with `FX_Sparkles_Trail_01` (ParticleFX_4 / 2,4; library) **(count ×3)**, 60 glints a second | Wisp 0.8 m. Orbit 1.2 m, 8 s. |
| A Second Mark (FAIL) | **A claw of wisps landing together, a seal on each foe.** Twice Cursed: the seal at double size. | Main `Holy Aura` (start 1 s in), violet, its orb popping white, 1.4 m, 0.1 s | `FX_Fireworks_01` (ParticleFX_1 / 6,5) **(count)**: 50 violet sparks with tails, 10–14 m/s, arcing down | The seal's turning ring stays on the foe, 0.9 s | Two or three base wisps with their glint trails, launched 35° off the aim each side | Seal 1.4 m (2.4 m) |
| B Plague Mark (weak) | **The corpse bursts outward.** A pillar on the corpse and up to six wisps leaving it at once, each ending in a base burst and a new mark. | Main `Evil Aura` (start 1 s in), ground splash flaring white-violet, 2 m, 0.1 s | `FX_Portal_Round_01` (ParticleFX_3 / 4,2) **(count, speed)**: 60 violet motes blown outward, 8–11 m/s | The pillar standing, 3 m tall, 0.8 s | Six base wisps at 0.6×, glint trails at 30 a second each | Pillar 3 × 2 m |

---

## 5. Witchfall

| Cell | Concept | Flash | Spray | After-cloud | Trail and other pieces | Size and time |
|---|---|---|---|---|---|---|
| Base (weak) | **The strike blows the ground open and leaves a mark.** The bolt flickers twice; the rune stays glowing. | Main `FX_LightningStrike_01`, played twice 0.12 s apart, white core | `FX_Grenade_Explosive_01` (ParticleFX_2 / 2,4) **(count)**: 60 violet-white sparks, 12–15 m/s; with the crown `FX_LevelUp_01` (ParticleFX_2 / 8,1; library) of violet streaks, 2.5 m | `FX_Embers_01` (ParticleFX_1 / 4,6; audition) **(count ×4)**: violet embers rising off the rune, 0.8 s | Rune `FX_Runes_01` (FantasyRivals_1 / 2,6), `#7B4FD6`, 2 m, 0.35 s before and 1.5 s after | Bolt 0.35 s in all |
| A Forked Fall (ok) | **A storm of strikes chained together.** Each extra bolt lands with the base burst at 0.75×. | Each strike's own flash | Main `FX_Electricity_02` **(count ×2)**: jagged arcs snapping foe to foe, with `FX_Electric_01` (DungeonRealms_1 / 2,1) forks, 0.3 s | Arcs crawling over the struck foes, 0.5 s | — | Extra strikes 0.15 s apart |
| B Black Sky (ok; owner approved) | **One black column and a blast at its foot.** No crown. | Main `Toon Beam Orange` column, violet-black, white core for the first 0.08 s | `FX_Fire_Explosion_01` (ParticleFX_1 / 8,2), violet with dark chunks: 60 pieces, 10–14 m/s, gravity 2.5 | `Purple Area` (AllIn1_1 / 7,3) turning disc, 1 s (3 s with Black Scar) | — | Column 9 × 1.6 m, 0.5 s |

---

## 6. Red Tide

The base is one opaque red wave, played once per cast. Neither side replays it.

| Cell | Concept | Flash | Spray | After-cloud | Trail and other pieces | Size and time |
|---|---|---|---|---|---|---|
| Base (FAIL) | **A red wave leaves him and breaks on the foes.** | On each thrown foe: `FX_BloodSplat_Small_01`, pale-rose core, 1 m, 0.06 s (first 12 foes) | `FX_Blood_Splatter_01` (Generic_1 / 1,1) **(count; remove the 0.16 m cap)**: 9 breaks round the edge, each 25 drops, 9–13 m/s outward, gravity 2.5 | `FX_Fireworks_Large_Red_01` (ParticleFX_1 / 7,1; start 3 s in) **(count)**: fine wine droplets hanging over the edge, 0.6 s | Main `Red Area`, `#8A2A40`, opaque, 0.8 m tall, its width run from 1 m to 9 m. `Water Splash` plumes removed | Wave out in 0.15 s, stands 0.5 s |
| A Undertow (FAIL) | **The blood runs back to him.** One second later: drips down every Bleeding foe, streams to the hero, a burst of red through him as he heals. No second wave. | `FX_Heal_01` (ParticleFX_2 / 5,4; library), `#8A2A40` with a pale rose core, on the hero, 2.5 m tall, 0.1 s bright then 0.4 s | `FX_PowerDraw_01` (ParticleFX_3 / 4,6) **(count ×3, speed)**: 60 red streaks drawn **inward** from the foes at 12–15 m/s | Main `FX_Dripping_Wall_01` (simulated 20 s ahead), 1.6 m tall on each Bleeding foe, 0.8 s | — | Heal lands 1 s after the cast, as today |
| B Riptide (FAIL) | **Bodies landing.** The one wave is twice as tall and runs to where the foes land. | Main `FX_Explosion_Body_Bloody_01` (library) core, `#8A2A40` with a pale centre, 1.8 m, 0.08 s | Its chunk layer **(count, speed)**: 30 chunks, 9–13 m/s, gravity 2.5, per landing | Its mist layer cut at 0.5 s. Red Shore: `FX_Lava_Rocks_Still_Large_01` (DungeonRealms_1 / 4,2; audition) pools, wine, 4 s | — | At most 8 landings shown per cast |

---

## 7. Bloodstones

| Cell | Concept | Flash | Spray | After-cloud | Trail and other pieces | Size and time |
|---|---|---|---|---|---|---|
| Base (gems pink and too big) | **Small dark wine stones; every cut sprays.** Stone faults from `cmp_bloodstones.png`: pink-violet, and about 1.3 m and growing (design: 0.45 m). On screen the lit face must sample red 90–125, green 15–40, blue 30–60. No emission, no gloss, no first-cast brightness on the stones. | Main `FX_BloodSplat_01` core brightened to pale rose, 1.2 m, 0.06 s | Its chip layer **(count, speed)**: 25 chips, 8–12 m/s along the stone's travel, gravity 2.5 | Existing baked `bloodstones.drip` on the foe, 0.6 s | Each stone sheds 15 dark drops a second behind it. Stone: `SM_Prop_Gem_04` mesh | Stone 0.45 m, fixed |
| A Blood Price (ok) | **Below half life the ring becomes a red whirl.** Stones twice as fast, arcs whirling. | Blood Answer: the cut on the attacker flashes pale rose, 1.5 m | Blood Answer: `FX_BloodSplat_FX` (FantasyRivals_1 / 1,1; parked): 30 red chunks, 10 m/s | Base drip | Main `Digital Muzzle Flash`, dark red arcs **(brightness ×1.6)**, replayed every 0.5 s; stones shed 40 drops a second while it is on | Arcs 5 m across |
| B Hurled Stones (FAIL) | **One stone rides high, then swoops out and back.** The loaded stone hovers above the ring, bigger and spinning fast. | Main `Red Impact` (library), `#8A2A40` with a white core, 1.8 m, 0.08 s | 20 gem chips (small copies of the stone) and 20 drops, 10–14 m/s, gravity 2.5 | `Incinerate Spell` (AllIn1_1 / 6,2; audition), a wine curl at the foe, 0.5 s | Flight: `FX_BloodSplat_Small_01`, one spray per metre, plus 50 drops a second | Loaded stone 0.75 m, 0.9 m above the ring; 0.8 m in flight |

---

## 8. Grave Spikes

| Cell | Concept | Flash | Spray | After-cloud | Trail and other pieces | Size and time |
|---|---|---|---|---|---|---|
| Base (FAIL) | **A row of tall tusks blasting out of the ground.** Bigger and longer-standing than today (they stood 0.32 s at 1.35 m). | Main `FX_GroundCrack_Blast_01` (library; audition), corpse-light `#C9D6B8`, 2 m per tusk, 0.08 s | `FX_ShardRock_Shooting_01` (existing `spikes.debris`) **(count, size)**: 15 ivory chips per tusk, 9–13 m/s up and forward; with `FX_Rockslide_01` (Synty DarkFantasy_1 / 3,6) rocks tumbling from each foot | `FX_Impact_Stone_01` (ParticleFX_2 / 6,6; audition) as settling bone grit, ivory, 0.5 s; if it reads as puffs, use tusk-chip meshes only | Tusk mesh, ivory | Tusks 1.9 m, up 0.075 s, **stand 0.7 s**, sink 0.24 s |
| A Forked Grave (ok) | **A V of tusks, with a kick of bone at the split.** | Base flash under each tusk | Main `FX_Fire_Circle_01` (audition) **(count ×2)**: a ring of 50 ivory chips kicked up at the split, 8–11 m/s | Base grit | Standing Graves: 4 chips a second fall from each standing tusk | Ring 2.5 m, 0.5 s |
| B Marching Graves (weak) | **Three fences leaning forward, each taller, bone thrown into the air.** Ranks lean 20°; each stands until the next two are up; small runner tusks pop up between ranks. | Base flash along each rank, 0.35 s apart | Main `FX_Hell_Rocks_Floating_01` (audition; start mid-cycle) **(count)**: 40 ivory shards flung up over each rank, 10–14 m/s, hanging at the top a moment | Base grit along each rank | Runner tusks 0.5 m, each with 4 chips. `FX_Wind_01` removed | Ranks 1.6 / 2.0 / 2.4 m (fourth 2.8 m), each 0.9 s |

---

## 9. Charnel Skull

| Cell | Concept | Flash | Spray | After-cloud | Trail and other pieces | Size and time |
|---|---|---|---|---|---|---|
| Base (FAIL) | **A big skull you can follow, that bites hard.** 1.0 m on the pale bone finish, bright eyes; it snaps to 1.35 m at each bite. | Eyes flare ×3 with a corpse-light core from the baked `charnelskull.break` piece, 1.2 m, 0.08 s | `FX_Impact_Large_01` (ParticleFX_2 / 6,3) **(count)**: 30 bone fragments, 9–13 m/s, gravity 2.5 | `FX_Impact_Dirt_01` (ParticleFX_2 / 6,2), dirt falling back, 0.5 s | Main `FX_Wind_Soft_01`, an ivory swoosh behind it, with 40 bone motes a second. Skull: `SM_Prop_Skull_01` mesh. `FX_Missile_01` trail removed | Skull 1.0 m (was 0.7 m) |
| A Last Laugh (ok) | **The last bite is a bomb.** | Main `FX_GlowSpot_01`, ivory with a corpse-light core, 2.5 m (3.75 m), 0.1 s | 50 skull-fragment chips, 12–15 m/s all round, gravity 2 | `FX_Poison_Green_01` (ParticleFX_3 / 3,6; audition), pale `#C9D6B8` grave-gas at half strength, 0.9 s; drop it if the bubbles look playful | Every Laugh: the base bite at 1.3× on each hop | Burst 2.5 m (3.75 m) |
| B Twin Skulls (ok-ish) | **Two burning skulls.** Both carry a pale corpse-flame; the second is the other mesh; they arc opposite ways. | Base bite flash on both | Each bite: 20 pale flame embers knocked off the flame, 8–11 m/s | Base dirt | Main `Pixel Fire` on each skull, `#C9D6B8` with a white core, shedding 50 embers a second (audition for a square edge; spare `FX_Pickup_Health_01`, ParticleFX_3 / 3,3). Second skull `SM_Prop_Skull_04` mesh | Flame 1.2 m on a 1.0 m skull |

---

## 10. Flight: homing and curves (owner, 12 Dec) — MECHANIC CHANGE

**This section changes how spells hit. It is the owner's request and is marked as his mechanic change.**

### 10.1 Staff Bolt

**Target.** At the cast, each bolt takes a foe: the nearest inside the aim cone (30° each side, 14 m); if
none, the nearest within 14 m; if none, it flies straight along the aim as today. If its foe dies in flight
it takes the nearest live foe within 6 m of itself and 75° of its heading; if none, it flies on straight.
After a hit, a bolt that still passes through foes picks its next foe the same way.

**Path.** A curve from the staff to the foe's current position, bent by a side offset and a height picked
at launch, and re-aimed every frame as the foe moves. Side is random per bolt; in a volley the bolts
alternate sides so they fan out and close in again.

| State | Curve | Side offset at mid-flight | Apex above the straight line | Turn limit when re-aiming | Speed | Flight time to 8 m |
|---|---|---|---|---|---|---|
| Base quick bolt | one gentle arc, random side | 0.6–1.2 m | 0.2–0.5 m | 540°/s | 22 m/s along the path | 0.36 s today → at most 0.40 s (+9%) |
| Base heavy bolt (third cast) | one slower, wider arc | 1.0–1.5 m | 0.4–0.8 m | 360°/s | 18 m/s | 0.44 s → at most 0.50 s (+12%) |
| Forked Bolt splits | leave the corpse at −50°, 0°, +50°, each bending to its **own** foe (nearest three not yet hit by this bolt, within 10 m); a split with no foe flies its fan line straight | 1.0–1.8 m, always outward | 0.2–0.5 m | 720°/s | 22 m/s | at most +15% |
| Bolt Storm fan | three bolts leave at −25°, 0°, +25°, each to its own foe if there are three, else they converge on the same one | 0.8–1.5 m, outer bolts outward | 0.2–0.6 m | 540°/s | 22 m/s | at most +12% |
| Grave Bolt orb | **lob**: climbs to its apex at 55% of the way, then drops steeply on its foe | 0–0.5 m | **3.5 m** (4.5 m with Long Road) | 90°/s on its ground track | **7 m/s over the ground, unchanged** | 1.14 s, unchanged |

Limits: offsets shrink with distance (offset × distance ÷ 8 m, never more than the table); if a path would
be more than 15% longer than the straight line, its offsets shrink until it is not. Under 2 m the bolt flies
straight. If the bent path is blocked by a wall, it flies straight.

**What this changes in play** (for the owner and the bot run):

- Bolts no longer miss, and a bolt that passes through foes now seeks each next foe instead of needing them
  in a line. Staff Bolt and Pierce cards get stronger. Check Staff Bolt against the "no spell above 40% of
  damage" target on the next bot run before changing any number.
- **Grave Bolt needs one decision.** Today the orb flies level and hits every foe it passes through (100%
  once each), then bursts. A lobbed orb is above their heads. Recommended: foes within 0.9 m of the orb's
  ground track still take the pass hit as it goes over, shown by the rain of sparks under the orb (section
  1), and the landing burst is unchanged. The other choice: no pass hits and a bigger landing burst. Grave
  Drag only works with the recommended one.

### 10.2 The same on other Sorcerer projectiles

| Spell | Applied? | What |
|---|---|---|
| Witchmark bolts (Base, Second Mark, Plague darts) | Yes | Already seek a foe. Base: one gentle arc (0.5–1.0 m side, 0.2–0.4 m up). Second Mark: the claw (launch 35° out, 2 m bow, land together). Plague darts: leave the corpse fanned evenly, each bending 0.5–1.0 m. Re-target the nearest un-Cursed foe within 6 m if the foe dies in flight. 14 m/s unchanged. |
| Glacier Heart darts | Yes | Already aimed at foes within 3.5 m. Short curves: 0.3–0.6 m side, alternate sides, 0.2 m up. Speed unchanged. |
| Glacier Heart, the Heart itself (Base, Deep Winter) | No | A slow drifting area, not a shot. Homing would turn the base into Still Heart. |
| Still Heart, flight to the crowd | Yes | Lob: apex 2.5 m, then the slam. 9 m/s over the ground unchanged. Its spears stay straight: a straight line is what makes them read as spears. |
| Charnel Skull (all sides) | Yes | Already hops foe to foe. Each hop picks a random side bend (0.4–1.0 m, alternating) and apex (1.0–1.6 m; 1.2 m today). **New:** if the foe dies mid-hop the skull bends to the nearest foe within hop range instead of wasting the hop. 14 m/s unchanged. |
| Hurled Stones | Yes | Out on a wide curve to one side (1.5–2.5 m bow), back on the other. Foes within 0.9 m of the curved path are cut, out and back. **New:** if the strongest foe dies before the stone arrives it goes to the next strongest within 12 m. 16 m/s unchanged. |
| Witchfall, Red Tide, Grave Spikes, Hoarfrost, Blood Price | No | Not projectiles. |

Changes in play from 10.2: Charnel Skull and Hurled Stones stop wasting a throw on a dead foe (a small gain
for both); Hurled Stones cuts a curved strip instead of a straight one (same width).

### 10.3 One optional change, not needed

- **Red Tide hits when the wave arrives.** Today every foe is thrown the instant he casts, so the wave has to
  cross in a fast 0.15 s. If each foe is hit as the wave reaches it (up to 0.3 s later for the furthest), the
  wave can run at a speed the eye follows. Not built unless the owner says yes.

---

## 11. Every effect used, by pack

| Pack | Effects |
|---|---|
| AllIn1 (17) | `Plasma Ball`, `Digital Projectile`, `Gun Bullet`, `Blue Pixel Portal`, `Ice Muzzle Flash`, `Ice Projectile`, `Thick Smoke`, `Purple Impact`, `Holy Aura`, `Evil Aura`, `Toon Beam Orange`, `Purple Area`, `Red Area`, `Digital Muzzle Flash`, `Red Impact`, `Incinerate Spell`, `Pixel Fire` |
| Synty ParticleFX (43 + 1 spare) | Bolt: `FX_Fireball_01`, `FX_Sparks_01`, `FX_Portal_Thin_01`, `FX_Confetti_01`, `FX_RainbowGlow_01`, `FX_ArtilleryStrike_01`, `FX_Portal_Sphere_01`, `FX_PowerBeam_01`. Frost: `FX_Snow_01`, `FX_MagicBlast_01`, `FX_Swirl_01`, `FX_Swirl_Fast_01`, `FX_Fireworks_Medium_Blue_01`, `FX_Confetti_Falling_01`, `FX_Healing_Cirle_02`. Hex: `FX_ShardMagic_Explosion_01`, `FX_Fairy_01`, `FX_Sparkles_Trail_01`, `FX_Sparkle_Orbit_01`, `FX_Fireworks_01`, `FX_Portal_Round_01`, `FX_LightningStrike_01`, `FX_Grenade_Explosive_01`, `FX_LevelUp_01`, `FX_Embers_01`, `FX_Electricity_02`, `FX_Fire_Explosion_01`. Blood: `FX_BloodSplat_Small_01`, `FX_Fireworks_Large_Red_01`, `FX_Heal_01`, `FX_PowerDraw_01`, `FX_Explosion_Body_Bloody_01`, `FX_BloodSplat_01`. Bone: `FX_GroundCrack_Blast_01`, `FX_ShardRock_Shooting_01`, `FX_Impact_Stone_01`, `FX_Wind_Soft_01`, `FX_Impact_Large_01`, `FX_Impact_Dirt_01`, `FX_GlowSpot_01`, `FX_Poison_Green_01`. Staff: `FX_GlowSpot_02`, `FX_Magic_Lights_01`. Spare: `FX_Pickup_Health_01` |
| Dungeon Realms (4) | `FX_Gold_Sparkle_01`, `FX_Electric_01`, `FX_Lava_Rocks_Still_Large_01`, `FX_Hell_Rocks_Floating_01` |
| Fantasy Rivals (3) | `FX_Runes_01`, `FX_BloodSplat_FX`, `FX_Fire_Circle_01` |
| Dark Fortress (1) | `FX_Dripping_Wall_01` |
| Dark Fantasy (1) | `FX_Rockslide_01` |
| Generic (2) | `FX_Blood_Splatter_01`; staff: `FX_Fire_Card_Small_01` |

Also used, not from the catalogue: the baked bolt pieces (`bolt.hit`, `bolt.burst`), `bloodstones.drip`,
`charnelskull.break`, and the spells' own meshes.

Removed from the Sorcerer: `FX_Swirl_02`, `FX_Swirl_03`, `Ice Impact`, `FX_GlowSpot_03`,
`FX_Sparkles_Small_01`, `FX_RainbowSparkle_01`, `Water Splash`, `Gun Muzzle Flash`, `FX_SwordStab_01`,
`FX_Wind_01`, `FX_Missile_01`, and any stand-in the lanes bound for version 1 that is not in the table.

Known clashes outside the 27 looks, left as they are: `FX_LightningStrike_01` and `Thick Smoke` are also in
the Storm weather; `FX_Snow_01` and `FX_Embers_01` are also arena dressing; `FX_Sparks_01` is also named by
the Knight's build; `Red Area` and `Holy Aura` are named in `FxPool.cs` (the lane checks what plays them).

Audition list: `FX_ArtilleryStrike_01`, `FX_Gold_Sparkle_01`, `FX_Embers_01`, `FX_GroundCrack_Blast_01`,
`FX_Impact_Stone_01`, `FX_Fire_Circle_01`, `FX_Hell_Rocks_Floating_01`, `FX_Lava_Rocks_Still_Large_01`,
`Incinerate Spell`, `FX_Poison_Green_01`, `Pixel Fire`.

## 12. Particle budget and count changes

Live particles at the busiest moment of one cast (mesh debris included):

| Spell | Base | Path A | Path B | What caps it |
|---|---|---|---|---|
| Staff Bolt | 3 bolts × (60 trail + 65 hit) ≈ 280 | splits: 110 burst + 3 × 40 trail + base ≈ 430 | orb 70 rain + 100 landing + 40 motes + two quick bolts ≈ 440 | full hit burst on a bolt's first two hits; later hits spray 15 |
| Hoarfrost Field | 40 chips + 180 flurry + ticks ≈ 260 | + 50 sparks + shell shards (first 10 foes) ≈ 420 | swirl 120 + rim chips 20 a second + wake ≈ 300 | shell shards on the first 10 freezes per pulse |
| Glacier Heart | burst 30 + 60 + steam 30; darts 50 a second ≈ 250 | + 60 sparks + 12 spikes + 48 cage chips + 80 glitter ≈ 430 | pillar 60 + landing 40 + spears 20 each ≈ 300 | — |
| Witchmark | wisp 60 a second + 40 shards + orbit 20 ≈ 150 | 3 wisps + 3 × (50 + 40) ≈ 450 | pillar 60 + 60 motes + 6 wisps at 30 a second + 6 small bursts at 20 ≈ 430 | at most 12 orbit marks drawn (20 lights each); further Cursed foes show the ring only |
| Witchfall | 60 sparks + crown 60 + embers 60 ≈ 200 | 5 strikes × 45 + arcs 120 ≈ 350 | column 60 + 60 chunks + disc ≈ 160 | extra strikes spray at 0.75× |
| Red Tide | 9 × 25 drops + 60 droplets + 12 sparks ≈ 300 | + 60 streams + drips on 5 foes ≈ 430 | + 8 landings × 30 chunks, staggered ≈ 450 | splashes on the first 12 foes; 8 landings |
| Bloodstones | 3 stones × 15 a second + cuts 25 each (about 6 a second) ≈ 200 | stones × 40 a second + arcs + Blood Answer 30 ≈ 330 | + flight 50 a second + hit 40 ≈ 300 | a stone's cut sprays at most once per 0.5 s |
| Grave Spikes | 4–7 tusks × (15 chips + rocks 10 + grit 10) ≈ 250 | 2–3 rows at 0.7× counts + ring 50 ≈ 430 | 3–4 ranks × 40 shards + base at 0.5× ≈ 420 | per-tusk counts drop to 0.7× past 8 tusks |
| Charnel Skull | trail 40 a second + bite 30 + dirt 15 ≈ 120 | + 50 chips + gas 30 ≈ 220 | 2 × (flame 50 a second + trail + bites) ≈ 300 | — |

Twenty enemies, a full bar of six spells: the busiest second sums to about 1,300–1,500. Above 1,500 on
screen, sprays halve first, then after-clouds; flashes and meshes are never cut.

**Effects that need a count, speed or size change from how they ship** (all on prefab copies under
`Assets/Gravemarch/FX/Sorcerer/Paths/`): `FX_Sparks_01`, `FX_Portal_Thin_01`, `FX_Portal_Sphere_01`,
`FX_Portal_Round_01`, `Digital Projectile`, `FX_Confetti_01`, `FX_PowerBeam_01`, `FX_Snow_01`,
`FX_MagicBlast_01`, `Ice Muzzle Flash`, `Ice Projectile`, `FX_Fireworks_Medium_Blue_01`,
`FX_Confetti_Falling_01`, `FX_ShardMagic_Explosion_01`, `FX_Sparkles_Trail_01`, `FX_Fireworks_01`,
`FX_Grenade_Explosive_01`, `FX_Embers_01`, `FX_Electricity_02`, `FX_Blood_Splatter_01`,
`FX_Fireworks_Large_Red_01`, `FX_PowerDraw_01`, `FX_Explosion_Body_Bloody_01`, `FX_BloodSplat_01`,
`FX_ShardRock_Shooting_01`, `FX_Fire_Circle_01`, `FX_Hell_Rocks_Floating_01`, `FX_Impact_Large_01`.
Brightness only: `FX_Gold_Sparkle_01`, `Digital Muzzle Flash`. The sprays also need gravity and drag set as
in rule 1; most ship with little or none.

Not verified: I chose layers from the catalogue tiles; I have not opened the prefabs, so "its spark layer",
"its chunk layer" and "its mist layer" name what the tile shows, and the lane must find the matching
sub-emitter or add a burst emitter on the copy using the same material.

## 13. How to check it

- Re-run the side-by-side tour with frames at 0.05 s, 0.2 s and 0.8 s after each spell's hit: flash in the
  first, spray in the second, after-cloud or mesh in the third.
- Crop the labels off and put the three columns of each spell side by side. If someone who has not read
  this cannot say which is which, the cell fails.
- Log live particle counts per cast and on screen with 20 enemies; compare with section 12.
- Flight: record a volley of each bolt state; paths must differ from cast to cast, and the flight time to a
  dummy at 8 m must be inside the table in 10.1.
- Bloodstones: sample the stone colour and height from the player build.
- Then the owner's own check in the sandbox exe.
