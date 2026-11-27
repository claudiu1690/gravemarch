# Round 39 Plan proof

Run the blocks in order in one Windows PowerShell session. Each invocation uses the carry copy, its own save folder and its own log. A fresh session folder preserves previous evidence.

## Build and check the map

~~~powershell
$ErrorActionPreference = 'Stop'
$copy = 'E:\Projects\Gravemarch_lanes\carry'
Set-Location -LiteralPath $copy
$session = Get-Date -Format 'yyyyMMdd_HHmmss_fff'
$proof = "docs\shots\round39\plan\$session"
$saves = "Temp\saves_r39_plan\$session"
[void][IO.Directory]::CreateDirectory((Join-Path $copy $proof))
function Assert-ProtectedPlayerClosed {
    foreach ($game in Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) {
        if (!$game.Path -or $game.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\') {
            throw 'Protected player running or its path is unknown.'
        }
    }
}
Assert-ProtectedPlayerClosed
git diff --exit-code HEAD -- Assets/Gravemarch/Core/Scripts/Carry.cs Assets/Gravemarch/Core/Scripts/BattlePlaces.cs Assets/Gravemarch/Core/Scripts/Progression.cs Assets/Gravemarch/Core/Scripts/BuildData.cs
if ($LASTEXITCODE) { throw 'Protected carry, XP budget or picks diff.' }
& .\Tools\RunUnity.ps1 -projectPath $copy -Method Gravemarch.CoreEditor.GMR39Plan.MapProof -SaveDir "$saves\map" -Log "$proof\01_map.log"
if (!(Select-String -LiteralPath "$proof\01_map.log" -SimpleMatch '[Plan] PASS 20 map rolls and disk reloads')) { throw 'Missing map proof' }
Get-Content -LiteralPath "$saves\map\earliest.tsv"
& .\Tools\RunUnity.ps1 -projectPath $copy -Method Gravemarch.WorldEditor.R37Gate.Build -SaveDir "$saves\gate" -Log "$proof\02_gate.log"
& .\Tools\RunUnity.ps1 -projectPath $copy -Method Gravemarch.CoreEditor.GMR39Plan.Player -SaveDir "$saves\build" -Log "$proof\03_build.log"
$exe = Join-Path $copy 'Builds\Player_r39_plan\Gravemarch.exe'
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Missing player' }
~~~

The map run prints the full twenty-province army and event lists before saving and after loading seed 1. It compares every seed after a disk reload, including selected risks and the eight encounter depths. The Gate call regenerates the scene and its existing round-37 builder report.

## Run the battles

Each baseline uses the same Cold Harrow field. Existing held-count and start-level options simulate the earlier provinces' gear and deal the incoming build through the ordinary picker. A separate five-battle run follows the actual map and carries one build. The controls change army and event on the test map before Attack. Risks go through the map's ChooseRisks request. Every encounter uses the stock bot to drive, fight, pick cards and settle the result.

~~~powershell
$entryLevels = @(1,13,21,28,34,40,45)
function Invoke-PlanRun([string]$tag, [int]$number, [int]$seed, [string]$province,
                        [string]$army, [int]$eventIndex, [int]$riskMask, [int]$skulls, [int]$shots,
                        [int]$consecutive = 1) {
    Assert-ProtectedPlayerClosed
    $outDir = Join-Path $copy "$proof\$tag"
    $saveDir = Join-Path $copy "$saves\$tag"
    [void][IO.Directory]::CreateDirectory($outDir)
    [void][IO.Directory]::CreateDirectory($saveDir)
    $log = Join-Path $outDir 'player.log'
    $launch = @('-autotest', ('"' + $outDir + '"'), '-battles', "$consecutive", '-plan', 'bone',
        '-seed', "$seed", '-autotestProvince', $province, '-r39plan', '-r39shots', "$shots",
        '-screen-width', '1920', '-screen-height', '1080', '-screen-fullscreen', '0',
        '-savedir', ('"' + $saveDir + '"'), '-logFile', ('"' + $log + '"'))
    if ($consecutive -eq 1) {
        $launch += @('-heldcount', "$($number-1)", '-startlevel', "$($entryLevels[$number-1])",
            '-startskulls', "$skulls", '-r39risk', "$riskMask")
        if ($army) { $launch += @('-r39army', $army) }
        if ($eventIndex -ge 0) { $launch += @('-r39event', "$eventIndex") }
    }
    $game = Start-Process -FilePath $exe -ArgumentList $launch -WorkingDirectory $copy -WindowStyle Hidden -PassThru
    if (!$game.WaitForExit(1000 * 1800 * $consecutive)) { throw "Player timeout in $tag (PID $($game.Id)). See $log." }
    if ($game.ExitCode -ne 0) { throw "Player exit $($game.ExitCode) in $tag. See $log." }
    Select-String -LiteralPath $log -Pattern '^\[Plan\] (result|kinds|iron|arena waves)' | ForEach-Object { $_.Line }
}
foreach ($seed in 1..3) {
    foreach ($n in 1..7) {
        $shots = [int]($seed -eq 1 -and $n -in @(1,6))
        Invoke-PlanRun "baseline_s$($seed)_b$n" $n $seed cold_harrow Muster 0 0 0 $shots
    }
}
Invoke-PlanRun 'carry_s1' 1 1 cold_harrow '' -1 0 0 0 5
foreach ($army in @('Flood','Rangers','Guard')) {
    Invoke-PlanRun "army_$army" 6 1 cold_harrow $army 0 0 0 1
}
foreach ($e in 1..3) { Invoke-PlanRun "event_$e" 6 1 cold_harrow Muster $e 0 0 0 }
# Vesper Abbey is an Elite Hold. A winning champion settlement pays three iron before any Reaping iron.
foreach ($mask in 0..3) { Invoke-PlanRun "risk_$mask" 7 1 vesper_abbey Muster 3 $mask 0 0 }
Invoke-PlanRun 'risk_two_and_skull' 7 1 vesper_abbey Muster 3 2 1 0
Invoke-PlanRun 'lord' 4 1 hoarfell '' -1 0 0 0
Invoke-PlanRun 'arena_pale' 6 1 hollowfane '' 2 0 0 0
Invoke-PlanRun 'arena_cinder' 7 1 cinder_seat '' 2 0 0 1
~~~

## Check the receipts

~~~powershell
$issues = [Collections.Generic.List[string]]::new()
function Check-Plan([bool]$ok, [string]$why) { if (!$ok) { $issues.Add($why) } }
$summary = foreach ($folder in Get-ChildItem -LiteralPath $proof -Directory) {
    $tag = $folder.Name
    $lines = @(Get-Content -LiteralPath (Join-Path $folder.FullName 'player.log'))
    $results = @($lines -match '^\[Plan\] result ')
    $expectCount = if ($tag -eq 'carry_s1') { 5 } else { 1 }
    Check-Plan ($results.Count -eq $expectCount) "$tag results $($results.Count)/$expectCount"
    Check-Plan (-not ($lines -match 'Exception:|^NullReferenceException|battle wall-clock timeout|^Crash!!!')) "$tag runtime error or timeout"
    foreach ($result in $results) {
        if ($result -notmatch 'b(\d+) won=(\w+) peak=(\d+) cap=(\d+) levels=(\d+) captains=(\d+) hurlers=(\d+) risks=(\d+)') { $issues.Add("$tag malformed result"); continue }
        $n=[int]$Matches[1]; $won=$Matches[2]; $peak=[int]$Matches[3]; $cap=[int]$Matches[4]
        $levels=[int]$Matches[5]; $captains=[int]$Matches[6]; $hurlers=[int]$Matches[7]
        Check-Plan ($won -eq 'True') "$tag b$n lost"
        if ($tag -like 'baseline*' -or $tag -like 'army_*') {
            $expected = if ($tag -eq 'army_Flood') {110} elseif ($tag -eq 'army_Rangers') {65} elseif ($tag -eq 'army_Guard') {75} else {@(50,70,85,100,100,100,110)[$n-1]}
            Check-Plan ($cap -eq $expected -and $peak -ge $expected-5 -and $peak -le $expected) "$tag peak $peak/$expected"
        }
        if (($tag -like 'baseline*' -or $tag -eq 'carry_s1') -and $n -le 5) {
            Check-Plan ([Math]::Abs($levels - @(12,8,7,6,6)[$n-1]) -le 1) "$tag b$n levels=$levels"
        }
        if ($tag -like 'baseline*_b1') {
            $kinds = @($lines -match '^\[Plan\] kinds ')
            Check-Plan ($captains -eq 1 -and $kinds.Count -eq 1 -and $kinds[0] -match '^\[Plan\] kinds Bone Captain=1 \| Risen Soldier=\d+$') "$tag unexpected kinds"
            foreach ($probe in @(@(90,20,4),@(200,35,5))) {
                $sample = @($lines -match "^\[Plan\] b1 t=$($probe[0]) alive=")
                Check-Plan ($sample.Count -eq 1 -and $sample[0] -match ' alive=(\d+)' -and [Math]::Abs([int]$Matches[1]-$probe[1]) -le $probe[2]) "$tag crowd at $($probe[0])"
            }
            foreach ($pair in @(@('captain',120),@('shrine',105),@('surge',240))) {
                $events = @($lines -match "^\[Plan\] event b1 kind=$($pair[0]) ")
                Check-Plan ($events.Count -eq 1 -and $events[0] -match ' t=([\d.]+)' -and [Math]::Abs([double]$Matches[1]-$pair[1]) -le 2) "$tag $($pair[0]) timing"
            }
        }
        if ($tag -like 'risk_*') {
            $want = if ($tag -eq 'risk_two_and_skull') {5} elseif ($tag -in @('risk_2','risk_3')) {4} else {2}
            Check-Plan ($captains -eq $want) "$tag captains $captains/$want"
            if ($tag -in @('risk_1','risk_3')) { Check-Plan (-not ($lines -match '^\[Plan\] event .*kind=shrine ')) "$tag shrine woke" }
        }
        if ($tag -like 'event_*') {
            $evt = [int]($tag.Substring(6))
            if ($evt -eq 1) { Check-Plan (@($lines -match '^\[Plan\] event .*kind=runners .*spawned=10 ').Count -eq 3) "$tag runner packs" }
            if ($evt -eq 2) { Check-Plan (@($lines -match '^\[Plan\] event .*kind=captain .*spawned=9 ').Count -eq 1) "$tag captain wedge" }
            if ($evt -eq 3) { Check-Plan (@($lines -match '^\[Plan\] event .*kind=shrine .*shrineActive=True').Count -eq 3) "$tag Restless Shrine" }
        }
        if ($tag -eq 'lord') { Check-Plan ([bool]($lines -match '^\[Plan\] event .*kind=lord .*spawned=1 ')) "$tag lord entrance" }
        if ($tag -like 'arena_*') {
            Check-Plan ($tag -ne 'arena_cinder' -or $hurlers -gt 0) "$tag missing Hurler"
            Check-Plan ([bool]($lines -match '^\[Plan\] arena waves 1=8 .* heavies 12=1 16=1$')) "$tag wave counts"
            $first = @($lines -match '^\[Plan\] arena first ')
            Check-Plan ($first.Count -eq 1 -and $first[0] -match ' t=([\d.]+) wave=1 ' -and [Math]::Abs([double]$Matches[1]-3) -le .2) "$tag first body"
        }
        [pscustomobject]@{Run=$tag; Battle=$n; Peak=$peak; Cap=$cap; Levels=$levels; Captains=$captains; Hurlers=$hurlers}
    }
    foreach ($line in $lines -match '^\[Plan\] event .* lead=') {
        if ($line -match ' lead=(-?[\d.]+)') { Check-Plan ([Math]::Abs([double]$Matches[1]-4) -le .20001) "$tag $line" }
    }
    foreach ($line in $lines -match '^\[Plan\] composition ') {
        if ($line -match 'maxLiveCaptains=(\d+)') { Check-Plan ([int]$Matches[1] -le 4) "$tag captain cap" }
    }
    if ($tag -like 'risk_*') {
        $riskCount = if ($tag -eq 'risk_0') {0} elseif ($tag -eq 'risk_3') {2} else {1}
        Check-Plan (@($lines -match "^\[Plan\] iron .*risks=$riskCount ").Count -eq 1) "$tag selected risks or settlement missing"
    }
    foreach ($line in $lines -match '^\[Plan\] iron ') {
        if ($line -match 'base=(\d+) bonus=(\d+) total=(\d+) risks=(\d+)') {
            $base=[int]$Matches[1]; $bonus=[int]$Matches[2]; $total=[int]$Matches[3]; $risks=[int]$Matches[4]
            Check-Plan ($bonus -eq [Math]::Floor($base*.5*$risks+.5) -and $total -eq $base+$bonus) "$tag payout $line"
            if ($tag -like 'risk_*') { Check-Plan ($base -gt 0) "$tag unexercised payout" }
        }
    }
}
$summary | Format-Table -AutoSize
$summary | Export-Csv -NoTypeInformation -LiteralPath "$proof\results.csv"
foreach ($shot in @('b1_90','b1_200','b1_300','captain_arrival','Muster_peak','Flood_peak','Rangers_peak','Guard_peak','tomb_bearer_hold','cinder_seat_hurler')) {
    Check-Plan ([bool](Get-ChildItem -LiteralPath $proof -Recurse -File -Filter "plan_$shot.png")) "Missing shot $shot"
}
$issues
if ($issues.Count) { throw "$($issues.Count) Plan checks failed. Return the affected player logs and shots." }
~~~

Each player.log contains the actual kinds table and 10 s crowd samples. Inspect the ten named PNGs at 1920×1080, including the captain during his arrival, each army around its peak and both named bodies in frame. Return the affected log if a shot is missing or the bot loses. Check these event lines alongside results.csv.

| Case | Expected observation |
|---|---|
| Muster, battle 6 | Captains at 60 and 210 s. Peak 100. |
| Flood | Only ordinary soldiers. Peak 110. Surges at 150 and 240. Its compatible Second Surge roll shares the 150 s surge. |
| Rangers | Peak 65. Four ranged bodies at 45, 150 and 255. Muster captain times. |
| Guard | Peak 75. Heavy spawn share 30% from 60 s. Captains at 60 and 180. One Tomb-bearer at 270. |
| Runner Packs | Ten actual runner spawns at each of 90, 180 and 270. |
| Captain's Guard | Nine actual spawns at the first captain and one at the second. |
| Restless Shrine | Shrine active at 105, 195 and 270. Two gifts maximum, then a flask refill for the third win. |
| Risk masks 0, 1, 2, 3 | Expected risks taken 0, 1, 1, 2. Expected captains 2, 2, 4, 4. No Shrine suppresses all three shrine wakes. Two Captains plus one skull yields five total. Compare base iron, bonus, total and both wallet readings. Half an iron rounds up once per battle. |
| Lord | One Lord with a measured four-second Herald lead at the actual entrance. |
| Arenas | First spawn at 3.0 ± 0.2 s, exactly eight in wave 1. One Tomb-bearer or Slag Golem in each of waves 12 and 16. No such body in waves 9 or 18. Cinder Hurler count above zero. |

## Map rule and twenty-seed results

The wide map's farthest non-Keep province was four roads from Home. A fresh roll drops four shortcuts in both directions, Home–Redwater, Cold Harrow–Emberford, Graven Hollow–Hollowfane and Marrowgate–Rimewatch. It moves shallow Arenas first, then Lords. Legal sites are ordered by matching faction, shortest depth, ordinary encounter before Lord, then province ID. The Keep ends a conquest, so a route cannot continue through it. Existing conquests retain their rolled roads. On a fresh eight-site fallback the existing Mirewake Hold splits the Blackfen–Rimewatch road. The extra ordinary fight leaves room for all three fallback Lords and the Arena at their required depths.

The table uses the compiled campaign methods and the authored Harrowmark anchors. Each entry gives the earliest fight number via Campaign.Attackable. Seeds vary armies and events. The packaged editor proof repeats this check on the loaded scene and after disk reload.

| Seed | Hoarfell Lord | Marrowgate Lord | Emberford Lord | Brandholt Lord | Sanguine Stair Lord | Hollowfane Arena | Pale Causeway Arena | Cinder Seat Arena |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 2 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 3 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 4 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 5 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 6 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 7 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 8 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 9 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 10 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 11 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 12 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 13 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 14 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 15 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 16 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 17 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 18 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 19 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |
| 20 | 4 | 5 | 7 | 8 | 8 | 6 | 6 | 9 |

Five Lords, three Arenas, Home and the Keep take ten Muster slots. The remaining ten are dealt in Guard, Flood, Rangers order. Guard starts at depth four or deeper. Flood excludes the Reliquary's mixed camp and the optional Reaping guard. A chosen risk or an existing skull can add its own reinforcements. March and Arena retain their native objectives. The Keep retains its Regent encounter.

## Gate, Cinder Seat and text findings

- **Redwater Gate.** The removed Banner_02 and its three attached light strokes sat at XZ (-5.8, 253.72). The captain marker is at (0, 229). A 26 m horizontal radius includes the banner at 25.39 m. The two Flag_Dark_02 standards at (±18.8, -5) stand about 235 m away. The captured finish already maps the near cloth to brown. The distant standards use an indigo finish. Re-run Gravemarch.WorldEditor.R37Gate.Build.
- **Cinder Seat.** The demon Arena table never requested its faction archer. The generated library has the CinderHurler prefab and its CH_Witch fallback. Wave 3 now requests the Hurler. The original waves 12 and 16 also contained no brute slots, so each large brute replaces two scaled rank-and-file bodies.
- **Host strings.** In this checkout the two elite labels are “Cinder Ash Witch” and “Necromancer of the Pale Court”. Opening still owns the requested “Ash Witch” rename. The authored faction values “Cinder Host” and “Marshal's Host” also occur in editor map fixtures. The live map translates them into player labels, and the debug faction control displays “Demons”. “Host encampment” names a Ford hierarchy object. The remaining hits were code symbols, capture identifiers, editor reports or comments. The runtime source and serialized Gravemarch asset search found no further displayed “Host” string.

## Validation in the lane sandbox

Roslyn compiled the player, editor runtime and editor-method assemblies against the copy's Unity response files. A separate managed run called the compiled campaign approach, assignment and attackability methods on the serialized wide-map anchors for seeds 1–20. It also checked the 20 battle rows and 192 army/event/skull/risk combinations. The protected-file diff was empty. Unity import, the on-disk JSON round trip, the renderer, combat timings, actual levels and currency, and the PNG inspection belong to the runs above.
