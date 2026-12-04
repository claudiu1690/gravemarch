Implemented Decision B across `BattlePlan.cs`, `BattlePurge.cs`, `Battle.cs`, `BattlePlaces.cs`, `FieldPacks.cs`, `Horde.cs`, and `AutoPilotR40Purge.cs`.

Cold Harrow battle 1 now has **144 roll bodies**, with 44 standing at entry. Vesper Abbey starts with 18 of 128. Battle 4 has 264 on wide fields and 232 on roads. The captain makes ten health-triggered calls, has 4.5× his previous HP, and stays vulnerable while moving behind his summons. Kill XP scales to the revised ledger. Basic enemy health and damage are unchanged.

**The earlier FPS run failed because a Warden screenshot landed during the sample.** It held 104 standing at 437.43 average FPS and 200.74 FPS 1% low, but recorded `sampleShots=1`. The revised proof suppresses that camera cut.

**Validation passed.** Standalone compilation succeeded for all three runtime and editor targets. The plan, XP and call checks passed 25,550 assertions across 1,440 plans. The PowerShell dry run verified 15 accelerated hunts and exactly two normal-speed finals. `git diff --check` passed.

**Player timing remains unverified.** Core A can start with `-Stage Tune` using the [updated runner](E:/Projects/Gravemarch_lanes/quick/docs/shots/round40/r40_core_run.ps1) and [runbook](E:/Projects/Gravemarch_lanes/quick/docs/r40_purge_core_commands.md). The runner is under Git-ignored `docs/shots/` and needs explicit transfer. The separate PLAN table proof still asserts the old values.

Automatic approval review blocked removal of eight temporary compiler and probe files in [the static-check folder](E:/Projects/Gravemarch_lanes/quick/Logs/r40_purge_tune_static_1).