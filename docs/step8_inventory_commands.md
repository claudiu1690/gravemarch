# Inventory lane handoff

Run these commands in Windows PowerShell from the Inventory copy. The dispatcher waits for the machine-wide Unity/player lock, creates a fresh dated proof directory, uses an isolated save directory for each run, and exits on a failed receipt. It sends virtual Input System device events inside the launched player. With the newer two-editor launcher it reserves the extra semaphore permit for this lane's one-editor limit. Each run records its executable and complete arguments in `launch.txt`.

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch_lanes\inventory'
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8InventoryProof.ps1 -Stage All
if ($LASTEXITCODE) { throw "Inventory proof failed ($LASTEXITCODE)" }
```

## Run order

1. `Tools\Step8InventoryBefore.ps1` prepares `Builds\Player_step8_inventory_before\Gravemarch.exe`. It copies the supplied `Builds\Player_step8_seam` player and rebuilds its managed game assembly from the exact C# sources in `64b59a3a3a945a0e9fcdf0dde0dcee574bbee5e8`, using the cached Windows player compiler response file and the copy’s pack scripts. The only additional source is the before branch of `AutoPilotStep8Inventory.cs`. It occupies the existing `GMStep8SeamShots.Install` proof entry. Executable, settings, boot-scene and boot-list hashes must match the supplied build. The original folder stays available for other lanes.
2. Run that staged old player at 1920×1080 and 1280×720 with `-seamshots`. At `64b59a3`, `-uiarmoury` shows two pieces on the map and `-armouryshots` selects pieces in a paused battle. Neither stock driver takes the paired hover, Temper and locked shots. The before-only capture code uses the original screen and the original core requests. Each log must end with `[InventoryProof] PASS mode=full size=<width>x<height> shots=9`.
3. Rebuild the UI prefab via its editor builder and validate its serialized references. Build the debug Windows player to `Builds\Player_step8_inventory\Gravemarch.exe`. The proof player also includes the existing archived `Conquest_Harrowmark_C` scene for the night-map run.
4. Run the new player at both sizes, then the night map, current Knight, stock `GearSwapTest` and video at 1920×1080. Compose the comparison sheets from the captured frames.

The following are the editor calls made by the dispatcher. `$root` is this copy, `$proof` is `$root\docs\step8_proof\inventory\<run tag>`, and `$tag` is the basename of that directory.

```powershell
& "$root\Tools\RunUnity.ps1" -projectPath $root -Method Gravemarch.CoreEditor.GMStep8Inventory.Rebuild -Log "$proof\ui.log" -SaveDir "Temp\step8_inventory_saves\$tag\ui"
& "$root\Tools\RunUnity.ps1" -projectPath $root -Method Gravemarch.CoreEditor.GMStep8Inventory.Player -Log "$proof\build.log" -SaveDir "Temp\step8_inventory_saves\$tag\build"
```

For example, the full-size new-player launch expands as follows inside the dispatcher’s lock. Every run’s `launch.txt` contains the literal resolved paths. The old player uses the same seed, gear and dimensions, and accepts the baseline flag `-seamshots <out>`. Its launch omits `-hero` and `-inventorymode`.

```powershell
$out = "$proof\after_full_knight_1920x1080"
$save = "$root\Temp\step8_inventory_saves\$tag\after_full_knight_1920x1080"
& "$root\Builds\Player_step8_inventory\Gravemarch.exe" -autotest "$out\bot" -savedir $save -logFile "$out\player.log" -inventoryshots $out -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -seed 8037 -battles 1 -mapui B -geartier 3 -hero knight -inventorymode full -gear marshals_longsword:0,fenwalker_boots:0
```

The dispatcher uses the following player launches in order. It sets `$out` to `$proof\<run folder>`, and `$save` to `$root\Temp\step8_inventory_saves\$tag\<run folder>`. Each player receives `-autotest "$out\bot" -savedir "$save" -logFile "$out\player.log" -screen-width <w> -screen-height <h> -screen-fullscreen 0 -seed 8037 -battles 1 -mapui B -geartier 3`. Seeded equipment adds `-gear marshals_longsword:0,fenwalker_boots:0`.

| Run folder | Size | Additional player arguments | Seeded equipment |
|---|---|---|---|
| `before_full_knight_1920x1080` | 1920 × 1080 | `-seamshots "$out"` | Yes |
| `before_full_knight_1280x720` | 1280 × 720 | `-seamshots "$out"` | Yes |
| `after_full_knight_1920x1080` | 1920 × 1080 | `-inventoryshots "$out" -hero knight -inventorymode full` | Yes |
| `after_full_knight_1280x720` | 1280 × 720 | `-inventoryshots "$out" -hero knight -inventorymode full` | Yes |
| `after_night_knight_1920x1080` | 1920 × 1080 | `-inventoryshots "$out" -hero knight -inventorymode night` | Yes |
| `after_hero_knight_1920x1080` | 1920 × 1080 | `-inventoryshots "$out" -hero knight -inventorymode hero` | No |
| `after_gearswap_knight_1920x1080` | 1920 × 1080 | `-inventoryshots "$out" -hero knight -inventorymode gearswap -gearswap "$out\swap" -autotestProvince cold_harrow -plan bone` | Yes |
| `after_video_knight_1920x1080` | 1920 × 1080 | `-inventoryshots "$out" -hero knight -inventorymode video` | Yes |
| `after_hero_sorcerer_1920x1080` (post-merge stage) | 1920 × 1080 | `-inventoryshots "$out" -hero sorcerer -inventorymode hero` | No |

## Evidence to return

| Run | Required evidence |
|---|---|
| UI / build | `[InventoryBuild] PASS tiles=12 sockets=6 filters=7 tips=2 widths=176/132/590` and `[InventoryBuild] PASS player=Builds/Player_step8_inventory/Gravemarch.exe errors=0` |
| Full, both sizes | 9 old and 23 new full-frame captures per size. `sheets_1920x1080` and `sheets_1280x720` contain the pairs for `map_full`, `stash_hover`, `worn_hover`, `relic`, `temper`, `pause` and `readonly`, plus `pickup` and `spoils`. The left image is round 40. The old fixed cards are the historical equivalent of the new hover tips. |
| Input and stats | `Show filters 7/7`, `keyboard 18/18`, `pad 18/18` and `pointer 18/18` in both new full logs. The checks cover bounds for all twelve tiles and six sockets, the G toggle, a background click, a hidden map tooltip, a live stat delta, and a Temper pin that survives a hover change. Back must close before the battle can start. |
| Sort, wording and colour | `sorted 12:` lists every piece, slot and displayed rarity. The Set sample changes one published view for this exhibit and restores it afterwards. `longest_name.png` shows the longest GearTable name, `relic.png` the signature and empty trinket comparison, and `needs_45.png` the unfunded action. Review `rarity_domains.png` and the original `rarity_0` through `rarity_4`, `frost_better`, `hex` and `bone_effect` captures at native size. |
| Readability | `map_bright.png` and `map_night.png` use the brightest sampled province on the working map and the darkest on the authored night map. Each lighting log states the scene, province, view count and measured brightness. `pause_act3.png` waits for the actual Purge captain arrival and the six-second sky fade before pausing. |
| Component art | `component_candidates.png` puts Small and Medium frames on identical Rare helms in the second stash row, Small first. It also shows the tinted HUD tooltip candidate and the production fallback. The two sheets directories contain native before/after crops for the box, comparison card and Equip button. |
| Gear actions | `gear requests 4/4` in each full log checks the equipped UID, take-off destination, hold threshold, salvage proceeds, preview and one Temper charge. The separate `after_gearswap_knight_1920x1080\swap\gearswap_report.txt` must show a paused equip of the greatsword and greathelm, both still worn after resume, and positive typed swings in the six-second sample. The stock test exercises the paused equip. The full run exercises the other three controls. |
| Heroes and film | `after_hero_knight_1920x1080\hero.png` and the worn names from the current hero’s contract. `after_video_knight_1920x1080\inventory.mp4` opens Inventory from the map, sweeps the stash, equips and tempers Rimecleaver and closes. |

The locked comparison deliberately sets the published lock for one shot in the paused player. Ordinary pause permits gear changes. The Bone effect uses the owned `bone_burst` effect in a live battle. The Spoils and pickup exhibits send the production gear events with genuine Gear views. The Act III driver accelerates the roll using enemy deaths and waits for the battle’s own act transition. The video, screenshots, comparison sheets, temporary assemblies and player folders are local proof artifacts.

After the Sorcerer and Select changes are present in this copy, run the current-hero proof again. This mode supplies `-hero sorcerer` and uses the hero’s actual worn set.

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch_lanes\inventory'
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8InventoryProof.ps1 -Stage Sorcerer
if ($LASTEXITCODE) { throw "Sorcerer Inventory proof failed ($LASTEXITCODE)" }
```

## Lane decisions and validation so far

Stash boxes are 176 units at pitch 192. The source-art render at 59 px favoured the Small frame and its background for Common and Rare. Its corner studs remain visible around the helm. Epic uses Large 04. Ancient and Set use Large 06, with a crown on Ancient. The HUD tooltip candidate renders as an exclamation glyph. The implemented tooltip uses Box 01, Medium 02 Background and the Medium 02 frame. Check both choices in the 720p player captures. The initial native-size art comparison is in `docs\step8_proof\inventory\source_review\frames_59px.png`.

The overlay hides the map controls or battle HUD and the shared dimmer while the world camera stays visible. It reads worn gear through `GameState.GearWorn` and tracks a selected piece by UID across sorting and gear changes. Set stays display-only. No change to the contract or either hero’s gear data is needed.

Roslyn compiled the runtime and editor assemblies against this copy’s Unity references, and the round 40 capture source compiled against the old game code. A managed check exercised 1,679,220 tooltip placements across the two target sizes, compared all five exact sRGB colours, and sorted 90 mixed keys. The player screenshots, controller results, gear regression and video await Opus’s machine-locked run.
