# Round 37 carry calibration

## What the player earned

The dispatcher’s seed-1 player finished all five pass-1 proof phases at 1600 × 900. These four Hold wins came from the fresh and Continue phases. Picks count levels earned. The separate build-card count in each report includes two pre-Rules shrine cards per battle. [Fresh report](runs/0e16ad5350cb47fcae258042eec42087/fresh.txt) · [Continue report](runs/0e16ad5350cb47fcae258042eec42087/continue.txt)

| Battle | Province | Depth | Level in → out | Level picks | Target | Earned XP including depth bonus |
|---:|---|---:|---:|---:|---:|---:|
| 1 | cold_harrow | 1 | 1 → 10 | 9 | 12 | 2,187 |
| 2 | emberford | 2 | 10 → 22 | 12 | 8 | 7,114 |
| 3 | graven_hollow | 2 | 22 → 33 | 11 | 7 | 8,755 |
| 4 | hollowfane | 3 | 33 → 42 | 9 | 6 | 8,787 |

**Opening target.** Twelve levels cost 2,790 XP, about 2,800. The Iron-only Home run used the sword and Bulwark, with no crowd skill offered. Its 2,187 XP buys ten picks on the new curve and leaves 212 XP at level 11. The historical opening with a crowd skill was about 3,600 XP. That buys twelve and leaves 810 XP at level 13. Both the midpoint and that stronger opening fit below the 3,640 XP threshold for a thirteenth pick. The Domains merge changes which opening the bot can actually play.

**Carried build.** Battle 2 gets an 8-pick budget of 6,800 XP, 4.4% below its 7,114 observation. Battle 3 gets 8,400, 4.1% below 8,755. Battle 4 gets 8,400, 4.4% below 8,787. This modest allowance accounts for potentially slower kills as the build gains fewer levels. At the midpoint, battle 2 actually starts three levels higher than the recorded run and finishes one lower. Battles 3 and 4 both start and finish lower.

## Normal XP thresholds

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

## Encounter budgets

- Ordinary Hold kills keep their 20% depth bonus per step beyond depth 1, accumulated in fifths. The reported XP already includes that premium. The historical `-oldthreat` comparison uses its original 50 × level cost and unscaled Hold kills.
- Arena, March and Regent derive their budget from `CumXp(entryLevel + BattlePicks(provincesTaken)) - CumXp(entryLevel)`. A full payout keeps the entry’s partial XP. Integer thresholds and the difference between current and entry XP use 64-bit arithmetic.
- Arena splits its budget across the existing waves and bodies. When waves overlap, XP on the field and in the spawn queue counts toward the next wave’s allocation. March pays the existing wall, road and guardian weights of 14 / 10 / 60 against a reference clear of 3,100 weight. It now carries the integer remainder, so exactly 3,100 weight pays exactly one entry budget. Skipped bodies can reduce both payouts.
- The Regent’s court distributes its entry budget by elapsed time through 190 seconds, debits XP on living court members and retains the existing 12.5/12 allowance for escapes. The actual earnings depend on kills before the cutoff.
