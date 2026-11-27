# Round 38 conquest map owner review

## B2 dispatcher handoff

`-mapui B` uses the round 37 prefab components. Add `-mapuiname B2` to both B capture launches below, once at 1920×1080 and once at 1280×720. Keep `-mapuistage`, the lane-local `-savedir` and `-mapuishots`. The build entry point is `Gravemarch.CoreEditor.GMCoreBuildR38.PlayerR38MapUi` and the executable is `Builds/Player_r38_mapui/Gravemarch.exe`. The dispatcher owns the build, both launches and the side-by-side review.

The B2 capture directory is `docs/shots/round38/map_ui_b2`. The full-size run writes `B2_1_idle` through `B2_11_controller_focus` and `overview_B2`. The overview selects Blackfen and opens the Bone drawer. The small run writes `B2_12_1280x720_idle` and `B2_12_1280x720_selected`. Together these are 14 PNGs. Check each run's new log entries for `TEXT FIT`, `CUT ROW`, `OVERLAP`, `FAILED` and the fit-sweep completion line. These checks include `overview_B2`.

### B2 component sources

Object paths below are relative to `GMUIRoot.prefab/ConquestMap` unless the table names another screen. The map font assets are `LTMuseum-Bold SDF` for labels, `MarkaziText-SemiBold SDF` for body copy and `PirataOne-Regular SDF` for Blackletter titles.

| B part | Prefab object, sprite and type treatment |
| --- | --- |
| Province plate and name | An instance of the serialized `Tags/Tag_00` with its `GMProvinceTag`, horizontal and vertical layout groups and content-size fitter. Held, open and locked all use sliced `SPR_HUD_DarkFantasy_Box_Small_Parchment_01` with the original state colours at full alpha. `Text/Label_Name` uses LT Museum at its authored 36 with the font asset's base material. The plate expands to the measured name. |
| Tag rewards and loot | The original `Text/Chips/Chip_A`, `Chip_B` and `Chip_Loot` retain their dark parchment sprites, padding and layout. Numeric labels use LT Museum 34 with `LTMuseum-Bold-Shadow-Soft`. The loot mark is `ICON_DarkFantasy_Map_Treasure_01_Clean`. B reads the prefab's Domain icon array, including `Dead_01_Stroke` for Bone, `Cold_01_Stroke` for Frost, `Cursed_02_Stroke` for Hex and `Bleeding_01_Stroke` for Blood. Blood retains `#D9778B`. |
| Province marks, Danger and losses | `Tag_00/ICON_Kind` uses the original Home, Treasure, Monster and Dragon map icons. The Lord uses `SPR_DarkFantasyMenus_Icon_Helmet_01`. Danger uses `Panel_Province/Row_Danger/Pip_0…4`, `SPR_HUD_DarkFantasy_Objective_Active_01_Clean` and `ProvinceView.danger`. Below the tag, the loss mark uses the round 37 `GMRuleMarkers` socket, rim and glyph from `Library.Icon("rules.socket")`, `"rules.rim"` and `"dead"`. Their sprites are `SPR_DarkFantasy_Ring_Small_12_Background`, `SPR_DarkFantasy_Ring_Small_12_Variant_01` and `ICON_DarkFantasy_Status_Dead_01_Stroke`. |
| Selection, paying provinces and source hover | The ground ring and `Tag_00/SPR_Selected` glow (`SPR_DarkFantasyMenus_FX_Glow_01` with `MAT_DarkFantasyMenus_General_01_Additive`) draw beneath every tag. Selecting a source lights its province. Opening the drawer overlays the map at its current framing. Paying amounts use the old reward-chip plate, placed against a free tag edge with clearance from province plates, loss tokens and other amounts. All reward chips keep their state colours. |
| Right card, ribbon and title | B mounts the live `GMMapScreen.provincePanel` (`Panel_Province`) and returns its controls when the view rebuilds. The backing keeps `Texture/SPR_Grain` (`GM_CardGrain`), `SPR_Wear` (`GM_CardWear`), `SPR_Wash` (`SPR_DarkFantasyMenus_Gradient_Vertical_01`), `SPR_Vignette` (`SPR_DarkFantasyMenus_Menu_Gradient_Vignette_01`) and both `SPR_Rule` layers (`SPR_DarkFantasyMenus_Line_Horizontal_01`). `Tag_State/Label_State` keeps its parchment ribbon, state tint and spaced LT Museum 36. `Label_Name` uses Pirata One 96 and `PirataOne-Regular-Dark`. |
| Battle, win preview, loot and Sigil | The live `Row_Battle`, `Row_Faction`, `Row_Lord` and `Row_Danger` supply the normal card rows. The two new section headings reuse `Loot/Caption` and its plate. Win amounts use `Row_Reward/Chip_0` with LT Museum and `MarkaziText-SemiBold-Underlay` copy. The live `Loot` block keeps its treasure icon, gold caption and Markazi label. Extra loot lines inherit the same label and get their own hit targets. A carried Sigil uses the original `Sigil` block, diamond, text and arrow controls. |
| Domains and Attack | The live `Domains/Chip_0…5` keep `SPR_Background`, `ICON`, `Label`, outline and `Tick/SPR_Disc` with its two check strokes. `Button_Attack/Content/Background` retains `SPR_DarkFantasyMenus_Frame_Bar_Large_09_Left`, `_Right` and the mirrored `_Left_Background`. The original button drives Attack and keeps its disabled state. |
| Hero, holdings and rail | The full `Hero` and `Held` objects supply the name, level, blue province bar and flag. `Hero/Crest_MarchStandard` retains the crossed swords, Shield 01, shield backing and map flag. The rail uses the parchment, texture stack and rules from the old `DomainPoints` column. |
| Gauges and seals | The gauge uses the owned `SPR_DarkFantasyMenus_Frame_Ring_03` and `_Background`. Earned and projected sectors sample the ring texture. The centre always shows the current count. A win preview appears below the ring in parchment, using the same LT Museum 25 and shadow material as the Domain name. The thresholds use the live Sigil template `Icon_Frame/SPR_Background` and `SPR_Frame` (`SPR_DarkFantasy_Frame_Diamond_01_Background` and `SPR_DarkFantasy_Frame_Diamond_04`). |
| Drawer and header | The Build Sheet's `Ground_Oak` subtree supplies `Cloth`, the bronze `SPR_DarkFantasyMenus_Frame_Box_Large_04` and its background. The title uses the parchment from `Panel_Province/Tag_State` in map gold, with dark LT Museum 25. Bonus plaques and source rows use the card's reward-chip plate. The frame follows the current page's content, with the pager directly after its last whole row and 38 design units below the controls. |
| Buttons and key | Close, Previous, Next, Armoury and Map key use `Button_Armoury/Content/SPR_Background` and `SPR_Frame` (`Frame_Box_Large_08_Background` and `Frame_Box_Large_08`). Their sliced borders leave room for the captions. The two rail controls retain LT Museum 26.25. The key uses the old legend's three state chips. |
| Tooltips and panel backings | The tooltip uses the `DomainPoints` parchment at full alpha, its texture stack, the skill tooltip's `Panel/SPR_Rim` (`GM_PanelRim`) and the map's bronze rule. Text uses LT Museum and Markazi with the map's shadow materials. The tip, drawer and province card each have an opaque oak-coloured underlay covering the full panel rect. |
| Medallion focus | Selection draws a continuous four-unit map-gold ring with an oak outline around the textured Ring 03 gauge. The selectable owns the ring through focus and deselection. The 9 seal sits inside the top of its gauge. Each rail cell uses 170 design units, plus 44 when that Domain has a preview. The rail buttons follow the last cell. Other controls use the skill tooltip rim. |

### B2 fit and validation

Source and battle-detail pages keep whole rows together. The Attack button stays visible when a longer battle card needs a second page. The harness checks TMP's overflow and truncation flags and measures preferred size at the label's available wrap width. It checks row bounds against scroll viewports and paginated regions. Each named B run also opens all 20 staged province cards, every Domain drawer and source page, the combined Blackfen card and Bone drawer, the map key and the distinct tips available in those states.

The harness compares projected province plate rects after layout and checks each paying amount against every plate. It logs `OVERLAP <shot> | <province> / <panel>` if a visible tag is partly covered by the drawer, map key, province card or tip. The check includes the plate, Danger pips, paying amount and individual skull tokens. It also verifies that each open tip, drawer and card has an enabled full-rect underlay with the default UI material and opaque graphic, renderer and inherited alpha. The controller capture checks that selecting Hex activates its focus ring.

For pass 1, offline projection checks used the authored ConquestCamera, 20 province anchors and staged seed-10 rewards. At each review resolution, bounded tag and badge placements cleared one another across 84 drawer and selection combinations. The LT Museum advance estimates for Armoury and Map key are 148 and 138 units within their 166-unit caption rects. The SDF-based estimate for the Bone drawer is three, three and one complete source rows across its pages. Roslyn compiled the player, editor-runtime and editor assemblies against the lane's cached Unity 6000.6.5f1 references. The dispatcher rebuilt and captured these changes.

For pass 2, the drawer hides a tag and its hit targets when any part intersects the panel. A tooltip checks both sides, above and below its target. In a crowded row it also tries the edges of the blocking plates. It keeps its source visible and hides any tags still under the chosen rect. Dismissing the tip restores tags clear of the other open panels.

Offline checks covered all 11 combinations of zero, one or two preview rows at both review resolutions. At 720p the preview rect starts 7.3 px below the ring and ends 2.7 px above the Domain name rect. An isolated geometry check exercised all four tooltip directions, unavoidable overlap, and restoration after a tip closed over an open drawer. With approximate plate positions from the Graven Hollow shot, the chosen skull tip cleared all 20 tags. Roslyn compiled all three assemblies with zero errors. The updated player captures and their runtime diagnostics remain for the dispatcher.

## Earlier A/B/C review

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
