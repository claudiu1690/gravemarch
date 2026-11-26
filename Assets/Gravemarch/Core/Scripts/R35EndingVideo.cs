#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 35 (Core A), test players only: a frame-exact video of the Regent ending with the game's own sound.
    ///   -endingtest zoom|rain -savedir <test save> -endingvideo <dir>
    /// From the moment the proof battle is ready (about 4.5 s before RegentEndingTest's strike) the game runs on a fixed
    /// 30 fps step (Time.captureFramerate), every frame is written to <dir>/f_00000.jpg and the mixer output is rendered
    /// offline with AudioRenderer (exactly one frame of samples per frame) into <dir>/audio.wav. The ending's own clock
    /// (RegentEnding.Now) follows the frame count, so the timeline, cue starts and log line up with the frames. It stops
    /// 4 s after the loot choice is on screen and quits. video.txt: frame of the kill, sample rate, frame times.
    internal sealed class R35EndingVideo : MonoBehaviour
    {
        const int Fps = 30;
        string dir; FileStream wav; BinaryWriter bw; long samples; int channels, rate, frame;
        double clockStart; bool capturing; double resultAt = -1;
        readonly List<string> log = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var a = Environment.GetCommandLineArgs();
            if (Application.isEditor || !a.Contains("-endingvideo") || !a.Contains("-endingtest")) return;
            var go = new GameObject("R35 ending video"); DontDestroyOnLoad(go); go.AddComponent<R35EndingVideo>();
        }

        void L(string s) { log.Add(s); Debug.Log("[R35EndingVideo] " + s); }

        IEnumerator Start()
        {
            dir = Path.GetFullPath(RegentEnding.Arg("-endingvideo"));
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir, "f_*.jpg")) File.Delete(f);
            while (GameState.Flow != FlowState.Battle || !Battle.I || !Battle.I.EndingTestTarget) yield return null;
            // the fixed step and the offline mixer start together, on a frame boundary
            clockStart = Time.realtimeSinceStartupAsDouble;
            Time.captureFramerate = Fps;
            RegentEnding.ClockOverride = () => clockStart + (double)frame / Fps;
            rate = AudioSettings.outputSampleRate;
            channels = AudioSettings.speakerMode switch { AudioSpeakerMode.Mono => 1, AudioSpeakerMode.Stereo => 2, AudioSpeakerMode.Quad => 4, AudioSpeakerMode.Surround => 5, AudioSpeakerMode.Mode5point1 => 6, AudioSpeakerMode.Mode7point1 => 8, _ => 2 };
            wav = new FileStream(Path.Combine(dir, "audio.wav"), FileMode.Create); bw = new BinaryWriter(wav);
            bw.Write(new byte[44]);   // header written at the end
            bool started = AudioRenderer.Start();
            L($"capture starts: {Screen.width}x{Screen.height}, {Fps} fps, audio {rate} Hz x {channels} ({AudioSettings.speakerMode}), AudioRenderer.Start {started}");
            capturing = true;
            var eof = new WaitForEndOfFrame();
            while (capturing)
            {
                yield return eof;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, $"f_{frame:00000}.jpg"), tex.EncodeToJPG(95));
                Destroy(tex);
                if (frame < 3 || frame % 150 == 0) L($"frame {frame}: deltaTime {Time.deltaTime:0.0000}, unscaledDeltaTime {Time.unscaledDeltaTime:0.0000}, timeScale {Time.timeScale}, flow {GameState.Flow}");
                frame++;
                double now = RegentEnding.Now;
                if (resultAt < 0 && !RegentEnding.Active && GameState.Flow == FlowState.Result && RegentEnding.KillClock > clockStart) resultAt = now;
                if (resultAt >= 0 && now - resultAt >= 4.0) capturing = false;
                if (frame > Fps * 120) { L("stopped at 120 s"); capturing = false; }
            }
            Finish();
        }

        void Update()
        {
            if (!capturing || bw == null) return;
            int n = AudioRenderer.GetSampleCountForCaptureFrame();
            if (n <= 0) return;
            var buf = new NativeArray<float>(n * channels, Allocator.Temp);
            if (AudioRenderer.Render(buf)) { foreach (var v in buf) bw.Write(v); samples += n; }
            buf.Dispose();
        }

        void Finish()
        {
            AudioRenderer.Stop();
            Time.captureFramerate = 0;
            long bytes = samples * channels * 4;
            bw.Seek(0, SeekOrigin.Begin);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); bw.Write((int)(36 + bytes)); bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt ")); bw.Write(16); bw.Write((short)3); bw.Write((short)channels); bw.Write(rate);
            bw.Write(rate * channels * 4); bw.Write((short)(channels * 4)); bw.Write((short)32);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data")); bw.Write((int)bytes);
            bw.Close();
            double kill = (RegentEnding.KillClock - clockStart) * Fps;
            L($"frames {frame} ({frame / (double)Fps:0.000} s); audio samples {samples} ({samples / (double)rate:0.000} s); kill at frame {kill:0.0} ({kill / Fps:0.000} s into the video)");
            File.WriteAllLines(Path.Combine(dir, "video.txt"), log);
            RegentEnding.ClockOverride = null;
            Application.Quit(0);
        }
    }
}
#endif
