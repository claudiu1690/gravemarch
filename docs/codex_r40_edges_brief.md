# Round 40, lane EDGES (copy E:\Projects\Gravemarch_lanes\carry, branch round37)

The owner played round 39 (`Build/`) and is furious about polish. Read `docs/briefs/r40_owner_review.md` (note 10 is
yours), `docs/briefs/r40_round.md` (the lead's defaults are decisions) and `docs/research/r40_research.md` section 4
"Battle edges", especially "Why our fields show flat colour" and "Adapt for Gravemarch": build that.

Note 10: "the outside of the map is one solid color.. the pale keep towers get outside of the map looking bad. either
extend the map to make it more nice looking or check other games and come up with solutions."

## What to build (lead's pick from the research)
1. A ground skirt under every battle field: about a 150 m radius disc (or a shaped mesh) round the field centre in the
   field's own Synty ground material, just under the field's base height, so the ground never ends inside the view.
2. A dressing band at least 30 m wide past the walk edge from owned POLYGON art (rocks, dead trees, ruins, graves,
   cliffs: whatever each field's own kit already uses), unwalkable. Keep each field's own look; serious tone, never
   grey; no text signs.
3. Fog that ends in the background colour: the camera background and `RenderSettings.fogColor` the same dark tone,
   linear fog starting ~38 m from the camera and complete ~85 m (never covering the fight); `BattleSky` already
   drives fog by the sky step, so set the camera background from the same value every frame.
4. A soft darkening past the dressing band so the world fades into dark instead of ending.
5. Tall props (Pale Keep towers, spires, anything over ~8 m): never on the outer rim with nothing behind; move them
   inward or extend the skirt/dressing behind them until the research's ray rule holds from the 22 m camera.
6. Cliffs for plateau fields; a camera look-at clamp in `CameraRig` only if a field cannot carry the band on a side.
Pale Keep first, then every other battle field: Cold Harrow, Gallows Heath, Redwater Gate, Redwater Ford, Blackfen,
Cinderwick, Cinder Seat, Keep Terrace, Rimewatch, Vesper Abbey (the scenes in `World/Scenes/Battle_*.unity`; check
which the campaign actually uses and do those). Do not run the old World builders (`BattleBuilder`, `HeathBuilder`,
`MarchBuilder`, `TerraceBuilder`). Do it with a new, re-runnable editor builder `World/Editor/R40Edges.cs`
(idempotent: it removes and rebuilds only its own root objects, e.g. `R40_Edge`), so Core A can run it in the build
preparation; say which method. Redwater Gate is rebuilt by `R37Gate.Build()` in the preparation: make sure your edge
survives that (run after it). Watch the player-build frame time: log it before and after on the heaviest field;
batch/static the dressing, no real-time shadows on far dressing.

## Files you own
`World/Editor/R40Edges.cs` (new), the `World/Scenes/Battle_*.unity` scenes (only your own root objects in them),
`Core/Scripts/BattleSky.cs`, `Core/Camera/CameraRig.cs` (only for the clamp, if needed), new files
`Core/Editor/GMR40Edges.cs` and `Core/Scripts/AutoPilotR40Edges.cs` (round 38's `AutoPilotR38Edges.cs` is a model).
Do NOT touch `Battle.cs`, `BattleOpening.cs`, `BattlePlan.cs` (BATTLE1 lane), UI (MAP and HUD lanes), the contract.

## Proofs (player build `Builds\Player_r40_edges\`, 1920x1080, under docs\shots\round40\edges\)
- "Before" FIRST from the unchanged build: the Pale Keep with the hero at 8 points on the walk edge, at the 22 m camera
  distance (and the default start distance), plus 2 other fields the same way.
- After: the same points on every field you changed, at the 22 m camera distance: no flat colour, no prop top against
  the background. Side-by-side before/after PNGs for the Pale Keep and two other fields.
- An automatic check per shot (e.g. the share of pixels equal to the camera background colour, and of the top rows)
  logged as `[Edges] <field> <point> flat=<percent>`; pass is under 0.5%.
- Frame time on the heaviest field before and after.
Write the code, the runners and `docs/r40_edges_commands.md`, then report.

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
