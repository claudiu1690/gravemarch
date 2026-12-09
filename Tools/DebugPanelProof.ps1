param([string]$Player = 'Builds\Player_debug_fix\Gravemarch.exe')

$ErrorActionPreference = 'Stop'
if ($env:GM_MACHINE_LOCK -ne '1') {
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$PSScriptRoot\MachineLock.ps1" -Script $PSCommandPath -ScriptArgs $Player
    exit $LASTEXITCODE
}

$root = Split-Path -Parent $PSScriptRoot
$exe = (Resolve-Path -LiteralPath ([IO.Path]::Combine($root, $Player))).ProviderPath
$out = [IO.Directory]::CreateDirectory((Join-Path $root ('Logs\debug_fix\' + (Get-Date -Format 'yyyyMMdd_HHmmss_fff')))).FullName
$bot = [IO.Directory]::CreateDirectory((Join-Path $out 'bot')).FullName
$saves = [IO.Directory]::CreateDirectory((Join-Path $out 'save')).FullName
$arguments = @('-autotest', $bot, '-savedir', $saves, '-debugpaneltest', $out,
    '-logFile', (Join-Path $out 'player.log'), '-screen-fullscreen', '0', '-screen-width', '1920', '-screen-height', '1080')
$process = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList @($arguments | ForEach-Object { '"' + $_ + '"' }) -PassThru -Wait
$receipt = Join-Path $out 'debugtest.txt'
$shots = @(Get-ChildItem -LiteralPath $out -Filter '*.png' -File | Where-Object Length -gt 0)
if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $receipt) -or
    !(Select-String -LiteralPath $receipt -SimpleMatch 'PASS eight proof screenshots captured' -Quiet) -or $shots.Count -ne 8) {
    throw "Debug panel proof failed (player exit $($process.ExitCode), $($shots.Count) of 8 screenshots). See $out"
}
Get-Content -LiteralPath $receipt
Write-Output "Debug panel proof passed. See $out"
