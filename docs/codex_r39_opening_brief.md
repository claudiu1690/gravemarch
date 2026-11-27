# Round 39, lane OPENING (copy E:\Projects\Gravemarch_lanes\quick, branch round37)

You build roadmap step 7's quiet opening: `docs/briefs/step7_build.md` section 3 (all of it), plus the lead's default 6
from `docs/briefs/r39_round.md` (the demons' elite is named "Ash Witch"; no "Host" in any player-visible enemy name).
Background: `docs/briefs/progression_design.md` section 5 "The quiet opening".

## Files you own
`Core/Scripts/BattleOpening.cs` (partial Battle; the seam stubs `OpeningBegin` and `OpeningTick` are yours), `Enemy.cs`,
`Horde.cs`, `Anim.cs`, `R36AnimSet.cs`, `Library.cs` (clip registration only), `BattleMarch.cs`; new files
`Core/Scripts/AutoPilotR39Opening.cs` (bot), `Core/Editor/GMR39Opening.cs` (renders and proof runners). Do NOT touch
`Battle.cs` (Plan lane), `BattleArena.cs`, `BattleRegent.cs`, anything in `UI/` or `Audio/`. If the opening truly needs a
change in `Battle.cs`, write the exact lines into your report for Core A instead.

## This run: Gate 0 only (no behaviour code yet)
Gate 0 from section 3: the startle clip. Write an editor render tool (`GMR39Opening.RenderStartle`, batchmode-safe)
that plays each candidate clip on the three bodies `SkeletonSpecies_01`, `FantasySkeletons_03` and `CH_Thrall_A` (find
how the game builds these bodies and their Animator/R36AnimSet; play the clip the same way the game would), and renders
from the battle camera (the game's real battle camera height/angle/FOV) and from a close camera:
- candidates: `A_MOD_IDL_Look_L_Scared_Masc` / `A_MOD_IDL_Look_R_Scared_Masc` (candidate 1), `HumanM@Fear01` (candidate 2);
  also render the three wander look clips (`A_MOD_IDL_Look_L_Masc`, `_R_`, `_Down_`) once on one body for reference.
  Never `HumanM@Angry01`.
- for each candidate: find its sharpest 0.5 s (e.g. the window of largest root/head/spine rotation change; log the
  frame range and why), then write one contact sheet PNG (3 bodies x 2 cameras, 6 frames across the 0.5 s each) and a
  frame sequence for a short video (Core A encodes it with ffmpeg; write the ffmpeg command into the commands file;
  ffmpeg is on PATH as `ffmpeg`). Frame rate 30, the full clip, with the 0.5 s window marked in the log.
- Lighting: the battle's look (a real battle scene such as Cold Harrow's, or its lighting), never a grey void.
- Output: `docs\shots\round39\opening\gate0\` in this copy. Log lines `[Gate0] <clip> <body> window <from>-<to> s`.

Then STOP: write `docs/r39_opening_commands.md` and report. Core A will look at the sheets and videos, pick a clip (or
the brief's no-clip fallback), and resume you for the behaviour work (Hold wanderers, startle, alarm, wake at the first
startle or 0:30 with `Battle.time` held at 0 until wake, leftovers, March groups and pursuit, `-wakeat N`, the bot
paths, the Ash Witch rename, all proofs in section 3). You may read all of that code now to plan, but write none of it
in this run.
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
