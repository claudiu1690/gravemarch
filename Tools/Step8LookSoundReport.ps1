[CmdletBinding()]
param([Parameter(Mandatory)][string]$Run)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath "$PSScriptRoot\..\docs\step8_proof\look").Path
$Run = (Resolve-Path -LiteralPath $Run).Path
if (!$Run.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Expected a local Look proof run' }
$ids = ('bolt bolt.hit bolt.burst rimesweep shatterblow shatterblow.shatter markingthrust headsmansleap headsmansleap.land rendingflurry bonebreaker gravequake gravequake.after rimestomp rimestomp.freeze doomingblow warcry glyph glyph.set glyph.go bloodray bloodray.end redtide redtide.undertow ui.hero.select ui.hero.confirm').Split(' ')
function BattleLog($name) {
    $logs = @(Get-ChildItem -LiteralPath "$Run\$name\sound" -Filter 'battle_*.log' -File)
    if ($logs.Count -ne 1) { throw "$name requires exactly one battle log" }
    Get-Content -LiteralPath $logs[0].FullName
}
function Music($lines) {
    $values = foreach ($s in $lines) {
        if ($s -notmatch '^music .* cue=music\.Battle .*playing=True .*flow=Battle ') { continue }
        if ($s -match 'source=([\d.]+) musicDb=([-\d.]+) masterDb=([-\d.]+).*hush=False sigil=False pressed=False .*clip=(\S+)') {
            $Matches[1]+' '+$Matches[2]+' '+$Matches[3]+' '+$Matches[4]
        }
    }
    $steady = $values | Group-Object | Sort-Object Count -Descending | Select-Object -First 1
    if (!$steady -or $steady.Count -lt 3) { throw 'Missing steady battle music samples' }
    $steady.Name
}
$reference = Music (BattleLog 'r39_perf')
$summary = @("Round 39 steady source gain, music dB, master dB, clip = $reference")
$rows = foreach ($heroName in 'knight','sorcerer') {
    $lines = BattleLog "sound_$heroName"
    $music = Music $lines
    $counts=@{}; $total=0
    foreach ($line in $lines) {
        if ($line -match '^([^|]+?) \| (\d+) \| (\d+) \| (\d+)$') {
            $id=$Matches[1]; $played=[int]$Matches[2]; $dropped=[int]$Matches[4]
            $counts[$id]=@($played,$dropped); $total+=$played
        }
    }
    foreach ($id in $ids) {
        if (!$counts.ContainsKey($id)) { throw "Unregistered cue $id in $heroName" }
        $played,$dropped=$counts[$id]
        [pscustomobject]@{hero=$heroName;cue=$id;requested=$played+$dropped;played=$played;dropped=$dropped}
    }
    if ($total -lt 1) { throw "Silent battle for $heroName" }
    $family = $counts['bolt'][0]+$counts['bolt.hit'][0]+$counts['bolt.burst'][0]
    $summary += "$heroName all plays $total, bolt casts $($counts['bolt'][0]), cast share $([math]::Round(100*$counts['bolt'][0]/$total,2))%, whole bolt family $family ($([math]::Round(100*$family/$total,2))%)"
    $summary += "$heroName steady music = $music"
    if ($music -ne $reference) { $summary += "FAIL $heroName battle music changed" }
}
$rows | Export-Csv -NoTypeInformation -LiteralPath "$Run\cue-events.csv"
foreach ($id in $ids | Where-Object { $_ -notlike 'ui.*' -and $_ -notin 'glyph','glyph.set' }) {
    $owned = if ($id -match '^(bolt|glyph|bloodray|redtide)') { 'sorcerer' } else { 'knight' }
    if (!(($rows | Where-Object { $_.cue -eq $id -and $_.hero -eq $owned }).played -gt 0)) {
        $summary += "REVIEW $owned $id had zero plays"
    }
}
$placements = @($rows | Where-Object { $_.hero -eq 'sorcerer' -and $_.cue -in 'glyph','glyph.set' })
if (($placements | Measure-Object played -Sum).Sum -lt 1) { $summary += 'REVIEW sorcerer glyph placement had zero plays' }
$summary | Set-Content -LiteralPath "$Run\sound-summary.txt"
$summary | ForEach-Object { Write-Host $_ }
