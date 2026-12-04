# Round 40, lane BATTLE1 (copy E:\Projects\Gravemarch_lanes\quick, branch round37)

The owner played round 39 (`Build/`) and is furious about polish. Read `docs/briefs/r40_owner_review.md` (notes 3, 4,
5, 6 are yours) and `docs/briefs/r40_round.md` (the lead's defaults are decisions). This run is phase 1: note 3. Notes
4-6 (fewer enemies, arriving one or two at a time from the front and sides, a level-1 hero needing several hits per
Risen Soldier) come in a resume once the research file `docs/research/r40_research.md` is written. Read that code now
to plan, and keep note 3's design compatible with it (singles and pairs, not trios), but do not retune counts, HP or
damage in this run.

## Files you own
`Core/Scripts/BattleOpening.cs`, `BattlePlan.cs`, `Battle.cs`, `Horde.cs`, `Enemy.cs`, `Progression.cs`, `BattleMarch.cs`,
the enemy kind table (wherever `EnemyKind` is defined) and new files `Core/Scripts/AutoPilotR40Battle1.cs` (bot) and
`Core/Editor/GMR40Battle1.cs` (proof runners). Do NOT touch anything in `UI/` (MAP and HUD lanes), scenes or world
dressing (EDGES lane), `Audio/`.

## Note 3: Cold Harrow's wanderers roam in view
"when joining the first battle cold warrow, the enemies are on the side.. i can barely see them .. they need to roam
around not in a ... corner". Today (`BattleOpening.cs` `OpeningBegin`) two trios are placed 25-35 m from the hero on
the left and right flanks and wander inside a 6 m circle round their home, so from the battle camera at the start the
owner sees nothing, then a crowd from the side.
- Work out from the real battle camera (CameraRig: the default battle zoom the player starts in, its pitch, FOV and
  distance at 1920x1080) which ground is on screen at the start and in the first 10 s of walking forward. Log it.
- Battle 1 (Cold Harrow) and the start of battle 2: the wanderers are singles and pairs (not trios), spread across
  the field so that at 0:05 at least two are on screen from the start camera, in front and to the sides of the hero,
  never all on one side and never parked in a corner. Each roams along a path in view (walks 8-20 m legs between
  points on the walk grid, pauses with the look clips, carries on), not a 6 m circle.
- They must not wake the battle the moment they are on screen: the hero should be able to walk up to one and fight it
  (or a pair). Retune the opening sight/alarm ranges for these bodies so that being on screen is not being seen
  (e.g. sight shorter than the on-screen distance, the 120-degree cone kept), and the alarm chain does not pull every
  wanderer at once (pairs alarm each other; distant ones do not).
- Keep the 0:30 wake and `-wakeat N`, the startle clip, the Ash Witch name and every other round 39 opening rule
  unless it fights this note; say which ones you changed and why.
- Other battles keep their round 39 opening unless the same flank placement also hides them; report which.

## Proofs (player build `Builds\Player_r40_battle1\`, 1920x1080, under docs\shots\round40\battle1\)
- Render "before" shots FIRST from the unchanged build: Cold Harrow at 0:05 and 0:20 from the battle camera, the hero
  standing still.
- After: Cold Harrow at 0:05, 0:15 and 0:30 from the battle camera with the hero standing still (wanderers visible and
  walking), and a run where the bot walks to the nearest wanderer and fights it (log how many were pulled at once).
- Numbers over 10 Cold Harrow starts: wanderers on screen at 0:05 (min/mean), their bearings from the hero, the
  largest number pulled by the first contact, the wake time and cause.
- A short 20 s video frame sequence of the standing start (Core A encodes it; write the ffmpeg command).
Write the code, the runners and `docs/r40_battle1_commands.md`, then report.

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
