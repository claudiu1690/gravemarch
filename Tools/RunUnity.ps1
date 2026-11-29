param(
    [string]$Method,
    [string]$Log = 'docs\unity.log',
    [string]$projectPath = '',
    [string]$SaveDir = 'Temp\saves_r37\editor',
    [switch]$PlayModeProof,
    [string]$BotDir = 'docs\shots\r37_domains\pass3\bot'
)
# round 37 (Core A, merged quick + domains): one Unity per project copy. The project defaults to this script's own
# project (Tools\..). The queue waits only for a Unity that has this same project open. Refuses while Gravemarch.exe runs
# from the main project's Build\ or Build_previous\ (or from a path it cannot read). Log and -savedir stay inside the project.
$ErrorActionPreference = 'Stop'
if (!$projectPath) { $projectPath = Split-Path -Parent $PSScriptRoot }
$project = (Resolve-Path -LiteralPath $projectPath).ProviderPath.TrimEnd('\')
function LocalPath([string]$name) {
    $full = [IO.Path]::GetFullPath([IO.Path]::Combine($project, $name))
    if (!$full.StartsWith($project + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Path outside project: $full" }
    return $full
}
$logPath = LocalPath $Log
$saves = LocalPath $SaveDir
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe'
$target = '(?i)(?:^|\s)-projectPath\s+"?' + [regex]::Escape($project) + '\\?"?(?=\s|$)'
$mutex = New-Object Threading.Mutex($false, ('Local\Gravemarch_' + $project.ToUpperInvariant().Replace('\','_').Replace(':','_')))
# step 8 (Core A, owner rule 2026-11-29): as many Unity instances as the RAM allows. Each launch waits until free RAM
# is at least 12 GB and committed memory at most 56 GB (the page file is small); a machine-wide admission mutex is held
# from that check until the new editor has run 60 s, so two launches cannot pass the check together. One game window
# at a time is Tools\MachineLock.ps1's job.
$admit = New-Object Threading.Mutex($false, 'Global\Gravemarch_UnityAdmit')
$admitted = $false
function MemoryOk {
    $os = Get-CimInstance Win32_OperatingSystem
    $freeGB = $os.FreePhysicalMemory / 1MB
    $committedGB = ($os.TotalVirtualMemorySize - $os.FreeVirtualMemory) / 1MB
    return ($freeGB -ge 12 -and $committedGB -le 56)
}
try {
    try { [void]$admit.WaitOne() } catch [Threading.AbandonedMutexException] {}
    $admitted = $true
    while (!(MemoryOk)) { Start-Sleep -Seconds 15 }
    try { [void]$mutex.WaitOne() } catch [Threading.AbandonedMutexException] {}
    while (Get-Process -Name Unity -ErrorAction SilentlyContinue) {
        $editors = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'"
        if (!($editors | Where-Object { !$_.CommandLine -or ($_.CommandLine -replace '/', '\') -match $target })) { break }
        Start-Sleep -Seconds 10
    }
    foreach ($player in Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) {
        if (!$player.Path -or $player.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\') { throw 'Protected player is running or its path cannot be verified.' }
    }
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $logPath))
    [void][IO.Directory]::CreateDirectory($saves)
    $argsUnity = @('-batchmode','-projectPath', ('"' + $project + '"'), '-logFile', ('"' + $logPath + '"'), '-savedir', ('"' + $saves + '"'))
    if ($Method) { $argsUnity += @('-executeMethod', $Method) }
    if (!$PlayModeProof) { $argsUnity += '-quit' }
    else {
        # the domains lane's Play Mode bot proof (GMDomainProof.Bot)
        $botDir = LocalPath $BotDir
        $argsUnity += @('-autotest', ('"' + $botDir + '"'), '-battles', '2', '-plan', 'bone', '-seed', '37',
            '-gear', 'ossuary_mace:3,crown_pale_warden:3,gravediggers_gauntlets:3,bonewardens_mail:2', '-screen-width', '1920', '-screen-height', '1080')
    }
    $p = Start-Process -FilePath $unity -ArgumentList $argsUnity -WorkingDirectory $project -WindowStyle Hidden -PassThru
    Start-Sleep -Seconds 60
    if ($admitted) { $admit.ReleaseMutex(); $admitted = $false }
    $p.WaitForExit()
    if ($p.ExitCode -ne 0) {
        Write-Output "Unity FAILED ($($p.ExitCode))"
        Select-String -LiteralPath $logPath -Pattern 'error CS|Exception|Error' -ErrorAction SilentlyContinue | Select-Object -First 30 | ForEach-Object { $_.Line }
        throw "Unity failed ($($p.ExitCode)). See $logPath"
    }
    if ($PlayModeProof) {
        $fires = @(Select-String -LiteralPath $logPath -Pattern '^\[Domain\]' | ForEach-Object { $_.Line })
        if (!$fires.Count) { throw 'Bot produced no Domain activation evidence.' }
        $starts = @(Select-String -LiteralPath $logPath -Pattern '^\[AutoPilot\] battle start:.*?card pool ([^,]*),')
        if ($starts.Count -ne 2) { throw 'Expected two battle-start card pools in the fresh bot log.' }
        foreach ($start in $starts) {
            foreach ($domain in $start.Matches[0].Groups[1].Value.Split('/')) {
                if ($domain -notin @('Frost','Hex','Blood','Bone')) { throw "Unexpected battle Domain: $domain" }
            }
        }
        $distinct = $fires | ForEach-Object { ($_ -split ':', 2)[0] } | Sort-Object -Unique
        Write-Output ("Combat bonuses observed: " + ($distinct -join ', '))
        [IO.File]::WriteAllLines((Join-Path (Split-Path -Parent $botDir) 'bot_bonus_log.txt'), [string[]]$fires)
    }
    Write-Output "Unity OK: $logPath"
} finally {
    $mutex.ReleaseMutex()
    $mutex.Dispose()
    if ($admitted) { $admit.ReleaseMutex() }; $admit.Dispose()
}
