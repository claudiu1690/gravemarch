# Capture starts three seconds into battle in R36SoundVideo, so the video uses the Cold Harrow fallback.
param([ValidateSet('pale_keep','cold_harrow','video_harrow')][string[]]$Only)
$ErrorActionPreference = 'Stop'
$root = 'E:\Projects\Gravemarch_lanes\quick'
$out = Join-Path $root 'docs\shots\round37\quick\sound'
$exe = Join-Path $root 'Builds\Player_r37_quick\Gravemarch.exe'
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Missing quick-lane player: $exe" }
$common = @('-screen-fullscreen','0','-screen-width','1600','-screen-height','900','-battles','1','-vsync','-seed','1')
$runs = [ordered]@{
    pale_keep = @('-autotestProvince','pale_keep','-startskills','cleave,lance,witchmark,spikes,shards','-carrysigil','frost','-sigilpress','15','-sigilcd','10')
    cold_harrow = @('-autotestProvince','cold_harrow','-startskills','gravecircle,harvest,aegis,spikes,shards','-carrysigil','bone','-sigilpress','8','-sigilcd','10','-quitat','110')
    video_harrow = @('-autotestProvince','cold_harrow','-startmax','-startskills','cleave,lance,witchmark,shards,hoarfrost','-carrysigil','frost','-sigilpress','6','-sigilcd','8','-soundvideosec','50')
}

function Assert-PlayerIdle {
    foreach ($p in @(Get-Process -Name Gravemarch -ErrorAction SilentlyContinue)) {
        if (!$p.Path -or $p.Path -eq $exe -or $p.Path -like 'E:\Projects\Gravemarch\Build\*' -or $p.Path -like 'E:\Projects\Gravemarch\Build_previous\*') {
            throw "Gravemarch process $($p.Id) occupies a protected or unknown path, or the lane player."
        }
    }
}

function Get-CueGroup([string]$cue) {
    switch -Regex ($cue) {
        '^music\.' { return 'Music' }
        '^sigil\.' { return 'Sigils' }
        '^(cleave|bulwark|lance|hoarfrost|witchmark|gravecircle|harvest|aegis|spikes|shards|verdict|winterspear)(\.|$)' { return 'Hero skills' }
        '^step\.' { return 'Footsteps' }
        '^(death\.|hurt$|elite\.death$|standard\.falls$)' { return 'Voices and deaths' }
        '^(swing|hit\.|elite\.tell$|regent\.(sweep|slam|lunge))' { return 'Weapons and physical tells' }
        '^(amb\.|land\.)' { return 'Ambience' }
        '^(click|hover|card|level|banner\.)' { return 'UI and banners' }
        default { return 'Other gameplay' }
    }
}

foreach ($name in $runs.Keys) {
    if ($Only -and $Only -notcontains $name) { continue }
    Assert-PlayerIdle
    $run = $name
    if ((Test-Path (Join-Path $out $run)) -or (Test-Path (Join-Path $root "Builds\testsave_r37_quick\$run"))) {
        $run = "$name-$(Get-Date -Format yyyyMMdd_HHmmss_fff)"
    }
    $dir = Join-Path $out $run
    $save = Join-Path $root "Builds\testsave_r37_quick\$run"
    $sound = Join-Path $dir 'sound'
    $log = Join-Path $dir 'player.log'
    $summary = Join-Path $dir 'summary.txt'
    New-Item -ItemType Directory -Path $dir,$save | Out-Null
    $params = @('-savedir',$save,'-logFile',$log,'-autotest',$dir,'-soundlog',$sound) + $common + $runs[$name]
    $capture = Join-Path $dir 'video'
    if ($name -eq 'video_harrow') { $params += @('-soundvideo',$capture) }
    $p = Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -ArgumentList $params -WindowStyle Normal -PassThru
    if (!$p.WaitForExit(1200000)) { $p.Kill(); $p.WaitForExit(); throw "$run timed out after 20 minutes" }
    $exceptions = @(Select-String -LiteralPath $log -Pattern 'Exception').Count
    "$run exit $($p.ExitCode) | exceptions $exceptions" | Set-Content $summary
    if ($p.ExitCode -ne 0 -or $exceptions -ne 0) { throw (Get-Content $summary) }
    $battle = @(Get-ChildItem -LiteralPath $sound -Filter 'battle_*.log')
    if ($battle.Count -ne 1) { throw "Expected one battle log in $sound" }
    $lines = Get-Content -LiteralPath $battle[0].FullName
    $lines[0..1] | Add-Content $summary
    $scene = if ($name -eq 'pale_keep') { 'Battle_PaleKeep' } else { 'Battle_ColdHarrow' }
    if (!$lines[0].Contains("($scene)")) { throw "Unexpected battle: $($lines[0])" }
    if ($name -ne 'video_harrow' -and !(Test-Path (Join-Path $dir 'report.txt'))) { throw 'Autotest did not finish' }
    if ($name -eq 'cold_harrow' -and !(Select-String -LiteralPath $log -SimpleMatch '-quitat 110')) { throw 'Missing 110 s cutoff' }
    $cues = foreach ($line in $lines) {
        if ($line -match '^([\w.]+) \| (\d+) \| (\d+) \| (\d+)$') {
            $id=$Matches[1]; $plays=[int]$Matches[2]; $peak=[int]$Matches[3]; $drops=[int]$Matches[4]
            [pscustomobject]@{Cue=$id; Group=(Get-CueGroup $id); Plays=$plays; Peak=$peak; Drops=$drops}
        }
    }
    foreach ($g in $cues | Group-Object Group) {
        $tot = ($g.Group | Measure-Object -Property Plays -Sum).Sum
        $drop = ($g.Group | Measure-Object -Property Drops -Sum).Sum
        "$($g.Name) | $tot plays | $drop drops" | Add-Content $summary
    }
    $cues | Where-Object { $_.Group -in 'Music','Sigils','Hero skills' } | Format-Table Cue,Plays,Peak,Drops -AutoSize | Out-String | Add-Content $summary
    $samples = @($lines | Where-Object { $_ -match '^music t=' -and $_ -match 'flow=Battle ending=False' })
    $gains = foreach ($line in $samples) {
        if ($line -notmatch 'cue=music\.Battle .*playing=True virtual=False .*effectiveDb=(-?[\d.]+) ') { throw "Interrupted battle music: $line" }
        [double]::Parse($Matches[1],[cultureinfo]::InvariantCulture)
    }
    $music = $cues | Where-Object Cue -eq 'music.Battle'
    if (!$samples.Count -or $music.Plays -ne 1 -or $music.Drops -ne 0) { throw "Music proof failed for $run" }
    $stats = $gains | Measure-Object -Minimum -Maximum
    "$($samples.Count) battle samples | effective music $($stats.Minimum) to $($stats.Maximum) dB" | Add-Content $summary
    if ($name -eq 'video_harrow') {
        $manifest = Get-Content -LiteralPath (Join-Path $capture 'video.txt')
        if (!($manifest -match '^frames 1500, audio sample frames [1-9]\d*$')) { throw 'Incomplete capture' }
        $movie = Join-Path $out 'r37_sound_video.mp4'
        if (Test-Path $movie) { $movie = Join-Path $dir 'r37_sound_video.mp4' }
        $mux = @('-hide_banner','-loglevel','error','-n','-framerate','30','-start_number','0','-i','f_%05d.jpg','-i','audio.wav','-frames:v','1500','-c:v','libx264','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-shortest',$movie)
        $process = Start-Process ffmpeg -WorkingDirectory $capture -ArgumentList $mux -WindowStyle Hidden -Wait -PassThru
        if ($process.ExitCode) { throw 'ffmpeg mux failed' }
        $meter = Join-Path $dir 'master_peak.txt'
        $process = Start-Process ffmpeg -WorkingDirectory $capture -ArgumentList '-hide_banner -nostats -i audio.wav -af astats -f null NUL' -WindowStyle Hidden -RedirectStandardError $meter -Wait -PassThru
        if ($process.ExitCode) { throw 'ffmpeg master measurement failed' }
        $level = Select-String -LiteralPath $meter -Pattern 'Peak level dB: (-?[\d.]+)' | Select-Object -Last 1
        if (!$level) { throw 'No master peak measurement' }
        $peak = [double]::Parse($level.Matches[0].Groups[1].Value,[cultureinfo]::InvariantCulture)
        "Master WAV peak $peak dBFS" | Add-Content $summary
        if ($peak -ge 0) { throw "Master WAV clips at $peak dBFS" }
    }
    Get-Content $summary
}
