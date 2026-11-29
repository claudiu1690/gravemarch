param([ValidateSet('Gate','GateQuick','Rebuild','Numbers','Final','Matrix','Deal','OldKnight','Plan')][string]$Stage = 'Gate',
    # Matrix: comma lists. Ids = the requested techniques; With = companions (a mixed run); Extra = more player args.
    [string]$Ids = '', [string]$Seeds = '41,73,109', [string]$Weapons = 'sword,greatsword', [string]$Held = '0,3',
    [string]$With = '', [string]$Extra = '', [string]$Def = '', [string]$PlanFile = '', [switch]$Normal)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).ProviderPath
if ($project -ne 'E:\Projects\Gravemarch_lanes\quick') { throw "Unexpected Knight copy $project" }
# Editor-only stages (no game window) skip the one-game lock; RunUnity's two-Unity semaphore still applies.
if ($env:GM_MACHINE_LOCK -ne '1' -and $Stage -notin 'Rebuild','Deal') {
    $fwd = @('-Stage',$Stage)
    foreach ($k in 'Ids','Seeds','Weapons','Held','With','Extra','Def','PlanFile') { $v = Get-Variable -Name $k -ValueOnly; if ($v) { $fwd += @("-$k",$v) } }
    if ($Normal) { $fwd += '-Normal' }
    & "$PSScriptRoot\MachineLock.ps1" -Script $PSCommandPath -ScriptArgs $fwd
    exit $LASTEXITCODE
}

function Local([string]$path) {
    $full = [IO.Path]::GetFullPath([IO.Path]::Combine($project,$path))
    if (!$full.StartsWith($project+'\',[StringComparison]::OrdinalIgnoreCase)) { throw "Outside the copy $full" }
    for ($d=$full; $d -and $d -ne $project; $d=[IO.Path]::GetDirectoryName($d)) {
        if ((Test-Path -LiteralPath $d) -and ((Get-Item -Force -LiteralPath $d).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Linked proof path $d"
        }
    }
    return $full
}
function Idle {
    if (Get-Process -Name Gravemarch -ErrorAction SilentlyContinue) { throw 'A game or Editor is already running.' }
}
function OwnerIdle {
    # Machine rule: never build while the owner's game runs from E:\Projects\Gravemarch\Build\ or Build_previous\.
    if (Get-Process -Name Gravemarch -ErrorAction SilentlyContinue | Where-Object { $_.Path -like 'E:\Projects\Gravemarch\Build*' }) { throw 'The owner''s game is running.' }
}
function Editor([string]$method,[string]$name) {
    OwnerIdle
    & "$PSScriptRoot\RunUnity.ps1" -projectPath $project -Method $method -Log "$run\$name.log" -SaveDir "$run\editor-save"
}
function Player([string]$name,[string[]]$extra) {
    Idle
    $dir = Local "$run\$name"
    $bot = [IO.Directory]::CreateDirectory("$dir\bot").FullName
    $save = [IO.Directory]::CreateDirectory("$dir\save").FullName
    $log = "$dir\player.log"
    $w = $extra[[Array]::IndexOf($extra,'-weapon')+1]
    $blade = if ($w -eq 'greatsword') { 'executioners_greatsword' } else { 'soldiers_sword' }
    $av = @('-gear',("${blade}:0,bonewardens_mail:0,gravediggers_gauntlets:0"),'-autotest',$bot,'-savedir',$save,'-logFile',$log,'-hero','knight','-battles','1','-autoaim',
        '-plan','bone','-autotestProvince','cold_harrow','-camzoom','1','-screen-fullscreen','0',
        '-screen-width','1920','-screen-height','1080') + $extra
    $quoted = @($av | ForEach-Object { '"' + $_ + '"' })
    Write-Host "$exe $($quoted -join ' ')"
    $process = Start-Process -FilePath $exe -WorkingDirectory $project -ArgumentList $quoted -PassThru
    if (!$process.WaitForExit(5400000)) {
        if (!$process.HasExited -and $process.MainModule.FileName -eq $exe) { $process.Kill(); $process.WaitForExit() }
        throw "Knight proof timed out in $log"
    }
    if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $log) -or
        (Select-String -LiteralPath $log -Pattern '^(?:Unhandled Exception|(?:[A-Za-z.]+)?Exception:|NullReferenceException|MissingReferenceException)' -Quiet)) {
        throw "Knight proof failed in $log"
    }
    return $log
}
$run = Local ('docs\step8_proof\knight\' + $Stage + '_' + (Get-Date -Format yyyyMMdd_HHmmssfff))
$gateDir = Local 'docs\step8_proof\gate0\knight'
$exe = Local 'Builds\Player_step8_knight\Gravemarch.exe'
[void][IO.Directory]::CreateDirectory($run)
$allIds = 'rimesweep','shatterblow','markingthrust','headsmansleap','rendingflurry','bonebreaker','gravequake','rimestomp','doomingblow','warcry'
function List([string]$s) { @($s.Split(',') | Where-Object { $_ -ne '' }) }
Push-Location -LiteralPath $project
try {
    if ($Stage -eq 'Gate') {
        Get-Command ffmpeg -ErrorAction Stop | Out-Null
        Editor 'Gravemarch.CoreEditor.GMCoreBuild.Generate' 'generate'
        Editor 'Gravemarch.CoreEditor.GMStep8Knight.RenderGate0' 'build'
        if (!(Select-String -LiteralPath "$run\build.log" -SimpleMatch '[Gate0] player ready' -Quiet)) { throw 'Missing Gate player receipt' }
        foreach ($weapon in 'sword','greatsword') {
            $log = Player "gate_$weapon" @('-seed','41','-weapon',$weapon,'-knightgate0')
            if (!(Select-String -LiteralPath $log -SimpleMatch "[Gate0] complete $weapon" -Quiet)) { throw "Incomplete $weapon Gate 0" }
            & "$PSScriptRoot\Step8KnightSheets.ps1" -Folder $gateDir -Weapon $weapon
        }
        Write-Host "Gate 0 ready for review at $gateDir"
    }
    elseif ($Stage -eq 'GateQuick') {
        # A few takes per weapon into gate0\knight_quick (no Generate; the copy's generated files are reused).
        Get-Command ffmpeg -ErrorAction Stop | Out-Null
        Editor 'Gravemarch.CoreEditor.GMStep8Knight.RenderGate0' 'build'
        if (!(Select-String -LiteralPath "$run\build.log" -SimpleMatch '[Gate0] player ready' -Quiet)) { throw 'Missing Gate player receipt' }
        $quickDir = Local 'docs\step8_proof\gate0\knight_quick'
        $quickTakes = @{ sword = 'markingthrust:k_atk1,warcry:t_cry'; greatsword = 'shatterblow:k_atk2h,rimesweep:w_gs_turn,doomingblow:t_pommel' }
        foreach ($weapon in 'sword','greatsword') {
            $log = Player "gate_$weapon" @('-seed','41','-weapon',$weapon,'-knightgate0','-gatetakes',$quickTakes[$weapon])
            if (!(Select-String -LiteralPath $log -SimpleMatch "[Gate0] complete $weapon" -Quiet)) { throw "Incomplete $weapon quick Gate 0" }
            & "$PSScriptRoot\Step8KnightSheets.ps1" -Folder $quickDir -Weapon $weapon -Quick
        }
        Write-Host "Quick Gate 0 ready for review at $quickDir"
    }
    elseif ($Stage -eq 'Plan') {
        # One run per line: id|seed|held|weapon|with|def|extra|normal (empty fields allowed; 'oldknight' runs the old Knight).
        foreach ($row in Get-Content -LiteralPath (Local $PlanFile)) {
            if (!$row.Trim() -or $row.StartsWith('#')) { continue }
            $p = $row.Split('|') + @('','','','','','','','')
            if ($p[0] -eq 'oldknight') {
                try { $log = Player 'oldknight_41_b1_sword' @('-weapon','sword','-seed','41','-oldknight') } catch { Add-Content -LiteralPath "$run\numbers.txt" "FAILED oldknight $_"; continue }
                Select-String -LiteralPath $log -Pattern '^\[AutoPilot\] RESULT|^\[Rules\] Hold|battle start' | ForEach-Object Line | Add-Content -LiteralPath "$run\numbers.txt"
                continue
            }
            $entry = if ($p[2] -eq '0') { '1' } else { '28' }
            $x = @('-technique',$p[0],'-weapon',$p[3],'-seed',$p[1],'-heldcount',$p[2],'-startlevel',$entry,'-knightnumbers')
            if ($p[4]) { $x += @('-knightwith',$p[4]) }
            if ($p[5]) { $x += @('-knightdef',$p[5]) }
            if ($p[6]) { $x += @(List $p[6] | ForEach-Object { '-' + $_ }) }
            if ($p[7] -eq 'normal') { $x += '-knightnormal' }
            $name = '{0}_{1}_b{2}_{3}{4}' -f $p[0],$p[1],([int]$p[2]+1),$p[3],$(if ($p[4]) { '_mixed' } else { '' })
            try { $log = Player $name $x } catch { Add-Content -LiteralPath "$run\numbers.txt" "FAILED $name $_"; continue }
            Select-String -LiteralPath $log -Pattern '^\[Knight(Numbers|Mix|Wave2|Def)\]' | ForEach-Object Line | Add-Content -LiteralPath "$run\numbers.txt"
        }
        Write-Host "Plan receipts in $run\numbers.txt"
    }
    elseif ($Stage -eq 'OldKnight') {
        # The approved Knight-Marshal (-oldknight): one battle 1 at normal speed, the bot's own report.
        $log = Player 'oldknight_41_b1_sword' @('-weapon','sword','-seed','41','-oldknight')
        Select-String -LiteralPath $log -Pattern '^\[AutoPilot\] RESULT|^\[Rules\] Hold|battle start' | ForEach-Object Line | Add-Content -LiteralPath "$run\numbers.txt"
    }
    elseif ($Stage -eq 'Deal') {
        Editor 'Gravemarch.CoreEditor.GMStep8Seam.DealCheck' 'deal'
    }
    elseif ($Stage -eq 'Matrix') {
        # One receipt per run; misses are reported, not thrown (the brief: report near misses, add no rules).
        $want = if ($Ids) { List $Ids } else { $allIds }
        foreach ($id in $want) { foreach ($seed in List $Seeds) { foreach ($h in List $Held) { foreach ($w in List $Weapons) {
            $entry = if ($h -eq '0') { '1' } else { '28' }
            $x = @('-technique',$id,'-weapon',$w,'-seed',$seed,'-heldcount',$h,'-startlevel',$entry,'-knightnumbers')
            if ($With) { $x += @('-knightwith',$With) }
            if ($Def) { $x += @('-knightdef',$Def) }   # proof-only SkillDef numbers, id:power:cooldown
            if ($Normal) { $x += '-knightnormal' }
            if ($Extra) { $x += @(List $Extra | ForEach-Object { '-' + $_ }) }   # flag names without the dash, e.g. knightrefund
            $name = '{0}_{1}_b{2}_{3}' -f $id,$seed,([int]$h+1),$w
            try { $log = Player $name $x } catch { Add-Content -LiteralPath "$run\numbers.txt" "FAILED $name $_"; continue }
            Select-String -LiteralPath $log -Pattern '^\[Knight(Numbers|Mix|Wave2)\]' | ForEach-Object Line | Add-Content -LiteralPath "$run\numbers.txt"
        } } } }
        Write-Host "Matrix receipts in $run\numbers.txt"
    }
    elseif ($Stage -eq 'Rebuild') {
        Editor 'Gravemarch.CoreEditor.GMStep8Knight.Player' 'build'
    }
    else {
        $receipts = @()
        $seeds = @(41,73,109)
        $heldCounts = @(0,3)
        $weapons = @('sword','greatsword')
        if ($Stage -eq 'Final') {
            $seeds = @(41); $heldCounts = @(3); $weapons = @('greatsword'); $allIds = @('rimesweep')
        }
        foreach ($id in $allIds) {
            foreach ($seed in $seeds) {
                foreach ($held in $heldCounts) {
                    foreach ($w in $weapons) {
                        $entry = if ($held -eq 0) { '1' } else { '28' }
                        $extra = @('-technique',$id,'-weapon',$w,'-seed',"$seed",'-heldcount',"$held",'-startlevel',$entry,'-knightnumbers')
                        if ($Stage -eq 'Final') { $extra += @('-knightnormal','-knightrefund','-knightmixed') }
                        $log = Player ("{0}_{1}_b{2}_{3}" -f $id,$seed,($held+1),$w) $extra
                        $line = @(Select-String -LiteralPath $log -Pattern '^\[KnightNumbers\]' | ForEach-Object Line)
                        if ($line.Count -ne 1) { throw "Missing unique numbers receipt in $log" }
                        $receipts += $line
                        $line | Add-Content -LiteralPath "$run\numbers.txt"
                    }
                }
            }
        }
        if ($Stage -eq 'Numbers') {
            $log = Player 'mixed_refund' @('-technique','rimesweep','-knightnumbers','-knightrefund','-knightmixed','-weapon','greatsword','-seed','41','-heldcount','3','-startlevel','28')
            $line = @(Select-String -LiteralPath $log -Pattern '^\[KnightNumbers\]' | ForEach-Object Line)
            if ($line.Count -ne 1) { throw "Missing mixed timing receipt in $log" }
            $receipts += $line
            $line | Add-Content -LiteralPath "$run\numbers.txt"
        }
        $misses = @($receipts | Where-Object { $_ -notmatch 'result=PASS$' })
        Write-Host "$($receipts.Count) receipts, $($misses.Count) for review. $run\numbers.txt"
        if ($misses.Count) { throw "Review the measured misses in $run\numbers.txt" }
    }
} finally { Pop-Location }









