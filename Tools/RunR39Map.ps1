param(
    [Parameter(Mandatory)][ValidateSet('Before','Shots','Persistence')][string]$Phase,
    [string]$Exe = ''   # round 39 merge: run a phase on another player of this project (e.g. Builds\Player_r39)
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).ProviderPath
$root = Join-Path $project 'docs\shots\round39\map'
$scratch = Join-Path $project ('Temp\r39_map\' + [guid]::NewGuid().ToString('N'))
$b2 = Join-Path $project 'Builds\Player_r38_mapui\Gravemarch.exe'
$r39 = if ($Exe) { (Resolve-Path -LiteralPath (Join-Path $project $Exe)).ProviderPath } else { Join-Path $project 'Builds\Player_r39_map\Gravemarch.exe' }
Add-Type -AssemblyName System.Drawing

function Folder([string]$path) {
    $full = [IO.Path]::GetFullPath($path)
    if (!$full.StartsWith($project + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Outside copy: $full" }
    for ($d = [IO.DirectoryInfo]::new($full); $null -ne $d; $d = $d.Parent) {
        if ($d.Exists -and ($d.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Linked path: $d" }
    }
    [void][IO.Directory]::CreateDirectory($full)
    return $full
}

function Launch([string]$exe, [string[]]$flags, [string]$save, [string]$log, [int]$width, [int]$height) {
    foreach ($p in Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) {
        if (!$p.Path -or $p.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\') {
            throw 'Protected player running or its path cannot be verified.'
        }
    }
    $launchArgs = @('-mapui','B','-popupwindow','-screen-fullscreen','0','-screen-width',$width,
        '-screen-height',$height,'-savedir',$save,'-logFile',$log) + $flags
    $quoted = $launchArgs | ForEach-Object { '"' + $_ + '"' }
    $player = Start-Process -FilePath $exe -ArgumentList $quoted -WorkingDirectory $project -PassThru -WindowStyle Normal
    if (!$player.WaitForExit(360000)) {
        $player.Kill()
        throw "Timed out running $exe. See $log"
    }
    if ($player.ExitCode -ne 0) { throw "Player exited $($player.ExitCode). See $log" }
    if (Select-String -LiteralPath $log -Pattern '(^|\] )(NullReferenceException|ArgumentException|InvalidOperationException|MissingReferenceException)|^\[Map UI\] (FAILED|TEXT FIT|CUT ROW|OVERLAP)') {
        throw "Player or layout check failed. See $log"
    }
}

function SeedSave([string]$save, [string[]]$held) {
    $data = [ordered]@{version=2; look=@{name='Marshal'}; mapSeed=10; taken=$held.Count; held=@('gallowgate') + $held}
    [IO.File]::WriteAllText((Join-Path $save 'gravemarch_save.json'), ($data | ConvertTo-Json -Depth 4))
}

function VerifyFrame([string]$path, [int]$w, [int]$h, [datetime]$since) {
    $file = Get-Item -LiteralPath $path
    if ($file.LastWriteTimeUtc -lt $since) { throw "Stale capture: $path" }
    # Full-frame sRGB luma on a 0..255 scale. Compare channel extrema separately:
    # a uniform blue frame has three different channel values but is still flat.
    $format = '%w|%h|%[fx:255*(0.2126*mean.r+0.7152*mean.g+0.0722*mean.b)]|%[fx:(maxima.r==minima.r)&&(maxima.g==minima.g)&&(maxima.b==minima.b)]'
    $stats = & magick $file.FullName -alpha off -colorspace sRGB -precision 15 -format $format info:
    if ($LASTEXITCODE -ne 0) { throw "Cannot read capture: $path" }
    $values = $stats -split '\|'
    if ($values.Length -ne 4 -or $values[0] -ne "$w" -or $values[1] -ne "$h") { throw "Wrong size or invalid capture: $path" }
    $mean = [double]::Parse($values[2], [Globalization.CultureInfo]::InvariantCulture)
    if ($mean -lt 8) { throw "Dark capture (mean $mean/255): $path" }
    if ($values[3] -ne '0') { throw "Single-colour capture: $path" }
}

function Pair([string]$before, [string]$after, [string]$target, [string]$province) {
    $left = [Drawing.Bitmap]::new($before)
    $right = [Drawing.Bitmap]::new($after)
    try {
        if ($left.Size -ne $right.Size) { throw "Different frame sizes: $before and $after" }
        $sheet = [Drawing.Bitmap]::new(2 * $left.Width, $left.Height + 34)
        $g = [Drawing.Graphics]::FromImage($sheet)
        $font = [Drawing.Font]::new('Segoe UI', 14)
        try {
            $g.Clear([Drawing.Color]::FromArgb(40,29,21))
            $g.DrawString("Round 38 B2   |   $province", $font, [Drawing.Brushes]::Wheat, 10, 4)
            $g.DrawString("Round 39   |   $province", $font, [Drawing.Brushes]::Wheat, $left.Width + 10, 4)
            $g.DrawImageUnscaled($left, 0, 34)
            $g.DrawImageUnscaled($right, $left.Width, 34)
            $sheet.Save($target, [Drawing.Imaging.ImageFormat]::Png)
        } finally { $font.Dispose(); $g.Dispose(); $sheet.Dispose() }
    } finally { $right.Dispose(); $left.Dispose() }
}

# Each save's first attackable province is the one the unchanged player's Continue button selects.
$route = @('redwater','cinderwick','emberford','brandholt','vesper_abbey')
$heldByCase = [ordered]@{early=@(); second=@('redwater'); muster=@('cold_harrow','redwater'); fifth=$route[0..3]; risks=$route}
$frames = @{
    early=@('battle_1'); second=@('battle_2'); muster=@('muster','muster_hover'); fifth=@('battle_5')
    risks=@('army_hover','event_hover','army_mark','army_mark_hover','risks_off','no_shrine_hover','no_shrine_on','two_captains_hover','risks_on')
    save=@('choice_saved'); reload=@('choice_reloaded')
}
foreach ($width in 1920,1280) {
    $height = if ($width -eq 1920) { 1080 } else { 720 }
    $size = "$($width)x$height"
    $cases = if ($Phase -eq 'Persistence') { 'save','reload' } else { $heldByCase.Keys }
    foreach ($case in $cases) {
        $province = if ($case -eq 'muster') { 'blackfen' } else { 'cold_harrow' }
        $saveName = if ($Phase -eq 'Persistence') { 'plan' } else { $case }
        $save = Folder (Join-Path $scratch "$size\$saveName")
        $start = [datetime]::UtcNow
        if ($Phase -eq 'Before') {
            $out = Folder (Join-Path $root "before\$size\$case")
            SeedSave $save $heldByCase[$case]
            $log = Join-Path $out 'player.log'
            # The R38 continue runner exits on its own. Its Rounds UI observer names the selected province.
            Launch $b2 @('-endingcontinue',$out,'-uishots',$out,'-uirounds') $save $log $width $height
            if (!(Select-String -LiteralPath $log -SimpleMatch 'after Continue: flow ConquestMap')) { throw "Continue failed: $log" }
            VerifyFrame (Join-Path $out "rounds_card_$province.png") $width $height $start
            VerifyFrame (Join-Path $out 'cont_a_after_continue.png') $width $height $start
        } else {
            $out = Folder (Join-Path $root "$Phase\$size\$case")
            $before = Join-Path $root "before\$size\$case\cont_a_after_continue.png"
            $flags = @('-mapr39shots',$out,'-mapr39case',$case)
            if ($Phase -eq 'Shots') {
                VerifyFrame $before $width $height ([datetime]::MinValue)
                SeedSave $save $heldByCase[$case]
                $flags += '-mapfake'
            } elseif ($case -eq 'save') { SeedSave $save $route }
            $log = Join-Path $out 'player.log'
            Launch $r39 $flags $save $log $width $height
            if (!(Select-String -LiteralPath $log -SimpleMatch "[Map UI] R39 PASS $case")) { throw "Missing pass: $log" }
            foreach ($name in $frames[$case]) {
                if ($case -in 'risks','save','reload') {
                    $receipt = [regex]::Escape("[Map UI] R39 CLEAR $name |") + ' .*text gap [1-9]\d*px, chip gap [1-9]\d*px$'
                    if (!(Select-String -LiteralPath $log -Pattern $receipt)) {
                        throw "Expected positive text and chip gaps above Attack art for $name. See $log"
                    }
                }
                $after = Join-Path $out "$name.png"
                VerifyFrame $after $width $height $start
                if ($Phase -eq 'Shots') {
                    $pairs = Folder (Join-Path $root "pairs\$size")
                    Pair $before $after (Join-Path $pairs "$name.png") $province
                }
            }
        }
        Write-Output "$Phase PASS $size $case ($province)"
    }
}
