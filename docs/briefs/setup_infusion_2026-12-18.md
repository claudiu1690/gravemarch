# Setups: the weapon and the colours (Fable, 2026-12-18)

Design only. Nothing is built. Follows `deeds_setups_detail_2026-12-17.md`, section 2.
**(P)** = start value for the bot to tune. **[code]** = read in source today. **Inference** = my reasoning.

**Your idea, as designed:** a Domain setup now gives three things. A skill in hand (as before), a change to your
main attack, and that Domain's colours on your hero. No new noun on screen: the setup card gains two captions,
"YOUR SWORD" (or "YOUR STAFF BOLT") and "YOUR COLOURS".

## 0. What exists already, and what it forces

| Fact [code] | What it means here |
|---|---|
| At 3 points every Domain already puts its status on weapon hits (`DomainRules.WeaponHit`, one hook in `Enemy.cs`). | A setup that only repeats this is empty once you reach 3 points. Bone land is first (7 Dec doc, not re-checked), so a Bone "Brittle on hit" would be empty after one battle. |
| Each Blood point heals 2% of all damage you deal. Life steal heals at most 3% of full life a second (`Hero.LifeSteal`). | Blood's setup adds to a stat that exists and is already held in check. |
| Socketed runes colour the sword trail, the blade glow, the staff flame and the bolts. A Blood rune sets the blade burning. | The setup's colour needs its own place. |
| Storm puts a blue-white trim on **enemy** weapons. Cursed foes carry the magenta mark. | Frost on the hero must not be a thin blue-white edge. Hex must not be magenta. |
| Looks: 4 per hero. Milestones in code are **1, 8, 20** Lord wins (BUILD_DESIGN says 1, 5, 12). | Flagged only; not changed here. |

References (from memory, not searched again today): Hades puts a god's status on your Attack through boons, and
Aspects change a weapon before the run ([Boons](https://hades.fandom.com/wiki/Boons),
[Infernal Arms](https://hades.fandom.com/wiki/Infernal_Arms)). Vampire Survivors and Brotato tie a bonus to the
start pick ([VS](https://vampire.survivors.wiki/w/Characters),
[Brotato](https://brotato.wiki.spellsandguns.com/Characters)). Our twist: the pick also dresses the hero, and it is
earned by finishing a Path.

> **18 Dec rework.** You rejected Bone's shards and Hex's crits-that-Curse. Sections 1, 2, 4, 5 and 6 are redone
> for those two. Frost and Blood stand. Section 3 (looks) is being reworked: new looks are a must.

> **18 Dec rework 2.** Bone plates (B1) are "ok-ish" but must be **seen as bones circling the hero**: specified
> in "Bone plates: the circling bones" below. Hex H1 (Cursed before the blow) is rejected, and with it every
> form of "put the Curse on at some moment". Three new Hex options, none of them about the Curse, are in
> "Hex: three new options (18 Dec rework 2)". H1, H2 and H3 stay in the doc only as a record.

## 1. The main attack, per Domain

"Hit" means anything the existing weapon hook counts today: swings, the cleave, the shockwave; bolts, split bolts,
the heavy bolt [code]. So Path A and B carry the effect with no extra rule.

| Domain | Knight, on the card | Sorcerer, on the card | Start values (P) |
|---|---|---|---|
| **Frost** (your pick) | Your sword hits Chill foes. | Your Staff Bolts Chill the foes they hit. | 1 Chill stack per hit |
| **Blood** (your pick) | Your sword hits heal you for 5% of their damage. | Your Staff Bolts heal you for 5% of their damage. | 5% Knight, 5% Sorcerer, tuned apart |
| **Bone** (18 Dec rework, recommended: B1) | When your heavy third swing hits, a bone plate grows on you. Each plate cuts the damage you take. A blow that hurts you breaks one. | The same, when your heavy third cast hits. | Up to 4 plates; 6% less damage each; 1 plate breaks per blow |
| **Hex** (18 Dec rework 2, recommended: H4; H1 rejected) | When your sword lands a critical hit, the swing strikes again. | When a Staff Bolt lands a critical hit, it bursts again where it struck. | Second stroke 0.35 s later, 50% damage |

### Bone: three new options (18 Dec rework)

Out for good: bone shards, thrown bones, anything flying off the attack; Brittle on hit.

| | B1. Bone plates (recommended) | B2. The dead burst | B3. Breaking blows |
|---|---|---|---|
| On the card (Knight; Sorcerer says "heavy third cast" / "Staff Bolts") | When your heavy third swing hits, a bone plate grows on you. Each plate cuts the damage you take. A blow that hurts you breaks one. | A foe your sword kills bursts into bone and hurts the foes around it. | Each sword hit on the same foe hits harder than the last. |
| Start values (P) | 4 plates, 6% each, 1 breaks per blow | Burst 2.5 m, 50% of the killing hit | +10% a hit, up to +50%; resets after 4 s without a hit |
| Empty on a killing blow? | No. The effect is on you, not the foe. | No. It starts at the kill; the corpse acts. | **Yes, mostly.** Common foes die in one or two hits, so it only shows on captains, elites and Lords. The same fault as crits that Curse. |
| Repeats Bone 3, 6 or 9? [code] | No. Nothing in Bone protects the hero today. | Partly in feel: Frost 6, Blood 9 and Hex 9 are already death bursts, and Bone 9 bursts spikes every 15th kill. | No, but it sits beside Brittle as a second "takes more". |
| Makes a card pointless? | No. Tempered Plate adds to it. Bulwark soaks a whole blow and bursts; plates only thin blows. Iron Footing is a short window. | No. Earthshaker and Driven Back still do their own work. | No. Close to Death Sentence in shape. |
| With 5 or 6 skills | Holds. It needs your heavy swing to land, not to kill, so skills taking the kills cost nothing. | Weak. The more skills kill, the fewer sword kills, the fewer bursts. | Weak. It only helps the sword. |
| Bone's fantasy | Armour of the dead. | Breaking; the ossuary. | Breaking. |
| In combat (owned FX; exact picks auditioned in the sandbox) | Ivory fragments turn slowly round the chest, one cluster per plate (`bone_storm` scaled down is the first try; I have not seen it at that size). A dry snap and `bone_chips` at the hero when one breaks. Nothing flies at foes. No ground marks. | `bone_burst` at the corpse, small, ivory. | `bone_chips` on the foe, larger each hit. |

**Recommend B1.** It is the only one that never lands on a dead foe and never depends on the sword getting the
kill. It also gives the four setups four jobs: Frost holds foes, Blood heals, Hex makes foes take more, Bone lets
you take less. The plates are worn on the body, which suits the new looks. Plates grow faster with Relentless and
Quick Verdict (heavy swing every second swing), so the weapon Paths feed it.

### Bone plates: the circling bones (18 Dec rework 2)

Your note: the plates need animation, "bones flying around the character". So each plate **is** a bone, and you
count your plates by counting the bones turning round you. Motion is procedural (a script turns them); no
animation is bought. Nothing ever leaves the hero toward a foe.

**What already circles a hero [code], and must not be copied:**

| | Sorcerer's Bloodstones | Knight's Second Ward plates (Bulwark Path A) | Bone plates (new) |
|---|---|---|---|
| Where | Wide, at the skill's reach, 1 m high | 1.1 m out, chest height | **Tight: 0.8 m out (P)**, inside both |
| Speed | 180° a second, twice that when low on life | 28° a second | **60° a second (P), turning the other way** |
| Path | Flat ring | Flat ring, plates face outward | **Tilted ring** (15°, P): each bone rises to head height at the back and dips to the waist in front, so the ring wobbles like a thrown hoop |
| Trail | A red ribbon behind each stone | None; warm sparks on a break | **None. Ever.** Bone is dry: no glow, no ribbon |
| Look | Red, lit, tumbling fast | Iron plates | Matt ivory bones, slow end-over-end tumble (40° a second, P) |
| Touches foes | Yes, it cuts them | No | No. It never hurts or reaches a foe |

**The four bones** (owned Synty meshes already in the project, `Assets/Gravemarch/FX/Redesign/Meshes/`, the same
ones the bone storm Sigil uses [code: `VfxRedesignBake.Sigils.cs`]). One distinct shape per plate, so the count
also reads by silhouette:

| Plate | Mesh | Why |
|---|---|---|
| 1 | `SM_Prop_Bone_01` (long bone) | The plainest "a bone" shape |
| 2 | `SM_Env_Bones_Ribs_01` (rib arc), curved side out | Reads as armour |
| 3 | `SM_Prop_Bone_03` (second long bone, other proportions) | |
| 4 | `SM_Prop_Skull_01`, facing outward | The full set has a face; you know at a glance you are at four |

Each about 0.5 to 0.6 m long (P; I have not seen the meshes at this size, so sizes are set in the sandbox). Each
is followed by one small `BoneChip` crumb a quarter-turn behind it, so a plate is a small cluster, not a lone
stick. Material: a new copy of the Synty bone material in warm candle ivory, **keeping the Synty shader**. The
bone storm's own copy is tinted cold blue [code] and is not reused, so the storm and the plates differ.

**A plate arrives.** When the heavy third swing (or cast) hits: a small `bone_chips` puff at the hero's feet,
and the bone climbs out of the ground in a fast half-turn spiral (0.25 s), swelling slightly past full size and
settling, with a dry click. The bones already circling slide apart to make even room (0.3 s). No ground mark.

**A plate breaks.** When a blow hurts you: the bone nearest the attacker darts to that side (0.08 s), so it is
seen to take the blow. It flashes pale for one frame and is gone in a `bone_chips` burst thrown **away from the
attacker** (the owned effect, at the size the Bone Sigil uses, .65 [code]), with three or four `BoneChip` pieces
dropping to the ground within a metre and a dry crack. The rest close the gap. At four plates held, nothing
extra: no ring, no glow.

**In a crowd of 100, from the game camera (16 to 22 m, high).**
- The camera looks down, so a ring round the hero is seen almost whole. The tilt lifts the back half above
  the heads of the crowd, where nothing hides it.
- Many foes are bone-coloured [code: the "hit.bone" sound for most bodies]. The plates are told apart by three
  things foes do not have: steady circling motion, warmer and lighter ivory, and a place nobody else stands
  (0.8 m from the hero). If the sandbox shot still loses them, the fix is size, then a dark soot underside;
  never a glow or a trail.
- The exact count is also on the HUD (bone pips by the life bar, section 1 "Shown plainly").
- **Sandbox pass test:** a still at 22 m with 100 foes; someone who has not seen it says how many plates in one
  second. Shown three ways side by side: Knight with Second Ward and plates; Sorcerer with Bloodstones and
  plates; plates alone. Then a clip of one arriving and one breaking.

**Cost:** inside the "+1, likely +2" round already listed for plates; the bones replace the scaled-down
`bone_storm` first try, which is dropped.

*Considered, not offered:* slain foes rising to fight for you. I found no allied fighter in the code (not searched
in depth), so it is a new system, outside the 6 Dec freeze.

**Left open by this change:** shards were also the fix for the Knight getting little from Bone points (projectile
damage, extra projectiles). With shards gone that gap is back. The 17 Dec "3 free Bone points" patch does not
close it either. Flagged in the questions; not solved here.

### Hex: three new options (18 Dec rework)

Out for good: crits that Curse, Curse on hit, always-crit on Cursed foes.

Your objection was that the foe is dead when the effect lands. Today the Curse is put on **after** the damage, and
only if the foe lived [code: `Enemy.Hurt`, the weapon hook]. H1 turns the order round.

| | H1. Cursed before the blow (recommended) | H2. The dead name the next | H3. Withering |
|---|---|---|---|
| On the card (Knight; Sorcerer says "heavy third cast" / "Staff Bolts") | Your heavy third swing Curses foes before it lands. | When your sword kills a foe, the nearest foe is Cursed. | Foes your sword hits strike you weaker for a few seconds. |
| Start values (P) | Curse 4 s | Within 6 m, 4 s | 20% weaker, 4 s |
| Empty on a killing blow? | **No. Best on one.** The Curse is on first, so that swing hits a Cursed foe (+20%, more with Hex points), and a foe it kills dies Cursed. | No. It starts at the kill and marks a living foe. | **Yes.** A dead foe strikes nobody. Shows only on tough foes. |
| Repeats Hex 3, 6 or 9? [code] | No. Hex 3 Curses survivors after the hit, for 2 s. Together: hits one and two mark the living, the heavy swing marks first. It feeds Hex 6 (the Curse passes on) and Hex 9 (the burst), which need foes to die Cursed. | **Nearly Hex 6**, which already passes a Curse on when a Cursed foe dies. | No. A new state on foes (none deal less damage today). |
| Makes a card pointless? | No. It makes more of them fire: Sure Kill, Spreading Doom, Witchmark's jump, Plague Mark. Open Guard, Twice Cursed and Final Stroke are untouched. | Overlaps Spreading Doom and Witchmark's own jump. | No. |
| With 5 or 6 skills | Strong. Foes that live stay Cursed 4 s for every skill: Witchfall's double, Final Stroke, Twice Cursed. | Weaker. Needs sword kills. | Unseen. Nothing shows but a number. |
| Hex's fantasy | The mark; the sentence passed before the stroke. | Fate; doom moving through the ranks. | Weakness. |
| In combat (owned FX; exact picks auditioned in the sandbox) | The heavy swing's trail goes soot-black with a dull gilt edge. A soot flare (`curse_hit`) snaps onto each foe in reach a beat before the blade arrives. Then the mark foes already carry, unchanged. | A soot thread from the corpse to the next foe. | A grey dimming on the foe. Weak. |

**Recommend H1.** It answers your objection directly: the foe is Cursed when the blow lands, and if it dies, it
dies Cursed. It grows with the Domain (Hex points add damage to Cursed foes; Hex 6 and 9 need Cursed deaths) and
still matters after Hex 3. With Marshal's Cleave the heavy swing is the cleave, so everything around you is marked
at once.

*Considered, not offered:* a delayed second strike on foes that survive ("doom"). In numbers it is Blood 3's
Bleed under another name.

**To confirm before any build (not checked by me):** that the weapon hook can tell the heavy third swing and the
heavy third cast from the others, with and without a weapon Path (18 Dec rework 2: still needed for the Bone
plates; the Rune of the First Blow check falls away with H1).

### Hex: three new options (18 Dec rework 2)

**H1, H2 and H3 above are rejected.** Out for good, the whole family: Curse on hit, Curse on a crit, always-crit
on Cursed foes, Curse before the third swing, Curse on the nearest foe after a kill, foes that strike weaker.
None of the three below puts the Curse on anything.

What Hex is besides the Curse: fate and fortune. In the numbers Hex is already the **critical hit** Domain (each
point +3% critical chance; Keen Eye, Cruel Mark) [code]. So the setup can be about luck, not about a mark.

| | H4. The second stroke (recommended) | H5. Hangman's fortune | H6. Stolen strength |
|---|---|---|---|
| Fantasy | Fate strikes twice. | Fortune: the dead leave you more. | You take the strength of those you kill. |
| On the card, Knight | When your sword lands a critical hit, the swing strikes again. | Foes your sword kills leave twice the shards. | Each foe your sword kills makes all your hits stronger. A blow that hurts you takes half of it away. |
| On the card, Sorcerer | When a Staff Bolt lands a critical hit, it bursts again where it struck. | Foes your Staff Bolts kill leave twice the shards. | The same, for Staff Bolt kills. |
| Start values (P), for the bot | The second stroke comes 0.35 s later, same place and reach, 50% of the swing's damage. Sorcerer: burst 2 m wide, 50% of the bolt. A second stroke never causes another. | Twice the XP shards (if levels run away: +50%). | +1% a kill, up to +30%; a blow that hurts you halves it. |
| When the foe dies (your test) | **Passes.** The second stroke is aimed at the place, not the foe. The first cut kills the front rank; 0.35 s later the next rank has stepped in and takes the second. On a lone captain or Lord it is simply a double hit. | **Passes.** The kill is the trigger. | **Passes.** The kill is the trigger. |
| Repeats Hex 3, 6 or 9? [code] | No. Those put the Curse on, pass it on, and burst Cursed dead. Hex points raise critical chance, so points make it fire more: it grows with the Domain without copying it. | No. Nothing in the game changes shards today (none found in the cards or `Stats.cs`). | No. |
| Makes a card pointless? (`cards_16dec.md`) | No; it gives three cards more to do. Keen Eye: more second strokes. Cruel Mark: the crit that calls it hits harder. Open Guard (always crit the marked foe): a sure second stroke on that foe. Earthshaker also hits again after a cleave, but on its own trigger; the two add. | No. | No. Fervour and the damage cards add to it. |
| With 5 or 6 skills | Holds. It needs a sword crit, not a sword kill, so skills taking the kills cost it nothing. In a crowd a swing hits several foes and any one crit calls it [code: `Skills.LastArcCrit`], so it fires on most swings; the bot tunes the 50%. | Mixed. Skills take kills from the sword, so fewer doubled shards; but faster levels mean more cards for every skill. | Mixed. Slower to build when skills take the kills, but the bonus is on all your hits, skills too. |
| In combat (owned FX; picks auditioned in the sandbox) | Knight: a soot-black copy of the swing, edged in dull gilt, follows the blade a beat behind (the approved Hovl slash, recoloured and drawn dark, not bright). Sorcerer: a soot-and-gilt burst at the spot the bolt struck (the `witchfall` strike family is the first try). Nothing flies. No magenta. | A dull gilt glint on the body, then the extra shards fall where it died (the existing shards). Quiet. | The swing trail darkens and widens as the count grows. **Weak: hard to see.** |
| Fault, said plainly | A second damage hit is not a new idea; its worth is that you see it on most swings. | The least exciting in the fight itself; its payoff is on the level-up screen. | A number that goes up. Also mirrors the Bone plates (stacks lost when hurt). |
| New work | Small: repeat the arc once after a delay. | Small. | Small, plus a counter by the life bar. |

**Recommend H4, The second stroke.** One line: it is the only one you see on almost every swing, it lands on
living foes after the kill, and it grows with Hex's own stat, the critical hit.

With it the four setups have four jobs: Frost holds foes, Blood heals, Bone lets you take less, Hex hits twice.

**Prior art (from memory; not searched today).** A repeat of the attack is a staple: Path of Exile's Echo
supports repeat a skill, and Vampire Survivors' Amount stat adds extra swings. Brotato's Luck and Harvesting and
Vampire Survivors' Growth are the model for H5. Kill-stacking damage that is lost when you are hurt is the shape
of the "frenzy" stacks in many action RPGs. None of these numbers were looked up; the start values are mine.

*Considered, not offered (18 Dec rework 2):*
- **Dread** (a sword kill makes the foes around it flinch). It is already a card: Headsman's Leap Path A,
  "Dread — When the landing kills, the foes around it are staggered." The setup would make that card dull.
- **Shared wounds** (foes struck together share damage, as in Dota's Fatal Bonds). Fails your test: common foes
  struck together mostly die together, so nobody is left to share with.
- **The blow carries on** (damage beyond the kill passes to the next foe). Same shape as the rejected "after a
  kill, the nearest foe gets something".
- **Foes that break and run.** I found no fleeing behaviour for foes (not searched in depth); a new system, and
  chasing runners slows a battle.

**To confirm before any build (not checked by me):** that Staff Bolt hits roll critical hits the same way sword
hits do; and how the second stroke reads together with Marshal's Cleave and Earthshaker in the sandbox.

**How it stacks.** Everything adds; nothing replaces.

| With | Result |
|---|---|
| Same Domain at 3 points | Frost: both doses apply, 2 stacks a hit (P; the bot watches freeze time). Blood: hits heal and make foes Bleed. Bone (18 Dec rework): plates and Brittle hits, nothing shared. Hex (18 Dec rework 2, H4): hits Curse survivors as today; the second stroke is a sword hit too, so it also Curses whoever it leaves alive. |
| Domain points, passives | Blood points and Leech add to the 5%. Hex points and Keen Eye raise critical chance, so the second stroke comes more often (18 Dec rework 2). Tempered Plate adds to the plates; damage taken cannot fall below 40% [code], and a Knight with five Tempered Plate cards and four plates reaches that floor (P, bot watches). Bone points do nothing for plates. |
| Other Domains | Untouched. The setup gives no points, opens no 6 or 9 bonus and gates no card. A Rimebound Knight in Hex land still earns Hex points and cards as today. |
| Runes | All still work. Red Pact plus Blood setup is the pairing the bot must watch. |

**Shown plainly.** On the setup picker under "YOUR SWORD". On the Hall row and the pause book. On STATS: the
"Weapon attack" row lists the sentence; "Life steal" names the Blood setup and "Damage taken" names the Bone
plates as a source, the way they name points and passives today [code]. Plates held are shown as small bone pips
by the life bar, from owned HUD sprites, in a mock first (18 Dec rework). The life steal limit stays off screen.

## 2. How it looks in combat

One rule so nothing fights: **Lords give the armour. Runes light the weapon. The setup colours the stroke and the
cloth.** (Open: question 2. The cloth part is under rework, section 3.) Blade glow and staff flame stay rune-coloured. The swing trail and the bolt take the setup's colour (the
tint paths exist: `RuneTint`, `TintBolt` [code]). On the plain start, runes colour the trail and bolt as today.

| Domain | Trail / bolt | Hit effect (owned; exact pick auditioned in the sandbox) | Avoids |
|---|---|---|---|
| Frost | Pale ice blue, wide and soft | Ice chips off the foe (`frost_hit`, Synty ice shards) plus the Chill look foes already have | The Storm's thin blue-white edge |
| Blood | Dark wine | A short wine thread from foe to hero on a heal; small splat (`burst_blood` family) | Bright red, which means threat |
| Bone (18 Dec rework 2) | Ivory | On the hero, not the foe: one bone per plate circling close (long bone, rib, long bone, skull), tilted ring, no trail; a plate climbs out of the ground when earned and bursts into `bone_chips` when it takes a blow. Full spec in section 1 | Anything in flight; ground marks; the Bloodstones' ribbons and the Second Ward's flat ring |
| Hex (18 Dec rework 2, H4) | Violet-black with a soot edge | On a critical hit a soot-black, gilt-edged copy of the swing follows a beat behind; for the Sorcerer a soot-and-gilt burst where the bolt struck | Magenta in the setup's own colours; the elites' bright violet; anything in flight |

Hovl slashes recoloured, as approved on 7 Dec. No Synty smoke, no ground arrows, no flat rings. Lord Sigils keep
their own effects; the sandbox check is a Sigil cast in each setup's colours. All four are shown side by side,
both heroes, before any build.

## 3. The look

> **18 Dec rework: being reworked, see looks survey.** You ruled that new looks are a must, not a cloth tint on
> the look you wear. An Opus agent is surveying the owned outfit art. This section is rewritten from its
> findings. The earlier recommendation (Domain colours on the current look, no new outfits) is withdrawn.

## 4. Balance

| Risk | Answer |
|---|---|
| Plain start is now dominated | Yes, unless it gets something. Give it a plain edge: "Your sword hits 10% harder" (P) and all six slots. It stays the first march's only start. |
| Blood is must-pick | 5% is two and a half Blood points' worth, on the weapon only, under the existing limit. Bot watches flasks drunk. |
| Bone is dominated again (18 Dec rework) | Plates are worth up to 24% less damage from the first battle. If still weakest, raise the share per plate. Bone points still give a Knight little; see question 1. |
| Hex's second stroke fires on nearly every swing in a crowd (18 Dec rework 2) | Expected; lower its 50% share. No new rule. |
| Frost freezes everything at 3 points | Lower the dose or the stack time. Lords already resist Chill half the time [code]. |

**Bot test.** 10 seeds × 5 setups × 2 heroes, Night. Logged: marches won, battle reached, life lost in battles 1 to
4, flasks drunk, main attack's share of damage, freeze and Curse time from the weapon alone, healing a minute.
18 Dec rework, added: plates held on average, blows thinned by a plate, damage the plates took off; share of
kills that died Cursed, heavy-swing damage with and without the Curse. 18 Dec rework 2, in place of the two Curse
measures: share of swings that called a second stroke, foes a second stroke hit, its share of all damage. Two extra runs: starter skill never upgraded; no cards taken from the setup's Domain. Pass: every setup
within 15 points of plain (P), none best on every measure, Blood drinks at least half the flasks plain does.

## 5. Setup table and cost

| Setup (Knight / Sorcerer) | Skill in hand | Main attack | Colours |
|---|---|---|---|
| Oathsworn / Unbound (open) | None; six free slots | Hits 10% harder (P) | Your own |
| Rimebound / Winter-Sworn | Rime Sweep / Hoarfrost Field | Chills | Look: see looks survey |
| Headsman / Witch-Marked | Marking Thrust / Witchmark | Critical hits strike again (18 Dec rework 2, if H4 is chosen) | Look: see looks survey |
| Red Marshal / Tide-Caller | Rending Flurry / Red Tide | Heals 5% | Look: see looks survey |
| Gravebreaker / Bone-Reader | Bonebreaker / Charnel Skull | Heavy swing grows bone plates (18 Dec rework) | Look: see looks survey |

Earned as before: finish a Path of that Domain. Rule setups (Penitent, Lone Hand) unchanged.

| Codex rounds (20 to 60 min each) | 17 Dec plan | Now |
|---|---|---|
| Deeds (list, page, plates) | 3 | 3 |
| Setups: start states, picker | 1 | 1 |
| Main attack effects, card text, STATS rows, bot log (18 Dec rework: plates on the hero and their pips are new; the Curse-first order is a small change) | 0 | +1, likely +2 |
| Trail, bolt and hit effects; sandbox side by side | 0 | +1 |
| Looks (18 Dec rework: not costed; waits for the looks survey) | 0 | open |
| Bot runs, fixes, one player build | 1 | 1, likely 2 |
| **Total** (rule setups +1) | **5** | **7 to 9, plus looks** (18 Dec rework) |

**Cut order if short (18 Dec rework):** the hit effects first (trail tint stays). Looks are a must and are not
on this list. Never cut: the sentence on the card and on STATS.

## 6. Questions for you (18 Dec rework)

1. **18 Dec rework 2. Hex: The second stroke (H4), Hangman's fortune (H5) or Stolen strength (H6)?** I recommend
   H4. **Bone:** are the circling bones (long bone, rib, long bone, skull; section 1) what you meant? You see
   them in the sandbox before any build. Tied to Bone: with shards gone, Bone points again give a Knight little. Do you want that looked at
   as its own item?
2. **The setup colours the trail and the bolt; runes keep the blade glow and staff flame?** This would change your
   13 Dec rule "bolt = staff rune colour" for Domain setups only. Open; the lead is bringing you a suggestion.
3. **Looks:** being reworked from the looks survey; you see the options before anything is built. Still to
   answer here: does the plain start get "+10% harder" so it is worth choosing?

## Owner decisions (18 Dec)

- Frost: Chill per hit (kept). Blood: 5% life steal (kept).
- Bone: bone plates, shown as bones circling the hero (spec in "18 Dec rework 2"). "Ok-ish"; needs the circling bones.
- Hex: **the second stroke** (H4) chosen.
- Rejected for good: bone shards or anything thrown for Bone; every "apply Curse at some moment" Hex idea.
- Looks: a genuinely new look per setup is a must; the 8 looks from owned Sidekick parts (setup_looks_survey_2026-12-18.md). The two weak Sorcerer looks (Hex, Bone) need the fixes listed there.
- Colour split approved: the setup colours the swing trail, the hit effect and the Staff Bolt core; runes keep the blade glow and staff flame. Plain start keeps today's colours. This changes the 13 Dec "bolt = staff rune colour" rule for Domain setups only.
- Deeds UI: style B, The Standards (owner, 18 Dec).
- Still open: the plain start's +10%.

## Owner decisions after the pre-build reviews (18 Dec)

- Hex colours: purple/violet is fine on the Hex setup look and second stroke (owner: "purple will be fine"); overrides the old "Sorcerer not purple" for the Hex setup only.
- Bone setup: no free Bone points. Plates only.
- Plain start: no +10%. Owner: the plain start is really only for the first march, that's OK.
- Pending: drop Lord looks entirely? (Fable asked); look earned only by filling the whole Domain banner? (owner's idea, Fable checking); scope (8-round version first?); the "Domain cards from the first battle" rule.

## Looks: owner questions, 18 Dec

Design only. Nothing is built. **Inference** = my reasoning. **[code]** = quoted from the tech review, not re-read.
Genre notes are from memory, not searched again today.

### Q1. Drop the Lord looks so there are not two look systems?

**Recommendation: keep them, but give them one job. They are the hero's own armour: worn on the plain start and
on any Domain setup whose look is not earned yet. No mixing, no switch.**

| Option | For | Against |
|---|---|---|
| Drop them | One look source. Hades, Vampire Survivors and Brotato tie the look to the start pick and have no second cosmetic ladder (memory). | Lord wins then reward nothing. The built "New look" reward page loses its use. Your save loses earned looks. If Q2 is yes, the hero wears the Worn soldier for the first 3 to 5 marches. |
| Keep for the plain start only (my 2.6 answer this morning) | No code change. | You ruled the plain start is first-march only, so the looks would sit on a start nobody uses. Withdrawn. |
| **Keep as the hero's own armour (recommended)** | Lord looks cover the early hours (first at 1 Lord win), banner looks cover the middle and late hours. Nothing earned is removed. Smallest build: the worn look is "banner full ? setup look : today's look index" [code: tech review section 3]. | Two sources remain. Held to one sentence, below. |

The one sentence a player needs: **"A setup wears its own look once its banner is full. Until then you wear your
own armour."** Where it shows:

- Hall look picker (today's, `GMHeroSelectScreen.cs:170` [code]): unchanged, lists the Lord looks only.
- Setup picker, "YOUR LOOK": the setup's look if earned; else your own armour, with the setup look shown beside it
  under the lock icon and its sentence.
- Lord reward page: "Wear it now / Keep my current look" stays as it is.
- The six Lord milestone rows stay on the LORDS tab. The 1/8/20 against 1/5/12 question is unchanged (still open).

If Q2 is answered **no** (the look comes with the setup), dropping the Lord looks becomes reasonable, because every
march after the first would wear a setup look. I would still keep them for the first march.

### Q2. The setup's look is earned by filling the whole Domain banner?

**Recommendation: yes, the whole banner. It is a better rule than mine.** Unlocking a setup gives the skill, the
main-attack change and the setup's colours on trail, hit and bolt. The armour comes when every Path on that
banner is done with that hero.

**How long.** Only Path Deeds sit on a Domain banner, two per skill, so these counts are firm (skill counts from
the 17 Dec doc; they match the style B mock):

| Banner | Knight Paths | Sorcerer Paths | Marches to fill at about 2 Paths a march |
|---|---|---|---|
| Frost | 6 | 4 | 3 / 2 |
| Hex | 8 | 6 | 4 / 3 |
| Blood | 8 | 6 | 4 / 3 |
| Bone | 4 | 4 | 2 / 2 |
| All four | 26 | 20 | about 13 / 10 |

- "About 2 Paths a march" is the 17 Dec inference, not measured. "Finish three Paths in one march" is a Feat, so
  3 is rare. Not checked: whether both sides of one skill can be finished in the same march. Round 1's bot log
  must add **Paths finished per march**.
- A won march is 14 battles (about 85 minutes, inference). So a first banner look lands around march 3 to 5; all
  four for one hero is past the 8 to 15 hour target. Most players will see one or two of the eight looks. I accept
  that: it is the long chase the setups lacked (review 3.2), and the Lord looks fill the early hours (Q1).
- Banners are uneven (Bone 4, Hex 8). Good enough; no rule added to even them.
- **The totals are inconsistent, and it does not matter here.** Plan: 80. Detail doc: 90 (54 + 14 + 12 + 10), but
  its own Feat list has 11 entries, so 91. Mock tabs: 62, which is the Knight filter (30 + 11 + 12 + 9), under a
  header that still says "of 90". The DEEDS count needs one fix before the build; the banner counts above do not.

**Does it fix "80 Deeds give only a seal"?** Partly. It gives a purpose to the 46 Domain Path Deeds (8 open a
setup, all 46 now fill a banner toward a look). Still seal-only: the 8 No Domain Paths, the 8 Lord rows, the 12
Domain rows and most Feats, about 35 rows. It replaces the recolour idea in review 3.1, which is dropped.

**What the setup wears before the look.** Your own armour (the Lord look picked in the Hall), with the setup's
colours on the trail, the hit and the bolt. Never the plain Worn soldier unless that is what you chose.

**Too long?** Not at 2 to 4 marches a look. If the bot shows a look takes more than 4 marches (P), the fallback
is one sentence, no new system: **"Finish a Path on every Frost skill"** (half the banner: Knight 3, 4, 4, 2;
Sorcerer 2, 3, 3, 2). I do not recommend starting there: the second half of each banner would be seals only again.

**How style B shows it** (`deeds_visuals/deeds_b.png`). A new mock comes to you before any build.

- The count on the banner cloth ("4 of 6") is already the progress to the look. No second counter.
- The SETUP box at the foot of the column gains one line under the setup's sentence: "LOOK" and the lock icon,
  or "LOOK" and "Open". The Hex and Blood columns are the tight ones (four skills); the mock must prove the fit.
- With the SETUP box in focus, the right-hand panel shows the armour large, in full colour, with the sentence
  "Finish every Frost Path with the Knight-Marshal." and the same count. No frame over the picture.
- The setup picker's "YOUR LOOK" block shows the same armour, lock and sentence.
- When the last Path is taken: the Deed plate as usual, then the existing "New look" reward page (last and
  largest), then the banner hangs lit on the DEEDS page.

**Rules and saves.** The look is worked out from the Deeds, like the setups; nothing new is stored. Per hero,
because Paths are per hero. Old saves start with empty banners; earned Lord looks stay. This depends on the tech
review's D6: Deeds must survive START ANEW, or earned looks would vanish with them.

**Cost.** No added rounds: the looks round already builds the setup-to-look switch; this adds one condition and
the lock lines. The 3.1 recolours (cut-first item) leave the list.
- Looks (owner, 18 Dec): go with Fable's plan. Lord looks stay as the hero's own armour; a setup's new look is earned by filling its whole Domain banner; before that the setup wears the hero's own armour plus the setup colours.
- "<Domain> cards from the first battle" (owner, 18 Dec): CUT. No such rule; the line comes off the picker and reward mocks. A setup's Domain enters the card deal the normal way (points or the attacked land).
- Scope (owner, 18 Dec): FULL plan, about 12-13 Codex rounds, approved. This unfreezes the 6 Dec scope for Deeds + Setups + infusions + 8 looks + style B screens + rule setups + battle plate + reward-screen Deeds + Feats + hit effects. No round starts without the owner's explicit go.
