[CmdletBinding()]
param([Parameter(Mandatory,Position=0)][ValidateSet('Gate0','Build','Ui','Proof')][string]$Phase)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath "$PSScriptRoot\..").Path
if ($root -ne 'E:\Projects\Gravemarch_lanes\rules') { throw "Unexpected Look copy $root" }
if ($Phase -in 'Proof','Ui' -and $env:GM_MACHINE_LOCK -ne '1') {
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$root\Tools\MachineLock.ps1" -Script $PSCommandPath -ScriptArgs $Phase
    exit $LASTEXITCODE
}
Set-Location -LiteralPath $root
function Idle {
    if (Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) { throw 'A Gravemarch game window is running.' }
}
$rel = 'docs\step8_proof\look\' + (Get-Date -Format yyyyMMdd_HHmmss_fffffff)
$run = [IO.Directory]::CreateDirectory("$root\$rel").FullName
Write-Host "Look proof directory $run"
function Editor($method,$name) {
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$root\Tools\RunUnity.ps1" -projectPath $root -Method $method -Log "$rel\$name.log" -SaveDir "$rel\editor_saves\$name"
    if ($LASTEXITCODE) { throw "$method failed. See $run\$name.log" }
}
if ($Phase -eq 'Gate0') {
    Editor 'Gravemarch.CoreEditor.GMCoreBuild.Generate' 'library'
    Editor 'Gravemarch.CoreEditor.GMStep8Look.RenderGate0' 'gate0'
    $sheets = 'rimesweep shatterblow markingthrust headsmansleap gravequake doomingblow warcry glyph bloodray redtide bolt_act1 bolt_act3'.Split(' ')
    foreach ($name in $sheets) {
        $png = Get-Item -LiteralPath "$root\docs\step8_proof\gate0\look\$name.png"
        if (!$png.Length -or $png.LastWriteTimeUtc -lt (Get-Item $run).CreationTimeUtc) { throw "Stale sheet $png" }
    }
    if (!(Select-String -LiteralPath "$run\gate0.log" -Pattern '^\[Gate0\] complete .*crowd=80 boltViews=16 sceneCleanup=ok$' -Quiet)) { throw 'Gate 0 receipt missing' }
    return
}
if ($Phase -eq 'Build') {
    Idle
    & "$PSScriptRoot\Step8LookAudio.ps1"
    Editor 'Gravemarch.CoreEditor.GMCoreBuild.Generate' 'library'
    Editor 'GMUIBuilder.Build' 'ui'
    Editor 'GMR40Hud.Prepare' 'hud'
    Editor 'Gravemarch.CoreEditor.GMStep8Look.Player' 'player-build'
    if (!(Select-String -LiteralPath "$run\player-build.log" -Pattern '\[LookAudio\] 23 recordings, 92 layers' -Quiet)) { throw 'Sound-bank receipt missing' }
    Get-Item -LiteralPath "$root\Builds\Player_step8_look\Gravemarch.exe"
    return
}

# Stage the shipped round 39 binary read-only. The native player can only create files beside the staged copy.
$baseSrc = 'E:\Projects\Gravemarch\Builds\Player_r39'
$baseDst = "$root\Builds\Player_step8_look_r39"
function CopyBaseline([string]$src,[string]$dst) {
    foreach ($p in $src,$dst) {
        if ((Test-Path -LiteralPath $p) -and ((Get-Item -LiteralPath $p).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Linked path $p" }
    }
    [void][IO.Directory]::CreateDirectory($dst)
    foreach ($entry in Get-ChildItem -LiteralPath $src -Force) {
        if ($entry.Name -like '*BackUpThisFolder*' -or $entry.Name -like '*BurstDebugInformation*') { continue }
        if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Linked input $($entry.FullName)" }
        $to = Join-Path $dst $entry.Name
        if ($entry.PSIsContainer) { CopyBaseline $entry.FullName $to; continue }
        if (Test-Path -LiteralPath $to) {
            $existing = Get-Item -LiteralPath $to
            if ($existing.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Linked file $to" }
        } else { Copy-Item -LiteralPath $entry.FullName -Destination $to }
        if ((Get-FileHash -LiteralPath $entry.FullName).Hash -ne (Get-FileHash -LiteralPath $to).Hash) { throw "Baseline copy mismatch at $to" }
    }
}
function Player($exe,$name,$heroName,[string[]]$extra,[int]$width=1920,[int]$height=1080) {
    Idle
    $out = [IO.Directory]::CreateDirectory("$run\$name").FullName
    $bot = [IO.Directory]::CreateDirectory("$out\bot").FullName
    $save = [IO.Directory]::CreateDirectory("$out\save").FullName
    $sound = [IO.Directory]::CreateDirectory("$out\sound").FullName
    $av = @('-screen-fullscreen','0','-screen-width',"$width",'-screen-height',"$height",'-logFile',"$out\player.log",'-savedir',$save,'-autotest',$bot,'-soundlog',$sound,'-seed','1','-battles','1','-autotestProvince','cold_harrow','-hero',$heroName) + $extra
    $quoted = @($av | ForEach-Object { '"' + $_ + '"' })
    $exe + ' ' + ($quoted -join ' ') | Set-Content -LiteralPath "$out\command.txt"
    # A hidden window captures blank frames (ScreenCapture needs a shown window): use the one allowed visible window.
    $p = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList $quoted -WindowStyle Normal -PassThru
    if (!$p.WaitForExit(3600000)) { throw "Timeout for $name. Inspect $out\player.log." }
    $log = Get-Content -LiteralPath "$out\player.log" -Raw
    if ($p.ExitCode -or $log -match '(?m)^\s*(?:[\w.]+Exception\s*:|Unhandled Exception|\[LookProof\] timeout|.*battle wall-clock timeout)') { throw "Failed $name. See $out\player.log" }
    $index = [array]::IndexOf($extra,'-lookproof')
    if ($index -ge 0) {
        $mode = $extra[$index+1]
        $receipt = if ($mode -eq 'video') { '\[LookProof\] battle=4 hero=\w+ video=30s' } else { '\[LookProof\] complete '+$mode+' \w+ '+$width+'x'+$height }
        if ($log -notmatch $receipt) { throw "Missing $mode receipt in $out. Check the merged lanes and GM_DEBUG." }
    }
    Write-Host "Finished $name"
}
function PairShot($before,$after,$out) {
    if (!(Test-Path -LiteralPath $after)) { Write-Host "No $after (skipped by the proof before a lane merge)"; return }
    & ffmpeg -hide_banner -loglevel error -nostdin -n -i $before -i $after -filter_complex '[0:v][1:v]hstack=inputs=2' -frames:v 1 -threads 1 $out
    if ($LASTEXITCODE) { throw "Comparison failed at $out" }
}
Idle
CopyBaseline $baseSrc $baseDst
$baseline = "$baseDst\Gravemarch.exe"
$current = (Get-Item -LiteralPath "$root\Builds\Player_step8_look\Gravemarch.exe").FullName
foreach ($app in 'ffmpeg','ffprobe') { [void](Get-Command $app -CommandType Application) }
foreach ($width in 1920,1280) {
    $height = if ($width -eq 1920) { 1080 } else { 720 }
    Player $baseline "r39_ui_$width" 'knight' @('-giftpause') $width $height
    foreach ($heroName in 'knight','sorcerer') {
        $name = "ui_" + $heroName + "_$width"
        Player $current $name $heroName @('-lookproof','ui') $width $height
        PairShot "$run\$name\bot\neutral_tip_previous_colours.png" "$run\$name\bot\neutral_tip.png" "$run\$name\compare_neutral_tip.png"
        $sides = @{ new_hand='05_levelup'; attack_hand='05_levelup'; major_hand='05_levelup'; fervour='05_levelup'; attack_extra='05_levelup'; sheet='37_shrine_pause'; belt='37_shrine_hud'; belt_tip='37_shrine_pause' }
        if ($heroName -eq 'knight') { $sides['belt_wave2']='37_shrine_hud' }
        foreach ($key in $sides.Keys) {
            PairShot "$run\r39_ui_$width\bot\$($sides[$key]).png" "$run\$name\bot\$key.png" "$run\$name\compare_$key.png"
        }
    }
}

# Ui: only the cards, belt, Build Sheet and tooltip shots and their round 39 pairs (needs only the seam).
if ($Phase -eq 'Ui') { Write-Host "UI shots ready in $run"; return }

$perf = @('-heldcount','3','-crowd','110','-oldthreat','-startskills','bulwark,gravecircle,aegis')
Player $baseline 'r39_perf' 'knight' $perf
Player $current 'step8_perf' 'knight' ($perf + '-oldknight')
$t = foreach ($version in 'r39_perf','step8_perf') {
    $report = Get-Content -LiteralPath "$run\$version\bot\report.txt" -Raw
    if ($report -notmatch 'battle 1 \([^)]+\): fps average (\d+), 1% low (\d+)') { throw "Missing frame times for $version" }
    if ([int]$Matches[1] -lt 1 -or [int]$Matches[2] -lt 1) { throw "Invalid FPS for $version" }
    $meanMs=1000.0/[int]$Matches[1]; $p99Ms=1000.0/[int]$Matches[2]
    if ($report -notmatch 'fps while 100\+ alive: average \d+ over ([1-9]\d*) frames') { throw "$version never measured a crowd of 100" }
    [pscustomobject]@{player=$version;seed=1;meanMs=[math]::Round($meanMs,3);p99Ms=[math]::Round($p99Ms,3);heavyFrames=$Matches[1]}
}
$t | Export-Csv -NoTypeInformation -LiteralPath "$run\frame-time.csv"

Player $current 'effects' 'sorcerer' @('-lookproof','effects')
Player $current 'storm' 'sorcerer' @('-heldcount','3','-crowd','110','-lookproof','storm')
foreach ($heroName in 'knight','sorcerer') {
    Player $current "sound_$heroName" $heroName @('-heldcount','3','-crowd','110','-lookproof','sound')
}
& "$PSScriptRoot\Step8LookSoundReport.ps1" -Run $run

foreach ($heroName in 'knight','sorcerer') {
    $name = "video_$heroName"
    $record = [IO.Directory]::CreateDirectory("$run\$name\capture").FullName
    $skills = if ($heroName -eq 'knight') { 'rimesweep,shatterblow,gravequake,warcry' } else { 'lance,glyph,bloodray,redtide' }
    Player $current $name $heroName @('-heldcount','3','-startskills',$skills,'-startmax','-lookproof','video','-soundvideo',$record,'-soundvideosec','30','-soundvideostart','12')
    if ((Get-ChildItem -LiteralPath $record -Filter 'f_*.jpg' -File).Count -ne 900 -or !(Select-String -LiteralPath "$record\video.txt" -Pattern '^frames 900, audio sample frames [1-9]' -Quiet)) { throw "Incomplete capture in $record" }
    $ff = (Get-Command ffmpeg -CommandType Application).Source
    $meterPath = "$record\meter.txt"
    $probe = Start-Process -FilePath $ff -ArgumentList ('-hide_banner -nostdin -i "'+"$record\audio.wav"+'" -af volumedetect -f null NUL') -RedirectStandardError $meterPath -WindowStyle Hidden -Wait -PassThru
    if ($probe.ExitCode) { throw "Audio meter failed in $record" }
    $meter = Get-Content -LiteralPath $meterPath -Raw
    if ($meter -notmatch 'max_volume: ([-0-9.]+) dB' -or [double]$Matches[1] -lt -75) { throw "Silent PCM recording in $record" }
    $mp4 = "$run\$name\battle4.mp4"
    & ffmpeg -hide_banner -loglevel error -nostdin -n -framerate 30 -start_number 0 -i "$record\f_%05d.jpg" -i "$record\audio.wav" -t 30 -c:v libx264 -pix_fmt yuv420p -c:a aac -b:a 192k $mp4
    if ($LASTEXITCODE) { throw "Encoding failed for $name" }
    $info = & ffprobe -v error -show_entries 'stream=codec_type,nb_frames,duration,width,height' -of json $mp4 | ConvertFrom-Json
    $v = $info.streams | Where-Object codec_type -eq video
    $a = $info.streams | Where-Object codec_type -eq audio
    if (!$a -or $v.nb_frames -ne 900 -or $v.width -ne 1920 -or $v.height -ne 1080 -or [math]::Abs([double]$a.duration-30) -gt .04) { throw "Unexpected streams in $mp4" }
}
if (Select-String -LiteralPath "$run\sound-summary.txt" -Pattern '^(FAIL|REVIEW) ' -Quiet) {
    throw "Sound evidence needs review. All captures are in $run"
}
Write-Host "Proof files ready in $run"
