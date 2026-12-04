# Round 40 research: map card, battle 1, top HUD, field edges

Written 2026-11-28 by the Opus research agent for `docs/briefs/r40_owner_review.md` (notes 2, 3-6, 7, 10).
Web searches were run on 2026-11-28.

**How to read this:**
- **[S]** means a fetched source confirms the point.
- **[U]** means it is widely known about the game, but I could not confirm it from a fetched source. Check [U] items against a screenshot before building on them.
- `> Inference` marks my own reasoning.
- "Suggestion" marks a number I picked because no source gave one.

**Source access.** Several wikis blocked automated reading:
- Slay the Spire, Hades, Into the Breach and Vampire Survivors on Fandom (HTTP 402);
- the Halls of Torment wiki and the Against the Storm wiki (401/403);
- gameuidatabase.com (403).

So some facts come from search excerpts and guides. Each one is marked.

---

## 1. Map node previews (note 2: the province card)

### What the games do

**Slay the Spire (2017; StS2 2025)**
- [S] Each map node is one icon, with no numbers: Monster, Elite (skull), Shop, Rest, Treasure (chest), Event ("?"), Boss.
- [S] You can see the whole act's map from the start.
- [S] StS2 has a legend on the right of the map. Hovering a legend entry lights up every node of that type.
- [S] The optional hard fight (the Emerald Key elite) is shown only by a burning animation on its node. It has no text.
- Sources: sts2.untapped.gg map-choices guide (2025); slaythespire.wiki.gg/wiki/Keys; saschb2b.github.io game-mechanics StS map page (undated).

**Hades (2020) / Hades II (2024-25)**
- [S] Each door shows its reward as a symbol inside laurels. It shows the type of reward, not how good it is.
- [S] A skull under the symbol warns of a hard fight before the reward.
- [S] A god's coloured emblem means a boon from that god. Two emblems on one door mean a Trial of the Gods.
- [S] Hades II marks a mini-boss door with a small skull and the region boss with a red devil head.
- [S] Opt-in risk: the Erebus/Infernal Gates ask for a set Heat and a perfect clear. In return the reward is raised: a rarer boon, a double Pom, double obols or double health.
- [S] Pact of Punishment ranks are worded as short effect sentences, for example "your foes deal 20% more damage" (guide wording).
- Sources: gamepressure.com/hades/symbols-what-do-they-mean (c. 2020); gamepressure.com/hades-2/symbols-on-the-doors (2024); primagames Infernal Gates guide and GamesRadar Erebus guide (2020); rpgsite.net Pact guide (2020).

**Monster Train (2020)**
- [S] After each battle the track splits in two. Each route shows its stops before you choose. PC Gamer's example route offers a spell upgrade, a pyre heal and a card purge.
- [S] A reviewer said that seeing what each route gives makes the choice less random and more tactical.
- Exact icon names and wording: not found.
- Source: pcgamer.com Monster Train review (2020).

**Inscryption (2021)**
- [S] Nodes are icons only: skull = fight, "?" = random card, backpack = items, bonfire = stat boost. Big unique icons mark the bosses.
- Tooltip wording: not found.
- Source: primagames / pcinvasion beginner guides (2021).

**Into the Breach (2018)**
- [S] The rewards sit inside each region on the island map: a star for Reputation, a bolt for Grid Power, a core icon for Reactor Core.
- [S] Bonus objectives start with a verb and put the reward in brackets, for example "Protect the Coal Plant (1 Grid Power)" (guide phrasing).
- [S] Clearing every mission lets you choose 1 of: an item, a pilot, or +2 Power Grid.
- [S] Designer Justin Ma said the team would "sacrifice cool ideas for the sake of clarity every time". He also said animated tooltips worked far better than text.
- Sources: ludo.guide Into the Breach mission-select and missions pages; gamedeveloper.com interview (2018).

**Darkest Dungeon (2016)**
- [S] Before you pick a quest it shows four things:
  - the objective, starting with a verb ("Explore 90% of rooms", "Kill the Boss");
  - the length (Short/Medium/Long);
  - the difficulty, colour-coded (Apprentice green, Veteran orange, Champion red);
  - the rewards (gold, heirlooms, sometimes a trinket).
- The exact panel label: not found.
- Source: darkestdungeon.wiki.gg/wiki/Expedition.

**Total War: Warhammer III (2022)**
- [S] The province panel shows growth, income, Control and corruption.
- [S] Hovering a value breaks it down by source, for example which buildings make the money.
- Exact tooltip strings: not found.
- Sources: gamepressure WH3 provinces guide; sportskeeda (2022).

**Against the Storm (2023)**
- [S] On the world map, the farther a tile is from the capital, the harder it gets.
- [S] Accepting a negative modifier lets you choose 1 of 3 rewards.
- [S] Players complained that the Seal tooltip did not explain enough. A patch then "added information about Seal Fragments... to World Map tooltips".
- Sources: Eremite dev post (2023-05-18); Steam discussion; steamdb patch notes.

**Wildfrost (2023)**
- [S] Map events describe themselves in "choose 1 of N" phrases: "Choose 1 of 3 Companions", "1 of 3 Items or Clunkers", "Gives 40-80 gold".
- Source: wildfrostwiki.com/Map.

**Balatro (2024)**
- [S] Each blind shows its payout ($3 / $4 / $5).
- [S] A boss blind shows its name plus one effect line, for example The Hook "Discards 2 random cards per hand played."
- [S] The skip tag sits next to "Skip Blind", and hovering it shows a short sentence.
- Sources: balatrowiki.org Blinds_and_Antes and Tags.

**Not found:** any Supergiant or Mega Crit statement on how they designed door or map icons, and any GDC talk on roguelite map previews.

### Patterns

1. **Icon first, words second.** One icon per reward. A short phrase sits beside it, and the full detail is in a hover (StS, Hades, Into the Breach, Balatro).
2. **Rewards and threats are grouped apart.** Into the Breach and Darkest Dungeon show what you get separately from what you face. Hades pins the threat (a skull) onto the reward.
3. **Icon + number for currencies.** A star with a count, "$4", "Gives 40-80 gold".
4. **"1 of 3" is the standard way to phrase a choice** (Wildfrost, Against the Storm, the Into the Breach island bonus).
5. **Objectives start with a verb.** "Protect the Coal Plant", "Kill the Boss".
6. **An opt-in risk is a cost paired with a reward on the same line.** Erebus: higher Heat, better reward. Into the Breach: an optional objective, a bonus star.
7. **Clarity complaints get fixed with better tooltips** (Against the Storm), and clarity wins over cleverness (Into the Breach).

### Adapt for Gravemarch

**What the card does today** (`GMConquestClassicCard.cs`):
- It opens with the heading "IF YOU WIN".
- Each Domain has a row showing "+2 Hex", "Hex 1 → 3" and "N more for X".
- Then a line "Switches on now: X. …", or "Switches on now: nothing".
- Then a "LOOT HERE" block. Its lines come from `Campaign.LootLines`: "Warden's chest: Helm", "Vault: choose 1 of 3", "Champion: …", "Lord: …", "The boss: choose 1 of 3, …".
- Then "Levels: about N picks here".
- Then "THE BATTLE", skulls, army, event, the Domain toggles, the sigil and the "Risks" chips.

> Inference: it reads badly for three reasons. Three different headings each describe the same thing, the reward. Domain unlocks are written as switches. And the "you get" items and the "you face" items are mixed together.

**New card order.** Use the existing classic plates and frames throughout; no flat fills.

```
[kind icon]  Hold · Champion                    Danger 3 [pips]
             Enemy: the dead

REWARDS                                        ← existing Heading plate, caption "REWARDS"
[Hex icon]     +2 Hex                          Hex 1 → 3
               1 more for Marked Flesh         (dim; hover = threshold tip)
[status icon]  Unlocks Marked Flesh            (only when this win reaches a threshold)
[chest icon]   A helm, from the Warden's chest
[vault icon]   Pick 1 of 3 relics, from the vault

THE FIGHT                                      ← was "THE BATTLE"
[battle icon]  Hold: survive the horde, then the Warden.   (existing BattleLine)
[army icon]    Army: The Flood. Only Risen Soldiers, many of them.
[event icon]   Event: Runner Packs. Packs of Grave Runners.
[skull icon]   1 loss skull: one more Bone Captain at 2:00.

CARD DOMAINS THIS BATTLE (up to 3)              ← existing domain block
RISKS (optional)  [No Shrine  +50% Grave-iron] [Two Captains  +50% Grave-iron]
```

**Exact replacement lines**

| Now | Replace with | Hover title / body |
|---|---|---|
| Heading "If you win" | Heading **"Rewards"** | "Rewards" / "What you take when you win this battle. Domain points are rolled per province, so some pay more." |
| "Switches on now: **X**. line" | **"Unlocks X"** (icon: the Domain's status icon; X in the Domain colour). Show the effect line in the hover, not on the card. | "X · Hex 3" / "Win here and X turns on. *line*" |
| "Switches on now: nothing" | **Remove the row.** The "N more for X" line under the Domain row already says what is next. | — |
| Block caption "LOOT HERE" (`GMUIBuilderBattle.cs` line 758) | **No caption.** The loot rows become reward rows under "Rewards", each with its own icon. If a caption must stay, use "GEAR". | per row, see below |
| Hover title "Loot here" (`GMConquestClassicCard.cs` line 225) | the row's own noun, e.g. "Warden's chest" | — |
| "Warden's chest: Helm" | **"A helm, from the Warden's chest"** (slot name in lower case, "an" before a vowel) | "Warden's chest" / "Kill the Warden and his chest drops a helm." |
| "Vault: choose 1 of 3" | **"Pick 1 of 3 relics, from the vault"** | "The vault" / "Win and the vault opens. You see 3 relics and keep one." |
| "Champion: X" | **"X, from the Champion"** | "X" / "Kill the Champion and take X." |
| "Champion: a Hex piece and Grave-iron" | **"A Hex piece and Grave-iron, from the Champion"** | — |
| "Lord: X" | **"X, from the Lord"** | "X" / "Win the duel and take X." |
| "The boss: choose 1 of 3, and X" | **"Pick 1 of 3 relics, and X, from the Regent"** | — |
| "Levels: about N picks here" | **Remove** (note 1) | — |
| Heading "The battle" | **"The fight"** | unchanged |
| "Skulls: none" | **Remove the row** | — |
| "Skulls: 2. One more …" | **"2 loss skulls: one more Bone Captain at 2:00 and 2 more elites at 5:15."** | see note 8 below |
| Tag hover "Win: … Switches on: …" (`GMMapWords.Tag`) | "Win: +2 Hex (Hex 1 → 3). Unlocks Marked Flesh." When nothing unlocks, drop the second sentence. | — |
| `GMMapWords.Reward` "Switches on: X" | **"Unlocks X: line"** | — |
| Risk chip "No Shrine" | **"No Shrine · +50% Grave-iron"**. The hover keeps the risk line and adds: "Each risk you take adds +50% Grave-iron from this battle." | — |

Note 8, the skull tooltip. Today the title is `SkullCount` ("1 skull"). Change the title to **"Loss skull"** (1) or **"2 loss skulls"** (2). Body: "You lost next door at {lost}. Because of it, one more {Captain} rises here at {time}. The skull stays until you take this province. Two at most."

**Rules for the coder**

- **Every reward row gets an icon from the owned Synty INTERFACE sprites.** Already in use: `ICON_DarkFantasy_Map_Treasure_01_Clean` for chest and vault, and the Domain icons and `ICON_DarkFantasy_Status_*` for unlocks.
- **Each reward is one line: a noun phrase, then where it comes from.** No colons in the card text, except the "Army:" and "Event:" labels.
- **Text fits its frame at 1920x1080 and 1280x720.**
  - The Domain chips overflow because each label gets `chip.rect.width - 112` px at full size. Turn autosize on with a minimum of 70% of the max.
  - If the label still doesn't fit at 1280x720, drop to two chips per row. Suggestion: three per row at 1920 and two per row below 1600 px wide.
- **One heading per group:** "Rewards", "The fight", "Card Domains this battle", "Risks". Hover explains the rest, as in StS and Balatro.

> Inference: Hades shows the reward type and hides the quality. Our card should show both the type and the amount (+2 Hex). The owner wants plain words, and our points are a currency, which Into the Breach and Balatro also show as icon + number.

**Note 9, found while reading.** "Next group" is the Tab key hint in the map tooltip footer (`GMConquestUI.cs` line 254). Tab jumps to the next group of tooltips. On controller the same slot reads "Close".
- Rename it to **"Tab  Next section"**, or remove the hint if keyboard group-jumping is not a feature the owner wants.

---

## 2. The first minute of a horde game (notes 3-6)

### What the games do

**Vampire Survivors: Mad Forest** (vampire.survivors.wiki, fetched 2026-11-28; the wiki doesn't say which game version)
- [S] Whip at level 1: 10 damage, 1.35 s cooldown.
- [S] Enemy HP: Little bat 1, Red-eyed bats 5, Zombie 10. So every enemy in minutes 0-2 dies in **1 hit**.
- [S] Minimum enemies alive: 15 from 0:00, 30 from 1:00, 50 from 2:00.
- [S] Spawn tick: every 1.0 s, then every 0.5 s at 2:00. A bat swarm is guaranteed at 2:00.
- [S] Enemies spawn just off-screen on all four sides. Map events, such as the bat swarm, cross the screen in a line.
- [S] Level 2 needs 5 XP, level 3 needs 20 and level 4 needs 45, at 1 XP per basic kill. So the first level-up comes after **5 kills**.

**Brotato** (brotato.wiki.spellsandguns.com, fetched 2026-11-28)
- [S] Wave 1 lasts 20 s.
- [S] The wave-1 enemy (Baby Alien) has 3 HP. Starting weapons hit for 8-12, so it dies in **1 hit**.
- [S] Enemy cap: 100.
- [S] Level 2 needs 16 XP.
- Wave-1 enemy count and group size: not found.

**Hades** (hades.wiki.gg Stygian Blade)
- [S] The blade combo hits for 20 / 25 / 30, so early enemies take several hits.
- Tartarus enemy HP: not found.

**No numbers found for:** Halls of Torment, Death Must Die, Soulstone Survivors, Diablo IV, Path of Exile 1 and 2, Bounty of One, Vampire Hunters, Spell Disk.
- [S] Reviewers say the early waves rarely overwhelm you: twinfinite on Soulstone (2022), gamesasylum on Halls of Torment (2025).

### Patterns

- **[S] Survivor-likes give 1 hit per basic enemy at the start** (VS, Brotato). The danger comes from how many enemies there are, not how tough each one is.
- **[S] VS keeps at least 15 alive from second 0 and doubles the count by minute 2.**
- **[S] Melee action games (Hades) take several hits per enemy.**

> Inference: the owner asks for several hits per enemy at level 1, and for enemies one or two at a time. That is the Hades or ARPG model, not the Vampire Survivors model. Fine for a third-person melee hero. But it means far fewer bodies than VS, because each body costs about 3 swings. Level-ups then show up as fewer hits per kill (3 swings, then 2), which is what note 6 asks for.

### What battle 1 does today (read from code)

**Hero hits** (`Hero.BaseDamage` and `Weapons.Sword`). Base 20 × (1 + 0.07 × (level − 1)) × 1.08 (Marshal bonus):

| Move | Level 1 | Level 10 (×1.63) |
|---|---|---|
| Sword light | 21.6 | 35.2 |
| Finisher (×1.6) | 34.6 | 56.4 |
| Heavy (×2.4) | 51.8 | 84.5 |
| Marshal's Cleave (power 2.6) | ~56 | — |

- Crit chance is 20% (10% base + 10% sword) at ×1.5.

**Risen Soldier:** 40 HP × `ThreatHealth(0, t)` = 40 at the start, rising to 80 at 6:00 (×(1 + t^1.5)).
- So at level 1: 2 lights, 2 finishers, or 1 heavy or Cleave.
- By about level 5, light + light, finisher, heavy and Cleave all kill in 1 or 2 hits.

> Inference: the "one-shot" feel comes from the finisher, the heavy and Cleave killing in one hit, plus 2-3 foes per swing. I could not run the game. Confirm with the autotest's `Hero.TypeDamage` log.

**Opening wanderers** (`BattleOpening.OpeningBegin`):
- 2 groups of 3, each 25-35 m from the hero, one on each side (left and right of the hero).
- Each roams within 6 m of its home.
- They wake when the hero comes within 12 m (or 18 m in front of them), or at 30 s.

**The battle camera** (`CameraRig`): pitch 50°, FOV 40°, distance 16-22 m. At 16:9 the ground in view reaches:

| Camera distance | Ahead of the hero | Behind | Each side at the hero | Each side at the far edge |
|---|---|---|---|---|
| 16 m | ~11 m | ~6 m | ~10 m | ~16 m |
| 22 m | ~15 m | ~8 m | ~14 m | ~22 m |

My own trigonometry from those numbers. So wanderers 25-35 m out to the sides are **off screen**, which matches note 3.

**Arrivals** (`ActsDirectorFrame`, battle 1 is `TwoSides`):
- Groups of **5-8** rise 14-25 m away, alternating world-left and world-right. Matches note 5.
- Peak alive is 50 (`BattlePlan.For`). `TargetAlive` gives 8 alive at 0 s, 10 at 30 s, 20 at 90 s, 35 at 200 s, 50 at 300 s.
- Battle 1 has a Captain at 2:00, a shrine at 1:45, a surge at 4:00 and the Reaping.

### Adapt for Gravemarch: battle 1 numbers

No source gives these numbers for a several-hits game. They are suggestions.

**Risen Soldier HP in battle 1: ×1.75, so 70 at the start.** Level 1:
- light + light + finisher = 77.8, so **one full 3-swing combo**;
- 2 heavies;
- 2 Cleaves.

At level 10, light + light = 70.4, so **2 swings**. This is the level-up payoff the owner asked for.
- Captain, Warden, Behemoth: no change. They already take many hits (520 HP and up).
- Apply the ×1.75 to the horde kinds in battle 1 only: `Number == 1`, on the HpMul of `kHorde`.

> Inference: battle 2 already needs 2 hits from a level-13 hero. Its soldiers have 40 × 1.225 = 49 HP and a level-13 light hits for 39.7. So the curve does not break and battle 2 keeps its step 7 numbers. Battle 1 at 3 swings, then 2 by its end, then battle 2 at 2, is a smooth line.

**Arrival schedule for battle 1.** (Superseded by section 5: the owner rejected arrivals sent at the player.) Replace `SpawnGroup(5-8)` with a trickle when `TwoSides` is on.

| Time | How they come | Group size | Directions (from the start camera's forward) | Target alive |
|---|---|---|---|---|
| 0:00-0:30 | the 4 wanderers only | 2 pairs | ahead-left and ahead-right, in view | 4 |
| 0:30-1:00 | one arrival every 4-6 s | 1 (70%) or 2 | front arc ±70° | 4-6 |
| 1:00-2:00 | one arrival every 3-4 s | 1-2, a 3 now and then | front and sides, ±110° | 6-12 |
| 2:00 | the Captain, plus 2 escorts | — | front arc | — |
| 2:00-4:00 | one arrival every 2-3 s | 2-3 | ±140°, never straight behind | 12-20 |
| 4:00 surge | one announced side | 6-8 | the announced side | — |
| 4:00-6:00 | as 2:00-4:00, the rear opens | 2-3 | all round | 20-28 |

- **Peak alive in battle 1: 28** (was 50). With `TargetAlive`'s share curve and Peak 28 that gives about 4 at 0 s, 6 at 30 s, 11 at 90 s, 20 at 200 s and 28 at 300 s, which matches the table. So only change `peak` for `n == 1` from 50 to 28, and keep the curve.
- **Where arrivals rise:** 14-20 m from the hero, just past the side edges of the view or at a visible grave 14 m or more away (the existing source rule). Not behind the hero before 4:00.
- **Battle 2:**
  - keep the step 7 numbers;
  - trickle groups of 2-4 for its first 60 s, from the front and sides;
  - then the normal director.

**Wanderers in view (note 3)**
- 2 pairs instead of 2 trios.
- Homes are 8-11 m ahead of the hero and up to 7 m to each side, inside the 16 m camera's view.
- Each pair walks a patrol path 6-10 m long across the view, left to right or right to left, at 0.6× speed. Short look-around pauses at the ends (the existing `PauseLook`).
- Today's sight check would wake them at once, because it fires at 12 m all round. For battle 1, wake them at 6 m all round or 9 m inside their 60° front cone, or at **20 s** (was 30 s).
- When they wake, they come at the hero as two pairs, a few seconds apart. Do not spawn a group the moment they wake.

**XP (the owner accepted 9-10 level-ups).** Fewer and tougher bodies means fewer kills.
- Measure battle 1's kills with the autotest before and after the change.
- Raise the Risen Soldier's XP in battle 1 by the same ratio (old kills ÷ new kills), rounded.
- A near-miss is fine. No top-up rule.

---

## 3. The top battle HUD (note 7)

### What the games do

- **Vampire Survivors.** [U] A thin XP bar runs the full width of the very top edge, with the level at its right end. Timer centred below it, kills and gold top-right. No frames. No source for the layout was found.
- **Brotato.** [S] XP and materials sit in the top-left corner (wiki, Materials). [S] The wave timer counts down. [U] Wave number and countdown are centred at the top, with no frame.
- **Hades.** [S] Players describe "a big bar on the top of the screen" for bosses (Steam). [S] The boss name sits prominently over that bar (gamepressure). [S] In Hades II, three bosses share one top bar. [S, third-party] A UX analysis calls the HUD peripheral and non-intrusive.
- **Diablo IV (2023).** [S] Time and World Tier sit top-right (gamepressure interface guide). [S] HUD layouts can be "Centered" or "Left Corner" (destructoid). [S] Players asked to hide the big top enemy bars except for bosses, and for "simple toggle HUD options" (Blizzard forums, 2023). [S] The UI team framed UI as showing the player the inputs they need (Blizzard quarterly update, Feb 2020).
- **Path of Exile 2.** [S] Early Access feedback (2026-02-16) says the top boss bar is "too thick" and covers cues. It asks for a corner placement and a toggle for local objectives (pathofexile.com forum).
- **Last Epoch.** [S] Its boss bars sit on ornate frames: a horned-skull device on the 0.8.2 boss bar (2021, devtrackers). [S] Players asked for the boss bar to stay on screen while the boss lives (Last Epoch forum).
- **V Rising.** [S] A small round day/night clock sits by the minimap, and night hours turn red before a Blood Moon. Not a top band (ginx.tv; vrising fandom).
- **Halls of Torment, Death Must Die, Soulstone:** layout not found.
- [S, weak] A student usability study found 75% of testers preferred a top HUD for being glanceable (SFU IAT339, 2023).

### Patterns

1. **The top centre is for a boss bar,** shown only while a boss lives (Hades, D4, PoE2, Last Epoch).
2. **Survivor-likes put a few numbers and a thin XP bar at the top.** ARPGs frame their boss bars with ornate art.
3. **Players' biggest complaint is size and clutter:** "too thick", or covering the fight. They ask for less.

### What exists today

- **Top-left:** the "Province" block (`GMUIBuilderBattle.BuildProvinceBlock`), with:
  - a 930×270 plate (at 3840×2160) using `Box_Small_Parchment_01`, tinted dark violet `#1C1440F2`. It reads as a flat band;
  - the province name at 130 pt;
  - time and kills (Holds hide the clock);
  - under it, the objective plate with its bar, pips and road.
- **Top centre:** the boss bar (`HUD_DarkFantasy_Event_BossBar_02`), 1400×40 × 1.15.
- **Bottom belt:** health, XP and level. So the top doesn't need to repeat them.

### Adapt for Gravemarch

**Top-left: one small framed goal plate.** It replaces the province band.
- **Art.** Use the owned `HUD_DarkFantasy_Event_QuestCurrent_01` (or `_02`) prefab frame in `InterfaceDarkFantasyHUD/Prefabs/Events/`. If its frame doesn't fit, use the objective plate's own sprites (`Objective_Active_01_*`) on a textured Synty plate in its natural colour, not tinted to a flat fill.
- **Size.** Suggestion: at most 760×150 at 3840×2160 (about 380×75 at 1080p). That is under half today's plate area.
- **Line 1, small caps, gold, 44 pt:** the province name and the step, e.g. "COLD WARROW · THE FIRST DARK". Use the act/sky step name the battle already has; no timer.
- **Line 2, parchment, 40 pt:** the current goal as a verb phrase (pattern from Into the Breach and Darkest Dungeon):
  - "Hold the field";
  - "Kill the Bone Captain";
  - "Break the shrine";
  - "Survive the surge";
  - "Defeat the Warden";
  - "Duel the Lord".
  - Show progress where the goal has one: the existing pips or the thin bar, e.g. 3 shrine pips.
- **Kills:** move them off the top, to the end-of-battle screen. If they stay, use one small icon + number at 40 pt on the right end of line 1.

**Top centre, only when needed**
- **Boss bar:** keep it, but show it only while a Captain, Warden, Lord or the Regent lives.
  - Its name text is the enemy name.
  - Scale it so it is at most 1100 px wide at 3840 (about 29% of the screen; today it is 1610). Players' main complaint about boss bars is thickness.
- **Warnings** ("A Bone Captain rises", "Surge from the east") use the existing Banner. Suggestion: 3 s, then gone. Add a small direction arrow at the screen edge for the surge side.

**Do not show at the top:** a Hold timer (step 7 rule), level and XP (already in the belt), or long sentences.

---

## 4. Battle edges (note 10)

### What the games do

- **Path of Exile.** [S] The level generator marks everything outside the outer wall as unwalkable. Areas are built from tiles like "3D puzzle pieces". So the art carries on past the walkable ground, and only the nav flag ends (GGG staff posts; devtrackers, c. 2016-17).
- **Diablo III.** [S] A painterly world built around its fixed camera, using contrast and baked light to read depth (GDC 2012, "The Art of Diablo III"). The edge method itself: not found. [U] Many maps drop off cliffs into black voids.
- **Diablo IV.** [S] Blizzard calls the look "invitingly dark", with true black on HDR and many shadow-casting lights (news.blizzard.com graphics article, 2023). The GDC 2024 open-world art talk page was blocked. Edge method: not found.
- **Hades.** [S] The rooms are hand-painted 2D art. They are blocked out first, then painted (Steam staff post; RPS 2022). [U] Platforms float over a painted dark void.
- **V Rising, Halls of Torment, Last Epoch, Torchlight:** not found.

**General techniques**
- [S] Fog plus particle clouds soften map edges on small maps (gamedev.net tactics dev).
- [S] Keep places the player can't reach dark, or block them physically (Unreal forum).
- [S] A steep radial falloff fades only the very edge of the view (gamedev.net "Fade away").
- [S] Cover the edge with mountains or props and fog the distance (Roblox devforum).
- [S] URP's built-in fog doesn't touch the sky. Match the skybox or camera background colour to the fog colour, add a fog-coloured gradient ring, or use a full-screen fog pass (Unity discussions, 2020-21; github.com/unitycoder/urpfog).
- [S] Cinemachine Confiner 2D/3D keeps the camera's view inside a bounding volume (Unity Cinemachine 3.1 docs).
- Synty-specific method: not found.

### Patterns

1. The walkable area ends in navigation, not in art.
2. Dressing runs on past the walk edge.
3. Fog or darkness, in the same colour as the background, hides the last edge.
4. The camera is clamped so the frame never reaches past the dressing.

### Why our fields show flat colour (inference from the camera numbers)

**The plain edge.** The battle camera looks down at 50° with a 40° FOV, so its top edge points 30° below the horizon. It never sees the sky; everything at the top of the frame is ground.
- At the 22 m distance the camera sits about 17 m up.
- The far corners of the view reach about 27 m from the hero (15 ahead, 22 to the side).
- So when the hero stands at the walk edge (`fieldRadius` 33 m), the ground must carry on at least **about 27 m past the walk edge**. Anything less shows the camera's background colour. That is the "one solid colour".

**Tall props.** A prop of height h at horizontal distance X from the camera hides the ground behind it, out to X × H ÷ (H − h), where H is the camera height (~17 m at 22 m distance, ~12 m at 16 m).
- Example: a 12 m Pale Keep tower 25 m from the camera "looks at" ground about 85 m away. If the ground ends sooner, the tower's top shows against flat colour.
- Matches note 10.

### Adapt for Gravemarch

**1. Ground skirt.** Under every field, add a large ground mesh. Suggestion: a disc of radius 150 m around the field centre, in the field's own Synty ground material, at the field's base height minus 0.05 m.
- Past the walk edge, it gets a dressing band at least 30 m wide, made from owned POLYGON art (rocks, dead trees, ruins, graves, cliffs).
- Everything in the band is marked unwalkable, like PoE.

**2. Fog that ends in the background colour.**
- Set the camera background (solid colour) and `RenderSettings.fogColor` to the same dark tone.
- Use linear fog. Suggestion: fog starts about 38 m from the camera and is complete about 85 m from the camera. The farthest ground in play at the 22 m distance is ~34 m from the camera, so fog never covers the fight.
- `BattleSky` already drives fog colour by the sky step, so set the camera background from the same value every frame.

**3. Darkness falloff at the edge.** A soft radial darkening over the skirt beyond the dressing band (vertex colour, a decal, or a darker skirt material), so the world fades into dark rather than ending.

> Inference: this suits the dark-fantasy tone. Diablo IV calls itself "invitingly dark". It also beats a hard cliff on fields that aren't on a plateau.

**4. Tall props.**
- Inside 35 m of the field centre, keep anything taller than 8 m (Pale Keep towers, spires) on the side of the field **away from** where the camera looks. The camera looks along the hero's facing, which follows the hero.
- Or put them at least 15 m inside the walk edge, so the ground behind them is the skirt and dressing.
- Never put a tall prop on the outer rim with nothing behind it.
- Pale Keep first: measure each tower's height and position, then move it or extend the skirt behind it until the ray rule above is met.

**5. Cliffs where a field is a plateau.** Ring the walk edge with owned POLYGON cliff pieces dropping at least 10 m into the fog colour. Put a dark plane at the cliff base, so the drop reads as an abyss (the D3/Hades look).

**6. Camera clamp (optional).** If a field can't carry a 30 m dressing band on one side, clamp the camera rig's look-at point so the view footprint stays inside the dressed ring. Cinemachine Confiner 3D, or a simple clamp of the target position in `CameraRig`.

**Check.** For each field, take player-build shots with the hero at 8 points on the walk edge, at the 22 m camera distance, at 1920×1080. No flat colour and no prop top against the background.

---

## 5. How action RPGs fill a level and aggro enemies (added after the owner's "let the player agro them")

The owner rejected arrivals sent at the player. **This section replaces the "Arrival schedule for battle 1" table in section 2.** The rest of section 2 stays: the HP ×1.75, the wanderers in view and the XP ratio.

Searched 2026-11-28.

**Source access.** poewiki.net blocked the fetcher, and the Fandom wikis returned HTTP 402. Hard numbers are rare. Only Diablo II has datamined ones.
- **[S]** a fetched source confirms it;
- **[P]** a player report only (forum or Steam), not confirmed by the developer;
- **not found** means just that.

### What the games do

**Diablo II / Resurrected** (1.10-era data-file guides, undated, about 2003-2010)
- **Packs are pre-placed per map tile.** [S] `levels.txt MonDen` is the chance, in 100000ths, that a pack spawns on a tile. The maximum is 10% from v1.10. `MonUMin/MonUMax` set how many unique and champion packs a level gets (d2mods.info Levels.txt guide, kb a=232; OpenDiablo2 levels.go).
- **Pack size is per monster type.** [S] `monstats.txt MinGrp/MaxGrp` is the base monsters per pack. `PartyMin/PartyMax` is minions per unit. `sparsePopulate` is the chance a spawn roll succeeds (d2mods.info MonStats guide, kb a=360).
- **Champions and uniques** [S] (Blizzard's Arreat Summit, about 2000-01, classic.battle.net/diablo2exp/monsters/bonus.shtml):
  - champions come in groups of 2-4;
  - a unique comes with 3-6 minions;
  - an elite pack is 20% champions, 80% unique.
- **Aggro.** [S] `aidist` is "the distance in cells at which the AI activates". Most AIs use a hardcoded 35 (d2mods MonStats guide). A conversion from cells to metres: not found.
- **Soft leash.** [S] On the higher difficulties, monsters regenerate fast when you stop attacking them (Arreat Summit basics page).
- **Not found:** line of sight, pack alert, respawn.

**Diablo III (2012-)**
- [S] Champions are packs of 3-6. Rares are a yellow leader with silver-named minions, and the Horde affix adds more minions (BlizzardWatch, 2015).
- **Not found:** aggro radius and leash.

**Diablo IV (2023-)**
- [S] Density is tuned by patch:
  - elite density was standardised across dungeons (June 2023 hotfixes, gamingbolt);
  - density was raised in Nightmare Dungeons and Helltide (patch 1.1.1, Aug 2023, maxroll / PC Gamer).
- [S] Patch 1.1.0 fixed "enemies keep respawning" in one dungeon (windowscentral, 2023). That suggests dungeons are not meant to refill, but it is a bug fix, not a stated rule.
- **Not found:** aggro radius and leash numbers.

**Path of Exile 1 and 2**
- **Pack makeup by rarity.** [S] Normal monsters come in large packs and magic monsters in smaller ones. Rares lead packs, and their pack members are "minions" (poe2db.tw/us/Pack, 2025-26).
- [S] Density is a percentage knob, "Pack Size" (+2% to +50% from map mods).
- [S] GGG retunes pack makeup in patches, for example "less ranged monsters" in 0.2.0e (2025, via poe-vault).
- **Aggro.** [P] Aggro starts about at the screen edge, and "as soon as a monster is on screen it's already aggro" (pathofexile.com forum, about 2024).
- **Refill.** [S] An area instance lasts about 8 minutes (two or fewer exits) or 15 minutes after you leave, then it resets (pathofexile.com forum 518788; 3667557, 2024).
- **Base pack count, leash and pack alert:** not found.

**Last Epoch**
- [S] Patch 0.9.2 (2022) made spawners "more compact" so groups spawn closer together.
- [S] Harbingers of Ruin (2025) enforced "more swarming and rare enemies" so echoes never feel empty (forum.lastepoch.com patch notes).
- [S] A 2022 dev reply says a scene resetting when you leave it is intentional (forum.lastepoch.com 18233).
- [P] Players complain about off-screen ranged aggro (forum, 2021).
- **Not found:** an aggro number.

**Grim Dawn**
- [S] Designers place "proxies" on the map. Each one draws monsters from a pool with weights and limits (Crate modding forum threads, about 2017).
- [S] There are hundreds of hand-placed Hero monsters, marked with a star (grimdawn.com guide).
- [P] Monsters respawn only when you quit to the menu and reload (Crate forum, 2017; GOG).
- **Not found:** an aggro number.

**Torchlight II**
- [P] Monster placement is generated together with the map, and monsters pop in only close to the player (Steam threads).
- **Not found:** numbers.

**V Rising (2022; 1.0 in 2024)**
- [P] A camp respawns whole, on a timer (Steam).
- [P] Bosses respawn after about 15 minutes, varying by boss (raiderking guide).
- [P] Bosses leash and reset to full HP if pulled too far.
- **Not found:** the leash distance.

**Hades (2020)**
- [S] Rooms are wave fights, and the doors open when every wave is dead.
- [S] Designer Ed Gorinstein (2020 thread) says spawn points are placed by hand per enemy type, with fallbacks so anything can spawn anywhere. Rooms escalate wave by wave.
- [S, secondary] Visible spawn rings warn where enemies will appear (Medium analysis).
- **Not found:** wave counts and the next-wave threshold.

### Patterns

1. **ARPG levels are filled before you arrive, with packs sitting at fixed spots.** You walk into them. They are not sent at you (D2 tiles, Grim Dawn proxies, PoE packs, LE spawners).
2. **Pack size.** Elite packs are 2-4 (D2 champions) or 3-6 (D3); a leader gets 3-6 minions (D2). Normal pack counts were not found. PoE and LE tune density as a percentage, not a count.
3. **Aggro range.** Players report it at about the edge of the screen. Monsters that aggro from off screen are a repeated complaint (PoE, LE). D2's only number is 35 cells (no metre conversion).
4. **Leash is soft.** D2 regenerates monsters you stop attacking. V Rising bosses reset to full HP if pulled too far. No distances found.
5. **Refill.** Levels mostly do not refill while you are in them: D4, Grim Dawn, and PoE/LE until the area resets. Timed refill exists in open worlds (V Rising camps). Hades refills by waves, with a visible tell.
6. **Not found in any primary source:** line of sight, and whether hitting one monster alerts its pack.

### Adapt for Gravemarch battle 1

Everything below is a suggestion and inference. No source gives these numbers for our camera.

The start camera sees about 11 m ahead and 10 m to each side at the 16 m distance (section 2). The battle field is about 33 m in radius (`Battle.fieldRadius`), so about 3,400 m² if round.

**1. Pre-placed packs, no director arrivals in battle 1.**
- At the start, place **12 packs, 20 bodies in all**, spread over the walkable field.
- Packs are 1 or 2 bodies: 8 singles and pairs at about 60/40, plus 2-3 packs of 2-3 farther from the start.
- Each pack has a home at least 9 m from every other pack.
- **The nearest two packs are the in-view wanderers from section 2** (8-11 m ahead, within 7 m to each side).
- Density: about 1 body per 170 m². The 16 m camera's ground view is about 340 m², so about 2 bodies are in view at any time, and a new pack comes into view every few steps.

**2. Idle and patrol.**
- Each pack does one of two things (the existing `WanderStep` and `PauseLook`):
  - stands at home and looks around (2-4 s pauses);
  - or walks a 6-10 m patrol path and back at 0.6× speed.
- About half the packs patrol, so the field moves.
- Packs never leave a 12 m circle around home while idle.

**3. Aggro range, kept inside the view.**
- A pack wakes when the hero is within **8 m all round, or 10 m inside its 60° front cone.** It also needs a clear line of sight: one ray from chest height to the hero, blocked by walls and large props.
- Both ranges sit inside the 11 m ahead / 10 m side view. So every pack wakes on screen, never from off screen (the main player complaint in PoE and LE).
- Also wake on a hit, and on a ranged skill hit from any distance.

**4. Pack alert.**
- When one member wakes, its own pack wakes after the existing 0.5 s startle relay.
- Packs nearby do **not** wake, unless they are within 5 m of the fight, which happens rarely because homes are 9 m apart.
- That lets the player take them one or two at a time.

**5. Leash.**
- An awake enemy chases until it is **20 m from its home**, or until the hero has been out of its sight for 6 s.
- It then walks home and regains 50% of its missing HP. This is the soft leash, after D2's regeneration.
- Captains and the Warden never leash.

**6. Refill (keeps the 9-10 level-ups).**
- Every **10 s**, if fewer than **14 placed bodies** are alive and idle, raise one new pack at a grave or bone pile. The pack is:
  - 1-2 bodies before 2:00;
  - 2-3 from 2:00;
  - 3-4 from 4:00.
- The grave must be **at least 22 m from the hero and off screen**, using the existing `OffScreenPoint` and source checks. The new pack then idles at that grave like the others. It is never sent at the hero.
- Cap: at most 28 placed bodies alive, the same peak as section 2.

**7. The set pieces become placed too.**
- **The Captain (2:00)** rises at a visible spot 15-19 m away with a 2-body guard, announced by the existing banner, and waits there to be engaged.
- **The 4:00 surge** is the one event that comes at the player. Keep it, announced with a side arrow, 6-8 bodies, as the climax. Or, if the owner wants none at all, turn it into "the graves wake": every idle pack within 25 m wakes at once.
- Owner's call; I recommend keeping one announced surge.

**8. Check in the player build.**
- Pacing: log battle 1's kills and level-ups, and the time between packs met.
- If the gap between fights is over 8 s for more than a third of the battle, raise the pack count. Suggestion: 12 → 15 packs.

---

## Sources

**Map previews**
- sts2.untapped.gg (StS2 map guide, 2025)
- slaythespire.wiki.gg/wiki/Keys
- gamepressure.com/hades/symbols-what-do-they-mean (c. 2020)
- gamepressure.com/hades-2/symbols-on-the-doors (2024)
- primagames Hades Infernal Gates (2020)
- gamesradar Hades Erebus (2020)
- rpgsite.net Hades Pact (2020)
- pcgamer.com Monster Train review (2020)
- ludo.guide/guide/into-the-breach/mission-select
- gamedeveloper.com Into the Breach interview (2018)
- darkestdungeon.wiki.gg/wiki/Expedition
- gamepressure Total War: Warhammer III provinces (2022)
- Against the Storm Eremite dev post (2023-05-18) and steamdb patch notes
- wildfrostwiki.com/Map
- balatrowiki.org/w/Blinds_and_Antes and Tags

**Horde start**
- vampire.survivors.wiki/w/Mad_Forest, /Whip, /Pipeestrello, /Zombie, /Level_up (fetched 2026-11-28)
- brotato.wiki.spellsandguns.com/Waves, /Enemies, /Weapons, /Experience (fetched 2026-11-28)
- hades.wiki.gg/wiki/Stygian_Blade
- twinfinite.net Soulstone Survivors (2022)
- gamesasylum.com Halls of Torment review (2025)

**HUD**
- brotato.wiki.spellsandguns.com/Materials
- steamcommunity.com/app/1145360 discussions (Hades boss bar)
- gamepressure.com/diablo-iv/interface (2023)
- destructoid.com Diablo 4 HUD
- us.forums.blizzard.com/en/d4/t/…/13290 (2023)
- news.blizzard.com Diablo IV quarterly update (Feb 2020)
- pathofexile.com/forum/view-thread/3912257 (2026)
- devtrackers.gg Last Epoch UI (2021)
- ginx.tv V Rising Blood Moon
- sfu.ca IAT339 rift-game study (2023)

**Edges**
- pathofexile.com/forum/view-thread/1833323
- devtrackers.gg Dan_GGG level generation
- gdcvault.com/play/1015306 (The Art of Diablo III, 2012)
- news.blizzard.com Diablo IV graphics (2023)
- steamcommunity Hades art staff post
- Rock Paper Shotgun Hades Blocktober (2022)
- discussions.unity.com/t/…/780400 (URP fog and horizon)
- github.com/unitycoder/urpfog
- docs.unity3d.com Cinemachine 3.1 Confiner2D/3D
- devforum.roblox.com/t/…/1323352
- forums.unrealengine.com/t/…/290155
