# Step 8A fix 2 | Opus player proof

Run the block once in Windows PowerShell on the idle proof machine. It builds `Builds\Player_8A` with `Player8A`, runs the fixed cases, then launches the existing round 40 comparison player in its own copy. Each player exits before the next launch. The block prints both proof directories and makes full-resolution Inventory comparisons with the review images on the left.

```powershell
$ErrorActionPreference = 'Stop'
$root = 'E:\Projects\Gravemarch'
$legacy = 'E:\Projects\Gravemarch_lanes\inventory'
$exe = "$root\Builds\Player_8A\Gravemarch.exe"
$oldExe = "$legacy\Builds\Player_step8_seam\Gravemarch.exe"
$tag = 'fix2_' + [guid]::NewGuid().ToString('N')
$out = "$root\docs\step8_proof\8a\$tag"
$old = "$legacy\docs\step8_proof\8a\$tag\cold_r40"
Set-Location -LiteralPath $root
Add-Type -AssemblyName System.Drawing

function Idle {
    if (Get-Process -Name Unity,Gravemarch -ErrorAction SilentlyContinue) {
        throw 'A Unity editor or Gravemarch player is running. Use the idle machine.'
    }
}
function New-ProofDirectory($path) { [void][IO.Directory]::CreateDirectory($path) }
function Receipt($file, $pattern) {
    if (!(Select-String -LiteralPath $file -Pattern $pattern -Quiet)) { throw "Missing $pattern in $file" }
}
function Picture($path, $w = 1920, $h = 1080) {
    $img = [Drawing.Image]::FromFile($path)
    try {
        if ($img.Width -ne $w -or $img.Height -ne $h -or $img.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid) {
            throw "Expected a $w x $h PNG at $path"
        }
    } finally { $img.Dispose() }
}
function Player($copy, $binary, $case, [string[]]$flags, $w = 1920, $h = 1080) {
    Idle
    New-ProofDirectory "$case\bot"
    New-ProofDirectory "$case\save"
    $av = @('-autotest',"$case\bot",'-savedir',"$case\save",'-logFile',"$case\player.log",
        '-screen-fullscreen','0','-screen-width',"$w",'-screen-height',"$h") + $flags
    $quoted = @($av | ForEach-Object { '"' + $_ + '"' })
    [IO.File]::WriteAllText("$case\launch.txt",('"' + $binary + '" ' + ($quoted -join ' ')))
    $proc = Start-Process -FilePath $binary -WorkingDirectory $copy -ArgumentList $quoted -PassThru
    if (!$proc.WaitForExit(1800000)) { throw "Player still running. Inspect $case\player.log" }
    if ($proc.ExitCode -ne 0) { throw "Player exited $($proc.ExitCode). Inspect $case\player.log" }
    if (Select-String -LiteralPath "$case\player.log" -Pattern '^\w*Exception\b|^Unhandled Exception|battle wall-clock timeout|TIMEOUT waiting for' -Quiet) {
        throw "Inspect $case\player.log"
    }
}
function FadeFrames($case, $scene, [int[]]$seconds) {
    $lines = @(Select-String -LiteralPath "$case\player.log" -Pattern '^\[Fade\] shot=' | ForEach-Object Line)
    foreach ($line in $lines) {
        if ($line -notmatch ' actorViolations=0 ' -or !$line.Contains(" scene=$scene ")) { throw $line }
        Picture (Join-Path "$case\fade" ($line -replace '^.* file=',''))
        Write-Host $line
    }
    foreach ($t in $seconds) {
        $label = 't{0:D3}' -f $t
        $row = @($lines | Where-Object { $_.StartsWith("[Fade] shot=$label ") })
        if ($row.Count -ne 1 -or $row[0] -notmatch ' battle=([\d.]+) step=([\d.]+) ') { throw "Missing $label in $case" }
        $actual = [double]::Parse($Matches[1],[Globalization.CultureInfo]::InvariantCulture)
        $step = [double]::Parse($Matches[2],[Globalization.CultureInfo]::InvariantCulture)
        if ($actual -lt $t -or $actual -gt $t + $step + .002) { throw "Wrong battle time in $($row[0])" }
    }
}
function CompareUI($before, $after, $dest, $w, $h) {
    Picture $before $w $h
    Picture $after $w $h
    $left = [Drawing.Image]::FromFile($before)
    $right = [Drawing.Image]::FromFile($after)
    $pair = [Drawing.Bitmap]::new(2 * $w, $h)
    $g = [Drawing.Graphics]::FromImage($pair)
    try {
        $g.DrawImageUnscaled($left,0,0)
        $g.DrawImageUnscaled($right,$w,0)
        $pair.Save($dest,[Drawing.Imaging.ImageFormat]::Png)
    } finally { $g.Dispose(); $pair.Dispose(); $right.Dispose(); $left.Dispose() }
    Picture $dest (2 * $w) $h
}

$lock = [Threading.Mutex]::new($false,'Global\Gravemarch_OneGame')
try { [void]$lock.WaitOne() } catch [Threading.AbandonedMutexException] {}
try {
    Idle
    New-ProofDirectory $out
    Write-Host "Fixed proof $out"
    Write-Host "Round 40 proof $old"
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$root\Tools\RunUnity.ps1" -projectPath $root -Method Gravemarch.CoreEditor.GMStep8Seam.Player8A -SaveDir "$out\editor_save" -Log "$out\build.log"
    if ($LASTEXITCODE) { throw "8A build failed. See $out\build.log" }
    Receipt "$out\build.log" '^\[GMCoreBuild\] player Succeeded, .* 0 errors, into Builds/Player_8A/Gravemarch.exe'

    $coldArgs = @('-battles','1','-autotestProvince','cold_harrow','-heldcount','3','-startlevel','28','-plan','bone','-autoaim','-camzoom','1')
    $sword = @('-seed','41','-weapon','sword','-gear','soldiers_sword:0,bonewardens_mail:0,gravediggers_gauntlets:0')
    $great = @('-seed','73','-weapon','greatsword','-gear','executioners_greatsword:0,bonewardens_mail:0,gravediggers_gauntlets:0')
    $knight = @('-hero','knight','-knightnumbers','-knightshots')

    $cold = "$out\cold_sword"
    Player $root $exe $cold ($coldArgs + $sword + $knight + @('-technique','rimesweep','-fadeshots',"$cold\fade",'-fadetimes','0,1,3,6,46'))
    Receipt "$cold\bot\report.txt" '^errors: 0'
    Receipt "$cold\player.log" '^\[GM\] Hold Cold Harrow: start corner 2 of 3'
    FadeFrames $cold 'Battle_ColdHarrow' @(0,1,3,6,46)

    $leap = "$out\cold_greatsword"
    Player $root $exe $leap ($coldArgs + $great + $knight + @('-technique','headsmansleap','-fadeshots',"$leap\fade",'-fadetimes','6,273,274'))
    Receipt "$leap\bot\report.txt" '^errors: 0'
    Receipt "$leap\player.log" '^\[KnightShot\] headsmansleap '
    Picture "$leap\bot\headsmansleap.png"
    Picture "$leap\bot\headsmansleap_b.png"
    FadeFrames $leap 'Battle_ColdHarrow' @(6,273,274)

    $abbey = "$out\vesper_abbey"
    Player $root $exe $abbey (@('-battles','1','-autotestProvince','vesper_abbey','-hero','knight','-plan','bone','-autoaim','-campass',
        '-fadeshots',"$abbey\fade",'-fadetimes','1,6,12') + $sword)
    Receipt "$abbey\bot\campass.txt" '^camera pass done: [1-6] pieces x 2 views'
    FadeFrames $abbey 'Battle_VesperAbbey' @(1,6,12)

    foreach ($w in 1280,1920) {
        $h = if ($w -eq 1280) { 720 } else { 1080 }
        $inv = "$out\inventory_$w"
        Player $root $exe $inv @('-inventoryshots',$inv,'-inventorymode','full','-seed','8037','-battles','1','-mapui','B',
            '-geartier','3','-hero','knight','-gear','marshals_longsword:0,fenwalker_boots:0') $w $h
        Receipt "$inv\player.log" "^\[InventoryProof\] PASS mode=full size=$($w)x$($h) shots=23$"
        Receipt "$inv\player.log" '^\[InventoryProof\] rarity_2 Damage gap=.*px value='
        foreach ($view in 'rarity_2','spoils') {
            CompareUI "$root\docs\step8_proof\8a\20261129_080925\inventory_$w\$view.png" "$inv\$view.png" "$inv\compare_$view.png" $w $h
        }
    }

    # The installed comparison executable uses the stock round 40 bot and camera probe.
    Player $legacy $oldExe $old ($coldArgs + $sword + @('-camshots',"$old\gate",'-camshotat','1,3,6'))
    Receipt "$old\bot\report.txt" '^errors: 0'
    Receipt "$old\player.log" '^\[AutoPilot\] attacking Cold Harrow:'
    Receipt "$old\gate\shots.txt" 'scene Battle_ColdHarrow'
    foreach ($name in '01.0','03.0','06.0') { Picture "$old\gate\shot_$($name)s.png" }
    $kept = "$out\round40"
    New-ProofDirectory $kept
    foreach ($t in 6,46) {
        $frames = @(Get-ChildItem -LiteralPath "$old\bot" -Filter '04_battle_*.png' | Where-Object {
            $_.BaseName -match '^04_battle_(\d+)s$' -and [Math]::Abs([int]$Matches[1] - $t) -le 1
        })
        if ($frames.Count -ne 1) { throw "Missing round 40 battle frame near $t seconds in $old\bot" }
        Picture $frames[0].FullName
        Copy-Item -LiteralPath $frames[0].FullName -Destination $kept
    }
    Copy-Item -LiteralPath "$old\player.log","$old\launch.txt","$old\bot\report.txt","$old\gate\shots.txt" -Destination $kept
    foreach ($frame in Get-ChildItem -LiteralPath "$old\gate" -Filter 'shot_*.png') {
        Copy-Item -LiteralPath $frame.FullName -Destination $kept
    }

    # Gather all cases before flagging any missing visual witness.
    Receipt "$cold\player.log" '^\[Fade\] shot=gate '
    Receipt "$leap\player.log" '^\[Fade\] shot=statue '
    Receipt "$abbey\player.log" '^\[Fade\] shot=tall '
} finally {
    $lock.ReleaseMutex()
    $lock.Dispose()
}
```

## What to check

- **Cold Harrow, seed 41.** Open `cold_sword\fade\Battle_ColdHarrow_t046_f*.png` beside `20261129_080251\knight_sword_rimesweep\bot\04_battle_046s.png`. The hero, foes and ground must be readable across the battle view. Check the first `[Technique]` time against `[Fade] shot=t046`. The reported run's first resolved Rime Sweep was at 46.4949 s. Use the actual frame number to find its `[Fade] frame=…` renderer rows. Report the original renderer path, bounds, shader, texture slots, action and scan of anything covering the view. A `foliage` PNG also captures the first tall leaf-mapped obstruction when the route meets one. If the 46 s route misses those bounds, report that explicitly and show the foliage witness separately.
- **North gate.** Check the 1, 3 and 6 s PNGs and the `gate` event. In the gate event, find the wall or battlements and all three `Wightlight/Card_` rows on that frame. Expect `state=off-glow`, `forceOff=True` and opacity zero for the cards. The cyan smear and exposed card outlines must be gone. The later clear view should show ordinary scenery again.
- **Statue and tall props.** Compare `cold_greatsword\bot\headsmansleap.png` to `20261129_083156\knight_greatsword_headsmansleap\bot\headsmansleap.png`. Inspect the fresh `statue` event as well. The obstructing carving must contribute zero colour and the Knight must be visible. The saved review contact occurred at 273.5201 s. The fresh `[KnightShot]` gives the new contact time. In Abbey, inspect `fade\Battle_VesperAbbey_tall_f*.png` and the matching `bot\34_cam_*` walk. Check for the original texture on the partially visible prop, back-face culling (`cull=2`), settled opacity at most 0.12, and restoration after the camera passes. Each fixed receipt must give `actorViolations=0`. A timed shot with `affected=0` proves the time only.
- **Inventory.** Check two `PASS` lines with 23 shots each and two Damage receipts. The runner rejects a gap below two physical pixels. Inspect `inventory_1280\compare_rarity_2.png` at native size, then its 1920 counterpart and both `compare_spoils.png` images. Read `Damage +6% → none` across the row. The icon must sit to its right and line up vertically with that row.
- **Round 40.** Inspect `cold_r40\bot\04_battle_046s.png` and `04_battle_006s.png` inside the printed inventory-lane directory. The stock bot rounds the battle clock in each filename. If the suffix drifts by a second, use the first two `04_battle_*` files and report their actual times. The three `gate\shot_*` images use unscaled seconds since the camera snapped behind the hero. The old executable has the same camera implementation as the installed owner build. Report any visible reproduction with its PNG. A clear frame on a different old-kit route leaves the historical 0:46 pose untested.
