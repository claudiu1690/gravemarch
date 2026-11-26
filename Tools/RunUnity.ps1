param([Parameter(Mandatory=$true)][string]$Method, [string]$Log = 'docs\unity.log', [string]$projectPath = '')
$ErrorActionPreference = 'Stop'
# round 37: lane copies run their own Unity. The project defaults to this script's own project (Tools\..),
# and the queue only waits for a Unity that has this same project open.
$project = if ($projectPath) { $projectPath.TrimEnd('\') } else { (Resolve-Path (Join-Path $PSScriptRoot '..')).Path.TrimEnd('\') }
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe'
$mine = '-projectPath\s+"?' + [regex]::Escape($project) + '"?(\s|$)'
while ((Get-Process -Name Unity -ErrorAction SilentlyContinue) -and
       (Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { !$_.CommandLine -or $_.CommandLine -match $mine })) { Start-Sleep -Seconds 15 }
$p = Start-Process -FilePath $unity -ArgumentList @('-batchmode','-quit','-projectPath',$project,'-logFile',(Join-Path $project $Log),'-executeMethod',$Method) -WorkingDirectory $project -WindowStyle Hidden -PassThru
$p.WaitForExit()
if ($p.ExitCode -ne 0) { Write-Output "Unity FAILED ($($p.ExitCode))"; Select-String -Path (Join-Path $project $Log) -Pattern 'error CS|Exception|Error' | Select-Object -First 30 | ForEach-Object { $_.Line }; exit 1 }
Write-Output "Unity OK"
