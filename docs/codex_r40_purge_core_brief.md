# Round 40 Purge, lane CORE (copy E:\Projects\Gravemarch_lanes\quick, branch round37)

The owner replaced the Hold with a new battle kind, the Purge. Fable's build brief is `docs/briefs/r40_purge_build.md`:
read all of it. You are its **Lane 1: Core** (section 5), carrying on from the round 40 BATTLE1 work you did in this copy
(now merged: placed packs, patrols, aggro, own-pack alert, leash, refill, `WakeField`). Build sections 1 and 4 and every
Lane 1 proof. The owner confirmed the name "Purge", the HUD's dead-left count and the Reaping counting from the captain's arrival (owner decisions). Fable's defaults for the other open questions in section 6 are the decisions for now (the last 8 come to you,
guarded shrine, Warden/elites standing, calls on the captain's health, the count goes up on calls, summoned pay XP in
the same budget, captain first then the Lord's duel, the 3:30 floor is fine, road fields keep their size).

The seam (Core A, already in this copy's round37; `git log -3`): `Battle.purge`, the `PurgeTick(dt)` hook and its stub in
`BattlePurge.cs`, the empty `BattlePlan` fields (`Roll`, `Standing`, `PackMin`, `PackMax`, `PackSpacing`, `Calls`,
`CallSize`, `Beat.share`, `Beat.placed`), and the contract members `GameState.FieldLeft`, `FieldRoll`, `CaptainCame`,
`LastPacks`, `KindWord`, `GameEvents.CaptainCall`. You write `FieldLeft`, `FieldRoll`, `CaptainCame`, `LastPacks` and raise
`CaptainCall`. The PLAN lane fills the BattlePlan values in another copy at the same time: until it merges, read them
through the plan and fall back to section 1's battle 1 and battle 4 numbers in your own test-only argument (e.g.
`-purgefake`) when the plan leaves them 0.

## Files you own
`Battle.cs`, `BattlePurge.cs`, `BattleOpening.cs`, `Horde.cs`, `Enemy.cs`, new `Core/Scripts/AutoPilotR40Purge.cs`, new
`Core/Editor/GMR40Purge.cs`, and your round 40 files (`AutoPilotR40Battle1.cs`, `GMR40Battle1.cs`, the field-packs code
you wrote). Do NOT touch `BattlePlan.cs`, `Campaign.cs`, `CampaignRules.cs`, `BattleRules.cs`, `Reaping.cs`,
`BattlePlaces.cs`, `FieldPlaces*.cs`, `Progression.cs` (PLAN lane), scenes or `World/` (FIELDS lane), `UI/`, `Audio/`,
`BattleSky.cs` (SIGNALS lane), the contract (Core A).

## Proofs (the brief's Lane 1 list; the lead's must-haves first)
Player build `Builds\Player_r40_purge_core\`, 1920x1080, under docs\shots\round40\purge\core\. `[Purge]` log lines Core
A can grep. 5 bot runs each of battle 1 and battle 4 on Cold Harrow, battle 1 on Vesper Abbey:
- total time (5:30-7:30 for the bot); the 75% time (3:15-5:00); the captain's life (60-120 s); cleanup (< 75 s);
- gaps between fights in the quiet: mean 5 s or less, no more than a third over 8 s, none over 12 s;
- the largest pull (3 in battle 1, 6 in battle 4); most chasing at once in battle 1's quiet (4);
- nothing placed within 22 m or on screen after the start; nothing woken from off screen;
- level-ups in battle 1 (9-12); kills to win vs the table;
- fps with 104 standing on the 100 m field (after FIELDS merges Core A reruns this; write a runner that can force 104
  standing on today's field too): 60 average, 1% low 50+;
- shots at 0:05, 2:00, the captain's arrival, a call, the last 8 coming; a 15 s frame sequence of one pull.
Write the code, the runners and `docs/r40_purge_core_commands.md`, then report.

Core A notes:
- The seam actually landed as: contract members (commit 3c2e0a1) and the BattlePlan fields Roll, Standing, PackMin, PackMax, PackSpacing, Calls, CallSize, KillsToWin, Beat.share, Beat.placed (commit 543d31f). The `Battle.purge` flag, the `PurgeTick(dt)` hook in Battle.Update and `BattlePurge.cs` are the CORE lane's to add (it owns Battle.cs); the PLAN lane must not touch Battle.cs.
- Already merged in round37: the round 40 Battle1 lane (`FieldPacks.cs`, placed packs, aggro, leash, refill, WakeField, AutoPilotR40Battle1), the HUD and Purge Signals lanes (HUD reads FieldLeft/KindWord), and the Fields lane (Cold Harrow and Gallows Heath grow to 100 m in the build preparation via R40Grow, then R40Edges).
- Build your proof player with your own Core A-style editor method: the round 39 preparation (`GMCoreBuildR36.Prepare(); Gravemarch.WorldEditor.R37Gate.Build(); GMCoreBuildR38.IncludeMapArt(); GMAudioAudit.Check(); GMAudioR37Quick.CheckMenu(); GMUIPrefabCheck.Run(); RulesR37Build.SaveChecks();`), then `Gravemarch.WorldEditor.R40Grow.Build(); Gravemarch.WorldEditor.R40Edges.Build(); GMR40Hud.Prepare();`, then `GMCoreBuild.BuildExe`. See `Core/Editor/GMR40EdgesCoreA.cs` and `Core/Editor/GMR40HudCoreA.cs`.
- Never keep state in the project's `Temp\` (Unity deletes it on exit): use `Logs\`. Disk space is tight: one proof player per lane; reuse the round 39 numbers already measured instead of staging a copy of the owner's Build\ (do NOT copy Build\).
- Shots: put them under `docs\shots\round40\purge\<lane>\` as before (Core A collects the final ones).

## Standing rules (verbatim from docs/briefs/r38_round.md)
- Unity 6000.6.5f1 URP. Unity only through `Tools/RunUnity.ps1` (in a lane copy: the copy's own script with
  `-projectPath` set to the copy), one Unity per copy, `-logFile` inside that copy.
- Never build or launch while `Gravemarch.exe` runs from `E:\Projects\Gravemarch\Build\` or `Build_previous\`.
- Test runs: `-savedir` inside the copy, never the owner's LocalLow save. Never send keys or clicks to other windows.
- No junctions or symlinks; nothing written outside the copy. Debug/proof code must not build paths with
  `Application.dataPath + "../../.."` (it escapes the project when run from `Build\`).
- Delete nothing you didn't create; list a folder before removing it; absolute paths only.
- Owned assets only (Gamemaster Pro Sound Collection for sounds). Serious tone, never grey. Red only for
  elites/captains/bosses/Lords, magenta only for the enrage, pale gold for lit ground. Plain in-game text, every
  control labelled, no "Host".
- Do not run the old World builders (`BattleBuilder`, `HeathBuilder`, `MarchBuilder`, `TerraceBuilder`).

## Round 40 rules from the lead (docs/briefs/r40_round.md)
- The owner is very unhappy with polish. Every fix must look finished in the player build, at 1920x1080 and 1280x720
  for UI. UI keeps the existing textured component art (B2 map, round 37 HUD sprites, frames, plates, buttons): no flat
  colour fills, no text overflow. Side-by-side before/after shots for every UI change (render "before" FIRST from the
  unchanged build).
- Plain in-game text: say what you get now, no rank numbers, no "at rank 3" teasers, every control labelled.
- Near-miss tuning is fine; add no rules just to hit a number.

## How this round works
- You cannot run Unity from your sandbox. Core A (Claude Opus) runs Unity for you and reads the logs and shots. So:
  write the code AND the proof runners (editor methods and/or `-autotest` bot paths that write plain log lines and
  PNG shots), then write `docs/r40_<lane>_commands.md` in this copy listing the exact PowerShell commands Core A must run
  (RunUnity.ps1 calls with `-Method`, player builds to `Builds\Player_r40_purge_<lane>\Gravemarch.exe` inside this copy, and
  player launches with their arguments, `-savedir` inside this copy and `-logFile` inside this copy), in order, with
  the log lines or files each one should produce and the pass numbers to check. Core A will resume you with the
  results. Keep commands non-interactive (batchmode/`-autotest`, no clicks needed). Player windows are visible
  (not -batchmode) for shots; at most one player window per command block.
- Shots go under `docs\shots\round40\<lane>\` in this copy. Player-build shots at 1920x1080 unless a size is named.
- Round 39's runners and commands are good models: `docs/r39_*_commands.md`, `Core/Editor/GMR39*.cs`,
  `UI/Editor/GMR39Map.cs`, `UI/Scripts/GMMapShots.cs`, `Core/Scripts/AutoPilotR39*.cs`. Reuse them; copy, don't edit
  them unless your lane owns them.
- Read the code before changing it. `Core/Contracts/GameContract.cs` is read-only for you (Core A owns it). If you need
  a contract member that is not there, stop and ask in your report.
- Other lanes run at the same time in other copies and own other files (listed below). Never edit a file another lane
  owns. New proof/bot code goes in NEW files named for your lane (e.g. `AutoPilotR40<Lane>.cs`, a partial of
  AutoPilot; `Core/Editor/GMR40<Lane>.cs`).
- Lanes this phase (the Purge, `docs/briefs/r40_purge_build.md` section 5): CORE (copy `quick`), PLAN (copy `rules`),
  FIELDS (copy `carry`), SIGNALS (copy `domains`). The round 40 notes 1-10 work is already merged into round37.
- Line endings: keep each file's existing line endings. Do not touch `.mat`, scene or prefab files you do not need.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
