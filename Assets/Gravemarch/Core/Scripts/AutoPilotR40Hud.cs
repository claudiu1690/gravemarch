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
        bool fittingDone, capturing, finished;
        float entered = -1;
        float captainWarningAt = -1, surgeWarningAt = -1;
        bool sawCaptainWarning, sawSurgeWarning, checkedCaptain, checkedSurge;

        internal void Begin(string requested, string output, string save, string project)
        {
            run = requested;
            var lane = Path.GetFullPath(project ?? Environment.CurrentDirectory);
            var allowed = Path.Combine(lane, "docs", "shots", "round40", "hud") + Path.DirectorySeparatorChar;
            directory = Path.GetFullPath(output);
            if (!directory.StartsWith(allowed, StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrEmpty(save) || !Path.GetFullPath(save).StartsWith(lane + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                !new[] { "cold", "march", "arena", "lord", "keep" }.Contains(run))
            { Fail("Invalid case or output/save path"); return; }
            GameEvents.Herald += Herald;
            Application.runInBackground = true;
        }

        void OnDestroy() => GameEvents.Herald -= Herald;
        void Herald(string kind, Vector3 where)
        {
            if (run != "cold") return;
            if (kind == "captain") captainWarningAt = Battle.I.time;
            if (kind == "surge") surgeWarningAt = Battle.I.time;
        }

        void CheckWarning(string word, float at, ref bool seen, ref bool checkedEnd)
        {
            if (at < 0 || checkedEnd) return;
            float age = Battle.I.time - at;
            var banner = GMUIRoot.Instance.banner;
            bool visible = banner.group.alpha > .5f && banner.subtitle.isActiveAndEnabled &&
                banner.subtitle.text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
            if (age > .1f && age < 2.85f)
            {
                if (!visible) { Fail("Warning disappeared early: " + word); return; }
                seen = true;
            }
            if (age < 3.12f) return;
            checkedEnd = true;
            if (!seen || visible) Fail("Warning duration: " + word);
            else Debug.Log($"[R40 HUD] warning PASS {word} seen then gone at {age:F2}s");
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
            if (!fittingDone)
            {
                fittingDone = true;
                if (run == "cold") CheckAllText(hud);
            }
            if (run == "cold")
            {
                CheckWarning("captain", captainWarningAt, ref sawCaptainWarning, ref checkedCaptain);
                CheckWarning("surge", surgeWarningAt, ref sawSurgeWarning, ref checkedSurge);
            }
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
                case "cold" when shots == 0 && t >= 30:
                    if (t > 31 || b.taken != 0 || GameState.ProvinceName != "Cold Harrow" || hasBoss)
                        throw new InvalidOperationException("Expected battle 1 at 0:30");
                    state = "hold"; goal = "Hold the field"; break;
                case "cold" when shots == 1 && t >= 120 && boss.role == "captain":
                    if (t > 133 || boss.name != "Bone Captain") throw new InvalidOperationException("Wrong Captain arrival");
                    state = "captain"; goal = "Kill the Bone Captain"; break;
                case "cold" when shots == 2 && checkedCaptain && checkedSurge && GameState.SurgeActive:
                    var ranks = GMUIRoot.Instance.canvas.GetComponentInChildren<GMRankMarkers>();
                    if (!ranks || !ranks.GetComponentsInChildren<Image>().Any(i => i.name == "Arrow" &&
                        i.isActiveAndEnabled && i.rectTransform.sizeDelta.x == 110f))
                        throw new InvalidOperationException("Missing visible surge-edge arrow");
                    Debug.Log("[R40 HUD] surge edge PASS");
                    state = "surge"; goal = "Survive the surge"; break;
                case "march" when b.march && b.InPocket:
                    if (entered < 0) entered = t;
                    if (t - entered >= 1.2f) { state = "march"; goal = "Break the ambush"; }
                    break;
                case "arena" when b.arena && GameState.ArenaWave == 1 && !GameState.ArenaBreak:
                    if (entered < 0) entered = t;
                    if (t - entered >= 4) { state = "arena"; goal = "Clear wave 1"; }
                    break;
                case "lord" when b.duelPhase == 2 && boss.role == "lord" && t > b.lordSpawnAt + 6:
                    state = "lord"; goal = "Duel the Lord"; break;
                case "keep" when b.regent && boss.role == "regent" && t >= 20:
                    if (t > 21 || GameState.BearerAlive) throw new InvalidOperationException("Expected the warded Regent at 0:20");
                    state = "keep"; goal = "Hold off the court"; break;
            }
            if (state == null) return;
            if (hud.objectiveLabel.text != goal) throw new InvalidOperationException($"{state}: expected '{goal}', saw '{hud.objectiveLabel.text}'");
            if (hud.provinceLabel.text != GMBattleHud.Heading(GameState.ProvinceName, GameState.ActIndex))
                throw new InvalidOperationException("Wrong province or act heading");
            if (hud.holdBar.activeInHierarchy != (state == "march" || state == "arena" || state == "keep"))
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
                if (run != "cold" || state == "surge")
                {
                    finished = true;
                    Debug.Log("[R40 HUD] case PASS " + run);
                    Application.Quit(0);
                }
            }
            catch (Exception error) { Fail(error.ToString()); }
            finally { if (frame) Destroy(frame); if (crop) Destroy(crop); capturing = false; }
        }

        static void CheckAllText(GMBattleHud hud)
        {
            Canvas.ForceUpdateCanvases();
            string goal = hud.objectiveLabel.text, heading = hud.provinceLabel.text;
            int count = 0, failures = 0;
            try
            {
                foreach (GMBattleHud.Goal kind in Enum.GetValues(typeof(GMBattleHud.Goal)))
                {
                    bool numbered = kind == GMBattleHud.Goal.Wave || kind == GMBattleHud.Goal.NextWave;
                    int max = numbered ? GameState.ArenaWaves : 1;
                    for (int n = 1; n <= max; n++)
                    {
                        count++;
                        if (!Fits(hud.objectiveLabel, GMBattleHud.GoalLine(kind, n), "goal")) failures++;
                    }
                }
                if (!CheckPurgeLayout(hud)) failures++;
                foreach (var province in GameState.Provinces.Where(p => p != null && !string.IsNullOrEmpty(p.name)))
                    for (int act = 1; act <= 3; act++)
                        if (!Fits(hud.provinceLabel, GMBattleHud.Heading(province.name, act), "heading")) failures++;
            }
            finally
            {
                hud.objectiveLabel.text = goal; hud.provinceLabel.text = heading;
                hud.objectiveLabel.ForceMeshUpdate(); hud.provinceLabel.ForceMeshUpdate();
            }
            if (failures > 0) throw new InvalidOperationException($"{failures} labels failed fit");
            Debug.Log($"[R40 HUD] fit PASS {count} goals {Screen.width}x{Screen.height}");
        }

        // A layout fixture for Signals. The cold battle never publishes or displays a Purge count.
        static bool CheckPurgeLayout(GMBattleHud hud)
        {
            var counter = hud.goalCountLabel;
            string previous = counter.text;
            bool active = counter.gameObject.activeSelf;
            try
            {
                counter.gameObject.SetActive(true);
                bool fits = Fits(hud.objectiveLabel, "PURGE THE FIELD", "purge", out var title);
                foreach (string value in new[] { "Dead left: 46", "Dead left: 999" })
                {
                    bool countFits = Fits(counter, value, "count", out var digits);
                    float gap = digits.xMin - title.xMax;
                    fits &= countFits && gap >= 8 * Screen.height / 1080f;
                    Debug.Log($"[R40 HUD] purge layout '{value}' gap={gap:F1}px fits={fits}");
                }
                if (fits) Debug.Log($"[R40 HUD] purge layout PASS {Screen.width}x{Screen.height}");
                return fits;
            }
            finally
            {
                counter.text = previous;
                counter.gameObject.SetActive(active);
            }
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
