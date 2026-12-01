using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed partial class GMAudio
    {
        readonly Dictionary<AudioClip, CueState> pickerCues = new();
        float pickerMuffle;

        internal static void PlayPicker(AudioClip clip, float gainDb, float pitch = 1f, float maxSeconds = 0f)
        {
            if (!instance || !instance.enabled || !clip || RegentEnding.Active) return;
            if (!instance.pickerCues.TryGetValue(clip, out var state))
            {
                state = new CueState
                {
                    cue = new SoundCue { id = "picker." + clip.name, bus = SoundBus.UI, priority = 36 }
                };
                instance.pickerCues.Add(clip, state);
            }
            var voice = instance.Acquire(state.cue.priority);
            if (voice == null) return;
            instance.StartVoice(voice, state, default, clip, pitch, gainDb, false);
            if (maxSeconds > 0f) voice.source.SetScheduledEndTime(AudioSettings.dspTime + maxSeconds);
        }

        void TickPickerMix()
        {
            float target = GameState.Flow == FlowState.LevelUp && Hero.I ? 1f : 0f;
            pickerMuffle = Mathf.MoveTowards(pickerMuffle, target, Time.unscaledDeltaTime / (target > 0 ? .2f : .35f));
        }

        float PickerGain(Voice voice)
        {
            if (voice.state.cue.bus is not (SoundBus.SFX or SoundBus.Ambience)) return 1f;
            if (voice.lowPass)
            {
                voice.lowPass.enabled = pickerMuffle > .001f;
                voice.lowPass.cutoffFrequency = Mathf.Lerp(22000f, 1300f, pickerMuffle);
            }
            return Gain(-12f * pickerMuffle);
        }
    }
}
