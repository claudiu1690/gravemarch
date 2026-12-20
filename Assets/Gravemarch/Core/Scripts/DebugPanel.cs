#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Gravemarch.Core
{
    /// F10 opens the battle picker. Quick play runs a single march battle without changing the save.
    public class DebugPanel : MonoBehaviour
    {
        public static DebugPanel I;
        public bool open;
        Behaviour suspendedScreen;
        EventSystem suspendedEvents;
        GameObject previousSelection;
        Vector2 scroll;
        int tab;
        int selProvince, selField;
        int line = 1, startLevel = 1;
        int setupPick = -1;   // A2: -1 = the march's own setup (or the -setup flag); else an index into the hero's setups
        string seed = "", message = "";
        RuneTabArt art;
        GUIStyle label, small, head, button, selected, row, selectedRow;
        static readonly MarchDeal.BattleOption[] Provinces = MarchDeal.Provinces;
        static readonly MarchDeal.BattleOption[] Fields = MarchDeal.Battlefields;
        static readonly MarchDeal.BattleOption Keep = Array.Find(Fields, field => field.Keep);
        MarchDeal.BattleOption SelectedBattle => line == MarchRun.Steps ? Keep : tab == 0 ? Provinces[selProvince] : Fields[selField];
        internal static bool TestRequested => Dec6Proof.Requested || Environment.GetCommandLineArgs().Contains("-debugpaneltest");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I) return;
            var go = new GameObject("[DebugPanel]"); DontDestroyOnLoad(go); I = go.AddComponent<DebugPanel>();
            if (Dec6Proof.Requested)
            {
                Dec6Proof.Start(I, Provinces, (province, marchLine) =>
                {
                    I.tab = 0; I.line = marchLine;
                    I.SelectBattle(Array.FindIndex(Provinces, p => p.Name == province));
                    I.seed = "37"; I.startLevel = 6;
                    I.Play();
                });
                return;
            }
            GM.QuickPlayEnded += () => { if (I) I.StartCoroutine(I.ReopenWhenReady()); };
            var a = Environment.GetCommandLineArgs(); int ti = Array.IndexOf(a, "-debugpaneltest");
            if (ti < 0) return;
            if (ti + 1 >= a.Length || AutoPilot.IsolatedSaveFolder == null || !GMMapShots.Isolated(a[ti + 1]))
            {
                Debug.LogError("[DebugPanel test] Supply -autotest, an isolated -savedir, and -debugpaneltest <project output directory>.");
                Application.Quit(2);
                return;
            }
            I.StartCoroutine(I.SelfTest(a[ti + 1]));
        }

        IEnumerator ReopenWhenReady()
        {
            float end = Time.realtimeSinceStartup + 30f;
            while (!(Allowed && GM.I.QuickReady) && Time.realtimeSinceStartup < end) yield return null;
            if (!Allowed || !GM.I.QuickReady) yield break;
            SetOpen(true);
            message = "Back from quick play. Nothing was saved.";
        }

        bool Allowed => GM.I && !GM.I.LoadingScene && !GM.QuickPlayActive &&
            GameState.Flow is FlowState.Title or FlowState.ChooseHero or FlowState.ConquestMap or FlowState.MarchRoute;

        void LateUpdate()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (open && !Allowed) SetOpen(false);
            else if (kb != null && (kb.f10Key.wasPressedThisFrame || open && kb.escapeKey.wasPressedThisFrame)) Toggle();
        }

        void Toggle()
        {
            if (open || Allowed) SetOpen(!open);
        }

        void SetOpen(bool value)
        {
            open = value;
            if (open)
            {
                message = "";
                // IMGUI owns input while the panel is open. The picker and the march also poll input directly.
                Behaviour screen = GameState.Flow switch
                {
                    FlowState.ChooseHero => GM.I.HeroPicker,
                    FlowState.MarchRoute => GM.I.MarchMapView,
                    _ => null
                };
                if (screen && screen.enabled) { suspendedScreen = screen; screen.enabled = false; }
                if (EventSystem.current && EventSystem.current.enabled)
                {
                    suspendedEvents = EventSystem.current;
                    previousSelection = suspendedEvents.currentSelectedGameObject;
                    suspendedEvents.enabled = false;
                }
            }
            else
            {
                if (suspendedScreen) suspendedScreen.enabled = true;
                if (suspendedEvents)
                {
                    suspendedEvents.enabled = true;
                    if (previousSelection && previousSelection.activeInHierarchy)
                        suspendedEvents.SetSelectedGameObject(previousSelection);
                }
                suspendedScreen = null; suspendedEvents = null; previousSelection = null;
            }
        }

        // The texture borders are authored at full resolution. Use the same smaller trim as the game's menus.
        static void DrawPlate(Rect rect, Sprite sprite, Color tint, float scale)
        {
            if (!sprite || Event.current.type != EventType.Repaint) return;
            var color = GUI.color;
            GUI.color = tint;
            var texture = sprite.texture;
            var border = sprite.border;
            var x = new Vector4(rect.xMin, rect.xMin + border.x / scale, rect.xMax - border.z / scale, rect.xMax);
            var y = new Vector4(rect.yMin, rect.yMin + border.w / scale, rect.yMax - border.y / scale, rect.yMax);
            var u = new Vector4(0f, border.x / texture.width, 1f - border.z / texture.width, 1f);
            var v = new Vector4(1f, 1f - border.w / texture.height, border.y / texture.height, 0f);
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                {
                    if (x[i + 1] <= x[i] || y[j + 1] <= y[j]) continue;
                    GUI.DrawTextureWithTexCoords(Rect.MinMaxRect(x[i], y[j], x[i + 1], y[j + 1]), texture,
                        Rect.MinMaxRect(u[i], v[j + 1], u[i + 1], v[j]), true);
                }
            GUI.color = color;
        }

        void Styles()
        {
            if (label != null) return;
            art = RuneTabArt.Load();
            label = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15, normal = { textColor = GMMenuStyle.Parchment }, wordWrap = true
            };
            small = new GUIStyle(label) { fontSize = 13, normal = { textColor = GMMenuStyle.Muted } };
            head = new GUIStyle(label) { fontSize = 23, fontStyle = FontStyle.Bold };
            button = new GUIStyle
            {
                font = GUI.skin.font, fontSize = 15, wordWrap = true, alignment = TextAnchor.MiddleCenter,
                margin = new RectOffset(2, 2, 2, 2), padding = new RectOffset(8, 8, 4, 4),
                normal = { textColor = GMMenuStyle.Parchment },
                hover = { textColor = Color.white }, active = { textColor = Color.white }
            };
            selected = new GUIStyle(button)
            {
                fontStyle = FontStyle.Bold, normal = { textColor = GMMenuStyle.Gold },
                hover = { textColor = GMMenuStyle.Gold }, active = { textColor = GMMenuStyle.Gold }
            };
            row = new GUIStyle(button) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(14, 14, 4, 4) };
            selectedRow = new GUIStyle(selected) { alignment = row.alignment, padding = row.padding };
        }

        bool Btn(string text, bool active = false, params GUILayoutOption[] options) =>
            PlateButton(text, active ? selected : button, active, options);

        bool PlateButton(string text, GUIStyle style, bool active, params GUILayoutOption[] options)
        {
            var content = new GUIContent(text);
            var rect = GUILayoutUtility.GetRect(content, style, options);
            Color tint = active ? new Color(.40f, .32f, .23f) : new Color(.31f, .32f, .34f);
            if (GUI.enabled && rect.Contains(Event.current.mousePosition)) tint *= 1.18f;
            tint.a = GUI.enabled ? 1f : .45f;
            DrawPlate(rect, art.plateBack, tint, GMMenuStyle.BarTrimScale);
            return GUI.Button(rect, content, style);
        }

        void OnGUI()
        {
            Styles();
            float s = Mathf.Min(Screen.width / 960f, Screen.height / 680f);
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s, h = Screen.height / s;
            if (Allowed && open) DrawPanel(w, h);
            GUI.matrix = matrix;
        }

        void DrawPanel(float w, float h)
        {
            var window = new Rect((w - 920f) / 2f, (h - 632f) / 2f, 920f, 632f);
            DrawPlate(new Rect(0, 0, w, h), art.vignette, new Color(.15f, .15f, .17f, .85f), 1f);
            DrawPlate(window, art.oak, new Color(.23f, .23f, .24f), 4f);
            DrawPlate(window, art.frame, GMMenuStyle.IronTrim, GMMenuStyle.OuterTrimScale);
            GUILayout.BeginArea(new Rect(window.x + 36f, window.y + 32f, window.width - 72f, window.height - 64f));
            GUILayout.BeginHorizontal();
            GUILayout.Label("Debug panel", head);
            GUILayout.FlexibleSpace();
            if (Btn("Close (F10)", false, GUILayout.Width(124), GUILayout.Height(32))) SetOpen(false);
            GUILayout.EndHorizontal();
            GUILayout.Label("Quick play keeps your saved progress and loot intact.", small);
            GUILayout.Space(12);

            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(524));
            GUILayout.BeginHorizontal();
            if (Btn("Provinces", tab == 0, GUILayout.Height(32)) && tab != 0) { tab = 0; scroll = Vector2.zero; }
            if (Btn("Battlefields", tab == 1, GUILayout.Height(32)) && tab != 1) { tab = 1; scroll = Vector2.zero; }
            GUILayout.EndHorizontal();
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(438));
            var choices = tab == 0 ? Provinces : Fields;
            for (int i = 0; i < choices.Length; i++)
            {
                var field = choices[i];
                string description = tab == 0 ? $"{field.Name}  ·  {MarchDeal.Battlefield(field.Scene).Name}  ·  {field.Faction}" : field.Name;
                bool built = Application.CanStreamedLevelBeLoaded(field.Scene);
                bool active = field.Keep ? line == MarchRun.Steps : line < MarchRun.Steps && i == (tab == 0 ? selProvince : selField);
                if (PlateButton(description + (built ? "" : " (unavailable)"), active ? selectedRow : row, active,
                    GUILayout.MinHeight(32), GUILayout.ExpandWidth(true)))
                    SelectBattle(i);
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.Space(20);
            GUILayout.BeginVertical();
            GUILayout.Label($"Row {line}", label);
            GUILayout.BeginHorizontal();
            for (int i = 1; i <= MarchRun.Steps; i++)
                if (Btn(i.ToString(), i == line, GUILayout.Width(27), GUILayout.Height(30))) line = i;
            GUILayout.EndHorizontal();
            if (line == MarchRun.Steps) GUILayout.Label(Keep.Name, small);
            GUILayout.Space(12);
            GUILayout.Label("Seed (blank for random)", label);
            seed = GUILayout.TextField(seed, 10, GUILayout.Width(160), GUILayout.Height(27));
            GUILayout.Space(8);
            GUILayout.Label($"Start level  {startLevel}", label);
            startLevel = Mathf.RoundToInt(GUILayout.HorizontalSlider(startLevel, 1, 20, GUILayout.Width(250)));
            GUILayout.Space(8);
            // A2: the setup the quick battle begins with (any setup, open or not).
            var setups = Setups.For(HeroKit.Current.id).ToArray();
            if (setupPick >= setups.Length) setupPick = -1;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Setup  " + (setupPick < 0 ? "as the march" : setups[setupPick].Name), label, GUILayout.Width(250));
            if (Btn("Next", false, GUILayout.Width(80), GUILayout.Height(27))) setupPick = setupPick + 1 >= setups.Length ? -1 : setupPick + 1;
            GUILayout.EndHorizontal();
            GUILayout.Space(10);
            var enabled = GUI.enabled;
            GUI.enabled = enabled && GM.I.QuickReady && Application.CanStreamedLevelBeLoaded(SelectedBattle.Scene);
            if (Btn("Play", false, GUILayout.Height(40))) Play();
            GUI.enabled = enabled;
            if (message.Length > 0) GUILayout.Label(message, label);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void SelectBattle(int index)
        {
            if (index < 0) return;
            var field = (tab == 0 ? Provinces : Fields)[index];
            if (field.Keep) { line = MarchRun.Steps; return; }
            if (line == MarchRun.Steps) line = 1;
            if (tab == 0) selProvince = index; else selField = index;
        }

        public void Play()
        {
            if (!GM.I || !GM.I.QuickReady) return;
            var field = SelectedBattle;
            if (!Application.CanStreamedLevelBeLoaded(field.Scene)) return;
            int sd = -1;
            if (!string.IsNullOrWhiteSpace(seed) && (!int.TryParse(seed, out sd) || sd < 0))
            {
                message = "Enter a whole number from 0 to 2147483647.";
                return;
            }
            var setups = Setups.For(HeroKit.Current.id).ToArray();
            GM.I.QuickPlay(field, line, sd, startLevel, setupPick >= 0 && setupPick < setups.Length ? setups[setupPick].Id : null);
            SetOpen(false);
        }

        // ------------------------------------------------------------------ self test (-debugpaneltest <dir>): proof shots

        IEnumerator SelfTest(string dir)
        {
            Directory.CreateDirectory(dir);
            string logPath = Path.Combine(dir, "debugtest.txt");
            File.WriteAllText(logPath, "");
            void Log(string text)
            {
                File.AppendAllText(logPath, $"{Time.realtimeSinceStartup:0.0}s {text}{Environment.NewLine}");
                Debug.Log("[DebugPanel test] " + text);
            }
            bool Check(bool ok, string detail)
            {
                Log((ok ? "PASS " : "FAIL ") + detail);
                if (!ok) Application.Quit(2);
                return ok;
            }
            IEnumerator WaitFor(Func<bool> ready, float timeout)
            {
                float end = Time.realtimeSinceStartup + timeout;
                while (!ready() && Time.realtimeSinceStartup < end) yield return null;
            }
            bool At(FlowState flow) => GM.I && !GM.I.LoadingScene && GameState.Flow == flow;
            int captures = 0;
            IEnumerator Shot(string name)
            {
                var file = new FileInfo(Path.Combine(dir, name + ".png"));
                bool Written()
                {
                    file.Refresh();
                    return file.Exists && file.Length > 0;
                }

                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(file.FullName);
                yield return WaitFor(Written, 10f);
                if (Written())
                {
                    captures++;
                    Log("shot " + name);
                }
                else Log("timed out waiting for " + file.Name);
            }

            var flows = new List<FlowState>();
            void FlowChanged(FlowState flow) { flows.Add(flow); Log("flow " + flow); }
            GameEvents.FlowChanged += FlowChanged;
            try
            {
                yield return null;  // Let GM start loading the title before checking its flow.
                yield return WaitFor(() => At(FlowState.Title), 60f);
                if (!Check(At(FlowState.Title), "title ready")) yield break;
                Toggle();
                if (!Check(open, "F10 opens on title")) yield break;
                yield return Shot("01_panel_title");
                Toggle();
                if (!Check(!open, "F10 closes on title")) yield break;

                GameRequests.StartNewGame?.Invoke();
                // The Muster Hall loads its own scene; F10 opens once it is ready.
                yield return WaitFor(() => At(FlowState.ChooseHero) && GM.I.HeroPicker && GM.I.HeroPicker.Ready, 60f);
                Toggle();
                if (!Check(At(FlowState.ChooseHero) && open, "F10 opens on hero picker")) yield break;
                Toggle();
                GM.I.HeroPicker.Select(0, true);
                Toggle();
                if (!Check(GameState.Flow == FlowState.MarchTravel && !open, "F10 is blocked during march travel")) yield break;
                yield return WaitFor(() => At(FlowState.MarchRoute), 60f);
                if (!Check(At(FlowState.MarchRoute) && File.Exists(Campaign.SavePath), "march route and isolated checkpoint ready")) yield break;
                yield return new WaitForSecondsRealtime(2f);
                yield return Shot("02_march_route_panel_closed");

                Gear.ForcePersist = true;
                string gear = Gear.Snapshot();
                Gear.Save();
                var run = GM.I.campaign;
                var build = run.build;
                var deal = MarchRun.Deal;
                string runJson = run.ToJson();
                string[] SaveFiles() => Directory.GetFiles(AutoPilot.IsolatedSaveFolder).OrderBy(path => path).ToArray();
                var paths = SaveFiles();
                var bytes = paths.Select(File.ReadAllBytes).ToArray();
                var stamps = paths.Select(File.GetLastWriteTimeUtc).ToArray();
                bool SavesMatch() => paths.SequenceEqual(SaveFiles()) &&
                    paths.Select((path, i) => File.GetLastWriteTimeUtc(path) == stamps[i] &&
                        File.ReadAllBytes(path).SequenceEqual(bytes[i])).All(equal => equal);

                foreach (var (origin, shotPrefix) in new[] { (FlowState.MarchRoute, "03"), (FlowState.Title, "04") })
                {
                    if (origin == FlowState.Title)
                    {
                        GameRequests.QuitToTitle?.Invoke();
                        yield return WaitFor(() => At(origin), 60f);
                    }
                    Toggle();
                    if (!Check(At(origin) && open, $"F10 opens on {origin}")) yield break;
                    Toggle();
                    if (!Check(!open, $"F10 closes on {origin}")) yield break;
                    Toggle();
                    tab = 0; line = 4; seed = "37";
                    SelectBattle(Array.FindIndex(Provinces, p => p.Name == "Thornwald"));
                    yield return Shot(shotPrefix + "_panel_before_quick_play");
                    flows.Clear();
                    Play();
                    yield return WaitFor(() => At(FlowState.Battle), 90f);
                    Toggle();
                    if (!Check(At(FlowState.Battle) && GM.QuickPlayActive && MarchRun.Active && !open && Battle.I &&
                        MarchRun.Stage == 3 && Battle.I.Host && Battle.I.WaveCount == 4 &&
                        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Battle_Thornwald" &&
                        GameState.ProvinceName == "Thornwald", $"{origin} quick play reached line 4 on Thornwald, F10 blocked")) yield break;
                    yield return WaitFor(() => Battle.I && Battle.I.time >= 4f, 20f);
                    if (!Check(Battle.I && Battle.I.time >= 4f && At(FlowState.Battle), "Thornwald ran for four seconds")) yield break;
                    var firstWave = Battle.I.MarchWaveResults.FirstOrDefault();
                    if (!Check(firstWave?.killTarget == 40 && firstWave.densityTarget == 36,
                        "Thornwald uses the line 4 opening kill and density targets")) yield break;
                    yield return Shot(shotPrefix + "_thornwald");
                    Battle.I.DebugFinish(false);
                    yield return WaitFor(() => At(FlowState.Result), 30f);
                    if (!Check(At(FlowState.Result), "quick-play result reached")) yield break;
                    GameRequests.ReturnToMap?.Invoke();
                    yield return WaitFor(() => At(origin) && open, 60f);
                    bool restored = origin == FlowState.MarchRoute
                        ? MarchRun.Active && MarchRun.Deal == deal && GM.I.campaign == run && run.build == build && run.ToJson() == runJson
                        : !MarchRun.Active && GM.I.campaign == null;
                    if (!Check(At(origin) && open && !GM.QuickPlayActive && restored,
                        $"returned to {origin} with the panel open and the original run restored ({string.Join(" -> ", flows)})")) yield break;
                    if (!Check(SavesMatch() && Gear.Snapshot() == gear, "save bytes, write times and gear unchanged")) yield break;
                    yield return Shot(shotPrefix + "_panel_after_return");
                    Toggle();
                }

                if (Check(captures == 8, "eight proof screenshots captured")) Application.Quit();
            }
            finally
            {
                GameEvents.FlowChanged -= FlowChanged;
            }
        }
    }
}
#endif
