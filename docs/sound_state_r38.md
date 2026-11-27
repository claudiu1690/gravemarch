# Round 38 sound

Phase 2 is ready for Core A’s build. All measurements below come from the **before** player or offline processing of its WAV. Live after levels and the listening comparison are pending.

## Before evidence

| Field | Active music gain, min / median / max dB | Playing / samples | Virtual | Peak SFX voices |
|---|---:|---:|---:|---:|
| Cold Harrow Hold | −11.94 / −9.94 / −6.94 | 182 / 182 | 0 | 20 / 24 |
| Rimewatch Arena | −9.94 / −9.94 / −6.94 | 208 / 208 | 0 | 14 / 24 |
| Pale Keep | −11.44 / −9.94 / −6.94 | 356 / 356 | 0 | 19 / 24 |
| Captain video | −11.94 / −9.94 / −6.94 | 101 / 101 | 0 | 18 / 24 |

All five runs had zero player exceptions. Blackfen March and Hollowfane Lord Hold join the after suite. [Before logs](../Builds/testsave_r38_sound/before/)

- **Menu (note 1).** The empty Menu bank slot made `HookEvents` skip the track and `Music(Menu)` release the reserved voice. The title-only run logged `musicRequest slot=Menu outcome=missing flow=Title` and 22 samples with `clip=none`. Battle sessions logged the second missing request on CreateHero. ConquestMap started at −23.94 dB. [Title](../Builds/testsave_r38_sound/before/title/sound/session.log) · [Creation and map](../Builds/testsave_r38_sound/before/cold_harrow/sound/session.log)
- **Enemy attacks (note 3).** Swing, hit on hero, voice and step each had zero requests and plays across all four combat captures. Existing swing/hit cues belonged to the hero. Ranked tells covered selected attacks. Cold Harrow played `hurt` once. Its log reads `180.01s lord lane: 91994.0 damage`. The bot’s `-quitat 180` delivers that blow with a null attacker. [Hold report](../Builds/testsave_r38_sound/before/cold_harrow/autotest/report.txt)
- **Enemy presence (note 4).** Walking and vocal hooks were absent. Deaths still played after round 37’s 5 dB cut. Cold Harrow had 285 bone, two crowd and one elite death cue, plus 343 bodies folded into batches. Of 645 “Other” requests, all 296 drops were `pickup` (336 plays / 632 requests). The other 13 plays were `elite.tell` ×1, `defeat` ×1, `amb.harrow` ×1, `amb.map` ×2, `amb.mapDrone` ×2 and `land.crow` ×6. [Session counters](../Builds/testsave_r38_sound/before/cold_harrow/sound/session.log)
- **Battle music (note 5).** The 144 s iron-drum loop measures −18.2 LUFS integrated. The −8 dB slot, 0 dB Music fader and −1.94 dB Master explain the −9.94 dB median. The +3 dB sparse lift ended at ten enemies. Overlapping tell, Sigil and pressed-skill ducks took the strongest cut. Pause/choice measured −12.94 dB. Master and Music have attenuation only. In 37 one-second combat windows, the captain recording’s non-music foreground (including ambience) exceeded the score by a median **6.25 dB**, P75 **8.64 dB**. The raw master peaked at **+1.619 dBFS**, with **23 samples at or above full scale**. [Capture summary](../Builds/testsave_r38_sound/before/captain_video/summary.txt) · [Balance measurement](shots/round38/sound/measure_balance.py)
- **Flasks (note 9).** Spending and refilling charges had no audio hooks. Rimewatch used five and regained one from kills. The Keep used eight and regained four from kills, in addition to reward grants. Cold Harrow used zero. [Arena](../Builds/testsave_r38_sound/before/rimewatch/autotest/report.txt) · [Keep](../Builds/testsave_r38_sound/before/pale_keep/autotest/report.txt)

## Sound changes

**Menu selection for owner review — *Epic Fallen Empire*.** The new 54.20 s stereo Vorbis stream crossfades two seconds at the loop seam and measures −13.1 LUFS integrated, −2.4 dBTP before the slot trim. Title and CreateHero share the loop. Returning from the map restarts it. Victory and Defeat use their existing stings. All 19 owned WAVs have new metadata, recorded pack sources, cuts, gains and hashes. [Clip manifest](audio_clips_r38.md)

| Cue or control | Before, dB | After, dB |
|---|---:|---:|
| Menu / Battle and Lord Duel | empty / −8 | −9 / −4.5 |
| Sparse lift / tell or bell / Sigil / pressed skill / pause or choice | +3 / −1.5 / −2 / −1 / −3 | +1 / −0.5 / −0.75 / −0.5 / −3 |
| Enemy swing, ordinary / ranked | absent | −13 / −8 |
| Enemy hit on hero, ordinary / ranked | absent | −11 / −6.5 |
| Enemy voice, ordinary / ranked | absent | −14 / −9 |
| Enemy step, ordinary / ranked | absent | −15 / −10 |
| Hero hurt | −7.08, −7.72 | −5.08, −5.72 |
| Bone death, plus layer | −11.34, −12.12, −12.45, −12.16 / −15.38 | −7.84, −8.62, −8.95, −8.66 / −11.88 |
| Demon death | −20.25, −20.54, −20.53 | −16.75, −17.04, −17.03 |
| Crowd deaths, bone / demon | −9.46, −15.33 / −20.22, −19.68 | −5.96, −11.83 / −16.72, −16.18 |
| Elite death | −17.39, −17.97 | −13.89, −14.47 |
| Standard falls, plus layer | −7, −7 / −20.04 | −3.5, −3.5 / −16.54 |
| Flask drink / ready | absent | −7 / −10 |

- **Music and voices.** `GMSoundBank.asset`, `GMAudio.Events.cs` and `GMAudio.cs` retain the dedicated battle/Lord voice and round 37 skill, Sigil and control gains. At default faders, dense combat’s unducked gain should be −6.44 dB, ordinary level-up −9.44 dB. The after summaries measure both.
- **Enemies.** `Horde.cs`, `Enemy.cs`, `Hero.cs`, `Skills.cs` and `BattleRegent.cs` hook melee windup, shield/body contact, projectile and hazard hits, aggro and attack grunts, and grounded strides. Steps use 1.65 m of actual movement within 9 m, or 14 m when ranked. Swings, voices and steps choose the nearest request over 35, 55 and 80 ms. Per-cue caps are 2/2/1/1 for swing/hit/voice/step, with 0.12–0.85 s cooldowns. Ordinary and ranked cues each share three voices. Their priorities (134 and 68) let skills and Sigils reclaim them.
- **Ranks.** Captains use deeper whooshes, harder impacts, troll voices and heavy landings. Elite, Warden, Lord/boss and Regent each add another 0.6 dB and lower the pitch multiplier by 0.035 per tier. The soundlog records ranked requests and plays.
- **Flasks.** `Hero.cs`, `Battle.cs`, `Stats.cs` and `ShrineGifts.cs` hook actual spends and grants, including kills, elites, Warden, shrine, passive and live gear. Multi-charge events get one cue per charge at 0.37 s spacing. Battle initialization fills silently.
- **Output.** `GM.cs` attaches `GMMasterPeakLimiter.cs` to the persistent listener. It links channel gains, limits transients at −1.5 dBFS and releases over 60 ms. Running that DSP offline on the before WAV produced **−1.500 dBFS and zero full-scale samples**. The runner checks the live listener on every run and independently meters the captain’s raw renderer WAV.
- **Proof.** `GMAudioAudit.cs` checks the bank, clips and imports. `GMAudioR38Sound.Player` also runs `GMAudioR37Quick.CheckMenu`. `AutoPilot.cs` exercises real enemy contact and the return-to-title action. Phase 1 added the title timer, one-second samples and timed captain capture in `R36SoundVideo.cs`. Standalone Roslyn compiled the player scripts, editor runtime and audit. Offline checks passed for all 209 bank references, new GUIDs and hashes, and positive and negative runner fixtures.

## Core A build and run

```powershell
$lane = 'E:\Projects\Gravemarch_lanes\quick'
Set-Location -LiteralPath $lane
.\Tools\RunUnity.ps1 -projectPath $lane -Method Gravemarch.Core.Editor.GMAudioR38Sound.Player -Log Builds\r38_sound_after_build.log -SaveDir Builds\testsave_r38_sound\editor_after
.\docs\shots\round38\sound\run_soundlog.ps1 -Tag after
```

Expect `GMAudio check OK | 104 cues | 209 imported WAVs | 5 mixer groups` and `R37 menu audio OK`. The runner needs Python 3.8+, FFmpeg and ffprobe. It defaults to the lane’s `Builds/Player_r38_sound/Gravemarch.exe`. Use `-Exe` to select another lane player and a fresh tag for repeats. `-Only` accepts individual run names.

The seven runs cover title, Cold Harrow, Rimewatch, Pale Keep, the 50 s captain video, Blackfen March and Hollowfane Lord Hold. The before Keep run reached Regent duels at 79 and 136 s, broke banner three at 164 s and lost at 352 s. A completed run reaching the Regent passes the encounter gate. Hollowfane uses upgraded bot starting skills. For both Harrow runs, March and Lord Hold, `-soundcontact` has the bot approach a live enemy and withhold its manual attack for up to 14 s before resuming ordinary control.

Return `Builds/testsave_r38_sound/after/music_levels.txt`, seven run summaries, raw sound/player logs, autotest reports and the captain MP4. The suite checks audible title/creation/return, battle and overlay levels, all enemy categories, ranked engagement, flask counts, sub-zero peaks and exceptions. The captain summary estimates foreground/music balance against the 3–6 dB listening target.

The 19 WAVs are git-ignored and need to travel with the lane assets. Carry their metadata and manifest with the source. Both proof scripts under `docs/shots/` need explicit inclusion in Core A’s handoff.


## Core A measured (2026-11-27, `Builds/Player_r38_sound`, `run_soundlog.ps1 -Tag after`)

`GMAudio check OK | 104 cues | 209 imported WAVs | 5 mixer groups`, `R37 menu audio OK | 184 controls`. 7 runs, 0 player exceptions.

| Run | Battle music median (before -> after) | Enemy swing / hit / voice / step / death played | Ranked played | Flask drink / ready | Master peak |
|---|---|---|---|---|---|
| Title | none -> Menu -10.94 dB (21/21 samples playing) | – | – | – | -12.9 dBFS |
| Cold Harrow (Hold, captain) | -9.94 -> -6.44 | 59 / 1 / 167 / 290 / 300 | 11 | 0 / 0 (none used) | -1.50 |
| Rimewatch (Arena) | -9.94 -> -6.44 | 81 / 36 / 136 / 260 / 206 | 43 | 9 flask cues | -2.50 |
| Pale Keep | -9.94 -> -6.44 | 250 / 111 / 361 / 626 / 429 | Regent 271, captain 28 | 5 / 2 | -1.50 |
| Blackfen (March) | – -> -6.44 | 113 / 18 / 129 / 265 / 134 | captain 13, elite 35 | 3 / 3 | -3.13 |
| Hollowfane (Lord Hold) | – -> -6.44, Lord duel -5.44 | 226 / 10 / 363 / 596 / 758 | Lord 13, Warden 12 | 0 / 0 | -1.54 |
| Captain video (50 s) | -9.94 -> -6.44 | 34 / 1 / 81 / 133 / 135 | 9 | – | WAV -1.50 dBFS (before +1.62, 23 clipped samples) |

- Captain video: non-music minus music, median 2.57 dB / P75 5.77 dB (before 6.25 / 8.64). Video:
  `Builds/testsave_r38_sound/after/captain_video/r38_sound_video.mp4` (not listened to by ear; the owner decides the mix).
- Skills played/requested in the Pale Keep 1,419 / 2,661 (before 1,680 / 3,008): the same ~45% drop share, mostly the
  80 ms contact limit as in rounds 36-37.
- The Pale Keep bot lost in both before and after runs (Regent duels 0% / 1%): bot strength, not sound.
- The 19 new WAVs are git-ignored; Core A copies them with the merge.
