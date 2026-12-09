using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using Gravemarch.CoreEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

/// Enemy-variant mockups (2026-12-05, docs/briefs/demon_fields_and_roster.md section D). Images only: every body is
/// assembled in an unsaved scene from owned prefabs, Sidekick part meshes (rebound by bone name onto a preset's rig,
/// as HeroBody does) and shipped colourway / Sidekick preset materials. Nothing is saved into Assets.
///   RosterMockups.Run  -> Logs/roster/mockups/_work/strip_*.png|json (sheets: Logs/roster/mockups/make_mockups.py)
/// Env GM_MOCKUPS = comma list of renders to run (probe,1..12); empty = all.
public static class RosterMockups
{
    const string Out = "Logs/roster/mockups/_work";
    const string S = "Assets/Synty/";
    const string DF = S + "PolygonDarkFantasy/Prefabs/", DK = S + "PolygonDarkFortress/Prefabs/", DR = S + "PolygonDungeonRealms/Prefabs/", FR = S + "PolygonFantasyRivals/Prefabs/";
    const string SKC = S + "SidekickCharacters/";
    const string DRA = DR + "Characters/Attachments/", DFA = DF + "Characters/Attachments/", DKA = DK + "Characters/Chr_Attach/";
    const string DRW = DR + "Weapons/", DFW = DF + "Weapons/", DKW = DK + "Weapons/", FRW = FR + "Weapons/";
    const string KI = "Assets/Kevin Iglesias/Human Animations/Animations/Male/";
    const string PoleIdle = KI + "Combat/Polearm/HumanM@CombatIdlePolearm01.fbx";
    static readonly List<string> log = new();
    static void L(string s) { log.Add(s); Debug.Log("[Mockups] " + s); }

    class Body
    {
        public GameObject go; public Animator a; public string name, code, body, colour, note = ""; public float h;
    }
    [Serializable] class Lab { public string name, code, body, colour, note; public float h, x, top; }
    [Serializable] class Strip { public string id, title; public int w, hgt; public bool crowd; public Lab[] labs; }

    // ------------------------------------------------------------------ loading and cleaning

    static T Load<T>(string p) where T : Object
    {
        var o = AssetDatabase.LoadAssetAtPath<T>(p);
        if (!o) throw new FileNotFoundException("missing " + p);
        return o;
    }

    static void Clean(GameObject root)
    {
        foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
        {
            var lods = group.GetLODs();
            if (lods.Length > 0)
                foreach (var r in lods.Skip(1).SelectMany(l => l.renderers).Except(lods[0].renderers)) if (r) r.enabled = false;
            Object.DestroyImmediate(group);
        }
        foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true)) ps.gameObject.SetActive(false);
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer) continue;
            if (r.enabled && r.gameObject.activeInHierarchy) continue;
            var f = r.GetComponent<MeshFilter>();
            Object.DestroyImmediate(r);
            if (f) Object.DestroyImmediate(f);
        }
    }

    static Animator Rig(GameObject model)
    {
        var a = model.GetComponentInChildren<Animator>(true);
        if (!a) a = model.AddComponent<Animator>();
        if (!a.avatar || !a.avatar.isValid || !a.avatar.isHuman)
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!r.sharedMesh) continue;
                var av = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(r.sharedMesh)).OfType<Avatar>().FirstOrDefault(v => v.isValid && v.isHuman);
                if (av) { a.avatar = av; break; }
            }
        if (!a.avatar || !a.avatar.isHuman) L("  not humanoid: " + model.name);
        a.enabled = true; a.runtimeAnimatorController = null; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return a;
    }

    static string MatNames(GameObject go) => string.Join(", ", go.GetComponentsInChildren<Renderer>(true)
        .Where(r => r is SkinnedMeshRenderer).SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name).Distinct().Take(3));

    static Body Today(string key, float scale, string clip, string name, string code, string body, string note = "today")
    {
        var m = Library.GetModel(key);
        if (m == null || !m.prefab) throw new FileNotFoundException("Library model " + key);
        var go = Object.Instantiate(m.prefab); go.name = key; go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Clean(go);
        var b = new Body { go = go, a = go.GetComponentInChildren<Animator>(true), name = name, code = code, body = body, note = note };
        if (b.a) { b.a.enabled = true; b.a.runtimeAnimatorController = null; b.a.applyRootMotion = false; b.a.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
        b.colour = MatNames(go);
        if (clip != null) Pose(b, clip);
        go.transform.localScale = Vector3.one * scale;
        return b;
    }

    static Body Raw(string path, string name, string code, string body, bool stripAttach = false)
    {
        var go = Object.Instantiate(Load<GameObject>(path)); go.name = Path.GetFileNameWithoutExtension(path);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Clean(go);
        if (stripAttach)
            foreach (var r in go.GetComponentsInChildren<Renderer>(true).ToList())
                if (r && r.name.Contains("_Attach_")) { L("  strip " + r.name); Object.DestroyImmediate(r.gameObject); }
        var b = new Body { go = go, a = Rig(go), name = name, code = code, body = body ?? go.name };
        b.colour = MatNames(go);
        return b;
    }

    // ------------------------------------------------------------------ Sidekick assembly

    static Dictionary<string, string> parts;
    static string PartPath(string name)
    {
        if (parts == null)
        {
            parts = new Dictionary<string, string>();
            foreach (var g in AssetDatabase.FindAssets("SK_", new[] { SKC + "Resources/Meshes" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) parts[Path.GetFileNameWithoutExtension(p)] = p;
            }
        }
        return parts.TryGetValue(name, out var r) ? r : null;
    }
    static string Find(string file) => Directory.GetFiles(SKC + "Characters", file, SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).FirstOrDefault()
        ?? throw new FileNotFoundException(file);
    static List<string> SkParts(string preset) => File.ReadAllLines(Find(preset + ".sk"))
        .Where(l => l.TrimStart().StartsWith("- Name:")).Select(l => l.Split(':')[1].Trim()).ToList();
    static string Code(string n) { var m = Regex.Match(n, @"_\d\d([A-Z]{4})_"); return m.Success ? m.Groups[1].Value : n; }
    static Material SkMat(string preset) => Load<Material>(Find(preset + ".mat"));

    /// over: part code (TORS, AHED, ...) -> part name ("" removes the slot). Short names "FANT_SKTN_01_17HIPS" get SK_ and the suffix.
    static Body Bake(string rigPreset, string partsPreset, string matPreset, Dictionary<string, string> over, string name, string code, string body)
    {
        var go = Object.Instantiate(Load<GameObject>(Find(rigPreset + ".prefab"))); go.name = name;
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(smr);
        var bones = new Dictionary<string, Transform>();
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (!bones.ContainsKey(t.name)) bones[t.name] = t;
        string suffix = rigPreset.StartsWith("Skeleton") ? "_SN01" : "_HU01";
        var list = new Dictionary<string, string>();
        foreach (var n in SkParts(partsPreset)) list[Code(n)] = n;
        if (over != null)
            foreach (var kv in over)
            {
                if (string.IsNullOrEmpty(kv.Value)) list.Remove(kv.Key);
                else list[kv.Key] = kv.Value.StartsWith("SK_") ? kv.Value : "SK_" + kv.Value + suffix;
            }
        var mat = SkMat(matPreset);
        foreach (var n in list.Values)
        {
            var p = PartPath(n);
            if (p == null) { L("  MISSING part " + n); continue; }
            var inst = Object.Instantiate(Load<GameObject>(p));
            foreach (var s in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!s.sharedMesh) continue;
                // bones the preset rig lacks (cloth, chains, dangles) are copied over from the part's own rig, under their mapped parent
                Transform MapBone(Transform src)
                {
                    if (!src) return go.transform;
                    if (bones.TryGetValue(src.name, out var t)) return t;
                    var parent = MapBone(src.parent);
                    var nt = new GameObject(src.name).transform; nt.SetParent(parent, false);
                    nt.SetLocalPositionAndRotation(src.localPosition, src.localRotation); nt.localScale = src.localScale;
                    bones[src.name] = nt; return nt;
                }
                int miss = s.bones.Count(b => b && !bones.ContainsKey(b.name));
                var nb = s.bones.Select(b => b ? MapBone(b) : go.transform).ToArray();
                if (miss > 0) L($"  {n}: {miss} bones copied from the part's rig");
                var r = new GameObject(n).AddComponent<SkinnedMeshRenderer>();
                r.transform.SetParent(go.transform, false);
                r.sharedMesh = s.sharedMesh; r.bones = nb;
                r.rootBone = s.rootBone && bones.TryGetValue(s.rootBone.name, out var rb) ? rb : nb.FirstOrDefault();
                r.sharedMaterials = Enumerable.Repeat(mat, Mathf.Max(1, s.sharedMesh.subMeshCount)).ToArray();
                r.updateWhenOffscreen = true;
                for (int k = 0; k < s.sharedMesh.blendShapeCount; k++) r.SetBlendShapeWeight(k, s.GetBlendShapeWeight(k));
            }
            Object.DestroyImmediate(inst);
        }
        var b0 = new Body { go = go, a = Rig(go), name = name, code = code, body = body, colour = matPreset + " colour map" };
        return b0;
    }

    static Dictionary<string, string> O(params string[] kv)
    {
        var d = new Dictionary<string, string>();
        for (int i = 0; i + 1 < kv.Length; i += 2) d[kv[i]] = kv[i + 1];
        return d;
    }

    /// A shipped Sidekick preset material on every skinned part (another preset's colour map).
    static void SkRecolour(Body b, string preset)
    {
        var m = SkMat(preset);
        foreach (var r in b.go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray();
        b.colour = preset + " colour map";
    }

    // ------------------------------------------------------------------ colourways (shipped Alts materials)

    static readonly Regex CW = new(@"^(PolygonDarkFantasy_|PolygonDarkFortress_Mat_|PolygonDungeonRealms_|FantasyRivals_)(0\d)_([A-D])(?: \d+)?$");
    static string Letter(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials) { if (!m) continue; var mm = CW.Match(m.name); if (mm.Success) return mm.Groups[3].Value; }
        return "?";
    }
    static string Colourway(GameObject go, string letter, bool skinnedOnly = false)
    {
        var used = new SortedSet<string>();
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (skinnedOnly && !(r is SkinnedMeshRenderer)) continue;
            var mats = r.sharedMaterials; bool ch = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                var mm = CW.Match(mats[i].name); if (!mm.Success) continue;
                string pre = mm.Groups[1].Value;
                string folder = pre == "PolygonDarkFantasy_" ? "PolygonDarkFantasy" : pre == "PolygonDarkFortress_Mat_" ? "PolygonDarkFortress" : pre == "PolygonDungeonRealms_" ? "PolygonDungeonRealms" : "PolygonFantasyRivals";
                var path = $"{S}{folder}/Materials/Alts/{pre}{mm.Groups[2].Value}_{letter}.mat";
                var nm = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (nm) { mats[i] = nm; ch = true; used.Add(nm.name); } else L("  no colourway " + path);
            }
            if (ch) r.sharedMaterials = mats;
        }
        return used.Count > 0 ? string.Join(", ", used) : "no shipped colourway material";
    }

    // ------------------------------------------------------------------ weapons and attachments

    static void StripSocket(Body b)
    {
        foreach (var t in b.go.GetComponentsInChildren<Transform>(true).Where(t => t.name == "R35_HandheldSocket" || t.name.StartsWith("SM_Wep_")).ToList()) if (t) Object.DestroyImmediate(t.gameObject);
    }
    static void StripNamed(Body b, string part)
    {
        foreach (var r in b.go.GetComponentsInChildren<Renderer>(true).ToList()) if (r && r.name.Contains(part)) Object.DestroyImmediate(r.gameObject);
    }

    /// Seated in the bind pose by Core's enemy grip (GMCoreBuild), parented to the right hand.
    static Transform Hand(Body b, string path, float frac = -1f)
    {
        var src = Load<GameObject>(path);
        var hand = b.a.GetBoneTransform(HumanBodyBones.RightHand);
        if (!hand) { L("  no right hand on " + b.name); return null; }
        Vector3 p; Quaternion r; string info;
        if (frac < 0f) GMCoreBuild.SeatEnemySword(b.a, src, out p, out r, out info);
        else GMCoreBuild.SeatHaftedLong(b.a, src, frac, out p, out r, out info);
        var slot = new GameObject("Wep_" + src.name).transform;
        slot.SetParent(hand, false); slot.SetLocalPositionAndRotation(p, r); slot.localScale = src.transform.localScale;
        var v = Object.Instantiate(src, slot); v.transform.localPosition = Vector3.zero; v.transform.localRotation = Quaternion.identity; v.transform.localScale = Vector3.one;
        foreach (var an in v.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(an);
        Clean(v);
        L($"  {b.name}: {src.name} -> {info}");
        return slot;
    }

    static void Attach(Body b, string path, HumanBodyBones bone = HumanBodyBones.Head)
    {
        var t = b.a.GetBoneTransform(bone);
        if (!t) { L("  no bone " + bone + " on " + b.name); return; }
        var g = Object.Instantiate(Load<GameObject>(path), t);
        g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one;
        Clean(g);
    }

    /// After pose and scale: a shield on the left forearm, face out, long axis up (GMGearSurvey.Shield).
    static void ShieldOn(Body b, string path)
    {
        var la = b.a.GetBoneTransform(HumanBodyBones.LeftLowerArm); var lh = b.a.GetBoneTransform(HumanBodyBones.LeftHand);
        var w = Object.Instantiate(Load<GameObject>(path)); Clean(w);
        var mf = w.GetComponentInChildren<MeshFilter>(true); if (!mf || !mf.sharedMesh) return;
        float s = b.go.transform.localScale.x;
        w.transform.localScale = Vector3.one * s;
        var bb = mf.sharedMesh.bounds; var sz = bb.size;
        Vector3 outward = -b.go.transform.right, up = Vector3.up;
        Quaternion rot; float thin;
        if (sz.z <= sz.x && sz.z <= sz.y) { rot = Quaternion.LookRotation(outward, up); thin = sz.z; }
        else if (sz.x <= sz.y) { rot = Quaternion.LookRotation(Vector3.Cross(outward, up), up); thin = sz.x; }
        else { rot = Quaternion.LookRotation(up, outward); thin = sz.y; }
        w.transform.rotation = rot;
        var centre = Vector3.Lerp(la.position, lh.position, 0.45f) + outward * (thin * s * 0.5f + 0.05f * s);
        w.transform.position += centre - mf.transform.TransformPoint(bb.center);
        w.transform.SetParent(la, true);
    }

    static Bounds RendBounds(GameObject g)
    {
        var b = new Bounds(); bool first = true;
        foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        return b;
    }

    /// After pose and scale: a prop carried on the back. horizontal: long axis across the shoulders.
    static void Carry(Body b, string path, float span, bool horizontal, float topAboveBody)
    {
        var body = Measure(b.go, false);
        var chest = b.a.GetBoneTransform(HumanBodyBones.Chest) ?? b.a.GetBoneTransform(HumanBodyBones.Spine);
        var g = Object.Instantiate(Load<GameObject>(path)); Clean(g); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var pb = RendBounds(g); var sz = pb.size;
        int longest = sz.x >= sz.y && sz.x >= sz.z ? 0 : sz.y >= sz.z ? 1 : 2;
        var from = longest == 0 ? Vector3.right : longest == 1 ? Vector3.up : Vector3.forward;
        var to = horizontal ? b.go.transform.right : Vector3.up;
        g.transform.rotation = Quaternion.FromToRotation(from, to);
        if (!horizontal && longest == 1) g.transform.rotation = Quaternion.LookRotation(b.go.transform.forward, Vector3.up);
        g.transform.localScale = Vector3.one * (span / Mathf.Max(0.01f, sz[longest]));
        pb = RendBounds(g);
        var target = new Vector3(chest.position.x, body.max.y + topAboveBody - pb.extents.y, body.min.z - pb.extents.z + 0.12f * b.go.transform.localScale.x);
        g.transform.position += target - pb.center;
        g.transform.SetParent(chest, true);
    }

    /// A pole standard: the pole seated as a hafted weapon, a banner hung on its top (after pose and scale).
    static void BannerOnPole(Body b, Transform pole, string banner, float height)
    {
        var pbnd = RendBounds(pole.gameObject);
        var g = Object.Instantiate(Load<GameObject>(banner)); Clean(g); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var bb = RendBounds(g); var sz = bb.size;
        // face the camera side (body forward), thin axis along forward
        if (sz.x < sz.z) g.transform.rotation = Quaternion.Euler(0, 90, 0);
        g.transform.rotation = b.go.transform.rotation * g.transform.rotation;
        g.transform.localScale = Vector3.one * (height / Mathf.Max(0.01f, sz.y));
        bb = RendBounds(g);
        var top = pbnd.max.y - 0.12f * b.go.transform.localScale.x;
        var target = new Vector3(pbnd.center.x, top - bb.extents.y, pbnd.center.z) + b.go.transform.forward * (bb.extents.z + 0.04f);
        g.transform.position += target - bb.center;
        g.transform.SetParent(pole, true);
    }

    /// After pose and scale: a pole stood upright in the right fist, its foot on the ground, its top at `top` metres.
    static Transform Standard(Body b, string path, float top)
    {
        var hand = b.a.GetBoneTransform(HumanBodyBones.RightHand);
        var g = Object.Instantiate(Load<GameObject>(path)); Clean(g); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var pb = RendBounds(g); var sz = pb.size;
        int longest = sz.x >= sz.y && sz.x >= sz.z ? 0 : sz.y >= sz.z ? 1 : 2;
        var from = longest == 0 ? Vector3.right : longest == 1 ? Vector3.up : Vector3.forward;
        g.transform.rotation = Quaternion.FromToRotation(from, Vector3.up);
        float ground = Measure(b.go, false).min.y;
        g.transform.localScale = Vector3.one * ((top - 0.05f) / Mathf.Max(0.01f, sz[longest]));
        pb = RendBounds(g);
        var fist = hand.position + (hand.position - b.a.GetBoneTransform(HumanBodyBones.RightLowerArm).position).normalized * 0.06f * b.go.transform.localScale.x;
        var target = new Vector3(fist.x, ground + 0.05f + pb.extents.y, fist.z);
        g.transform.position += target - pb.center;
        g.transform.SetParent(hand, true);
        return g.transform;
    }

    // ------------------------------------------------------------------ pose, measure, scale

    static AnimationClip Clip(string key)
    {
        if (key.EndsWith(".fbx")) return AssetDatabase.LoadAllAssetsAtPath(key).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
        return Library.AnimClip(key) ?? Library.AnimClip("e_idle");
    }

    static void Pose(Body b, string key, float t01 = 0.3f)
    {
        var a = b.a; if (!a || !a.avatar) return;
        var clip = Clip(key); if (!clip) { L("  no clip " + key); return; }
        a.enabled = true; a.runtimeAnimatorController = null; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        a.Rebind();
        var g = PlayableGraph.Create("mock"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
        p.SetTime(clip.length * t01); g.Evaluate(0); g.Destroy();
    }

    /// World bounds from CPU-skinned vertices (RosterRender's way) plus, with rigid, the rigid meshes.
    static Bounds Measure(GameObject go, bool rigid)
    {
        var b = new Bounds(); bool any = false;
        void Add(Vector3 p) { if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p); }
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (!r || !r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (r is SkinnedMeshRenderer smr && smr.sharedMesh)
            {
                var mesh = smr.sharedMesh; var bw = mesh.boneWeights; var bp = mesh.bindposes; var bones = smr.bones; var v = mesh.vertices;
                if (bw.Length == v.Length && bones.Length > 0)
                {
                    var mats = new Matrix4x4[bones.Length];
                    for (int k = 0; k < bones.Length; k++) mats[k] = (bones[k] ? bones[k].localToWorldMatrix : smr.transform.localToWorldMatrix) * (k < bp.Length ? bp[k] : Matrix4x4.identity);
                    for (int i = 0; i < v.Length; i += 3) { var w = bw[i]; Add(mats[Mathf.Min(w.boneIndex0, mats.Length - 1)].MultiplyPoint3x4(v[i])); }
                }
                else foreach (var t in bones) if (t) Add(t.position);
            }
            else if (rigid && r is MeshRenderer) { Add(r.bounds.min); Add(r.bounds.max); }
        }
        if (!any) foreach (var r in go.GetComponentsInChildren<Renderer>()) { Add(r.bounds.min); Add(r.bounds.max); }
        return b;
    }

    static void ScaleTo(Body b, float height)
    {
        float h = Measure(b.go, false).size.y;
        if (h > 0.01f) b.go.transform.localScale *= height / h;
    }
    static void Scale(Body b, float s) => b.go.transform.localScale = Vector3.one * s;

    // ------------------------------------------------------------------ stage and shots

    static Camera cam; static UniversalAdditionalCameraData camData; static GameObject back, ground;
    static readonly Vector3 Dir = new Vector3(Mathf.Sin(32f * Mathf.Deg2Rad), 0.16f, Mathf.Cos(32f * Mathf.Deg2Rad)).normalized;

    static Texture2D Backdrop()
    {
        const int N = 256; var t = new Texture2D(N, N, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
        var c0 = new Color(0.215f, 0.190f, 0.170f); var c1 = new Color(0.045f, 0.040f, 0.038f);
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float dx = (x - N * 0.5f) / (N * 0.5f), dy = (y - N * 0.56f) / (N * 0.5f);
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / 1.05f);
                t.SetPixel(x, y, Color.Lerp(c0, c1, Mathf.SmoothStep(0, 1, d)));
            }
        t.Apply(); return t;
    }

    static void DirLight(string n, Color c, float i, Vector3 fromSubjectToLight, bool shadows)
    {
        var l = new GameObject(n).AddComponent<Light>(); l.type = LightType.Directional; l.color = c; l.intensity = i;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None; l.transform.rotation = Quaternion.LookRotation(-fromSubjectToLight.normalized);
    }

    static void NewStage()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);   // never saved
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.30f, 0.28f, 0.27f); RenderSettings.fog = false; RenderSettings.skybox = null;
        DirLight("Key", new Color(1f, 0.90f, 0.78f), 1.7f, new Vector3(-0.55f, 0.75f, 0.85f), true);
        DirLight("Fill", new Color(0.86f, 0.88f, 0.95f), 0.55f, new Vector3(0.9f, 0.25f, 0.5f), false);
        DirLight("Rim", new Color(1f, 0.86f, 0.70f), 1.1f, new Vector3(0.35f, 0.6f, -1f), false);
        cam = new GameObject("MockCam").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.045f, 0.040f, 0.038f);
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f; cam.allowHDR = true;
        camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); camData.renderPostProcessing = true; camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var backMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); backMat.SetTexture("_BaseMap", Backdrop()); backMat.SetColor("_BaseColor", Color.white);
        back = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(back.GetComponent<Collider>());
        back.GetComponent<Renderer>().sharedMaterial = backMat; back.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        ground = null;
    }

    static bool warmed;
    static void Shot(string path, int w, int h)
    {
        if (!warmed) { warmed = true; for (int i = 0; i < 2; i++) Shot(Path.Combine(Out, "_warm.png"), 256, 256); File.Delete(Path.Combine(Out, "_warm.png")); }
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); rt.Release(); Object.DestroyImmediate(rt);
    }

    /// Bodies stand in a row on one ground line, seen orthographic from the roster's three-quarter view; colour shot,
    /// key shot (for the black shapes) and label positions.
    static void Row(string id, string title, List<Body> bodies, float gap = 0.5f, int H = 900)
    {
        bodies = bodies.Where(b => b != null && b.go).ToList();
        if (bodies.Count == 0) { L("EMPTY " + id); return; }
        foreach (var b in bodies) EvalConstraints(b.go);
        var rot = Quaternion.LookRotation(-Dir);
        var right = rot * Vector3.right; var flat = new Vector3(right.x, 0, right.z).normalized;
        float x = 0;
        foreach (var b in bodies)
        {
            var body = Measure(b.go, false);
            b.go.transform.position += Vector3.up * -body.min.y;
            b.h = body.size.y;
            var all = Measure(b.go, true);
            float lo = float.MaxValue, hi = float.MinValue;
            for (int c = 0; c < 8; c++)
            {
                var p = all.center + Vector3.Scale(all.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                float d = Vector3.Dot(p, flat); lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d);
            }
            b.go.transform.position += flat * (x - lo);
            x += (hi - lo) + gap;
        }
        var tot = new Bounds(); bool first = true;
        foreach (var b in bodies) { var m = Measure(b.go, true); if (first) { tot = m; first = false; } else tot.Encapsulate(m); }
        float mx = 0, myTop = 0, myBot = 0;
        for (int c = 0; c < 8; c++)
        {
            var p = tot.center + Vector3.Scale(tot.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
            var q = Quaternion.Inverse(rot) * (p - tot.center);
            mx = Mathf.Max(mx, Mathf.Abs(q.x)); myTop = Mathf.Max(myTop, q.y); myBot = Mathf.Min(myBot, q.y);
        }
        float halfH = (myTop - myBot) * 0.5f * 1.1f + 0.15f, halfW = mx * 1.03f + 0.3f;
        var centre = tot.center + rot * new Vector3(0, (myTop + myBot) * 0.5f, 0);
        int W = Mathf.RoundToInt(H * halfW / halfH);
        if (W > 3600) { H = Mathf.RoundToInt(H * 3600f / W); W = 3600; }
        cam.orthographic = true; cam.orthographicSize = halfH; cam.aspect = (float)W / H;
        cam.transform.SetPositionAndRotation(centre + Dir * 80f, rot);
        back.SetActive(true);
        back.transform.position = centre - Dir * (tot.extents.magnitude + 6f);
        back.transform.rotation = Quaternion.LookRotation(-Dir);
        back.transform.localScale = new Vector3(halfW * 2.6f, halfH * 2.6f, 1f);
        Shot(Path.Combine(Out, $"strip_{id}.png"), W, H);
        // key shot: pure green background, no backdrop, no post
        back.SetActive(false); var bg = cam.backgroundColor; cam.backgroundColor = new Color(0, 1, 0); camData.renderPostProcessing = false; cam.allowHDR = false;
        Shot(Path.Combine(Out, $"strip_{id}_key.png"), W, H);
        back.SetActive(true); cam.backgroundColor = bg; camData.renderPostProcessing = true; cam.allowHDR = true;
        var labs = new List<Lab>();
        foreach (var b in bodies)
        {
            var m = Measure(b.go, true);
            var vp = cam.WorldToViewportPoint(new Vector3(m.center.x, m.max.y, m.center.z));
            labs.Add(new Lab { name = b.name, code = b.code, body = b.body, colour = b.colour, note = b.note, h = b.h, x = vp.x * W, top = (1 - vp.y) * H });
            L($"{id}: {b.name} [{b.code}] {b.body} | {b.colour} | body {b.h:0.00} m | scale {b.go.transform.localScale.x:0.00}");
        }
        File.WriteAllText(Path.Combine(Out, $"strip_{id}.json"), JsonUtility.ToJson(new Strip { id = id, title = title, w = W, hgt = H, labs = labs.ToArray() }, true));
        foreach (var b in bodies) Object.DestroyImmediate(b.go);
    }

    /// Camera-C-like view (pitch 37, FOV 58, about 16 m) of a crowd on a plain dark ground.
    /// Core's weapon sockets follow the hand through a ParentConstraint, which does not run in a batch editor: apply it once.
    static void EvalConstraints(GameObject go)
    {
        foreach (var pc in go.GetComponentsInChildren<ParentConstraint>(true))
        {
            if (pc.sourceCount == 0) continue; var src = pc.GetSource(0).sourceTransform; if (!src) continue;
            pc.transform.SetPositionAndRotation(src.TransformPoint(pc.GetTranslationOffset(0)), src.rotation * Quaternion.Euler(pc.GetRotationOffset(0)));
        }
    }

    static void Crowd(string id, string title, List<Body> bodies, int seed)
    {
        var rnd = new System.Random(seed);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        var spots = new List<Vector3>();
        int guard = 0;
        while (spots.Count < bodies.Count && guard++ < 5000)
        {
            var p = new Vector3(R(-5.2f, 5.2f), 0, R(-3.6f, 3.6f));
            if (spots.All(s => (s - p).sqrMagnitude > 1.05f * 1.05f)) spots.Add(p);
        }
        foreach (var b in bodies) EvalConstraints(b.go);
        for (int i = 0; i < bodies.Count && i < spots.Count; i++)
        {
            var b = bodies[i]; var body = Measure(b.go, false);
            b.go.transform.position = spots[i] + Vector3.up * -body.min.y;
            b.go.transform.rotation = Quaternion.Euler(0, R(-35f, 35f), 0);
        }
        if (!ground)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane); Object.DestroyImmediate(ground.GetComponent<Collider>());
            var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.075f, 0.068f, 0.062f)); gm.SetFloat("_Smoothness", 0.08f);
            ground.GetComponent<Renderer>().sharedMaterial = gm; ground.transform.localScale = Vector3.one * 40f;
        }
        ground.SetActive(true); back.SetActive(false);
        var target = new Vector3(0, 0.9f, 0);
        cam.orthographic = false; cam.fieldOfView = 58f; cam.aspect = 16f / 9f;
        var crot = Quaternion.Euler(37f, 180f, 0f);
        cam.transform.SetPositionAndRotation(target - crot * Vector3.forward * 14f, crot);
        Shot(Path.Combine(Out, $"strip_{id}.png"), 1920, 1080);
        File.WriteAllText(Path.Combine(Out, $"strip_{id}.json"), JsonUtility.ToJson(new Strip { id = id, title = title, w = 1920, hgt = 1080, crowd = true, labs = new Lab[0] }, true));
        L($"{id}: crowd of {bodies.Count}, camera pitch 37, FOV 58, 14 m to the crowd centre");
        foreach (var b in bodies) Object.DestroyImmediate(b.go);
        ground.SetActive(false); back.SetActive(true);
    }

    static Body Try(string what, Func<Body> f)
    {
        try { return f(); }
        catch (Exception e) { L("FAILED " + what + ": " + e.Message); return null; }
    }

    static Body Hero()
    {
        try
        {
            var holder = new GameObject("HeroHolder");
            var hb = HeroBody.Create(holder.transform, new HeroLook(), 0, true);
            var b = new Body { go = holder, a = hb.animator, name = "Hero (plain, for scale)", code = "hero", body = "HeroBody (Sidekick human)", colour = "hero" };
            foreach (var mb in holder.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
            Pose(b, "k_idle");
            return b;
        }
        catch (Exception e)
        {
            L("hero via HeroBody failed (" + e.Message + "); FantasyKnights_03 preset for scale");
            var b = Raw(Find("FantasyKnights_03.prefab"), "Hero stand-in (FantasyKnights_03)", "hero", "FantasyKnights_03 preset");
            Pose(b, "k_idle"); return b;
        }
    }

    // ------------------------------------------------------------------ the renders

    static readonly string[] Bare = { "TORS", "AUPL", "AUPR", "ALWL", "ALWR", "HNDL", "HNDR", "HIPS", "LEGL", "LEGR", "FOTL", "FOTR" };

    static Body Probe(string rig, string parts, string mat, string code, string part)
    {
        var b = Bake(rig, parts, mat, O(code, part), part.Replace("FANT_", ""), part, rig);
        Pose(b, "e_idle"); return b;
    }

    static void RenderProbe()
    {
        var a = new List<Body>();
        for (int i = 1; i <= 9; i++) a.Add(Try("ahed", () => Probe("SkeletonSpecies_01", "SkeletonSpecies_01", "FantasySkeletons_01", "AHED", $"FANT_SKTN_0{i}_22AHED")));
        Row("probe_sktn_ahed", "probe: skeleton head pieces", a);
        a = new List<Body>();
        for (int i = 1; i <= 7; i++) a.Add(Try("tors", () => Probe("SkeletonSpecies_01", "SkeletonSpecies_01", "FantasySkeletons_01", "TORS", $"FANT_SKTN_0{i}_10TORS")));
        for (int i = 1; i <= 7; i++) a.Add(Try("abac", () => Probe("SkeletonSpecies_01", "SkeletonSpecies_01", "FantasySkeletons_01", "ABAC", $"FANT_SKTN_0{i}_24ABAC")));
        Row("probe_sktn_tors_abac", "probe: skeleton torsos and back pieces", a);
        a = new List<Body>();
        for (int i = 1; i <= 5; i++) a.Add(Try("hips", () => Probe("SkeletonSpecies_01", "SkeletonSpecies_01", "FantasySkeletons_01", "HIPS", $"FANT_SKTN_0{i}_17HIPS")));
        for (int i = 1; i <= 5; i++) a.Add(Try("ashl", () => Probe("SkeletonSpecies_01", "SkeletonSpecies_01", "FantasySkeletons_01", "ASHL", $"FANT_SKTN_0{i}_29ASHL")));
        Row("probe_sktn_hips_ashl", "probe: skeleton hips and left shoulders", a);
        a = new List<Body>();
        for (int i = 1; i <= 5; i++) { int k = i; a.Add(Try("fsmap", () => { var b = Bake("SkeletonSpecies_01", "FantasySkeletons_04", $"FantasySkeletons_0{k}", null, $"FS_04 parts on FS_0{k} map", "map", "FantasySkeletons_04"); Pose(b, "e_idle"); return b; })); }
        for (int i = 1; i <= 6; i++) { int k = i; a.Add(Try("sorcmap", () => { var b = Bake("HumanSpecies_01", "FantasySorcerers_03", $"FantasySorcerers_0{k}", O("AHED", ""), $"Sorc_03 parts on Sorc_0{k} map", "map", "FantasySorcerers_03"); Pose(b, "e_idle"); return b; })); }
        Row("probe_maps", "probe: Sidekick colour maps", a);
        a = new List<Body>();
        for (int i = 1; i <= 6; i++) { int k = i; a.Add(Try("sorctors", () => { var b = Bake("HumanSpecies_01", "HumanSpecies_01", "FantasySorcerers_04", O("TORS", $"FANT_SORC_0{k}_10TORS", "HIPS", $"FANT_SORC_0{k}_17HIPS"), $"SORC_0{k} TORS+HIPS", "probe", "HumanSpecies_01"); Pose(b, "e_idle"); return b; })); }
        for (int i = 1; i <= 8; i++) { int k = i; a.Add(Try("sorcahed", () => { var b = Bake("HumanSpecies_01", "FantasySorcerers_04", "FantasySorcerers_04", O("AHED", $"FANT_SORC_0{k}_22AHED"), $"SORC_0{k} AHED", "probe", "FantasySorcerers_04"); Pose(b, "e_idle"); return b; })); }
        Row("probe_sorc", "probe: sorcerer robes and heads", a);
    }

    static void Render01()
    {
        var sets = new (string key, float s, string clip, string name, string letters, string body)[]
        {
            ("CH_Gargoyle", 1.12f, "r36_aggressive", "Gargoyle", "ABC", "Dark Fantasy SM_Chr_Gargoyle_01"),
            ("CH_Golem", 1.51f, "r36_plain_idle", "Slag Golem", "ABCD", "Fantasy Rivals SM_Chr_BR_ElementalGolem_01"),
            ("CH_Thrall_B", 0.95f, "r36_aggressive", "Cinder Thrall B", "ABC", "Dark Fantasy SM_Chr_Demon_Male_01"),
            ("Behemoth", 1.15f, "r36_aggressive", "Grave Behemoth", "ABC", "Dark Fortress SM_Chr_Behemoth_01"),
            ("Wraith", 1.0f, "r36_casting_idle", "Grave Wraith", "ABC", "Dark Fortress SM_Chr_Wraith_01"),
            ("NecromancerStaff", 1.3f, "r36_casting_idle", "Necromancer", "ABC", "Dark Fortress SM_Chr_Necromancer_01 + staff"),
        };
        int k = 0;
        foreach (var st in sets)
        {
            k++;
            var row = new List<Body>();
            foreach (char c in st.letters)
            {
                var l = c.ToString();
                row.Add(Try(st.key + l, () =>
                {
                    var b = Today(st.key, st.s, st.clip, $"{st.name}: colourway {l}", "colourway " + l, st.body);
                    string now = Letter(b.go);
                    b.colour = Colourway(b.go, l);
                    b.note = now == l ? "today" : "";
                    return b;
                }));
            }
            Row($"01_{k}", st.name, row);
        }
    }

    static void Render02()
    {
        var big = new (string p, string n)[]
        {
            (FR + "Characters/SM_Chr_BR_PigButcher_01.prefab", "Pig Butcher"), (FR + "Characters/SM_Chr_BR_FortGolem_01.prefab", "Fort Golem"),
            (FR + "Characters/SM_Chr_ForestGuardian_01.prefab", "Forest Guardian"), (FR + "Characters/SM_Chr_EvilGod_01.prefab", "Evil God"),
            (FR + "Characters/SM_Chr_BR_Slayer_01.prefab", "Slayer"), (FR + "Characters/SM_Chr_BR_Troll_01.prefab", "Troll"),
            (DK + "Characters/SM_Chr_Plague_Lord_01.prefab", "Plague Lord"),
        };
        var small = new (string p, string n)[]
        {
            (FR + "Characters/SM_Chr_ForestWitch_01.prefab", "Forest Witch"), (DF + "Characters/SM_Chr_Witch_Female_01.prefab", "Witch Female"),
            (DK + "Characters/SM_Chr_Corpse_01.prefab", "Corpse"), (DK + "Characters/SM_Chr_Undead_01.prefab", "Undead 01"),
            (DF + "Characters/SM_Chr_Skeleton_01.prefab", "Skeleton 01 (Dark Fantasy)"), (DR + "Characters/Chr_Skeleton_01.prefab", "Skeleton 01 (Dungeon Realms)"),
            (DR + "Characters/Chr_Nomad_Male_01.prefab", "Nomad Male 01"), (DR + "Characters/Chr_Nomad_Male_02.prefab", "Nomad Male 02"),
            (DR + "Characters/Chr_Nomad_Male_03.prefab", "Nomad Male 03"), (DR + "Characters/Chr_Nomad_Female_01.prefab", "Nomad Female 01"),
            (DR + "Characters/Chr_Nomad_Female_02.prefab", "Nomad Female 02"),
        };
        foreach (var (rows, id) in new[] { (big, "02_1"), (small, "02_2") })
        {
            var row = new List<Body> { Hero() };
            foreach (var (p, n) in rows) row.Add(Try(n, () => { var b = Raw(p, n, "unused", Path.GetFileNameWithoutExtension(p)); Pose(b, "e_idle"); b.note = "scale 1.0 (as shipped)"; return b; }));
            Row(id, id == "02_1" ? "big bodies" : "human-size bodies", row);
        }
    }

    // the new Risen Soldier pool (P-fix 1)
    static Body P(int which, System.Random rnd = null)
    {
        const string SS = "SkeletonSpecies_01";
        Body b; string clip = "e_idle";
        switch (which)
        {
            case 0: b = Today("SkeletonSpecies_01", 1f, clip, "Risen Soldier, bare (kept)", "bare", "SkeletonSpecies_01"); return b;
            case 1:
                b = Bake(SS, SS, "FantasySkeletons_01", O("HIPS", "FANT_SKTN_01_17HIPS", "ALWL", "FANT_SKTN_04_13ALWL", "ALWR", "FANT_SKTN_04_14ALWR", "AFAC", "FANT_SKTN_01_23AFAC"),
                    "Gravecloth levy", "P1", "SkeletonSpecies_01 + FS hips 01, arm wraps 04, face 01");
                Hand(b, DFW + "SM_Wep_Sickle_01.prefab", 0.3f); break;
            case 2:
                b = Bake(SS, SS, "FantasySkeletons_03", O("AHED", "FANT_SKTN_03_22AHED"), "Capped levy", "P2", "SkeletonSpecies_01 + FS head piece 03 (pointed cap)");
                Hand(b, DRW + "SM_Wep_Axe_Small_01.prefab", 0.25f); break;
            case 3:
                b = Bake(SS, SS, "FantasySkeletons_01", O("TORS", "FANT_SKTN_05_10TORS", "AKNL", "FANT_SKTN_03_33AKNL"), "Ragged levy", "P3", "SkeletonSpecies_01 + FS torso 05, knee 03");
                Hand(b, DFW + "SM_Wep_Cleaver_01.prefab", 0.22f); break;
            case 4:
                b = Bake(SS, SS, "FantasySkeletons_03", O("ASHL", "FANT_SKTN_04_29ASHL", "ABAC", "FANT_SKTN_06_24ABAC"), "Yoked levy", "P4", "SkeletonSpecies_01 + FS left shoulder 04, back 06");
                Hand(b, DRW + "SM_Wep_Sword_Small_02.prefab"); break;
            case 5:
                b = Raw(Find("FantasySkeletons_01.prefab"), "FantasySkeletons_01 (unused preset)", "P5", "FantasySkeletons_01 preset");
                Hand(b, DRW + "SM_Wep_Axe_Small_02.prefab", 0.25f); break;
            case 6:
                b = Today("FantasySkeletons_04", 1f, clip, "FantasySkeletons_04 re-coloured", "P-fix 1", "FantasySkeletons_04 preset");
                SkRecolour(b, "FantasySkeletons_03"); b.note = "at 1.85 m"; b.go.transform.localScale = Vector3.one; ScaleTo(b, 1.85f); return b;
            default:
                b = Today("FantasySkeletons_05", 1f, clip, "FantasySkeletons_05 re-coloured", "P-fix 1", "FantasySkeletons_05 preset");
                SkRecolour(b, "FantasySkeletons_01"); return b;
        }
        Pose(b, clip, rnd == null ? 0.3f : (float)rnd.NextDouble());
        return b;
    }

    static void Render03()
    {
        var row = new List<Body>();
        for (int i = 0; i < 8; i++) { int k = i; row.Add(Try("P" + k, () => P(k))); }
        Row("03_1", "the new Risen Soldier pool", row);
        var rnd = new System.Random(305);
        var crowd = new List<Body>();
        for (int i = 0; i < 30; i++)
        {
            int k = i % 8;
            var b = Try("crowd" + i, () => P(k, rnd));
            if (b == null) continue;
            float s = 0.94f + (float)rnd.NextDouble() * 0.12f;
            b.go.transform.localScale *= s;
            crowd.Add(b);
        }
        Crowd("03_2", "crowd of 30 from the new pool", crowd, 37);
    }

    static Body Acolyte(int n)
    {
        var (sorc, map, fac, wep) = n switch
        {
            1 => ("01", "FantasySorcerers_01", "01", DFW + "SM_Wep_Sickle_01.prefab"),
            2 => ("03", "FantasySorcerers_03", "02", DRW + "SM_Wep_Knife_Medium_01.prefab"),
            _ => ("06", "FantasySorcerers_06", "03", DFW + "SM_Wep_Sickle_01.prefab"),
        };
        var b = Bake("HumanSpecies_01", "HumanSpecies_01", map,
            O("TORS", $"FANT_SORC_{sorc}_10TORS", "HIPS", $"FANT_SORC_{sorc}_17HIPS", "AUPL", $"FANT_SORC_{sorc}_11AUPL", "AUPR", $"FANT_SORC_{sorc}_12AUPR",
              "AFAC", $"FANT_SORC_{fac}_23AFAC", "HAIR", ""),
            $"Coven acolyte {n}", "H2", $"HumanSpecies_01 + Sorcerers robe {sorc}, face {fac}, no hood, no staff");
        Hand(b, wep, wep.Contains("Knife") ? -1f : 0.3f);
        Pose(b, "r36_aggressive");
        return b;
    }

    static void Render04()
    {
        var row = new List<Body>
        {
            Try("thrallA", () => Today("CH_Thrall_A", 0.95f, "r36_aggressive", "Cinder Thrall A (today)", "today", "Generic SM_Gen_Chr_Charred_01 + horns")),
            Try("thrallB", () => Today("CH_Thrall_B", 0.95f, "r36_aggressive", "Cinder Thrall B (today)", "today", "Dark Fantasy SM_Chr_Demon_Male_01")),
        };
        for (int i = 1; i <= 3; i++) { int k = i; row.Add(Try("acolyte" + k, () => Acolyte(k))); }
        Row("04_1", "Coven acolyte, three bakes", row);
    }

    static Body Nomad(string nomad, string name, string code, string[] heads, string wep, float frac, string clip)
    {
        var b = Raw(DR + "Characters/" + nomad + ".prefab", name, code, "Dungeon Realms " + nomad + " + " + string.Join(" + ", heads.Select(Path.GetFileNameWithoutExtension).Select(h => h.Replace("SM_Chr_Attach_", ""))), true);
        foreach (var h in heads) Attach(b, h);
        if (wep != null) Hand(b, wep, frac);
        Pose(b, clip);
        Scale(b, 0.95f);
        return b;
    }

    static void Render05()
    {
        var row = new List<Body>
        {
            Try("hurler today", () => Today("CinderHurler", 0.90f, "r36_combat_idle", "Cinder Hurler (today)", "today", "Thrall A body")),
            Try("bt1", () => Nomad("Chr_Nomad_Male_01", "Bound thrall, pick", "H3", new[] { DRA + "SM_Chr_Attach_Mask_01.prefab" }, DRW + "SM_Wep_PickAxe_Large_01.prefab", 0.3f, "r36_aggressive")),
            Try("bt2", () => Nomad("Chr_Nomad_Female_01", "Bound thrall, axe", "H3", new[] { DRA + "SM_Chr_Attach_Headwrap_02.prefab" }, DRW + "SM_Wep_Axe_Small_03.prefab", 0.25f, "r36_aggressive")),
            Try("h1", () => Nomad("Chr_Nomad_Male_02", "Cinder hurler", "H6", new[] { DRA + "SM_Chr_Attach_Hood_01.prefab", DRA + "SM_Chr_Attach_Mask_02.prefab" }, null, 0, "r36_combat_idle")),
            Try("h2", () => Nomad("Chr_Nomad_Male_03", "Cinder hurler", "H6", new[] { DRA + "SM_Chr_Attach_Hood_02.prefab", DRA + "SM_Chr_Attach_Mask_03.prefab" }, null, 0, "r36_combat_idle")),
        };
        Row("05_1", "Bound thrall and Cinder hurler", row);
    }

    static Body Guard(int i, bool halberd)
    {
        var b = Today("GraveGuard", 1f, null, halberd ? "Halberd guard" : "Shield guard", halberd ? "P11" : "P10", "Dark Fantasy SM_Chr_Skeleton_LightArmor_01", "");
        StripSocket(b);
        if (halberd)
        {
            StripNamed(b, "LightArmor_Helmet");
            Attach(b, DKA + $"SM_Chr_Attach_Helmet_0{(i % 3) + 1}.prefab");
            b.body += $" + DK helmet 0{(i % 3) + 1} + halberd 0{(i % 2) + 1}";
            Hand(b, DFW + $"SM_Wep_Halberd_0{(i % 2) + 1}.prefab", 0.35f);
            Pose(b, PoleIdle);
        }
        else
        {
            b.body += $" + its helmet + DR shield 0{i + 1} + sword medium 0{i + 1}";
            Hand(b, DRW + $"SM_Wep_Sword_Medium_0{i + 1}.prefab");
            Pose(b, "k_idle");
        }
        Scale(b, 1.05f);
        if (!halberd) ShieldOn(b, DRW + $"SM_Wep_Shield_0{i + 1}.prefab");
        return b;
    }

    static void Render06()
    {
        var row = new List<Body> { Try("guard today", () => Today("GraveGuard", 1.05f, "k_idle", "Grave Guard (today)", "today", "Dark Fantasy SM_Chr_Skeleton_LightArmor_01 + mace")) };
        for (int i = 0; i < 4; i++) { int k = i; row.Add(Try("p10", () => Guard(k, false))); }
        for (int i = 0; i < 4; i++) { int k = i; row.Add(Try("p11", () => Guard(k, true))); }
        Row("06_1", "Shield guard and Halberd guard, lines of four", row, 0.25f);
    }

    static Body Legion(string code, string letter, int kind)
    {
        var b = Today("CinderLegionary", 1f, null, kind == 0 ? "Legionary" : kind == 1 ? "Shield legionary" : "Halberd legionary", code, "Dark Fantasy SM_Chr_Demon_Male_01 + shoulder", "");
        b.colour = Colourway(b.go, letter);
        StripSocket(b);
        if (kind == 0) { b.body += " + DR large axe 01 (today's axe)"; Hand(b, DRW + "SM_Wep_Axe_Large_01.prefab", 0.22f); Pose(b, "r36_military"); }
        else
        {
            if (kind == 1) { b.body += " + DR shield 05 + sword medium 03"; Hand(b, DRW + "SM_Wep_Sword_Medium_03.prefab"); Pose(b, "k_idle"); }
            else { b.body += " + halberd 02"; Hand(b, DFW + "SM_Wep_Halberd_02.prefab", 0.35f); Pose(b, PoleIdle); }
        }
        Scale(b, 1f);
        if (kind == 1) ShieldOn(b, DRW + "SM_Wep_Shield_05.prefab");
        return b;
    }

    static void Render07()
    {
        var row = new List<Body> { Try("leg today", () => Today("CinderLegionary", 1f, "r36_military", "Cinder Legionary (today)", "today", "Dark Fantasy SM_Chr_Demon_Male_01 + shoulder + large axe")) };
        foreach (var l in new[] { "B", "C" })
            for (int k = 0; k < 3; k++) { int kk = k; string ll = l; row.Add(Try("leg", () => Legion(kk == 0 ? "H8" : kk == 1 ? "H9" : "H10", ll, kk))); }
        Row("07_1", "Legionary set, colourways B and C", row, 0.35f);
    }

    static void Render08()
    {
        var row = new List<Body>
        {
            Try("witch today", () => { var b = Today("AshWitch", 1.3f, "r36_casting_idle", "Ash Witch (today, GM_AshWitch)", "today", "Fantasy Rivals SM_Chr_SpiritDemon_01 + staff"); b.note = "materials: " + MatNames(b.go); return b; }),
            Try("spirit raw", () => { var b = Raw(FR + "Characters/SM_Chr_SpiritDemon_01.prefab", "Spirit Demon as Synty ships it", "shipped", "Fantasy Rivals SM_Chr_SpiritDemon_01"); Pose(b, "r36_casting_idle"); Scale(b, 1.3f); return b; }),
            Try("h21", () =>
            {
                var b = Raw(DF + "Characters/SM_Chr_Witch_Female_01.prefab", "Ash witch on Witch_Female", "H21", "Dark Fantasy SM_Chr_Witch_Female_01 + witch crown + witch hair + DR staff 01", true);
                Attach(b, DFA + "SM_Chr_Attach_Witch_Crown_01.prefab"); Attach(b, DFA + "SM_Chr_Attach_Witch_Hair_01.prefab");
                Hand(b, DRW + "SM_Wep_Staff_01.prefab", 0.35f); Pose(b, "r36_casting_idle"); ScaleTo(b, 2.55f); return b;
            }),
        };
        Row("08_1", "Ash witch: today, the shipped spirit, and Witch_Female", row, 0.6f);
        // close-up of today's witch: what the cut-out looks like
        var w = Try("witch close", () => Today("AshWitch", 1.3f, "r36_casting_idle", "Ash Witch (today), close", "today", "SM_Chr_SpiritDemon_01"));
        if (w != null) { w.note = "materials: " + MatNames(w.go); Row("08_2", "today's Ash Witch, larger", new List<Body> { w }, 0.5f, 1100); }
        // material facts for the index
        foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(FR + "Characters/SM_Chr_SpiritDemon_01.prefab").GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials.Where(m => m))
                L($"08 material: {r.name} -> {m.name} shader {m.shader.name} basecolor {(m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-")} alphaclip {(m.HasProperty("_AlphaClip") ? m.GetFloat("_AlphaClip") : -1)} cutoff {(m.HasProperty("_Alpha_Clip_Threshold") ? m.GetFloat("_Alpha_Clip_Threshold") : -1)} keywords {string.Join(" ", m.shaderKeywords)}");
    }

    static void Render09()
    {
        var row = new List<Body>
        {
            Try("cap", () => Today("BoneCaptain", 1.3f, "r36_menacing", "Bone Captain (today)", "today", "FantasySkeletons_02 + axe + back banner")),
            Try("bb today", () => Today("BoneCaptain", 1.56f, "r36_dramatic", "Banner-bearer (today)", "today", "Bone Captain body at 1.2x")),
            Try("bb new", () =>
            {
                var b = Bake("SkeletonSpecies_01", "FantasySkeletons_01", "FantasySkeletons_01", O("AHED", "FANT_SKTN_07_22AHED", "ABAC", ""),
                    "Banner-bearer, own bake", "P-fix 2", "FantasySkeletons_01 parts, head piece 07, no back piece + DF flag pole + DR banner 03");
                Pose(b, "k_idle"); ScaleTo(b, 2.3f);
                var pole = Standard(b, DF + "Props/SM_Prop_Flag_Pole_01.prefab", 3.05f);
                if (pole) BannerOnPole(b, pole, DR + "Props/SM_Prop_Banner_03.prefab", 1.2f);
                b.note = "STAND-IN pole: DF SM_Prop_Flag_Pole_01 is a standing flag pole with a ground foot, set upright at the right hand. Body 2.3 m, pole top 3.05 m"; return b;
            }),
        };
        Row("09_1", "Banner-bearer beside the Bone Captain", row, 0.6f);
    }

    static Body Bearer(string name, string code, string prop, bool horizontal, string letter)
    {
        var b = Today("Behemoth", 1f, null, name, code, "Dark Fortress SM_Chr_Behemoth_01 + " + Path.GetFileNameWithoutExtension(prop), "");
        b.colour = Colourway(b.go, letter);
        Pose(b, "r36_slumped");
        Scale(b, 1.55f);
        if (horizontal) Carry(b, prop, 2.1f, true, 0.08f); else Carry(b, prop, 1.35f, false, 0.45f);
        return b;
    }

    static void Render10()
    {
        var row = new List<Body>
        {
            Try("tomb", () => Today("TombBearer", 1.55f, "r36_slumped", "Tomb-bearer (today)", "today", "Behemoth + headstone, chain, hammer")),
            Try("bell", () => Bearer("Bell-bearer", "P14", DF + "Props/SM_Prop_Bell_Large_01.prefab", false, "A")),
            Try("coffin", () => Bearer("Coffin-bearer", "P15", DK + "Props/SM_Prop_Coffin_01.prefab", true, "C")),
        };
        Row("10_1", "Three giants from one body", row, 0.7f);
    }

    static void Render11()
    {
        var row = new List<Body>
        {
            Try("fiend", () => Today("CH_Fiend", 1.2f, "r36_aggressive", "Cinder Fiend (today)", "today", "Dark Fantasy SM_Chr_Demon_01")),
            Try("golem", () => Today("CH_Golem", 1.51f, "r36_plain_idle", "Slag Golem (today)", "today", "Fantasy Rivals SM_Chr_BR_ElementalGolem_01")),
            Try("pig", () => { var b = Raw(FR + "Characters/SM_Chr_BR_PigButcher_01.prefab", "Tithe butcher", "H15", "Fantasy Rivals SM_Chr_BR_PigButcher_01 + SM_Wep_PigButcher_01"); Hand(b, FRW + "SM_Wep_PigButcher_01.prefab", 0.22f); Pose(b, "r36_aggressive"); ScaleTo(b, 2.6f); return b; }),
            Try("fort", () => { var b = Raw(FR + "Characters/SM_Chr_BR_FortGolem_01.prefab", "Quarry golem", "H18", "Fantasy Rivals SM_Chr_BR_FortGolem_01 + SM_Wep_FortGolem_01"); Hand(b, FRW + "SM_Wep_FortGolem_01.prefab", 0.22f); Pose(b, "r36_plain_idle"); ScaleTo(b, 3.2f); return b; }),
        };
        Row("11_1", "Ironmaw's own brute and giant", row, 0.7f);
    }

    static Body Lord(string name, string head, string wep, string letter, string clip = "l_idle")
    {
        var b = Raw(DR + "Characters/Chr_Undead_Knight_01.prefab", name, "Lord", "Dungeon Realms Chr_Undead_Knight_01 + " + Path.GetFileNameWithoutExtension(head).Replace("SM_Chr_Attach_Undead_Knight_", "") + " + " + Path.GetFileNameWithoutExtension(wep).Replace("SM_Wep_", ""), true);
        Attach(b, head);
        if (letter != null) b.colour = Colourway(b.go, letter);
        Hand(b, wep, wep.Contains("Mace") ? 0.2f : -1f);
        Pose(b, clip); ScaleTo(b, 2.4f);
        return b;
    }

    static void Render12()
    {
        var row = new List<Body>
        {
            Try("cap", () => Today("BoneCaptain", 1.3f, "r36_menacing", "Bone Captain (captain)", "today", "FantasySkeletons_02")),
            Try("lord today", () => Today("Lord", 1.1f, "l_idle", "Pale Lord (today)", "today", "Chr_Undead_Knight_01 + helmet")),
            Try("vael", () => Lord("Vael Marrowcrown", DRA + "SM_Chr_Attach_Undead_Knight_Crown_01.prefab", DRW + "SM_Wep_Sword_Large_02.prefab", null)),
            Try("osric", () => Lord("Osric the Ossuary King", DRA + "SM_Chr_Attach_Undead_Knight_Skull_01.prefab", DRW + "SM_Wep_Mace_Large_01.prefab", null)),
            Try("hrim", () => Lord("Hrimgar the Pale Warden", DRA + "SM_Chr_Attach_Undead_Knight_Helmet_01.prefab", DRW + "SM_Wep_Sword_Large_02.prefab", "B")),
            Try("isolde", () => Lord("Isolde Rimeheart", DRA + "SM_Chr_Attach_Undead_Knight_Head_01.prefab", DRW + "SM_Wep_Sword_Large_06.prefab", "C")),
        };
        Row("12_1", "The four Pale Lords at 2.4 m", row, 0.6f);
    }

    public static void Run()
    {
        var only = (Environment.GetEnvironmentVariable("GM_MOCKUPS") ?? "").Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).ToHashSet();
        bool Want(string k) => only.Count == 0 || only.Contains(k);
        ShaderUtil.allowAsyncCompilation = false;
        Directory.CreateDirectory(Out);
        var jobs = new (string k, Action f)[]
        {
            ("probe", RenderProbe), ("1", Render01), ("2", Render02), ("3", Render03), ("4", Render04), ("5", Render05), ("6", Render06),
            ("7", Render07), ("8", Render08), ("9", Render09), ("10", Render10), ("11", Render11), ("12", Render12),
        };
        foreach (var (k, f) in jobs)
        {
            if (!Want(k)) continue;
            try { NewStage(); f(); }
            catch (Exception e) { L($"RENDER {k} FAILED: {e}"); }
        }
        File.WriteAllLines(Path.Combine(Out, "mockups_log.txt"), log);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Debug.Log("[Mockups] done");
    }
}
