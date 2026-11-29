[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$clips = Join-Path $root 'Assets\Gravemarch\Audio\Clips'
$pack = 'E:\Assets\Gamemaster_Audio_Pro_Sound_Collection_v1.3_16bit_48k\Gamemaster Audio - Pro Sound Collection v1.3 - 16bit 48k'
$encoder = (Get-Command ffmpeg -CommandType Application).Source
$source = @{}
foreach ($file in Get-ChildItem -LiteralPath $pack -Recurse -File -Filter '*.wav') {
    if ($source.ContainsKey($file.BaseName)) { $source[$file.BaseName] = $null } else { $source[$file.BaseName] = $file.FullName }
}
foreach ($dir in 'SpellLayers','Skills','Combat','Steps') {
    foreach ($file in Get-ChildItem -LiteralPath "$clips\$dir" -File -Filter '*.wav') { $source["project/$($file.BaseName)"] = $file.FullName }
}
# id, body, two impacts, tail, three cut lengths in seconds, low-pass Hz.
# Project cuts are sourced in docs/audio_clips_r36.md.
$recipes = @'
bolt casting_charge_matter_fast_03 casting_charge_matter_fast_01 casting_charge_matter_fast_02 whoosh_swish_small_01 .12 .095 .11 4200
bolt.hit whoosh_swish_small_01 casting_charge_matter_fast_02 casting_charge_matter_fast_03 casting_charge_matter_fast_01 .08 .075 .08 3500
bolt.burst casting_charge_matter_fast_01 dark_magic_conjure_blast_1 dark_magic_conjure_blast_2 casting_charge_matter_fast_03 .12 .18 .15 4100
rimesweep whoosh_weapon_knife_swing_01 ice_spell_freeze_frost_01 ice_spell_freeze_frost_02 ice_spell_freeze_frost_05 .26 .21 .30 7900
shatterblow project/sword_swing_heavy_01 project/sword_hit_heavy_01 project/sword_hit_heavy_02 ice_spell_impact_shatter_02 .28 .25 .25 6900
shatterblow.shatter project/sword_hit_heavy_02 ice_spell_impact_shatter_01 ice_spell_impact_shatter_02 ice_spell_impact_shatter_03 .14 .32 .3 8400
markingthrust whoosh_swish_med_fast_01 project/sword_swing_01 project/sword_swing_02 project/r36_witchmark_hit_accent .19 .16 .20 4200
headsmansleap dark_wind_suck_conjure_01 whoosh_low_deep_01 whoosh_low_deep_soft_01 whoosh_swish_med_01 .38 .24 .19 4800
headsmansleap.land rock_earthquake_impact_02 rock_earthquake_impact_01 project/sword_hit_heavy_01 wood_tree_branch_break_03 .30 .28 .25 5700
rendingflurry whoosh_weapon_knife_swing_01 project/r36_harvest_impact_a punch_grit_wet_impact_01 project/sword_swing_03 .12 .13 .14 6700
bonebreaker kick_hard_impact_01 bone_break_neck_snap_crack_01 bone_break_neck_snap_crack_02 punch_general_body_impact_01 .24 .18 .18 5500
gravequake rock_earthquake_impact_01 rock_earthquake_impact_02 wood_tree_branch_break_03 bone_break_neck_snap_crack_03 .51 .33 .36 5800
gravequake.after wood_tree_branch_break_03 rock_earthquake_impact_02 rock_earthquake_impact_01 wood_tree_branch_break_01 .23 .27 .28 4100
rimestomp project/footstep_gravel_run_03 rock_earthquake_impact_01 rock_earthquake_impact_02 ice_spell_freeze_frost_03 .2 .20 .28 5400
rimestomp.freeze ice_spell_freeze_frost_04 ice_spell_freeze_frost_01 ice_spell_freeze_frost_02 ice_spell_impact_shatter_01 .24 .21 .25 7700
doomingblow punch_head_weapon_bat_impact_01 punch_blocked_01 punch_general_body_impact_01 project/r36_witchmark_hit_accent .22 .18 .20 3900
warcry voice_male_d_battle_shout_01 punch_low_deep_impact_01 punch_blocked_01 whoosh_low_deep_soft_01 .68 .12 .17 5800
glyph project/r36_gravecircle_body wood_tree_branch_break_01 wood_tree_branch_break_03 project/r36_witchmark_hit_accent .18 .09 .15 2800
glyph.go project/r36_gravecircle_body dark_magic_conjure_blast_3 dark_magic_conjure_blast_4 project/r36_gravecircle_tail .23 .35 .29 5100
bloodray water_running_shower_dripping_loop_01 project/r36_aegis_impact_a project/r36_aegis_impact_b project/r36_aegis_body 1.5 .14 .36 1550
bloodray.end water_splash_small_item_01 punch_grit_wet_impact_01 project/r36_aegis_impact_b water_drop_drip_single_01 .13 .15 .18 2400
redtide water_splash_object_body_01 project/r36_aegis_impact_a project/r36_aegis_impact_b dark_wind_suck_conjure_01 .38 .25 .33 4200
redtide.undertow dark_wind_suck_conjure_01 water_splash_small_item_01 water_splash_object_body_01 project/r36_aegis_body .39 .20 .27 3100
'@
$culture = [Globalization.CultureInfo]::InvariantCulture
foreach ($row in $recipes.Trim().Split([char]10)) {
    $v = $row.Trim() -split '\s+'
    if ($v.Count -ne 9) { throw "Bad recording recipe $row" }
    $id = $v[0]
    for ($i=0; $i -lt 4; $i++) {
        $src = $source[$v[1+$i]]
        if (!$src) { throw "Missing or ambiguous Gamemaster take $($v[1+$i])" }
        $part = @('body','impact_a','impact_b','tail')[$i]
        $sec = [double]::Parse($v[@(5,6,6,7)[$i]],$culture)
        $fade = [Math]::Min(.055,$sec/4)
        $filter = "silenceremove=start_periods=1:start_duration=0.001:start_threshold=-53dB,atrim=duration=$($sec.ToString($culture)),asetpts=PTS-STARTPTS,lowpass=f=$($v[8]),afade=t=in:d=0.003,afade=t=out:st=$(($sec-$fade).ToString($culture)):d=$($fade.ToString($culture))"
        if ($part -eq 'body' -and $id -eq 'rendingflurry') { $filter += ',aecho=0.85:0.9:115|230:0.85|0.70' }
        $out = Join-Path $clips ("SpellLayers\r36_{0}_{1}.wav" -f $id,$part)
        & $encoder -nostdin -hide_banner -loglevel error -y -i $src -af $filter -ar 48000 -ac 2 -c:a pcm_s16le $out
        if ($LASTEXITCODE -ne 0 -or (Get-Item -LiteralPath $out).Length -lt 1000) { throw "Failed to cut $out" }
    }
    Write-Output "[LookAudio] $id 4 layers"
}

# A short cut at the head of a charge can be far quieter than its original peak.
# Normalize the trimmed passage before the bank assigns negative Unity source gains.
$ids = @($recipes.Trim().Split([char]10) | ForEach-Object { ($_.Trim() -split '\s+')[0] })
$normalize = @'
import array
import math
import os
from pathlib import Path
import sys
import wave

folder = Path(sys.argv[1])
for cue in sys.argv[2:]:
    for layer in ("body", "impact_a", "impact_b", "tail"):
        path = folder / ("r36_" + cue + "_" + layer + ".wav")
        with wave.open(str(path), "rb") as source:
            fmt = source.getparams()
            pcm = array.array("h", source.readframes(fmt.nframes))
        peak = max(map(abs, pcm), default=0)
        if fmt.sampwidth != 2 or fmt.nchannels != 2 or fmt.framerate != 48000 or not peak:
            raise ValueError("Empty or unexpected PCM for " + str(path))
        gain = 32767 * math.pow(10, -3 / 20) / peak
        data = array.array("h", (round(value * gain) for value in pcm))
        scratch = path.with_suffix(".look-tmp")
        with wave.open(str(scratch), "wb") as dest:
            dest.setparams(fmt)
            dest.writeframes(data.tobytes())
        os.replace(scratch, path)
'@
$normalize | python - "$clips\SpellLayers" @ids
if ($LASTEXITCODE) { throw 'Layer format or peak normalization failed' }
Write-Output "[LookAudio] $($ids.Count * 4) peak-normalized PCM layers"
