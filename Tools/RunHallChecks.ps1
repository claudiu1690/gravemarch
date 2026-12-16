param(
    [ValidateSet('proof', 'bot')][string]$Mode = 'proof',
    [string]$Exe = 'Builds\HeroSelect\Gravemarch.exe',
    [string]$Out = 'Logs\hall_checks\proof',
    [int]$Wins = 5,
    [int]$Hero = 0,
    [string]$Extra = ''   # extra player arguments, ';'-separated (e.g. 'hallhands;0')
)
# Step 11 (Muster Hall): runs the lane player once, isolated (fresh -savedir under Temp, -logFile in $Out), and
# returns its exit code. proof = GMMusterHallProof (-hallproof); bot = AutoPilot Title -> hall -> first battle.
# Run it through Tools\MachineLock.ps1 (one game window at a time).
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$player = Join-Path $project $Exe
$outDir = Join-Path $project $Out
$save = Join-Path $project ('Temp\saves_hall\' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($outDir)
[void][IO.Directory]::CreateDirectory($save)
$log = Join-Path $outDir 'player.log'
$more = @($Extra -split ';' | Where-Object { $_ } | ForEach-Object { if ($_ -match '^[a-z]') { $_ } else { $_ } })
$more = @(for ($i = 0; $i -lt $more.Count; $i += 2) { '-' + $more[$i]; $more[$i + 1] })
$common = @('-savedir', ('"{0}"' -f $save), '-screen-fullscreen', '0', '-screen-width', '1920', '-screen-height', '1080', '-logFile', ('"{0}"' -f $log))
if ($Mode -eq 'proof') { $arguments = @('-hallproof', ('"{0}"' -f $outDir), '-hallwins', "$Wins") + $common + $more }
else { $arguments = @('-autotest', ('"{0}"' -f $outDir), '-battles', '1', '-seed', '7', '-hallhero', "$Hero") + $common + $more }
$run = Start-Process -FilePath $player -WorkingDirectory (Split-Path -Parent $player) -ArgumentList $arguments -Wait -PassThru
$exceptions = @(Select-String -LiteralPath $log -Pattern 'Exception' -ErrorAction SilentlyContinue)
Write-Output "exit $($run.ExitCode); exception lines in player.log: $($exceptions.Count)"
$exceptions | Select-Object -First 10 | ForEach-Object { $_.Line }
exit $run.ExitCode
