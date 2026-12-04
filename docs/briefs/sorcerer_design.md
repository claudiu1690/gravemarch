# The Sorcerer: design brief (staff, spells, looks, runes, hero pick)

**Design only. Written 2026-12-01 by Fable for Codex to build. No code, scene, prefab or asset was changed.**
It covers plan step 10. It follows `knight_skill_vfx_design.md` (same layer format, same global rules) and
`fixed_gear_runes_plan.md` (one fixed weapon, looks after 1, 3 and 5 Lord wins, 2 Domain-rune sockets).

**What I looked at.** The contact sheets in `Gravemarch_lanes/inventory/docs/fx_preview/` (frost, hex, blood, bone,
lightning, impact, thrust, trail, aura, fire 2, ground 3, other 3) and `index.tsv`; the Sorcerer lane in
`Gravemarch_lanes/carry` (`Spells.cs`, `HeroStaff.cs`, `docs/step8_sorcerer_notes.md`); `BuildData.cs`,
`SkillTracks.cs`, `GMMenuStyle*.cs`; the Kevin Iglesias spellcasting folder; two staff icons.
**What I could not look at:** no render of the six Sidekick Sorcerer outfits or of 8 of the 10 staff models is in
the repo (the Gate 0 sheets were deleted). Section 2 is built from the lead's written notes on them and is marked
"not seen". No web research was done; genre references are from memory.

## Where the Sorcerer stands today

- **On `round37`:** `HeroKit.Sorcerer` (life 240, ranged), the nine `SkillDef`s, and empty stubs (`Spells.cs`,
  `HeroStaff.cs`, `GMHeroSelectScreen.cs`).
- **In the `carry` lane (not merged):** the Staff Bolt with its cards, the staff grip, outfit 03 hooded, the three
  step-8 spells (Withering Glyph, Blood Ray, Red Tide), proofs over 15 battles with 0 deaths.
- **Superseded by fixed gear:** the lane's Apprentice's Staff item, `wornSorcerer`, and the gloves, boots and
  trinket drops. None of that ships. The staff is fixed; the looks in section 2 replace it.

## Skill count

| | Knight-Marshal | Sorcerer |
|---|---|---|
| Auto-attack ("Weapon Attack" on the card) | Weapon Attack (greatsword) | Staff Bolt |
| Own skills live in `BuildData` | 8 | 8 |
| Own skills parked or new | 3 parked (Rime Stomp, Dooming Blow, War Cry) | **4 new (this brief)** |
| Total with the attack | **12** | **13** |
| Shared (unchanged) | Bulwark, Grave Circle, Crimson Aegis | the same three |

The Knight's VFX brief covers 9 (8 live skills and the Cleave). The plan asks for "4 more Sorcerer spells", which
gives him one per Domain and 13 in all, one more than the Knight. **Decided (owner, 2026-12-01): all 13 stay,
the Charnel Skull included.** The three shared skills keep their effects on both heroes; they are not in this brief.

---

# 1. Spell kit

## How the Sorcerer differs from the Knight on screen

The Knight's effects are meshes that ride the blade: slashes, spikes, a crack. The Sorcerer's rule is the
opposite: **his effects leave him.** They fly, drift, fall, bounce, stand on the ground or circle him. Nothing
of his is a slash, and nothing sits on his body except the staff glow.

**Palette.** His own colour is corpse-light teal (the bolt and the bare staff): body `#28C7A5`, core `#BFF5E6`,
shadow `#0B3A32`. Domain spells use the game's Domain colours: Frost `#4A90C4` / `#CFEFFF`, Hex `#7B4FD6` /
`#2A1B52`, Blood dark wine `#6B1A2E` / `#4A1022` (never brighter than `#8A2A40`), Bone ivory `#D8CDB4` /
`#B9AD92`. **Frost must stay on the blue side.** The Sigil frost set is cyan (`#6EF2F6`) and would read as the
teal bolt, so no Sigil frost missile or zone is used. No red, no magenta, no pink, nothing grey.

## The thirteen reads at a glance

| # | Spell | Verb | Shape language | Colour | In code? |
|---|---|---|---|---|---|
| 0 | Staff Bolt | fire | small bright teal dart; its tail takes the head rune's colour | teal, rune tail | lane |
| 1 | Rime Lance | pierce | one long solid ice spear | glacier blue | yes |
| 2 | Hoarfrost Field | settle | a patch of small ice crystals growing out of the ground | glacier blue | yes |
| 3 | Glacier Heart | drift | a slow dark orb that spits ice darts, then bursts | navy core, pale arcs | **new** |
| 4 | Witchmark | seek | a curving violet dart that hops from the dead to the living | violet | yes |
| 5 | Withering Glyph | trap | a drawn rune of violet letters on the ground; a dome snaps shut and thorns jump out | ink violet | lane |
| 6 | Witchfall | smite | one thin bolt straight down from the sky | pale violet | **new** |
| 7 | Blood Ray | hold | one thick dark beam that turns with him | dark wine | lane |
| 8 | Red Tide | throw back | a crown of liquid splashes thrown outward | dark wine | lane |
| 9 | Bloodstones | circle | three dark shards circling him | dark wine | **new** |
| 10 | Grave Spikes | erupt | a straight row of knuckle-bones bursting from the ground | ivory | yes |
| 11 | Marrow Shards | scatter | a fan of thin bone needles | ivory | yes |
| 12 | Charnel Skull | bounce | a real skull tumbling from foe to foe | bone and dust | **new** |

No spell draws a ring, disc, arrow or chevron. One spell, the Withering Glyph, draws a rune on the ground by the
owner's decision (2026-12-01): rune letters, not a circle. Two existing looks are replaced: Hoarfrost's
`FX_Sigil_zone_frost` (a rune circle with a triangle) and the Glyph's `FX_Step8_glyph_set_primary` and
`_go_primary` (a dark disc with rings, a ringed dome).

## How to read the layer specs

Same as the Knight brief: **Path** is the `prefab_path` in `index.tsv`; **native** sizes are my reads off the
sheets plus the index's max particle size, so Codex measures the real extent in the preview scene and stays
inside the cap; child names are the GameObject names in the prefab; "Keep" lists are complete; every layer
plays once unless it says "held". **Cast** times are the release point measured in the source clip in
`docs/anim_r36_clips.txt` (on enemy rigs); Codex re-measures on the hero and writes a `current_casts.tsv` row
for each spell. All casts play on the upper body only: the legs never stop, as the bolt already does.

**Cards.** Every spell uses the existing card system: small upgrade tracks (`SkillTracks.T`), one Mastery, and
for the bolt a Capstone and an Evolution. New spells come from the Domains you hold, like every other skill.
Numbers on new spells are start values for the sandbox.

---

## 0. Staff Bolt — the auto-attack, every 1 s, 14 m, passes through one foe (`k_c_bolt`, release 0.383 s)

**Card name:** "Weapon Attack". **Line:** "A bolt flies from your staff at the nearest foe and passes through it."
**Clip:** `HumanM@MagicAttackDirect1H01_R` (staff hand; built in the lane).
**Cards (built in the lane):** More damage ×4, Faster ×3, Passes through one more ×3. Mastery **Bursting Bolt**
("Every third bolt bursts in a small area."), Capstone **Forked Bolt**, Evolution **Bolt Storm** (a fan of three).

**Read:** a hard teal dart with a smoke tail in the colour of the head rune. It fires most often, so it is the
smallest. **Decided (owner, 2026-12-01): the bolt takes rune colour.** The dart itself is always teal, so he is
always recognisable; the layers round it change (table below).

| Layer | Spec |
|---|---|
| **Flight** | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_primary.prefab` (512×512, native 0.78 m). The owner's approved teal rune bolt. **Keep:** `core`, `missile_hex`. **Disable:** `halo`. **Scale 1.0×.** Core `#BFF5E6`, body `#28C7A5`. Emission 2.0 on the core only. |
| **Tail (new; rune-coloured)** | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Ghost Trail.prefab` (512×512, native teal `#2F7466`). **Keep:** `Trail`, `TrailDark`. **Disable:** `GhostSphere`, `CenterSmoke`, `DropSmoke`. **Scale 0.5×**, trail life 0.18 s (about 4 m of tail at 22 m/s, 0.25 m wide). Parented to the bolt. Without it the 0.78 m bolt is a dot from the battle camera. `Trail` takes the head rune's colour, `TrailDark` the shaft rune's deep shade (see "The bolt's rune colour"). |
| **Cast** | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_cast_primary.prefab` (native 0.77 m). **Keep:** `core`, `hex_cast`. **Disable:** `triangle`. At the staff head on the release frame, 0.12 s. |
| **Hit** | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_hit_primary.prefab` (128×128, native 0.89 m: never above 1.0×). **Keep:** `core`, `curse_hit`. **Disable:** `eye`. One per foe passed through, chest height, 0.15 s. |
| **Bursting Bolt (Mastery)** | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_burst_primary.prefab` (native 2.2 m: the burst's real size). **Keep:** `burst`, `core`. **Disable:** `stamp` (the ground ring). 0.25 s. |

### The bolt's rune colour

| Layer | No rune | Head rune only | Two runes |
|---|---|---|---|
| Dart (`core`, `missile_hex`) | teal | teal | teal |
| Tail, bright strand (`Trail`) | teal `#28C7A5` | head rune's body colour | head rune's body colour |
| Tail, dark backing (`TrailDark`) | `#0B3A32` | head rune's deep shade | **shaft** rune's deep shade |
| Hit, the arc (`curse_hit`) | teal | head rune's edge colour | head rune's edge colour |
| Hit, the centre (`core`) | `#BFF5E6` | `#BFF5E6` | `#BFF5E6` |
| Bursting Bolt (`burst`) | teal | head rune's body colour, teal `core` | the same |
| Cast flash at the staff head | teal | head rune (it is the staff's own pulse, section 3) | head rune with the shaft rune's rim |

Body / edge / deep shade per Domain: Frost `#4A90C4` / `#CFEFFF` / `#1E4E7A`. Hex `#7B4FD6` / `#B79CFF` /
`#2A1B52`. Blood `#6B1A2E` / `#C0562E` / `#2A0A14`. Bone `#D8CDB4` / `#F4EAD2` / `#6B6255`.

- **Two runes of one Domain:** bright strand and backing from the same Domain; the tail is 20% longer (life 0.22 s).
- **Grade** changes the tail's opacity only (Lesser 60%, Greater 80%, Grand 100%), never its colour or width.
- **Bolt Storm and Forked Bolt** bolts are tinted the same way.
- **Kept clear of enemy red and enrage magenta:**
  - *Blood* is the risk for red. Its tail is **alpha-blended, never additive**, no emission, and never lighter
    than `#8A2A40`. Its bright parts (the hit arc) shift toward ember orange `#C0562E`, not toward red. Elite red
    is bright and glowing; this is dark and matt, and the teal dart at its head is something no elite has.
  - *Hex* is the risk for magenta. Its bright end is blue-violet `#B79CFF`; emission on the tail is capped at 1.0
    so bloom can't push it pink; every gradient is checked for hues past violet toward pink, as in the Knight
    brief.
  - *Frost* next to teal: the Frost tail is the bluest shade `#4A90C4` with no cyan, so dart and tail stay two
    colours.
  - Proof: one shot per Domain of twenty bolts crossing an elite with its red warning glow and an enraged foe.

**Why it reads in a crowd:** the teal dart is used by nothing else in the game, and the tail turns a dot into a
line that points back at him and shows his build at a glance.
**Runner-up for the flight:** `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Magic_Missile_01.prefab`
retinted teal (a thinner line; fainter on the sheet).

---

## 1. Rime Lance (Frost) — every 2.5 s, pierces (`k_c_direct`, left hand)

**Line (in code):** "An ice lance flies at your target, piercing foes and Chilling them."
**Clip:** `HumanM@MagicAttackDirect1H01_L` (today's flick).
**Cards (in code):** More damage ×4, Faster ×3, Pierces one more ×3. Mastery **Twin Lance**. Evolution `winterspear`.

**Read:** one long solid spear of ice, the longest straight thing he throws.

| Layer | Spec |
|---|---|
| **Flight** | `Assets/Gravemarch/FX/Hewn/FX_Hewn_missile_frost.prefab`. Mesh spear (native 2.8 m long, about 0.3 m wide). **Keep:** `spear`, `chips`. **Scale 1.0×.** As authored (`#358EDE` body, `#B6F1F9` facets). Twin Lance: two instances 0.5 m apart, the second 60 ms later. |
| **Cast** | `Assets/Gravemarch/FX/Hewn/FX_Hewn_lance_cast.prefab` (mesh, 0.85 m). **Keep:** `jut`, `chips`. At the left palm on release, pointing along the aim, 0.15 s. |
| **Each foe pierced** | `Assets/Gravemarch/FX/Hewn/FX_Hewn_frozen_snap.prefab` (mesh chips, 0.16 m each). **Keep:** `chips`. **Scale 1.3×**, count ×2, thrown along the lance's path. 0.4 s. Cap 10. |
| **Evolved lance (Winterspear)** | `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_missile_frost.prefab` (512×128, native 3.2 m). **Keep:** `streak`. **Disable:** `puffs`. **Scale 1.0×.** White core, `#3098F2` body. Replaces the flight layer once evolved. |

**Why it reads:** a lit mesh, longer than a skeleton is tall, moving in a straight line through the pack.
**Runner-up:** `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Ice Projectile.prefab`
is too small here and is used by Glacier Heart; so the runner-up is the Brushwork streak as the base lance and
no separate evolved look.

---

## 2. Hoarfrost Field (Frost) — every 6 s, a zone on the thickest crowd (`s_c_spread`, release 0.450 s)

**Line (in code):** "A field of frost damages and Chills enemies caught inside."
**Clip:** `HumanM@MagicAttackOmni02` (new key `s_c_spread`: both arms open low). Fallback today's `k_c_ground`.
**Cards (in code):** More damage ×4, Wider ×3, Faster ×3, Lasts longer ×3. Mastery **Deep Frost**.

**Read:** the ground itself freezes: small crystals push up across the patch, most at the centre, thinning to
the edge. The field is drawn by many small solid pieces, never by a disc.

| Layer | Spec |
|---|---|
| **Ground (the field), held** | `Assets/Gravemarch/FX/Hewn/FX_Hewn_frozen_crust.prefab` (mesh crystals, native 1.16 m cluster). **Keep:** `crust`. **Scale 0.8–1.1×** (random). **18 instances** at radius R (the skill's real radius), 30 at the widest card level: random spots, denser toward the centre, the outermost six exactly on the edge so the edge is readable. They grow from the centre outward over 0.3 s, hold for the field's life, sink over the last 0.4 s. `#2E86D9`, facets `#AEECF4`. |
| **Each Chill tick on a foe** | `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_frozen_crust.prefab` (256×512, native 1.3 m: native only). **Keep:** `spikes`. **Disable:** `rime`. **Scale 0.5×**, at the foe's feet, 0.2 s. Cap 8 per tick, nearest the centre first. |
| **The field ends** | `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_frozen_snap.prefab` (512×512, native 1.6 m). **Keep:** `star`. **Disable:** `puffs`. **Scale 0.6×**, one on each of six crystals as they break, 0.15 s. |

**Why it reads:** standing crystals survive a pile of bodies, and their density shows where the middle is.
**Runner-up:** `Assets/Gravemarch/FX/Sigil/FX_Sigil_frozen_crust.prefab` scattered the same way, retinted from
cyan to `#4A90C4` (flat marks, not meshes; weaker).

---

## 3. Glacier Heart (Frost) — NEW — every 9 s, a slow orb through the crowd (`s_c_push`)

**Line:** "A slow orb of ice drifts through the crowd, throwing ice at foes near it, then bursts. Foes hit are Chilled."
**What it does:** the orb leaves the staff toward the thickest crowd (`Hero.DensestDirection`) and drifts 9 m at
3 m/s. Every 0.4 s it throws a dart at each of the 2 nearest foes within 3.5 m (power 0.5, Chill). At the end it
bursts: 3 m, power 1.6, Chill.
**Cards:** More damage ×4, Sooner ×3, One more dart ×2, Drifts further ×2. **Mastery Deep Winter:** "When the
orb bursts, the foes it reaches freeze."
**Clip:** `HumanM@MagicAttackDirect2H02` (new key `s_c_push`: a two-hand push, the staff rides the right hand).
Not yet seen on the hero with a staff: Gate 0 first. Fallback `k_c_direct`.
**Genre reference:** Diablo II's Frozen Orb: a slow carrier that does its damage on the way.

**Read:** the only slow thing he makes. A dark ball crawling with pale arcs, spitting small darts sideways.

| Layer | Spec |
|---|---|
| **The orb, held 3 s** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Portal_Sphere_01.prefab` (512×512, native 3 m with arcs, core about 1 m). **Keep:** `FX_Portal_Sphere_01` (the dark core), `FX_Electricity_01` (the arcs). **Disable:** `FX_Portal_01_Open`, `FX_Electricity_01_Open`, `FX_Portal_Dots_01`. **Scale 0.6×** (core 0.6 m, arcs to 0.9 m). Core `#12264A`, arcs `#CFEFFF`, emission 1.0. Carried at 1.2 m height. |
| **Darts** | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Ice Projectile.prefab` (128×128, native 0.9 m: never above 1.0×). **Keep:** `Head`, `Trail`, `TrailBack`. **Disable:** `FadeLight`, `IceFlares`, `SnowFlakes`. Retint from teal-cyan to `#4A90C4` with a `#CFEFFF` head. 18 m/s from the orb to the foe. |
| **Dart hits a foe** | `Assets/Gravemarch/FX/Sigil/FX_Sigil_frost_hit.prefab` (1024×1024, native 1.6 m). **Keep:** `core`, `spokes`. **Disable:** `cross`, `stamp`. **Scale 0.5×.** Retint cyan to `#4A90C4` / `#CFEFFF`. 0.15 s. |
| **The burst** | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Ice Muzzle Flash.prefab` (128×128: native only). **Keep:** `IceMuzzleCone`, `IceFlares`. **Disable:** `FadeLight`, `Glow Spheres`, `Muzzle Flash`, `SnowFlakes`. **Scale 1.0×, seven instances** pointing outward at uneven angles from the orb's last position (shards thrown 2.5–3 m). The orb's core shrinks to nothing over the same 80 ms. This is the spell's one hot frame. 0.3 s. |

**Why it reads:** dark and slow against a pale fast crowd; the darts show who is being hit while it travels.
**Runner-up for the orb:** `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Dark Magic Orb.prefab`
(128×128, already used by an enemy cast as `k_hex_orb`, so only if the Portal sphere fails).

---

## 4. Witchmark (Hex) — every 3 s, a seeking bolt (`k_c_call`, release 0.633 s)

**Line (in code):** "A seeking bolt Curses a foe; the Curse jumps on when it dies."
**Clip:** `HumanM@MagicAttackCall1H01_L` (registered as `k_c_call`: he points the victim out). Today it shares
the lance's flick; this gives it its own motion.
**Cards (in code):** More damage ×4, Faster ×3, Jumps one more ×2. Mastery **Second Mark**.

**Read:** a small violet dart that curves to its target; when the target dies, the same dart leaps out of the
body to the next foe. The jump is the spell, so the jump is drawn.

| Layer | Spec |
|---|---|
| **Flight and each jump** | `Assets/Gravemarch/FX/Hewn/FX_Hewn_missile_hex.prefab` (mesh, native 1.4 m). **Keep:** `dart`, `chips`. **Disable:** `orbit` (small circling pieces: a ring from above). **Scale 1.0×.** Retint `#A34EDB` to `#7B4FD6`, facets `#D9CCFF`. Flies a curved path (side offset 1 m at the midpoint). A jump starts at the dead foe's chest, 14 m/s. |
| **Cast** | `Assets/Gravemarch/FX/Hewn/FX_Hewn_hex_cast.prefab` (mesh, 0.6 m). **Keep:** `jut`, `chips`. At the left hand on release, 0.15 s. |
| **Lands on a foe** | `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_curse_hit.prefab` (512×512, native 2.75 m). **Keep:** `splat`. **Disable:** `puffs`. **Scale 0.35×** (about 1 m). `#7E29E0` body; replace the stock pink `#F5A5F8` with `#D9CCFF`. 0.18 s. The Cursed status mark itself is unchanged. |

**Why it reads:** the dart leaving a falling body is a motion nothing else makes.
**Runner-up:** `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_missile_hex.prefab` (a flat violet streak, 512×128;
remove its pink).

---

## 5. Withering Glyph (Hex) — every 7 s, a trap on the thickest crowd (`k_c_ground`, release 0.433 s)

**Line (in code):** "A glyph on the ground. It goes off when stepped on, Cursing and slowing foes."
**Decided (owner, 2026-12-01): this spell gets a drawn rune on the ground.**
**Clip:** `HumanM@MagicAttackGround01_L` (as built in the lane).
**Cards (built in the lane):** More damage ×4, Wider ×3, Sooner ×3, One more glyph ×2. Mastery **Lingering Glyph**.

**Read:** a cluster of violet rune letters written on the ground, with thin smoke rising while it is live. A foe
steps on it, three thorns jump out of the letters, a violet dome snaps over the spot and thorns catch every
foe's feet. It is writing, not a circle: no ring, no disc under it.

| Layer | Spec |
|---|---|
| **The drawn rune (held up to 6 s)** | `Assets/Gravemarch/FX/Step8/FX_Step8_glyph_set_alternate.prefab` (256×256, native 2.4 m; built on Synty Rivals `FX_Runes_01`; sheet `dark-hex-curse_2.png` R2C1: rows of rune letters). **Keep:** `FX_Runes_01`, `Runes_Inner`. **Disable:** `dark(Clone)` (the dark disc) and `Runes_Outer` (the outer band: it closes into a ring from above). **Scale 0.9×, never above 1.0×** (256 px): the letters cover the spell's 2.2 m. Laid flat on the ground, random yaw. Letters `#7B4FD6`, bright strokes `#B79CFF`, emission 1.0. The letters write themselves in from the centre over the 0.4 s arming time, hold with a slow pulse (80% to 100%, 1.2 s), and fade over 0.5 s if never sprung. If `Runes_Inner` alone still reads as a closed circle in the preview scene, cut its emission arc to 300° and report it. |
| **It is live** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Poison_Purple_01.prefab` (256×256, motes 0.14 m). **Keep:** both emitters. **Scale 1.0×.** `#5A36B8` at 60% alpha, no emission. Starts when the trap is armed, so "smoke means live". |
| **Thorns out of the rune (when it goes off)** | `Assets/Gravemarch/FX/Hewn/FX_Hewn_curse_mark.prefab` (mesh, three shards, native 1.9 m across). **Keep:** `crown`. **Scale 0.6×**, at the rune's centre, points up: the shards shoot up 1 m in 80 ms and fall back by 300 ms. `#2A1B52` with lit edges `#9B7DF0`. The rune's letters flash to `#D9CCFF` for 80 ms and go out. |
| **It goes off** | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Plasma Ball.prefab` (256×256, native 1.6 m: never above 1.0×). **Keep:** `Sphere`, `Ray`, `SparksThin`. **Disable:** `Sparks`. Played once: the dome swells from 0.3× to 1.0× in 80 ms and is gone by 250 ms. Sphere `#3C2A6B` at 70% alpha, rays `#B79CFF`. Lingering Glyph: three snaps, 1 s apart. |
| **Each foe caught (to 3 m)** | `Assets/Gravemarch/FX/Hewn/FX_Hewn_zone_hex_tick.prefab` (mesh, 0.95 m). **Keep:** `thorns`. **Scale 0.8×**, at the foe's feet, points leaning toward the trap. `#782DB7` to `#7B4FD6`. Held 0.6 s. Cap 10. The reach is shown by these, not by scaling the dome. |

**Why it reads:** before: lit writing on dark ground with smoke over it, the one place on the field where
something is written. After: thorns on every slowed foe show the 3 m reach.
**Runner-up for the rune:** `Assets/Gravemarch/FX/Step8/FX_Step8_glyph_set_fallback.prefab` (2048×2048, crisp,
3.1 m native): keep `runes` only, disable `ring`, `inner`, `dark`, `zone_hex`; scale 0.7×.
**Runner-up for the snap:** `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Magic Explosive Spell.prefab`
(512×512, 2 m; faint on the sheet, so only if the dome reads as a bubble).

---

## 6. Witchfall (Hex) — NEW — every 8 s, a bolt from the sky on the strongest foe (`s_c_call_down`, release 0.633 s)

**Line:** "A bolt falls from the sky on your strongest foe. A Cursed foe takes double."
**What it does:** picks the foe with the most life within 12 m (a Lord or the Regent first, as the bolt does).
A small mark hangs over it for 0.35 s, then the bolt lands: power 4.0 to the target, 40% to foes within 1.5 m.
Double on a Cursed target. This is his answer to captains, elites and Lords; everything else he has is for crowds.
**Cards:** More damage ×4, Sooner ×3, Wider ×2. **Mastery Forked Fall:** "Two more bolts fall on other Cursed foes."
**Clip:** `HumanM@MagicAttackCall1H02_L` (new key `s_c_call_down`: the left hand raised and brought down).
**Genre reference:** Vampire Survivors' Lightning Ring and Diablo II's Thunder Storm: strikes that pick a target
for you. Ours picks the strongest, so it is never wasted on a straggler.

**Read:** the only vertical thing in his kit: a thin pale-violet line from the top of the screen to one foe.

| Layer | Spec |
|---|---|
| **The mark (0.35 s before)** | `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_curse_mark.prefab` (512×512, native 1.0 m). **Keep:** `swirl`. **Disable:** `drips`. **Scale 0.7×**, 0.6 m above the target's head, turning. `#7F31D8`; replace the pink `#F6A5FA` with `#D9CCFF`. It closes to a point as the bolt lands. |
| **The bolt** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_LightningStrike_01.prefab` (128×1024, native 15 m tall, about 0.4 m wide). **Keep:** `FX_LightningStrike_01` (the bolt), `FX_LightningStrike_Impact_Dust_01`. **Disable:** `FX_LightningStrike_Impact_01` (a white ball about 2 m), `FX_LightningStrike_Light_01`, `FX_LightningStrike_Ground_01`. **Scale: height 0.8×, width 1.0×** (128 px wide: do not widen). Core `#E8E0FF`, edge `#7B4FD6`. Bolt life 0.12 s. The hot frame: emission 2.0 for 80 ms. |
| **On the struck foe** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Electricity_02.prefab` (mesh arcs, native 1.0 m). **Scale 1.0×.** `#B79CFF`. Crawls over the target for 0.4 s; a smaller copy (0.6×) on each foe hit by the splash. Cap 6. |

**Why it reads:** the battle camera looks down at an angle, so a vertical line crosses everything on screen and
ends exactly on the victim. Dust `#3C2A6B`, no flash.
**Runner-up:** `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Lightning Strike.prefab`
(256×256; a wide blue thicket on the sheet, far too loud unless cut to its central bolt).

---

## 7. Blood Ray (Blood) — every 6 s, a beam held 1.5 s (`k_c_ray_load`, `k_c_ray_cast`)

**Line (in code):** "A beam held on one line. Foes in it Bleed and you are healed a little."
**Clip:** `HumanM@MagicAttackDirect2H01 - Load` then `- Cast` (as built; fallback `k_c_direct`).
**Cards (built in the lane):** More damage ×4, Lasts longer ×3, Sooner ×3, Wider ×2. Mastery **Bloodletting**.

**Read:** one thick, dark, wet-looking bar from the staff head, 10 m long, turning slowly with him. Dark with a
thin wine edge: it shows by contrast against pale bones, not by light.

| Layer | Spec |
|---|---|
| **The beam, held 1.5 s** | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Beam Blue.prefab` (line renderer, 512×512 scrolling texture). **Keep:** `BlueBeam`, `ChargingParticles` (during the load only). **Disable:** `ChargeSphere`, `Charging Distortion`, `ShootAura`. Length 10 m, **width 1.0 m** (the real hit width; 1.3 m at the widest card level). Alpha-blended, not additive: core `#2A0A14`, body `#6B1A2E`, edge `#8A2A40`. From the staff head, at chest height. |
| **Each hit on a foe (every 0.25 s)** | `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_BloodSplat_FX.prefab` (mesh drops, about 0.5 m). **Scale 1.0×.** Stock `#9E0606` is too red: `#5A1426`. Thrown along the beam. 0.3 s. Cap 6 per tick. |
| **The heal** | `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_EnergyPull_01.prefab` (small motes drawn to a point). **Scale 1.0×**, centred on the staff head, `#8A2A40`. Runs while the beam heals. (The lane used this for Undertow; Undertow gets its own below.) |
| **Bloodletting burst (Mastery)** | `Assets/Gravemarch/FX/Hewn/FX_Hewn_burst_blood.prefab` (mesh, 0.8 m). **Keep:** `plates`, `chips`. **Scale 1.2×.** `#B31412` to `#6B1A2E`. On the foe the ray killed, 0.3 s. |

**Why it reads:** the widest straight shape in the game, and the only one that stays.
**Runner-up for the beam:** `Assets/Synty/PolygonParticleFX/Prefabs/FX_LazerBeam_01.prefab` (1024×1024; a thin
line with a hot head; retint wine and widen).

---

## 8. Red Tide (Blood) — every 10 s when crowded, a blast around him (`k_c_omni`)

**Line (in code):** "A blast around you. Foes are thrown back and Bleed."
**Clip:** `HumanM@MagicAttackOmni01` (as built; fallback `k_c_call`).
**Cards (built in the lane):** More damage ×4, Wider ×3, Sooner ×3. Mastery **Undertow**.

**Read:** liquid, not light. A crown of dark splashes jumps outward from his feet and the bodies fly with it.
The foes thrown back are half the effect, so nothing here hides them.

| Layer | Spec |
|---|---|
| **The blast** | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Water Splash.prefab` (128×128: native only, about 1 m per plume). **Keep:** `MainSplash`, `Splash`, `SplashStreak`, `Drops`, `DarkBackWater`. **Disable:** `Glow`, `Rings`, `Shockwave`, `SmokeWater`. **Scale 1.0×, nine instances**: at uneven angles (40° ± 15°) and uneven distances 1.2–2.0 m from him, each leaning outward and sliding 2.5 m outward over 200 ms, so the front reaches 4.5 m. Body `#6B1A2E`, back `#2A0A14`, streak edge `#8A2A40`. On the release frame. Gone by 0.5 s. The inner 0.8 m stays empty. |
| **Each foe thrown** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_BloodSplat_01.prefab` (mesh drops, 0.95 m). **Scale 0.8×.** `#B60A0B` to `#5A1426`. Thrown along the knockback. 0.35 s. Cap 10. |
| **Undertow (Mastery), 1 s later** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_PowerDraw_01.prefab` (256×256, blobs 0.4 m drawn inward). **Keep:** `FX_PowerDraw_01`. **Disable:** `FX_PowerDraw_Electricity_01`. **Scale 1.0×**, one on each Bleeding foe (up to 5), the blobs flying to him. `#8A2A40`. 0.5 s. |

**Why it reads:** uneven plumes, so it never closes into a ring; dark liquid over a pale crowd.
**Runner-up:** `Assets/Synty/PolygonParticleFX/Prefabs/FX_BloodSplat_Small_01.prefab` is used by Bloodstones, so
the runner-up is the `FX_BloodSplat_01` layer alone with its count ×3 (lighter, no plumes).

---

## 9. Bloodstones (Blood) — NEW — always on, three shards circle him

**Line:** "Three stones of blood circle you. Foes they cut Bleed, and each cut heals you a little."
**What it does:** three shards circle at 2.6 m, one turn every 2 s. A touch does power 0.5 and Bleed; one stone
cuts the same foe at most twice a second; each cut heals through `Hero.LifeSteal` (the 3% a second cap holds).
It makes standing in the crowd pay, which nothing else in his kit does.
**Cards:** More damage ×4, One more stone ×2, Wider circle ×2, Faster ×2. **Mastery Blood Price:** "While you
are below half life, the stones turn twice as fast."
**Clip:** none. It never stops, so no body move belongs to it.
**Genre reference:** Vampire Survivors' King Bible. Ours is three separate shards with gaps, not a band.

**Read:** three dark faceted shards, each with a short tail, swinging round him at waist height.

| Layer | Spec |
|---|---|
| **The stones, held** | `Assets/Gravemarch/FX/Hewn/FX_Hewn_ward_blood.prefab` (mesh shards, native 1.3 m each on the sheet). **Keep:** `shields`. **Scale 0.4×** (each stone about 0.5 m), emitter count set to the stone count (3, up to 5). Stock `#7E0C0C` to body `#4A1022`, lit facets `#8A2A40`. Height 1.0 m, radius 2.6 m. No trail prefab: a 0.15 s stretch of the shard's own mesh along its path is enough. |
| **A stone cuts a foe** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_BloodSplat_Small_01.prefab` (mesh drops). **Scale 0.6×.** `#B50506` to `#5A1426`. Thrown along the stone's direction of travel. 0.25 s. Cap 6 a second. |
| **The Bleed lands** | `Assets/Gravemarch/FX/Sigil/FX_Sigil_bleed_drip.prefab` (256×256, 0.8 m: native only). **Keep:** `drops`. **Disable:** `mark`. As authored (`#381316`). One per foe on its first cut, 0.4 s. |

**Why it reads:** three objects with clear gaps and dark colour; it must be seen as "his" at all times without
adding light. Blood Price doubles the turn speed, which is its own tell.
**Runner-up:** `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_ward_blood.prefab` (two crossing red hoops on the
sheet: it draws rings, so only with the hoops cut to short arcs).

---

## 10. Grave Spikes (Bone) — every 5 s and on every roll, a line through the crowd (`s_c_staff_strike`, release 0.433 s)

**Line (in code):** "Bone spikes erupt in a line at the thickest crowd, and on every roll. Foes hit turn Brittle."
**Clip:** `HumanM@MagicAttackGround01_R` (new key `s_c_staff_strike`: the staff hand goes down, so the foot of
the staff strikes the ground and the bones answer). Check the staff does not pass through the leg. Fallback
`k_c_call`. On a roll there is no cast clip.
**Cards (in code):** More damage ×4, Wider ×3, Faster ×3, One more ×3. Mastery **Forked Grave** (two lines, a V).

**Read:** a straight row of pale blocks bursting up and forward from the staff's foot, like a jaw of teeth
coming out of the ground.

| Layer | Spec |
|---|---|
| **The row** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardVine_Shooting_01.prefab` (1024×1024; native travels 5–6 m, about 1.5 m wide). **Keep:** root `FX_ShardVine_Shooting_01`, `FX_ShardVine_Debris_02`, `FX_ShardVine_Blast_Trail_01`, `FX_ShardVine_Dust_Trail_01`. **Disable:** `FX_ShardVine_Explosion_01`, `FX_ShardVine_Blast_01`, `FX_ShardVine_Smaller_01`, every `*_End_*`, every `*_Embers_*`, `FX_ShardVine_Dust_01`, `FX_ShardVine_Dust_03`. **Scale 1.2×** (cap 1.3×) so the row ends at the spell's 7 m. Stock white-grey to ivory `#D8CDB4`, shadow faces `#8F8672`, dust `#B9AD92`, no emission. Piece life 0.6 s. Starts at the staff's foot on the release frame; the front arrives in 150 ms. Forked Grave: two instances in a V. |
| **Each foe hit** | `Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_hit.prefab` (512×512, 1.1 m). **Keep:** `spokes`. **Disable:** `cross`, `stamp`. **Scale 0.7×.** `#E8E7A3` is too yellow: `#F4EAD2`. 0.15 s. Cap 10. |

**Why it reads:** solid ivory pieces taller than the dust, in the one direction he chose.
**Runner-up:** `Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_burst_t2.prefab`, six instances in a row (today's look,
real spike meshes). It is the same spike family as the Knight's Grave Quake (`_t3`), which is why it is not the
first pick.

---

## 11. Marrow Shards (Bone) — every 1 s, a fan at the nearest foe on any side

**Line (in code):** "A bone shard flies at the nearest foe on any side, making it Brittle."
**Clip:** none. It fires every second on any side while the staff hand is busy with the bolt; a flick this often
would never let the arm rest. The shards leave from beside him at shoulder height.
**Cards (in code):** More damage ×4, Faster ×3, One more ×4. Mastery **Bone Storm** (every 3rd cast, 8 shards
all round).

**Read:** thin ivory needles, quieter than the bolt, going where the bolt is not.

| Layer | Spec |
|---|---|
| **Flight** | `Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_bone.prefab` (512×128, 1.7 m). **Keep:** `needle`. **Disable:** `ring`. **Scale 0.8×.** `#F4EAD2` tip, `#B9AD92` tail, emission 1.0. |
| **Hit** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Small_01.prefab` (256×256, 0.5 m). **Keep:** both emitters. **Scale 1.0×.** `#D8CDB4`. 0.2 s. Cap 8 per cast. |

**Why it reads:** it does not need to. It is the background hum under the bolt; ivory keeps it apart from teal.
**Runner-up for the hit:** `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Sparks_02.prefab` (thin ivory sparks).

---

## 12. Charnel Skull (Bone) — NEW — every 6 s, a thrown skull that bounces (`s_c_throw`, release 0.750 s)

**Line:** "A skull flies at a foe and bounces to four more. Each foe hit turns Brittle."
**What it does:** thrown at the nearest foe within 10 m; from each foe it bounces to the nearest foe not yet hit
within 5 m, four times. Power 1.4 a hit. Brittle on five foes sets up the bolt and the shards.
**Cards:** More damage ×4, Sooner ×3, One more bounce ×3. **Mastery Last Laugh:** "On its last bounce the skull
bursts. Everything near it turns Brittle." (2.5 m, power 1.0)
**Clip:** `HumanM@ThrowBall01_L` (new key `s_c_throw`: an overarm throw with the free hand). The source release
is late (0.750 s), so play it at about 1.6×.
**Genre reference:** Brotato's bouncing shots and Diablo II's Bone Spirit: a projectile that keeps finding work.

**Read:** a real, solid skull tumbling in arcs from head to head with a thread of dust behind it. The only
spell that is an object rather than an effect.

| Layer | Spec |
|---|---|
| **The skull** | `Assets/Synty/PolygonDarkFantasy/Prefabs/Props/SM_Prop_Skull_01.prefab` (a static prop mesh; owned art, not an effect prefab). Scaled so it is 0.45 m across, spinning 720°/s, lit by the scene. Each hop is an arc 1.2 m high at 14 m/s. Bone `#D8CDB4`; no glow, no emission. |
| **Its trail** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Missile_01.prefab` (256×256). **Keep:** `FX_Missile_Smoke_Trail_01`. **Disable:** root `FX_Missile_01` (the rocket) and every `FX_Missile_Explosion_*`. **Scale 0.4×**, puff life 0.3 s. `#B9AD92` at 60% alpha. Parented to the skull. |
| **Each bounce** | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Dirt_01.prefab` (256×256, 0.7 m). **Keep:** both emitters. **Scale 1.0×.** `#D8CDB4`. On the foe's head, 0.25 s. |
| **The last bounce (it breaks)** | `Assets/Gravemarch/FX/Sigil/FX_Sigil_urn_break.prefab` (512×512, 1.1 m). **Keep:** `shards`, `dust`. **Disable:** `motes`, `wisp`. **Scale 1.0×** (Last Laugh: three instances spread over 2.5 m). `#F4EAD2`. 0.4 s. |

**Why it reads:** a lit solid object moving in arcs above head height; the eye follows it like a ball.
**Runner-up:** no skull, `FX_Sigil_missile_bone` cannot be used (Marrow Shards has it), so the fallback is
`Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Magic_Missile_01.prefab` in ivory, hopping the same way.

---

## Duplicate table

Every prefab the Sorcerer uses, and the one spell that uses it. 47 prefabs, 47 different paths. The right
column checks each against the Knight's 27 picks and 18 runners-up in `knight_skill_vfx_design.md`.

| Prefab | Spell | Layer | In a Knight kit? |
|---|---|---|---|
| Step8 `FX_Sigil_Step8_bolt_primary` | Staff Bolt | flight | no |
| Toolkit `Ghost Trail` | Staff Bolt | tail | no |
| Step8 `FX_Sigil_Step8_bolt_cast_primary` | Staff Bolt | cast | no |
| Step8 `FX_Sigil_Step8_bolt_hit_primary` | Staff Bolt | hit | no |
| Step8 `FX_Sigil_Step8_bolt_burst_primary` | Staff Bolt | Mastery burst | no |
| Hewn `FX_Hewn_missile_frost` | Rime Lance | flight | no |
| Hewn `FX_Hewn_lance_cast` | Rime Lance | cast | no |
| Hewn `FX_Hewn_frozen_snap` | Rime Lance | foes | no |
| Brushwork `FX_Brushwork_missile_frost` | Rime Lance | evolved flight | no |
| Hewn `FX_Hewn_frozen_crust` | Hoarfrost Field | ground (18 instances) | no |
| Brushwork `FX_Brushwork_frozen_crust` | Hoarfrost Field | tick on foes | no |
| Brushwork `FX_Brushwork_frozen_snap` | Hoarfrost Field | end | no |
| ParticleFX `FX_Portal_Sphere_01` | Glacier Heart | orb | no |
| Toolkit `Ice Projectile` | Glacier Heart | darts | no |
| Sigil `FX_Sigil_frost_hit` | Glacier Heart | foes | no |
| Toolkit `Ice Muzzle Flash` | Glacier Heart | burst (7 instances) | no |
| Hewn `FX_Hewn_missile_hex` | Witchmark | flight and jumps | no |
| Hewn `FX_Hewn_hex_cast` | Witchmark | cast | no |
| Brushwork `FX_Brushwork_curse_hit` | Witchmark | foes | no |
| Step8 `FX_Step8_glyph_set_alternate` | Withering Glyph | the drawn rune | no |
| Hewn `FX_Hewn_curse_mark` | Withering Glyph | thorns out of the rune | no |
| ParticleFX `FX_Poison_Purple_01` | Withering Glyph | live smoke | no |
| Toolkit `Plasma Ball` | Withering Glyph | snap | no |
| Hewn `FX_Hewn_zone_hex_tick` | Withering Glyph | foes | no |
| Brushwork `FX_Brushwork_curse_mark` | Witchfall | mark | no |
| ParticleFX `FX_LightningStrike_01` | Witchfall | bolt | no |
| ParticleFX `FX_Electricity_02` | Witchfall | foes | no |
| Toolkit `Beam Blue` | Blood Ray | beam | no |
| Rivals `FX_BloodSplat_FX` | Blood Ray | foes | no |
| Rivals `FX_EnergyPull_01` | Blood Ray | heal | no |
| Hewn `FX_Hewn_burst_blood` | Blood Ray | Mastery burst | no |
| Toolkit `Water Splash` | Red Tide | blast (9 instances) | no |
| ParticleFX `FX_BloodSplat_01` | Red Tide | foes | no |
| ParticleFX `FX_PowerDraw_01` | Red Tide | Mastery pull | no |
| Hewn `FX_Hewn_ward_blood` | Bloodstones | stones | no |
| ParticleFX `FX_BloodSplat_Small_01` | Bloodstones | cut | no |
| Sigil `FX_Sigil_bleed_drip` | Bloodstones | Bleed lands | no |
| ParticleFX `FX_ShardVine_Shooting_01` | Grave Spikes | row | no |
| Sigil `FX_Sigil_bone_hit` | Grave Spikes | foes | no |
| Sigil `FX_Sigil_missile_bone` | Marrow Shards | flight | no |
| ParticleFX `FX_Impact_Small_01` | Marrow Shards | hit | no |
| Dark Fantasy `SM_Prop_Skull_01` (prop mesh) | Charnel Skull | the skull | no |
| ParticleFX `FX_Missile_01` | Charnel Skull | trail | no |
| ParticleFX `FX_Impact_Dirt_01` | Charnel Skull | bounce | no |
| Sigil `FX_Sigil_urn_break` | Charnel Skull | break | no |
| ParticleFX `FX_GlowSpot_02` | the staff (section 3) | head glow and cast pulse | no |
| ParticleFX `FX_Magic_Lights_01` | the staff (section 3) | Grand-rune motes | no |

Notes for the check:
- Near names that are **different files**: Knight `FX_Hewn_frost_hit`, `FX_Hewn_curse_hit`,
  `FX_Brushwork_frost_hit`, `FX_ShardRock_Shooting_01`, `FX_ShardMagic_*`, `FX_Impact_Stone_01`,
  `FX_Explosion_Body_Bloody_01`. Check by GUID, as the Knight pass does (`fxtest_unique.txt`), with one list for
  both heroes.
- `FX_Portal_Sphere_01` has a child **named** `FX_Electricity_01`. That is why Witchfall uses `FX_Electricity_02`,
  so no GUID is shared even through nesting.
- Today's Sorcerer spells call Sigil keys the Knight now owns or mirrors: `FX_Sigil_bone_chips` (Bonebreaker) and
  the `bone_burst` family (Grave Quake uses `_t3`). Both are off the Sorcerer after this brief.
- Retired from the Sorcerer: `FX_Sigil_zone_frost` (+ `_t2`, `_t3`, `_tick`, `_end`), `FX_Sigil_missile_frost*`,
  `FX_Sigil_nova_frost`, `FX_Step8_glyph_set_primary`, `FX_Step8_glyph_go_primary`, `FX_Step8_tide_*`,
  `FX_Step8_ray_blood_fallback`. All are discs, rings or cyan.
- `FX_Step8_glyph_set_alternate` is the only rune drawn on the ground in either hero's kit. The Knight's rule 4
  (no rune circles or glyphs) still holds for every other Sorcerer layer.
- The Knight brief's twelve global rules apply unchanged (scale caps, no additive sprite over 1.5 m, one hot
  core for 80 ms, play once, crowd caps, proof shots). Rule 8 here reads: nothing opaque within 0.8 m of him.
  Proof adds one sheet of all thirteen peaks in greyscale, and one shot with the Knight's nine beside them.

## Casts at a glance

| Spell | Clip (Kevin Iglesias, `Male/Combat/`) | Key | Hand | State |
|---|---|---|---|---|
| Staff Bolt | `Spellcasting/MagicAttacks/Directional/HumanM@MagicAttackDirect1H01_R` | `k_c_bolt` | staff | built |
| Rime Lance | `.../Directional/HumanM@MagicAttackDirect1H01_L` | `k_c_direct` | free | registered |
| Hoarfrost Field | `.../Omnidirectional/HumanM@MagicAttackOmni02` | `s_c_spread` | both | **new key** |
| Glacier Heart | `.../Directional/HumanM@MagicAttackDirect2H02` | `s_c_push` | both | **new key** |
| Witchmark | `.../Call/HumanM@MagicAttackCall1H01_L` | `k_c_call` | free | registered |
| Withering Glyph | `.../Ground/HumanM@MagicAttackGround01_L` | `k_c_ground` | free | built |
| Witchfall | `.../Call/HumanM@MagicAttackCall1H02_L` | `s_c_call_down` | free | **new key** |
| Blood Ray | `.../Directional/HumanM@MagicAttackDirect2H01 - Load`, `- Cast` | `k_c_ray_load`, `k_c_ray_cast` | both | built |
| Red Tide | `.../Omnidirectional/HumanM@MagicAttackOmni01` | `k_c_omni` | both | built |
| Bloodstones | none | | | |
| Grave Spikes | `.../Ground/HumanM@MagicAttackGround01_R` | `s_c_staff_strike` | staff | **new key** |
| Marrow Shards | none | | | |
| Charnel Skull | `Thrown/Ball/HumanM@ThrowBall01_L` | `s_c_throw` | free | **new key** |

Eleven casts, eleven different clips, all owned (the whole owned spellcasting set except `SpecialMagicAttack01`,
which is 3 s long, and `CastingBlock01`, which Bulwark uses). **Gate 0 before any spell code:** the five new keys
on the hero with the staff held, from the battle camera. The three both-hand clips and the staff-hand ground
strike are the risk (the first staff grip render failed for exactly this). If one fails, its fallback is
`k_c_direct`, `k_c_call` or `k_c_ground`, and that pair of spells then shares a motion: say so in the report.

---

# 2. The staff and the four looks

The staff is his one weapon: same grip, same clips, same spells in every look. A look is the whole figure, robe
and staff together, and adds no stats. It changes after 1, 3 and 5 Lord wins with the same short "re-forged"
moment the Knight gets. Built like `KnightLooksBuild.Sets`: a parts list, a four-colour palette (cloth, leather,
metal, trim) and a staff prefab with its own seat.

**Family rule.** Indigo is his colour in every look; each look is darker and richer, never greyer. No pointed
hats (outfits 01, 03, 05 heads; 04 and 05 were rejected for them), no owls or creatures (shoulders 01 and 04,
backs 01, 03, 07, 08), no gold skirt as authored (01), no red anywhere.

| Look | After | Name | Body (Sidekick `SK_FANT_SORC_<nn>_<part>`) | Palette | Staff |
|---|---|---|---|---|---|
| 1 | start | **Hedge sorcerer** | Outfit 03 whole, hood up, no back piece (as built in the lane; the owner's "plainest indigo robe") | cloth indigo `#2A2458`, worn leather `#3A2A1C`, tarnished brass `#8C7440` | plain dark wood: Dungeon Realms gem staff (the model behind `ICON_SM_Wep_Staff_Gem_01_Dungeon`: a crooked black branch holding an orb) |
| 2 | 1 Lord | **Grave scholar** | 03 robe; torso 04 (padded, with straps); hood 06 (plain hood); bracers, gloves and boots 02 (fingerless leather, dark boots) | cloth `#241F4E`, black leather `#1F1A17`, pewter `#7F8791` | `PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Staff_02.prefab` (seated in the lane as `staff_fortress02`) |
| 3 | 3 Lords | **Witch-warden** | look 2, with cowl 07 (`07_22AHED`), upper sleeves 07, hip pieces 05 (`05_27AHPL`, `05_28AHPR`), shoulders 02 (`02_29ASHL`, `02_30ASHR`) | cloth midnight `#1B1840`, black leather, dark iron `#4A4E57`, trim bone `#CFC1A4` | `PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Staff_03.prefab` |
| 4 | 5 Lords | **Gravecaller** | cowl 07; torso and hips 01 with the skirt trim repainted from gold to bone; sleeves 03; shoulders 03; hands and feet 02; no back piece | cloth near-black indigo `#14122E`, trim bone `#D8CDB4`, metal blackened steel `#2E3238` | `PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Staff_01.prefab` (horned head with a set gem; seated in the lane as `staff_fantasy01`) |

**What is seen and what is not.**
- Seen: the two staff icons (Dark Fantasy `Staff_01`: grey horned head, a red gem in a claw; Dungeon gem staff:
  black crooked wood, a gold wrap, a red orb). **Both carry a red gem.** Red is reserved, so the gem is never
  shown as authored: it takes the head rune's colour, or dull teal glass `#1F6F60` with no rune (section 3).
  The gold wrap on the Dungeon staff is muted to the look's brass.
- Not seen: the six outfits as figures, staff `SM_Wep_Staff_01`–`03` of Dark Fortress and `01`–`06` of Dungeon
  Realms (which of the six is the gem staff is not known from the icon). The parts above come from the lead's
  Gate 0 notes and `docs/gear_parts_survey.md`.
- **So the first job is one render:** all ten staffs in the hero's hand and the four part lists on the hero, in
  battle light, from the battle camera and close. The owner picks from that sheet; the table above is the
  proposal it starts from. Ordering rule if a pick changes: plainest staff first, the horned one last.
- The lane ships look 1 with the horned Dark Fantasy staff today. This brief moves it to look 4, so the reward
  for five Lords is the most striking staff. **Decided (owner, 2026-12-01): plain wood first, horned staff after
  5 Lords.**

---

# 3. How the two Domain runes show on the staff

Same rules as the greatsword in `runes_tab_design.md`: two sockets, any two runes, colour from the Domain,
strength from the grade, bare with no runes. On a sword the glow runs along the blade. A staff has a head and a
shaft, so the two sockets are two places:

| Socket | Where | What it colours |
|---|---|---|
| **HEAD SOCKET** | the gem set in the staff's head (the mesh's own gem, on its own material) | the gem, the glow round the head, the pulse on every cast |
| **SHAFT SOCKET** | a second stone bound under the head: `Assets/Synty/InterfaceDarkFantasyMenus/Models/SM_Prop_Gem_01.fbx`, 6 cm, seated on the shaft 25 cm below the head | that stone, and the motes that drift off the staff |

- **The head glow** is `Assets/Synty/PolygonParticleFX/Prefabs/FX_GlowSpot_02.prefab` (512×512, native 0.39 m),
  parented to the head, scale 0.6× (Lesser), 0.8× (Greater), 1.0× (Grand), in the head rune's colour. It is the
  only light he carries. **It is also the cast flash of every spell:** on a release frame it jumps to 1.6× for
  80 ms. One shared pulse on the staff is why no spell except the bolt has a cast-flash prefab at the staff.
- **Two Domains:** the head glow is the head rune's colour with a thin rim of the shaft rune's colour; the
  motes are the shaft rune's colour. SWAP THE TWO gives the other look, as on the sword: 4 single and 6 paired
  looks.
- **Grade sets strength, never colour.** Lesser: the gem is lit, glow 0.25 m. Greater: glow 0.3 m and the shaft
  stone lit. Grand: slow motes drift up off the head and shaft
  (`Assets/Synty/PolygonParticleFX/Prefabs/FX_Magic_Lights_01.prefab`, specks under 2 cm, about 8 alive).
- **No runes:** dull teal glass in the head, no shaft stone, no glow at rest; the cast pulse is teal.
- **Colours:** the Domain colours above. Blood is dark wine with an ember edge `#C0562E` on the gem only, so it
  can't be read as the elite red. Bone is ivory with a warm core, not white.
- **The bolt takes rune colour (owner, 2026-12-01).** The dart stays teal; its tail, hit arc and burst take the
  head rune's colour and the tail's dark backing takes the shaft rune's. The exact layers and the red and
  magenta safeguards are in section 1, "The bolt's rune colour".
- **In the RUNES tab** the staff lies flat like the sword, head on the right; the sockets are labelled
  **HEAD SOCKET** and **SHAFT SOCKET**; the heading is **YOUR STAFF**; the quiet line under it is the look's name
  ("Witch-warden's staff"). Everything else in that tab is unchanged.
- **Check:** the glow at Grand, in a crowd of 15 at the battle camera, must not bloom past 0.5 m or hide the
  hero's head. With a Frost head rune the glow is glacier blue next to a teal bolt: put both in one proof shot.

---

# 4. The hero-pick screen

Replaces the stub `GMHeroSelectScreen`. It is the step 8 Heroes screen (`step8_build.md` section 6) brought up to
fixed gear: no worn gear, no Grave-iron or Sigil line; the weapon and the two runes take their place.
Built with `GMMenuStyle` only, so it shares frames, plates and buttons with the march map and the RUNES tab.

**Both heroes are open from the first launch.** Nothing on this screen is locked in Early Access.

### Wireframe at 1920×1080

Window 1800×984 (`GMMenuStyle.Large`). Two cards 855×724, gap 30. Body text 27 px, captions 24 px.

```
+------------------------------------------------------------------------------------------------+
| CHOOSE YOUR HERO                                                                               |
|================================================================================================|
| +---------------------------------------------+  +-------------------------------------------+ |
| | [ hero turning,   ]  KNIGHT-MARSHAL         |  | [ hero turning,   ]  SORCERER             | |
| | [ 330 x 520,      ]  -------------------    |  | [ 330 x 520,      ]  ------------------   | |
| | [ in his look,    ]  WEAPON                 |  | [ in his look,    ]  WEAPON               | |
| | [ weapon glowing  ]  (i) Greatsword         |  | [ staff glowing   ]  (i) Staff            | |
| | [ in rune colours ]  ATTACK                 |  | [ in rune colours ]  ATTACK               | |
| |                      (i) Weapon Attack      |  |                      (i) Staff Bolt       | |
| |                      RUNES                  |  |                      RUNES                | |
| |                      (o) (o)                |  |                      (o) ( )              | |
| |                                             |  |                                           | |
| | Fights in the thick of the crowd with a     |  | Keeps his distance and kills with bolts   | |
| | two-handed greatsword.                      |  | and spells.                               | |
| | CAMPAIGN   Battle 4 of 9 · Level 12         |  | CAMPAIGN   None yet.                      | |
| | [ CONTINUE CAMPAIGN ] [ START A NEW ONE ]   |  | [ START A CAMPAIGN ]                      | |
| +---------------------------------------------+  +-------------------------------------------+ |
|================================================================================================|
| [ BACK ]                                                              [1] Knight  [2] Sorcerer |
+------------------------------------------------------------------------------------------------+
```

**Decided (the owner left the card's contents to us, 2026-12-01):** each card shows the hero, his weapon, his
attack, his campaign, and his two socketed runes as two small icons. The look's name is not on the card.
Reason: the card answers "who is he and where did I leave him" in one glance; the runes are the one piece of
progress that also shows on the figure, and the look is already the figure itself, so its name belongs on the
look picker.

### What each card shows (top to bottom)

| Part | Content | Size and art |
|---|---|---|
| Preview | The hero from `HeroPreview` (the second writes `GameState.HeroPreviewRT2`), in his current look, weapon lit in his two runes' colours. Turns slowly only on the focused card. | 330×520, inset panel: `SPR_DarkFantasyMenus_Box_Large_Parchment_01` tinted InsetIron `#111316`, `SPR_HUD_DarkFantasy_Vignette_Box_Large_01` over it |
| Name | "KNIGHT-MARSHAL" / "SORCERER" | display face 37 px, Parchment `#F1E3C2`, on `SPR_DarkFantasy_Greeble_Banner_01`; rule `SPR_DarkFantasyMenus_Line_Horizontal_02` under it |
| WEAPON | "Greatsword" / "Staff" | caption label 24 px Muted `#BDB7AA`; value 27 px; icons `ICON_DarkFantasyMenus_Sword_01_Clean`, `ICON_SM_Wep_Staff_01_DarkFantasy_Clean`, 36 px, Bronze |
| ATTACK | "Weapon Attack" / "Staff Bolt" | icon `SPR_DarkFantasyMenus_Icon_Swords_01` / `ICON_DarkFantasyMenus_Spell_02_Clean` |
| RUNES | two socket icons side by side, the stone in each or the empty socket. No names on the card; pointing at a stone shows its name in the standard tooltip ("Greater Frost Rune"). | socket 52 px, 12 px apart: `SPR_DarkFantasy_Ring_Small_12_Variant_01` + `_Background`; the stone art of the RUNES tab, tinted by `GMMenuStyle.DomainInk` |
| Line | the hero's one sentence from `HeroKit` | full card width (795 px), two lines at most |
| CAMPAIGN | "Battle 4 of 9 · Level 12" or "None yet." | label and value on one row |
| Buttons | with a campaign: **CONTINUE CAMPAIGN** (primary) and **START A NEW ONE**; without: **START A CAMPAIGN** (primary) | `GMMenuStyle.Button`: `SPR_DarkFantasyMenus_Frame_Bar_Large_05` + `_Background`, 64 high |

Card panel: `GMMenuStyle.Panel` (`Box_Large_Parchment_01` tinted Iron `#191B1E`, grain,
`SPR_DarkFantasyMenus_Frame_Box_Medium_02` in IronTrim `#75797F`). Key badges: `SPR_DarkFantasyMenus_Sigil_Diamond_Medium_01`.

### States

- **Focused card** (pointer over it, or left/right, or 1 / 2): frame trim turns Gold `#F2C25A`, the existing
  selection wash comes on, `SPR_DarkFantasyMenus_Frame_Bracket_01_Top` and `_Bottom` sit on its top and bottom
  edges, the hero turns. Enter or A presses its primary button.
- **The other card:** trim IronTrim, hero still, text at full strength. It is not dimmed to grey and nothing on
  it is hidden.
- **No campaign yet:** the CAMPAIGN row reads "None yet." and the card has one button.
- **START A NEW ONE with a campaign in progress:** the existing confirm dialog (`GMMenuStyle.Dialog`): "This ends
  the Sorcerer's campaign at battle 4. His runes and looks are kept." with **END IT AND START ANEW** on the hold
  button and **KEEP IT**.
- **A hero who is not playable** (not used in Early Access; written so a third hero has a home): the preview is
  the textured recess with the hero in flat shadow, the name in Muted, one line "Not in this version.", no
  rows, no buttons. No padlock, as on the march map.
- **The rune icons are read-only here.** Runes are changed in the RUNES tab; the look is changed on the look picker.

### Text fit

Longest strings: "KNIGHT-MARSHAL" at 37 px in 465 px; the tooltip "Greater Blood Rune"; the Knight's
sentence (62 characters) in two lines of 795 px; "CONTINUE CAMPAIGN" and "START A NEW ONE" side by side at
380 px each; "Battle 9 of 9 · Level 97". At 1280×720 the same layout scales to 0.667; nothing drops below the
kit's 24 px caption at 1080. **First deliverable:** an editor render at both sizes beside the march map's fork
cards and the RUNES tab, to show one family of plates, before any wiring.

---

# 5. Builds and meta

The Knight wins by being in the crowd. The Sorcerer wins by deciding **where the crowd is allowed to be**. His
240 life against 320 is the price. Each build below answers that in a different way, and each one changes how
you move, not only what flies.

## Four builds

| Build | Spells | Runes | How you play it | The moment it pays |
|---|---|---|---|---|
| **Bolt Storm** (the staff build) | Staff Bolt to Bolt Storm, Marrow Shards (Bone Storm), Charnel Skull, Rime Lance (Twin Lance); passives Splinters and Marrow | Bone + Bone, or Bone + Frost | Back-pedal in a line and never stop firing. The skull and shards make foes Brittle, so every bolt in the fan hits harder. | Every bolt becomes three, each forks on a kill, into a Brittle pack: the front rank is gone before it arrives. |
| **Winter Siege** (control) | Hoarfrost Field (Deep Frost), Glacier Heart (Deep Winter), Rime Lance, Withering Glyph | Frost + Hex | Lay the ground first, then stand behind it. You pick a spot and make the horde cross your field to reach it. | A whole wave frozen in the field while the orb drifts through it and the lances pierce the row. |
| **Witch-hunter** (the elite killer) | Witchmark (Second Mark), Withering Glyph, Witchfall (Forked Fall), Grave Circle | Hex + Bone | Curse everything, keep moving, let the sky do the killing. Slowest on trash, fastest on captains and Lords. | A captain walks in Cursed and Brittle: Witchfall lands for double and forks onto two more. |
| **Blood Engine** (the close-range sorcerer) | Bloodstones (Blood Price), Red Tide (Undertow), Blood Ray, Crimson Aegis | Blood + Blood, or Blood + Frost | Walk into the crowd on purpose. The stones and the ray heal, overheal fills the Aegis, the Aegis bursts, Red Tide resets the space. | Below half life with the stones at double speed, healing faster than the pack can hurt you. |

They are distinct on screen (projectile wall, frozen ground, sky strikes, a dark circle in the middle of the
horde) and in the feet (retreat, hold, roam, advance). Blood Engine is the risky one: it turns a 240-life hero
into a brawler and needs the sandbox to prove the heal cap does not make it either useless or unkillable.

**Cross-Domain hooks that already exist:** Bone makes foes Brittle (more damage from everything), Frost Chills
and freezes (time), Hex Curses and now doubles Witchfall, Blood heals. Any two Domains make a working pair,
which is what the two rune sockets ask for.

## What the player chases

The meta that exists or is decided: runes in three grades from Lords and chests, two sockets, looks after 1, 3
and 5 Lord wins, Masteries, the bolt's Capstone and Evolution, a march of nine battles of about three minutes.
Hours 50 and 100 lean on step 11 (tiers and new maps), which is not built. That is marked below.

| At | What a run looks like | What the player is chasing |
|---|---|---|
| **Hour 1** | Two or three marches. The bolt, three or four spells, dying to being cornered. Learning that he must move before the crowd closes, and that Red Tide and the roll are the ways out. | The first Lord win: the first rune and the Grave scholar look. The first Mastery (most likely Bursting Bolt). |
| **Hour 10** | A full march most times. All thirteen spells seen, most Masteries seen once. One favourite build, taken on purpose from the first card. | Bolt Storm (the Evolution). The Witch-warden and Gravecaller looks (3 and 5 Lords). A matched pair of Greater runes for the favourite build. The first Pale Keep win as the Sorcerer. |
| **Hour 50** | Starts are planned: which two runes, which Domain to take at each fork of the road. The other three builds are played because the favourite has been solved. | Grand runes for each build's pair (eight stones for four builds). The six two-Domain staff glows. A Pale Keep win with each of the four builds. **Needs step 11** for harder tiers to make the Grand runes matter. |
| **Hour 100** | Both heroes. The same road is a different game as the Knight, so the Sorcerer's hours double the Knight's rather than repeat them. | March time (the win panel already shows it) with each build; the top tier with each hero. **Needs step 11.** Without tiers and a second map the Sorcerer alone does not carry 100 hours, and this brief does not pretend he does. |

**Test to run before believing the builds:** each build forced through one battle by the bot, measuring damage
share per spell, foes within 3 m over time and life lost a minute. In the lane's proof, Marrow Shards and Grave
Spikes did 56% of all damage and Witchmark 1.6%. Witch-hunter is not a build until Witchfall and the double on
Cursed foes move that number.

---

# 6. Asset gaps found

- **No render of the six Sorcerer outfits or of eight staff models** is in the repo. Section 2 needs one sheet
  before it is more than a proposal.
- **Both staffs I could see have a red gem.** They need the gem on its own material, or red sits on the hero.
- **No staff-specific animation set.** Casting is the Kevin Iglesias hand set (twelve motions) with the staff
  carried. Three chosen clips use both hands and one puts the staff hand to the ground; none is proven with the
  staff. No clip exists for a staff swing, a channelled float or a blink, so no spell asks for one.
- **No owned chain or lightning-segment effect** that can be stretched between two foes at a crisp size, so there
  is no chain spell; Witchmark's jump is drawn with its own dart.
- **Three Toolkit prefabs are 128 px** (`Ice Projectile`, `Ice Muzzle Flash`, `Water Splash`). They are used at
  native size in several instances. If they still look soft, their runners-up are mesh-based.
- **No falling-ice or bone projectile mesh.** The Charnel Skull uses a prop skull; that is a static owned mesh
  thrown as an object, with no character or animation involved.
- **The lane's gear work** (staff item, worn set, drops) is dead under fixed gear and should not be merged.

---

# 7. Owner answers (2026-12-01)

| # | Question | Answer | Where it is in this brief |
|---|---|---|---|
| | Blood colour | Dark wine is fine. Kept as written. | palette; kit 7 to 9 |
| 1 | Thirteen or twelve skills? | **All 13**, the Charnel Skull included. | Skill count; kit 12 |
| 2 | Which staff comes first? | **Plain wood first**; the horned staff after 5 Lords. | section 2 |
| 3 | Does the bolt take rune colour? | **Yes.** The teal dart stays; the tail, hit arc and burst take the head rune's colour, the tail's backing the shaft rune's. | kit 0, "The bolt's rune colour"; section 3 |
| 4 | A sorcerer who fights in the crowd? | **Keep** Bloodstones and the Blood Engine build. | kit 9; section 5 |
| 5 | The Withering Glyph without a glyph? | **A drawn rune on the ground.** `FX_Step8_glyph_set_alternate`, rune letters only, no ring or disc. | kit 5; duplicate table |
| 6 | The hero cards | Left to us. **Decided:** hero, weapon, attack, campaign and the two socketed runes as small icons; no look name. | section 4 |

No open questions. The next step is the Gate 0 render: the five new cast keys with the staff held, the ten
staffs and the four looks on the hero.
