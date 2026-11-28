# Step 8, lane SELECT (copy E:\Projects\Gravemarch_lanes\domains, branch round37)

You build section 6 of `docs/briefs/step8_build.md` (Fable's build brief): the Heroes screen, a conquest per hero, the
shared profile, and the one-time migration of the old save. Read the whole brief once (sections 1, 2, 6, 8 and 11 at
least) and the seam commit (`git log -3`; `docs/step8_seam_notes.md`), which already added `HeroKit`, the
`GameContract` members of 2.2 (`FlowState.ChooseHero`, `GameState.HeroId`, `GameState.Heroes`/`HeroSlotView`,
`GameRequests.OpenHeroes`, `ContinueHero`, `NewConquest`, `GameState.HeroPreviewRT2`) and an empty
`UI/Scripts/GMHeroSelectScreen.cs`.

## Files you own
`Core/Scripts/GM.cs`, `Core/Scripts/Campaign.cs` (the save part), `Core/Scripts/Carry.cs` (`Restore`),
`UI/Scripts/GMHeroSelectScreen.cs`, `UI/Scripts/GMTitleScreen.cs`, `UI/Scripts/GMCreateHeroScreen.cs`,
`UI/Scripts/GMUIRoot.cs`, `UI/Editor/GMUIBuilderMenus.cs`; new files `Core/Scripts/AutoPilotStep8Select.cs` (bot/proof
paths), `Core/Editor/GMStep8Select.cs` (editor tests, fixture saves, proof runners), `Tools/Step8Select*.ps1`.
Do NOT touch `Build.cs`, `BuildData.cs`, `Hero.cs`, `HeroBody.cs`, `Gear.cs`, `GearTable.cs`, `HeroPreview.cs`,
`GameContract.cs`, the map screen files, `FX/`, `Audio/`, the Inventory files (`GMArmoury.cs`, `GMItem*.cs`,
`GMGear.cs`, `GMSpoils*.cs`, `GMPickupNotice.cs`, `GMPreviewFit.cs`, `GMUIBuilderGear.cs`).

## What to build (section 6, all of it)
- 6.1 the flow: title ("Continue" when any conquest exists, resuming the last played hero; "Heroes"; "Options";
  "Credits"; "Quit"); the Heroes screen with two panels (Knight-Marshal left, Sorcerer right), each with its turning
  preview, name plate, one line, the labelled "Attack" row, the labelled "Conquest" plate, "Continue conquest" (only
  with one in progress) and "Start a new conquest"; under both the shared line and "Back"; the confirm panel with the
  hold button ("End it and start anew") and "Keep it"; a new conquest goes to Create Hero (same screen for both, a
  `HeroLook` per hero) then the map. `HeroKit.Set(...)` before anything reads the hero.
- The previews: the left panel uses today's `HeroPreview` render texture; the right one writes
  `GameState.HeroPreviewRT2`. `HeroPreview.cs` and `HeroBody.cs` belong to the Sorcerer lane: if the preview needs a
  call that does not exist (e.g. "show hero X in his worn set"), use what exists (render the Knight-Marshal body for
  both if there is no Sorcerer body yet) and write the exact call you need into your report; Core A wires it after the
  Sorcerer merge.
- The worn set per hero is the Sorcerer lane's (`Gear.cs`). Do not edit it; read whatever `Gear` exposes and report what
  you need.
- 6.2 the look: built in `GMUIBuilderMenus.cs` from the sprites `GMUIStyle` already serves (Synty INTERFACE Dark Fantasy
  frames, plates, backgrounds, rules, dividers, the selected mark, greebles). Dark oak. No new sprite, no flat fill,
  no drawn stand-in. Selected panel shows the existing selected frame; the other dims a little, never grey. Text fits at
  1920x1080 and 1280x720 with "Level 97" and "20 of 20 provinces".
- 6.3 saves: per-hero conquest files (`gravemarch_save_knight.json`, `gravemarch_save_sorcerer.json`, `SaveData`
  version 3 with `hero`), `gravemarch_profile.json` (`version`, `lastHero`, `sigils`), migration steps 1 to 6 exactly
  as written (backup `gravemarch_save.json.before_step8`, never deleted; version 1/2 without `hero` loads as the
  Knight-Marshal; the attack migration of step 4; the spell-to-technique swap of step 5 with one log line per swap;
  gear file needs no migration). `-savedir`/`SavePathOverride` keep working (they name a folder holding all files).
  Safety rule: a failed migration leaves the old file and the title offers Continue from it, reason in the log;
  nothing written that cannot be read back (temp file then swap, as today).
- The bot/autotest must be able to start a conquest as either hero (`-hero sorcerer` already exists from the seam;
  check that `-autotest` paths still work end to end with per-hero files).

## Proofs (section 6 "Proofs") and their runners
Write an editor test runner (fixture saves created inside this copy under `Temp\step8_select\fixtures\`: a round 36
version 1 file, a round 39 version 2 mid-conquest file with three spells, a carried Sigil and a skull, a version 2
file with a pending defeat, and no file; for each, log files on disk after start, hero, level, held provinces,
skulls, carried Sigil, skills before and after, backup name and size; start twice: second start changes nothing),
then player-build proof paths for: two conquests, new conquest with the confirm panel, the loss rollback
(Knight-Marshal file byte-identical), and the shots (Heroes screen with no/one/two conquests, the confirm panel, the
title with and without Continue, at 1920x1080 and 1280x720, and the side-by-side shots of 6.2 against Create Hero and
the map's province card). Shots via the game's existing autotest screenshot path, written under
`docs\step8_proof\select\` in this copy.
