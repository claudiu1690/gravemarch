using System;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class GMR39Signals
    {
        public static void Before()
        {
            var bank = Resources.Load<GMSoundBank>("GMSoundBank");
            if (!bank || bank.cues.Any(c => c.id == "war.horn"))
                throw new InvalidOperationException("Expected the original round 38 bank");
            GMCoreBuild.BuildExe(false, "Builds/Player_r39_signals_before/Gravemarch.exe");
        }

        public static void Player()
        {
            var bank = Resources.Load<GMSoundBank>("GMSoundBank");
            var horn = bank.cues.Single(c => c.id == "war.horn");
            var rattle = bank.cues.Single(c => c.id == "soldier.startle");
            var hornNames = Enumerable.Range(1, 5).Select(i => $"battle_viking_horn_call_far_{i:00}")
                .Concat(Enumerable.Range(1, 4).Select(i => $"battle_viking_horn_call_close_{i:00}"));
            var boneNames = Enumerable.Range(1, 4).Select(i => $"bone_break_neck_snap_crack_{i:00}");
            CheckTakes(horn, hornNames.ToArray());
            CheckTakes(rattle, boneNames.ToArray());
            var layer = rattle.layers.Single();
            if (!layer.clip || layer.clip.name != "wood_block_sticks_hit_clap_rattle_05" ||
                layer.every != 1 || layer.gainDb >= rattle.variantDb.Min() || rattle.range <= 0 ||
                horn.leadIn != 0 || horn.range != 0 || horn.pitch != 1 || horn.pitchVariation != 0)
                throw new InvalidOperationException("Invalid signal cue routing or layer");
            Debug.Log("[Signals] bank OK: 9 horn takes, 4 positional bone takes, 1 quiet wood layer");
            GMCoreBuild.BuildExe(false, "Builds/Player_r39_signals/Gravemarch.exe");
        }

        static void CheckTakes(SoundCue cue, string[] names)
        {
            if (cue.bus != SoundBus.SFX || cue.variants.Length != names.Length || cue.variantDb.Length != names.Length)
                throw new InvalidOperationException("Invalid signal cue " + cue.id);
            for (int i = 0; i < names.Length; i++)
            {
                var clip = cue.variants[i];
                if (!clip || clip.name != names[i] || clip.samples <= 0 || clip.loadType != AudioClipLoadType.DecompressOnLoad)
                    throw new InvalidOperationException("Missing or incorrectly imported " + names[i]);
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                if (importer.defaultSampleSettings.compressionFormat != AudioCompressionFormat.PCM ||
                    (cue.range > 0 && clip.channels != 1))
                    throw new InvalidOperationException("Unexpected clip format " + clip.name);
            }
        }
    }
}
