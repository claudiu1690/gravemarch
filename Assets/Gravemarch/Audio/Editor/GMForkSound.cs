using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.Core.Editor
{
    public static class GMForkSound
    {
        const string Clips = "Assets/Gravemarch/Audio/Clips/";
        static readonly (string id, string path)[] Layers =
        {
            ("cleave.a", "Combat/sword_swing_heavy_02.wav"),
            ("cleave.b", "SpellLayers/r36_verdict_wave_accent.wav"),
            ("harvest.a", "Variants/whoosh_slow_deep_04.wav"),
            ("harvest.b", "Combat/sword_swing_03.wav"),
            ("rimesweep.a", "SpellLayers/r36_hoarfrost_tail.wav"),
            ("rimesweep.b", "SpellLayers/r36_lance_body.wav"),
            ("shatterblow.a", "SpellLayers/r36_rimestomp.freeze_impact_a.wav"),
            ("shatterblow.b", "SpellLayers/r36_shatterblow.shatter_tail.wav"),
            ("rimestomp.a", "SpellLayers/r36_rimestomp.freeze_body.wav"),
            ("rimestomp.b", "SpellLayers/r36_sigil_frost_tail.wav"),
            ("markingthrust.a", "Skills/r36_witchmark_hit_accent.wav"),
            ("markingthrust.b", "Variants/gas_small_flame_ignite_01.wav"),
            ("headsmansleap.a", "Combat/sword_hit_heavy_03.wav"),
            ("headsmansleap.b", "Combat/cinematic_deep_low_whoosh_impact_05.wav"),
            ("doomingblow.a", "SpellLayers/r36_sigil_hex_tail.wav"),
            ("doomingblow.b", "UI/bell_med_ringing_01.wav"),
            ("rendingflurry.a", "Combat/sword_hit_flesh_02.wav"),
            ("rendingflurry.b", "Combat/sword_swing_01.wav"),
            ("gravecircle.a", "SpellLayers/r36_gravecircle_renew_accent.wav"),
            ("gravecircle.b", "Variants/rock_door_slide_block_move_drag_02.wav"),
            ("warcry.a", "SpellLayers/r36_warcry_tail.wav"),
            ("warcry.b", "Combat/cinematic_deep_low_whoosh_impact_03.wav"),
            ("bonebreaker.a", "Combat/rock_smashable_falling_debris_02.wav"),
            ("bonebreaker.b", "Combat/bone_break_neck_snap_crack_03.wav"),
            ("gravequake.a", "SpellLayers/r36_gravequake.after_tail.wav"),
            ("gravequake.b", "Combat/rock_smashable_falling_debris_04.wav"),
            ("bulwark.a", "SpellLayers/r36_bulwark_tail.wav"),
            ("bulwark.b", "SpellLayers/r36_sigil_iron_impact_a.wav"),
            ("aegis.a", "SpellLayers/r36_aegis_fill_accent.wav"),
            ("aegis.b", "SpellLayers/r36_sigil_blood_body.wav"),
            ("fork.first", "SpellLayers/r36_sigil_orb_accent.wav"),
        };

        [MenuItem("Gravemarch/Audio/Bind Knight Fork Sounds")]
        public static void Bind()
        {
            var bank = Resources.Load<GMSoundBank>("GMSoundBank");
            if (!bank) throw new InvalidOperationException("GMSoundBank is required for Knight fork sounds.");
            var cues = bank.cues.ToList();
            foreach (var layer in Layers)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Clips + layer.path);
                if (!clip) throw new InvalidOperationException("Missing fork recording " + layer.path);
                int dot = layer.id.IndexOf('.');
                string mainId = layer.id == "fork.first" ? "sigil.bone" : layer.id.Substring(0, dot);
                var main = cues.FirstOrDefault(cue => cue.id == mainId);
                float mainGain = main?.variantDb != null && main.variantDb.Length > 0 ? main.variantDb[0] : 0f;
                cues.RemoveAll(cue => cue.id == layer.id);
                cues.Add(new SoundCue
                {
                    id = layer.id,
                    bus = main?.bus ?? SoundBus.SFX,
                    priority = main?.priority ?? 80,
                    maxVoices = 2,
                    variants = new[] { clip },
                    variantDb = new[] { mainGain - 6f }
                });
            }
            bank.cues = cues.ToArray();
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssetIfDirty(bank);
            Debug.Log($"[Fork sound] Bound {Layers.Length} cues.");
        }
    }
}
