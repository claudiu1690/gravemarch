# Core A state, round 28: debug panel (2026-11-24)

Brief: `docs/briefs/r28_debug_panel.md`. Proof build: `Builds/Player_r28_debug` (GMCoreBuild.PlayerR28Debug).
`Build/` is NOT rebuilt yet; it is still r27 (2026-11-24 08:16). It waits for the lead's go.

## What it does
- **F10** opens the panel on the title screen, character creation and the conquest map. It never opens inside a battle.
  Esc or F10 closes it. The title screen has a corner hint "F10: Debug". The panel is dark oak IMGUI, scaled to
  the screen height, with a scrolling list. Mouse and keyboard both work.
- **Compiled only with `GM_DEBUG`.** `GMCoreBuild.BuildExe` adds it through `extraScriptingDefines` to every player
  build, Build/ included. Pass `-nodebugpanel` to leave it out, which release builds will do later.
  `DebugPanel.cs` is wrapped in `#if GM_DEBUG`, so the editor doesn't compile it.
- **Quick play:**
  - A Provinces tab lists all 20 Harrowmark provinces with type, battlefield and faction. A Battlefields tab lists
    each scene with the modes it supports.
  - Options: Difficulty (Night only; the panel says it is the only one built), Start corner (Random / SW / SE / N),
    Road direction (Normal / Reversed), Faction (As the province / Pale Court / Demons), Seed (blank = random),
    Start level 1–20, and a Play button.
  - It uses the save's hero, gear, Sigils and Domains, or a default hero when there is no save.
  - A line on the panel says nothing is kept. After the battle, the game returns to the screen it came from and the
    panel reopens with "Back from quick play. Nothing was saved."
- **Unlock in the save:**
  - A confirm box reads "This changes your saved campaign. A backup is made first." with Unlock / Back.
  - *Unlock all provinces* sets a saved `unlockAll` flag, so every non-start province can be attacked.
  - *Unlock all difficulties* has a hook for built tiers. Only Night is built, so today it reports "nothing to change".
  - Before any write, the save and gear files are copied to `<file>.bak_yyyyMMdd_HHmmss`, and the panel shows the path.
  - *Restore last backup* copies the newest backup back and reloads.

## How quick play works
- It reuses the normal battle setup: GM clones the live province, applies the mode, scene and faction overrides, then
  runs the existing `Load(scene, StartBattle)`.
- Start corner and road direction go through `GM.QuickArgs`. `AutoPilot.ArgInt` checks those first, so the existing
  `-startcorner` / `-roadreverse` code paths do the work.
- The seed is set with `Random.InitState`. Start level adds level-ups with picks after `battle.Begin`.
- `GM.QuickPlayActive` blocks:
  - PayEnding (no loot is banked);
  - province taking;
  - all five `campaign.Save()` sites.
- `Gear.NoPersist` blocks gear writes. When quick play ends, the campaign is restored from a JSON snapshot taken
  before the battle.

## Files changed (all Core A)
- New: `Assets/Gravemarch/Core/Scripts/DebugPanel.cs`.
- `GM.cs`: QuickPlay, QuickGo, QuickStartLevel, EndQuickPlay, BackupSave, UnlockAllProvinces, UnlockAllDifficulties,
  RestoreLastBackup, and the save guards.
- `Campaign.cs`:
  - `ToJson` / `FromJson`;
  - the `unlockAll` field;
  - an Attackable rule for `unlockAll`;
  - `Province.Clone`;
  - `SavePathOverride`.
- `Gear.cs`: `NoPersist`.
- `AutoPilot.cs`: `ArgInt` reads `GM.QuickArgs` first.
- `Battle.cs`: `DebugFinish(won)`, used only by the self-test.
- `Editor/GMCoreBuild.cs`: GM_DEBUG define, `-nodebugpanel`, `PlayerR28Debug`.
- No other lane's files were touched.

## Proof (`Builds/Player_r28_debug`, 1920x1080, self-test `-debugpaneltest`)
The self-test uses its own save folder (`docs/shots/round28/debug/saves/`), never the owner's save.

All shots are in `docs/shots/round28/debug/`. The contact sheet is `debug_sheet.png`; I checked it myself.

| # | Shot | Result |
|---|---|---|
| 1 | `01_panel_title.png`, `03_panel_map.png` | The panel is open on the title screen and on the conquest map. |
| 3 | `02_map_before_unlock.png` | Fresh save: 2 of 20 provinces open to attack. |
| 3 | `04_unlock_confirm.png`, `05_unlock_done.png` | The confirm box, then the backup path: `saves/gravemarch_save.json.bak_20261124_110252`. |
| 3 | `06_map_after_unlock.png` | 19 of 20 open. The 20th is the start province, which is already held. |
| 3 | `07_map_after_restore.png` | Restore brings back 2 of 20. |
| 2 | `10_quick_regent_0030.png` | The Pale Keep at 0:30: the Regent bar and "BREAK THE THREE BANNERS". |
| 2 | `11_quick_heath_corner_n_0030.png` | The Blackfen province on the Gallows Heath field, as a Hold. The log shows "start corner 2 of 3 at (0, 0, 27)", which is N. |
| 2 | `12_quick_march_reversed_0030.png` | Mirewake March with the road reversed (`reverse 1`): "MARCH TO THE HEX MUSTER". |
| 2 | `13_quick_demon_arena_0030.png` | Rimewatch Arena with the Demons faction: "CLEAR THE WAVE", wave 2 of 20, demon mobs. |
| 2 | `14_panel_after_win.png` | Back at the map with the panel open after the Regent win. The save file's time is unchanged (09:02:53) and 1 province is still held. |

- All four quick plays left the save file's time and the held count unchanged.
- `debugtest.txt` has the step log; `debugtest.log` is the player log.
- Logs: **0 exceptions**.

## Caveats / not done
- The win in the proof run is forced by the test hook (`Battle.DebugFinish`), not fought. It goes through the real
  Win → Result → ReturnToMap path.
- Only 1920x1080 was shot. The layout scales by height, but 1280x720 was not captured.
- The land screen is not covered by a shot. F10 is allowed in the Title, CreateHero and ConquestMap states.
- The Regent reports BattleKind "Hold", because the contract has no Boss kind. The panel shows it as "Boss".
- Unlock all difficulties is a no-op until Storm and Eclipse exist. The hook is `builtTiers` in `GM.UnlockAllDifficulties`.
- The scratch files `sheet_panel_v1.png` and `sheet_quick_v2.png` in the shots folder are early review sheets. They
  can be ignored.

## Final build (lead's GO, 2026-11-24)
- Built with `GMCoreBuild.PlayerR28Final`, which runs as r27's final with GM_DEBUG on. The log is
  `docs/build_r28_final.log`: Succeeded, 0 errors, 1931.9 MB.
- Before the build, Build/ (r27) was mirrored into Build_previous/ (robocopy exit 3). No Gravemarch.exe was running
  from either folder.
- **Build/**: data 2026-11-24 11:09:13; Assembly-CSharp 11:09:44 (contains DebugPanel).
- **Build_previous/**: r27, data 2026-11-24 08:15:57; Assembly-CSharp 08:16:32 (no DebugPanel).
- Deleted the leftover sheets `sheet_panel_v1.png` and `sheet_quick_v2.png`.
- **Smoke test from Build/Gravemarch.exe** used `-debugpaneltest` with its own save folder
  (`docs/shots/round28/final_smoke/saves/`).
  - The panel opened on the title screen (`01_panel_title.png`) and on the map.
  - The Pale Regent quick play ran at 0:30 (`10_quick_regent_0030.png`), won, and came back to the panel
    (`14_panel_after_win.png`). The save file's time was unchanged.
  - The other three quick plays and unlock/restore also passed. `smoke.log` has **0 exceptions**.
  - The contact sheet is `smoke_sheet.png`, which I checked.
- **Not verified: a real F10 keypress.** The self-test opens the panel through the same state that F10 toggles. My
  attempt to inject F10 from outside could not focus the game window, so I stopped. Please press F10 once by hand on
  the title screen.
