# Round 39, lane SIGNALS (copy E:\Projects\Gravemarch_lanes\rules, branch round37)

You build roadmap step 7's signals on a Hold (and a Lord province): `docs/briefs/step7_build.md` section 5 (all of it:
no visible timer, the shrine marker without digits, the sky in three steps, the war horn, the startle sound, the text
line, and its proofs), with the lead's defaults in `docs/briefs/r39_round.md` as decisions: the Reaping's 5:00
countdown stays; Holds stay six minutes with no visible timer; no "Host" anywhere in player text.
Background: `docs/briefs/progression_design.md` section 5 "No visible timer on Holds".
March keeps its pursuit as the clock, Arena keeps its wave count, the Pale Keep keeps its bell: their HUDs do not change.

## Files you own
`Core/Scripts/BattleSky.cs` (the seam stub is yours; make it attach itself at battle start, e.g. a
`RuntimeInitializeOnLoadMethod` or a listener on `GameState.Flow`, since you may not edit Battle.cs),
`UI/Scripts/GMBattleHud.cs`, `GMBannerView.cs`, `GMPlaceMarkers.cs`, `GMObjectiveMarker.cs`, `Audio/GMAudio.cs`,
`Audio/GMAudio.Events.cs`, the audio importer / clip manifest (`GMAudioImporter`), new clips under `Audio/Clips/`; new files
`Core/Scripts/AutoPilotR39Signals.cs`, `Core/Editor/GMR39Signals.cs`. Do NOT touch anything else in `Core/Scripts`
(Battle.cs belongs to the Plan lane, BattleOpening.cs to the Opening lane), nor the map UI.

## Things to know
- The contract (`GameContract.cs`, read-only for you) now has `GameState.BattleWoke`, `GameEvents.Startled(Vector3)` and
  `GameEvents.Herald(string kind, Vector3 where)` with kinds `captain`, `shrine`, `warden`, `surge`, `elites`, `lord`.
  The Plan lane raises Herald 4.0 s before each event and sets `GameState.ActIndex`; the Opening lane raises Startled.
  Neither is merged yet: add a test-only argument `-heraldtest` (in your own files) that raises Herald on today's event
  times (`GameState.EventTimes`/`EventNames` minus 4 s) and `-startletest` that raises Startled a few times near the
  hero at 0:02-0:04, so your proofs run in this copy. Your code must work unchanged with the real raisers.
- The banners: Battle raises capital banners ("THE CAPTAIN RISES", "ACT II", "A SHRINE WAKES", ...). On a Hold the HUD
  stops showing those loud ones; the Herald's text line replaces them (section 5 table; north is up the screen;
  "Demons surge from the west." in demon provinces; the kind's own name for captains). Keep the province title banner
  at the start and the win/loss and Warden/shrine result banners unless the brief says otherwise; list what you hide.
- The sky: in memory only, restored at battle end, never grey (saturation up as light drops); the hero's body light,
  enemy eye glow, red on captains/elites, the magenta enrage and the pale gold lit ground keep their brightness.
- The war horn: Core A could not listen to the clips (no ears), but measured all nine: each is one steady low horn
  note (fundamental about 131 Hz, the 3rd harmonic strongest, pitch steady within 1% over the note, no slide or
  wobble), 2.8-3.9 s with a short breathy onset and a reverb tail, peaks -2.7 to -6.9 dBFS. Nothing in them looks like a
  cartoon horn (those slide or wobble). Use them as section 5 says (far_01-05: captain, shrine, surge, elites;
  close_01-04: warden, lord), from
  `E:\Assets\Gamemaster_Audio_Pro_Sound_Collection_v1.3_16bit_48k\Gamemaster Audio - Pro Sound Collection v1.3 - 16bit 48k\Comedy_Cartoon\`
  (copy them into this copy's `Audio/Clips/` folder; reading that folder is allowed, writing outside the copy is not).
  The owner will judge them by ear; keep the horn behind one key so it can be swapped.
- The mix: round 38's (`GMAudio*.cs`): the horn above the music, under skills. Never the bell (the Regent's).
- Startle sound: section 5 (bone_break_neck_snap_crack_01-04 layered quietly with wood_block_sticks_hit_clap_rattle_05,
  at the soldier, at most three in any 0.5 s).
- `-soundlog` exists (round 38): use it for the horn/startle requested-vs-played summary.

## Proofs
All of section 5's proofs, from a player build in this copy (`Builds\Player_r39_signals\`), 1920x1080, under
`docs\shots\round39\signals\`, plus the side-by-side shots of the Hold HUD today (round 38, i.e. this copy before your
change: render the "before" shots FIRST in your command list from a build of the unchanged code, or from the round 38
proof shots if you find them under docs\shots\round38) against the new HUD. Brightness/saturation numbers measured from
the shots by a script you write (Python with PIL or numpy is available to Core A) or in-engine; say which. The video with
sound: write the capture method (in-engine frame + audio capture, or a frame sequence plus a WAV written by the game);
Core A encodes with ffmpeg.

Write the code, the proof runners and `docs/r39_signals_commands.md`, then report. Core A runs Unity and resumes you with
the compile errors, logs and shots until the proofs pass.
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
