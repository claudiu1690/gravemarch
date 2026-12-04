param([string[]]$fields = @('ColdHarrow','GallowsHeath','PaleKeep','RedwaterGate','Blackfen','Cinderwick','CinderSeat','KeepTerrace','Rimewatch','VesperAbbey'))
$ErrorActionPreference = 'Stop'
# Round 40 (Core A): edge shots from Builds\Player_r40 into docs\r40_proof\edges. Proof only, not committed.
$root = 'E:\Projects\Gravemarch'
$exe = Join-Path $root 'Builds\Player_r40\Gravemarch.exe'
$out = Join-Path $root 'docs\r40_proof\edges'
$saves = Join-Path $root 'Logs\r40_proof_edges'
$poses = 'E:\Projects\Gravemarch_lanes\carry\docs\shots\round40\edges\20261128_102452_081\before'
$refs = 'E:\Projects\Gravemarch\Logs\r40_purge_fields\refs'
foreach ($field in $fields) {
    if (Get-Process Gravemarch -ErrorAction SilentlyContinue) { throw 'A Gravemarch player is already running.' }
    $grown = $field -in 'ColdHarrow','GallowsHeath'
    $dir = if ($grown) { Join-Path $root "docs\shots\round40\purge\fields\final\$field" } else { Join-Path $root "docs\shots\round40\edges\final\$field" }
    $save = if ($grown) { Join-Path $root "Logs\r40_purge_fields\final\$field" } else { Join-Path $root "Logs\r40_edges\final\$field" }
    [void][IO.Directory]::CreateDirectory($dir); [void][IO.Directory]::CreateDirectory($save)
    $log = Join-Path $dir 'player.log'
    $common = @('-seed','40','-screen-width','1920','-screen-height','1080','-screen-fullscreen','0','-savedir',('"'+$save+'"'),'-logFile',('"'+$log+'"'))
    if ($field -in 'ColdHarrow','GallowsHeath') {
        $args2 = @('-autotest',('"'+$dir+'"'),'-r40fields',$field,'-edgephase','after','-fieldreference',('"'+(Join-Path $refs "${field}_start.txt")+'"'),'-startcorner','0','-camzoom','1') + $common
    } else {
        $args2 = @('-autotest',('"'+$dir+'"'),'-r40edges',$field,'-edgephase','after','-edgeposes',('"'+(Join-Path $poses "$field\poses.csv")+'"')) + $common
    }
    $p = Start-Process -FilePath $exe -ArgumentList $args2 -WorkingDirectory $root -WindowStyle Normal -PassThru
    if (!$p.WaitForExit(420000)) { $p.Kill(); $p.WaitForExit(); "TIMEOUT $field"; continue }
    "== $field exit=$($p.ExitCode) pngs=$(@(Get-ChildItem $dir -Filter *.png).Count)"
    Select-String -LiteralPath $log -Pattern "^\[Edges\] $field \S+ flat=|survey .* (PASS|FAIL)|^\[Fields\] (area|survey)" | ForEach-Object { $_.Line }
}
'EDGES PROOF DONE'
