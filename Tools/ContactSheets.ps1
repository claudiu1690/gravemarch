param(
    [string]$Sheets,
    [string]$Out
)

$ErrorActionPreference = 'Stop'
$previousSheets = $env:GM_CONTACT_SHEETS_INPUT
$previousOut = $env:GM_CONTACT_SHEETS_OUTPUT
try {
    # Resolve supplied paths from the caller's directory before RunUnity starts in the project.
    $env:GM_CONTACT_SHEETS_INPUT = if ($Sheets) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Sheets) }
    $env:GM_CONTACT_SHEETS_OUTPUT = if ($Out) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out) }
    & (Join-Path $PSScriptRoot 'RunUnity.ps1') -Method Gravemarch.CoreEditor.GMContactSheets.Run
} finally {
    $env:GM_CONTACT_SHEETS_INPUT = $previousSheets
    $env:GM_CONTACT_SHEETS_OUTPUT = $previousOut
}
