[CmdletBinding()]
param(
    [string]$Exe = 'E:\Projects\Gravemarch_lanes\quick\Builds\Player_r38_sound\Gravemarch.exe',
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9_-]{0,63}$')][string]$Tag,
    [ValidateSet('title','cold_harrow','rimewatch','pale_keep','captain_video','blackfen','hollowfane')][string[]]$Only
)
$ErrorActionPreference = 'Stop'
$lane = 'E:\Projects\Gravemarch_lanes\quick'
$inv = [Globalization.CultureInfo]::InvariantCulture

function Assert-LanePath([string]$Path) {
    $full = [IO.Path]::GetFullPath($Path)
    if (!$full.StartsWith($lane + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Path outside lane: $full" }
    for ($part = $full; $part; $part = Split-Path -Parent $part) {
        if ((Test-Path -LiteralPath $part) -and ((Get-Item -LiteralPath $part -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Linked path: $part"
        }
    }
    $full
}

function Assert-PlayerIdle {
    foreach ($player in Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) {
        if (!$player.Path -or $player.Path -eq $Exe -or $player.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\') {
            throw "Protected, selected or unidentified player is running (PID $($player.Id))."
        }
    }
}

# All arguments are flags, fixed values or verified Windows paths without trailing backslashes.
function Join-Arguments([string[]]$Values) {
    ($Values | ForEach-Object { '"' + $_ + '"' }) -join ' '
}

function Get-CueCategory([string]$Cue) {
    switch -Regex ($Cue) {
        '^music\.' { return 'Music' }
        '^enemy\.swing(\.|$)' { return 'Enemy swing' }
        '^enemy\.hit(\.|$)' { return 'Enemy hit on hero' }
        '^enemy\.voice(\.|$)' { return 'Enemy voice' }
        '^enemy\.step(\.|$)' { return 'Enemy step' }
        '^(death\.|elite\.death$|standard\.falls$)' { return 'Enemy death' }
        '^(swing(\.|$)|hit\.)' { return 'Hero swing/hit' }
        '^hurt$' { return 'Hero hurt' }
        '^step\.' { return 'Hero step' }
        '^(cleave|bulwark|lance|hoarfrost|witchmark|gravecircle|harvest|aegis|spikes|shards|verdict|winterspear)(\.|$)' { return 'Skills' }
        '^sigil\.' { return 'Sigils' }
        '^(click$|hover$|level$|card$|banner\.)' { return 'UI' }
        '^flask\.' { return 'Flask' }
        default { return 'Other' }
    }
}

function Write-CueTotals([string[]]$Lines) {
    $groups = [ordered]@{}
    $ranked = 'Captain/elite/Lord/Regent (overlap)'
    foreach ($group in @('Music','Enemy swing','Enemy hit on hero','Enemy voice','Enemy step','Enemy death',
            $ranked,'Hero swing/hit','Hero hurt','Hero step','Skills','Sigils','UI','Flask','Other')) {
        $groups[$group] = @{ Plays = 0; Drops = 0; Continued = 0 }
    }
    $cueRows = 0
    foreach ($line in $Lines) {
        if ($line -match '^musicRequest slot=(\w+) outcome=(\w+) flow=') {
            $slot = $Matches[1]
            $outcome = $Matches[2]
            switch ($outcome) {
                'continue' { $groups.Music.Continued++ }
                'missing'  { $groups.Music.Drops++ }
                'ending'   { $groups.Music.Drops++ }
                'start'    { } # Already in the cue's plays row.
                default    { throw "Unexpected music request: $line" }
            }
            "music request | $slot | $outcome"
        }
        if ($line -notmatch '^([\w.]+) \| (\d+) \| (\d+) \| (\d+)$') { continue }
        $cue = $Matches[1]; $plays = [int]$Matches[2]; $drops = [int]$Matches[4]
        $cueRows++
        $category = Get-CueCategory $cue
        $groups[$category].Plays += $plays
        $groups[$category].Drops += $drops
        if ($cue -match '^(elite\.|lord(\.|$)|regent\.|standard\.falls$|bell$)|^enemy\..*\.(heavy|captain|elite|lord|regent)$') {
            $groups[$ranked].Plays += $plays
            $groups[$ranked].Drops += $drops
        }
    }
    if (!$cueRows) { throw 'Missing cue counters' }
    'Whole session | played | requested | dropped | continued on existing voice'
    foreach ($group in $groups.Keys) {
        $g = $groups[$group]
        "$group | $($g.Plays) | $($g.Plays + $g.Drops + $g.Continued) | $($g.Drops) | $($g.Continued)"
    }
}

function Get-MusicSamples([string[]]$Lines) {
    foreach ($line in $Lines) {
        if (!$line.StartsWith('music t=')) { continue }
        $fields = @{}
        foreach ($pair in $line.Substring(6).Split(' ')) {
            $key, $value = $pair -split '=', 2
            $fields[$key] = $value
        }
        foreach ($key in 'effectiveDb','playing','virtual','flow','ending','choice','cue','battleTime') {
            if (!$fields.ContainsKey($key)) { throw "Incomplete music sample: $line" }
        }
        [pscustomobject]@{
            Db = [double]::Parse($fields.effectiveDb, $inv)
            Playing = [bool]::Parse($fields.playing)
            Virtual = [bool]::Parse($fields.virtual)
            Flow = $fields.flow
            Ending = [bool]::Parse($fields.ending)
            Choice = [bool]::Parse($fields.choice)
            Cue = $fields.cue
            Scene = $fields.scene
            Clip = $fields.clip
            Playhead = [double]::Parse($fields.playhead, $inv)
            Time = [double]::Parse($fields.t, $inv)
            BusDb = [double]::Parse($fields.masterDb, $inv) + [double]::Parse($fields.musicDb, $inv)
            BattleTime = [double]::Parse($fields.battleTime, $inv)
            CaptainSpawns = [int]$fields.captainSpawns
        }
    }
}

function Format-Music([string]$Label, [object[]]$Samples) {
    if (!$Samples.Count) { return "$Label | 0 samples" }
    $sorted = @($Samples.Db | Sort-Object)
    $middle = [int][math]::Floor($sorted.Count / 2)
    $median = $sorted[$middle]
    if ($sorted.Count % 2 -eq 0) { $median = ($sorted[$middle-1] + $median) / 2 }
    $levels = @($sorted[0], $median, $sorted[-1]) | ForEach-Object { $_.ToString('F2', $inv) }
    $playing = @($Samples | Where-Object Playing).Count
    $virtual = @($Samples | Where-Object Virtual).Count
    $cues = ($Samples.Cue | Sort-Object -Unique) -join ','
    "$Label | $($Samples.Count) samples | playing $playing | virtual $virtual | effective dB min/median/max $($levels -join ' / ') | cues $cues"
}

function Get-CueRows([string[]]$Lines) {
    foreach ($line in $Lines) {
        if ($line -match '^([\w.]+) \| (\d+) \| (\d+) \| (\d+)$') {
            [pscustomobject]@{ Cue=$Matches[1]; Plays=[int]$Matches[2]; Drops=[int]$Matches[4] }
        }
    }
}

function Assert-AudibleMusic([object[]]$Samples, [string]$Clip) {
    if (!$Samples.Count) { throw "Missing music samples for $Clip" }
    foreach ($sample in $Samples) {
        if ($sample.Clip -ne $Clip -or !$sample.Playing -or $sample.Virtual -or $sample.Db -lt -45 -or
            [double]::IsInfinity($sample.Db) -or [double]::IsNaN($sample.Db)) {
            throw "Music interrupted on $($sample.Flow) at $($sample.Time) s ($($sample.Clip), $($sample.Db) dB)."
        }
    }
    if ($Samples.Count -ge 3 -and @($Samples.Playhead | Sort-Object -Unique).Count -lt 2) { throw "Stalled music playhead for $Clip" }
}

function Assert-Flasks([object[]]$Rows, [int]$Used, [int]$Regained) {
    $expected = @{'flask.drink'=$Used; 'flask.ready'=$Regained}
    foreach ($id in 'flask.drink','flask.ready') {
        $row = @($Rows | Where-Object Cue -eq $id)
        if ($row.Count -ne 1 -or $row[0].Plays -ne $expected[$id] -or $row[0].Drops -ne 0) {
            throw "$id expected $($expected[$id]) gameplay events, played $($row.Plays), dropped $($row.Drops)"
        }
        "$id | gameplay events $($expected[$id]) | played $($row[0].Plays) | dropped $($row[0].Drops)"
    }
}

function Assert-EnemyCategories([string[]]$Battle) {
    $rows = @(Get-CueRows $Battle)
    foreach ($category in 'Enemy swing','Enemy hit on hero','Enemy voice','Enemy step','Enemy death') {
        $played = ($rows | Where-Object { (Get-CueCategory $_.Cue) -eq $category } | Measure-Object Plays -Sum).Sum
        if ($played -lt 1) { throw "No $category played in this battle" }
    }
}

function Assert-MasterPeak([double]$Db) {
    if ([double]::IsNaN($Db) -or [double]::IsInfinity($Db) -or $Db -ge 0) { throw "Master peak must be finite and below 0 dBFS (measured $Db)." }
}

function Complete-Capture([string]$Dir) {
    $capture = Join-Path $Dir 'video'
    [string[]]$manifest = Get-Content -LiteralPath (Join-Path $capture 'video.txt')
    $captain = @($manifest -match '^captain frame=\d+ battleTime=[\d.]+ distance=[\d.]+$')
    if (!$captain -or !($manifest -match '^frames 1500, audio sample frames [1-9]\d*$')) {
        throw 'Capture needs 1500 frames, game audio and a live captain during recording.'
    }
    $captain
    $movie = Join-Path $Dir 'r38_sound_video.mp4'
    $mux = @('-hide_banner','-loglevel','error','-n','-framerate','30','-start_number','0','-i','f_%05d.jpg','-i','audio.wav',
        '-map','0:v:0','-map','1:a:0','-c:v','libx264','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k',$movie)
    $ff = (Get-Command ffmpeg -CommandType Application | Select-Object -First 1).Source
    $p = Start-Process $ff -WorkingDirectory $capture -ArgumentList (Join-Arguments $mux) -WindowStyle Hidden -PassThru -Wait
    if ($p.ExitCode) { throw "ffmpeg mux exit $($p.ExitCode)" }
    $probe = & ffprobe -v error -show_entries stream=codec_type,width,height,duration -of json $movie
    if ($LASTEXITCODE) { throw 'ffprobe failed' }
    $streams = ($probe -join [Environment]::NewLine | ConvertFrom-Json).streams
    $video = @($streams | Where-Object codec_type -eq 'video')
    $audio = @($streams | Where-Object codec_type -eq 'audio')
    if ($video.Count -ne 1 -or $audio.Count -ne 1 -or $video[0].width -ne 1600 -or $video[0].height -ne 900) {
        throw 'Expected one 1600x900 video stream and one game audio stream.'
    }
    foreach ($stream in $streams) {
        if ([math]::Abs([double]::Parse($stream.duration, $inv) - 50) -gt 0.15) { throw "Unexpected $($stream.codec_type) duration: $($stream.duration)" }
    }
    $meter = Join-Path $Dir 'master_peak.txt'
    $p = Start-Process $ff -WorkingDirectory $capture -ArgumentList '-hide_banner -nostats -i audio.wav -af astats -f null NUL' -WindowStyle Hidden -PassThru -Wait -RedirectStandardError $meter
    $peak = Select-String -LiteralPath $meter -Pattern 'Peak level dB: (\S+)' | Select-Object -Last 1
    if ($p.ExitCode -or !$peak) { throw 'Missing master peak' }
    $level = $peak.Matches[0].Groups[1].Value
    "Master WAV peak $level dBFS | video $movie"
    $db = 0.0
    if (![double]::TryParse($level, [Globalization.NumberStyles]::Float, $inv, [ref]$db) -or [double]::IsInfinity($db) -or [double]::IsNaN($db)) {
        throw 'Game audio capture had no finite master peak'
    }
    "Master samples at or above 0 dBFS: $($db -ge 0)"
    if (!$baseline) { Assert-MasterPeak $db }
    $balanceTool = Join-Path $PSScriptRoot 'measure_balance.py'
    $reference = Join-Path $lane 'Assets\Gravemarch\Audio\Clips\Music\music_iron_drum_low_drone.wav'
    & python -B $balanceTool $capture $reference
    if ($LASTEXITCODE) { throw 'Could not measure music against the captured game mix' }
}

function Write-RunSummary([string]$Name, [string]$Dir, [int]$ExitCode, [bool]$TimedOut) {
    $log = Join-Path $Dir 'player.log'
    [string[]]$lines = Get-Content -LiteralPath $log
    $exceptions = @($lines -match '^\s*(?:Unhandled Exception|(?:[\w.+`]*Exception))\s*:').Count
    "$Name | exit $ExitCode | timed out $TimedOut | player exceptions $exceptions"
    $sound = Join-Path $Dir 'sound'
    [string[]]$session = Get-Content -LiteralPath (Join-Path $sound 'session.log')
    $peak = @($session -match '^Peak voices:')
    if (!$peak -or !($session -match '^musicRequest slot=Menu ')) { throw 'Missing round 38 session instrumentation' }
    $peak
    Write-CueTotals $session
    $samples = @(Get-MusicSamples $session)
    foreach ($flow in 'Title','CreateHero','ConquestMap') {
        Format-Music $flow @($samples | Where-Object Flow -eq $flow)
    }
    $sessionRows = @(Get-CueRows $session)
    if (!$baseline) {
        $meter = @($session -match '^master listener peak ')
        if ($meter.Count -ne 1 -or $meter[0] -notmatch '^master listener peak (\S+) dBFS$') { throw 'Missing post-limiter meter' }
        $meter
        Assert-MasterPeak ([double]::Parse($Matches[1], $inv))
        if (!($session -match '^musicRequest slot=Menu outcome=start flow=Title$')) { throw 'Menu music never started on Title' }
        Assert-AudibleMusic @($samples | Where-Object { $_.Flow -eq 'Title' -and $_.Scene -ne 'Boot' }) 'music_fallen_empire_title'
        if ($Name -eq 'cold_harrow') {
            $requests = @($session -match '^musicRequest ')
            $mapIndex = [array]::LastIndexOf($requests, 'musicRequest slot=ConquestMap outcome=start flow=ConquestMap')
            $titleIndex = [array]::LastIndexOf($requests, 'musicRequest slot=Menu outcome=start flow=Title')
            if ($mapIndex -lt 0 -or $titleIndex -le $mapIndex -or $samples[-1].Flow -ne 'Title') {
                throw 'Menu music did not restart after returning from the map'
            }
        }
        if ($Name -ne 'title') {
            if (!($session -match '^musicRequest slot=Menu outcome=continue flow=CreateHero$')) { throw 'Hero creation lost the title loop' }
            Assert-AudibleMusic @($samples | Where-Object Flow -eq 'CreateHero') 'music_fallen_empire_title'
        }
    }
    $battles = @(Get-ChildItem -LiteralPath $sound -Filter 'battle_*.log' -File)
    if ($Name -eq 'title') {
        if (!$baseline) { Assert-Flasks $sessionRows 0 0 }
        $titleSamples = @($samples | Where-Object Flow -eq Title)
        if ($battles.Count -or $samples.Count -ne $titleSamples.Count -or $titleSamples.Count -lt 18 -or !($lines -match '^\[GMAudio\] -quitafter 20 flow=Title$')) {
            throw 'Expected a clean quit after 20 seconds on the title.'
        }
    } else {
        if ($battles.Count -ne 1) { throw "Expected one battle log, got $($battles.Count)" }
        [string[]]$battle = Get-Content -LiteralPath $battles[0].FullName
        $fields = @{cold_harrow='Cold Harrow (Battle_ColdHarrow)'; captain_video='Cold Harrow (Battle_ColdHarrow)';
                    rimewatch='Rimewatch (Battle_KeepTerrace)'; pale_keep='The Pale Keep (Battle_PaleKeep)';
                    blackfen='Blackfen (Battle_Blackfen)'; hollowfane='Hollowfane (Battle_GallowsHeath)'}
        if (!$battle[0].StartsWith("[GMAudio] $($fields[$Name]) / ")) { throw "Unexpected field: $($battle[0])" }
        $battle[0..1]
        $fieldSamples = @(Get-MusicSamples $battle)
        $combat = @($fieldSamples | Where-Object { $_.Flow -eq 'Battle' -and !$_.Ending -and !$_.Choice })
        Format-Music 'Active battle' $combat
        Format-Music 'Pause/choice' @($fieldSamples | Where-Object { !$_.Ending -and ($_.Flow -in 'LevelUp','Paused' -or $_.Choice) })
        Format-Music 'Regent ending' @($fieldSamples | Where-Object Ending)
        if (!$combat.Count) { throw 'No active battle samples' }
        if (!$baseline) {
            $live = @($fieldSamples | Where-Object { !$_.Ending -and $_.Time -ge 1 -and $_.Flow -in 'Battle','LevelUp','Paused' })
            Assert-AudibleMusic $live 'music_iron_drum_low_drone'
            foreach ($sample in $live) {
                $overlay = $sample.Choice -or $sample.Flow -in 'Paused','LevelUp'
                $gain = $sample.Db - $sample.BusDb
                $low = if ($overlay) { -8.30 } else { -5.30 }
                $high = if ($overlay) { -6.45 } else { -3.45 }
                if ($gain -lt $low -or $gain -gt $high) { throw "Unexpected battle music trim $gain dB at $($sample.Time) s, overlay $overlay" }
            }
            Assert-EnemyCategories $battle
            $ranked = @($battle -match '^ranked \w+ played=\d+ requested=\d+$')
            $ranked
            $neededRank = switch ($Name) { cold_harrow {'captain'} captain_video {'captain'} pale_keep {'regent'} hollowfane {'lord'} }
            if ($neededRank -and !($ranked -match "^ranked $neededRank played=[1-9]")) { throw "No new $neededRank cue played" }
            $events = @($battle -match '^flask events used=\d+ regained=\d+$')
            if ($events.Count -ne 1 -or $events[0] -notmatch '^flask events used=(\d+) regained=(\d+)$') { throw 'Missing flask gameplay counters' }
            $used = [int]$Matches[1]; $regained = [int]$Matches[2]
            Assert-Flasks $sessionRows $used $regained
        }
        if ($Name -eq 'captain_video') {
            Complete-Capture $Dir
        } else {
            [string[]]$report = Get-Content -LiteralPath (Join-Path $Dir 'autotest\report.txt')
            $report -match 'RESULT (HOLD|ARENA|MARCH) (WON|LOST)|regent duel ended at|the Regent fell at|regent final fight|duel: the lord rises|spawned by kind:'
            if (!$baseline) {
                $result = @($report -match 'RESULT (HOLD|ARENA|MARCH) (WON|LOST) ')
                if ($result.Count -ne 1 -or $result[0] -notmatch ' damageTaken \d+ flasks (\d+) ' -or [int]$Matches[1] -ne $used) {
                    throw 'Flask use disagrees with the autotest result'
                }
                $recharge = @($report -match '^flasks: refilled from kills ')
                if ($recharge.Count -ne 1 -or $recharge[0] -notmatch '^flasks: refilled from kills (\d+),' -or [int]$Matches[1] -gt $regained) {
                    throw 'A kill-meter recharge is missing from the charge total'
                }
            }
            if (!($report -match '^errors: 0$')) { throw 'Autotest reported errors' }
            switch ($Name) {
                cold_harrow {
                    $rise = $fieldSamples | Where-Object { $_.CaptainSpawns -gt 0 } | Select-Object -First 1
                    $last = $fieldSamples | Select-Object -Last 1
                    if (!$rise -or ($last.BattleTime - $rise.BattleTime) -lt 117) { throw 'Missing 120 s of coverage after the captain rose (3 s sampling tolerance)' }
                    "Captain first sampled at $($rise.BattleTime) battle seconds | last sample $($last.BattleTime)"
                    if (!($report -match 'spawned by kind:.*Bone Captain [1-9]') -or !($report -match 'RESULT HOLD (WON|LOST) Cold Harrow time (\d+)') -or
                        !($lines -match '^\[AutoPilot\] -quitat 180:')) { throw 'Missing captain or 180 s Hold cutoff' }
                }
                rimewatch { if (!($report -match 'RESULT ARENA (WON|LOST) Rimewatch ')) { throw 'Missing Rimewatch Arena result' } }
                blackfen { if (!($report -match 'RESULT MARCH (WON|LOST) Blackfen ')) { throw 'Missing Blackfen March result' } }
                hollowfane {
                    if (!($report -match 'RESULT HOLD (WON|LOST) Hollowfane ') -or !($report -match 'duel: the lord rises') -or
                        !($battle -match '^musicRequest slot=LordDuel outcome=continue ')) { throw 'Missing Lord fight or continuous score' }
                    $transition = [array]::IndexOf($battle, @($battle -match '^musicRequest slot=LordDuel outcome=continue ')[0])
                    $duel = @(Get-MusicSamples ($battle | Select-Object -Skip ($transition + 1)) | Where-Object { $_.Flow -eq 'Battle' -and !$_.Choice -and !$_.Ending })
                    Assert-AudibleMusic $duel 'music_iron_drum_low_drone'
                    Format-Music 'Lord duel' $duel
                }
                pale_keep {
                    if (!($report -match 'RESULT HOLD (WON|LOST) The Pale Keep ') -or
                        !($report -match 'regent duel ended at|the Regent fell at|regent final fight|shot 12_regent_duel_')) {
                        throw 'Missing a completed run that reached the Regent fight'
                    }
                }
            }
        }
    }
    if ($ExitCode -ne 0 -or $TimedOut -or $exceptions) { throw 'Player run failed; inspect player.log' }
}

if ($Tag -match '^(con|prn|aux|nul|com[0-9]|lpt[0-9])$') { throw 'Reserved Windows directory name' }
$Exe = Assert-LanePath (Resolve-Path -LiteralPath $Exe).ProviderPath
if ([IO.Path]::GetFileName($Exe) -ne 'Gravemarch.exe') { throw "Expected the lane player: $Exe" }
$baseline = (Split-Path -Leaf (Split-Path -Parent $Exe)) -eq 'Player_r38_sound_before'
$base = Assert-LanePath (Join-Path $lane "Builds\testsave_r38_sound\$Tag")
$harrow = @('-autotestProvince','cold_harrow','-seed','1','-startskills','gravecircle,harvest,aegis,spikes,shards','-carrysigil','bone','-sigilpress','60','-sigilcd','10')
if (!$baseline) { $harrow += '-soundcontact' }
$runs = [ordered]@{
    title = @('-quitafter','20')
    cold_harrow = $harrow + @('-quitat','180')
    rimewatch = @('-autotestProvince','rimewatch','-seed','2')
    pale_keep = @('-autotestProvince','pale_keep','-seed','2')
    captain_video = $harrow + @('-soundvideostart','52','-soundvideosec','50')
}
if (!$baseline) {
    $runs.cold_harrow += '-soundreturntitle'
    $runs.blackfen = @('-autotestProvince','blackfen','-seed','2','-soundcontact')
    $runs.hollowfane = @('-autotestProvince','hollowfane','-seed','2','-startskills','gravecircle,harvest,aegis,spikes,shards','-startmax','-soundcontact')
} elseif ($Only -contains 'blackfen' -or $Only -contains 'hollowfane') { throw 'The additional March and Lord Hold runs require the after player.' }
$selected = @($runs.Keys | Where-Object { !$Only -or $_ -in $Only })
foreach ($name in $selected) {
    $dir = Assert-LanePath (Join-Path $base $name)
    if (Test-Path -LiteralPath $dir) { throw "Run folder already exists: $dir. Choose a fresh tag." }
}
$failures = @()
foreach ($name in $selected) {
    Assert-PlayerIdle
    $dir = Join-Path $base $name
    New-Item -ItemType Directory -Path $dir -ErrorAction Stop | Out-Null
    $summary = Join-Path $dir 'summary.txt'
    try {
        $params = @('-screen-fullscreen','0','-screen-width','1600','-screen-height','900','-savedir',(Join-Path $dir 'save'),
            '-soundlog',(Join-Path $dir 'sound'),'-logFile',(Join-Path $dir 'player.log'))
        if ($name -ne 'title') { $params += @('-autotest',(Join-Path $dir 'autotest'),'-battles','1','-vsync') }
        if ($name -eq 'captain_video') { $params += @('-soundvideo',(Join-Path $dir 'video')) }
        $params += $runs[$name]
        "$Exe $(Join-Arguments $params)" | Set-Content -LiteralPath $summary
        Write-Host "Running $name ($dir)"
        $p = Start-Process -FilePath $Exe -WorkingDirectory (Split-Path -Parent $Exe) -ArgumentList (Join-Arguments $params) -WindowStyle Normal -PassThru
        # Keep a process handle through exit on Windows PowerShell 5.1.
        [void]$p.Handle
        $timeout = if ($name -eq 'title') { 120000 } else { 1800000 }
        $timedOut = !$p.WaitForExit($timeout)
        if ($timedOut) { $p.Kill(); $p.WaitForExit() }
        Write-RunSummary $name $dir $p.ExitCode $timedOut | Add-Content -LiteralPath $summary
    } catch {
        "FAILED: $($_.Exception.Message)" | Add-Content -LiteralPath $summary
        $failures += $name
    }
    Get-Content -LiteralPath $summary
}
if (!$baseline -and !$Only) {
    $levels = foreach ($name in $selected) {
        $summary = Get-Content -LiteralPath (Join-Path $base "$name\summary.txt")
        $summary -match '^(Active battle|Lord duel|Pause/choice|Title \||master listener peak|Master WAV peak|Estimated non-music minus music|FAILED:)' |
            ForEach-Object { "$name | $_" }
    }
    $levels | Set-Content -LiteralPath (Join-Path $base 'music_levels.txt')
}
if (!$failures.Count -and !$baseline -and !$Only) {
    $totals = foreach ($name in $selected) {
        Get-CueRows (Get-Content -LiteralPath (Join-Path $base "$name\sound\session.log"))
    }
    foreach ($cue in 'flask.drink','flask.ready') {
        if (!(($totals | Where-Object Cue -eq $cue | Measure-Object Plays -Sum).Sum -gt 0)) { throw "No gameplay coverage for $cue in the suite." }
    }
}
if ($failures.Count) { throw "Incomplete proof: $($failures -join ', '). See summary.txt in each run." }
