# Round 40, lane MAP (copy E:\Projects\Gravemarch_lanes\domains, branch round37)

The owner played round 39 (`Build/`) and is furious about polish. Read `docs/briefs/r40_owner_review.md` (notes 1, 2,
8, 9 are yours) and `docs/briefs/r40_round.md` (the lead's defaults are decisions). This run is phase 1: notes 1, 8
and 9. Note 2 (the province card rewrite) comes in a resume once the research file `docs/research/r40_research.md` is
written; you may read the card code now to plan, but do not rewrite the card in this run beyond note 1.

## Files you own
`UI/Scripts/GMMap*.cs`, `GMConquest*.cs`, `GMProvinceTag.cs`, `GMRuleMarkers.cs`, `GMDomainLedger.cs`, `GMMapScreen.cs`,
`UI/Editor/GMR39Map.cs` is a model (copy it into your new `UI/Editor/GMR40Map.cs`), and test-only helpers in your own
new files. Do NOT touch `Core/` (other lanes), the battle HUD (HUD lane), `Campaign.cs` (if a string there is
player-visible on the map, tell Core A the exact line to change).

## Note 1: no level counts on the map
"on each battle on the campaign map i don't need to see LEVELS how many". Remove every per-battle level count on the
conquest map: the card line "Levels: about N picks here" (`GMConquestClassicCard.cs` ~228, `GMConquestProvinces.cs`
~300), and any level/picks count in tags, tooltips, the key or the ledger (search for `Picks(`, "picks", "Levels",
"level ups"). The hero's own current level on the map frame stays (it is the hero, not a count per battle) unless it
reads as a count of levels to earn. Close the gap the removed line leaves: no empty row.

## Note 8: the skull tooltip
The loss-skull tooltip title reads "1skull" (`GMMapWords.Skull` / `SkullCount`, and `GMRuleMarkers.cs` ~302 "One
skull"). Rewrite it in full, finished words: a title such as "Reinforced after your loss" (no digits glued to words,
singular/plural right: one skull / two skulls), and a body that says plainly what it adds to the next battle there
(one more Bone Captain at 2:00; with two, also the elites), why it is there (the loss at <province>), and when it
goes (when you take this province). Same wording wherever a skull is described (token, tag hover, rule markers, key).
Check the title at 1920x1080 and 1280x720 fits on one line in its plate.

## Note 9: NEXT GROUP
Found: `GMConquestUI.cs` ~254, the map tooltip footer shows a Tab hint labelled "Next group" (Tab cycles the keyboard
focus between groups of map points). The owner cannot tell what it is. Remove the Tab hint from the tooltip footer
(keep the click hint and "Esc Close"; reflow the footer so it has no gap). Tab may keep working silently. Search every
map and battle UI file you own for other unexplained control hints and list them in your report (fix the ones in your
files the same way).

## Proofs (player build, 1920x1080 and 1280x720, under docs\shots\round40\map\)
Render "before" shots FIRST from the unchanged build (build `Builds\Player_r40_map_before\` from the untouched copy,
or tell Core A which round 39 shots match the same provinces and states):
- a battle 1 card and a later battle card (one with Domains and a vault) before and after: no level line;
- a loss skull hovered (after a real or staged loss next to it, one skull and two skulls) before and after;
- a tooltip footer before and after (where "Next group" was);
- the same at 1280x720 for each after shot.
Look at how rounds 38-39 made map shots (`GMMapShots.cs`, `GMR39Map.cs`, `docs/r39_map_commands.md`).
Write the code, the shot runners and `docs/r40_map_commands.md`, then report.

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
  (RunUnity.ps1 calls with `-Method`, player builds to `Builds\Player_r40_<lane>\Gravemarch.exe` inside this copy, and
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
- Lanes this round: MAP (copy `domains`: the conquest map UI, notes 1, 2, 8, 9), BATTLE1 (copy `quick`: battle 1's
  opening, arrivals and enemy toughness, notes 3-6), HUD (copy `rules`: the top battle HUD, note 7), EDGES (copy
  `carry`: battle field edges and dressing, note 10).
- Line endings: keep each file's existing line endings. Do not touch `.mat`, scene or prefab files you do not need.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
