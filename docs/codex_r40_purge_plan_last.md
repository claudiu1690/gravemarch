Implemented Lane 2 on `round37`. Changed `BattlePlan`, `Campaign`, `BattleRules`, `BattlePlaces`, `FieldPlaces`, and `Reaping`. Added the `GMR40Plan` build method, the `AutoPilotR40Plan` proof runner, and [Core A’s PowerShell runbook](E:/Projects/Gravemarch_lanes/rules/docs/r40_purge_plan_commands.md).

**Verified locally.** Roslyn compiled the player and editor code. All 132 Purge plan checks passed across three seeds, with zero clock beats. All 252 March, Arena, and Pale Keep rows matched the unchanged round 39 binary. The XP and Reaping checks passed, and `git diff --check` was clean. [Purge receipts](E:/Projects/Gravemarch_lanes/rules/docs/shots/round40/purge/plan/managed-plan-check.txt) · [Round 39 baseline](E:/Projects/Gravemarch_lanes/rules/docs/shots/round40/purge/plan/round39-plans.txt)

**Two discrepancies need Core A’s attention.**

- Counting each required body once gives **123, 153, 173, and 207 kills** for battles 1, 2, 3, and 4 onward. The XP denominator uses those totals.
- A plain narrow battle 4 requests **38 opening bodies against 36 standing**. At battle 15, Rangers with Runner Packs, Two Captains, and two skulls request **104 bodies against a roll of 94**. The plan exposes both counts for the placement decision.

I treated the Guard’s two arriving captains as sharing one escort and one five-call sequence. The exact Second Surge map line for SIGNALS is **“The captain calls twice as many.”**

**Pending Core A:** the Unity player build, three seeded player proofs, and the live Lord-duel captures after CORE integration.