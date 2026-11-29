# Step 8 Knight commands for Opus

## Current runbook (Opus, 2026-11-29: wave 1 and wave 2)

Gate 0 is done; the shipped clip picks and hit times sit in `Techniques.Clips` (the table at the top of
`Techniques.cs`), and the timing proof compares against that table (the contact TSVs are the raw harness output).

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch_lanes\quick'
# Editor-only stages skip the one-game lock (RunUnity's two-Unity semaphore still applies):
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8Knight.ps1 -Stage Rebuild   # player into Builds\Player_step8_knight
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8Knight.ps1 -Stage Deal      # Core A's GMStep8Seam.DealCheck: 200 hands, spell cards, cleave Mastery
# Players (under MachineLock). Lists are comma strings; Extra takes flag names without the dash.
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8Knight.ps1 -Stage Matrix -Ids rimesweep,rimestomp -Seeds 41,73,109 -Held 0,3 -Weapons sword,greatsword
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8Knight.ps1 -Stage Matrix -Ids rimestomp -With shatterblow,doomingblow,warcry -Seeds 41 -Held 3 -Weapons greatsword -Extra knightrefund
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8Knight.ps1 -Stage Matrix -Ids rimesweep -With markingthrust,gravequake,rendingflurry -Seeds 41 -Held 3 -Weapons greatsword -Normal
```

Each Matrix run writes `docs\step8_proof\knight\Matrix_*\<id>_<seed>_b<battle>_<weapon>\player.log` and appends its
`[KnightNumbers]`, `[KnightMix]` (mixed runs, one line per technique) and `[KnightWave2]` lines to `numbers.txt`.
Misses are marked `REVIEW` and reported, not thrown. The requested technique carries one small card per track and its
Mastery; companions (`-With`) carry none. `-Normal` plays at 1x (default 3x). `[KnightWave2]` gives Rime Stomp's frozen
per fire and how many of those Shatterblow then shattered, Dooming Blow's share of fires on a captain/elite/Warden/Lord,
and War Cry's seconds up per minute, life healed through it and the peak life steal per second as a share of max life
(cap 0.03). `[KnightNumbers]` also carries `levels` against `plannedLevels` (the picks table).

The older sections below are Codex's wave 1 runbook, kept for the Gate stages.

Run Gate first in the quick copy. The player poses the worn Knight in Cold Harrow, records the blade after the grip solver, and captures both cameras. The editor method builds that player. The launcher waits for the Editor to exit before starting each player.

## Gate 0

Run this from PowerShell.

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch_lanes\quick'
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8Knight.ps1 -Stage Gate
```

The launcher holds the machine lock throughout. In execution order it runs these editor calls, then one graphical player per weapon. `$run` is its timestamped directory under `docs\step8_proof\knight\Gate_*`. The following excerpt shows the commands the launcher executes.

```powershell
$project = 'E:\Projects\Gravemarch_lanes\quick'
& "$project\Tools\RunUnity.ps1" -projectPath $project -Method Gravemarch.CoreEditor.GMCoreBuild.Generate -Log "$run\generate.log" -SaveDir "$run\editor-save"
& "$project\Tools\RunUnity.ps1" -projectPath $project -Method Gravemarch.CoreEditor.GMStep8Knight.RenderGate0 -Log "$run\build.log" -SaveDir "$run\editor-save"
$exe = "$project\Builds\Player_step8_knight\Gravemarch.exe"
foreach ($w in 'sword','greatsword') {
    $dir = "$run\gate_$w"
    $blade = if ($w -eq 'greatsword') { 'executioners_greatsword' } else { 'soldiers_sword' }
    $av = @('-gear',("$($blade):0,bonewardens_mail:0,gravediggers_gauntlets:0"),
        '-autotest',"$dir\bot",'-savedir',"$dir\save",'-logFile',"$dir\player.log",
        '-hero','knight','-battles','1','-autoaim','-plan','bone','-autotestProvince','cold_harrow',
        '-camzoom','1','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080',
        '-seed','41','-weapon',$w,'-knightgate0')
    $proc = Start-Process -FilePath $exe -ArgumentList @($av | ForEach-Object { '"' + $_ + '"' }) -WorkingDirectory $project -PassThru
    $proc.WaitForExit()
    if ($proc.ExitCode) { throw "Gate player exit $($proc.ExitCode)" }
}
```

Check the build log for `[GMCoreBuild] player Succeeded` and `[Gate0] player ready`. Each player log needs 32 take lines and `[Gate0] complete sword` or `[Gate0] complete greatsword`. Each take line has this form.

```text
[Gate0] <technique> <clipKey> <weapon> hit=<clip seconds> len=<clip seconds> metric=<measurement> frame=<zero-based video frame> follow=<key or ->
```

Open `docs\step8_proof\gate0\knight\index_wave{1,2}_{sword,greatsword}.png`. Each technique has its candidate takes together. Inspect the full sheets for the blade, off hand, foot contact and clipping. The two `contacts_<weapon>.tsv` files give the measured source seconds. The foot measurement uses the lowest right foot near contact. Other takes use the highest blade-tip speed on the strike. The sprint lead-in and the return portion of a joined attack are excluded from the end blow's measurement.

Expect **64 contact sheets, 64 videos, four wave indexes and 5,760 numbered JPEGs**. Each sheet shows seven or eight distinct moments, includes the measured contact, and has battle and close rows. Each video frame has the close camera inset over the battle view and the blade path in both. Each take covers its source motion in three seconds of review footage. Combat timing uses source seconds from the TSV. Each frame directory contains the original `motion.csv`.

The launcher assembles each video with this command, using the take directory as `$frames` and the destination MP4 as `$video`.

```powershell
ffmpeg -hide_banner -loglevel error -nostdin -y -framerate 30 -start_number 0 -i "$frames\frame_%03d.jpg" -frames:v 90 -c:v libx264 -crf 19 -pix_fmt yuv420p -movflags +faststart "$video"
```

## After the Gate 0 readback

Return the accepted clip, weapon, hit seconds and any rejected takes. In `Techniques.Clips`, `oneHand` and `great` select an index into that row's candidates. A selection of `-1` parks that weapon's move. Each take accepts a separate `greatHit` when grips measure differently. The flurry fallback's `thenHit` comes from its standalone second-clip measurement. Rebuild after applying the accepted timings.

```powershell
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8Knight.ps1 -Stage Rebuild
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8Knight.ps1 -Stage Numbers
```

Rebuild runs `Tools\RunUnity.ps1 -projectPath E:\Projects\Gravemarch_lanes\quick -Method Gravemarch.CoreEditor.GMStep8Knight.Player` with its own local log and editor save. Numbers uses the same isolated executable and player arguments as Gate, with the gate flag replaced by `-technique <id> -knightnumbers -weapon <weapon> -seed <seed> -heldcount <held> -startlevel <level>`. Each launch prints its full arguments and gets its own `bot`, `save` and `player.log` paths. A plain `-technique <id>` grants the skill and logs fires without changing speed or controlling other skills.

- **Balance** uses seeds 41, 73 and 109, both weapons, and each of the seven wave 1 techniques. Battle 1 uses zero held provinces and entry level 1. Battle 4 uses the game's seeded incoming-map fixture with three held provinces and entry level 28. Both play Cold Harrow. The chosen technique has one small card in each track and its Mastery. The weapon keeps its small cards. The proof bot enforces one Mastery as it levels.
- **Contention and refund** use a further 3× run at seed 41. The Knight has Rime Sweep with Mastery, Marking Thrust, Grave Quake and Rending Flurry. The proof requests one real roll before a Rime Sweep hit. Check `[KnightRefund]` for `cooldown=0.0000 reason=roll`, then `[KnightRetry]` and a later resolved sweep. `crossSkillGaps` must be positive in this run.
- **Receipts** are `[Technique]` for immediate contact, `[KnightTiming]` for each source clip measurement, `[KnightLedger]` for damage by source, and `[KnightNumbers]` for fires per minute, distinct foes per fire, shares, smallest gap, worst timing error and refund counts. `Numbers_*/numbers.txt` collects 84 individual receipts plus one mixed receipt. Threshold misses are marked `REVIEW`. The launcher finishes the matrix before reporting balance misses.
- **Pass** requires attack share at least 0.25, every technique at most 0.35, maximum timing error at most 0.05 clip seconds, at least 1.2 game seconds between techniques, and at least 0.5 game seconds from roll recovery. A canceled cast must produce no hit. Fewer than two resolved fires of the requested technique makes that sample insufficient. Return misses alongside passes.

After tuning and rebuilding, run the normal-speed comparison once.

```powershell
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\Tools\Step8Knight.ps1 -Stage Final
```

Final runs the mixed four-skill loadout at 1×, battle 4, greatsword, seed 41 and writes one receipt under `docs\step8_proof\knight\Final_*`. Keep media, builds, test saves and logs local to this copy.
