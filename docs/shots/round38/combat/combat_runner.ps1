# Shared by the three visible-player runners. All evidence, logs and save files belong to a single fresh run.
$ErrorActionPreference = 'Stop'
$combatLane = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..\..')).TrimEnd('\')

function Assert-CombatPath([string]$Path) {
    $full = [IO.Path]::GetFullPath($Path)
    if (!$full.StartsWith($combatLane + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Outside this lane: $full" }
    for ($p = $full; $p; $p = [IO.Path]::GetDirectoryName($p)) {
        if ((Test-Path -LiteralPath $p) -and ((Get-Item -LiteralPath $p -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Linked proof path: $p"
        }
    }
}

function Invoke-CombatPlayer([string]$Exe, [string]$Tag, [string]$Mode, [string[]]$Flags) {
    if (!$Exe) {
        $build = if ($Tag -eq 'before') { 'Player_r38_combat_before' } else { 'Player_r38_combat' }
        $Exe = "Builds\$build\Gravemarch.exe"
    }
    $exePath = [IO.Path]::GetFullPath([IO.Path]::Combine($combatLane, $Exe))
    Assert-CombatPath $exePath
    if ([IO.Path]::GetFileName($exePath) -ne 'Gravemarch.exe' -or !(Test-Path -LiteralPath $exePath -PathType Leaf)) {
        throw "Expected a lane player at $exePath"
    }
    $dir = Join-Path $PSScriptRoot ("$Tag\$Mode\" + (Get-Date -Format 'yyyyMMdd_HHmmss') + '_' + [guid]::NewGuid().ToString('N').Substring(0,8))
    Assert-CombatPath $dir
    $save = Join-Path $dir 'save'
    $log = Join-Path $dir 'player.log'
    [void](New-Item -ItemType Directory -Path $dir)
    [void](New-Item -ItemType Directory -Path $save)
    $arguments = @('-screen-fullscreen','0','-screen-width','1600','-screen-height','900',
        '-autotest',('"' + $dir + '"'),'-savedir',('"' + $save + '"'),'-logFile',('"' + $log + '"'),
        '-seed','1','-vsync','-autoaim','-plan','bone') + $Flags
    $receipt = @($exePath, ($arguments -join ' '), ('exe SHA256 ' + (Get-FileHash -LiteralPath $exePath).Hash))
    $buildDir = Split-Path -Parent $exePath
    foreach ($binary in 'Gravemarch_Data\Managed\Assembly-CSharp.dll','GameAssembly.dll') {
        $candidate = Join-Path $buildDir $binary
        if (Test-Path -LiteralPath $candidate) { $receipt += "$binary SHA256 " + (Get-FileHash -LiteralPath $candidate).Hash }
    }
    [IO.File]::WriteAllLines((Join-Path $dir 'launch.txt'), [string[]]$receipt)
    Write-Host "$Mode ($Tag) -> $dir"
    foreach ($other in Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) {
        if (!$other.Path -or $other.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\') {
            throw 'Protected Gravemarch player is running or its path cannot be verified.'
        }
    }
    $proc = Start-Process -FilePath $exePath -WorkingDirectory $combatLane -ArgumentList $arguments -WindowStyle Normal -PassThru
    try {
        if (!$proc.WaitForExit(1800000)) { $proc.Kill(); $proc.WaitForExit(); throw "Proof timed out. See $log" }
        if ($proc.ExitCode -ne 0) { throw "Player exit $($proc.ExitCode). See $log" }
    } finally { $proc.Dispose() }
    $report = Join-Path $dir 'report.txt'
    if (!(Select-String -LiteralPath $report -Pattern '^errors: 0$' -Quiet) -or
        !(Select-String -LiteralPath $log -SimpleMatch "[AutoPilot] R38 PASS $($Flags[0])" -Quiet) -or
        (Select-String -LiteralPath $log -Pattern '^(?:[\w.]*Exception\s*[:(]|Assertion failed)' -Quiet)) {
        throw "Incomplete proof or player errors. See $log"
    }
    return $dir
}

function Assert-CombatImage([string]$Dir, [string]$Name) {
    Add-Type -AssemblyName System.Drawing
    $file = Join-Path $Dir ($Name + '.png')
    $bitmap = [Drawing.Image]::FromFile($file)
    try {
        if ($bitmap.Width -ne 1600 -or $bitmap.Height -ne 900) { throw "Expected 1600x900: $file" }
    } finally { $bitmap.Dispose() }
}
