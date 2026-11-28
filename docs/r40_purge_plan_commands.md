# Round 40 Purge plan proof

Run the blocks in order in a fresh Windows PowerShell session. The table run works on this lane alone. The live Lord run needs the CORE Purge director and its walking bot in the same copy. Both use the same player path. If CORE arrives after the table pass, repeat the build block with the merged source before running the Lord cases.

The lane's managed checks compiled the runtime under player and editor defines and compiled the editor runner. All 44 table cases passed for each of seeds 1, 2 and 3. The 252 legacy rows matched the unchanged binary. Battle 1 kept its 2,790 XP budget, and a one-kill award had the same ceiling at zero and 900 seconds. The Reaping counted the first kill after arrival at 900 seconds and settled with the battle. The table receipts are in `docs\shots\round40\purge\plan\managed-plan-check.txt`. The player builds, live bot receipts and screenshots come from the commands below.

## Set the paths

```powershell
$ErrorActionPreference = 'Stop'
$copy = 'E:\Projects\Gravemarch_lanes\rules'
Set-Location -LiteralPath $copy
$session = Get-Date -Format 'yyyyMMdd_HHmmss_fff'
$rel = "docs\shots\round40\purge\plan\$session"
$out = Join-Path $copy $rel
$state = "Logs\r40_purge_plan\$session"
[void][IO.Directory]::CreateDirectory($out)
$baseline = Join-Path $out 'round39-plans.txt'
$exe = Join-Path $copy 'Builds\Player_r40_purge_plan\Gravemarch.exe'
function Assert-PlanPlayerClosed {
    foreach ($game in Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) {
        if (!$game.Path -or $game.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\' -or $game.Path -eq $exe) {
            throw "Player already running at $($game.Path), PID $($game.Id)"
        }
    }
}
```

## Print the unchanged round 39 release

The retained round 39 proof player's managed assembly supplies the original factory and the original crowd curve. The assembly hash pins this before-print. The seven battle numbers, three modes, four armies and three event inputs produce 252 ordered lines. Mode-ineligible modifiers still go through the factory. Each row includes the original flags, peak, five target samples and every ordered beat with its time, count, source and herald. The standalone baseline already captured in this copy is `docs\shots\round40\purge\plan\round39-plans.txt`.

```powershell
$dll = 'E:\Projects\Gravemarch\Builds\Player_r39\Gravemarch_Data\Managed\Assembly-CSharp.dll'
$hash = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash
if ($hash -ne '32C573FB25FFCC9E23DBF6873B22A5FD7F940F7BC682CC5EE7A6F1E5A9EF3843') {
    throw "Unexpected round 39 assembly $hash"
}
$asm = [Reflection.Assembly]::LoadFrom($dll)
$provinceType = $asm.GetType('Gravemarch.Core.Campaign+Province', $true)
$factory = $asm.GetType('Gravemarch.Core.BattlePlan', $true).GetMethod('For')
$rows = foreach ($n in 1..7) {
    foreach ($mode in 'March','Arena','Keep') {
        foreach ($army in 'The Muster','The Flood','The Rangers','The Guard') {
            foreach ($eventName in '','Runner Packs',"Captain's Guard") {
                $site = [Activator]::CreateInstance($provinceType)
                $site.stronghold = $mode -eq 'Keep'
                $site.battle = if ($site.stronghold) { 'Hold' } else { $mode }
                $site.kind = if ($site.stronghold) { 'Boss' } else { 'Treasure' }
                $site.army = $army
                $site.eventName = $eventName
                $p = $factory.Invoke($null, @([int]$n,$site,$null,[single]360,$null,[single]180))
                $beats = @($p.beats | ForEach-Object { "$($_.kind)@$([int]$_.at)/$($_.count)/$($_.source)/$($_.HasHerald)" }) -join ','
                $targets = @(0,30,90,200,300 | ForEach-Object { $p.TargetAlive([single]$_) }) -join ','
                @($n,$mode,$army,$eventName,$p.Army,$p.Event,$p.Peak,$p.TwoSides,$p.Camp,$p.Altar,$p.GuardChoice,$p.RiskCount,$targets,$beats) -join '|'
            }
        }
    }
}
if ($rows.Count -ne 252) { throw "Incomplete round 39 print" }
[IO.File]::WriteAllLines($baseline,[string[]]$rows)
"Round 39 rows=$($rows.Count) SHA256=$hash"
```

## Build the plan player

```powershell
Assert-PlanPlayerClosed
& .\Tools\RunUnity.ps1 -projectPath $copy -Method Gravemarch.CoreEditor.GMR40Plan.Player -SaveDir "$state\editor" -Log "$rel\build.log"
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Missing proof player $exe" }
$ok = Select-String -LiteralPath "$out\build.log" -Pattern '\[GMCoreBuild\] player Succeeded, .*0 errors, into Builds[/\\]Player_r40_purge_plan'
if (!$ok) { throw "Missing successful plan build receipt in $out\build.log" }
$ok.Line
```

## Launch the seeded table proofs

The ordinary title and hero flow creates a campaign with the requested seed. At the map the runner prints the three field tables, isolated modifiers and the rolled province plans. The staged table inputs are clones. A separate run observes a live Lord province. Each launch below waits for its own player to exit.

```powershell
function Invoke-PurgePlan([string]$case, [int]$seed) {
    Assert-PlanPlayerClosed
    $tag = "${case}_s$seed"
    $dir = Join-Path $out $tag
    $save = Join-Path $copy "$state\$tag"
    [void][IO.Directory]::CreateDirectory($dir)
    [void][IO.Directory]::CreateDirectory($save)
    $log = Join-Path $dir 'player.log'
    $launch = @('-autotest', ('"' + $dir + '"'), '-battles', '1', '-plan', 'bone', '-r40plan', $case,
        '-seed', "$seed", '-savedir', ('"' + $save + '"'), '-logFile', ('"' + $log + '"'),
        '-screen-width', '1920', '-screen-height', '1080', '-screen-fullscreen', '0')
    if ($case -eq 'lord') { $launch += @('-heldcount','3','-startlevel','28') }
    $player = Start-Process -FilePath $exe -ArgumentList $launch -WorkingDirectory $copy -WindowStyle Normal -PassThru
    if (!$player.WaitForExit(1800000)) { throw "Timeout, PID $($player.Id), see $log" }
    $lines = [IO.File]::ReadAllLines($log)
    if ($player.ExitCode -ne 0 -or ($lines -match '^\[PurgePlan\] FAIL|Exception:|^Crash!!!|battle wall-clock timeout')) {
        throw "Failed $tag, see $log"
    }
    if ($case -eq 'table') {
        if (!($lines -match "^\[PurgePlan\] TABLE PASS seed=$seed legacyRows=252$")) { throw "Missing table pass in $log" }
        $cases = @($lines -match '^\[PurgePlan\] (Battle_|army b=|event b=|riskMask=|late b=|lord b=)')
        if ($cases.Count -ne 44 -or @($cases -notmatch 'clockBeats=0$').Count) { throw "Incomplete Purge matrix in $log" }
        $new = [IO.File]::ReadAllLines((Join-Path $dir 'legacy-plans.txt'))
        $old = [IO.File]::ReadAllLines($baseline)
        if (![Linq.Enumerable]::SequenceEqual([string[]]$old,[string[]]$new)) {
            Compare-Object $old $new -SyncWindow 0
            throw "Round 39 plan diff in $tag"
        }
        $cases
        "Seed $seed passed all 44 Purge cases and the 252-row round 39 diff"
    } else {
        $sequence = @($lines -match '^\[PurgePlan\] (captain |empty |DUEL PASS )')
        if ($sequence.Count -ne 3 -or $sequence[0] -notmatch ' captain ' -or
            $sequence[1] -notmatch ' empty .*fieldLeft=0 others=0' -or $sequence[2] -notmatch ' DUEL PASS ') {
            throw "Missing captain, empty field or live Lord in $log"
        }
        foreach ($file in 'captain.png','duel.png') {
            $png = [IO.File]::ReadAllBytes((Join-Path $dir $file))
            if ($png.Length -lt 24 -or [BitConverter]::ToString($png,0,8) -ne '89-50-4E-47-0D-0A-1A-0A' -or
                [BitConverter]::ToString($png,16,8) -ne '00-00-07-80-00-00-04-38') { throw "Invalid 1920x1080 capture $tag/$file" }
        }
        $sequence
    }
}
foreach ($seed in 1..3) { Invoke-PurgePlan table $seed }
```

## Observe the Lord duel after CORE integration

```powershell
foreach ($seed in 1..3) { Invoke-PurgePlan lord $seed }
```

The bot chooses a real Lord province on each seeded map, opens its approach with the existing test helper and plays at battle 4 entry strength. The receipts require a living captain after the 75% threshold, the field counter at zero, all required pre-duel kills, zero surviving non-Lord enemies and a living Lord in duel phase 2. The empty-field receipt also checks a live Reaping tally and eight credited guard kills per shrine. The two 1920 x 1080 captures in each Lord run show the arrival and the duel.

## Expected plan values

| Battle | Roll | Standing wide / narrow | Spacing wide / narrow | Calls | Required kills, plain field |
| --- | ---: | ---: | ---: | --- | ---: |
| 1 | 80 | 80 / 24 | 13 / 11 m | 5 x 8 | 123 |
| 2 | 100 | 90 / 30 | 13 / 11 m | 5 x 10 | 153 |
| 3 | 120 | 100 / 34 | 15 / 11 m | 5 x 10 | 173 |
| 4 through 7 | 144 | 104 / 36 | 17 / 13 m | 5 x 12 | 207 |

The plain-field denominator counts the roll, one arriving captain, two incoming guards and every call. The brief estimates about 155, 180 and 215 for battles 2, 3 and 4+. Its listed bodies give 153, 173 and 207. Battle 1 matches exactly. The existing entry XP budget, ordinary kill worth, depth premium and Act III multiplier still apply. A counted kill can pay only the share of that budget unlocked by kills so far. A low-value kill keeps its ordinary award. No award fires on a clock or at field completion.

At battle 7 the Flood rolls 173 in packs of 5 to 8 soldiers. The Rangers roll 94 with two rangers per pack. The Guard rolls 108, with 32 heavy members, a placed Tomb-bearer and two incoming captains. Second Surge calls 24, 12, 24, 12 and 12. Runner Packs places three groups of ten. Captain's Guard brings eight in the incoming wedge. Restless Shrine gives three shrines with eight guards each. No Shrine overrides Restless Shrine. Two Captains adds two standing captains. One skull adds a standing captain and two skulls also add an elite pack. A plain battle 7 Lord roll is 115, with the same 75% trigger and 179 required kills including the Lord.

The chosen elite size is two through battle 6, three from battle 7 and four from battle 15. The Warden keeps the six-guard wedge on deep Gallows Heath and eight elsewhere. The Reliquary camp reaches its late stats at 40% of the roll dead. Within mixed pack sizes, the seeded roster reserves the named ranged slots first and distributes the runner and heavy shares over the whole roll.

## Fields for CORE and SIGNALS

- `BattlePlan.Roll` includes all bodies assigned before arrival, including guarded shrines, Warden and wedge, placed captains, elites, event groups and any Reliquary camp. `PackSizes` is the whole-roll size table from near to far. `PackMembers[pack][slot]` gives the campaign-seeded faction-neutral roster. Allocate named members and escorts **from** those quotas. The second line uses the balance of `Roll`. Battle 1 uses 20 singles, 18 pairs and 8 trios. Keep trios beyond the first 30 m. `Packs` carries the existing patrol, sight and leash settings with the 110 cap, a 2 s refill check and a 22 m exclusion.
- Every Purge beat starts with `at = heraldAt = -1`. A placed beat has `kind`, `station`, `count` and `guards`. One elite beat is one pack. `heavy` uses the existing faction big-brute look. `share` marks the kill threshold. `onCaptainArrival` drives Act III and the Reaping. The `afterClear` ending or Lord beat is eligible only after the arriving captain group dies and the field and second line are empty. CORE owns that check, ActIndex, the gate entrance and the existing duel director.
- Read the arriving captain beat's `count` and shared `guards`. The Guard's two captains arrive together. The lead captain owns the five calls and one escort. Read `CallSizes[0..4]`, the first at 15 m, the rest at 80%, 60%, 40% and 20% health. The existing `Raise` exits when PackRules is set. CORE's Purge summon path must enroll each called soldier and give it normal pack soldier XP. Kill XP uses `KillsToWin` and the same entry budget. Accepting the optional Reaping guard increments the denominator for each of its two elites actually spawned.
- CORE should invoke `BeginPlaces()` before enrolling groups and retain `PlacesTick(dt)` and normal kill/result hooks. FieldPlaces selects the shrine slots, excludes the Warden's middle and writes each shrine beat's `where`. Place its eight ordinary guards around that point, count them in the roll and add each enrolled spawn's **serial** to that beat's `shrineGuards`. Only the eight credited deaths unlock its gift. The existing Reliquary spawns its own camp during place setup. Include its actual bodies in the roll once. Each shrine publishes a guards-left label. The nearest uses `ShrineNeed`, `ShrineKills` and `ObjectivePoint`. CORE publishes `FieldLeft` and `CaptainCame`. Keep queued gifts and level choices ahead of field settlement.
- Compare `OpeningGroupBodies` with `Standing` and `Roll`. On narrow fields the authored standing cap can be smaller than the requested opening groups. Two shrines (16), the Warden and wedge (9), two elite pairs (4) and the existing Reliquary (9) total 38 at battle 4, against 36 standing. At battle 15, Rangers with Runner Packs, Two Captains and two skulls request 104 named bodies and escorts against a roll of 94. Both limits and the requested group total are available to CORE. These combinations need a placement decision before they can be accepted in a player.
- The contract already initializes `GameState.KindWord` to "Purge". Saves and campaign encounter IDs keep `Hold`. The production map reads `BattlePlan.MapLine`. For the SIGNALS lane's fake map and screenshot fixtures the exact Second Surge line is **The captain calls twice as many.** The existing Reaping HUD formats `ReapingTimeLeft` as a countdown. A Purge supplies zero there. Hide that time label during the Purge.
