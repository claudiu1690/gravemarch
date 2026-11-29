param([ValidateSet('All','After','Sorcerer')][string]$Stage = 'All')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).ProviderPath
Set-Location -LiteralPath $root
if ($env:GM_MACHINE_LOCK -ne '1') {
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$PSScriptRoot\MachineLock.ps1" -Script $PSCommandPath -ScriptArgs $Stage
    exit $LASTEXITCODE
}
function Idle {
    while (Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) { Start-Sleep -Seconds 5 }
}
function Local([string]$name) {
    $path = [IO.Path]::GetFullPath([IO.Path]::Combine($root,$name))
    if (!$path.StartsWith($root + '\',[StringComparison]::OrdinalIgnoreCase)) { throw "Outside lane $path" }
    for ($d = [IO.DirectoryInfo]$path; $null -ne $d; $d = $d.Parent) {
        if ($d.Exists -and ($d.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Link in path $d" }
    }
    return $path
}
$tag = Get-Date -Format 'yyyyMMdd_HHmmss_fffffff'
$proof = Local "docs\step8_proof\inventory\$tag"
[void][IO.Directory]::CreateDirectory($proof)

function Editor([string]$method,[string]$name,[string]$receipt) {
    Idle
    $log = "$proof\$name.log"
    # Keep one permit reserved; the lane's RunUnity takes the other itself.
    if ($slots) { [void]$slots.Release() }
    try {
        & "$root\Tools\RunUnity.ps1" -projectPath $root -Method $method -Log $log -SaveDir "Temp\step8_inventory_saves\$tag\$name"
    } finally { if ($slots) { [void]$slots.WaitOne() } }
    if (!(Select-String -LiteralPath $log -SimpleMatch $receipt -Quiet)) { throw "Missing $receipt in $log" }
}

function Run([string]$version,[string]$mode,[int]$w,[int]$h,[string]$hero = 'knight') {
    Idle
    $before = $version -eq 'before'
    $build = if ($before) { 'Player_step8_inventory_before' } else { 'Player_step8_inventory' }
    $exe = Local "Builds\$build\Gravemarch.exe"
    if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Missing $exe" }
    $outDir = Local "$proof\${version}_${mode}_${hero}_${w}x$h"
    $save = Local "Temp\step8_inventory_saves\$tag\${version}_${mode}_${hero}_${w}x$h"
    foreach ($d in $outDir,$save) { [void][IO.Directory]::CreateDirectory($d) }
    $flag = if ($before) { '-seamshots' } else { '-inventoryshots' }
    $log = "$outDir\player.log"
    $arguments = @('-autotest',"$outDir\bot",'-savedir',$save,'-logFile',$log,$flag,$outDir,
        '-screen-width',$w,'-screen-height',$h,'-screen-fullscreen',0,'-seed',8037,'-battles',1,'-mapui','B','-geartier',3)
    if (!$before) { $arguments += @('-hero',$hero,'-inventorymode',$mode) }
    if ($mode -ne 'hero') { $arguments += @('-gear','marshals_longsword:0,fenwalker_boots:0') }
    if ($mode -eq 'gearswap') { $arguments += @('-gearswap',"$outDir\swap",'-autotestProvince','cold_harrow','-plan','bone') }
    $quoted = @($arguments | ForEach-Object { '"' + $_ + '"' })
    [IO.File]::WriteAllText("$outDir\launch.txt", '"' + $exe + '" ' + ($quoted -join ' '))
    $p = Start-Process -FilePath $exe -ArgumentList $quoted -WorkingDirectory $root -WindowStyle Normal -PassThru
    try {
        if (!$p.WaitForExit(900000)) { $p.Kill(); $p.WaitForExit(); throw "Proof timed out in $outDir" }
        if ($p.ExitCode -ne 0) { throw "Player exit $($p.ExitCode), see $log" }
    } finally { $p.Dispose() }
    $count = switch ($mode) { 'full' { if ($before) {9} else {23} }; 'night' {1}; 'hero' {1}; default {0} }
    $pass = "[InventoryProof] PASS mode=$mode size=${w}x${h} shots=$count"
    if (!(Select-String -LiteralPath $log -SimpleMatch $pass -Quiet)) { throw "Missing $pass in $log" }
    if (Select-String -LiteralPath $log -Pattern 'NullReferenceException|InvalidOperationException|MissingMethodException|MissingReferenceException|IndexOutOfRangeException' -Quiet) { throw "Runtime exception in $log" }
    if ($mode -eq 'full' -and !$before) {
        foreach ($check in 'sorted 12:', 'Show filters 7/7', 'keyboard 18/18', 'pad 18/18', 'pointer 18/18', 'gear requests 4/4') {
            if (!(Select-String -LiteralPath $log -SimpleMatch $check -Quiet)) { throw "Missing $check in $log" }
        }
    }
    Write-Host "$pass ($outDir)"
}

function Art([string[]]$Files,[string[]]$Options,[string]$Dest) {
    foreach ($file in $Files) { if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing image $file" } }
    & magick @Files @Options $Dest
    if ($LASTEXITCODE -or !(Test-Path -LiteralPath $Dest -PathType Leaf)) { throw "Image composition failed $Dest" }
}
function Sheets([int]$w,[int]$h,[bool]$paired) {
    $old = "$proof\before_full_knight_${w}x$h"
    $new = "$proof\after_full_knight_${w}x$h"
    $sheet = [IO.Directory]::CreateDirectory("$proof\sheets_${w}x$h").FullName
    if ($paired) {
        foreach ($state in 'map_full','stash_hover','worn_hover','relic','temper','pause','readonly','spoils','pickup') {
            Art @("$old\$state.png","$new\$state.png") @('+append') "$sheet\$state.png"
        }
        foreach ($part in 'stash_hover_box','stash_hover_tip','equip_button') {
            Art @("$old\$part.png","$new\$part.png") @('-background','#21170E','-gravity','north','+append') "$sheet\$part.png"
        }
    }
    $columns = foreach ($i in 0..4) {
        $column = "$sheet\rarity_$i.png"
        Art @("$new\rarity_${i}_box.png","$new\rarity_${i}_tip.png") @('-background','#21170E','-gravity','center','-append') $column
        $column
    }
    Art $columns @('-background','#21170E','-gravity','north','+append') "$sheet\rarities.png"
    Art @("$new\frost_better.png","$new\hex.png","$new\bone_effect.png") @('-resize','640x360','+append') "$sheet\domains.png"
    Art @("$sheet\rarities.png","$sheet\domains.png") @('-background','#21170E','-gravity','center','-append') "$sheet\rarity_domains.png"
}

# Both versions of Core A's dispatcher are in use. Under the newer two-editor
# semaphore, this lane still honours the one-editor brief, including during players.
$slots = $null
$permits = 0
try {
    if ($false) {   # Core A: no permit hoarding; RunUnity enforces the two-Unity rule
        $slots = New-Object Threading.Semaphore(2, 2, 'Global\Gravemarch_Unity2')
        for ($i = 0; $i -lt 2; $i++) { [void]$slots.WaitOne(); $permits++ }
    }
    Idle
    $null = Get-Command magick,ffmpeg -ErrorAction Stop
    if ($Stage -eq 'All') {
        & "$root\Tools\Step8InventoryBefore.ps1"
        Run before full 1920 1080
        Run before full 1280 720
    }
    Editor 'Gravemarch.CoreEditor.GMStep8Inventory.Rebuild' 'ui' '[InventoryBuild] PASS tiles=12 sockets=6 filters=7 tips=2 widths=176/132/590'
    Editor 'Gravemarch.CoreEditor.GMStep8Inventory.Player' 'build' '[InventoryBuild] PASS player=Builds/Player_step8_inventory/Gravemarch.exe errors=0'
    if ($Stage -eq 'Sorcerer') { Run after hero 1920 1080 sorcerer; Write-Output "Sorcerer proof $proof"; exit 0 }
    Run after full 1920 1080
    Run after full 1280 720
    Run after night 1920 1080
    Run after hero 1920 1080 knight
    Run after gearswap 1920 1080
    Run after video 1920 1080
    $film = "$proof\after_video_knight_1920x1080"
    $frameFiles = @(Get-ChildItem -LiteralPath "$film\frames" -Filter 'f*.jpg')
    if ($frameFiles.Count -lt 20) { throw "Video has only $($frameFiles.Count) frames" }
    & ffmpeg -nostdin -hide_banner -loglevel error -framerate 12 -i "$film\frames\f%05d.jpg" -c:v libx264 -pix_fmt yuv420p -movflags +faststart "$film\inventory.mp4"
    if ($LASTEXITCODE -or !(Test-Path -LiteralPath "$film\inventory.mp4")) { throw 'Video encoding failed.' }
    Sheets 1920 1080 ($Stage -eq 'All')
    Sheets 1280 720 ($Stage -eq 'All')
    Write-Output "Inventory proofs $proof"
} finally {
    if ($permits) { [void]$slots.Release($permits) }
    if ($slots) { $slots.Dispose() }
}
