using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 26 (Core C): proof of Keep Terrace in the player. Run:
    ///   Gravemarch.exe -autotest <dir> -terraceproof [all|colour] -battlescene Battle_KeepTerrace
    /// (-autotest keeps the owner's saves untouched; this component replaces the autopilot.) A still battle (no horde) on the
    /// scene, then: the high view of the whole terrace; a close third-person shot facing each of the four sides; an edge run
    /// on every side, at every stair ward and on every cut corner (where the hero stopped, against the visible line); a
    /// 360-degree camera sweep at three zooms from 21 spots, each frame a line from the camera to the hero's head tested
    /// against every scene mesh. Results: <dir>/terrace_proof.txt and PNGs. "colour" takes only the side-by-side colour shot.
    public class TerraceProof : MonoBehaviour
    {
        public static bool Requested() => Environment.GetCommandLineArgs().Contains("-terraceproof");
        static string Arg(string n) { var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null; }
        string dir, mode; readonly List<string> log = new();
        Hero h; CameraRig rig; Vector3 move, aim; bool driving;

        // Keep Terrace's shape (World/Editor/TerraceBuilder.cs): the octagon's corners
        // round 27: Gallows Heath is a 70 m square with 8 m corners cut (HeathBuilder); the Pale Keep is Keep Terrace with a dais
        static Vector3[] C = Oct(22.5f, 5f);
        static Vector3[] Oct(float H, float Cut) => new[] { new Vector3(-H + Cut, 0, -H), new Vector3(H - Cut, 0, -H), new Vector3(H, 0, -H + Cut), new Vector3(H, 0, H - Cut), new Vector3(H - Cut, 0, H), new Vector3(-H + Cut, 0, H), new Vector3(-H, 0, H - Cut), new Vector3(-H, 0, -H + Cut) };
        bool heath, paleKeep;

        void Awake()
        {
            dir = Arg("-autotest") ?? "terrace_proof"; if (!Path.IsPathRooted(dir)) dir = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, dir));
            Directory.CreateDirectory(dir);
            mode = Arg("-terraceproof") ?? "all"; if (mode.StartsWith("-")) mode = "all";
            ClipCapture.Active = true;        // no campaign save
            Battle.Quiet = true; Hero.ClipInvulnerable = true; Hero.Manual = true;
        }
        void Start() { StartCoroutine(Run()); }

        IEnumerator WaitFlow(FlowState f) { float end = Time.realtimeSinceStartup + 90f; while (GameState.Flow != f && Time.realtimeSinceStartup < end) yield return null; }
        void Note(string s) { log.Add(s); Debug.Log("[TerraceProof] " + s); }

        void Update()
        {
            if (!h) return;
            var it = h.intent; it.Clear(); it.move = driving ? move : Vector3.zero; it.aim = aim.sqrMagnitude > 0.01f ? aim : h.transform.forward;
        }

        IEnumerator Run()
        {
            yield return WaitFlow(FlowState.Title); yield return new WaitForSecondsRealtime(1f);
            GameRequests.StartNewGame?.Invoke(); yield return WaitFlow(FlowState.CreateHero);
            GameRequests.ConfirmHero?.Invoke(GameState.HeroDraft); yield return WaitFlow(FlowState.ConquestMap);
            yield return new WaitForSecondsRealtime(1f);
            string prov = GameState.Provinces.FirstOrDefault(p => p.attackable)?.id ?? "cold_harrow";
            GameRequests.AttackProvince?.Invoke(prov);
            yield return WaitFlow(FlowState.Battle); yield return new WaitForSecondsRealtime(2.5f);
            h = Hero.I; rig = CameraRig.I; if (h) h.autopilot = true;   // the hero takes this script's intent (as under the autopilot)
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            Note($"scene {scene}; hero at {h.transform.position:F1}; walk grid {(Battle.I && Battle.I.nav != null ? Battle.I.nav.Walkable + " m2" : "none")}");
            heath = scene.Contains("GallowsHeath"); paleKeep = scene.Contains("PaleKeep"); if (heath) C = Oct(35f, 8f);
            if (mode == "colour") { yield return Colour(scene); Finish(); yield break; }
            if (mode == "r31") { yield return R31(); Finish(); yield break; }
            if (mode == "rounds") { yield return Rounds(scene); Finish(); yield break; }
            if (heath) { yield return HeathCorners(); yield return Sunset(); yield return EdgeRuns(); yield return Colour(scene); Finish(); yield break; }
            yield return HighView();
            yield return Sides();
            yield return EdgeRuns();
            yield return Sweep();
            yield return Colour(scene);
            Finish();
        }

        void Finish() { File.WriteAllLines(Path.Combine(dir, "terrace_proof.txt"), log); Application.Quit(); }

        // ------------------------------------------------------------------ helpers

        void Teleport(Vector3 p, float yaw)
        {
            var cc = h.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
            if (Physics.Raycast(new Vector3(p.x, p.y + 6f, p.z), Vector3.down, out var gh, 12f, 1, QueryTriggerInteraction.Ignore)) p.y = gh.point.y;
            h.transform.SetPositionAndRotation(p + Vector3.up * 0.05f, Quaternion.Euler(0, yaw, 0)); if (cc) cc.enabled = true;
            aim = h.transform.forward;
        }
        IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
        void Shot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
        void Render(Camera cam, string name, int w = 1600, int hgt = 900)
        {
            var rt = new RenderTexture(w, hgt, 24); cam.targetTexture = rt; cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, hgt, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, hgt), 0, 0); t.Apply();
            RenderTexture.active = prev; cam.targetTexture = null; File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG()); Destroy(t); rt.Release(); Destroy(rt);
        }
        Camera TempCam()
        {
            var go = new GameObject("ProofCam"); var cam = go.AddComponent<Camera>(); var main = Camera.main;
            if (main) { cam.CopyFrom(main); cam.targetTexture = null; }
            cam.farClipPlane = 600f; return cam;
        }
        static Vector3 Out(int side) { var a = C[side]; var b = C[(side + 1) % 8]; var d = (b - a).normalized; var n = new Vector3(d.z, 0, -d.x); return Vector3.Dot(n, (a + b) * 0.5f) < 0 ? -n : n; }
        static float Yaw(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        static float EdgeDist(Vector3 p) { float m = float.MinValue; for (int i = 0; i < 8; i++) m = Mathf.Max(m, Vector3.Dot(p - C[i], Out(i))); return m; }

        // ------------------------------------------------------------------ 1. the high view

        IEnumerator HighView()
        {
            Teleport(new Vector3(0, 0, -12), 0);
            if (rig) { rig.SetZoom(1f, true); rig.SnapBehindTarget(); }
            yield return new WaitForSecondsRealtime(1f);
            Shot("01_game_high_view"); yield return Frames(3);
            var cam = TempCam(); cam.fieldOfView = 42f;
            cam.transform.position = new Vector3(0, 52f, -46f); cam.transform.LookAt(new Vector3(0, -2f, 2f)); Render(cam, "01_terrace_whole_high");
            cam.transform.position = new Vector3(0, 95f, -0.01f); cam.transform.rotation = Quaternion.Euler(90, 0, 0); cam.fieldOfView = 40f; Render(cam, "01_terrace_top", 1400, 1400);
            Destroy(cam.gameObject);
            Note("high view: 01_game_high_view (game camera, zoom 1), 01_terrace_whole_high, 01_terrace_top");
        }

        // ------------------------------------------------------------------ Gallows Heath: the high view from each start corner; facing the sunset

        IEnumerator HeathCorners()
        {
            var bm = FindAnyObjectByType<BattleMarkers>();
            var corners = bm && bm.startCorners != null ? bm.startCorners.Where(t => t).ToArray() : new Transform[0];
            Note($"start corners: {string.Join(", ", corners.Select(t => t.name + " " + t.position.ToString("F1")))}");
            foreach (var t in corners)
            {
                Teleport(t.position, t.eulerAngles.y);
                if (rig) { rig.SetZoom(1f, true); rig.yaw = t.eulerAngles.y; rig.highYaw = rig.yaw; rig.SnapBehindTarget(); }
                yield return new WaitForSecondsRealtime(1.0f); if (rig) rig.yaw = t.eulerAngles.y; yield return Frames(4);
                Shot($"01_high_from_{t.name}"); yield return Frames(3);
                var walk = Battle.I && Battle.I.nav != null && Battle.I.nav.IsWalk(t.position);
                Note($"high view from {t.name}: hero at {h.transform.position:F1}, on the walk grid {walk}");
            }
            // the set at full zoom-out: the hero 2.5 m south of the gallows tree, the gibbets' rise and the gallows' rise
            foreach (var (name, p) in new[] { ("gallows_tree", new Vector3(0, 0, 0.5f)), ("gibbets", new Vector3(-16, 0, -13.5f)), ("gallows", new Vector3(18, 0, -11.5f)) })
            {
                Teleport(p, 0f);
                if (rig) { rig.SetZoom(1f, true); rig.yaw = 0f; rig.highYaw = 0f; rig.SnapBehindTarget(); }
                yield return new WaitForSecondsRealtime(1.0f); if (rig) rig.yaw = 0f; yield return Frames(4);
                Shot($"01_high_set_{name}"); yield return Frames(3);
            }
            var cam = TempCam(); cam.fieldOfView = 40f; cam.transform.position = new Vector3(0, 46f, -52f); cam.transform.LookAt(new Vector3(0, 0, 0f)); Render(cam, "01_heath_whole_high"); Destroy(cam.gameObject);
            Note("the set at full zoom-out: 01_high_set_gallows_tree, 01_high_set_gibbets, 01_high_set_gallows");
        }

        IEnumerator Sunset()
        {
            Teleport(new Vector3(8, 0, -4), 270f);
            if (rig) { rig.SetZoom(0f, true); rig.yaw = 270f; rig.highYaw = 270f; rig.SnapBehindTarget(); }
            yield return new WaitForSecondsRealtime(1.0f); if (rig) rig.yaw = 270f; yield return Frames(4);
            Shot("02_third_facing_sunset"); yield return Frames(3);
            if (rig) { rig.SetZoom(0.4f, true); rig.yaw = 255f; }
            yield return new WaitForSecondsRealtime(0.6f); yield return Frames(4);
            Shot("02_mid_facing_sunset"); yield return Frames(3);
            Note("facing the sunset (west): 02_third_facing_sunset (zoom 0), 02_mid_facing_sunset (zoom 0.4)");
        }

        // ------------------------------------------------------------------ 2. third person facing each side

        IEnumerator Sides()
        {
            foreach (var (name, side) in new[] { ("north", 4), ("east", 2), ("south", 0), ("west", 6) })
            {
                var o = Out(side); var mid = (C[side] + C[side + 1]) * 0.5f;
                // 9 m in from the side, 6 m along it from the stair (so the parapet and the stair both show)
                var p = mid - o * 9f + Vector3.Cross(Vector3.up, o) * 6f;
                Teleport(p, Yaw(o));
                if (rig) { rig.SetZoom(0f, true); rig.yaw = Yaw(o); rig.highYaw = rig.yaw; rig.SnapBehindTarget(); }
                yield return new WaitForSecondsRealtime(0.8f);
                if (rig) rig.yaw = Yaw(o);
                yield return Frames(4);
                Shot($"02_third_facing_{name}"); yield return Frames(3);
                var cam = Camera.main; var hits = cam ? Physics.RaycastAll(cam.transform.position, (h.transform.position + Vector3.up * 1.5f - cam.transform.position).normalized, Vector3.Distance(cam.transform.position, h.transform.position + Vector3.up * 1.5f)).Where(x => !x.collider.transform.IsChildOf(h.transform)).Select(x => x.collider.name).ToList() : new List<string>();
                Note($"third person facing {name}: hero {p:F1}, camera {(cam ? cam.transform.position.ToString("F1") : "-")}, colliders between: {(hits.Count == 0 ? "none" : string.Join(", ", hits))}");
            }
        }

        // ------------------------------------------------------------------ 3. edge runs

        IEnumerator EdgeRuns()
        {
            var runs = new List<(string name, Vector3 start, Vector3 dir, string what)>();
            string[] sn = { "south", "southeast", "east", "northeast", "north", "northwest", "west", "southwest" };
            for (int s = 0; s < 8; s++)
            {
                var o = Out(s); var mid = (C[s] + C[(s + 1) % 8]) * 0.5f; var along = Vector3.Cross(Vector3.up, o);
                if (heath) { runs.Add(($"{sn[s]}_wall", mid - o * 3f, o, "field wall")); if (s % 2 == 0) runs.Add(($"{sn[s]}_wall_b", mid - o * 3f + along * 14f, o, "field wall")); }
                else if (s % 2 == 0)
                {
                    runs.Add(($"{sn[s]}_parapet", mid - o * 3f + along * 10f, o, "parapet"));
                    runs.Add(($"{sn[s]}_{(paleKeep && s == 4 ? "dais" : "stair_ward")}", mid - o * 3f, o, paleKeep && s == 4 ? "the dais's parapet (up the steps)" : "stair ward"));
                }
                else runs.Add(($"{sn[s]}_corner", mid - o * 3f, o, "parapet (cut corner)"));
            }
            int held = 0;
            foreach (var (name, start, d, what) in runs)
            {
                Teleport(start, Yaw(d));
                if (rig) { rig.SetZoom(0f, true); rig.yaw = Yaw(d); rig.SnapBehindTarget(); }
                yield return new WaitForSecondsRealtime(0.4f);
                move = d; aim = d; driving = true;
                yield return new WaitForSecondsRealtime(1.6f);
                if (rig) rig.yaw = Yaw(d);
                yield return new WaitForSecondsRealtime(0.4f);
                Shot($"03_edge_{name}_third"); yield return Frames(3);
                if (rig) { rig.SetZoom(1f, true); }
                yield return new WaitForSecondsRealtime(0.5f);
                Shot($"03_edge_{name}_high"); yield return Frames(3);
                driving = false;
                var p = h.transform.position; float ed = EdgeDist(p);
                bool ok = ed < 0f && ed > -1.6f && p.y > -0.5f; if (ok) held++;
                if (heath) { var wall = Physics.RaycastAll(p + Vector3.up * 0.6f, d, 3f, ~0, QueryTriggerInteraction.Ignore).Where(x => !x.collider.transform.IsChildOf(h.transform)).OrderBy(x => x.distance).FirstOrDefault(); Note($"   the first collider ahead: {(wall.collider ? wall.collider.name + " at " + wall.distance.ToString("0.00") + " m" : "none within 3 m")}"); }
                Note($"edge run {name} ({what}): stopped at {p:F2}, {(-ed):0.00} m inside the edge line (the visible line is the edge; parapet / ward half-thickness 0.3 m, the hero's radius 0.4 m); {(ok ? "HELD at the line" : "NOT HELD")}");
            }
            Note($"edge runs: {held} of {runs.Count} held at the visible line");
            if (rig) rig.SetZoom(0f, true);
        }

        // ------------------------------------------------------------------ 4. the camera sweep (360 degrees, three zooms)

        IEnumerator Sweep()
        {
            // every visible mesh gets a temporary collider on layer 31 (the hero never touches it); ground-level ones skipped
            Physics.IgnoreLayerCollision(8, 31, true);
            var made = new List<GameObject>();
            foreach (var mf in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (!mf.sharedMesh || mf.GetComponentInParent<Hero>() || mf.GetComponentInParent<Enemy>()) continue;
                var r = mf.GetComponent<MeshRenderer>(); if (!r || !r.enabled || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;   // shadow-only proxies are not seen
                if (r.bounds.max.y <= 0.15f) continue;
                if (r.sharedMaterial && r.sharedMaterial.renderQueue >= 3000) continue;   // glows and cards
                var go = new GameObject("SweepCol_" + mf.name) { layer = 31 }; go.transform.SetParent(mf.transform, false);
                var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; made.Add(go);
            }
            Note($"sweep: {made.Count} meshes tested");
            var spots = new List<(string, Vector3)> { ("centre", Vector3.zero), ("start", new Vector3(0, 0, -12)) };
            for (int s = 0; s < 8; s++)
            {
                var o = Out(s); var mid = (C[s] + C[(s + 1) % 8]) * 0.5f;
                spots.Add(($"side{s}_1m", mid - o * 1.2f));
                if (s % 2 == 0) spots.Add(($"side{s}_parapet_1m", mid - o * 1.2f + Vector3.Cross(Vector3.up, o) * 9f));
            }
            if (paleKeep) { spots.Add(("dais", new Vector3(0, 1, 19.5f))); spots.Add(("dais_corner", new Vector3(5, 1, 21.2f))); spots.Add(("before_steps", new Vector3(0, 0, 12f))); }
            spots.Add(("corner_ne_in", new Vector3(14, 0, 14))); spots.Add(("corner_sw_in", new Vector3(-14, 0, -14))); spots.Add(("archer_row", new Vector3(-11, 0, 19)));
            int tests = 0, blocked = 0; var bad = new Dictionary<string, int>();
            foreach (var (name, p) in spots)
            {
                Teleport(p, 0);
                foreach (float z in new[] { 0f, 0.5f, 1f })
                {
                    if (rig) rig.SetZoom(z, true);
                    for (int a = 0; a < 360; a += 15)
                    {
                        if (rig) { rig.yaw = a; rig.highYaw = a; }
                        yield return Frames(3);
                        var cam = Camera.main; if (!cam) continue;
                        Vector3 head = h.transform.position + Vector3.up * 1.5f, cp = cam.transform.position; tests++;
                        if (Physics.Linecast(cp, head, out var hit, 1 << 31, QueryTriggerInteraction.Ignore))
                        {
                            blocked++; string k = $"{hit.collider.transform.parent.name}"; bad.TryGetValue(k, out var c0); bad[k] = c0 + 1;
                            if (blocked <= 12) { Shot($"04_sweep_blocked_{blocked:00}_{name}_z{z:0.0}_y{a}"); yield return Frames(3); }
                        }
                    }
                }
            }
            foreach (var go in made) Destroy(go);
            Note($"camera sweep: {spots.Count} spots x 3 zooms (0, 0.5, 1) x 24 turns = {tests} views; the line from the camera to the hero's head was cut in {blocked}");
            foreach (var kv in bad.OrderByDescending(k => k.Value)) Note($"  cut by {kv.Key}: {kv.Value} views");
            if (rig) rig.SetZoom(0f, true);
        }

        // ------------------------------------------------------------------ round 31 (owner notes 6, 11 to 13): the dais from four sides, the
        // heath from high, third person at the gallows tree, the sky at the old seam (yaw 226, looking up 12 degrees)

        IEnumerator GameShot(Vector3 at, float yaw, float zoom, string name)
        {
            Teleport(at, yaw);
            if (rig) { rig.SetZoom(zoom, true); rig.yaw = yaw; rig.highYaw = yaw; rig.SnapBehindTarget(); }
            yield return new WaitForSecondsRealtime(1.0f); if (rig) rig.yaw = yaw; yield return Frames(4);
            Shot(name); yield return Frames(3);
            var cam = Camera.main; Note($"{name}: hero {h.transform.position:F1} yaw {yaw:0}, zoom {zoom:0.0}, camera {(cam ? cam.transform.position.ToString("F1") : "-")}");
        }

        IEnumerator R31()
        {
            if (paleKeep)
            {
                // the dais (x -6..6, z 14.7..22.2, 1 m): from the front (south), the east, the west, and from its top looking down the steps
                yield return GameShot(new Vector3(0, 0, 9f), 0f, 0f, "r31_dais_1_front_third");
                yield return GameShot(new Vector3(0, 0, 9f), 0f, 0.5f, "r31_dais_1_front_mid");
                yield return GameShot(new Vector3(11f, 0, 17f), 270f, 0f, "r31_dais_2_east_third");
                yield return GameShot(new Vector3(11f, 0, 17f), 270f, 0.5f, "r31_dais_2_east_mid");
                yield return GameShot(new Vector3(-11f, 0, 17f), 90f, 0f, "r31_dais_3_west_third");
                yield return GameShot(new Vector3(-11f, 0, 17f), 90f, 0.5f, "r31_dais_3_west_mid");
                yield return GameShot(new Vector3(9f, 0, 12f), 315f, 0f, "r31_dais_4_southeast_corner_third");
                yield return GameShot(new Vector3(0, 1f, 20f), 180f, 0f, "r31_dais_5_top_looking_down_steps");
                yield break;
            }
            if (heath)
            {
                var cam = TempCam(); cam.fieldOfView = 40f; cam.transform.position = new Vector3(0, 46f, -52f); cam.transform.LookAt(new Vector3(0, 0, 0f)); Render(cam, "r31_heath_whole_high");
                cam.transform.position = new Vector3(0, 110f, -0.01f); cam.transform.rotation = Quaternion.Euler(90, 0, 0); cam.fieldOfView = 40f; Render(cam, "r31_heath_top", 1400, 1400);
                cam.transform.position = new Vector3(0, 6f, 0); cam.transform.rotation = Quaternion.Euler(-12f, 226f, 0); cam.fieldOfView = 55f; Render(cam, "r31_sky_old_seam_y226");
                cam.transform.rotation = Quaternion.Euler(-30f, 226f, 0); Render(cam, "r31_sky_old_seam_y226_up30");
                Destroy(cam.gameObject);
                yield return GameShot(new Vector3(0, 0, -3.5f), 0f, 0f, "r31_tree_third_from_south");
                yield return GameShot(new Vector3(4.5f, 0, 6f), 240f, 0f, "r31_tree_third_from_east");
                yield return GameShot(new Vector3(-4f, 0, 0f), 45f, 0f, "r31_tree_third_from_southwest");
                yield return GameShot(new Vector3(0, 0, -6f), 0f, 1f, "r31_tree_game_high");
                yield return GameShot(new Vector3(-16f, 0, -15.5f), 0f, 0f, "r31_gibbets_third");
                yield return GameShot(new Vector3(17f, 0, -14.5f), 10f, 0f, "r31_gallows_third");
                yield return GameShot(new Vector3(-9f, 0, 5.5f), 0f, 0.5f, "r31_grave_pool_mid");
                yield return GameShot(new Vector3(6f, 0, -2f), 226f, 0f, "r31_sky_old_seam_game_third");
            }
        }

        // ------------------------------------------------------------------ round 31: The Rounds (spec r31_rounds_spec section 7, Core C):
        // the field from high with its 8 slots drawn (white columns, the middle one cyan) and both gates; each gate from inside in
        // third person; the hero pushed against each gate (held? camera blocked?); the far gate opened (2 s) and shot open.

        IEnumerator Rounds(string scene)
        {
            var bm = FindAnyObjectByType<BattleMarkers>(); if (!bm) { Note("no BattleMarkers"); yield break; }
            bool vesper = scene.Contains("Vesper");
            var white = new Material(Shader.Find("Universal Render Pipeline/Unlit")); white.SetColor("_BaseColor", new Color(1f, 1f, 1f));
            var cyan = new Material(Shader.Find("Universal Render Pipeline/Unlit")); cyan.SetColor("_BaseColor", new Color(0.3f, 0.95f, 1f));
            var beacons = new List<GameObject>();
            foreach (var t in bm.placeSlots.Where(t => t))
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(c.GetComponent<Collider>()); c.transform.position = t.position + Vector3.up * 3f; c.transform.localScale = new Vector3(1.2f, 3f, 1.2f);
                c.GetComponent<Renderer>().sharedMaterial = t == bm.placeMiddle ? cyan : white; beacons.Add(c);
            }
            var slots = bm.placeSlots.Where(t => t).Select(t => t.position).ToList(); float minGap = 999f;
            for (int i = 0; i < slots.Count; i++) for (int j = i + 1; j < slots.Count; j++) minGap = Mathf.Min(minGap, Vector2.Distance(new Vector2(slots[i].x, slots[i].z), new Vector2(slots[j].x, slots[j].z)));
            Note($"slots: {slots.Count} (middle {(bm.placeMiddle ? bm.placeMiddle.position.ToString("F1") : "none")}), closest pair {minGap:0.0} m; gates A {(bm.gateA ? bm.gateA.position.ToString("F1") : "none")}, B {(bm.gateB ? bm.gateB.position.ToString("F1") : "none")}");
            yield return Frames(3);
            var cam = TempCam(); cam.fieldOfView = 40f;
            Vector3 mid = vesper ? new Vector3(0, 0, 6.5f) : Vector3.zero;
            cam.transform.position = mid + new Vector3(0, vesper ? 52f : 62f, vesper ? -42f : -58f); cam.transform.LookAt(mid); Render(cam, "rounds_01_high_slots_gates");
            cam.transform.position = mid + new Vector3(0, 110f, -0.01f); cam.transform.rotation = Quaternion.Euler(90, 0, 0); Render(cam, "rounds_01_top_slots", 1400, 1400);
            Destroy(cam.gameObject);
            foreach (var b in beacons) Destroy(b);
            foreach (var (g, id) in new[] { (bm.holdGateA, "A"), (bm.holdGateB, "B") })
            {
                if (!g || !g.inside) { Note($"gate {id}: missing"); continue; }
                var fwd = -g.inside.forward; fwd.y = 0; fwd.Normalize();   // toward the gate
                var start = g.inside.position - fwd * 6f; float yaw = Yaw(fwd);
                yield return GameShot(start, yaw, 0f, $"rounds_02_gate{id}_third_from_inside");
                yield return GameShot(start - fwd * 4f, yaw, 0.6f, $"rounds_02_gate{id}_mid_from_inside");
                // push: drive into the gate for 2.5 s
                Teleport(g.inside.position - fwd * 3f, yaw); if (rig) { rig.SetZoom(0f, true); rig.yaw = yaw; rig.SnapBehindTarget(); }
                yield return new WaitForSecondsRealtime(0.4f);
                move = fwd; aim = fwd; driving = true; yield return new WaitForSecondsRealtime(2.5f); driving = false; if (rig) rig.yaw = yaw;
                yield return Frames(4); Shot($"rounds_03_gate{id}_pushed"); yield return Frames(3);
                var hp = h.transform.position; float past = Vector3.Dot(hp - g.transform.position, fwd);
                var c2 = Camera.main; var head = hp + Vector3.up * 1.5f;
                var cut = c2 ? Physics.RaycastAll(c2.transform.position, (head - c2.transform.position).normalized, Vector3.Distance(c2.transform.position, head) - 0.3f, ~0, QueryTriggerInteraction.Ignore).Where(x => !x.collider.transform.IsChildOf(h.transform)).Select(x => x.collider.name).ToList() : new List<string>();
                Note($"gate {id} push: hero stopped {-past:0.00} m inside the gate's line ({(past < 0f ? "HELD" : "NOT HELD")}); colliders between camera and hero: {(cut.Count == 0 ? "none" : string.Join(", ", cut))}");
                if (rig) { rig.SetZoom(1f, true); } yield return new WaitForSecondsRealtime(0.6f); Shot($"rounds_03_gate{id}_pushed_high"); yield return Frames(3);
            }
            // the gate open (B, then A): 2 s, shot from inside
            foreach (var (g, id) in new[] { (bm.holdGateB, "B"), (bm.holdGateA, "A") })
            {
                if (!g || !g.inside) continue;
                var fwd = -g.inside.forward; fwd.y = 0; fwd.Normalize(); float yaw = Yaw(fwd);
                Teleport(g.inside.position - fwd * 8f, yaw); if (rig) { rig.SetZoom(0.3f, true); rig.yaw = yaw; rig.SnapBehindTarget(); }
                yield return new WaitForSecondsRealtime(0.8f);
                g.Open(2f); yield return new WaitForSecondsRealtime(1.0f); if (rig) rig.yaw = yaw; Shot($"rounds_04_gate{id}_opening"); yield return new WaitForSecondsRealtime(1.6f);
                Shot($"rounds_04_gate{id}_open"); yield return Frames(3);
                Note($"gate {id} opened: {g.IsOpen}, its collider {(g.block ? (g.block.enabled ? "on" : "off") : "none")}");
                g.Close(0.1f); yield return new WaitForSecondsRealtime(0.4f);
            }
            if (vesper)
            {
                yield return GameShot(new Vector3(0, 0, 6.5f), 0f, 0.6f, "rounds_05_vesper_from_centre_north");
                yield return GameShot(new Vector3(0, 0, 6.5f), 180f, 0.6f, "rounds_05_vesper_from_centre_south");
            }
        }

        // ------------------------------------------------------------------ 5. colour (beside Cold Harrow: run again with -battlescene Battle_ColdHarrow -terraceproof colour)

        IEnumerator Colour(string scene)
        {
            var p = h.transform.position;
            if (rig) { rig.SetZoom(0.35f, true); rig.yaw = 20f; rig.highYaw = 20f; rig.SnapBehindTarget(); }
            yield return new WaitForSecondsRealtime(1f);
            if (rig) rig.yaw = 20f;
            yield return Frames(4);
            Shot($"05_colour_{scene}");
            yield return Frames(3);
            Note($"colour shot: 05_colour_{scene} (zoom 0.35, facing north-north-east from the hero start)");
        }
    }
}
