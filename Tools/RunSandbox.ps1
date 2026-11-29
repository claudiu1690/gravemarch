$ErrorActionPreference = 'Stop'
$folder = Join-Path (Split-Path -Parent $PSScriptRoot) 'Builds\Sandbox'
$player = Join-Path $folder 'Gravemarch.exe'
if (-not (Test-Path -LiteralPath $player -PathType Leaf)) {
    throw "Sandbox player missing. Build it with Gravemarch.CoreEditor.GMSandboxBuild.Player first."
}
Start-Process -FilePath $player -WorkingDirectory $folder -ArgumentList '-screen-fullscreen', '0', '-screen-width', '1920', '-screen-height', '1080'
