# Round 40 battle edge proofs

Run this once from PowerShell on Core A's build machine. It checks for a verified before player, surveys Pale Keep first and starts the after build once all ten baseline surveys pass.

```powershell
& 'E:\Projects\Gravemarch_lanes\carry\docs\shots\round40\r40_edges_run2.ps1'
```

The driver prints its proof directory under `docs\shots\round40\edges\<session>\`. It keeps saves, source backups and build receipts under `Logs\r40_edges\` inside this copy. Each field runs in one visible 1920×1080 player with seed 40 and a fresh save. Keep the graphics settings and machine load comparable throughout.

## 1. Reuse or build the before player

Start with the lane's after sky in place. The existing before player from `20261128_100438_470\01_before_build.log` has a reuse receipt in `Logs\r40_edges\before.json`. Its matching compiler symbols identify the round37 sky and the observer with the startup fix. On each run the driver checks the executable date against the tip, the sky blob, the compatible observer source, the ten scene files, the build log and the complete packaged player. A hit writes `01_before_reused.log` and goes directly to Pale Keep. To check eligibility by itself, run `.\docs\shots\round40\r40_edges_run2.ps1 -CheckBefore`.

On a cache miss the driver verifies a byte-for-byte backup at `Logs\r40_edges\<session>\BattleSky.after.txt` and records its SHA-256 alongside it. It also holds the original bytes in memory. If previous generated edge roots are present, the driver calls `Gravemarch.CoreEditor.GMR40Edges.ClearForBaseline` through the wrapper. It then stages and verifies the round37 sky, runs the following build, and verifies the restored working file on both success and failure. The permanent recovery copy of the original round 40 sky is at `Logs\r40_edges\recovered\BattleSky.after.txt`.

```powershell
# $copy, $proof and $saves are this copy, the session's relative proof folder and relative save folder.
& .\Tools\RunUnity.ps1 -projectPath $copy -Method Gravemarch.CoreEditor.GMR40EdgesCoreA.Before -SaveDir "$saves\build_before" -Log "$proof\01_before_build.log"
```

For a fresh build, expect `[GMCoreBuild] player Succeeded` with zero errors in `01_before_build.log`, the verified working-file SHA-256 and backup path in `02_sky_restore.log`, and an updated before-player cache record.

## 2. Capture before

Start with Pale Keep. The observer waits for GM's completed Title transition, creates and confirms the hero, and checks that the campaign contains Cold Harrow before requesting the named scene. The following lines must occur once, in order, in each `before\<field>\player.log`. The province count and walkable cell count must be positive.

```text
[Edges] map ready PaleKeep provinces=<count> template=cold_harrow
[GM] quick play: cold_harrow scene Battle_PaleKeep mode Boss ...
[Edges] battle ready PaleKeep scene=Battle_PaleKeep walkable=<count>
```

New players use the copy as their working directory and save under `Logs\r40_edges\<session>\saves\`. The cached before player requires two directory names relative to its working directory. The driver runs that binary from `Logs\r40_edges\<session>\before-player\`, places its saves in that directory's private `Temp` child, and publishes its PNGs and pose files into the ordinary proof folder on exit. Each player writes its log directly into the proof folder. The baseline sequence stops on the first failing field.

```powershell
$launch = @('-autotest',('"'+$capture+'"'),'-r40edges',$field,'-edgephase',$phase,
    '-seed','40','-screen-width','1920','-screen-height','1080','-screen-fullscreen','0',
    '-savedir',('"'+$save+'"'),'-logFile',('"'+$log+'"'))
if ($phase -eq 'after') { $launch += @('-edgeposes',('"'+$shots+'\before\'+$field+'\poses.csv"')) }
$p = Start-Process -FilePath $exe -ArgumentList $launch -WorkingDirectory $work -WindowStyle Normal -PassThru
```

Expect **48 baseline PNGs**. Pale Keep, Cold Harrow and Redwater Gate each produce eight edge views at 22 m and the same eight at the default 16 m. All ten fields write `poses.csv`, `views.csv`, a 768-frame timing receipt and `[Edges] survey <field> phase=before PASS`. Flat pixels and exposed background are measured on the baseline shots for comparison.

## 3. Build the after player

```powershell
& .\Tools\RunUnity.ps1 -projectPath $copy -Method Gravemarch.CoreEditor.GMR40EdgesCoreA.After -SaveDir "$saves\build_after" -Log "$proof\03_after_build.log"
```

Core A's preparation rebuilds Gate, then calls **`Gravemarch.WorldEditor.R40Edges.Build()`** before packaging `Builds\Player_r40_edges\Gravemarch.exe`. Expect ten distinct `[Edges] built <field>` receipts and a successful zero-error player build. The ten fields are Pale Keep, Cold Harrow, Gallows Heath, Redwater Gate, Blackfen, Cinderwick, Cinder Seat, Keep Terrace, Rimewatch and Vesper Abbey. The campaign uses Gate in Ford's former slot.

For the Purge growth, finish authoring Cold Harrow and Gallows Heath before starting a new proof session so both builds use the same expanded walk grid. The builder reads each Hold's centre and half-extents from its scene's `BattleMarkers` on every run. These define the cut-corner walk perimeter. The radius describes spawning. The two rebuild receipts should change from `radius=33.0 halfExtents=(35.0, 35.0)` to `radius=50.0 halfExtents=(52.0, 52.0)`. The skirt, dressing and fade follow that perimeter. The observer selects its eight stations from the new flooded grid.

## 4. Capture after and compare

The driver replays the recorded cells, checks unchanged walkable-cell counts, and matches measured foot and camera positions within 15 cm and angles within 0.2°. Expect `[Edges] survey <field> phase=after PASS` in all ten logs and **104 after PNGs**. These include 80 maximum-distance views across the ten fields and 24 matching default-distance views. The `pairs\` folder holds **48 side-by-side 3840×1080 PNGs**, baseline on the left.

Each after shot logs `[Edges] <field> <point>_<distance>m flat=…% top=…% uncovered=…% uncoveredTop=…% tips=… rayMiss=…`. **Each of the four percentages must be below 0.5%, and `rayMiss` must be zero.** Flat pixels match the post-processed camera background within two RGB codes per channel. The top band spans 108 rows. Changing the clear colour on a frozen diagnostic frame independently measures exposed background. Ray checks cover the four frame corners and visible tall-prop tips. Review the images at native resolution for ground seams and unsupported silhouettes, particularly around the Pale Keep towers.

Each field contributes 96 uncapped frame intervals at each of eight 22 m positions in each phase. Capture and encoding run outside those samples. `field_times_ms.csv` records before/after p50 and p95 in milliseconds and the p95 difference. Report the highest before-p95 field with its after value and the highest after-p95 field if different. The driver prints `EDGES ALL DONE` after all surveys and comparisons pass.
