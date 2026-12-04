param(
    [switch]$FreshBefore,
    [switch]$CheckBeforeOnly
)
$ErrorActionPreference = 'Stop'
$lane = 'E:\Projects\Gravemarch'
Set-Location -LiteralPath $lane
$run = Get-Date -Format 'yyyyMMdd_HHmmss_fff'
$proof = Join-Path $lane "docs\shots\round40\hud\final"
$saves = Join-Path $lane "Logs\r40_proof_hud\$run"
$oldPackage = Join-Path $lane 'Builds\Player_r40_hud_baseline'
$oldExe = Join-Path $oldPackage 'Gravemarch.exe'
$newExe = Join-Path $lane 'Builds\Player_r40\Gravemarch.exe'
$source = 'E:\Projects\Gravemarch\Build'
$releaseHash = '32C573FB25FFCC9E23DBF6873B22A5FD7F940F7BC682CC5EE7A6F1E5A9EF3843'
$assembly = 'Gravemarch_Data\Managed\Assembly-CSharp.dll'
$beforeRun = if ($FreshBefore) { $run } else { '20261128_095938_120' }
$before = "E:\Projects\Gravemarch_lanes\rules\docs\shots\round40\hud\$beforeRun\before\1920x1080"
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

foreach ($resolution in @(@(1920,1080),@(1280,720))) {
    foreach ($case in @($cases.Keys | Where-Object { $_ -ne 'cold' })) { Invoke-HudPlayer after $case $resolution[0] $resolution[1] }
}
$pairs = Join-Path $proof 'pairs'
[void][IO.Directory]::CreateDirectory($pairs)
foreach ($case in @($cases.Keys | Where-Object { $_ -ne 'cold' })) {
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