#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    internal sealed class Dec6Proof
    {
        const string Flag = "-dec6proof", GateProvince = "Graven Hollow", HarrowScene = "ColdHarrow";
        const int KeepApproachLine = 8, SeedCount = 200;
        static readonly byte[] PngEnd = { 0, 0, 0, 0, 73, 69, 78, 68, 174, 66, 96, 130 }; // IEND chunk
        static readonly string[] Args = Environment.GetCommandLineArgs();
        internal static bool Requested => Array.IndexOf(Args, Flag) >= 0;
        static readonly List<string> Exceptions = new();

        // The Camera C audit uses these same fields to reach the war-table distances beyond SetZoom(1).
        static readonly FieldInfo Far = typeof(CameraRig).GetField("far", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo FarTarget = typeof(CameraRig).GetField("farTarget", BindingFlags.Instance | BindingFlags.NonPublic);

        readonly string dir, receipt;
        int failures, captures;
        float entryHp, entryMax;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ObserveStartup()
        {
            if (Requested) Application.logMessageReceived += ObserveException;
        }

        static void ObserveException(string message, string stack, LogType type)
        {
            if (type == LogType.Exception) Exceptions.Add(message + Environment.NewLine + stack);
        }

        internal static void Start(DebugPanel panel, MarchDeal.BattleOption[] provinces, Action<string, int> play)
        {
            try
            {
                int index = Array.IndexOf(Args, Flag);
                if (!AutoPilot.Requested() || AutoPilot.IsolatedSaveFolder == null || index + 1 >= Args.Length ||
                    string.IsNullOrWhiteSpace(Args[index + 1]) || Args[index + 1].StartsWith("-", StringComparison.Ordinal))
                    throw new ArgumentException("Supply -autotest, an isolated -savedir, and -dec6proof <output directory>.");
                if (Args.Contains("-debugpaneltest")) throw new ArgumentException("Run one player proof at a time.");

                var proof = new Dec6Proof(Args[index + 1]);
                Application.runInBackground = true;
                panel.enabled = false;
                panel.StartCoroutine(proof.Run(provinces, play));
            }
            catch (Exception ex)
            {
                Debug.LogError("[Dec6 proof] FAIL " + ex.Message);
                Application.Quit(2);
            }
        }

        Dec6Proof(string output)
        {
            dir = Path.GetFullPath(output);
            if (AtOrBelow(dir, Application.persistentDataPath))
                throw new IOException("The proof output must be outside the player save directory.");
#if GM_SANDBOX
            if (AtOrBelow(dir, SandboxArena.DefaultSaveFolder))
                throw new IOException("The proof output must be outside the sandbox save directory.");
#endif
            for (var folder = new DirectoryInfo(dir); folder != null; folder = folder.Parent)
                if (folder.Exists && (folder.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Pass the physical path to -dec6proof instead of a linked directory.");

            Directory.CreateDirectory(dir);
            receipt = Path.Combine(dir, "dec6proof.txt");
            using (File.Open(receipt, FileMode.CreateNew, FileAccess.Write)) { }
        }

        static bool AtOrBelow(string path, string parent)
        {
            string WithSlash(string p) => Path.GetFullPath(p).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            return !string.IsNullOrWhiteSpace(parent) && WithSlash(path).StartsWith(WithSlash(parent), StringComparison.OrdinalIgnoreCase);
        }

        bool Check(bool ok, string detail)
        {
            if (!ok) failures++;
            string line = (ok ? "PASS " : "FAIL ") + detail;
            File.AppendAllText(receipt, line + Environment.NewLine);
            Debug.Log("[Dec6 proof] " + line);
            return ok;
        }

        // A nested iterator exception would otherwise stop the coroutine without setting the player's exit code.
        IEnumerator Run(MarchDeal.BattleOption[] provinces, Action<string, int> play)
        {
            int exitCode = 2;
            var tasks = new Stack<IEnumerator>();
            tasks.Push(Prove(provinces, play));
            GameEvents.FlowChanged += SampleEntryHp;
            try
            {
                while (tasks.Count > 0)
                {
                    object instruction;
                    try
                    {
                        var current = tasks.Peek();
                        if (!current.MoveNext()) { tasks.Pop(); continue; }
                        instruction = current.Current;
                        if (instruction is IEnumerator nested) { tasks.Push(nested); continue; }
                    }
                    catch (Exception ex) { Check(false, ex.ToString()); break; }
                    yield return instruction;
                }

                foreach (string exception in Exceptions) Check(false, "Unity exception " + exception);
                if (Exceptions.Count == 0) Check(true, "no Unity exceptions");
                int expected = provinces.Length * 2 + 4;
                Check(captures == expected, $"captured {captures} of {expected} screenshots");
                if (Check(failures == 0, $"dec6proof complete with {captures} screenshots")) exitCode = 0;
            }
            finally
            {
                GameEvents.FlowChanged -= SampleEntryHp;
                Application.logMessageReceived -= ObserveException;
                Application.Quit(exitCode);
                while (tasks.Count > 0) (tasks.Pop() as IDisposable)?.Dispose();
            }
        }

        IEnumerator Prove(MarchDeal.BattleOption[] provinces, Action<string, int> play)
        {
            CheckDeals();
            var numbers = new[] { (amount: 950, text: "950"), (amount: 2400, text: "2.4k"), (amount: 12345, text: "12.3k") };
            foreach (var (amount, expected) in numbers)
            {
                string actual = GMBattleNumber.Format(amount);
                Check(actual == expected, $"damage format {amount}: expected {expected}, got {actual}");
            }

            yield return null;
            yield return WaitFor(TitleReady, 60f);
            if (!Check(TitleReady(), "title ready") || !Check(provinces.Length > 0, $"{provinces.Length} dealer provinces")) yield break;
            var sharedFields = provinces.GroupBy(p => p.Scene).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
            bool damageCaptured = false;

            foreach (var option in provinces)
            {
                string province = option.Name, scene = option.Scene;
                int line = option.Keep ? MarchRun.Steps : province == GateProvince ? KeepApproachLine : 1;
                bool lord = MarchDeal.IsLordLine(line);
                string label = scene + " / " + province;
                if (!Check(Application.CanStreamedLevelBeLoaded(scene), label + " is in the build")) continue;
                entryHp = entryMax = float.NaN;
                play(province, line);
                yield return WaitFor(() => At(FlowState.Battle) && GM.QuickPlayActive, 90f);
                if (Check(At(FlowState.Battle) && GM.QuickPlayActive, label + " quick play started"))
                {
                    var activeScene = SceneManager.GetActiveScene();
                    Check(activeScene.name == scene && GameState.ProvinceName == province,
                        $"{label}: loaded {activeScene.name} / {GameState.ProvinceName}");
                    Check(MarchRun.Active && MarchRun.Stage == line - 1 &&
                        MarchRun.Current.Faction == option.Faction && Battle.I && Battle.I.regent == option.Keep &&
                        Battle.I.lordDuel == (lord && ReviewFlags.LordDuel) &&
                        Battle.I.WaveCount == (option.Keep ? 3 : MarchRun.Waves(lord)),
                        label + " uses its march encounter");
                    Check(entryMax > 0f && entryHp == entryMax, $"{label}: entry HP {entryHp:R} / {entryMax:R}");
                    yield return WaitFor(() => !At(FlowState.Battle) || Battle.I && Battle.I.time >= 3f, 20f);
                    if (Check(At(FlowState.Battle) && Battle.I && Battle.I.time >= 3f, label + " ran for three seconds"))
                    {
                        CheckVariant(activeScene, province, sharedFields.Contains(scene));
                        string shot = scene + "_" + province;
                        yield return Shot(shot);
                        if (!damageCaptured && scene != "Battle_PaleKeep")
                        {
                            int previousCaptures = captures;
                            yield return DamageShot(numbers);
                            damageCaptured = captures > previousCaptures;
                        }
                        yield return FarShot(shot + "_far");
                    }
                }

                if (!TitleReady()) GameRequests.QuitToTitle?.Invoke();
                yield return WaitFor(TitleReady, 60f);
                if (!Check(TitleReady(), label + " returned to title")) yield break;
            }

            yield return MarchShots();
        }

        void SampleEntryHp(FlowState flow)
        {
            if (flow != FlowState.Battle || !Hero.I) return;
            entryHp = Hero.I.Hp;
            entryMax = Hero.I.HpMax;
        }

        void CheckVariant(Scene scene, string province, bool sharedField)
        {
            var variants = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ArenaVariant>(true)).ToArray();
            var active = variants.Where(v => v.isActiveAndEnabled).ToArray();
            var named = Array.Find(variants, v => string.Equals(v.province, province, StringComparison.OrdinalIgnoreCase));
            var expected = named ?? Array.Find(variants, v => v.isBase);
            bool implicitBase = !sharedField && variants.Length == 0;
            Check(implicitBase || active.Length == 1 && active[0] == expected && (!sharedField || named),
                $"{scene.name} / {province}: expected {named?.province ?? expected?.province ?? "base"}, " +
                $"active {(implicitBase ? "base (scene dressing)" : string.Join(", ", active.Select(v => v.province)))}");

            if (scene.name != "Battle_" + HarrowScene) return;
            var gates = variants.SelectMany(v => v.hide ?? Array.Empty<GameObject>())
                .Where(g => g && g.name == "SM_Bld_Wall_L_Gate_02").Distinct().ToArray();
            bool visible = gates.Any(g => g.activeInHierarchy);
            Check(gates.Length > 0 && visible == (province == GateProvince), $"{province}: Wight Gate visible = {visible}");
        }

        void CheckDeals()
        {
            int badSeeds = 0;
            for (int seed = 0; seed < SeedCount; seed++)
            {
                var deal = MarchDeal.Deal(new System.Random(seed));
                var gates = deal.Where(t => t.name == GateProvince).ToArray();
                var earlyGateLooks = deal.Where(t => t.line != KeepApproachLine && t.field == (int)MarchLand.Field.Harrow &&
                    (t.scene != HarrowScene || t.name is not ("Cold Harrow" or "Marrowgate"))).ToArray();
                if (gates.Length == 1 && gates[0].line == KeepApproachLine &&
                    gates[0].field == (int)MarchLand.Field.Harrow && gates[0].scene == HarrowScene && earlyGateLooks.Length == 0) continue;
                badSeeds++;
                Check(false, $"seed {seed}: gate placements [{string.Join(", ", gates.Select(t => $"line {t.line} {t.scene}"))}], " +
                    $"unexpected Harrow looks [{string.Join(", ", earlyGateLooks.Select(t => $"line {t.line} {t.name} / {t.scene}"))}]");
            }
            Check(badSeeds == 0, $"{SeedCount - badSeeds}/{SeedCount} dealer seeds put the Graven Hollow gate look only on line 8");
        }

        IEnumerator DamageShot((int amount, string text)[] samples)
        {
            var root = GMUIRoot.Instance;
            var camera = GM.I.cam;
            if (!Check(root && root.damageNumbers && camera, "battle damage number renderer ready")) yield break;
            var numbers = root.damageNumbers;
            bool wasShown = numbers.show;
            numbers.show = true;
            try
            {
                numbers.Clear();
                for (int i = 0; i < samples.Length; i++)
                {
                    // Space the samples across the viewport so the normal damage merge rule keeps them distinct.
                    var world = camera.ViewportToWorldPoint(new Vector3(.3f + .2f * i, .54f, 16f)) - Vector3.up * 1.8f;
                    numbers.Spawn(world, samples[i].amount, crit: true);
                }
                yield return new WaitForSecondsRealtime(.1f);
                Check(samples.All(s => numbers.pool.Any(t => t && t.isActiveAndEnabled && t.color.a > 0f && t.text == s.text)),
                    "critical labels visible as 950, 2.4k and 12.3k");
                yield return Shot("damage_critical");
            }
            finally { numbers.show = wasShown; }
        }

        IEnumerator FarShot(string name)
        {
            var rig = GM.I.rig;
            if (!Check(rig && Far != null && FarTarget != null, "far zoom available for " + name)) yield break;
            float zoom = rig.Zoom01, target = rig.zoomTarget;
            float far = (float)Far.GetValue(rig), farTarget = (float)FarTarget.GetValue(rig);
            try
            {
                rig.SetZoom(1f, true);
                Far.SetValue(rig, 1f);
                FarTarget.SetValue(rig, 1f);
                yield return new WaitForSecondsRealtime(2.5f);
                if (Check(At(FlowState.Battle) && rig.Zoom01 == 1f && (float)Far.GetValue(rig) == 1f, "far zoom reached for " + name))
                    yield return Shot(name);
            }
            finally
            {
                rig.SetZoom(zoom, true);
                rig.SetZoom(target, false);
                Far.SetValue(rig, far);
                FarTarget.SetValue(rig, farTarget);
            }
        }

        IEnumerator MarchShots()
        {
            GameRequests.StartNewGame?.Invoke();
            if (!Check(At(FlowState.ChooseHero) && GM.I.HeroPicker, "new march hero picker ready")) yield break;
            GM.I.HeroPicker.Select(0, true);
            if (!Check(At(FlowState.CreateHero), "new march hero creator ready")) yield break;
            // Start the route with the pointer clear of the territory markers so focus owns the hover shot.
            Mouse.current?.WarpCursorPosition(new Vector2(Screen.width - 4, Screen.height - 4));
            GameRequests.ConfirmHero?.Invoke(GameState.HeroDraft ?? new HeroLook());
            yield return WaitFor(() => At(FlowState.MarchRoute) && GM.I.MarchMapView && GM.I.MarchMapView.ChoiceCount > 0, 60f);
            if (!Check(At(FlowState.MarchRoute) && GM.I.MarchMapView && GM.I.MarchMapView.ChoiceCount > 0 &&
                File.Exists(Campaign.SavePath), "march route and isolated checkpoint ready")) yield break;

            var map = GM.I.MarchMapView;
            var page = map.Page;
            bool DetailsVisible() => page && page.Cast<Transform>().Any(t => t.name == "Territory details" && t.gameObject.activeInHierarchy);
            yield return new WaitForSecondsRealtime(1f);
            Check(!DetailsVisible(), "route starts without a hover card");
            yield return Shot("march_route");

            map.Hover(0);
            yield return null;
            Check(map.Focus == 0 && DetailsVisible(), "first territory focused and hover card visible");
            yield return Shot("march_hover");

            var marker = page.Find("Choice_1");
            bool InConfirmBeat() => At(FlowState.MarchTravel) && map.Page == page && map.Focus == 0 &&
                !DetailsVisible() && marker && marker.localScale.x > 1.22f;
            map.Pick(0);
            yield return WaitFor(InConfirmBeat, .24f);
            if (Check(InConfirmBeat(), "first territory flared during the confirmation beat"))
                yield return Shot("march_confirm");
            yield return WaitFor(() => At(FlowState.Battle), 90f);
            if (Check(At(FlowState.Battle) && MarchRun.Active && MarchRun.Path.Count > 0 && MarchRun.Path[0] == 0,
                "march traveled to the first territory"))
                Check(entryMax > 0f && entryHp == entryMax, $"first march battle: entry HP {entryHp:R} / {entryMax:R}");
        }

        IEnumerator Shot(string name)
        {
            string path = Path.Combine(dir, name + ".png");
            if (File.Exists(path) || Directory.Exists(path))
            {
                Check(false, "screenshot already exists: " + name);
                yield break;
            }
            bool Written()
            {
                if (!File.Exists(path)) return false;
                try
                {
                    using var png = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    if (png.Length <= PngEnd.Length) return false;
                    png.Seek(-PngEnd.Length, SeekOrigin.End);
                    return PngEnd.All(b => png.ReadByte() == b);
                }
                catch (IOException) { return false; } // The player may still be writing the frame.
            }

            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);
            yield return WaitFor(Written, 10f);
            if (Check(Written(), "screenshot " + name + ".png")) captures++;
        }

        static bool At(FlowState flow) => GM.I && !GM.I.LoadingScene && GameState.Flow == flow;
        static bool TitleReady() => At(FlowState.Title) && GM.I.QuickReady;
        static IEnumerator WaitFor(Func<bool> ready, float timeout)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!ready() && Time.realtimeSinceStartup < deadline) yield return null;
        }
    }
}
#endif
