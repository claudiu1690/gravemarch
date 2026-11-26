param(
    [Parameter(Mandatory=$true)]
    [ValidateSet('Build','SaveChecks','Hold','Loss','Skull1','Skull2','Lord3','Lord10','Arena','March','Regent79','Regent34','Storm79','Storm34')]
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
    Hold     = @('cold_harrow')
    Loss     = @('cold_harrow','-startlevel','13','-loseat','70')
    Skull1   = @('graven_hollow','-startskulls','1','-startlevel','28','-heldcount','3','-loseat','125')
    Skull2   = @('graven_hollow','-startskulls','2','-startlevel','63','-heldcount','10','-loseat','320')
    Lord3    = @('graven_hollow','-startlevel','28','-heldcount','3')
    Lord10   = @('graven_hollow','-startlevel','63','-heldcount','10')
    Arena    = @('rimewatch','-startlevel','40','-heldcount','5')
    March    = @('redwater','-startlevel','40','-heldcount','5')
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
$options = @('-screen-fullscreen','0','-screen-width','1600','-screen-height','900',
    '-logFile',$log,'-savedir',$save,'-autotest',$proof,'-seed','1','-battles','1','-autotestProvince') + $cases[$Case]
$started = [DateTime]::UtcNow
$process = Start-Process -FilePath $exe -WorkingDirectory $project -ArgumentList $options -WindowStyle Normal -PassThru
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "$Case player exit $($process.ExitCode); inspect $log" }
$files = @('report.txt','player.log')
if ($Case -eq 'Hold') { $files += '37_shrine_cards.png','37_shrine_hud.png','37_vault_choices.png' }
if ($Case -eq 'Loss') { $files += '09_map_after_1.png' }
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
$need = switch ($Case) {
    'Hold'     { 'shrine gift .* applied', 'expired at battle end', 'first vault .*chest slot -1', 'won True' }
    'Loss'     { 'loss: entry level 13, .*restored level 13', 'lost cold_harrow .*graven_hollow .*0->1' }
    'Skull1'   { 'skulls 1: extra .*Captain spawned' }
    'Skull2'   { 'skulls 2: extra .*Captain spawned', 'skulls 2: extra .* spawned at 315\.' }
    'Lord3'    { 'Lord held 3, expected 28', 'duel [0-9.]+ s' }
    'Lord10'   { 'Lord held 10, expected 63', 'duel [0-9.]+ s' }
    'Arena'    { 'Arena at .*held 5, level 40->45, table 5, .*won True' }
    'March'    { 'March at .*held 5, level 40->45, table 5, .*won True' }
    'Regent79' { 'Regent tier 1, held 14', 'Regent final damage .* DPS ' }
    'Regent34' { 'Regent tier 1, held 5', 'Regent (final damage|final loss|loss before the final fight)' }
    'Storm79'  { 'Regent tier 2, held 14' }
    'Storm34'  { 'Regent tier 2, held 5' }
}
foreach ($pattern in $need) {
    if (-not (Select-String -LiteralPath $log -Pattern $pattern -Quiet)) {
        throw "$Case missing expected evidence ($pattern). Inspect $log"
    }
}
