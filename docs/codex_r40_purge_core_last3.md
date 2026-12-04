The second tuning pass is ready for Core A’s `-Stage Tune` rerun. **The 5–6 minute hunt and 60–120 second captain life still need player measurements.**

The captain now makes 14 calls at 4.5× his original HP. Each call can refill a six-soldier front rank that intercepts hits while he withdraws. The proof logs how many calls he made alive and how many hits guards intercepted.

Cold Harrow battle 1 keeps its 144-body roll and four-enemy pull limit. Battle 4 rises from 264 to 276, and Vesper Abbey battle 1 rises from 128 to 156. The runner now allows Unity editors on other identified projects. It still refuses any Gravemarch player, an editor on this copy, or an editor whose project it cannot identify.

**Files changed:** `Battle.cs`, `BattlePlan.cs`, `BattlePurge.cs`, `Enemy.cs`, `Horde.cs`, `AutoPilotR40Purge.cs`, the [proof runner](./docs/shots/round40/r40_core_run.ps1), and the [runbook](./docs/r40_purge_core_commands.md).

**Validation:** Roslyn compiled the player, editor, and editor tools. All 31,902 plan, XP, and call checks passed across 1,440 encounter variants, along with 24 guard checks, 16 runner process checks, and `git diff --check`. Unity and the player were not launched.