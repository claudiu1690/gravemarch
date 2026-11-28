# Round 40 map proof, phases 1 and 2

Run the two blocks in order in PowerShell. Each phase builds one Windows player and opens one visible player window at a time. From each isolated Continue save, the bot uses the real map publisher, uGUI raycaster and event handlers. It exits automatically.

## 1. Build and capture the unchanged map

```powershell
$ErrorActionPreference = 'Stop'
$lane = 'E:\Projects\Gravemarch_lanes\domains'
Set-Location -LiteralPath $lane
& .\Tools\RunR40Map.ps1 -Review phase2 -Phase Before
```

This builds `Builds\Player_r40_map_before\Gravemarch.exe`. The launcher temporarily loads the eight presentation source files from `cdc1ae2`, the prepared round 40 starting point. Its map is identical to round 39. The only intervening change was Core A's battle HUD data feed. The two players share the proof driver. The launcher verifies the source hashes, builds, restores the working files byte-for-byte, and then captures the baseline. If the build fails, the same restoration runs. The original working bytes and their hashes are kept in the printed `Logs\r40_map_baseline\<id>\files.json` recovery directory.

The build log must contain `[R40 Map] B2 art verified for Player_r40_map_before` and `[GMCoreBuild] player Succeeded` with `0 errors`. Expect **12** console lines beginning with `before PASS`, and **58** verified PNGs in `docs\shots\round40\map\phase2\before\`. The resulting `before.json` records each frame's SHA-256 and campaign state.

## 2. Build, capture and compare the changes

```powershell
& .\Tools\RunR40Map.ps1 -Review phase2 -Phase After
```

Expect the same successful build messages for `Player_r40_map`, **12** lines beginning with `after PASS`, **58** after PNGs, **58** native-size pairs, and `after.json`. Within the review folder, the paths are `after\<size>\<case>\<frame>.png` and `pairs\<size>\<case>\<frame>.png`. The before frame is on the left. The pairs measure 3840 × 1080 or 2560 × 720. The launcher verifies matching fixture states, original hashes, fresh timestamps, dimensions, image variation and full-frame luminance. A rerun of After can use the same verified baseline.

| Case | Frames at each resolution | What to inspect |
|---|---|---|
| `early` | `battle_1`, `footer`, `controller_footer` | Cold Harrow, battle 1. Compare the old level estimate and headings with Rewards and The fight. The hero frame still shows Level 1. On hover, the click action sits beside Esc Close. On controller focus, A and B carry the action and Close. |
| `vault` | `battle_5_details`, `battle_5_vault`, `battle_5_domains` | Cold Harrow, battle 5. The staged save holds four provinces beyond Home and supplies all four Domains. The bot pages to the former estimate, the actual vault entry and the four Domain chips. The heading follows the preceding row by three design pixels, or starts at the top of its page. |
| `cards` | `domain_unlock`, `tag_hover`, `unlock_hover`, `domain_points_hover`, `chest_reward_hover`, `vault_reward_hover` | A battle-six save gives Cold Harrow a helm chest, vault and +2 Hex. The row shows Hex 1 -> 3. Marked Flesh appears as an unlock. Check the effect in the hover and the icon and description for each gear source. |
| `cards` | `champion`, `lord`, `boss`, `army`, `event`, `risks_on`, `risk_hover` | Compare the named Champion and Lord prizes, the Pale Keep choice and extra named relic, the army and event descriptions, and the two selected risks. Their labels include +50% Grave-iron. The player logs the actual province, relic ID, army, event and risk choices. |
| `loss` | `one_skull`, `two_skulls`, `loss_tag`, `one_loss_card`, `loss_card`, `loss_report`, `selected_loss_key`, `loss_key` | Two successive calls to the campaign's loss rule at Cold Harrow award Graven Hollow one skull, then two. Compare the token hovers, tag, battle row and defeat report. The key shows the same tooltip for the selected marked province. With no selection it explains the general rule, including March and Arena timing. |
| `layout_a`, `layout_c` | `alternate_card` in each | Alternate conquest layouts show the battle 1 card and their All Domains or Ledger button. Neither button advertises the focus-dependent Tab shortcut. |

At **both sizes**, inspect the title, final line, footer and hovered token at native scale. For the affected Pale province, the body must name Cold Harrow, the extra Bone Captain at 2:00 or when the first gate opens (whichever comes first on a March), and taking the province to clear the skulls. Two skulls must also show two elites at 5:15. The player checks these strings on the rendered tooltip, rejects a hidden hit target or clipped text, measures the footer gap, and writes `[Map UI] R40 title one_skull | lines=1` and `[Map UI] R40 title two_skulls | lines=1`. The last receipt for each case must read `[Map UI] R40 PASS <before|after> <fixture> <A|B|C> <size>`. Review any `TEXT FIT`, `CUT ROW` or `OVERLAP` diagnostic in its named capture. The after loss run also checks one and two skulls on a real card for each of March, Arena and Hold. Look for six `[MapFit] <province> card-skulls <battle> skulls=<count> lines=<lines> fits=true` receipts in each resolution’s loss log. Each check requires the complete sentence through its final period and every visible glyph inside the row. Hold uses 2:00 and 5:15. March adds the early gate trigger for the captain. Arena uses waves 9 and 18.

## Text-fit receipts

Each after run writes `[MapFit] <province> <row> fits=true` to its `player.log`. A false result stops the player and dispatcher. The `cards` run opens every province and every page in the seeded campaign. It checks visible TMP glyphs against their card and row frames, each reward icon and its single-line label, and the label clearance between each Domain icon and tick. It exercises Frost, Hex, Blood and Bone with each on and off, the empty choice and the fourth-choice warning. The player also checks the risk controls against the Attack ornament.

```powershell
$proof = Join-Path $lane 'docs\shots\round40\map\phase2\after'
foreach ($size in '1920x1080','1280x720') {
    $log = Join-Path $proof "$size\cards\player.log"
    Select-String -LiteralPath $log -Pattern '^\[Map UI\] R40 fit complete','^\[MapFit\] .* fits=false$','^\[Map UI\] R40 PASS'
}
```

Expect one `R40 fit complete provinces=N domains=4 states=2 lines=M` per size, N province receipts, M true fit receipts and a final `[Map UI] R40 PASS after cards B <size>`. The dispatcher reconciles these counts with the log and checks all eight Domain name/state combinations. Inspect chip lettering and the Attack frame at native scale in the PNG pairs.

## Commands executed by the launcher

These show the underlying invocations for the two blocks above. The Before block also handles source verification and restoration. Each editor invocation uses this copy of Unity's wrapper and each player launch gets a new save directory. The wrapper checks the protected owner player paths before building, and the launcher checks them again before each player launch.

```powershell
& .\Tools\RunUnity.ps1 -projectPath $lane -Method GMR40Map.Before -Log 'docs\shots\round40\map\phase2\before\build.log' -SaveDir 'Temp\r40_map_editor\before'
# The Before launcher runs its captures before the After launcher calls this method.
& .\Tools\RunUnity.ps1 -projectPath $lane -Method GMR40Map.Player -Log 'docs\shots\round40\map\phase2\after\build.log' -SaveDir 'Temp\r40_map_editor\after'
```

The launcher executes the following visible player command for each case, phase and resolution. It seeds the save before launch. Width and height are 1920 and 1080, then 1280 and 720. The four B2 fixtures use `early`, `vault`, `cards` and `loss`. Layouts A and C use `alternate`. The default review name is `phase2`.

```powershell
$save = "$lane\Temp\r40_map\$runId\$size\$case"
$out = "$lane\docs\shots\round40\map\phase2\$pass\$size\$case"
$exe = if ($pass -eq 'before') { "$lane\Builds\Player_r40_map_before\Gravemarch.exe" } else { "$lane\Builds\Player_r40_map\Gravemarch.exe" }
$flags = @('-mapui',$map,'-popupwindow','-screen-fullscreen','0','-screen-width',$width,'-screen-height',$height,
    '-savedir',$save,'-logFile',"$out\player.log",'-mapr40shots',$out,'-mapr40case',$fixture)
if ($pass -eq 'before') { $flags += '-r40before' }
Start-Process -FilePath $exe -WorkingDirectory $lane -ArgumentList ($flags | ForEach-Object { '"' + $_ + '"' }) -WindowStyle Normal -Wait
```

## Control and copy audit

- The tooltip advertised Tab as “Next group” and the controller bumpers as “LB / RB Domains”. Both navigation hints were removed. All Domains and Ledger also advertised Tab even though its action changes with keyboard focus. Their captions now name the destination.
- The remaining map hints label their actions. G opens Armoury, K opens the map key, click or A pins or opens a tooltip target or toggles a risk, and Esc or B closes. Tags say to click for battle details. Page controls say Previous and Next beside a page count. The route planner explains right-click or controller X to mark a province. The battle-facing part of `GMRuleMarkers` displays shrine gift names and effects and adds no control hint.
- The only remaining `Progression.Picks` call in the owned map files stages the historical screenshot hero. The map frame describes the hero's current level. The defeat report keeps “Level back to”.
- The map reads saved gear rolls, claim flags and named relic eligibility. The first vault offers armour, a weapon or gloves. The Regent also offers three pieces of gear and can award a separate named relic. A Champion pays 3 Grave-iron in addition to its piece. Core A can leave `Campaign.LootLines` as it stands.
- Core A's save keeps each recipient's skull count at `Campaign.cs:148`. Lines 153–154 and 177–178 preserve the loss and recipients while the defeat report is pending. After a dismissed report and a fresh process, a province can have several possible loss sites. The map uses a known site or a uniquely identifiable neighbour, then falls back to “a loss in a bordering province”. Persisting the last loss site per recipient would allow an exact name on those ambiguous reloads.
