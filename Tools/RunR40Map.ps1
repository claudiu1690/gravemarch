param(
    [Parameter(Mandatory)][ValidateSet('Before','After')][string]$Phase,
    [ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Review = 'phase2'
)
$ErrorActionPreference = 'Stop'
$lane = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).ProviderPath
# The lane's prepared base includes Core A's additive HudBoss seam. Its map
# sources and art are identical to the owner's round 39 release.
$revision = 'cdc1ae2efdaf829078591fb7ad62758d031e001d'
$sizes = @(1920,1280)
$cases = [ordered]@{
    early = @('battle_1','footer','controller_footer')
    vault = @('battle_5_details','battle_5_vault','battle_5_domains')
    loss = @('one_skull','two_skulls','one_loss_card','loss_report','loss_tag','loss_card','selected_loss_key','loss_key')
    cards = @('domain_unlock','tag_hover','unlock_hover','domain_points_hover','chest_reward_hover','vault_reward_hover',
        'champion','lord','boss','army','event','risks_on','risk_hover')
    layout_a = @('alternate_card')
    layout_c = @('alternate_card')
}
function Local([string]$relative) {
    $full = [IO.Path]::GetFullPath([IO.Path]::Combine($lane, $relative))
    if (!$full.StartsWith($lane + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Outside lane: $full" }
    for ($item = $full; $item; $item = [IO.Path]::GetDirectoryName($item)) {
        if ((Test-Path -LiteralPath $item) -and ((Get-Item -Force -LiteralPath $item).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Linked proof path: $item"
        }
    }
    return $full
}
function Folder([string]$relative) {
    $full = Local $relative
    [void][IO.Directory]::CreateDirectory($full)
    return $full
}
function CheckPlayers {
    foreach ($p in Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) {
        if (!$p.Path -or $p.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\') {
            throw 'Protected player running or its path cannot be verified.'
        }
    }
}
function BuildPlayer([string]$method, [string]$name) {
    CheckPlayers
    $log = "docs\shots\round40\map\$Review\$name\build.log"
    $null = Local $log
    $null = Local "Temp\r40_map_editor\$name"
    $build = if ($name -eq 'before') { 'Player_r40_map_before' } else { 'Player_r40_map' }
    $null = Local "Builds\$build\Gravemarch.exe"
    & "$lane\Tools\RunUnity.ps1" -projectPath $lane -Method $method -Log $log -SaveDir "Temp\r40_map_editor\$name"
    $receipt = Select-String -LiteralPath (Join-Path $lane $log) -Pattern "^\[GMCoreBuild\] player Succeeded, .*?, 0 errors, into Builds/$build/Gravemarch.exe"
    if (!$receipt) { throw "Missing successful build receipt: $log" }
}
function BuildBefore {
    # Keep the prepared Unity project and its imported art. Replace only these eight
    # presentation files for the duration of the build. All proof code is common.
    $presentation = @('GMConquestClassic','GMConquestClassicCard','GMConquestLayouts','GMConquestProvinces','GMConquestUI',
        'GMMapScreen','GMMapWords','GMRuleMarkers') | ForEach-Object { "Assets/Gravemarch/UI/Scripts/$_.cs" }
    $proof = @('Assets/Gravemarch/UI/Scripts/GMMapShots.cs', 'Assets/Gravemarch/UI/Scripts/GMMapShotsR40.cs',
        'Assets/Gravemarch/UI/Scripts/GMMapShotsR39.cs','Assets/Gravemarch/UI/Scripts/GMMapShotsR40Cards.cs',
        'Assets/Gravemarch/UI/Editor/GMR40Map.cs')
    $allowed = @($presentation) + $proof + @($proof | ForEach-Object { "$_.meta" })
    $changed = @(git -C $lane diff --name-only $revision -- Assets Packages ProjectSettings)
    if ($LASTEXITCODE) { throw "Cannot read the round 39 revision $revision" }
    $new = @(git -C $lane ls-files --others --exclude-standard -- Assets Packages ProjectSettings)
    if ($LASTEXITCODE) { throw 'Cannot check baseline inputs.' }
    $other = @(@($changed + $new) | Where-Object { $_ -notin $allowed })
    if ($other.Count) { throw "Baseline differs outside the map changes: $($other -join ', ')" }
    CheckPlayers
    foreach ($editor in Get-CimInstance Win32_Process -Filter "Name='Unity.exe'") {
        if (!$editor.CommandLine -or $editor.CommandLine.IndexOf($lane, [StringComparison]::OrdinalIgnoreCase) -ge 0) {
            throw 'Close the editor for this lane before building the baseline.'
        }
    }
    # Logs survives a Unity shutdown. Each atomic replacement retains the working
    # bytes even if the shell is interrupted. Never replace a concurrent edit.
    $work = Folder ("Logs\r40_map_baseline\" + [guid]::NewGuid().ToString('N'))
    $zip = Join-Path $work 'round39.zip'
    & git -C $lane archive --format=zip "--output=$zip" $revision -- $presentation
    if ($LASTEXITCODE) { throw 'Cannot export round 39 map sources.' }
    Expand-Archive -LiteralPath $zip -DestinationPath $work
    $files = foreach ($path in $presentation) {
        $live = Local $path
        $original = Join-Path $work $path
        $slot = Join-Path $work ([IO.Path]::GetFileName($path))
        [pscustomobject]@{ live=$live; original=$original; backup="$slot.working"; oldHash=(Get-FileHash $original).Hash; newHash=(Get-FileHash $live).Hash }
    }
    $files | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $work 'files.json') -Encoding UTF8
    Write-Host "Baseline $revision. Source recovery manifest: $work\files.json"
    try {
        foreach ($f in $files) {
            if ((Get-FileHash $f.live).Hash -ne $f.newHash) { throw "Changed before baseline build: $($f.live)" }
            [IO.File]::Replace($f.original, $f.live, $f.backup)
            if ((Get-FileHash $f.live).Hash -ne $f.oldHash -or (Get-FileHash $f.backup).Hash -ne $f.newHash) {
                throw "Baseline source verification failed: $($f.live)"
            }
        }
        BuildPlayer 'GMR40Map.Before' 'before'
    } finally {
        $conflicts = @()
        foreach ($f in $files) {
            if (!(Test-Path -LiteralPath $f.backup)) { continue }
            if ((Get-FileHash $f.live).Hash -ne $f.oldHash -or (Get-FileHash $f.backup).Hash -ne $f.newHash) {
                $conflicts += $f.live
                continue
            }
            [IO.File]::Copy($f.backup, "$($f.backup).restore")
            [IO.File]::Replace("$($f.backup).restore", $f.live, "$($f.backup).round39")
            if ((Get-FileHash $f.live).Hash -ne $f.newHash) { $conflicts += $f.live }
        }
        if ($conflicts.Count) { throw "Source changed during build. Recovery manifest $work\files.json. Inspect: $conflicts" }
    }
    Write-Host 'Baseline sources verified. Eight working map sources restored byte-for-byte.'
}
function Seed([string]$dir, [string]$case) {
    $data = [ordered]@{version=2; look=@{name='Marshal'}; mapSeed=10; taken=0; held=@('gallowgate')}
    if ($case -eq 'vault') {
        $data.taken = 4
        $data.held += @('redwater','cinderwick','emberford','brandholt')
        $data.rolls = @('redwater|Treasure|Blood|Bone|2|1','cinderwick|Treasure|Frost|Hex|2|1','cold_harrow|Treasure|Bone|Hex|2|1')
    }
    if ($case -eq 'cards') {
        $data.taken = 5
        $data.unlockAll = $true
        $data.held += @('redwater','cinderwick','emberford','brandholt','scorchmoor')
        $data.rolls = @('cold_harrow|Treasure|Hex|Bone|2|1','redwater|Treasure|Blood|Bone|2|1',
            'cinderwick|Treasure|Frost|Hex|2|1','emberford|Treasure|Blood|Frost|2|1',
            'brandholt|Lord|Frost|Bone|2|1','scorchmoor|Treasure|Blood|Bone|2|1')
        $data.provincePlans = @('cold_harrow|The Flood|Second Surge|')
        $data.sigils = @('frost')
    }
    [IO.File]::WriteAllText((Join-Path $dir 'gravemarch_save.json'), ($data | ConvertTo-Json -Depth 4))
}
function CheckImage([string]$path, [int]$width, [int]$height, [datetime]$started) {
    if ((Get-Item -LiteralPath $path).LastWriteTimeUtc -lt $started) { throw "Stale frame: $path" }
    $fmt = '%w|%h|%[fx:255*(0.2126*mean.r+0.7152*mean.g+0.0722*mean.b)]|%[fx:(maxima.r==minima.r)&&(maxima.g==minima.g)&&(maxima.b==minima.b)]'
    $stats = & magick $path -alpha off -colorspace sRGB -format $fmt info:
    if ($LASTEXITCODE) { throw "Unreadable PNG: $path" }
    $v = $stats -split '\|'
    if ($v.Count -ne 4 -or $v[0] -ne "$width" -or $v[1] -ne "$height" -or $v[3] -ne '0' -or
        [double]::Parse($v[2], [Globalization.CultureInfo]::InvariantCulture) -lt 8) { throw "Wrong dimensions or blank frame: $path ($stats)" }
}
function RunShots([string]$pass) {
    $build = if ($pass -eq 'before') { 'Player_r40_map_before' } else { 'Player_r40_map' }
    $exe = Local "Builds\$build\Gravemarch.exe"
    $scratch = "Temp\r40_map\" + [guid]::NewGuid().ToString('N')
    $records = @()
    foreach ($w in $sizes) {
        $h = if ($w -eq 1920) { 1080 } else { 720 }
        foreach ($case in $cases.Keys) {
            $size = "${w}x$h"
            $save = Folder "$scratch\$size\$case"
            $out = Folder "$target\$pass\$size\$case"
            $log = Local "$out\player.log"
            $map = switch ($case) { layout_a {'A'} layout_c {'C'} default {'B'} }
            $fixture = if ($map -eq 'B') { $case } else { 'alternate' }
            Seed $save $case
            $flags = @('-mapui',$map,'-popupwindow','-screen-fullscreen','0','-screen-width',$w,'-screen-height',$h,
                '-savedir',$save,'-logFile',$log,'-mapr40shots',$out,'-mapr40case',$fixture)
            if ($pass -eq 'before') { $flags += '-r40before' }
            CheckPlayers
            $start = [datetime]::UtcNow
            $player = Start-Process -FilePath $exe -WorkingDirectory $lane -ArgumentList ($flags | ForEach-Object { '"' + $_ + '"' }) -WindowStyle Normal -PassThru
            if (!$player.WaitForExit(300000)) { $player.Kill(); $player.WaitForExit(); throw "Timed out: $log" }
            if ($player.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch "[Map UI] R40 PASS $pass $fixture $map $size") -or
                (Select-String -LiteralPath $log -Pattern '^\[Map UI\] FAILED|^\w*Exception:')) { throw "Player proof failed: $log" }
            $state = @(Select-String -LiteralPath $log -Pattern '^\[Map UI\] R40 state ' | ForEach-Object { $_.Line }) -join '|'
            if (!$state) { throw "No fixture receipt: $log" }
            if ($pass -eq 'after') {
                $fit = @(Select-String -LiteralPath $log -Pattern '^\[MapFit\] ')
                if (!$fit.Count -or @($fit | Where-Object { $_.Line -notmatch ' fits=true$' }).Count) { throw "Missing or failed text-fit receipt: $log" }
                if ($case -eq 'cards') {
                    $summary = Select-String -LiteralPath $log -Pattern '^\[Map UI\] R40 fit complete provinces=(\d+) domains=4 states=2 lines=(\d+)$'
                    $sites = @(Select-String -LiteralPath $log -Pattern '^\[Map UI\] R40 fit province ')
                    if (!$summary -or $sites.Count -ne [int]$summary.Matches[0].Groups[1].Value -or
                        $fit.Count -ne [int]$summary.Matches[0].Groups[2].Value) { throw "Incomplete province fit sweep: $log" }
                    foreach ($domain in @('Frost','Hex','Blood','Bone')) {
                        foreach ($stateName in @('on','off')) {
                            if (!($fit | Where-Object { $_.Line.EndsWith(" $domain chip $stateName fits=true") })) { throw "Missing $domain $stateName at $size" }
                        }
                    }
                }
            }
            foreach ($frame in $cases[$case]) {
                $key = "$size/$case/$frame"
                $png = Join-Path $out "$frame.png"
                CheckImage $png $w $h $start
                $records += [pscustomobject]@{key=$key; sha256=(Get-FileHash $png).Hash; state=$state}
                if ($pass -eq 'after') {
                    $left = Local "$target\before\$size\$case\$frame.png"
                    $original = @($baseline | Where-Object key -eq $key)
                    if ($original.Count -ne 1 -or $original[0].state -ne $state -or $original[0].sha256 -ne (Get-FileHash $left).Hash) {
                        throw "Unmatched before capture: $key"
                    }
                    $pair = Join-Path (Folder "$target\pairs\$size\$case") "$frame.png"
                    & magick $left $png +append $pair
                    if ($LASTEXITCODE) { throw "Pair failed: $pair" }
                    CheckImage $pair (2*$w) $h $start
                }
            }
            Write-Host "$pass PASS $size $case ($($cases[$case].Count) frames)"
        }
    }
    $records | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $target "$pass.json") -Encoding UTF8
}

$target = Folder "docs\shots\round40\map\$Review"
$manifest = Join-Path $target 'before.json'
$mutex = New-Object Threading.Mutex($false, ('Local\R40Map_' + $lane.Replace(':','_').Replace('\','_')))
try {
    try { $locked = $mutex.WaitOne(0) } catch [Threading.AbandonedMutexException] { $locked = $true }
    if (!$locked) { throw 'Another round 40 map proof is running in this lane.' }
    Get-Command magick -ErrorAction Stop | Out-Null
    if ($Phase -eq 'Before') {
        if (Test-Path -LiteralPath $manifest) { throw 'This review already has a verified baseline. Use After or a fresh -Review name.' }
        BuildBefore
        RunShots 'before'
    } else {
        $baseline = Get-Content -Raw -LiteralPath $manifest | ConvertFrom-Json
        $expected = ($cases.Values | ForEach-Object { $_.Count } | Measure-Object -Sum).Sum * $sizes.Count
        if ($baseline.Count -ne $expected) { throw "Expected $expected verified before frames." }
        BuildPlayer 'GMR40Map.Player' 'after'
        RunShots 'after'
    }
} finally {
    if ($locked) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
