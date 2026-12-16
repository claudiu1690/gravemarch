using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Gravemarch.Core.Editor
{
    // Invoked only by the project batch wrapper. No player, scene or save is opened.
    public static class GMAudioAudit
    {
        const string AudioRoot = "Assets/Gravemarch/Audio";

        public static void Check()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var bank = Resources.Load<GMSoundBank>("GMSoundBank");
            Require(bank && bank.mixer, "Resources/GMSoundBank and its mixer are required");
            var groups = new HashSet<string>();
            foreach (AudioMixerGroup group in bank.mixer.FindMatchingGroups("Master"))
                groups.Add(group.name);
            foreach (string bus in Enum.GetNames(typeof(SoundBus)))
            {
                Require(groups.Contains(bus), "Missing mixer group " + bus);
                Require(bank.mixer.GetFloat(bus + "Volume", out _), "Missing mixer fader " + bus);
            }

            Require(AudioSettings.GetConfiguration().numRealVoices >= GMAudio.PoolSize + 1,
                "The 24 SFX sources and dedicated music source require at least 25 real voices");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var clips = new HashSet<string>(StringComparer.Ordinal);
            Require(bank.music != null && bank.music.Length == Enum.GetValues(typeof(GMAudio.MusicSlot)).Length,
                "Expected one music slot per screen");
            Require(bank.music[(int)GMAudio.MusicSlot.Menu], "Missing title music");
            Require(bank.music[(int)GMAudio.MusicSlot.ConquestMap], "Missing map music");
            Require(bank.music[(int)GMAudio.MusicSlot.Battle] &&
                bank.music[(int)GMAudio.MusicSlot.LordDuel] == bank.music[(int)GMAudio.MusicSlot.Battle],
                "Battle and Lord duel require a shared battle loop");
            foreach (GMAudio.MusicSlot slot in Enum.GetValues(typeof(GMAudio.MusicSlot)))
            {
                AudioClip track = bank.music[(int)slot];
                if (track) ValidateClip(track, slot.ToString(), clips, music: true);
            }
            foreach (var cue in bank.cues)
            {
                Require(ids.Add(cue.id), "Duplicate cue " + cue.id);
                Require(cue.variants != null && cue.variants.Length > 0, "No takes for " + cue.id);
                Require(cue.variantDb != null && cue.variantDb.Length == cue.variants.Length, "Missing take gains for " + cue.id);
                Require(cue.maxVoices > 0 && cue.priority >= 0 && cue.priority <= 255, "Invalid voice budget " + cue.id);
                Require(cue.pitch > cue.pitchVariation && cue.cooldown >= 0, "Invalid timing " + cue.id);
                Require(!cue.loopLayer || (cue.layer && cue.maxVoices >= 2), "Sustain layer needs a clip and a second voice: " + cue.id);
                if (cue.id == "click" || cue.id == "hover")
                    Require(cue.fixedTake && cue.pitchVariation == 0 && cue.volumeVariationDb == 0 &&
                        (cue.id != "hover" || cue.cooldown >= 0.1f), "Inconsistent control cue " + cue.id);
                if (cue.id == "regent.runes")
                    Require(!cue.loop && cue.loopLayer, "Regent rune warning requires a one-shot charge and a sustained layer");
                foreach (var clip in cue.variants) ValidateClip(clip, cue.id, clips, spatial: cue.range > 0);
                if (cue.layer) ValidateClip(cue.layer, cue.id, clips, spatial: cue.range > 0);
                if (cue.layers != null)
                {
                    Require(cue.layers.Length + (cue.layer ? 2 : 1) <= cue.maxVoices, "Insufficient layer voices for " + cue.id);
                    foreach (var part in cue.layers)
                    {
                        Require(part != null && part.every >= 1 && part.delayMs >= 0, "Invalid layer timing for " + cue.id);
                        ValidateClip(part.clip, cue.id, clips, spatial: cue.range > 0);
                    }
                }
                if (cue.sigilRelease) Require(cue.layers?.Length == 2, "Expected a body and a tail for " + cue.id);
            }

            foreach (var skill in BuildData.Skills) Require(ids.Contains(skill.id), "Missing skill " + skill.id);
            foreach (string domain in new[] { "bone", "frost", "hex", "blood", "iron" })
                Require(ids.Contains("sigil." + domain), "Missing Sigil " + domain);
            foreach (string id in new[] { "swing", "swing.heavy", "hit.heavy", "hit.bone", "hit.flesh", "hurt",
                "enemy.swing", "enemy.swing.heavy", "enemy.hit", "enemy.hit.heavy", "enemy.voice", "enemy.voice.heavy",
                "enemy.step", "enemy.step.heavy", "flask.drink", "flask.ready",
                "death.bone", "death.demon", "death.many", "death.demons", "elite.tell", "elite.death", "sigil.charge",
                "step.dirt", "step.grass", "step.mud", "step.gravel", "pickup", "loot", "chest", "level", "card", "click", "hover",
                "bell", "standard.falls", "regent.sweepTell", "regent.sweep", "regent.runes",
                "regent.burst", "regent.lunge", "regent.slam", "lord", "victory", "defeat", "banner.captain",
                "banner.warden", "banner.shrine", "banner.altar", "banner.reliquary", "amb.harrow", "amb.heath",
                "amb.abbey", "amb.marsh", "amb.cinder", "amb.map", "amb.abbeyInsects", "amb.cinderWind", "amb.mapDrone",
                "lance.hit", "witchmark.hit", "shards.hit", "sigil.frost.nova", "sigil.bone.pulse", "sigil.area",
                "verdict.wave", "winterspear.nova", "gravecircle.renew", "aegis.fill", "lord.iron", "lord.frost",
                "lord.hex", "lord.blood", "lord.bone", "sigil.orb",
                "land.bell", "land.chain", "land.crow", "land.water", "ending.bell", "ending.rumble", "ending.wind",
                "ending.stone", "ending.rain", "ending.far", "ending.near", "ending.score", "ending.break", "ending.cloud" })
                Require(ids.Contains(id), "Missing game cue " + id);
            // The full Look bank adds 23 four-WAV recordings and three aliases to round 39 (132/310/5).
            var deferredWavs = new HashSet<string>(StringComparer.Ordinal);
            int requiredRecordings = 0;
            foreach (string cue in GMStep8Sound.Recordings)
            {
                if (BuildData.Skill(cue.Split('.')[0]) != null)
                {
                    Require(ids.Contains(cue), "Missing Step 8 recording " + cue);
                    requiredRecordings++;
                    continue;
                }
                foreach (string part in new[] { "body", "impact_a", "impact_b", "tail" })
                    deferredWavs.Add($"{AudioRoot}/Clips/SpellLayers/r36_{cue}_{part}.wav");
            }
            foreach (string alias in new[] { "glyph.set", "ui.hero.select", "ui.hero.confirm" })
                Require(ids.Contains(alias), "Missing Step 8 alias " + alias);
            // enemy variants (2026-12-05): the six variant behaviours play their own owned WAVs through the
            // EnemyVariantAssets object, not the cue bank; those count as used
            var variantAssets = UnityEngine.Resources.Load<Gravemarch.Core.VariantAssets>("EnemyVariantAssets");
            if (variantAssets)
                foreach (var f in typeof(Gravemarch.Core.VariantAssets).GetFields())
                    if (f.FieldType == typeof(UnityEngine.AudioClip) && f.GetValue(variantAssets) is UnityEngine.AudioClip vc && vc)
                        deferredWavs.Add(UnityEditor.AssetDatabase.GetAssetPath(vc));
            if (ids.Contains("bloodstones.hit"))
            {
                // Storm binds its sound directly on the build copy of each battle scene.
                ValidateClip(AssetDatabase.LoadAssetAtPath<AudioClip>(
                    AudioRoot + "/Clips/Skills/electric_lightning_blast_05.wav"), "Storm strike", clips, spatial: true);

                // Keep the displaced round-36 originals alongside the legacy bank tooling.
                foreach (string cue in new[] { "bolt", "bolt.hit", "bolt.burst", "redtide", "redtide.undertow",
                    "hoarfrost", "spikes", "witchmark" })
                    foreach (string part in new[] { "body", "impact_a", "impact_b", "tail" })
                    {
                        if (cue == "hoarfrost" && part == "tail") continue; // Also used by a Knight fork.
                        deferredWavs.Add($"{AudioRoot}/Clips/SpellLayers/r36_{cue}_{part}.wav");
                    }
            }
            foreach (string path in Directory.GetFiles(AudioRoot, "*.wav", SearchOption.AllDirectories))
            {
                string asset = path.Replace('\\', '/');
                Require(clips.Contains(asset) || deferredWavs.Contains(asset), "Unused copied WAV " + path);
            }
            Require(ids.Count >= 106 + 3 + requiredRecordings && clips.Count >= 218 + 4 * requiredRecordings &&
                groups.Count == 5, "Incomplete Step 8 sound bank or mixer");
            Debug.Log($"GMAudio check OK | {ids.Count} cues | {clips.Count} imported WAVs | {groups.Count} mixer groups");
        }

        static void ValidateClip(AudioClip clip, string owner, HashSet<string> clips, bool spatial = false, bool music = false)
        {
            Require(clip && clip.samples > 0 && clip.frequency > 0, "Missing or empty clip for " + owner);
            string path = AssetDatabase.GetAssetPath(clip);
            Require(path.StartsWith(AudioRoot + "/Clips/", StringComparison.Ordinal) || path.StartsWith(AudioRoot + "/Ending/", StringComparison.Ordinal), "Clip outside the sound lane " + path);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            Require(importer != null, "Missing AudioImporter " + path);
            if (music)
            {
                Require(path.StartsWith(AudioRoot + "/Clips/Music/", StringComparison.Ordinal), "Music slot outside Music folder: " + path);
                var settings = importer.defaultSampleSettings;
                Require(!importer.forceToMono && settings.sampleRateSetting == AudioSampleRateSetting.PreserveSampleRate &&
                    !settings.preloadAudioData, "Unexpected music import settings on " + path);
            }
            if (spatial) Require(importer.forceToMono && clip.channels == 1, "Spatial cue must be mono " + path);
            bool streaming = path.Contains("/Music/") || clip.length >= 20f || (path.Contains("/Ambience/") && clip.length >= 7f);
            var expected = streaming ? AudioClipLoadType.Streaming : clip.length <= 4f
                ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
            Require(clip.loadType == expected, $"Expected {expected} on {path}, imported as {clip.loadType}");
            var format = expected == AudioClipLoadType.DecompressOnLoad ? AudioCompressionFormat.PCM : AudioCompressionFormat.Vorbis;
            Require(importer.defaultSampleSettings.compressionFormat == format, "Unexpected codec on " + path);
            clips.Add(path);
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("[GMAudio audit] " + message);
        }
    }
}
