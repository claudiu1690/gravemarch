# Round 21 brief: a reason to explore, and what happens after level 13

Design brief only (Fable, 2026-11-21). Nothing here is built. Opus agents implement after the owner decides.

Answers the owner's review of the round 20 build (2026-11-21):

1. "there's no reason to explore the map because the mobs will spawn near you every time... investigate the other games"
2. "most of the maps will finish by the time i reach level 13.. what are we going to do about this?"

It also has to hold two earlier notes: "all the fun in 5 minutes, no need to run other maps... in halls of torment
this was progressive" and "after 4 minutes I started to look at the timer" (the reason battles are 6 minutes).

Web research was done on 2026-11-21. Every number carries its source. My own reasoning is marked **Inference**.
Three pages refused automated reading again (Halls of Torment wiki 401, Vampire Survivors wiki 402, Pro Game Guides
403), so some facts below come from search summaries of those pages and are marked "(summary)".

**Short version**

- None of the six reference games gives a reason to explore through its spawn rule. They all put **fixed things of
  value on the map and point at them**. Gravemarch has no fixed thing of value: even the shrine appears relative to
  the hero.
- Level 13 in 6 minutes is the genre's normal speed (about 2 levels a minute). The battle is short and the level
  resets, so the number looks small. Changing the XP formula alone buys about half a level.
- Recommended: put places on the field (round 21), make the march roads a push down the road (round 22), let the
  places pay XP so a player who works the map ends near level 16-18, and let finished skills come back stronger in
  the next battle of the same map ("Veteran skills") so power grows over the campaign.

---

## 1. What the references do

### Exploration

| Game | The reason to move | How the player is told | Source |
|---|---|---|---|
| **Halls of Torment** | A side task on each stage: Haunted Caverns has two shrines along a blood trail (kill a set number inside each circle) for a token that removes 50% of the Lord's health. Other stages: follow statues whose hands point the way, ghostly lights or a raven to a hidden boss | A trail on the ground; statues that point; an effect that dims with distance | [Steam community guide](https://steamcommunity.com/app/2218750/discussions/5/7179373038239950353) (read for r17; search summary again today) |
| Halls of Torment | A well that stores one item for good; ability scroll pickups lying on the map; breakable objects with consumables; bosses arrive on a clock and drop a chest (1 of 3 items) | Pickups are marked on the stage | [Wikipedia](https://en.wikipedia.org/wiki/Halls_of_Torment), [Steam store page](https://store.steampowered.com/app/2218750/Halls_of_Torment/) (both read for r17) |
| **Vampire Survivors** | Stage items lie at fixed spots (passive items, pickups such as the Rosary and the Vacuum, relics). Coffins hold secret characters and are guarded: kill the guards to open | The pause-menu map (the Milky Way Map relic) shows every item, relic and coffin; "Show Guides" draws arrows at the screen edge | [Gameranx: how to use the map](https://gameranx.com/features/id/299299/article/vampire-survivors-how-to-use-the-map/), [Pocket Gamer: coffins](https://www.pocketgamer.com/vampire-survivors/where-to-find-each-coffin) (summaries) |
| **Death Must Die** | "Dozens" of encounters per run: chests, graves, shrines, people. Temporary shrines last 30 s (Stone of Experience +60% XP, Orb of Power +100% Power). Permanent shrines give small run-long boosts (War Totem +4.8% attack damage). Rare shrines are a choice with a cost (Fruit Tree: lose 50 life for +2 levels, or +20 maximum life) | Every encounter is a yellow dot on the minimap | [GamesFuze encounter guide](https://gamesfuze.com/guides/death-must-die-all-encounter-guide-shrines-lootables-npcs/) (read today) |
| **Jotunnslayer: Hordes of Hel** | 3 objectives on Easy, 4 on Normal, done before the timer ends, open the portal to the boss. Examples: collect 8 fungi spread over the map (stand on each for a second); stand on a chieftain's grave to summon him, then kill him for a reward. Objectives also pay gold | Marked on the minimap | [Pro Game Guides](https://progameguides.com/jotunnslayer-hordes-of-hel/jotunnslayer-hordes-of-hel-beginners-guide/) (summary), [The Xbox Hub review](https://www.thexboxhub.com/jotunnslayer-hordes-of-hel-review/) (summary) |
| **Deep Rock Galactic: Survivor** | Ore in the cave walls: gold and nitra pay for upgrades between stages, and guides advise mining before fighting. A supply pod is called by clearing and standing in a marked zone. Killing the stage's elite lands the drop pod and starts a 30-second timer to reach it | Ore is visible in the walls; the pod zone is a circle that changes colour | [Prima Games: elites](https://primagames.com/tips/how-to-easily-kill-elites-in-deep-rock-galactic-survivor), [PC Invasion: supply pod](https://www.pcinvasion.com/?p=389638), [Dot Esports: minerals](https://dotesports.com/deep-rock-galactic/news/all-types-of-minerals-and-ore-in-deep-rock-galactic-survivor) (summaries) |
| **Brotato** | None. One small arena; the depth is in the shop between waves | - | [Brotato wiki: Waves](https://brotato.wiki.spellsandguns.com/Waves) (read today) |

### Levels and run length

| Game | Levels in a run | What slows or caps it | What a level-up gives late | Source |
|---|---|---|---|---|
| **Halls of Torment** | Guides set level 100 in the 30-minute run as a goal; one player reports about level 130 in 30 minutes with most unlocks; achievements mark level 60 | Trait tiers open at levels 0, 5, 15, 30 and 50; an ability gains at most 1 level every 8 hero levels | Traits (stat picks), with ability levels spread between them. **Not found:** what a level-up offers when every trait is taken | [Prima Games](https://primagames.com/gaming/how-to-get-your-characters-to-level-100-in-halls-of-torment), [Steam thread](https://steamcommunity.com/app/2218750/discussions/2/4409669422401410409), [Steam thread on tiers](https://steamcommunity.com/app/2218750/discussions/0/5590708606436450449) (summaries; the last two are players' posts) |
| **Vampire Survivors** | No level cap found | Level 2 costs 5 XP, then +10 per level to level 20, +13 per level to 40, +16 after; one-off walls of 600 XP at level 20 and 2,400 at level 40 | With 6 weapons and 6 passives maxed, every level offers only gold coins or a floor chicken. With Limit Break on, it offers a small endless stat step for a weapon instead (examples: Might +1%, Area +5%) | [Vampire Survivors wiki: Level up](https://vampire-survivors.fandom.com/wiki/Level_up) (summary), [PCGamesN on 0.8.0](https://www.pcgamesn.com/vampire-survivors/update-0-8-0-limit-break), [Prima Games](https://primagames.com/tips/how-to-limit-break-in-vampire-survivors) (summaries) |
| **Brotato** | A level costs (level + 3)², so 16, 25, ... 529 for the twentieth | The square growth; the 20-wave limit (20 s rising to 60 s, wave 20 is 90 s) | +1 maximum health and one upgrade, picked at the end of the wave. Wave 20 is one or two bosses. Endless mode is optional | [Brotato wiki: Experience](https://brotato.wiki.spellsandguns.com/Experience) (summary), [Waves](https://brotato.wiki.spellsandguns.com/Waves) (read today) |
| **Death Must Die** | Not found | 20 minutes at most | Shrines can add levels directly (+2 levels for a cost) | [Beginner's guide](https://kosgames.com/death-must-die-beginners-guide-and-tips-48993/), GamesFuze (above) |
| **Deep Rock Galactic: Survivor** | Not found | 5 stages per dive | Weapons get a choice of two strong "overclocks" at weapon level 6, 12 and 18. The drop pod pays an XP bonus and a power-up | [Ginx](https://www.ginx.tv/en/survivor-unlock-all-overclocks-weapons), [PC Invasion](https://www.pcinvasion.com/?p=389638) (summaries) |
| **Jotunnslayer** | Not found | The raid timer | - | - |

### What this means (inference)

- **Spawns are not the tool.** As far as I know from play, Halls of Torment and Vampire Survivors also spawn the
  horde around the player (no source read today says so; treat it as my claim). Their reason to move is a **place**
  with a **reward** and a **pointer**: a trail, an arrow, a dot. All five games that have exploration use that
  pattern.
- **The rewards are of four kinds:** build power now (a scroll, +2 levels, a pod), a weaker boss (the 50% token),
  permanent loot (the well, coffins), and currency (gold, nitra).
- **Two games gate the ending behind the map** (Jotunnslayer's objectives, Deep Rock's elite then pod). The others
  leave exploring optional.
- **Level 13 in 6 minutes is normal speed.** Halls of Torment's 100-130 levels in 30 minutes is 3 to 4 a minute,
  mostly small stat traits; its abilities gain 1 level per 8 hero levels, so about 12 ability levels per ability
  path in a whole run. Gravemarch gives 13 levels plus 3 free picks in 6 minutes, and every one is a full card.
  Per minute, Gravemarch already gives more build than Halls of Torment. The number is small because the battle
  is short and resets.
- **Late levels are allowed to be small.** Vampire Survivors pays gold; its Limit Break pays 1-5% steps.
  Nobody gives a full card forever.

---

## 2. Exploration

### Why there is no reason to move today

Read from `docs/core_state_r18.md`, `docs/core_state_r17.md` and the World README.

1. **The horde is tied to the hero.** About four spawns in five appear on a ring 3-8 m beyond the edge of the
   camera's view, wherever the hero stands. The crowd target (cap 110) is the same in every corner. Kills, and so
   XP, are the same everywhere.
2. **Grave and rift spawns are for show.** One spawn in five rises at a grave 14-30 m away. Nothing changes if
   the hero stands near graves or far from them.
3. **Events come to the hero.** The shrine opens 20-24 m from where he is. The captain, Warden, surge and
   archers walk in. So standing still and walking give the same battle.
4. **The field has nothing fixed on it.** Cold Harrow is 70 x 70 m, about two screens. The march scenes are a
   220 m road, 36 m between the rails, with 9 route markers and 13 ambush markers each (World README), but the
   battle does not use their length.
5. **Nothing is shown.** The HUD has one marker (`GameState.ObjectivePoint`) and no map of the field.

**Inference:** points 1 and 2 are the same in the reference games and are fine. Points 3, 4 and 5 are the fault.

### Option A: places on the field

Fixed things, set at battle start from markers in the scene, shown at the screen edge from the first second.

| Place | Count on a 70 m field | What you do | What you get | When |
|---|---|---|---|---|
| **Grave urn** (breakable) | 12, in clusters of 3, none within 12 m of the start | One sword hit | 40 XP each (480 in all, about one level late in the battle). One urn in four also drops a flask charge. One urn per battle holds 2 Grave-iron | Any time |
| **Shrine** (exists) | 2, at fixed spots at least 25 m from the start and from each other | As now: 25 kills inside the 6 m circle in 45 s (30 at depth 3+) | A free card pick, as now | Wakes at 1:45 and 4:30 as now. The spot is shown dark from 0:00, so the player can be there when it wakes |
| **Reliquary** (elite camp) | 1, in the corner farthest from the start | 1 elite and 8 guards stand around a chest and do not chase until the hero is within 9 m. Kill the elite to open it | A gear piece at the tier's normal odds, and 150 XP. This is the second gear drop of a battle; the Warden's chest is the first | Open from 0:00. Hard before level 6 (inference), so most players go in Act II |
| **Altar** | 1 | Stand on it 2 s; pick one of two pacts or walk away | A choice with a cost, in plain words. Examples: "Lose 30% of your health now. Gain 2 levels." / "Enemies hit 15% harder this battle. The lord drops one rarity higher." | Wakes when the Warden dies (about 3:30) |

- **Walking cost:** Cold Harrow is about 12 seconds across at 6 m/s. That speed is my assumption; Core should
  read the true run speed and correct this. So a place costs 10-20 seconds and a fight on arrival. On a 70 m
  field this is "which corner next", not a journey. That fits 6 minutes.
- **Crowd budget:** the 9 camp bodies are reserved out of the 110 cap while the camp stands.
- **Fit with the three acts:** Act I: urns, shrine 1. Act II: the Warden, then the altar, and the Reliquary for
  most players. Act III: shrine 2, and whatever was left. No timed event moves.
- **Extra build per battle if everything is done:** about 630 XP, 1 gear piece, 1 pact. See section 3 for the
  level arithmetic.
- **Build cost:**
  - Core: one round. Place markers and their logic, the breakable, the camp's leash rule, the altar's two-card
    choice (reuses the card screen), XP and loot hooks, autopilot routes to places, autotest lines.
  - World: half a round. Five marker kinds on five fields; props from owned Synty packs (urns, a reliquary chest,
    an altar stone). No field is rebuilt.
  - UI: half a round. Up to 5 edge markers with icons and distance; the altar's choice plate; "Urns 7 / 12" on
    the end screen.
  - VFX: small. Urn break, chest glow, altar wake.

### Option B: the dead rise from somewhere

Spawns tied to map places, so areas differ and the player can change them.

- **Charnel pits** (Pale Court) or **rift scars** (Cinder Host): 3 per field, at least 20 m apart.
- While a pit stands, it sends a pack of 5 runners at the hero every 20 s, and ground within 12 m of it is
  "thick": spawn share x1.5 and enemies there give +25% XP.
- A pit has health worth about 6 seconds of the hero's damage at that minute. Breaking it gives 250 XP (about
  half a level at level 12), stops its packs and ends its thick ground.
- If all 3 are broken the lord enters at 80% health (Halls of Torment's token, smaller).
- The ring spawn stays for the rest of the horde, so pressure and the frame budget do not change.
- **The choice it creates:** leave a pit up and farm its thick ground for XP while taking runner packs, or break
  it for a lump of XP and a quieter field.
- **Fit with the acts:** pit 1 wakes at 0:30, pit 2 at 2:00, pit 3 at 4:00, so there is one new target per act.
- **Build cost:**
  - Core: one round. A spawn source with health, zone density in `SpawnOne`, the pack timer, the lord's health
    rule, autopilot, autotest.
  - World: small. 3 markers per field; the grave and crypt meshes already count as sources.
  - UI: small. Three more edge markers and a pit health bar.
  - VFX: one new looping effect per faction and a collapse.
- **Risk (inference):** runner packs were the cause of lost seeds in round 18. Thick ground also changes where
  the 110 bodies stand, so frame times need a new check.

### Option C: the march scenes become a push down the road

For the four march scenes only. Cold Harrow and other hold fields keep Option A.

- The 220 m road is cut in three stretches of about 70 m, one per act, by two **barricades** at route markers 4
  and 7.
- 70% of spawns come from ahead (the 13 ambush markers ahead of the hero first), 30% from behind.
- A barricade can be broken when its act's main event is done: the captain for the first, the Warden for the
  second. Breaking takes about 5 seconds of hits.
- A **grey fog** follows from the start line at 0.75 m/s from 0:30. Inside it the hero loses 4% of maximum
  health a second. At 6:00 it has covered 247 m, the whole road, so the timer and the road end together. This is
  the moving safe zone, used so that standing at the first gate is not a plan.
- The lord waits at the `Site` marker (199.5 m). Reaching him early starts the duel early: a fast player ends a
  march in about 5 minutes.
- Places from Option A sit along the road: 4 urn clusters, 2 shrines (one per first two stretches), the
  Reliquary in a side pocket of stretch 2, the altar before the last gate.
- HUD: "Road 140 / 220 m" replaces the plain timer bar's label; the timer stays.
- **Fit with the acts:** exact. Stretch = act.
- **Build cost:**
  - Core: one round. Forward-biased spawns, barricades, the fog, the early duel, autopilot that walks the route,
    autotest on all four marches.
  - World: half a round. Two barricade props per march; check the side pockets are on the walk grid (round 18
    found 7.6k to 17k m² of it).
  - UI: small. The road line and the fog warning.
  - VFX: the fog wall, a barricade break.
- **Risk:** the fog is pressure the owner has not asked for. It can be cut: then the pull forward is only the
  lord and the places ahead.

### Recommendation

1. **Round 21: Option A on every field.** It is the pattern all five reference games use, it needs no field
   rebuild, and it is where the extra XP in section 3 comes from.
2. **Round 22: Option C on the four marches.** It makes a march play differently from a hold, which the map
   needs with about 20 battles per campaign, and the route and ambush markers already exist.
3. **Hold Option B.** Test one pit on Cold Harrow only after A is in. It is the only option that changes the
   horde itself, and the horde's balance is still moving.
4. **Do not grow the fields yet.** A 110 m Cold Harrow was Option B in the round 17 brief (two to three World
   rounds). Decide after the owner has played A: if the places feel crowded at 70 m, grow then.

---

## 3. Levels

### Where level 13 comes from

- A level costs 40 + 40 x level XP (`docs/core_state_r17.md`). Reaching level N costs 20 x (N - 1) x (N + 2) XP
  in all: level 13 = 3,600; level 16 = 5,400; level 18 = 6,800; level 20 = 8,360.
- Battles end at level 11-16 (rounds 17-20). The hero also gets 3 free picks (2 shrines, the Warden's chest) and
  1-3 opening hand skills. So a battle is about 16 card picks.
- A skill is finished after 5 picks (the skill, 3 upgrades, the Mastery). 16 picks is three finished skills and
  one passive. Evolutions need Domain rank 6, so they come late in a map.
- **Inference:** the owner reaches the fun (the first Mastery, about 3:30) and the battle ends about one skill
  later. The build is not short of levels so much as short of an ending: nothing says "your build is done" and
  nothing follows the battle into the next one.

### Option 1: go higher inside a battle

| Way | Numbers | Result | Verdict |
|---|---|---|---|
| Cheaper late levels | Keep 40 + 40 x level to level 8; from level 9 a level costs 360 + 20 x (level - 8) | Level 13 falls from 3,600 to 3,400 XP. The same battle ends about half a level higher | Too small to feel |
| XP from places (Option A) | Urns 480, Reliquary 150, and Option B's pits 750 if built | 3,600 + 630 = 4,230 XP: level 14. With pits 4,980: level 15 | Honest but modest |
| Richer late enemies | Act III kinds (Behemoth, Wraith, the late elites) give x2 XP; if Act III is 40% of the battle's XP today (not measured), that is +1,440 | With places: about 5,700 XP, level 16; with pits about 6,400, level 17 | The main lever |
| The altar's pact | "Lose 30% of your health now. Gain 2 levels." | +2 on top, by choice | Cheap, and a real decision |

- **Result:** a player who ignores the field still ends near level 13-14. A player who works the field ends at
  16-18, with 5 free picks instead of 3. That is about 22 card picks against 16 today.
- **The risk is the card pool.** On the first provinces of a map only two Domains are in the pool. 22 picks can
  empty it. So this option needs the rule below.
- **When no card is left:** the level-up offers three plain choices instead of cards. "+3 Grave-iron (kept)",
  "Refill a flask", "+4% damage for this battle". This is Vampire Survivors' gold or chicken, with its Limit
  Break step as the third.

### Option 2: level 13 is the right ceiling; the "more" comes from elsewhere

- Keep the XP as it is. Make each level heavier instead: the Mastery already is; evolutions and keystones exist.
- Power between maps comes from gear (round 19: hero index 1.0 at the start, about 1.3 at the tier 2 boss, 1.65
  at tier 3, 2.1 at tier 4) and Domain points.
- **Verdict (inference):** this is what is built now, and it is what the owner just reviewed. Gear's steps are
  spread over hours; inside one campaign the owner still sees the same climb to 13 in every province. Not enough
  on its own.

### Option 3: carry levels across the campaign

Fable's `docs/design/fable_reset_or_carry.md` (2026-11-18) rejected full carry, and the owner agreed. The reasons
still hold; the numbers have changed.

| | Full carry | Part carry: **Veteran skills** (proposal) | Reset (today) |
|---|---|---|---|
| Rule | Level and cards stay for the map | Win a battle with a skill at Mastery and it becomes Veteran for this map. A Veteran skill placed in the opening hand starts at 3 of 5, with the two upgrades you took. At most one new Veteran per battle | Level 1 every battle; opening hand of 1-3 skills at 1 of 5 |
| Cards | About 10 skills x 5 and 16 passives: about 70 picks, used up in 4-5 battles at 16 a battle. The last 15 battles of a map have no choices | Never runs out: the battle's 16-22 picks are always fresh | Never runs out |
| Feel at province 10 | Maxed before it starts | A hand of 3 Veteran skills at 3 of 5 is 9 picks' worth at 0:00. The first Mastery lands inside minute 1, and the battle's own picks go to skills 4 and 5, passives and the evolution | The same climb as province 1 |
| Balance | No stable point over 20 battles (round 12: no damage taken in battle 3) | Known head start per province, like the opening hand. Threat already follows provinces taken (round 17's `DK`), so the horde's opening can be raised to match | Easy |
| What the player sees | A big number | A mark on the skill's icon and a line on the hand screen: "Veteran. Starts with 2 upgrades." | Nothing carried but points |
| Cost | Core small, then endless balance | Core half a round, UI small | - |

- **Trade-offs of Veteran skills:**
  - For: it is the thing the owner asked for twice, power that grows over several maps. It rewards finishing a
    skill, so the end of a battle has a goal. It makes later provinces open fast, which suits "no inflated
    hours".
  - Against: players may bring the same three skills for a whole map. The card pool for skills 4 and 5 and a
    lord who punishes one style are the answers; a hard rule is not.
  - Against: the first minute is no longer weak, so the opening crowd (14 bodies) must scale with the hand, or
    minute 1 is empty.
  - It resets with the map, like Domain points. Gear stays the only thing that crosses maps.

### The last 1-2 minutes, once the build is "done"

Today 5:15 to 6:00 is two elites and an archer pack, then the lord. Proposed additions, all small:

1. **The Reaping (5:00 to 6:00).** Every kill counts on a tally shown on the HUD. At the end the tally pays
   Grave-iron: 1 per 60 kills, so about 5 at 300 kills a minute (round 20's measured rate). A finished build
   cashes in. For scale: salvaging a Tempered piece gives 3.
2. **The lord's guard (a choice at 5:00).** A plate offers: "Call the lord's guard. Two more elites now. The lord
   drops one rarity higher." Take it or leave it. A strong build has something to test itself on; a weak one
   declines.
3. **No dead level-ups.** The three plain choices from Option 1 when the pool is empty.
4. **Veteran skills** give the last minute its goal: finish one more Mastery before 6:00 to carry it.

### Recommendation

**Options 1 and 3 together, with the last-minute kit.**

- Do not chase a big level number. Level 13 is normal speed for the genre, and the formula change alone buys
  half a level.
- Let the field raise the ceiling: places and x2 XP on Act III kinds put an active player at 16-18. This ties the
  owner's two notes together: exploring is how you get past 13.
- Let the campaign carry something visible: Veteran skills. Province 1 is a climb from nothing; province 10
  opens with three half-built skills and reaches its first Mastery in the first minute. With gear on top, power
  grows inside a map and across maps.
- Keep the 6 minutes.

**What you chase (proposal; hours as in the gear brief, a campaign is about 2.4 hours):**

| Hour | With this brief |
|---|---|
| 1 | Learning the places. The first Reliquary chest, so two gear pieces from one battle. The first altar pact. Ending a battle at level 15. The first Veteran skill, and seeing it start half-built in the next province |
| 10 | A full hand of 3 Veteran skills by mid-map, with the evolution inside minute 3. Routes through a battle planned for the Reliquary and both shrines. Level 18 battles. Pacts chosen for the build (health for levels on a life-steal build) |
| 50 | Calling the lord's guard on the top tiers for the rarity step, which is the fastest road to Ancient pieces. Reaping tallies as the Grave-iron income for tempering (45 for the last step) |
| 100 | "Field cleared" on every province at the top tier (all urns, both shrines, the Reliquary, the altar, the guard called), shown as a mark on the province. With 8 provinces today and 4 tiers that is 32 marks; with 20 provinces, 80 |

---

## 4. Open choices for the owner

1. **Which exploration option first?**
   - A. Places on the field (urns, fixed shrines, the Reliquary, the altar).
   - B. Charnel pits that spawn the dead and can be broken.
   - C. The marches as a push down the road.
   - **Recommended: A now, C next round, B held.**
2. **Fog behind you on the marches?**
   - A. Yes: 0.75 m/s from 0:30, 4% of health a second inside it.
   - B. No: only the lord and the places pull you forward.
   - **Recommended: B for the first test, A if players camp the first gate.** The owner has not asked for more
     pressure.
3. **How high should a battle go?**
   - A. Stay near 13; change nothing.
   - B. 13 if you stand still, 16-18 if you work the field (places and x2 XP on Act III kinds).
   - C. 20 and over for everyone (cut XP costs by about 40%).
   - **Recommended: B.** C empties the card pool on early provinces and makes every card smaller.
4. **Carry inside a campaign?**
   - A. Nothing more than today (Domain points, opening hand).
   - B. Veteran skills: a Mastered skill starts at 3 of 5 in later battles of the same map.
   - C. Full carry of levels.
   - **Recommended: B.** C was rejected on 2026-11-18 and the card arithmetic is worse now.
5. **The last minute.**
   - A. The Reaping tally only.
   - B. The tally and the lord's guard choice.
   - **Recommended: B.** Both are small, and the guard gives a finished build a use.

---

## 5. Build plan for Opus

Flags keep every phase comparable with round 20: `-noplaces`, `-noveteran`, `-oldxp`.

**Phase 1 (round 21, Core + World + UI + VFX): places**

1. World: markers on all five fields (`Urn_01..12`, `Shrine_A`, `Shrine_B`, `Reliquary`, `Altar`), props from
   owned packs, stills for the owner.
2. Core: urns (40 XP, flask 1 in 4, one with 2 Grave-iron); shrines at their markers; the Reliquary camp (1
   elite, 8 guards, 9 m leash, reserved from the cap, gear roll and 150 XP); the altar (two pacts from a table of
   6; start with the two in this brief).
3. Contract, additive: `GameState.Places` (kind, position, state), so the UI can draw up to 5 edge markers.
4. UI: edge markers with icon and metres; the altar plate; the end screen line.
5. Autopilot: a `-plan explore` that visits places, next to the normal plan that does not.
6. Autotest targets (Cold Harrow, seeds 1-3, both plans):
   - explore ends 2 to 4 levels above normal;
   - lowest health stays in the 25-50% band on explore;
   - the Reliquary is not won before 2:00 on any seed;
   - fps unchanged at 100+ alive.

**Phase 2 (round 21, Core): levels and the last minute**

1. Read the real XP share per act from the autotest log before changing anything (this brief assumed 40% in
   Act III).
2. x2 XP on Act III kinds; tune to explore = level 16-18, normal = 13-14.
3. The empty-pool choices (Grave-iron, flask, +4% damage).
4. The Reaping tally and the lord's guard plate at 5:00.
5. Check the card pool on province 1 with two Domains: count the picks left at level 18.

**Phase 3 (round 22, Core + UI): Veteran skills**

1. Mark a skill Veteran on a win with its Mastery; store per map; reset with the map.
2. The hand screen shows the mark and the line; Veteran skills start at 3 of 5.
3. Scale the opening crowd with the hand: start value +4 bodies per Veteran skill in the hand (to tune).
4. Autotest: an 8-province campaign. Targets: time to first Mastery falls from about 3:30 on province 1 to under
   1:00 by province 6; lowest health stays in band; no battle ends with unused level-ups.

**Phase 4 (round 22, Core + World): the marches**

1. Forward spawns on the ambush markers, two barricades, the early duel at `Site`.
2. The fog behind a flag (`-fog`), off by default until the owner decides.
3. Places along the road.
4. Autotest on all four marches; a clip of one full march for the owner.

**Phase 5 (held): one Charnel pit on Cold Harrow** as a test, after the owner has played phases 1-4.

**What to fake first:** urns can be the existing grave markers with a hit box; the Reliquary can use the
Warden's chest prop and effect; the altar can use the shrine circle in another colour.

---

## Sources (read or searched 2026-11-21)

- Death Must Die encounters: https://gamesfuze.com/guides/death-must-die-all-encounter-guide-shrines-lootables-npcs/ (read)
- Brotato wiki, Waves: https://brotato.wiki.spellsandguns.com/Waves (read); Experience: https://brotato.wiki.spellsandguns.com/Experience (search summary)
- Halls of Torment stage quests: https://steamcommunity.com/app/2218750/discussions/5/7179373038239950353 (read for r17; summary today)
- Halls of Torment levels: https://primagames.com/gaming/how-to-get-your-characters-to-level-100-in-halls-of-torment ; players' posts https://steamcommunity.com/app/2218750/discussions/2/4409669422401410409 and https://steamcommunity.com/app/2218750/discussions/0/5590708606436450449 (search summaries; players' estimates, not official)
- Halls of Torment, general: https://store.steampowered.com/app/2218750/Halls_of_Torment/ , https://en.wikipedia.org/wiki/Halls_of_Torment (read for r17)
- Vampire Survivors level-up costs: https://vampire-survivors.fandom.com/wiki/Level_up (search summary; the page returned 402)
- Vampire Survivors Limit Break and the coin or chicken options: https://www.pcgamesn.com/vampire-survivors/update-0-8-0-limit-break , https://primagames.com/tips/how-to-limit-break-in-vampire-survivors (search summaries)
- Vampire Survivors map, arrows and coffins: https://gameranx.com/features/id/299299/article/vampire-survivors-how-to-use-the-map/ , https://www.pocketgamer.com/vampire-survivors/where-to-find-each-coffin (search summaries; the guides disagree on some stage details)
- Jotunnslayer: https://progameguides.com/jotunnslayer-hordes-of-hel/jotunnslayer-hordes-of-hel-beginners-guide/ (403; search summary), https://www.thexboxhub.com/jotunnslayer-hordes-of-hel-review/ , https://www.pcgamer.com/games/roguelike/diablo-4-meets-vampire-survivors-in-this-clever-roguelike-that-makes-every-round-its-own-epic-viking-adventure (search summaries)
- Deep Rock Galactic: Survivor: https://primagames.com/tips/how-to-easily-kill-elites-in-deep-rock-galactic-survivor (30-second drop pod), https://www.pcinvasion.com/?p=389638 (supply pod zone), https://dotesports.com/deep-rock-galactic/news/all-types-of-minerals-and-ore-in-deep-rock-galactic-survivor , https://www.ginx.tv/en/survivor-unlock-all-overclocks-weapons (search summaries)
- Not found today: what Halls of Torment offers at a level-up when every trait is taken; levels per run in Death Must Die, Jotunnslayer and Deep Rock Galactic: Survivor; field sizes in metres for any reference game.
- Not readable by the tools: hallsoftorment.wiki.gg (401), vampire-survivors.fandom.com (402), progameguides.com (403). Check by hand before quoting their numbers as exact.
- Gravemarch: `docs/design/GAME_LOOP.md`, `docs/design/fable_reset_or_carry.md`, `docs/briefs/r17_map_pacing.md`, `docs/briefs/r19_gear.md`, `docs/briefs/r19_weapon_types.md`, `docs/core_state_r17.md` (XP, shrines, free picks), `docs/core_state_r18.md` (spawns, NavGrid), `docs/core_state_r20.md`, `Assets/Gravemarch/World/README.md` (field sizes, march markers), the hub `E:/Projects/Game-development-wiki/games/gravemarch/Gravemarch.md`.
