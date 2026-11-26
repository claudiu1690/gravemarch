using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace Gravemarch.CoreEditor
{
    /// Round 18 checks (2026-11-20): the walk grid on the five battlefields against the old horde disc, and a line-up
    /// of the owned bodies and attachments the enemies brief names (seen before use).
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMR18.Survey
    public static class GMR18
    {
        static string Out => Path.GetFullPath("docs/shots/round18");
        static readonly string[] Scenes = { "Battle_ColdHarrow", "Battle_Blackfen", "Battle_Cinderwick", "Battle_Rimewatch", "Battle_VesperAbbey" };

        public static void Survey()
        {
            Directory.CreateDirectory(Out);
            NavSurvey();
            Candidates();
            Debug.Log("[GMR18] survey done -> " + Out);
        }

        /// Builds the Cinder runner body (World's EnemyBuilder), regenerates Core's library (new dressed models), checks the
        /// archer bow's colours, renders the rank line-up and re-runs the walk-grid survey.
        public static void Prepare()
        {
            Directory.CreateDirectory(Out);
            EnemyBuilder.BuildRunner();
            GMCoreBuild.Generate();
            BowCheck(); TexCheck();
            RankLineup();
            NavSurvey();
            Debug.Log("[GMR18] prepare done -> " + Out);
        }

        public static void MatCheck()
        {
            var lines = new List<string>();
            var cam = Stage(256, 256, out var rt);
            cam.orthographic = true; cam.orthographicSize = 0.5f; cam.transform.position = new Vector3(0, 0, -5); cam.transform.rotation = Quaternion.identity;
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); quad.transform.rotation = Quaternion.Euler(0, 0, 0);
            var mr = quad.GetComponent<MeshRenderer>();
            foreach (var mp in Directory.GetFiles("Assets/Gravemarch/Core/Generated/Materials", "enemy_*.mat").Where(f => !f.Contains("_tell") && !f.Contains("_flash") && !f.Contains("_frost") && !f.Contains("_fade")).OrderBy(f => f))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(mp.Replace(Path.DirectorySeparatorChar, '/'));
                if (!m) continue;
                mr.sharedMaterial = m;
                cam.Render(); var prev = RenderTexture.active; RenderTexture.active = rt;
                var t = new Texture2D(256, 256, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); t.Apply(); RenderTexture.active = prev;
                Color avg = Color.black; var px = t.GetPixels(); foreach (var c in px) avg += c; avg /= px.Length; Object.DestroyImmediate(t);
                var tex = m.GetTexture("_BaseMap");
                lines.Add($"{m.name}: shader {m.shader.name}, base {(tex ? tex.name : "none")}, keywords [{string.Join(" ", m.shaderKeywords)}], emission #{ColorUtility.ToHtmlStringRGB(m.GetColor("_EmissionColor"))}, emissionMap {(m.GetTexture("_EmissionMap") ? m.GetTexture("_EmissionMap").name : "none")}, rendered mean #{ColorUtility.ToHtmlStringRGB(avg)}");
            }
            File.WriteAllLines(Path.Combine(Out, "mat_check.txt"), lines);
        }

        /// Owner: "the skeletons rise completely still". Owned get-up clips on a Sidekick skeleton (the horde body), 10 frames each,
        /// with the hips height per frame: docs/shots/round18/rise_clips.png / .txt.
        public static void RiseClips()
        {
            var clips = new (string name, string path)[]
            {
                ("synty_swd_knockdown_exit (current e_rise)", "Assets/Synty/AnimationSwordCombat/Animations/Sidekick/Hit/KnockDown/A_MOD_SWD_KnockDown_Exit_Neut.fbx"),
                ("kevin_knockdown01_standup", "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/HumanM@Knockdown01 - StandUp.fbx"),
                ("synty_polygon_knockdown_end", "Assets/Synty/AnimationSwordCombat/Animations/Polygon/Hit/KnockDown/A_KnockDown_End_Sword.fbx"),
                ("kevin_crouch01_idle", "Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Crouch/HumanM@Crouch01_Idle.fbx"),
                ("kevin_prone_crawl_forward", "Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Prone/Crawling/HumanM@Prone01_Crawling01_Forward01.fbx"),
                ("kevin_death01 (reversed = a push-up)", "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/HumanM@Death01.fbx"),
            };
            var body = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gravemarch/Core/Generated/Prefabs/GM_SkeletonSpecies_01.prefab");
            const int F = 10; int n = clips.Length;
            var cam = Stage(200 * F, 300 * n, out var rt);
            var lines = new List<string>();
            for (int c = 0; c < n; c++)
            {
                var clip = GMCoreBuild.FbxClip(clips[c].path);
                if (!clip || !body) { lines.Add($"{clips[c].name}: MISSING"); continue; }
                var hs = new List<string>();
                for (int f = 0; f < F; f++)
                {
                    var go = (GameObject)Object.Instantiate(body);
                    go.transform.position = new Vector3(f * 2.2f, -c * 3.3f, 0); go.transform.rotation = Quaternion.Euler(0, 120f, 0);
                    var a = go.GetComponentInChildren<Animator>();
                    var gr = PlayableGraph.Create("rc"); gr.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var o = AnimationPlayableOutput.Create(gr, "o", a); var p = AnimationClipPlayable.Create(gr, clip); o.SetSourcePlayable(p);
                    p.SetTime(clip.length * f / (F - 1)); gr.Evaluate(0);
                    var hip = a.GetBoneTransform(HumanBodyBones.Hips); hs.Add(hip ? (hip.position.y - go.transform.position.y).ToString("0.00") : "-");
                    gr.Destroy(); Bake(go);
                }
                lines.Add($"{clips[c].name}: {clip.length:0.00} s, loop {clip.isLooping}; hips height over the clip: {string.Join(" ", hs)}");
            }
            cam.orthographic = true; cam.orthographicSize = n * 3.3f / 2f; cam.transform.position = new Vector3((F - 1) * 1.1f, 1.0f - (n - 1) * 3.3f / 2f, -20f); cam.transform.rotation = Quaternion.identity;
            Save(cam, rt, "rise_clips");
            File.WriteAllLines(Path.Combine(Out, "rise_clips.txt"), lines);
        }

        public static void TexCheck()
        {
            var lines = new List<string>();
            foreach (var path in new[] { "Assets/Synty/PolygonDarkFortress/Textures/Alts/PolygonDarkFortress_Texture_01_A.png", "Assets/Synty/PolygonDarkFortress/Textures/Alts/PolygonDarkFortress_Texture_02_B.png",
                "Assets/Synty/AnimationBowCombat/Textures/AnimationBowCombat_Texture_01_A.png", "Assets/Synty/PolygonDarkFantasy/Textures/Alts/PolygonDarkFantasy_01_A.png" })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                var ps = imp ? imp.GetPlatformTextureSettings("Standalone") : null;
                var px = t ? Readable(t, 64) : null; Color avg = Color.black; if (px != null) { foreach (var c in px) avg += c; avg /= px.Length; }
                lines.Add($"{Path.GetFileName(path)}: format {(t ? t.format.ToString() : "-")}, graphics {(t ? t.graphicsFormat.ToString() : "-")}, {(t ? t.width + "x" + t.height : "")}, streaming {(imp ? imp.streamingMipmaps : false)}, standalone override {(ps != null ? ps.overridden + " " + ps.format : "-")}, default compression {(imp ? imp.textureCompression.ToString() : "-")}, mean colour #{ColorUtility.ToHtmlStringRGB(avg)}");
            }
            File.WriteAllLines(Path.Combine(Out, "tex_check.txt"), lines);
        }

        /// Round 17 open item: the archer's bow reads bright red. Samples the bow and arrow textures at the meshes' UVs.
        public static void BowCheck()
        {
            var lines = new List<string>();
            foreach (var path in new[] { "Assets/Synty/AnimationBowCombat/Prefabs/Bows/Recurve/Wep_RecurveBow_01.prefab", "Assets/Synty/AnimationBowCombat/Prefabs/Arrows/Wep_Arrow_Medieval_01.prefab" })
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!go) { lines.Add("MISSING " + path); continue; }
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    Mesh m = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                    var mat = r.sharedMaterial; var tex = mat ? GMCoreBuild.SourceTexture(mat) as Texture2D : null;
                    if (!m || !tex) { lines.Add($"{r.name}: mesh {(m ? m.name : "none")} tex {(tex ? tex.name : "none")}"); continue; }
                    var px = Readable(tex, 512);
                    var uv = m.uv; var hist = new Dictionary<string, int>();
                    Color sum = Color.black;
                    foreach (var u in uv)
                    {
                        int x = Mathf.Clamp((int)(Mathf.Repeat(u.x, 1f) * 512), 0, 511), y = Mathf.Clamp((int)(Mathf.Repeat(u.y, 1f) * 512), 0, 511);
                        var c = px[y * 512 + x]; sum += c;
                        string k = ColorUtility.ToHtmlStringRGB(new Color(Mathf.Round(c.r * 8) / 8, Mathf.Round(c.g * 8) / 8, Mathf.Round(c.b * 8) / 8));
                        hist.TryGetValue(k, out var n); hist[k] = n + 1;
                    }
                    sum /= Mathf.Max(1, uv.Length);
                    var uvb = new Rect(uv.Min(u => u.x), uv.Min(u => u.y), uv.Max(u => u.x) - uv.Min(u => u.x), uv.Max(u => u.y) - uv.Min(u => u.y));
                    lines.Add($"{Path.GetFileNameWithoutExtension(path)} / {r.name}: material {mat.name} ({mat.shader.name}), texture {tex.name}, uv range {uvb}, mean colour #{ColorUtility.ToHtmlStringRGB(sum)}; top colours: {string.Join(", ", hist.OrderByDescending(kv => kv.Value).Take(6).Select(kv => "#" + kv.Key + " x" + kv.Value))}");
                }
            }
            File.WriteAllLines(Path.Combine(Out, "bow_check.txt"), lines);
        }

        static Color[] Readable(Texture src, int size)
        {
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt); var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(size, size, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, size, size), 0, 0); t.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels(); Object.DestroyImmediate(t); return px;
        }

        /// docs/shots/round18/rank_lineup_<faction>.png: every kind of each faction at its game scale, from the generated
        /// library prefabs (the game's own materials), front and three-quarter.
        public static void RankLineup()
        {
            var lib = AssetDatabase.LoadAssetAtPath<Library>("Assets/Gravemarch/Core/Resources/GMCoreLibrary.asset");
            var factions = new (string name, EnemyKind[] kinds)[]
            {
                ("pale", new[] { EnemyKind.Skeleton, EnemyKind.PaleRunner, EnemyKind.PaleBrute, EnemyKind.SkeletonArcher, EnemyKind.GraveWraith, EnemyKind.Captain, EnemyKind.Necromancer, EnemyKind.PaleWarden, EnemyKind.Champion }),
                ("cinder", new[] { EnemyKind.CinderThrall, EnemyKind.CinderRunner, EnemyKind.CinderBrute, EnemyKind.CinderHurler, EnemyKind.CinderCaptain, EnemyKind.CinderWitch, EnemyKind.CinderWarden, EnemyKind.CinderTyrant }),
            };
            var idle = GMCoreBuild.FbxClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/2H/HumanM@CombatIdle2H01.fbx");
            var lines = new List<string>();
            foreach (var (fname, kinds) in factions)
            {
                int n = kinds.Length;
                var cam = Stage(330 * n, 1000, out var rt);
                for (int i = 0; i < n; i++)
                {
                    var k = kinds[i];
                    var keys = k.models.Concat(k.fallback ?? new string[0]);
                    var m = keys.Select(key => lib.models.FirstOrDefault(x => x.key == key)).FirstOrDefault(x => x != null && x.prefab);
                    if (m == null) { lines.Add($"{fname} {k.name}: NO MODEL ({string.Join("/", keys)})"); continue; }
                    for (int row = 0; row < 2; row++)
                    {
                        var go = (GameObject)Object.Instantiate(m.prefab);
                        go.transform.position = new Vector3(i * 3.3f, row == 0 ? 0f : -5f, 0); go.transform.localScale = Vector3.one * k.scale;
                        go.transform.rotation = Quaternion.Euler(0, row == 0 ? 180f : 145f, 0);
                        var a = go.GetComponentInChildren<Animator>();
                        if (a && a.avatar && a.avatar.isHuman && idle) { var gr = PlayableGraph.Create("pv"); gr.SetTimeUpdateMode(DirectorUpdateMode.Manual); var o = AnimationPlayableOutput.Create(gr, "o", a); var p = AnimationClipPlayable.Create(gr, idle); o.SetSourcePlayable(p); p.SetTime(0.3f); gr.Evaluate(0); gr.Destroy(); }
                        Bake(go);
                    }
                    lines.Add($"{fname} {i + 1}: {k.name} model {m.key}, scale {k.scale}, height {m.height * k.scale:0.00} m");
                }
                cam.orthographic = true; cam.orthographicSize = Mathf.Max(5.2f, n * 3.3f / 2f / (rt.width / (float)rt.height));
                cam.transform.position = new Vector3((n - 1) * 1.65f, -1.2f, -20f); cam.transform.rotation = Quaternion.identity;
                Save(cam, rt, "rank_lineup_" + fname);
            }
            File.WriteAllLines(Path.Combine(Out, "rank_lineup.txt"), lines);
        }

        // ------------------------------------------------------------------ note 1 and 2: the walk grid vs the old disc

        public static void NavSurvey()
        {
            var lines = new List<string> { "Round 18 walk-grid survey (GMR18.NavSurvey): hero-reachable ground vs the round-17 horde disc", "" };
            foreach (var sc in Scenes)
            {
                string path = "Assets/Gravemarch/World/Scenes/" + sc + ".unity";
                if (!File.Exists(path)) { lines.Add(sc + ": MISSING"); continue; }
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Physics.SyncTransforms();
                var bm = Object.FindFirstObjectByType<BattleMarkers>();
                Vector3 start = bm && bm.heroStart ? bm.heroStart.position : Vector3.zero;
                Vector3 c = bm ? bm.centre : Vector3.zero; float r = bm ? bm.radius : 33f;
                if (bm && bm.kind == "March") { c = start; r = 30f; }
                float disc = r + 1.5f;
                var g0 = NavGrid.Build(start, r);
                int gaps = NavGrid.CloseMarchGaps();
                int solid = NavGrid.Solidify();
                var g = NavGrid.Build(start, r);
                lines.Add($"{sc}: march gap walls added: {gaps}; solid props given a capsule: {solid}; walkable {g0.Walkable} -> {g.Walkable} m2");
                int outside = 0; float far = 0;
                for (int z = 0; z < g.h; z++)
                    for (int x = 0; x < g.w; x++)
                    {
                        int i = z * g.w + x; if (!g.IsWalk(i)) continue;
                        var p = g.Centre(i); float d = new Vector2(p.x - c.x, p.z - c.z).magnitude;
                        if (d > disc) outside++;
                        far = Mathf.Max(far, d);
                    }
                // old spawn ring (17-21 m round the hero, checked only against the disc) from five walkable hero spots
                int tried = 0, bad = 0; var rnd = new System.Random(5);
                var spots = new List<Vector3> { start };
                for (int k = 0; k < 400 && spots.Count < 6; k++) { var q = start + new Vector3((float)rnd.NextDouble() * 60 - 30, 0, (float)rnd.NextDouble() * 60 - 30); if (g.IsWalk(q) && (q - c).magnitude < r) spots.Add(q); }
                foreach (var hp in spots)
                    for (int k = 0; k < 200; k++)
                    {
                        float a = (float)rnd.NextDouble() * Mathf.PI * 2, rr = 17f + (float)rnd.NextDouble() * 4f;
                        var p = hp + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * rr;
                        if (new Vector2(p.x - c.x, p.z - c.z).magnitude > r * 0.95f) continue;
                        tried++; if (!g.IsWalk(p)) bad++;
                    }
                // tall props with no collider on walkable ground (the hero walks through them too)
                var ghost = new List<(string n, float h)>();
                foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (!mr.enabled || mr.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                    var b = mr.bounds; if (b.size.y < 1.2f || b.size.x < 0.6f || b.size.x > 20f || b.size.z > 20f) continue;
                    if (!g.IsWalk(b.center)) continue;
                    if (Physics.CheckBox(new Vector3(b.center.x, b.min.y + 0.9f, b.center.z), new Vector3(b.extents.x * 0.5f, 0.4f, b.extents.z * 0.5f), Quaternion.identity, Horde.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                    ghost.Add((mr.name, b.size.y));
                }
                lines.Add($"{sc} ({(bm ? bm.kind : "?")}): grid {g.w} x {g.h}, built in {g.BuildMs:0} ms; hero-reachable {g.Walkable} m2, of which OUTSIDE the old horde disc ({disc:0.0} m round ({c.x:0},{c.z:0})): {outside} m2 ({100f * outside / Mathf.Max(1, g.Walkable):0}%); farthest reachable point {far:0} m from the disc centre");
                lines.Add($"   old spawn ring: {bad} of {tried} points ({100f * bad / Mathf.Max(1, tried):0}%) landed on ground the hero cannot stand on (beyond rails, in walls/blockers)");
                lines.Add($"   tall props (1.2 m+) on walkable ground with no collider: {ghost.Count}" + (ghost.Count > 0 ? ": " + string.Join(", ", ghost.GroupBy(x => x.n.Split(' ')[0]).OrderByDescending(x => x.Count()).Take(8).Select(x => $"{x.Key} x{x.Count()}")) : ""));
                var tex = g.Picture(c, disc);
                File.WriteAllBytes(Path.Combine(Out, "nav_" + sc + ".png"), Scale(tex, 3).EncodeToPNG());
            }
            File.WriteAllLines(Path.Combine(Out, "nav_survey.txt"), lines);
        }

        static Texture2D Scale(Texture2D t, int k)
        {
            var o = new Texture2D(t.width * k, t.height * k, TextureFormat.RGB24, false);
            var src = t.GetPixels32(); var dst = new Color32[o.width * o.height];
            for (int y = 0; y < o.height; y++) for (int x = 0; x < o.width; x++) dst[y * o.width + x] = src[(y / k) * t.width + x / k];
            o.SetPixels32(dst); o.Apply(); return o;
        }

        // ------------------------------------------------------------------ brief D: the named bodies and attachments

        const string S = "Assets/Synty/";
        static readonly (string label, string body, string[] heads)[] Lineup =
        {
            ("runner? Skeleton_Flesh", S + "PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Skeleton_Flesh_01.prefab", null),
            ("runner? Corpse", S + "PolygonDarkFortress/Prefabs/Characters/SM_Chr_Corpse_01.prefab", null),
            ("runner? Undead_01", S + "PolygonDarkFortress/Prefabs/Characters/SM_Chr_Undead_01.prefab", null),
            ("runner? Undead_02", S + "PolygonDarkFortress/Prefabs/Characters/SM_Chr_Undead_02.prefab", null),
            ("runner? Demon_01", S + "PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Demon_01.prefab", null),
            ("champion? Skel_HeavyArmor+Crown_02", S + "PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Skeleton_HeavyArmor_01.prefab", new[] { S + "PolygonDarkFortress/Prefabs/Characters/Chr_Attach/SM_Chr_Attach_Crown_02.prefab" }),
            ("warden? Knight", S + "PolygonDarkFortress/Prefabs/Characters/SM_Chr_Knight_01.prefab", null),
            ("warden? Inquisitor", S + "PolygonDarkFortress/Prefabs/Characters/SM_Chr_Inquisitor_01.prefab", null),
            ("warden? Plague_Lord", S + "PolygonDarkFortress/Prefabs/Characters/SM_Chr_Plague_Lord_01.prefab", null),
            ("CH_Witch+Witch_Crown", "Assets/Gravemarch/World/Enemies/CH_Witch.prefab", new[] { S + "PolygonDarkFantasy/Prefabs/Characters/Attachments/SM_Chr_Attach_Witch_Crown_01.prefab" }),
            ("CH_Tyrant+Crown_03", "Assets/Gravemarch/World/Enemies/CH_Tyrant.prefab", new[] { S + "PolygonDarkFortress/Prefabs/Characters/Chr_Attach/SM_Chr_Attach_Crown_03.prefab" }),
            ("FantSkel_02+Skel_Helmet", S + "SidekickCharacters/Characters/FantasySkeletons/FantasySkeletons_02/FantasySkeletons_02.prefab", new[] { S + "PolygonDarkFantasy/Prefabs/Characters/Attachments/SM_Chr_Attach_Skeleton_HeavyArmor_Helmet_01.prefab" }),
            ("CH_Gargoyle", "Assets/Gravemarch/World/Enemies/CH_Gargoyle.prefab", null),
        };

        public static void Candidates()
        {
            var rows = new List<(string label, string body, string[] heads)>(Lineup);
            for (int i = 1; i <= 9; i++) rows.Add(($"Knight+Helmet_0{i}", S + "PolygonDarkFortress/Prefabs/Characters/SM_Chr_Knight_01.prefab", new[] { S + $"PolygonDarkFortress/Prefabs/Characters/Chr_Attach/SM_Chr_Attach_Helmet_0{i}.prefab" }));
            int n = rows.Count, perRow = 6, nr = Mathf.CeilToInt(n / (float)perRow);
            var cam = Stage(300 * perRow, 520 * nr, out var rt);
            var idle = GMCoreBuild.FbxClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/2H/HumanM@CombatIdle2H01.fbx");
            var lines = new List<string>();
            for (int i = 0; i < n; i++)
            {
                var (label, body, heads) = rows[i];
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(body);
                if (!src) { lines.Add($"{i + 1}: MISSING {body}"); continue; }
                var go = (GameObject)Object.Instantiate(src);
                var allR = go.GetComponentsInChildren<Renderer>(true).ToList();
                lines.Add($"   {label}: renderers {allR.Count} ({allR.Count(x => x.enabled && x.gameObject.activeInHierarchy)} on): " + string.Join(", ", allR.Take(8).Select(x => x.name + (x.enabled && x.gameObject.activeInHierarchy ? "" : "(off)"))));
                if (allR.Any(x => x.enabled && x.gameObject.activeInHierarchy))
                    foreach (var rr in allR) if (rr && (!rr.enabled || !rr.gameObject.activeInHierarchy)) Object.DestroyImmediate(rr.gameObject);
                go.transform.position = new Vector3((i % perRow) * 3f, -(i / perRow) * 3.6f, 0);
                go.transform.rotation = Quaternion.Euler(0, 160f, 0);
                var a = go.GetComponentInChildren<Animator>();
                if (a && a.avatar && a.avatar.isHuman && idle) { var gr = PlayableGraph.Create("pv"); gr.SetTimeUpdateMode(DirectorUpdateMode.Manual); var o = AnimationPlayableOutput.Create(gr, "o", a); var p = AnimationClipPlayable.Create(gr, idle); o.SetSourcePlayable(p); p.SetTime(0.3f); gr.Evaluate(0); gr.Destroy(); }
                if (heads != null && a && a.isHuman)
                {
                    var head = a.GetBoneTransform(HumanBodyBones.Head);
                    foreach (var hp in heads)
                    {
                        var hs = AssetDatabase.LoadAssetAtPath<GameObject>(hp); if (!hs || !head) { lines.Add($"{i + 1}: attachment MISSING {hp}"); continue; }
                        var h = (GameObject)Object.Instantiate(hs, head); h.transform.localPosition = Vector3.zero; h.transform.localRotation = Quaternion.identity; h.transform.localScale = Vector3.one;
                    }
                }
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var arr = r.sharedMaterials;
                    for (int k = 0; k < arr.Length; k++)
                    {
                        if (arr[k] && arr[k].shader && arr[k].shader.name.StartsWith("Universal Render Pipeline")) continue;
                        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); var t = arr[k] ? GMCoreBuild.SourceTexture(arr[k]) : null; if (t) m.SetTexture("_BaseMap", t); m.SetFloat("_Smoothness", 0.2f); arr[k] = m;
                    }
                    r.sharedMaterials = arr;
                }
                Bake(go);
                var b = new Bounds(go.transform.position, Vector3.zero); foreach (var r in go.GetComponentsInChildren<Renderer>()) if (r.enabled) b.Encapsulate(r.bounds);
                lines.Add($"{i + 1} (row {i / perRow + 1}, col {i % perRow + 1}): {label} height {b.size.y:0.00} m, humanoid {(a && a.avatar && a.avatar.isHuman)}");
            }
            foreach (var pl in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (pl.name == "Plane") pl.enabled = false;
            cam.orthographic = true; cam.orthographicSize = Mathf.Max(1.8f * nr, perRow * 3f / 2f / ((float)rt.width / rt.height));
            cam.transform.position = new Vector3((perRow - 1) * 1.5f, 1.15f - (nr - 1) * 1.8f, -20f); cam.transform.rotation = Quaternion.identity;
            Save(cam, rt, "candidates");
            File.WriteAllLines(Path.Combine(Out, "candidates.txt"), lines);
        }

        // ------------------------------------------------------------------ stage (as GMCorePreview)

        static Camera Stage(int w, int h, out RenderTexture rt)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.5f; sun.color = new Color(1f, 0.92f, 0.85f);
            sun.transform.rotation = Quaternion.Euler(35, -20, 0);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.53f, 0.56f);
            var cam = new GameObject("cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.16f, 0.13f, 0.15f);
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            return cam;
        }

        static void Bake(GameObject root)
        {
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr.enabled) continue;
                var go = new GameObject("baked_" + smr.name);
                var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = new Mesh();
                go.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
                smr.BakeMesh(mf.sharedMesh, true);
                go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                smr.enabled = false;
            }
        }

        static void Save(Camera cam, RenderTexture rt, string file)
        {
            cam.Render(); var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(Out, file + ".png"), t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }
    }
}
