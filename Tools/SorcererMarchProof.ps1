# Play the real Sorcerer march and write one TSV row per battle plus the march total.
# Example: -Plan 'witch-hunter;bolt=A;witchmark=B;witchfall=B'
param(
    [string]$Player = 'Build\Gravemarch.exe',
    [ValidateRange(1, 14)][int]$Battles = 14,
    [ValidateRange(0, 2147483647)][int]$Seed = 7,
    [ValidatePattern('^[a-zA-Z0-9_=-]+(?:;[a-zA-Z0-9_=-]+)*$')][string]$Plan = 'random'
)

$ErrorActionPreference = 'Stop'
if ($env:GM_MACHINE_LOCK -ne '1') {
    & "$PSScriptRoot\MachineLock.ps1" -Script $PSCommandPath -NamedScriptArgs $PSBoundParameters
    exit $LASTEXITCODE
}

$root = Split-Path -Parent $PSScriptRoot
$exe = (Resolve-Path -LiteralPath ([IO.Path]::Combine($root, $Player))).ProviderPath
$stamp = Get-Date
$runName = $stamp.ToString('yyyyMMdd_HHmmss_fff')
$archive = Join-Path 'D:\Codex\outputs' ($stamp.ToString('yyyy-MM-dd') + "\Gravemarch\sorcerer-march\$runName")
$logs = [IO.Directory]::CreateDirectory((Join-Path $root 'Logs\sorcerermarch')).FullName
$out = Join-Path $logs $runName
[void][IO.Directory]::CreateDirectory($archive)
[void](New-Item -ItemType Junction -Path $out -Target $archive)
$saves = [IO.Directory]::CreateDirectory((Join-Path $archive 'save')).FullName
$log = Join-Path $archive 'player.log'
$summary = Join-Path $out 'sorcerer-march.tsv'
$arguments = @('-autotest', $out, '-autopilothero', 'sorcerer', '-sorcerermarch', '-seed', $Seed,
    '-battles', $Battles, '-plan', $Plan, '-savedir', $saves, '-logFile', $log,
    '-screen-fullscreen', '0', '-screen-width', '1920', '-screen-height', '1080')
$process = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList @($arguments | ForEach-Object { '"' + $_ + '"' }) -WindowStyle Hidden -PassThru -Wait
Write-Output "player exit $($process.ExitCode)"
Write-Output "OUT $out"
if ($process.ExitCode -ne 0) { exit $process.ExitCode }

$rows = @(Import-Csv -LiteralPath $summary -Delimiter "`t")
if ($rows.Count -lt 2 -or $rows[-1].scope -ne 'march' -or
    [int]$rows[-1].battles -ne $rows.Count - 1 -or $rows[-1].outcome -notin @('won', 'lost', 'limit_reached')) {
    throw "Incomplete Sorcerer march summary. See $log"
}
Write-Output "TSV $summary ($($rows[-1].outcome))"
exit 0
