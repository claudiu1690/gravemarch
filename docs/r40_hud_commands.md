# Round 40 battle HUD

From Windows PowerShell in the rules copy, run the existing proof script.

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch_lanes\rules'
& .\docs\shots\round40\r40_hud_run.ps1
```

The default run validates and reuses the seven 1920×1080 frames from the shipped round 39 player in `20261128_095938_120`. It checks each PNG against the stock bot's original file and log entry, including `31_quiet_1_at_0020` in the Pale Keep. It writes a fresh timestamped after run, its build log, the paired images and a `baseline.txt` pointing to those originals. Use `-CheckBeforeOnly` to verify the saved baseline on its own. Use `-FreshBefore` to capture it again from the verified round 39 release before building.

Core A's build entry point is `Gravemarch.CoreEditor.GMR40HudCoreA.Player`. It runs the round 39 preparation without the Gate rebuild, calls `GMR40Hud.Prepare()` to replace the two HUD children in Boot's saved prefab, then builds `Builds\Player_r40_hud\Gravemarch.exe`. For a merged player, place `GMR40Hud.Prepare()` after the final UI generation step and before packaging.

## Pass counts

- Seven `baseline PASS` lines before the build. The Unity log must contain the prepared HUD receipt and a successful player build with zero errors.
- Ten `after PASS` lines across five battles and both resolutions. Expect fourteen full frames, fourteen native-size plate crops and seven 3840×1080 comparisons. Round 39 is on the left.
- Each cold log must report `fit PASS 61 goals` and `purge layout PASS` at its resolution. Each goal and all 60 province/act headings log their rect, point size, character count, line count and four edge clearances. A negative clearance indicates a glyph quad projects past that edge. The fixture exercises `PURGE THE FIELD` alongside `Dead left: 46` and a three-digit count. The empty count label is available as `GMBattleHud.goalCountLabel` for the Signals lane.
- Each cold log must report `warning PASS captain`, `warning PASS surge` and `surge edge PASS`. The final run prints seven `pair PASS` lines and `HUD ALL DONE`.

## Player review

| Frame | Check in the player image |
| --- | --- |
| hold | Cold Harrow, Act I, at 30 battle seconds. “Hold the field” on a single framed plate. The field is clear above the hero. |
| captain | The risen Bone Captain at 120–133 battle seconds. “Kill the Bone Captain”, with his name and health at top centre. |
| march | The first rune wall on Blackfen’s road. “Break the ambush” and road progress. |
| arena | Hollowfane, four seconds into wave 1. “Clear wave 1” and the waves-cleared track. |
| lord | Hoarfell during the duel, six seconds after the Lord enters. “Duel the Lord” and the Lord’s actual name. |
| keep | The Pale Keep at 20 seconds. “Hold off the court” and the banner track while the Regent is warded. The centre bar names the Regent. |
| surge | Cold Harrow’s first surge. “Survive the surge” and the direction arrow at the screen edge. Both three-second heralds must have expired on schedule. |

Check the face texture and rail edges at 100%, the readability of both lines on the 720p frame, and the name above each boss bar. Hold time and kills have no top readout. Results retain the kill tally. Level and XP use the existing war belt.

## Runner source

The complete PowerShell script follows for copies distributed without the shots directory.

```powershell
param(
    [switch]$FreshBefore,
    [switch]$CheckBeforeOnly
)
$ErrorActionPreference = 'Stop'
$lane = 'E:\Projects\Gravemarch_lanes\rules'
Set-Location -LiteralPath $lane
$run = Get-Date -Format 'yyyyMMdd_HHmmss_fff'
$proof = Join-Path $lane "docs\shots\round40\hud\$run"
$saves = Join-Path $lane "Temp\saves_r40_hud\$run"
$oldPackage = Join-Path $lane 'Builds\Player_r40_hud_baseline'
$oldExe = Join-Path $oldPackage 'Gravemarch.exe'
$newExe = Join-Path $lane 'Builds\Player_r40_hud\Gravemarch.exe'
$source = 'E:\Projects\Gravemarch\Build'
$releaseHash = '32C573FB25FFCC9E23DBF6873B22A5FD7F940F7BC682CC5EE7A6F1E5A9EF3843'
$assembly = 'Gravemarch_Data\Managed\Assembly-CSharp.dll'
$beforeRun = if ($FreshBefore) { $run } else { '20261128_095938_120' }
$before = Join-Path $lane "docs\shots\round40\hud\$beforeRun\before\1920x1080"
Add-Type -AssemblyName System.Drawing

function Assert-Closed {
    foreach ($p in @(Get-Process Gravemarch -ErrorAction SilentlyContinue)) {
        if (!$p.Path -or $p.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\' -or
            $p.Path -in @($oldExe,$newExe)) { throw "Player is running or its path is unknown ($($p.Id))." }
    }
}

function Assert-Frame([string]$file, [int]$w, [int]$h) {
    $im = [Drawing.Bitmap]::new($file)
    try {
        if ($im.Width -ne $w -or $im.Height -ne $h) { throw "Unexpected dimensions in $file" }
        $lit = $false
        foreach ($x in 1..5) {
            foreach ($y in 1..4) {
                $c = $im.GetPixel([int]($w*$x/6), [int]($h*$y/5))
                if ([Math]::Max([int]$c.R,[Math]::Max([int]$c.G,[int]$c.B)) -gt 14) { $lit = $true }
            }
        }
        if (!$lit) { throw "Empty frame in $file" }
    } finally { $im.Dispose() }
}

# The 2:00 before uses the R39 Plan camera's verified view of the risen Captain.
# The other before images come from the stock AutoPilot, including its HUD-on third-person 0:30 shot.
$cases = [ordered]@{
    cold  = @('cold_harrow',0,1)
    march = @('blackfen',1,13)
    arena = @('hollowfane',5,40)
    lord  = @('hoarfell',3,28)
    keep  = @('pale_keep',8,48)
}
$beforeNames = @{
    cold  = @{ hold='33_0030_third'; captain='plan_captain_arrival'; surge='33_banner_thedeadcharge' }
    march = @{ march='07m_ward_1' }
    arena = @{ arena='11_arena_wave_01' }
    lord  = @{ lord='10_duel' }
    keep  = @{ keep='31_quiet_1_at_0020' }
}

function Invoke-HudPlayer([string]$phase, [string]$case, [int]$w, [int]$h) {
    Assert-Closed
    $exe = if ($phase -eq 'before') { $oldExe } else { $newExe }
    $dir = Join-Path $proof "$phase\${w}x${h}\$case"
    $save = Join-Path $saves "$phase\${w}x${h}\$case"
    if (Test-Path -LiteralPath $dir) { throw "Existing capture $dir. Start a fresh run." }
    [void][IO.Directory]::CreateDirectory($dir)
    [void][IO.Directory]::CreateDirectory($save)
    $log = Join-Path $dir 'player.log'
    $province,$held,$level = $cases[$case]
    $cli = @('-autotest',$dir,'-autotestProvince',$province,'-heldcount',$held,'-startlevel',$level,
        '-battles',1,'-seed',1,'-plan','bone','-startcorner',0,'-norounds','-nooverview',
        '-screen-fullscreen',0,'-popupwindow','-screen-width',$w,'-screen-height',$h,
        '-savedir',$save,'-logFile',$log)
    if ($case -eq 'cold') { $cli += @('-battlescene','Battle_ColdHarrow') }
    if ($case -eq 'keep') { $cli += @('-battlescene','Battle_PaleKeep') }
    if ($phase -eq 'before') {
        if ($case -eq 'cold') { $cli += @('-r39plan','-r39shots',1) }
        if ($case -eq 'arena') { $cli += @('-loseat',24) }
        if ($case -eq 'keep') { $cli += @('-loseat',25) }
        if ($case -eq 'march') { $cli += @('-loseat',180) }
    } else { $cli += @('-r40hud',$case,'-r40lane',$lane) }
    $commandLine = ($cli | ForEach-Object { '"' + $_ + '"' }) -join ' '
    $p = Start-Process -FilePath $exe -WorkingDirectory $lane -ArgumentList $commandLine -WindowStyle Normal -PassThru
    if (!$p.WaitForExit(1800000)) { $p.Kill(); $p.WaitForExit(); throw "Timed out: $log" }
    if ($p.ExitCode -ne 0) { throw "Player exit $($p.ExitCode): $log" }
    if (Select-String -LiteralPath $log -Pattern '^.*Exception:|^Crash!!!|\[R40 HUD\] FAIL') { throw "Check $log" }
    if ($phase -eq 'before') {
        if ($case -eq 'cold' -and !(Select-String -LiteralPath $log -Pattern '\[Plan\] shot captain_arrival t=12[0-9]\.|\[Plan\] shot captain_arrival t=13[0-3]\.')) {
            throw 'No verified living Captain at 2:00+ in round 39.'
        }
        foreach ($state in $beforeNames[$case].Keys) {
            $file = Join-Path $dir ($beforeNames[$case][$state] + '.png')
            Assert-Frame $file $w $h
            Copy-Item -LiteralPath $file -Destination (Join-Path $dir "$state.png")
        }
    } else {
        if (!(Select-String -LiteralPath $log -SimpleMatch -Pattern "[R40 HUD] case PASS $case")) { throw "Missing case receipt: $log" }
        foreach ($state in $beforeNames[$case].Keys) {
            if (!(Select-String -LiteralPath $log -SimpleMatch -Pattern "[R40 HUD] shot PASS $state ${w}x${h}")) { throw "Missing $state receipt" }
            Assert-Frame (Join-Path $dir "$state.png") $w $h
            Assert-Frame (Join-Path $dir "${state}_plate.png") ([int][Math]::Round(760*$h/2160)) ([int][Math]::Round(150*$h/2160))
        }
        if ($case -eq 'cold') {
            foreach ($line in @("[R40 HUD] fit PASS 61 goals ${w}x${h}", "[R40 HUD] purge layout PASS ${w}x${h}",'[R40 HUD] warning PASS captain',
                    '[R40 HUD] warning PASS surge','[R40 HUD] surge edge PASS')) {
                if (!(Select-String -LiteralPath $log -SimpleMatch -Pattern $line)) { throw "Missing receipt: $line" }
            }
        }
    }
    Write-Output "$phase PASS ${w}x${h} $case"
}

if ($CheckBeforeOnly -and $FreshBefore) { throw 'Choose either checking the saved baseline or capturing a fresh one.' }
if ($FreshBefore) {
    Assert-Closed
    if ((Get-FileHash -LiteralPath (Join-Path $source $assembly)).Hash -ne $releaseHash) { throw 'The published player changed since the round 39 review.' }
    # Copy the shipping runtime into the lane. No mirror, purge, links, Dev player or editor backup.
    if (!(Test-Path -LiteralPath $oldPackage)) {
        & robocopy $source $oldPackage /E /XJ /R:1 /W:1 /NFL /NDL /NJH /NJS /NP /XD Dev Gravemarch_BackUpThisFolder_ButDontShipItWithYourGame
        if ($LASTEXITCODE -ge 8) { throw "Baseline copy failed ($LASTEXITCODE)" }
    }
    # Include the serialized UI, Mono runtime, executable and all streamed assets in the comparison.
    $sourceFiles = @(Get-ChildItem -LiteralPath $source -File)
    foreach ($folder in @('D3D12','Gravemarch_Data','MonoBleedingEdge')) {
        $sourceFiles += @(Get-ChildItem -LiteralPath (Join-Path $source $folder) -File -Recurse)
    }
    foreach ($f in $sourceFiles) {
        $dest = Join-Path $oldPackage $f.FullName.Substring($source.Length + 1)
        if (!(Test-Path -LiteralPath $dest -PathType Leaf) -or
            (Get-FileHash -LiteralPath $f.FullName).Hash -ne (Get-FileHash -LiteralPath $dest).Hash) { throw "Baseline mismatch: $dest" }
    }
    foreach ($case in $cases.Keys) { Invoke-HudPlayer before $case 1920 1080 }
}

# Validate the named frame against the stock bot file and its receipt before touching the player build.
foreach ($case in $cases.Keys) {
    $dir = Join-Path $before $case
    $log = Join-Path $dir 'player.log'
    foreach ($state in $beforeNames[$case].Keys) {
        $stock = $beforeNames[$case][$state]
        $raw = Join-Path $dir "$stock.png"
        $named = Join-Path $dir "$state.png"
        Assert-Frame $named 1920 1080
        if ((Get-FileHash -LiteralPath $raw).Hash -ne (Get-FileHash -LiteralPath $named).Hash) { throw "Baseline differs from $stock" }
        $receipt = if ($state -eq 'captain') { '\[Plan\] shot captain_arrival t=(12[0-9]|13[0-3])\.' }
                   else { '\[AutoPilot\] shot ' + [regex]::Escape($stock) + '$' }
        if (!(Select-String -LiteralPath $log -Pattern $receipt)) { throw "Missing $stock receipt in $log" }
        Write-Output "baseline PASS $state ($beforeRun)"
    }
}
if ($CheckBeforeOnly) { return }
[void][IO.Directory]::CreateDirectory($proof)
[IO.File]::WriteAllText((Join-Path $proof 'baseline.txt'), $before)
Assert-Closed
$buildLog = Join-Path $proof 'build.log'
& .\Tools\RunUnity.ps1 -projectPath $lane -Method Gravemarch.CoreEditor.GMR40HudCoreA.Player -Log $buildLog -SaveDir (Join-Path $saves 'editor')
if (!(Select-String -LiteralPath $buildLog -SimpleMatch -Pattern '[R40 HUD] prepared GMUIRoot: QuestCurrent_01, 760x150, live boss binding') -or
    !(Select-String -LiteralPath $buildLog -Pattern '\[GMCoreBuild\] player Succeeded,.* 0 errors') -or
    !(Test-Path -LiteralPath $newExe -PathType Leaf)) { throw "HUD build failed: $buildLog" }

foreach ($resolution in @(@(1920,1080),@(1280,720))) {
    foreach ($case in $cases.Keys) { Invoke-HudPlayer after $case $resolution[0] $resolution[1] }
}
$pairs = Join-Path $proof 'pairs'
[void][IO.Directory]::CreateDirectory($pairs)
foreach ($case in $cases.Keys) {
    foreach ($state in $beforeNames[$case].Keys) {
        $left = [Drawing.Bitmap]::new((Join-Path $before "$case\$state.png"))
        $after = [Drawing.Bitmap]::new((Join-Path $proof "after\1920x1080\$case\$state.png"))
        $pair = [Drawing.Bitmap]::new(3840,1080)
        $g = [Drawing.Graphics]::FromImage($pair)
        $dst = Join-Path $pairs "$state.png"
        try {
            $g.DrawImageUnscaled($left,0,0)
            $g.DrawImageUnscaled($after,1920,0)
            $pair.Save($dst,[Drawing.Imaging.ImageFormat]::Png)
        } finally { $g.Dispose(); $pair.Dispose(); $after.Dispose(); $left.Dispose() }
        Assert-Frame $dst 3840 1080
        Write-Output "pair PASS $state"
    }
}

'HUD ALL DONE'
```
