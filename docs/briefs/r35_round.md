# Round 35: finishing the map (lead, 2026-11-25)

Roadmap step 5 "One map that plays well". Owner: "start round 35. but put fable first so i can pick. delegate grunt work
to codex". Owner notes: `docs/briefs/r35_owner_notes.md`. The Hold redesign moved to step 6 (not this round).

## Standing rules (every lane)
As in `docs/briefs/r34_round.md` ("Standing rules"), plus:
- Codex lanes write code and editor scripts only: Codex's sandbox can't run Unity. Opus Core A compiles, runs the
  editor scripts, builds `Builds/Player_r35_test`, runs proofs and makes the final build after the lead's go.
- Each Codex lane uses its own scratch files (`<lane>-r35-*`), never shared names.
- File ownership this round:
  - Codex Audio: `Assets/Gravemarch/Audio/**` only.
  - Codex Looks (after Fable's brief): `Assets/Gravemarch/World/Enemies/**`, new editor scripts under
    `Assets/Gravemarch/World/Editor/R35*`, enemy prefab dressing; may read Core/Scripts/Enemy.cs, not edit it without the lead.
  - Codex Ending (after Fable's brief): `Core/Scripts/BattleRegent.cs`, `World/ConquestMap.cs`, `UI/Scripts/GMMapScreen.cs`,
    `UI/Scripts/GMResultScreen.cs`.
  - Codex Battlefields (after the owner's pick): new `World/Editor/R35Field*.cs`, new scenes under `World/Scenes`,
    `Core/Scripts/Campaign.cs` (province → battlefield/mode table).
  - Opus Core A: `AutoPilot*.cs`, `ClipCapture.cs`, `Core/Editor/GMCoreBuild.cs`, `Core/Camera/**` (round 34 leftovers).

## Fable (first; design only)
1. `docs/briefs/r35_battlefield_options.md` (first, for the owner's pick): today 20 provinces share 5 Hold battlefields
   (Cold Harrow, Gallows Heath, Vesper Abbey, Blackfen, Cinderwick, Rimewatch; plus the Pale Keep and Keep Terrace) and
   every province is a Hold. Propose 2 or 3 options: which new battlefields (owned Synty Dark Fantasy / Dark Fortress /
   Sidekick kit only, serious tone, never grey), how March, Hold and Arena are spread over the 20 provinces, and which one or
   two get built this round. For each: what the player sees and does, cost (rounds), and risk. Mark your pick. Note the
   Hold design itself is moved to step 6: don't redesign Hold rules.
2. `docs/briefs/r35_enemy_looks.md`: the stand-in enemies (scaled brute, armoured skeleton, any other stand-in you find
   in `World/Enemies` or `docs/`) dressed from owned kit so each reads as its own enemy; keep the best armour sets for
   the Storm and Eclipse tiers (`docs/briefs/r34_tier_design.md`). Name the exact owned parts where you can.
3. `docs/briefs/r35_regent_ending.md`: the Pale Regent kill → back to the conquest map with a reveal; the Storm tier shown
   as coming; he returns on every tier (owner), so never say he's gone for good. Plain words, short, what's on screen
   second by second, which owned effects/sounds.

## Codex Audio (starts now)
1. Music: `music_cinematic_darkness_falls.wav` from the pack's `zzzBonus_Music_16bit44kOnlyzzz` (owner's pick, for now)
   in battles, on the Music mixer group, looping without a gap or click (find a clean loop point or crossfade the tail;
   it is 44.1 kHz). Conquest map and menus: the same track lower, or silence; say which you chose. Ducking under story
   cues as the mix already does.
2. Sword sound: the owner says the sword's sound (swings and hits) is "really bad". Replace the sword swing and hit
   clips with heavier, weightier ones from the pack (follow `docs/briefs/r34_sound_direction.md`; avoid thin whooshes and
   anything that sounds like a kitchen knife); give 3–4 variations each; keep volumes in the existing mix ranks. List
   old → new in `docs/audio_clips_r35.md`. Do not touch the slash visual.
3. Leave the pickup cue alone unless it is trivially lower priority; note it.

## Opus Core A (after the Codex lanes report)
Compile, run Codex's editor scripts, build `Builds/Player_r35_test`, proofs per lane, the round 34 camera leftovers
(small gates/gallows pop, Cold Harrow north-gate flames in the high camera, the camera behind walls in tight corners) if
time allows, then the final build after the lead's go.

## Owner's picks (2026-11-25, after Fable's options)
- **Battlefields: Option A** (`r35_battlefield_options.md`): Redwater Ford (March) + The Cinder Seat (Arena), the remap
  (9 Holds / 6 Marches / 3 Arenas; demons on demon ground). Blackfen becomes a March: "Yes, fine".
- **Plus:** "do extra polishing on every map. i need the scenery to look beautiful, excellent. put codex to research
  sceneries and extra polish them."
- **Regent ending** (`r35_regent_ending.md`, changed by the owner): one banner only, "The Pale Keep has fallen" (drop the
  "beaten, not ended" line and the "STORM … Coming" line for now). "We need to be extra cinematic": a very good
  transition from the battle, zooming out to the conquest map with no menus on screen, and the storm rolling in; very
  good sounds. A second variant: after the Regent is beaten we sit on the map a moment, it starts raining, then the
  zoom. Build both variants (switchable) so the owner picks. "I want it extra polished": Codex researches and does a few
  rounds of polish on the cinematic. Music under the storm: `music_cinematic_reveal` from the pack.
- The enemy looks (`r35_enemy_looks.md`) go ahead as Fable wrote them (four must-do, two should-do).

## Lanes after the pick (all Codex write code/editor scripts; Opus runs Unity)
- **Codex Fields:** Redwater Ford, The Cinder Seat, the province remap (`Campaign.cs`). Owns new `World/Editor/R35Field*.cs`,
  the two new scenes, `Campaign.cs`.
- **Codex Scenery:** research (web) what makes top-down/high-camera dark-fantasy battle scenery beautiful (lighting,
  colour grading, fog, post-processing, set dressing density and silhouettes, ground variety, light pools, particles),
  write `docs/scenery_research_r35.md`, then polish every existing battlefield and the title scene in passes through
  editor scripts (`World/Editor/R35Scenery*.cs`) and URP volume/lighting assets. Owns the existing `Battle_*` scenes and
  `Title_WightGate` (not the conquest map, not the new scenes until Fields is done). Never grey; keep the colour rules.
  Each pass: Opus renders a fixed set of views per field; Codex reviews them (images) and does the next pass.
- **Codex Looks:** the enemy looks. Owns `World/Enemies/**`, new `World/Editor/R35Looks.cs`, `Core/Scripts/Enemy.cs`,
  `BattleArena.cs`, and the `Dressed` table inside `Core/Editor/GMCoreBuild.cs` (only that table; Opus puts its own
  build entries in a new `Core/Editor/GMCoreBuildR35.cs` this round).
- **Codex Ending:** the Regent ending cinematic, both variants. Owns `BattleRegent.cs`, `GM.cs` (the kill banner text),
  `World/ConquestMap.cs`, `Conquest_Harrowmark_Wide.unity`, `UI/Scripts/GMMapScreen.cs`, `GMResultScreen.cs`, new
  `Core/Scripts/RegentEnding*.cs`. Sounds via Codex Audio's cue names (ask the lead). Research (web) cinematic
  transitions, then polish passes reviewed from Opus's frame captures / video frames.
- **Opus Core A:** the only lane that runs Unity: compiles, runs editor scripts in order, renders the review sets,
  captures cinematic frames, builds `Builds/Player_r35_test`, proofs, final build after the lead's go.

## How each Codex lane works this round
Each lane has a Claude dispatcher that runs Codex (`codex --search exec -m gpt-6.2-astra ...` for web research) and,
outside Codex's sandbox, runs Unity itself through `Tools/RunUnity.ps1` (one Unity at a time: wait and retry) to compile,
run the lane's editor scripts, render review sets or build a lane test player `Builds/Player_r35_<lane>`. Review passes:
attach the renders/frames to the resumed Codex thread (`-i`). Polish lanes (Scenery, Ending) do at least 3 passes.
Opus Core A then integrates everything into `Builds/Player_r35_test`, proves it, and makes the final build after the
lead's go. Owner: put the PC to sleep only after the final build is ready.
