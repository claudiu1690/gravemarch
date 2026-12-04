# Round 40 Purge, lane PLAN (copy E:\Projects\Gravemarch_lanes\rules, branch round37)

The owner replaced the Hold with a new battle kind, the Purge. Fable's build brief is `docs/briefs/r40_purge_build.md`:
read all of it. You are its **Lane 2: Plan** (section 5). Build section 2 (and section 1's numbers table as plan data)
and every Lane 2 proof. The owner confirmed the name "Purge", the HUD's dead-left count and the Reaping counting from the captain's arrival (owner decisions). Fable's defaults for the other open questions in section 6 are the decisions for now (guarded shrine
with 8 guards, Warden and elites standing, summoned pay XP inside the same budget, captain first then the Lord's duel,
the Reaping from the captain's arrival, the name "Purge").

The seam (Core A, already in this copy's round37; `git log -3`): the empty `BattlePlan` fields (`Roll`, `Standing`,
`PackMin`, `PackMax`, `PackSpacing`, `Calls`, `CallSize`, `Beat.share`, `Beat.placed`), `Battle.purge`, and the contract
members (`GameState.KindWord` is yours to write: "Purge" in one place; `CaptainCame` is written by Core and read by your
Reaping). The CORE lane (copy `quick`) builds placing, aggro, leash, second line, the 75% count, the captain's arrival and
calls, the last ones and the win in `BattlePurge.cs`; it reads your values. Agree through the fields only.
- XP: only the progress source changes (kills so far / kills to win instead of the clock), `SetEntryXpBudget` unchanged;
  write "kills to win" where Core can read it (a plan field), or tell Core A the member you need.
- Narrow fields (Vesper Abbey, Cinderwick): section 3's narrow table.
- March, Arena and the Pale Keep plans print unchanged from round 39.

## Files you own
`BattlePlan.cs`, `Campaign.cs`, `CampaignRules.cs`, `BattleRules.cs`, `Reaping.cs`, `BattlePlaces.cs`, `FieldPlaces.cs`,
`FieldPlacesLib.cs`, `Progression.cs`, new `Core/Editor/GMR40Plan.cs`, new `Core/Scripts/AutoPilotR40Plan.cs`. Do NOT
touch `Battle.cs`, `BattlePurge.cs`, `BattleOpening.cs`, `Horde.cs`, `Enemy.cs` (CORE), scenes/`World/` (FIELDS),
`UI/`, `Audio/`, `BattleSky.cs` (SIGNALS), the contract (Core A). If the Second Surge map line lives in a map file, write
the exact line for the SIGNALS lane into your report.

## Proofs (Lane 2 list)
Bot runs with `-plan`, 3 seeds, logs under docs\shots\round40\purge\plan\: for battles 1 to 7 print roll, standing,
packs, placed named enemies, calls, kills to win; each army, event, risk and skull count shows its change from the
brief's table; a Lord province plan ends in the duel after an empty field; no beat in a Purge has a clock time; March
and Arena plans print unchanged from round 39 (diff against a round 39 print from the unchanged build).
Write the code, the runners and `docs/r40_purge_plan_commands.md`, then report.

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
