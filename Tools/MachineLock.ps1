param([Parameter(Mandatory)][string]$Script, [string[]]$ScriptArgs = @(), [hashtable]$NamedScriptArgs)
# step 8 (Core A): runs a proof script while holding the machine-wide ONE-GAME-WINDOW lock (one proof script with
# players at a time across all copies). Unity runs inside still go through RunUnity.ps1's two-Unity semaphore.
$ErrorActionPreference = 'Stop'
$m = New-Object Threading.Mutex($false, 'Global\Gravemarch_OneGame')
try { [void]$m.WaitOne() } catch [Threading.AbandonedMutexException] {}
try {
    while (Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) { Start-Sleep -Seconds 10 }
    $env:GM_MACHINE_LOCK = '1'
    if ($null -ne $NamedScriptArgs) {
        & $Script @NamedScriptArgs
    } else {
        & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $Script @ScriptArgs
    }
    $code = $LASTEXITCODE
} finally { $env:GM_MACHINE_LOCK = ''; $m.ReleaseMutex(); $m.Dispose() }
exit $code
