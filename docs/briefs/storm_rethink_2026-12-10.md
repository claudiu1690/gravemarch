# Storm rethink (Fable, 2026-12-10)

Design note only. Nothing is built or changed. You pick; then it goes to a brief.

Your words: Storm is underwhelming, the map looks the same, you start from level 1 again, there is no time for
Path cards, and you finished the first march in 10 to 15 minutes.

## 1. My honest take

You are right, and the Storm is not the real problem. **The march is too short**, and Storm inherits that.

| What you feel | Why (from the code and our docs) |
|---|---|
| "Why play it?" | Storm's only prizes are 8 Storm marks (a "Won" line on the DOMAINS page) and +1 Domain point on elite battles. Nothing you can use. Same Lords, same runes, same looks, same Regent, same ending. |
| "The map looks the same" | It is the same map, the same 14 fields, the same deal. Rain, a darker sky and lightning strikes are weather on top of it. |
| "Level 1 again" | Every game in the genre restarts at level 1 in its hard mode (section 2). It hurts here because a 10 to 15 minute march ends just as the build starts to work, so you throw away a half-made hero and make the same half again. |
| "No time for Path cards" | A Path needs 4 upgrades on one skill, then has to come up in a weighted draw (weight 4), then 3 more cards. Our own bot note in plan.json: "no skill reached the 4 upgrades a Path needs by level 22 (picks spread over 6 skills)". |
| "10 to 15 minutes" | Battles end on kill counts, so a strong hero ends them fast. Bot battles run 90 to 150 s. Your decision of 4 Dec was "ordinary battles about 4 min, runs of 40 to 45 min are fine". We are at a third of that. |

> Inference: the Polish step made Storm *play* differently (faster foes, earlier enemy types, strikes), which was
> the 9 Dec complaint. It did not give Storm a *reason*, and it could not fix the short march under it.

One more number. The design gives about 33 cards a march (BUILD_DESIGN, pick budget). In 12 minutes that is a
card hand every 20 to 25 seconds, and still no finished Path. More levels is not the fix; where the cards go is.

## 2. What comparable games do after the first win

| Game | Hard mode | What it changes (numbers) | What you win there | Restart at level 1? |
|---|---|---|---|---|
| Brotato | Danger 0 to 5, a ladder | D1: new enemies. D2: an elite or horde wave in round 11 or 12. D3: +12% enemy damage and HP. D4: +26%, elites or hordes in rounds 11 to 18. D5: +40%, two bosses in round 20 (each with 25% less HP). Totals, not stacked. | Each Danger won unlocks a character (One Armed, Bull, Soldier, Masochist, Knight, Demon). | Yes |
| Hades | Pact of Punishment, opens after the first clear; you choose the conditions | Hard Labor +20% enemy damage per rank (5 ranks). Jury Summons +20% foes per rank (3). Forced Overtime +20% enemy speed and attack speed per rank (2). Calisthenics +15% enemy health per rank (2). Extreme Measures: one boss per rank gets new techniques. | Boss rewards (Titan Blood, Diamonds, Ambrosia) come back at each new Heat point, **per weapon**. That is the chase. | Yes (the Mirror upgrades carry) |
| Slay the Spire | Ascension 1 to 20, per character | One change per step: A1 about 60% more elites, A5 heal 75% after a boss, A10 a curse in your deck, A17 to 19 stronger enemy move sets, A20 two final bosses in a row. | The next step, per character. | Yes |
| Vampire Survivors | Hyper per stage | Player and enemy move speed +65 to 75% (varies by stage), gold +50%. | More gold for permanent power-ups. | Yes |
| Halls of Torment | Agony per map, opens when you beat that map's Lord | Difficulty scales with how well you do; adds Champion enemies. | Uncommon items, which only Agony gives. | Yes |
| 20 Minutes Till Dawn | Darkness 0 to 15, a ladder | One change per step (D1 small foes spawn 25% more often, D2 +25% HP, D7 +15% speed, D9 one fewer upgrade choice…). | A number under the character and weapon. Nothing else. | Yes |

Sources are in section 7. What I take from the table:

- **Everyone restarts at level 1.** So that alone is not the fault.
- **Everyone has a ladder** (5, 15, 20, 63 steps), not one step. One step is won once and is over.
- **The good ones give something you use** (a character, upgrade stones, items). 20 Minutes Till Dawn gives only
  a number, which is where our Storm marks are today.
- Our Storm numbers (+30% damage, +15% speed, +20% foes, earlier types, a captain in last waves) sit about where
  Brotato Danger 4 and one rank of three Hades conditions sit. **The numbers are fine. The frame is thin.**

## 3. Is a 10 to 15 minute march a problem at $10 to 20?

Yes.

- Genre run length, where stated: Vampire Survivors 30 min, Halls of Torment 30 min (Lord at 30:00), Brotato 20
  waves "under 30 minutes", 20 Minutes Till Dawn 20 min. Hades escapes are reported at 20 to 40 min. (Our wiki
  page *Horde Roguelite Content Benchmarks*, checked 2026-12-04; Hades from press, section 7.)
- That wiki page already set our target at **25 to 35 minutes for a median player**. We are at about half.
- Steam refunds under 2 hours of play, Early Access included. A march won in 12 minutes, followed by the same
  march from level 1, shows the whole game inside the refund window.

> Inference: you know the game, so a new player will lose a few marches first and take longer to the first win.
> That softens it, it does not remove it: the winning march is still half the genre's, and it is too short for
> the build system we wrote (Paths, last cards, Domain ladders to 9).

Not the fix: raising kill counts so each battle drags. You rejected inflated time before, and it would bring
back "all the fun in 5 minutes, then more of the same". The fix is **more road**, not slower battles.

## 4. Options

Rounds are Codex rounds of 20 to 60 minutes, each with a compile and an editor test; one player build at the end.

### Option A. The Storm is the second half of the march (my pick)

- **What changes:** the Regent falls, the storm rolls over the map (the ending we already have shows exactly
  this), and **the march goes on with the same hero**: same level, skills, Paths, runes. About 6 more battles
  through **lands you did not take** the first time (there are 14 fields and a march uses 9; 8 Lords and a march
  meets 3), in rain, with the Storm rules already built. Two more Lords you have not met, then an ending. A full
  march becomes about 15 battles and 20 to 28 minutes. The Night / Storm picker on hero select goes away.
- **Why play it:** it is where your build finishes. Paths, last cards and the top Domain bonuses land in the
  Storm half, on fields and Lords you have not seen this march. No restart, so nothing is thrown away.
- **Genre:** this makes one march the length of one Vampire Survivors or Halls of Torment run, with the Regent as
  the mid boss. It is not a "new game plus" invention.
- **Work:** 6 to 8 rounds. Wave rows for the new battles and one tuning pass with the bot (2), the map dealing a
  second stretch from untaken lands (2), an ending for the Storm half (1 to 2), words and removing the picker (1),
  card pool check so hands do not run dry near level 50 (1).
- **Risks:** (1) The Storm half needs its own ending. Candidates from what we own: two unmet Lords at once (as
  Brotato Danger 5 and Slay the Spire A20 do with two bosses), or the unused Pale Champion / Cinder Tyrant boss
  bodies. Needs your pick and a feasibility check. (2) A late-march hero may be too strong; the bot must prove
  the Storm half can still kill. (3) There is then no harder mode after a full win until after launch. (4) It
  reverses "one tier, Storm" (6 Dec) and the per-hero Storm unlock, so it is a freeze-rule exception. I think it
  passes the rule's second question (would a player refund or quit in the first 30 minutes).

### Option B. Storm stays a fresh start, but becomes a ladder with a prize

- **What changes:** Storm keeps its level-1 start, as the genre does. It becomes 3 steps (the pieces exist, they
  are just switched on together today): step 1 earlier enemy types and elite battles, step 2 faster and denser
  foes and the captains, step 3 lightning strikes and the bigger courts. Each first win, per hero, gives
  something you use. My proposal for the first: **a third rune socket** (no art needed). The others: a Knight /
  Sorcerer look from owned parts.
- **Why play it:** three goals per hero, each with a prize that changes the next march (Brotato's character per
  Danger, Hades' rewards per Heat point).
- **Work:** 3 to 4 rounds (split the flags into steps, the picker, the prizes, the words).
- **Risks:** it does not touch the 12-minute march or the same map. It only works together with the Path fix in
  section 5, and I would still expect "it's the same thing again" from players. A third socket also needs a
  balance look at rune pairs.

### Option C. Vows you choose (Hades' Pact)

- **What changes:** after the first win you tick conditions (faster foes, more foes, earlier types, strikes,
  stronger Lords) and each new total gives a reward per hero.
- **Why play it:** the strongest long chase in the genre.
- **Work:** 6 or more rounds, a new screen and reward table. **Risk:** a new system on top of a short march; it
  was already sorted to "after launch" on 9 Dec, and I would leave it there.

**Recommendation: A, with the Path fix below.** It answers all four of your complaints with one change and
mostly existing parts. B's ladder can be added on top after launch if players ask for a harder mode.

## 5. Quick fixes for "not enough time for Path cards"

None of these takes a choice away. They can be combined; I would do P1 and P2 together (1 round).

| | Fix | Why it is not a crutch |
|---|---|---|
| **P1 (pick)** | When a skill has its 4 upgrades, the two Path cards are in the **next hand**, not in a weighted draw. You may still take the third card; the pair returns. | Removes luck from a thing the player already earned. Same choices as today. |
| **P2 (pick)** | Upgrades for a skill you have already upgraded come up more often than upgrades for an untouched one. | BUILD_DESIGN already named this as "the first lever". The bot's failure was picks spread over 6 skills. |
| P3 | A Lord's fall includes a Path pair for your readiest skill. | Vampire Survivors ties evolutions to boss chests. Three Lords a march gives three sure moments. |
| P4 | The Path opens after 3 upgrades, not 4. | Your 7 Dec decision was 4, so only if P1 and P2 are not enough. |

> Inference: with Option A the problem mostly solves itself (about 15 battles of cards instead of 9), but P1 is
> still right: an earned Path should not wait on a draw.

## 6. What I need from you

1. A, B or C (or A now, B later).
2. If A: how many Storm battles (I lean 6), and which ending you want me to mock up.
3. P1 + P2 for the Paths: yes or no. This can go first, on its own, in one round.

## 7. Sources (read 2026-12-10 unless noted)

- Brotato Dangers: https://brotato.wiki.spellsandguns.com/Dangers (fan wiki; totals per level, unlock per level).
- Hades Pact conditions and rewards per Heat and weapon:
  https://www.rpgsite.net/feature/10287-hades-pact-of-punishment-heat-modifiers-and-how-to-maximize-your-rewards
  (press guide; the Hades wiki blocked reading).
- Slay the Spire Ascension list: https://www.highgroundgaming.com/slay-the-spire-ascension-guide/ (guide; the
  wiki blocked reading; the guide gives "more damage / more health" without numbers for A2 to A4 and A7 to A9).
- Vampire Survivors Hyper: https://vampire-survivors.fandom.com/wiki/Stages (via search summary; values vary by
  stage, the game's stage window is the authority). Evolutions from boss chests:
  https://www.pcgamer.com/uk/vampire-survivors-evolve-weapons-evolutions-guide (via search summary).
- Halls of Torment Agony: https://primagames.com/gaming/halls-of-torment-what-is-agony-mode (via search summary).
- 20 Minutes Till Dawn Darkness: https://20minutestilldawn.wiki.gg/wiki/Darkness
- Run lengths and the refund rule: `E:/Projects/Game-development-wiki/wiki/genres/Horde Roguelite Content
  Benchmarks.md` (Steam pages, checked 2026-12-04). Hades run length: TheGamer and Kotaku via search summary
  (20 to 40 min; sources disagree).
- Not found today: Soulstone Survivors and Death Must Die difficulty numbers, Deep Rock Galactic: Survivor hazard
  numbers. Left out rather than guessed.
- Our own facts: `MarchWaves.cs` (Storm numbers, wave rows), `Campaign.cs` (Storm marks), `Build.cs` and
  `Forks.cs` (gate 4, Path weight 4), `MarchDeal.cs` (14 fields, 8 Lords), `docs/plan/plan.json` (4 Dec run
  length decision, bot Path note, 6 Dec scope), `docs/briefs/polish_design_2026-12-09.md` section 3,
  `docs/BUILD_DESIGN.md` pick budget.

---

## 8. Follow-up: how to double the march (owner, 10 Dec, later)

Your decision: Storm stays a separate fresh-start mode (characters unlock there after Early Access). **Option A in
section 4 is dropped.** The march itself must at least double. Three ways were put to you; this is my view from
how the genre games do it.

### 8.1 How the genre gets a long run and different runs

| Game | One run is | Locations in a run vs in the game | Where the variety comes from |
|---|---|---|---|
| Hades | up to 72 chambers; bosses at chambers 14, 24, 36, then Styx | **All 4 regions, every run, same order** | Rooms drawn from each region's pool, enemy mixes, boons, weapon |
| Slay the Spire | 3 acts of 17 floors; bosses on floors 16, 33, 50 | **The same 3 acts, every run** | The path you pick, 1 of 3 bosses per act, events, cards |
| Brotato | 20 waves of 20 to 90 s | **One arena, every run** | Character, weapons, items, Danger |
| Vampire Survivors | one 30-minute stage | One stage per run, chosen from a list | Character, weapons, evolutions |
| Halls of Torment | one 30-minute stage, Lord at 30:00 | One stage per run (3 at Early Access) | Character, abilities, items, quests |
| Soulstone Survivors | five Lords of the Void in one arena | One arena per run (about five maps reported) | Skills, character |
| Ravenswatch | 3 chapters, each 3 days and 3 nights | **The same 3 chapters, same order**; each map is generated | Map layout, hero, talents |

- **Nobody gets variety from skipping locations.** The games with a journey (Hades, Slay the Spire, Ravenswatch)
  show every location every run, in the same order. Variety is the build, the boss drawn from a small pool, the
  enemy mix and the order of encounters.
- **So "every field every run" is not a problem by genre standards.** Brotato sold on one arena; its reviews did
  name arena variety as the main complaint (our wiki page), so it is a cost, but a small one.
- **Stops are short and many.** Hades fits up to 72 chambers into a run reported at 20 to 40 minutes; Brotato's
  waves are 20 to 90 s. Our 90 to 150 s battles are already at the long end. (Inference from those numbers: the
  genre gets length from more stops, not longer ones.)
- Not found today: Death Must Die run structure, Deep Rock Galactic: Survivor stage lengths, Soulstone run
  minutes, Hades' room pool size (one unverified page says about 30 per region). Left out.

### 8.2 My recommendation: way 1, the longer road on the same map

About **14 stops: 13 fields and the Keep, 5 of the 8 Lords**. Battles stay as short as they are.

What makes two marches differ when the fields repeat:

- **Which 5 of 8 Lords** you meet, so which Sigils and runes are on offer. (Slay the Spire: 1 of 3 bosses per act.)
- **The order.** The same field as stop 2 or stop 11 is a different fight: other enemy types, other density.
  The route choice becomes "which land now, which later".
- **Where the elite battles fall**, and your Domain build, which is the real variety in every game above.
- The enemy ladder gets room: one new type per battle can run over 14 stops instead of being squeezed into 9.

> Inference: 14 stops at today's pace is about 18 to 24 minutes for you, not yet a clean double. If the measured
> march is still short, add one wave to the later ordinary battles (stops 8 and up), opened by a new enemy type,
> which is the honest half of way 3. Measure first; do not lengthen battles up front.

- **Cost:** 5 to 7 rounds. Wave rows and XP curve for 14 stops (2), the deal and the stops on the map (2), Domain
  point ladder and spoils re-check, since more battles means more points (1), bot tuning and one player build (1
  to 2).
- **Risks:** (1) 14 stops must fit the conquest map art; if they do not, that is the expensive part. (2) Domain
  bonuses and levels inflate unless the ladder and XP are re-cut. (3) Hands may run dry of cards near the end; the
  Path fix (section 5) matters more, not less. (4) Storm doubles too, as a fresh start; that matches the genre.
  (5) A new player's first win takes about twice as long; check battle 1 to 3 still teach.

**Why not way 2 now:** new battlefields are the genre's *update* content, not its launch content (Vampire
Survivors launched with 1 stage and added the second 16 days later; Halls of Torment launched with 3). Do it
after Early Access, when a new field is also news. **Why not way 3 as the plan:** it lengthens battles, where the
genre keeps them short, to save one or two fields of skipping that the genre does not ask for.

Sources (read 2026-12-10): Hades chambers https://hades.fandom.com/wiki/Chambers_and_Encounters (via search
summary); Slay the Spire acts and bosses https://slaythespire.wiki.gg/wiki/Boss (via search summary); Ravenswatch
https://earlyguides.com/ravenswatch/walkthrough (fan guide, via search summary); Soulstone Survivors
https://hardcoregamer.com/previews/stomping-the-lords-of-the-void-in-soulstone-survivors/429724/ (preview, may
be dated); the rest from section 7 and the wiki page *Horde Roguelite Content Benchmarks*.
