using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Gravemarch.FXEditor
{
    /// Batch-mode preview clips of the spell-effect directions. Opens Battle_ColdHarrow (never saved), stands the hero
    /// and some skeletons at the hero start, frames them like the battle camera (CameraRig: 6.4 m behind, pitch 14,
    /// FOV 62 with a crowd) and plays each spell's moments while simulating the particles step by step.
    /// Writes 30 fps PNG sequences to docs/shots/fx_directions/<direction>_<spell>/f_0000.png and stats.txt.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxPreview.All          (build the prefabs, then all clips)
    ///      Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxPreview.ClipsOnly    (clips from the prefabs as they are)
    /// Set the environment variable GMFX_ONLY (e.g. "Hewn" or "lance" or "Sigil_aegis") to render a subset.
    public static class GMFxPreview
    {
        const int W = 1280, H = 720, Fps = 30, Frames = 90, Sub = 4;
        static string outFolder = "fx_directions";
        static string Out => Path.GetFullPath("docs/shots/" + outFolder);
        static readonly string[] Spells = { "lance", "witchmark", "gravecircle", "aegis", "frozen" };

        public static void All() { GMFxBuild.Build(); ClipsOnly(); }

        /// The chosen direction (Sigil), every spell: docs/shots/fx_sigil/<name>/.
        public static readonly string[] SigilSpells = { "lance", "witchmark", "gravecircle", "aegis", "hoarfrost", "marrowshards", "bulwark", "nova_frost", "burst", "grave_spikes", "frozen_strengths", "curse_mark_crowd", "crack", "fissure", "spark", "dash",
            "lord/horde_recede", "lord/duel_ring", "lord/lord_bone", "lord/lord_spikes", "lord/lord_spikes_duel", "lord/lord_sigil_drop", "lord/lord_sigil_drop_duel" };
        public static void SigilSet() { GMFxBuild.Build(); Run("fx_sigil", new[] { "Sigil" }, SigilSpells, false); }
        public static void SigilClipsOnly() { Run("fx_sigil", new[] { "Sigil" }, SigilSpells, false); }

        public static void ClipsOnly() { Run("fx_directions", GMFxBuild.Dirs, Spells, true); }

        /// Round 15: every ability's rank tiers side by side from the high camera, the old and new Red Harvest, the sword thrust.
        public static readonly string[] R15 = { "r_lance", "r_hoarfrost", "r_witchmark", "r_gravecircle", "r_harvest", "r_harvest_old", "r_aegis", "r_bulwark", "r_spikes", "r_shards", "r_cleave", "r_thrust" };
        public static void Round15() { GMFxBuild.Build(); Run("fx_r15", new[] { "Sigil" }, R15, false); }
        public static void Round15ClipsOnly() { Run("fx_r15", new[] { "Sigil" }, R15, false); }

        /// Round 17: Grave Spikes as solid bone (owner note 3). The same shots before and after the rebuild, in a dark and a
        /// bright province, from the high war-table camera (pitch 50, FOV 40, 19 m with a crowd) plus one close shot.
        /// Writes docs/shots/round17/spikes/<before|after>/<shot>_<scene>/f_0000.png and still_<t>s.png.
        public static readonly string[] R17 = { "s17_line", "s17_tiers", "s17_close", "s17_crown", "s17_lord" };
        public static readonly string[] R17Scenes = { "Battle_ColdHarrow", "Battle_VesperAbbey" };   // dark (night grass), bright (lit paving)
        public static void Round17Before() { Run17("before"); }
        public static void Round17() { GMFxBuild.Build(); Run17("after"); }
        public static void Round17ClipsOnly() { Run17("after"); }
        static void Run17(string sub)
        {
            string onlyScene = Environment.GetEnvironmentVariable("GMFX_SCENE") ?? "";
            foreach (var sc in R17Scenes)
            {
                if (onlyScene.Length > 0 && sc.IndexOf(onlyScene, StringComparison.OrdinalIgnoreCase) < 0) continue;
                sceneName = sc; sceneTag = "_" + sc.Replace("Battle_", "");
                Run("round17/spikes/" + sub, new[] { "Sigil" }, R17, false);
            }
            sceneName = "Battle_ColdHarrow"; sceneTag = "";
        }
        static string sceneName = "Battle_ColdHarrow", sceneTag = "";

        static void Run(string folder, string[] dirs, string[] spells, bool prefixDir)
        {
            outFolder = folder; namePrefix = prefixDir;
            string only = Environment.GetEnvironmentVariable("GMFX_ONLY") ?? "";
            Directory.CreateDirectory(Out);
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/" + sceneName + ".unity", OpenSceneMode.Single);
            Physics.SyncTransforms();
            var markers = Object.FindAnyObjectByType<BattleMarkers>();
            origin = markers && markers.heroStart ? markers.heroStart.position : Vector3.zero;
            fwd = markers && markers.heroStart ? markers.heroStart.forward : Vector3.forward; fwd.y = 0; fwd.Normalize();
            right = Vector3.Cross(Vector3.up, fwd);
            baseOrigin = origin; fieldCentre = markers ? markers.centre : origin;
            var stats = new StringBuilder();
            foreach (var dir in dirs)
                foreach (var spell in spells)
                {
                    string id = dir + "_" + spell;
                    if (only.Length > 0 && !only.Split(',').Any(o => id.IndexOf(o.Trim(), StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                    Clip(dir, spell, stats);
                }
            File.WriteAllText(Path.Combine(Out, (only.Length > 0 ? "stats_partial" : "stats") + sceneTag + ".txt"), stats.ToString());
            Debug.Log("[GMFxPreview] done -> " + Out);
        }

        // ------------------------------------------------------------------ stage

        static Vector3 origin, fwd, right, baseOrigin, fieldCentre;
        static Transform stage;
        static readonly Dictionary<SkinnedMeshRenderer, MeshFilter> proxies = new();

        class Foe { public GameObject go; public Vector3 pos; public List<MeshRenderer> baked = new(); public float frozenAt = -1; public Material frost; }
        class Inst { public GameObject go; public ParticleSystem[] ps; public float kill = 1e9f; public bool moving; public Vector3 to; public float speed; public Action arrive; public string key; }
        class Ev { public float t; public Action act; }

        static readonly List<Inst> live = new();
        static readonly List<Ev> events = new();
        static readonly Dictionary<string, int[]> counters = new();   // key -> { systems, peak particles }
        static string dirName; static float now; static bool namePrefix = true;

        static Vector3 At(float x, float z) => Ground(origin + right * x + fwd * z);

        static Vector3 Ground(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var hit, 80f, ~((1 << 2) | (1 << 8) | (1 << 9)), QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
            return p;
        }

        static void Bake(GameObject root, List<MeshRenderer> into = null)
        {
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr.enabled && !proxies.ContainsKey(smr)) continue;
                if (!proxies.TryGetValue(smr, out var mf) || !mf)
                {
                    var go = new GameObject("baked_" + smr.name); go.transform.SetParent(stage, false);
                    mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = new Mesh();
                    go.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
                    proxies[smr] = mf;
                    into?.Add(go.GetComponent<MeshRenderer>());
                }
                smr.BakeMesh(mf.sharedMesh, true);
                mf.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                mf.transform.localScale = Vector3.one;
                smr.enabled = false;
            }
        }

        static Foe AddFoe(Library.Model m, float x, float z, AnimationClip clip, float phase, bool natural = false)
        {
            var f = new Foe { pos = At(x, z) };
            f.go = (GameObject)Object.Instantiate(m.prefab, stage);
            f.go.transform.position = f.pos;
            if (!natural) f.go.transform.localScale = Vector3.one * (1.9f / Mathf.Max(1.6f, m.height));
            Vector3 look = origin - f.pos; look.y = 0;
            f.go.transform.rotation = Quaternion.LookRotation(look.normalized) * Quaternion.Euler(0, m.yawFix, 0);
            var a = f.go.GetComponentInChildren<Animator>();
            if (a && clip)
            {
                var g = PlayableGraph.Create("foe"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
                p.SetTime(clip.length * phase); g.Evaluate(0); g.Destroy();
            }
            Bake(f.go, f.baked);
            return f;
        }

        // ------------------------------------------------------------------ effects

        static Inst Spawn(string key, Vector3 pos, Quaternion rot, float scale = 1f, float life = 1e9f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GMFxKit.Root}{dirName}/FX_{dirName}_{key}.prefab");
            if (!prefab) { Debug.LogError("[GMFxPreview] MISSING prefab " + dirName + " " + key); return null; }
            var go = (GameObject)Object.Instantiate(prefab, stage);
            go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale = Vector3.one * scale;
            var i = new Inst { go = go, ps = go.GetComponentsInChildren<ParticleSystem>(true), kill = now + life, key = key };
            foreach (var p in i.ps) p.Simulate(0f, false, true, false);
            if (!counters.ContainsKey(key)) counters[key] = new[] { i.ps.Length, 0 };
            live.Add(i);
            return i;
        }

        static void At(float t, Action a) => events.Add(new Ev { t = t, act = a });

        static void Step(float dt)
        {
            now += dt;
            for (int i = 0; i < events.Count; i++)
                if (events[i].t <= now) { var e = events[i]; events.RemoveAt(i); i--; e.act(); }
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var l = live[i];
                if (l.moving)
                {
                    Vector3 d = l.to - l.go.transform.position; float step = l.speed * dt;
                    if (d.magnitude <= step) { l.go.transform.position = l.to; l.moving = false; l.arrive?.Invoke(); }
                    else { l.go.transform.position += d.normalized * step; l.go.transform.rotation = Quaternion.LookRotation(d.normalized); }
                }
                if (now >= l.kill) { Object.DestroyImmediate(l.go); live.RemoveAt(i); continue; }
                foreach (var p in l.ps) p.Simulate(dt, false, false, false);
            }
            foreach (var grp in live.GroupBy(l => l.key))
            {
                int n = grp.Max(l => l.ps.Sum(p => p.particleCount));
                if (counters.TryGetValue(grp.Key, out var c)) c[1] = Mathf.Max(c[1], n);
            }
        }

        static void Kill(Inst i) { if (i != null) i.kill = now; }

        // ------------------------------------------------------------------ one clip

        static void Clip(string dir, string spell, StringBuilder stats)
        {
            bool rank = spell.StartsWith("r_") && spell != "r_thrust", lord = spell.StartsWith("lord/") || rank, duel = spell.EndsWith("_duel"); string act = rank ? spell : lord ? spell.Substring(5).Replace("_duel", "") : spell;
            bool s17 = spell.StartsWith("s17_");
            var stills = new List<(float t, string label)>();
            origin = lord || s17 ? fieldCentre + right * 6f - fwd * 2f : baseOrigin;   // the lord clips need open ground: the middle of the field
            dirName = dir; now = 0; live.Clear(); events.Clear(); counters.Clear(); proxies.Clear();
            var sg = new GameObject("[FxStage]"); stage = sg.transform;
            var lib = Library.I;
            var skeletons = lib.models.Where(m => m.key.IndexOf("Skeleton", StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            if (skeletons.Count == 0) skeletons = lib.models.ToList();
            var walk = Library.AnimClip("e_walk");

            // hero
            Vector3 hp = At(0, 0);
            var holder = new GameObject("hero"); holder.transform.SetParent(stage, false);
            holder.transform.SetPositionAndRotation(hp, Quaternion.LookRotation(fwd));
            var body = HeroBody.Create(holder.transform, new HeroLook(), 8, true);
            var idle = Library.AnimClip("k_idle") ?? Library.AnimClip("h_idle");
            string castKey = spell == "gravecircle" ? "k_c_call" : spell == "hoarfrost" ? "k_c_ground" : spell == "aegis" || spell == "bulwark" ? "k_c_ward" : "k_c_direct";
            var castEntry = Library.Clip(castKey); var cast = castEntry?.clip;
            float castHit = castEntry != null && castEntry.hit > 0 ? castEntry.hit : (cast ? cast.length * 0.35f : 0.3f);
            var graph = PlayableGraph.Create("hero"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "o", body.animator);
            var mixer = AnimationMixerPlayable.Create(graph, 2);
            var pIdle = AnimationClipPlayable.Create(graph, idle); var pCast = AnimationClipPlayable.Create(graph, cast ? cast : idle);
            graph.Connect(pIdle, 0, mixer, 0); graph.Connect(pCast, 0, mixer, 1); output.SetSourcePlayable(mixer);
            var castTimes = new List<float>();

            // enemies: (x, z) from the hero, z ahead
            var spots = new List<Vector2>();
            switch (spell)
            {
                case "lance": spots.AddRange(new[] { new Vector2(0.15f, 5.5f), new Vector2(-0.1f, 9f), new Vector2(0.1f, 12f), new Vector2(-2.4f, 7f), new Vector2(2.6f, 10f), new Vector2(-3.4f, 12.5f), new Vector2(3.6f, 6f) }); break;
                case "witchmark": spots.AddRange(new[] { new Vector2(-1.3f, 8.5f), new Vector2(1.7f, 5f), new Vector2(0.4f, 12f), new Vector2(-3.2f, 6f), new Vector2(3.4f, 9.5f), new Vector2(-2.2f, 12.5f) }); break;
                case "gravecircle": spots.AddRange(new[] { new Vector2(-1.8f, 2.6f), new Vector2(1.5f, 3.3f), new Vector2(0.1f, 4.0f), new Vector2(-3.3f, 0.6f), new Vector2(3.2f, 1.2f), new Vector2(-2.5f, 6.5f), new Vector2(2.8f, 7.5f), new Vector2(0.3f, 9f) }); break;
                case "nova_frost": spots.AddRange(new[] { new Vector2(0.15f, 5.5f), new Vector2(-0.1f, 9f), new Vector2(0.1f, 12f), new Vector2(-2.4f, 11f), new Vector2(2.6f, 12.5f), new Vector2(-1.4f, 14f), new Vector2(1.8f, 10f) }); break;
                case "hoarfrost": spots.AddRange(new[] { new Vector2(-1.5f, 6f), new Vector2(1.2f, 7.5f), new Vector2(0f, 8.6f), new Vector2(-2.6f, 8f), new Vector2(2.5f, 5.6f), new Vector2(0.3f, 5f), new Vector2(3.6f, 10f) }); break;
                case "marrowshards":
                    { float[] ang = { -24, -12, 0, 12, 24 }, dist = { 6f, 8f, 7f, 9f, 5f }; for (int i = 0; i < 5; i++) spots.Add(new Vector2(Mathf.Sin(ang[i] * Mathf.Deg2Rad) * dist[i], Mathf.Cos(ang[i] * Mathf.Deg2Rad) * dist[i])); spots.Add(new Vector2(-1f, 11f)); }
                    break;
                case "burst": spots.AddRange(new[] { new Vector2(-3.4f, 5.4f), new Vector2(-2.2f, 4.2f), new Vector2(0.5f, 6.8f), new Vector2(-0.6f, 5.6f), new Vector2(3.3f, 5.6f), new Vector2(2.4f, 4.3f) }); break;
                case "grave_spikes": spots.AddRange(new[] { new Vector2(0.3f, 3f), new Vector2(-0.5f, 5f), new Vector2(0.6f, 7f), new Vector2(-2.2f, 4.5f), new Vector2(2.4f, 6f) }); break;
                case "bulwark":
                case "aegis": spots.AddRange(new[] { new Vector2(-1.2f, 2.2f), new Vector2(1.3f, 2.5f), new Vector2(0.1f, 3.6f), new Vector2(-2.9f, 4.5f), new Vector2(2.8f, 5f), new Vector2(0.6f, 7f) }); break;
                case "curse_mark_crowd":
                    { var rnd = new System.Random(9); for (int i = 0; i < 24; i++) spots.Add(new Vector2(((i % 6) - 2.5f) * 1.15f + (float)rnd.NextDouble() * 0.5f, 2.2f + (i / 6) * 1.5f + (float)rnd.NextDouble() * 0.6f)); }
                    break;
                case "crack": case "fissure": case "dash": spots.AddRange(new[] { new Vector2(0.4f, 2.6f), new Vector2(-0.6f, 4.4f), new Vector2(0.7f, 6f), new Vector2(-0.3f, 9.2f), new Vector2(-2.4f, 5f), new Vector2(2.6f, 7f) }); break;
                case "spark": spots.AddRange(new[] { new Vector2(-1.1f, 1.6f), new Vector2(1.2f, 1.7f), new Vector2(0.1f, 2.2f), new Vector2(-2.6f, 3.5f), new Vector2(2.7f, 4f) }); break;
                case "lord/horde_recede": case "lord/lord_bone":
                    { var rnd = new System.Random(5); for (int i = 0; i < 40; i++) { float a = (float)rnd.NextDouble() * 6.283f, r = 1.8f + (float)rnd.NextDouble() * 8.5f; spots.Add(new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r)); } }
                    break;
                case "lord/duel_ring": case "lord/lord_spikes": case "lord/lord_spikes_duel": case "lord/lord_sigil_drop": case "lord/lord_sigil_drop_duel": spots.Add(new Vector2(0f, 6.5f)); break;
                case "r_aegis": spots.AddRange(new[] { new Vector2(-4f, 2f), new Vector2(0f, 2f), new Vector2(4f, 2f) }); break;
                case "r_bulwark": spots.AddRange(new[] { new Vector2(-2.5f, 2f), new Vector2(2.5f, 2f) }); break;
                case "r_harvest": case "r_harvest_old": spots.AddRange(new[] { new Vector2(-9f, 2f), new Vector2(0f, 2f), new Vector2(9.5f, 2f) }); break;
                case "frozen_strengths": spots.AddRange(new[] { new Vector2(-1.7f, 3.0f), new Vector2(0.1f, 3.2f), new Vector2(1.9f, 3.0f) }); break;
                case "s17_lord": spots.Add(new Vector2(0f, 7f)); break;
                case "s17_line": case "s17_close": case "s17_tiers": case "s17_crown":
                    { var rnd = new System.Random(17); int n = spell == "s17_tiers" ? 54 : 42; for (int i = 0; i < n; i++) { float a = (float)rnd.NextDouble() * 6.283f, r = 2.4f + (float)rnd.NextDouble() * 9.5f; spots.Add(new Vector2(Mathf.Sin(a) * r * (spell == "s17_tiers" ? 1.3f : 1f), Mathf.Cos(a) * r + 3f)); } }
                    break;
                default: spots.AddRange(new[] { new Vector2(-1.4f, 2.4f), new Vector2(0.5f, 3.3f), new Vector2(1.9f, 2.5f), new Vector2(-2.8f, 6.5f), new Vector2(3.4f, 7f) }); break;
            }
            var foes = new List<Foe>();
            var lordModel = lib.models.FirstOrDefault(m => m.key.IndexOf("Colossus", StringComparison.OrdinalIgnoreCase) >= 0) ?? lib.models.FirstOrDefault(m => m.key.IndexOf("Behemoth", StringComparison.OrdinalIgnoreCase) >= 0) ?? skeletons[0];
            bool oneLord = (lord || s17) && spots.Count == 1;
            for (int i = 0; i < spots.Count; i++) foes.Add(AddFoe(oneLord ? lordModel : skeletons[i % skeletons.Count], spots[i].x, spots[i].y, walk, (i * 0.37f) % 1f, oneLord));

            // camera: CameraRig.FollowPose with a crowd (distance 6.4, pitch 14, shoulder 0.35, FOV 62)
            var camGo = new GameObject("cam"); camGo.transform.SetParent(stage, false);
            var cam = camGo.AddComponent<Camera>();
            // third-person battle camera, or for the lord clips the high fixed camera (20 m, pitch 50, FOV 40) / a duel camera (14 m, pitch 40)
            var rot = Quaternion.LookRotation(fwd) * Quaternion.Euler(lord ? (duel ? 40f : 50f) : 14f, 0, 0);
            Vector3 pivot = lord ? hp + Vector3.up * 1f + (duel ? fwd * 2.5f : Vector3.zero) : hp + Vector3.up * 1.55f + right * 0.35f;
            camGo.transform.SetPositionAndRotation(pivot + rot * Vector3.back * (rank ? 27f : lord ? (duel ? 14f : 20f) : 6.4f), rot);   // rank sheets: pulled back to fit three tiers side by side
            cam.fieldOfView = lord ? 40f : 62f; cam.nearClipPlane = 0.2f; cam.farClipPlane = 400f; cam.allowHDR = true;
            if (s17 && spell != "s17_close")
            {
                // CameraRig.HighPose: pitch 50, FOV 40, 16 m easing to 22 m in a crowd (19 here); a lord duel is 13.5 m at pitch 44
                bool d17 = spell == "s17_lord";
                var hr = Quaternion.LookRotation(fwd) * Quaternion.Euler(d17 ? 44f : 50f, 0, 0);
                Vector3 look = d17 ? hp + Vector3.up + fwd * 2f + Vector3.ClampMagnitude((foes[0].pos - hp) * 0.3f, 3f) : hp + Vector3.up - fwd * 1.2f;
                camGo.transform.SetPositionAndRotation(look - hr * Vector3.forward * (d17 ? 13.5f : 19f), hr);
                cam.fieldOfView = 40f;
            }
            var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.requiresDepthTexture = true;   // ground sigils project through the depth texture
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;

            // ---------------------------------------------------------- the spell's moments
            Vector3 Chest(Foe f) => f.pos + Vector3.up * 1.05f;
            void CastAt(float t, Action onHit) { castTimes.Add(t); At(t + castHit, onHit); }
            Vector3 Hand() => body.leftHand ? body.leftHand.position + fwd * 0.12f : hp + Vector3.up * 1.3f + fwd * 0.5f;
            void Freeze(Foe f, string strength = "")
            {
                Spawn("frozen_snap", f.pos, Quaternion.identity);
                Spawn("frozen_crust", f.pos, Quaternion.identity);
                f.frozenAt = now;
                f.frost = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Material>($"{GMFxKit.Root}Materials/FrostSkin_{dir}{strength}.mat"));
                foreach (var r in f.baked) r.sharedMaterials = r.sharedMaterials.Concat(new[] { f.frost }).ToArray();
            }

            if (spell == "lance" || spell == "nova_frost")
            {
                bool nova = spell == "nova_frost";
                void Fire()
                {
                    Vector3 start = hp + Vector3.up * 1.25f + fwd * 0.8f;
                    Spawn("lance_cast", Hand(), Quaternion.LookRotation(fwd));
                    var m = Spawn("missile_frost", start, Quaternion.LookRotation(fwd));
                    int k = 0;
                    void Next()
                    {
                        if (k > 0) Spawn("frost_hit", Chest(foes[k - 1]), Quaternion.identity);
                        if (k >= 3) { if (nova) Spawn("nova_frost", m.go.transform.position, Quaternion.identity); Kill(m); return; }
                        Vector3 to = Chest(foes[k]); to.y = start.y; to = start + Vector3.Project(to - start, fwd);
                        m.to = to; m.speed = 28f; m.moving = true; m.arrive = Next; k++;
                    }
                    Next();
                }
                CastAt(0.12f, Fire);
                CastAt(1.6f, Fire);
            }
            else if (spell == "witchmark")
            {
                void Fire(Foe target)
                {
                    Vector3 start = hp + Vector3.up * 1.25f + fwd * 0.8f;
                    Spawn("hex_cast", Hand(), Quaternion.LookRotation(fwd));
                    var m = Spawn("missile_hex", start, Quaternion.LookRotation(Chest(target) - start), 0.9f);
                    m.to = Chest(target); m.speed = 20f; m.moving = true;
                    m.arrive = () => { Kill(m); Spawn("curse_hit", Chest(target), Quaternion.identity); Spawn("curse_mark", target.pos, Quaternion.identity); };
                }
                CastAt(0.12f, () => Fire(foes[0]));
                CastAt(1.45f, () => Fire(foes[1]));
            }
            else if (spell == "gravecircle")
            {
                CastAt(0.1f, () =>
                {
                    float s = 4.5f / 4f; float t0 = now;
                    if (!namePrefix) Spawn("hex_cast", Hand(), Quaternion.LookRotation(fwd));
                    var zone = Spawn("zone_hex", hp, Quaternion.identity, s);
                    for (int i = 0; i < 4; i++)
                    {
                        int n = i;
                        At(t0 + 0.15f + 0.5f * i, () =>
                        {
                            Spawn("zone_hex_tick", hp, Quaternion.identity, s);
                            if (n == 0) foreach (var f in foes.Where(f => (f.pos - hp).magnitude < 4.5f)) Spawn("curse_mark", f.pos, Quaternion.identity);
                        });
                    }
                    At(t0 + 1.95f, () => { Kill(zone); Spawn("zone_hex_end", hp, Quaternion.identity, s); });
                });
            }
            else if (spell == "aegis" || spell == "bulwark")
            {
                bool iron = spell == "bulwark";
                CastAt(0.1f, () =>
                {
                    float t0 = now;
                    if (!namePrefix) Spawn(iron ? "iron_cast" : "blood_cast", Hand(), Quaternion.identity);
                    var ward = Spawn(iron ? "ward_iron" : "ward_blood", hp, Quaternion.identity);
                    At(t0 + 1.9f, () => { Kill(ward); if (iron) Spawn("ward_iron_end", hp, Quaternion.identity); else Spawn("burst_blood", hp + Vector3.up * 0.8f, Quaternion.identity); });
                });
            }
            else if (spell == "hoarfrost")
            {
                CastAt(0.1f, () =>
                {
                    float t0 = now; Vector3 c = At(0f, 7f);
                    Spawn("frost_cast", Hand(), Quaternion.identity);
                    var zone = Spawn("zone_frost", c, Quaternion.identity);
                    var rnd = new System.Random(3);
                    for (int i = 0; i < 4; i++)
                        At(t0 + 0.15f + 0.5f * i, () =>
                        {
                            float a = (float)rnd.NextDouble() * 6.28f, r = (float)rnd.NextDouble() * 2.8f;
                            Spawn("zone_frost_tick", c, Quaternion.identity);
                            Spawn("frost_hit", Ground(c + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r)) + Vector3.up * 0.9f, Quaternion.identity);
                        });
                    At(t0 + 1.95f, () => { Kill(zone); Spawn("zone_frost_end", c, Quaternion.identity); });
                });
            }
            else if (spell == "marrowshards")
            {
                void Fan()
                {
                    Vector3 start = hp + Vector3.up * 1.25f + fwd * 0.8f;
                    Spawn("bone_cast", Hand(), Quaternion.identity);
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 d = Quaternion.Euler(0, Mathf.Lerp(-24f, 24f, i / 4f), 0) * fwd;
                        Foe hit = null; float best = 12f;
                        foreach (var f in foes)
                        {
                            Vector3 rel = Chest(f) - start; float along = Vector3.Dot(rel, d); rel.y = 0;
                            if (along > 0 && along < best && (rel - d * along).magnitude < 0.7f) { best = along; hit = f; }
                        }
                        var m = Spawn("missile_bone", start, Quaternion.LookRotation(d), 0.9f);
                        var target = hit; m.to = start + d * best; m.speed = 24f; m.moving = true;
                        m.arrive = () => { Kill(m); if (target != null) Spawn("bone_hit", m.go.transform.position, Quaternion.identity); };
                    }
                }
                CastAt(0.12f, Fan);
                CastAt(1.5f, Fan);
            }
            else if (spell == "burst")
            {
                // Collapse and the dominions: one burst per Domain colour, at Core's usual scales
                At(0.3f, () => Spawn("burst_frost", At(-2.8f, 5f) + Vector3.up * 0.3f, Quaternion.identity, 4f / 3f));
                At(1.1f, () => Spawn("burst_hex", At(0f, 6.2f) + Vector3.up * 0.3f, Quaternion.identity, 4.5f / 3f));
                At(1.9f, () => Spawn("burst_iron", At(2.8f, 5f) + Vector3.up * 0.5f, Quaternion.identity, 1.6f));
            }
            else if (spell == "grave_spikes")
            {
                void Line(float t0)
                {
                    for (int i = 0; i < 5; i++) { int n = i; At(t0 + 0.07f * i, () => Spawn("bone_burst", At(0f, 1.6f + 1.5f * n), Quaternion.LookRotation(fwd), 0.9f)); }
                }
                Line(0.3f); Line(1.6f);
            }
            else if (s17)
            {
                bool chips = AssetDatabase.LoadAssetAtPath<GameObject>($"{GMFxKit.Root}{dir}/FX_{dir}_bone_chips.prefab");
                // one spike point as Core plays it (Abilities.SpikeLine): FxPool life 1.4 s, hit radius 1.7 m, chips on each foe hit
                void Point(string key, Vector3 c, Vector3 aim, float life = 1.4f, float hitR = 1.7f)
                {
                    Spawn(key, c, Quaternion.LookRotation(aim), 1f, life);
                    if (chips) foreach (var f in foes) { Vector3 d = f.pos - c; d.y = 0; if (d.magnitude <= hitR) Spawn("bone_chips", f.pos + Vector3.up * 1.0f, Quaternion.LookRotation(d.sqrMagnitude > 0.01f ? d.normalized : aim), 1f, 0.8f); }
                }
                void Line(string key, float t0, Vector3 from, Vector3 aim, int points)
                {
                    for (int i = 0; i < points; i++) { int n = i; At(t0 + 0.06f * n, () => Point(key, Ground(from + aim * (1.8f + 2f * n)), aim)); }
                }
                void Stills(float t0) { stills.Add((t0 + 0.1f, "0.1s")); stills.Add((t0 + 0.4f, "0.4s")); stills.Add((t0 + 0.9f, "0.9s")); }
                castTimes.Add(Mathf.Max(0f, 0.3f - castHit));
                switch (spell)
                {
                    case "s17_line":
                        Line("bone_burst", 0.3f, hp, fwd, 6); Stills(0.3f);
                        Line("bone_burst", 1.9f, hp, Quaternion.Euler(0, -32f, 0) * fwd, 6);
                        break;
                    case "s17_close":   // the third-person camera: lines off to either side so the hero does not hide them
                        Line("bone_burst", 0.3f, hp + right * 1.2f, Quaternion.Euler(0, 58f, 0) * fwd, 6); Stills(0.3f);
                        Line("bone_burst", 1.9f, hp - right * 1.2f, Quaternion.Euler(0, -58f, 0) * fwd, 6);
                        break;
                    case "s17_tiers":
                        {
                            string[] tier = { "bone_burst", "bone_burst_t2", "bone_burst_t3" };
                            for (int i = 0; i < 3; i++) Line(tier[i], 0.3f, hp + right * (-5.5f + 5.5f * i) - fwd * 3f, fwd, 6);
                            Stills(0.3f);
                        }
                        break;
                    case "s17_crown":
                        // Charnel Crown (Battle.cs): eight bursts on a 3.2 m ring round the hero, life 1.2 s
                        At(0.3f, () => { for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; Point("bone_burst", Ground(hp + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 3.2f), Vector3.forward, 1.2f); } });
                        Stills(0.3f);
                        break;
                    case "s17_lord":
                        {
                            // Horde.cs l_spikes: three lanes from the lord toward the hero, life 2.4 s, the strike lands at 0.7 s
                            Vector3 from = foes[0].pos, to = hp - from; to.y = 0;
                            At(0.3f, () => { foreach (float a in new[] { -28f, 0f, 28f }) Spawn("lord_spikes", from, Quaternion.LookRotation(Quaternion.Euler(0, a, 0) * to.normalized), 1f, 2.4f); });
                            stills.Add((0.9f, "tell")); Stills(1.0f);
                        }
                        break;
                }
            }
            else if (spell == "curse_mark_crowd")
            {
                At(0.3f, () => { foreach (var f in foes) Spawn("curse_mark", f.pos, Quaternion.identity); });
            }
            else if (spell == "crack")
            {
                // Sundering Verdict (Core: scale 1.1, three along the aim), then Marshal's Muster (scale 2.2 at the hero, with burst_iron)
                float[] d = { 2.5f, 5.9f, 9.3f };
                for (int i = 0; i < 3; i++) { int n = i; At(0.3f + 0.12f * i, () => Spawn("crack", At(0f, d[n]), Quaternion.LookRotation(fwd), 1.1f)); }
                At(1.6f, () => { Spawn("crack", hp, Quaternion.identity, 2.2f); Spawn("burst_iron", hp + Vector3.up * 0.5f, Quaternion.identity, 2.4f); });
            }
            else if (spell == "fissure")
            {
                At(0.3f, () => { for (int i = 1; i <= 3; i++) Spawn("fissure", At(0f, 1.4f * i), Quaternion.identity, 1.3f / 4f); });
            }
            else if (spell == "spark")
            {
                At(0.2f, () => Spawn("ward_iron", hp, Quaternion.identity));
                for (int i = 0; i < 8; i++) { var f = foes[i % 3]; At(0.5f + 0.28f * i, () => Spawn("spark", f.pos + Vector3.up * 1.2f, Quaternion.identity, 0.7f)); }
            }
            else if (spell == "dash")
            {
                At(0.3f, () => Spawn("dash", hp + Vector3.up, Quaternion.LookRotation(fwd)));
                At(1.5f, () => Spawn("dash", hp + Vector3.up, Quaternion.LookRotation(fwd)));
            }
            else if (act == "horde_recede" && lord)
            {
                for (int i = 0; i < foes.Count; i++)
                {
                    var f = foes[i];
                    At(0.4f + i * 0.03f, () => { Spawn("horde_recede", f.pos, Quaternion.identity); foreach (var r in f.baked) r.enabled = false; });
                }
            }
            else if (act == "duel_ring" && lord)
            {
                Inst ring = null;
                At(0.25f, () => ring = Spawn("duel_ring", At(0f, 3f), Quaternion.identity));
                At(2.3f, () => { Kill(ring); Spawn("duel_ring_end", At(0f, 3f), Quaternion.identity); });
            }
            else if (act == "lord_bone" && lord)
            {
                At(0.3f, () => Spawn("lord_bone_cast", hp + Vector3.up * 1.2f, Quaternion.identity));
                At(0.5f, () => Spawn("lord_bone", hp, Quaternion.identity));
            }
            else if (act == "lord_spikes" && lord)
            {
                Vector3 from = foes[0].pos; Vector3 to = hp - from; to.y = 0;
                At(0.3f, () => { foreach (float a in new[] { -28f, 0f, 28f }) Spawn("lord_spikes", from, Quaternion.LookRotation(Quaternion.Euler(0, a, 0) * to.normalized)); });
            }
            else if (act == "lord_sigil_drop" && lord)
            {
                var f = foes[0];
                At(0.25f, () => { Spawn("lord_sigil_drop", f.pos, Quaternion.identity); });
                At(1.3f, () =>
                {
                    Vector3 start = f.pos + Vector3.up * 3.2f, end = hp + Vector3.up * 1.2f;
                    var m = Spawn("lord_sigil_orb", start, Quaternion.LookRotation(end - start));
                    m.to = end; m.speed = 9f; m.moving = true;
                    m.arrive = () => { Kill(m); Spawn("lord_sigil_take", end, Quaternion.identity); };
                });
            }
            else if (rank)
            {
                string[] tier = { "", "_t2", "_t3", "_evo" };
                float[] lv = { 1, 3, 5, 5 };
                void Twice(Action a) { At(0.3f, a); At(1.7f, a); }
                void Fly(string key, float x, float speed, float scale = 1f, float yaw = 0f)
                {
                    Vector3 from = At(x, -3f) + Vector3.up * 1.25f, d = Quaternion.Euler(0, yaw, 0) * fwd;
                    var m = Spawn(key, from, Quaternion.LookRotation(d), scale); m.to = from + d * 13f; m.speed = speed; m.moving = true; m.arrive = () => Kill(m);
                }
                switch (spell)
                {
                    case "r_lance": Twice(() => { for (int i = 0; i < 4; i++) Fly("missile_frost" + tier[i], -6f + i * 4f, 11f); }); break;
                    case "r_witchmark": Twice(() => { for (int i = 0; i < 3; i++) Fly("missile_hex" + tier[i], -4f + i * 4f, 9f, 0.9f); }); break;
                    case "r_shards": Twice(() => { for (int i = 0; i < 3; i++) { int n = (int)lv[i]; for (int j = 0; j < n; j++) Fly("missile_bone", -8f + i * 8f, 12f, 0.9f, (j - (n - 1) * 0.5f) * 12f); } }); break;
                    case "r_hoarfrost": At(0.3f, () => { for (int i = 0; i < 3; i++) Spawn("zone_frost" + tier[i], At(-10.5f + i * 10.5f + i * 0.5f, 2f), Quaternion.identity, 1f + 0.1f * (lv[i] - 1)); }); break;
                    case "r_gravecircle": At(0.3f, () => { for (int i = 0; i < 3; i++) Spawn("zone_hex" + tier[i], At(-8.5f + i * 8.5f, 2f), Quaternion.identity, 3f * (1f + 0.12f * (lv[i] - 1)) / 4f); }); break;
                    case "r_harvest": Twice(() => { for (int i = 0; i < 3; i++) Spawn("harvest" + tier[i], foes[i].pos, Quaternion.identity, 3.5f * (1f + 0.1f * (lv[i] - 1)) / 4f); }); break;
                    case "r_harvest_old":
                        Twice(() =>
                        {
                            // what round 13 played: Core's k_slash_blood twice (aim and -aim), scale 1.4, tinted deep crimson
                            var old = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gravemarch/Core/Generated/Prefabs/FX_k_slash_blood.prefab");
                            if (!old) { Debug.LogError("[GMFxPreview] MISSING old k_slash_blood"); return; }
                            foreach (var f in foes) foreach (float yaw in new[] { 0f, 180f })
                            {
                                var go = (GameObject)Object.Instantiate(old, stage);
                                go.transform.SetPositionAndRotation(f.pos + Vector3.up, Quaternion.LookRotation(Quaternion.Euler(0, yaw, 0) * fwd)); go.transform.localScale = Vector3.one * 1.4f;
                                var i = new Inst { go = go, ps = go.GetComponentsInChildren<ParticleSystem>(true), kill = now + 1.2f, key = "old_k_slash_blood" };
                                foreach (var ps in i.ps) { var mm = ps.main; mm.startColor = new Color(0.52f, 0.015f, 0.03f, 1f); mm.scalingMode = ParticleSystemScalingMode.Hierarchy; ps.Simulate(0f, false, true, false); }
                                if (!counters.ContainsKey(i.key)) counters[i.key] = new[] { i.ps.Length, 0 };
                                live.Add(i);
                            }
                        });
                        break;
                    case "r_aegis": At(0.3f, () => { for (int i = 0; i < 3; i++) Spawn("ward_blood" + tier[i], foes[i].pos, Quaternion.identity); }); break;
                    case "r_bulwark": At(0.3f, () => { for (int i = 0; i < 2; i++) Spawn("ward_iron" + tier[i], foes[i].pos, Quaternion.identity); }); break;
                    case "r_spikes": Twice(() => { for (int i = 0; i < 3; i++) for (int j = 0; j < 4; j++) { int a = i, c = j; At(now + 0.07f * j, () => Spawn("bone_burst" + tier[a], At(-6f + a * 6f, -1f + c * 2.1f), Quaternion.LookRotation(fwd), 0.9f * (1f + 0.08f * (lv[a] - 1)))); } }); break;
                    case "r_cleave": Twice(() => { Spawn("crack", At(-4f, 1f), Quaternion.LookRotation(fwd), 1.3f); for (int j = 0; j < 3; j++) { int c = j; At(now + 0.12f * j, () => Spawn("crack_evo", At(4f, -1f + c * 3.4f), Quaternion.LookRotation(fwd), 1.7f)); } }); break;
                }
            }
            else if (spell == "r_thrust")
            {
                At(0.4f, () => Spawn("sword_thrust", hp + Vector3.up * 1.05f + fwd * 0.5f, Quaternion.LookRotation(fwd), 0.765f));
                At(1.2f, () => Spawn("sword_thrust", hp + Vector3.up * 1.05f + fwd * 0.5f, Quaternion.LookRotation(fwd), 0.765f));
                At(2.0f, () => Spawn("sword_thrust", hp + Vector3.up * 1.05f + fwd * 0.5f, Quaternion.LookRotation(fwd), 1f));
            }
            else if (spell == "frozen_strengths")
            {
                // left to right: subtle (the default), medium, strong (what the owner called too blue)
                string[] strength = { "", "_Medium", "_Strong" };
                for (int i = 0; i < 3; i++)
                {
                    var f = foes[i]; string st = strength[i];
                    At(0.35f + i * 0.3f, () => { Spawn("frost_hit", Chest(f), Quaternion.identity); Freeze(f, st); });
                }
            }
            else   // frozen: three skeletons freeze one after another (frost_hit plays on freeze, as in Core)
            {
                for (int i = 0; i < 3; i++)
                {
                    var f = foes[i];
                    At(0.35f + i * 0.45f, () => { Spawn("frost_hit", Chest(f), Quaternion.identity); Freeze(f); });
                }
            }

            // ---------------------------------------------------------- run
            string folder = Path.Combine(Out, (namePrefix ? dir + "_" + spell : spell) + (s17 ? sceneTag : ""));
            if (Directory.Exists(folder)) foreach (var f in Directory.GetFiles(folder, "*.png")) File.Delete(f);
            Directory.CreateDirectory(folder);
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            var mpb = new MaterialPropertyBlock();
            for (int fr = 0; fr < Frames; fr++)
            {
                // hero pose first, so the hand is where the cast frame needs it
                float tPose = now + 1f / Fps;
                float w = 0, ct = 0;
                foreach (float c0 in castTimes)
                    if (cast && tPose >= c0 && tPose < c0 + cast.length) { ct = tPose - c0; w = Mathf.Clamp01(Mathf.Min(ct / 0.1f, (cast.length - ct) / 0.15f)); }
                pIdle.SetTime(tPose % idle.length); pCast.SetTime(ct);
                mixer.SetInputWeight(0, 1f - w); mixer.SetInputWeight(1, w);
                graph.Evaluate(0);
                Bake(body.gameObject);
                if (rank) foreach (var kv in proxies) if (kv.Key && kv.Key.transform.IsChildOf(body.transform) && kv.Value) kv.Value.GetComponent<MeshRenderer>().enabled = false;

                for (int s = 0; s < Sub; s++) Step(1f / (Fps * Sub));

                foreach (var f in foes)
                {
                    if (f.frozenAt < 0) continue;
                    float a = Mathf.Clamp01((now - f.frozenAt) / 0.12f);
                    foreach (var r in f.baked)
                    {
                        mpb.Clear();
                        mpb.SetFloat("_Amount", a);   // the skeleton's own material is untouched: the overlay does the freezing
                        r.SetPropertyBlock(mpb);
                    }
                }

                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(folder, $"f_{fr:0000}.png"), tex.EncodeToPNG());
            }
            // frame k shows time (k + 1) / Fps
            foreach (var (t, label) in stills)
            {
                int k = Mathf.Clamp(Mathf.RoundToInt(t * Fps) - 1, 0, Frames - 1);
                File.Copy(Path.Combine(folder, $"f_{k:0000}.png"), Path.Combine(folder, $"still_{label}.png"), true);
            }

            stats.AppendLine($"{dir}_{spell}:");
            foreach (var kv in counters) stats.AppendLine($"  {kv.Key}: {kv.Value[0]} particle systems (= draw calls at most), peak {kv.Value[1]} particles");

            graph.Destroy();
            cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            foreach (var f in foes) if (f.frost) Object.DestroyImmediate(f.frost);
            Object.DestroyImmediate(sg);
            Debug.Log($"[GMFxPreview] {dir}_{spell} done");
        }
    }
}
