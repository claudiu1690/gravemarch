# Round 40 Purge fields

Run `.\docs\shots\round40\r40_fields_run.ps1` in this copy. The runner verifies seven SHA-256 hashes from the passed Before session `20261128_112111_934` and copies the two start captures, camera references, survey logs and build log into the new session. A successful reuse goes straight to the After build. Missing or changed evidence triggers a fresh baseline. Use `-CheckBefore` for a read-only eligibility check or `-FreshBefore` to recapture. Cold Harrow runs first in each phase and player windows run one at a time.

## Production build order

1. Run `GMCoreBuildR36.Prepare()` and `Gravemarch.WorldEditor.R37Gate.Build()`.
2. Run `GMCoreBuildR38.IncludeMapArt()`, `GMAudioAudit.Check()`, `GMAudioR37Quick.CheckMenu()`, `GMUIPrefabCheck.Run()` and `RulesR37Build.SaveChecks()`, in that order.
3. Run `Gravemarch.WorldEditor.R40Grow.Build()`. It opens Cold Harrow, then Gallows Heath, inventories the old rim, expands the authored terrain and matching physics, installs the circular boundary and moves the markers. Each scene saves and reopens. The generated root carries an editor-only copy of the original local poses and active flags for repeat builds.
4. Run `Gravemarch.WorldEditor.R40Edges.Build()`. The two grown scenes use the marker radius for the 50–80 m dressing band and the 150 m ground disk. The other eight campaign fields use their existing profiles.
5. Run `GMCoreBuild.BuildExe(false, "Builds/Player_r40_purge_fields/Gravemarch.exe")`.

`GMR40Fields.After` performs all five steps. `GMR40Fields.Before` uses the same preparation and current sky, restores the small fields if previously grown, and rebuilds the merged EDGES dressing before packaging its separate baseline player. The camera uses the existing 22 m pose and the existing fog range of 38–85 m.

## Original rim

A read of the source scenes counted these direct children of the scenery groups by authored pivot at 33–50 m from the centre. Cold Harrow has 165 dressing pieces, 138 marsh pieces, 118 architectural pieces, 28 props and 9 backdrop pieces. These include reed and toetoe beds, small rocks, ferns, cemetery fences and pillars, cliffs, battlements and gate masonry. Gallows Heath has 260 dressing pieces and 2 backdrop pieces. These include the eight dry-stone base runs, 94 broken wall pieces, both gate assemblies, dead trees, brambles, grass and stones.

The build also writes a per-renderer inventory using footprint overlap. It includes pieces whose pivots lie outside the annulus. Each TSV row gives the hierarchy path with sibling indices, mesh, bounds, and near/far distances. It writes the complete list before the first `[Fields] thin` line for that field. On Cold Harrow the thinning opens selected marsh tufts. On Gallows Heath it breaks the old wall into remnants and retires the continuous base. The original objects are recoverable. The inventory files are copied into the session’s Logs directory by the commands below.

## Build and capture

```powershell
param([switch]$FreshBefore,[switch]$CheckBefore)
$ErrorActionPreference = 'Stop'
$copy = 'E:\Projects\Gravemarch_lanes\carry'
Set-Location -LiteralPath $copy
$session = Get-Date -Format 'yyyyMMdd_HHmmss_fff'
$logs = Join-Path $copy "Logs\r40_purge_fields\$session"
$shots = Join-Path $copy "docs\shots\round40\purge\fields\$session"
$fields = @('ColdHarrow','GallowsHeath')
Add-Type -AssemblyName System.Drawing

function Check-Players {
    foreach ($game in Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) {
        if (!$game.Path -or $game.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\' -or
            $game.Path.StartsWith("$copy\",[StringComparison]::OrdinalIgnoreCase)) {
            throw "Protected, unverified or lane player is running (PID $($game.Id))."
        }
    }
}
function Check-Image([string]$path,[int]$width) {
    $img = [Drawing.Image]::FromFile($path)
    try {
        if ($img.Width -ne $width -or $img.Height -ne 1080) { throw "Unexpected dimensions: $path" }
    } finally { $img.Dispose() }
}

# The approved small-field session predates both growth passes. Pin the evidence itself so
# the original captures remain usable after the small scenes and executable have changed.
$sourceSession = '20261128_112111_934'
$sourceLogs = Join-Path $copy "Logs\r40_purge_fields\$sourceSession"
$sourceShots = Join-Path $copy "docs\shots\round40\purge\fields\$sourceSession"
$beforeFiles = [ordered]@{
    '01_before_build.log'       = '859E9A4AE32FF7BF28500B3624B75C6B8FEAC5A58721AC65BA6C02A4EC0E5213'
    'before_ColdHarrow.log'     = 'A89CD57FE5EB3723B2870071C303F855568CBE85F1C1FB7D4533CDA429A1C4C0'
    'before_GallowsHeath.log'   = '86E48C6DA54336BE8957CF21ED5ED745883210B876D59141CC7611BB8FEEA3AF'
    'ColdHarrow_start.txt'      = 'E0EE418B47311442BFC5595979DC6E075E8E9CA447AF087B6D798300BE6DA1A0'
    'GallowsHeath_start.txt'    = 'DBBBB696FF67A65FB574F302189610F077EE104AF923E08D5495D22493B37C6A'
    'before\ColdHarrow\start_SW.png'   = '6F92A250E9BE10C618219D9C9D89F312994A95B14E5A51A7FB43649E794F7342'
    'before\GallowsHeath\start_SW.png' = 'E25D733B16EB76D7A443A7B14D23799D966830ECB7E8BD02BFEAB723C150A3E2'
}
function Test-Before([string]$logRoot,[string]$shotRoot) {
    foreach ($name in $beforeFiles.Keys) {
        $folder = if ($name.EndsWith('.png')) { $shotRoot } else { $logRoot }
        $file = Join-Path $folder $name
        if (!(Test-Path -LiteralPath $file -PathType Leaf) -or
            (Get-FileHash -Algorithm SHA256 -LiteralPath $file).Hash -ne $beforeFiles[$name]) { return $false }
    }
    return $true
}
function Run-Field([string]$field,[string]$phase,[string]$exe) {
    Check-Players
    $capture = Join-Path $shots "$phase\$field"
    $save = Join-Path $logs "saves\$phase\$field"
    $log = Join-Path $logs ("${phase}_${field}.log")
    $ref = Join-Path $logs ("${field}_start.txt")
    [void][IO.Directory]::CreateDirectory($capture)
    [void][IO.Directory]::CreateDirectory($save)
    $launch = @('-autotest',"`"$capture`"",'-r40fields',$field,'-edgephase',$phase,
        '-fieldreference',"`"$ref`"",'-startcorner','0','-seed','40','-camzoom','1',
        '-screen-width','1920','-screen-height','1080','-screen-fullscreen','0',
        '-savedir',"`"$save`"",'-logFile',"`"$log`"")
    $p = Start-Process -FilePath $exe -ArgumentList $launch -WorkingDirectory $copy -WindowStyle Normal -PassThru
    if (!$p.WaitForExit(360000)) { $p.Kill(); $p.WaitForExit(); throw "Player timed out: $log" }
    if ($p.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch "[Fields] survey $field phase=$phase PASS" -Quiet)) {
        throw "Field proof failed: $log"
    }
    $names = @('start_SW')
    if ($phase -eq 'after') {
        $names += @('layout','N_22m','NE_22m','E_22m','SE_22m','S_22m','SW_22m','W_22m','NW_22m')
        $names += @(1..6 | ForEach-Object { 'ring_{0:00}' -f $_ })
        $edges = @(Select-String -LiteralPath $log -Pattern "^\[Edges\] $field (N|NE|E|SE|S|SW|W|NW) flat=")
        if ($edges.Count -ne 8) { throw "Missing edge measurements: $log" }
    }
    foreach ($name in $names) { Check-Image (Join-Path $capture "$name.png") 1920 }
    if (@(Get-ChildItem -LiteralPath $capture -Filter '*.png').Count -ne $names.Count) { throw "Unexpected captures: $capture" }
    Get-Content -LiteralPath $log | Select-String '^\[Fields\]|^\[Edges\] .* flat=' | ForEach-Object { $_.Line }
}

$reuse = !$FreshBefore -and (Test-Before $sourceLogs $sourceShots)
if ($CheckBefore) {
    if (!$reuse) { throw 'Approved Before evidence is missing or changed.' }
    "Verified Before $sourceSession (seven SHA-256 hashes)."
    return
}
[void][IO.Directory]::CreateDirectory($logs)
[void][IO.Directory]::CreateDirectory($shots)
$buildBefore = Join-Path $logs '01_before_build.log'
if ($reuse) {
    foreach ($name in $beforeFiles.Keys) {
        $png = $name.EndsWith('.png')
        $from = if ($png) { $sourceShots } else { $sourceLogs }
        $to = if ($png) { $shots } else { $logs }
        $dest = Join-Path $to $name
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dest))
        Copy-Item -LiteralPath (Join-Path $from $name) -Destination $dest
    }
    if (!(Test-Before $logs $shots)) { throw 'Copied Before evidence differs.' }
    "Reused Before $sourceSession (seven SHA-256 hashes verified)." | Tee-Object -FilePath "$logs\before_reused.txt"
} else {
    Check-Players
    & .\Tools\RunUnity.ps1 -projectPath $copy -Method Gravemarch.CoreEditor.GMR40Fields.Before -Log $buildBefore -SaveDir "$logs\saves\editor_before"
    if (!(Select-String -LiteralPath $buildBefore -Pattern '\[GMCoreBuild\] player Succeeded.* 0 errors' -Quiet)) { throw "Baseline build failed: $buildBefore" }
    $beforeExe = Join-Path $copy 'Builds\Player_r40_purge_fields_before\Gravemarch.exe'
    foreach ($field in $fields) { Run-Field $field 'before' $beforeExe }
}

Check-Players
$buildAfter = Join-Path $logs '02_after_build.log'
& .\Tools\RunUnity.ps1 -projectPath $copy -Method Gravemarch.CoreEditor.GMR40Fields.After -Log $buildAfter -SaveDir "$logs\saves\editor_after"
if (!(Select-String -LiteralPath $buildAfter -Pattern '\[GMCoreBuild\] player Succeeded.* 0 errors' -Quiet)) { throw "Grown build failed: $buildAfter" }
foreach ($field in $fields) {
    if (!(Select-String -LiteralPath $buildAfter -Pattern "^\[Edges\] built $field .*band=50-80m skirtRadius=150m" -Quiet)) { throw "Missing grown edge: $field" }
    foreach ($list in @('rim','thin')) {
        Copy-Item -LiteralPath (Join-Path $copy "Logs\r40_purge_fields\${field}_$list.tsv") -Destination $logs
    }
}
$afterExe = Join-Path $copy 'Builds\Player_r40_purge_fields\Gravemarch.exe'
foreach ($field in $fields) { Run-Field $field 'after' $afterExe }

$repeatLog = Join-Path $logs '03_repeat.log'
& .\Tools\RunUnity.ps1 -projectPath $copy -Method Gravemarch.WorldEditor.R40Grow.VerifyRepeat -Log $repeatLog -SaveDir "$logs\saves\editor_repeat"
foreach ($field in $fields) {
    if (!(Select-String -LiteralPath $repeatLog -Pattern "^\[Fields\] repeat $field objects=\d+ PASS" -Quiet)) { throw "Repeat check failed: $field" }
    if (!(Select-String -LiteralPath $repeatLog -Pattern "^\[Edges\] repeat $field meshes=\d+ PASS" -Quiet)) { throw "Repeat edge check failed: $field" }
}

$times = foreach ($field in $fields) {
    foreach ($phase in @('before','after')) {
        $log = Join-Path $logs ("${phase}_${field}.log")
        $row = Select-String -LiteralPath $log -Pattern "^\[Fields\] time $field phase=$phase frames=360 mean=([\d.]+) p50=([\d.]+) p95=([\d.]+) ms"
        if (@($row).Count -ne 1 -or !$row) { throw "Missing frame sample: $log" }
        $g = $row.Matches[0].Groups
        [pscustomobject]@{Field=$field; Phase=$phase; Frames=360; MeanMs=$g[1].Value; P50Ms=$g[2].Value; P95Ms=$g[3].Value}
    }
}
$times | Export-Csv -NoTypeInformation -LiteralPath "$logs\frame_times_ms.csv"
$times | Format-Table
foreach ($field in $fields) {
    $left = [Drawing.Image]::FromFile("$shots\before\$field\start_SW.png")
    $right = [Drawing.Image]::FromFile("$shots\after\$field\start_SW.png")
    $pair = New-Object Drawing.Bitmap 3840,1080
    $graphics = [Drawing.Graphics]::FromImage($pair)
    $path = Join-Path $shots ("${field}_start_pair.png")
    try {
        $graphics.DrawImageUnscaled($left,0,0)
        $graphics.DrawImageUnscaled($right,1920,0)
        $pair.Save($path,[Drawing.Imaging.ImageFormat]::Png)
    } finally { $graphics.Dispose(); $pair.Dispose(); $left.Dispose(); $right.Dispose() }
    Check-Image $path 3840
}
Write-Output "Fields captures: $shots"
Write-Output "Build logs, inventories, camera receipts and timings: $logs"

'FIELDS ALL DONE'
```

## Acceptance

- Each build log must contain `[GMCoreBuild] player Succeeded` and zero errors. In the after log, expect Cold Harrow before Gallows Heath, one `[Fields] inventoried` before thinning each field, one `[Fields] saved` per field, and ten `[Edges] built` receipts. The two grown edges must report radius 50, half-extents (52, 52), a 50–80 m band and a skirt radius of 150 m.
- Both grown player logs must report **6,300–7,700 m²** of reachable walkable ground, a furthest walk cell within 50.1 m, and a closest slot pair of at least 25 m. `layout.png` shows the flooded walk boundary, eight slots, two gates and three start corners. The overhead survey temporarily disables fog for legibility.
- Each grown field must have eight `[Edges] <field> <point> flat=…` lines. Flat and uncovered pixels in the whole frame and upper 108 rows must each stay **below 0.5%**. Require `rayMiss=0` and a measured camera distance within 0.15 m of 22. Review all sixteen edge PNGs at native resolution for prop tops against the background and for visible ground or dressing gaps. Each tall piece in the protected strip has a `[Fields] backed` build receipt naming the backing mesh and the surface point hit behind it. The ordinary dressing stays inside 50 to 80 m. The survey also considers existing cliffs and distant hills inside the skirt.
- Each grown field must have six `ring_*.png` captures with the hero between 33 and 50 m. Check grave and bone clusters, cover, passage around the former rim, feet on the ground, field colour and the absence of signs.
- The two start pairs use the actual southwest start in each edition, the baseline yaw, the same 22 m zoom and matched camera offsets within 0.15 m. The marker moves outward with the field. Left is before, right is after.
- `frame_times_ms.csv` has four rows. Compare mean, median and p95 for each field across the same southwest composition. Each measurement uses 360 uncapped frame intervals with a stationary hero, after the camera settles and before PNG readback. These are scenery measurements. The 104-body performance test belongs to Core.
- Expect two baseline and 32 grown 1920×1080 PNGs, plus two 3840×1080 start pairs. In `03_repeat.log`, require both `[Fields] repeat` and `[Edges] repeat` PASS for each field. This rebuilds growth and edges together in memory and compares the saved layout, dressing, skirt and distance shade. Return the build and repeat logs, the four survey logs, timings, rim inventories and shot directory. The lead makes the visual call from the captured players.
