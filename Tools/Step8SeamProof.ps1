$env:GM_STEP8_BEFORE='E:\Projects\Gravemarch_lanes\inventory'
$ErrorActionPreference = 'Stop'
$after = 'E:\Projects\Gravemarch'
$before = if ($env:GM_STEP8_BEFORE) { $env:GM_STEP8_BEFORE } else { 'E:\Projects\Gravemarch_lanes\step8_before' }
$before = (Resolve-Path -LiteralPath $before).ProviderPath.TrimEnd('\')
if ($before -eq $after) { throw 'The baseline needs its own pre-seam copy.' }
if ((git -C $before rev-parse HEAD) -ne '64b59a3a3a945a0e9fcdf0dde0dcee574bbee5e8') { throw 'Wrong baseline HEAD.' }
$drivers = 'Assets/Gravemarch/Core/Editor/GMStep8SeamPlayer.cs','Assets/Gravemarch/Core/Scripts/GMStep8SeamShots.cs'
$allowed = @($drivers | ForEach-Object { '?? ' + $_ })
$changed = @(git -C $before status --porcelain --untracked-files=all -- ':(glob)Assets/**/*.cs')
if ($LASTEXITCODE -or @($changed | Where-Object { $_ -notin $allowed }).Count) { throw "Unexpected C# changes in the baseline: $changed" }
$tag = Get-Date -Format 'yyyyMMdd_HHmmss_fffffff'
$rel = "docs\step8_proof\seam\$tag"
$exe = 'Builds\Player_step8_seam\Gravemarch.exe'

function Idle {
    if (@(Get-Process -Name Unity,Gravemarch -ErrorAction SilentlyContinue).Count) { throw 'An editor or player is already running.' }
}
function Editor($project,$method,$name) {
    Idle
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File (Join-Path $project 'Tools\RunUnity.ps1') -projectPath $project -Method $method -Log "$rel\$name.log" -SaveDir "$rel\editor_saves\$name"
    if ($LASTEXITCODE) { throw "$method failed in $project. See $rel\$name.log" }
}
function Player($project,$name,$hero,[string[]]$extra,[int]$width=1920,[int]$height=1080) {
    Idle
    $out = Join-Path $project "$rel\$name"
    if (Test-Path -LiteralPath $out) { throw "Expected a fresh run directory: $out" }
    $bot = [IO.Directory]::CreateDirectory("$out\bot").FullName
    $save = [IO.Directory]::CreateDirectory("$out\save").FullName
    $av = @('-autotest',$bot,'-savedir',$save,'-logFile',"$out\player.log",'-hero',$hero,
            '-seed','41','-plan','bone','-autotestProvince','cold_harrow','-autoaim','-camzoom','1',
            '-screen-fullscreen','0','-screen-width',"$width",'-screen-height',"$height") + $extra
    $quoted = @($av | ForEach-Object { '"' + $_ + '"' })
    $p = Start-Process -FilePath (Join-Path $project $exe) -ArgumentList $quoted -WorkingDirectory $project -PassThru
    if (!$p.WaitForExit(3600000)) { throw "Player timed out. Inspect $out\player.log before relaunching." }
    if ($p.ExitCode -ne 0 -or (Select-String -LiteralPath "$out\player.log" -Pattern '^Unhandled Exception|^\w*Exception\b|\[SeamShots\] Timed out' -Quiet)) { throw "Player failed in $out" }
}
Idle
foreach ($f in $drivers) {
    foreach ($suffix in '','.meta') {
        $src = Join-Path $after ($f+$suffix)
        $dst = Join-Path $before ($f+$suffix)
        if (!(Test-Path -LiteralPath $dst)) { Copy-Item -LiteralPath $src -Destination $dst }
        if ((Get-FileHash $src).Hash -ne (Get-FileHash $dst).Hash) { throw "Different proof source: $dst" }
    }
}

function PreparePlayer($project) {
    Editor $project 'GMUIBuilder.Build' 'ui_first'
    $prefab = Join-Path $project 'Assets\Gravemarch\UI\GMUIRoot.prefab'
    $a = (Get-FileHash -LiteralPath $prefab).Hash
    Editor $project 'GMUIBuilder.Build' 'ui_second'
    $b = (Get-FileHash -LiteralPath $prefab).Hash
    @("first=$a","second=$b","identical=$($a -eq $b)") | Set-Content -LiteralPath "$project\$rel\ui_hashes.txt"
    Editor $project 'GMR40Hud.Prepare' 'hud'
    Editor $project 'Gravemarch.CoreEditor.GMCoreBuild.Generate' 'generate'
    Editor $project 'Gravemarch.CoreEditor.GMStep8Seam.Player' 'build'
    if (!(Select-String -LiteralPath "$project\$rel\build.log" -Pattern '^\[GMCoreBuild\] player Succeeded, .* 0 errors, into Builds/Player_step8_seam/Gravemarch.exe' -Quiet)) { throw 'Missing proof build receipt.' }
}
PreparePlayer $before
Player $before 'whole_step' 'knight' @('-battles','3','-r39steplose','3')

Editor $after 'Gravemarch.CoreEditor.GMStep8Seam.DealCheck' 'deal'
Select-String -LiteralPath "$after\$rel\deal.log" -Pattern '^\[Seam\]'
if (!(Select-String -LiteralPath "$after\$rel\deal.log" -Pattern '^\[Seam\] PASS$' -Quiet)) { throw 'DealCheck did not finish.' }
PreparePlayer $after
$keys = 't_shatter','t_leap','t_flurry_gs','t_kick','t_barge','k_c_bolt','k_c_ray_load','k_c_ray_cast','s_idle_cast','s_idle_pole','t_stomp','t_stomp_hop','t_pommel','t_punch','t_cry','t_cry_b','t_cry_c','t_shove'
foreach ($key in $keys) {
    if (!(Select-String -LiteralPath "$after\$rel\generate.log" -Pattern ('^clip ' + $key + ':') -Quiet)) { throw "Missing registration: $key" }
}
Get-Content "$after\$rel\ui_hashes.txt"

Player $after 'whole_step' 'knight' @('-battles','3','-r39steplose','3','-oldknight')
if (!(Select-String -LiteralPath "$after\$rel\whole_step\player.log" -Pattern '^\[Seam\] startup hero=knight oldknight=True attack=cleave$' -Quiet)) { throw 'Legacy flag did not reach the player.' }
function PicksAndPeaks($project) {
    $report = Get-Content -LiteralPath "$project\$rel\whole_step\bot\report.txt"
    $picks = @($report -match '^\s+L\d+.* -> ')
    $peaks = @($report -match '^battle \d+ crowd: peak alive ')
    if (!$picks.Count -or $peaks.Count -ne 3 -or $report -notcontains 'errors: 0' -or !($report -match 'R39 step: attack 3 stands passive')) { throw "Incomplete run in $project" }
    $peaks + $picks
}
$a = @(PicksAndPeaks $before)
$b = @(PicksAndPeaks $after)
$result = "$after\$rel\whole_step_compare.txt"
if (($a -join [Environment]::NewLine) -cne ($b -join [Environment]::NewLine)) {
    Compare-Object $a $b -SyncWindow 0 | Out-String | Set-Content -LiteralPath $result
    throw "Picks or peaks changed. See $result and both reports."
}
@('PASS: matching ordered hands, choices and three peaks.') + $b | Set-Content -LiteralPath $result

Add-Type -AssemblyName System.Drawing
function Photos($project,$hero,$width,$height,$layout='B') {
    $name = 'photos_{0}_{1}_{2}' -f $hero,$width,$layout
    $dir = "$project\$rel\$name\png"
    Player $project $name $hero @('-seamshots',$dir,'-mapui',$layout) $width $height
    $log = "$project\$rel\$name\player.log"
    $fallback = if ($project -eq $before) { 'Armoury' } else { 'Inventory' }
    if (!(Select-String -LiteralPath $log -Pattern "^\[SeamShots\] fallback map button=$fallback  \(G\)$" -Quiet)) { throw "Wrong fallback map button in $name" }
    if (!(Select-String -LiteralPath $log -Pattern "^\[SeamShots\] PASS $($width)x$($height)$" -Quiet)) { throw "Incomplete $name" }
    $dir
}
function Pair($left,$right,$dest) {
    $a = [Drawing.Image]::FromFile($left)
    $b = [Drawing.Image]::FromFile($right)
    try {
        if ($a.Width -ne $b.Width -or $a.Height -ne $b.Height) { throw 'Unequal frame sizes' }
        $sheet = [Drawing.Bitmap]::new(2*$a.Width,$a.Height)
        $g = [Drawing.Graphics]::FromImage($sheet)
        try {
            $g.DrawImageUnscaled($a,0,0)
            $g.DrawImageUnscaled($b,$a.Width,0)
            $sheet.Save($dest,[Drawing.Imaging.ImageFormat]::Png)
        } finally { $g.Dispose(); $sheet.Dispose() }
    } finally { $a.Dispose(); $b.Dispose() }
}
foreach ($w in 1920,1280) {
    $h = if ($w -eq 1920) { 1080 } else { 720 }
    $old = Photos $before 'knight' $w $h
    foreach ($hero in 'knight','sorcerer') {
        $new = Photos $after $hero $w $h
        $dest = [IO.Directory]::CreateDirectory("$after\$rel\pairs_$($hero)_$w").FullName
        foreach ($file in Get-ChildItem -LiteralPath $new -Filter '*.png' -File) {
            $left = Join-Path $old $file.Name
            if (!(Test-Path -LiteralPath $left)) { $left = Join-Path $old ($file.Name -replace '_\d+\.png$','_01.png') }
            Pair $left $file.FullName (Join-Path $dest $file.Name)
        }
    }
    foreach ($layout in 'A','C') {
        $old = Photos $before 'knight' $w $h $layout
        $new = Photos $after 'knight' $w $h $layout
        $dest = [IO.Directory]::CreateDirectory("$after\$rel\pairs_map_$($layout)_$w").FullName
        foreach ($file in 'map.png','tooltip.png') {
            Pair (Join-Path $old $file) (Join-Path $new $file) (Join-Path $dest $file)
        }
    }
}

Write-Output "SEAM PROOF DONE $rel"
