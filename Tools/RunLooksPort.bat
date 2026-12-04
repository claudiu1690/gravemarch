@echo off
setlocal
pushd "%~dp0.."
if not exist "Builds\Sandbox_LooksPort\Gravemarch.exe" (
  echo Build the Blackfen player with Gravemarch.CoreEditor.GMSandboxBuild.LooksPort first.
  pause
  popd
  exit /b 1
)
start "" "Builds\Sandbox_LooksPort\Gravemarch.exe" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 %*
popd
