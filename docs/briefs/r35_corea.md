# Round 35: Opus Core A — integrate, prove, (after the lead's go) final build

All five Codex lanes are done. Read `docs/briefs/r35_round.md` (standing rules), `docs/briefs/r34_round.md` ("Standing rules")
and the lane write-ups: `docs/audio_state_r35.md`, `docs/audio_clips_r35.md`, `docs/looks_state_r35.md`,
`docs/fields_state_r35.md`, `docs/scenery_state_r35.md`, `docs/ending_state_r35.md`.

## Standing rules (short)
- Not git; never commit. Unity only through `Tools/RunUnity.ps1`, one Unity at a time, `-logFile` inside the project.
- Never build or launch while `Gravemarch.exe` runs from `Build/` or `Build_previous/`. Test runs use `-savedir` inside the
  project; never the owner's save in LocalLow. Never send keys or clicks to other windows. One test exe at a time.
- Owned art only. Serious tone, never grey. Red only for elites/captains/bosses/Lords; magenta only for the enrage; pale gold
  for lit ground. Plain in-game text, no "Host".
- Do NOT re-run the old World builders (`BattleBuilder`, `HeathBuilder`, `MarchBuilder`, `TerraceBuilder`): they wipe the
  scenery polish. Scenery re-apply entry: `Gravemarch.WorldEditor.R35Scenery.ApplyPass8AndLanePlayer`.
- Rollback copy of the 9 pre-polish scenes: `E:\Projects\Gravemarch\Backups_r35_scenery_before\`.
- Your build entries go in a new `Core/Editor/GMCoreBuildR35.cs`.
- You may now edit any lane's files for the fixes below (the lanes are finished).

## 1. Integrate
1. Compile. Run in order: `RegentEndingSetup` (idempotent), `R35Looks.Apply` (regenerates the library), then the GMAudio
   audit (expects 78 cues / 131 WAVs / 5 groups). The Fields and Scenery scenes are already saved; check all 10 battle
   scenes plus the Title are in the build list.
2. Fixes:
   a. **Redwater Ford red crystals**: the scattered red crystals break the colour rule (red = elites/bosses only) and the
      water is wine-red. Recolour the crystals (dim amber/ember or cold teal) in `R35FieldFord.cs` / its materials,
      rebuild the Ford scene (`R35FieldFord.Build`), and soften the water toward dark umber/peat if elites' red marks don't
      read. Proof: a real fight shot on the Ford with an elite or captain on screen.
   b. **DebugPanel.cs**: update the province table (Blackfen, Mirewake, Redwater, Cinderwick, Emberford, Brandholt,
      Scorchmoor, Ironmaw, Sanguine Stair, Cinder Seat), add Redwater Ford and Cinder Seat to its field list, fix the
      comment naming `Marches23`/`Gallows27`.
   c. **Texture size**: `World/Generated/R35Scenery/` is 176 MB, several PNGs 16–22 MB. Set import max size (2048, or
      1024 for flames) and compression; no visible loss in the high camera.
   d. **Ending**: during the map reveal the Keep's province colour goes green (ours) → orange → green. Find out why; if
      it's a bug, make it turn ours once and stay. Candle glow at the frame edges during the pull-back: trim if easy.
3. Build `Builds/Player_r35_test` (GM_DEBUG proof player).

## 2. Proofs (shots under `docs/shots/round35/corea/`, write-up `docs/core_state_r35.md`)
- **Smoke**: autopilot a battle on every battlefield (8 old + Redwater Ford + Cinder Seat; seed 1). Win/loss, time, level,
  0 exceptions. Plus a 6:00 Hold on Cold Harrow.
- **Frame rate**: `-hordefill 300` on Cold Harrow, Vesper Abbey, Cinderwick, Redwater Ford, Cinder Seat: min/avg fps.
- **Scenery in play**: one mid-fight high-camera shot per battlefield with a crowd on screen.
- **Enemy looks** in a real wave: an Arena run with the Grave Guard, Grave Ranger, Cinder Legionary, Cinder Hurler on
  screen (hit flash, death fade, weapon in the grip; the Legionary axe edge). Tomb-bearer / Slag Golem have no wave slot:
  do NOT add one; just confirm they spawn via a debug spawn if one exists.
- **Ending**: both variants (`-endingtest zoom|rain`), frame sheets; skip at 2.25 s; a second Regent kill on the same
  save; quit mid-cinematic then Continue (save sane, loot choice offered once).
- **Sound**: a `-soundlog` battle: peak voices, the new sword clips and the music loop playing, 0 errors.
- **Round 34 leftovers, if time**: small gates/gallows pop, Cold Harrow north-gate flames filling the high camera, camera
  behind walls in tight corners.

## 3. Report to the lead, then wait
Report results + the shot paths the lead must look at (one per field, the ending sheets, the looks, the Ford elite).
**Do not touch `Build/` until the lead says go.** After the go: check no Gravemarch.exe runs from Build/ or
Build_previous/, mirror `Build/` → `Build_previous/` (replace), build the release player into `Build/`, smoke test it
(3 battles incl. Redwater Ford, `-savedir` inside the project), report.
