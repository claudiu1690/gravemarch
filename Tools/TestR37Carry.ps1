param([string]$Player = '')   # relative to the lane, e.g. Builds\Player_r37_carry\Gravemarch.exe
# Launch each stage in its own windowed player process. The build method is Gravemarch.CoreEditor.GMCoreBuild.PlayerR37CarryTest.
$ErrorActionPreference = 'Stop'
$lane = Split-Path -Parent $PSScriptRoot
$player = Join-Path $lane $(if ($Player) { $Player } else { 'Builds\Player_r37_carry_test\Gravemarch.exe' })
if (-not (Test-Path -LiteralPath $player -PathType Leaf)) { throw "Missing carry test player: $player" }
$proof = Join-Path $lane ('docs\carry_r37\runs\' + [Guid]::NewGuid().ToString('N'))
$shots = Join-Path $lane 'docs\shots\r37_carry'
$started = [DateTime]::UtcNow
foreach ($phase in 'fresh','continue','loss','slots','legacy') {
    foreach ($proc in @(Get-Process | Where-Object ProcessName -eq 'Gravemarch')) {
        if (-not $proc.Path -or $proc.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\') {
            throw "Cannot launch while this player is active: $($proc.Id) $($proc.Path)"
        }
    }
    $save = Join-Path $proof 'save'
    if ($phase -eq 'legacy') { $save = Join-Path $proof 'legacy_save' }
    $phaseShots = Join-Path $shots $phase
    New-Item -ItemType Directory -Force $save,$phaseShots | Out-Null
    if ($phase -eq 'legacy') {
        Copy-Item -LiteralPath (Join-Path $lane 'docs\carry_r37\legacy_v1.json') -Destination (Join-Path $save 'gravemarch_save.json')
    }
    $count = if ($phase -eq 'fresh') { 2 } elseif ($phase -eq 'continue') { 3 } else { 1 }
    $playerLog = Join-Path $proof ($phase + '.log')
    $argsForPhase = @('-autotest',('"' + $phaseShots + '"'),'-carrytest',$phase,'-battles',$count,
        '-savedir',('"' + $save + '"'),'-seed','1','-screen-fullscreen','0','-screen-width','1600','-screen-height','900',
        '-logFile',('"' + $playerLog + '"'))
    $p = Start-Process -FilePath $player -WorkingDirectory $lane -ArgumentList $argsForPhase -WindowStyle Normal -PassThru
    if (-not $p.WaitForExit(3600000)) { throw "Timed out waiting for $phase (PID $($p.Id))." }
    $report = Join-Path $proof ($phase + '.txt')
    if ($p.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $report) -or (Get-Content -LiteralPath $report -Tail 1) -ne 'PASS') {
        throw "Carry proof failed during $phase. See $playerLog and $report."
    }
}
foreach ($shot in 'map_no_hand','battle_2_hud','battle_2_picker','continue_map','six_slots_build_sheet') {
    $imagePath = Join-Path $shots ($shot + '.png')
    if ((Get-Item -LiteralPath $imagePath).LastWriteTimeUtc -lt $started) { throw "Stale screenshot: $imagePath" }
    $png = [IO.File]::ReadAllBytes($imagePath)
    $width = ($png[16] -shl 24) + ([int]$png[17] -shl 16) + ([int]$png[18] -shl 8) + $png[19]
    $height = ($png[20] -shl 24) + ([int]$png[21] -shl 16) + ([int]$png[22] -shl 8) + $png[23]
    if ($width -ne 1600 -or $height -ne 900) { throw "Unexpected dimensions for $shot." }
}
Write-Output "Carry proof passed. Reports: $proof"
