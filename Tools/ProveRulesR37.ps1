param(
    [Parameter(Mandatory=$true)]
    [ValidateSet('Build','SaveChecks','Hold','Hold1080','QuickPlay','Loss','Skull1','Skull2','Lord3','Lord10','Arena','March','RegentBaseline','Regent79','Regent34','Storm79','Storm34')]
    [string]$Case
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
if ($project -ne 'E:\Projects\Gravemarch_lanes\rules') { throw "Wrong lane: $project" }
foreach ($player in @(Get-Process -ErrorAction Stop | Where-Object ProcessName -eq 'Gravemarch')) {
    if (-not $player.Path -or $player.Path -match '^E:\\Projects\\Gravemarch\\Build(_previous)?\\') {
        throw "Main player active or its path could not be resolved."
    }
}

if ($Case -in 'Build','SaveChecks') {
    $method = if ($Case -eq 'Build') { 'Player' } else { 'SaveChecks' }
    & (Join-Path $project 'Tools\RunUnity.ps1') -Method "Gravemarch.CoreEditor.RulesR37Build.$method" -Log "docs\r37_rules_$Case.log"
    exit $LASTEXITCODE
}

$cases = @{
    Hold     = @('cold_harrow','-giftpause')
    Hold1080 = @('cold_harrow','-giftpause')
    QuickPlay = @('cold_harrow','-quickproof')
    Loss     = @('cold_harrow','-startlevel','1','-loseat','200','-lossseq')
    Skull1   = @('graven_hollow','-startskulls','1','-startlevel','28','-heldcount','3','-loseat','125')
    Skull2   = @('graven_hollow','-startskulls','2','-startlevel','63','-heldcount','10','-loseat','320')
    Lord3    = @('graven_hollow','-startlevel','28','-heldcount','3')
    Lord10   = @('graven_hollow','-startlevel','63','-heldcount','10')
    Arena    = @('rimewatch','-startlevel','40','-heldcount','5')
    March    = @('redwater','-startlevel','40','-heldcount','5')
    RegentBaseline = @('pale_keep','-loseat','12')
    Regent79 = @('pale_keep','-startlevel','79','-heldcount','14')
    Regent34 = @('pale_keep','-startlevel','34','-heldcount','5')
    Storm79  = @('pale_keep','-startlevel','79','-heldcount','14','-enemytier','2')
    Storm34  = @('pale_keep','-startlevel','34','-heldcount','5','-enemytier','2')
}

$exe = Join-Path $project 'Builds\Player_r37_rules\Gravemarch.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Missing lane player: $exe" }
$proof = Join-Path $project "docs\shots\round37\rules\$Case"
$save = Join-Path $project "Builds\testsave_r37_rules\$Case"
[void][IO.Directory]::CreateDirectory($proof)
[void][IO.Directory]::CreateDirectory($save)
$log = Join-Path $proof 'player.log'
$width, $height = if ($Case -eq 'Hold1080') { '1920','1080' } else { '1600','900' }
$options = @('-screen-fullscreen','0','-screen-width',$width,'-screen-height',$height,
    '-logFile',$log,'-savedir',$save,'-autotest',$proof,'-seed','1','-battles','1','-autotestProvince') + $cases[$Case]
$started = [DateTime]::UtcNow
$process = Start-Process -FilePath $exe -WorkingDirectory $project -ArgumentList $options -WindowStyle Normal -PassThru
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "$Case player exit $($process.ExitCode); inspect $log" }
$files = @('report.txt','player.log')
if ($Case -in 'Hold','Hold1080') { $files += '37_shrine_cards.png','37_shrine_hud.png','37_shrine_pause.png','37_vault_choices.png' }
if ($Case -eq 'Loss') { $files += '09_map_after_1.png','37_loss_seq_1.png','37_loss_seq_2.png','37_loss_seq_3.png','37_loss_map.png' }
foreach ($name in $files) {
    $file = Get-Item -LiteralPath (Join-Path $proof $name) -ErrorAction SilentlyContinue
    if (-not $file -or $file.LastWriteTimeUtc -lt $started -or $file.Length -eq 0) {
        throw "$Case did not produce $name during this run. Inspect $log"
    }
}
Select-String -LiteralPath $log -Pattern '\[Rules\]|Exception' | ForEach-Object Line
if (Select-String -LiteralPath $log -Pattern '^\s*(?:[\w.]+Exception(?:\s*:|\s*$)|Exception:)' -Quiet) {
    throw "$Case recorded a player exception. Inspect $log"
}
if ($Case -eq 'Loss') {
    $rollback = Select-String -LiteralPath $log -Pattern '\[Rules\] loss: entry level (\d+), peak level (\d+), restored level (\d+)' | Select-Object -Last 1
    if (-not $rollback) { throw 'Missing loss rollback evidence' }
    $levels = $rollback.Matches[0].Groups
    if ([int]$levels[1].Value -ne 1 -or [int]$levels[2].Value -le [int]$levels[1].Value -or [int]$levels[3].Value -ne [int]$levels[1].Value) {
        throw "Rollback did not discard earned levels: $($rollback.Line)"
    }
}
if (Select-String -LiteralPath $log -Pattern 'battle wall-clock timeout|gift layout FAIL' -Quiet) {
    throw "$Case recorded a timeout or HUD collision. Inspect $log"
}
if ($Case -eq 'Skull2') {
    $elitePair = @(Select-String -LiteralPath $log -Pattern 'skulls 2: extra Necromancer of the Pale Court spawned at 315\.\d+s, rank 2')
    if ($elitePair.Count -ne 2) { throw "Expected two rank-2 Pale Court elites at 5:15, got $($elitePair.Count)." }
}
if ($Case -eq 'March') {
    $pressure = Select-String -LiteralPath $log -Pattern 'damage/entry ([\d.]+), lowest life ([\d.]+), flasks (\d+)' | Select-Object -Last 1
    if (-not $pressure) { throw 'Missing March damage, lowest life and flask measurements.' }
    $fields = $pressure.Matches[0].Groups
    $damageLife = [double]::Parse($fields[1].Value,[Globalization.CultureInfo]::InvariantCulture)
    $lowest = [double]::Parse($fields[2].Value,[Globalization.CultureInfo]::InvariantCulture)
    if ($damageLife -lt .20 -or $damageLife -gt .50 -or ([int]$fields[3].Value -eq 0 -and $lowest -gt .55)) {
        Write-Warning "March missed the pressure target. $($pressure.Line)"
    }
    if ($damageLife -eq 0) { throw "March again ended without damage. Inspect $log" }
}
$need = switch ($Case) {
    { $_ -in 'Hold','Hold1080' } { 'shrine gift .* applied', 'expired at battle end', 'first vault .*chest slot -1', 'won True', "gift layout PASS ${width}x${height}" }
    'Loss'     { 'lost cold_harrow .*graven_hollow .*0->1' }
    'QuickPlay' { 'Quick Play win restored campaign and gear True, save and gear files untouched True',
        'Quick Play loss restored campaign and gear True, save and gear files untouched True',
        'Voluntary return restored entry build and awarded zero skulls True' }
    'Skull1'   { 'skulls 1: extra .*Captain spawned' }
    'Skull2'   { 'skulls 2: extra .*Captain spawned', 'skulls 2: extra .* spawned at 315\.' }
    'Lord3'    { 'Lord held 3, expected 28', 'duel [0-9.]+ s' }
    'Lord10'   { 'Lord held 10, expected 63', 'duel [0-9.]+ s' }
    'Arena'    { 'Arena at .*held 5, level 40->45, table 5, .*won True' }
    'March'    { 'March at .*held 5, level 40->45, table 5, .*won True' }
    'RegentBaseline' { 'Regent tier 1, held \d+, hero \d+, hp 72000, blow 67\.20', 'Regent result loss' }
    'Regent79' { 'Regent tier 1, held 14, hero 79, hp 1900000, blow 67\.20', 'Regent result win, .*banners 3/3, duel 1 .*duel 2 .*final seconds [1-9].* DPS ' }
    'Regent34' { 'Regent tier 1, held 5, hero 34, hp 1900000, blow 67\.20', 'Regent result (win|loss), .*duel 1 .*duel 2 .*final seconds .* DPS ' }
    'Storm79'  { 'Regent tier 2, held 14, hero 79, hp 3040000, blow 87\.36', 'Regent result (win|loss), .*duel 1 .*duel 2 .*final seconds .* DPS ' }
    'Storm34'  { 'Regent tier 2, held 5, hero 34, hp 3040000, blow 87\.36', 'Regent result (win|loss), .*duel 1 .*duel 2 .*final seconds .* DPS ' }
}
foreach ($pattern in $need) {
    if (-not (Select-String -LiteralPath $log -Pattern $pattern -Quiet)) {
        throw "$Case missing expected evidence ($pattern). Inspect $log"
    }
}
