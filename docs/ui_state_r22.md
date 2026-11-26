# UI state, round 22: the owner's review of the round 21 build (2026-11-21)

## 1 and 3. Level-up cards sat low, then sank further every level
- **Cause (UI, round 21):** to centre a two-card offer, `GMLevelUpScreen.Show` read each card's current position and
  made it the card's new landing spot. When the level-up screen opens, `OnEnable` first snaps every card to the start
  of its pop-up, 240 units below its spot. So `Show` saved a spot 240 lower, and the next level-up 240 lower again:
  cards at -240, -480, -720 … until they went under the War Belt and off the screen.
- **Fix:** the landing spot is the built layout. It is saved on the card when the prefab is built (`GMCard.layoutHome`),
  and only its x changes for one, two or three cards (`GMCard.PlaceX`). Nothing reads a position back from a card mid-animation.
- **Check:** see "Proof" below.

## 6. The Armoury's live hero
- **Cause (UI):** Core renders the dressed hero into `HeroPreviewRT` only while `GameState.ArmouryOpen` is true
  (GM.ArmouryPreview). The UI never wrote that flag, so the Armoury showed whatever was left in the texture.
- **Fix:** GMArmoury sets `ArmouryOpen` on enable and clears it on disable. The view also re-reads the texture when
  Core swaps it.
- **Idle and dressing:** these are Core A's. `GM.DressBody` runs on GearChanged, and Core A says it applies the
  weapon type's idle and the greatsword hold on the preview.
- **For Core A:** `ArmouryPreview` returns unless the flow is ConquestMap, so from the pause menu there is no live
  hero yet. Please create or enable the preview while paused too (item 7).

## 7. Gear in battle
- **UI side:** the pause menu's Armoury opens read-only only while `GameState.GearLocked` is true. The Armoury reads
  the lock live. The read-only line now says "Gear can't be changed right now."
- **For Core B:** `GM.GearOpen` is false while paused in battle, so Equip, TakeOff, Salvage and Temper are ignored
  there. Lift that and clear `GearLocked` while paused. The UI needs no further change.

## Player-side screenshots (new, `Scripts/GMUITestShots.cs`)
Only with `-uishots <dir>`, next to Core's autopilot:
- **Level-ups:** shots at level-ups 1, 5, 10, 15 and 20 and at the first altar and guard choice, just after the cards
  land (0.62 s; the autopilot picks at 0.7 s). Every level-up logs the cards' positions to `<dir>/ui_levelups.txt`.
- **With `-uiarmoury`:** two test pieces go into the stash. The autotest never saves gear: `Gear.Persist` is false under
  `-autotest`. The autopilot's first attack is held while the Armoury is shot:
  - open (two frames a second apart, to show the idle);
  - after equipping a Tempered helm;
  - after equipping a Lordly greatsword (two frames);
  - then the greatsword in hand in battle.
- **Commands:**
  - `Gravemarch.exe -autotest <dir> -battles 1 -seed 1 -uishots <dir> -screen-width 1920 -screen-height 1080 -screen-fullscreen 0`
  - add `-uiarmoury` for the Armoury run.

## Proof in the player (Builds/Player_r22, built 17:35 with these fixes)
- **Run 1** (`docs/shots/round22/ui/player_levelups/`: plain plan, seed 1, Cold Harrow, 16 card screens):
  - shots: levelup_05_L5, levelup_10_L9, levelup_15_L12, levelup_choice_guard_L9;
  - `ui_levelups.txt`: every card screen lands at y 20, the cards' bottom at 240 px and top at 860 px on a 1080 screen,
    from the first level-up to the last. The guard's two cards sit at x -565 / +565, same height.
- **Run 2** (`docs/shots/round22/ui/player_armoury/`: explore plan, seed 2, with `-uiarmoury`, 21 card screens):
  - level-ups: levelup_01_L2, levelup_05_L5, levelup_10_L9, levelup_15_L13, levelup_20_L16;
  - choices: levelup_choice_altar_L9, levelup_choice_guard_L13. All 21 screens land at y 20 (log).
  - Armoury:
    - armoury_1_open and armoury_1b_open_1s_later: the live hero idling; the pose differs between the two frames;
    - armoury_2_helm_on: the Rimewatch Helm on him at once;
    - armoury_3_greatsword_on and armoury_3b: the greatsword in both hands, in the greatsword idle.
- The cards clear the War Belt: their key plates end above the socket row.
- **Not yet proven in the player:**
  - the Build Sheet refresh after a mid-battle swap (Core B's `-gearswap` run), and the long hero-number fix. Both are
    in code after Player_r22 and wait for Core A's next build.
- **Seen in the player, for Core:**
  - The Armoury's stat rows on the map read "-" for Damage, Life and Flasks; `HeroStats` is empty or "-" outside battle.
  - A passive's first row reads "+0 -> 15% faster": the "now" value is "+0" for a passive not taken yet.

## The Build Sheet after a mid-battle swap (Core B's add-on)
- **Fix:** the pause screen refreshes on `GameEvents.GearChanged`, and also when the worn list or the hero's stat rows change.
- **Proven in the player** (Builds/Player_r22 at 17:52, Core B's `-gearswap`; `docs/shots/round22/ui/player_gearswap/`):
  - `2_paused.png`: before. Sword, 2 foes, reach 2.3 m, life 320, worn sockets empty, Iron 2.
  - `3_paused_after_equip.png`, 0.3 s after the two Equip requests in the same pause: Greatsword, 5 foes, reach 3.1 m,
    life 352, the greatsword and helm in the Worn gear sockets, Iron 3 ("provinces 2, gear 1").
  - `gearswap_report.txt`: Core B's numbers agree with the sheet.
- **Fix after that run (not in a build yet):** a hover tip left open while the sheet changes is now closed. In the shot,
  the real mouse sat on the Reach row and its tip still said 2.3 m.
- **For Core:**
  - The Marshal's Cleave tile still says "Reach 3.2 m" after the swap: its `SkillView.stats` do not follow the weapon.
  - The War Belt's health under the pause stays 320 until the game resumes (the HUD is not refreshed while paused).

## Lead's review of the player shots (2026-11-21, evening)
1. **The white diagonal streaks across the level-up cards:**
   - **Cause:** the round 17 "landing glint", a tall glow that sweeps across every card as it lands (0.3-0.8 s).
     The player shots are taken at 0.62 s, right in it.
   - **Fix:** removed. Only a Legendary card's sheen remains, masked to its frame metal.
   - **Proof:** player shots `docs/shots/round22/ui/player_v2/levelup_01_L2`, `_05_L5`, `_10_L9`, `_15_L12`, `_20_L16`,
     `levelup_choice_altar_L9` and `levelup_choice_guard_L13` have no streaks. All 21 card screens land at y 20 (`ui_levelups.txt`).
2. **The Armoury hero framed badly:**
   - **Fix:** new `Scripts/GMPreviewFit.cs` on the hero panel. While the Armoury is open it moves Core's preview camera
     along its own view line to fit the dressed body plus the held weapon: about 75% of the panel's height, centred
     in the visible part of the texture. It is smoothed, so the idle does not make it pump.
     - Only the camera's position changes. Its rotation, field of view and texture stay Core's.
     - **For Core A:** if you would rather own this in HeroPreview, the maths is in that one file.
   - **Proof:** `player_v2/armoury_1_open.png` (sword) and `armoury_3_greatsword_on.png` show the hero whole, between
     the socket columns, with the greatsword inside the panel.
3. **YOUR STATS:** in this build (Core A's) the rows show numbers (Damage 20, Life 320, Flasks 3), not "-".
4. **A long single-row value overflowed the card in the player** ("Biting Cold": "slows 10% more, lasts 1 s longer -> ...").
   It now wraps to two lines and shrinks to 32 at the least. This is in code and the prefab, not yet in a player build.
