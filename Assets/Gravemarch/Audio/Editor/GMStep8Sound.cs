using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Gravemarch.Core.Editor
{
    public static class GMStep8Sound
    {
        const string Folder="Assets/Gravemarch/Audio/Clips/SpellLayers/";
        public static readonly string[] Recordings = ("bolt bolt.hit bolt.burst rimesweep shatterblow shatterblow.shatter " +
            "markingthrust headsmansleap headsmansleap.land rendingflurry bonebreaker gravequake gravequake.after " +
            "rimestomp rimestomp.freeze doomingblow warcry glyph glyph.go bloodray bloodray.end " +
            "redtide redtide.undertow").Split(' ');

        public static void Bind()
        {
            var bank=Resources.Load<GMSoundBank>("GMSoundBank");
            if (!bank || !bank.mixer) throw new InvalidOperationException("Missing round 38 sound bank");
            var cues=bank.cues.ToList();
            var reference=cues.Single(c=>c.id=="lance");
            var levels=new Dictionary<AudioClip,float>();
            float Level(AudioClip clip)
            {
                if (levels.TryGetValue(clip,out float level)) return level;
                return levels[clip]=Measure(clip);
            }
            SoundLayer Part(AudioClip c,float target,int delay,int every) => new() {
                clip=c,gainDb=Mathf.Clamp(target-Level(c),-50,0),delayMs=delay,every=every };
            float referenceLevel=Level(reference.variants[0])+reference.variantDb[0];
            void Put(SoundCue c) { cues.RemoveAll(old=>old.id==c.id); cues.Add(c); }
            foreach (string id in Recordings) {
                AudioClip Clip(string part) => AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+"r36_"+id+"_"+part+".wav")
                    ?? throw new InvalidOperationException("Run Step8LookAudio.ps1; missing "+id+"/"+part);
                bool bolt=id.StartsWith("bolt",StringComparison.Ordinal);
                float target=referenceLevel-(bolt ? (id=="bolt.hit" ? 13 : 10) : id=="glyph" ? 5 : 2);
                var a=Clip("impact_a"); var b=Clip("impact_b"); var body=Clip("body"); var tail=Clip("tail");
                // Follow the round 38 bus/voice allocation. The horn remains ahead of skill transients.
                Put(new SoundCue { id=id,bus=reference.bus,priority=reference.priority,maxVoices=3,
                    cooldown=bolt ? .18f : .12f,pitch=1,pitchVariation=.035f,volumeVariationDb=.45f,
                    variants=new[]{a,b},variantDb=new[]{Mathf.Min(0,target-Level(a)),Mathf.Min(0,target-Level(b))},
                    layers=new[]{Part(body,target+(id=="warcry" || id=="bloodray" ? 1 : -3),0,1),
                        Part(tail,target-8,bolt ? 25 : 65,bolt ? 3 : 1)} });
            }
            void Alias(string alias,string original)
            {
                var src=cues.Single(c=>c.id==original);
                Put(src.WithId(alias));
            }
            Alias("glyph.set","glyph"); Alias("ui.hero.select","click"); Alias("ui.hero.confirm","click");
            // The four Sorcerer spells added in the sandbox have no recordings yet: borrow the matching Domain cue.
            Alias("glacierheart","winterspear.nova"); Alias("witchfall","sigil.hex");
            Alias("bloodstones","sigil.blood"); Alias("charnelskull","sigil.bone");
            foreach (var skill in BuildData.Skills)
                if (!cues.Any(c=>c.id==skill.id)) throw new InvalidOperationException("Missing skill cue "+skill.id);
            Mix(bank,cues,Level);
            bank.cues=cues.ToArray();
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssetIfDirty(bank);
            Debug.Log($"[LookAudio] {Recordings.Length} recordings, {Recordings.Length*4} layers, 3 aliases, {cues.Count} bank cues");
            // 14 Dec: the Sorcerer's own spell sounds win over the round 36 recordings and Sigil aliases above
            // (this bind runs before every build and was putting the old bolt/redtide/witchfall/... cues back).
            GMSorcererSound.Apply();
        }

        static float Measure(AudioClip clip)
        {
            if (clip.loadType == AudioClipLoadType.DecompressOnLoad &&
                (!clip.loadInBackground || clip.loadState == AudioDataLoadState.Loaded))
                return MeasurePcm(clip);

            string path = AssetDatabase.GetAssetPath(clip);
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
                throw new InvalidOperationException("Missing audio importer for " + clip.name);

            var platform = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
            bool hadOverride = importer.ContainsSampleSettingsOverride(platform);
            var original = importer.GetOverrideSampleSettings(platform);
            bool loadInBackground = importer.loadInBackground;
            var readable = original;
            readable.loadType = AudioClipLoadType.DecompressOnLoad;
            readable.compressionFormat = AudioCompressionFormat.PCM;
            readable.preloadAudioData = true;

            // GMAudioImporter reapplies the runtime defaults on every import.
            if (!importer.SetOverrideSampleSettings(platform, readable))
                throw new BuildFailedException("Cannot set audio measurement override for " + path);
            try
            {
                importer.loadInBackground = false;
                ReimportAudio(path);
                var reloaded = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (!reloaded || reloaded.loadType != AudioClipLoadType.DecompressOnLoad)
                    throw new BuildFailedException("Audio measurement reimport did not decompress " + path);
                return MeasurePcm(reloaded);
            }
            finally
            {
                var restored = (AudioImporter)AssetImporter.GetAtPath(path);
                restored.loadInBackground = loadInBackground;
                bool settingsRestored = hadOverride
                    ? restored.SetOverrideSampleSettings(platform, original)
                    : restored.ClearSampleSettingOverride(platform);
                if (!settingsRestored)
                    throw new BuildFailedException("Cannot restore audio import settings for " + path);
                ReimportAudio(path);
            }
        }

        static void ReimportAudio(string path)
        {
            AssetDatabase.WriteImportSettingsIfDirty(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        static float MeasurePcm(AudioClip clip)
        {
            if (clip.loadState != AudioDataLoadState.Loaded &&
                (!clip.LoadAudioData() || clip.loadState != AudioDataLoadState.Loaded))
                throw new InvalidOperationException("Cannot load audio data for " + clip.name);
            var pcm = new float[clip.samples * clip.channels];
            if (!clip.GetData(pcm, 0)) throw new InvalidOperationException("Cannot measure " + clip.name);
            // Loudest 50 ms RMS window avoids boosting leading silence or a long quiet tail.
            int window = clip.channels * Math.Max(1, clip.frequency / 20);
            double peak = 0;
            for (int i = 0; i < pcm.Length; i += window)
            {
                double power = 0;
                int end = Math.Min(i + window, pcm.Length);
                for (int j = i; j < end; j++) power += (double)pcm[j] * pcm[j];
                peak = Math.Max(peak, power / (end - i));
            }
            if (peak < 1e-9) throw new InvalidOperationException("Silent take " + clip.name);
            return (float)(10 * Math.Log10(peak));
        }

        // Round 38 mix check (no listening possible here): the loudest 50 ms of each cue's takes plus its take gain and
        // its bus fader. The bolt family must be the quietest skill cues; captain, elite, Lord and Regent cues must sit
        // above every hero skill cue. Logs [LookMix] rows and one verdict line.
        static void Mix(GMSoundBank bank,List<SoundCue> cues,Func<AudioClip,float> level)
        {
            float Fader(SoundCue c) => bank.mixer.GetFloat(c.bus+"Volume",out float db) ? db : 0;
            float Loud(SoundCue c) {
                float best=-200;
                for (int i=0;i<c.variants.Length;i++)
                    if (c.variants[i])
                        try { best=Math.Max(best,level(c.variants[i])+(c.variantDb!=null && i<c.variantDb.Length ? c.variantDb[i] : 0)); }
                        catch (InvalidOperationException) { } // An unreadable or silent take has no measured level.
                return best+Fader(c);
            }
            var hero=new HashSet<string>(Recordings.Concat(BuildData.Skills.Select(k=>k.id)));
            bool Enemy(string id) => !hero.Contains(id) && System.Text.RegularExpressions.Regex.IsMatch(id,@"(captain|elite|lord|regent|champion|warden)",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase) && !id.StartsWith("banner.",StringComparison.Ordinal);
            var heroRows=cues.Where(c=>hero.Contains(c.id) && c.variants!=null && c.variants.Length>0).Select(c=>(c.id,db:Loud(c))).Where(r=>r.db>-199).OrderBy(r=>r.db).ToList();
            var enemyRows=cues.Where(c=>Enemy(c.id) && c.variants!=null && c.variants.Length>0).Select(c=>(c.id,db:Loud(c))).Where(r=>r.db>-199).OrderBy(r=>r.db).ToList();
            foreach (var r in heroRows) Debug.Log($"[LookMix] hero {r.id} {r.db:0.0} dB");
            foreach (var r in enemyRows) Debug.Log($"[LookMix] enemy {r.id} {r.db:0.0} dB");
            var bolt=heroRows.Where(r=>r.id.StartsWith("bolt",StringComparison.Ordinal)).ToList();
            var other=heroRows.Where(r=>!r.id.StartsWith("bolt",StringComparison.Ordinal)).ToList();
            bool boltQuietest=bolt.Count>0 && other.Count>0 && bolt.Max(r=>r.db)<other.Min(r=>r.db);
            float heroMax=heroRows.Count>0 ? heroRows.Max(r=>r.db) : -200;
            var under=enemyRows.Where(r=>r.db<=heroMax).Select(r=>r.id).ToList();
            // Step 8's own cues against the enemy cues (the round 38 hero cues above some enemy cues are unchanged).
            float newMax=heroRows.Where(r=>Recordings.Contains(r.id)).Select(r=>r.db).DefaultIfEmpty(-200).Max();
            var underNew=enemyRows.Where(r=>r.db<=newMax).Select(r=>r.id).ToList();
            Debug.Log($"[LookMix] step8Max={newMax:0.0} enemiesUnderStep8={(underNew.Count==0 ? "none" : string.Join(",",underNew))}");
            Debug.Log($"[LookMix] boltMax={(bolt.Count>0 ? bolt.Max(r=>r.db) : 0):0.0} otherSkillMin={(other.Count>0 ? other.Min(r=>r.db) : 0):0.0} " +
                $"heroMax={heroMax:0.0} enemyMin={(enemyRows.Count>0 ? enemyRows.Min(r=>r.db) : 0):0.0} boltQuietest={boltQuietest} " +
                $"enemiesUnderHero={(under.Count==0 ? "none" : string.Join(",",under))}");
        }
    }
}
