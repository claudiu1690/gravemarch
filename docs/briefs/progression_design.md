# Gravemarch progression: the whole picture (Fable)

_**Final 2026-11-26:** the owner answered every open question and every suggestion (see "Final answers" below). Added to the roadmap the same day._

_**Updated a fourth time 2026-11-26** (characters: one auto-attack each, separate skill lists, off-hand slot). Updated a third time 2026-11-26 (Iron, lost battles and the Hold timer decided; shrines; characters). Updated again 2026-11-26 (owner's notes A to F). Updated 2026-11-26 with the owner's 8 notes._

_Design talk only. Nothing is built and no game file was changed. Every number is a start value to tune. Card, bonus, enemy, item and clip names are real ones from the project. Anything new is marked **suggestion**. Figures read from formulas in the code are not measured in play._

**Decided by the owner:** level and cards carry through the conquest. Six skills, no replacing. All Domain bonuses reachable. No sockets. A lost battle sends you back to the map. A bad build is not a problem. No flask refill in Arena breaks. Battle 1 has one captain and a peak of 50 (first try). Enemies do not all rush you at the start. Features and enemies are introduced slowly. Farming means taking more provinces on this map. Gear keeps tempering and Grave-iron. Iron is no longer a Domain. A lost battle keeps none of its levels. Holds have no visible timer. Shrines give an upgrade for this battle only. Early Access has the Knight-Marshal and the Sorcerer; the Archer comes later. Each character's kit is only its auto-attack, with its own upgrade cards. Each character has its own skills, with a few shared. There is an off-hand slot.

**Final answers (owner, 2026-11-26):**
- The Knight-Marshal keeps Lord's Sigils (it is the Lord's power).
- 8 skills per character plus 3 shared is enough for Early Access.
- Grave Spikes goes to the Sorcerer; the Knight-Marshal gets Grave Quake.
- Suggestions confirmed: each character has its own conquest in progress; the first gear piece comes from the vault; provinces next to Home are never Lords or Arenas; the Regent's strength is fixed per tier; the six-minute count starts at the first startle or at 0:30; the shrine gift list; the new skill names, the Staff Bolt name, and the bolt colour picked from renders.
- **Changed:** skulls after a loss count from the first battle ("we keep the skulls no matter what"). There is no grace period.

**Still open:** nothing in this page. Not designed yet: the Hold rules themselves (step 6 talk), the Knight-Marshal's set bonus lines, which army holds which province, and the screens (map Domain counters, Build Sheet, off-hand slot).

## 1. The rules

- **Forever:** gear, Grave-iron, Lord's Sigils, characters, tiers unlocked.
- **For one conquest:** your level, every card you picked, your Domain points and the bonuses they switch on.
- **For one battle:** nothing extra. A battle only adds to the above.
- Level-ups work as today: pick 1 of 3 cards, in battle.
- You never lose or swap anything you picked.

## 2. A conquest from start to end

**The map.** About 20 provinces. You start at Home. You may attack any province that borders one you hold.

**A province shows, before you attack:** its Domain points ("+2 Frost, +1 Hex"); the bonus it would switch on ("Frost 3: Deep Chill"); its kind (vault, Arena champion, Lord, the Pale Regent); its loot; its army and event; its skulls.

**The battle.** Six minutes. You walk in with everything from the battles before. Kills give XP. Each level is one pick.

**If you win.** The province is yours. Its Domain points count at once. A Domain at 3, 6 or 9 switches on its bonus for the rest of the conquest. Loot goes to the armoury.

**Picks per battle:**

| Battle | Picks | Level at end |
|---|---|---|
| 1 | 12 | 13 |
| 2 | 8 | 21 |
| 3 | 7 | 28 |
| 4 | 6 | 34 |
| 5 | 6 | 40 |
| 6 to 8 | 5 each | 45, 50, 55 |
| 9 to 14 | 4 each | 59 to 79 |
| 15 to 20 | 3 each | 82 to 97 |

96 picks if you take every province. Fewer if you go for the Regent early.

## 3. Domains and bonuses

**How points come in.** Only from the map: 2 in a province's main Domain, sometimes 1 in a second, a Lord +1, the Regent 3 + 2. Worn gear adds up to 8 more.

**What points do.** They decide which skill and stat cards can appear, and at 3, 6 and 9 they switch on a bonus. The bonuses are written in `BuildData.cs`, switched off since round 15, numbers untested.

| Domain | At 3 | At 6 | At 9 |
|---|---|---|---|
| Frost | **Deep Chill:** foes freeze at three Chill stacks, not four | **Shatter:** frozen foes shatter on death and Chill those around them | **Long Winter:** every 8 s a freezing nova breaks out around you |
| Hex | **Marked Flesh:** Cursed foes take 15% more damage | **Contagion:** a Curse passes to two foes on death | **Last Rite:** a Cursed foe that dies casts your last skill where it fell |
| Blood | **Red Thirst:** Bleeding heals you for 2% of its damage | **Open Veins:** killing a Bleeding foe takes 0.4 s off every cooldown | **Bloodburst:** Bleeding foes burst on death and make neighbours Bleed |
| Bone | **Brittle Bones:** Brittle lasts twice as long, +10% damage | **Ossuary:** a Brittle foe that dies flings a bone shard at the nearest foe | **Charnel Crown:** every 15th kill, grave spikes burst around you |

All bonuses are reachable (decided). The map shows a counter per Domain with marks at 3, 6 and 9.

### Iron (decided)

Iron is no longer a Domain. Marshal's Cleave becomes part of the Knight-Marshal's own attack. Bulwark becomes a shared skill with no Domain. Whetstone and Tempered Plate become general stat cards. Iron provinces, Lords and gear points move to the four Domains. Iron's three bonuses are parked. See section 10.

## 4. Skills and cards

- **Your attack** is your character's own skill. It does not take a slot. It has its own upgrade cards (section 10).
- **Six skill slots. No replacing (decided).**
- **Each character has its own skills,** plus a few shared ones (section 10). New skills appear only from Domains you hold points in. Bulwark has no Domain and can always appear.
- **Small upgrades:** about 10 per skill. **Mastery:** after 3 upgrades. **Capstone and Evolution:** after the Mastery and 6 upgrades.
- **Stat cards:** 16 today. A card that would do nothing for your character never appears (Marrow and Splinters only help projectiles, so the Knight-Marshal does not see them).

A conquest uses up to 96 picks. One character's pool is about 145: six skills at about 13 cards each, about 14 attack cards, about 55 stat picks. So it fits. The counts against today are in section 10.

## 5. How a battle opens and grows

### The quiet opening (note B)

**Hold (and a Lord province, which is a Hold that ends in a duel):**
- **At 0:00:** six Risen Soldiers, in two groups of three, 25 to 35 m from you. Nothing else.
- **Wandering:** they walk slowly between the graves and stop to look around. Owned clips: the walk at about 0.6 speed, the base idle, and Synty Idles `Look_L`, `Look_R`, `Look_Down`.
- **Seeing you:** you come within 12 m, or within 18 m in front of them, or you hit one. No line-of-sight check in the first version.
- **The startle:** the soldier stops, snaps round to face you, and plays a short startled clip, about half a second, with a bone-rattle sound. Then it runs at you. **There is no clip named "startle" in the project.** The closest owned ones are Synty Idles `Look_L_Scared` and `Look_R_Scared`, and Kevin Iglesias `Fear01`. `Angry01` is already the Bone Captain's rally shout, so soldiers should not use it. None of these has been checked on the skeleton bodies yet. If they look wrong, the fallback is the stop-and-turn, the sound and a short flare in the eyes.
- **The alarm spreads:** a startled soldier wakes the others within 10 m half a second later.
- **The summoning:** starts on the first startle. Graves, tombs and bone piles begin to open, as today.
- **If you stand still:** the summoning starts by itself at 0:30. **Suggestion:** the six-minute count starts at the first startle or at 0:30, whichever comes first.
- **Early or late makes no difference** to rewards. It only sets the mood.

**March:** small groups stand on the road ahead. Each wakes as you reach it. The host behind you starts when the first group wakes.

**Arena:** no wandering. The courtyard is empty for three seconds, then wave 1 rises from the ground, and it is a small wave.

**The Pale Regent:** already opens quietly. He waits on the dais and the banner-bearers come one at a time. No change.

### Battle 1 (notes A and D)

| Time | What happens |
|---|---|
| 0:00 | 6 Risen Soldiers wandering |
| wake (0:30 at the latest) | Groups of 5 to 8 Risen Soldiers rise, from two sides only |
| 1:30 | About 20 alive |
| 1:45 | A shrine |
| 2:00 | The one Bone Captain |
| 3:20 | About 35 alive |
| 4:00 | A surge of Risen Soldiers |
| 5:00 | Peak of 50 |
| 6:00 | The crowd crumbles; the vault opens |

No Grave Behemoths, Grave Runners, Warden or elites in battle 1. I agree with dropping the Behemoths: one new thing, the captain, is enough. Today battle 1 has all of them and peaks near 84 (formula). Fewer and weaker enemies still have to give 12 picks, so each kill in battle 1 is worth more XP.

### Crowd over the conquest (note 4)

| Battle | Peak alive | Who |
|---|---|---|
| 1 | 50 | as above |
| 2 | 70 | adds Grave Runners and the Warden; enemies from every side |
| 3 | 85 | adds Grave Rangers and elites at 5:15 |
| 4 to 6 | 100 | adds Grave Behemoths, a second captain |
| 7 to 20 | 110 (the cap) | no more bodies: more heavy enemies, up to 4 captains, more health |

I would not make skeletons slower. A Risen Soldier moves at 2.6 m/s and the hero at 4.8. Slower enemies mean more walking and fewer picks.

### No visible timer on Holds (decided)

The timer bar and the shrine countdown are gone on Holds. The player reads the battle from:
- **the sky:** the light drops in three steps, one per act;
- **a war horn** before each big event (not the bell: the bell stays the Regent's);
- **a short line of text** when a place wakes: "A shrine stirs to the north";
- **the end:** the horde crumbles and the Lord walks in, or the vault opens.

March keeps its pressure: the host behind you is the clock. Arena shows its wave count.

### Shrines give an upgrade for this battle (owner)

**How I read your note:** a shrine no longer gives a card for your build. It gives a gift that lasts until this battle ends. If you meant something else (for example, the shrine changes the battle itself, like the altar's pacts), tell me.

**Why it is right:** today each shrine gives a free card pick. With cards now kept for the whole conquest, two shrines a battle would add about 40 permanent picks and break the picks table.

- **Winning it:** as today. The shrine wakes; kill 25 inside its circle before it fades.
- **The reward:** choose 1 of 3 gifts, on the same three-card screen, each marked "Until this battle ends".
- **A pool of about 8 gifts,** built from effects the game already has, but stronger because they are short-lived. Examples (**suggestion**, numbers to tune):
  - Faster swings, +25%
  - More damage, +25%
  - Skills come sooner, 25%
  - Wider: every area skill is a third larger
  - One more flask, and your flasks are refilled now
  - Take 20% less damage
  - More life steal
  - Faster: you move 15% quicker
- **Two shrines a battle** means up to two gifts. The same gift cannot be taken twice.
- **On screen:** a small icon by the health bar for each gift. No timer.
- The altar keeps its pacts (Pact of Blood, Pact of the Due). The Warden's chest still drops gear.

## 6. Introducing things slowly (note D)

The map is free, so "battle 3" means your third battle, wherever it is. The game counts provinces held; it already does this for archers.

| Your battle | New enemies | New features |
|---|---|---|
| 1 | Risen Soldier, one Bone Captain | The quiet opening, level-up cards, a shrine and its gift, the vault and your first gear piece (**suggestion:** today that piece comes from the Warden's chest) |
| 2 | Grave Runner, the Warden | The Warden's chest. Cards from a second Domain. March battles can appear |
| 3 | Grave Ranger, elites at the end | A second shrine. The first Domain bonus usually switches on around here. Provinces start to show different armies |
| 4 | Grave Behemoth | The Reliquary camp. The first Lord duel and Sigil |
| 5 | A second captain | The altar and its pacts. (Skulls after a loss count from battle 1: owner, 2026-11-26) |
| 6 | | Arena battles. Opt-in risks before a battle |
| 7 to 9 | Cinder lands: Cinder Hurler, Ember Runner, Cinder Brute, Ember Captain, the Cinder Warden | Set items start to drop (section 9) |
| 10 and on | Grave Wraith as a second ranged enemy | Tempering to plan around; the Regent in reach |

This needs one map rule. **Suggestion:** provinces next to Home are never Lords or Arenas. The round 35 and 36 briefs list more enemies (Grave Guard, Tomb-bearer, Cinder Thrall, Slag Golem and others). I did not confirm them in the enemy code, so they are not placed here.

## 7. Losing a battle

- **You go back to the conquest map.** You keep nothing from the lost battle (decided): your level is what you walked in with, so losing cannot be farmed.
- Unheld provinces that border the one that beat you **and share its Domain** each gain one skull.
- **One skull:** one more captain there. **Two skulls:** also one more group of elites at 5:15. Two is the most.
- A skull stays until you take that province.
- **The map shows it:** the lost province flashes, the neighbours light up one by one, a skull drops onto each.
- The province that beat you does not change.
- **Risk:** a death spiral. The cap of two, "same Domain only" and easier provinces elsewhere keep a way out.

## 8. Lords, Sigils, the Regent, Arena, March

- **Lords.** A Hold that ends in a 1v1 duel. His strength follows provinces held. He gives a Sigil, gear and +1 Domain point.
- **Sigils.** Unchanged: carry one, chosen on the map, kept forever.
- **The Pale Regent.** He can be attacked once you hold a province that borders the Pale Keep. **Suggestion:** his strength is fixed per tier, set for a hero who took most of the map. Go straight for him and you arrive weak. If he beats you, **farm: take more provinces on this map**, then come back.
- **Arena.** Cards only in the breaks. Some later breaks have no card.
- **March.** Rules unchanged. Its XP follows the picks table.

## 9. Gear (notes 8 and F)

**Decided:** keep tempering and Grave-iron, and add items.

**Today:** 6 slots. 42 named items plus the Soldier's Sword: 9 weapons, 7 armours, 6 helms, 6 gloves, 7 boots, 7 trinkets; 10 of them are relics. 4 rarities (Worn, Tempered, Lordly, Ancient). Salvage gives Grave-iron; tempering spends it. A stash of 12. Worn gear adds up to 8 Domain points.

### The art we own

Counted from file names in `Assets/Synty/SidekickCharacters/Resources/Meshes/Outfits` (FantasyKnights, FantasySorcerers, FantasySkeletons) and the weapon models in `Assets/Synty/PolygonDarkFantasy`, `PolygonDarkFortress`, `PolygonDungeonRealms` and `PolygonFantasyRivals`. "Used" is what `GearTable.cs` and `docs/gear_parts_survey.md` wire to items today.

| Slot | Owned | Used today | Unused |
|---|---|---|---|
| Helm (head pieces) | 30: Knights 13, Sorcerers 8, Skeletons 9 | 5 | 25 |
| Armour (torsos) | 19: Knights 6, Sorcerers 6, Skeletons 7 | 4 | 15 |
| Gloves (lower arms and hands) | about 12: Knights 3, Sorcerers 6, Skeletons 3 | 4 | about 8 |
| Boots (shins and feet) | about 13: Knights 4, Sorcerers 6, Skeletons 3 | 4 | about 9 |
| Shoulders (pairs) | 15 | added at Lordly and Ancient on 4 armours | about 11 |
| Capes and back pieces | 32 | 1 | 31 |
| One-hand swords | 21 | 5 | 16 |
| Great swords | 12 | 1 | 11 |
| Axes | 16 | 4 fitted to the hand, 1 used by an item | 12 |
| Maces, hammers, clubs | 20 | 4 fitted, 2 used | 16 |
| Cleaver | 1 | 1 | 0 |
| Shields | 12 | 0 (no shield slot) | 12 |
| Knives and sickle | 6 | 0 | 6 |
| Spears, halberds, staffs, scythes | about 24 | 0 | they sit wrong in the sword hand (round 18) |
| Fantasy Rivals weapons | 21, mixed kinds, not sorted | 0 | 21 |

Loose helmets and crowns also exist for the older Synty characters (Dark Fortress 9 helmets and 3 crowns, Dungeon Realms 10, Dark Fantasy 3). One of them was fitted for the Warden. They are not counted above because they may not fit the hero.

**What it means:** 80 to 90 items are possible. Weapons are no limit. Armour is the tight slot: 12 human torsos, or 19 if the skeleton ones suit the hero. Each look also comes in four finishes. Capes, shoulders and shields are owned and almost unused.

### Set items (your idea)

**My view: yes. It is a good idea, in a small first version.** It gives each Domain a face, a reason to take more of its provinces, and the "epic" look. Today's items already group by Domain (Rimewatch Helm, Rimewatch Hauberk, Rimestriders, Rimecleaver), so sets can grow out of them.

**Suggestion, the first version:**
- **One set per Domain:** four sets.
- **Four pieces each:** weapon, helm, armour, gloves.
- **Bonuses at 2 and at 4 pieces,** on that Domain's skills. Skills now differ per character, so each set has one name and one look but its two bonus lines are written per character. The game has 12 finished skill effects that are switched off (the old runes). They fit well. The Sorcerer's lines:

| Set | 2 pieces | 4 pieces |
|---|---|---|
| Frost | Rime Lance pierces one more foe | Hoarfrost Field is cast on you and follows you |
| Hex | Witchmark jumps to one more foe | When Grave Circle ends it drags foes to its centre and bursts |
| Blood | Red Harvest needs fewer kills | While Crimson Aegis holds, anything that hits you takes the blow back |
| Bone | Marrow Shards fires one more | Grave Spikes strike a second time, 0.4 s later |

For the Knight-Marshal the same sets act on his techniques. The old Strike effects fit: the technique repeats 0.4 s later, leaves a burning fissure, or lunges 4 m first.

- **Drops only in that Domain's provinces,** from Lords, champions and vaults there.
- **Seven slots now:** four set pieces leave boots, trinket and off-hand free. Or wear two pieces of two sets.
- **Domain points:** each set piece gives +1 of its Domain. Four pieces is +4, inside the cap of 8.
- **Rarity and tempering** work as on any item.

**The look:**
- The weapon burns in the Domain's colour. Two pieces: weapon only. Four pieces: the flame also runs along helm and shoulders.
- **What we own for it:** the edge-glow shader `GMFxTrim` (already recoloured per Domain on Ancient gear), Synty's `FX_Fire_Small` and `FX_Embers` particles to recolour, and Sword Slashes PRO for the swing arcs.
- **Colours:**
  - **Hex:** violet flame, kept on the blue side so it never reads as the magenta enrage.
  - **Frost:** ice blue. It is close to Storm's blue-white enemy glow, so it stays on the hero's weapon only and deeper in tone.
  - **Bone:** ivory with a pale grave-green. Not pale gold (lit ground), not a white rim (Eclipse).
  - **Blood:** the hard one. Red is kept for elites, captains, bosses and Lords. Use a dark wine drip with no bright glow, as Blood spells do today.

**Risks:**
- Everyone wears the full set of their main Domain and relics lose their place. Keep set bonuses sideways (they change a skill), not plain damage.
- Bad luck: you need four named pieces from a handful of provinces. Tempering and salvage soften it.
- Glow overload. The gear survey found a fully glowing hero turns into a bright blob from the high camera. Weapon first, the rest thin.

## 10. Characters (owner's new note)

### What we own (checked first)

| Need | Owned | Where |
|---|---|---|
| **Bow animations** | Yes, plenty: draw, hold, shoot, reload, a leaping shot, dive shots, kneeling and crouching sets, bow melee, hits and deaths. Clips such as `Stand_Aiming_ToDrawn`, `Stand_Aiming_Drawn`, `Stand_Shoot_Reload`, `Stand_Shoot_Leaping`, `Stand_Shoot_Dive_L`. Also Kevin Iglesias `BowShot01 - Load / Hold / Release` | `Assets/Synty/AnimationBowCombat/Animations/Sidekick`; `Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Bow` |
| **Run and shoot** | No single clip with that name. It is done by playing the shot on the upper body over the run; the pack has aim clips made for that (`Stand_Aiming_Undrawn_Additive_*`). The hero's spell casts already work this way | same |
| **Bows** | **Only 3:** `Wep_LongBow_01`, `Wep_RecurveBow_01`, `Wep_CompoundBow_01` (the last is modern). Plus one crossbow in Dark Fantasy. 7 quivers. 6 medieval arrows | `Assets/Synty/AnimationBowCombat/Models` |
| **Archer outfit** | No ranger or archer outfit. It would be mixed from light Knights and Sorcerers parts | `Assets/Synty/SidekickCharacters` |
| **Spell-cast animations** | Yes: `CastingIdle01`, `MagicAttackDirect1H01_L/R`, `MagicAttackDirect2H01/02`, `MagicAttackCall1H01/02`, `MagicAttackGround01`, `MagicAttackOmni01/02`, `SpecialMagicAttack01`, `CastingDodge01`, casting hits and deaths | `Kevin Iglesias/.../Combat/Spellcasting` |
| **Staffs** | 10 (Dark Fantasy 1, Dark Fortress 3, Dungeon Realms 6). Round 18 found staffs sit sideways in the sword grip, so the Sorcerer needs a staff grip fitted. I found no staff-swing set; Kevin Iglesias has a `Polearm` folder I did not open | the three Polygon packs |
| **Robes and hoods** | Yes. Sidekick Fantasy Sorcerers: 10 outfits, 6 torsos, 8 head pieces, 6 each of hands, legs and feet | `SidekickCharacters/Resources/Meshes/Outfits/FantasySorcerers` |
| **Sorcerer off-hand** | Owned as props, never held in a hand yet: 4 books (`SM_Prop_Book_01` to `04`), 5 lanterns (`SM_Prop_Lantern_01/02`, `SM_Prop_Swamp_Lantern_01/02`, `SM_Prop_Camp_Lantern_01`), 6 skulls (`SM_Prop_Skull_01` to `06`), scrolls, `SM_Prop_Relic_01` | the Polygon packs |
| **Knight-Marshal melee clips** | Synty sword set: `LightCombo01`, `LightFencing01`, `LightLeaping01`, `HeavyCombo01`, `HeavyFlourish01`, `HeavyStab01`, blocks and dodges. Kevin Iglesias: `Attack1H01` to `05`, `Attack2H01` to `04`, `AttackShield01/02`, `BlockShield01`, `AttackKick01/02` | `Assets/Synty/AnimationSwordCombat`; `Kevin Iglesias/.../Combat/1H`, `2H`, `Shield`, `Unarmed` |
| **Shields** | 12 owned, none used. Clips `AttackShield01/02`, `BlockShield01`. The gear survey says the forearm seat works | Polygon packs; `Kevin Iglesias/.../Combat/Shield` |

**What is missing:** bows (two usable ones do not fill a weapon slot) and an archer look. More bows are static models, which can be AI-made under your rule for props, so I put no price on them. Nothing here needs bought animation. None of these clips has been tried on the hero yet.

### Which characters in Early Access (decided)

The Knight-Marshal and the Sorcerer. The Archer comes later: it has the animations but only two usable bows and no outfit.

### Separate skills per character: my view

**I agree, and it is the better game.** A knight who fights and a sorcerer who casts are two different games on the same map. Shared spells would make the second character feel like a reskin.

Two honest costs:
- **The Knight-Marshal loses most of what he has today.** Seven of his ten skills are spells. They move to the Sorcerer, and he needs seven new techniques. His off-hand spell casts, approved in step 0, are retired for him.
- **More content:** 19 skills instead of 16, and the Knight-Marshal's side is mostly new.

One gain: the Sorcerer starts with five finished spells and their effects.

### The two attacks

Each character's kit is only its attack. No kit skills, no kit stat cards, no hidden rule. Today's hidden rule ("every third Strike repeats") is removed.

**Knight-Marshal: the weapon attack (as today).** A chain of three swings, then a heavy blow, aimed for you. A sword hits 2 foes, the finisher 3. Axe, mace and greatsword swing differently.

| Card | Text |
|---|---|
| More damage (x4) | Your swings hit harder. |
| Faster swings (x3) | You swing faster. |
| Longer reach (x3) | Your swings reach further. |
| One more foe (x2) | Each swing hits one more foe. |
| **Marshal's Cleave** (Mastery) | Some swings become a wide cleave that staggers and throws foes back. |
| **Shockwave** | Each cleave sends a shockwave 3.2 m ahead for 60% of its damage. |
| **Relentless** (Capstone) | Every 2nd swing cleaves. |
| **Sundering Verdict** (Evolution) | The cleave becomes three shockwaves rolling 10 m ahead. |

All four big cards exist today as Marshal's Cleave and its upgrades. They move onto the attack.

**Sorcerer: the Staff Bolt (new; name is a suggestion).** A bolt flies from the staff at the nearest foe about once a second, aimed for you. It passes through one foe. Clip: `MagicAttackDirect1H01_R`, played on the upper body so the legs keep moving.

| Card | Text |
|---|---|
| More damage (x4) | Your bolts hit harder. |
| Faster (x3) | You fire bolts faster. |
| Passes through one more (x3) | Each bolt passes through one more foe. |
| **Bursting Bolt** (Mastery) | Every third bolt bursts in a small area. |
| Bigger burst (x2, after the Mastery) | The burst is wider. |
| **Forked Bolt** (Capstone) | On its first kill a bolt splits into three. |
| **Bolt Storm** (Evolution) | Every bolt is a fan of three. |

The fork and the fan are finished effects in the code (old runes). The bolt needs a colour of its own: not red, magenta or pale gold. I would show renders.

### Skill lists

Target for Early Access: **8 skills per character (2 per Domain) and 3 shared.** A character chooses 6 from 11. New names are suggestions.

**Where today's ten skills go:**

| Skill today | Goes to |
|---|---|
| Marshal's Cleave | the Knight-Marshal's attack (above) |
| Bulwark | shared, no Domain |
| Grave Circle (a ring at your feet) | shared, Hex |
| Crimson Aegis (a blood shield) | shared, Blood |
| Red Harvest (a spin after kills) | Knight-Marshal, Blood |
| Rime Lance, Hoarfrost Field | Sorcerer, Frost |
| Witchmark | Sorcerer, Hex |
| Grave Spikes, Marrow Shards | Sorcerer, Bone |

**Knight-Marshal: weapon and body techniques. Never a spell. The Domain effect rides on the weapon.**

| Domain | Skill | What it does | Owned clip |
|---|---|---|---|
| Frost | **Rime Sweep** (new) | A wide low sweep. Everything it hits is Chilled. | Synty `HeavyFlourish01` |
| Frost | **Shatterblow** (new) | An overhead blow. A frozen foe hit by it shatters and hurts those around it. | Synty `HeavyCombo01`, third swing; or Kevin Iglesias `Attack2H01` |
| Hex | **Marking Thrust** (new) | A long thrust through a line of foes. All are Cursed. | Synty `HeavyStab01` |
| Hex | **Headsman's Leap** (new) | You leap into the thickest crowd and strike. Foes hit are Cursed. | Synty `LightLeaping01` |
| Blood | **Red Harvest** (today) | After enough kills you spin: all around you Bleed and each foe hit heals you. | today's spin |
| Blood | **Rending Flurry** (new) | Three fast cuts in front of you. Deep Bleed. | Synty `LightFencing01` |
| Bone | **Bonebreaker** (new) | A shield bash, or a kick with no shield. Throws foes back and makes them Brittle. | Kevin Iglesias `AttackShield01`, `AttackKick01_R` |
| Bone | **Grave Quake** (new) | You drive the weapon into the ground. Foes around you stagger and turn Brittle. | Kevin Iglesias `Attack1H05_R`; `Attack2H02` with a greatsword |

Not checked: greatsword versions of each clip. One-hand clips on a two-hand weapon broke the grips before (round 33), so each technique needs a greatsword clip or is tested with one.

**Sorcerer: spells.**

| Domain | Skill | What it does | Owned clip |
|---|---|---|---|
| Frost | **Rime Lance** (today) | An ice lance flies at your target, piercing foes and Chilling them. | today's cast |
| Frost | **Hoarfrost Field** (today) | Frost settles on the thickest crowd, hurting and Chilling. | today's cast |
| Hex | **Witchmark** (today) | A seeking bolt Curses a foe; the Curse jumps on when it dies. | today's cast |
| Hex | **Withering Glyph** (new) | A rune on the ground. It goes off when stepped on, Cursing and slowing. | `MagicAttackGround01` |
| Blood | **Blood Ray** (new) | A beam held on one line. Foes in it Bleed and you are healed a little. | `MagicAttackDirect2H01` |
| Blood | **Red Tide** (new) | A blast around you. Foes are thrown back and Bleed. Your way out when cornered. | `MagicAttackOmni01` |
| Bone | **Grave Spikes** (today) | Bone spikes erupt in a line at the thickest crowd. Foes hit turn Brittle. | today's cast |
| Bone | **Marrow Shards** (today) | A bone shard flies at the nearest foe, making it Brittle. | today's cast |

**Shared (3):** Bulwark (a ward that soaks one blow; the Knight-Marshal raises his shield with `BlockShield01`, the Sorcerer uses `CastingBlock01`), Grave Circle, Crimson Aegis.

**How each plays from the high camera.** The Knight-Marshal stands in the crowd, tough, and wants reach and area. The Sorcerer never stands in the crowd, has low life, kills in lines and circles, and backs away.

**Sigils.** The Lord's Sigil is the one pressed spell in the game. I would keep it for both characters: it is the dead Lord's power, not the Knight-Marshal's own magic. See the open questions.

### Do the 12 Domain bonuses still work?

Ten work for both characters as written. Notes on the rest:
- **Last Rite** (Hex 9) says a dying Cursed foe "casts your last skill". For a fighter that reads wrong. **Fix:** "A Cursed foe that dies bursts, dealing your last skill's damage around it."
- **Long Winter** (Frost 9) and **Charnel Crown** (Bone 9) break out "around you". That favours the Knight-Marshal, who stands in the crowd. For the Sorcerer they are weaker but still useful when cornered. Tune by play; no rule change.
- The Knight-Marshal can now cause Chill, Curse, Bleed and Brittle through his techniques, so every bonus has something to act on.

### Gear and the off-hand slot (decided)

- **Seven slots:** weapon, off-hand, armour, helm, gloves, boots, trinket.
- **Weapon:** Knight-Marshal: sword, axe, mace, greatsword. Sorcerer: staff.
- **Off-hand:**
  - **Knight-Marshal: a shield,** with one-hand weapons only. A greatsword fills both hands. It gives toughness (less damage taken, more life), up to 1 Domain point, and at higher rarity a stronger Bulwark. 12 shields are owned.
  - **Sorcerer: a tome, a lantern or a skull.** These are owned props that have never been fitted to a hand. It gives skill power (wider, skills come sooner), up to 1 Domain point. If two-hand casts clip through it, it hangs at the belt.
- **Armour and helm** are per character. **Gloves, boots and trinkets are shared.**
- The cap of 8 Domain points from gear stays.
- **Drops** are for the character you are playing.

| | Today | Added for Early Access |
|---|---|---|
| Knight-Marshal | 42 items, all his | 6 to 8 shields |
| Sorcerer | none | about 8 staffs, 6 robes, 6 hoods, 6 off-hand pieces: about 26 |
| Shared | gloves 6, boots 7, trinkets 7 (inside the 42) | more of these first |

**Sets:** still fine. One set per Domain: one name, one flame. Weapon, helm and armour have a version per character; gloves are shared. Each set carries two bonus lines per character (section 9).

### How characters fit the progression

- **Both characters are open from the start.**
- **Each character has its own conquest in progress** (**suggestion**): its own level, cards, Domain points and provinces. Today there is one save.
- **Shared by both:** the armoury, Grave-iron, Sigils and tiers unlocked.

### Content count for Early Access

| | Today | Knight-Marshal | Sorcerer | Shared | New to make |
|---|---|---|---|---|---|
| Attack with upgrade cards | the attack has no cards | 12 small, 4 big (the big ones exist) | 12 small, 3 big | | about 27 cards |
| Skills | 10 | 8 (1 exists) | 8 (5 exist) | 3 (all exist) | 10 skills |
| Small upgrades | 106 | about 80 | about 80 | about 30 | about 100 |
| Masteries | 10 | 8 | 8 | 3 | 10 |
| Capstones | 1 | 8 | 8 | 3 | 19 |
| Evolutions | 2 | 8 | 8 | 3 | 18 |
| Stat cards | 16 | | | 16 to 20, a few hidden per character | 0 to 4 |

The biggest single job is the Knight-Marshal's seven new techniques: each needs its clip fitted, an effect in its Domain colour, its upgrades and its three big cards.

### Cost and risk

- **Knight-Marshal rework: medium to large.** Seven techniques. The clips are owned.
- **Sorcerer: medium.** The bolt, a staff grip, robe looks, 3 new spells, about 26 items, and tuning hordes for a hero who backs away.
- **Off-hand slot: small to medium.** A slot on the gear screen, a forearm seat for shields, a hand or belt seat for tomes.
- **Per-character conquests: small to medium.**
- **Risks:** the approved Knight-Marshal changes a lot, so his feel must be re-approved. A ranged hero can make the horde trivial by circling, or die when boxed in. Eleven skills to choose six from is a narrow choice; a third skill per Domain can follow after launch.

## 11. New conquests and tiers

- **Resets per conquest:** level, cards, Domain points, bonuses, provinces, skulls.
- **Kept:** gear, Grave-iron, Sigils, characters, tiers.
- **Gear is the power that crosses conquests.** Its Domain points count from battle 1, so a geared hero can start with "Frost 3: Deep Chill" on.
- **Storm and Eclipse** (as decided): the same land under a worse sky. Enemies gain shields, flanking archers, then casters. Lords and the Regent gain attacks. The Regent's strength is set per tier. Modifiers re-roll. Gear is better.

## 12. Variety (separate, still needed)

- **A different army per province**, from battle 3: a flood of Risen Soldiers; a small army of Grave Rangers; a guard of Grave Behemoths under two Bone Captains.
- **Opt-in risks**, from battle 6: No Shrine, Two Captains.
- **One event per battle**, shown on the map.

## 13. What the player chases

- **Hour 1:** four or five battles, each adding one new thing. Level about 35. Four skills, two Masteries, the first Lord and Sigil, the first bonus.
- **Hour 10:** the Regent has fallen on Night. Six skills, an Evolution, rank 9 in two or three Domains, two pieces of a set. Storm is open.
- **Hour 50:** Eclipse. Routes planned for bonuses, a full set tempered to Ancient, relics, a Sigil per plan.
- **Hour 100:** the Sorcerer through all three tiers, other sets, early Regent kills with a small map.

## 14. What changes in today's game

Roughly, not a plan:
- battles stop resetting level and cards (the save already stores them);
- the opening of every battle: wandering, waking, the alarm; the clock start;
- the battle 1 to 6 tables: who appears when, crowd sizes, XP per kill;
- the Hold timer bar removed; sky steps, horn and text lines added;
- shrines give a gift for the battle, not a card;
- the attack gets upgrade cards; Marshal's Cleave moves onto it;
- the Knight-Marshal's spells move to the Sorcerer; seven new techniques for him;
- the Sorcerer: the bolt, a staff grip, robes, 3 new spells; an off-hand slot; a conquest per character;
- Domain bonuses switched on and shown on the map and the Build Sheet;
- skulls on the map after a loss;
- Iron: provinces, Lords and gear points re-assigned;
- more gear items, the four sets, their flames;
- Arena wave table, March XP, Lord and Regent strength;
- the opening-hand screen goes away; autotests that assume level 1.

**Decisions this reopens:** the Knight-Marshal's off-hand spell casts (step 0), "every battle starts at level 1", "skill upgrades do not carry", "losing costs only time", the opening hand, the shrine countdown on the timer bar, and the first gear piece coming from the Warden's chest.

## 15. Risks and the cheapest test

- Three picks in six minutes late in a conquest may feel slow.
- Balance over 20 battles of growth is harder than a fresh start each battle.
- A quiet opening repeated 20 times may get old. Keep it under 30 seconds.
- Without a timer, players may miss shrines or feel the end is sudden.
- A second character adds about half again to the content before launch.
- Skulls can pile up on a struggling player.
- Sets, Capstones, Evolutions and 40 to 50 more items are real content work.

**Cheapest test:** the first five battles with the carried level, the quiet opening, the battle 1 to 5 introductions, no Hold timer and two Domains' bonuses on. Lose once on purpose to see the skulls. The question: is battle 5 more fun than battle 1?

## 16. Open questions

1. Lord's Sigils: does the Knight-Marshal still use them (my pick: yes, it is the Lord's power, not his own magic), or are Sigils changed for him?
2. Eight skills per character plus three shared for Early Access (choose 6 of 11): enough, or do you want more before launch?
3. Grave Spikes goes to the Sorcerer and the Knight-Marshal gets Grave Quake. Or should the Knight-Marshal keep Grave Spikes as a ground slam?
