using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Gravemarch.Core
{
    public enum SoundBus { Master, Music, SFX, UI, Ambience }

    [Serializable]
    public sealed class SoundLayer
    {
        public AudioClip clip;
        public float gainDb;
        public int delayMs;
        public int every = 1;
    }

    [Serializable]
    public sealed class SoundCue
    {
        public string id;
        public SoundBus bus;
        public AudioClip[] variants;
        public AudioClip layer;
        public SoundLayer[] layers;
        public bool sigilRelease;
        public bool fixedTake; // Always use the first authored take for consistent control feedback.
        public float[] variantDb;
        public float layerDb, pitch = 1f, pitchVariation, volumeVariationDb;
        public int priority, maxVoices = 1;
        public float cooldown, range, leadIn;
        public bool loop, loopLayer;

        public SoundCue WithId(string alias)
        {
            var copy = (SoundCue)MemberwiseClone();
            copy.id = alias;
            return copy;
        }
    }

    public sealed class GMSoundBank : ScriptableObject
    {
        public AudioMixer mixer;
        public SoundCue[] cues;
        // Optional owner-approved tracks, in MusicSlot order.
        public AudioClip[] music = new AudioClip[6];
    }
}
