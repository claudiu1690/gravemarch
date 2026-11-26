# Dispatcher: run against a freshly built GMAudioR37Quick.Player, from any working directory.
[CmdletBinding()]
param([switch]$FightsOnly)
$ErrorActionPreference = 'Stop'
$root = 'E:\Projects\Gravemarch_lanes\quick'
$out = Join-Path $root 'docs\shots\round37\quick\combat'
$exe = Join-Path $root 'Builds\Player_r37_quick\Gravemarch.exe'
if ($PSScriptRoot -ne $out) { throw "Run the quick lane's copy of this script." }

function Assert-LanePath([string]$path) {
    $full = [IO.Path]::GetFullPath($path)
    if (!$full.StartsWith("$root\", [StringComparison]::OrdinalIgnoreCase)) { throw "Outside lane: $full" }
    while ($full) {
        if ((Test-Path -LiteralPath $full) -and ((Get-Item -LiteralPath $full -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Linked path: $full"
        }
        $parent = [IO.Directory]::GetParent($full)
        if (!$parent) { break }
        $full = $parent.FullName
    }
}

function Assert-PlayerIdle {
    foreach ($p in @(Get-Process -Name Gravemarch -ErrorAction SilentlyContinue)) {
        if (!$p.Path -or $p.Path -eq $exe -or $p.Path -like 'E:\Projects\Gravemarch\Build\*' -or $p.Path -like 'E:\Projects\Gravemarch\Build_previous\*') {
            throw "Protected, unknown or quick-lane player already running (PID $($p.Id))."
        }
    }
}

# Reject black captures (including a HUD over black), corrupt files and the wrong window size.
function Assert-Shot([string]$path) {
    $bmp = [Drawing.Bitmap]::new($path)
    try {
        if ($bmp.Width -ne 1600 -or $bmp.Height -ne 900) { throw "Expected a 1600x900 frame: $path" }
        $lit = 0; $lo = 255; $hi = 0
        for ($y=225; $y -lt 675; $y+=12) {
            for ($x=400; $x -lt 1200; $x+=12) {
                $px = $bmp.GetPixel($x,$y)
                $v = (54*$px.R + 183*$px.G + 19*$px.B) -shr 8
                if ($v -gt 8) { $lit++ }
                $lo = [Math]::Min($lo,$v); $hi = [Math]::Max($hi,$v)
            }
        }
        if ($lit -lt 26 -or ($hi-$lo) -lt 8) { throw "Blank or flat frame: $path" }
    } finally { $bmp.Dispose() }
}

function Get-AimStats([string[]]$lines) {
    $rows = @($lines -match '^\[AutoAim\]')
    $seen = @{}
    $eligible = 0; $regent = 0; $choices = 0; $hits = 0
    foreach ($line in $rows) {
        if ($line -notmatch '^\[AutoAim\] t=(\d+) target=(Regent|other) .* eligibleChoices=(\d+) regentChoices=(\d+)$') { throw "Malformed aim row: $line" }
        $sec = $Matches[1]; $target = $Matches[2]; $possible = [int]$Matches[3]; $chosen = [int]$Matches[4]
        if ($seen.ContainsKey($sec) -or $chosen -gt $possible -or (($target -eq 'Regent') -ne ($possible -gt 0 -and $chosen -eq $possible))) {
            throw "Inconsistent aim row: $line"
        }
        $seen[$sec] = $true
        if ($possible -gt 0) { $eligible++ }
        if ($target -eq 'Regent') { $regent++ }
        $choices += $possible; $hits += $chosen
    }
    $share = if ($eligible) { '{0:F1}%' -f (100.0*$regent/$eligible) } else { 'n/a' }
    [pscustomobject]@{ Eligible=$eligible; Regent=$regent; Summary="AutoAim: $($rows.Count) sampled seconds, $regent Regent / $eligible eligible seconds ($share), $hits / $choices eligible choices" }
}

function Get-Event([string]$report,[string]$pattern) {
    $match = [regex]::Match($report,$pattern)
    if (!$match.Success) { return $null }
    [int]$match.Groups[1].Value
}

Assert-LanePath $exe
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Missing quick player: $exe" }
Add-Type -AssemblyName System.Drawing
$source = Join-Path $root 'Assets\Gravemarch\Core\Scripts\BattleRegent.cs'
$expectedHp = Get-Event (Get-Content -Raw -LiteralPath $source) 'const float RegentNightHp\s*=\s*(\d+)f'
if (!$expectedHp) { throw 'Cannot read the authored Night health.' }
$session = Get-Date -Format 'yyyyMMdd_HHmmss_fff'
$runsRoot = Join-Path $out "runs\$session"
$shotsRoot = Join-Path $out "shots\$session"
$savesRoot = Join-Path $root "Builds\testsave_r37_quick\combat\$session"
foreach ($path in $runsRoot,$shotsRoot,$savesRoot) {
    Assert-LanePath $path
    if (Test-Path -LiteralPath $path) { throw "Proof folder already exists: $path" }
}

$common = @('-screen-fullscreen','0','-screen-width','1600','-screen-height','900','-vsync','-seed','1','-battles','1','-autoaim')
$runs = [ordered]@{
    pale_keep = @('-autotestProvince','pale_keep','-weapon','greatsword','-enemytier','1')
    pale_keep_depth1 = @('-autotestProvince','pale_keep','-weapon','greatsword','-enemytier','1','-depth','1')
}
if (!$FightsOnly) {
    $runs['cold_harrow'] = @('-autotestProvince','cold_harrow','-bodyshots','30')
    $runs['cinder_seat'] = @('-autotestProvince','cinder_seat','-bodyshots','30')
}
$failed = [Collections.Generic.List[string]]::new()
$fights = @{}
foreach ($name in $runs.Keys) {
    Assert-PlayerIdle
    $dir = Join-Path $runsRoot $name
    $save = Join-Path $savesRoot $name
    $shots = Join-Path $shotsRoot $name
    $log = Join-Path $dir 'player.log'
    $summary = Join-Path $dir 'summary.txt'
    New-Item -ItemType Directory -Path $dir,$save | Out-Null
    $params = $common + @('-savedir',$save,'-logFile',$log,'-autotest',$dir) + $runs[$name]
    if ($name -ne 'pale_keep_depth1') { New-Item -ItemType Directory -Path $shots | Out-Null }
    if ($name -eq 'pale_keep') { $params += @('-regentshots',$shots) }
    $p = Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList $params -WindowStyle Normal -PassThru
    $issues = [Collections.Generic.List[string]]::new()
    if (!$p.WaitForExit(1200000)) { $p.Kill(); $p.WaitForExit(); $issues.Add('20 minute timeout') }
    $lines = @(if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log })
    $exceptions = @($lines -match 'Exception').Count
    $notes = [Collections.Generic.List[string]]::new()
    $notes.Add("$name | exit $($p.ExitCode) | exceptions $exceptions | log $log")
    if ($p.ExitCode -ne 0 -or $exceptions -ne 0) { $issues.Add('Player exit or exceptions') }
    if (!($lines -match '^\[BodyLight\] installed: .*edge glow off$')) { $issues.Add('Missing round 37 body lighting') }
    try { $aim = Get-AimStats $lines; $notes.Add($aim.Summary) }
    catch {
        $issues.Add($_.Exception.Message)
        $aim = [pscustomobject]@{ Eligible=0; Regent=0 }
        $notes.Add('AutoAim counts unavailable')
    }
    $field = $name -in 'cold_harrow','cinder_seat'
    $pictures = @()
    if ($field) {
        $scene = if ($name -eq 'cold_harrow') { 'Battle_ColdHarrow' } else { 'Battle_CinderSeat' }
        $sceneFile = Join-Path $dir 'lightshots_scene.txt'
        if (!(Test-Path -LiteralPath $sceneFile) -or (Get-Content -Raw -LiteralPath $sceneFile).Trim() -ne $scene) { $issues.Add("Expected $scene") }
        if (!($lines -match 'paused; [1-9]\d* enemies within 18 m, .* [1-9]\d* hero renderers, [1-9]\d* enemy renderers')) { $issues.Add('Missing staged hero and crowd') }
        $notes.Add("$scene body views | banners, duels, final fight, kill and Regent health: n/a")
        $pictures = @('body_high.png','body_low.png')
    } else {
        $reportPath = Join-Path $dir 'report.txt'
        $report = if (Test-Path -LiteralPath $reportPath) { Get-Content -Raw -LiteralPath $reportPath } else { '' }
        $depth = Get-Event $report 'battle start: [^\r\n]*?\bdepth (\d+),'
        $hp = Get-Event $report 'regent Regent (\d+) health'
        $kill = Get-Event $report 'regent the Regent fell at (\d+) s'
        $final = Get-Event $report 'regent final fight (\d+) s'
        $banners = @(1..3 | ForEach-Object { Get-Event $report "regent banner $_ fell at (\d+) s" })
        $duels = @([regex]::Matches($report,'regent duel ended at \d+ s: the Regent lost (\d+)\s*%') | ForEach-Object { $_.Groups[1].Value+'%' })
        $notes.Add("depth $depth | Regent $hp health | banner times $($banners -join ' / ') s | duel losses $($duels -join ' / ') | final fight $final s | kill time $kill s")
        $notes.Add("report $reportPath")
        $fights[$name] = [pscustomobject]@{ Depth=$depth; HP=$hp }
        if ($report -notmatch 'RESULT \w+ (WON|LOST) The Pale Keep\b' -or $report -notmatch '(?m)^errors: 0\s*$') { $issues.Add('Missing clean Pale Keep result') }
        if (!$depth -or $hp -ne $expectedHp) { $issues.Add('Missing or incorrect Regent health or depth') }
        if ($name -eq 'pale_keep_depth1' -and $depth -ne 1) { $issues.Add('Depth override did not take effect') }
        if ($aim.Regent -ne $aim.Eligible) { $issues.Add('Auto-aim missed eligible seconds') }
        if ($name -eq 'pale_keep') {
            if ($report -notmatch 'RESULT \w+ WON The Pale Keep\b' -or !$final -or !$kill -or $banners.Count -ne 3 -or $banners -contains $null -or $duels.Count -ne 2) { $issues.Add('Missing full baseline win, banners or duels') }
            if (!$aim.Eligible) { $issues.Add('No eligible auto-aim samples') }
            if ($hp -eq $expectedHp -and $final -gt 0 -and ($final -lt 40 -or $final -gt 65)) {
                if ($expectedHp -eq 72000) {
                    $newHp = 1000*[Math]::Round(72000.0*50/$final/1000, [MidpointRounding]::AwayFromZero)
                    $issues.Add("Timing outside 40-65 s. Set RegentNightHp to $newHp once, rebuild, and rerun with -FightsOnly.")
                } else { $issues.Add('Timing still outside 40-65 s after the one retune. Record for review.') }
            }
            $pictures = @('01_warded.png','03_final.png')
            $pictures += @(Get-ChildItem -LiteralPath $dir -File -Filter '12_regent_*.png' | ForEach-Object { $_.Name })
        }
    }
    foreach ($file in $pictures) {
        $dst = Join-Path $shots $file
        try {
            if ($field -or $file -like '12_regent_*') { Copy-Item -LiteralPath (Join-Path $dir $file) -Destination $dst }
            Assert-Shot $dst
        } catch { $issues.Add("Shot $file : $($_.Exception.Message)") }
    }
    if (Test-Path -LiteralPath $shots) {
        foreach ($image in (Get-ChildItem -LiteralPath $shots -File -Filter '*.png')) { $notes.Add("shot $($image.FullName)") }
    } else {
        foreach ($image in (Get-ChildItem -LiteralPath $dir -File -Filter '12_regent_*.png')) { $notes.Add("shot $($image.FullName)") }
    }
    foreach ($issue in $issues) { $notes.Add("FAIL: $issue"); $failed.Add("$name - $issue") }
    $notes | Set-Content -LiteralPath $summary -Encoding utf8
    $notes | Write-Output
}
$first = $fights['pale_keep']; $second = $fights['pale_keep_depth1']
$comparison = "Depth comparison: depth $($first.Depth) = $($first.HP) HP, depth $($second.Depth) = $($second.HP) HP"
if (!$first.HP -or $first.HP -ne $second.HP -or $first.Depth -eq $second.Depth) { $failed.Add('Depth independence check failed') }
$comparison | Set-Content -LiteralPath (Join-Path $runsRoot 'comparison.txt') -Encoding utf8
Write-Output $comparison
if ($failed.Count) { throw ($failed -join [Environment]::NewLine) }
