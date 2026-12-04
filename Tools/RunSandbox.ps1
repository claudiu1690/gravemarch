param(
    [ValidateSet('HeroPicker', 'Sorcerer', 'SorcererTest', 'SorcererLookTest')]
    [string]$Mode = 'Sorcerer'
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Split-Path -Parent $PSScriptRoot)).Path
$folder = Join-Path $project 'Builds\Sandbox'
$player = Join-Path $folder 'Gravemarch.exe'
if (-not (Test-Path -LiteralPath $player -PathType Leaf)) {
    throw 'Build the player with Gravemarch.CoreEditor.GMSandboxBuild.Player first.'
}
foreach ($running in Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) {
    if (!$running.Path -or $running.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\') {
        throw 'Protected player is running or its path cannot be verified.'
    }
}
$test = $Mode -in 'SorcererTest', 'SorcererLookTest'
$save = if ($test) { Join-Path $project "Temp\saves_sorc\$Mode" } else { Join-Path $folder 'save' }
[void][IO.Directory]::CreateDirectory($save)
$log = Join-Path $save 'player.log'
$arguments = @('-screen-fullscreen','0','-screen-width','1920','-screen-height','1080',
    '-savedir',('"{0}"' -f $save),'-logFile',('"{0}"' -f $log))
$flags = @{
    HeroPicker = '-sandboxpick'
    Sorcerer = '-sandboxsorc'
    SorcererTest = '-sandboxsorctest'
    SorcererLookTest = '-sandboxsorclooktest'
}
if ($flags.ContainsKey($Mode)) { $arguments += $flags[$Mode] }
if ($Mode -eq 'SorcererLookTest') {
    $skills = 'cleave','rimesweep','shatterblow','markingthrust','headsmansleap','rendingflurry','bonebreaker','gravequake','harvest'
    $originals = Join-Path $project 'docs\fx_preview'
    $referenceSave = Join-Path $project 'Temp\saves_sorc\KnightReferences'
    $referenceFrames = Join-Path $referenceSave 'fxtest'
    $builtAt = (Get-Item -LiteralPath $player).LastWriteTimeUtc
    $missingOriginal = @($skills | Where-Object { !(Test-Path -LiteralPath (Join-Path $originals "current_$_.png") -PathType Leaf) })
    $missingFrame = @($skills | Where-Object {
        $frame = Get-Item -LiteralPath (Join-Path $referenceFrames "current_$_.png") -ErrorAction SilentlyContinue
        !$frame -or !$frame.Length -or $frame.LastWriteTimeUtc -lt $builtAt
    })
    if ($missingOriginal.Count -and $missingFrame.Count) {
        [void][IO.Directory]::CreateDirectory($referenceSave)
        $referenceLog = Join-Path $referenceSave 'player.log'
        $knightArgs = @('-sandboxfxtest','-sorcreferences','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080',
            '-savedir',('"{0}"' -f $referenceSave),'-logFile',('"{0}"' -f $referenceLog))
        $knight = Start-Process -FilePath $player -WorkingDirectory $folder -ArgumentList $knightArgs -Wait -PassThru
        if ($knight.ExitCode -ne 0) { throw "Knight reference capture failed. See $referenceLog" }
    }
}
$runStarted = [DateTime]::UtcNow
$process = Start-Process -FilePath $player -WorkingDirectory $folder -ArgumentList $arguments -PassThru
if ($test) {
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw "$Mode failed with exit code $($process.ExitCode). See $log" }
    $rows = @(Select-String -LiteralPath $log -Pattern '^\[SorcFx\] .+ layers=[1-9]\d* missing=0$')
    if ($rows.Count -ne 13) { throw "$Mode logged $($rows.Count) successful spell rows. Expected 13. See $log" }
}
if ($Mode -eq 'SorcererLookTest') {
    $skills = 'bolt','lance','hoarfrost','glacierheart','witchmark','glyph','witchfall','bloodray','redtide','bloodstones','spikes','shards','charnelskull'
    $expected = @(
        'current_casts.tsv','redtide_distances.tsv','charnelskull_bounce.png','bolt_mastery_impact.png'
        'peaks_greyscale.png','peaks_with_knight_references.png','runes_1920x1080.png'
        'hero_pick_1920x1080.png','hero_pick_1280x720.png'
        for ($i = 0; $i -lt $skills.Count; $i++) {
            foreach ($suffix in '.png','_close.png') { 'skill_{0:00}_{1}{2}' -f $i,$skills[$i],$suffix }
        }
        foreach ($view in '22m','12m') {
            foreach ($glyph in 'a','b') { foreach ($phase in 'armed','sprung') { "glyph_${glyph}_${phase}_$view.png" } }
            foreach ($phase in 'before','push','150ms','500ms') { "redtide_${phase}_$view.png" }
        }
        foreach ($n in 0..15) { 'redtide_motion_{0:00}.png' -f $n }
        foreach ($n in 0..2) { "bolt_${n}_runes.png" }
        foreach ($domain in 'Frost','Hex','Blood','Bone') { "bolt_crowd_$domain.png" }
        foreach ($view in 'battle','close') {
            foreach ($n in 1..10) { 'gate_staff_{0:00}_{1}.png' -f $n,$view }
            foreach ($cast in 'spread','push','call_down','ray_in','staff_strike','throw') { "s_c_${cast}_$view.png" }
        }
        foreach ($n in 1..4) {
            "look_$n.png"
            "look_${n}_battle.png"
            foreach ($head in 0..12) { 'look_{0}_head_{1:00}.png' -f $n,$head }
        }
    )
    $shots = Join-Path $project 'docs\shots\sorc'
    foreach ($name in $expected) {
        $file = Get-Item -LiteralPath (Join-Path $shots $name) -ErrorAction SilentlyContinue
        if (!$file -or $file.Length -eq 0 -or $file.LastWriteTimeUtc -lt $runStarted) {
            throw "$Mode did not write $name during this run. See $log"
        }
    }
    if (Select-String -LiteralPath $log -Pattern '^NullReferenceException|^\[SorcCapture\]' -Quiet) {
        throw "$Mode logged a capture failure or null reference. See $log"
    }
    $movie = Join-Path $shots 'redtide_push.mp4'
    & ffmpeg -loglevel error -y -framerate 30 -start_number 0 -i (Join-Path $shots 'redtide_motion_%02d.png') -frames:v 16 -c:v libx264 -pix_fmt yuv420p $movie
    if ($LASTEXITCODE -ne 0 -or (Get-Item -LiteralPath $movie).Length -eq 0) { throw 'Red Tide clip encoding failed' }
    Write-Output "Verified $($expected.Count - 2) fresh PNGs, both TSVs and the Red Tide clip."
}
