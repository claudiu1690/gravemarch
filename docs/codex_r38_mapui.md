# Codex brief: round 38 conquest map UI options (render lane, copy `domains`)

Project: Gravemarch, a Steam PC dark-fantasy horde roguelite. Unity 6000.6.5f1 URP. You work ONLY in
`E:\Projects\Gravemarch_lanes\domains` (a full project copy, branch `round37`). Another agent works in the other copies
and in the main project `E:\Projects\Gravemarch`: never read-modify-write anything there.

## Goal
Build Fable's three conquest map UI options (A, B, C) behind one switch, plus a player-side render harness, so the
Claude dispatcher can build one player and capture every render at 1920x1080. This round only makes **screenshots for
the owner to pick one option**. It is not the final build of the pick, but keep the code clean enough that the picked
option can ship later with the other two deleted.

## Read first
- `docs\briefs\r38_map_ui.md`: Fable's whole design. Sections 2.1 to 2.6 are shared by all three options; sections 3,
  4, 5 are options A, B, C; section 7 is the render list. Follow it. Where you cannot, write down why.
- `docs\briefs\r38_owner_review.md` note 7: the owner's words ("afraid to use hover or CLICK on the domain points").
- `docs\briefs\r38_round.md`: the round's workflow and rules.
- Today's map UI: `Assets\Gravemarch\UI\Scripts\GMMapScreen.cs`, `GMHoverTip.cs`, `GMDomainLedger.cs`, `GMDomainRank.cs`,
  `GMUIStyle.cs`, `GMUIRoot.cs`; the prefab is made by `Assets\Gravemarch\UI\Editor\GMUIBuilderBattle.cs` (map screen,
  around line 640) inside `GMUIBuilder`. Game data: `BuildData.cs`, `Stats.cs`, `Battle.cs`, `Enemy.cs`, `Hero.cs`,
  `Horde.cs`, `Skills.cs`, `Campaign.cs`, `CampaignRules.cs`, `Progression.cs` (under `Assets\Gravemarch\Core\`).
- Existing player harnesses for patterns: `Assets\Gravemarch\UI\Scripts\GMUITestShots.cs` (`-uishots`),
  `Assets\Gravemarch\Core\Scripts\AutoPilot.cs` / `AutoPilotR37.cs` (`-autotest`, `-carrytest`).
- Builds: `Assets\Gravemarch\Core\Editor\GMCoreBuildR37.cs`, `GMCoreBuildR36.cs` (`Prepare()`), `GMCoreBuild.cs`
  (`BuildExe(bool, string)`).

## What to build

### 1. The switch
- One setting `MapUiOption { A, B, C }` (e.g. a small static `GMMapUi.Option`), default **B** (Fable's recommendation).
- Command-line override for test players: `-mapui A|B|C`.
- Each option's layout lives in its own class or clearly separated block, sharing one set of tip/text functions, so
  deleting two options later is a clean cut.

### 2. Shared by all options (Fable sections 2.1 to 2.5)
- **Every listed item answers to hover and click** (2.1 list): Domain name, number, each point pip, each threshold
  seal, every bonus name, each reward chip on a tag, each reward line on the card, each skull badge, the Lord mark,
  the Danger pips, loot lines, enemy line, battle kind, level, provinces count, Armoury button, every map key entry.
  Hover opens a tip after 0.15 s; click pins it ("Pinned", closes on click elsewhere or Esc). Focus shows the same tip
  (`GMHoverTip` already answers to select). Every tip ends with a key-hint line (mouse and Tab icons are enough for the
  renders; controller hints for the B controller-focus shot).
- **One function per tip kind** (Domain tip, threshold tip, pip tip, reward chip tip, province tag tip, skull tip,
  danger tip, Lord tip, map key entry tip), used by every option. Wording exactly as section 2.2 / 2.4.
- **Numbers come from the battle's own constants**, never typed twice: per-point lines from `Stats` (`Stats.Each`,
  `Stats.Describe`), the twelve bonus numbers from the code that applies them, Danger health/damage from
  `Battle.HpMul` / `Battle.DmgMul`, picks from `Progression.Picks`. If a number has no constant, create a named one and
  make the battle code read it too (no behaviour change: same value).
- **No teaser lines on the map** ("Next: Deep Chill at 3" goes).
- **Province card "If you win" block** (2.3): reward lines (chip, before → after, distance to next threshold),
  "Switches on now: …" with the full bonus text, loot, "Levels: about N picks here", "The battle" block with kind
  line and skulls, Domain toggles with today's rules and warnings, "Enemy: the dead" / "Enemy: demons" with the roster
  tip, held / locked variants. Keep the Attack button and its behaviour. Reserve the step 7 rows only as space in code
  (do not render empty "Army"/"Event" labels).
- **Skulls, Lords, danger** (2.4): skull = loss skull only; Lord mark becomes the helm
  (`SPR_DarkFantasyMenus_Icon_Helmet_01`), champion mark crossed swords (`SPR_DarkFantasyMenus_Icon_Swords_01`), Regent
  keeps the boss mark. Loss skulls hang under the tag as tokens, not inside the chip row. Danger pips on the card and,
  for open provinces, small pips on the tag. **Confirm Fable's suspected bug**: does the card read
  `GameState.ProvinceDepth` while enemy strength follows `ProvinceView.danger`? If so, the new UI shows `danger`.
  Report what you found.
- **Colours** (2.5): one colour function serves the map, the Build Sheet, the level-up cards and the HUD (today
  `GMDomainLedger.Accent`, `GMDomainCounter`, `GMUIStyle.DomainColor` each special-case Blood). Blood = wine rose
  `#D9778B`, always with the drop icon. Red `#FF6E5D` only for Lords, champions, the Regent and loss skulls. Text
  parchment `#F1E3C2` / dim `#B9A88C`, never grey. Panels dark oak and bronze, textured Synty frames, never flat.
  Demon label ember `#FF7A2E`, the dead pale green `#8CF0B0`.
- **No "Host" anywhere in player text** (legend and card say "Cinder Host" today; use "demons" / the faction's
  allowed name; check every string you touch).
- **Art** (2.6 and each option's Art line): the named Synty INTERFACE Dark Fantasy sprites and prefabs under
  `Assets\Synty\Interface*`. Check each exists; if one is missing, pick the nearest existing one and list the swap.
  Sprites must reach the player build: reference them from a prefab/ScriptableObject the build includes (an editor step
  that fills a `Resources` asset is fine), not by editor-only paths at runtime.

### 3. The options (Fable sections 3, 4, 5)
- **A "Same seats, everything answers"**: today's layout, cleaned column (icon, name, big number, straight 9-pip track
  with seals at 3/6/9), tips on everything, click pins and rings paying provinces, "All Domains (Tab)" opens today's
  ledger with the numbers added, map key one row bottom-left with hover per entry.
- **B "The medallion rail"**: rail of four ring-gauge medallions (9 segments, seals at 3/6/9 on the ring), hero plate
  with level and provinces, Armoury and "Map key (K)" buttons at the rail foot, the drawer on click (points and
  sources, per-point lines, three bonus plaques with state, "Where Bone comes from" rows that light the province on
  hover and select it on click), the map rings paying provinces with the amount large while a drawer is open, and the
  **win preview on the rail** when a province is selected (ghost segments, "4 → 5", parchment outline on a seal that
  would light). Gear-point studs if gear gives points. LB/RB step Domains.
- **C "The campaign ledger"**: top bar (hero/level, four 200x44 counters, Ledger/Armoury/Map key buttons), ledger
  sliding in from the left (all four Domains as B's drawer), the map re-centring right of it, and the plan: right-click
  marks unheld provinces with numbered pennants, ledger foot sums the plan (Domain before → after, what switches on,
  highest Danger, skulls on the way, "Clear plan"), ghost segments for planned points. Saving the plan with the
  conquest is optional this round: if you keep it in memory only, say so in the report.

Positions in the brief are for 1920x1080 from the top-left; the map canvas looks authored at 3840x2160 (check
`GMMapScreen.FitCard`), so scale accordingly. Text must not clip or overlap at 1920x1080 or 1280x720.

### 4. Player-side render harness (no editor renders)
Add a harness that runs only with its flags, in the spirit of `GMUITestShots`:
- `-mapuistage`: stage a believable mid-conquest state without touching any real save: Level 21, 3 provinces held,
  Domain points Frost 1, Hex 0, Blood 2, Bone 4 (or as close as the real rules allow; report differences); Graven
  Hollow is a Lord province with 1 loss skull (locked is fine); Blackfen open and paying +2 Hex, +1 Bone; one open
  province that takes Blood 2 → 3 (Redwater Gate pays Blood). Use real game data and the real rules to get there
  (seeded conquest and held provinces), not faked labels. Saves only go to `-savedir`.
- `-mapuishots <dir>`: with `-mapui X`, drive the map through Fable's render list for that option and write PNGs into
  `<dir>`, names `X_1_idle.png` … `X_9_lord_skull_danger.png`, plus the extras (`A_10_map_key_hover`,
  `B_10_drawer_row_hover`, `C_10_plan`, `B_11_controller_focus`, and for B at 1280x720 `B_12_1280x720_idle` and
  `B_12_1280x720_selected`, which the dispatcher runs as a second launch with `-screen-width 1280 -screen-height 720`).
  Also write `overview_X.png` (A: the pinned Bone tip with ringed provinces; B: Blackfen selected with the Bone drawer
  open or the ghost preview, whichever shows more; C: the plan state).
- `-mapuisheets <dir>`: the two contact sheets, rendered in the player: `00_art_panels.png` (every sprite and prefab
  named in 2.6 and in the three Art lines, each labelled with its file name, on the map's dark background) and
  `00_blood_colours.png` (the word "Blood", the drop icon, a "+2" chip and a lit seal in wine rose `#D9778B`, in
  parchment on wine plaque `#6E1F33`, and in rust copper `#C8794F`, each beside a red Lord mark, a red loss skull, a
  magenta enrage swatch, a pale gold swatch and the other three Domains).
- **Hover without the OS mouse**: never move the real cursor or send OS input. Simulate with `EventSystem` /
  `ExecuteEvents` pointer enter/click on the target, and draw a small in-game cursor sprite at the target so each shot
  shows what is hovered. Controller focus via `EventSystem.SetSelectedGameObject`.
- Capture with `ScreenCapture.CaptureScreenshot` after the UI has settled (wait for tweens/the 0.15 s tip delay), log
  every shot and any missing target to `<dir>\mapui_log.txt`, then `Application.Quit()`.
- Paths come only from the command line; never build paths from `Application.dataPath + "../../.."`.

### 5. Build method
Add `Gravemarch.CoreEditor.GMCoreBuildR38.PlayerR38MapUi()` (new file under `Assets\Gravemarch\Core\Editor\` or
`Assets\Gravemarch\UI\Editor\`): `GMCoreBuildR36.Prepare()` (it runs `GMCoreBuild.Generate()`), then whatever step
puts your UI changes into `GMUIRoot.prefab`, then `GMUIPrefabCheck.Run()`, then
`GMCoreBuild.BuildExe(false, "Builds/Player_r38_mapui/Gravemarch.exe")`. Never `Build/`.
**Caution on `GMUIBuilder.Build()`**: it regenerates the whole UI prefab. Check whether its output still matches the
committed `Assets\Gravemarch\UI\GMUIRoot.prefab` (later rounds may have edited the prefab or other builders). If you
are not sure it reproduces today's prefab, build the new map UI parts at runtime from a referenced art asset, or with a
narrow editor step that adds only your objects. Say which you chose and why.

## You cannot run Unity
Your sandbox cannot run Unity or write `.git`. Write the code so it compiles first time: check every API you call
against the files in this project (Unity 6000.6, TextMeshPro, new Input System, `UnityEngine.UI`). The dispatcher
compiles and builds, then sends you the errors and screenshots with `codex exec resume --last`.

## Standing rules (copied from `docs\briefs\r38_round.md`)
- Unity 6000.6.5f1 URP. Unity only through `Tools/RunUnity.ps1` (in a lane copy: the copy's own script with
  `-projectPath` set to the copy), one Unity per copy, `-logFile` inside that copy.
- Never build or launch while `Gravemarch.exe` runs from `E:\Projects\Gravemarch\Build\` or `Build_previous\`.
- Test runs: `-savedir` inside the copy, never the owner's LocalLow save. Never send keys or clicks to other windows.
- No junctions or symlinks; nothing written outside the copy. Debug/proof code must not build paths with
  `Application.dataPath + "../../.."` (it escapes the project when run from `Build\`).
- Delete nothing you didn't create; list a folder before removing it; absolute paths only.
- Owned assets only (Gamemaster Pro Sound Collection for sounds). Serious tone, never grey. Red only for
  elites/captains/bosses/Lords, magenta only for the enrage, pale gold for lit ground. Plain in-game text, every
  control labelled, no "Host".
- Do not run the old World builders (`BattleBuilder`, `HeathBuilder`, `MarchBuilder`, `TerraceBuilder`).

## Scope
In scope: `Assets\Gravemarch\UI\**`, new files under `Assets\Gravemarch\Core\Editor\` for the build method, small
read-only hooks or named constants in `Assets\Gravemarch\Core\Scripts\*.cs` needed for tips/staging (no gameplay
change), the shared colour function, `docs\codex_r38_mapui_notes.md` (your notes). Out of scope: World scenes and
builders, sound, combat, the loss/skull rules themselves (another lane fixes those), `Core\Contracts\GameContract.cs`
(if you truly need a change there, make it minimal and list it), anything outside the copy.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
