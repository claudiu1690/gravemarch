# r37 Core A: bot runs from a player in the main project, one at a time, saves inside the project (never LocalLow).
# -Exe: the player to run. -Province: autotest province. -Seconds: optional cut (Cold Harrow smoke).
param([string]$Exe = 'E:\Projects\Gravemarch\Builds\Player_r37_corea\Gravemarch.exe', [string]$Tag = 'test',
      [string]$Province = 'pale_keep', [int[]]$Seeds = @(2), [string[]]$Extra = @(), [int]$TimeoutS = 1500,
      [int]$W = 1600, [int]$H = 900, [switch]$NoVsync)
$root = 'E:\Projects\Gravemarch'
$F = "$root\docs\shots\round37\coreA\runs"
foreach ($s in $Seeds) {
  $name = "${Tag}_${Province}_seed$s"; $D = "$F\$name"; $save = "$root\Builds\testsave_r37_corea\$name"
  foreach ($p in $D, $save) { if (Test-Path $p) { Remove-Item -Recurse -Force $p } }
  New-Item -ItemType Directory -Force $D, $save | Out-Null
  $a = @('-savedir',$save,'-screen-fullscreen','0','-screen-width',"$W",'-screen-height',"$H",'-logFile',"$D\player.log",'-autotest',$D,'-battles','1','-seed',"$s",'-autotestProvince',$Province) + $(if ($NoVsync) { @() } else { @('-vsync') }) + $Extra
  $t = Get-Date
  $p = Start-Process -FilePath $Exe -WorkingDirectory (Split-Path $Exe) -ArgumentList $a -PassThru
  if (-not $p.WaitForExit($TimeoutS * 1000)) { Stop-Process -Id $p.Id -Force; Write-Output "$name stopped at $TimeoutS s" }
  Write-Output ("$name ran {0:0} s, exceptions " -f ((Get-Date)-$t).TotalSeconds + @(Select-String -Path "$D\player.log" -Pattern 'Exception').Count)
  Select-String -Path "$D\player.log" -Pattern 'BodyLight\] installed' | Select-Object -First 1 | ForEach-Object { '  ' + $_.Line.Trim() }
  Get-Content "$D\report.txt" -ErrorAction SilentlyContinue | Select-String -Pattern 'battle start|Regent \d+ health|banner \d fell|duel ended|Regent fell|final fight|RESULT' | ForEach-Object { '  ' + $_.Line.Trim().Substring(0,[Math]::Min(170,$_.Line.Trim().Length)) }
  $aim = @(Select-String -Path "$D\player.log" -Pattern '^\[AutoAim\]'); $reg = @($aim | Where-Object { $_.Line -match 'target=Regent' })
  Get-Content "$D\report.txt" -ErrorAction SilentlyContinue | Select-String -Pattern '^fps:|^enemies: peak' | ForEach-Object { '  ' + $_.Line.Trim() }
  if ($aim.Count) { Write-Output "  AutoAim rows $($aim.Count), target=Regent $($reg.Count)" }
}
