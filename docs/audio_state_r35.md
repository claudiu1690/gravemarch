# Gravemarch round 35 audio

Battles now play the owner's *Darkness Falls* selection. A regular swing, heavy swing, bone hit, flesh hit and heavy hit each have three takes. The offline bank check found 68 cues, 125 referenced WAVs and five mixer groups. Unity import and player listening are pending with Opus Core A.

## Battle music

Battle and Lord duel use one looping Music voice at the existing −16 dB gain and priority 220. Entering a duel keeps the same playhead. During the Lord's entrance hush, the existing mix reduces music to 12% of normal gain. During a rank-1 story cue it runs at 66%, then recovers. Victory and defeat end the bed and play their existing stings.

I chose musical silence for the conquest map and menus so the score marks entry into combat and leaves space for the map's wind and drone. Title and hero creation have empty music slots. Pause, level-up and Sigil choice mute the battle score while the loop advances. Closing an overlay brings it back in time with the battle.

**Loop points.** The pack WAV has 2,116,800 stereo frames at 44,100 Hz, including a long final decay. The project WAV loops from the exclusive end at frame **1,890,000** back to **0**, every **42.857143 s** (80 beats at approximately 112 BPM). That gives eight wraps in six minutes of continuous playback.

- The first project frame is source frame 61,409. The last 33,075 project frames (750 ms) crossfade source frames `[1,918,334, 1,951,409)` into `[28,334, 61,409)`. A smooth equal-power curve uses the same gains on both channels.
- On wrap, the final and first PCM frames reproduce adjacent source frames 61,408 and 61,409. The step is −37 counts left and −41 right in 16-bit PCM. RMS in the adjacent 50 ms windows is −21.73 and −21.99 dBFS.
- An FFmpeg Vorbis encode/decode at quality 6.6 produced all 1,890,000 frames. Its boundary step was +32/+55 counts (16-bit equivalent) and the adjacent levels were −21.70/−21.94 dBFS. Opus checks the Unity decoder in the player.
- The existing importer selects stereo-preserving Vorbis, Streaming, quality 0.66, preserved sample rate and preload off for `Clips/Music/`.

## Sword and pickups

| Cue | Contact and duration of primary take | Mix |
|---|---|---|
| `swing`, `swing.heavy` | Low blade pass plus gear, 138 ms and 207 ms respectively. The onset fits the existing wind-up. | Rank 8, priority 112, two shared voices, 80 ms retrigger |
| `hit.bone` | Dry crack, 179 ms, with a separate short steel edge | Rank 3, priority 30, four shared impact voices, 55 ms retrigger |
| `hit.flesh` | Body strike with a quieter wet cut, 204 ms, plus the low punch layer | Same impact settings |
| `hit.heavy` | Heavy kick and damped sword contact, 237 ms, plus the low punch layer | Same impact settings |

All five cues retain their original take gains, layer gains, pitch variation, volume variation and routing. The new third takes for heavy swing and heavy hit use the midpoint of the original pair’s gains. Primary WAVs were trimmed and level-matched offline. For hits the reference included the live layer at its bank gain. The loudest 100 ms window matched the corresponding round-34 take to within 0.1 dB, measured on mono PCM before gameplay variation. Ordinary misses still have a wind-up only. A swing that hits several enemies still produces one impact event with the existing +1.5 dB boost. [Old and new recordings](audio_clips_r35.md)

**Pickup.** Positive kill XP requests one `pickup`. A positive Reaping Grave-iron payout also requests one. Rank 11 uses SFX priority **155**, two voices and a **60 ms** cooldown in unscaled time (at most about 16.7 starts/s). Each accepted pickup within one second raises pitch by 0.035, up to five steps. In the round-34 Cold Harrow final-build proof, 729 played in 366 battle seconds (about 2.0/s), 1,133 requests were dropped and peak overlap was two. Its priority already puts hits, swings and crowd deaths ahead of it, so I kept the pickup settings. [Sound log](shots/round34/final_build/hold_coldharrow/sound/battle_20261125_184936_0339553.log) · [Battle report](shots/round34/final_build/hold_coldharrow/report.txt)

## Files changed

All asset paths below start at `Assets/Gravemarch/Audio/`.

| Files | Change |
|---|---|
| `Resources/GMSoundBank.asset` | Five sword cue lists and their hit layers, Battle and Lord duel music slots |
| `GMAudio.Events.cs`, `GMAudio.cs` | Continue an active shared loop at the Lord transition and mute music during battle menus |
| `Editor/GMAudioAudit.cs` | Require assigned battle music, validate assigned music slots and count a shared track once |
| `Clips/Music.meta`, `Clips/Music/music_cinematic_darkness_falls.wav` and its `.meta` | Music folder and streaming loop |
| `Clips/Combat/` | 15 new takes and two live layers with matching sidecars, 11 unused WAV/sidecar pairs removed. The manifest names each file. |
| `docs/audio_clips_r35.md`, `docs/audio_state_r35.md` (project root) | Source mapping, loop measurements and player proof instructions |

## Offline checks

SharpYaml parsed the bank, mixer and import sidecars. All 142 assigned clip references resolve to 125 distinct WAVs, including the loop shared by two slots. Every WAV is in use. The mixer exposes all five faders and the sidecars match the importer rules. The 19 new clip and folder GUIDs were unique across the project asset metadata scan.

The 107 retained round-34 WAVs still match the pack by SHA-256. The largest measured attack-level change across the 15 new takes was 0.047 dB (rounded up). In-game listening and the actual Unity audit belong to the player proof below.

## Opus Core A proof

1. From the project root, run the editor check through the wrapper. Use the round-35 project lock, release and save rules.

   ```powershell
   .\Tools\RunUnity.ps1 -Method Gravemarch.Core.Editor.GMAudioAudit.Check -Log docs\audio-r35-unity-audit.log
   ```

   Expect `GMAudio check OK | 68 cues | 125 imported WAVs | 5 mixer groups`. Check the log for compiler errors and exceptions. In the imported clip confirm 44.1 kHz stereo, Streaming and Vorbis.

2. In Opus Core A's test build at `Builds/Player_r35_test/`, use an isolated project-local save and sound log. For example, launch the player with `-savedir docs/shots/round35/audio/testsave -soundlog docs/shots/round35/audio/sound -sounddebug`. Check title, creation and conquest for musical silence. Enter a field and listen through two wraps (about 42.86 and 85.71 s after battle music starts). Check for a gap, click or extra beat. Open and close pause, a card offer and a Sigil choice, then exit to the map.
3. Trigger a Lord entrance or the Regent's bell with the score playing. Listen for the hush or duck and recovery. At a Lord entrance the phrase should continue across the transition. In a completed battle log expect `music.Battle` to show one start and one peak voice. A shared Lord segment or a loop wrap does not add a start. Check the result sting and musical silence on the map after it.
4. Compare light and heavy misses, a skeleton hit, a demon hit and a heavy or elite finishing blow. In a crowd, confirm the strike reads over pickups and the roster of active voices stays within 24. Return the listening verdict to the lead, especially the sword weight on the owner's speakers. The existing gameplay hooks cover the requested flows.
