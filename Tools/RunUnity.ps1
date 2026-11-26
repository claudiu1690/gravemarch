param([Parameter(Mandatory=$true)][string]$Method, [string]$Log = 'docs\unity.log')
$ErrorActionPreference = 'Stop'
$project = 'E:\Projects\Gravemarch'
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe'
# Gravemarch: several agents share this project; wait until no other Unity has it open (2026-11-16)
while (Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -match 'Gravemarch' }) { Start-Sleep -Seconds 15 }
$p = Start-Process -FilePath $unity -ArgumentList @('-batchmode','-quit','-projectPath',$project,'-logFile',(Join-Path $project $Log),'-executeMethod',$Method) -WorkingDirectory $project -WindowStyle Hidden -PassThru
$p.WaitForExit()
if ($p.ExitCode -ne 0) { Write-Output "Unity FAILED ($($p.ExitCode))"; Select-String -Path (Join-Path $project $Log) -Pattern 'error CS|Exception|Error' | Select-Object -First 30 | ForEach-Object { $_.Line }; exit 1 }
Write-Output "Unity OK"
