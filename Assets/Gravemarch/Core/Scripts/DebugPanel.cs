#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 28 (owner: "i need a debug panel so i can unlock and play any maps i want"): F10 on the title screen or the
    /// conquest map (never in a battle). Quick play of any province or battlefield in any mode it supports, which never
    /// changes the save; and "Unlock in the save" with a timestamped backup and Restore. Compiled only with GM_DEBUG.
    /// Plain IMGUI, dark oak, scaled to the screen height (fits 1280x720 to 1920x1080).
    public class DebugPanel : MonoBehaviour
    {
        public static DebugPanel I;
        public bool open;
        Vector2 scroll, scroll2;
        int tab;   // 0 provinces, 1 battlefields
        string selProvince = "cold_harrow"; int selField = 0, selMode = 0;
        int corner = -1, road = 0, faction = 0, startLevel = 1; string seed = "";
        string message = ""; bool confirmProvinces, confirmTiers;
        GUIStyle box, label, small, head, button, sel, warn;
        Texture2D oak, oakDark, oakLight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I) return;
            var go = new GameObject("[DebugPanel]"); DontDestroyOnLoad(go); I = go.AddComponent<DebugPanel>();
            GM.QuickPlayEnded += () => { if (I) I.StartCoroutine(I.ReopenWhenReady()); };
            var a = Environment.GetCommandLineArgs(); int ti = Array.IndexOf(a, "-debugpaneltest");
            if (ti >= 0 && ti + 1 < a.Length) I.StartCoroutine(I.SelfTest(a[ti + 1]));
        }

        IEnumerator ReopenWhenReady()
        {
            float end = Time.realtimeSinceStartup + 30f;
            while (!(GM.I && GM.I.QuickReady) && Time.realtimeSinceStartup < end) yield return null;
            open = true; message = "Back from quick play. Nothing was saved.";
        }

        bool Allowed => GM.I && (GameState.Flow == FlowState.Title || GameState.Flow == FlowState.ConquestMap || GameState.Flow == FlowState.CreateHero);

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f10Key.wasPressedThisFrame) Toggle();
            if (open && kb != null && kb.escapeKey.wasPressedThisFrame) open = false;
            if (open && !Allowed) open = false;
        }
        void Toggle() { if (open) open = false; else if (Allowed) { open = true; message = ""; } }

        // ------------------------------------------------------------------ the static list (today's Harrowmark)

        /// (id, name, battle type, battlefield, faction) as the campaign sets them today (round 35 option A: Campaign.Fields35,
        /// Arenas26, World's anchors). The battle itself uses the live province.
        static readonly (string id, string name, string type, string field, string faction)[] Provinces =
        {
            ("cold_harrow", "Cold Harrow", "Hold", "Cold Harrow", "Pale Court"),
            ("redwater", "Redwater Gate", "March", "Redwater Gate", "Demons"),
            ("blackfen", "Blackfen", "March", "Blackfen road", "Pale Court"),
            ("graven_hollow", "Graven Hollow", "Hold", "Vesper Abbey", "Pale Court"),
            ("emberford", "Emberford", "Hold", "Cinderwick road", "Demons"),
            ("cinderwick", "Cinderwick", "March", "Cinderwick road", "Demons"),
            ("brandholt", "Brandholt", "Hold", "Gallows Heath", "Demons"),
            ("mirewake", "Mirewake", "Hold", "Cold Harrow", "Pale Court"),
            ("rimewatch", "Rimewatch", "Arena", "Keep Terrace", "Pale Court"),
            ("hollowfane", "Hollowfane", "Hold", "Gallows Heath", "Pale Court"),
            ("vesper_abbey", "Vesper Abbey", "Hold", "Vesper Abbey", "Demons"),
            ("ironmaw", "Ironmaw", "Hold", "Vesper Abbey", "Demons"),
            ("scorchmoor", "Scorchmoor", "Hold", "Gallows Heath", "Demons"),
            ("hoarfell", "Hoarfell", "March", "Rimewatch road", "Pale Court"),
            ("marrowgate", "Marrowgate", "March", "Blackfen road", "Pale Court"),
            ("pale_causeway", "The Pale Causeway", "Arena", "Keep Terrace", "Pale Court"),
            ("sanguine_stair", "The Sanguine Stair", "March", "Redwater Gate", "Demons"),
            ("cinder_seat", "The Cinder Seat", "Arena", "The Cinder Seat", "Demons"),
            ("pale_keep", "The Pale Keep", "Boss", "The Pale Keep", "Pale Court"),
        };
        /// Every battlefield and the modes it supports (the province each mode borrows its rules from).
        static readonly (string scene, string name, string[] modes)[] Fields =
        {
            ("Battle_ColdHarrow", "Cold Harrow", new[] { "Hold", "Arena" }),
            ("Battle_GallowsHeath", "Gallows Heath", new[] { "Hold", "Arena" }),
            ("Battle_VesperAbbey", "Vesper Abbey (the circle)", new[] { "Hold" }),
            ("Battle_Blackfen", "Blackfen road", new[] { "March", "Hold" }),
            ("Battle_Cinderwick", "Cinderwick road", new[] { "March", "Hold" }),
            ("Battle_Rimewatch", "Rimewatch road", new[] { "March", "Hold" }),
            ("Battle_KeepTerrace", "Keep Terrace", new[] { "Arena", "Boss" }),
            ("Battle_PaleKeep", "The Pale Keep", new[] { "Boss" }),
            ("Battle_RedwaterGate", "Redwater Gate", new[] { "March" }),   // round 35
            ("Battle_CinderSeat", "The Cinder Seat", new[] { "Arena" }),   // round 35
        };
        static string Template(string mode) => mode switch { "March" => "mirewake", "Arena" => "rimewatch", "Boss" => "pale_keep", _ => "cold_harrow" };
        static readonly string[] CornerNames = { "Random", "SW", "SE", "N" }, RoadNames = { "Normal", "Reversed" }, FactionNames = { "As the province", "Pale Court", "Demons" };

        // ------------------------------------------------------------------ drawing

        void Styles()
        {
            if (box != null) return;
            Texture2D T(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }
            oak = T(new Color(0.20f, 0.13f, 0.08f, 0.97f)); oakDark = T(new Color(0.05f, 0.03f, 0.02f, 0.55f)); oakLight = T(new Color(0.42f, 0.30f, 0.16f, 1f));
            box = new GUIStyle(GUI.skin.box) { normal = { background = oak }, padding = new RectOffset(16, 16, 12, 12) };
            label = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = new Color(0.93f, 0.88f, 0.78f) }, wordWrap = true };
            small = new GUIStyle(label) { fontSize = 13, normal = { textColor = new Color(0.80f, 0.74f, 0.62f) } };
            head = new GUIStyle(label) { fontSize = 20, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.98f, 0.84f, 0.52f) } };
            button = new GUIStyle(GUI.skin.button) { fontSize = 15, normal = { background = oakLight, textColor = Color.white }, hover = { background = oakLight, textColor = new Color(1f, 0.9f, 0.6f) }, padding = new RectOffset(10, 10, 6, 6) };
            var gold = T(new Color(0.78f, 0.58f, 0.22f, 1f));
            sel = new GUIStyle(button) { fontStyle = FontStyle.Bold, normal = { background = gold, textColor = new Color(0.12f, 0.07f, 0.03f) }, hover = { background = gold, textColor = new Color(0.12f, 0.07f, 0.03f) }, active = { background = gold, textColor = Color.black } };
            warn = new GUIStyle(label) { normal = { textColor = new Color(1f, 0.86f, 0.45f) } };
        }

        bool Btn(string text, bool selected = false, params GUILayoutOption[] o) => GUILayout.Button(selected ? "> " + text + " <" : text, selected ? sel : button, o);

        void OnGUI()
        {
            Styles();
            float s = Mathf.Clamp(Screen.height / 900f, 0.75f, 1.4f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s, h = Screen.height / s;
            if (!open)
            {
                if (GameState.Flow == FlowState.Title) GUI.Label(new Rect(16, h - 34, 200, 26), "F10: Debug", small);
                return;
            }
            var e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.F10 || e.keyCode == KeyCode.Escape)) { open = false; e.Use(); return; }
            GUI.Box(new Rect(0, 0, w, h), GUIContent.none, new GUIStyle { normal = { background = oakDark } });
            float pw = Mathf.Min(1180f, w - 40f), ph = h - 40f;
            GUILayout.BeginArea(new Rect((w - pw) / 2f, 20f, pw, ph), box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Debug panel", head);
            GUILayout.FlexibleSpace();
            if (Btn("Close (F10)", false, GUILayout.Width(140))) open = false;
            GUILayout.EndHorizontal();
            GUILayout.Label("Play any battle now. Quick play never changes your campaign: no province taken, no loot kept, nothing saved.", small);
            GUILayout.Space(6);
            if (confirmProvinces || confirmTiers) { Confirm(); GUILayout.EndArea(); return; }

            GUILayout.BeginHorizontal();
            // left: the lists
            GUILayout.BeginVertical(GUILayout.Width(pw * 0.58f));
            GUILayout.BeginHorizontal();
            if (Btn("Provinces", tab == 0)) tab = 0;
            if (Btn("Battlefields", tab == 1)) tab = 1;
            GUILayout.EndHorizontal();
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(ph * 0.66f));
            if (tab == 0)
                foreach (var p in Provinces)
                {
                    string t = $"{p.name}   ·   {p.type}   ·   {p.field}   ·   {p.faction}";
                    if (Btn(t, selProvince == p.id)) selProvince = p.id;
                }
            else
                for (int i = 0; i < Fields.Length; i++)
                {
                    var f = Fields[i];
                    bool built = Application.CanStreamedLevelBeLoaded(f.scene);
                    GUILayout.BeginHorizontal();
                    if (Btn(f.name + (built ? "" : "  (not in this build)"), selField == i, GUILayout.Width(pw * 0.30f))) { selField = i; selMode = 0; }
                    if (selField == i)
                        for (int m = 0; m < f.modes.Length; m++) if (Btn(f.modes[m], selMode == m)) selMode = m;
                    GUILayout.EndHorizontal();
                }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            // right: the options and Play
            GUILayout.BeginVertical();
            GUILayout.Label("Difficulty", label);
            GUILayout.BeginHorizontal(); Btn("Night", true); GUILayout.Label("(the only one built today)", small); GUILayout.EndHorizontal();
            GUILayout.Label("Start corner (Holds)", label);
            GUILayout.BeginHorizontal(); for (int i = 0; i < CornerNames.Length; i++) if (Btn(CornerNames[i], corner == i - 1)) corner = i - 1; GUILayout.EndHorizontal();
            GUILayout.Label("Road direction (Marches)", label);
            GUILayout.BeginHorizontal(); for (int i = 0; i < RoadNames.Length; i++) if (Btn(RoadNames[i], road == i)) road = i; GUILayout.EndHorizontal();
            GUILayout.Label("Faction", label);
            GUILayout.BeginHorizontal(); for (int i = 0; i < FactionNames.Length; i++) if (Btn(FactionNames[i], faction == i)) faction = i; GUILayout.EndHorizontal();
            GUILayout.Label("Seed (blank = random)", label);
            seed = GUILayout.TextField(seed, 9, GUILayout.Width(160));
            GUILayout.Label($"Start level: {startLevel}", label);
            startLevel = Mathf.RoundToInt(GUILayout.HorizontalSlider(startLevel, 1, 20, GUILayout.Width(260)));
            GUILayout.Space(8);
            GUI.enabled = GM.I && GM.I.QuickReady;
            if (Btn("Play", false, GUILayout.Height(40))) Play();
            GUI.enabled = true;
            GUILayout.Space(14);
            GUILayout.Label("Unlock in the save", head);
            GUILayout.Label("These change your saved campaign. A backup is made first.", small);
            if (Btn("Unlock all provinces")) confirmProvinces = true;
            if (Btn("Unlock all difficulties")) confirmTiers = true;
            if (Btn("Restore last backup")) message = GM.I ? GM.I.RestoreLastBackup() : "";
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            if (message.Length > 0) GUILayout.Label(message, warn);
            GUILayout.EndArea();
        }

        void Confirm()
        {
            GUILayout.Space(40);
            GUILayout.Label(confirmProvinces ? "Unlock all provinces" : "Unlock all difficulties", head);
            GUILayout.Label("This changes your saved campaign. A backup is made first.", label);
            GUILayout.BeginHorizontal();
            if (Btn("Unlock", false, GUILayout.Width(160)))
            {
                message = GM.I ? (confirmProvinces ? GM.I.UnlockAllProvinces() : GM.I.UnlockAllDifficulties()) : "";
                confirmProvinces = confirmTiers = false;
            }
            if (Btn("Back", false, GUILayout.Width(160))) confirmProvinces = confirmTiers = false;
            GUILayout.EndHorizontal();
        }

        public void Play()
        {
            if (!GM.I || !GM.I.QuickReady) return;
            string fac = faction == 1 ? "Pale Court" : faction == 2 ? "Cinder Host" : "";
            int sd = int.TryParse(seed, out var v) ? v : -1;
            if (tab == 0) GM.I.QuickPlay(selProvince, "", "", fac, corner, road, sd, startLevel);
            else { var f = Fields[selField]; var mode = f.modes[Mathf.Clamp(selMode, 0, f.modes.Length - 1)]; GM.I.QuickPlay(Template(mode), f.scene, mode, fac, corner, road, sd, startLevel); }
            open = false;
        }

        // ------------------------------------------------------------------ self test (-debugpaneltest <dir>): proof shots

        IEnumerator AutoPick()
        {
            while (true)
            {
                if (GameState.Flow == FlowState.LevelUp) { yield return new WaitForSecondsRealtime(0.4f); if (GameState.Flow == FlowState.LevelUp) GameRequests.ChooseCard?.Invoke(0); }
                yield return null;
            }
        }

        IEnumerator SelfTest(string dir)
        {
            Directory.CreateDirectory(dir);
            var log = new List<string>();
            void L(string t) { log.Add($"{Time.realtimeSinceStartup:0.0}s {t}"); File.WriteAllLines(Path.Combine(dir, "debugtest.txt"), log); Debug.Log("[DebugPanel test] " + t); }
            IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png")); yield return null; yield return null; L("shot " + n); }
            IEnumerator WaitFlow(FlowState f, float t = 60f) { float end = Time.realtimeSinceStartup + t; while (GameState.Flow != f && Time.realtimeSinceStartup < end) yield return null; }
            // the test never touches the owner's files
            string saves = Path.Combine(dir, "saves"); Directory.CreateDirectory(saves);
            foreach (var f in Directory.GetFiles(saves)) File.Delete(f);
            Campaign.SavePathOverride = Path.Combine(saves, "gravemarch_save.json"); Gear.SavePathOverride = Path.Combine(saves, "gravemarch_gear.json"); Gear.ForcePersist = true; Gear.Unload();
            yield return WaitFlow(FlowState.Title); yield return new WaitForSecondsRealtime(2f);
            open = true; yield return Shot("01_panel_title"); open = false;
            // a fresh save: a new hero, the conquest map
            GameRequests.StartNewGame?.Invoke(); yield return WaitFlow(FlowState.CreateHero); yield return new WaitForSecondsRealtime(1f);
            GameRequests.ConfirmHero?.Invoke(GameState.HeroDraft ?? new HeroLook()); yield return WaitFlow(FlowState.ConquestMap); yield return new WaitForSecondsRealtime(3f);
            L($"fresh save written: {File.Exists(Campaign.SavePath)}; attackable {GameState.Provinces.Count(p => p.attackable)} of {GameState.Provinces.Count}");
            yield return Shot("02_map_before_unlock");
            open = true; yield return Shot("03_panel_map");
            confirmProvinces = true; yield return Shot("04_unlock_confirm");
            message = GM.I.UnlockAllProvinces(); confirmProvinces = false; L(message);
            yield return Shot("05_unlock_done"); open = false; yield return new WaitForSecondsRealtime(1f);
            L($"after unlock: attackable {GameState.Provinces.Count(p => p.attackable)} of {GameState.Provinces.Count}; backups {string.Join(", ", Directory.GetFiles(saves, "*.bak_*").Select(Path.GetFileName))}");
            yield return Shot("06_map_after_unlock");
            message = GM.I.RestoreLastBackup(); L(message); yield return WaitFlow(FlowState.ConquestMap); yield return new WaitForSecondsRealtime(3f);
            L($"after restore: attackable {GameState.Provinces.Count(p => p.attackable)} of {GameState.Provinces.Count}");
            yield return Shot("07_map_after_restore");
            // quick play: four battles, a shot at about 0:30 each; the first is won and comes back to the panel. The test picks
            // the first card whenever a level-up picker opens (a picker pauses the battle)
            StartCoroutine(AutoPick());
            var runs = new (string name, Action go)[]
            {
                ("regent", () => GM.I.QuickPlay("pale_keep", "", "", "", -1, 0, 1, 1)),
                ("heath_corner_n", () => GM.I.QuickPlay("blackfen", "", "", "", 2, 0, 1, 1)),
                ("march_reversed", () => GM.I.QuickPlay("mirewake", "", "", "", -1, 1, 1, 1)),
                ("demon_arena", () => GM.I.QuickPlay("rimewatch", "", "Arena", "Cinder Host", -1, 0, 1, 1)),
            };
            for (int r = 0; r < runs.Length; r++)
            {
                DateTime saveTime = File.GetLastWriteTimeUtc(Campaign.SavePath);
                var prev = Battle.I;
                runs[r].go(); yield return WaitFlow(FlowState.Battle, 90f);
                { float end = Time.realtimeSinceStartup + 120f; while ((!Battle.I || Battle.I == prev || Battle.I.time < 30f || GameState.Flow != FlowState.Battle) && Time.realtimeSinceStartup < end) yield return null; }
                L($"{runs[r].name}: battle kind {GameState.BattleKind}, {GameState.ProvinceName}, objective \"{GameState.ObjectiveText}\"");
                yield return Shot($"1{r}_quick_{runs[r].name}_0030");
                if (Battle.I) Battle.I.DebugFinish(r == 0);
                yield return WaitFlow(FlowState.Result, 40f); yield return new WaitForSecondsRealtime(2f);
                L($"{runs[r].name}: result screen {GameState.Flow == FlowState.Result}");
                GameRequests.ReturnToMap?.Invoke();
                yield return WaitFlow(FlowState.ConquestMap, 60f); yield return new WaitForSecondsRealtime(3f);
                { float end = Time.realtimeSinceStartup + 10f; while (!open && Time.realtimeSinceStartup < end) yield return null; }
                L($"{runs[r].name}: back at the map, panel open {open}; save file time unchanged: {File.GetLastWriteTimeUtc(Campaign.SavePath) == saveTime} ({saveTime:HH:mm:ss}); provinces held {GameState.Provinces.Count(p => p.held)}");
                { float end = Time.realtimeSinceStartup + 10f; while (!open && Time.realtimeSinceStartup < end) yield return null; }
                if (r == 0) yield return Shot("14_panel_after_win");
                open = false;
            }
            L("done");
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }
    }
}
#endif
