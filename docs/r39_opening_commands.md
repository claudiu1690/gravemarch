# Round 39 Opening

Run the following PowerShell blocks in order in one session in the quick copy. The default rerun covers hit, sight, timer, March sight/hit/forced and Pale Keep. Set `$rerunOnly = $false` in the first block for the full suite. Each launch gets a fresh output directory, save directory and log. Use Normal player windows for the captures.

## Integration and player build

Core A installed this guard in Battle.Begin between RoundsPrepare() and BeginPlaces(). The build block checks that it is present. The opening resumes BeginPlaces() and RoundsStart() at wake.

```csharp
if (OpeningPlacesPending) return;
```

```powershell
$ErrorActionPreference = 'Stop'
$rerunOnly = $true
$lane = 'E:\Projects\Gravemarch_lanes\quick'
$runner = Join-Path $lane 'Tools\RunUnity.ps1'
$exe = Join-Path $lane 'Builds\Player_r39_opening\Gravemarch.exe'
$tag = Get-Date -Format 'yyyyMMdd_HHmmss_fffffff'
$root = Join-Path $lane "docs\shots\round39\opening\run_$tag"
$saves = Join-Path $lane "Temp\saves_r39\opening_$tag"
$buildLog = "docs\shots\round39\opening\run_$tag\build.log"
function Assert-LaunchAllowed([switch]$Building) {
    foreach ($p in @(Get-Process -Name Gravemarch -ErrorAction SilentlyContinue)) {
        if (!$p.Path -or $p.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\') {
            throw 'Protected Gravemarch player is running or has an unreadable path.'
        }
        if ($Building -and $p.Path -ieq $exe) { throw 'Close the lane proof player before rebuilding it.' }
    }
}
Assert-LaunchAllowed -Building
$source = [IO.File]::ReadAllText((Join-Path $lane 'Assets\Gravemarch\Core\Scripts\Battle.cs'))
if ($source -notmatch '(?s)RoundsPrepare\(\);\s*(?://[^\r\n]*\s*)?if\s*\(OpeningPlacesPending\)\s*return;\s*(?://[^\r\n]*\s*)?BeginPlaces\(\);') {
    throw 'Apply the Battle.Begin integration line above before building.'
}
[void][IO.Directory]::CreateDirectory($root)
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $runner -projectPath $lane -Method Gravemarch.CoreEditor.GMR39Opening.Player -Log $buildLog -SaveDir "Temp\saves_r39\opening_$tag\editor"
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Opening build failed.' }
if (!(Select-String -LiteralPath (Join-Path $lane $buildLog) -SimpleMatch '[GMCoreBuild] player Succeeded')) { throw 'Missing successful build record.' }
```

## Player runner

The player arguments are assembled below. The output directory is also the value of -autotest. The fresh save and explicit working directory keep each launch inside the copy. Leave graphics enabled for the stills and films.

```powershell
function Invoke-Opening([string]$name, [string]$proof, [int]$seed, [string[]]$extra = @()) {
    Assert-LaunchAllowed
    $out = Join-Path $root $name
    $save = Join-Path $saves $name
    if (Test-Path -LiteralPath $out) { throw "Proof directory already exists: $out" }
    [void][IO.Directory]::CreateDirectory($out)
    [void][IO.Directory]::CreateDirectory($save)
    $log = Join-Path $out 'player.log'
    $arguments = @('-autotest',$out,'-openingproof',$proof,'-seed',"$seed",'-savedir',$save,'-logFile',$log,
        '-screen-fullscreen','0','-screen-width','1920','-screen-height','1080','-battles','1','-plan','bone') + $extra
    if ($proof -in @('hit','sight','timer','march','marchhit','marchforced','keep')) { $arguments += '-thirdperson' }
    $quoted = @($arguments | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } })
    $p = Start-Process -FilePath $exe -WorkingDirectory $lane -ArgumentList $quoted -WindowStyle Normal -PassThru
    if (!$p.WaitForExit(1800000)) { throw "Proof timed out; inspect $log before relaunching." }
    $report = Join-Path $out 'opening-proof.txt'
    if ($p.ExitCode -ne 0 -or !(Test-Path -LiteralPath $report)) { throw "Incomplete $name. See $log" }
    if (!(Select-String -LiteralPath $report -Pattern "^PASS $proof seed $seed$") -or
        (Select-String -LiteralPath $report -Pattern '^FAIL ') -or
        (Select-String -LiteralPath $log -Pattern '^(NullReferenceException|MissingReferenceException|Unhandled Exception|IndexOutOfRangeException|ArgumentOutOfRangeException)')) { throw "Failed $name. See $log" }
    Get-Content -LiteralPath $report
}
```

## Numbers, timings and regressions

The numbers loop runs ten fresh seeds **on each field**, cycling the three authored corner indices where available. Redwater Gate uses its actual scene with the Hold override. The extra Lord run checks the demon roster. The sight and timer runs also record the two films. The hit run uses a nonlethal hit through Enemy.Hurt on a chain inside one ordinary group's six-metre home radius. Its two links measure 5.7 m each and its endpoints are 11.4 m apart. This isolates the two alarm delays from independent sightings. The other trio continues its normal wandering.

```powershell
if (!$rerunOnly) {
    foreach ($field in @('ColdHarrow','GallowsHeath','RedwaterGate')) {
        foreach ($i in 0..9) {
            Invoke-Opening ("numbers_{0}_{1:D2}" -f $field,$i) numbers (3900+$i) @('-openingfield',"Battle_$field",'-startcorner',"$($i % 3)",'-openingbot','stand')
        }
    }
    Invoke-Opening lord_demons numbers 3920 @('-openingfaction','Cinder Host','-endkind','Lord','-openingbot','stand')
    Invoke-Opening forced forced 3921 @('-openingbot','stand','-wakeat','7')
}
Invoke-Opening hit hit 3922 @('-openingbot','stand')
Invoke-Opening sight sight 3923
Invoke-Opening timer timer 3924 @('-openingbot','stand')
Invoke-Opening march march 3925 @('-openingfield','Battle_Cinderwick')
Invoke-Opening marchhit marchhit 3926 @('-openingfield','Battle_Cinderwick','-openingbot','stand')
Invoke-Opening march_forced marchforced 3928 @('-openingfield','Battle_Cinderwick','-wakeat','7')
Invoke-Opening keep keep 3927 @('-openingfield','Battle_PaleKeep')
if (!$rerunOnly) {
    Invoke-Opening finish finish 3930 @('-autotestProvince','cold_harrow','-heldcount','0','-endkind','Hold')
    Invoke-Opening picks picks 3931 @('-autotestProvince','cold_harrow','-heldcount','0','-endkind','Treasure')
}
```

| Proof | Required evidence in player.log and opening-proof.txt |
|---|---|
| 30 Hold starts | Six live wanderers in groups of 3/3 at entry. Every body is on walkable ground at 25–35 m. Group spots are at least 20 m apart on different sides. Maximum other live enemies, damage and battle clock before wake are all zero. |
| Lord / demons | Six thralls and the same placement checks. First rift within 1 s of wake. |
| Stand and force | The standing bot travels less than 0.15 m horizontally. The log contains “[Opening] woke by timer at 30.0” within ±0.2 s. The forced run wakes at 7.0 ±0.2 s. |
| Seek and hit | “[Opening] woke by sight at …” before 30 s and “[Opening] woke by hit at …”. Each [Opening] chase line measures 0.50 ±0.05 s. Each soldier emits Startled once. Both hit-fixture alarm links take 0.50 ±0.05 s. Independent leftover deadlines are 1.5–3 s after wake, allowing one frame for sampling. First grave within 1 s. |
| March | Eight road bodies in two groups. Prior pursuers zero. The first sight or hit and pursuit wake agree within 0.2 s. Each triggered group produces three measured alarm links within 10 m, each taking 0.500–0.550 s at 30 fps (1 ms log rounding). Expect six links on approach and three each for a stationary hit or forced wake. |
| Pale Keep | At 0:05 there are three banners and zero banner-bearers. Exactly one bearer arrives at 0:30. Zero opening startles. |
| Hold victory | Fresh battle 1 with the plain Hold ending. The victory banner is observed at wake + 360 ±1 s and the finished result carries a battle clock of 360 ±1 s. |
| Battle 1 picks | Fresh Cold Harrow campaign battle through the vault reward. The run wins and the result level minus entry level is 11–13, with Progression.Picks(0) equal to 12. |

The [Opening] records in player.log include source body, group, animation side, entry offset, observed chase time and grave or rift rise style. The alarm proof lists the source and destination serials, send time and receipt time. Evidence times use seconds of unpaused play.

## Stills and two 40-second films

At 0:05 the field overview must show six wanderers and the hero. The relay uses the same three actors at each half-second interval, and the March stills follow the first four road soldiers. The post-wake field includes the hero and an active enemy. The Keep includes the hero and the Regent. The proof temporarily protects the Keep observer from damage through the scheduled first bearer. The previous unprotected observer took a lethal skeleton hit at 14.03 s. The loss was recorded at 16.233 s.

Each still uses the live third-person lens and pitch. The capture searches around the subjects and backs up and rises to find a view. It checks each posed body against the middle 80%, casts rays to head and chest, then checks which pixels actually belong to that body. The required visible height is 6% for the pause and startle portraits and 3% elsewhere. Only an accepted pose produces a PNG. The proof log records each actor, state, clip, screen bounds and visible height alongside the camera position, pitch, yaw and FOV. Review all ten PNGs after the automated checks. The two 40-second films use the normal player view and HUD.

```powershell
Add-Type -AssemblyName System.Drawing
$stills = @('sight\field_005','sight\wander_pause','sight\startle','sight\field_wake_plus_5',
    'hit\alarm_0','hit\alarm_1','hit\alarm_2','march\march_idle','march\march_waking','keep\keep_005')
$subjects = @{field_005=7; wander_pause=1; startle=1; field_wake_plus_5=2; alarm_0=3; alarm_1=3; alarm_2=3; march_idle=4; march_waking=4; keep_005=2}
$culture = [Globalization.CultureInfo]::InvariantCulture
foreach ($stem in $stills) {
    $file = Join-Path $root ($stem + '.png')
    $img = [Drawing.Image]::FromFile($file)
    try { if ($img.Width -ne 1920 -or $img.Height -ne 1080) { throw "Wrong size: $file" } } finally { $img.Dispose() }
    $label = Split-Path -Leaf $stem
    $lines = @(Get-Content -LiteralPath (Join-Path (Split-Path -Parent $file) 'opening-proof.txt'))
    $rows = @($lines | Where-Object { $_ -like "visible $label *" })
    if ($rows.Count -ne $subjects[$label] -or @($lines | Where-Object { $_ -like "shot $label age * eye * pitch * FOV *" }).Count -ne 1) { throw "Missing visibility or pose evidence: $stem" }
    $seen = @{}
    $minimum = if ($label -in 'wander_pause','startle') { .06 } else { .03 }
    foreach ($row in $rows) {
        if ($row -notmatch '^visible \S+ (\S+) \S+ box ([\d.]+) ([\d.]+) ([\d.]+) ([\d.]+) visibleHeight ([\d.]+) head clear chest clear clip ') { throw $row }
        $id = $Matches[1]
        $x0 = [double]::Parse($Matches[2],$culture); $y0 = [double]::Parse($Matches[3],$culture)
        $x1 = [double]::Parse($Matches[4],$culture); $y1 = [double]::Parse($Matches[5],$culture)
        if ($seen.ContainsKey($id) -or $x0 -lt .1 -or $y0 -lt .1 -or $x1 -gt .9 -or $y1 -gt .9 -or $x1 -le $x0 -or $y1 -le $y0 -or [double]::Parse($Matches[6],$culture) -lt $minimum) { throw "Invalid actor evidence: $row" }
        $seen[$id] = $true
    }
}
foreach ($mode in @('sight','timer')) {
    $folder = Join-Path $root $mode
    $film = Join-Path $folder 'film'
    $frames = @(Get-ChildItem -LiteralPath $film -File -Filter 'frame_*.jpg')
    if ($frames.Count -ne 1200) { throw "Expected 1200 frames for $mode" }
    foreach ($n in 0..1199) {
        if (!(Test-Path -LiteralPath (Join-Path $film ('frame_{0:D5}.jpg' -f $n)))) { throw "Missing frame $n" }
    }
    $movie = Join-Path $folder ("cold_harrow_$mode.mp4")
    & ffmpeg -nostdin -hide_banner -loglevel error -n -framerate 30 -start_number 0 -i (Join-Path $film 'frame_%05d.jpg') -frames:v 1200 -c:v libx264 -crf 18 -preset medium -pix_fmt yuv420p -movflags +faststart $movie
    if ($LASTEXITCODE -ne 0) { throw "Encoding failed: $movie" }
    $probe = & ffprobe -v error -select_streams v:0 -show_entries stream=width,height,avg_frame_rate,nb_frames,duration -of json $movie | ConvertFrom-Json
    $v = $probe.streams[0]
    if ($LASTEXITCODE -ne 0 -or $v.width -ne 1920 -or $v.height -ne 1080 -or $v.avg_frame_rate -ne '30/1' -or $v.nb_frames -ne '1200' -or [Math]::Abs([double]::Parse($v.duration,[Globalization.CultureInfo]::InvariantCulture)-40) -gt .02) { throw "Invalid film: $movie" }
    Get-Item -LiteralPath $movie | Select-Object FullName,Length
}
```

## Enemy-name audit

The demons' elite is named **Ash Witch**. No other player-facing enemy name containing “Host” was found in the roster or serialized display text. The Harrowmark map scene, ConquestBuilder, the GMUIFake editor fixture and debug Quick Play / clip capture still use historical faction identifiers. GMMapWords renders the demon faction as “demons” and the Home province as “Home garrison”. R35FieldFord also names a scene hierarchy group “Host encampment”.

## Gate 0 archive

Core A verified all six encodes in **gate0/run_20261127_140237_6836952** and chose the scared left/right takes. The shipping cut uses left frames 4–19 or right frames 2–17 at 30 fps, selected in the soldier's local frame before turning toward the hero. The following blocks preserve the original render and verification commands.

Run the three blocks in order in the same PowerShell session. Gate 0 uses the Windows editor and a graphics device. The render opens the authored Cold Harrow scene and spawns the review subjects through Horde. The review ends with Core A's clip decision.

### 1. Render

```powershell
$ErrorActionPreference = 'Stop'
$lane = 'E:\Projects\Gravemarch_lanes\quick'
$runner = Join-Path $lane 'Tools\RunUnity.ps1'
$logRel = 'docs\r39_opening_gate0.log'
$logPath = Join-Path $lane $logRel
$gate = Join-Path $lane 'docs\shots\round39\opening\gate0'
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $runner -projectPath $lane -Method Gravemarch.CoreEditor.GMR39Opening.RenderStartle -Log $logRel -SaveDir 'Temp\saves_r39\opening_gate0'
if ($LASTEXITCODE -ne 0) { throw "Render failed. See $logPath" }
$lines = @(Get-Content -LiteralPath $logPath | Where-Object { $_ -like '[[]Gate0] *' })
if ($lines -notcontains '[Gate0] complete 3 candidate sheets and sequences, 3 wander sheets and sequences') { throw "Incomplete render. See $logPath" }
$outputs = @($lines | Where-Object { $_.StartsWith('[Gate0] output ') })
if ($outputs.Count -ne 1) { throw 'Expected one capture directory in the new log.' }
$run = (Resolve-Path -LiteralPath $outputs[0].Substring('[Gate0] output '.Length)).ProviderPath
if ([IO.Path]::GetDirectoryName($run) -ne $gate) { throw "Unexpected output path $run" }
$lines
```

Each launch writes a fresh run folder under the gate. The wrapper supplies batch mode, a project-local log and save directory, and the protected-player and single-editor checks.

### 2. Check sheets, windows and frames

```powershell
$candidates = @('A_MOD_IDL_Look_L_Scared_Masc','A_MOD_IDL_Look_R_Scared_Masc','HumanM@Fear01')
$wander = @('A_MOD_IDL_Look_L_Masc','A_MOD_IDL_Look_R_Masc','A_MOD_IDL_Look_Down_Masc')
$bodies = @('SkeletonSpecies_01','FantasySkeletons_03','CH_Thrall_A')
$counts = @{}
Add-Type -AssemblyName System.Drawing
foreach ($take in ($candidates + $wander)) {
    $candidate = $take -in $candidates
    $width = if ($candidate) { 2880 } else { 960 }
    $sheetHeight = if ($candidate) { 3432 } else { 1144 }
    $seq = @($lines | Where-Object { $_.StartsWith("[Gate0] sequence $take frames ") })
    if ($seq.Count -ne 1 -or $seq[0] -notmatch " frames (\d+) fps 30 size $($width)x1080$") { throw "Invalid sequence record for $take" }
    $n = [int]$Matches[1]
    $counts[$take] = $n
    $sheetPath = Join-Path $run "$take.png"
    $sheet = [Drawing.Image]::FromFile($sheetPath)
    try {
        if ($sheet.Width -ne 5760 -or $sheet.Height -ne $sheetHeight) { throw "Wrong sheet dimensions for $take" }
    } finally { $sheet.Dispose() }
    $sequence = Join-Path $run $take
    $files = @(Get-ChildItem -LiteralPath $sequence -Filter 'frame_*.png' -File | Sort-Object Name)
    if ($files.Count -ne $n -or $n -le 15) { throw "Frame count mismatch for $take" }
    for ($i = 0; $i -lt $n; $i++) {
        if ($files[$i].Name -ne ('frame_{0:D5}.png' -f $i) -or $files[$i].Length -le 0) { throw "Bad frame $i in $take" }
    }
    if ($candidate) {
        $first = -1
        foreach ($body in $bodies) {
            $window = @($lines | Where-Object { $_.StartsWith("[Gate0] $take $body window ") })
            if ($window.Count -ne 1 -or $window[0] -notmatch 'window ([\d.]+)-([\d.]+) s; frames (\d+)-(\d+) inclusive') { throw "Missing window for $take $body" }
            $a = [int]$Matches[3]
            $b = [int]$Matches[4]
            if ($b - $a -ne 15 -or $b -ge $n -or ($first -ge 0 -and $first -ne $a)) { throw "Invalid window for $take $body" }
            if ([Math]::Abs([double]$Matches[1] - $a/30.0) -gt 0.00051 -or [Math]::Abs([double]$Matches[2] - $b/30.0) -gt 0.00051) { throw "Time and frame numbers disagree for $take $body" }
            $first = $a
        }
    }
    Write-Output "$take passed sheet and sequence checks ($n frames)."
}
```

Expect **three candidate sheets, nine body-window lines and 36 panels per candidate sheet**. Each pair of rows shows one body from the battle camera and then close. Columns advance in 0.100 s steps from the first through the last frame of the selected half-second. Each of the three wander sheets uses the first skeleton and spans that clip's full duration.

The battle view uses the opening high-camera setting of 50° pitch, 40° vertical FOV and 16 m from its focus, about 13.31 m above level ground. The close view uses 12° pitch and 34° vertical FOV. Every panel retains the full 16:9 view.

Frame numbers are zero-based on the 30 fps video timeline. The runner tests every 15-interval window whose endpoints appear in the video. It adds the angular travel of the hips, spine relative to hips, and head relative to spine across all three retargeted bodies. The highest total wins, with the earliest start breaking ties. Each body line also gives its contribution and individual peak. An individual peak with zero angular travel calls for a binding check.

### 3. Encode and verify

```powershell
foreach ($take in ($candidates + $wander)) {
    $n = $counts[$take]
    $inputPattern = Join-Path (Join-Path $run $take) 'frame_%05d.png'
    $movie = Join-Path $run "$take.mp4"
    & ffmpeg -hide_banner -loglevel error -nostdin -y -xerror -framerate 30 -start_number 0 -i $inputPattern -frames:v $n -an -c:v libx264 -preset fast -crf 18 -pix_fmt yuv420p -movflags +faststart $movie
    if ($LASTEXITCODE -ne 0) { throw "ffmpeg failed on $take" }
    $info = & ffprobe -v error -select_streams v:0 -count_frames -show_entries stream=codec_name,width,height,avg_frame_rate,nb_read_frames -of json $movie
    if ($LASTEXITCODE -ne 0) { throw "ffprobe failed on $take" }
    $stream = ($info -join [Environment]::NewLine | ConvertFrom-Json).streams[0]
    $width = if ($take -in $candidates) { 2880 } else { 960 }
    if ($stream.codec_name -ne 'h264' -or $stream.avg_frame_rate -ne '30/1' -or [int]$stream.nb_read_frames -ne $n -or $stream.width -ne $width -or $stream.height -ne 1080) { throw "Encoded stream mismatch for $take" }
    Write-Output "$movie ($n frames at 30 fps)"
}
```

The candidate movies show the full clip at normal speed. Across each row, the bodies are SkeletonSpecies_01, FantasySkeletons_03 and CH_Thrall_A. The top row is the battle view and the bottom row is the close view. The wander movies show SkeletonSpecies_01 in the same two views.

**Decision for Core A.** Check that the bodies are visible against the lit field, keep ground contact and animate cleanly up close. Judge the startle from the high row at normal speed, using the labelled sheet to locate the measured beat. Return the chosen take or left/right pair and its logged frame range, or choose the brief's stop-and-turn, eye flare and sound fallback. Gameplay work begins after that decision.
