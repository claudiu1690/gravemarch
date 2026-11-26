using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;

namespace Gravemarch.Core
{
    internal sealed class RegentEndingSound
    {
        sealed class Voice { internal AudioSource source; internal float gain, fadeFrom; internal int startFrame; internal double tailEnd; internal bool tailLogged; }
        readonly Dictionary<string, Voice> voices = new();
        readonly HashSet<string> fired = new();
        readonly Transform root;
        bool fadingAll;
        AudioLowPassFilter windFilter;
        double bellStart;
        readonly GMSoundBank bank;
        readonly Dictionary<SoundBus, AudioMixerGroup> groups = new();
        internal RegentEndingSound(Transform parent)
        {
            root=new GameObject("Ending sound").transform;
            root.SetParent(parent,false);
            bank = Resources.Load<GMSoundBank>("GMSoundBank");
            if (!bank || !bank.mixer || Array.IndexOf(Environment.GetCommandLineArgs(), "-nosound") >= 0) return;
            foreach (var bus in new[] { SoundBus.Music, SoundBus.Ambience, SoundBus.SFX })
                groups[bus] = bank.mixer.FindMatchingGroups("Master/" + bus).FirstOrDefault(g => g.name == bus.ToString());
        }

        internal void Attach(Transform parent) => root.SetParent(parent,false);

        internal void PrimeBell()
        {
            var voice=MakeVoice("bell");
            if (voice!=null && voice.source.clip.loadState==AudioDataLoadState.Unloaded)
                voice.source.clip.LoadAudioData();
        }

        internal bool LogImpactBell()
        {
            if (!fired.Contains("bell") || !voices.TryGetValue("bell",out var v)) return false;
            RegentEnding.SoundLog("start bell",v.source,v.gain,bellStart);
            return true;
        }

        Voice MakeVoice(string id)
        {
            if (voices.TryGetValue(id,out var existing)) return existing;
            if (groups.Count==0) return null;
            var cue = Array.Find(bank.cues, c => c.id == "ending." + id);
            if (cue == null || !groups.TryGetValue(cue.bus, out var bus) || !bus)
            { Debug.LogError("[RegentEnding] Missing cue or mixer route for " + id); return null; }
            var go = new GameObject("Ending " + id);
            go.transform.SetParent(root, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.clip = cue.variants[0];
            s.outputAudioMixerGroup = bus;
            s.loop = cue.loop;
            s.pitch = cue.pitch;
            s.priority = cue.priority;
            s.dopplerLevel = 0f;
            s.panStereo = id == "cloud" ? .27f : id == "far" ? -0.24f : id == "near" ? 0.12f : 0f;
            if (id == "far") go.AddComponent<AudioLowPassFilter>().cutoffFrequency = 620f;
            if (id == "cloud") go.AddComponent<AudioLowPassFilter>().cutoffFrequency = 890f;
            if (id == "near") s.time = 0.56f; // enter just before this recording's main transient
            float gain = Mathf.Pow(10f, cue.variantDb[0] / 20f);
            var voice=new Voice {source=s,gain=gain};
            voices.Add(id,voice);
            return voice;
        }

        internal void Play(string id,float envelope=1f,float offset=0f,float boostDb=0f)
        {
            if (!fired.Add(id)) return;
            var v=MakeVoice(id);
            if (v==null) return;
            var s=v.source;
            v.gain=Mathf.Min(1f,v.gain*Mathf.Pow(10f,boostDb/20f));
            s.volume=v.gain*envelope; v.startFrame=Time.frameCount;
            if (id=="bell") bellStart=RegentEnding.Now;
            if (id=="cloud") v.tailEnd=AudioSettings.dspTime+s.clip.length/s.pitch;
            if (offset>0f) s.time=Mathf.Min(offset,s.clip.length-.01f);
            s.Play();
            RegentEnding.SoundLog("start "+id,s,v.gain);
        }

        internal void Level(string id, float envelope)
        {
            if (voices.TryGetValue(id, out var v)) v.source.volume = v.gain * Mathf.Clamp01(envelope);
        }

        internal void StartFlightWind()
        {
            if (fired.Contains("wind")) return;
            // Start before the recorded gust around 19 s, letting it grow as the camera leaves the hall.
            Play("wind",0f,16.7f,15.5f);
            if (!voices.TryGetValue("wind",out var voice)) return;
            windFilter=voice.source.gameObject.AddComponent<AudioLowPassFilter>();
            windFilter.lowpassResonanceQ=1f;
            windFilter.cutoffFrequency=650f;
        }

        internal void FlightWind(float level,float openness)
        {
            Level("wind",level);
            if (windFilter) windFilter.cutoffFrequency=650f*Mathf.Pow(22f,Mathf.Clamp01(openness));
        }

        internal void Tick()
        {
            foreach (var v in voices.Values)
            {
                var s = v.source;
                if (s.clip && v.tailEnd>0 && !fadingAll)
                {
                    float left=(float)(v.tailEnd-AudioSettings.dspTime);
                    if (left<.4f)
                    {
                        if (!v.tailLogged) { RegentEnding.SoundLog("cloud tail fade",s); v.tailLogged=true; }
                        s.volume=v.gain*Mathf.SmoothStep(0,1,Mathf.Clamp01(left/.4f));
                    }
                }
                if (s.clip && Time.frameCount > v.startFrame + 1 && !s.loop && !s.isPlaying && s.clip.loadState != AudioDataLoadState.Loading)
                    Stop(s);
            }
        }

        static void Stop(AudioSource s)
        {
            if (!s || !s.clip) return;
            RegentEnding.SoundLog("stop", s);
            s.Stop();
            s.clip = null;
        }

        internal void BeginFade()
        {
            fadingAll=true;
            foreach (var v in voices.Values) v.fadeFrom = v.source.volume;
        }

        internal void Fade(float level)
        {
            foreach (var v in voices.Values) v.source.volume = v.fadeFrom * level;
        }

        internal void StopAll() { foreach (var v in voices.Values) Stop(v.source); }
    }

    public sealed partial class GMAudio
    {
        // The ending loads the board directly into Result, so the usual ConquestMap flow event never fires.
        internal static void ResumeRegentMapMix(float fadeSeconds=0f)
        {
            if (!instance || !instance.enabled) return;
            instance.Landscape("map");
            instance.Music(MusicSlot.ConquestMap);
            foreach (var voice in instance.voices.Append(instance.musicVoice))
            {
                if (voice.state==null || !voice.source.loop || voice.startedFrame!=Time.frameCount) continue;
                var bus=voice.state.cue.bus;
                if (bus!=SoundBus.Ambience && bus!=SoundBus.Music) continue;
                float target=voice.baseGain;
                if (fadeSeconds>0f) instance.StartCoroutine(FadeInMapLoop(voice,fadeSeconds));
                RegentEnding.SoundLog("map loop",voice.source,target);
            }
        }

        static IEnumerator FadeInMapLoop(Voice voice,float duration)
        {
            // The map owns the pooled source. A quick exit may reassign it while this fade is running.
            var state=voice.state;
            int startFrame=voice.startedFrame;
            float target=voice.baseGain;
            voice.source.volume=0f;
            for (float t=0; t<duration; t+=RegentEnding.Dt)
            {
                if (voice.state!=state || voice.startedFrame!=startFrame) yield break;
                voice.baseGain=target*Mathf.SmoothStep(0f,1f,t/duration);
                yield return null;
            }
            if (voice.state==state && voice.startedFrame==startFrame) voice.baseGain=target;
        }
    }
}
