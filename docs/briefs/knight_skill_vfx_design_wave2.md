# Knight skill effects, wave 2: Rime Stomp, Dooming Blow, War Cry

**Design only. Written 2026-12-04 by Fable for the Opus coder. No code, prefab or asset was changed.**
Same method and rules as `docs/briefs/knight_skill_vfx_design.md` (the nine greatsword skills, approved
2026-11-30). Its one rule still holds: **shape comes from meshes and many small pieces at native size, never from
one big stretched sprite; no rings.**

## What is bound today, and why it has to go

Read from `Assets/Gravemarch/Core/Scripts/Editor/KnightFxBuild.cs` and `KnightFx.cs`:

| Skill | Bound today | Problem |
|---|---|---|
| Rime Stomp | `rimestomp.ring` = `FX/Knight/StompRing.prefab`, `rimestomp.ice` = `FX/Knight/StompIce.prefab` | Both are prefab variants of other skills' pieces: `StompRing` is `FX_Sigil_gs_dust_wave` (Rime Sweep's wake) played as a ring, `StompIce` is `FX_ShardIce_Explosion_01` (Shatterblow's frozen burst). A ring and two reused pieces. |
| Dooming Blow | `doomingblow.mark` = Sigil `curse_hit` (flash, then the eye held over the head) | A violet glyph. Purple is the Sorcerer's, and the same source feeds the Sorcerer's bolt hit. |
| War Cry | `warcry.ring` = Sigil `burst_hex` with the wine finish | A drawn ring from the chest, a Hex piece recoloured. |

None of the three was ever shown to the owner as a finished look, so there is no single rejected picture to avoid;
what is ruled out is the family: rings, glyphs, purple, and anything another skill already wears. All three below
are new concepts, not larger versions of the above.

## The three reads at a glance

| # | Skill | Shape language | Colour |
|---|---|---|---|
| 10 | Rime Stomp | low white tongues of frost thrown along the ground from the boot, uneven, with gaps | snow white and pale ice blue |
| 11 | Dooming Blow | one short black stroke straight down onto one foe, a small hard star at the head, a thread of smoke after | soot black, tarnished brass edge, bone-white core |
| 12 | War Cry | a breath blast at the mouth, thin lines of air flying out from the chest, dust jumping at foes' feet | breath white, warm spark, ember amber |

How they sit beside the first nine: Stomp is the only white, soft, low shape that goes out in every direction
(Bonebreaker's dust goes one way; Leap's burst is tall dark spikes; Quake is a dark crack). Dooming Blow is the
only black effect, the only vertical one and the smallest. War Cry is the only effect that starts at the head, has
no weapon and no ground mark, and leaves something on the hero afterwards.

## Where the picks come from

- Contact sheets of the owned effects (battle camera and close, next to the 1.8 m capsule). The repo's
  `docs/fx_preview/` was deleted after the nine-skill review; the surviving sheet halves are in the session
  scratch folder
  (`C:/Users/claud/AppData/Local/Temp/claude/9acf423caba1c5fa/289cce6b-16d8-4538-9f95-8f9ea396ce10/scratchpad/fx/`,
  63 jpg files), which is temporary. I looked at frost-ice, aura-buff,
  bone-dust-debris-rock, other, dark-hex-curse, impact-hit, shockwave-ring, ground-crack-decal,
  lightning-energy, trail-ribbon and slash-arc.
- The prefab files themselves, for child names, particle sizes, counts, lifetimes and start colours.
- Sizes below are read off the sheets and the serialized values. **The coder measures the real visible extent in
  the preview scene and keeps each layer inside its stated size.** Where a number can't be met inside the cap,
  keep the cap and leave the effect smaller.

Synty rule (owner, 2026-12-03): **Synty prefabs keep their shipped shaders, materials and colours.** Below, a Synty
layer is only scaled, re-timed, re-counted, re-aimed and has children switched off. Tints are written only for
Hovl, All In 1 and Gravemarch pieces. That is why the three palettes are built from what the Synty pieces already
are: white foam, pale blue droplets, black smoke, white puffs, amber embers.

How to read the specs: as in the first brief. "Keep" lists are complete: disable every child not listed. Every
layer plays **once** unless it says "held". Contact = the gameplay contact frame in `Techniques.Clips`
(`docs/step8_knight_notes.md`); times are relative to it.

---

## 10. Rime Stomp (Frost) — hop and stamp, reach 3.0 m all round, contact = the landing (`t_stomp_hop`, 0.599 clip s), plants 0.3 s

**Silhouette and colour:** a splash of snow at the boot and six or seven low white tongues of frost shot along the
ground to the edge of the reach, like powder blown off a frozen lake; snow white with pale ice-blue spray.

**Read:** the boot comes down, the ground answers with cold, not with stone. Nothing rises above knee height
except a short spray at the boot, so every foe stays visible while it stiffens. The freeze itself is shown by the
game's existing Frozen and Chilled looks on the foes (unchanged, not part of this brief).

| Layer | Spec |
|---|---|
| **Boot (snow kicked up)** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Cartoony_Jump_01.prefab`. One emitter: 20 white puffs, 0.2–0.3 m each, life 0.5–0.7 s (despite the name it is plain low puffs on the sheet, about 1 m across). **Scale 1.0×.** Count 20 → 40, start speed ×2.5 so the puffs roll out to about 1.2 m and stop; keep them under 0.4 m high. Pack colour (white). **Attach:** ground under the landing boot (the foot bone that lands last), not the hero's centre. **At contact.** Gone by +600 ms. |
| **Boot (ice spray)** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Water_01.prefab`. **Keep both emitters:** `FX_Impact_Water_01` (5 droplets) and `FX_Impact_Small_Dust_01` (12 specks), shipped pale blue (`#CAE2FF`, `#B5D4FF`). **Scale 1.0×.** Count ×3 on both, lifetime cut to 0.5 s. Thrown up and outward in a 70° cone, top about 0.9 m. **Attach:** same boot point. **At contact.** This is the only thing in the skill that goes up. |
| **Frost tongues (the reach)** | `Assets/Synty/PolygonGeneric/Prefabs/FX/FX_Waterfall_Foam_01.prefab`. One emitter of faceted foam pieces, shipped cold white (`#B2B7D6`), looping at 150 a second with pieces 4–15 m: far too big at stock. **Scale about 0.06×** so the largest piece is **0.9 m** and most are 0.3–0.6 m (a downscale, so it stays crisp; the coder sets the scale by measuring). Looping off; each instance emits **one burst of 8 pieces**, life 0.6–0.8 s. **Seven instances per cast**, each a tongue: spawned on the ground 0.8 m from the boot, facing outward, and slid outward over **180 ms**, then left to settle and fade. Directions: seven sectors of about 51°, each tongue placed at random inside its sector but never within 25° of a neighbour, and the whole set gets a random yaw each cast. Lengths uneven: three tongues end at the full reach **R**, the others at 0.7–0.9 R. Flattened to stay under 0.45 m high. **Attach:** ground, world space (they stay where they land if the hero moves off after the 0.3 s plant). **Starts at contact**; fronts arrive by +180 ms; gone by +800 ms. Where a foe stands within 15° of a tongue's line, end that tongue under that foe. |
| **Foes hit (all of them)** | `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_lance_cast.prefab`. **Keep:** `puffs` (4 small blue-white puffs, 0.22–0.36 m, life 0.3–0.5 s). **Disable:** `star` (it is the same frost-star mask as Shatterblow's foe hit). **Scale 1.0×.** Colours as authored. One per foe, **at the shins (0.3 m)**, thrown away from the boot. Spawn at contact + 40 ms per metre from the boot, so the cold is seen travelling outward. Life 0.5 s. Cap 10 per cast, nearest first. |
| **Foes that freeze (3, or 5 with Deep Freeze)** | A second `FX_Impact_Water_01` (same piece, same skill) at that foe's feet, **scale 1.0×**, count ×2, straight up to knee height. Spawn on the frame the Freeze is applied (one beat after its shin puff, about +60 ms later), so "hit, then locked" reads as two steps. A captain, elite, Warden or Lord that is only Chilled gets the shin puff and no spray. |
| **Cold hanging (optional)** | `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Steam_01.prefab`. One emitter of soft translucent pieces (0.5–3 m, alpha 0.52, looping at 5 a second). **Scale 0.3×** (pieces 0.15–0.9 m), looping off, one burst of 6, life cut from up to 10 s to 1.2 s, kept under 0.5 m high. On the ground at the boot. Contact +100 ms to +1.3 s. Drop this layer first if the stomp looks busy or soft. |

**How the reach is shown:** by where the tongues stop. Three of the seven end exactly on R (3.0 m, +0.3 m per
Wider card, times `Stats.Area`), and the shin puffs mark every foe the stomp touched out to that distance. The
tongues are separate pieces with open gaps, each a different length: there is no closed edge anywhere, so it can't
read as a ring. If, in the build, the seven still read as a circle, drop to five tongues with wider gaps before
changing anything else.

**What makes it distinct from the other twelve:** the only skill whose whole shape is soft white and knee-high. It
shares Frost with Rime Sweep (a spiked blue crescent in the air) and Shatterblow (a straight row of solid ice
shards), and neither of those is white, soft or all-round. Against the other ground skills: Bonebreaker's dust
is ivory and moves one way; Headsman's Leap throws tall dark spikes; Grave Quake leaves a dark crack and bone.
Greyscale check: Stomp is the brightest and lowest of the four.

**No hot core.** The white of the snow is already the brightest thing in the skill; nothing is pushed above 1.0.

**Runners-up:** (a) for the tongues, `Assets/Synty/PolygonParticleFX/Prefabs/FX_Steam_02.prefab` (white puffs
2–8 m, 80 a second, life 0.6–0.8 s) at 0.1×, one burst of 8 per tongue: rounder and softer than the foam. (b) for
the boot, `Assets/Synty/PolygonParticleFX/Prefabs/FX_Trail_Exhaust_01.prefab` (white puffs 0.2–0.6 m) as one
burst of 30 in place of `FX_Cartoony_Jump_01`.

---

## 11. Dooming Blow (Hex) — one blow at the strongest foe within 2.4 m, always a crit, contact at `w_mace_slam` 0.488 clip s (greatsword); the one-handed form is the pommel jab, contact 0.46

**Silhouette and colour:** one short black stroke coming straight down on a single foe, ending in a small hard
star at its head, then a thin thread of smoke standing over that foe; soot black with a tarnished brass edge and a
bone-white core.

**Read:** an executioner's knock. Everything is on one body: the stroke points at it, the star is on it, the dust
jumps at its feet as it is driven down, and the smoke stays on it for as long as it is doomed. It is the smallest
effect in the kit on purpose: its weight comes from the crit number, the 0.6 s stagger and the dull hit sound.

| Layer | Spec |
|---|---|
| **Blade (the stroke)** | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 5.prefab`. A thick bronze-and-black arc on the sheet, the heaviest and darkest slash in the pack (arc about 150°, visible radius about 2.5 m at native; 256 px mask). **Keep:** root `Sword Slash 5`, `Trail`, `Cut`, `Sparks`. **Disable:** `Flash`, `Flash1`, `Flash2`, `Flash3`, `Glow`, both `Fire`, `Smoke`, `GroundCrack`, `GroundFlash`, `Wind`, `Leaves`, `Derbis`, `SparksCore`, `Distortion(Delete fro HD and LW)`. **Scale 0.6×** (never above native), arc clipped to the last 70° of the downstroke so it is a short chop, not a sweep. **Tint:** body `#14110F`, edge `#B08A3E`, brightest rim `#EDE3CC`; `Sparks` `#C79A45`. Remove the stock orange and red from every gradient (`#FF7114`, `#FF5619`, `#FF8F38`). **Attach:** parented to the hero, rotated into the vertical plane on the line from the hero to the target, with the arc's end on the target's head. If the target stands farther than the real blade tip, place the end of `Cut` on the target, not on the tip. Contact −90 ms to contact +70 ms, brightest at contact. **On the one-handed pommel jab there is no stroke: skip this layer.** |
| **Impact (the star, the one hot core)** | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Gun Muzzle Flash.prefab`. A small spiked star with short streak sparks on the sheet. **Keep:** `GunMuzzlePlanes` (3 planes, 0.8–1.1 m, life 0.125 s), `GunMuzzleSparks` (10 streaks). **Disable:** `FadeLight` (a light, scale 4) and the root `Gun Muzzle Flash` emitter. **Scale 0.7×** (star about 0.7 m: the cap, it must stay smaller than the foe's torso). **Tint:** planes `#F4EBD6` with emission up to 2.0 for 80 ms, then down; sparks `#C79A45`. No orange left in it (stock sparks are `#FFBD00`). **Attach:** the struck point on the target (head or upper chest, the same point the damage number uses), opening along the blow, that is downward and away from the hero. **At contact.** Life 0.15 s for the star, 0.3 s for the sparks. |
| **Driven down (feet)** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Gunshot_Heavy_Repeating_Tracers_Impact_01.prefab`. **Keep:** `FX_Gunshot_Heavy_Impact_Dust_01` (12 tan puffs, 0.05–0.25 m, shipped `#BEAB84`), `FX_Gunshot_Heavy_Impact_02` (5 chips). **Disable:** the root emitter, `FX_Gunshot_Tracer_MachineGun_01`, `FX_Gunshot_Tracer_MachineGun_Smoke_01`, `FX_Gunshot_Heavy_Repeating_Flash_01`, `FX_Gunshot_Light`, `FX_Gunshot_Heavy_Impact_01` (a 1–2 m flash). **Scale 1.0×**, pack colours. On the ground at the target's feet, puffs pushed outward and low. **Contact +30 ms** (one beat after the star, so the blow is seen to travel down through the body). Life 0.6 s. No crack: only Grave Quake cracks the ground. |
| **Doom on the struck foe (held)** | `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Incense_01.prefab`. A single thin curling strand of smoke on the sheet, about 1 m tall (size 0.1, alpha 0.54, 5 a second, life 5 s, looping). **Scale 1.0×**, pack colour, particle life cut to 1.2 s so the strand stays about 1 m and does not smear behind a walking foe. **Attach:** follows the struck foe, rooted at the top of its head. Starts at contact +100 ms and is held for the Curse time on **that foe only** (8 s, +2 s per Longer Curse card); stopped at once when it dies or the Curse ends. Only one or two exist at a time (6 s cooldown), so it costs nothing in a crowd. It replaces the eye glyph. |
| **Spreading Doom (mastery)** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Smoke_Black_01.prefab`. Shipped as large dark smoke (pieces 8–15 m, 4 a second, life 3–5 s, looping). **Scale 0.07×** (pieces 0.55–1.05 m), looping off, one burst of 4, life cut to 0.5 s, rising to 1.6 m. Pack colour. **Attach:** the spot where the doomed foe died, world space. On the frame the Curse is passed on. The foes that receive the Curse show only the game's shared Curse mark; they do not get a strand. At most 3 of these a second. |

**How the reach is shown:** it is not drawn, because there is no area: the skill picks one foe within 2.4 m. The
black stroke joins the hero to that foe and everything else sits on the foe, so "who was hit" is the whole read.
Nothing is placed at 2.4 m.

**What makes it distinct from the other twelve:** the only black effect; the only one that moves top-down in a
vertical plane on a single body (Shatterblow also chops down, but its read is the row of ice on the ground, in
blue); the only one with a mark held on a foe for seconds; the smallest footprint in the kit (under 1 m outside
the stroke). It is also the only Hex skill without violet. Against Marshal's Cleave, which also has gold: Cleave
is a wide, bright, white-steel crescent at chest height; this is a short, black, vertical chop whose brass is a
dull edge, never a fill.

**Runners-up:** (a) for the stroke, `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash Combo 5.prefab`: a
white-edged cut with a black painted smear; it is a combo prefab that peaks late (0.67 s on the sheet), so its
timing must be cut to the first beat. (b) for the star,
`Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Sparks_01.prefab` (thin warm line sparks, shipped `#FFD495`;
the Dungeon Realms file, not the Rivals or ParticleFX one), looping off, one burst of 14, life 0.3 s: sparks
only, no star.

---

## 12. War Cry (Blood) — a shout every 14 s, upper body over running legs, contact = the shout frame (`t_cry_c`, 0.45 clip s); staggers foes within 4 m; attack speed and life steal for 5 s

**Silhouette and colour:** a short blast of breath from the mouth, a burst of thin air lines flying out from the
chest in all directions, and dust jumping at the feet of each foe that flinches; breath white with warm sparks,
then a few amber embers on the hero while the cry lasts.

**Read:** sound made visible, and nothing else. The source is the head and chest, never the ground and never the
sword. He keeps running through it, so every layer is light, short and either rides the hero or is left behind in
the world. There is no hit, so there is no impact flash anywhere.

| Layer | Spec |
|---|---|
| **Mouth (the bellow)** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_CannonShot_01.prefab`. On the sheet: a cone of white puffs with warm streaks shot from a point, about 3 m long. **Keep:** `FX_CannonShot_Smoke_01` (white puffs 0.5–2 m, burst 100), root `FX_CannonShot_01` (warm streaks, shipped `#F4CD79`, burst 50). **Disable:** `FX_CannonShot_Flash_01` (5–8 m flash), `FX_CannonShot_Blast_01`, `FX_CannonShot_Light_01`. **Scale 0.15×** (puffs 0.08–0.3 m, cone about 1.2 m long and 0.5 m wide at the end). Counts 100 → 24 and 50 → 12; lifetimes cut to 0.35 s. Pack colours. **Attach:** the head bone at the mouth, pointing along the hero's facing, tipped 10° up; simulated in world space so it is left behind as he runs on. **At contact.** Gone by +400 ms. Nothing of it may sit on the face after +60 ms. |
| **Chest (the roar through the air, the reach)** | `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_EnergyPush_01.prefab`. One emitter: 80 thin white streaks, 0–0.1 m wide, shot outward at 5–12 m/s, life 0.3–1 s. On the sheet it is a sparse burst of short lines out to about 3 m. **Scale 1.0×.** Count 80 → 120. Start speed fixed at 12 m/s and **life set to R ÷ 12 s** (0.33 s at 4 m) so every streak dies at the edge of the reach. Squash the burst to a low dome: streak directions within 15° of level. If the streaks are too short to read as lines, raise the length (velocity stretch), not the width or the scale. Pack colour (white). **Attach:** chest height (1.3 m) at the hero's position at contact, world space; streaks start 0.6 m out from the chest so nothing covers the hero. **At contact.** Gone by +350 ms. |
| **Foes that flinch** | `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_FallingDust_Small_01.prefab`. Two emitters of tan dust (shipped `#A69577`): `FX_FallingDust_Small_01` (soft pieces up to 1 m, alpha 0.29) and `FX_FallingDust_Long_Small_01` (fine specks). On the sheet it settles as a low pale heap. **Scale 0.5×** (pieces up to 0.5 m). Each emitter: one burst (5 soft pieces, 4 specks) in place of the 2 s stream; life cut to 0.6 s; pushed 0.5 m away from the hero and kept under 0.4 m high. Pack colours. **Attach:** the ground at the feet of each foe that is staggered. Spawn at contact + distance ÷ 12 s, the frame the air lines pass that foe, so the dust is seen to be knocked loose by the cry. One per staggered foe, cap 12, nearest first. **A captain, elite, Warden or Lord does not stagger and gets no dust:** the effect must not claim a flinch that did not happen. |
| **While the cry lasts (held, optional: see the question below)** | `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Dust_Embers_Small_01.prefab`. Sparse amber embers (shipped `#FFA300`, 20 a second, life 1–5 s, looping). **Scale 0.5×.** Rate 20 → 8, life cut to 0.8 s, rising 0.6 m. Pack colour. **Attach:** follows the hero at the shoulders (1.5 m), world-space simulation so the embers trail a little behind a running hero and die. On from contact +150 ms for the buff time (5 s, +1 s per Lasts longer card, plus Bloodlust's extension), then emission off and the last ember gone within 0.8 s. No more than 8 alive at once. This is a few sparks, not an aura: nothing wraps the body. |

**How the reach is shown:** by the air lines dying at 4 m and by the dust at the feet of every foe that was
actually staggered. The lines are over a hundred separate thin streaks with empty space between them and they
are gone in a third of a second: there is no edge and no band, so nothing reads as a ring. If the build still
shows a visible "shell" at the moment all streaks end together, spread the lives over 0.8–1.0 of R ÷ 12.

**What makes it distinct from the other twelve:** the only effect that begins at the head; the only one with no
blade trail, no solid piece and no ground mark; the only one made of air; the only one that leaves a state on the
hero. Colour: it is a Blood skill, but nothing is cut, so it carries no wine at all. Red Harvest and Rending
Flurry keep dark wine to themselves, and War Cry reads as breath and heat. Against Bonebreaker (also dust): there
the dust is one ivory wall moving one way from the boot; here it is small separate puffs under foes, on every side.

**No hot core.** The warm streaks in the breath are the brightest thing and stay at pack brightness.

**Runners-up:** (a) for the mouth, `Assets/Synty/PolygonParticleFX/Prefabs/FX_Steam_03.prefab` (a short jet of
white puffs on the sheet) at 0.3×, one burst, 0.3 s: softer, no sparks. (b) for the foes' dust,
`Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_FallingDust_01.prefab` (the larger sibling) at 0.3×.

---

## Duplicate table

Every prefab used here, and the one skill that uses it. 14 prefabs, 14 different paths, none of them in
`KnightFxBuild.Kits` (the nine skills, the weapon and Aegis) and none in the Sorcerer's kit
(`SorcererSandboxBuild.Kits`), checked by path on 2026-12-04. The coder repeats the check by GUID.

| Prefab | Skill | Layer |
|---|---|---|
| ParticleFX `FX_Cartoony_Jump_01` | Rime Stomp | boot snow |
| ParticleFX `FX_Impact_Water_01` | Rime Stomp | boot spray, and the foes that freeze |
| Generic `FX_Waterfall_Foam_01` | Rime Stomp | frost tongues (seven instances) |
| Brushwork `FX_Brushwork_lance_cast` (`puffs` only) | Rime Stomp | foes hit |
| Dungeon Realms `FX_Steam_01` | Rime Stomp | cold hanging (optional) |
| Hovl `Sword Slash 5` | Dooming Blow | the stroke |
| Toolkit `Gun Muzzle Flash` | Dooming Blow | the star |
| ParticleFX `FX_Gunshot_Heavy_Repeating_Tracers_Impact_01` | Dooming Blow | dust at the feet |
| Dark Fantasy `FX_Incense_01` | Dooming Blow | doom strand (held) |
| ParticleFX `FX_Smoke_Black_01` | Dooming Blow | Spreading Doom |
| ParticleFX `FX_CannonShot_01` | War Cry | mouth |
| Rivals `FX_EnergyPush_01` | War Cry | air lines |
| Dungeon Realms `FX_FallingDust_Small_01` | War Cry | foes that flinch |
| Dungeon Realms `FX_Dust_Embers_Small_01` | War Cry | embers while it lasts (optional) |

`FX_Impact_Water_01` is used twice inside Rime Stomp, which the rule allows. Runners-up add 6 more, all
different from the picks and from each other.

Notes for the check:
- **Near-names that are taken.** The Sorcerer uses ParticleFX `FX_Smoke_Black_Small_01`, `FX_Impact_Wood_01`,
  `FX_Impact_Metal_01`, `FX_Impact_Large_01`, `FX_Impact_Small_01`, `FX_Impact_Dirt_01`, Rivals
  `FX_EnergyPull_01`, Hewn `FX_Hewn_lance_cast` and the All In 1 `Thick Smoke`. None of those is picked here; the
  picks are the differently named files in the table.
- **`FX_EnergyPush_01`.** It is not in either live kit. It is still named as a source in the old Step 8 table
  (`GMStep8Fx.Rows`: `t_cry_ring` and the Sorcerer's `tide_push`), whose `tide_push` copy is not on any Sorcerer
  cast today (Red Tide plays `Water Splash`, `FX_BloodSplat_01`, `FX_PowerDraw_01`, `FX_Blood_Splatter_01`,
  `FX_Trail_Dust_01`). If the coder finds a live Sorcerer cast playing it, stop and use the fallback: the Hovl
  `Sword Slash 17.prefab` needle lines at 0.4×, tinted `#F2E8DA`, and report it.
- **Pieces I chose not to use because they are still wired elsewhere:** Sigil `hit_puff` (the greatsword's worn
  finish hit mark), Sigil `mace_blow` (the mace swing), Sigil `gs_dust_wave`, Synty `FX_ShardIce_*`, the
  `SM_Prop_Crystal_*` props and `PolygonDungeonRealms_Crystal_02` (the Sorcerer's ice).
- `FX/Knight/StompRing.prefab` and `FX/Knight/StompIce.prefab` must not be on any cast after this work. Leave the
  files alone unless the lead asks for them to be deleted.

## Rules for the coder (the first brief's twelve still apply; these are the additions)

1. **Synty stays as shipped.** No tint, no material or shader change on any Synty layer here. Allowed: scale,
   count, lifetime, speed, direction, looping off, children off. If a Synty piece only works with a tint, stop
   and ask.
2. **Downscales are large on purpose.** `FX_Waterfall_Foam_01` (about 0.06×), `FX_Smoke_Black_01` (0.07×) and
   `FX_CannonShot_01` (0.15×) are scenery-sized effects used as small pieces. Set the scale by the visible size
   written in the spec, not by the multiplier.
3. **No rings.** No layer may close a circle or show a band. Stomp's tongues keep gaps of at least 25°; War Cry's
   lines keep their gaps and must not end as a visible shell.
4. **Brightness.** One hot core in the whole wave: Dooming Blow's star, 80 ms, emission up to 2.0. Stomp and War
   Cry have none.
5. **Colour.** No purple, violet, magenta or red in any gradient of any kept child, and no leftover orange in the
   two tinted pieces (`Sword Slash 5`, `Gun Muzzle Flash`). The only amber is War Cry's embers and the warm
   streaks in its breath.
6. **Never cover the hero.** Stomp's tongues start 0.8 m out; War Cry's lines start 0.6 m out; the breath leaves
   the face within 60 ms. The doom strand sits on the foe, never on the hero.
7. **War Cry never stops the legs.** All four of its layers are world-space or follow the hero; none may assume
   he stands still.
8. **Honest marks.** Dust or puffs only on foes the rule actually affected (staggered, hit, frozen). Nothing on
   foes the rule skips.

## Build checklist

1. In `KnightFxBuild.Kits`, remove `rimestomp.ring`, `rimestomp.ice`, `warcry.ring`, `doomingblow.mark` and add
   the keys for the layers above (suggested: `rimestomp.boot`, `rimestomp.spray`, `rimestomp.tongue`,
   `rimestomp.foe`, `rimestomp.cold`; `doomingblow.blade`, `doomingblow.star`, `doomingblow.feet`,
   `doomingblow.strand`, `doomingblow.spread`; `warcry.mouth`, `warcry.air`, `warcry.foe`, `warcry.embers`).
   Check all 14 by GUID against the Knight kit and the Sorcerer kit.
2. Rewrite the five entry points in `KnightFx.cs` (`Stomp`, `StompIce`, `WarCry`, `Doom`, `DoomSpread`) and
   their callers in `Techniques.cs` (lines 794, 804, 817, 908, 983 today). They need more than they are given
   now: Stomp needs the landing foot and the hit and frozen foe lists; Doom needs the hero, the struck point and
   whether the greatsword slam or the pommel jab played; War Cry needs the hero (head and chest), the reach and
   the list of foes actually staggered.
3. Update the per-key entries in `KnightFxLimits.cs` (line 79 `rimestomp.ring`, line 83 `warcry.ring`) and
   `KnightFxCover.cs` (line 82, the `warcry.ring` `pulse` special case) for the new keys; remove the old ones.
4. Rime Stomp: seven tongues with the sector, gap, length and slide rules; shin puffs timed by distance; spray on
   the Freeze frame for the frozen foes only; reach from the live radius (cards and `Stats.Area`).
5. Dooming Blow: stroke only on the greatsword slam; star on the struck point at contact; dust at +30 ms; the
   strand follows the foe and stops on death or when the Curse ends; Spreading Doom burst capped at 3 a second.
   The shared Curse status mark is untouched.
6. War Cry: breath on the head bone; air lines with life = reach ÷ 12; dust only on staggered foes, timed by
   distance; embers for the real buff time including Bloodlust, then off.
7. Turn looping off on every emitter except the two held layers (doom strand, embers); every other layer's last
   particle is gone by the time written in its spec.
8. Per change: compile and a quick editor test only. At the end: one sandbox build that opens straight on these
   three skills.
9. Proof, in the player build, checked by the coder before the owner sees it: for each skill, shots at the high
   battle camera at contact +0, +50, +150 and +300 ms, alone and in a crowd of 15, plus one shot of the held
   layers (doom strand at +3 s, embers at +2 s while running). Then one sheet with all twelve skill peaks side by
   side, and the same sheet in greyscale: the three new silhouettes must be told apart from each other and from
   the nine. Delete the shots after the review; do not commit them.
10. Report every place the build differs from this brief (a child that turned out to draw a ring, a scale that
    could not be reached, a runner-up used), and do not commit unless asked.

## Questions for the owner

1. **Dooming Blow's colour.** Soot black with a dull brass edge and a bone-white star (as written), because
   purple is the Sorcerer's. The Curse mark it leaves on foes is still the game's shared violet mark. Keep that
   mark as it is, or should the shared Curse mark change colour too (a separate job)?
2. **War Cry while it lasts.** A few amber embers at the shoulders for the 5 s (as written), or nothing on the
   hero at all, as the earlier "no aura" ruling had it? The embers are orange, not red, but the Cinder enemies are
   also orange: say if that is too close.
3. **War Cry without wine.** It is a Blood skill shown as breath and dust only (as written). If it should carry
   the Blood colour, the only place I would put it is a dark wine tint on the air lines' tails, which means
   swapping that layer to the tintable Hovl fallback.

## Owner answers (2026-12-04)

1. Dooming Blow: the violet Curse mark goes (purple is the Sorcerer's); the doom shows as the thin black smoke strand only.
2. War Cry: no amber embers.
3. War Cry: no blood-wine colour.
