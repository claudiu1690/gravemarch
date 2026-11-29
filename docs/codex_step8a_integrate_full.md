# Step 8A integration (Core A), main project E:\Projects\Gravemarch, branch round37

The owner split step 8. **Build 8A** = the Knight-Marshal's seven wave 1 techniques (Rime Sweep, Shatterblow, Marking
Thrust, Headsman's Leap, Rending Flurry, Bonebreaker (the Kick), Grave Quake) + Red Harvest as today + the Weapon
Attack re-shape with Marshal's Cleave as its Mastery card + the Inventory + the Look lane's effects. The game must stay
**Knight-only**: no Heroes screen, the Sorcerer not reachable, Create Hero as today. The owner's existing save must load
and keep playing. The Knight (b3f72c9), Look (5bcdbcf) and Inventory (63bc0cb) lanes are merged (see `git log -6`).
Background: `docs/briefs/step8_build.md`, `docs/step8_agent_ops.md`, `docs/step8_knight_notes.md`, `docs/step8_look_notes.md`.

Make these edits (they are Core A's; you may edit any file named here):
1. **Hide the three wave 2 techniques** (Rime Stomp `rimestomp`, Dooming Blow `doomingblow`, War Cry `warcry`): they ship
   in a later build 8A.2. Comment out their `SkillDef`s in `Core/Scripts/BuildData.cs` with a note "step 8A.2", and
   make sure nothing deals, restores or crashes on them (search `Build.cs` Crowd list (`rimestomp` is in the Knight's
   Crowd), `HeroKit`, `Techniques.cs` (keep its code, but it must not fire for a skill the hero cannot own; `Owns` may
   keep the ids), `GMStep8Seam.DealCheck` expectations, the Knight proof runners, Look's audio audit / icon tables).
   An old save never holds them, so no migration is needed.
2. **Knight-only**: the seam's `-hero sorcerer` flag must not work in a player build without `GM_DEBUG` (wrap it in
   `#if GM_DEBUG` or equivalent), and nothing player-visible may name the Sorcerer or offer a hero choice. Check
   `HeroKit`, `GM.cs`, the title, Create Hero, the pause menu and the map for anything the seam or lanes added that
   assumes a Heroes screen or `FlowState.ChooseHero`; if something does, make it fall back to today's flow. List what
   you found.
3. **Old saves (the owner's save)**: the Select lane (not merged; read it at
   `E:\Projects\Gravemarch_lanes\domains`, commit 5e1562e, `Core/Scripts/Campaign.cs` function `Upgrade` around line 295)
   migrates a version 1/2 save. 8A keeps ONE save file (`gravemarch_save.json`, today's path), but its content must be
   upgraded on load the same way so the owner's Knight keeps playing: port `Upgrade` into main's `Campaign.cs` load path
   (version 1/2 -> version 3, `hero = "knight"`: the attack's tracks re-shaped and Marshal's Cleave = on, Shockwave = 1 if
   the old Mastery was owned, `up[Dmg]`/`up[Area]` kept, Throws further dropped, Capstone/Evolution kept; the spells swapped
   `lance`->`rimesweep`, `hoarfrost`->`shatterblow`, `witchmark`->`markingthrust`, `spikes`->`gravequake`,
   `shards`->`bonebreaker` with `up[Dmg]` kept and other tracks clamped to the technique's caps; one log line per swap).
   Add `hero` to `SaveData` if missing and save version 3 from now on, so the later Select lane (which skips version 3
   in `Upgrade` and only moves the file) stays compatible: keep the field names identical to the Select lane's. Before
   overwriting the old file for the first time after upgrading, write a byte copy `gravemarch_save.json.before_step8`
   next to it (never deleted, never read). Also apply the Select lane's `Carry.Restore` change (attack from
   `BuildData.Skill(HeroKit.Current.attackId)`).
4. **Purge stall fix** in `Core/Scripts/BattlePurge.cs` `PurgeTick` (two lanes saw a battle that never ends: captain dead,
   field empty, `PlacedDead` one over or under `plan.Roll`, so the clear test `PlacedDead != plan.Roll` never passes).
   Replace the clear test so the field is clear when nothing is left to place or alive and all calls are raised:
   `if (GameState.FieldLeft != 0 || SecondLine != 0 || pendingPosts.Count != 0 || pendingCalls.Count != 0 || callsRaised < plan.Calls) return;`
   and log a warning `[Purge] clear with rollDead=.. of roll=..` when `PlacedDead != plan.Roll` (check these member
   names exist; keep `captainSlain` required). Also look for the double count (a dead body counted twice: a startle or
   pack wake touching a dead body?) and fix the root cause if you can see it; say what you found.
5. **Balance (Knight lane proofs; near misses fine)**: `markingthrust` cooldown 6, power 1.0; `headsmansleap` cooldown 12,
   power 1.0; `gravequake` power 1.25 (in `BuildData.cs`).
6. `Core/Scripts/HeroTechniques.cs` around line 53 (the leap trail): play `t_leap_dash` untinted when the key exists,
   else `dash` tinted Hex: `FxPool.Play(Library.Fx("t_leap_dash") ? "t_leap_dash" : "dash", leapStart + Vector3.up, Quaternion.LookRotation(dir), 1f, .5f, Library.Fx("t_leap_dash") ? default : BuildData.DomainColour(Domain.Hex));` (check the real API names).
7. `Audio/Editor/GMAudioAudit.cs` (line ~92): update the expected cue/WAV/group counts to what the merged bank has, so the
   audit passes with the three hidden skills (their cues may stay in the bank; the audit must not demand cues for hidden
   skills and must not fail on extra ones). Make the audit's "a cue for every BuildData skill" check pass.
8. War Cry's two lines in `Stats.cs` (`Techniques.CrySteal`, `Techniques.CrySpeed`) stay; they are 0/1 when War Cry is not
   owned. Confirm.

Then compile-check as far as you can without Unity (you cannot run Unity; Opus will), write
`docs/step8a_integrate_notes.md` (every change, what you found for 2 and 4, and anything you could not do) and stop.
Do not commit (Opus commits).
## Standing rules (verbatim from docs/briefs/r38_round.md and step8_build.md section 8; Codex sees no CLAUDE.md)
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
- UI rule (owner): reuse the existing component art (the Synty INTERFACE Dark Fantasy sprites, frames, plates and
  buttons the B2 map and round 37 HUD use); no flat colour fills; no drawn stand-ins; text fits at 1920x1080 and
  1280x720; side-by-side shots with the current UI for every UI change.
- Step 8 additions: Domain colours are Hex violet, Frost ice blue, Bone ivory and grave-green, Blood dark wine (never
  bright red). No rank numbers and no "at rank 3" lines on cards: a card says what you get now. Every owner-visible
  result is proved with player-build shots or video. No AI-made characters or animation. Pack files are never edited:
  copy, then change the copy. In the Inventory a colour on a box or on an item's name means rarity (Common white, Rare
  blue, Epic purple, Ancient ember gold with its crown above Epic, Set green); a Domain's colour appears only on the
  tooltip's Domain line. The gear screen is called "Inventory" wherever the player reads its name.
- Lead changes to the brief (2026-11-28, final): NO whirlwind (no whirlwind test render, no whirlwind skill; Red Harvest
  stays the spin). Ancient stays ember gold with its crown above Epic. The Knight-Marshal ships 12 own skills, the
  Sorcerer 8.
- Machine limits: at most ONE Unity instance and ONE game window at a time across all copies. You (Codex) cannot run
  Unity from your sandbox anyway: Opus runs it for you.
- Git: only `main` and `round37` exist. Never push, never create a branch, never commit (Opus commits). Commit-worthy
  files are code and docs only: no pack assets, no screenshots, no media (the repo is PUBLIC).
- Generated files (scenes, prefabs, `GMCoreLibrary`, `GMGearLooks`, `GMSoundBank`, `UI/GMUIRoot.prefab`) are rebuilt by
  editor scripts; never hand-edit them.

## How this works
- You cannot run Unity. Opus runs Unity for you and reads logs and shots. So: write the code AND the proof runners
  (editor methods and/or `-autotest` bot paths that write plain log lines and PNG shots), then write
  `docs/step8_<lane>_commands.md` in this copy listing the exact PowerShell commands Opus must run (RunUnity.ps1 calls
  with `-Method`, player builds to `Builds\Player_step8_<lane>\Gravemarch.exe` inside this copy, player launches with
  their arguments, `-savedir` and `-logFile` inside this copy), in order, with the log lines or files each should
  produce and the pass numbers to check. Opus resumes you with the results. Keep commands non-interactive.
- Shots and proof output go under `docs\step8_proof\<lane>\` in this copy (Opus moves what matters). Player-build shots
  at 1920x1080 unless a size is named.
- Read the code before changing it. `Core/Contracts/GameContract.cs` is read-only for lanes (Core A owns it). If you
  need a change in a file you do not own, stop and write the exact lines into your report instead.
