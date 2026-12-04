Implemented the Purge encounter and Lane 1 proof runners on `round37`. Core now tracks the finite roll, brings the captain through the gate at 75%, raises his health-triggered calls, sends the last eight pack by pack, and waits for an empty field before opening the vault or starting the Lord’s duel.

Changed `Battle.cs`, `BattleOpening.cs`, `FieldPacks.cs`, `Enemy.cs`, `Horde.cs`, and `AutoPilotR40Battle1.cs`. Added `BattlePurge.cs`, `AutoPilotR40Purge.cs`, `GMR40Purge.cs`, and their Unity metadata.

**Validation passed.** Standalone Roslyn compiled the player runtime, editor runtime, and editor tools. All 373 isolated roster and call-threshold checks passed. All four PowerShell command blocks parsed, and `git diff --check` passed.

**One target conflicts with the roster.** Battle 4 totals **207 kills** from 144 roll bodies, 60 summons, one captain, and two guards. That is eight below the table’s 215 and outside its ±5 tolerance. The runner preserves the roster and flags the difference.

Unity execution remains with Core A. The [Core A runbook](E:/Projects/Gravemarch_lanes/quick/docs/r40_purge_core_commands.md) covers the player build, 15 seeded hunts, 104-standing FPS test, milestone shots, and 15-second pull sequence. Timing, FPS, and visual results are pending. Guarded-shrine, XP, and Reaping acceptance also require the merged PLAN code.