[CmdletBinding()]
param([string]$Exe, [ValidateSet('before','after','after2')][string]$Tag = 'before')
. (Join-Path $PSScriptRoot 'combat_runner.ps1')
$earnedRollback = $false
$stoodForDeath = $false
foreach ($case in 'gain','none') {
    $first = if ($case -eq 'gain') { 'redwater' } else { 'cold_harrow' }
    $run = Invoke-CombatPlayer $Exe $Tag "loss_$case" @('-letdie',$case,'-autotestProvince',$first,'-battles','2')
    $log = [IO.File]::ReadAllText((Join-Path $run 'player.log'))
    if ($log -match 'R38 standing for enemy damage' -and $log -match 'R38 battle \d+ LOST [^\r\n]*passive=True') { $stoodForDeath = $true }
    $covered = $false
    foreach ($folder in (Get-ChildItem -LiteralPath $run -Directory -Filter 'loss_*')) {
        $dir = $folder.FullName
        $summary = [IO.File]::ReadAllText((Join-Path $dir 'loss_summary.txt')).Trim()
        if ($summary -notmatch '^(\w+) entry=(\d+) peak=(\d+) after=(\d+) mapHUD=(\d+) eligible=(True|False) gains=(.*)$') {
            throw "Unreadable settlement in $dir"
        }
        $lost,$entryLevel,$peak,$restored,$hud,$eligible,$gains = $Matches[1],$Matches[2],$Matches[3],$Matches[4],$Matches[5],$Matches[6],$Matches[7]
        if ($folder.Name -notmatch '^loss_(\d+)_') { throw "Missing battle number in $dir" }
        $battle = [int]$Matches[1]
        foreach ($pattern in "\[Hero\] hero died; the last hits:", "R38 battle $battle LOST $lost, killing hit",
            "\[Rules\] lost $lost [^\r\n]+; borders ", "\[Rules\] loss: entry level $entryLevel, peak level $peak, restored level $restored") {
            if ($log -notmatch $pattern) { throw "Missing $pattern in $run" }
        }
        $added = @($gains -split ',' | Where-Object { $_ } | Sort-Object)
        $didGain = $added.Count -gt 0
        if ($didGain -ne ($eligible -eq 'True') -or $entryLevel -ne $restored -or $entryLevel -ne $hud) { throw $summary }
        if ($didGain -eq ($case -eq 'gain')) { $covered = $true }
        if ([int]$peak -gt [int]$entryLevel) { $earnedRollback = $true }
        $save = Get-Content -LiteralPath (Join-Path $dir 'settled_save.json') -Raw | ConvertFrom-Json
        $entry = Get-Content -LiteralPath (Join-Path $dir 'entry_carry.json') -Raw | ConvertFrom-Json
        $carry = Get-Content -LiteralPath (Join-Path $dir 'map_carry.json') -Raw | ConvertFrom-Json
        $checkpoint = ConvertTo-Json $entry -Depth 64 -Compress
        $skulls = @(Get-Content -LiteralPath (Join-Path $dir 'map_skulls.txt') | Where-Object { $_ } | Sort-Object)
        if ($checkpoint -cne (ConvertTo-Json $save.carry -Depth 64 -Compress) -or
            $checkpoint -cne (ConvertTo-Json $carry -Depth 64 -Compress) -or
            $lost -ne $save.pendingDefeat -or ($added -join ',') -ne (($save.defeatGains | Sort-Object) -join ',') -or
            ($skulls -join ',') -ne (($save.skulls | Sort-Object) -join ',')) { throw "Map and disk disagree in $dir" }
        $panel = [IO.File]::ReadAllText((Join-Path $dir 'defeat_panel.txt'))
        if ($panel -notmatch '(?m)^Defeat at .+\.\r?$' -or $panel -notmatch "Level back to $entryLevel\." -or
            ([regex]::Matches($panel,'gained a skull \(now [12]/2\)')).Count -ne $added.Count -or
            (!$didGain -and $panel -notmatch 'no province gained a skull\.')) { throw "Incorrect defeat report in $dir" }
        if ($Tag -eq 'after2' -and $log -notmatch "R38 defeat panel clear of map HUD $lost\b") { throw "Panel bounds unverified in $dir" }
        foreach ($id in $added) {
            if ($skulls -contains "$id|1" -and !$panel.Contains('(now 1/2): one more captain will join that battle.')) { throw $panel }
            if ($skulls -contains "$id|2" -and !$panel.Contains('(now 2/2): one more captain, and two elites at 5:15.')) { throw $panel }
        }
        foreach ($shot in 'loss_result','loss_map_open','loss_map_flash','loss_map_drop','loss_map_5s','loss_map_15s','loss_map_badges_15s',"loss_tag_$lost") {
            Assert-CombatImage $dir $shot
        }
        foreach ($skull in $skulls) {
            $id = $skull.Split('|')[0]
            if ($Tag -eq 'after2' -and $log -notmatch "R38 skull tip clear of province name $id\b") { throw "Tooltip bounds unverified for $id" }
            Assert-CombatImage $dir "loss_tag_$id"
            $classic = $log -match "R38 badge at 15s $id active=True" -and $log -match "R38 tag $id [^\r\n]*dedicatedTip=True tipOpen=True"
            $b2 = $log -match "R38 B2 skull token at 15s $id " -and $log -match "R38 B2 skull tip $id [^\r\n]*onToken=True tipOpen=True"   # r38 Core A: the B2 map
            if (!$classic -and !$b2) {
                throw "Missing persistent badge or tip for $id in $dir"
            }
        }
        $frames = Join-Path $dir 'loss_return'
        if (@(Get-ChildItem -LiteralPath $frames -Filter 'frame_*.jpg').Count -ne 45) { throw "Incomplete return in $dir" }
        $encoder = Get-Command ffmpeg.exe -ErrorAction SilentlyContinue
        if ($encoder) {
            & $encoder.Source -nostdin -v error -framerate 15 -i (Join-Path $frames 'frame_%03d.jpg') -frames:v 45 -c:v libx264 -pix_fmt yuv420p (Join-Path $dir 'loss_return.mp4')
            if ($LASTEXITCODE) { throw "Map clip failed in $dir" }
        }
        Write-Host "$summary | $dir"
    }
    if (!$covered) { throw "Missing $case case in $run" }
}
if (!$earnedRollback) { throw 'Neither campaign recorded an earned level followed by rollback.' }
if (!$stoodForDeath) { throw 'No passive bot death recorded. The captured natural defeats are retained.' }
