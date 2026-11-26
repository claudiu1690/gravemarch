# r37 quick (dispatcher): Pale Keep bot fights with the round 36 final-build arguments, one at a time, saves inside the copy.
param([string]$Tag = 'keep', [int[]]$Seeds = @(1), [string[]]$Extra = @())
$root = 'E:\Projects\Gravemarch_lanes\quick'; $exe = "$root\Builds\Player_r37_quick\Gravemarch.exe"
$F = "$root\docs\shots\round37\quick\combat\keep"
foreach ($s in $Seeds) {
  $name = "${Tag}_seed$s"; $D = "$F\$name"; $save = "$root\Builds\testsave_r37_quick\keep\$name"
  foreach ($p in $D, $save) { if (Test-Path $p) { Remove-Item -Recurse -Force $p } }
  New-Item -ItemType Directory -Force $D, $save | Out-Null
  $a = @('-savedir',$save,'-screen-fullscreen','0','-screen-width','1600','-screen-height','900','-logFile',"$D\player.log",'-autotest',$D,'-battles','1','-seed',"$s",'-autotestProvince','pale_keep','-vsync') + $Extra
  $p = Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -ArgumentList $a -PassThru
  if (-not $p.WaitForExit(1500000)) { Stop-Process -Id $p.Id -Force; Write-Output "$name stopped" }
  $r = Get-Content "$D\report.txt" -ErrorAction SilentlyContinue
  Write-Output ("$name exceptions " + @(Select-String -Path "$D\player.log" -Pattern 'Exception').Count)
  $r | Select-String -Pattern 'battle start|Regent \d+ health|banner \d fell|duel ended|Regent fell|final fight|RESULT' | ForEach-Object { '  ' + $_.Line.Trim().Substring(0,[Math]::Min(170,$_.Line.Trim().Length)) }
  $aim = @(Select-String -Path "$D\player.log" -Pattern '^\[AutoAim\]'); $reg = @($aim | Where-Object { $_.Line -match 'target=Regent' })
  Write-Output "  AutoAim rows $($aim.Count), target=Regent $($reg.Count)"
}
