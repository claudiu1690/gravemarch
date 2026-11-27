# Round 37 carry calibration

## Pass 3 · Hold XP above the battle target

**Vesper Abbey earned 14,975 XP.** Its 10,247 kill XP already includes the late-act multiplier. Depth 3 added 4,098 (40%, rounded down across the battle). Opening the Reliquary at 14.6 s paid the remaining 630. At the same depth Hollowfane earned 5,824 from kills, 2,329 from depth and zero from places. Of Vesper's 6,822 extra XP, **6,192 came from kills with depth and 630 from the chest**. The blood pact contributed zero. Urns were removed in round 22, with their old allowance folded into the chest. One shrine card accounts for the difference between 11 level picks and 12 build cards. [Pass-2 Continue report](runs/aa9486441b6c46cb91fed1de757a153b/continue.txt) · [Player log](runs/aa9486441b6c46cb91fed1de757a153b/continue.log)

Several differences explain the kill opportunity. Hollowfane used Gallows Heath's 0.65 crowd-target factor at depth 3 and dismissed 86 living enemies at 360 s for a solo Lord duel. Vesper used the full crowd target, entered with six belt skills, and reached the higher threat step of 3 (Hollowfane was at 2.25). Its Champion kept a paying crowd on the field until 382.2 s. The player was already level 40 at 360 s and finished at 42. Both fields pay **3×** kill XP from 315 s by default, before depth. Graven Hollow also used the Vesper Abbey scene and opened its Reliquary, yet earned 7,633 XP with a Lord ending. The pass-2 logs don't isolate how much of the kill difference each act, enemy mix or build contributed. The new proof records kills and XP by act and enemy kind, the Act III bonus, peak population, depth, place payouts and XP withheld. [Battle timing record](../shots/r37_carry/continue/r31.txt) · [Hold director](../../Assets/Gravemarch/Core/Scripts/Battle.cs) · [Field XP sources](../../Assets/Gravemarch/Core/Scripts/FieldPlaces.cs)

**Rule.** At entry, set the target level to entry level plus `BuildData.BattlePicks(won)`. Kills and the Reliquary pay full XP up to that level, then **35%** of the excess. An award that crosses the threshold splits there. The battle banks fractional surplus in twentieths, so twenty 1-XP awards above target pay seven XP. Depth still increases the kill award before pacing. A two-level blood pact grants both promised levels, keeps partial XP and advances the hero toward the same target. A shrine card grants no levels. Arena, March, Regent and `-oldthreat` use their existing award paths at full rate. [Award and entry-budget code](../../Assets/Gravemarch/Core/Scripts/BattlePlaces.cs)

This keeps the reward for a strong finish and leaves kills below target at full value across fields. There is no catch-up multiplier. The opening deficit was measured with sword and Bulwark on Iron-only Home. Changing early income now would also accelerate the intended crowd-skill opening.

### Replay of the five pass-2 wins

Start at level 1 with zero XP. Keep the recorded raw income, including the depth bonus and any chest, and feed each new exit into the next entry. For these wins there was no level-granting pact. Full-rate room is `CumXp(entry level + target picks) − CumXp(entry level) − entry partial XP`. Credit the smaller of income and room, plus seven twentieths of any surplus rounded down. Whole XP left on the bar carries into the next battle. The surplus fraction starts at zero each battle. [Fresh report](runs/aa9486441b6c46cb91fed1de757a153b/fresh.txt) · [Continue report](runs/aa9486441b6c46cb91fed1de757a153b/continue.txt)

| Battle | Province (depth) | Raw XP | Replayed entry (level + XP) | Full-rate room | Credited XP | Replayed exit (level + XP) | Pass-2 picks | Replay / target |
|---:|---|---:|---:|---:|---:|---:|---:|---:|
| 1 | Cold Harrow (1) | 1,566 | 1 + 0 | 2,790 | 1,566 | 9 + 266 | 8 | 8 / 12 |
| 2 | Emberford (2) | 5,942 | 9 + 266 | 4,624 | 5,085 | 17 + 461 | 9 | 8 / 8 |
| 3 | Graven Hollow (2) | 7,633 | 17 + 461 | 6,539 | 6,921 | 24 + 382 | 7 | 7 / 7 |
| 4 | Hollowfane (3) | 8,153 | 24 + 382 | 7,218 | 7,545 | 30 + 327 | 6 | 6 / 6 |
| 5 | Vesper Abbey (3) | 14,975 | 30 + 327 | 8,073 | 10,488 | 37 + 1,015 | 11 | 7 / 6 |

The independent managed XP loop reproduced every entry, credited amount and exit with award sizes of 1, 13, 630 and one lump per fight. These are conditional estimates. A new player run will change the offers, kill rate and potentially the route.

## Pass-1 measurements and pass-2 calibration (historical)

The dispatcher’s seed-1 player finished all five pass-1 proof phases at 1600 × 900. These four Hold wins came from the fresh and Continue phases. Picks count levels earned. The separate build-card count in each report includes two pre-Rules shrine cards per battle. [Fresh report](runs/0e16ad5350cb47fcae258042eec42087/fresh.txt) · [Continue report](runs/0e16ad5350cb47fcae258042eec42087/continue.txt)

| Battle | Province | Depth | Level in → out | Level picks | Target | Earned XP including depth bonus |
|---:|---|---:|---:|---:|---:|---:|
| 1 | cold_harrow | 1 | 1 → 10 | 9 | 12 | 2,187 |
| 2 | emberford | 2 | 10 → 22 | 12 | 8 | 7,114 |
| 3 | graven_hollow | 2 | 22 → 33 | 11 | 7 | 8,755 |
| 4 | hollowfane | 3 | 33 → 42 | 9 | 6 | 8,787 |

**Opening target.** Twelve levels cost 2,790 XP, about 2,800. The Iron-only Home run used the sword and Bulwark, with no crowd skill offered. Its 2,187 XP buys ten picks on the new curve and leaves 212 XP at level 11. The historical opening with a crowd skill was about 3,600 XP. That buys twelve and leaves 810 XP at level 13. Both the midpoint and that stronger opening fit below the 3,640 XP threshold for a thirteenth pick. The Domains merge changes which opening the bot can actually play.

**Carried build.** Battle 2 gets an 8-pick budget of 6,800 XP, 4.4% below its 7,114 observation. Battle 3 gets 8,400, 4.1% below 8,755. Battle 4 gets 8,400, 4.4% below 8,787. This modest allowance accounts for potentially slower kills as the build gains fewer levels. At the midpoint, battle 2 actually starts three levels higher than the recorded run and finishes one lower. Battles 3 and 4 both start and finish lower.

### Normal XP thresholds used in pass 2

The cost is charged at the current level. Cumulative XP starts at zero at level 1. The last column is the minimum total at each listed exit level.

| Battle | Level range charged | XP per pick | Picks per battle | XP per battle | Exit levels | Cumulative XP at those levels |
|---|---|---:|---:|---:|---|---|
| 1 | 1–12 | 35 × level + 5 | 12 | 2,790 | 13 | 2,790 |
| 2 | 13–20 | 850 | 8 | 6,800 | 21 | 9,590 |
| 3 | 21–27 | 1,200 | 7 | 8,400 | 28 | 17,990 |
| 4–5 | 28–39 | 1,400 | 6 | 8,400 | 34, 40 | 26,390 · 34,790 |
| 6–8 | 40–54 | 1,680 | 5 | 8,400 | 45, 50, 55 | 43,190 · 51,590 · 59,990 |
| 9–14 | 55–78 | 2,100 | 4 | 8,400 | 59, 63, 67, 71, 75, 79 | 68,390 · 76,790 · 85,190 · 93,590 · 101,990 · 110,390 |
| 15–20 | 79 onward | 2,800 | 3 | 8,400 | 82, 85, 88, 91, 94, 97 | 118,790 · 127,190 · 135,590 · 143,990 · 152,390 · 160,790 |

Battle 5 uses the same allowance as battle 4. The 5/4/3 bands divide the observed plateau, discounted to 8,400 XP per clear, by the desired pick count. There are four measured battles. Route, Home Domains, gear, shrine changes and kills still affect actual pace. The 20-step schedule gives 96 picks. The current Wide map has Home plus 19 fights, giving 93 scheduled picks on a full clear.

**Replay with partial XP carried.** Paying 2,800 / 6,800 / 8,400 / 8,400 / 8,400 reaches levels 13 / 21 / 28 / 34 / 40 with 10 XP left after each. Keeping the same 2,800 opening and substituting the three observed later totals reaches the same levels with remainders 10 / 324 / 679 / 1,066 / 1,066. Battle 5 uses the extrapolated 8,400 in both replays. Feeding in the four original totals including the sword-only opening gives 10 / 9 / 8 / 6 picks and also reaches level 34. These are arithmetic replays. The next native report measures the changed kill rate.

### Encounter budgets used in pass 2

- Ordinary Hold kills keep their 20% depth bonus per step beyond depth 1, accumulated in fifths. The reported XP already includes that premium. The historical `-oldthreat` comparison uses its original 50 × level cost and unscaled Hold kills.
- Arena, March and Regent derive their budget from `CumXp(entryLevel + BattlePicks(provincesTaken)) - CumXp(entryLevel)`. A full payout keeps the entry’s partial XP. Integer thresholds and the difference between current and entry XP use 64-bit arithmetic.
- Arena splits its budget across the existing waves and bodies. When waves overlap, XP on the field and in the spawn queue counts toward the next wave’s allocation. March pays the existing wall, road and guardian weights of 14 / 10 / 60 against a reference clear of 3,100 weight. It now carries the integer remainder, so exactly 3,100 weight pays exactly one entry budget. Skipped bodies can reduce both payouts.
- The Regent’s court distributes its entry budget by elapsed time through 190 seconds, debits XP on living court members and retains the existing 12.5/12 allowance for escapes. The actual earnings depend on kills before the cutoff.
