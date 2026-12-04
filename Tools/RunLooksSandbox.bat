@echo off
setlocal
pushd "%~dp0.."
if not exist "Builds\Sandbox_Looks\Gravemarch.exe" (
  echo Build the Looks player with GMLooksSandboxBuild.Player first.
  pause
  popd
  exit /b 1
)
start "" "Builds\Sandbox_Looks\Gravemarch.exe" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 %*
popd
