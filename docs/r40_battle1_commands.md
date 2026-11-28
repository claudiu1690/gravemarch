# Round 40 BATTLE1 — placed field

Run the blocks in order in one Windows PowerShell session in the quick copy. The first screenshots and five reference fights use the staged round 39 release. The comparison uses the same original gameplay assemblies and scene data with a separate measurement assembly in the staged copy. The new player goes under `Builds\Player_r40_battle1`. Each invocation opens one visible player, waits for it to exit and writes a fresh save and log inside the lane.

## 1. Hash the baseline and take its standing shots first

```powershell
$ErrorActionPreference = 'Stop'
$lane = 'E:\Projects\Gravemarch_lanes\quick'
Set-Location -LiteralPath $lane
$tag = Get-Date -Format 'yyyyMMdd_HHmmss_fffffff'
$rel = "docs\shots\round40\battle1\run_$tag"
$root = Join-Path $lane $rel
$saveRel = "Logs\saves_r40\battle1_$tag"
$saves = Join-Path $lane $saveRel
$ownerBuild = 'E:\Projects\Gravemarch\Build'
$old = Join-Path $lane "Logs\r40_battle1_before_$tag"
$player = Join-Path $lane 'Builds\Player_r40_battle1\Gravemarch.exe'
$runner = Join-Path $lane 'Tools\RunUnity.ps1'
$seed = 4000
Add-Type -AssemblyName System.Drawing

function Assert-PlayerSafe {
    foreach ($p in @(Get-Process -Name Gravemarch -ErrorAction SilentlyContinue)) {
        if (!$p.Path -or $p.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\' -or
            $p.Path -ieq $player -or $p.Path -ieq (Join-Path $old 'Gravemarch.exe')) {
            throw "A protected player or this lane's proof player is active (PID $($p.Id))."
        }
    }
}
function Check-Image([string]$file) {
    $img = [Drawing.Image]::FromFile($file)
    try {
        if ($img.Width -ne 1920 -or $img.Height -ne 1080) { throw "Unexpected frame size in $file" }
    } finally { $img.Dispose() }
}
function Invoke-Player([string]$exe, [string]$name, [int]$runSeed, [string[]]$extra) {
    Assert-PlayerSafe
    $out = Join-Path $root $name
    $save = Join-Path $saves $name
    if ((Test-Path -LiteralPath $out) -or (Test-Path -LiteralPath $save)) { throw "Expected fresh run $name" }
    [void][IO.Directory]::CreateDirectory($out)
    [void][IO.Directory]::CreateDirectory($save)
    $log = Join-Path $out 'player.log'
    $arguments = @('-autotest',$out,'-savedir',$save,'-logFile',$log,'-seed',"$runSeed",
        '-screen-fullscreen','0','-screen-width','1920','-screen-height','1080','-camzoom','1',
        '-battles','1') + $extra
    $quoted = @($arguments | ForEach-Object { '"' + $_ + '"' })
    $p = Start-Process -FilePath $exe -ArgumentList $quoted -WorkingDirectory $lane -WindowStyle Normal -PassThru
    if (!$p.WaitForExit(1200000)) { throw "Timed out in $name. Inspect $log before relaunching." }
    if ($p.ExitCode -ne 0 -or !(Test-Path -LiteralPath $log)) { throw "Failed $name. See $log" }
    if (Select-String -LiteralPath $log -Pattern '^(NullReferenceException|InvalidOperationException|IOException|MissingReferenceException|IndexOutOfRangeException|Unhandled Exception)') { throw "Player exception in $log" }
}

Assert-PlayerSafe
if (Test-Path -LiteralPath $old) { throw "Expected fresh baseline folder $old" }
[void][IO.Directory]::CreateDirectory($root)
if (!(Test-Path -LiteralPath (Join-Path $ownerBuild 'Gravemarch.exe') -PathType Leaf)) { throw 'Round 39 release unavailable.' }
# Copy the playable files. Exclude optional developer packages and all reparse points.
& robocopy $ownerBuild $old /E /XJ /XA:L /R:1 /W:1 /XD Dev Gravemarch_BackUpThisFolder_ButDontShipItWithYourGame /NFL /NDL /NJH /NJS /NP
if ($LASTEXITCODE -ge 8) { throw 'Could not stage the unchanged round 39 player.' }
foreach ($file in @('Gravemarch.exe','UnityPlayer.dll','Gravemarch_Data\globalgamemanagers','Gravemarch_Data\Managed\Assembly-CSharp.dll')) {
    $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $ownerBuild $file)).Hash
    if ($hash -ne (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $old $file)).Hash) { throw "Baseline mismatch at $file" }
    Add-Content -LiteralPath (Join-Path $root 'baseline-sha256.txt') -Value "$hash  $file"
}
$before = Join-Path $root 'before'
Invoke-Player (Join-Path $old 'Gravemarch.exe') 'before' $seed @('-openingbot','stand','-openingproof','numbers','-openingfield','Battle_ColdHarrow',
    '-heldcount','0','-camshots',$before,'-camshotat','5,20')
$beforeProof = Join-Path $before 'opening-proof.txt'
if (!(Select-String -LiteralPath $beforeProof -Pattern "^PASS numbers seed $seed$") -or
    !(Select-String -LiteralPath $beforeProof -Pattern '^prewake .* travel 0\.0[0-9]') -or
    !(Select-String -LiteralPath $beforeProof -Pattern '^placement scene Battle_ColdHarrow .*groups 3/3')) { throw 'Invalid round 39 standing baseline.' }
foreach ($f in 'shot_05.0s.png','shot_20.0s.png') {
    Check-Image (Join-Path $before $f)
    $pose = '^' + [regex]::Escape($f) + ': scene Battle_ColdHarrow, zoom 1.00, pitch 50.0'
    if (!(Select-String -LiteralPath (Join-Path $before 'shots.txt') -Pattern $pose)) { throw "Wrong camera for $f" }
}
```

The baseline must supply `before/shot_05.0s.png`, `before/shot_20.0s.png`, the old 3/3 roster and the high-camera receipt. `$root` is the evidence folder under `docs/shots/round40/battle1` for every block below.

## 2. Run the original player and measure its encounters

```powershell
$oldExe = Join-Path $old 'Gravemarch.exe'
function Fight-Args([int]$held, [string]$province, [int]$level) {
    @('-autotestProvince',$province,'-heldcount',"$held",'-startlevel',"$level",'-autoaim','-plan','bone')
}
foreach ($i in 0..4) {
    $name = "original_$i"
    Invoke-Player $oldExe $name ($seed+$i) (Fight-Args 0 'cold_harrow' 1)
    $log = Join-Path (Join-Path $root $name) 'player.log'
    if (!(Select-String -LiteralPath $log -Pattern '\[Rules\] Hold at Cold Harrow, held 0, level 1->')) { throw "Missing original result in $log" }
}

# The shipped player does not log every target/hit. Register the portable observer in
# the lane's copy after the pristine runs. No original gameplay DLL or scene is rebuilt.
$data = Join-Path $old 'Gravemarch_Data'
$managed = Join-Path $data 'Managed'
$sdk = 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Data\DotNetSdk'
$source = Join-Path $lane 'Assets\Gravemarch\Core\Scripts\AutoPilotR40Battle1.cs'
$csc = Join-Path $sdk 'sdk\8.0.318\Roslyn\bincore\csc.dll'
$dll = Join-Path $managed 'B1Readout.dll'
if (Test-Path -LiteralPath $dll) { throw 'Expected an uninstrumented staged player.' }
$refs = @('mscorlib','netstandard','System','System.Core','Assembly-CSharp','UnityEngine','UnityEngine.CoreModule','UnityEngine.ScriptingModule') | ForEach-Object { '-reference:' + (Join-Path $managed ($_ + '.dll')) }
& (Join-Path $sdk 'dotnet.exe') $csc -nologo -nostdlib+ -target:library -define:B1_BASELINE "-out:$dll" @refs $source
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the R39 observer against the shipped assemblies.' }
$utf = New-Object System.Text.UTF8Encoding($false)
$asmFile = Join-Path $data 'ScriptingAssemblies.json'
$initFile = Join-Path $data 'RuntimeInitializeOnLoads.json'
$asm = Get-Content -Raw -LiteralPath $asmFile | ConvertFrom-Json
$init = Get-Content -Raw -LiteralPath $initFile | ConvertFrom-Json
$typeIndex = [Array]::IndexOf($asm.names,'Assembly-CSharp.dll')
if ($typeIndex -lt 0) { throw 'Missing original gameplay assembly registration.' }
$asm.names = @($asm.names) + @('B1Readout.dll')
$asm.types = @($asm.types) + @($asm.types[$typeIndex])
$init.root = @($init.root) + @([pscustomobject]@{assemblyName='B1Readout';nameSpace='Gravemarch.Core';className='B1Readout';methodName='Install';loadTypes=0;isUnityClass=$true})
[IO.File]::WriteAllText($asmFile, ($asm | ConvertTo-Json -Depth 10 -Compress), $utf)
[IO.File]::WriteAllText($initFile, ($init | ConvertTo-Json -Depth 10 -Compress), $utf)
foreach ($f in 'Gravemarch.exe','Gravemarch_Data\Managed\Assembly-CSharp.dll','Gravemarch_Data\globalgamemanagers') {
    if ((Get-FileHash -LiteralPath (Join-Path $old $f)).Hash -ne (Get-FileHash -LiteralPath (Join-Path $ownerBuild $f)).Hash) { throw "Original gameplay hash changed for $f" }
}
function Read-Fight([string]$name) {
    $log = Join-Path (Join-Path $root $name) 'player.log'
    $lines = @(Select-String -LiteralPath $log -Pattern '^\[B1\] (sample|result|observe|gap|gaps|hit|killhits|observedPlace|place|aggro|leash|home|view|viewBody|captain|start) ' | ForEach-Object Line)
    if (@($lines | Where-Object { $_ -match '^\[B1\] sample t=(30|60|120) ' }).Count -ne 3 -or
        @($lines | Where-Object { $_ -match '^\[B1\] result battle=' }).Count -ne 1) { throw "Incomplete encounter measurements for $name" }
    $lines | Set-Content -LiteralPath (Join-Path (Join-Path $root $name) 'encounter.txt') -Encoding UTF8
    $lines | Where-Object { $_ -match '^\[B1\] (sample|result|gaps) ' }
}
function Measure-Fight([string]$exe,[string]$name,[int]$runSeed,[int]$held,[string]$province,[int]$level,[string[]]$extra=@()) {
    $params = @(Fight-Args $held $province $level) + @('-b1measure','1') + $extra
    Invoke-Player $exe $name $runSeed $params
    Read-Fight $name
}
foreach ($i in 0..4) { Measure-Fight $oldExe "before_$i" ($seed+$i) 0 'cold_harrow' 1 }
Measure-Fight $oldExe 'before_b2' 4012 1 'blackfen' 13
Measure-Fight $oldExe 'before_b5' 4015 4 'hollowfane' 34
foreach ($move in 'heavy','combo','light2','finisher') {
    Invoke-Player $oldExe "before_moves_$move" $seed (@(Fight-Args 0 'cold_harrow' 1) + @('-b1measure','1','-b1moves',$move))
}
```

Round 39 has no persistent pack IDs for the director’s arrivals. The observer assigns each simultaneous placement batch its own negative ID and keeps the original positive or zero opening group IDs. `largestPull` on that build counts the largest such group to become hostile. `chasing` includes attacking, recovery, flinch and startle. Rising bodies appear in `alive`. The unopened R39 fight also records its ordinary `[Rules]` result in each `original_*` log. Both manifests modified by the observer registration are confined to the staged baseline.

## 3. Build and capture the new field

```powershell
Assert-PlayerSafe
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $runner -projectPath $lane -Method Gravemarch.CoreEditor.GMR40Battle1.Player -Log "$rel\build.log" -SaveDir "$saveRel\editor"
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $player -PathType Leaf) -or
    !(Select-String -LiteralPath (Join-Path $root 'build.log') -SimpleMatch '[GMCoreBuild] player Succeeded')) { throw 'BATTLE1 build failed.' }
```

```powershell
function Capture-Field([string]$name,[string]$mode,[string[]]$extra=@(),[int]$runSeed=$seed) {
    Invoke-Player $player $name $runSeed (@(Fight-Args 0 'cold_harrow' 1) + @('-b1proof',$mode) + $extra)
    $log = Join-Path (Join-Path $root $name) 'player.log'
    if (!(Select-String -LiteralPath $log -Pattern "^\[B1\] PASS $mode ") -or
        (Select-String -LiteralPath $log -Pattern '^\[B1\] (FAIL|no legal|incomplete foreground)')) { throw "Failed $name. Inspect $log" }
    Get-ChildItem -LiteralPath (Join-Path $root $name) -File -Filter '*.png' | ForEach-Object { Check-Image $_.FullName }
}
Capture-Field 'stand' 'stand' @('-b1film','1')
Capture-Field 'forward' 'forward'
Capture-Field 'forced' 'stand' @('-wakeat','7')
Capture-Field 'quiet_skills' 'stand' @('-startskills','spikes,lance,hoarfrost,witchmark,shards')
if (!(Select-String -LiteralPath (Join-Path $root 'quiet_skills\player.log') -Pattern '^\[B1\] quietSkills tested=20 picked=0$')) {throw 'A carried skill selected an unalerted body.'}
Capture-Field 'pair' 'pair'
Capture-Field 'captain' 'captain'
foreach ($f in 'stand\field_05.png','stand\field_15.png','stand\field_30.png','captain\herald_120.png','captain\captain_post.png','captain\captain_contact.png') { Check-Image (Join-Path $root $f) }
$walkLog = Join-Path $root 'forward\player.log'
if (@(Select-String -LiteralPath $walkLog -Pattern '^\[B1\] camera t=').Count -ne 11 -or @(Select-String -LiteralPath $walkLog -Pattern '^\[B1\] footprint t=').Count -ne 44) { throw 'Incomplete camera walk.' }
$pairAggro = @(Select-String -LiteralPath (Join-Path $root 'pair\player.log') -Pattern '^\[B1\] aggro ')
if ($pairAggro.Count -ne 1 -or $pairAggro[0].Line -notmatch 'size=2 ') { throw 'Pair film pulled another pack.' }
```

At entry expect 12 homes and 20 bodies, including the Captain and his two guards. At 0:05 the live camera must show readable head and chest pixels from at least three distinct groups, with a group ahead and figures on both sides. The standing run stays quiet through the 30-second wake, or seven seconds in the override run. The forward run records camera position, FOV, pitch, distance and all four ground corners every second through ten seconds. The Captain run waits for his announcement and then approaches his post with the normal battle camera turned toward him. Inspect the 90-second hunting PNG and the guard post alongside the films.

## 4. Compare five complete hunts and two regression battles

```powershell
foreach ($i in 0..4) {
    $name = "after_$i"
    Measure-Fight $player $name ($seed+$i) 0 'cold_harrow' 1 @('-b1proof','run')
    Check-Image (Join-Path (Join-Path $root $name) 'hunt_090.png')
    $file = Join-Path (Join-Path $root $name) 'encounter.txt'
    $lines = Get-Content -LiteralPath $file
    if (@($lines | Where-Object {$_ -match '^\[B1\] start packs=12 placed=20 idle=20 '}).Count -ne 1 -or
        @($lines | Where-Object {$_ -match '^\[B1\] view age=5 groups=(\d+) ' -and [int]$Matches[1] -ge 3 -and $_ -like '*left=True right=True front=True*'}).Count -ne 1) {throw "Bad starting field in $name"}
    foreach ($p in @($lines | Where-Object {$_ -match '^\[B1\] place .*refill=True '})) {
        if ($p -notmatch 'distance=([\d.]+) visible=False' -or [double]::Parse($Matches[1],[Globalization.CultureInfo]::InvariantCulture) -lt 25) {throw "Unsafe refill in $name. $p"}
    }
    $result = @($lines | Where-Object {$_ -match '^\[B1\] result '})[0]
    if ($result -notmatch 'alivePeak=(\d+).*largestPull=(\d+).*win=True' -or [int]$Matches[1] -gt 28 -or [int]$Matches[2] -gt 4) {throw "Unexpected hunt outcome in $name. $result"}
    if (!($lines -match '^\[B1\] gaps count=[1-9]') -or !($lines -match '^\[B1\] killhits ')) {throw "Missing fight gap or weapon evidence for $name"}
}
foreach ($i in 5..9) { Capture-Field "entry_$i" 'entry' @('-startcorner',"$($i % 3)") ($seed+$i) }
$views = foreach ($i in 0..9) {
    $name = if ($i -lt 5) {"after_$i"} else {"entry_$i"}
    $log = Join-Path (Join-Path $root $name) 'player.log'
    $view = (Select-String -LiteralPath $log -Pattern '^\[B1\] view age=5 ').Line
    if ($view -notmatch 'groups=(\d+) bodies=(\d+) left=True right=True front=True corner=(-?\d+)' -or [int]$Matches[1] -lt 3) {throw "Bad view in $name"}
    $groups = [int]$Matches[1]; $bodies = [int]$Matches[2]; $corner = [int]$Matches[3]
    $bearings = @(Select-String -LiteralPath $log -Pattern '^\[B1\] viewBody .* visible=True' | ForEach-Object {
        if ($_.Line -match 'pack=(\d+) bearing=([-\d.]+)') { "pack $($Matches[1]) $($Matches[2]) deg" }
    })
    if ($bodies -ne $bearings.Count) {throw "Missing body bearings in $name"}
    $wake = (Select-String -LiteralPath $log -Pattern '^\[B1\] wake ' | Select-Object -First 1).Line
    $pull = (Select-String -LiteralPath $log -Pattern '^\[B1\] aggro ' | Select-Object -First 1).Line
    if ($pull -notmatch 'size=(\d+) ') {throw "No first pull in $name"}
    $firstSize=[int]$Matches[1]
    if ($firstSize -gt 2 -or $wake -notmatch 'cause=(\w+) age=([\d.]+)') {throw "Unexpected first contact in $name"}
    [pscustomobject]@{run=$name;corner=$corner;groups=$groups;bodies=$bodies;bearings=$bearings -join ', ';firstPull=$firstSize;wakeCause=$Matches[1];wakeAge=$Matches[2]}
}
$views | Export-Csv -NoTypeInformation -LiteralPath (Join-Path $root 'opening_views.csv')
foreach ($key in 'groups','bodies') {
    $measure = $views | Measure-Object -Property $key -Minimum -Average
    "$key at five seconds over ten starts: min=$($measure.Minimum) mean=$($measure.Average)"
}
$firstContact = $views | Measure-Object -Property firstPull -Maximum
"Largest first contact over ten starts = $($firstContact.Maximum)"
Measure-Fight $player 'after_b2' 4012 1 'blackfen' 13
Measure-Fight $player 'after_b5' 4015 4 'hollowfane' 34
foreach ($move in 'heavy','combo','light2','finisher') {
    Invoke-Player $player "after_moves_$move" $seed (@(Fight-Args 0 'cold_harrow' 1) + @('-b1measure','1','-b1moves',$move))
}
function Fight-Result([string]$name) {
    $f = Join-Path (Join-Path $root $name) 'encounter.txt'
    $row = (Select-String -LiteralPath $f -Pattern '^\[B1\] result ').Line
    $values = [ordered]@{run=$name}
    foreach ($m in [regex]::Matches($row,'(\w+)=([^ ]+)')) { $values[$m.Groups[1].Value]=$m.Groups[2].Value }
    [pscustomobject]$values
}
$rows = @(foreach ($i in 0..4) {Fight-Result "before_$i"; Fight-Result "after_$i"})
$rows += @(foreach ($b in 'b2','b5') {Fight-Result "before_$b"; Fight-Result "after_$b"})
$rows | Export-Csv -NoTypeInformation -LiteralPath (Join-Path $root 'encounters.csv')
$rows | Format-Table run,alivePeak,chasingPeak,packChasingPeak,largestPull,nearestLater,kills,levels,win -AutoSize
$moveTables = foreach ($label in 'before','after') {
    $files = @(Get-ChildItem -LiteralPath $root -Directory | Where-Object {$_.Name -match ("^" + $label + "_(\d+|moves_.*)$")} | ForEach-Object { Join-Path $_.FullName 'player.log' })
    foreach ($line in @(Select-String -LiteralPath $files -Pattern '^\[B1\] (killhits|hit) ')) { "$label $($line.Line)" }
}
$moveTables | Set-Content -Encoding UTF8 -LiteralPath (Join-Path $root 'level_one_hits.txt')
$moveData = foreach ($line in $moveTables) {
    if ($line -match '^(\w+) \[B1\] hit level=1 id=\d+ move=(\S+) crit=(\w+) damage=(\S+) maxHp=(\S+) hp=\S+ repeatHits=(\d+)') {
        [pscustomobject]@{build=$Matches[1];move=$Matches[2];crit=$Matches[3];damage=$Matches[4];maxHp=$Matches[5];repeatHits=[int]$Matches[6]}
    }
}
$moveSummary = foreach ($g in ($moveData | Group-Object build,move,crit)) {
    $dist = $g.Group | Measure-Object -Property repeatHits -Minimum -Maximum
    $first = $g.Group[0]
    $kills = @($moveTables | Where-Object {$_ -match ('^'+$first.build+' \[B1\] killhits .* hits=1 moves='+[regex]::Escape($first.move)+'$')}).Count
    [pscustomobject]@{build=$first.build;move=$first.move;crit=$first.crit;samples=$g.Count;minRepeatHits=$dist.Minimum;maxRepeatHits=$dist.Maximum;observedOneHitKillsAllCrits=$kills}
}
$moveSummary | Export-Csv -NoTypeInformation -LiteralPath (Join-Path $root 'level_one_by_move.csv')
$regressionFailures = @()
foreach ($b in 'b2','b5') {
    $before=Fight-Result "before_$b"; $after=Fight-Result "after_$b"
    if ($before.battle -ne $after.battle -or $before.alivePeak -ne $after.alivePeak -or $before.levels -ne $after.levels) { $regressionFailures += $b; Write-Warning "$b regression differs. Compare both full logs and report the delta." }
}
```

The five full hunts and five short entries provide ten distinct opening seeds. `opening_views.csv` records body bearings, group and body counts, and the first pull and wake for each start. The five short entries walk to first contact and cycle the three authored start corners. The quiet-skills run also probes the real target selectors within one metre of each of the 20 waiting bodies.

Each measured fight writes waiting, chasing and alive at battle-clock 30, 60 and 120 seconds. `chasingPeak` covers all engaged bodies and `packChasingPeak` the largest simultaneously engaged part of one pack. Multiple independently sighted packs can fight at once. `[B1] gap` measures quiet time from clearing the last engaged pack to the next pull, excluding card-picker time. `[B1] gaps` gives the count, min, mean and max. The starting target is about 9–10 earned levels. Record the actual levels and the comparison for Blackfen and Hollowfane. An equal peak and equal earned levels are the regression pass numbers.

`level_one_hits.txt` records actual named moves, landed damage, criticals and kills on individual level-one Risen Soldiers. `killhits` is the observed sequence that killed that body. `repeatHits` is a separate estimate from its actual max HP and that one damage roll. The move runs request genuine heavy swings and light combos. The light2 and finisher trials aim the other swings away from the target. Each trial ends when the hero passes level one. Report unobserved moves as such. The stock attacks, criticals and Cleave can finish the same enemy in different combinations.

## 5. Encode the pair pull and standing film

```powershell
foreach ($film in @(@('pair',450,'one_pair_15s'),@('stand',600,'cold_harrow_standing_20s'))) {
    $folder = Join-Path (Join-Path $root $film[0]) 'frames'; $n = [int]$film[1]
    if (@(Get-ChildItem -LiteralPath $folder -File -Filter 'frame_*.jpg').Count -ne $n) {throw "Wrong frame count in $folder"}
    foreach ($i in 0..($n-1)) { if (!(Get-Item -LiteralPath (Join-Path $folder ('frame_{0:D4}.jpg' -f $i))).Length) {throw "Empty frame $i"} }
    $movie = Join-Path $root ($film[2] + '.mp4')
    & ffmpeg -nostdin -hide_banner -loglevel error -xerror -n -framerate 30 -start_number 0 -i (Join-Path $folder 'frame_%04d.jpg') -frames:v $n -an -c:v libx264 -crf 18 -preset medium -pix_fmt yuv420p -movflags +faststart $movie
    if ($LASTEXITCODE -ne 0) {throw 'ffmpeg failed'}
    $json = & ffprobe -v error -select_streams v:0 -count_frames -show_entries stream=width,height,avg_frame_rate,nb_read_frames,duration -of json $movie
    if ($LASTEXITCODE -ne 0) {throw 'ffprobe failed'}
    $v = (($json -join [Environment]::NewLine) | ConvertFrom-Json).streams[0]
    if ($v.width -ne 1920 -or $v.height -ne 1080 -or $v.avg_frame_rate -ne '30/1' -or [int]$v.nb_read_frames -ne $n -or [Math]::Abs([double]::Parse($v.duration,[Globalization.CultureInfo]::InvariantCulture) - $n/30) -gt .02) {throw "Movie verification failed for $movie"}
}
if ($regressionFailures.Count) {throw "Regression comparison failed for $($regressionFailures -join ', '). See encounters.csv."}
```

## Gameplay decisions

BattlePlan enables the field through its settings table for the first Hold. Cold Harrow uses 12 homes separated by at least 9 m. Six patrol over 6–10 m legs at 0.6× speed. The other six look around at home. Sight requires a clear chest-height ray at 8 m all round or 10 m inside a 60° forward cone. A positive hit alerts the struck pack. Partners use the original half-second startle relay. A regular pack walks home after moving 20 m from its post or losing sight for six seconds. Each survivor heals half its missing HP on reaching its own post. The Captain’s guard holds the marked Captain site and is exempt from leash. His 2:00 announcement uses the actual field direction and acknowledges an early kill.

The 30-second wake and `-wakeat` start the clock. Battle 1 has no first grave, arrival waves, surge, edge charge, summon ring or timed pull. Every ten seconds, fewer than 14 waiting bodies permits one offscreen pack within the 28-body cap. Pack size rises from 1–2 to 2–3 at 2:00 and 3–4 at 4:00. Every new member starts at least 25 m away to satisfy the stricter distance proof. `WakeField(cause)` is available for a future rule. Nothing calls it. The timer, sky, shrine, Reaping, and Cold Harrow’s six-minute vault win use the existing flow. Placed totals and actual kills exclude the vault’s scripted cleanup.

The Risen Soldier keeps its original HP and takes the original hero damage. Its placed-field award starts at 18 XP per kill. A six-minute field can offer roughly 100 bodies even if refills fire promptly. Nine and ten levels from level one cost 1,620 and 1,975 XP. The unchanged one-XP award could not supply that pacing. The actual player results determine further tuning. Other battles use their round 39 plans and openings. Carried automatic skills skip unalerted wanderers, including Grave Spikes’ directional selector and secondary projectile acquisition. A travelling bolt or delayed spike also skips offscreen waiting bodies when it resolves.

At 1920×1080 the default quiet Follow camera has 50° pitch, 40° vertical FOV and a 16 m boom. On level ground the near corners are 6.66 m behind the hero and 8.58 m either side. The far corners are 11.48 m ahead and 16.12 m either side. The old 25–35 m flanks also exceeded that footprint on Gallows Heath and Redwater Gate in Hold mode. The in-player walk records the actual terrain and follow lag.
