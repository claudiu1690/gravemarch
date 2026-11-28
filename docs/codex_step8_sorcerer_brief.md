# Step 8, lane SORCERER (copy E:\Projects\Gravemarch_lanes\carry, branch round37)

You build section 4 of `docs/briefs/step8_build.md` (Fable's build brief): the Sorcerer. Read the whole brief once
(sections 1, 2, 4, 5, 8, 9.3, 10 and 11) and the seam commit (`git log -3`; `docs/step8_seam_notes.md`). The seam
already added `HeroKit` (`-hero sorcerer`, life 240, `ranged`), the `bolt`, `glyph`, `bloodray`, `redtide`
`SkillDef`s, the stubs `Core/Scripts/Spells.cs` and `Core/Scripts/HeroStaff.cs`, the hooks (`Hero.TryStartAction`
calls `TryStartBolt` when ranged; `Abilities` forwards Tick/OnKill/OnHit to `Spells` and skips ids `Spells.Owns`),
`WeaponType.Staff` with an empty `Weapons.Staff`, `Enemy.ApplySlow`, and registered the clip keys of 2.5.

## Files you own
`Core/Scripts/Spells.cs`, `HeroStaff.cs`, `HeroBody.cs`, `GearLooks.cs`, `HandGrip.cs`, `Weapons.cs` (the `Staff` kind
only), `Skills.cs` (`Missile` and the zone code), `Gear.cs`, `GearTable.cs`, `HeroPreview.cs`; new files
`Core/Scripts/AutoPilotStep8Sorcerer.cs`, `Core/Editor/GMStep8Sorcerer.cs`, `Tools/Step8Sorcerer*.ps1`. Do NOT touch
`Hero.cs` (beyond your partial file), `Techniques.cs`, `Abilities.cs`, `Build.cs`, `BuildData.cs`, `SkillTracks.cs`,
`Enemy.cs`, `GameContract.cs`, `UI/`, `FX/`, `Audio/`. Effects and sounds: call the keys of 9.3 and 7.2 with the
fallback rule of 2.3. If you need a change in a file you do not own, write the exact lines into your report.

## This run, part 1: Gate 0 renders (write the tool; Opus runs it)
`GMStep8Sorcerer.RenderGate0` (batchmode safe, or a play-mode path if needed), all four renders of section 4 Gate 0:
1. robes: outfits 01 to 06 of Sidekick Fantasy Sorcerers on the hero skeleton, hood up and hood down, battle camera and
   close, cloth through the pack's colour map in dark indigo cloth, worn leather, tarnished brass (not grey, not bright
   purple, no red), as `clothColorMap` does for the Knight-Marshal;
2. staff grip: staff in the right hand, upright, held at 40% of its length (use the enemy seat's method,
   `R36AnimCheck.SeatHaftedLong`, `HandGrip` closing the fingers), foot off the ground while running: idle, run, roll
   and the bolt cast (`k_c_bolt`) with Dark Fantasy `SM_Wep_Staff_01` and Dark Fortress `SM_Wep_Staff_02`;
3. idle: `s_idle_cast` vs `s_idle_pole` vs `k_idle` with the staff held;
4. two-hand casts with the staff held: `k_c_ray_load`/`k_c_ray_cast` and `k_c_omni`; and the fallbacks `k_c_direct`,
   `k_c_call`.
Real battle scene light, never a grey void. Per render: a contact sheet PNG and a frame sequence for a 3 s video at
30 fps (write the ffmpeg command), log `[Gate0] <render> <variant> ...` with the bolt clip's cast frame in clip seconds.
Sheets to `docs\step8_proof\gate0\sorcerer\` in this copy.

## This run, part 2: the code, with the Gate 0 picks as data
Write the whole lane with the outfit index, the staff model, the idle clip and each cast clip/fallback as ONE table at
the top of `HeroStaff.cs` (or `HeroBody.cs`), so Opus can switch after Gate 0 without other changes:
- 4.1 body and numbers (life 240, no built-in bonus, 4.8 m/s, rolls 2, flasks 3, the Sigil cast as today); the
  Apprentice's Staff starter (`GearTable`, `starter = true`, `weaponType = Staff`); `ItemDef.hero`; a worn set per hero
  in `Gear` (`wornSorcerer` in the gear file; missing = starter staff only; `worn` stays the Knight-Marshal's), one
  stash and one Grave-iron for both; Sorcerer drops re-rolled into gloves, boots, trinkets; never a Knight-Marshal
  armour/helm look on the Sorcerer and the other way round. Expose a clean API for the Select lane and the Inventory
  lane: e.g. `Gear.WornFor(string heroId)`, `Gear.Worn` meaning the current hero's set; write it into your notes.
- `HeroPreview`: able to render either hero in his worn set (the Select screen shows both at once: the second preview
  writes `GameState.HeroPreviewRT2`).
- 4.2 the Staff Bolt and all its cards (`Spells.Tracks["bolt"]`; Bursting Bolt Mastery, Bigger burst, Forked Bolt
  Capstone via the `fork` code, Bolt Storm Evolution via `volley`); the bolt leaves the staff head on the cast frame,
  upper body only, legs never stop; auto-aim nearest within 14 m, a Lord or the Regent first; with auto-aim off (F) at
  the cursor.
- 4.3 the five old spells unchanged in rule and number (left-hand flick, staff in the right hand) and the three new ones
  (Withering Glyph with `Enemy.ApplySlow`, Blood Ray, Red Tide) with their cards and Masteries.
- 4.4: no new enemy rule.
- Tests: `-hero sorcerer` with `-autotest` plays as the Sorcerer; `-spell <id>` gives that spell at battle start and
  logs every fire (`[Spell] glyph t=.. foes=.. dmg=..`).

## Part 3 (after Opus resumes you): the proofs of section 4 "Proofs" (numbers over 3 seeds, battles 1 to 5; timings;
cards; 50 Sorcerer drops; Knight-Marshal regression; player shots and videos). Write the runners now. Tune at 3x speed
(`Time.timeScale` 3 in the proof runner only), one normal-speed final run.

Then write `docs/step8_sorcerer_commands.md` and `docs/step8_sorcerer_notes.md` and stop.
