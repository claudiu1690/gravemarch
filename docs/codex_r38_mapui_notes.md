# Round 38 conquest map owner review

One player contains all three layouts. `-mapui A` keeps the Domain column and bottom key. B, the default, uses medallions, a drawer and a win preview. C uses a top bar and a ledger with a numbered route. C keeps the plan in memory for the current conquest. Starting another conquest or restarting the player clears it.

## Dispatcher captures

From the domains copy, build through the lane's wrapper. It checks whether a protected main-project player is running. Apply the same running-player rule before launching the render player.

```powershell
.\Tools\RunUnity.ps1 -projectPath 'E:\Projects\Gravemarch_lanes\domains' -Method Gravemarch.CoreEditor.GMCoreBuildR38.PlayerR38MapUi -Log 'docs\r38_mapui_build.log'
```

Run each player in a normal window and wait for it to finish before starting the next. The first launch writes both contact sheets before A's captures. Use the lane's dedicated review save directory. Staging starts a new conquest there.

```powershell
$lane = 'E:\Projects\Gravemarch_lanes\domains'
$player = Join-Path $lane 'Builds\Player_r38_mapui\Gravemarch.exe'
$shots = Join-Path $lane 'docs\shots\round38\map_ui'
$save = Join-Path $lane 'Temp\r38_mapui_save'
$common = @('-mapuistage', '-savedir', $save, '-mapuishots', $shots, '-screen-fullscreen', '0')
foreach ($option in 'A','B','C') {
    $runArgs = $common + @('-mapui', $option, '-screen-width', '1920', '-screen-height', '1080')
    if ($option -eq 'A') { $runArgs += @('-mapuisheets', $shots) }
    $run = Start-Process -FilePath $player -WorkingDirectory $lane -ArgumentList $runArgs -Wait -PassThru -WindowStyle Normal
    if ($run.ExitCode -ne 0) { throw "Capture failed for $option. See $shots\mapui_log.txt" }
}
$small = $common + @('-mapui','B','-screen-width','1280','-screen-height','720')
$run = Start-Process -FilePath $player -WorkingDirectory $lane -ArgumentList $small -Wait -PassThru -WindowStyle Normal
if ($run.ExitCode -ne 0) { throw "720p capture failed. See $shots\mapui_log.txt" }
```

The expected output is 38 unique PNGs. Each option has nine shared states, its own tenth state and an overview. B also has one controller-focus image and two 720p images. The two contact sheets are shared. A stage-only launch with `-mapuistage -savedir <dir>` stays open for interactive review. In capture mode the driver checks real UI raycast targets, dispatches pointer events or sets controller focus, waits for the UI, and verifies the completed PNG dimensions. Check `mapui_log.txt` for `FAILED`, `STAGE VARIANCE` or `TEXT FIT`. The dispatcher still needs to verify visual clarity, overlap, focus, card scrolling and legibility in the rendered player.

## Reproducible conquest

Seed 10 starts at Gallowgate. A defeat at Cold Harrow gives bordering Graven Hollow its skull. Taking Cold Harrow and Emberford gives three held provinces including Home. The first two battles grant 12 and eight picks, reaching level 21. The staged marshal wears a Tempered Ossuary Helm and Tempered Knucklebone Charm. The two pieces provide one Bone each. Together with held land, the resulting Frost, Hex, Blood and Bone totals are **1, 0, 2 and 4**.

| Review state | Authored result |
| --- | --- |
| Blackfen | Open, pays +2 Hex and +1 Bone. The four-Domain card uses the actual card-pool rules, including the attacked province's rewards. |
| Graven Hollow | Open because it borders held Cold Harrow. It is a Lord province with one loss skull. |
| Blood threshold | Redwater Gate pays +2 Blood and would take Blood to 4. Vesper Abbey pays +1 Blood and takes it from 2 to 3, so it supplies shot 8. |
| C plan | Blackfen and Graven Hollow together take Hex from 0 to 3 and Bone from 4 to 7. |

## Danger and battle copy

The old card read `GameState.ProvinceDepth`. The published province Danger and the opening horde strength both use the greater of depth minus one and 0.75 times the conquest count. The map publishes a rounded integer plus one for its Danger pips. The battle retains the fractional step. The new pips use `ProvinceView.danger`, and the tip computes opening health and damage from the same functions used by `Battle.HpMul` and `Battle.DmgMul`. A step of 1.5 displays Danger 3, +45% opening horde health and about +49% damage relative to the first ordinary fight. Battle-kind and later combat modifiers still apply.

Domain per-point effects, the twelve bonus values, gear cap and level-pick counts read the gameplay definitions. The Lord tip shows the province's rolled reward. Loss attribution uses an observed loss when available, with generic bordering-province wording for saves without that history. March and Arena use their own battle descriptions.

## Assets and files

- `UI/Scripts/GMConquestLayouts.cs` holds A, B and C. `GMConquestUI.cs`, `GMConquestProvinces.cs`, `GMMapWords.cs`, `GMMapWidgets.cs` and `GMMapHit.cs` supply their shared interaction, province cards, map tags and copy.
- `UI/Scripts/GMMapArt.cs` and `UI/Resources/GMMapArt.asset` carry the player art references. The catalog includes 70 sprites, nine prefabs and the pointer texture. Synty supplies large box frames 02, 11, 12 and 15 as left and right pieces. The sheet labels those pieces and their backgrounds. The three medium plaque variants share the pack's medium 05 background. Synty imports the pointer as a cursor texture, which the harness draws with a runtime sprite. Bone uses the owned Broken Bones icon so the skull mark is reserved for losses. The requested helm and swords are present.
- `UI/Scripts/GMMapShots.cs` and `GMMapContactSheets.cs` stage and drive the player captures. `Core/Editor/GMCoreBuildR38.cs` prepares the project, refreshes the art references, runs the existing prefab check and builds the player.
- `GMMapScreen`, `GMUIRoot`, `GMRuleMarkers`, `GMDomainLedger`, `GMDomainRank` and `GMUIStyle` integrate the layouts, skulls and shared palette. The UI builder and the committed root prefab received the same legend wording correction. The option layouts attach at runtime. The prefab and its builders both have later edits, and full regeneration has not been verified to reproduce the committed UI.
- `Core/Scripts/DomainRules.cs`, `Stats`, `BuildData`, `Battle`, `Enemy`, `Hero`, `Horde` and `Skills` share the existing numeric values with the map. `Gear` exposes the existing gear cap. The Ash Witch display name and Tyrant gear-source description also use the allowed faction wording. `GM` supplies the stage hooks and validates the capture save before loading gear.

## Validation in the lane

Compiled the player, editor-runtime and editor C# assemblies with `dotnet .../Roslyn/bincore/csc.dll` and the lane's cached Unity 6000.6.5f1 assembly references. All three exited 0. A disposable C# fixture replayed seed 10 against the 20 authored Harrowmark provinces and the campaign and progression rules. It confirmed the staged holdings, points, skull and preview rewards above. Checked the named art references against their source assets and ran `git diff --check` successfully. Unity import, prefab validation at build time, the player build and the visual review of the PNGs remain for the dispatcher.

## Dispatcher review pass 1

The dispatcher built the first player and captured all 38 images. Its root canvas drew at order 100 and the tooltip at 80. The revised map draws tags first, panels next, then tips and the capture pointer above the root canvas. Province tags measure the full name in the display font. Opening a card reserves room on the right for the eastern provinces.

The panel ground uses dark oak. The action buttons use the Basic 03 prefab's sliced plate art. The two-row A key and the B/C key panels give each label room at both review resolutions. Loss sockets and plan pennants keep a fixed screen size as the map reframes. Other reward chips retain their Domain ink on an opaque, darkened plate.

B's nine drawn arcs have separate earned and preview states, framed threshold digits, and a gold controller focus ring. The Bone drawer is 900 units tall. C preserves the ledger's distance from the top when the plan footer changes height. Contact-sheet cells mask their previews separately from their filenames and use “Sample” for demonstration captions.

Roslyn compiled the player, editor-runtime and editor assemblies against the lane's Unity 6000.6.5f1 references with zero errors. Offline checks matched all 38 capture names and the stage rewards. LT Museum font measurements put the key's capitals at approximately 16.8 px at 1080p and 14.9 px at 720p. The Bone drawer has room for an estimated five complete source rows. The revised player's captures and its runtime `TEXT FIT` results await the dispatcher.
