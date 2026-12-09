# Knight forks: the -pathsaudition capture from Builds\Sandbox (stills per skill/side, sheets, fork-hand lines). Runs under MachineLock.
param([string]$Player = 'Builds\Sandbox\Gravemarch.exe')

$ErrorActionPreference = 'Stop'
if ($env:GM_MACHINE_LOCK -ne '1') {
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$PSScriptRoot\MachineLock.ps1" -Script $PSCommandPath -ScriptArgs $Player
    exit $LASTEXITCODE
}

$root = Split-Path -Parent $PSScriptRoot
$exe = (Resolve-Path -LiteralPath ([IO.Path]::Combine($root, $Player))).ProviderPath
$out = [IO.Directory]::CreateDirectory((Join-Path $root ('Logs\pathsaudition\' + (Get-Date -Format 'yyyyMMdd_HHmmss')))).FullName
$bot = [IO.Directory]::CreateDirectory((Join-Path $out 'bot')).FullName
$saves = [IO.Directory]::CreateDirectory((Join-Path $out 'save')).FullName
$arguments = @('-autotest', $bot, '-savedir', $saves, '-pathsaudition', $out,
    '-logFile', (Join-Path $out 'player.log'), '-screen-fullscreen', '0', '-screen-width', '1920', '-screen-height', '1080')
$process = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList @($arguments | ForEach-Object { '"' + $_ + '"' }) -PassThru -Wait
Write-Output "player exit $($process.ExitCode)"
Write-Output "OUT $out"
