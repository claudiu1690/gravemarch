[CmdletBinding()]
param([string]$Exe, [ValidateSet('before','after','after2')][string]$Tag = 'before')
. (Join-Path $PSScriptRoot 'combat_runner.ps1')
$dir = Invoke-CombatPlayer $Exe $Tag 'edges' @('-edgeshots','-autotestProvince','redwater','-roadreverse','0')
$poses = [IO.File]::ReadAllText((Join-Path $dir 'edge_poses.log'))
if ($poses -notmatch '(?m)^scene=Battle_RedwaterGate ') { throw "Expected Redwater Gate. See $dir" }
$places = @('start','rear','keep')
foreach ($z in 24,94,128,164,229) { $places += "west_$z", "east_$z" }
$names = @('edge_walking_back')
foreach ($place in $places) { foreach ($view in 'close','normal','max') { $names += "edge_${place}_$view" } }
foreach ($name in $names) {
    Assert-CombatImage $dir $name
    if ($poses -notmatch "(?m)^$name .*camera=") { throw "Missing camera pose for $name" }
}
if ($Tag -ne 'before') {
    $report = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "$Tag\gate_report.txt"))
    $crest = [regex]::Match($report, 'R38 skyline: \d+ crest vertices, minimum ([\d.]+) m')
    $growth = [regex]::Match($report, 'R38 LOD0 triangles: 1852938 before, \d+ after, delta [^\r\n]+')
    if (!$crest.Success -or !$growth.Success -or $report -notmatch '17/17 ambushes reachable' -or
        $report -notmatch 'luminance: \d+ materials, 0 violations' -or
        $poses -notmatch 'painted tiles=13 min=\(-248\.0, [^,]+, -184\.0\) max=\(248\.0, [^,]+, 420\.0\)') {
        throw "After Gate geometry or report checks failed in $dir"
    }
    if ($Tag -eq 'after2' -and ($report -notmatch 'R38 seated: [1-9]\d* rocks, [1-9]\d* upright trees' -or
        $report -notmatch 'Phase 2 LOD0 triangles: 2043160, Phase 3 delta')) { throw "Missing ridge survey or triangle delta" }
    foreach ($name in $names) {
        $cam = [regex]::Match($poses, "(?m)^$name .*?camera=\(([-\d.]+), ([-\d.]+), ([-\d.]+)\)")
        if (!$cam.Success -or [double]$cam.Groups[2].Value -ge [double]$crest.Groups[1].Value) {
            throw "Camera above the surveyed skyline in $name"
        }
    }
    Write-Host $growth.Value
}
Write-Output "$($names.Count) Gate frames verified in $dir"
