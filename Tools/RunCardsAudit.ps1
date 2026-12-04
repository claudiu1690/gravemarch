param([string]$PlayerPath)

$ErrorActionPreference = 'Stop'
if ($env:GM_MACHINE_LOCK -ne '1') { throw 'Run this audit through Tools\MachineLock.ps1.' }

$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$player = if ($PlayerPath) { (Resolve-Path -LiteralPath $PlayerPath).ProviderPath } else {
    Join-Path $project 'Builds\Player_8A\Gravemarch.exe'
}
$save = Join-Path $project 'Logs\cards2_save'
$pauseSave = Join-Path $project 'Logs/cards2_pause'
[void][IO.Directory]::CreateDirectory($save); [void][IO.Directory]::CreateDirectory($pauseSave)

function Run-Audit([string]$flag, [string]$saveDir, [string]$logName) {
    $log = Join-Path (Join-Path $project "Logs") ("cards2_" + $logName)
    $arguments = @($flag, '-savedir', ('"' + $saveDir + '"'), '-logFile', ('"' + $log + '"'))
    # Framebuffer captures require a visible window.
    $process = Start-Process -FilePath $player -WorkingDirectory $project -ArgumentList $arguments -WindowStyle Normal -PassThru
    $process.WaitForExit()
    Write-Host "$flag exited $($process.ExitCode). Log $log"
    return $process.ExitCode
}

$uiExit = Run-Audit '-uiaudit' $save 'uiaudit.log'
$pauseExit = Run-Audit '-pauseaudit' $pauseSave 'pauseaudit.log'
if ($uiExit -ne 0) { exit $uiExit }
exit $pauseExit
