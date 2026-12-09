param([string]$Player = 'Build\Gravemarch.exe')

$ErrorActionPreference = 'Stop'
if ($env:GM_MACHINE_LOCK -ne '1') {
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$PSScriptRoot\MachineLock.ps1" -Script $PSCommandPath -ScriptArgs $Player
    exit $LASTEXITCODE
}

$root = Split-Path -Parent $PSScriptRoot
$exe = (Resolve-Path -LiteralPath ([IO.Path]::Combine($root, $Player))).ProviderPath
$now = Get-Date
$stamp = $now.ToString('yyyyMMdd_HHmmss_fff')
$date = $now.ToString('yyyy-MM-dd')
$out = Join-Path 'D:\Codex\outputs' "$date\Gravemarch\Logs\dec6_proof\$stamp"
$logRoot = [IO.Directory]::CreateDirectory((Join-Path $root 'Logs\dec6_proof')).FullName
$logLink = Join-Path $logRoot $stamp
if ((Test-Path -LiteralPath $out) -or (Test-Path -LiteralPath $logLink)) {
    throw "Dec6 proof destination already exists for $stamp."
}
[void][IO.Directory]::CreateDirectory($out)
[void](New-Item -ItemType Junction -Path $logLink -Target $out)

$temp = Join-Path $root "Temp\dec6_proof\$stamp"
if (Test-Path -LiteralPath $temp) { throw "Dec6 proof save directory already exists at $temp." }
$bot = [IO.Directory]::CreateDirectory((Join-Path $temp 'bot')).FullName
$saves = [IO.Directory]::CreateDirectory((Join-Path $temp 'save')).FullName
$log = Join-Path $out 'player.log'
$arguments = @('-autotest', $bot, '-savedir', $saves, '-dec6proof', $out,
    '-logFile', $log, '-screen-fullscreen', '0', '-screen-width', '1920', '-screen-height', '1080')
$process = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList @($arguments | ForEach-Object { '"' + $_ + '"' }) -PassThru
if (!$process.WaitForExit(1200000)) {
    try { if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() } }
    catch { if (!$process.HasExited) { throw } }
    throw "Dec6 proof timed out. See $logLink"
}

$receipt = Join-Path $out 'dec6proof.txt'
$summary = if (Test-Path -LiteralPath $receipt -PathType Leaf) { @(Get-Content -LiteralPath $receipt) }
$passed = [regex]::Match(($summary -join "`n"), '(?m)^PASS dec6proof complete with ([1-9][0-9]*) screenshots$')
$shots = @(Get-ChildItem -LiteralPath $out -Filter '*.png' -File | Where-Object Length -gt 0)
$exception = if (Test-Path -LiteralPath $log -PathType Leaf) {
    Select-String -LiteralPath $log -Pattern '^\s*(?:Unhandled Exception:\s*)?(?:[\w+]+\.)*\w*Exception\s*:' | Select-Object -First 1
}
$summary | Write-Output
if ($process.ExitCode -ne 0 -or !$passed.Success -or $summary -match '^FAIL ' -or
    $shots.Count -ne [int]$passed.Groups[1].Value -or !(Test-Path -LiteralPath $log -PathType Leaf) -or $exception) {
    if ($exception) { Write-Output $exception.Line }
    throw "Dec6 proof failed (player exit $($process.ExitCode), $($shots.Count) screenshots). See $logLink"
}
Write-Output "Dec6 proof passed. See $logLink"
