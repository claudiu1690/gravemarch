using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.Core.Editor
{
    public static class GMSorcererSound
    {
        const string Clips = "Assets/Gravemarch/Audio/Clips/Skills/";

        // Mono fold-down, loudest 50 ms RMS: casts -29.5 dBFS, hits -33 dBFS. Peak ceiling -12 dBFS.
        static readonly (string id, string first, float firstDb, string second, float secondDb)[] Cues =
        {
            ("bolt", "energy_blast_small_01", -23.35f, "energy_blast_small_02", -22.72f),
            ("bolt.hit", "magic_deflect_spell_impact1", -24.90f, "magic_deflect_spell_impact2", -18.04f),
            ("bolt.burst", "energy_blast_large_01", -27.50f, "energy_blast_large_02", -27.85f),
            ("hoarfrost", "ice_spell_freeze_ground_01", -15.36f, "ice_spell_freeze_ground_02", -12.00f),
            ("hoarfrost.hit", "ice_spell_freeze_small_01", -19.00f, "ice_spell_freeze_small_02", -17.87f),
            ("glacierheart", "ice_spell_forming_shards_01", -17.52f, "ice_spell_forming_shards_02", -17.90f),
            ("glacierheart.hit", "ice_spell_impact_shatter_01", -21.05f, "ice_spell_impact_shatter_02", -20.62f),
            ("witchmark", "fear_confuse_horror_spell_01", -20.17f, "fear_confuse_horror_spell_02", -22.00f),
            ("witchmark.hit", "twinkle_glitter_dark_spell_01", -21.59f, "twinkle_glitter_dark_spell_02", -23.51f),
            ("witchfall", "dark_portal_wind_effect_01", -15.90f, "dark_portal_wind_effect_02", -15.99f),
            ("witchfall.hit", "dark_magic_conjure_blast_1", -24.75f, "dark_magic_conjure_blast_2", -24.34f),
            ("redtide", "water_spell_tidal_wave_drown_01", -21.93f, "water_spell_tidal_wave_drown_02", -23.51f),
            ("redtide.hit", "water_spell_wave_crash_01", -24.14f, "water_spell_wave_crash_02", -24.20f),
            ("redtide.undertow", "water_spell_impact_hit_01", -20.79f, "water_spell_impact_hit_02", -21.14f),
            ("bloodstones", "magic_conjure_charge1_01", -24.21f, "magic_conjure_charge1_02", -23.65f),
            ("bloodstones.hit", "glass_smashable_small_break_01", -26.56f, "glass_smashable_small_break_02", -26.95f),
            ("spikes", "rock_impact_spike_trap_01", -24.71f, "rock_impact_spike_trap_02", -24.07f),
            ("spikes.hit", "rock_earthquake_impact_01", -29.76f, "rock_earthquake_impact_02", -29.92f),
            ("charnelskull", "whoosh_magic_spell_01", -23.98f, "whoosh_magic_spell_02", -23.21f),
            ("charnelskull.hit", "rock_blast_impact_projectile_01", -28.52f, "rock_blast_impact_projectile_02", -28.49f),
        };

        [MenuItem("Gravemarch/Audio/Apply Sorcerer Spell Sounds")]
        public static void Apply()
        {
            var bank = Resources.Load<GMSoundBank>("GMSoundBank");
            if (!bank) throw new InvalidOperationException("Missing GMSoundBank");
            var cues = bank.cues.ToList();

            AudioClip Import(string name)
            {
                string path = Clips + name + ".wav";
                // GMAudioImporter owns the Skills folder settings, including mono, PCM and preload.
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (!clip || clip.channels != 1 || clip.samples <= 0 ||
                    clip.samples > clip.frequency * 1.5f || clip.loadType != AudioClipLoadType.DecompressOnLoad)
                    throw new InvalidOperationException("Invalid short skill clip at " + path);
                return clip;
            }

            Import("electric_lightning_blast_05");
            foreach (var spec in Cues)
            {
                bool impact = spec.id.Contains(".");
                var cue = new SoundCue
                {
                    id = spec.id, bus = SoundBus.SFX,
                    variants = new[] { Import(spec.first), Import(spec.second) },
                    variantDb = new[] { spec.firstDb, spec.secondDb },
                    pitchVariation = .035f, volumeVariationDb = .45f,
                    priority = impact ? 27 : 26, maxVoices = impact ? 2 : 3,
                    cooldown = impact ? .08f : .10f, range = impact ? 32f : 0f
                };
                int index = cues.FindIndex(existing => existing.id == spec.id);
                if (index >= 0) cues[index] = cue;
                else cues.Add(cue);
            }
            bank.cues = cues.ToArray();
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssetIfDirty(bank);
            Debug.Log($"[Sorcerer sound] Bound {Cues.Length} cues and imported the Storm strike.");
        }
    }
}
