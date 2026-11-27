# Codex brief: Gravemarch round 38, Sound lane (owner notes 1, 3, 4, 5, 9)

You work in the lane copy `E:\Projects\Gravemarch_lanes\quick` (git branch `lane/r38-sound`, made from `round38`).
Gravemarch is the owner's Steam PC dark-fantasy horde roguelite, Unity 6000.6.5f1 URP.
Claude Code (Opus Core A) runs Unity, the player builds and the player runs for you, and makes the commits. You cannot
run Unity from your sandbox (licence exit 198): do not try. Write the code, the editor entry points and the PowerShell
runner scripts; Core A runs them and gives you the output.

## Standing rules (verbatim from docs/briefs/r38_round.md; mandatory)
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

Extra for this lane: the purchased pack is at
`E:\Assets\Gamemaster_Audio_Pro_Sound_Collection_v1.3_16bit_48k\Gamemaster Audio - Pro Sound Collection v1.3 - 16bit 48k`.
You may READ it. New WAVs go into `Assets/Gravemarch/Audio/Clips/...` in this copy, each with a Unity `.meta`
(a new GUID) and the same import settings as its neighbours; record every new clip's pack source, cut and gain in
`docs/audio_clips_r38.md` (same table style as `docs/audio_clips_r36.md`). WAVs are git-ignored; the `.meta` files and
the manifest are tracked. ffmpeg/ffprobe may be used on the pack files if present on PATH.

## The owner's notes (round 37 build, played 2026-11-27)
1. "there's no music in main menu"
3. "there's no swing sound or any sound on the enemies when they attack especially captains / elites / etc"
4. "enemies have no sounds at all" (round 37 turned enemy deaths/hurt/footsteps/weapons DOWN; the owner meant quieter,
   not gone: bring them back at a level under skills and music)
5. "music volume is extremly low in battles"
9. "needs sound for when we drink a flask and when a flask has recharged."

## What Core A already found in the source (verify, then extend with the player soundlog Core A will send you)
- `Assets/Gravemarch/Audio/Resources/GMSoundBank.asset` `music:` slots are `[Menu, ConquestMap, Battle, LordDuel,
  Victory, Defeat]` = `[none, misty_woods_map, iron_drum, iron_drum, none, none]`. The Menu slot has been empty since the
  round 36 music change, so `Music(MusicSlot.Menu)` in `GMAudio.Events.cs` releases the music voice and plays nothing.
  Victory/Defeat are also empty.
- Battle/Lord music: round 37 set the slot gain to -8 dB (`HookEvents`), on a 144 s iron-drum/low-drone loop that
  measures -18.2 LUFS. Round 37's own soundlog measured an effective music gain of -11.94 to -6.94 dB (master 0.8). The
  owner still calls it "extremely low". Check what else holds it down in a real battle (ducks in `MixVoice`, pause /
  level-up -3 dB, the mixer `MusicVolume` default, the group's attenuation/effects in `Gravemarch.mixer`, the clip's own
  loudness, how loud SFX are next to it) and fix it so battle music is clearly audible in every battle type (Hold, Lord
  Hold, Arena, March, Pale Keep) without clipping the master.
- Enemies have almost no cues of their own. Call sites: `Horde.cs` plays `elite.tell`, Lord specials and Regent attacks;
  `GMAudio.Death` plays `elite.death` / coalesced `death.*`; `Hero.cs` plays `hurt` and the hero's own swing/hit. There
  is no enemy attack swing, no enemy hit-on-hero impact, no enemy voice/grunt cue and no enemy footstep cue
  (`docs/quick_state_r37.md`: "no separate enemy walking cue"). Round 37 lowered deaths/hurt by 5 dB, footsteps 6 dB,
  swings/hits 4 dB (table in `docs/quick_state_r37.md`).

## Two phases
- **Phase 1 (this run): proof tooling only, no change to how the game sounds.** Write the runner (below), any GM_DEBUG
  flags it needs (e.g. `-quitafter <s>` so the title run writes its `session.log` on a clean quit; music samples on the
  title/map too, not only in battles; per-category counters), and the editor entry point in item 8 (it may build to
  `Builds/Player_r38_sound_before/Gravemarch.exe` via a second method `PlayerBefore`). Then stop and report. Core A builds
  that "before" player and runs the soundlog on it, so the diagnosis is measured on the round 37 sound.
- **Phase 2 (after Core A sends the before logs, via `codex exec resume`):** items 1-7, then the after runs.

## Do
1. **Diagnosis first.** Core A will run the current code (a GM_DEBUG player of this branch's tip, built before your
   edits) with `-soundlog`: the title, a Hold with a captain, an Arena and the Pale Keep, and send you the logs. Write the
   runner script for those runs now (`docs/shots/round38/sound/run_soundlog.ps1`, see "Runner" below) so the same
   script proves the fix later. Explain the exact cause of notes 1, 3, 4 and 5 in your state doc with the log lines.
2. **Menu music (note 1).** Give the title / hero-creation screens music from the owned pack (the bonus music folder
   `zzzBonus_Music_16bit44kOnlyzzz` has e.g. `music_epic_orchestral_bg_underscore.wav`, `music_cinematic_reveal.wav`,
   `music_journey_to_the_battlefield.wav`, `music_epic_fallen_empire.wav`; the owner rejected "Darkness Falls" for
   battle in round 36, so don't use it). Serious, dark-fantasy, not cheerful. A clean loop (crossfaded if needed), stereo
   Vorbis streaming import like the other music. It must start on the very first title screen after launch and come
   back when returning to the title. Name the pick in the state doc so the owner can veto it.
3. **Battle music (note 5).** Clearly audible in every battle: aim for the music bed to sit about 3-6 dB under the
   typical combat SFX loudness, not 15 dB under. Keep the reserved music voice (it fixed the Pale Keep dropouts) but
   check every duck that can hold it down. Keep -3 dB under pause/level-up (not silent). Report the measured effective
   music level per battle type from the soundlog.
4. **Enemy sounds (notes 3, 4).** Bring enemies back at a level under the hero's skills and the music:
   - attack swings (a whoosh as an enemy's strike starts or lands; hook the enemy attack in `Horde.cs` / `Enemy`),
   - hits on the hero (an impact layered with the existing `hurt`),
   - voices (short grunts/growls on attack or aggro, rate-limited so a horde doesn't become a wall of noise),
   - footsteps (nearby enemies only, sparse, distance-faded),
   - deaths (restore audibility; round 37's -5 dB went too far).
   Captains, elites, Lords and the Pale Regent must be louder and distinct: heavier swing takes, a deeper voice, a
   heavy impact when they hit, their own footfall weight. Use only owned Gamemaster clips (the pack has monster/troll
   vocals, weapon whooshes, heavy impacts, footsteps). Keep the 24-voice pool sane: per-cue `maxVoices`, cooldowns,
   shared priority limits and the nearest-of-a-window coalescing that `PlayNearest` already uses, so skills and Sigils
   are never starved (they must keep winning the voice budget).
5. **Flask (note 9).** Two new cues from owned clips: `flask.drink` when the hero drinks a flask (a short gulp/potion
   sound), `flask.ready` when a flask charge comes back (a small clear glass/chime cue, not the level-up sound). Find
   the flask code (search `flask` in `Assets/Gravemarch/Core/Scripts`) and hook both. `flask.ready` once per charge
   regained; not on battle start or refill-at-reset.
6. **Keep round 37's wins:** one click and one hover sound for every menu button and the conquest map
   (`GMAudioR37Quick.CheckMenu` must still pass: "R37 menu audio OK"), skills and Sigils at their round 37 level or
   louder, the reserved music voice, no music dropouts.
7. Update the audit (`GMAudioAudit.Check` in `Assets/Gravemarch/Audio/Editor/GMAudioAudit.cs`) for the new cue and clip
   counts so it passes, and add the new cues to the soundlog.
8. Add an editor entry point `Gravemarch.Core.Editor.GMAudioR38Sound.Player` (new file in `Assets/Gravemarch/Audio/Editor/`)
   that runs `GMAudioAudit.Check()`, `GMAudioR37Quick.CheckMenu()` and then
   `Gravemarch.CoreEditor.GMCoreBuild.BuildExe(false, "Builds/Player_r38_sound/Gravemarch.exe")` (relative to this copy).

## Runner (`docs/shots/round38/sound/run_soundlog.ps1`)
- Takes `-Exe <path>` (default `E:\Projects\Gravemarch_lanes\quick\Builds\Player_r38_sound\Gravemarch.exe`) and `-Tag`.
- Refuses if `Gravemarch.exe` runs from `E:\Projects\Gravemarch\Build\` or `Build_previous\`.
- Visible windowed 1600x900, `-savedir` and `-soundlog` under `E:\Projects\Gravemarch_lanes\quick\Builds\testsave_r38_sound\<tag>\<run>\`.
- Runs: (a) title only, about 20 s then quit (find how the game quits on its own or use the autotest's own exit; if
  none exists add a GM_DEBUG `-quitafter <s>` flag), proving music on the title; (b) a Hold with a captain (Cold Harrow,
  the autotest province flags in `AutoPilot.cs`), about 120 s past the captain's rise; (c) an Arena (Rimewatch, `-autotestProvince`);
  (d) the Pale Keep, full fight.
- Writes `summary.txt` per run: per category (music, enemy swing, enemy hit, enemy voice, enemy step, enemy death,
  captain/elite/Lord/Regent cues, hero swing/hit, skills, Sigils, UI, flask) played vs requested (dropped), peak voices,
  and the music level (min/median/max effective dB from the 1 s samples, playing/virtual counts). Also count exceptions
  in the player log.
- (e) a short sound video of a battle with a captain using the existing GM_DEBUG `-soundvideo` capture
  (`Assets/Gravemarch/Audio/R36SoundVideo.cs`), about 40-60 s around the captain fight, muxed to MP4 with the game's
  own sound (see how round 37 made `r37_sound_video.mp4`: `docs/shots/round37/quick/sound/run_sound.ps1` if present).

## Report
Write `docs/sound_state_r38.md`: the cause of each note with evidence, every change (files, cue table with dB before /
after), new clips and their sources, the runner usage, and what Core A must run. Keep it short and exact.

You are called by Claude Code on the owner's behalf. Do not commit, push, merge or touch git (you cannot write `.git`).
Do not run Unity or the player. Do not edit anything outside `E:\Projects\Gravemarch_lanes\quick`. When done, reply with
a short summary: files changed, what Core A must run, and anything you could not do.
