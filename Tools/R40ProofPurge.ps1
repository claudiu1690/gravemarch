param(
    [ValidateSet('All','Tune','Final','Evidence')][string]$Stage = 'All',
    [switch]$ReusePlayer
)
$ErrorActionPreference = 'Stop'
$lane = 'E:\Projects\Gravemarch'
Set-Location -LiteralPath $lane
$tag = Get-Date -Format 'yyyyMMdd_HHmmss_fffffff'
$logRel = "Logs\r40_proof_purge\$tag"
$logs = Join-Path $lane $logRel
$shots = Join-Path $lane "docs\r40_proof\purge\$tag"
$player = Join-Path $lane 'Builds\Player_r40\Gravemarch.exe'
$assembly = Join-Path (Split-Path -Parent $player) 'Gravemarch_Data\Managed\Assembly-CSharp.dll'
$runner = Join-Path $lane 'Tools\RunUnity.ps1'
$issues = [Collections.Generic.List[string]]::new()
$hunts = [Collections.Generic.List[object]]::new()

function Assert-Idle {
    $processes = Get-CimInstance -ClassName Win32_Process -Filter "Name='Unity.exe' OR Name='Gravemarch.exe'" -Property Name,ProcessId,CommandLine
    foreach ($process in $processes) {
        if ($process.Name -eq 'Gravemarch.exe') { throw "Gravemarch.exe is already running (PID $($process.ProcessId))." }
        # Parse whole arguments so an unrelated editor's log or method argument
        # containing the lane's name cannot be mistaken for its project path.
        $argv = @([regex]::Matches([string]$process.CommandLine, '(?:"[^"]*"|[^\s"]+)+') | ForEach-Object { $_.Value.Replace('"','') })
        $identified = $false
        for ($i = 0; $i -lt $argv.Count; $i++) {
            if ($argv[$i] -eq '-projectPath' -and $i + 1 -lt $argv.Count) { $path = $argv[++$i] }
            elseif ($argv[$i] -match '^-projectPath=(.+)$') { $path = $Matches[1] }
            else { continue }
            if ($path -notmatch '^(?:[A-Za-z]:[\\/]|[\\/]{2})') { continue }
            $project = [IO.Path]::GetFullPath($path.Replace('/','\')).TrimEnd('\')
            if ($project -eq $lane) { throw "Unity is using this copy (PID $($process.ProcessId))." }
            $identified = $true
        }
        if (!$identified) { throw "Cannot verify the project of Unity PID $($process.ProcessId)." }
    }
}
function Build-Player {
    Assert-Idle
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $runner -projectPath $lane -Method Gravemarch.CoreEditor.GMR40Purge.Player -Log "$logRel\build.log" -SaveDir "$logRel\saves\editor"
    if ($LASTEXITCODE -ne 0 -or !(Select-String -LiteralPath (Join-Path $logs 'build.log') -Pattern '^\[GMCoreBuild\] player Succeeded, .* 0 errors, into Builds/Player_r40_purge_core/Gravemarch\.exe' -Quiet)) {
        throw "Build failed. See $logs\build.log"
    }
}
function Check-Frame([string]$file) {
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { $issues.Add("Missing $file"); return }
    $img = [Drawing.Image]::FromFile($file)
    try { if ($img.Width -ne 1920 -or $img.Height -ne 1080) { $issues.Add("Wrong resolution in $file") } }
    finally { $img.Dispose() }
}
function Read-Fields([string]$line) {
    $row = [ordered]@{}
    foreach ($m in [regex]::Matches($line,'(\w+)=([^ ]+)')) { $row[$m.Groups[1].Value] = $m.Groups[2].Value }
    return $row
}
function Invoke-Purge([string]$name,[string]$mode,[string]$province,[int]$held,[int]$seed,[int]$scale,[int]$pictures) {
    Assert-Idle
    $out = Join-Path $shots $name
    $save = Join-Path $logs "saves\$name"
    $log = Join-Path $logs "$name.log"
    if ((Test-Path -LiteralPath $out) -or (Test-Path -LiteralPath $save) -or (Test-Path -LiteralPath $log)) {
        throw "Run name already used in this batch: $name"
    }
    [void][IO.Directory]::CreateDirectory($save)
    [void][IO.Directory]::CreateDirectory($out)
    $level = if ($held -eq 3) { 28 } else { 1 }
    $av = @('-autotest',$out,'-savedir',$save,'-logFile',$log,'-purgeproof',$mode,
        '-purgeshots',"$pictures",'-autotestProvince',$province,'-heldcount',"$held",'-startlevel',"$level",
        '-startskulls','0','-endkind','Treasure','-seed',"$seed",'-battles','1','-plan','bone','-autoaim',
        '-camzoom','1','-nooverview','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080')
    if ($mode -eq 'run' -and $scale -gt 1) { $av += @('-proofscale',"$scale") }
    $quoted = @($av | ForEach-Object { '"' + $_ + '"' })
    $p = Start-Process -FilePath $player -ArgumentList $quoted -WorkingDirectory $lane -WindowStyle Normal -PassThru
    if (!$p.WaitForExit(1200000)) { throw "Timed out in $name (PID $($p.Id)). Batch stopped." }
    $lines = @(Select-String -LiteralPath $log -Pattern '^\[Purge\]' | ForEach-Object Line)
    $lines | Set-Content -Encoding UTF8 -LiteralPath (Join-Path $logs "$name-purge.txt")
    if ($p.ExitCode -ne 0 -or (Select-String -LiteralPath $log -Pattern '^\[Purge\] FAIL|^\w*Exception\b|^Unhandled Exception' -Quiet)) { $issues.Add("$name player error") }

    $start = @($lines -match '^\[Purge\] start ')
    $road = $province -eq 'vesper_abbey'
    $scene = if ($road) { 'Battle_VesperAbbey' } else { 'Battle_ColdHarrow' }
    $roll = if ($held -eq 3) { 276 } elseif ($road) { 156 } else { 144 }
    $calls = 14
    $size = if ($held -eq 3) { 20 } else { 14 }
    if ($start.Count -ne 1) { $issues.Add("$name missing start"); return }
    $cfg = Read-Fields $start[0]
    if ($cfg.plan -ne 'merged' -or $cfg.scene -ne $scene -or [int]$cfg.battle -ne ($held + 1) -or
        [int]$cfg.roll -ne $roll -or [int]$cfg.calls -ne $calls -or [int]$cfg.callSize -ne $size -or
        [int]$cfg.killsToWin -ne ($roll + 3 + $calls * $size)) { throw "$name has the wrong plan, scene or player build. See $log" }
    if ($mode -eq 'run') {
        $result = @($lines -match '^\[Purge\] result ')
        $checks = @($lines -match '^\[Purge\] checks ')
        if ($result.Count -ne 1) { $issues.Add("$name missing hunt result"); return }
        $row = Read-Fields $result[0]
        $row['run'] = $name
        $row['sample'] = if ($scale -eq 1) { 'final' } else { 'tuning' }
        $hunts.Add([pscustomobject]$row)
        $callRows = @($lines -match '^\[Purge\] call ')
        if ($callRows.Count -ne $calls) { $issues.Add("$name expected $calls calls") }
        for ($i = 0; $i -lt $callRows.Count; $i++) {
            $call = Read-Fields $callRows[$i]
            if ([int]$call.number -ne ($i + 1) -or [int]$call.size -ne $size -or ([int]$call.after - [int]$call.before) -ne $size) {
                $issues.Add("$name bad call $($i+1)")
            }
        }
        if ($row.scale -ne ('{0}.00' -f $scale) -or [int]$row.seed -ne $seed -or
            ($scale -gt 1 -and [int]$row.scaleApplications -lt 1) -or
            $checks.Count -ne 1 -or $checks[0] -match '=False\b' -or $checks[0] -notmatch 'errors=0$') { $issues.Add("$name missed one or more checks") }
        $result
        $checks
        if ($pictures) { foreach ($milestone in '005','120','arrival','call','last_eight') { Check-Frame (Join-Path $out "purge_$milestone.png") } }
    }
    elseif ($mode -eq 'fps') {
        $fps = @($lines -match '^\[Purge\] fps ')
        if ($fps.Count -ne 1 -or $fps[0] -notmatch 'radius=50\.0 .*standingMin=104 standingMax=104 .*sampleShots=0 .*pass=True$') { $issues.Add('104-standing FPS check failed') }
        $fps
    }
    elseif ($mode -eq 'film') {
        $film = @($lines -match '^\[Purge\] film ')
        if ($film.Count -ne 1 -or $film[0] -notmatch 'frames=450 fps=30 pulls=1 target=\d+ cleared=True$') { $issues.Add('Pull film incomplete') }
        $frames = Join-Path $out 'frames'
        if (!(Test-Path -LiteralPath $frames -PathType Container)) { $issues.Add('Missing pull frames') }
        else {
            if (@(Get-ChildItem -LiteralPath $frames -File -Filter 'frame_*.jpg').Count -ne 450) { $issues.Add('Wrong film length') }
            foreach ($i in 0..449) { Check-Frame (Join-Path $frames ('frame_{0:D4}.jpg' -f $i)) }
        }
        $film
    }
    if ($hunts.Count) { $hunts | Export-Csv -NoTypeInformation -LiteralPath (Join-Path $logs 'hunts.csv') }
}

$mutex = [Threading.Mutex]::new($false, 'Local\Gravemarch_R40_PurgeCore_Runner')
$locked = $false
try {
    try { $locked = $mutex.WaitOne(0) } catch [Threading.AbandonedMutexException] { $locked = $true }
    if (!$locked) { throw 'Another Purge proof batch is active.' }
    Assert-Idle
    [void][IO.Directory]::CreateDirectory($logs)
    [void][IO.Directory]::CreateDirectory($shots)
    if (!$ReusePlayer) { Build-Player }
    Get-FileHash -Algorithm SHA256 -LiteralPath $player,$assembly | Format-List | Out-File (Join-Path $logs 'player-hash.txt')
    Add-Type -AssemblyName System.Drawing
    if ($Stage -in 'All','Tune') {
        foreach ($i in 0..4) {
            Invoke-Purge "tune_harrow_b1_$i" run cold_harrow 0 (40010 + $i) 3 0
            Invoke-Purge "tune_harrow_b4_$i" run cold_harrow 3 (40040 + $i) 3 0
            Invoke-Purge "tune_abbey_b1_$i" run vesper_abbey 0 (40070 + $i) 3 ([int]($i -eq 0))
        }
    }
    if ($Stage -in 'All','Final') {
        Invoke-Purge 'final_harrow_b1' run cold_harrow 0 40010 1 1
        Invoke-Purge 'final_harrow_b4' run cold_harrow 3 40040 1 1
    }
    if ($Stage -in 'All','Evidence') {
        Invoke-Purge 'standing104' fps cold_harrow 3 40040 1 0
        Invoke-Purge 'one_pull' film cold_harrow 0 40010 1 0
    }
    $issues | Out-File -Encoding utf8 -LiteralPath (Join-Path $logs 'review.txt')
    "Receipts: $logs"
    "Player frames: $shots"
    if ($issues.Count) { throw ($issues -join [Environment]::NewLine) }
} finally {
    if ($locked) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
