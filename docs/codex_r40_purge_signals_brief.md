# Round 40 Purge, lane SIGNALS (copy E:\Projects\Gravemarch_lanes\domains, branch round37)

The owner replaced the Hold with a new battle kind, the Purge. Fable's build brief is `docs/briefs/r40_purge_build.md`:
read all of it. You are its **Lane 4: Signals** (section 5). This copy now holds round 40's merged MAP and HUD work (the
new province card, the small QuestCurrent goal plate at the top left, the boss bar from `GameState.HudBoss`): build on
them, keep their art and their text-fit rules. Build the Lane 4 list:
- The goal plate in a Purge: "PURGE THE FIELD" and the count "Dead left: N" (from `GameState.FieldLeft`), on the existing
  textured plate; the count goes up when the captain calls. No timer.
- The shown kind word on the map card and tags from `GameState.KindWord` (in code and saves the kind stays "Hold").
- Lines (Banner, about 3 s): "A Bone Captain comes from the east." (the direction from the Herald), "The captain calls the
  dead.", "The last of them come.", "The field is yours."
- The horn only for the captain and the Lord in a Purge. A bone-rattle (Gamemaster Pro Sound Collection) and a short
  pale flash on the ground at each `GameEvents.CaptainCall`.
- The shrine marker shows its guards left ("3 / 8"); edge markers for the last packs (`GameState.LastPacks`).
- The sky needs no change if it follows `ActIndex` (check; Act 2 at 40% dead and Act 3 at the captain come from Core).
The owner confirmed the name "Purge" and the dead-left count (owner decisions); the count goes up on calls (Fable's default).
The CORE lane writes `FieldLeft`, `FieldRoll`, `CaptainCame`, `LastPacks` and raises `CaptainCall`; the PLAN lane writes
`KindWord`. Until they merge, add a test-only `-purgefake` in your own new file that drives those members so your shots
work.

## Files you own
`UI/Scripts/GMBattleHud.cs`, `GMBannerView.cs`, `GMPlaceMarkers.cs`, `GMObjectiveMarker.cs`, `UI/Editor/GMUIBuilderBattle.cs`,
the map files (`GMMap*.cs`, `GMConquest*.cs`, `GMMapWords.cs`, `GMProvinceTag.cs`, `GMRuleMarkers.cs`),
`Core/Scripts/BattleSky.cs`, `Audio/**/GMAudio*.cs`, new `UI/Editor/GMR40Signals.cs`, new `Core/Scripts/AutoPilotR40Signals.cs`.
Do NOT touch Battle*.cs (other than BattleSky), Horde/Enemy (CORE), BattlePlan/Campaign/Progression (PLAN), scenes/World
(FIELDS), the contract (Core A).

## Proofs (Lane 4 list; player build `Builds\Player_r40_purge_signals\`, docs\shots\round40\purge\signals\)
Side-by-side HUD shots at 1920x1080 and 1280x720 against the round 40 HUD (before = this copy's build before your change),
text inside its plate; the count before and after a call; each line on screen; the map card and a tag with the new word.
Write the code, the runners and `docs/r40_purge_signals_commands.md`, then report.

Core A notes: the seam in this copy is the contract part only (commit above): the Battle.purge hook and BattlePlan fields land later with the CORE lane; work only through the contract and your -purgefake. The HUD lane's files are merged: GMR40Hud.cs (Prepare edits GMUIRoot in the build) and GMR40HudCoreA.cs (the Core A build method; copy its pattern for your player build: the round 39 preparation without R37Gate.Build, then GMR40Hud.Prepare, then your changes, then BuildExe). Never keep state in the project's Temp\ (Unity deletes it on exit): use Logs\.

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
