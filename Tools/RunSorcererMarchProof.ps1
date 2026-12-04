$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Split-Path -Parent $PSScriptRoot)).Path
$player = Join-Path $project 'Build\Gravemarch.exe'
$shots = Join-Path $project 'docs\shots\sorcgame'
$save = Join-Path $project ('Temp\saves_sorcgame\' + [Guid]::NewGuid().ToString('N'))
if (!(Test-Path -LiteralPath $player -PathType Leaf)) { throw 'Build GMCoreBuild.Player before running this proof.' }
[void][IO.Directory]::CreateDirectory($save)
[void][IO.Directory]::CreateDirectory($shots)
$log = Join-Path $shots 'player.log'
$arguments = @(
    '-autotest', ('"{0}"' -f $shots), '-autopilothero', 'sorcerer', '-seed', '7', '-battles', '3',
    '-savedir', ('"{0}"' -f $save), '-screen-fullscreen', '0', '-screen-width', '1920', '-screen-height', '1080',
    '-logFile', ('"{0}"' -f $log)
)
$started = [DateTime]::UtcNow
$run = Start-Process -FilePath $player -WorkingDirectory $project -ArgumentList $arguments -Wait -PassThru
if ($run.ExitCode -ne 0) { throw "Sorcerer march proof exited $($run.ExitCode). See $log" }
foreach ($name in 'hero_pick_1280x720', 'hero_pick_1920x1080', 'battle_three_spells', 'levelup_sorcerer', 'runes_staff') {
    $file = Get-Item -LiteralPath (Join-Path $shots "$name.png")
    if (!$file.Length -or $file.LastWriteTimeUtc -lt $started) { throw "Missing fresh capture for $name" }
}
$receipt = Select-String -LiteralPath $log -Pattern '^\[SorcGame\] battles=(\d+) cards=(\d+) distinct spells cast=(\d+)$'
if (!$receipt) { throw "Missing march proof totals in $log" }
$totals = @($receipt)[-1].Matches[0].Groups
if ([int]$totals[1].Value -lt 2 -or [int]$totals[2].Value -lt 6 -or [int]$totals[3].Value -lt 3) {
    throw "Incomplete march proof. See $log"
}
Select-String -LiteralPath $log -Pattern '^\[SorcGame\]' | ForEach-Object { $_.Line }
Write-Output "Sorcerer march captures in $shots"
