# Each invocation preserves its own evidence and saves. The player opens its usual visible window.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$lane = 'E:\Projects\Gravemarch_lanes\quick'
$exe = Join-Path $lane 'Builds\Player_r37_quick\Gravemarch.exe'
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Build the quick player first: $exe" }
$runs = Join-Path $lane ('docs\shots\round37\quick\gate\player\' + (Get-Date -Format 'yyyyMMdd_HHmmss_fffffff'))
$issues = [System.Collections.Generic.List[string]]::new()
Add-Type -AssemblyName System.Drawing

function Invoke-GateRun([string]$mode, [string[]]$extra) {
    $dir = Join-Path $runs $mode
    $save = Join-Path $dir 'save'
    $log = Join-Path $dir 'player.log'
    [void](New-Item -ItemType Directory -Path $save -Force)
    $argsList = @('-screen-fullscreen','0','-screen-width','1600','-screen-height','900',
                  '-autotestProvince','redwater','-battles','1','-seed','1','-vsync',
                  '-autotest',('"{0}"' -f $dir),'-savedir',('"{0}"' -f $save),'-logFile',('"{0}"' -f $log)) + $extra
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $proc = Start-Process -FilePath $exe -WorkingDirectory $lane -ArgumentList $argsList -PassThru -Wait
    $clock.Stop()
    $notes = [System.Collections.Generic.List[string]]::new()
    $reportFile = Join-Path $dir 'report.txt'
    $report = ''
    $trace = ''
    if (Test-Path -LiteralPath $reportFile) { $report = [IO.File]::ReadAllText($reportFile) }
    if (Test-Path -LiteralPath $log) { $trace = [IO.File]::ReadAllText($log) }
    $exceptions = @([regex]::Matches([string]$trace,'(?im)^.*\b(?:[\w.]*Exception|Assertion failed)\b[^\r\n]*'))
    $result = [regex]::Match([string]$report,'RESULT MARCH (WON|LOST) Redwater Gate time (\d+)')
    $outcome = if ($result.Success) { $result.Value } else { 'No March result' }
    if ($proc.ExitCode -ne 0) { $notes.Add("player exit $($proc.ExitCode)") }
    if (!$trace) { $notes.Add('missing player log') }
    if ($exceptions.Count) { $notes.Add("$($exceptions.Count) exceptions/assertions") }
    if ($mode -eq 'win') {
        if (!$result.Success -or $result.Groups[1].Value -ne 'WON') { $notes.Add('March win missing') }
        if ($report -notmatch '(?m)^errors: 0\s*$') { $notes.Add('autotest error count missing or nonzero') }
        if ($trace -notmatch '\[GMAudio\][^\r\n]+\(Battle_RedwaterGate\) / victory') { $notes.Add('Gate scene victory unconfirmed') }
    } else {
        # Body capture exits after the same-frame camera pair and writes a scene receipt.
        $receipt = Join-Path $dir 'lightshots_scene.txt'
        if (!(Test-Path -LiteralPath $receipt) -or (Get-Content -LiteralPath $receipt -Raw).Trim() -ne 'Battle_RedwaterGate') {
            $notes.Add('Gate capture scene unconfirmed')
        }
        $capture = [regex]::Match([string]$trace,'-lightshots at (\d+) s on Battle_RedwaterGate: paused')
        $outcome = if ($capture.Success) { "mid-March camera pair at $($capture.Groups[1].Value) battle seconds" } else { 'capture time missing' }
        if (!$capture.Success) { $notes.Add($outcome) }
    }
    $shots = @(Get-ChildItem -LiteralPath $dir -File -Filter '*.png' | Where-Object {
        $_.Name -match '^(04_battle_|07m_|35_rank_|body_)'
    } | Sort-Object Name)
    if ($mode -eq 'win' -and @($shots | Where-Object Name -Match '^(04_battle_|07m_)').Count -lt 4) {
        $notes.Add('fewer than four high-camera frames')
    }
    if ($mode -eq 'cameras') {
        foreach ($name in 'body_high.png','body_low.png') {
            if ($shots.Name -notcontains $name) { $notes.Add("missing $name") }
        }
    }
    foreach ($shot in $shots) {
        $image = [Drawing.Image]::FromFile($shot.FullName)
        try {
            if ($image.Width -ne 1600 -or $image.Height -ne 900) { $notes.Add("wrong size: $($shot.Name)") }
        } finally { $image.Dispose() }
    }
    Write-Output "$mode | $outcome | elapsed $([math]::Round($clock.Elapsed.TotalSeconds,1)) s | exceptions $($exceptions.Count) | exit $($proc.ExitCode)"
    foreach ($exception in $exceptions) { Write-Output $exception.Value }
    foreach ($shot in $shots) { Write-Output $shot.FullName }
    Write-Output $log
    foreach ($note in $notes) { $issues.Add("$mode - $note") }
}

Invoke-GateRun 'win' @('-autozoom','1','-rankshots')
Invoke-GateRun 'cameras' @('-autozoom','0','-bodyshots','105')
if ($issues.Count) { throw ($issues -join [Environment]::NewLine) }
