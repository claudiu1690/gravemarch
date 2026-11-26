# UI state, round 26 (the Arena)

Lane: UI (Assets/Gravemarch/UI/** only). Brief: docs/briefs/r26_arena.md ("UI"), spec docs/briefs/r23_step5_spec.md section 3.

**Contract (Core A, confirmed).**
- `GameState.BattleKind` = "Arena", with `ArenaWave`, `ArenaWaves`, `ArenaBreak`, `ArenaBreakLeft`, `ArenaQueuedPicks` (pickers after the one on screen) and `ArenaWagers` (the curse texts taken).
- The Wager comes through the altar/guard path: `ChoiceKind` = "wager", `LevelUpOffered` with two curses plus "No wager", answered by `ChooseCard`.
- UI reads the Arena fields through `GMArena` (by name).

## Player proof: `Builds/Player_r26_ui` (GMUIBuild.PlayerR26UI through GMCoreBuild; not Build/)
Run: `Gravemarch.exe -autotest <dir> -battles 1 -seed 1 -autotestProvince <rimewatch|cinder_seat> -wagers 3 -uishots <dir> -uiarena`.
Both runs won the Arena at wave 20 with 3 wagers each and no exceptions:
- **Pale, Rimewatch:** level 15, 352 s.
- **Cinder, the Cinder Seat:** level 16, 677 s, on Keep Terrace.

All shots are under docs/shots/round26/ui/.

| Item | Shot |
|---|---|
| Province card "Arena · Elite" + "Arena: 20 waves, no clock. Cards are dealt between waves." | v2_pale_rimewatch/map_card_arena_rimewatch.png (also _pale_causeway, _cinder_seat) |
| Wave 1 HUD ("Wave 1 of 20", no clock) | v2_pale_rimewatch/arena_hud_wave01.png, v2_cinder_seat/arena_hud_wave01.png |
| Break countdown ("Next wave in 5 s") | v2_pale_rimewatch/arena_hud_break_w01.png |
| A break with two cards queued ("2 more cards" beside the level) | cinder_seat/arena_break_w18_L14_2_more_cards.png, then _1_more_card.png (first build; the plate's code is unchanged since) |
| Last banked picker (no plate) | v2_*/arena_break_w01_L2_last_card.png |
| Wager picker, Pale and Cinder (title "Wager", the line, CURSE/REFUSE tags, exact curse texts, curse marks) | v2_pale_rimewatch/arena_wager_after_wave05/10/15.png, v2_cinder_seat/arena_wager_after_wave05/10/15.png |
| Active wager marks under the objective (VFX's mark + the card's name) | v2_*/arena_hud_wager_marks_w06.png |
| Wave 10 and wave 20 HUD ("Wave 20 of 20", Champion/Tyrant bar, three marks) | v2_*/arena_hud_wave10.png, v2_*/arena_hud_wave20.png |

The wave times and levels are logged in each folder's ui_levelups.txt; Core's Arena log is in report.txt.

## What changed (UI files)
- **Scripts/GMArena.cs (new):** reads the Arena fields; `MoreCards(n)` gives "1 more card" / "2 more cards".
- **Scripts/GMBattleHud.cs:**
  - In an Arena, "Wave N of 20" replaces the clock (the clock and its icon are hidden). The bar fills by waves cleared.
  - Between waves a second row reads "Next wave in N s", or "Next wave after your cards" while banked picks are open.
  - The wager row: up to three slots, each with VFX's `GMFxArena.Mark(text)` and the curse's name, the same names as its card (Swift Foes, Heavy Blows, Bitter Wounds, Another Elite, Thin Hands).
- **Scripts/GMLevelUpScreen.cs:**
  - The queued plate shows while `ArenaQueuedPicks` > 0, on level-ups only.
  - ChoiceKind "wager" shows the "Wager" plate with the line "Take a curse until the Arena ends for richer spoils from the Champion, or refuse. Dying loses the wagered loot."
- **Scripts/GMSkillStats.cs and GMUIStyle.cs:**
  - Wager cards are tagged CURSE (cold violet, as VFX's ring, never red) or REFUSE, each with its own legend line.
  - Core sends them as Keystone cards; without this fix they read "KEYSTONE: a rule that changes your whole build".
- **Scripts/GMCard.cs:** a curse card's icon is VFX's curse mark, so the card and the HUD mark match. "No wager" uses the walk-away icon.
- **Scripts/GMMapScreen.cs:** the Arena hint line. The "Arena · Elite" row comes from ProvinceView.battle.
- **Editor/GMUIBuilderBattle.cs:**
  - Wager_Marks row and the QueuedPlate.
  - "Wave 20 of 20" shrinks to fit.
- **Scripts/GMUITestShots.cs:** `-uiarena` (province cards, HUD moments, every Wager, banked pickers, a wave log).
- **Editor/GMUIBuild.cs:** PlayerR26UI.

## Found and passed on
- **Core A (fixed):** a Wager was skipped when wave 10 or 15 was still alive when the 45 s timer brought the next wave. In the first Cinder run only one Wager was offered. Core A's fix shows the Wager first; the v2 runs got all three in both factions.
