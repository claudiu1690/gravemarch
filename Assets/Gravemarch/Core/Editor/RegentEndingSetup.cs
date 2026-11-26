using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravemarch.Editor
{
    public static class RegentEndingSetup
    {
        const string Ending = "Assets/Gravemarch/Audio/Ending/";
        const string Audio = "Assets/Gravemarch/Audio/";
        const string Res = "Assets/Gravemarch/Core/Resources/RegentEnding";

        static T Need<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing ending asset " + path);

        static Material MaterialAt(string name, Shader shader)
        {
            if (!shader || ShaderUtil.ShaderHasError(shader) || !shader.isSupported && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                throw new InvalidOperationException("Missing or unsupported shader for " + name);
            string path = Ending + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void Install()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var kit = AssetDatabase.LoadAssetAtPath<RegentEndingKit>(Res + "Kit.asset");
            if (!kit) { kit = ScriptableObject.CreateInstance<RegentEndingKit>(); AssetDatabase.CreateAsset(kit, Res + "Kit.asset"); }
            kit.cloud = MaterialAt("North cloud", Shader.Find("Universal Render Pipeline/Lit"));
            kit.cloud.SetFloat("_Smoothness", 0.08f);
            kit.cloud.EnableKeyword("_EMISSION");
            kit.cloud.SetColor("_EmissionColor", new Color(0.008f, 0.026f, 0.052f));
            kit.veil = Need<Shader>(Res + "Veil.shader");
            kit.dustSkin = Need<Shader>(Res + "DustSkin.shader");
            kit.shelf = Need<Shader>(Res + "Shelf.shader");
            kit.wetStone = Need<Shader>(Res + "WetStone.shader");
            if (new[] { kit.veil, kit.dustSkin, kit.shelf, kit.wetStone }.Any(ShaderUtil.ShaderHasError))
                throw new InvalidOperationException("Ending shader import failed. See the shader compiler messages.");
            kit.streak = MaterialAt("Weather particles", Need<Shader>(Res + "Drops.shader"));

            EditorUtility.SetDirty(kit);

            var bank = Need<GMSoundBank>(Audio + "Resources/GMSoundBank.asset");
            var cues = new List<SoundCue>(bank.cues);
            void Add(string id, string path, SoundBus bus, float db, bool loop = false, float pitch = 1f)
            {
                string key = "ending." + id;
                var cue = cues.SingleOrDefault(c => c.id == key);
                if (cue == null) { cue = new SoundCue { id = key }; cues.Add(cue); }
                cue.bus = bus;
                cue.variants = new[] { Need<AudioClip>(Audio + path + ".wav") };
                cue.variantDb = new[] { db };
                cue.pitch = pitch;
                cue.loop = loop;
                cue.priority = 10;
                cue.maxVoices = 1;
            }
            Add("bell", "Clips/Story/bell_large_ringing_01", SoundBus.SFX, -7.97f, pitch: 0.82f);
            Add("rumble", "Clips/Story/cinematic_deep_bass_rumble_01", SoundBus.SFX, -17.11f);
            Add("wind", "Clips/Ambience/wind_general_gusty_low_loop_02", SoundBus.Ambience, -17f, true);
            Add("stone", "Ending/Ambience/rain_light_hard_surface_loop_01", SoundBus.Ambience, -17f, true);
            Add("rain", "Ending/Ambience/rain_heavy_loop_01", SoundBus.Ambience, -14f, true);
            Add("far", "Ending/Weather/thunder_lightning_strike_rumble_05", SoundBus.SFX, -18f);
            Add("near", "Ending/Weather/thunder_lightning_strike_rumble_04", SoundBus.SFX, -9f);
            Add("score", "Ending/Music/music_low_drone_light_rain", SoundBus.Music, -12f);
            Add("break", "Clips/Story/cinematic_deep_boom_impact_01", SoundBus.SFX, -15.5f);
            Add("cloud", "Ending/Weather/thunder_lightning_strike_rumble_03", SoundBus.SFX, -18.5f);
            bank.cues = cues.ToArray();
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            Debug.Log("[RegentEnding] Installed the cloud, dust, rain and lightning kit and ten mixer cues.");
        }
    }
}
