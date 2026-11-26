# Imports the bought Synty packages into this project, one batch-mode Unity run each (2026-11-16).
param([string]$Dir = "$env:USERPROFILE\Downloads")
$project = 'E:\Projects\Gravemarch'
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe'
$pkgs = Get-ChildItem $Dir -Filter '*.unitypackage' | Where-Object { $_.Name -notmatch '\(1\)' -and $_.Name -match '^(ANIMATION|SIDEKICK|POLYGON|INTERFACE)_' } | Sort-Object Name
New-Item -ItemType Directory -Force (Join-Path $project 'docs\import') | Out-Null
foreach ($p in $pkgs) {
  $log = Join-Path $project ("docs\import\" + $p.BaseName + '.log')
  $t = Get-Date
  $proc = Start-Process -FilePath $unity -ArgumentList @('-batchmode','-quit','-projectPath',$project,'-logFile',$log,'-importPackage',$p.FullName) -WindowStyle Hidden -PassThru
  $proc.WaitForExit()
  "{0}  exit {1}  {2:n0}s" -f $p.Name, $proc.ExitCode, ((Get-Date) - $t).TotalSeconds
}
"ALL DONE"
