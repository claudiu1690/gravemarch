# Knight Paths forced on (-forks) in the real game build: 4-battle Knight bot march from Build\. Runs under MachineLock.
param([string]$Player = 'Build\Gravemarch.exe', [string]$Battles = '4')

$ErrorActionPreference = 'Stop'
if ($env:GM_MACHINE_LOCK -ne '1') {
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$PSScriptRoot\MachineLock.ps1" -Script $PSCommandPath -ScriptArgs $Player
    exit $LASTEXITCODE
}

$root = Split-Path -Parent $PSScriptRoot
$exe = (Resolve-Path -LiteralPath ([IO.Path]::Combine($root, $Player))).ProviderPath
$out = [IO.Directory]::CreateDirectory((Join-Path $root ('Logs\knightmarch_paths\' + (Get-Date -Format 'yyyyMMdd_HHmmss')))).FullName
$saves = [IO.Directory]::CreateDirectory((Join-Path $out 'save')).FullName
$forks = 'markingthrust=B;bulwark=A;gravequake=B;doomingblow=B;headsmansleap=A;bonebreaker=A'
$arguments = @('-autotest', $out, '-autopilothero', 'knight', '-seed', '7', '-forks', $forks, '-battles', $Battles, '-savedir', $saves,
    '-logFile', (Join-Path $out 'player.log'), '-screen-fullscreen', '0', '-screen-width', '1920', '-screen-height', '1080')
$process = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList @($arguments | ForEach-Object { '"' + $_ + '"' }) -PassThru -Wait
Write-Output "player exit $($process.ExitCode)"
Write-Output "OUT $out"
