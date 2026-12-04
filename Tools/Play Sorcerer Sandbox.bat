@echo off
setlocal
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; foreach ($p in Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) { if (!$p.Path -or $p.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\') { Write-Host 'Close the protected Gravemarch player before launching the sandbox.'; exit 1 } }; exit 0"
if errorlevel 1 (pause & exit /b 1)
start "" /D "%~dp0." "%~dp0Gravemarch.exe" -sandboxsorc -savedir "%~dp0save"
