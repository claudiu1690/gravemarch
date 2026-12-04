# Round 40 Purge, lane FIELDS (copy E:\Projects\Gravemarch_lanes\carry, branch round37)

The owner replaced the Hold with a new battle kind, the Purge. Fable's build brief is `docs/briefs/r40_purge_build.md`:
read all of it. You are its **Lane 3: Fields** (section 5), carrying on from the round 40 EDGES work you did in this copy
(now merged: `R40Edges`). Build section 3 and every Lane 3 proof: Cold Harrow first, then Gallows Heath, grown from 66 m
to 100 m across (`BattleMarkers.radius` 33 -> 50, `halfExtents` 35 -> 52), with a new re-runnable `World/Editor/R40Grow.cs`
(own root `R40_Grow`, idempotent), then `R40Edges` re-run reading the walk edge from `BattleMarkers` so the dressed band
sits 50-80 m and the skirt reaches 150 m. List today's rim props inside the new ring before thinning any (thin, never
delete blind). Move the start corners, gates, edge spawns and the 8 place slots out (slots at least 25 m apart). Owned
art only (POLYGON Dark Fantasy, Dark Fortress, Nature Biomes, Dungeon Realms), no signs, never grey; nothing over 8 m
within 15 m of the walk edge unless ground and dressing stand behind it. Tell Core A the exact build-preparation order
(R37Gate.Build, then R40Grow, then R40Edges, or whatever is right).

## Files you own
`World/Scenes/Battle_ColdHarrow.unity`, `Battle_GallowsHeath.unity` (and the other `Battle_*.unity` only for your
R40Edges roots), `World/Editor/R40Grow.cs` (new), `World/Editor/R40Edges.cs`, `World/BattleMarkers.cs` only if its
defaults must change (prefer the scene values), `Core/Camera/CameraRig.cs` (clamp only), your round 40 edge files
(`GMR40Edges.cs`, `AutoPilotR40Edges.cs`). Do NOT touch Battle*.cs, Horde/Enemy (CORE), BattlePlan/Campaign/Progression
(PLAN), `UI/`, `Audio/`, `BattleSky.cs` (SIGNALS now owns it; if your fog work there needs a change, write the exact lines
into your report). Never run the old builders.

## Proofs (Lane 3 list; player build `Builds\Player_r40_purge_fields\`, 1920x1080, docs\shots\round40\purge\fields\)
- a top-down layout shot per grown field with the walk edge, slots, gates and start corners drawn; walkable area logged
  (7,000 m2 +-10%);
- 8 edge points at the 22 m camera, `[Edges] <field> <point> flat=<percent>` under 0.5%, no prop top against the
  background (these are the lead's edge shots of the 100 m Cold Harrow and Gallows Heath);
- 6 shots from inside the new ring; frame time before and after on each field; a before/after pair from the same start
  corner.
Write the code, the runners and `docs/r40_purge_fields_commands.md`, then report.

Core A notes: build players with your own Core A-style method that runs the round 39 preparation first (see Core/Editor/GMR40EdgesCoreA.cs: GMCoreBuildR36.Prepare, R37Gate.Build, IncludeMapArt, the audio and UI checks, RulesR37Build.SaveChecks), then R40Grow, then R40Edges, then BuildExe. Never keep state in the project's Temp\ (Unity deletes it on exit): use Logs\. The BATTLE1 and HUD round 40 lanes are not merged yet; you start early because you touch only scenes and World.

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
