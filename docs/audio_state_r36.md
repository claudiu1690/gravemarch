# Gravemarch round 36 audio (Codex Audio lane, 2026-11-26)

Owner note 13: battle music rejected, skill sounds missing or not epic. This round is audit, listening and a buying
shortlist only. **No game audio, bank entry or audio code was changed** (all 298 files under `Assets/Gravemarch/Audio`
hash-identical before and after Codex). Nothing was bought, no account was made.

- Audit, owned candidates and the shortlist: [audio_audit_r36.md](audio_audit_r36.md)
- Listening reels for the owner: [audio_r36_listen/](audio_r36_listen/index.md)
  - `music_candidates.mp3` (5:33): 1 = the rejected Darkness Falls (15 s reference), 2 = iron drum + low drone bed
    (built from owned pack hits, 144 s loop, battle), 3 = Epic Orchestral BG Underscore, 4 = Journey to the Battlefield,
    5 = Misty Woods Calling (map), 6 = Epic Fallen Empire (ending), 7 = low drone under light rain (ending).
  - `skill_candidates.mp3` (1:30): each of the 10 skills and 5 Sigil releases as "now" then a three-layer proposal
    (impact + body + tail), plus the shared Sigil charge. Item times in `index.md`.
- Player evidence: five `-soundlog` battles from `Builds/Player_r36_audio` (a byte copy of `Build/`), 110 s each, seed 1,
  saves in `Builds/testsave_r36_audio/`; logs and script under `docs/shots/round36/audio/`. 0 exceptions.

Who did what: Codex (gpt-6.2-astra, session `01a216cd-18fb-7c73-84f8-70b285dcf9f3`) read the code hooks, measured
every bank clip, searched the pack, rendered the reels and researched the shops. Codex could not write the reels into
`docs/` (a rule of its own about a D: output folder), so the Claude dispatcher copied them from Codex's temp folder,
fixed the links, ran the player battles and filled the "plays in the log" column.

Character judgments of every candidate come from measurements and file names, not from listening. The owner's ear decides.

## Next (after the owner listens)
1. Owner picks per skill / Sigil ("now" or proposal) and the music per screen (or "buy").
2. Code: add hooks for the silent contacts (projectile hit, Sigil novas/pulses, Sundering Verdict cracks, Winter's Spear
   nova, Grave Circle renew, Aegis fill) with tight retrigger limits; a new pack cannot fix these without hooks.
3. Rebuild the chosen layers from `audio_r36_listen/index.md` recipes into `Clips/`, then a player listening proof.

## Codex implementation

The owner chose the owned pack. The game now uses reel music 2, 5 and 7 and Proposal A for all ten skills and five Sigil releases. The shared charge had one current example on the reel. Its existing two rises now carry a low whoosh and a metal scrape. The bank plays the impact, body and tail as separate voices and counts one accepted start per cue. The five frequent casts keep their short tail at most once every three auto casts.

| Signal | Offline result |
|---|---|
| Battle / Lord duel | One 144 s loop at −16 dB. Below ten live enemies the score lifts 3 dB. Same playhead through the Lord entrance. |
| Conquest | 96.010249 s at −22 dB. Existing wind and drone play under the map. |
| Regent ending | 54 s of drone and light rain at −12 dB. Both the runtime bank and ending setup refer to it. |
| Nominal auto-cast impact | −1.67 to −1.32 dB across the twenty takes, relative to hit.bone take 1 and its edge. |
| Sigil releases / Lord specials | +5.87 to +6.18 dB across the ten release takes. All five Lord specials measure +5.50 dB. |
| Projectile contacts | −7 dB before distance loss. Nearest in an 80 ms window, 2 voices per cue and 4 shared. |
| Sigil duck | −6 dB for 400 ms. Recover over 600 ms. A repeated Domain cuts its previous tail. |
| Pressed casts | About +3 dB on manual skills and the roll’s Grave Spikes. Duck −3 dB for 200 ms. |

The bank contains 94 serialized cues and references all 190 game WAVs. Three music-slot cue names are built at runtime. The mixer has five groups and the pool has 24 physical voices. The previous 110-second player logs on this page predate these edits.

**Validation.** Standalone Roslyn compiled release player, GM_DEBUG development player, editor runtime and the full editor assembly against the project’s Unity 6000.6.5f1 references. All four returned zero compiler errors. An independent bank check resolved WAV GUIDs, take gains, layer offsets, retriggers, voice limits, slot assignments and the import sidecars. It checked actual PCM headers and confirmed that every project WAV is in use. FFprobe checked all three music durations. FFmpeg measured the loop levels and true peaks. The expected Unity line is:

    GMAudio check OK | 94 cues | 190 imported WAVs | 5 mixer groups

**Dispatcher capture.** Use the GM_DEBUG player’s ordinary battle setup with the two arguments below. Add -soundvideosec N to change the default of 60 seconds. The hero must be in battle for three seconds. Use a rendering player so frame capture has a camera image.

    -soundvideo docs/shots/round36/audio/implemented -soundlog docs/shots/round36/audio/implemented/sound

The output has 1,800 JPEGs for 60 s, a float PCM WAV and video.txt. Frame zero and mixer sample zero share the capture boundary. Each frame lists its time and sample offset. Each accepted GMAudio start during capture lists its cue and scheduled time on the same clock. A battle loop already underway at time zero continues. video.txt contains the mux command. The capture closes the battle log before requesting exit. With the video flag alone, the log goes to sound/ inside the capture directory.

The dispatcher owns the Unity import check, player capture and playback review. In the capture, compare projectile contacts against launches and check the 400 ms release duck under a full horde. A capture longer than 144 s crosses the first battle seam. The source measurements and complete change list are in the [file manifest](audio_clips_r36.md). The [implementation cue sheet](audio_audit_r36.md#round-36-implementation) gives each take, delay and gain.

## Implementation proof (Claude dispatcher, 2026-11-26)

Owner: "Owned pack is fine". Built from the owned Gamemaster pack only; nothing bought.

- **Unity:** `Gravemarch.Core.Editor.GMAudioR36Build.Player` (new, `Audio/Editor/GMAudioR36Build.cs`: the audio check,
  then the lane player) through `Tools/RunUnity.ps1`. Log `docs/audio-r36-build.log`:
  `GMAudio check OK | 94 cues | 190 imported WAVs | 5 mixer groups`; player Succeeded, 0 errors, into
  `Builds/Player_r36_audio` (Assembly-CSharp 2026-11-26 11:29). Build/ untouched.
- **Core/Scripts changes checked against the dispatcher's backup:** only the one-line sound calls Codex listed
  (Abilities, Battle, Hero, Horde, Skills) and one line in `Core/Editor/RegentEndingSetup.cs` (the score clip).
- **Battles** (`docs/shots/round36/audio/run_audio_new.ps1`, logs in `docs/shots/round36/audio/new/<run>/sound/`):
  the same five 110 s battles as the audit, a full Graven Hollow Lord battle (won) and two video battles; 0 exceptions.
  Totals over the 8 battles (plays / peak voices / drops):
  - skills: cleave 455/3/7, lance 260/3/5, witchmark 257/3/2, shards 761/3/21, spikes 348/3/36, hoarfrost 97/3/4,
    harvest 65/3/8, gravecircle 13, bulwark 2, aegis 2 (bulwark and aegis still sound only on break / full burst);
  - Sigils: charge 19, iron 4, frost 9, hex 2, blood 2, bone 2, 0 drops;
  - new hooks: lance.hit 404 (205 dropped by the 80 ms limit: as designed), witchmark.hit 266, shards.hit 756 (65
    dropped), sigil.frost.nova 27, sigil.bone.pulse 8, sigil.area 8, gravecircle.renew 10, aegis.fill 6, lord.bone 2,
    sigil.orb 1 (the Graven Hollow Lord);
  - not proven in a run: `verdict.wave`, `winterspear.nova` (need an evolution; the bot did not take one) and
    `lord.iron/frost/hex/blood` (only the Bone Lord was fought). Their hooks compile and the audit passes.
  - music: `music.Battle` 1 start per battle (the 144 s drum loop), `music.ConquestMap` 1-2 starts per run (session logs).
  - **Peak voices rose to 22-24/24** in the Emberford and Lord battles (was 15-19): the layers cost voices. The priority
    keeps the hero's sounds; the horde pays (death.demon 63 drops in 8 battles). Watch this by ear.
- **Videos with the game's own sound** (offline AudioRenderer, frame-exact, 30 fps; `video.txt` next to the frames lists
  every cue start):
  - `docs/shots/round36/audio/r36_sound_video_1_cleave_bulwark_lance_hoarfrost_witchmark_ironsigil.mp4` (50 s, Cold Harrow):
    lance 20 + lance.hit 25, witchmark 17 + hit 25, cleave 11, Iron Sigil 2 casts (charge, release, area), battle music.
    Bulwark never broke in 50 s, Hoarfrost cast once.
  - `docs/shots/round36/audio/r36_sound_video_2_gravecircle_harvest_aegis_spikes_shards_frostsigil.mp4` (50 s, Emberford):
    shards 48 + hits 55, harvest 13, spikes 12, gravecircle 10 + renew 2, aegis.fill 2, Frost Sigil 2 casts + 6 novas.
  - `docs/shots/round36/audio/r36_sound_video_3_regent_ending_rain.mp4` (23 s, `-endingtest rain`): the ending log
    (`new/ending_rain/ending_log.txt`) shows the battle drum loop fading at the kill and `start score
    music_low_drone_light_rain` at 6.0 s.
  - The mix is the game's real level (about -25 LUFS integrated): turn the volume up to listen.
