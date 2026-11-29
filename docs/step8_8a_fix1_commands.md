# Step 8A fix 1 player proof

Run this block from PowerShell on the idle proof machine. It uses the current 8A library and builds with the same player flags as `GMStep8Seam.Player8A`. The original review player stays available for comparison. The five solo sword runs exercise both reported cases, the other active crowd effects that changed, and the three-target cap on Bonebreaker. The timing receipts use gameplay seconds. The bot runs at normal speed for these pictures.

```powershell
$ErrorActionPreference = 'Stop'
$root = 'E:\Projects\Gravemarch'
Set-Location -LiteralPath $root
$exe = "$root\Builds\Player_step8_8a_fix1\Gravemarch.exe"
$out = "$root\docs\step8_proof\8a\fix1_$([guid]::NewGuid().ToString('N'))"
$lock = [Threading.Mutex]::new($false, 'Global\Gravemarch_OneGame')
try { [void]$lock.WaitOne() } catch [Threading.AbandonedMutexException] {}
try {
    function Idle {
        if (Get-Process -Name Unity,Gravemarch -ErrorAction SilentlyContinue) {
            throw 'Unity or a Gravemarch player is running. Resume on the idle machine.'
        }
    }
    function RequireLine($file, $pattern) {
        if (!(Select-String -LiteralPath $file -Pattern $pattern -Quiet)) { throw "Missing $pattern in $file" }
    }
    Idle
    [void][IO.Directory]::CreateDirectory($out)
    Write-Host "Proof directory $out"
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$root\Tools\RunUnity.ps1" -projectPath $root -Method Gravemarch.CoreEditor.GMStep8Seam.Player8AFix1 -SaveDir "$out\editor_save" -Log "$out\build.log"
    if ($LASTEXITCODE) { throw "Build failed. See $out\build.log" }
    RequireLine "$out\build.log" '^\[GMCoreBuild\] player Succeeded, .* 0 errors, into Builds/Player_step8_8a_fix1/Gravemarch.exe'

    foreach ($id in 'rimesweep','shatterblow','markingthrust','rendingflurry','bonebreaker') {
        Idle
        $case = "$out\knight_sword_$id"
        $bot = [IO.Directory]::CreateDirectory("$case\bot").FullName
        $save = [IO.Directory]::CreateDirectory("$case\save").FullName
        $log = "$case\player.log"
        $playerArgs = @('-autotest',$bot,'-savedir',$save,'-logFile',$log,'-hero','knight',
            '-knightnumbers','-knightnormal','-knightshots','-technique',$id,'-seed','41',
            '-heldcount','3','-startlevel','28','-weapon','sword',
            '-gear','soldiers_sword:0,bonewardens_mail:0,gravediggers_gauntlets:0',
            '-battles','1','-autoaim','-plan','bone','-autotestProvince','cold_harrow',
            '-camzoom','1','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080')
        $player = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList @($playerArgs | ForEach-Object { '"' + $_ + '"' }) -PassThru
        if (!$player.WaitForExit(1800000)) { throw "Player still running. Inspect $log" }
        if ($player.ExitCode -ne 0) { throw "$id exited $($player.ExitCode)" }
        RequireLine "$bot\report.txt" '^errors: 0'
        RequireLine $log "^\[KnightNumbers\] $id .* result=(PASS|REVIEW)"
        $receipts = @(Select-String -LiteralPath $log -Pattern "^\[KnightShot\] $id ")
        if ($receipts.Count -ne 1) { throw "$id has $($receipts.Count) shot pairs" }
        $receipt = $receipts[0].Line
        Write-Host $receipt
        if ($receipt -notmatch 't=([\d.]+) foes=(\d+) delayA=([\d.]+) delayB=([\d.]+) stepA=([\d.]+) stepB=([\d.]+) frames=(\d+),(\d+)') { throw "Malformed shot receipt" }
        $t = $Matches[1]
        $foes = [int]$Matches[2]
        $a = [double]$Matches[3]
        $b = [double]$Matches[4]
        if ($a -lt .1499 -or $a -gt .1502 + [double]$Matches[5] -or
            $b -lt .3499 -or $b -gt .3502 + [double]$Matches[6] -or [int]$Matches[8] -le [int]$Matches[7]) { throw "Missed shot timing" }
        RequireLine $log ("^\[Technique\] $id t=" + [regex]::Escape($t) + " foes=$foes ")
        if ($foes -lt 3) { Write-Host "$id used its $foes-foe fallback. Compare the contact log." }
        if ($id -eq 'rimesweep') {
            RequireLine $log ("^\[KnightWakeView\] t=" + [regex]::Escape($t) + ' marks=5 width=2\.0000 ')
        }
        foreach ($name in "$id.png","${id}_b.png") {
            $file = Join-Path $bot $name
            $header = [IO.File]::ReadAllBytes($file)
            if ($header.Length -lt 24 -or [BitConverter]::ToString($header,0,8) -ne '89-50-4E-47-0D-0A-1A-0A' -or
                [BitConverter]::ToString($header,16,8) -ne '00-00-07-80-00-00-04-38') { throw "Expected a 1920x1080 PNG at $file" }
        }
    }
} finally {
    $lock.ReleaseMutex()
    $lock.Dispose()
}
```

## Visual pass

- Open both PNGs in each case's `bot` directory. The opening banner should be fully gone in all ten images. Both frames of each pair must show the same blow. A smaller pair is valid when no three-foe contact produced two clear battle frames.
- In Rime Sweep, look for five low, dark-backed ice-blue marks following the outer edge of the cut. Check that the Knight and the foes remain readable over them. If the blue foreground shapes recur, compare the ordinary `04_battle_*.png` images and the chosen contact's `[KnightWakeView]` line. The listed meshes intersect the camera-to-hero ray by bounds. A name alone does not establish which mesh drew a pixel.
- In Shatterblow, look for the chop at +0.15 s and its follow-through at +0.35 s. A shatter burst requires an already frozen foe. Marking Thrust and Rending Flurry should keep their individual hits readable in a crowd. Bonebreaker provides a narrow-cone capture where a lower foe count may win.
- Keep the existing balance receipt separate from the image pass. Its thresholds include at least two fires, at least 1.2 s between techniques, weapon share of at least 0.25 and technique share of at most 0.35. Record any `REVIEW` with the pair. The original Rime Sweep run reported a technique share of 0.3512.
