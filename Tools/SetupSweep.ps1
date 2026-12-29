# Deeds + Setups (round A4, 18 Dec): the setup bot sweep (build plan section 6). One march per player process, at most
# -Windows (3) game windows at once, every run with its own -savedir inside the run folder (never the owner's LocalLow:
# checked by hash before and after). Each player writes setup_sweep.tsv (AutoPilotSetupSweep.cs); the script then prints
# one row per hero x setup x rule and the plan's pass checks, and writes summary.tsv beside the runs.
#
#   Dry run (after A4):  powershell -File Tools\SetupSweep.ps1 -Mode Dry
#       1 seed x all 7 setups x both heroes, 4 battles a march (life lost in battles 1-4, clear times 1-2, bones), no extra runs.
#   Full run (A9):       powershell -File Tools\SetupSweep.ps1 -Mode Full [-RuleSetups]
#       10 seeds x plain + 4 Domain setups (+ The Penitent and The Lone Hand with -RuleSetups) x both heroes, whole marches
#       (14 battles), plus the extra runs (setup's skill never upgraded; no card of the setup's Domain) on -ExtraSeeds seeds.
#   Report again:        powershell -File Tools\SetupSweep.ps1 -ReportOnly -Out Logs\setupsweep\<run>
#   Rule setups (A8):    powershell -File Tools\SetupSweep.ps1 -Mode Full -Seeds 3 -NoExtra -Only penitent,lonehand
#       3 seeds x the plain start + The Penitent + The Lone Hand x both heroes, whole marches; checks: the Penitent never
#       holds or drinks a flask and heals from kills, the Lone Hand never holds more than 3 skills (-Only always keeps plain).
#
# The player must hold the A4 code: a test player build such as Builds\Sweep\Gravemarch.exe (not Build\ or Build_previous\).
param(
    [ValidateSet('Dry', 'Full')][string]$Mode = 'Dry',
    [string]$Player = 'Builds\Sweep\Gravemarch.exe',
    [int]$Seeds = 0,
    [int]$FirstSeed = 101,
    [ValidateRange(0, 14)][int]$Battles = 0,
    [ValidateRange(1, 3)][int]$Windows = 3,
    [ValidateRange(1, 4)][double]$Speed = 2,
    [switch]$RuleSetups,
    [switch]$NoExtra,
    [int]$ExtraSeeds = 3,
    [int]$MinutesPerMarch = 0,
    [string]$Out = '',
    [switch]$ReportOnly,
    [string[]]$Only = @(),
    [ValidateSet('both', 'knight', 'sorcerer')][string]$OnlyHero = 'both',
    [string]$PlayerFlag = ''   # one extra player switch, e.g. -PlayerFlag fourwaves
)

$ErrorActionPreference = 'Stop'
# -Only a,b through powershell -File arrives as one string: split it
$Only = @($Only | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ })
if ($Only.Count -gt 0) { $PSBoundParameters['Only'] = $Only }
if (!$ReportOnly -and $env:GM_MACHINE_LOCK -ne '1') {
    & "$PSScriptRoot\MachineLock.ps1" -Script $PSCommandPath -NamedScriptArgs $PSBoundParameters
    exit $LASTEXITCODE
}
$root = Split-Path -Parent $PSScriptRoot
$inv = [Globalization.CultureInfo]::InvariantCulture

$knightSetups = @('oathsworn', 'rimebound', 'headsman', 'redmarshal', 'gravebreaker')
$sorcererSetups = @('unbound', 'wintersworn', 'witchmarked', 'tidecaller', 'bonereader')
$ruleSetupIds = @('penitent', 'lonehand')
$domainOf = @{ rimebound = 'Frost'; wintersworn = 'Frost'; headsman = 'Hex'; witchmarked = 'Hex';
    redmarshal = 'Blood'; tidecaller = 'Blood'; gravebreaker = 'Bone'; bonereader = 'Bone' }

if ($Mode -eq 'Dry') {
    if ($Seeds -le 0) { $Seeds = 1 }
    if ($Battles -le 0) { $Battles = 4 }
    if ($MinutesPerMarch -le 0) { $MinutesPerMarch = 45 }
    $RuleSetups = $true
    $NoExtra = $true
} else {
    if ($Seeds -le 0) { $Seeds = 10 }
    if ($Battles -le 0) { $Battles = 14 }
    if ($MinutesPerMarch -le 0) { $MinutesPerMarch = 150 }
}

if (!$Out) { $Out = Join-Path 'Logs\setupsweep' ((Get-Date -Format 'yyyyMMdd_HHmmss') + '_' + $Mode.ToLowerInvariant()) }
$outDir = [IO.Path]::GetFullPath([IO.Path]::Combine($root, $Out))
[void][IO.Directory]::CreateDirectory($outDir)

# ------------------------------------------------------------------ the runs
if (!$ReportOnly) {
    $exe = (Resolve-Path -LiteralPath ([IO.Path]::Combine($root, $Player))).ProviderPath
    if ($exe -match '\\Build(?:_previous)?\\Gravemarch\.exe$') { throw "Use a test player build, not $exe." }

    $jobs = New-Object System.Collections.Generic.List[object]
    foreach ($hero in @('knight', 'sorcerer')) {
        if ($OnlyHero -ne 'both' -and $OnlyHero -ne $hero) { continue }
        $list = if ($hero -eq 'knight') { $knightSetups } else { $sorcererSetups }
        if ($RuleSetups -or @($Only | Where-Object { $ruleSetupIds -contains $_ }).Count -gt 0) { $list = $list + $ruleSetupIds }
        if ($Only.Count -gt 0) {
            # A8: only the named setups, plus the hero's plain start to compare against
            $plainId = if ($hero -eq 'knight') { 'oathsworn' } else { 'unbound' }
            $list = @($list | Where-Object { $_ -eq $plainId -or $Only -contains $_ })
        }
        for ($i = 0; $i -lt $Seeds; $i++) {
            foreach ($setup in $list) { $jobs.Add([pscustomobject]@{ Hero = $hero; Setup = $setup; Rule = 'none'; Seed = $FirstSeed + $i }) }
        }
        if (!$NoExtra) {
            foreach ($rule in @('nostarterup', 'nodomain')) {
                for ($i = 0; $i -lt $ExtraSeeds; $i++) {
                    foreach ($setup in $list | Where-Object { $domainOf.ContainsKey($_) }) {
                        $jobs.Add([pscustomobject]@{ Hero = $hero; Setup = $setup; Rule = $rule; Seed = $FirstSeed + $i })
                    }
                }
            }
        }
    }
    Write-Output "$($jobs.Count) marches, $Battles battles each, $Windows windows, speed $Speed. OUT $outDir"

    $lowRoot = Join-Path $env:USERPROFILE 'AppData\LocalLow\Gravemarch'
    function OwnerSaves {
        $map = @{}
        if (Test-Path -LiteralPath $lowRoot) {
            foreach ($f in Get-ChildItem -LiteralPath $lowRoot -Recurse -File) { $map[$f.FullName] = (Get-FileHash -LiteralPath $f.FullName).Hash }
        }
        return $map
    }
    $ownerBefore = OwnerSaves

    $running = New-Object System.Collections.Generic.List[object]
    $next = 0
    while ($next -lt $jobs.Count -or $running.Count -gt 0) {
        while ($running.Count -lt $Windows -and $next -lt $jobs.Count) {
            $job = $jobs[$next]; $next++
            $name = '{0}_{1}_{2}_s{3}' -f $job.Hero, $job.Setup, $job.Rule, $job.Seed
            $run = [IO.Directory]::CreateDirectory((Join-Path $outDir $name)).FullName
            $saves = [IO.Directory]::CreateDirectory((Join-Path $run 'save')).FullName
            $arguments = @('-autotest', $run, '-seed', $job.Seed, '-battles', $Battles, '-savedir', $saves,
                '-setup', $job.Setup, '-setupsweep', '-sweepspeed', $Speed.ToString($inv),
                '-logFile', (Join-Path $run 'player.log'), '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720')
            if ($job.Hero -eq 'sorcerer') { $arguments += @('-autopilothero', 'sorcerer', '-sorcerermarch') }
            if ($PlayerFlag) { $arguments += '-' + $PlayerFlag }
            if ($job.Rule -ne 'none') { $arguments += @('-sweeprule', $job.Rule) }
            $process = Start-Process -FilePath $exe -WorkingDirectory $root -PassThru `
                -ArgumentList @($arguments | ForEach-Object { '"' + $_ + '"' })
            $running.Add([pscustomobject]@{ Process = $process; Name = $name; Started = Get-Date })
            Write-Output ("start {0} ({1}/{2})" -f $name, $next, $jobs.Count)
        }
        Start-Sleep -Seconds 10
        foreach ($r in $running.ToArray()) {
            if ($r.Process.HasExited) {
                Write-Output ("done  {0}: exit {1}, {2:0} min" -f $r.Name, $r.Process.ExitCode, ((Get-Date) - $r.Started).TotalMinutes)
                [void]$running.Remove($r)
            } elseif (((Get-Date) - $r.Started).TotalMinutes -gt $MinutesPerMarch) {
                Write-Output "TIMEOUT $($r.Name): stopped after $MinutesPerMarch min"
                Stop-Process -Id $r.Process.Id -Force
                [void]$running.Remove($r)
            }
        }
    }

    $ownerAfter = OwnerSaves
    $changed = @($ownerAfter.Keys | Where-Object { $ownerBefore[$_] -ne $ownerAfter[$_] }) + @($ownerBefore.Keys | Where-Object { !$ownerAfter.ContainsKey($_) })
    if ($changed.Count -gt 0) { Write-Output ("WARNING the owner's LocalLow files changed: " + ($changed -join ', ')) }
    else { Write-Output 'Owner LocalLow files unchanged.' }
}

# ------------------------------------------------------------------ the report
function Num($v) { return [double]::Parse([string]$v, $inv) }
$marches = @()
foreach ($file in Get-ChildItem -LiteralPath $outDir -Recurse -Filter 'setup_sweep.tsv') {
    $rows = @(Import-Csv -LiteralPath $file.FullName -Delimiter "`t")
    if ($rows.Count -eq 0) { continue }
    $last = $rows[-1]
    $early = @($rows | Where-Object { (Num $_.step) -le 4 })
    $timeSum = ($rows | ForEach-Object { Num $_.time } | Measure-Object -Sum).Sum
    $boneTime = ($rows | ForEach-Object { (Num $_.bonesAvg) * (Num $_.time) } | Measure-Object -Sum).Sum
    $swings = ($rows | ForEach-Object { Num $_.swings } | Measure-Object -Sum).Sum
    $strokes = ($rows | ForEach-Object { Num $_.strokes } | Measure-Object -Sum).Sum
    $clear = @{}
    foreach ($s in 1, 2) {
        $r = $rows | Where-Object { (Num $_.step) -eq $s -and $_.won -eq '1' } | Select-Object -First 1
        $clear[$s] = if ($r) { Num $r.time } else { $null }
    }
    $heal = @{ '0' = @(); '6' = @(); '9' = @() }
    foreach ($r in $rows) {
        $b = Num $r.bloodPoints
        $key = if ($b -ge 9) { '9' } elseif ($b -ge 6) { '6' } else { '0' }
        $heal[$key] += Num $r.weaponHealPerMin
    }
    $marches += [pscustomobject]@{
        Hero = $last.hero; Setup = $last.setup; Rule = $last.rule
        Won = ((Num $last.step) -ge 14 -and $last.won -eq '1')
        Reached = ($rows | ForEach-Object { Num $_.step } | Measure-Object -Maximum).Maximum
        Clear1 = $clear[1]; Clear2 = $clear[2]
        LifeLost14 = ($early | ForEach-Object { Num $_.lifeLost } | Measure-Object -Sum).Sum
        Flasks = ($rows | ForEach-Object { Num $_.flasks } | Measure-Object -Sum).Sum
        MainShare = ($rows | ForEach-Object { Num $_.mainShare } | Measure-Object -Average).Average
        FreezePerMin = if ($timeSum -gt 0) { 60 * ($rows | ForEach-Object { Num $_.weaponFreeze } | Measure-Object -Sum).Sum / $timeSum } else { 0 }
        TellsPerMin = ($rows | ForEach-Object { Num $_.bossTellsPerMin } | Measure-Object -Average).Average
        Heal0 = ($heal['0'] | Measure-Object -Average).Average; Heal6 = ($heal['6'] | Measure-Object -Average).Average
        Heal9 = ($heal['9'] | Measure-Object -Average).Average
        BonesAvg = if ($timeSum -gt 0) { $boneTime / $timeSum } else { 0 }
        Thinned = ($rows | ForEach-Object { Num $_.blowsThinned } | Measure-Object -Sum).Sum
        BonesSaved = ($rows | ForEach-Object { Num $_.bonesSaved } | Measure-Object -Sum).Sum
        FloorBlows = ($rows | ForEach-Object { Num $_.floorBlows } | Measure-Object -Sum).Sum
        StrokeShare = if ($swings -gt 0) { $strokes / $swings } else { 0 }
        StrokeFoes = ($rows | ForEach-Object { Num $_.strokeFoes } | Measure-Object -Sum).Sum
        StrokeDmg = ($rows | ForEach-Object { Num $_.strokeDamageShare } | Measure-Object -Average).Average
        Paths = Num $last.paths; Deeds = Num $last.deeds
        # A8 (rows from before A8 have no such columns: read as 0)
        KillHeal = if ($null -ne $last.killHealPerMin) { ($rows | ForEach-Object { Num $_.killHealPerMin } | Measure-Object -Average).Average } else { 0 }
        MaxSkills = if ($null -ne $last.skills) { ($rows | ForEach-Object { Num $_.skills } | Measure-Object -Maximum).Maximum } else { 0 }
        Slots = if ($null -ne $last.slots) { Num $last.slots } else { 0 }
        FlasksMax = if ($null -ne $last.flasksMax) { ($rows | ForEach-Object { Num $_.flasksMax } | Measure-Object -Maximum).Maximum } else { 0 }
    }
}
if ($marches.Count -eq 0) { Write-Output "No setup_sweep.tsv rows under $outDir"; exit 1 }

function Avg($items, $prop) {
    $v = @($items | ForEach-Object { $_.$prop } | Where-Object { $null -ne $_ })
    if ($v.Count -eq 0) { return $null }
    return ($v | Measure-Object -Average).Average
}
$groups = $marches | Group-Object Hero, Setup, Rule
$summary = foreach ($g in $groups) {
    $m = $g.Group
    [pscustomobject]@{
        hero = $m[0].Hero; setup = $m[0].Setup; rule = $m[0].Rule; marches = $m.Count
        winPct = [math]::Round(100 * @($m | Where-Object Won).Count / $m.Count, 1)
        reached = [math]::Round((Avg $m 'Reached'), 2)
        clear1 = Avg $m 'Clear1'; clear2 = Avg $m 'Clear2'
        lifeLost1to4 = [math]::Round((Avg $m 'LifeLost14'), 0); flasks = [math]::Round((Avg $m 'Flasks'), 2)
        mainShare = [math]::Round((Avg $m 'MainShare'), 3); freezePerMin = [math]::Round((Avg $m 'FreezePerMin'), 2)
        tellsFrozenPerMin = [math]::Round((Avg $m 'TellsPerMin'), 2)
        healPerMinBlood0 = Avg $m 'Heal0'; healPerMinBlood6 = Avg $m 'Heal6'; healPerMinBlood9 = Avg $m 'Heal9'
        bonesAvg = [math]::Round((Avg $m 'BonesAvg'), 2); blowsThinned = [math]::Round((Avg $m 'Thinned'), 1)
        bonesSaved = [math]::Round((Avg $m 'BonesSaved'), 0); floorBlows = ($m | Measure-Object FloorBlows -Sum).Sum
        strokeShare = [math]::Round((Avg $m 'StrokeShare'), 3); strokeFoes = [math]::Round((Avg $m 'StrokeFoes'), 1)
        strokeDamageShare = [math]::Round((Avg $m 'StrokeDmg'), 3)
        paths = [math]::Round((Avg $m 'Paths'), 2); deeds = [math]::Round((Avg $m 'Deeds'), 2)
        killHealPerMin = [math]::Round((Avg $m 'KillHeal'), 1)
        maxSkills = ($m | Measure-Object MaxSkills -Maximum).Maximum; slots = ($m | Measure-Object Slots -Maximum).Maximum
        flasksMax = ($m | Measure-Object FlasksMax -Maximum).Maximum
    }
}
$summary = @($summary | Sort-Object hero, rule, setup)
$summary | Export-Csv -LiteralPath (Join-Path $outDir 'summary.tsv') -Delimiter "`t" -NoTypeInformation
$summary | Format-Table hero, setup, rule, marches, winPct, reached, clear1, clear2, lifeLost1to4, flasks, mainShare, bonesAvg, strokeShare, killHealPerMin, maxSkills -AutoSize | Out-String -Width 240 | Write-Output

# ------------------------------------------------------------------ the plan's pass checks (near misses are fine)
$checks = @()
foreach ($hero in @('knight', 'sorcerer')) {
    $plainId = if ($hero -eq 'knight') { 'oathsworn' } else { 'unbound' }
    $base = @($summary | Where-Object { $_.hero -eq $hero -and $_.rule -eq 'none' })
    $plain = $base | Where-Object { $_.setup -eq $plainId } | Select-Object -First 1
    if (!$plain) { continue }
    foreach ($s in $base | Where-Object { $_.setup -ne $plainId }) {
        if ($Battles -ge 14) {
            $gap = [math]::Abs($s.winPct - $plain.winPct)
            $checks += [pscustomobject]@{ check = "$hero $($s.setup): wins within 15 points of plain"; pass = ($gap -le 15); value = "$($s.winPct)% vs $($plain.winPct)%" }
        }
        if ($domainOf[$s.setup] -eq 'Blood') {
            $checks += [pscustomobject]@{ check = "$hero $($s.setup): drinks at least half of plain's flasks"; pass = ($s.flasks -ge 0.5 * $plain.flasks); value = "$($s.flasks) vs $($plain.flasks)" }
        }
        # A8: the rule setups play by their rules for the whole march
        if ($s.setup -eq 'penitent') {
            $checks += [pscustomobject]@{ check = "$hero penitent: no flask held or drunk"; pass = ($s.flasks -eq 0 -and $s.flasksMax -eq 0); value = "drunk $($s.flasks), most held $($s.flasksMax)" }
            $checks += [pscustomobject]@{ check = "$hero penitent: kills heal"; pass = ($s.killHealPerMin -gt 0); value = "$($s.killHealPerMin) life a minute" }
        }
        if ($s.setup -eq 'lonehand') {
            $checks += [pscustomobject]@{ check = "$hero lonehand: never more than 3 skills"; pass = ($s.maxSkills -le 3 -and $s.slots -eq 3); value = "most $($s.maxSkills) of $($s.slots) slots" }
            $checks += [pscustomobject]@{ check = "$hero lonehand: main attack share above plain"; pass = ($s.mainShare -gt $plain.mainShare); value = "$($s.mainShare) vs $($plain.mainShare)" }
        }
        if ($domainOf[$s.setup] -eq 'Bone') {
            $checks += [pscustomobject]@{ check = "$hero $($s.setup): bones held 1.5 or more on average"; pass = ($s.bonesAvg -ge 1.5); value = "$($s.bonesAvg)" }
            if ($hero -eq 'knight') {
                $checks += [pscustomobject]@{ check = "knight $($s.setup): the 40% floor never reached"; pass = ($s.floorBlows -eq 0); value = "$($s.floorBlows) blows" }
            }
        }
    }
    # none best on every measure: wins, battle reached (high); clear time, life lost, flasks (low)
    foreach ($s in $base) {
        $others = @($base | Where-Object { $_ -ne $s })
        if ($others.Count -eq 0) { continue }
        $best = ($others | Where-Object { $_.winPct -ge $s.winPct -or $_.reached -ge $s.reached -or
            ($null -ne $_.clear1 -and $null -ne $s.clear1 -and $_.clear1 -le $s.clear1) -or
            $_.lifeLost1to4 -le $s.lifeLost1to4 -or $_.flasks -le $s.flasks }).Count -eq 0
        if ($best) { $checks += [pscustomobject]@{ check = "$hero $($s.setup): best on every measure"; pass = $false; value = 'dominates' } }
    }
}
if ($checks.Count -gt 0) { $checks | Format-Table -AutoSize | Out-String -Width 200 | Write-Output }
Write-Output "SUMMARY $(Join-Path $outDir 'summary.tsv')"
