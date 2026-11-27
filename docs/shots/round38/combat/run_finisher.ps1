[CmdletBinding()]
param([string]$Exe, [ValidateSet('before','after','after2')][string]$Tag = 'before')
. (Join-Path $PSScriptRoot 'combat_runner.ps1')
$dir = Invoke-CombatPlayer $Exe $Tag 'finisher' @('-finishershots','30','-gear','ossuary_mace:3',
    '-autotestProvince','cold_harrow','-fxbladelog')
$trace = [IO.File]::ReadAllText((Join-Path $dir 'player.log'))
$ledger = @{}
foreach ($block in ([IO.File]::ReadAllText((Join-Path $dir 'swing_frames.log')) -split '(?m)(?=^FRAME )')) {
    if ($block -match '^FRAME (\S+) ') { $ledger[$Matches[1]] = $block }
}
$attempts = @{}
foreach ($move in 'light1','finisher') {
    $clip = if ($move -eq 'finisher') { 'k_atk5' } else { 'k_atk3' }
    $found = [regex]::Match($trace, "R38 captured $move attempt=(\d+) clip=$clip start=(\d+) hit=(\d+) end=(\d+) foes=([1-9]\d*)")
    if (!$found.Success) { throw "Missing enemy contact for $move. See $dir" }
    $attempt = $found.Groups[1].Value
    $start = [int]$found.Groups[2].Value
    $hit = [int]$found.Groups[3].Value
    $end = [int]$found.Groups[4].Value
    if ($hit -le $start -or $end - $hit -lt 9) { throw "Incomplete windup or recovery for $move" }
    $attempts[$move] = $attempt
    $accepted = [Text.StringBuilder]::new()
    for ($f = $start; $f -le $end; $f++) {
        $name = '{0}_{1}_{2:000}' -f $move,$attempt,($f - $start)
        Assert-CombatImage $dir $name
        $block = [string]$ledger["$name.png"]
        if ($block -notmatch "^FRAME $name\.png frame=$f " -or $block -notmatch '(?m)^  renderer=.+ block=' -or
            $block -notmatch '(?m)^    slot=\d+ .+shader=.+keywords=') {
            throw "Missing frame-matched renderer evidence for $name"
        }
        [void]$accepted.AppendLine($block)
        if ($Tag -ne 'before') {
            if ($block -notmatch 'bodyLight=True activeFxLights=0' -or $block -match 'renderer=.*block=set emission=RGBA\(0\.000, 0\.000, 0\.000,' -or
                $block -notmatch 'hero_body#.*baseMap=hero_colours#.*emissionMap=hero_colours#' -or
                $block -notmatch 'hero_clothes#.*shader=Universal Render Pipeline/Lit#.*baseMap=(\S+) emissionMap=\1 ') {
                throw "Body lighting or material restoration failed in $name"
            }
        }
    }
    if ($Tag -ne 'before' -and $move -eq 'finisher') {
        $impact = $accepted.ToString()
        if ($impact -notmatch 'groundContactTime=[0-9]' -or $impact -notmatch 'mace_ring@' -or $impact -notmatch 'mace_blow@') {
            throw 'Missing mace ground contact, ring or impact.'
        }
    }
    Write-Host $found.Value
}
if ($Tag -eq 'after2') {
    $emitters = $impact
    if ($impact -notmatch 'impact=mace_ring/crater .* live=[1-9].* overlap=True') { throw "Missing overlapping Cleave crater on the captured finisher." }
    foreach ($material in 'Mace_Crater','Spawn_Grave_Crack','Mace_Ring','Mace_Flash') {
        if ($emitters -notmatch "mat=$material shader=Gravemarch/FX/Ground receiver=4 live=[1-9]") {
            throw "No live, depth-tested $material in the impact evidence."
        }
    }
    if ($emitters -notmatch 'mat=Spawn_Grave_Dust shader=Gravemarch/FX/Sprite receiver=-1 live=[1-9]') {
        throw 'Missing airborne mace dust.'
    }
    . (Join-Path $PSScriptRoot 'finisher_pixels.ps1')
    $light = @(Get-SwingPixels $dir light1 $attempts['light1'])
    $finish = @(Get-SwingPixels $dir finisher $attempts['finisher'])
    ($light + $finish) | Export-Csv (Join-Path $dir 'swing_pixels.csv') -NoTypeInformation
    Assert-SwingPixels $light $finish
}
Write-Output $dir
