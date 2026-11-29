param(
    [Parameter(Mandatory)][string]$Folder,
    [Parameter(Mandatory)][ValidateSet('sword','greatsword')][string]$Weapon,
    [switch]$Quick
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$leaf = if ($Quick) { 'knight_quick' } else { 'knight' }
$expected = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\docs\step8_proof\gate0\$leaf"))
if ((Resolve-Path -LiteralPath $Folder).ProviderPath -ne $expected) { throw 'Unexpected Gate 0 output folder.' }
$rows = @(Import-Csv -Delimiter ([char]9) -LiteralPath "$Folder\contacts_$Weapon.tsv")
if (@($rows | Group-Object technique,clip | Where-Object Count -ne 1).Count) { throw 'Gate 0 takes must be unique.' }
if (!$Quick -and $rows.Count -ne 18) { throw 'Expected 18 unique wave 1 and Red Harvest Gate 0 takes.' }
$font = [Drawing.Font]::new('Segoe UI',20,[Drawing.FontStyle]::Regular)
$big = [Drawing.Font]::new('Segoe UI',26,[Drawing.FontStyle]::Bold)
function Label($g,[string]$label,[int]$x,[int]$y,$f=$font,$brush=[Drawing.Brushes]::Ivory) { $g.DrawString($label,$f,$brush,$x,$y) }
# Six frames per camera row at 640x360, the contact frame always one of them.
$tileW = 640; $tileH = 360; $count = 6
$sheetW = $tileW * $count
# The battle camera is shown as its centre (the hero's half of the screen) so the body reads at sheet size.
$crop = [Drawing.Rectangle]::new(480,200,960,540)
try {
    foreach ($row in $rows) {
        if ($row.technique -notmatch '^[a-z]+$' -or $row.clip -notmatch '^[a-zA-Z0-9_]+$') { throw 'Unexpected take name' }
        $name = "$($row.technique)_$($row.clip)_$Weapon"
        $dir = Join-Path $Folder $name
        $frames = @(Get-ChildItem -LiteralPath $dir -Filter 'frame_???.jpg' -File)
        $closes = @(Get-ChildItem -LiteralPath $dir -Filter 'close_???.jpg' -File)
        if ($frames.Count -ne 90 -or $closes.Count -ne 90 -or $row.frames -ne '90') { throw "$name needs 90 battle and 90 close frames" }
        $hit = [int]$row.frame
        $show = [Collections.Generic.List[int]]::new()
        foreach ($n in 0,18,36,54,72,89) { $show.Add($n) }
        $nearest = ($show | Sort-Object { [Math]::Abs($_ - $hit) } | Select-Object -First 1)
        $show[$show.IndexOf($nearest)] = $hit
        $show = @($show | Sort-Object -Unique)
        $top = 44; $labelH = 32; $capH = 30
        $sheetH = $top + 2*($labelH + $tileH + $capH)
        $sheet = [Drawing.Bitmap]::new($sheetW, $sheetH)
        $g = [Drawing.Graphics]::FromImage($sheet)
        try {
            $g.Clear([Drawing.Color]::FromArgb(22,25,27))
            $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $lead = if ($row.technique -eq 'onslaught') { 'k_sprint_F into ' } else { '' }
            $tail = if ($row.follow -ne '-') { ' into ' + $row.follow } else { '' }
            Label $g "$($row.technique)   $lead$($row.clip)$tail   $Weapon      contact $($row.hit) s (frame $hit)     $($row.metric)     clip $($row.length) s" 8 4 $big
            $y1 = $top; $y2 = $top + $labelH + $tileH + $capH
            Label $g 'Battle camera (centre of the screen)' 8 $y1
            Label $g 'Close camera (low three-quarter, 3.4 m)' 8 $y2
            for ($i=0; $i -lt $show.Count; $i++) {
                $n = $show[$i]
                $x = $i*$tileW
                $image = [Drawing.Image]::FromFile(("{0}\frame_{1:d3}.jpg" -f $dir,$n))
                try {
                    if ($image.Width -ne 1920 -or $image.Height -ne 1080) { throw "Bad frame dimensions in $name" }
                    $g.DrawImage($image,[Drawing.Rectangle]::new($x,($y1+$labelH),$tileW,$tileH),$crop,[Drawing.GraphicsUnit]::Pixel)
                } finally { $image.Dispose() }
                $image = [Drawing.Image]::FromFile(("{0}\close_{1:d3}.jpg" -f $dir,$n))
                try {
                    $g.DrawImage($image,[Drawing.Rectangle]::new($x,($y2+$labelH),$tileW,$tileH))
                } finally { $image.Dispose() }
                $caption = if ($n -eq $hit) { "frame $n  CONTACT" } else { "frame $n" }
                $brush = if ($n -eq $hit) { [Drawing.Brushes]::Gold } else { [Drawing.Brushes]::Ivory }
                if ($n -eq $hit) {
                    $pen = [Drawing.Pen]::new([Drawing.Color]::Gold,4)
                    $g.DrawRectangle($pen,$x+2,$y1+$labelH+2,$tileW-4,$tileH-4); $g.DrawRectangle($pen,$x+2,$y2+$labelH+2,$tileW-4,$tileH-4); $pen.Dispose()
                }
                Label $g $caption ($x+6) ($y1+$labelH+$tileH) $font $brush
                Label $g $caption ($x+6) ($y2+$labelH+$tileH) $font $brush
            }
            $sheet.Save("$Folder\$name.png",[Drawing.Imaging.ImageFormat]::Png)
        } finally { $g.Dispose(); $sheet.Dispose() }
        & ffmpeg -hide_banner -loglevel error -nostdin -y -framerate 30 -start_number 0 -i "$dir\frame_%03d.jpg" -frames:v 90 -c:v libx264 -crf 19 -pix_fmt yuv420p -movflags +faststart "$Folder\$name.mp4"
        if ($LASTEXITCODE -ne 0) { throw "ffmpeg failed for $name" }
        & ffmpeg -hide_banner -loglevel error -nostdin -y -framerate 30 -start_number 0 -i "$dir\close_%03d.jpg" -frames:v 90 -c:v libx264 -crf 19 -pix_fmt yuv420p -movflags +faststart "$Folder\${name}_close.mp4"
        if ($LASTEXITCODE -ne 0) { throw "ffmpeg failed for $name close" }
    }
    # Put competing gestures beside one another, keeping each weapon in its own sheet.
    $waves = @(@('rimesweep','shatterblow','markingthrust','headsmansleap','rendingflurry','bonebreaker','gravequake','harvest'),
               @('rimestomp','doomingblow','warcry','onslaught'))
    $indexW = 3840
    for ($wave=0; $wave -lt 2; $wave++) {
        $list = @($waves[$wave] | Where-Object { $t = $_; @($rows | Where-Object technique -eq $t).Count })
        if (!$list.Count) { continue }
        $rowH = 340
        $index = [Drawing.Bitmap]::new($indexW,($list.Count*$rowH))
        $g = [Drawing.Graphics]::FromImage($index)
        try {
            $g.Clear([Drawing.Color]::FromArgb(22,25,27))
            $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            for ($i=0; $i -lt $list.Count; $i++) {
                $takes = @($rows | Where-Object technique -eq $list[$i])
                $colW = [int]($indexW / [Math]::Max(3,$takes.Count))
                for ($j=0; $j -lt $takes.Count; $j++) {
                    $take = $takes[$j]
                    $name = "$($take.technique)_$($take.clip)_$Weapon"
                    $image = [Drawing.Image]::FromFile("$Folder\$name.png")
                    try {
                        $h = [int]($colW * $image.Height / $image.Width)
                        Label $g "$($take.technique)    $($take.clip)    contact $($take.hit) s" ($j*$colW) ($i*$rowH)
                        $g.DrawImage($image,[Drawing.Rectangle]::new(($j*$colW),($i*$rowH+32),$colW,[Math]::Min($h,$rowH-34)))
                    } finally { $image.Dispose() }
                }
            }
            $index.Save("$Folder\index_wave$($wave+1)_$Weapon.png",[Drawing.Imaging.ImageFormat]::Png)
        } finally { $g.Dispose(); $index.Dispose() }
    }
} finally { $font.Dispose(); $big.Dispose() }
