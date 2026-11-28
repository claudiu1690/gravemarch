# Round 40 Purge Core player proofs

Run these blocks in order in one Windows PowerShell session on Core A's Unity machine. They build one player in the quick copy and launch one visible 1920×1080 window at a time. Each invocation has a fresh save, log and capture folder. The owner's round 39 player is unnecessary.

## Build the player

```powershell
$ErrorActionPreference = 'Stop'
$lane = 'E:\Projects\Gravemarch_lanes\quick'
Set-Location -LiteralPath $lane
$tag = Get-Date -Format 'yyyyMMdd_HHmmss_fffffff'
$logRel = "Logs\r40_purge_core\$tag"
$logs = Join-Path $lane $logRel
$shots = Join-Path $lane "docs\shots\round40\purge\core\$tag"
$player = Join-Path $lane 'Builds\Player_r40_purge_core\Gravemarch.exe'
$runner = Join-Path $lane 'Tools\RunUnity.ps1'
$buildLog = Join-Path $logs 'build.log'
$issues = [Collections.Generic.List[string]]::new()

function Assert-PlayerSafe {
    foreach ($process in @(Get-Process -Name Gravemarch -ErrorAction SilentlyContinue)) {
        if (!$process.Path -or $process.Path -ieq $player -or
            $process.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\') {
            throw "Protected player, unverifiable path, or lane player active (PID $($process.Id))."
        }
    }
}
Assert-PlayerSafe
[void][IO.Directory]::CreateDirectory($logs)
[void][IO.Directory]::CreateDirectory($shots)
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $runner -projectPath $lane -Method Gravemarch.CoreEditor.GMR40Purge.Player -Log "$logRel\build.log" -SaveDir "$logRel\saves\editor"
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $player -PathType Leaf) -or
    !(Select-String -LiteralPath $buildLog -Pattern '^\[GMCoreBuild\] player Succeeded, .* 0 errors, into Builds/Player_r40_purge_core/Gravemarch\.exe' -Quiet)) {
    throw "Purge build failed. See $buildLog"
}
Get-FileHash -Algorithm SHA256 -LiteralPath $player | Format-List | Out-File (Join-Path $logs 'player-hash.txt')
```

The editor method runs the round 39 preparation, R37Gate, the map, audio, UI and rule checks, then R40Grow, R40Edges, and GMR40Hud. Check the two `[Fields] saved` receipts for radius 50 and the corresponding `[Edges] built` receipts. Runtime and editor logs stay under `Logs`.

## Launch helper

```powershell
Add-Type -AssemblyName System.Drawing
function Check-Frame([string]$file) {
    $img = [Drawing.Image]::FromFile($file)
    try { if ($img.Width -ne 1920 -or $img.Height -ne 1080) { throw "Wrong resolution in $file" } }
    finally { $img.Dispose() }
}
# In this seam-only copy use -purgefake. For the post-PLAN acceptance build set $fixture = @().
$fixture = @('-purgefake')
function Invoke-Purge([string]$name,[string]$mode,[string]$province,[int]$held,[int]$seed,[int]$pictures) {
    Assert-PlayerSafe
    $out = Join-Path $shots $name
    $save = Join-Path $logs "saves\$name"
    $log = Join-Path $logs "$name.log"
    if ((Test-Path -LiteralPath $out) -or (Test-Path -LiteralPath $save) -or (Test-Path -LiteralPath $log)) {
        throw "Run name already used in this batch: $name"
    }
    [void][IO.Directory]::CreateDirectory($out)
    [void][IO.Directory]::CreateDirectory($save)
    $level = if ($held -eq 3) { 28 } else { 1 }
    $arguments = @('-autotest',$out,'-savedir',$save,'-logFile',$log,'-purgeproof',$mode,
        '-purgeshots',"$pictures",'-autotestProvince',$province,'-heldcount',"$held",'-startlevel',"$level",
        '-startskulls','0','-endkind','Treasure','-seed',"$seed",'-battles','1','-plan','bone','-autoaim',
        '-camzoom','1','-nooverview','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080') + $fixture
    $quoted = @($arguments | ForEach-Object { '"' + $_ + '"' })
    $p = Start-Process -FilePath $player -ArgumentList $quoted -WorkingDirectory $lane -WindowStyle Normal -PassThru
    if (!$p.WaitForExit(1200000)) { throw "Timed out in $name. The next player must wait for this one to close." }
    if (!(Test-Path -LiteralPath $log)) { throw "Missing $log" }
    $evidence = @(Select-String -LiteralPath $log -Pattern '^\[Purge\]' | ForEach-Object Line)
    $evidence | Set-Content -Encoding UTF8 -LiteralPath (Join-Path $logs "$name-purge.txt")
    if ($p.ExitCode -ne 0 -or (Select-String -LiteralPath $log -Pattern '^\[Purge\] FAIL|^\w*Exception\b|^Unhandled Exception' -Quiet)) {
        $issues.Add("$name player exit $($p.ExitCode) or exception")
    }
    $scene = if ($province -eq 'cold_harrow') { 'Battle_ColdHarrow' } else { 'Battle_VesperAbbey' }
    $row = @($evidence -match '^\[Purge\] start ')
    if ($row.Count -ne 1 -or $row[0] -notmatch ("scene=" + $scene + " battle=" + ($held + 1) + " ")) {
        $issues.Add("$name wrong scene, battle number or missing start")
    }
    if (!$fixture.Count -and $row -notmatch 'plan=merged ') { $issues.Add("$name missing merged plan") }
    if ($mode -eq 'run') {
        $result = @($evidence -match '^\[Purge\] result ')
        $checks = @($evidence -match '^\[Purge\] checks ')
        if ($result.Count -ne 1 -or $checks.Count -ne 1 -or $checks[0] -match '=False\b' -or $checks[0] -notmatch 'errors=0$') {
            $issues.Add("$name incomplete run or missed targets")
        }
        if (@($evidence -match '^\[Purge\] call ').Count -ne 5) { $issues.Add("$name expected five calls") }
        $result
        $checks
    }
    if ($pictures -eq 1) {
        foreach ($milestone in '005','120','arrival','call','last_eight') {
            try { Check-Frame (Join-Path $out "purge_$milestone.png") }
            catch { $issues.Add("$name $milestone frame missing or invalid") }
        }
    }
}
```

The walking bot uses a copy of the province's plan inputs for these reference rows. Each uses the Muster, zero skulls, no event and a vault ending. The real held-count setup, incoming picks, walk grid, camera, damage, cards and win path still run. The normal campaign uses the province's own modifiers. `plan=fixture` in the start receipt denotes the zero-plan fallback for battles 1 and 4. A populated plan always takes precedence. The empty-plan copy still has PLAN’s round 39 shrine, XP and Reaping code. Guards created by PLAN at entry are counted in the roll. PLAN owns the shrine reward. Use the merged build to accept guarded shrines, levels and Reaping. Compare the separate `[Purge] reaping` tally with kills since arrival.

## Fifteen complete hunts

```powershell
foreach ($i in 0..4) {
    $pictures = [int]($i -eq 0)
    Invoke-Purge "harrow_b1_$i" run cold_harrow 0 (40010 + $i) $pictures
    Invoke-Purge "harrow_b4_$i" run cold_harrow 3 (40040 + $i) $pictures
    Invoke-Purge "abbey_b1_$i" run vesper_abbey 0 (40070 + $i) $pictures
}
$rows = @(Get-ChildItem -LiteralPath $logs -Filter '*-purge.txt' -File | ForEach-Object {
    foreach ($hit in @(Select-String -LiteralPath $_.FullName -Pattern '^\[Purge\] result ')) {
        $row = [ordered]@{run=$_.BaseName}
        foreach ($m in [regex]::Matches($hit.Line,'(\w+)=([^ ]+)')) { $row[$m.Groups[1].Value] = $m.Groups[2].Value }
        [pscustomobject]$row
    }
})
$rows | Export-Csv -NoTypeInformation -LiteralPath (Join-Path $logs 'hunts.csv')
if ($rows.Count -ne 15) { $issues.Add("Only $($rows.Count) of 15 hunts returned a result") }
```

| Evidence | Acceptance |
| --- | --- |
| `start`, `opening`, `entryView` | Cold Harrow radius 50. Battle 1 starts with 80 of 80, battle 4 with 104 of 144. Abbey starts with 24 of 80. Two entry patrols are in view, with ordinary homes at the plan spacing and at least 6 m from place props. |
| `threshold`, `arrival`, `captainDown`, `clear`, `result` | The threshold is 60 or 108 roll deaths at 195–300 s. The gate herald leads arrival by four simulation seconds. Captain life 60–120 s. Cleanup from his death to the empty field under 75 s. Total through victory 330–450 s. |
| `aggro`, `gap`, `gaps` | Quiet gaps run from clearing or leashing the last engaged pack to pulling another. Mean ≤5 s, at most one third over 8 s, maximum ≤12 s. Largest quiet pull ≤3 in battle 1 and ≤6 in battle 4. Report the observed maximum across seeds. Battle 1 quiet chasing peak ≤4. |
| `place`, `startle` | Each second-line member has `refill=True`, distance ≥22 m and `visible=False`. Each ordinary sight, hit and partner startle has `visible=True`. `last=True` identifies the ordered final march. Gate arrivals and announced summons have their own receipts. |
| `call`, `last`, `lastPack` | Five calls of 8 or 12, starting on approach, then at 80%, 60%, 40%, 20% health. Each `after − before` equals `size`. The final march begins at ≤8 after the captain dies. Successive waiting packs leave two seconds apart. |
| `result`, `checks` | Win, no remaining roll or live enemies, peak ≤110, no unsafe second-line placements or offscreen ordinary wakes. Battle 1 gains 9–12 levels. Compare kills against 123 or 215, tolerance 5. |
| `shot` | In the first run of each scenario inspect `purge_005.png`, `purge_120.png`, `purge_arrival.png`, `purge_call.png` and `purge_last_eight.png`. Check the actual in-game plate, call flash, count and last-pack markers. |

The plain battle 4 arithmetic is 144 roll bodies + 60 summons + 1 captain + 2 guards = 207. This lies eight below the brief's approximate 215. The runner reports both `planKills` and `table` and flags the miss. Named enemies and guards already standing at entry belong to the roll. There is no extra spawn or withheld victory to close the difference.

## Frame rate and pull film

```powershell
Invoke-Purge 'standing104' fps cold_harrow 3 40040 0
$fpsLog = Join-Path $logs 'standing104-purge.txt'
$fps = @(Select-String -LiteralPath $fpsLog -Pattern '^\[Purge\] fps ')
if ($fps.Count -ne 1 -or $fps[0].Line -notmatch 'radius=50\.0 .*standingMin=104 standingMax=104 .*pass=True$') {
    $issues.Add('104-standing grown-field frame-rate proof missed its target')
}
$fps | ForEach-Object Line

Invoke-Purge 'one_pull' film cold_harrow 0 40010 0
$frames = Join-Path $shots 'one_pull\frames'
if (!(Select-String -LiteralPath (Join-Path $logs 'one_pull-purge.txt') -Pattern '^\[Purge\] film frames=450 fps=30 pulls=1 target=\d+ cleared=True$' -Quiet)) {
    $issues.Add('The film did not capture one complete pull')
}
if (@(Get-ChildItem -LiteralPath $frames -File -Filter 'frame_*.jpg').Count -ne 450) { $issues.Add('Wrong film length') }
foreach ($i in 0..449) {
    $f = Join-Path $frames ('frame_{0:D4}.jpg' -f $i)
    if (!(Test-Path -LiteralPath $f -PathType Leaf)) { $issues.Add("Missing frame $i"); break }
    Check-Frame $f
}
$issues | Out-File -Encoding utf8 -LiteralPath (Join-Path $logs 'review.txt')
if ($issues.Count) { Write-Warning ($issues -join [Environment]::NewLine) }
"Receipts: $logs"
"Player frames: $shots"
```

The FPS run uncaps presentation and measures 20 contiguous seconds of elapsed wall time after a six-second warm-up. It requires 104 waiting bodies throughout, 60 average FPS and at least 50 FPS for the slowest 1% of frames. The receipt also requires `sampleShots=0` for the full measurement. The same `fps` command works on the earlier, smaller field for comparison. `loadFixture extras` reports any additional standing bodies placed to reach 104 on cramped geometry. Use the radius-50 receipt for acceptance. The separate film captures 450 consecutive JPEGs at 30 simulation frames/s. It approaches one actual pair, fights it, and holds that location through the end of the sequence.

Core A's human stopwatch run remains a separate 6–8 minute check. The bot result, screenshots, and frame rate all require execution of the player above.

