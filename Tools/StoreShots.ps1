param([Parameter(Mandatory)][string]$Spec)

$ErrorActionPreference = 'Stop'
$specPath = (Resolve-Path -LiteralPath $Spec).ProviderPath
if ($env:GM_MACHINE_LOCK -ne '1') {
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$PSScriptRoot\MachineLock.ps1" -Script $PSCommandPath -ScriptArgs $specPath
    exit $LASTEXITCODE
}

$root = Split-Path -Parent $PSScriptRoot
$exe = (Resolve-Path -LiteralPath (Join-Path $root 'Builds\StoreShots\Gravemarch.exe')).ProviderPath
$now = Get-Date
$stamp = $now.ToString('yyyyMMdd_HHmmss')
$raw = Join-Path $root 'marketing\steam-store-01\raw'
$out = Join-Path $raw $stamp
$physical = Join-Path 'D:\Codex\outputs' ($now.ToString('yyyy-MM-dd') + '\Gravemarch\steam-store-01\raw\' + $stamp)
if ((Test-Path -LiteralPath $out) -or (Test-Path -LiteralPath $physical)) {
    throw "Capture output already exists for $stamp."
}
[void][IO.Directory]::CreateDirectory($raw)
[void][IO.Directory]::CreateDirectory($physical)
[void](New-Item -ItemType Junction -Path $out -Target $physical)
$saves = [IO.Directory]::CreateDirectory((Join-Path $physical 'save')).FullName
$arguments = @('-autotest', $out, '-storeshots', $specPath, '-savedir', $saves,
    '-logFile', (Join-Path $out 'player.log'), '-screen-fullscreen', '0', '-screen-width', '1920', '-screen-height', '1080')
$process = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList @($arguments | ForEach-Object { '"' + $_ + '"' }) -PassThru -Wait
Write-Output "player exit $($process.ExitCode)"
Write-Output "OUT $out"
exit $process.ExitCode
