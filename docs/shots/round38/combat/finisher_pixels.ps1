# Project the logged torso into each captured RGB image. Sample in metres to follow camera shake and zoom.
function Get-SwingPixels([string]$Dir, [string]$Move, [string]$Attempt) {
    Add-Type -AssemblyName System.Drawing
    $blocks = [IO.File]::ReadAllText((Join-Path $Dir 'swing_frames.log')) -split '(?m)(?=^FRAME )'
    $num = '([-.\d]+)'
    $vec = "\($num, $num, $num\)"
    $rad = [Math]::PI / 180
    foreach ($block in $blocks) {
        if ($block -notmatch "^FRAME ($($Move)_$($Attempt)_\d+\.png) ") { continue }
        $file = $Matches[1]
        $contact = $block -match 'groundContactTime=(?!-)[\d.]+'
        if ($block -notmatch "camera=$vec angles=$vec fov=$num") { throw "Missing camera for $file" }
        $cx,$cy,$cz,$pitch,$yaw,$roll,$fov = foreach ($i in 1..7) { [double]::Parse($Matches[$i],[cultureinfo]::InvariantCulture) }
        if ($block -notmatch "(?m)^  renderer=[^\r\n]*10TORS[^\r\n]* active=True enabled=True [^\r\n]*bounds=Center: $vec") {
            throw "Missing visible torso bounds for $file"
        }
        $dx = [double]$Matches[1]-$cx
        $dy = [double]$Matches[2]-$cy
        $dz = [double]$Matches[3]-$cz
        $y = $yaw*$rad
        $p = $pitch*$rad
        $r = $roll*$rad
        $forward = $dx*[Math]::Sin($y)+$dz*[Math]::Cos($y)
        $right = $dx*[Math]::Cos($y)-$dz*[Math]::Sin($y)
        $up = $dy*[Math]::Cos($p)+$forward*[Math]::Sin($p)
        $depth = $forward*[Math]::Cos($p)-$dy*[Math]::Sin($p)
        $bmp = [Drawing.Bitmap]::new((Join-Path $Dir $file))
        try {
            $scale = $bmp.Height / (2*[Math]::Tan($fov*$rad/2)*$depth)
            $sx = $bmp.Width/2 + ($right*[Math]::Cos($r)+$up*[Math]::Sin($r))*$scale
            $sy = $bmp.Height/2 - ($up*[Math]::Cos($r)-$right*[Math]::Sin($r))*$scale
            $w = [int]([math]::Round(.30*$scale))
            $h = [int]([math]::Round(.44*$scale))
            $box = [Drawing.Rectangle]::new([int]($sx-$w/2),[int]($sy-$h/2),$w,$h)
            if ($w -lt 16 -or $h -lt 16 -or $box.Left -lt 0 -or $box.Right -gt $bmp.Width -or
                $box.Top -lt 0 -or $box.Bottom -gt $bmp.Height) { throw "Unusable torso projection for $file" }
            $bits = $bmp.LockBits($box,[Drawing.Imaging.ImageLockMode]::ReadOnly,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
            try {
                $row = [byte[]]::new($w*3)
                $luma = [int[]]::new($w*$h)
                for ($j=0; $j -lt $h; $j++) {
                    [Runtime.InteropServices.Marshal]::Copy([IntPtr]::Add($bits.Scan0,$j*$bits.Stride),$row,0,$row.Length)
                    for ($i=0; $i -lt $w; $i++) {
                        $k = 3*$i
                        $luma[$j*$w+$i] = ($row[$k]+2*$row[($k+1)]+$row[($k+2)]) -shr 2
                    }
                }
            } finally { $bmp.UnlockBits($bits) }
            # Count a dark cell flanked by two brighter pixels. Plain dark cloth and one-sided edges score low.
            $cells = 0
            for ($j=3; $j -lt $h-3; $j++) {
                for ($i=3; $i -lt $w-3; $i++) {
                    $k = $j*$w+$i
                    $v = $luma[$k]
                    if ($v -le 28 -and (($luma[($k-3)] -gt $v+32 -and $luma[($k+3)] -gt $v+32) -or
                        ($luma[($k-3*$w)] -gt $v+32 -and $luma[($k+3*$w)] -gt $v+32))) { $cells++ }
                }
            }
            [pscustomobject]@{Frame=$file; Contact=$contact; X=$box.X; Y=$box.Y; Width=$w; Height=$h;
                AlternationPct=[math]::Round(100*$cells/(($w-6)*($h-6)),3)}
        } finally { $bmp.Dispose() }
    }
}

function Assert-SwingPixels($Light, $Finish) {
    $contact = @($Finish | Where-Object Contact | Sort-Object AlternationPct -Descending)
    if ($Light.Count -lt 10 -or $contact.Count -lt 9) { throw 'Incomplete light or impact pixel window' }
    $lightPeak = ($Light | Measure-Object AlternationPct -Maximum).Maximum
    $impactTop3 = ($contact | Select-Object -First 3 | Measure-Object AlternationPct -Average).Average
    # The retained failed run measured 0.446% light peak, 5.219% contact peak, 3.772% contact top-three mean.
    $limit = [Math]::Min(1.8, [Math]::Max(1.2,$lightPeak + .75))
    Write-Host ('Torso alternation: light peak {0:F3}%, impact peak {1:F3}%, impact top-three {2:F3}% (limit {3:F3}%)' -f
        $lightPeak,$contact[0].AlternationPct,$impactTop3,$limit)
    if ($impactTop3 -gt $limit -or $contact[0].AlternationPct -gt 2.5) {
        throw "Impact dither exceeds the torso pixel limit. Inspect $($contact[0].Frame) and swing_pixels.csv."
    }
}
