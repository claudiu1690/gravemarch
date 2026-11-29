param([switch]$CompileOnly)
# Build the before-only managed source in isolation. Reuse every serialized scene,
# prefab, player binary and pack file from Opus's pre-step-8 Mono player.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).ProviderPath
Set-Location -LiteralPath $root
if ((Get-Process Gravemarch -ErrorAction SilentlyContinue) -or
    $false) { throw 'An editor or player is running.' }
$source = Join-Path $root 'Builds\Player_step8_seam'
$dest = Join-Path $root 'Builds\Player_step8_inventory_before'
$work = Join-Path $root ('Temp\step8_inventory_baseline_' + [Guid]::NewGuid().ToString('N'))
foreach ($path in $source,$dest,$work) {
    for ($d = [IO.DirectoryInfo]$path; $null -ne $d; $d = $d.Parent) {
        if ($d.Exists -and ($d.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Linked path $d" }
    }
}
$boot = Get-Content -Raw -LiteralPath "$source\Gravemarch_Data\RuntimeInitializeOnLoads.json" | ConvertFrom-Json
if (!($boot.root | Where-Object { $_.className -eq 'GMStep8SeamShots' -and $_.methodName -eq 'Install' })) {
    throw 'The supplied before player must include the old seam capture entry.'
}
[void][IO.Directory]::CreateDirectory($work)
$baseline = '64b59a3a3a945a0e9fcdf0dde0dcee574bbee5e8'
& git archive --format=zip -o "$work\old_code.zip" $baseline -- '*.cs'
if ($LASTEXITCODE) { throw 'Could not export round 40 C# source.' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory("$work\old_code.zip", "$work\old")
$template = Join-Path $root 'Library\Bee\artifacts\1900b0aP.dag\Assembly-CSharp.rsp'
$opts = New-Object 'Collections.Generic.List[string]'
foreach ($line in [IO.File]::ReadAllLines($template)) {
    if ($line -match '^-(out|refout):' -or $line -match '^"Assets/Gravemarch/') { continue }
    $opts.Add($line)
}
foreach ($file in Get-ChildItem "$work\old\Assets\Gravemarch" -Recurse -Filter '*.cs') {
    if ($file.FullName -notmatch '\\Editor\\') { $opts.Add('"' + $file.FullName + '"') }
}
$opts.Add('-define:STEP8_INVENTORY_BEFORE')
$opts.Add('"' + $root + '\Assets\Gravemarch\Core\Scripts\AutoPilotStep8Inventory.cs"')
$opts.Add('-out:"' + $work + '\Assembly-CSharp.dll"')
if (!$opts.Contains('-define:GM_DEBUG') -or $opts.Contains('-define:UNITY_EDITOR')) { throw 'Wrong player compiler options.' }
[IO.File]::WriteAllLines("$work\old.rsp", $opts)
$sdk = 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Data\DotNetSdk'
$csc = (Get-ChildItem "$sdk\sdk\*\Roslyn\bincore\csc.dll" | Select-Object -First 1).FullName
& "$sdk\dotnet.exe" $csc "@$work\old.rsp" *> "$work\compile.log"
if ($LASTEXITCODE) { Get-Content "$work\compile.log" -Tail 40; throw "Baseline compile failed in $work" }
Write-Output "Round 40 proof source compiled from $baseline in $work"
if ($CompileOnly) { return }

$stamp = Join-Path $dest 'inventory-baseline.txt'
if ((Test-Path -LiteralPath $dest) -and !(Test-Path -LiteralPath $stamp)) { throw "Unrecognised baseline destination $dest" }
foreach ($tree in $source,$dest) {
    if ((Test-Path -LiteralPath $tree) -and (Get-ChildItem -LiteralPath $tree -Recurse -Force -Attributes ReparsePoint | Select-Object -First 1)) {
        throw "Linked file inside $tree"
    }
}
[void][IO.Directory]::CreateDirectory($dest)
[IO.File]::WriteAllText($stamp, "Round 40 $baseline; scratch for the Inventory proof.")
& robocopy $source $dest /E /XJ /R:0 /W:0 /NFL /NDL /NJH /NJS /NP /XF Assembly-CSharp.dll
if ($LASTEXITCODE -ge 8) { throw 'Old player copy failed.' }
Copy-Item -LiteralPath "$work\Assembly-CSharp.dll" -Destination "$dest\Gravemarch_Data\Managed\Assembly-CSharp.dll"
foreach ($relative in 'Gravemarch.exe','Gravemarch_Data\globalgamemanagers','Gravemarch_Data\level0','Gravemarch_Data\RuntimeInitializeOnLoads.json') {
    if ((Get-FileHash -LiteralPath "$source\$relative").Hash -ne (Get-FileHash -LiteralPath "$dest\$relative").Hash) {
        throw "Original player mismatch: $relative"
    }
}
Write-Output "Verified original player executable, boot scene, settings and boot list. Baseline: $dest"
