Cold Harrow now starts with **12 placed packs and 20 bodies**, including the Bone Captain and two guards. The 30-second wake starts the clock and leaves the packs waiting. The bot walks to fights, and carried skills skip unaggroed targets. Soldier HP and hero damage retain their round 39 values.

Refills start offscreen at least **25 m** from the hero, with **28 alive** at most. Placed soldiers award **18 XP** as the starting value for the nine-to-ten-level target.

**Files changed:** `Battle.cs`, `BattleOpening.cs`, `BattlePlan.cs`, `Enemy.cs`, `Hero.cs` and `Horde.cs`. Added `FieldPacks.cs`, `AutoPilotR40Battle1.cs`, `GMR40Battle1.cs`, their Unity metadata and the [Core A runbook](E:/Projects/Gravemarch_lanes/quick/docs/r40_battle1_commands.md).

**Verified locally.** Roslyn compiled the player code, editor code and round 39 measurement observer. All six PowerShell blocks parsed, and `git diff --check` passed. An offline comparison against the shipped assembly confirmed Cold Harrow’s six-minute ending and matching peak settings and event schedules for battles 2, 3 and 5.

**Pending Core A’s player runs:** screenshots, films, ten-start visibility, five-run combat and XP measurements, wins, and live regression results. The runbook captures the pristine round 39 shots first, then adds the observer to a staged copy for counters the original player does not log.