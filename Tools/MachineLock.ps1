param([Parameter(Mandatory)][string]$Script, [string[]]$ScriptArgs = @())
# step 8 (Core A): runs a proof script while holding the machine-wide Unity/game lock, so at most one Unity and one
# Gravemarch window run across all lane copies. RunUnity.ps1 inside it sees GM_MACHINE_LOCK=1 and does not wait again.
$ErrorActionPreference = 'Stop'
$m = New-Object Threading.Mutex($false, 'Global\Gravemarch_OneUnity')
try { [void]$m.WaitOne() } catch [Threading.AbandonedMutexException] {}
try {
    while (Get-Process -Name Unity,Gravemarch -ErrorAction SilentlyContinue) { Start-Sleep -Seconds 10 }
    $env:GM_MACHINE_LOCK = '1'
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $Script @ScriptArgs
    $code = $LASTEXITCODE
} finally { $env:GM_MACHINE_LOCK = ''; $m.ReleaseMutex(); $m.Dispose() }
exit $code
