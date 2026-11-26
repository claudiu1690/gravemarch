# Round 34: sound and fixes (lead, 2026-11-25)

Roadmap step 5 "One map that plays well" (Fable's mix, owner's yes). Owner: "start round 34 now. split the work between
codex and opus. give more to codex if you can. fable stuff will remain for fable".

## Standing rules (every lane)
- Project: `E:\Projects\Gravemarch` (Unity 6000.6.5f1, URP). Not git; never commit. Steam PC game.
- Proof in a player build under `Builds/Player_r34_<lane>`; shots/logs under `docs/shots/round34/<lane>/`; write-up
  `docs/<lane>_state_r34.md`. Only Opus Core A writes `Build/`, after the lead's go.
- Never build or launch while `Gravemarch.exe` runs from `Build/` or `Build_previous/` (the owner may be playing).
- One Unity at a time: before any Unity batchmode run, check no Unity.exe has this project open (`Temp/UnityLockfile`
  present and locked, or a Unity.exe whose command line has `Gravemarch`); if so wait and retry. Keep runs short.
  Always pass `-logFile` to a file inside the project.
- Test runs: `-savedir` inside the project, never the owner's save in LocalLow. Never send keys or clicks to other
  windows. Run test exes one at a time; stop your own when done.
- Owned assets only. Sounds only from the Gamemaster pack at
  `E:\Assets\Gamemaster_Audio_Pro_Sound_Collection_v1.3_16bit_48k\Gamemaster Audio - Pro Sound Collection v1.3 - 16bit 48k`
  (bought; sound list PDF inside). Copy only the clips used into the project, never the whole 2.4 GB.
- Serious, grounded tone: no cartoon, comedy, retro/8-bit, sci-fi or gun sounds.
- Plain in-game text; every control labelled; no "Host". Colours: red only for elites/captains/bosses/Lords, magenta for
  the enrage, pale gold for lit ground; never grey.
- File ownership this round (do not edit another lane's files; ask the lead):
  - Codex Sound: new `Assets/Gravemarch/Audio/**`; call sites in Core/Scripts (Hero, Enemy, Horde, Skills, Abilities,
    Battle, BattleMarch, BattleArena, BattleRegent, Reaping, Relics, Gear) and UI/Scripts; `GameContract.cs` (new events
    only, additive).
  - Codex Fixes: `Core/Scripts/FieldPlaces.cs`, `FieldPlacesLib.cs`, `BattlePlaces.cs`, `Core/Camera/**`.
  - Opus Core A: `AutoPilot*.cs`, `ClipCapture.cs`, `Core/Editor/GMCoreBuild.cs` and build/test scripts.
  - Fable: `docs/briefs/r34_sound_direction.md`, `docs/briefs/r34_tier_design.md` only.

## Fable (design only)
1. `r34_sound_direction.md` first (short): the sound of Gravemarch (tone, weight, what to avoid), and for each event in
   the Sound lane's list which pack folders/kinds fit and how loud it is next to the others (a priority order for a
   300-enemy horde). Music: judge the pack's 32 bonus tracks by name and length only and mark which might fit; the owner
   listens and decides.
2. `r34_tier_design.md`: one page, no build: how Night, Storm and Eclipse tiers look and play different (tier glow not
   red, gear per tier, new behaviours, modifiers), the map boss and unlocks, what carries over to a new map, and what
   rounds 34–36 must not break.

## Codex Sound (the biggest lane)
- An audio system: `GMAudio` manager (pooled sources, voice limits per sound, distance falloff for the high camera,
  pitch/volume variation), an AudioMixer with Master, Music, SFX, UI and Ambience groups, volumes saved in settings (no
  menu yet; Options gets sliders in step 9).
- First set: sword swings and hits, hero hurt, enemy deaths (skeleton bone breaks, demon), Sigil and spell casts (each
  of the 10 skills and the Sigils), footsteps (hero only), pickups and loot, level-up, card pick, menu clicks and hovers.
- Boss and story cues: the bell, the Regent's sweep, lunge and rune ring, banner falls, banners on screen (captain,
  Warden, shrine, altar, Reliquary), the Lord's entrance, victory and defeat.
- Ambience per battlefield (Cold Harrow graveyard wind, Gallows Heath moor wind, Vesper Abbey dusk, Blackfen/marsh,
  Cinder fields fire) and the conquest map.
- Mix: a horde of 300 must not turn to noise: limits per sound, the hero's own hits and boss cues on top.
- Follow Fable's `r34_sound_direction.md` once it exists; start with the system while it is written.
- Proof: a log per battle of every sound played (count, peak voices), 0 exceptions; a short list of every clip used
  with its pack path. No shots needed for sound, but a `-sounddebug` overlay of voices in use is welcome.

## Codex Fixes
1. **The Reliquary camp is too harsh early** (round 33 smoke: the bot lost Blackfen at 3:50 and Graven Hollow at 2:39,
   most damage from the camp elite's slams and the necromancer's bolts after waking the camp at 1:34 / 3:19). Old Hold
   rules stay. Change: before 2:00 the camp stands at Act I strength, it grows to today's late-Act-II strength by 3:00,
   and it still stands still until woken. Proof: Blackfen and Graven Hollow, seed 1, won; Cold Harrow still won; levels at
   6:00; the camp's damage share.
2. **The camera ends up inside the big statue on Cold Harrow** (`docs/shots/round33/corea/banner_1610/
   33_banner_thecaptainrises.png`, all teal at 1:00). Big set pieces between camera and hero must fade (round 31's
   rule); and the camera must never sit inside a mesh (pull in or fade it). Proof: the same moment and three more near
   big statues and towers on Cold Harrow, Gallows Heath and Vesper Abbey.

## Opus Core A (tests, integration, final build)
- Proof harness for both Codex lanes: sound log in AutoPilot, the seeds and provinces above.
- When each Codex lane reports, build `Builds/Player_r34_<lane>` if Codex could not, run its proofs, check its shots, and
  report compile errors back to the lead.
- Owner notes from playing round 33, when they come.
- After the lead's go: mirror `Build/` into `Build_previous/`, build `Build/`, smoke test as in round 33.
