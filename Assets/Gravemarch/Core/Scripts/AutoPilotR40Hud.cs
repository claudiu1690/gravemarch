#if GM_DEBUG
using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gravemarch.Core
{
    // Observe the stock autotest, including its campaign entry, movement and card choices.
    // This subscriber has no effect unless both proof arguments are present.
    public partial class AutoPilot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallHudProof()
        {
            string run = Arg("-r40hud");
            if (!Requested() || run == null) return;
            var host = new GameObject("Round 40 HUD proof");
            DontDestroyOnLoad(host);
            var proof = host.AddComponent<R40HudProof>();
            proof.Begin(run, Arg("-autotest"), Arg("-savedir"), Arg("-r40lane"));
        }
    }

    [DefaultExecutionOrder(20000)]
    sealed class R40HudProof : MonoBehaviour
    {
        string run, directory;
        int shots;
        bool capturing, finished;
        float entered = -1;

        internal void Begin(string requested, string output, string save, string project)
        {
            run = requested;
            var lane = Path.GetFullPath(project ?? Environment.CurrentDirectory);
            var allowed = Path.Combine(lane, "docs", "shots", "round40", "hud") + Path.DirectorySeparatorChar;
            directory = Path.GetFullPath(output);
            if (!directory.StartsWith(allowed, StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrEmpty(save) || !Path.GetFullPath(save).StartsWith(lane + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                !new[] { "arena", "lord", "keep" }.Contains(run))
            { Fail("Invalid case or output/save path"); return; }
            Application.runInBackground = true;
        }

        void LateUpdate()
        {
            if (finished || capturing || !Battle.I || GameState.Flow != FlowState.Battle) return;
            try { Observe(); }
            catch (Exception error) { Fail(error.ToString()); }
        }

        void Observe()
        {
            var hud = GMUIRoot.Instance.battle;
            if (!GMUIRoot.Instance.canvas.isActiveAndEnabled) return; // stock bot also takes HUD-free camera studies
            if (!hud.isActiveAndEnabled || !hud.goalPlate) { Fail("Player is missing the prepared HUD"); return; }
            if (finished) return;
            var b = Battle.I;
            var boss = GameState.HudBoss;
            float t = GameState.RunTime;
            bool hasBoss = boss.role != null;
            if (hasBoss != hud.bossBar.activeInHierarchy || hasBoss && (hud.bossName.text != boss.name ||
                Mathf.Abs(hud.bossFill.fillAmount - boss.hp01) > .001f))
                throw new InvalidOperationException("Visible boss name, health or lifetime differs from HudBoss");
            string state = null, goal = null;
            switch (run)
            {
                case "arena" when b.arena && GameState.ArenaWave == 1 && !GameState.ArenaBreak:
                    if (entered < 0) entered = t;
                    if (t - entered >= 4) { state = "arena"; goal = "Clear wave 1"; }
                    break;
                case "lord" when b.Named && boss.role == "lord" && t > b.lordSpawnAt + 6:
                    state = "lord";
                    goal = b.lordDuel ? "Duel the Lord" : "Defeat " + b.Named.kind.name;
                    break;
                case "keep" when b.regent && boss.role == "regent" && t >= 20:
                    if (t > 21 || GameState.BearerAlive) throw new InvalidOperationException("Expected the warded Regent at 0:20");
                    state = "keep"; goal = "Hold off the court"; break;
            }
            if (state == null) return;
            if (hud.objectiveLabel.text != goal) throw new InvalidOperationException($"{state}: expected '{goal}', saw '{hud.objectiveLabel.text}'");
            if (hud.provinceLabel.text != GMBattleHud.Heading(GameState.ProvinceName, GameState.ActIndex))
                throw new InvalidOperationException("Wrong province or act heading");
            if (hud.holdBar.activeInHierarchy != (state == "arena" || state == "keep"))
                throw new InvalidOperationException("Wrong goal progress visibility");
            capturing = true;
            StartCoroutine(Capture(hud, state));
        }

        static RectInt Pixels(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var lo = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var hi = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            int x = Mathf.RoundToInt(lo.x), y = Mathf.RoundToInt(lo.y);
            return new RectInt(x, y, Mathf.RoundToInt(hi.x) - x, Mathf.RoundToInt(hi.y) - y);
        }

        IEnumerator Capture(GMBattleHud hud, string state)
        {
            yield return new WaitForEndOfFrame();
            Texture2D frame = null, crop = null;
            try
            {
                if (GameState.Flow != FlowState.Battle) throw new InvalidOperationException("Picker opened on capture frame");
                frame = ScreenCapture.CaptureScreenshotAsTexture();
                if (!frame || !((frame.width == 1920 && frame.height == 1080) || (frame.width == 1280 && frame.height == 720)))
                    throw new InvalidOperationException("Unexpected framebuffer dimensions");
                bool lit = false;
                for (int x = 1; x <= 5; x++)
                    for (int y = 1; y <= 4; y++)
                        lit |= frame.GetPixel(frame.width*x/6, frame.height*y/5).maxColorComponent > .05f;
                if (!lit) throw new InvalidOperationException("Empty framebuffer");
                var box = Pixels(hud.goalPlate);
                float scale = frame.height / 2160f;
                if (Mathf.Abs(box.width - 760 * scale) > 1 || Mathf.Abs(box.height - 150 * scale) > 1 ||
                    box.xMin < 0 || box.yMax > frame.height) throw new InvalidOperationException("Goal plate out of bounds");
                if (hud.bossBar.activeInHierarchy)
                {
                    var rim = hud.bossBar.GetComponentsInChildren<Image>().First(i => i.name == "SPR_Frame");
                    var bar = Pixels(rim.rectTransform);
                    if (bar.width > 1100 * scale + 1 || bar.Overlaps(box) || Mathf.Abs(bar.center.x - frame.width * .5f) > 2)
                        throw new InvalidOperationException("Boss frame width, centre or overlap");
                    if (!Fits(hud.bossName, hud.bossName.text, "boss")) throw new InvalidOperationException("Boss name overflow");
                }
                File.WriteAllBytes(Path.Combine(directory, state + ".png"), frame.EncodeToPNG());
                crop = new Texture2D(box.width, box.height, TextureFormat.RGB24, false);
                crop.SetPixels(frame.GetPixels(box.x, box.y, box.width, box.height));
                crop.Apply();
                File.WriteAllBytes(Path.Combine(directory, state + "_plate.png"), crop.EncodeToPNG());
                Debug.Log($"[R40 HUD] shot PASS {state} {frame.width}x{frame.height} t={GameState.RunTime:F2} " +
                    $"heading='{hud.provinceLabel.text}' goal='{hud.objectiveLabel.text}' boss='{GameState.HudBoss.name}' plate={box.width}x{box.height}");
                shots++;
                if (shots == 1)
                {
                    finished = true;
                    Debug.Log("[R40 HUD] case PASS " + run);
                    Application.Quit(0);
                }
            }
            catch (Exception error) { Fail(error.ToString()); }
            finally { if (frame) Destroy(frame); if (crop) Destroy(crop); capturing = false; }
        }

        static bool Fits(TMP_Text label, string value, string field) => Fits(label, value, field, out _);

        static bool Fits(TMP_Text label, string value, string field, out Rect screenBounds)
        {
            label.text = value;
            label.ForceMeshUpdate();
            var rt = label.rectTransform;
            var rect = rt.rect;
            var info = label.textInfo;
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            for (int i = 0; i < info.characterCount; i++)
            {
                var c = info.characterInfo[i];
                if (!c.isVisible) continue;
                min = Vector2.Min(min, c.bottomLeft);
                max = Vector2.Max(max, c.topRight);
            }
            var lo = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(min));
            var hi = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(max));
            screenBounds = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
            bool fits = !label.isTextTruncated && info.lineCount == 1 && info.characterCount == value.Length &&
                min.x <= max.x && min.x >= rect.xMin - 1 && max.x <= rect.xMax + 1 &&
                min.y >= rect.yMin - 1 && max.y <= rect.yMax + 1;
            var pixels = Pixels(rt);
            Debug.Log($"[R40 HUD] fit {field} '{value}' screen={Screen.width}x{Screen.height} rect={pixels.width}x{pixels.height} " +
                $"fits={fits} font={label.fontSize:F1} lines={info.lineCount} chars={info.characterCount}/{value.Length} " +
                $"paddingPx(L,B,R,T)=({lo.x-pixels.xMin:F1},{lo.y-pixels.yMin:F1},{pixels.xMax-hi.x:F1},{pixels.yMax-hi.y:F1})");
            return fits;
        }

        void Fail(string reason)
        {
            finished = true;
            Debug.LogError("[R40 HUD] FAIL " + reason);
            Application.Quit(1);
        }
    }
}
#endif
