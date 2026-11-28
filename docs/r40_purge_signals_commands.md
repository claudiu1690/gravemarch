# Round 40 Purge signals

Run the following block in Windows PowerShell in the domains lane. It uses this copy's merged round 40 MAP and HUD as the baseline. The two players use the same debug observer, map seed, starting corner, field scene, camera and contract snapshots. Only the after player contains the new presenters. Each launch has its own save, log and output directory.

The baseline step temporarily loads the eleven original presentation sources from the seam commit. It verifies a byte-for-byte backup of each working file under `Logs` before replacing it and restores those bytes in `finally` immediately after the baseline build. Run this in the lane before integrating other lanes. If the shell is terminated during the baseline build, the original working bytes remain at `Logs\r40_signals\<run>\working` in their project-relative paths.

```powershell
$ErrorActionPreference = 'Stop'
$lane = 'E:\Projects\Gravemarch_lanes\domains'
Set-Location -LiteralPath $lane
$base = '3c2e0a198fa204be4edb854b80894758402d652b'
$run = Get-Date -Format 'yyyyMMdd_HHmmss_fff'
$logs = Join-Path $lane "Logs\r40_signals\$run"
$proof = Join-Path $lane "docs\shots\round40\purge\signals\$run"
$original = Join-Path $logs 'seam'
$working = Join-Path $logs 'working'
$archive = Join-Path $logs 'seam.zip'
$presenters = @('Assets/Gravemarch/Audio/GMAudio.Events.cs')
$presenters += @('GMBannerView','GMBattleHud','GMConquestClassic','GMConquestClassicCard','GMConquestProvinces',
    'GMMapScreen','GMMapWords','GMObjectiveMarker','GMPlaceMarkers','GMProvinceTag') |
    ForEach-Object { "Assets/Gravemarch/UI/Scripts/$_.cs" }
$states = @('map-tag','map-card','field','herald','before-call','call','shrine','last','clear')

function Assert-Local([string]$path) {
    $full = [IO.Path]::GetFullPath($path)
    if (!$full.StartsWith($lane + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Outside lane $full" }
    for ($item = $full; $item; $item = [IO.Path]::GetDirectoryName($item)) {
        if ((Test-Path -LiteralPath $item) -and ((Get-Item -Force -LiteralPath $item).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Reparse point $item"
        }
    }
}
function Assert-Closed {
    foreach ($p in @(Get-Process Gravemarch -ErrorAction SilentlyContinue)) {
        if (!$p.Path -or $p.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\' -or
            $p.Path.StartsWith($lane + '\', [StringComparison]::OrdinalIgnoreCase)) {
            throw "Protected player, active lane player or unreadable executable ($($p.Id))"
        }
    }
}
function Hash([string]$path) { (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash }
function Expect([string]$path, [string]$pattern, [int]$count) {
    $items = @(Select-String -LiteralPath $path -Pattern $pattern)
    if ($items.Count -ne $count) { throw "$path expected $count matches for $pattern, got $($items.Count)" }
}
function Build-Signals([string]$pass) {
    Assert-Closed
    $method = if ($pass -eq 'before') { 'GMR40Signals.Before' } else { 'GMR40Signals.Player' }
    $log = Join-Path $logs "build-$pass.log"
    $editorSave = Join-Path $logs "save-editor-$pass"
    & "$lane\Tools\RunUnity.ps1" -projectPath $lane -Method $method -Log $log -SaveDir $editorSave
    Expect $log '^\[R40 HUD\] prepared GMUIRoot:' 1
    Expect $log '^\[R40 Signals\] assets PASS ' 1
    Expect $log '^\[GMCoreBuild\] player Succeeded, .* 0 errors, into Builds/Player_r40_purge_signals' 1
}
function Render-Signals([string]$pass,[int]$w,[int]$h) {
    Assert-Closed
    $size = "${w}x${h}"
    $folder = if ($pass -eq 'before') { 'Player_r40_purge_signals_before' } else { 'Player_r40_purge_signals' }
    $exe = Join-Path $lane "Builds\$folder\Gravemarch.exe"
    $out = Join-Path $proof "$pass\$size"
    $save = Join-Path $logs "save-$pass-$size"
    $bot = Join-Path $logs "bot-$pass-$size"
    $log = Join-Path $logs "$pass-$size.log"
    foreach ($path in @($out,$save,$bot)) { Assert-Local $path; [void][IO.Directory]::CreateDirectory($path) }
    $cli = @('-autotest',$bot,'-purgefake','-r40signals',$pass,'-signalsout',$out,
        '-mapui','B','-seed','1','-startcorner','0','-heldcount','0','-startlevel','1','-plan','bone',
        '-autotestProvince','cold_harrow','-battlescene','Battle_ColdHarrow','-nooverview','-norounds',
        '-popupwindow','-screen-fullscreen','0','-screen-width',$w,'-screen-height',$h,
        '-savedir',$save,'-logFile',$log)
    $quoted = ($cli | ForEach-Object { '"' + $_ + '"' }) -join ' '
    $player = Start-Process -FilePath $exe -WorkingDirectory $lane -ArgumentList $quoted -WindowStyle Normal -PassThru
    if (!$player.WaitForExit(240000)) {
        $player.Kill(); $player.WaitForExit()
        throw "Timed out running $exe. Inspect $log"
    }
    if ($player.ExitCode -ne 0) { throw "Player exited $($player.ExitCode). Inspect $log" }
    Expect $log '^\[R40 Signals\] FAIL|^NullReferenceException|^MissingReferenceException|^InvalidOperationException' 0
    Expect $log "^\[R40 Signals\] case PASS $pass $size frames=9$" 1
    Expect $log '^\[R40 Signals\] shot PASS ' 9
    if ($pass -eq 'after') {
        Expect $log '^\[R40 Signals\] duration PASS ' 4
        Expect $log '^\[R40 Signals\] fit PASS 144 ' 1
        Expect $log '^\[R40 Signals\] call PASS 20 \+ 8 = 28, rattle=1 flash=1$' 1
        Expect $log '^\[R40 Signals\] heralds PASS captain=1 lord=1 others=0$' 1
    }
    foreach ($state in $states) {
        $im = [Drawing.Bitmap]::new((Join-Path $out "$state.png"))
        try { if ($im.Width -ne $w -or $im.Height -ne $h) { throw "Wrong dimensions in $out\$state.png" } }
        finally { $im.Dispose() }
    }
    Write-Output "$pass PASS $size (9 frames)"
}

Assert-Closed
if ((git rev-parse HEAD) -ne $base) { throw 'Baseline requires the round37 MAP/HUD seam commit in this copy' }
$runners = @('Assets/Gravemarch/Core/Scripts/AutoPilotR40Signals.cs','Assets/Gravemarch/UI/Editor/GMR40Signals.cs')
$unexpected = @(git diff --name-only $base -- Assets | Where-Object { $_ -like '*.cs' -and $_ -notin ($presenters + $runners) })
if ($LASTEXITCODE -ne 0 -or $unexpected.Count) { throw "Unexpected gameplay sources in baseline: $unexpected" }
foreach ($path in @($original,$working,$proof,"$lane\Builds\Player_r40_purge_signals_before","$lane\Builds\Player_r40_purge_signals")) {
    Assert-Local $path
}
foreach ($path in @($original,$working,$proof)) { [void][IO.Directory]::CreateDirectory($path) }
Add-Type -AssemblyName System.Drawing
& git archive --format=zip "--output=$archive" $base -- $presenters
if ($LASTEXITCODE -ne 0) { throw 'Unable to read baseline sources' }
& tar.exe -xf $archive -C $original
if ($LASTEXITCODE -ne 0) { throw 'Unable to extract baseline sources' }
foreach ($relative in $presenters) {
    $currentFile = Join-Path $lane $relative
    $backup = Join-Path $working $relative
    Assert-Local $currentFile
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($backup))
    [IO.File]::Copy($currentFile,$backup)
    if ((Hash $backup) -ne (Hash $currentFile)) { throw "Backup mismatch $relative" }
    $seamFile = Join-Path $original $relative
    $blob = git rev-parse "${base}:$relative"
    if ($LASTEXITCODE -ne 0 -or (git hash-object "--path=$relative" $seamFile) -ne $blob) { throw "Baseline mismatch $relative" }
}

$installed = @()
try {
    foreach ($relative in $presenters) {
        [IO.File]::Copy((Join-Path $original $relative),(Join-Path $lane $relative),$true)
        $installed += $relative
    }
    Build-Signals 'before'
} finally {
    $restoreErrors = @()
    foreach ($relative in $installed) {
        try {
            $target = Join-Path $lane $relative
            $backup = Join-Path $working $relative
            if ((Hash $target) -ne (Hash (Join-Path $original $relative))) { throw "Concurrent edit at $target" }
            [IO.File]::Copy($backup,$target,$true)
            if ((Hash $target) -ne (Hash $backup)) { throw "Working source restore failed $relative" }
        } catch { $restoreErrors += $_.Exception.Message }
    }
    if ($restoreErrors.Count) { throw "Working backups are in $working. $($restoreErrors -join ', ')" }
}
Render-Signals 'before' 1920 1080
Render-Signals 'before' 1280 720
Build-Signals 'after'
Render-Signals 'after' 1920 1080
Render-Signals 'after' 1280 720

foreach ($size in @('1920x1080','1280x720')) {
    $pairs = Join-Path $proof "pairs\$size"
    [void][IO.Directory]::CreateDirectory($pairs)
    foreach ($state in $states) {
        $a = [Drawing.Bitmap]::new((Join-Path $proof "before\$size\$state.png"))
        $b = [Drawing.Bitmap]::new((Join-Path $proof "after\$size\$state.png"))
        $pair = [Drawing.Bitmap]::new(2*$a.Width,$a.Height)
        $g = [Drawing.Graphics]::FromImage($pair)
        try {
            $g.DrawImageUnscaled($a,0,0)
            $g.DrawImageUnscaled($b,$a.Width,0)
            $pair.Save((Join-Path $pairs "$state.png"),[Drawing.Imaging.ImageFormat]::Png)
        } finally { $g.Dispose(); $pair.Dispose(); $b.Dispose(); $a.Dispose() }
        Write-Output "pair PASS $size $state"
    }
}
Write-Output "SIGNALS COMPLETE $proof"
```

## Reading the frames

Expect **two successful builds**, **four successful player exits**, **36 source PNGs** and **18 full-resolution pairs**. Each pair puts the merged round 40 baseline on the left. At 1080p the pairs are 3840×1080. At 720p they are 2560×720.

| Pair | Check on the right |
| --- | --- |
| `map-tag`, `map-card` | Cold Harrow's parchment tag and B2 card show “Purge”. The name and reward chips, card text and danger pips remain legible. The stored battle kind is still `Hold`. |
| `field` | One textured QuestCurrent plate shows “PURGE THE FIELD” and “Dead left: 46”. No clock. The probe also measures a three-digit count and checks at least 8 px of inter-label clearance at 1080p, scaled at 720p. |
| `herald` | “A Bone Captain comes from the east.” The fixture supplies a world position east in the camera view. |
| `before-call`, `call` | “Dead left: 20” becomes “Dead left: 28”. The captain bar stays at 80%. “The captain calls the dead.” appears with a short pale-gold ground flash at his call position. |
| `shrine` | The marker reads “3 / 8” with full opacity at zero shrine time. Five guards of eight have died. |
| `last` | “The last of them come.” appears at eight left. Two gold skull arrows point to the two off-screen packs. At twelve left the arrows already exist and the line has yet to appear. |
| `clear` | “The field is yours.” appears at zero. Both pack arrows disappear. |

Each after log checks all four lines are readable through 2.85 s and gone by the 3.3 s check. The audio checks observe the mixer's actual cue-start callback. The test sends all six Herald kinds and one summon. Expect one captain horn, one Lord horn, silence from the four minor heralds, and one distinct rattle on the summon. Inspect the flash, panel texture and small type in both sizes. Playback balance still needs listening in the player.

The proof uses the ordinary title, hero, conquest map and Cold Harrow scene. `-autotest -purgefake` takes over the field snapshot for screenshots and suspends the old combat director while the presentation clocks run. The boss and guard counts in these images are fixtures. After integration, Core supplies the non-negative `FieldLeft` during a Purge, `CaptainCame`, and one `LastPacks` position per surviving pack after the captain dies. The existing active shrine publishes `ShrineNeed`, defeated guards in `ShrineKills` and its position in `ObjectivePoint`. Additional simultaneous shrine markers can publish their individual counts in `PlaceView.label`. `BattleSky` already reads `ActIndex` for the transition and uses the battle clock for the six-second blend.
