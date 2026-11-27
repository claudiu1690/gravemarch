param(
    [Parameter(Mandatory)][ValidateSet('Before','Fields','Controls','Video')][string]$Phase,
    [ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Tag = 'take2',
    [ValidateSet('cold','heath','gate','small','march','arena','keep','video')][string[]]$Only
)
$ErrorActionPreference = 'Stop'
$lane = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).ProviderPath
$proof = Join-Path $lane 'docs\shots\round39\signals'
$before = $Phase -eq 'Before'
$build = if ($before) { 'Player_r39_signals_before' } else { 'Player_r39_signals' }
$exe = (Resolve-Path -LiteralPath (Join-Path $lane "Builds\$build\Gravemarch.exe")).ProviderPath
$cases = [ordered]@{}
if ($Phase -in 'Before','Fields') {
    $cases.cold = @('cold_harrow','Battle_ColdHarrow','field','365')
    if (!$before) {
        $cases.heath = @('hollowfane','Battle_GallowsHeath','field','365')
        $cases.gate = @('brandholt','Battle_RedwaterGate','field','365')
        $cases.small = @('cold_harrow','Battle_ColdHarrow','small','108')
    }
}
if ($Phase -in 'Before','Controls') {
    $cases.march = @('blackfen','Battle_Blackfen','control','19')
    $cases.arena = @('rimewatch','Battle_KeepTerrace','control','19')
    $cases.keep = @('pale_keep','Battle_PaleKeep','control','19')
}
if ($Phase -eq 'Video') { $cases.video = @('cold_harrow','Battle_ColdHarrow','video','364') }
foreach ($name in $cases.Keys) {
    if ($Only -and $name -notin $Only) { continue }
    foreach ($player in Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) {
        if (!$player.Path -or $player.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\' -or $player.Path -eq $exe) {
            throw "A protected player or this proof exe is running."
        }
    }
    $side = if ($before) { 'before' } else { 'after' }
    $dir = Join-Path $proof "runs\$Tag\$side\$name"
    if (Test-Path -LiteralPath $dir) { throw "Existing proof $dir. Use a fresh tag or run only missing cases." }
    $save = Join-Path $lane "Builds\testsave_r39_signals\$Tag\$side\$name"
    $bot = Join-Path $dir 'bot'
    $sound = Join-Path $dir 'sound'
    $log = Join-Path $dir 'player.log'
    foreach ($path in @($save,$bot,$sound)) { [void][IO.Directory]::CreateDirectory($path) }
    $province,$scene,$mode,$end = $cases[$name]
    if ($before -and $name -eq 'cold') { $mode = 'before'; $end = '155' }
    $width,$height = if ($mode -eq 'small') { 1280,720 } else { 1920,1080 }
    $cli = @('-screen-fullscreen','0','-popupwindow','-screen-width',$width,'-screen-height',$height,
        '-savedir',$save,'-logFile',$log,'-soundlog',$sound,'-autotest',$bot,'-autotestProvince',$province,
        '-battlescene',$scene,'-r39signals',$mode,'-seed','39','-startcorner','0','-depth','1','-heldcount','0',
        '-battles','1','-plan','bone','-loseat',$end,'-norounds','-nooverview')
    if (!$before) { $cli += @('-heraldtest','-startletest') }
    if ($mode -eq 'video') { $cli += @('-startskulls','1') }
    $argsText = ($cli | ForEach-Object { '"' + $_ + '"' }) -join ' '
    Write-Output "$exe $argsText"
    $proc = Start-Process -FilePath $exe -ArgumentList $argsText -WorkingDirectory $lane -WindowStyle Normal -PassThru
    $null = $proc.Handle
    $proc.WaitForExit()
    if ($proc.ExitCode -ne 0) { throw "$name exited $($proc.ExitCode). See $log" }
    if (!(Select-String -LiteralPath $log -SimpleMatch '[Signals] restored=True')) { throw "Missing restoration receipt in $log" }
    Write-Output "Verified player exit and restoration: $dir"
}
