# Round 39 map proof

For the next review, reuse the visible-window pass 2 baselines. Set the location in block 1, then run blocks 2 and 3. On a fresh copy, also run the Before phase. The fixtures use seed 10 and matching held provinces in both players. All saves, logs and frames stay inside the selected copy.

## 1. Capture B2

```powershell
$ErrorActionPreference = 'Stop'
$copy = 'E:\Projects\Gravemarch_lanes\domains'
Set-Location -LiteralPath $copy
& .\Tools\RunR39Map.ps1 -Phase Before
```

Expect **10** `Before PASS` lines, five cases at each resolution. In `docs\shots\round39\map\before\<size>\<case>\`, `cont_a_after_continue.png` is the comparison frame. The independent `rounds_card_<province>.png` identifies the card Continue selected. Both must be fresh and exactly the requested size. The player log must contain `after Continue: flow ConquestMap`.

## 2. Build the map player

```powershell
& .\Tools\RunUnity.ps1 -projectPath $copy -Method GMR39Map.Player -Log 'docs\unity_r39_map_build.log' -SaveDir 'Temp\r39_map_editor_save'
Select-String -LiteralPath .\docs\unity_r39_map_build.log -Pattern '\[R39 Map\]|\[GMCoreBuild\] player'
```

Expect `[R39 Map] B2 swords mark present`, `player Succeeded`, `0 errors` and `Builds\Player_r39_map\Gravemarch.exe`. This uses the prepared scenes in this copy. The risks use the Domains chip plates, frames, check marks and label type.

## 3. Capture and compare

```powershell
& .\Tools\RunR39Map.ps1 -Phase Shots
```

Expect **10** `Shots PASS` lines. The table lists the full-size player PNGs in `docs\shots\round39\map\Shots\<size>\<case>\`. Each has a native-size comparison in `docs\shots\round39\map\pairs\<size>\`, with B2 on the left. The pair dimensions are 3840×1114 and 2560×754, including the caption band.

| Case | Battle and province | PNG stems | Pass condition |
|---|---|---|---|
| early | 1, Cold Harrow | `battle_1` | Army, event, risks and army marks absent |
| second | 2, Cold Harrow | `battle_2` | Same early-battle check |
| muster | 3, Blackfen | `muster`, `muster_hover` | The Muster and its line, with the event, mark and risks absent |
| fifth | 5, Cold Harrow | `battle_5` | The Guard present, risks still absent |
| risks | 6, Cold Harrow | `army_hover`, `event_hover`, `army_mark`, `army_mark_hover`, `risks_off`, `no_shrine_hover`, `no_shrine_on`, `two_captains_hover`, `risks_on` | Army, event and mark give their respective lines. Both switches start off. Each risk gives its own rule and +50% Grave-iron. The bot selects both, then clears each separately. |

At each size check **14 player frames and 14 pairs**. Inspect the new rows, both switches, Attack and the marked tag at native scale. The player log in each case must contain `[Map UI] R39 PASS <case>`. The launcher rejects `TEXT FIT`, `CUT ROW`, `OVERLAP`, missing hover text, failed hit tests and stale or incorrectly sized captures.

Players must render with visible windows. The launcher uses ImageMagick to check every capture and each reused baseline. Full-frame mean sRGB luma must be at least **8/255**, and RGB must vary across pixels. For each of the nine battle 6 captures per size, expect `[Map UI] R39 CLEAR <shot> |` in the player log. Both measured gaps must be positive. They measure the lowest risk text and chip against the highest edge of the Attack sprites, including the spikes. The player also checks the chip frames, check marks and label size against the Domains control.

The risk tips should read “No shrine wakes here. Pays +50% Grave-iron from this battle.” and “Two more captains rise. Pays +50% Grave-iron from this battle.”

### Player arguments

`RunR39Map.ps1` issues these launches for each size and case. `$width,$height` are 1920,1080 or 1280,720. `$out` is the case folder above, `$log` is its `player.log`, and `$save` is a fresh `Temp\r39_map\<run-id>\<size>\<case>` under the copy. The launcher checks the protected player paths before every launch and waits for the exit code. The round 39 driver clicks uGUI targets after verifying the hit with a raycast.

```powershell
# Before
& "$copy\Builds\Player_r38_mapui\Gravemarch.exe" -mapui B -popupwindow -screen-fullscreen 0 -screen-width $width -screen-height $height -savedir $save -logFile $log -endingcontinue $out -uishots $out -uirounds
# Shots
& "$copy\Builds\Player_r39_map\Gravemarch.exe" -mapui B -popupwindow -screen-fullscreen 0 -screen-width $width -screen-height $height -savedir $save -logFile $log -mapr39shots $out -mapr39case $case -mapfake
```

Blackfen is the Muster fixture. Cold Harrow has The Guard and Second Surge from battle 3. The fixture assigns the other armies and events across Harrowmark. Fake risk choices live in memory for that conquest.

## 4. After the Plan merge

Run from the root of the merged, prepared copy. Rebuild there so the process has the real Plan handler. The persistence phase stages battle 6, chooses No Shrine through the map, saves, exits, then starts a second process against the same isolated save.

```powershell
$copy = (Get-Location).ProviderPath
& .\Tools\RunUnity.ps1 -projectPath $copy -Method GMR39Map.Player -Log 'docs\unity_r39_map_merged_build.log' -SaveDir 'Temp\r39_map_editor_save'
& .\Tools\RunR39Map.ps1 -Phase Persistence
```

The player arguments are the Shots arguments with `-mapr39case save` and then `-mapr39case reload`, **without** `-mapfake`. Both launches use `Temp\r39_map\<run-id>\<size>\plan`. Expect **4** `Persistence PASS` lines. At each resolution, `Persistence\<size>\save\choice_saved.png` and `Persistence\<size>\reload\choice_reloaded.png` must show No Shrine on and Two Captains off. The reload checks the contract and the visible switches before issuing any risk request.
