# Round 37: the Pale Regent's health (Fable, 2026-11-26)

_Owner note 7: "the hp on pale knight is absurdly high". Design only. Numbers below are read from the code and from the
round 36 bot run; nothing was played or measured by me._

## The number

**Night tier: 72,000 health, fixed.** Today's bot run had 149,688, so this is a little under half.

**Target:** he dies **45 to 60 seconds after his last banner falls** (today: 139 s). Accept 40 to 65 s in the proof.

## Why it felt absurd (two causes)

1. **His health grows with every province you hold.** `BattleRegent.cs` gives him 4.2 times a Lord's health, and a
   Lord's health (`Battle.LordHp`) is `330 x (1 + 0.35 x DK) x 45`, where `DK` is the larger of "steps from Home minus 1"
   and "0.75 x provinces taken". The hero starts every battle at level 1, so the hero does not grow with it.

| Provinces taken before the Keep | Regent's health today |
|---|---|
| 0 to 5 (the bot's test run) | 149,688 |
| 8 | 193,347 |
| 12 | 258,836 |
| 18 (the whole map) | 357,068 |

   The owner, playing a real conquest, very likely met a much bigger number than the bot did.
2. **Even the smallest number is too big.** Bot run, round 36 final build (`docs/shots/round36/final_build/boss_palekeep/report.txt`,
   greatsword, seed 1):

| Moment | Hero level | Damage to the Regent |
|---|---|---|
| Duel 1 (30 s) | 4 to 5 | 7% = 10,478, about 350 a second |
| Duel 2 (30 s) | 8 to 10 | 10% = 14,969, about 500 a second |
| Final fight (banner 3 fell at 2:49, he fell at 5:08) | 12 to 13 | 124,241 in 139 s, about 890 a second |

## What 72,000 does (same bot, same damage)

| Moment | Today | With 72,000 |
|---|---|---|
| Duel 1 | 7% | about 15% (10,500) |
| Duel 2 | 10% | 20%, the cap (14,400), reached at about 29 s |
| Left for the final fight | 124,241 | about 47,100 |
| Final fight | 139 s | about 53 s; a little less once auto-attacks favour him (note 6) |
| Whole battle | 5:08 | about 3:40 |

The duels now bite: the player sees a third of his bar gone before the final fight starts.

## For the quick fix (Codex Combat, this build)

- Regent health = **72,000 x the tier factor** (table below). **Take `DK`, depth and provinces taken out of his health.**
- His blows: fix them too, at what the bot run used (`DuelDmg` at `DK` 4 = x1.6). Today they also grow with provinces
  taken.
- Leave alone: the three bearers, the 30 s duels, the 20% cap per duel, the court, his spells.
- **Proof:** Pale Keep bot win; the log line "final fight N s". If N is outside 40 to 65, set health to
  `72,000 x 50 / N` once and run again. Also run it once with a different depth or provinces-taken value (the test override in `GM.cs`) to show the number no longer moves.

## Per tier (progression_design.md section 8: "strength fixed per tier")

| Tier | Factor (today's `TierHp`) | Regent's health |
|---|---|---|
| Night | x1.0 | 72,000 |
| Storm | x1.6 | 115,000 |
| Eclipse | x2.4 | 173,000 |

- One number per tier. Nothing else moves it: not provinces held, not depth, not skulls, not the hero's level.
- Today his spawn line does not apply `TierHp` at all (only his court gets it). It must.
- Storm and Eclipse heroes wear better gear, so the same 45 to 60 s target should hold. Check each tier with a bot in
  that tier's gear; the factor is the thing to tune, not the rule.

## With a carried level (step 6, Codex Rules)

72,000 is right for **today's** game, where the hero reaches level 13 inside the Keep. Once level and cards carry, the
hero arrives far stronger, so the Night number must be set again. The rule stays the same; only the measuring hero changes.

- **Reference hero:** one who took most of the map: **14 provinces, level 79** (the picks table), worn gear from that run.
- **Measure** that bot's damage per second on the Regent in the final fight: call it `D`.
- **Night health = 100 x D.** (Each duel takes its capped 20% in about 20 s; the last 60% takes 60 s.) Storm and
  Eclipse = that x1.6 and x2.4.
- **What the player feels:** with most of the map, about a minute after the last banner. Going straight for him
  (4 or 5 battles, level about 34) the same health takes several minutes under his spells: you arrive weak, as the
  design says, and the answer is to take more provinces.
- I have no measured damage for a level-79 hero, so I give no number for step 6. Do not guess one; measure it.

## If the owner wants a longer boss battle later

Add a fourth bearer or a new attack. Do not add health back.
