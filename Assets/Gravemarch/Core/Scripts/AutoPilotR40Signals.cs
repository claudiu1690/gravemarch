#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallPurgeSignals()
        {
            if (!Requested() || !Environment.GetCommandLineArgs().Contains("-purgefake")) return;
            var host = new GameObject("Purge signals proof");
            DontDestroyOnLoad(host);
            host.AddComponent<R40SignalsProof>();
        }
    }

    // Feed the public battle snapshot after Core's Update, then the fake boss between
    // the stock HudBossFeed and the HUD's LateUpdate. Both players receive identical inputs.
    [DefaultExecutionOrder(50)]
    sealed class R40SignalsProof : MonoBehaviour
    {
        string directory;
        bool before, field, shrine, captain, boss;
        int act = 2, roll = 80, left = 46, horns, rattles, frames;
        Vector3 shrinePos, callPos;
        readonly List<Vector3> packs = new();
        GMBattleHud Hud => GMUIRoot.Instance.battle;
        GMBannerView Banner => GMUIRoot.Instance.banner;
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }

        void Update()
        {
            if (!field) return;
            // Keep the rendered field and its presentation clocks live during the scripted sequence.
            Battle.I.time += Time.deltaTime;
            GameState.RunTime = Battle.I.time;
            GameState.BattleWoke = true;
            FxPool.Tick();
            GameState.FieldRoll = roll;
            GameState.FieldLeft = left;
            GameState.CaptainCame = captain;
            GameState.LastPacks = packs;
            GameState.ActIndex = act;
            GameState.ShrineActive = shrine;
            if (shrine)
            {
                GameState.ShrineNeed = 8;
                GameState.ShrineKills = 5;
                GameState.ShrineTimeLeft = 0;
                GameState.ObjectivePoint = shrinePos;
            }
        }
        void LateUpdate()
        {
            if (field) GameState.HudBoss = boss ? ("captain", "Bone Captain", .8f) : (null, null, -1f);
        }

        void Cue(string key, float delay)
        {
            if (key == "war.horn") horns++;
            if (key == "captain.call") rattles++;
        }
        void OnDestroy() => GMAudio.CueStarted -= Cue;

        // Unity normally swallows a nested coroutine exception. Give the dispatcher a failing exit.
        IEnumerator Start()
        {
            var work = new Stack<IEnumerator>();
            work.Push(Run());
            while (work.Count > 0)
            {
                object wait;
                try
                {
                    var task = work.Peek();
                    if (!task.MoveNext()) { work.Pop(); continue; }
                    wait = task.Current;
                    if (wait is IEnumerator nested) { work.Push(nested); continue; }
                }
                catch (Exception e)
                {
                    Debug.LogError("[R40 Signals] FAIL " + e);
                    Application.Quit(2);
                    yield break;
                }
                yield return wait;
            }
            Debug.Log($"[R40 Signals] case PASS {(before ? "before" : "after")} {Screen.width}x{Screen.height} frames={frames}");
            Application.Quit(0);
        }

        static IEnumerator Until(Func<bool> ready, string description)
        {
            float end = Time.realtimeSinceStartup + 100;
            while (!ready())
            {
                Check(Time.realtimeSinceStartup < end, "Timeout waiting for " + description);
                yield return null;
            }
        }

        IEnumerator Run()
        {
            var pass = GMMapUi.Argument("-r40signals");
            Check(pass == "before" || pass == "after", "Expected -r40signals before or after");
            before = pass == "before";
            string output = GMMapUi.Argument("-signalsout");
            Check(GMMapShots.Isolated(output) && GMMapShots.Isolated(GMMapUi.Argument("-autotest")) &&
                GMMapShots.Isolated(GMMapUi.Argument("-savedir")), "Output and save must be inside the lane");
            directory = Path.GetFullPath(output);
            var root = Path.Combine(Environment.CurrentDirectory, "docs", "shots", "round40", "purge", "signals");
            Check(directory.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "Unexpected proof root");
            Directory.CreateDirectory(directory);
            Application.runInBackground = true;
            GMAudio.CueStarted += Cue;
            yield return Until(() => AutoPilot.I && GM.I && !GM.I.LoadingScene && GameState.Flow == FlowState.ConquestMap, "the campaign map");
            AutoPilot.I.StopAllCoroutines();
            Check(Screen.width == int.Parse(GMMapUi.Argument("-screen-width")) &&
                Screen.height == int.Parse(GMMapUi.Argument("-screen-height")), "Wrong player resolution");
            GameState.KindWord = "Purge";
            GM.I.DevOpen("cold_harrow");
            var province = GameState.Provinces.Single(p => p.id == "cold_harrow");
            Check(province.attackable && province.battle == "Hold", "Expected attackable Cold Harrow Hold");
            MapPan.I.CentreOn(province.mapPosition);
            var map = GMUIRoot.Instance.map;
            map.Refresh();
            var ui = map.conquest;
            ui.ResetView();
            yield return new WaitForSeconds(.5f);
            var hit = ui.hits["tag/" + province.id];
            var tag = hit.GetComponentInParent<GMProvinceTag>();
            Check(tag && tag.nameLabel.text == province.name + (before ? "" : " · " + GameState.KindWord), "Tag battle word");
            Check(hit.tip().body.StartsWith(before ? "Hold ·" : "Purge ·", StringComparison.Ordinal), "Tag tooltip battle word");
            Glyphs(tag.nameLabel, tag.plate.rectTransform);
            yield return Shot("map-tag");
            hit.onClick.Invoke();
            ui.Sync();
            yield return new WaitForSeconds(.5f);
            var kind = ui.hits["card-kind"];
            var label = kind.GetComponentsInChildren<TMP_Text>().Single();
            Check(label.text.StartsWith(before ? "Hold ·" : "Purge ·", StringComparison.Ordinal), "Card battle word");
            Glyphs(label, (RectTransform)kind.transform);
            yield return Shot("map-card");
            Check(GM.I.campaign.Find(province.id).battle == "Hold", "Map presentation changed stored battle kind");

            GameRequests.AttackProvince(province.id);
            yield return Until(() => GameState.Flow == FlowState.Battle && !GM.I.LoadingScene && Battle.I && Hero.I, "Cold Harrow");
            // The pre-merge director would otherwise spawn timed waves or open a card picker during a plate capture.
            Battle.I.enabled = false;
            Horde.I.enabled = false;
            Hero.I.autopilot = true;
            Hero.ClipInvulnerable = true;
            field = true;
            yield return new WaitForSeconds(4);
            Check(GameState.Flow == FlowState.Battle && Hud.goalPlate && Hud.goalCountLabel, "Round 40 goal plate missing");
            var face = Hud.goalPlate.GetComponentsInChildren<Image>().First(i => i.name == "SPR_Background");
            Check(face.sprite && face.color == Color.white, "Missing natural plate face");
            Check(Hud.goalPlate.GetComponentsInChildren<Image>().Any(i => i.name == "Cloth" && i.sprite && i.material.name == "GM_CardGrain_Multiply"), "Missing cloth");
            yield return Plate("field", "Hold the field");
            roll = left = 144;
            act = 1;
            yield return null;
            yield return new WaitForEndOfFrame();
            if (!before) CheckPlate();
            roll = 80;
            left = 20;
            act = 2;
            yield return null;
            var origin = Hero.I.transform.position;
            var east = Vector3.ProjectOnPlane(Camera.main.transform.right, Vector3.up).normalized;
            callPos = origin + east * 3;
            callPos.y = Horde.GroundY(callPos, origin.y);
            shrinePos = origin - east * 5;
            shrinePos.y = Horde.GroundY(shrinePos, origin.y);
            float began = Time.time;
            GameEvents.Herald?.Invoke("captain", origin + east * 18);
            Check(horns == 1, "Captain horn expected");
            string herald = before ? "A Bone Captain rises to the east." : "A Bone Captain comes from the east.";
            yield return Line("herald", herald, began);

            act = 3;
            captain = boss = true;
            yield return Plate("before-call", "Kill the Bone Captain");
            int previous = left;
            left += 8;
            GameState.FieldLeft = left;
            began = Time.time;
            GameEvents.CaptainCall?.Invoke(callPos, 8);
            if (!before)
            {
                Check(rattles == 1 && horns == 1, "Call must play one bone-rattle");
                Check(FlashAt(callPos), "Missing call flash at the supplied ground position");
            }
            yield return Line("call", before ? null : "The captain calls the dead.", began, true);
            if (!before)
            {
                Check(!FlashAt(callPos), "Ground flash did not expire");
                Debug.Log($"[R40 Signals] call PASS {previous} + 8 = {left}, rattle=1 flash=1");
            }

            boss = false;
            shrine = true;
            yield return new WaitForEndOfFrame();
            // Wait one complete Update/LateUpdate for the shrine publisher and marker.
            yield return null;
            yield return new WaitForEndOfFrame();
            var marker = GMUIRoot.Instance.objectiveMarker;
            Check(marker.captionLabel.isActiveAndEnabled && marker.captionLabel.text == (before ? "5 / 8" : "3 / 8"), "Shrine guard count");
            if (!before) Check(marker.group.alpha > .99f, "Guarded shrine faded at zero clock");
            yield return Shot("shrine");
            shrine = false;
            left = 12;
            packs.Add(origin - east * 90);
            packs.Add(origin + east * 90);
            yield return null;
            yield return new WaitForEndOfFrame();
            if (!before)
            {
                Check(PackArrows() == 2, "Expected two last-pack arrows");
                Check(!Visible("The last of them come."), "Last march announced before eight left");
            }
            left = 8;
            began = Time.time;
            yield return Line("last", before ? null : "The last of them come.", began);
            packs.Clear();
            left = 0;
            began = Time.time;
            yield return Line("clear", before ? null : "The field is yours.", began);
            if (!before)
            {
                Check(PackArrows() == 0, "Empty field retained a pack arrow");
                foreach (var other in new[] { "shrine", "warden", "surge", "elites" })
                    GameEvents.Herald?.Invoke(other, callPos);
                Check(horns == 1, "A minor herald sounded the horn");
                GameEvents.Herald?.Invoke("lord", callPos);
                Check(horns == 2, "Missing Lord horn");
                Debug.Log("[R40 Signals] heralds PASS captain=1 lord=1 others=0");
            }
            Check(frames == 9, "Incomplete proof set");
        }

        static bool FlashAt(Vector3 point) => FxPool.LiveFrom(0).Any(f => f.key == "mace_shock" && f.go &&
            f.go.activeInHierarchy && (f.go.transform.position - point).sqrMagnitude < .1f);

        static int PackArrows() => GMUIRoot.Instance.placeMarkers.GetComponentsInChildren<Image>()
            .Count(i => i.name == "Arrow" && i.isActiveAndEnabled &&
                i.transform.parent.Find("Icon").GetComponent<Image>().sprite == Library.Icon("dead"));

        bool Visible(string line) => Banner.group.alpha > .5f && Banner.subtitle.isActiveAndEnabled &&
            Banner.subtitle.text.Split('\n').Contains(line);

        IEnumerator Line(string name, string line, float began, bool flash = false)
        {
            // Sample after the publishers and the presenters have both run.
            yield return null;
            yield return new WaitForEndOfFrame();
            if (flash) yield return new WaitForSeconds(.055f);
            if (line != null)
            {
                Check(Visible(line), "Missing banner " + line);
                Glyphs(Banner.subtitle, Banner.body);
            }
            if (!before) CheckPlate();
            yield return Shot(name);
            while (Time.time - began < 3.3f)
            {
                float age = Time.time - began;
                if (line != null && age < 2.85f) Check(Visible(line), "Banner ended early: " + line);
                yield return null;
            }
            if (line != null)
            {
                Check(!Visible(line), "Banner did not expire: " + line);
                Debug.Log("[R40 Signals] duration PASS " + line);
            }
        }

        IEnumerator Plate(string name, string original)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            if (before) Check(Hud.objectiveLabel.text == original && !Hud.goalCountLabel.isActiveAndEnabled, "Wrong baseline goal");
            else CheckPlate();
            Check(Hud.bossBar.activeInHierarchy == boss &&
                (!boss || (Hud.bossName.text == "Bone Captain" && Mathf.Abs(Hud.bossFill.fillAmount - .8f) < .001f)), "Boss bar binding");
            yield return Shot(name);
        }

        void CheckPlate()
        {
            Check(Hud.objectiveLabel.text == "PURGE THE FIELD" && Hud.goalCountLabel.isActiveAndEnabled &&
                Hud.goalCountLabel.text == "Dead left: " + left, "Incorrect displayed goal/count");
            Check(!Hud.holdBar.activeInHierarchy && (!Hud.timerLabel || !Hud.timerLabel.isActiveAndEnabled) &&
                (!Hud.objectiveTimeLabel || !Hud.objectiveTimeLabel.isActiveAndEnabled), "Unexpected clock or elapsed-time track");
            var title = Glyphs(Hud.objectiveLabel, Hud.goalPlate);
            var count = Glyphs(Hud.goalCountLabel, Hud.goalPlate);
            float gap = count.xMin - title.xMax;
            Check(gap >= 8 * Screen.height / 1080f, "Objective and count too close");
            Debug.Log($"[R40 Signals] fit PASS {left} gap={gap:F1}px");
        }

        static Rect Glyphs(TMP_Text label, RectTransform plate)
        {
            Canvas.ForceUpdateCanvases();
            label.ForceMeshUpdate();
            Check(label.isActiveAndEnabled && !label.isTextTruncated && label.textInfo.lineCount == 1 &&
                label.textInfo.characterCount == label.text.Length, "Incomplete line: " + label.text);
            Vector2 lo = Vector2.positiveInfinity, hi = Vector2.negativeInfinity;
            for (int i = 0; i < label.textInfo.characterCount; i++)
            {
                var c = label.textInfo.characterInfo[i];
                if (!c.isVisible) continue;
                foreach (var corner in new[] { c.bottomLeft, c.topRight })
                {
                    var world = label.rectTransform.TransformPoint(corner);
                    var local = (Vector2)plate.InverseTransformPoint(world);
                    var bounds = plate.rect;
                    Check(local.x >= bounds.xMin - 1 && local.x <= bounds.xMax + 1 &&
                        local.y >= bounds.yMin - 1 && local.y <= bounds.yMax + 1, "Glyph outside plate: " + label.text);
                    var screen = RectTransformUtility.WorldToScreenPoint(null, world);
                    lo = Vector2.Min(lo, screen); hi = Vector2.Max(hi, screen);
                }
            }
            Check(lo.x >= 0 && lo.y >= 0 && hi.x < Screen.width && hi.y < Screen.height && hi.x > lo.x, "Label outside viewport");
            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                Check(texture && texture.width == Screen.width && texture.height == Screen.height, "Invalid framebuffer");
                if (!before && name == "call") Check(FlashAt(callPos) && Visible("The captain calls the dead."), "Call missing from capture frame");
                bool lit = false;
                for (int x = 1; x <= 5; x++)
                    for (int y = 1; y <= 4; y++)
                        lit |= texture.GetPixel(texture.width * x / 6, texture.height * y / 5).maxColorComponent > .05f;
                Check(lit, "Black framebuffer");
                File.WriteAllBytes(Path.Combine(directory, name + ".png"), texture.EncodeToPNG());
            }
            finally { if (texture) Destroy(texture); }
            frames++;
            Debug.Log($"[R40 Signals] shot PASS {name} {Screen.width}x{Screen.height}");
        }
    }
}
#endif
