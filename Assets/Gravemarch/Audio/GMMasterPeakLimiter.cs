using System;
using UnityEngine;

namespace Gravemarch.Core
{
    [RequireComponent(typeof(AudioListener))]
    public sealed class GMMasterPeakLimiter : MonoBehaviour
    {
        const float Ceiling = 0.84139514f; // -1.5 dBFS, including in float sound-video captures.
        float gain = 1f;
        volatile float release;

#if GM_DEBUG
        bool meter;
        static volatile float outputPeak;
        internal static float OutputPeakDb => outputPeak > 0f ? 20f * Mathf.Log10(outputPeak) : float.NegativeInfinity;
#endif

        void OnEnable()
        {
#if GM_DEBUG
            meter = Array.IndexOf(Environment.GetCommandLineArgs(), "-soundlog") >= 0;
#endif
            Configure(false);
            AudioSettings.OnAudioConfigurationChanged += Configure;
        }

        void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= Configure;

        void Configure(bool deviceChanged)
        {
            int rate = Math.Max(1, AudioSettings.outputSampleRate);
            release = (float)(1.0 - Math.Exp(-1.0 / (0.06 * rate)));
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            // One envelope across all speakers preserves stereo placement through a loud transient.
            float recover = release;
#if GM_DEBUG
            float blockPeak = 0f;
#endif
            for (int i = 0; i < data.Length; i += channels)
            {
                float peak = 0f;
                for (int c = 0; c < channels; c++) peak = Math.Max(peak, Math.Abs(data[i + c]));
                gain += (1f - gain) * recover;
                if (gain * peak > Ceiling) gain = Ceiling / peak;
                for (int c = 0; c < channels; c++) data[i + c] *= gain;
#if GM_DEBUG
                if (meter) blockPeak = Math.Max(blockPeak, peak * gain);
#endif
            }
#if GM_DEBUG
            if (blockPeak > outputPeak) outputPeak = blockPeak;
#endif
        }
    }
}
