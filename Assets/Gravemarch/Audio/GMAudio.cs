using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Gravemarch.Core
{
    // The existing camera keeps its listener. World cues are mixed on the hero's XZ plane
    // and panned along camera right, so zoom and camera collision never change their reach.
    public sealed partial class GMAudio : MonoBehaviour
    {
        public const int PoolSize = 24;
        static GMAudio instance;
        static readonly string[] BusNames = Enum.GetNames(typeof(SoundBus));
        readonly AudioMixerGroup[] groups = new AudioMixerGroup[BusNames.Length];
        readonly System.Random random = new System.Random();
        readonly Dictionary<string, CueState> cues = new Dictionary<string, CueState>(StringComparer.Ordinal);
        readonly Voice[] voices = new Voice[PoolSize];
        Voice musicVoice;
        GMSoundBank bank;
        Camera listenerCamera;
        float hushUntil, sigilDuckUntil, pressedDuckUntil, hornDuckUntil;
        readonly List<CueState> pendingContacts = new List<CueState>(3);
#if GM_DEBUG
        internal static event Action<string, float> CueStarted;
        static float Now => R39SignalMovie.AudioTime;
        internal static void CloseCaptureLog() { if (instance) instance.CloseBattle("sound video"); }
#else
        static float Now => Time.unscaledTime;
#endif
        int storyVoices;
        readonly int[] voicesAtPriority = new int[256];
        bool overlay;
        int active, peak;
        string battleName;
        public static string LastBattleLog { get; private set; }

        sealed class CueState
        {
            public SoundCue cue;
            public float next;
            public int previous = -1, active, played, dropped, peak;
            public float contactAt, contactDistance;
            public int contactRank;
            public Vector3 contactPosition;
            public bool pendingContact;
            public int sessionPlayed, sessionDropped, sessionPeak;   // round 34 (Core A): whole-run totals for the test log
        }
        sealed class Voice
        {
            public AudioSource source;
            public AudioLowPassFilter lowPass;
            public CueState state;
            public Vector3 position;
            public float baseGain;
            public int startedFrame;
            public float startsAt;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (!instance) new GameObject("Gravemarch Audio").AddComponent<GMAudio>();
        }

        void Awake()
        {
            if (instance && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            bank = Resources.Load<GMSoundBank>("GMSoundBank");
            if (!bank || !bank.mixer) { Debug.LogError("[GMAudio] Missing sound bank or mixer"); enabled = false; return; }
            // round 34 (Core A): -nosound turns the manager off, for a frame-time A/B against the same run with sound
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-nosound") >= 0) { Debug.Log("[GMAudio] off (-nosound)"); enabled = false; return; }
            foreach (var cue in bank.cues) cues.Add(cue.id, new CueState { cue = cue });
            foreach (SoundBus bus in Enum.GetValues(typeof(SoundBus)))
            {
                var matches = bank.mixer.FindMatchingGroups(bus == SoundBus.Master ? "Master" : "Master/" + bus);
                foreach (var group in matches) if (group.name == BusNames[(int)bus]) groups[(int)bus] = group;
            }
            for (int i = 0; i < voices.Length; i++) voices[i] = CreateVoice("Voice " + (i + 1));
            musicVoice = CreateVoice("Music");
            overlay = Array.IndexOf(Environment.GetCommandLineArgs(), "-sounddebug") >= 0;
            HookEvents();
        }

        Voice CreateVoice(string label)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0;
            source.spatialBlend = 0;
            var lowPass = child.AddComponent<AudioLowPassFilter>();
            lowPass.enabled = false;
            return new Voice { source = source, lowPass = lowPass };
        }

        void Start()
        {
            foreach (SoundBus bus in Enum.GetValues(typeof(SoundBus))) ApplyVolume(bus, GetVolume(bus));
        }

        // Keep the existing Options master preference when an older installation receives audio.
        static string VolumeKey(SoundBus bus) => bus == SoundBus.Master ? "gm.volume" : "gm.audio." + bus;

        public static float GetVolume(SoundBus bus) =>
            Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey(bus), bus == SoundBus.Master ? 0.8f : 1f));

        public static void SetVolume(SoundBus bus, float linear)
        {
            linear = Mathf.Clamp01(linear);
            PlayerPrefs.SetFloat(VolumeKey(bus), linear);
            PlayerPrefs.Save();
            if (instance && instance.bank) instance.ApplyVolume(bus, linear);
        }

        void ApplyVolume(SoundBus bus, float linear)
        {
            bank.mixer.SetFloat(BusNames[(int)bus] + "Volume", linear <= 0.0001f ? -80f : 20f * Mathf.Log10(linear));
        }

        static float Gain(float db) => Mathf.Pow(10f, db * 0.05f);
        float Vary(float amount) => ((float)random.NextDouble() * 2f - 1f) * amount;
#if UNITY_EDITOR
        public static event Action<string> EditorCueRequested;
#endif
        public static void Play(string id, Vector3 position = default, float boostDb = 0f, bool pressed = false)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) EditorCueRequested?.Invoke(id);
#endif
            if (instance && instance.enabled && id != null && instance.cues.TryGetValue(id, out var state))
                instance.Trigger(state, position, boostDb, pressed);
        }

        // Projectile families retain their original cooldown-sized coalescing window.
        public static void PlayNearest(string id, Vector3 position) => PlayNearest(id, position, -1f, 0);

        static void PlayNearest(string id, Vector3 position, float windowSeconds, int soundRank)
        {
            if (!instance || !instance.enabled || id == null || !instance.cues.TryGetValue(id, out var state)) return;
            if (soundRank > 0 && instance.traceMusic) instance.rankRequests[soundRank]++;
            if (!Hero.I || RegentEnding.Active)
            {
                if (instance.traceMusic) Drop(state);
                return;
            }
            Vector3 offset = position - Hero.I.transform.position;
            float distance = offset.x * offset.x + offset.z * offset.z;
            if (state.pendingContact)
            {
                Drop(state);
                if (distance >= state.contactDistance) return;
            }
            else
            {
                state.pendingContact = true;
                state.contactAt = Now + (windowSeconds < 0f ? state.cue.cooldown : windowSeconds);
                instance.pendingContacts.Add(state);
            }
            state.contactDistance = distance;
            state.contactPosition = position;
            state.contactRank = soundRank;
        }

        void FlushContacts()
        {
            for (int i = pendingContacts.Count - 1; i >= 0; i--)
            {
                var state = pendingContacts[i];
                if (Now < state.contactAt) continue;
                state.pendingContact = false;
                pendingContacts.RemoveAt(i);
                Trigger(state, state.contactPosition, 0, soundRank: state.contactRank);
            }
        }

        static void Drop(CueState state) { state.dropped++; state.sessionDropped++; }

        void Trigger(CueState state, Vector3 position, float boostDb, bool pressed = false, int soundRank = 0,
            int firstTake = 0, int takeCount = 0)
        {
            if (RegentEnding.Active)
            {
                if (traceMusic) Drop(state);
                return;
            }
            var cue = state.cue;
            float now = Now;
            // A quick click can arrive while the same control's hover is still audible.
            if (cue.id == "click" && cues.TryGetValue("hover", out var hover) && hover.active > 0)
                StopCue("hover");
            if (cue.id == "click" && state.active > 0) StopCue("click");
            if (now < state.next || (cue.priority == 174 && storyVoices > 0) || Attenuation(cue, position, out _) <= 0f)
            { Drop(state); return; }
            // A new release replaces the previous release of this Domain, including its tail.
            if (cue.sigilRelease && state.active > 0) StopCue(cue.id);
            int required = 1;
            if (cue.layers != null)
                foreach (var part in cue.layers) if (part.every <= 1) required++;
            // An impact may have finished since the previous LateUpdate.
            if (state.active + required > cue.maxVoices)
                foreach (var v in voices)
                    if (v.state == state && Finished(v)) Release(v);
            if (state.active + required > cue.maxVoices ||
                voicesAtPriority[cue.priority] + required > SharedLimit(cue.priority) ||
                (required > 1 && !HasSlots(required, cue.priority)))
            { Drop(state); return; }
            var slot = Acquire(cue.priority);
            if (slot == null) { Drop(state); return; }
            int count = takeCount > 0 ? takeCount : cue.variants.Length;
            int previous = state.previous - firstTake;
            int take = 0;
            if (!cue.fixedTake && count > 1)
                take = previous < 0 || previous >= count ? random.Next(count) : (previous + 1 + random.Next(count - 1)) % count;
            int index = firstTake + take;
            state.previous = index;
            float pitch = cue.pitch + Vary(cue.pitchVariation);
            float variation = Vary(cue.volumeVariationDb) + boostDb + (pressed ? 4.5f : 0f);
            if (soundRank > 1)
            {
                pitch *= 1f - 0.035f * (soundRank - 1);
                variation += 0.6f * (soundRank - 1);
            }
            float db = cue.variantDb[index] + variation;
            if (cue.id == "pickup") pitch += PickupPitch(now);
            state.next = now + cue.cooldown;
            if (cue.leadIn > 0) hushUntil = Mathf.Max(hushUntil, now + cue.leadIn);
            if (cue.sigilRelease)
            {
                StopCue("sigil.charge");
                sigilDuckUntil = now + 0.4f;
            }
            if (pressed) pressedDuckUntil = now + 0.2f;
            StartVoice(slot, state, position, cue.variants[index], pitch, db, cue.loop);
#if GM_DEBUG
            CueStarted?.Invoke(cue.id, cue.leadIn);
#endif
            state.played++; state.sessionPlayed++;
            if (soundRank > 0 && traceMusic) rankPlays[soundRank]++;
            if (cue.layers != null)
                foreach (var part in cue.layers)
                {
                    if (!pressed && part.every > 1 && state.played % part.every != 0) continue;
                    if (state.active >= cue.maxVoices || voicesAtPriority[cue.priority] >= SharedLimit(cue.priority)) continue;
                    var voice = Acquire(cue.priority);
                    if (voice != null) StartVoice(voice, state, position, part.clip, pitch, part.gainDb + variation,
                        false, part.delayMs * 0.001f);
                }
            if (cue.layer && state.active < cue.maxVoices && voicesAtPriority[cue.priority] < SharedLimit(cue.priority))
            {
                var layer = Acquire(cue.priority);
                if (layer != null) StartVoice(layer, state, position, cue.layer, pitch, cue.layerDb + variation, cue.loopLayer);
            }
        }

        // Equal-priority cues share a physical voice budget as well as their individual limits.
        static int SharedLimit(int priority) => priority switch
        {
            16 => 3, 26 => 8, 27 => 4, 30 => 4, 68 => 3, 80 => 3, 100 => 6, 112 => 2, 124 => 2, 134 => 3, 144 => 4, 174 => 2, 188 => 1,
            _ => PoolSize
        };

        static bool CanSteal(Voice v, int priority)
        {
            int other = v.state.cue.priority;
            return other > 16 && other != 20 && other > priority && !v.source.loop;
        }

        bool HasSlots(int required, int priority)
        {
            foreach (var v in voices)
                if ((v.state == null || CanSteal(v, priority)) && --required == 0) return true;
            return false;
        }

        Voice Acquire(int priority)
        {
            Voice steal = null;
            foreach (var v in voices)
            {
                if (v.state == null) return v;
                var other = v.state.cue;
                if (CanSteal(v, priority) &&
                    (steal == null || other.priority > steal.state.cue.priority)) steal = v;
            }
            if (steal != null) Release(steal);
            return steal;
        }

        void StartVoice(Voice v, CueState state, Vector3 position, AudioClip clip, float pitch, float db, bool loop, float delay = 0f)
        {
            var cue = state.cue;
            v.state = state;
            v.startedFrame = Time.frameCount;
            v.position = position;
            // The round 38 skill releases/impacts and Sigils keep their attack above the sustained horn.
            if (cue.priority == 26 || cue.priority == 27 || cue.priority == 22 || cue.priority == 24)
                hornDuckUntil = Now + .12f + delay;
            v.baseGain = Gain(db);
            v.lowPass.enabled = false;
            v.source.outputAudioMixerGroup = groups[(int)cue.bus];
            v.source.loop = loop;
            v.source.clip = clip;
            v.source.pitch = pitch;
            v.source.priority = cue.priority;
            delay += cue.leadIn;
            // AudioSource.volume stops at unity. Keep the authored positive trim on immediate
            // one-shots while leaving the source fader available for ducking and distance.
            float oneShotScale = !loop && delay == 0f ? Mathf.Max(1f, v.baseGain) : 1f;
            v.baseGain /= oneShotScale;
            MixVoice(v);
            v.startsAt = Now + delay;
            if (oneShotScale > 1f) v.source.PlayOneShot(clip, oneShotScale);
            else if (delay > 0f) v.source.PlayDelayed(delay);
            else v.source.Play();
            state.active++;
            state.peak = Mathf.Max(state.peak, state.active);
            state.sessionPeak = Mathf.Max(state.sessionPeak, state.active);
            if (v == musicVoice) return;
            voicesAtPriority[cue.priority]++;
            if (cue.priority == 10) storyVoices++;
            active++;
            peak = Mathf.Max(peak, active);
        }

        float Attenuation(SoundCue cue, Vector3 position, out float pan)
        {
            pan = 0f;
            if (cue.range <= 0f || !Hero.I) return 1f;
            Vector3 delta = position - Hero.I.transform.position;
            delta.y = 0;
            float distance = delta.magnitude;
            if (distance >= cue.range) return 0f;
            if (!listenerCamera) listenerCamera = Camera.main;
            if (listenerCamera) pan = 0.7f * Mathf.Clamp(Vector3.Dot(delta, listenerCamera.transform.right) / 8f, -1f, 1f);
            float fade = 1f - Mathf.InverseLerp(2f, cue.range, distance);
            return fade * fade;
        }

        void MixVoice(Voice v)
        {
            var cue = v.state.cue;
            float gain = Attenuation(cue, v.position, out float pan);
            if (v == musicVoice)
            {
                // Boss tells can occupy the story bus throughout the Keep. Give the score
                // a bounded dip even when a tell, a bell lead-in and a Sigil overlap.
                if (battleName != null && Horde.I && Horde.I.Alive < 10) gain *= Gain(1f);
                float duck = Now < hushUntil || storyVoices > 0 ? Gain(-0.5f) : 1f;
                if (sigilDuckUntil > 0f)
                    duck = Mathf.Min(duck, Mathf.Lerp(Gain(-0.75f), 1f, Mathf.Clamp01((Now - sigilDuckUntil) / 0.6f)));
                if (Now < pressedDuckUntil) duck = Mathf.Min(duck, Gain(-0.5f));
                gain *= duck;
                if (GameState.Flow == FlowState.Paused || GameState.SigilChoiceOpen)
                    gain *= Gain(-3f);
            }
            else
            {
                if (cue.id == HornKey && Now < hornDuckUntil + .2f)
                    gain *= Mathf.Lerp(Gain(-5f), 1f, Mathf.Clamp01((Now - hornDuckUntil) / .2f));
                if (Now < hushUntil && cue.priority > 10) gain *= 0.12f;
                else if (storyVoices > 0 && (cue.priority == 144 || cue.bus == SoundBus.Ambience)) gain *= 0.66f;
                if (cue.priority == 174 && storyVoices > 0) gain = 0f;
                if (cue.bus == SoundBus.SFX && cue.priority >= 30)
                {
                    float sigil = sigilDuckUntil > 0f ? Mathf.Lerp(0.5011872f, 1f, Mathf.Clamp01((Now - sigilDuckUntil) / 0.6f)) : 1f;
                    gain *= Mathf.Min(sigil, Now < pressedDuckUntil ? 0.7079458f : 1f);
                }
            }
            gain *= PickerGain(v);
            v.source.panStereo = pan;
            v.source.volume = Mathf.Clamp01(v.baseGain * gain) * RegentEnding.BattleGain;
        }

        void Release(Voice v)
        {
            if (RegentEnding.Active) RegentEnding.SoundLog("battle stop", v.source);
            v.source.Stop();
            v.source.clip = null;
            if (v != musicVoice)
            {
                voicesAtPriority[v.state.cue.priority]--;
                if (v.state.cue.priority == 10) storyVoices--;
                active--;
            }
            v.state.active--;
            v.state = null;
        }

        static bool Finished(Voice v) =>
            !v.source.isPlaying && v.source.clip.loadState != AudioDataLoadState.Loading &&
            v.startedFrame != Time.frameCount && Now > v.startsAt + 0.05f;

        void LateUpdate()
        {
            TickPickerMix();
            if (sigilDuckUntil > 0f && Now >= sigilDuckUntil + 0.6f) sigilDuckUntil = 0f;
            if (!RegentEnding.Active) { FlushContacts(); TickBattleAudio(); }
            foreach (var v in voices) UpdateVoice(v);
            UpdateVoice(musicVoice);
            SampleMusic();
        }

        void UpdateVoice(Voice v)
        {
            if (v.state == null) return;
            if ((RegentEnding.Active && RegentEnding.BattleGain <= 0f) || Finished(v)) Release(v);
            else MixVoice(v);
        }

        void OnGUI()
        {
            if (!overlay || RegentEnding.Active) return;
            GUI.Box(new Rect(12, Screen.height - 42, 285, 30), $"Sound voices {active}/{PoolSize}    Peak {peak}");
        }

        void OnApplicationQuit() { CloseBattle("quit"); WriteSessionLog(); }
        void OnDestroy()
        {
            if (instance != this) return;
            UnhookEvents();
            CloseBattle("unloaded");
            instance = null;
        }
    }
}
