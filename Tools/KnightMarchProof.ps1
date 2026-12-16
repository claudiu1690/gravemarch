# Knight Paths in the real game: bot march with the Knight from Build\ (card log shows forks opened / sides finished). Runs under MachineLock.
param(
    [string]$Player = 'Build\Gravemarch.exe',
    [string]$Battles = '9',
    [string]$Seed = '7',
    [switch]$IdleMarch,
    [switch]$IdleSafe,
    [ValidateRange(1, 4)][int]$GearTier,
    [ValidateRange(1, 4)][int]$EnemyTier
)

$ErrorActionPreference = 'Stop'
if ($env:GM_MACHINE_LOCK -ne '1') {
    & "$PSScriptRoot\MachineLock.ps1" -Script $PSCommandPath -NamedScriptArgs $PSBoundParameters
    exit $LASTEXITCODE
}

$root = Split-Path -Parent $PSScriptRoot
$exe = (Resolve-Path -LiteralPath ([IO.Path]::Combine($root, $Player))).ProviderPath
$outRoot = Join-Path $root 'Logs\knightmarch'
if ($IdleMarch) {
    # Idle march test (2026-12-09)
    $outRoot = Join-Path $root 'Logs\idlemarch'
}
$out = [IO.Directory]::CreateDirectory((Join-Path $outRoot (Get-Date -Format 'yyyyMMdd_HHmmss'))).FullName
$saves = [IO.Directory]::CreateDirectory((Join-Path $out 'save')).FullName
$arguments = @('-autotest', $out, '-autopilothero', 'knight', '-seed', $Seed, '-battles', $Battles, '-savedir', $saves,
    '-logFile', (Join-Path $out 'player.log'), '-screen-fullscreen', '0', '-screen-width', '1920', '-screen-height', '1080')
if ($IdleMarch) { $arguments += '-idlemarch' }
if ($IdleSafe) { $arguments += @('-idlesafe', '1') }
if ($PSBoundParameters.ContainsKey('GearTier')) { $arguments += @('-geartier', $GearTier) }
if ($PSBoundParameters.ContainsKey('EnemyTier')) { $arguments += @('-enemytier', $EnemyTier) }
$process = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList @($arguments | ForEach-Object { '"' + $_ + '"' }) -PassThru -Wait
Write-Output "player exit $($process.ExitCode)"
Write-Output "OUT $out"
if ($IdleMarch) { exit $process.ExitCode }
