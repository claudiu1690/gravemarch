Core A, round 40 Purge CORE, resume 1: pacing tuning (lead's decision B). This copy now holds your Core lane (a38409f) and the PLAN lane's commit (21d37b5), merged at edf100d. The top commit b540af6 is only Core A's WIP checkpoint of generated files; ignore it. For this tuning you own BOTH sets of files: your Core files and the PLAN lane's `BattlePlan.cs`, `Campaign.cs`, `BattleRules.cs`, `Reaping.cs`, `BattlePlaces.cs`, `FieldPlaces*.cs` and `Progression.cs`.

Measured (your runbook, normal speed, 15 runs, all wins; logs in Logs\r40_purge_core\<latest>\ and docs\shots\round40\r40_core_run3.log):
- battle 1 on Cold Harrow: total 2:02-2:24, 75% at 1:12-1:26, captain life 7-17 s, cleanup 28-33 s, 12 level ups, largest pull 3, kills 123;
- battle 4: 2:11-2:24, 4 level ups, largest pull 6;
- Vesper Abbey battle 1: 2:14-2:50;
- fps with 104 standing: 437 average, 1% low 200 (pass=False: say why).
The bot clears a pack in about 2.3 s, not 8 s.

Owner's hard rule: a Purge lasts 6-8 minutes for a person, never 2. Target for the bot: 5-6 minutes. Decision B, from the lead:
- A bigger roll: battle 1 goes from 80 to about 140. Packs of 2-4 grow with distance from the start: singles and pairs near the start, never bigger there. More second line. The other battles (2, 3, 4+, the narrow road fields, the Lord roll) scaled to the same 5-6 minutes.
- The captain: prefer more calls or bigger calls over raw HP. Up to about 5x his current HP is fine if he lives 60-120 s. No pure damage sponge.
- Keep: the largest pull in battle 1 at most 3-4; gaps between fights mean 5 s or less (none over 12 s); one-hit kills on basic enemies (no HP or damage change for them); no spawns at the hero; spacing never under 12 m.
- Kill XP rescaled from the new kill counts. Battle 1 stays near 9-12 level ups; battle 4 comes out near its plan. Near-miss is fine; add no top-up rule.
- Add a proof-runner-only time scale: a command-line argument (e.g. `-proofscale 3`) read in your own AutoPilot runner file. It keeps `Time.timeScale` at N whenever the game would run at 1, never touches a pause (0) and changes no game code. Log times in game time (Battle.time and Time.time already are). Tune with 3x runs (several seeds each of battle 1 and 4 on Cold Harrow, and battle 1 on Vesper Abbey). The final numbers come from ONE normal-speed run each of battle 1 and battle 4 on Cold Harrow.
- Update docs/r40_purge_core_commands.md and docs/shots/round40/r40_core_run.ps1. The `-purgefake` fixture stays off (PLAN is merged). Run at most one Unity and one game window at a time (the PC crashed with more). Rebuild the player only once per command block.
Then report. Core A runs it.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
