# Cinematics: where, and what they do for the game (Fable, 2026-12-22)

_Design note only. No code, no build. Code facts were read today from `main`; web research was done today.
"Inference" marks my own reasoning. "Unsure" marks what I could not confirm._

## 1. Honest take

- Fewer than you'd think. This is a horde roguelite played many times. Games of this kind have almost no
  cinematics, and players skip anything they have seen before.
- You already own the one that matters most: the Regent ending (camera climbs to the map, storm rolls in). That
  covers closure. Do not add a second ending or an opening film.
- The one real gap is the **Lords**. A march has 5 of them, and today a Lord walks in inside the crowd with a sound,
  a music change and a text banner. No camera move, no slowdown (checked: `MarchNamedBattle.cs`; the old duel camera
  only runs with the test flag `-lordduel`). The biggest fights of a march arrive like any other enemy.
- So: **one short camera beat when a Lord arrives, one when he falls.** Under 2 seconds each, no cut-away.
- The same two beats, plus the ending you have, are your trailer's best shots. That is the second benefit.

## 2. What other games do

| Game / source | What it does | Checked how |
|---|---|---|
| Steamworks trailer page | First trailer should be "primarily gameplay". Steam cuts a 6-second looping microtrailer from it. | Page read today |
| Derek Lieu (trailer editor), PC Gamer 2018 | Start with the game's defining feature, then build on it. | Article read today |
| "Why do Players Skip?" (Fred Z., Jul 2026) | Players skip what they have seen before, e.g. a boss intro replayed on every retry. Gives no skip percentage. | Article read today |
| Pepper Grinder, Steam thread, Mar 2024 | Players ask to skip boss intros of about 15 s (final boss about 40 s per commenters) that replay each retry. | Thread read today |
| Diablo IV, Blizzard forum | Threads asking to skip all cutscenes and dialogue. | Search summary only |
| Halls of Torment, Lord of Pain | When the Lord first appears, every enemy on the map dies and none respawn. The stage clears for him; no cutscene described. | Search summary only |
| Vampire Survivors | The Ender spawns after a cutscene of about 30 s; the final boss leads to credits. | Fan wiki via search summary; page blocked |
| Hades, Brotato, Death Must Die, Ravenswatch | Nothing found today on intro length or skipping. From memory only: Hades boss intros are a short spoken exchange; Brotato has none. **Not verified.** | Not found |
| Skip-rate numbers | No published telemetry found. | Not found |

Inference: the evidence is thin but points one way. Short and in the fight is accepted. Anything 15 s or longer that
repeats gets complaints. Halls of Torment makes a Lord matter by changing the field, not by showing a film.

## 3. Candidate moments, ranked

### 1. The Lord takes the field (arrival beat, 1.5 s)
- **What the player sees**
  - 0.0 s: his mark opens as it does today. Game time drops to 20%. The existing `lord` sound and Lord music start.
  - 0.0 to 0.6 s: the camera's aim slides from the hero toward the Lord until both are in frame. It pulls back a
    little if he is far. It stays at the normal high battle angle (pitch 50, FOV 40). One heavy shake as he stands.
  - 0.6 to 1.2 s: hold. He finishes rising (his existing rise clip). The existing banner shows:
    "<NAME> TAKES THE FIELD / Kill him to end the battle."
  - 1.2 to 1.5 s: aim slides back to the hero, time returns to normal.
- **Benefit:** the player sees who came and where he is. Five times a march the fight has a clear peak.
- **Owned assets (checked):** `CameraRig` shake, zoom punch and FOV kick already exist. Rise clip `e_rise`
  (Synty `A_MOD_SWD_KnockDown_Exit_Neut`). Sound: existing `lord` event; `cinematic_deep_boom_impact_01.wav` is in
  `Audio/Clips/Story`. One ground shock effect under him from the owned set: **unsure which**, pick in the build.
- **Close-up problems avoided:** the camera never drops or zooms in on him. He is standing, not walking, so no foot
  slide. He is no bigger on screen than today.
- **Combat rule:** the hero keeps control the whole time (he moves in slow motion like everything else). The hero
  takes no damage during the 1.5 s and for 0.5 s after. Enemies are not frozen or removed; they move at 20%.
  If a level-up card opens, the beat ends at once.
- **First time vs repeats:** the same 1.5 s every time, for every Lord. It never grows. Inference: at 5 Lords that
  is 7.5 s in a 16 to 30 minute march, which is why it needs no skip and no "seen it" save data.
- **Skip:** none needed. Nothing is taken from the player.
- **Captains:** no. They keep today's banner only. The beat stays special to Lords.
- **Rounds:** 1 build round, plus one editor check and the end-of-work player build.
- **Risk:** the Lord can spawn off screen or far away (unsure how far; the builder reads it from the mark). If the
  slide would lose the hero, pull back instead. Time scale is also set by the level-up and pause code; must not fight it.
- **When:** by the freeze rule, **after launch** (nobody refunds over it). Two honest exceptions in section 5.

### 2. The Lord falls (kill beat, 0.8 s, then what already happens)
- **What the player sees**
  - 0.0 to 0.8 s: on the killing blow, time drops to 25%. The camera punches in about 15% (no cut). Heavy shake.
    One deep boom.
  - 0.8 s on: exactly today's sequence. The horde crumbles (`Crumble()` exists), his rune flies to the hero
    (`RuneBook.FlySpoils` exists), then the field is won.
- **Benefit:** the payoff matches the arrival. It is also the cleanest 2-second clip in the game for a trailer or a GIF.
- **Owned assets (checked):** `CameraRig.Punch`, shake, the crumble, the rune flight, `cinematic_deep_boom_impact_01.wav`.
  Not the bell: the bell is the Regent's sound.
- **Close-up problems avoided:** a 15% punch from the high camera, the same size as the ending's first move.
- **Combat rule:** the battle is already won at this moment. The hero cannot be hurt. No input is taken.
- **First time vs repeats:** the same every time. **Skip:** none needed.
- **Rounds:** half a round on top of beat 1 (same code). **Risk:** low.
- **When:** same as beat 1.

### 3. Trailer camera passes (not in the game at all)
- **What it is:** 4 to 6 shots captured in the engine with a free camera, for the Steam trailer only.
  Examples: a slow drift over a full horde closing on the hero; one big skill clearing a ring; a Lord arriving
  (beat 1); a Lord falling (beat 2); the Regent ending as it is.
- **Benefit:** this is where "cinematics" earn money. The trailer is already in the plan (Release step).
- **Owned tools (checked):** `R35EndingVideo.cs` already records frame-exact video with the game's own sound, with
  no Unity Recorder. `AutoPilotStoreShots.cs` already stages crowds for store shots. Timeline is installed but not needed.
- **Close-up problems avoided:** mid and high shots only. No faces, no hands, nobody walking toward the lens.
- **In-game risk:** none. Players never see this code.
- **Rounds:** 2 (free camera for the capture tool, then capturing). Cutting the trailer goes through marketing-brain.
- **When:** **before launch**, as part of the trailer that is already planned.

### 4. The Regent comes down (reuse of beat 1, 1.5 s)
- **What the player sees:** when a banner falls and the Regent steps off the dais, the same aim slide toward him,
  with the existing banner "THE REGENT COMES DOWN". Three times in the fight. Same rules as beat 1.
- **Benefit:** the last fight uses the same language as the Lords, and leads into the ending you already have.
- **Owned assets:** all existing (`BattleRegent.cs` banners and sounds). **Rounds:** half a round. **Risk:** low.
- **When:** after launch. Only if beats 1 and 2 feel good.

## 4. What NOT to do

- **Opening film or story intro before the first march:** players came to fight; Steam shoppers want gameplay first. It is also a new screen.
- **Cut-away boss intros (camera leaves the hero, input locked):** the pattern players ask to skip; it can also get the hero killed.
- **Close-ups of any character:** shows low-poly faces, weapon grips and foot slide. Rejected before.
- **A beat for captains and elites:** too many per march; it would make the Lords ordinary again.
- **A "first time only" long version:** needs new save data and a skip rule, for a film most players see once.
- **Voice lines for Lords:** needs bought voice acting (cost unknown, a purchase decision). Not worth it for 1.5 s.
- **Per-battle arrival film for the hero:** 14 battles a march; it repeats faster than anything else.
- **Darkening the screen around the Lord:** risks the near-black look. The red glow he already has is enough.
- **A second ending, credits film or lore scenes:** the Regent ending already closes the march.
- **AI-animated scenes inside the game:** you do not trust AI animation, and it would not match the game's look.

## 5. My pick

**Build beats 1 and 2 together: "the Lord arrives, the Lord falls." About 1.5 rounds, plus checks.**
Nothing else in the game. No new screens, settings, save data or systems.

When, honestly:
- By the freeze rule this is after launch. No player refunds over a missing camera move.
- Exception A: if you yourself lose track of where the Lord is when he arrives, that is "confusing" and it is a
  fix-now item. I cannot judge that from code. It is question 2.
- Exception B: the trailer is before launch anyway, and it needs these two shots. Building them inside the trailer
  work costs the same 1.5 rounds and the game keeps them.

Trailer footage this gives you, all real gameplay:
1. A Lord arriving through the crowd (beat 1).
2. A Lord falling and the horde crumbling (beat 2).
3. The Regent ending: camera climbing to the map, the storm.
4. The free-camera passes from candidate 3.

Note: `marketing/cinematic-trailer-01/` holds an AI-generated CG trailer brief and a rough cut from 27 Nov. Since
then you decided "store art: real in-game renders only" (8 Dec). I did not watch the rough cut. See question 3.

## 6. Questions

1. Build the two Lord beats: **with the trailer**, **now**, or **after launch**?
2. When a Lord arrives today, do you lose track of where he is? **Yes / no.**
3. Trailer: **in-engine shots only**, or keep the 27 Nov **CG** idea too?

## 7. Sources (all accessed 2026-12-22)

- Steamworks, Trailers: https://partner.steamgames.com/doc/store/trailer (read)
- PC Gamer, "The art of making effective game trailers", A. Wiltshire, 21 May 2018:
  https://www.pcgamer.com/the-art-of-making-effective-game-trailers (read)
- Fred Z., "Why do Players Skip?", 13 Jul 2026: https://fredzed.substack.com/p/why-do-players-skip (read)
- Pepper Grinder Steam thread "Please let me skip boss intros", 29 Mar 2024:
  https://steamcommunity.com/app/2076580/discussions/0/4358995119366644009 (read)
- Blizzard forum, unskippable cutscenes: https://us.forums.blizzard.com/en/d4/t/unskippable-cutscenes/4616 (search summary only)
- Gamepressure, Halls of Torment Lord of Pain guide:
  https://www.gamepressure.com/newsroom/halls-of-torment-how-to-beat-lord-of-pain-first-final-boss-explai/zc5acc (search summary only)
- Vampire Survivors wiki, The Ender: https://vampire-survivors.fandom.com/wiki/The_Ender (page blocked; search summary only)
- Project files read: `Core/Scripts/March/MarchNamedBattle.cs`, `March/MarchWaves.cs`, `Battle.cs`, `BattleRegent.cs`,
  `RegentEnding.cs`, `R35EndingVideo.cs`, `Core/Camera/CameraRig.cs`, `Audio/GMAudio.Events.cs`, `UI/Scripts/GMTitleScreen.cs`,
  `docs/anim_r36_clips.txt`, `docs/briefs/r35_regent_ending.md`, `docs/plan/plan.json`, `Packages/manifest.json`.
