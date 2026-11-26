# Round 19 brief: gear and loot (roadmap step 4)

Design brief only (Fable, 2026-11-20). Nothing here is built. Opus agents implement it after the owner picks the
open choices in section 7.

- **Goal:** something you keep and can see on your hero, and power that grows over several maps instead of peaking
  in map 1 (the owner's pace note of 2026-11-20).
- **Read for this brief:** `docs/design/GAME_LOOP.md`, `docs/EARLY_ACCESS_PLAN.md`, `docs/plan/plan.json`, the hub,
  `docs/core_state_r17.md`, `docs/core_state_r18.md`, `Stats.cs`, `SkillTracks.cs`, `Hero.cs`, `HeroBody.cs`,
  `Campaign.cs`, and the wiki pages [[Loot Tables and Drop Rates]], [[Reward Schedules]], [[Icons and Item Art]],
  [[Roguelikes and Roguelites]].
- **Web research:** done 2026-11-20. The official Halls of Torment wiki (hallsoftorment.wiki.gg) and Prima Games
  refused automated reading, so some facts come from search summaries of those pages. Each row says which.
- **Inference** marks my own reasoning. Every number in sections 2 to 4 is a starting number for the autotest to
  tune, not a measured result.
- `docs/gear_parts_survey.md` did not exist when this was written. Section 5 is written so the survey can be
  mapped onto it.

---

## 1. What the references do

| Game | Where items come from | What you keep | How items make you stronger over many runs | Source |
|---|---|---|---|---|
| **Halls of Torment** | Each boss in a run drops a chest: choose 1 of 3 pieces of armour or jewellery. They raise stats and can grant special abilities | Only what you drop into the well in the stage. Stored items are then bought for gold and are yours for good, even if the run fails | "60 unique items to retrieve and unlock" and "240 higher rarity item variants" (so 4 higher variants per item). Items you own are equipped before a run | [Steam store page](https://store.steampowered.com/app/2218750/Halls_of_Torment/), [Wikipedia](https://en.wikipedia.org/wiki/Halls_of_Torment), [Gamepressure: Item Stash](https://gamepressure.com/newsroom/item-stash-in-halls-of-torment-explained/z95aba) |
| Halls of Torment, the well | The Wellkeeper is freed in the second stage (Ember Grounds), after the first stage's boss. Until then nothing can be kept | One item per run goes into the well | The limit makes each run answer one question: which piece do I send up? | Gamepressure (above); the one-per-run limit is from a search summary of [Prima Games](https://primagames.com/gaming/how-to-keep-items-permanently-in-halls-of-torment) and a Steam discussion (not read directly) |
| Halls of Torment, slots | One item per slot: headwear, garment, footwear, gloves, necklace and two rings (seven in all) | | | Search summary of a tier-list guide ([GamesRadar](https://gamesradar.com/halls-of-torment-items-tier-list)); not read directly |
| Halls of Torment, Agony | Agony is a harder version of a stage, unlocked per stage by killing its Lord. It scales with how well you play and adds Champion enemies | Champions' and bosses' chests in Agony hold the green "rare" variants of items | Better variants come only from harder play, so gear and difficulty climb together. The store page names a late-game "Shrine of Torment" | Search summary of [Prima Games: Agony Mode](https://primagames.com/gaming/halls-of-torment-what-is-agony-mode) (page refused); Steam store page for the Shrine |
| Halls of Torment, other permanent power | Gold buys permanent stat upgrades for characters | | Items are one of two permanent tracks, not the only one | Wikipedia (above) |
| **Vampire Survivors** | No gear. Relics are found on stages | Relics are permanent and each unlocks a system, not a stat. The Randomazzo unlocks Arcanas | About 3 Arcana picks per run (start, then two boss chests). Power comes from gold upgrades and from knowing combinations | [Vampire Survivors wiki: Relic](https://vampire-survivors.fandom.com/wiki/Relic) (search summary), [Rogue Ranker: Arcanas](https://rogueranker.com/vampire-survivors-arcanas/) (secondary) |
| **Death Must Die** | Loot drops from enemies in a stage; elites and bosses drop far more | Everything you pick up, however the run ends. A limited stash; a merchant buys and sells | Five rarities (Simple, Common, Rare, Epic, Mythic); rarer loot has more and stronger effects. Uniques drop from any elite or boss, one of each at a time. Rarity depends most on difficulty | [Gamesfuze loot guide](https://gamesfuze.com/guides/death-must-die-complete-loot-guide/) (secondary, one source) |

Not found this round: exact stat numbers for any Halls of Torment item, how its Agony meter rises, and affix counts
per rarity in Death Must Die. Diablo-style affixes in Hades-like games were not researched; nothing below leans on
them.

**What this means for Gravemarch (inference):**

- The plan's "40 unique items x 4 rarities" is the Halls of Torment shape: a fixed list of named items, each in
  stronger variants. It is not Death Must Die's random affixes. Section 3 follows that shape.
- Halls of Torment ties better variants to harder play. Gravemarch already has that ladder planned: difficulty
  tiers unlocked by the map boss. Rarity should follow the tier.
- Halls of Torment makes a kept item a decision (one per run). Gravemarch's owner already decided that loot is
  kept and that losing costs only time, so the decision moves elsewhere: which province to attack for which piece,
  and which 1 of 3 to take from a vault.
- Halls of Torment's power is progressive because the first runs have no items at all. Gravemarch can copy that
  directly: a bare hero on map 1, and gear arriving piece by piece.

---

## 2. The core loop

### What a "run" is here
- **A battle** is one province: 6:00 in three acts, starting at level 1. Cards, levels and passives reset.
- **A campaign** is one map of about 20 provinces at one difficulty tier. Domain points build up over it and reset
  with the next map. At 19 battles of about 7.5 minutes with the duel, a campaign is roughly 2.4 hours (inference
  from the battle length; not measured).
- **Gear is the layer above both.** It never resets. It is the only power that crosses from one map to the next,
  next to Sigils and characters (owner decisions of 2026-11-18).

| Layer | Resets | Lasts |
|---|---|---|
| Cards, level, passives | every battle | one battle |
| Domain points, held provinces | every map | one campaign |
| Gear, Grave-iron, the Armoury ledger | never | for good |

### Where gear comes from
Every province's loot is rolled when the map is made and shown on the map before you attack, next to its Domain
points. Each source pays once per province per map, so retrying a lost battle cannot farm it.

| Source | When you see it | What it gives |
|---|---|---|
| **The Warden's chest** (3:00, in about half the provinces; the map shows a chest mark and the slot, such as "Warden's chest: Helm") | Mid-battle | One piece of that slot. The chest still gives the free card pick and the full flask in every province |
| **Vault** (Treasure provinces, the ending) | After the battle | Choose 1 of 3 pieces |
| **Champion** (Elite provinces, the ending) | After the battle | One piece of the champion's Domain, rolled one rarity step higher than the tier's normal odds, plus Grave-iron |
| **Lord** (the duel) | After the battle | His Sigil as today, and his relic the first time you beat him on each tier. After that, one piece |
| **Map boss** | After the battle | Choose 1 of 3 at the tier's best rarity, plus one relic you do not own |
| Shrines | | No gear. Shrines stay a card reward, so the two reward types read differently |

- **Count per map (inference):** about 10 Warden pieces, 8 vault picks, 6 champion pieces, 4 lord rewards and 2
  from the boss: about 30 pieces in 19 battles. That is three pieces every two battles, and about five candidates
  per slot per map.
- **The first battle of a new save is fixed:** the Warden's chest holds a helm and the vault offers armour, a
  weapon or gloves. The player sees gear on the hero inside the first four minutes.

### When you see it
1. **Mid-battle (the Warden's chest):**
   - The chest opens with a beam in the rarity colour, and the piece lies on the ground.
   - Walk over it to take it. A small notice shows its icon, name and first line. The battle does not pause.
   - If that slot is empty, the piece goes onto the hero at once. Otherwise it goes to the stash and waits.
2. **After the battle (the Spoils row on the result screen):** every piece found is turned over one at a time. A
   vault shows three and asks you to keep one. Each piece can be equipped there or sent to the stash.
3. **On the map (the Armoury):** equip, compare, salvage and temper between battles. Gear cannot be changed during
   a battle.

### What you keep
- Everything you take, win or lose. If you fall after the Warden's chest, the piece is still yours and that
  province's chest is spent (the owner's rule: losing costs only time).
- **The stash holds 12 pieces** beyond the 6 you wear. A full stash asks you to salvage one before taking a new
  piece. Nothing is ever dropped silently.
- **Salvage** turns a piece into Grave-iron: Worn 1, Tempered 3, Lordly 9, Ancient 27.
- **Temper** raises a piece one rarity for Grave-iron: 5, then 15, then 45. It cannot go above the best rarity
  your highest cleared tier can drop.
  - This is the bad-luck protection: five salvaged Worn pieces make your favourite piece Tempered. It follows the
    duplicate-protection advice on [[Loot Tables and Drop Rates]].
- Grave-iron is earned only by play. It is never sold and has no timer (the plan's ethics rules).
- **Drop odds are shown** on a help panel in the Armoury (the plan's rule: drop rates shown).

---

## 3. Slots and rarities

### Slots (6)
| Slot | What it mostly carries | On the hero |
|---|---|---|
| Weapon | Damage, reach, foes per swing, critical hits | The sword-hand prop |
| Armour | Life, damage taken, Domain points | Torso, upper arms, hips and legs |
| Helm | Domain points, area | Head (replaces hair) |
| Gloves | Attack speed, projectiles, skill lines | Lower arms and hands |
| Boots | Move speed, roll, flasks | Feet |
| Trinket (ring or amulet) | Critical hits, life steal, relic effects | No model; a small glow (section 5) |

### Rarities (4)
The 40 items each exist in all four rarities, which gives the plan's 40 x 4 = 160 entries from 40 definitions.

| Rarity | Lines | Budget | Frame and colour (matches the card frames) | Second cue |
|---|---|---|---|---|
| Worn | 1 | 2 | Plain plate, dull iron: the Common card frame | 1 pip |
| Tempered | 2 | 4 | Star corners, bright steel: the Rare card frame | 2 pips |
| Lordly | 3 | 6 | Studded hooks, ember-gold with the sheen: the Legendary card frame | 3 pips |
| Ancient | 3, stronger | 9 | The Lordly frame with the crown and a crimson fire light (the crest's crimson) | 4 pips |

- Rarity is shown by the frame, the pips and the rarity word, never by colour alone ([[Icons and Item Art]]).
- The card background stays the Domain colour, as on level-up cards. Iron's steel blue is a background; Tempered's
  bright steel is a frame, so the two do not clash.
- **Names are plain:** "Rimewatch Helm, Tempered". No rank numbers and no "at Lordly this gains..." teasers. A
  card says only what the piece gives now.

### The budget (what one budget point buys)
| Line | 1 budget point |
|---|---|
| Damage | +3% |
| Damage taken | 3% less |
| Attack speed | +3% |
| Critical hit chance | +2% |
| Critical hit damage | +8% |
| Area | +4% |
| Projectile damage | +4% |
| Life | +16 |
| Life steal | +1% (the cap of 3% of max life per second stays) |
| Move speed | +2% |
| Reach of sword swings | +0.2 m |
| Flasks fill | 6% faster |

| Whole-number line | Cost |
|---|---|
| +1 Domain point | 1.5 |
| Foes per swing +1 | 2 |
| A skill line (for example "Grave Spikes: +1 spike") | 2, or 3 for a strong one |
| +1 flask, or +1 roll charge | 3 |
| +1 projectile for every skill | 4 |

- A full set is 12 / 24 / 36 / 54 budget points by rarity. For scale, one map pays about 50 Domain points
  (inference: 19 provinces at 2 or 3 points, plus the boss and Home).
- Budgets are targets. An item may be half a point over or under.

### How gear meets Domains and cards
- **Domain points on gear are real points.** They give the Domain's stats, they put that Domain's skills in your
  card pool, and they count for the opening hand. A "+2 Frost" helm means a new map starts with Frost cards on
  offer in battle 1, even from an Iron home (the GAME_LOOP promise).
  - An item gives at most +2 points (Ancient: +3). All worn gear together gives at most +8.
- **Skill lines** work only while you own that skill in the battle. A worn piece with a skill line also puts that
  skill among your opening-hand choices if its Domain has points. The card says so in plain words: "Grave Spikes
  is always among your starting choices."
- **"Foes per swing"** is a new hero stat that section 4 introduces. Weapons are its main source.
- **Relics** are the 10 unique items. Each has one signature effect that changes a rule, and each has one named
  source (a lord, a champion or the map boss). The other 30 items are 6 slots x 5 Domains.

### Twelve example items
Numbers read Worn / Tempered / Lordly / Ancient. A dash means the line is absent at that rarity.

**Eight Domain pieces**

| # | Item (slot, Domain) | Line 1 | Line 2 | Line 3 |
|---|---|---|---|---|
| 1 | **Marshal's Longsword** (weapon, Iron) | Damage +6 / +6 / +9 / +12% | Foes per swing - / +1 / +1 / +2 | Reach - / - / +0.2 / +0.2 m |
| 2 | **Headsman's Axe** (weapon, Hex) | Critical hit damage +16 / +24 / +32 / +40% | Damage - / +3% / - / - ; Foes per swing - / - / +1 / +1 | Critical hit chance - / - / - / +4% |
| 3 | **Rimewatch Helm** (helm, Frost) | Area +8 / +4 / +4 / +8% | Frost points - / +2 / +2 / +3 | Hoarfrost lasts - / - / 1 s / 2 s longer |
| 4 | **Gallowgate Plate** (armour, Iron) | Damage taken 6 / 6 / 6 / 6% less | Life - / +32 / - / +32 ; Iron points - / - / +1 / +2 | Bulwark's ward returns - / - / 15 / 15% faster |
| 5 | **Leech-Knight's Cuirass** (armour, Blood) | Life +32 / +32 / +32 / +48 | Life steal - / +2% / - / - ; Blood points - / - / +1 / +2 | Crimson Aegis shield - / - / 20 / 30% bigger |
| 6 | **Gravedigger's Gauntlets** (gloves, Bone) | Projectile damage +8 / +10 / +10 / +12% | Bone points - / +1 / +1 / +2 | Grave Spikes - / - / +1 / +2 spikes |
| 7 | **Fenwalker Boots** (boots, no Domain) | Move speed +4 / +4 / +6 / +8% | Flasks fill - / 12% / - / 12% faster | Roll charges - / - / +1 / +1 |
| 8 | **Hexwright's Band** (trinket, Hex) | Critical hit chance +4 / +4 / +4 / +4% | Critical hit damage - / +16 / +16 / +16% | Witchmark jumps to - / - / 1 / 1 more foe ; Hex points - / - / - / +2 |

**Four relics** (each also carries normal lines within its budget; the signature is on top)

| # | Relic (slot, source) | Signature effect (Worn / Tempered / Lordly / Ancient) | Normal lines |
|---|---|---|---|
| 9 | **Crown of the Pale Warden** (helm; the Pale Court's first lord) | When a captain, elite or Warden dies, you deal 20 / 25 / 30 / 40% more damage for 10 s | Life +32 / +32 / +48 / +64 ; Damage taken - / 6 / 9 / 12% less |
| 10 | **Oathbreaker** (weapon; the dark lord) | After you cast your Sigil, your next 5 / 6 / 8 / 10 swings hit every foe in reach for double damage | Damage +6 / +9 / +12 / +15% ; Reach - / +0.2 / +0.2 / +0.4 m |
| 11 | **Marrow Reliquary** (trinket, amulet; the map boss) | Each foe you kill has a 6 / 8 / 10 / 14% chance to burst into a bone shard that flies at the nearest foe for 60% of your damage | Projectile damage +8 / +8 / +12 / +12% ; Bone points - / +1 / +1 / +2 |
| 12 | **Winter's Last Breath** (boots; the frost lord) | Your roll leaves frost for 3 s that Chills foes; frozen foes take 15 / 20 / 25 / 35% more damage from everything | Move speed +4 / +4 / +4 / +6% ; Frost points - / +1 / +2 / +2 |

Notes on the relics (inference):
- Oathbreaker ties gear to the Sigil, which today has a fixed 28 s cooldown and no build around it.
- Marrow Reliquary's shards count as projectiles, so Bone points and Marrow passives raise them.
- The Crown turns the act timeline into a rhythm: captain at 1:00, Warden at 3:00, elites at 5:15.
- The first Pale Court lord gives the Crown on tier 1, so every player owns one relic by about hour 1.

### Three builds that gear enables
All numbers use Ancient pieces and are before cards. Each build is still built in battle from cards; gear decides
what the battle starts with and what the cards add to.

**A. The Headsman (critical sword; Hex and Iron route)**
- Wears Headsman's Axe, Hexwright's Band, Gallowgate Plate.
- Critical hit chance 10% base + 4% axe + 4% band = 18%, plus 3% per Hex point (band +2 = 24% before any
  province).
- Critical hit damage 150% + 40% + 16% = 206%. Each Cruel Mark passive adds 25% on top.
- With 8 Hex points from provinces: 48% chance at 206%. Average hit is about 1.51x, against 1.17x for the same
  points with no gear.
- Foes per swing 3 (2 base + 1 axe). Witchmark is always among the starting choices and jumps one more.
- Plays as: few, heavy blows. Weak on reach, so it wants Iron for less damage taken.

**B. The Long Winter (freeze and area; Frost and Bone route)**
- Wears Rimewatch Helm, Winter's Last Breath, Gravedigger's Gauntlets.
- Starts every map with Frost 5 and Bone 2 from gear: area +28% (20% from points, 8% from the helm) and Frost
  and Bone cards in battle 1.
- Hoarfrost lasts 2 s longer; with its Deep Frost mastery foes freeze within a second.
- Frozen foes take 35% more damage from everything, so Grave Spikes (+2 spikes from the gauntlets) land on a
  frozen crowd.
- The roll becomes a tool: roll through the pack to chill it.
- Plays as: control. Slow to kill single targets, so lords take longer.

**C. The Ossuary (projectiles that feed themselves; Bone and Blood route)**
- Wears Marrow Reliquary, Gravedigger's Gauntlets, Leech-Knight's Cuirass.
- Bone 4 from gear: +1 projectile from the first battle (every 3 points), and one more province point away from
  the next step. Projectile damage +12% +12% +16% from points = +40%.
- 14% of kills throw a shard at 60% damage. In a horde where skills kill 4 to 5 a second (round 13 measure), that
  is a free shard about every 1.5 s, and shards that kill can chain.
- The cuirass and Blood points keep the hero alive while standing in the crowd.
- Plays as: the "overpowered" build. It is the one to watch in balance (the plan asks for no dominant build).

### What the player chases
Time is play time. A campaign is about 2.4 hours (inference, above), so tiers pass faster than the hour marks may
suggest.

| Hour | Where the player is | What they chase |
|---|---|---|
| 1 | Map 1, tier 1, battles 1 to 8 | Filling the six slots. The helm goes on in battle 1. The first Tempered piece. The first weapon that hits a third foe. The first relic from the Pale lord. Locked relics show on the ledger as dark shapes with the lord's name |
| 10 | The fourth or fifth map, tier 3 or 4 | A full Tempered set with several Lordly pieces. Three or four relics. A second set in the stash for another Domain pair, so a new map can start as Frost instead of Iron. Tempering the favourite piece. Choosing routes by the loot marks on the map |
| 50 | About twenty maps in | The Armoury ledger: 40 items x 4 rarities = 160 cells, most filled to Lordly. Every lord's relic. One Ancient set for a main build. Grave-iron spent on Ancient tempering (45 each) |
| 100 | Depends on how many tiers ship | Ancient versions of all 10 relics; an Ancient set for each of three builds or characters; clearing the top tier with an off-meta set |

- **Flag (inference):** the chase at hour 50 and beyond needs at least four difficulty tiers and the Ancient
  rarity gated to the top one or two. "How many maps and tiers at Early Access" is still open in the plan. With
  two tiers, the gear chase ends near hour 15 to 20.
- Arithmetic for hour 50: a tier 4 map gives about 30 pieces worth about 8 Grave-iron each when salvaged, so
  about 240 per map. An Ancient temper costs 45. That is about five Ancient upgrades per map on top of drops.

---

## 4. Power curve

### The problem, in the game's own numbers
From `Hero.cs` and `SkillTracks.cs` today:
- Sword swing: reach 2.6 m, arc 130 degrees (finisher 2.9 m and 180; heavy 3.2 m and 170). No limit on foes hit
  was found in the swing code; Core should confirm.
- Damage: 20 x (1 + 10% per level) x Domain points. Level 12 is 2.1x.
- Marshal's Cleave: reach 3.6 m, arc 178 degrees, every 3rd swing.
- The owner: "i slash 3+ enemies at a time on the first map" and "have all the fun in 5 minutes".

**Inference:** a bare hero already has the whole sword. Nothing is left for gear or later maps to add except
bigger numbers.

### Suggested change to the start
| Stat | Today | Bare hero (proposed) | What restores it |
|---|---|---|---|
| Foes per swing | no limit | **2** (finisher 3, heavy 4) | Weapons: +1 at Tempered, +2 at Ancient. Oathbreaker removes the limit for a few swings |
| Swing reach | 2.6 m | **2.3 m** (finisher 2.6, heavy 2.9) | Weapons: +0.2 m at Lordly, up to +0.4 m on Oathbreaker |
| Swing arc | 130 degrees | unchanged | |
| Damage per level | +10% | **+7%** (level 12: 1.77x instead of 2.1x) | Gear damage lines |
| Marshal's Cleave reach | 3.6 m | **3.2 m**, no limit on foes | Its own "Longer reach" card track |
| Life, flasks, rolls | 320, 3, 2 | unchanged (the owner found map 1 hard) | |
| Crowd at threat step 0 and 1 | today's | **x0.85** | Rises to today's by threat step 2 |

- The foe limit is the direct answer to the owner's note. On map 1 a swing kills two. The first swing that takes
  three comes from a Tempered weapon or from Cleave on a card, and it is felt.
- Skills are not cut. A bare hero still gets the "rank 4 kills everything near me" moment inside a battle from
  cards; what moves to gear is the sword itself and the base numbers.
- All of it sits behind a flag (`-oldstart`) so the autotest can compare.

### How gear spreads power across maps
Rarity odds by difficulty tier, for a normal drop (Warden's chest, vault, later lord pieces):

| Tier | Worn | Tempered | Lordly | Ancient | Champion pieces | Boss pick |
|---|---|---|---|---|---|---|
| 1 | 75% | 25% | 0 | 0 | one step up: 50 / 50 / 0 / 0 | Tempered, 1 of the 3 Lordly |
| 2 | 35% | 50% | 15% | 0 | 10 / 55 / 35 / 0 | Lordly |
| 3 | 10% | 45% | 40% | 5% | 0 / 35 / 50 / 15 | Lordly, 1 of the 3 Ancient |
| 4 and up | 0 | 30% | 50% | 20% | 0 / 15 / 55 / 30 | Ancient |

Expected gear and suggested enemy scaling per tier (inference; the hero index is sword output in a crowd against
today's bare hero = 1.0):

| Point in the game | Typical worn gear | Budget points | Hero index | Enemy health / damage for the tier |
|---|---|---|---|---|
| Map 1, battle 1 | nothing | 0 | about 0.55 | x1.0 / x1.0 |
| Map 1, battle 6 | 5 Worn, 1 Tempered | about 14 | about 0.8 | |
| Map 1, the boss | 4 Worn, 2 Tempered | about 16 | about 0.95 | |
| Tier 2, the boss | 4 Tempered, 2 Lordly | about 28 | about 1.3 | x1.6 / x1.3 |
| Tier 3, the boss | 1 Tempered, 4 Lordly, 1 Ancient | about 37 | about 1.65 | x2.4 / x1.7 |
| Tier 4, full Ancient | 6 Ancient with two relics | 54 | about 2.1 plus the relic effects | x3.4 / x2.2 |

- Today's hero arrives at the end of map 1, not at its start. Tiers 2 to 4 go past it.
- The tier's enemy scaling multiplies the existing depth and provinces-taken threat; it does not replace it.
- **A measure for the owner's note:** the autotest reports "time of the first swing that kills 3 or more" and
  "average foes hit per swing" per battle. Target on map 1 battle 1: no 3-kill swing before a Cleave card or a
  Tempered weapon.
- Not changed here: XP per level (40 + 40 x level). If map 1 still peaks too early after this, slowing the first
  three levels is the next lever.

---

## 5. Visible on the hero

What exists (`HeroBody.cs`): the hero is Sidekick parts on one skeleton with four gear slots (Helm = the hair
part; Chest = torso; Arms = upper arms, lower arms, hands; Legs = hips, legs, feet), each with a colour map. Two
Fantasy Knights sets are wired. The hero starts in plain recoloured cloth (owner, 2026-11-17).

| Gear slot | Sidekick parts it swaps | Change to `HeroBody` |
|---|---|---|
| Helm | hair part (hides hair); a face or head attachment where a set has one | none |
| Armour | torso, upper arms, hips, legs; shoulder attachments at Lordly and Ancient if the owned sets have them | Chest and Legs merge; upper arms move from Arms |
| Gloves | lower arms and hands | split from Arms |
| Boots | feet | split from Legs |
| Weapon | the sword-hand prop | one-hand swords, axes, maces and cleavers only. Round 18 found that staffs, halberds and scythes sit sideways on the sword grip |
| Trinket | no model | glow only (below) |

**How 40 items x 4 rarities map onto a small set of owned parts (inference; the survey decides the real list):**
- **Look families.** Each item names a look family for its slot, not a mesh. The survey fills the families from
  what is owned, for example: A plain cloth and leather (Sorcerers and base parts), B the first Knights set, C the
  second Knights set, D skeleton-knight or dark pieces if they bind to the Sidekick skeleton. Items of the same
  slot share families; 40 items need about 3 to 4 families per slot, not 40 meshes.
- **Rarity changes the finish, not the mesh.** The colour map per piece already exists:
  - Worn: rusted, dented iron and faded cloth;
  - Tempered: clean steel and oiled leather;
  - Lordly: the item's Domain colour in the cloth, with gilt trim;
  - Ancient: blackened steel with a thin glowing trim in the Domain colour (the same trim effect the elites'
    weapons got in round 18).
- **Domain shows in the cloth colour** from Lordly up: Frost pale blue-grey, Blood dark madder, Hex violet-black,
  Bone ivory, Iron steel blue. Muted, never candy.
- **Relics get a look of their own** where an owned part allows it. The Crown of the Pale Warden can reuse the
  Warden's own closed helm (helm 08, round 18) if it binds to the hero. If not, a relic uses family C with its own
  colour map.
- **Weapons:** one owned Synty weapon model per weapon item (10 to 12 are needed). Ancient weapons get the edge
  trim.
- **Trinkets:** nothing at Worn and Tempered. Lordly: a faint ember at the chest (amulet) or the sword hand
  (ring) in the Domain colour. Ancient: the same, brighter, plus the relic's own effect when it triggers (bone
  shards, the frost patch). Built from the owned All In 1 Vfx Toolkit; no new art.
- **From the high camera** the helm, shoulders and weapon read best. Those three get the strongest rarity
  finishes; boots and gloves matter mostly in the Armoury and on zoom.
- **No AI characters or animation.** Icons are AI 2D (allowed): 40 icons, one per item; the rarity frame is drawn
  by the UI. Generating them costs credits, so the exact tool, model, prompt, count and cost go to the owner for a
  yes first. Until then the Synty HUD kit's flat icons stand in.

**If the survey finds fewer parts than this needs:** cut look families before cutting items. Two families per slot
with four finishes still gives eight looks per slot.

---

## 6. Screens

### The Armoury (gear screen)
Opened from the map (button and G) and from the pause menu (read-only in battle). Dark oak, the crimson crest on
top, built from the Dark Fantasy Menus kit.

- **Left: the hero.** The live 3D hero (`HeroPreview`) on a turntable, with six round sockets around him, the
  same socket style as the War Belt. Each socket has its slot name under it. Equipping changes the model at once.
- **Middle: "Stash, 7 of 12".** A 4 x 3 grid of item tiles: icon, rarity frame and pips, and a small Domain mark.
  Filter buttons by slot, each labelled with a word.
- **Right: the item card.** The same card as the level-up cards: Domain-colour background, rarity frame, name,
  slot and rarity in words, then its lines.
  - With a stash piece selected, the worn piece of that slot sits beside it under the heading "Worn now", and
    every line shows the change: "Damage +6% -> +9%" with an up or down arrow as well as a colour.
  - A relic's signature has its own boxed line under the heading "Relic".
- **Bottom: your stats.** The Marshal's Ledger rows from the Build Sheet, updating as you hover a piece.
- **Buttons, each with a word:** Equip, Take off, Salvage (hold to confirm; shows "+3 Grave-iron"), Temper
  (shows the cost and the result card first).
- **"Drop odds"** opens the tier's rarity table from section 4.
- **The ledger** is a second tab: 40 items x 4 pips. Unfound items are dark shapes with a source line ("Falls
  from the lord of Marrowgate").

### The loot reveal
- **Mid-battle:** the Warden's chest (an owned Synty chest) opens; a beam rises in the rarity colour: dull
  grey-white, bright steel-white, ember-gold, or ember-gold with crimson fire. The piece floats above the chest.
  - On pickup a notice at the top right shows the icon, "Rimewatch Helm, Tempered" and its first line for 2.5 s.
  - If it goes onto the hero, the model changes right then.
- **After the battle, "Spoils":** pieces lie face down as cards and turn one at a time, about 0.4 s each, the
  frame lighting in its rarity. A vault shows three face up under "Choose one to keep".
  - Each card has "Equip" and "To the stash". A small arrow marks a piece better than the worn one; "New" marks
    one never owned.
  - Lordly and Ancient reveals use the Legendary card's fire light and sheen, so the language matches the cards.
- **On the map:** each province's panel lists its loot next to its Domain points: "Warden's chest: Helm",
  "Vault: choose 1 of 3", "Lord: Crown of the Pale Warden".

### On the Build Sheet
- A strip under the hero's stats, headed "Worn gear": six round sockets with the rarity rim. Hovering shows the
  item card.
- Each stat row's source text gains its gear lines: "Rimewatch Helm: +8%". `StatRow.source` already carries this.
- A skill card that a worn piece changes shows the piece's name on the changed line: "Spikes 5 (Gravedigger's
  Gauntlets +1)".
- Domain points from gear show as their own line beside the provinces' points: "Frost 5 (provinces 3, gear 2)".

---

## 7. Open choices for the owner

Already decided and not reopened here: gear is kept between battles and maps; losing costs only time; gear is
light, not Diablo; gear stats link to Domains.

**1. When do you see loot?**
- A. The Warden's chest mid-battle (walk over it, no pause), everything else on the result screen.
- B. Only after the battle, on the result screen.
- C. As in Halls of Torment: every chest pauses the battle for a choice of 1 of 3.
- **Recommendation: A.** One mid-battle drop gives the "it is on my hero now" moment without stopping a
  6-minute fight. C would add a second kind of pause next to the cards.

**2. How hard do we cut the bare hero on map 1?**
- A. The full cut in section 4: 2 foes per swing, 2.3 m reach, +7% per level, crowd x0.85 early.
- B. Half: 3 foes per swing, +8.5% per level, reach and crowd unchanged.
- C. No cut. Gear only adds on top, and higher tiers scale enemies up.
- **Recommendation: A, behind a flag, judged on a video and one play.** C leaves the owner's note unanswered:
  map 1 would still hold all the fun.

**3. Fixed items or random stats?**
- A. Fixed: 40 named items, each with set numbers per rarity (Halls of Torment's shape, and the plan's 40 x 4).
- B. Random: every drop rolls its lines from a pool (Death Must Die's shape).
- C. Fixed lines with a small roll of plus or minus 20% on the numbers.
- **Recommendation: A.** It keeps gear light, makes each name mean something, needs no affix balancing, and fits
  the ledger chase. C can be added later without changing saves.

**4. What happens to pieces you do not want?**
- A. Salvage into Grave-iron, and temper a kept piece up one rarity (section 2).
- B. Discard only. Better pieces come from drops alone.
- C. Merge: three of the same item at the same rarity become one of the next.
- **Recommendation: A.** Every drop is worth something, bad luck is bounded, and it adds one currency, not a
  shop.

**5. Can you change gear during a campaign?**
- A. Freely between battles, on the map.
- B. Only at the start of a map: you commit to a set for the whole campaign.
- C. Freely, but Domain points on gear are locked in at the start of the map.
- **Recommendation: A.** New finds should go on at once. Domain points and the card pool are worked out at the
  start of each battle from what is worn, so no exploit follows from swapping.

Two smaller questions that can wait: whether the trinket becomes two slots (ring and amulet) once relics grow past
ten, and whether a second saved set ("loadout") is needed before a second character exists.

---

## 8. Build plan for Opus

### Data
```csharp
public enum GearSlot { Weapon, Armour, Helm, Gloves, Boots, Trinket }
public enum Rarity   { Worn, Tempered, Lordly, Ancient }

public class GearLine {            // one line of an item
    public string stat;            // "damage", "reach", "foes", "area", "life", "domain:Frost", "skill:spikes:count", ...
    public float[] value = new float[4];   // per rarity; 0 = the line is absent at that rarity
}
public class ItemDef {
    public string id, name; public GearSlot slot; public Domain? domain;
    public bool relic; public string source;       // "lord:pale1", "boss", "" for the general pool
    public string look;                            // look family id for its slot ("helm_B"); the survey maps it to parts
    public string weaponModel;                     // weapons only
    public string icon;
    public GearLine[] lines;
    public string signature; public float[] signatureValue = new float[4];   // relics only
}
public class ItemInstance { public string defId; public Rarity rarity; public bool isNew; }

public class GearSave {            // in the profile, NOT in the map's Campaign save: gear outlives a map
    public ItemInstance[] worn = new ItemInstance[6];
    public List<ItemInstance> stash = new();       // at most 12
    public int graveIron;
    public List<string> ledger = new();            // "defId:rarity" ever owned
}
// per map, in Campaign: List<string> lootClaimed  ("provinceId:warden", "provinceId:end"), and the rolled loot per province
```
- One table (`GearTable.cs`) holds all 40 definitions, like `SkillTracks.cs` holds the skills: a single source for
  the numbers the hit uses and the card shows.
- `Stats.cs` gains `Stats.Gear(stat)`, summed once when gear changes, and each existing formula adds it (for
  example `Damage => 1 + 0.04 x Iron + 0.10 x whetstone + Gear("damage")`). `Stats.Pt(domain)` adds gear points,
  capped at +8 in all.
- New hero stats: `FoesPerSwing` and `SwingReach` (section 4), read by the swing code in `Hero.cs`.
- `HeroRows` adds gear to each row's source text.
- Migration: `Campaign.loot` (placeholder names) and `Campaign.armoury` are dropped on load; a save that held
  either starts with one Worn piece per old entry, up to six.

### Contract for the UI lane (additive)
- `GameState.GearWorn`, `GearStash`, `GraveIron`, `Ledger`: lists of `GearView { id, name, slot, rarity, domain,
  icon, lines (StatRow: label, now, next), signature, isNew, better }`.
- `GameRequests.Equip(id)`, `TakeOff(slot)`, `Salvage(id)`, `Temper(id)`, `ChooseSpoil(index)`.
- `GameEvents.GearFound(view, midBattle)`, `SpoilsOffered(views, chooseOne)`.
- `ProvinceView.loot`: the lines for the map panel.

### Phases
1. **Data and stats, no art.** The table with the 12 example items; the save; the `Stats` hooks; the new swing
   stats; the `-gear` test hook. Shown through `FallbackUI` text only.
2. **Drops, faked.** Rolled province loot; the Warden's chest drops a piece; the result screen lists spoils as
   plain rows; equipping uses the two wired Knights sets for every item and a colour tint per rarity; Synty HUD
   icons stand in.
3. **The start cut and tier scaling,** behind `-oldstart`, tuned on the autotest matrix below. A before and after
   clip of map 1 battle 1 for the owner.
4. **Screens (UI lane):** the Armoury, the Spoils reveal, the Build Sheet strip, the map panel lines. VFX: the
   four rarity beams and the trinket ember.
5. **Looks:** split `HeroBody` into the five model slots; map the look families from `docs/gear_parts_survey.md`;
   the four finishes as colour maps; weapon models; a line-up sheet of every family in every finish for the
   owner.
6. **The full list:** all 40 items, the 10 relics and their sources, salvage and temper, the ledger, the drop
   odds panel. Icons after the owner's yes on the generation cost.

### What to fake first
- Looks: two Knights sets and a tint (phase 2) until the survey lands.
- Icons: Synty HUD kit glyphs by slot.
- Tiers: `-geartier N` sets the rarity odds and the enemy multiplier before the map boss and tier ladder (roadmap
  step 5) exist.
- Relic sources: every lord drops the Crown until lords have ids per tier.
- Temper and the ledger: left out until phase 6.

### Test hooks
- `-gear marshals_longsword:2,rimewatch_helm:1,...` wears a set (rarity 0 to 3). `-gearset bare|worn|tempered|lordly|ancient` wears a standard set.
- `-geartier N`, `-nogear`, `-oldstart`.
- Autotest report, new lines per battle: gear worn and its budget total; share of damage from gear lines; average
  foes hit per swing; time of the first swing that killed 3 or more; pieces found, by source and rarity.
- **Matrix for phase 3:** Cold Harrow (depth 1) and Marrowgate (depth 4), seeds 1 to 3, with bare / worn /
  tempered / lordly sets at tiers 1 to 3. Targets:
  - lowest health 25 to 50% when the set matches the tier (the round 17 target);
  - bare at tier 1 depth 1 is won on all three seeds;
  - bare at tier 2 is lost or under 15%, so gear matters.
- Loot rolls use the map seed and are saved, so reloading cannot reroll them ([[Loot Tables and Drop Rates]]).
- A pick-rate line per item in the telemetry planned for playtests: no item worn in more than about 70% of runs
  (the plan's rune rule, reused).

### Risks (inference)
- **The Ossuary build** may dominate; Marrow Reliquary's chance is the dial.
- **Bare map 1 may feel weak, not progressive.** The cut must come with the smaller early crowd, and the first
  helm must land in battle 1.
- **Thirty pieces a map may be too many** for "light" gear. The dial is the share of provinces whose Warden
  carries a chest.
- **Owned parts may not give four distinct looks per slot.** Finishes carry the difference; see section 5.

---

## Sources (all read or searched 2026-11-20)
- [Halls of Torment on Steam](https://store.steampowered.com/app/2218750/Halls_of_Torment/): 60 unique items, 240 higher rarity variants, items sent to the overworld, the Shrine of Torment.
- [Wikipedia: Halls of Torment](https://en.wikipedia.org/wiki/Halls_of_Torment): boss chests with a choice of 3, the well, gold upgrades.
- [Gamepressure: Item Stash in Halls of Torment](https://gamepressure.com/newsroom/item-stash-in-halls-of-torment-explained/z95aba): the Wellkeeper quest, the gold fee, the stash.
- [Prima Games: keeping items](https://primagames.com/gaming/how-to-keep-items-permanently-in-halls-of-torment) and [Agony Mode](https://primagames.com/gaming/halls-of-torment-what-is-agony-mode): search summaries only; the pages refused reading.
- [GamesRadar: Halls of Torment items tier list](https://gamesradar.com/halls-of-torment-items-tier-list): the seven slots, via a search summary.
- [Gamesfuze: Death Must Die loot guide](https://gamesfuze.com/guides/death-must-die-complete-loot-guide/): rarities, uniques, loot kept, stash and merchant.
- [Vampire Survivors wiki: Relic](https://vampire-survivors.fandom.com/wiki/Relic) and [Rogue Ranker: Arcanas](https://rogueranker.com/vampire-survivors-arcanas/): relics as permanent unlocks, Arcana picks per run (secondary).
- hallsoftorment.wiki.gg refused automated reading (HTTP 401).
