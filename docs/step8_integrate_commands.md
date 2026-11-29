# Step 8A Core A integration proof

Run from Windows PowerShell on the Unity machine with all other editors and players closed. The launcher takes the project's game-window lock. Each Unity invocation goes through the main copy's wrapper. The player has the release hero gate, and a deliberately supplied `-hero sorcerer` exercises it. All editor saves, player fixtures, screenshots and receipts for this run go under a new `docs\step8_proof\integrate\<run-id>\` directory. The only player build destination is `Builds\Player_step8_integrate\Gravemarch.exe`.

```ps1
$root = 'E:\Projects\Gravemarch'
$dir = [IO.Directory]::CreateDirectory("$root\docs\step8_proof\integrate").FullName
$doc = Get-Content -LiteralPath "$root\docs\step8_integrate_commands.md" -Raw -Encoding UTF8
$sections = [regex]::Matches($doc, '(?ms)^```powershell\r?\n(.*?)^```')
if ($sections.Count -ne 1) { throw 'Expected one executable proof section' }
$runner = Join-Path $dir ("run_" + [guid]::NewGuid().ToString('N') + '.ps1')
Set-Content -LiteralPath $runner -Encoding UTF8 -Value $sections[0].Groups[1].Value
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$root\Tools\MachineLock.ps1" -Script $runner
if ($LASTEXITCODE) { throw "Integration proof exited $LASTEXITCODE" }
```

## Executable proof

```powershell
$ErrorActionPreference = 'Stop'
$root = 'E:\Projects\Gravemarch'
Set-Location -LiteralPath $root
if ($env:GM_MACHINE_LOCK -ne '1') { throw 'Run this block through the launcher' }
$rel = 'docs\step8_proof\integrate\' + [guid]::NewGuid().ToString('N')
$out = [IO.Directory]::CreateDirectory("$root\$rel").FullName
$exe = "$root\Builds\Player_step8_integrate\Gravemarch.exe"
Write-Host "Proof folder $out"

function Idle {
    if (Get-Process -Name Unity,Gravemarch -ErrorAction SilentlyContinue) { throw 'An editor or player is running' }
}
function Receipt($file, $pattern) {
    if (!(Select-String -LiteralPath $file -Pattern $pattern -Quiet)) { throw "Missing $pattern in $file" }
}
function Picture($folder, $name, $width = 1920, $height = 1080) {
    $path = Join-Path $folder ($name + '.png')
    $stream = [IO.File]::OpenRead($path)
    try {
        $header = New-Object byte[] 24
        if ($stream.Read($header, 0, 24) -ne 24 -or [BitConverter]::ToString($header, 0, 8) -ne '89-50-4E-47-0D-0A-1A-0A') { throw "Invalid PNG $path" }
        [Array]::Reverse($header, 16, 4)
        [Array]::Reverse($header, 20, 4)
        if ([BitConverter]::ToInt32($header, 16) -ne $width -or [BitConverter]::ToInt32($header, 20) -ne $height) { throw "Wrong capture size $path" }
    } finally { $stream.Dispose() }
}
function Editor($method, $label) {
    Idle
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$root\Tools\RunUnity.ps1" -projectPath $root -Method $method -Log "$rel\$label.log" -SaveDir "$rel\editor_saves\$label"
    if ($LASTEXITCODE) { throw "$method failed, see $out\$label.log" }
}
function Player($name, [string[]]$extra, $save, $width = 1920, $height = 1080) {
    Idle
    $case = [IO.Directory]::CreateDirectory("$out\$name").FullName
    $bot = [IO.Directory]::CreateDirectory("$case\bot").FullName
    if (!$save) { $save = [IO.Directory]::CreateDirectory("$case\save").FullName }
    $av = @('-autotest',$bot,'-savedir',$save,'-logFile',"$case\player.log",'-hero','sorcerer','-oldknight',
            '-battles','1','-plan','bone','-autotestProvince','cold_harrow','-autoaim','-camzoom','1',
            '-screen-fullscreen','0','-screen-width',"$width",'-screen-height',"$height") + $extra
    $quoted = @($av | ForEach-Object { '"' + $_ + '"' })
    $p = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList $quoted -PassThru
    if (!$p.WaitForExit(1800000)) { throw "Player timed out, inspect $case\player.log before restarting" }
    if ($p.ExitCode -ne 0) { throw "$name exited $($p.ExitCode)" }
    Receipt "$case\player.log" '^\[Seam\] startup hero=knight oldknight=False attack=cleave'
    if (Select-String -LiteralPath "$case\player.log" -Pattern '^\w*Exception\b|^Unhandled Exception|battle wall-clock timeout|TIMEOUT waiting for' -Quiet) { throw "Inspect $case\player.log" }
}

# Generate the owned Look cuts before binding the bank. No World builder is invoked.
Idle
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$root\Tools\Step8LookAudio.ps1" > "$out\audio-cuts.log"
if ($LASTEXITCODE) { throw 'Audio generation failed' }
Editor 'Gravemarch.CoreEditor.GMCoreBuild.Generate' 'library'
Editor 'Gravemarch.CoreEditor.GMStep8Inventory.Rebuild' 'inventory'
Receipt "$out\inventory.log" '^\[InventoryBuild\] PASS'
Editor 'GMR40Hud.Prepare' 'hud'
Editor 'Gravemarch.CoreEditor.GMStep8Look.Prepare' 'look'
Editor 'Gravemarch.Core.Editor.GMAudioAudit.Check' 'audio'
Receipt "$out\audio.log" '^GMAudio check OK'
Editor 'Gravemarch.CoreEditor.GMStep8Seam.DealCheck' 'deal'
Receipt "$out\deal.log" '^\[Seam\] PASS'
Editor 'Gravemarch.CoreEditor.GMStep8Seam.IntegratedPlayer' 'build'
Receipt "$out\build.log" '^\[GMCoreBuild\] player Succeeded, .* 0 errors, into Builds/Player_step8_integrate/Gravemarch.exe'

# Start from the committed synthetic v1 example. Make two v2 fixtures with all five old spells.
foreach ($test in 'v1','v2_mastered','v2_plain') {
    $save = [IO.Directory]::CreateDirectory("$out\fixtures\$test").FullName
    $file = Join-Path $save 'gravemarch_save.json'
    $legacy = "$root\docs\carry_r37\legacy_v1.json"
    if ($test -eq 'v1') {
        Copy-Item -LiteralPath $legacy -Destination $file
    } else {
        $d = Get-Content -Raw -LiteralPath $legacy | ConvertFrom-Json
        $d.version = 2
        $d.look.name = 'Alden'
        $oldMastery = $test -eq 'v2_mastered'
        $attack = @{id='cleave'; level=5; up=@(3,2,0,0,2); mastery=$oldMastery; capstone=$oldMastery; evolved=$oldMastery}
        $spells = @(foreach ($id in 'lance','hoarfrost','witchmark','spikes','shards') {
            @{id=$id; level=4; up=@(2,8,7,8,8); mastery=$true; capstone=$true; evolved=$true}
        })
        $carry = @{level=41; xp=73; skills=$spells; passives=@(@{id='fervour';count=2}); keystones=@()}
        if ($oldMastery) { $carry.attack = $attack } else { $carry.skills = @($attack) + $spells }
        $d | Add-Member -NotePropertyName carry -NotePropertyValue $carry
        $d | ConvertTo-Json -Depth 12 | Set-Content -Encoding UTF8 -LiteralPath $file
    }
    $original = (Get-FileHash -LiteralPath $file).Hash
    Player $test @('-step8acontinue','-seed','41') $save
    Receipt "$out\$test\player.log" '^\[8A\] Continue to battle pass=True errors=0'
    foreach ($screen in '8a_title','8a_map','8a_inventory','8a_pause','8a_resumed') { Picture "$out\$test\bot" $screen }
    $v = Get-Content -LiteralPath $file -Raw | ConvertFrom-Json
    if ($v.version -ne 3 -or $v.hero -ne 'knight' -or $v.carry.attack.id -ne 'cleave' -or
        $v.mapSeed -ne 12345 -or $v.taken -ne 1 -or 'cold_harrow' -notin $v.held -or 'frost' -notin $v.sigils -or
        $v.carried -ne 'frost' -or (Get-FileHash -LiteralPath "$file.before_step8").Hash -ne $original) { throw "$test header, conquest or backup" }
    $swaps = @(Select-String -LiteralPath "$out\$test\player.log" -Pattern '^\[Campaign\] migrated ')
    if ($test -eq 'v1') {
        if ($swaps.Count -or $v.carry.level -ne 1 -or $v.carry.skills.Count -or $v.carry.attack.mastery -or $v.look.name -ne 'Legacy Marshal') { throw 'v1 temporary build' }
    } else {
        $wave = [int]$oldMastery
        if ($swaps.Count -ne 5 -or $v.carry.level -ne 41 -or $v.carry.xp -ne 73 -or $v.look.name -ne 'Alden' -or
            $v.carry.passives[0].count -ne 2 -or !$v.carry.attack.mastery -or $v.carry.attack.capstone -ne $oldMastery -or
            $v.carry.attack.evolved -ne $oldMastery -or ($v.carry.attack.up -join ',') -ne "3,2,0,0,$wave" -or
            ($v.carry.skills.id -join ',') -ne 'rimesweep,shatterblow,markingthrust,gravequake,bonebreaker') { throw "$test attack or carry" }
        foreach ($s in $v.carry.skills) {
            $tracks = if ($s.id -eq 'bonebreaker') { '2,0,3,0,2' } else { '2,3,3,0,0' }
            if (($s.up -join ',') -ne $tracks -or !$s.mastery -or $s.capstone -or $s.evolved) { throw "Wrong tracks on $($s.id)" }
        }
    }
    if ($test -eq 'v2_mastered') {
        Player 'v3_reload' @('-step8acontinue','-seed','41') $save 1280 720
        Receipt "$out\v3_reload\player.log" '^\[8A\] Continue to battle pass=True errors=0'
        foreach ($screen in '8a_title','8a_map','8a_inventory','8a_pause','8a_resumed') { Picture "$out\v3_reload\bot" $screen 1280 720 }
        if ((Get-FileHash -LiteralPath "$file.before_step8").Hash -ne $original -or
            (Select-String -LiteralPath "$out\v3_reload\player.log" -Pattern '^\[Campaign\] migrated ' -Quiet)) { throw 'Version 3 migrated twice' }
    }
}

Player 'purge' @('-purgeproof','run','-purgeshots','1','-heldcount','0','-startlevel','1','-startskulls','0','-endkind','Treasure','-seed','40010','-nooverview') $null
Receipt "$out\purge\player.log" '^\[Purge\] result .*win=True '
Receipt "$out\purge\bot\report.txt" '^errors: 0'
foreach ($screen in '01_title','02_create_default','03_map') { Picture "$out\purge\bot" $screen }
foreach ($id in 'rimesweep','shatterblow','markingthrust','headsmansleap','rendingflurry','bonebreaker','gravequake') {
    $seed = if ($id -eq 'headsmansleap') { '73' } else { '41' }
    Player $id @('-knightnumbers','-knightshots','-technique',$id,'-seed',$seed,'-heldcount','3','-startlevel','28','-weapon','sword','-gear','soldiers_sword:0,bonewardens_mail:0,gravediggers_gauntlets:0') $null
    Receipt "$out\$id\player.log" ("^\[KnightNumbers\] " + $id + ' .*def=- result=(PASS|REVIEW)')
    Receipt "$out\$id\bot\report.txt" '^errors: 0'
    Picture "$out\$id\bot" $id
    if ($id -eq 'headsmansleap') { Picture "$out\$id\bot" 'leap_departure' }
}
Write-Host "Finished. Inspect screenshots and balance receipts under $out"
```

## Reading the results

- **Deal and bank.** The ordinary Knight has 200 first hands and 200 mid-build hands, zero spell cards, 200 first-hand crowd cards and 14 eligible passives. The other four 200-hand series exercise the editor's legacy and Sorcerer fixtures. Expect Marshal's Cleave after three small attack cards, then Shockwave. The generated Look bank currently reports 132 cues, 310 WAVs and five groups. The audit accepts extra valid cues.
- **Continue and menus.** Each Continue case produces `8a_title.png`, `8a_map.png`, `8a_inventory.png`, `8a_pause.png` and `8a_resumed.png`. Inspect the title button, Knight appearance, gear preview, clipped text and six skill slots at each resolution. The fresh Purge bot supplies `01_title.png`, `02_create_default.png` and `03_map.png` through New Game. Keep the existing lane comparison shots for the merged UI. This integration changes no UI layout or art.
- **Purge.** Expect a captain-down line, a clear line with zero left, a winning result and `purge_005.png`, `purge_arrival.png`, `purge_call.png` and `purge_last_eight.png` in the bot directory when those frames occur. Check `rollDead`, `calls`, `summoned` and the roster receipt against the plan. A `[Purge] clear with rollDead=… of roll=…` warning identifies a residual accounting mismatch. It must be followed by clear and the result. Keep the log for diagnosis.
- **Techniques.** Each run uses the shipping numbers with a solo technique, its Mastery and an uncleaved sword. Check `[KnightNumbers]` for attack share at least .25, technique share at most .35, at least two landed casts and a gap of at least 1.2 seconds. Record near misses, including `REVIEW`. Each first damaging contact produces `<technique>.png` in its bot directory. Leap also produces `leap_departure.png`. Check the authored violet trail and the landing burst. The seeded Leap run revisits the earlier battle-four stall. A defeat is a valid balance receipt and does not prove a field clear.

