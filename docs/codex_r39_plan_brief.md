# Round 39, lane PLAN (copy E:\Projects\Gravemarch_lanes\carry, branch round37)

You build roadmap step 7's battle plan: `docs/briefs/step7_build.md` section 4 (all of it, 4.1 to 4.8 and its proofs),
with the lead's defaults in `docs/briefs/r39_round.md` as decisions:
1. Risks pay +50% Grave-iron from that battle per risk taken: one number in `BattlePlan`. Risks never pay XP or picks.
2. Events: Second Surge, Runner Packs, Captain's Guard, Restless Shrine (section 4.7).
3. Armies: The Muster, The Flood, The Rangers, The Guard (section 4.5).
4. A Lord province or an Arena that the map would let the player reach before battle 4 (Lord) or battle 6 (Arena):
   move it deeper on the map when the map is rolled (`Campaign.cs`). Report the rule you used and a 20-seed table of
   the earliest battle number at which each Lord / Arena can be fought.
5. The Reaping's 5:00 countdown stays as it is.
7. Redwater Gate: red banners standing near its captain spot are removed (red is only for elites, captains, bosses,
   Lords). They come from the round 37 Gate builders (`World/Editor/R37Gate*.cs`): find them, remove only those near the
   captain spot (report which and the distance rule), and say which builder method Core A must re-run.
8. Holds stay six minutes. (The HUD timer removal is the Signals lane's.)
Background: `docs/briefs/progression_design.md` sections 5 (Battle 1, Crowd over the conquest), 6 and 7.

## Files you own
`Core/Scripts/BattlePlan.cs` (the seam stub is yours to replace), `Battle.cs`, `BattleRules.cs`, `BattleArena.cs`,
`Campaign.cs`, `CampaignRules.cs`, `Progression.cs` (crowd numbers only, NOT picks), `GM.cs` only where the province
views, the conquest save or `GameRequests.ChooseRisks` need it, `World/Editor/R37Gate*.cs` (default 7 only); new files
`Core/Scripts/AutoPilotR39Plan.cs`, `Core/Editor/GMR39Plan.cs`. Do NOT touch `Carry.cs`, `BattlePlaces.SetEntryXpBudget`,
`Progression.Picks`, `Enemy.cs`, `Horde.cs`, `BattleMarch.cs`, `BattleOpening.cs`, `BattleSky.cs`, anything in `UI/` or
`Audio/`. The proof must show `git diff` is empty for `Carry.cs` and the XP budget / picks code.

## Things to know
- The seam: `Battle.TargetAlive()` and `HordeKind()` already call `BattlePlan.Current`, and `ActsDirector` reads its
  event times. Replace the stub with the real table (`BattlePlan.For(battle n, province)`) and set `Current` in `Begin`.
  You may restructure Battle.cs, but keep the two seam calls `OpeningBegin()` and `if (!OpeningTick(dt)) { Publish(); return; }`
  exactly where they are: the Opening lane fills them in another copy (before wake `time` stays 0, so every plan time
  counts from wake). In your copy the stubs keep today's start (14 bodies, clock from frame 1); fine for your proofs,
  but do not count on those 14 bodies in the plan (after the merge there are 6 wanderers and nothing else before wake).
- Raise `GameEvents.Herald(kind, where)` 4.0 s before each captain, shrine, warden, surge, elites and lord event (4.8), and
  set `GameState.ActIndex` (1 from wake, 2 at 3:00, 3 at 5:15). Keep `GameState.EventTimes`/`EventNames` filled from the plan.
- Fill `ProvinceView.army`, `armyLine`, `eventName`, `eventLine`, `risks`, `riskLines`, `risksTaken` (contract members
  added by Core A) for every province, save army/event/risks taken with the conquest, and implement
  `GameRequests.ChooseRisks` (the selected province's risks; Holds and Lord provinces only; from battle 6; off by
  default). Battles 1-2: army, event and risks empty. The Map lane draws these in another copy.
- Banners: ActsDirector today also raises loud capital banners ("THE CAPTAIN RISES", "ACT II", ...). Keep raising them;
  the Signals lane decides in the HUD what a Hold shows.
- Section 4.4: the Arena opening (3 s, wave 1 of 8), Tomb-bearer / Slag Golem in waves 12 and 16, the Cinder Hurler cause
  in the Cinder Seat (find it, fix it, log spawn counts), and a report of every player-visible "Host" string you find
  (the Opening lane renames "Ash Witch of the Cinder Host" to "Ash Witch" in Enemy.cs; report the others).
- Use the existing bot (`-autotest`, `-battles`, `-plan`, `-seed`; see AutoPilot*.cs and Tools/RunUnity.ps1's
  PlayModeProof path) for the numbers; log every 10 s: `[Plan] b<n> t=<s> alive=<n> target=<n>` and one line per event.

## Proofs
All of section 4's proofs. Picks: levels gained in battles 1-5 = 12, 8, 7, 6, 6 (each +-1). Shots from a player build in
this copy (`Builds\Player_r39_plan\`), 1920x1080, under `docs\shots\round39\plan\`.

Write the code, the proof runners and `docs/r39_plan_commands.md`, then report. Core A runs Unity and resumes you with the
compile errors, logs and shots until the proofs pass.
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
