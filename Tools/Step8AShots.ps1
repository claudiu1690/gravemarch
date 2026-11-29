param([ValidateSet('All','Knight','Inventory','Owner','Play')][string]$Stage = 'All')
# Step 8A (Core A): the owner-review shots from Builds\Player_8A. Runs under Tools\MachineLock.ps1 (one game window).
# Never touches Build\, Build_previous\ or the owner's LocalLow save (the owner-save check uses a byte copy in -savedir).
$ErrorActionPreference = 'Stop'
$root = 'E:\Projects\Gravemarch'
if ($env:GM_MACHINE_LOCK -ne '1') {
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$root\Tools\MachineLock.ps1" -Script $PSCommandPath -ScriptArgs $Stage
    exit $LASTEXITCODE
}
Set-Location -LiteralPath $root
$exe = if ($env:GM_8A_EXE) { $env:GM_8A_EXE } else { "$root\Builds\Player_8A\Gravemarch.exe" }
$out = [IO.Directory]::CreateDirectory("$root\docs\step8_proof\8a\" + (Get-Date -Format yyyyMMdd_HHmmss)).FullName
Write-Host "8A shots in $out"
function Player($name, [string[]]$extra, [int]$w = 1920, [int]$h = 1080, $save = $null, [int]$minutes = 60) {
    while (Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) { Start-Sleep -Seconds 5 }
    $dir = [IO.Directory]::CreateDirectory("$out\$name").FullName
    $bot = [IO.Directory]::CreateDirectory("$dir\bot").FullName
    if (!$save) { $save = [IO.Directory]::CreateDirectory("$dir\save").FullName }
    $av = @('-autotest',$bot,'-savedir',$save,'-logFile',"$dir\player.log",'-screen-fullscreen','0',
            '-screen-width',"$w",'-screen-height',"$h") + $extra
    $p = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList @($av | ForEach-Object { '"' + $_ + '"' }) -PassThru
    if (!$p.WaitForExit($minutes * 60000)) { $p.Kill(); Write-Host "TIMEOUT $name" }
    Write-Host "$name exit $($p.ExitCode)"
    return $dir
}
$gearSword = 'soldiers_sword:0,bonewardens_mail:0,gravediggers_gauntlets:0'
$gearGs = 'executioners_greatsword:0,bonewardens_mail:0,gravediggers_gauntlets:0'
$all = 'rimesweep','shatterblow','markingthrust','headsmansleap','rendingflurry','bonebreaker','gravequake'
if ($Stage -in 'All','Knight') {
    foreach ($w in 'sword','greatsword') {
        $gear = if ($w -eq 'sword') { $gearSword } else { $gearGs }
        foreach ($id in $all) {
            if ($w -eq 'greatsword' -and $id -in 'rimesweep','bonebreaker') { continue }   # same clip on both weapons
            $seed = if ($id -eq 'headsmansleap') { '73' } else { '41' }
            [void](Player "knight_${w}_$id" @('-knightnumbers','-knightshots','-technique',$id,'-seed',$seed,'-heldcount','3',
                '-startlevel','28','-weapon',$w,'-gear',$gear,'-battles','1','-autoaim','-plan','bone','-autotestProvince','cold_harrow',
                '-camzoom','1','-hero','knight') -minutes 25)
        }
    }
}
if ($Stage -in 'All','Inventory') {
    foreach ($size in @(@(1920,1080),@(1280,720))) {
        [void](Player "inventory_$($size[0])" @('-inventoryshots',"$out\inventory_$($size[0])",'-seed','8037','-battles','1','-mapui','B',
            '-geartier','3','-hero','knight','-inventorymode','full','-gear','marshals_longsword:0,fenwalker_boots:0') $size[0] $size[1])
    }
}
if ($Stage -in 'All','Owner') {
    $src = Join-Path $env:USERPROFILE 'AppData\LocalLow\Gravemarch\Gravemarch'
    $copy = [IO.Directory]::CreateDirectory("$out\owner_save_copy").FullName
    $before = @{}
    foreach ($f in 'gravemarch_save.json','gravemarch_gear.json') {
        $before[$f] = (Get-FileHash -LiteralPath "$src\$f").Hash
        Copy-Item -LiteralPath "$src\$f" -Destination "$copy\$f"
    }
    [void](Player 'owner_save' @('-step8acontinue','-seed','41') 1920 1080 $copy)
    foreach ($f in $before.Keys) {
        if ((Get-FileHash -LiteralPath "$src\$f").Hash -ne $before[$f]) { throw "The owner's $f changed" }
    }
    Write-Host "Owner LocalLow files unchanged."
}
if ($Stage -in 'All','Play') {
    [void](Player 'playthrough' @('-battles','3','-seed','58','-autoaim','-hero','knight') -minutes 90)
}
Write-Host "Done $out"
