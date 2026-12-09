$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Split-Path -Parent $PSScriptRoot)).Path
$folder = Join-Path $project 'Builds\Sandbox'
$player = Join-Path $folder 'Gravemarch.exe'
if (-not (Test-Path -LiteralPath $player -PathType Leaf)) {
    throw 'Build the player with Gravemarch.CoreEditor.GMSandboxBuild.Player first.'
}
foreach ($running in Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) {
    if (!$running.Path -or $running.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\') {
        throw 'Close the protected Gravemarch player before launching the sandbox.'
    }
}
Start-Process -FilePath $player -WorkingDirectory $folder
