# Round 39, lane MAP (copy E:\Projects\Gravemarch_lanes\domains, branch round37)

You extend the round 38 B2 conquest map (built in round 38 from `docs/briefs/r38_map_ui.md`, option B with the B2
changes; read the round 38 commits with `git log --oneline -15` and the map code) with step 7's rows:
`docs/briefs/step7_build.md` section 6 (all of it, and its proofs). The owner's B2 pick is made and built; this is that
same lane's next job.
- The province card's reserved rows (`r38_map_ui.md` section 2.3) are filled: "Army: The Guard" and "Event: Second
  Surge", each with its line on hover.
- A "Risks" row of toggles above Attack, from battle 6: "No Shrine", "Two Captains", each with its rule and what it pays
  on hover. Labelled, off by default.
- The province tag shows a small mark when the army is not the Muster. Hover gives the army's line.
- Battles 1 and 2: no army, event or risk rows at all (the Plan lane leaves the strings empty then).

## Files you own
`UI/Scripts/GMMapScreen.cs`, `GMProvinceTag.cs`, `GMRuleMarkers.cs`, and the other B2 map files (`GMMap*.cs`, the map
parts of `GMConquest*.cs` if B2 uses them); new files `UI/Editor/GMR39Map.cs` and test-only helpers in your own new files.
Do NOT touch `Core/` (the Plan lane owns Campaign.cs, GM.cs and the save; Core A owns the contract), the battle HUD
(Signals lane) or any other lane's file.

## Data (contract, read-only for you)
`ProvinceView.army`, `armyLine`, `eventName`, `eventLine` (strings, "" = none), `risks` (offered risk names),
`riskLines` (same order: the rule and what it pays, plain words), `risksTaken` (the ones chosen), and
`GameRequests.ChooseRisks(List<string>)` (Map -> Plan; the Plan lane implements it and keeps the choice in the save).
The Plan lane fills them in another copy and is not merged yet. Add a test-only argument `-mapfake` (in your own new
file) that fills these fields with the brief's values (armies with their map lines from section 4.5, events from 4.7,
risks from 4.6 with "+50% Grave-iron from this battle" as the pay) on a spread of provinces, and answers ChooseRisks by
writing `risksTaken` when no real handler is assigned. Your UI must read only the contract, so it works unchanged with
the real Plan code.

## UI rule (owner, round 38; from r39_round.md)
Reuse the existing component art (the B2 map's and the round 37 HUD's sprites, frames, plates and buttons; see
`GMMapArt` and how round 38 included it in `GMCoreBuildR38.IncludeMapArt`); no flat colour fills; text fits at 1920x1080
and 1280x720; side-by-side shots with the current UI for every UI change. Red only for elites/captains/bosses/Lords.
Plain words, every control labelled. If you need a sprite that IncludeMapArt does not include yet, add it in your own
editor file and tell Core A (do not edit GMCoreBuildR38.cs).

## Proofs
Section 6's proofs as player-build shots at 1920x1080 AND 1280x720 (`Builds\Player_r39_map\`, `-mapfake`), under
`docs\shots\round39\map\`: a card with the Muster and no event; a card with an army and an event, each hovered; the Risks
row off, on, and hovered; a battle 1 card with none of the rows; the tag mark and its hover; side-by-sides against the
current B2 map (render the "before" shots FIRST from the unchanged build, or reuse round 38's B2 shots under
docs\shots\round38 if they match the same provinces). The save/load proof of the choice is done after the Plan merge;
make your shot runner able to do it (choose a risk, save, reload, shot) so Core A can rerun it on the merged project.
Look at how round 38 made its map shots (`GMMapShots.cs`, `GMMapContactSheets.cs`).

Write the code, the shot runners and `docs/r39_map_commands.md`, then report. Core A runs Unity and resumes you with the
compile errors and shots until the proofs pass.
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

## How this round works
- You cannot run Unity from your sandbox. Core A (Claude Opus) runs Unity for you and reads the logs and shots. So:
  write the code AND the proof runners (editor methods and/or `-autotest` bot paths that write plain log lines and
  PNG shots), then write `docs/r39_<lane>_commands.md` in this copy listing the exact PowerShell commands Core A must run
  (RunUnity.ps1 calls with `-Method`, player builds to `Builds\Player_r39_<lane>\Gravemarch.exe` inside this copy, and
  player launches with their arguments, `-savedir` inside this copy and `-logFile` inside this copy), in order, with
  the log lines or files each one should produce and the pass numbers to check. Core A will resume you with the
  results. Keep commands non-interactive (batchmode/`-autotest`, no clicks needed).
- Shots go under `docs\shots\round39\<lane>\` in this copy. Player-build shots at 1920x1080 unless a size is named.
- Read `docs/briefs/step7_build.md` (Fable's build brief), `docs/briefs/r39_round.md` (the lead's defaults for its
  open questions, which are now decisions) and the parts of `docs/briefs/progression_design.md` named below.
  Read the code before changing it. The seam commit (`git log -2`) already added the hooks and contract members listed
  in step7_build.md section 2; `Core/Contracts/GameContract.cs` is read-only for you (Core A owns it). If you need a
  contract member that is not there, stop and ask in your report.
- Other lanes run at the same time in other copies and own other files (step7_build.md sections 2-6). Never edit a
  file another lane owns. New proof/bot code goes in NEW files named for your lane (e.g. `AutoPilotR39<Lane>.cs`, a
  partial of AutoPilot; `Core/Editor/GMR39<Lane>.cs`).
- Line endings: keep each file's existing line endings. Do not touch `.mat`, scene or prefab files you do not need.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
