# Round 37 Carry calibration

The baseline batch editor exited with code 198 before it could build a reference player. The measurements below come from bot runs already recorded in this copy. The old level curve charged 40 times the current level per pick, so a reported whole level L bounds earned XP to [20 L (L - 1), 20 L (L + 1) - 1] when the run started at level 1. An interval below means the surviving record omits the XP remainder.

| Depth | Historical bot observation | Old XP | Evidence in this copy |
|---|---|---:|---|
| 1 | Cold Harrow, two plain six-minute Hold wins, seeds 1 and 3 | 3,614 and 3,814 exact | docs/core_c_state_r22.md, sections 4–5 |
| 2 | Graven Hollow, standing bot won at level 16 at 6:00 | 4,800–5,439 | docs/core_state_r32.md, item 3. The small Vesper field brought extra enemies to a stationary hero. Earlier level-12 and level-14 Graven Hollow wins also appear in docs/player_docs/shots/round17core/four.log and four_prev.log. |
| 3 | Hollowfane, winning standing bot at level 14 at 6:00. The ground-following bot won at level 17 on seed 1 and lost on seeds 2 and 3. | 3,640–4,199 standing, 5,440–6,119 following grounds | docs/core_state_r32.md, item 3. These runs had the round-32 grounds enabled. Round 36 defaults them off. |
| 4 | Marrowgate, tier-2 Tempered set won at level 14, bare run died at level 1. A separate 391-second Marrowgate win started with three test-granted L5 abilities and ended at level 16. | 3,640–4,199 geared, 4,800–5,439 in the assisted run | docs/core_state_r19.md, tier-2 section, and docs/player_docs/shots/round17core/fps_t3.log. Marrowgate now hosts a March. |

**First band.** Charging 45 L through level 12 costs 3,510 XP over the first 12 picks and reaches level 14 at 4,060 cumulative XP. Both exact plain depth-1 samples therefore buy 12 picks, with 104 and 304 XP carried onward. These are replays of recorded XP amounts on the curve. Removing the hand and carrying upgrades can change the bot's actual kills.

**Depth premium.** Each additional depth adds 20% to ordinary Hold kill XP after the Act and optional lit-ground adjustments. Fifths accumulate across kills. At depths 1, 2, 3 and 4, 100 one-XP bodies pay 100, 120, 140 and 160 XP. Reliquary XP and pact levels keep their authored awards. Arena, March and Regent use their own entry-relative budgets.

| Battle | Entry → exit | Level picks | XP for the band at that entry |
|---|---|---:|---:|
| 1 | 1 → 13 | 12 | 3,510 |
| 2 | 13 → 21 | 8 | 4,400 |
| 3 | 21 → 28 | 7 | 4,900 |
| 4–5 | 28 → 34 → 40 | 6 each | 5,580 each |
| 6–8 | 40 → 45 → 50 → 55 | 5 each | 6,400 each |
| 9–14 | 55 → 59 → 63 → 67 → 71 → 75 → 79 | 4 each | 7,280 each |
| 15–20 | 79 → 82 → 85 → 88 → 91 → 94 → 97 | 3 each | 7,920 each |

**Later bands are provisional.** The copy's Wide map has 2 neighbours at depth 1, 5 provinces at depth 2, 6 at depth 3, 5 at depth 4 and the Regent at depth 5. With similar kill counts, 3,640–5,439 base kill XP becomes about 4,368–6,527 at depth 2 and 5,824–8,702 at depth 4. Place awards, different starting gear, enemy density, route and the carried hero's kill rate change that comparison. A second shallow Hold paying 3,614 XP from level 13 plus the 104-XP remainder buys six picks against a target of eight. This illustrates route sensitivity. It is not a round-37 bot result.

**Fixed budgets.** The budget equals the cumulative-XP difference between the entry level and entry level plus the scheduled picks. The starting remainder survives a full payout. Arena keeps the old wave progress weights and assigns rounding to the last spawned body. The Regent uses the same elapsed-time target and living-court subtraction, including the existing 12.5/12 allowance for escaped bodies. March preserves the 14/10/60 wall, road and guardian weights. Its normalization uses 3,100 old-weight XP per normal clear, from three recorded wins at 3,173, 3,144 and 3,013 XP (docs/core_state_r23.md). A faster route can finish short and a fuller clear can earn more. Pursuers and raised corpses pay zero.

The 20-step reference spends 96 level picks. The present Wide map contains Home and 19 attackable provinces. A full clear at the first 19 scheduled awards would give 93 picks and level 94. The Hold economy has no hard win-count award or level cap.
