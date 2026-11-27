#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEngine;

namespace Gravemarch.Core
{
    internal sealed class R36SoundVideo : MonoBehaviour
    {
        const int Fps = 30;
        static R36SoundVideo current;
        int frames, limit, rate, channels, firstFrame, oldFps;
        long sampleFrames;
        float startTime, startBattleSecond;
        bool sawCaptain;
        bool recording, rendererStarted, finished;
        string directory;
        BinaryWriter wav;
        readonly List<string> log = new();
        internal static float AudioTime => current && current.recording
            ? current.startTime + Mathf.Max(0, Time.frameCount - current.firstFrame) / (float)Fps
            : Time.unscaledTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, "-soundvideo");
            if (Application.isEditor || flag < 0) return;
            if (flag + 1 == args.Length || args[flag + 1].StartsWith("-"))
            {
                Debug.LogError("Expected -soundvideo <dir>");
                Application.Quit(1);
                return;
            }
            var go = new GameObject("R36 battle sound video");
            DontDestroyOnLoad(go);
            current = go.AddComponent<R36SoundVideo>();
            current.directory = Path.GetFullPath(args[flag + 1]);
            int sec = Array.IndexOf(args, "-soundvideosec");
            double duration = 60;
            if (sec >= 0 && (sec + 1 == args.Length ||
                !double.TryParse(args[sec + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out duration) ||
                !(duration > 0 && duration <= int.MaxValue / (double)Fps)))
            {
                Debug.LogError("Expected a positive -soundvideosec duration");
                current.enabled = false;
                Application.Quit(1);
                return;
            }
            int start = Array.IndexOf(args, "-soundvideostart");
            if (start >= 0 && (start + 1 == args.Length ||
                !float.TryParse(args[start + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out current.startBattleSecond) ||
                !(current.startBattleSecond >= 0f) || float.IsInfinity(current.startBattleSecond)))
            {
                Debug.LogError("Expected -soundvideostart <nonnegative battle second>");
                current.enabled = false;
                Application.Quit(1);
                return;
            }
            current.limit = Math.Max(1, (int)Math.Round(duration * Fps));
        }

        IEnumerator Start()
        {
            Hero hero = null;
            float present = 0;
            while (present < 3f || (startBattleSecond > 0f && (!Battle.I || Battle.I.time < startBattleSecond)))
            {
                yield return null;
                if (GameState.Flow != FlowState.Battle || !Battle.I || !Hero.I)
                { hero = null; present = 0; continue; }
                if (hero != Hero.I) { hero = Hero.I; present = 0; }
                present += Time.deltaTime;
            }
            var eof = new WaitForEndOfFrame();
            yield return eof;
            try
            {
                Directory.CreateDirectory(directory);
                oldFps = Time.captureFramerate;
                startTime = Time.unscaledTime;
                firstFrame = Time.frameCount + 1;
                Time.captureFramerate = Fps;
                channels = AudioSettings.speakerMode switch {
                    AudioSpeakerMode.Mono => 1, AudioSpeakerMode.Quad => 4, AudioSpeakerMode.Surround => 5,
                    AudioSpeakerMode.Mode5point1 => 6, AudioSpeakerMode.Mode7point1 => 8, _ => 2 };
                rate = AudioSettings.outputSampleRate;
                wav = new BinaryWriter(File.Create(Path.Combine(directory, "audio.wav")));
                wav.Write(new byte[44]);
                rendererStarted = AudioRenderer.Start();
                if (!rendererStarted) throw new InvalidOperationException("AudioRenderer.Start failed");
                recording = true;
                GMAudio.CueStarted += Cue;
                log.Add($"30 fps, {rate} Hz, {channels} channels. Times are seconds on the capture clock.");
                log.Add(FormattableString.Invariant($"battle start {Battle.I.time:F2} s"));
                log.Add("cue = logical start. Lead-in is included. Music already playing at time zero continues.");
            }
            catch (Exception e) { Fail(e); }
            while (recording)
            {
                yield return eof;
                try
                {
                    CaptureFrame();
                    if (frames == limit) Finish(true);
                }
                catch (Exception e) { Fail(e); }
            }
        }

        void Cue(string id, float leadIn)
        {
            double time = Math.Max(0, Time.frameCount - firstFrame) / (double)Fps + leadIn;
            log.Add(FormattableString.Invariant($"cue {time:F6} {id}"));
        }

        void CaptureFrame()
        {
            if (!sawCaptain && Battle.I && Hero.I)
                foreach (var enemy in Enemy.All)
                    if (enemy && enemy.Alive && enemy.kind == Battle.I.kCaptain)
                    {
                        float distance = Vector3.Distance(Hero.I.transform.position, enemy.Pos);
                        log.Add(FormattableString.Invariant($"captain frame={frames} battleTime={Battle.I.time:F2} distance={distance:F2}"));
                        sawCaptain = true;
                        break;
                    }
            int n = AudioRenderer.GetSampleCountForCaptureFrame();
            if (n <= 0) throw new InvalidOperationException("No samples for capture frame " + frames);
            using (var audio = new NativeArray<float>(n * channels, Allocator.Temp))
            {
                if (!AudioRenderer.Render(audio)) throw new InvalidOperationException("AudioRenderer.Render failed");
                foreach (float value in audio) wav.Write(value);
            }
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(directory, $"f_{frames:D5}.jpg"), tex.EncodeToJPG(95)); }
            finally { if (tex) Destroy(tex); }
            log.Add(FormattableString.Invariant($"frame {frames} time {frames / (double)Fps:F6} samples {sampleFrames} + {n}"));
            sampleFrames += n;
            frames++;
        }

        void Fail(Exception e)
        {
            log.Add("ERROR " + e.Message);
            Debug.LogException(e);
            Finish(false);
        }

        void Finish(bool success)
        {
            if (finished) return;
            finished = true;
            recording = false;
            GMAudio.CueStarted -= Cue;
            try
            {
                if (rendererStarted) AudioRenderer.Stop();
                Time.captureFramerate = oldFps;
                if (wav != null)
                {
                    using (wav)
                    {
                        int size = checked((int)(sampleFrames * channels * sizeof(float)));
                        wav.Seek(0, SeekOrigin.Begin);
                        wav.Write(Encoding.ASCII.GetBytes("RIFF")); wav.Write(checked(36 + size));
                        wav.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); wav.Write(16);
                        wav.Write((short)3); wav.Write((short)channels); wav.Write(rate);
                        wav.Write(rate * channels * 4); wav.Write((short)(channels * 4)); wav.Write((short)32);
                        wav.Write(Encoding.ASCII.GetBytes("data")); wav.Write(size);
                    }
                    wav = null;
                }
                log.Add($"frames {frames}, audio sample frames {sampleFrames}");
                log.Add($"ffmpeg -framerate 30 -start_number 0 -i f_%05d.jpg -i audio.wav -frames:v {frames} -c:v libx264 -pix_fmt yuv420p -c:a aac -b:a 192k -shortest battle.mp4");
                File.WriteAllLines(Path.Combine(directory, "video.txt"), log);
            }
            catch (Exception e) { success = false; Debug.LogException(e); }
            finally
            {
                GMAudio.CloseCaptureLog();
                Application.Quit(success ? 0 : 1);
            }
        }

        void OnApplicationQuit() { if (recording) Finish(false); }
    }
}
#endif

