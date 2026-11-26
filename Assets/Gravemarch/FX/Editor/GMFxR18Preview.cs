using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravemarch.Core;
using Gravemarch.FX;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Gravemarch.FXEditor
{
    /// Round 18 shots (spawn tells, aim lines, shrine) in a Pale Court scene (Vesper Abbey) and a Cinder Host scene
    /// (Cinderwick), from the war-table camera (pitch 50, FOV 40, 19 m) with a crowd, plus close views. Opens each battle
    /// scene (never saved), stands posed enemies (baked), plays the prefabs exactly as Core will (and drives the aim line
    /// and the shrine fill through GMFxDrive), simulating the particles in 1/120 s steps.
    /// Writes docs/shots/round18/vfx/<faction>_<shot>/f_0000.png (30 fps) and still_<label>.png, stats.txt and perf.txt.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxR18Preview.All     (build these prefabs, then every shot)
    ///      Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxR18Preview.Shots   (shots only)
    /// GMFX_ONLY (e.g. "pale_spawn" or "shrine") renders a subset.
    public static class GMFxR18Preview
    {
        const int W = 1280, H = 720, Fps = 30, Sub = 4;
        static string OutRoot => Path.GetFullPath("docs/shots/round18/vfx");

        public static void All() { GMFxSpawn.BuildOnly(); Shots(); }

        public static void Shots()
        {
            string only = Environment.GetEnvironmentVariable("GMFX_ONLY") ?? "";
            Directory.CreateDirectory(OutRoot);
            var stats = new StringBuilder();
            foreach (var (scene, pale) in new[] { ("Battle_VesperAbbey", true), ("Battle_Cinderwick", false) })
            {
                string tag = pale ? "pale" : "cinder";
                var shots = new List<string> { "spawn_high", "spawn_close", "edge", "aim_high", "aim_close", "shrine", "ranks_high", "ranks_close", "warden_high", "warden_close", "trim_captain", "trim_elite", "trim_warden", "trim_champion" };
                if (pale) shots.AddRange(new[] { "shrine_fade", "shrine_before" });
                var todo = shots.Where(s => only.Length == 0 || only.Split(',').Any(o => (tag + "_" + s).IndexOf(o.Trim(), StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
                if (todo.Count == 0) continue;
                OpenScene(scene);
                foreach (var s in todo) Shot(tag, pale, s, stats);
            }
            File.WriteAllText(Path.Combine(OutRoot, only.Length > 0 ? "stats_partial.txt" : "stats.txt"), stats.ToString());
            Perf();
            Debug.Log("[GMFxR18Preview] done -> " + OutRoot);
        }

        // ------------------------------------------------------------------ scene and stage

        static Vector3 origin, fwd, right;
        static Transform stage;
        static float now;
        class Foe { public GameObject root; public Vector3 pos; }
        class Inst { public GameObject go; public ParticleSystem[] ps; public float kill; public string key; public bool moving; public Vector3 to; public float speed; }
        static readonly List<Inst> live = new();
        static readonly List<(float t, Action a)> events = new();
        static readonly List<Action> updates = new();
        static readonly Dictionary<string, int[]> counters = new();   // key -> systems, peak particles in one instance, peak instances

        static void OpenScene(string scene)
        {
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/" + scene + ".unity", OpenSceneMode.Single);
            Physics.SyncTransforms();
            var markers = Object.FindAnyObjectByType<BattleMarkers>();
            fwd = markers && markers.heroStart ? markers.heroStart.forward : Vector3.forward; fwd.y = 0; fwd.Normalize();
            right = Vector3.Cross(Vector3.up, fwd);
            Vector3 c = markers ? markers.centre : Vector3.zero;
            origin = Ground(c);   // the field centre; each shot places the hero on open paving away from the scene's green spirit pools
        }

        static Vector3 Ground(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var hit, 80f, ~((1 << 2) | (1 << 8) | (1 << 9)), QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
            return p;
        }
        static Vector3 At(float x, float z) => Ground(origin + right * x + fwd * z);
        static Vector3 Polar(Vector3 c, float deg, float r) => Ground(c + (Quaternion.Euler(0, deg, 0) * fwd) * r);

        static void Bake(GameObject root)
        {
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr.enabled) continue;
                bool wep = false; for (var t = smr.transform; t; t = t.parent) if (t.name == "GM_Weapon") { wep = true; break; }
                var go = new GameObject((wep ? "bakedW_" : "baked_") + smr.name);
                var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = new Mesh();
                go.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
                smr.BakeMesh(mf.sharedMesh, true);
                go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                go.transform.SetParent(root.transform, true);
                smr.enabled = false;
            }
        }

        /// Eye point from the head bone (metres at scale 1) per round-18 special body, found with GMFX_EYETEST=1. Default 0.09 / 0.09.
        public static void EyeOffset(string body, out float up, out float fwd)
        {
            up = 0.09f; fwd = 0.14f;
            switch (body)
            {
                case "BoneCaptain": up = 0.06f; fwd = 0.17f; break;      // blindfolded skull: the glints sit on the cloth
                case "NecromancerStaff": case "Necromancer": up = 0.09f; fwd = 0.16f; break;
                case "PaleWarden": up = 0.14f; fwd = 0.19f; break;       // in the closed helm's visor slit
                case "PaleChampion": up = 0.14f; fwd = 0.17f; break;
                case "EmberCaptain": up = 0.03f; fwd = 0.18f; break;   // the body already has glowing eyes: glints optional
                case "AshWitch": up = 0.07f; fwd = 0.20f; break;
                case "CinderWarden": up = 0.09f; fwd = 0.11f; break;
                case "CinderTyrant": up = 0.02f; fwd = 0.24f; break;
                default: break;
            }
        }

        static bool HasAncestor(Transform t, string name) { for (; t; t = t.parent) if (t.name == name) return true; return false; }

        static void Pose(Animator a, AnimationClip clip, float phase)
        {
            if (!a || !clip) return;
            a.Rebind();   // some Synty humanoids stay in their T-pose without it
            var g = PlayableGraph.Create("pose"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
            p.SetTime(clip.length * phase); g.Evaluate(0); g.Destroy();
        }

        static Foe AddFoe(Library.Model m, Vector3 pos, Vector3 face, AnimationClip clip, float phase, float scaleMul = 1f, bool bake = true)
        {
            var f = new Foe { pos = pos };
            f.root = (GameObject)Object.Instantiate(m.prefab, stage);
            f.root.transform.position = pos;
            f.root.transform.localScale = Vector3.one * (1.9f / Mathf.Max(1.6f, m.height)) * scaleMul;
            face.y = 0; if (face.sqrMagnitude < 1e-4f) face = fwd;
            f.root.transform.rotation = Quaternion.LookRotation(face.normalized) * Quaternion.Euler(0, m.yawFix, 0);
            Pose(f.root.GetComponentInChildren<Animator>(), clip, phase);
            if (bake) Bake(f.root);   // bake=false: the skinned meshes render live (the bake drops the root scale on some Synty bodies)
            return f;
        }

        static void Hero(Vector3 hp)
        {
            var holder = new GameObject("hero"); holder.transform.SetParent(stage, false);
            holder.transform.SetPositionAndRotation(hp, Quaternion.LookRotation(fwd));
            var body = HeroBody.Create(holder.transform, new HeroLook(), 8, true);
            Pose(body.animator, Library.AnimClip("k_idle") ?? Library.AnimClip("h_idle"), 0.3f);
            Bake(body.gameObject);
        }

        static Inst Spawn(string key, Vector3 pos, Quaternion rot, float life, float scale = 1f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GMFxKit.Root}Sigil/FX_Sigil_{key}.prefab");
            if (!prefab) { Debug.LogError("[GMFxR18Preview] MISSING prefab " + key); return null; }
            var go = (GameObject)Object.Instantiate(prefab, stage);
            go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale = Vector3.one * scale;
            var i = new Inst { go = go, ps = go.GetComponentsInChildren<ParticleSystem>(true), kill = now + life, key = key };
            foreach (var p in i.ps) p.Simulate(0f, false, true, false);
            if (!counters.ContainsKey(key)) counters[key] = new[] { i.ps.Length, 0, 0 };
            live.Add(i);
            return i;
        }

        static void At(float t, Action a) => events.Add((t, a));

        static void Step(float dt)
        {
            now += dt;
            for (int i = 0; i < events.Count; i++) if (events[i].t <= now) { var e = events[i]; events.RemoveAt(i); i--; e.a(); }
            foreach (var u in updates) u();
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var l = live[i];
                if (l.moving)
                {
                    Vector3 d = l.to - l.go.transform.position; float s = l.speed * dt;
                    if (d.magnitude <= s) { l.kill = now; } else l.go.transform.position += d.normalized * s;
                }
                if (now >= l.kill || !l.go) { if (l.go) Object.DestroyImmediate(l.go); live.RemoveAt(i); continue; }
                foreach (var p in l.ps) p.Simulate(dt, false, false, false);
            }
            foreach (var grp in live.Where(l => l.ps.Length > 0).GroupBy(l => l.key))
                if (counters.TryGetValue(grp.Key, out var c)) { c[1] = Mathf.Max(c[1], grp.Max(l => l.ps.Sum(p => p.particleCount))); c[2] = Mathf.Max(c[2], grp.Count()); }
        }

        // ------------------------------------------------------------------ cameras

        static Camera MakeCam(Vector3 look, Quaternion rot, float dist, float fov)
        {
            var camGo = new GameObject("cam"); camGo.transform.SetParent(stage, false);
            var cam = camGo.AddComponent<Camera>();
            camGo.transform.SetPositionAndRotation(look - rot * Vector3.forward * dist, rot);
            cam.fieldOfView = fov; cam.nearClipPlane = 0.2f; cam.farClipPlane = 400f; cam.allowHDR = true;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.requiresDepthTexture = true;
            return cam;
        }
        /// CameraRig.HighPose as in the round-17 shots: pitch 50, FOV 40, 19 m (16 easing to 22 in a crowd).
        static Camera High(Vector3 hp, float dist = 19f, Vector3 shift = default)
            => MakeCam(hp + Vector3.up - fwd * 1.2f + shift, Quaternion.LookRotation(fwd) * Quaternion.Euler(50, 0, 0), dist, 40f);

        // ------------------------------------------------------------------ one shot

        static void Shot(string tag, bool pale, string shot, StringBuilder stats)
        {
            now = 0; live.Clear(); events.Clear(); updates.Clear(); counters.Clear();
            var sg = new GameObject("[R18Stage]"); stage = sg.transform;
            var lib = Library.I;
            Library.Model Model(string key) => lib.models.FirstOrDefault(m => m.key == key);
            var horde = pale
                ? lib.models.Where(m => (m.key.StartsWith("SkeletonSpecies_") || m.key.StartsWith("FantasySkeletons_")) && m.key != "FantasySkeletons_02").ToList()
                : lib.models.Where(m => m.key.StartsWith("CH_Thrall")).ToList();
            if (horde.Count == 0) horde = lib.models.ToList();
            var archer = pale ? (Model("SkeletonArcher") ?? Model("Wraith")) : Model("CH_Witch");
            var walk = Library.AnimClip("e_walk");
            var drawClip = pale && archer != null && archer.key == "SkeletonArcher" ? Library.AnimClip("b_draw") : Library.AnimClip("e_cast");
            var rnd = new System.Random(18);
            float R() => (float)rnd.NextDouble();
            int hi = 0;
            Library.Model Next() => horde[hi++ % horde.Count];

            Vector3 hp = shot.StartsWith("shrine") ? At(3f, -7f) : At(0f, 3.5f);
            Vector3 Rel(float x, float z) => Ground(hp + right * x + fwd * z);
            Hero(hp);
            void Crowd(Vector3 c, int n, float rMin, float rMax, float arc = 360f, float arcFrom = -180f)
            {
                for (int i = 0; i < n; i++)
                {
                    var p = Polar(c, arcFrom + R() * arc, Mathf.Lerp(rMin, rMax, Mathf.Sqrt(R())));
                    AddFoe(Next(), p, hp - p, walk, R());
                }
            }

            Camera cam = null; int frames = 90;
            var stills = new List<(float t, string label)>();

            // a spawn as Core plays it: the tell at t0; Pale Court bodies rise from 1.8 m down between T - 0.1 and T + 0.5 (ease
            // out; the head breaks the ground in the burst); Cinder Host bodies appear in the flare and walk 1 m out of the rift
            void SpawnAt(Vector3 p, Vector3 dir, float t0, bool fast)
            {
                float T = fast ? 0.6f : 0.8f; string key = (pale ? "spawn_grave" : "spawn_rift") + (fast ? "_fast" : "");
                dir.y = 0; dir.Normalize();
                var body = AddFoe(Next(), p, dir, walk, R()); body.root.SetActive(false);
                Quaternion rot = pale ? Quaternion.Euler(0, R() * 360f, 0) : Quaternion.LookRotation(dir);
                At(t0, () => Spawn(key, p, rot, T + 1.6f));
                if (pale)
                {
                    float a = t0 + T - 0.1f, b = t0 + T + 0.5f;
                    updates.Add(() => { if (now < a) return; body.root.SetActive(true); float k = Mathf.Clamp01((now - a) / (b - a)); k = 1f - Mathf.Pow(1f - k, 3f); body.root.transform.position = p + Vector3.up * (-1.8f * (1f - k)); });
                }
                else
                {
                    float a = t0 + T - 0.02f, b = a + 0.8f;
                    updates.Add(() => { if (now < a) return; body.root.SetActive(true); float k = Mathf.Clamp01((now - a) / (b - a)); body.root.transform.position = Ground(p + dir * (-0.3f + k)); });
                }
            }

            // an archer's draw: the line every frame through GMFxDrive.Aim, stopped at release; Pale Court looses an arrow
            void Draw(Foe a, float t0, float tell = 0.8f)
            {
                Vector3 face = (hp - a.pos); face.y = 0; face.Normalize();
                Vector3 bow = a.pos + Vector3.up * 1.45f + face * 0.35f, target = hp + Vector3.up * 1.1f;
                Inst line = null;
                At(t0, () => { line = Spawn(pale ? "archer_aim" : "archer_aim_cinder", bow, Quaternion.LookRotation(target - bow), tell + 0.05f); });
                updates.Add(() => { if (line != null && line.go && now <= t0 + tell) GMFxDrive.Aim(line.go, bow, target, (now - t0) / tell); });
                At(t0 + tell, () =>
                {
                    if (line != null) line.kill = now;
                    var ap = pale ? Library.Fx("arrow") : null;
                    if (!ap) return;
                    var go = (GameObject)Object.Instantiate(ap, stage); go.transform.SetPositionAndRotation(bow, Quaternion.LookRotation(target - bow));
                    live.Add(new Inst { go = go, ps = new ParticleSystem[0], kill = now + 3f, key = "arrow", moving = true, to = target, speed = 12f });
                });
            }

            switch (shot)
            {
                case "spawn_high":
                    {
                        Crowd(hp, 30, 2.4f, 9f);
                        cam = High(hp); frames = 105;
                        Vector2[] at = { new(-8f, 6f), new(-3.5f, 8f), new(4f, 7.5f), new(9f, 3f), new(-10f, -1.5f) }; float[] t0 = { 0.2f, 0.55f, 0.9f, 1.25f, 1.6f };
                        for (int i = 0; i < 5; i++) { var p = Rel(at[i].x, at[i].y); SpawnAt(p, hp - p, t0[i], i == 4); }
                        stills.Add((0.6f, "0.6s")); stills.Add((1.05f, "1.05s")); stills.Add((1.5f, "1.5s")); stills.Add((2.1f, "2.1s")); stills.Add((2.9f, "2.9s"));
                    }
                    break;
                case "spawn_close":
                    {
                        Vector3 p = pale ? Rel(-5.5f, 3f) : Rel(-6f, -1f);
                        Vector3 look = p - hp; look.y = 0; look.Normalize(); Vector3 side = Vector3.Cross(Vector3.up, look);
                        foreach (var o in new[] { new Vector2(-2.6f, 1.2f), new Vector2(-1.2f, 3.2f), new Vector2(1.6f, 2.4f), new Vector2(3.0f, 0.6f), new Vector2(0.4f, 4.6f) })
                        { var q = Ground(p + side * o.x + look * o.y); AddFoe(Next(), q, hp - q, walk, R()); }
                        SpawnAt(p, hp - p, 0.2f, false);
                        var rot = Quaternion.LookRotation(Quaternion.Euler(0, 10f, 0) * look) * Quaternion.Euler(38, 0, 0);
                        cam = MakeCam(p + Vector3.up * 0.8f, rot, 7.5f, 45f); frames = 75;
                        stills.Add((0.5f, "1_tell_0.3s")); stills.Add((0.85f, "2_tell_0.65s")); stills.Add((1.05f, "3_burst_0.85s")); stills.Add((1.35f, "4_rising_1.15s")); stills.Add((1.9f, "5_risen_1.7s"));
                    }
                    break;
                case "edge":
                    {
                        Crowd(hp, 16, 2.4f, 8f);
                        // the right-hand edge of the plaza: the line runs along fwd, +Z of the effect points into the field (-right)
                        Vector3 e = Ground(hp + right * 13f);
                        At(0.2f, () => Spawn(pale ? "spawn_edge_banner" : "spawn_edge_banner_cinder", e, Quaternion.LookRotation(-right), 4.2f));
                        for (int i = 0; i < 8; i++)
                        {
                            float along = (i - 3.5f) * 1.6f + (R() - 0.5f) * 0.5f, out_ = 15.5f + (i % 2) * 1.2f;
                            var start = Ground(hp + fwd * along + right * out_);
                            var f = AddFoe(Next(), start, -right, walk, R()); f.root.SetActive(false);
                            float ta = 0.8f + R() * 0.3f;
                            updates.Add(() => { if (now < ta) return; f.root.SetActive(true); f.root.transform.position = Ground(start - right * 1.5f * (now - ta)); });
                        }
                        cam = High(hp, 25f, right * 6.5f); frames = 120;
                        stills.Add((0.7f, "0.5s")); stills.Add((1.4f, "1.2s")); stills.Add((2.2f, "2.0s")); stills.Add((3.2f, "3.0s"));
                    }
                    break;
                case "aim_high":
                    {
                        Crowd(hp, 30, 2.4f, 9f);
                        float[] ang = { -80f, -50f, 45f, 75f }, dist = { 12f, 12.5f, 12f, 12.5f }, t0 = { 0.2f, 0.5f, 0.85f, 1.2f };
                        var archers = new List<Foe>();
                        for (int i = 0; i < 4; i++) { var p = Polar(hp, ang[i], dist[i]); archers.Add(AddFoe(archer, p, hp - p, drawClip, 0.55f, pale ? 1f : 0.85f)); }
                        Crowd(hp, 8, 9.5f, 14f, 120f, -60f);
                        for (int i = 0; i < 4; i++) { Draw(archers[i], t0[i]); Draw(archers[i], t0[i] + 1.7f); }
                        cam = High(hp); frames = 105;
                        stills.Add((0.6f, "0.6s")); stills.Add((0.95f, "0.95s")); stills.Add((1.4f, "1.4s")); stills.Add((1.95f, "1.95s")); stills.Add((2.6f, "2.6s"));
                    }
                    break;
                case "aim_close":
                    {
                        var p = Polar(hp, 55f, 11.5f);
                        var a = AddFoe(archer, p, hp - p, drawClip, 0.55f, pale ? 1f : 0.85f);
                        Crowd(hp, 14, 2f, 8f, 110f, -40f);
                        Draw(a, 0.3f);
                        Vector3 mid = (hp + p) * 0.5f + Vector3.up * 0.8f;
                        var rot = Quaternion.LookRotation(Quaternion.Euler(0, -25f, 0) * (p - hp).normalized) * Quaternion.Euler(30, 0, 0);
                        cam = MakeCam(mid, rot, 11f, 45f); frames = 45;
                        stills.Add((0.5f, "draw_0.25")); stills.Add((0.78f, "draw_0.6")); stills.Add((1.06f, "draw_0.95"));
                    }
                    break;
                case "ranks_high": case "ranks_close":
                    {
                        // stand-in bodies for the brief's new Warden / Pale champion (not built yet): Pale Wraith and Lord, Cinder Fiend and Tyrant
                        string[] keys = pale ? new[] { "FantasySkeletons_02", "Necromancer", "Wraith", "Lord" } : new[] { "CH_Captain", "CH_Witch", "CH_Fiend", "CH_Tyrant" };
                        string[] ring = { "rank_ring_captain", "rank_ring_elite", "rank_ring_warden", "rank_ring_champion" };
                        float[] sc = { 1.3f, 1.3f, 1.5f, 1.6f };
                        Crowd(hp, 26, 2.4f, 9.5f);
                        for (int i = 0; i < 4; i++)
                        {
                            var m = Model(keys[i]) ?? horde[0]; var q = Rel(-5.4f + i * 3.6f, -2f + (i % 2) * 1.0f);
                            AddFoe(m, q, hp - q, walk, R(), sc[i]);
                            int n = i; At(0.05f, () => Spawn(ring[n], q, Quaternion.identity, 3600f, sc[n]));
                        }
                        if (shot == "ranks_high") { cam = High(hp, 19f, -fwd * 3f); frames = 45; stills.Add((1.2f, "lineup_captain_elite_warden_champion")); }
                        else
                        {
                            // Pale looks back down the road (left to right: champion .. captain); Cinderwick's gate stands behind the line, so it looks toward it, steeper
                            var rot = Quaternion.LookRotation(pale ? -fwd : fwd) * Quaternion.Euler(pale ? 34f : 50f, 0, 0);
                            cam = MakeCam(Rel(0f, -2f) + Vector3.up * 0.8f, rot, pale ? 13f : 11f, 45f); frames = 45; stills.Add((1.2f, "lineup_close"));
                        }
                    }
                    break;
                case "warden_high": case "warden_close":
                    {
                        Vector3 p = Rel(0f, -5f), dir = hp - p; dir.y = 0; dir.Normalize();
                        Crowd(hp, 18, 2.4f, 6f, 200f, -100f);
                        var wm = Model(pale ? "Wraith" : "CH_Fiend") ?? horde[0];
                        var w = AddFoe(wm, p, dir, walk, 0.3f, 1.5f); w.root.SetActive(false);
                        string key = pale ? "warden_enter_pale" : "warden_enter_cinder";
                        At(0.2f, () => Spawn(key, p, pale ? Quaternion.Euler(0, 20f, 0) : Quaternion.LookRotation(dir), 3.6f));
                        if (pale)
                        {
                            float a = 1.1f, b = 1.9f;   // the tell ends at 0.2 + 1.0: up from 2.7 m below
                            updates.Add(() => { if (now < a) return; w.root.SetActive(true); float k = Mathf.Clamp01((now - a) / (b - a)); k = 1f - Mathf.Pow(1f - k, 3f); w.root.transform.position = p + Vector3.up * (-2.7f * (1f - k)); });
                        }
                        else
                        {
                            float a = 1.38f, b = a + 1.0f;   // flare at 0.2 + 1.2: steps 1.5 m out
                            updates.Add(() => { if (now < a) return; w.root.SetActive(true); float k = Mathf.Clamp01((now - a) / (b - a)); w.root.transform.position = Ground(p + dir * (-0.4f + 1.5f * k)); });
                        }
                        At(pale ? 1.9f : 2.4f, () => Spawn("rank_ring_warden", w.root.transform.position, Quaternion.identity, 3600f, 1.5f));
                        if (shot == "warden_high") cam = High(hp, 19f, -fwd * 4f);
                        else
                        {
                            var rot = Quaternion.LookRotation(-dir) * Quaternion.Euler(pale ? 32f : 46f, 0, 0);   // Cinderwick's gate stands right behind the hero
                            cam = MakeCam(p + Vector3.up * 1.0f, rot, pale ? 13f : 9.5f, 45f);
                        }
                        frames = 105;
                        stills.Add((0.6f, "1_tell_0.4s")); stills.Add((1.0f, "2_tell_0.8s")); stills.Add((pale ? 1.25f : 1.45f, "3_burst")); stills.Add((pale ? 1.6f : 1.9f, "4_coming"));
                        stills.Add((2.6f, "5_out")); stills.Add((3.4f, "6_after"));
                    }
                    break;
                case "trim_captain": case "trim_elite": case "trim_warden": case "trim_champion":
                    {
                        // one special close up with its ring, eye glints and weapon-edge trim (Core's round-18 bodies)
                        string rank = shot.Substring(5);
                        int ri = Array.IndexOf(new[] { "captain", "elite", "warden", "champion" }, rank);
                        string[] keys = pale ? new[] { "BoneCaptain", "NecromancerStaff", "PaleWarden", "PaleChampion" } : new[] { "EmberCaptain", "AshWitch", "CinderWarden", "CinderTyrant" };
                        float[] sc = { 1.3f, 1.3f, 1.5f, 1.6f };
                        var m = Model(keys[ri]) ?? Model(pale ? "Necromancer" : "CH_Witch") ?? horde[0];
                        Vector3 q = Rel(0f, -4f), face = hp - q; face.y = 0; face.Normalize();
                        var f = AddFoe(m, q, face, Library.AnimClip("e_idle") ?? walk, 0.3f, sc[ri], false);
                        float bodyScale = f.root.transform.lossyScale.x;
                        var trim = AssetDatabase.LoadAssetAtPath<Material>($"{GMFxKit.Root}Materials/Trim_Weapon_{rank}.mat");
                        var weapon = f.root.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && (r.name.StartsWith("bakedW_") || HasAncestor(r.transform, "GM_Weapon"))).ToArray();
                        foreach (var r in weapon) { var mats = r.sharedMaterials.ToList(); mats.Add(trim); r.sharedMaterials = mats.ToArray(); }
                        var an = f.root.GetComponentInChildren<Animator>(true);
                        var head = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
                        At(0.02f, () => Spawn("rank_ring_" + rank, q, Quaternion.identity, 3600f, sc[ri]));
                        var eyeTest = Environment.GetEnvironmentVariable("GMFX_EYETEST") == "1";
                        EyeOffset(keys[ri], out float eyeUp, out float eyeFwd);
                        if (eyeTest)   // calibration: pairs at three heights (0.06 / 0.14 / 0.22 m) and two depths (0.10 / 0.16 m)
                            foreach (float up in new[] { 0.06f, 0.14f, 0.22f }) foreach (float fw in new[] { 0.10f, 0.16f })
                                { float u0 = up, f0 = fw; At(0.02f, () => { var e2 = Spawn(fw > 0.12f ? "trim_eyes_cinder" : "trim_eyes_pale", q, Quaternion.identity, 3600f); if (e2 != null) GMFxDrive.Eyes(e2.go, head, face, bodyScale, u0, f0); }); }
                        else At(0.02f, () => { var eyes = Spawn(pale ? "trim_eyes_pale" : "trim_eyes_cinder", q, Quaternion.identity, 3600f); if (eyes != null) GMFxDrive.Eyes(eyes.go, head, face, bodyScale, eyeUp, eyeFwd); });
                        float hgt = (head ? head.position.y : q.y + 1.8f * bodyScale) - q.y;
                        var rot = Quaternion.LookRotation(-(Quaternion.Euler(0, 28f, 0) * face)) * Quaternion.Euler(14, 0, 0);
                        cam = MakeCam(q + Vector3.up * hgt * 0.72f, rot, Mathf.Max(3.2f, hgt * 1.9f), 40f); frames = 15;
                        stills.Add((0.45f, "close"));
                        stats.AppendLine($"{tag}_{shot}: body {m.key}, scale {bodyScale:0.00}, {weapon.Length} weapon renderers ({string.Join(",", weapon.Select(r => r.name))}), head bone {(head ? head.name : "none")}");
                    }
                    break;
                case "shrine": case "shrine_fade": case "shrine_before":
                    {
                        Vector3 c = At(0f, 1.5f);
                        Crowd(c, 26, 1.5f, 11f);
                        Crowd(hp, 6, 2f, 4f, 120f, 120f);
                        cam = High(hp, 21f, fwd * 5f);
                        Inst sh = null; var rot = Quaternion.LookRotation(fwd);
                        if (shot == "shrine")
                        {
                            frames = 150;
                            At(0.2f, () => sh = Spawn("shrine_circle", c, rot, 47f));
                            updates.Add(() => { if (sh != null && sh.go && now < 3.6f) GMFxDrive.ShrineFill(sh.go, Mathf.Floor(Mathf.Clamp01((now - 1.0f) / 2.4f) * 25f) / 25f); });
                            At(3.6f, () => { if (sh != null) sh.kill = now; Spawn("shrine_circle_end", c, rot, 1.5f); });
                            stills.Add((0.45f, "1_opening")); stills.Add((1.0f, "2_open_0of25")); stills.Add((1.6f, "3_6of25")); stills.Add((2.2f, "4_12of25")); stills.Add((2.8f, "5_18of25"));
                            stills.Add((3.5f, "6_25of25")); stills.Add((3.8f, "7_taken")); stills.Add((4.3f, "8_taken_late"));
                        }
                        else if (shot == "shrine_fade")
                        {
                            frames = 90;
                            At(0.2f, () => sh = Spawn("shrine_circle", c, rot, 47f));
                            updates.Add(() => { if (sh != null && sh.go && now < 2.0f) GMFxDrive.ShrineFill(sh.go, Mathf.Floor(Mathf.Clamp01((now - 0.8f) / 1.0f) * 10f) / 25f); });
                            At(2.0f, () => { if (sh != null) sh.kill = now; Spawn("shrine_circle_fade", c, rot, 1.2f); });
                            stills.Add((1.9f, "1_10of25")); stills.Add((2.2f, "2_fading")); stills.Add((2.6f, "3_faded"));
                        }
                        else
                        {
                            // what the game shows today: Core plays duel_ring at ShrineRadius / 14, but FxPool plays every Sigil key not in
                            // its KeepScale list at scale 1, so the stand-in is the full 14 m duel ring
                            frames = 45;
                            At(0.2f, () => Spawn("duel_ring", c + Vector3.up * 0.03f, Quaternion.identity, 47f));
                            stills.Add((1.2f, "duel_ring_stand_in"));
                        }
                    }
                    break;
            }

            // ---------------------------------------------------------- render
            string folder = Path.Combine(OutRoot, tag + "_" + shot);
            if (Directory.Exists(folder)) foreach (var f in Directory.GetFiles(folder, "*.png")) File.Delete(f);
            Directory.CreateDirectory(folder);
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            for (int fr = 0; fr < frames; fr++)
            {
                for (int s = 0; s < Sub; s++) Step(1f / (Fps * Sub));
                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(folder, $"f_{fr:0000}.png"), tex.EncodeToPNG());
            }
            foreach (var (t, label) in stills)   // frame k shows time (k + 1) / Fps
            {
                int k = Mathf.Clamp(Mathf.RoundToInt(t * Fps) - 1, 0, frames - 1);
                File.Copy(Path.Combine(folder, $"f_{k:0000}.png"), Path.Combine(folder, $"still_{label}.png"), true);
            }
            stats.AppendLine($"{tag}_{shot}:");
            foreach (var kv in counters) stats.AppendLine($"  {kv.Key}: {kv.Value[0]} particle systems, peak {kv.Value[1]} particles in one instance, {kv.Value[2]} instances alive at most");
            cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            Object.DestroyImmediate(sg);
            Debug.Log($"[GMFxR18Preview] {tag}_{shot} done");
        }

        /// Top-down views of the two scenes round the field centre with axis markers (red = +right every 5 m, blue = +fwd
        /// every 5 m, white = centre), to pick open ground for the shots. docs/shots/round18/vfx/overview_<scene>.png
        public static void Overview()
        {
            Directory.CreateDirectory(OutRoot);
            foreach (var scene in new[] { "Battle_VesperAbbey", "Battle_Cinderwick" })
            {
                OpenScene(scene);
                var markers = Object.FindAnyObjectByType<BattleMarkers>();
                Vector3 c = Ground(markers ? markers.centre : Vector3.zero);
                var sg = new GameObject("[R18Stage]"); stage = sg.transform;
                void Ball(Vector3 p, Color col, float s)
                {
                    var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); b.transform.SetParent(stage, false); b.transform.position = Ground(p) + Vector3.up * 0.5f; b.transform.localScale = Vector3.one * s;
                    var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.color = col; b.GetComponent<Renderer>().sharedMaterial = m;
                }
                Ball(c, Color.white, 1.6f);
                for (int i = -6; i <= 6; i++) { if (i == 0) continue; Ball(c + right * i * 5f, Color.red, i % 2 == 0 ? 1.2f : 0.7f); Ball(c + fwd * i * 5f, Color.blue, i % 2 == 0 ? 1.2f : 0.7f); }
                if (markers && markers.heroStart) Ball(markers.heroStart.position, Color.yellow, 1.6f);
                var cam = MakeCam(c, Quaternion.LookRotation(Vector3.down, fwd), 60f, 60f);
                var rt = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
                cam.Render();
                var tex = new Texture2D(1024, 1024, TextureFormat.RGB24, false);
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(OutRoot, "overview_" + scene.Replace("Battle_", "") + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(sg);
            }
        }

        // ------------------------------------------------------------------ perf

        /// Per prefab: particle systems (draw calls at most), the most particles it can hold, materials and mesh triangles.
        public static void Perf()
        {
            var sb = new StringBuilder();
            string[] keys = { "spawn_grave", "spawn_grave_fast", "spawn_rift", "spawn_rift_fast", "spawn_edge_banner", "spawn_edge_banner_cinder",
                "archer_aim", "archer_aim_cinder", "shrine_circle", "shrine_circle_end", "shrine_circle_fade",
                "rank_ring_captain", "rank_ring_elite", "rank_ring_warden", "rank_ring_champion", "warden_enter_pale", "warden_enter_cinder" };
            var allMats = new HashSet<string>();
            foreach (var key in keys)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{GMFxKit.Root}Sigil/FX_Sigil_{key}.prefab");
                if (!pf) { sb.AppendLine(key + ": MISSING"); continue; }
                var ps = pf.GetComponentsInChildren<ParticleSystem>(true);
                int maxP = 0, tris = 0; var mats = new HashSet<string>();
                foreach (var p in ps)
                {
                    var m = p.main; int cap = m.maxParticles;
                    var e = p.emission; int byBurst = 0; for (int i = 0; i < e.burstCount; i++) byBurst += (int)e.GetBurst(i).maxCount;
                    int byRate = Mathf.CeilToInt(e.rateOverTime.constantMax * Mathf.Min(m.duration, m.startLifetime.constantMax + (m.loop ? 0 : m.duration)));
                    int n = Mathf.Min(cap, byBurst + byRate); maxP += n;
                    var r = p.GetComponent<ParticleSystemRenderer>();
                    if (r.sharedMaterial) mats.Add(r.sharedMaterial.name);
                    if (r.renderMode == ParticleSystemRenderMode.Mesh) { var ms = new Mesh[r.meshCount]; r.GetMeshes(ms); int t = ms.Where(x => x).Select(x => (int)(x.GetIndexCount(0) / 3)).DefaultIfEmpty(0).Max(); tris += t * n; }
                }
                foreach (var lr in pf.GetComponentsInChildren<LineRenderer>(true)) if (lr.sharedMaterial) mats.Add(lr.sharedMaterial.name);
                foreach (var m in mats) allMats.Add(m);
                int lines = pf.GetComponentsInChildren<LineRenderer>(true).Length;
                sb.AppendLine($"{key}: {ps.Length} particle systems{(lines > 0 ? $", {lines} line renderer" : "")}, at most {maxP} particles, {tris} mesh triangles, materials: {string.Join(", ", mats)}");
            }
            sb.AppendLine($"distinct materials across these prefabs: {allMats.Count}");
            File.WriteAllText(Path.Combine(OutRoot, "perf.txt"), sb.ToString());
            Debug.Log("[GMFxR18Preview] perf\n" + sb);
        }
    }
}
