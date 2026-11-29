# Step 8 Look commands

Run in Windows PowerShell on the Unity machine. Each command exits when its phase finishes and propagates an error. The runner takes the machine-wide lock, uses this copy's Unity wrapper with an explicit project path, and gives each player its own save, bot directory and log. A run prints its timestamped output directory under `docs\step8_proof\look\`. The lead reviews the pictures between phases.

## 1. Render Gate 0

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch_lanes\rules'
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8LookProof.ps1 Gate0
if ($LASTEXITCODE) { throw "Look Gate 0 failed ($LASTEXITCODE)" }
```

Internally the runner executes these editor methods in order. Here and below `$project` is the absolute path above and `$rel` is the run's relative timestamped directory.

```powershell
& "$project\Tools\RunUnity.ps1" -projectPath $project -Method Gravemarch.CoreEditor.GMCoreBuild.Generate -Log "$rel\library.log" -SaveDir "$rel\editor_saves\library"
& "$project\Tools\RunUnity.ps1" -projectPath $project -Method Gravemarch.CoreEditor.GMStep8Look.RenderGate0 -Log "$rel\gate0.log" -SaveDir "$rel\editor_saves\gate0"
```

Expect 12 fresh PNGs in `docs\step8_proof\gate0\look\`, ten skill sheets plus `bolt_act1.png` and `bolt_act3.png`. Each candidate shares a row with its fallback and each pack pair has both camera distances. The optional War Cry aura has an empty fallback. The log identifies each key, source, version, sample time and sheet under `[Gate0]`. Its completion line includes `crowd=80`.

Check the four bolt moments against the other projectiles, captain, enrage, ground and two green labels in both acts. If teal blends into any reference, return both sheets for a shade adjustment. For each pack choice, inspect silhouette, colour and footprint from the battle camera before using the close view. Pick the fallback for a cartoon silhouette, white wash or bright red. Check the glyph's footprint and dark backing, the ray's length and wine edge, and the optional aura against Crimson Aegis.

The renderer writes `picks.example.tsv` alongside the sheets. After review, copy it to `picks.tsv` and put `primary`, `alternate` or `fallback` in column two, keeping the literal tab. `alternate` is available for `glyph_set` and `ray_blood`. For `t_mark_prick`, `primary` is Prick 1 and `prick2` through `prick5` select the other named candidates. `sigil` is available for `t_cry_ring` and `tide_pull` (the darker-backed wine ring). The rows' `approved` values hold the lead's picks; `picks.tsv` overrides them locally. Set `GM_GATE0_SKILLS=<skill,skill>` to re-render only those sheets. A rerender preserves the decisions in `picks.tsv`.

## 2. Generate and build the proof player

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch_lanes\rules'
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8LookProof.ps1 Build
if ($LASTEXITCODE) { throw "Look player build failed ($LASTEXITCODE)" }
```

This phase regenerates the 92 owned recordings, the library and the HUD. It prepares the selected prefabs, materials, icons and sound bank, then builds `Builds\Player_step8_look\Gravemarch.exe`. The editor commands used by the runner are listed below for log diagnosis.

```powershell
& "$project\Tools\Step8LookAudio.ps1"
& "$project\Tools\RunUnity.ps1" -projectPath $project -Method Gravemarch.CoreEditor.GMCoreBuild.Generate -Log "$rel\library.log" -SaveDir "$rel\editor_saves\library"
& "$project\Tools\RunUnity.ps1" -projectPath $project -Method GMUIBuilder.Build -Log "$rel\ui.log" -SaveDir "$rel\editor_saves\ui"
& "$project\Tools\RunUnity.ps1" -projectPath $project -Method GMR40Hud.Prepare -Log "$rel\hud.log" -SaveDir "$rel\editor_saves\hud"
& "$project\Tools\RunUnity.ps1" -projectPath $project -Method Gravemarch.CoreEditor.GMStep8Look.Player -Log "$rel\player-build.log" -SaveDir "$rel\editor_saves\player-build"
```

Expect 21 Step 8 FX registrations, nine existing-key Blood replacements, 14 distinct `[LookIcon]` keys, and `[LookAudio] 23 recordings, 92 layers, 3 aliases, 132 bank cues`, plus `[LookMix]` rows ending in a verdict line with `boltQuietest=True enemiesUnderHero=none`. The prebuild repeats binding, so count distinct keys. The last build prepares the actual runtime bank and library. Keep `picks.tsv` with this copy for subsequent local builds.

## 2b. UI shots only (needs only the seam)

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch_lanesules'
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8LookProof.ps1 Ui
```

Runs row 1 of the table below (round 39 Knight `-giftpause`, then both Step 8 heroes `-lookproof ui`, at 1920x1080 and
1280x720) under `MachineLock.ps1` and stops.

## 3. Collect the section 7 player proofs after integration

Use a player rebuilt after the Knight and Sorcerer implementations are present. The seam alone has empty cast and track implementations. The runner also needs the existing round 39 player under `E:\Projects\Gravemarch\Builds\Player_r39`, the owned audio pack, Python 3, FFmpeg and FFprobe. It stages and hash-verifies a private copy of the baseline under this lane's `Builds`. The original is read-only. Allow space for 1,800 JPEG frames, two PCM recordings, two MP4s and the comparison images.

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch_lanes\rules'
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8LookProof.ps1 Proof
if ($LASTEXITCODE) { throw "Look player proof failed ($LASTEXITCODE)" }
```

Every player invocation uses this argument order, with the case-specific arguments below appended. The runner records the fully expanded command in each case's `command.txt` and waits for exit before continuing.

```powershell
$av = @('-screen-fullscreen','0','-screen-width',"$width",'-screen-height',"$height",
    '-logFile',"$out\player.log",'-savedir',"$out\save",'-autotest',"$out\bot",
    '-soundlog',"$out\sound",'-seed','1','-battles','1','-autotestProvince','cold_harrow','-hero',$heroName) + $extra
$p = Start-Process -FilePath $exe -WorkingDirectory $project -WindowStyle Normal -PassThru -ArgumentList @($av | ForEach-Object { '"' + $_ + '"' })
$p.WaitForExit()
```

| Order | Player and case arguments | Evidence to check |
|---|---|---|
| 1 | At 1920×1080, then 1280×720, round 39 Knight `-giftpause`, then each Step 8 hero `-lookproof ui` | Three new cards, three attack cards, the major frames, six belt slots and each hero's sheet. `compare_*.png` places the baseline at left. Check text at native size and the attack cards taken in the first row. The tooltip comparison uses the baseline pause screen. The separate `compare_neutral_tip.png` holds the open Bulwark tooltip constant and compares its former and current colours in the Step 8 player. |
| 2 | Round 39 Knight, then Step 8 Knight with `-oldknight`. Both use `-heldcount 3 -crowd 110 -oldthreat -startskills bulwark,gravecircle,aegis` | `frame-time.csv` reports comparable mean and 99th-percentile frame time derived from the bot's rounded FPS and the number of frames with 100+ bodies. Both profiles use the same legacy timed threat director and seed. The original reports also retain heavy-frame and GPU measurements when available. |
| 3 | Step 8 Sorcerer `-lookproof effects` | Each of 75 section 9 keys has a `_battle.png` and `_close.png` at the same sample time. Inspect `ray_blood`, `tide_push`, `tide_pull` and `burst_blood` against captain red, enrage magenta and the pale gold ground. Inspect the log's `[LookFrame]` rows. |
| 4 | Step 8 Sorcerer `-heldcount 3 -crowd 110 -lookproof storm` | `[LookStress]` gives the live pool peak, maximum simultaneous bolts and count of full-crowd frames. Require at least 30 frames with 110+ bodies, at least three live bolt flights and a peak below 220 with budget 220. `[LookFrameTime]` includes the observed crowd maximum and actual Storm frame times. |
| 5 | Both Step 8 heroes `-heldcount 3 -crowd 110 -lookproof sound` | One Cold Harrow Hold log per hero. `cue-events.csv` contains all 28 IDs for each hero, including zeros. `sound-summary.txt` contains bolt-only and bolt-family shares plus the steady battle music comparison. Inspect every REVIEW and FAIL. Menu-only aliases and the two spellings of the glyph placement cue are identified in the notes. |
| 6 | Both Step 8 heroes `-heldcount 3 -startskills <skills> -startmax -lookproof video -soundvideo <case>\capture -soundvideosec 30 -soundvideostart 12` | The Knight has `rimesweep,shatterblow,gravequake,warcry`. The Sorcerer has `lance,glyph,bloodray,redtide`. Require battle-four receipt, 900 frames at 30 fps, 1920×1080, audio and a 30-second MP4 per hero. Listen for the command, the wet held ray, the quiet bolt and the ranked warnings above both heroes. |

The runtime checks emit `[LookProof] complete` for UI, effects, stress and sound. Video emits `[LookProof] battle=4` and the capture writes `video.txt`. Return the Gate 0 sheets and decisions first. The integration handoff uses the timestamped run directory, the two CSVs, sound summary, both player logs for each comparison and the two videos. All proof images and licensed media stay local.
