using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static WorldKit;

/// Gravemarch World (2026-11-19): the Cinder Host's demons.
///   EnemyBuilder.Survey     checks every owned candidate model's rig (humanoid avatar, bones, height, textures), poses it
///                           with the walk clip the enemies use, and renders a thumbnail (docs/shots/world/round15/rigs)
///   EnemyBuilder.Build      makes the source prefabs in Assets/Gravemarch/World/Enemies (CH_*.prefab) that Core's
///                           GMCoreBuild.BuildModel turns into GM_* enemy prefabs
///   EnemyBuilder.LineUp     renders the demons beside the undead from the game's high camera
public static class EnemyBuilder
{
    const string S = "Assets/Synty/";
    public const string OutDir = "Assets/Gravemarch/World/Enemies/";
    public const string ShotDir = "docs/shots/world/round15";
    const string WalkClip = "Assets/Synty/AnimationBaseLocomotion/Animations/Sidekick/Masculine/Locomotion/Walk/A_MOD_BL_Walk_F_Masc.fbx";

    public static readonly (string key, string path)[] Candidates =
    {
        ("DF_Demon", S + "PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Demon_01.prefab"),
        ("DF_DemonMale", S + "PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Demon_Male_01.prefab"),
        ("DF_Gargoyle", S + "PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Gargoyle_01.prefab"),
        ("DR_BigDemon", S + "PolygonDungeonRealms/Prefabs/Characters/Chr_BR_Demon_01.prefab"),
        ("FR_RedDemon", S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_BR_RedDemon_01.prefab"),
        ("FR_Troll", S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_BR_Troll_01.prefab"),
        ("FR_ElementalGolem", S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_BR_ElementalGolem_01.prefab"),
        ("FR_FortGolem", S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_BR_FortGolem_01.prefab"),
        ("FR_MechanicalGolem", S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_BR_MechanicalGolem_01.prefab"),
        ("FR_BigOrk", S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_BR_BigOrk_01.prefab"),
        ("FR_PigButcher", S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_BR_PigButcher_01.prefab"),
        ("FR_MutantGuy", S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_BR_MutantGuy_01.prefab"),
        ("FR_Slayer", S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_BR_Slayer_01.prefab"),
        ("FR_BarbarianGiant", S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_BR_BarbarianGiant_01.prefab"),
        ("FR_SpiritDemon", S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_SpiritDemon_01.prefab"),
        ("FR_EvilGod", S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_EvilGod_01.prefab"),
        ("FR_DarkElf", S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_DarkElf_01.prefab"),
        ("GEN_Charred", S + "PolygonGeneric/Prefabs/Characters/SM_Gen_Chr_Charred_01.prefab"),
        ("DFO_PlagueLord", S + "PolygonDarkFortress/Prefabs/Characters/SM_Chr_Plague_Lord_01.prefab"),
        ("DFO_Inquisitor", S + "PolygonDarkFortress/Prefabs/Characters/SM_Chr_Inquisitor_01.prefab"),
    };

    // ------------------------------------------------------------------ shared: texture, avatar, pose, display copy

    static Texture MainTexture(Material m)
    {
        if (!m) return null;
        foreach (var prop in new[] { "_ColorMap", "_Albedo_Map", "_BaseMap", "_MainTex", "_Albedo", "_Texture" })
            if (m.HasProperty(prop) && m.GetTexture(prop)) return m.GetTexture(prop);
        foreach (var n in m.GetTexturePropertyNames()) if (m.GetTexture(n)) return m.GetTexture(n);
        return null;
    }

    /// The model's Animator with a humanoid avatar (taken from the mesh's FBX when the prefab has none), or null.
    static Animator Humanoid(GameObject model, out string how)
    {
        var a = model.GetComponentInChildren<Animator>(true);
        if (!a) a = model.AddComponent<Animator>();
        how = "prefab avatar";
        if (!a.avatar || !a.avatar.isHuman)
        {
            var smr0 = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            string fbx = smr0 && smr0.sharedMesh ? AssetDatabase.GetAssetPath(smr0.sharedMesh) : null;
            var av = fbx != null ? AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault(x => x.isHuman) : null;
            if (av) { a.avatar = av; how = "avatar from " + Path.GetFileName(fbx); }
        }
        if (!a.avatar || !a.avatar.isHuman) { how = a.avatar ? "avatar '" + a.avatar.name + "' is NOT humanoid" : "no avatar"; return null; }
        a.enabled = true; a.runtimeAnimatorController = null; a.applyRootMotion = false;
        a.cullingMode = AnimatorCullingMode.AlwaysAnimate;      // batch stills: nothing is "visible" yet, and a culled Animator writes no bones
        return a;
    }

    static void Pose(Animator a, AnimationClip clip, float t01)
    {
        if (!a || !clip) return;
        a.Rebind();
        var g = PlayableGraph.Create("pose"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
        p.SetTime(clip.length * t01); g.Evaluate(0); g.Destroy();
        if (a.GetBoneTransform(HumanBodyBones.LeftUpperArm) && Mathf.Abs(a.GetBoneTransform(HumanBodyBones.LeftHand).position.y - a.GetBoneTransform(HumanBodyBones.LeftUpperArm).position.y) < 0.12f * a.humanScale) clip.SampleAnimation(a.gameObject, clip.length * t01);   // still in T-pose: sample the clip directly
    }

    static AnimationClip Clip(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));

    /// Batch mode does not skin: bake every skinned mesh where it stands, on a URP Lit copy of its texture.
    static Bounds BakeForRender(GameObject model, Dictionary<Texture, Material> cache)
    {
        var b = new Bounds(model.transform.position, Vector3.zero); bool any = false;
        foreach (var r in model.GetComponentsInChildren<Renderer>(true).ToList())
        {
            if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            var mats = r.sharedMaterials.Select(m =>
            {
                var t = MainTexture(m); if (m && m.shader && m.shader.name == "Universal Render Pipeline/Lit") return m;
                var key = t ? t : (Texture)Texture2D.whiteTexture;
                if (!cache.TryGetValue(key, out var lm)) { lm = new Material(Shader.Find("Universal Render Pipeline/Lit")); lm.SetTexture("_BaseMap", t); lm.SetFloat("_Smoothness", 0.15f); cache[key] = lm; }
                return lm;
            }).ToArray();
            if (r is SkinnedMeshRenderer smr)
            {
                var mesh = new Mesh(); smr.BakeMesh(mesh, true);
                var c = new GameObject(smr.name + "_baked"); c.transform.SetParent(model.transform.parent, false); c.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                c.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = c.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats; smr.enabled = false;
                if (!any) { b = mr.bounds; any = true; } else b.Encapsulate(mr.bounds);
            }
            else if (r is MeshRenderer)
            {
                r.sharedMaterials = mats;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
        }
        return b;
    }

    // ------------------------------------------------------------------ survey

    public static void Survey()
    {
        ShaderUtil.allowAsyncCompilation = false;
        string outDir = Path.GetFullPath(ShotDir + "/rigs"); Directory.CreateDirectory(outDir); Directory.CreateDirectory("docs/import");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.48f); RenderSettings.fog = false;
        var lg = new GameObject("L").AddComponent<Light>(); lg.type = LightType.Directional; lg.intensity = 1.25f; lg.transform.rotation = Quaternion.Euler(38, -150, 0);
        var cam = new GameObject("C").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.10f, 0.09f, 0.14f); cam.fieldOfView = 30; cam.farClipPlane = 500;
        cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
        var bar = GameObject.CreatePrimitive(PrimitiveType.Cube); bar.transform.localScale = new Vector3(0.08f, 1.8f, 0.08f); bar.GetComponent<Renderer>().sharedMaterial = UnlitColor(new Color(1f, 0.5f, 0.1f));
        var walk = Clip(WalkClip);
        var rows = new List<string> { "key\thumanoid\thow\theight_m\twidth_m\tskinned\ttris\tmissing_bones\ttextures\tmaterials\tpath" };
        var cache = new Dictionary<Texture, Material>(); bool warm = false;
        HumanBodyBones[] must = { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Head, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
            HumanBodyBones.RightIndexProximal, HumanBodyBones.RightLittleProximal, HumanBodyBones.RightMiddleProximal, HumanBodyBones.LeftToes, HumanBodyBones.RightToes, HumanBodyBones.Chest };
        foreach (var (key, path) in Candidates)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!src) { rows.Add($"{key}\tMISSING\t\t\t\t\t\t\t\t\t{path}"); continue; }
            var holder = new GameObject("H_" + key); var model = Object.Instantiate(src, holder.transform); model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true).ToList()) if (r && (!r.enabled || !r.gameObject.activeInHierarchy)) Object.DestroyImmediate(r.gameObject);
            var a = Humanoid(model, out string how);
            var smrs = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            long tris = 0; foreach (var s in smrs) if (s.sharedMesh) tris += s.sharedMesh.triangles.Length / 3;
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) tris += mf.sharedMesh.triangles.Length / 3;
            string missing = a ? string.Join(",", must.Where(bn => !a.GetBoneTransform(bn)).Select(bn => bn.ToString())) : "";
            var texes = model.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => MainTexture(m)).Where(t => t).Select(t => t.name).Distinct();
            var mats = model.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name + "[" + m.shader.name + "]").Distinct();
            if (a) Pose(a, walk, 0.3f);
            var b = BakeForRender(model, cache);
            rows.Add($"{key}\t{(a ? "yes" : "NO")}\t{how}\t{b.size.y:0.00}\t{Mathf.Max(b.size.x, b.size.z):0.00}\t{smrs.Length}\t{tris}\t{missing}\t{string.Join(",", texes)}\t{string.Join(",", mats)}\t{path}");
            bar.transform.position = new Vector3(b.min.x - 0.35f, 0.9f, b.center.z);
            float rad = Mathf.Max(b.extents.magnitude, 1.2f);
            cam.transform.position = b.center + new Vector3(0.45f, 0.18f, 1f).normalized * rad * 4.4f; cam.transform.LookAt(b.center);
            if (!warm) { WarmUp(cam, outDir); warm = true; }
            Shot(cam, outDir, key, 512, 512);
            Object.DestroyImmediate(holder);
        }
        File.WriteAllLines("docs/import/enemy_rigs.tsv", rows);
        Debug.Log("[EnemyBuilder] survey done");
    }

    // ------------------------------------------------------------------ the Cinder Host roster

    class Spec { public string key, src, role; public float recolour; public bool horns, noWings; public float scale; }

    /// Source prefabs for Core's GMCoreBuild.BuildModel. Every one is a humanoid Synty model in the faction's palette:
    /// charcoal, deep red and ember (the undead are bone, green-grey and blue steel).
    static readonly Spec[] Roster =
    {
        new Spec { key = "CH_Thrall_A", role = "horde", src = S + "PolygonGeneric/Prefabs/Characters/SM_Gen_Chr_Charred_01.prefab", recolour = 0.80f, horns = true, scale = 1.0f },
        new Spec { key = "CH_Thrall_B", role = "horde", src = S + "PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Demon_Male_01.prefab", recolour = 0.70f, scale = 0.9f },
        new Spec { key = "CH_Gargoyle", role = "heavy", src = S + "PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Gargoyle_01.prefab", recolour = 0.75f, scale = 1.1f },
        new Spec { key = "CH_Fiend", role = "heavy", src = S + "PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Demon_01.prefab", recolour = 0.45f, scale = 1.15f },
        new Spec { key = "CH_Witch", role = "elite (caster)", src = S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_SpiritDemon_01.prefab", recolour = 0.30f, scale = 1.05f },
        new Spec { key = "CH_Captain", role = "captain", src = S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_BR_RedDemon_01.prefab", recolour = 0.30f, scale = 1.25f },
        // round 18 (Core, brief r18_enemies B): the Host's fast runner: the fiend's body without its wings, smaller (no unused
        // lean demon is owned: every Synty demon is already a thrall, brute, witch, captain or tyrant source)
        new Spec { key = "CH_Runner", role = "runner", src = S + "PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Demon_01.prefab", recolour = 0.55f, noWings = true, scale = 0.85f },
        new Spec { key = "CH_Tyrant", role = "champion / boss", src = S + "PolygonDungeonRealms/Prefabs/Characters/Chr_BR_Demon_01.prefab", recolour = 0.40f, scale = 1.6f },
    };

    static readonly Color G0 = Hex("120A0C"), G1 = Hex("5A1410"), G2 = Hex("B8301A"), G3 = Hex("F08A3A");

    /// A copy of a Synty palette texture pulled toward the faction's ramp (charcoal, deep red, ember) by strength k.
    static Texture2D Recolour(Texture src, float k)
    {
        if (!src) return null;
        string name = "CH_" + src.name + "_" + Mathf.RoundToInt(k * 100);
        var have = AssetDatabase.LoadAssetAtPath<Texture2D>(GenDir + name + ".png"); if (have) return have;
        int w = Mathf.Min(src.width, 1024), h = Mathf.Min(src.height, 1024);
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(src, rt); var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        var px = tex.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            var c = px[i]; float l = c.r * 0.30f + c.g * 0.59f + c.b * 0.11f;
            Color g = l < 0.25f ? Color.Lerp(G0, G1, l / 0.25f) : l < 0.6f ? Color.Lerp(G1, G2, (l - 0.25f) / 0.35f) : Color.Lerp(G2, G3, (l - 0.6f) / 0.4f);
            px[i] = Color.Lerp(c, g, k);
        }
        tex.SetPixels(px); tex.Apply();
        return SaveTexture(name, tex, false, false, 1024);
    }

    static Color[] Pixels(Texture src, int w, int h)
    {
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(src ? src : Texture2D.whiteTexture, rt); var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        var px = tex.GetPixels(); Object.DestroyImmediate(tex); return px;
    }

    static bool Same(Matrix4x4 a, Matrix4x4 b) { for (int i = 0; i < 16; i++) if (Mathf.Abs(a[i] - b[i]) > 1e-4f) return false; return true; }

    /// Round 15b: one skinned mesh and one material per demon. Every skinned part (body, hair) and every rigid part
    /// (wings, horns: weighted fully to the transform they hung on) goes into one mesh; two textures become one atlas.
    /// One renderer means one shadow caster per cascade, and the hit flash and death fade (Core swaps the materials of
    /// skinned renderers) reach the horns and wings too.
    static string MergeToOne(GameObject go, string key)
    {
        var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.sharedMesh).ToList();
        var mrs = go.GetComponentsInChildren<MeshRenderer>(true).Where(m => m.GetComponent<MeshFilter>() && m.GetComponent<MeshFilter>().sharedMesh).ToList();
        if (smrs.Count == 0) return "merge: no skinned mesh";
        var all = smrs.Cast<Renderer>().Concat(mrs).ToList();
        var mats = all.SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToList();
        string was = $"was {smrs.Count} skinned + {mrs.Count} rigid renderers, {mats.Count} materials";
        if (all.Count == 1 && mats.Count == 1 && smrs[0].sharedMesh.subMeshCount == 1) return "merge: " + was + ", left as it is";
        var wb = all[0].bounds; foreach (var r in all) wb.Encapsulate(r.bounds);
        int n = Mathf.Max(1, mats.Count); var one = mats[0];
        if (n > 1)
        {
            const int T = 1024; var atlas = new Texture2D(T * n, T, TextureFormat.RGB24, false);
            for (int i = 0; i < n; i++) atlas.SetPixels(i * T, 0, T, T, Pixels(MainTexture(mats[i]), T, T));
            atlas.Apply();
            one = Lit("CH_Mat_" + key + "_one", Color.white, 0.15f, null, 0, SaveTexture("CH_Atlas_" + key, atlas, true, false, 2048));
        }
        var V = new List<Vector3>(); var N = new List<Vector3>(); var UV = new List<Vector2>(); var BW = new List<BoneWeight>(); var tris = new List<int>();
        var bones = new List<Transform>(); var binds = new List<Matrix4x4>(); int outside = 0, shapes = 0;
        int Bone(Transform t, Matrix4x4 bp) { for (int j = 0; j < bones.Count; j++) if (bones[j] == t && Same(binds[j], bp)) return j; bones.Add(t); binds.Add(bp); return bones.Count - 1; }
        void Add(Mesh m, Material[] rm, System.Func<int, BoneWeight> weight, bool flip)
        {
            var v = m.vertices; var nn = m.normals; var uv = m.uv; int off = V.Count; var slot = new int[v.Length];
            for (int i = 0; i < slot.Length; i++) slot[i] = -1;
            for (int sub = 0; sub < m.subMeshCount; sub++)
            {
                int ai = Mathf.Max(0, mats.IndexOf(rm.Length > 0 ? rm[Mathf.Min(sub, rm.Length - 1)] : null)); var t = m.GetTriangles(sub);
                for (int i = 0; i < t.Length; i++) if (slot[t[i]] < 0) slot[t[i]] = ai;
                for (int i = 0; i + 2 < t.Length; i += 3) { tris.Add(off + t[i]); tris.Add(off + t[flip ? i + 2 : i + 1]); tris.Add(off + t[flip ? i + 1 : i + 2]); }
            }
            for (int i = 0; i < v.Length; i++)
            {
                V.Add(v[i]); N.Add(i < nn.Length ? nn[i] : Vector3.up);
                var u = i < uv.Length ? uv[i] : Vector2.zero;
                if (n > 1)
                {
                    if (u.x < 0f || u.x > 1f || u.y < 0f || u.y > 1f) { outside++; u.x = Mathf.Repeat(u.x, 1f); u.y = Mathf.Repeat(u.y, 1f); }
                    u.x = (Mathf.Max(0, slot[i]) + Mathf.Lerp(0.0005f, 0.9995f, u.x)) / n;
                }
                UV.Add(u); BW.Add(weight(i));
            }
            shapes += m.blendShapeCount;
        }
        foreach (var s in smrs)
        {
            var m = s.sharedMesh; var sb = s.bones; var bp = m.bindposes; var map = new int[sb.Length];
            var fallback = s.rootBone ? s.rootBone : s.transform;
            for (int j = 0; j < sb.Length; j++) map[j] = Bone(sb[j] ? sb[j] : fallback, j < bp.Length ? bp[j] : Matrix4x4.identity);
            var bw = m.boneWeights; int rootIdx = map.Length > 0 ? map[0] : Bone(fallback, Matrix4x4.identity);
            int M(int k) => k >= 0 && k < map.Length ? map[k] : rootIdx;
            Add(m, s.sharedMaterials, i =>
            {
                if (i >= bw.Length) return new BoneWeight { boneIndex0 = rootIdx, weight0 = 1f };
                var w = bw[i]; w.boneIndex0 = M(w.boneIndex0); w.boneIndex1 = M(w.boneIndex1); w.boneIndex2 = M(w.boneIndex2); w.boneIndex3 = M(w.boneIndex3); return w;
            }, false);
        }
        foreach (var r in mrs)
        {
            int bi = Bone(r.transform, Matrix4x4.identity);
            Add(r.GetComponent<MeshFilter>().sharedMesh, r.sharedMaterials, i => new BoneWeight { boneIndex0 = bi, weight0 = 1f }, r.transform.localToWorldMatrix.determinant < 0f);
        }
        var mesh = new Mesh(); if (V.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetUVs(0, UV); mesh.boneWeights = BW.ToArray(); mesh.bindposes = binds.ToArray(); mesh.SetTriangles(tris, 0); mesh.RecalculateBounds();
        // keep the asset's GUID between builds, so prefabs made from this one never lose their mesh
        string mp = GenDir + "CH_Mesh_" + key + ".asset"; var have = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
        if (have) { mesh.name = "CH_Mesh_" + key; EditorUtility.CopySerialized(mesh, have); EditorUtility.SetDirty(have); Object.DestroyImmediate(mesh); mesh = have; } else mesh = SaveMesh("CH_Mesh_" + key, mesh);
        var keep = smrs[0]; keep.sharedMesh = mesh; keep.bones = bones.ToArray(); keep.sharedMaterials = new[] { one };
        var rb = keep.rootBone ? keep.rootBone : keep.transform; keep.rootBone = rb;
        var lb = new Bounds(rb.InverseTransformPoint(wb.center), Vector3.zero);
        for (int i = 0; i < 8; i++) lb.Encapsulate(rb.InverseTransformPoint(wb.center + Vector3.Scale(wb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
        lb.extents *= 1.4f; keep.localBounds = lb; keep.updateWhenOffscreen = false; keep.shadowCastingMode = ShadowCastingMode.On;
        for (int i = 1; i < smrs.Count; i++) { if (smrs[i].transform.childCount == 0) Object.DestroyImmediate(smrs[i].gameObject); else Object.DestroyImmediate(smrs[i]); }
        foreach (var r in mrs) { var mf = r.GetComponent<MeshFilter>(); Object.DestroyImmediate(r); Object.DestroyImmediate(mf); }
        return $"merge: {was}, now 1 skinned renderer, 1 material, {V.Count} vertices, {tris.Count / 3} triangles, {bones.Count} bones" + (outside > 0 ? $", {outside} UVs outside 0..1 wrapped" : "") + (shapes > 0 ? $", {shapes} blend shapes dropped" : "");
    }

    /// Round 18 (Core): build one roster entry without touching the others (their prefabs and roster lines stay).
    public static void BuildRunner() { Build("CH_Runner"); }
    public static void Build() { Build(null); }
    static void Build(string only)
    {
        Directory.CreateDirectory(OutDir); Directory.CreateDirectory(GenDir); AssetDatabase.Refresh();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var lines = new List<string> { "Cinder Host roster (EnemyBuilder.Build): source prefabs for GMCoreBuild.BuildModel", "" };
        foreach (var sp in Roster.Where(x => only == null || x.key == only))
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(sp.src);
            if (!src) { lines.Add(sp.key + ": MISSING " + sp.src); continue; }
            var go = Object.Instantiate(src); go.name = sp.key; go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true).ToList()) if (r && (!r.enabled || !r.gameObject.activeInHierarchy)) Object.DestroyImmediate(r.gameObject);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            if (sp.noWings) foreach (var r in go.GetComponentsInChildren<Renderer>(true).ToList()) if (r && r.name.IndexOf("Wing", System.StringComparison.OrdinalIgnoreCase) >= 0) Object.DestroyImmediate(r.gameObject);
            var a = Humanoid(go, out string how);
            if (a && sp.horns)
            {
                var head = a.GetBoneTransform(HumanBodyBones.Head); var hp = AssetDatabase.LoadAssetAtPath<GameObject>(S + "PolygonDungeonRealms/Prefabs/Characters/Attachments/SM_Chr_Attach_Horns_01.prefab");
                if (head && hp) { var hn = Object.Instantiate(hp, head); hn.name = "Horns"; hn.transform.localPosition = Vector3.zero; hn.transform.localRotation = Quaternion.identity; hn.transform.localScale = Vector3.one; foreach (var c in hn.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c); }
            }
            int mi = 0; var made = new Dictionary<Texture, Material>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    var t = MainTexture(arr[i]); if (!t) continue;
                    if (!made.TryGetValue(t, out var m)) { m = Lit("CH_Mat_" + sp.key + (mi == 0 ? "" : "_" + mi), Color.white, 0.15f, null, 0, Recolour(t, sp.recolour)); made[t] = m; mi++; }
                    arr[i] = m;
                }
                r.sharedMaterials = arr; r.shadowCastingMode = ShadowCastingMode.On;
            }
            var b = new Bounds(Vector3.zero, Vector3.zero); foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            string merged = MergeToOne(go, sp.key);
            PrefabUtility.SaveAsPrefabAsset(go, OutDir + sp.key + ".prefab");
            lines.Add($"{sp.key} | {sp.role} | from {sp.src} | humanoid: {(a ? "yes (" + how + ")" : "NO: " + how)} | T-pose height {b.size.y:0.00} m | suggested scale {sp.scale:0.00} | textures {made.Count} | horns {(sp.horns ? "yes" : "no")} | {merged}");
            Object.DestroyImmediate(go);
        }
        AssetDatabase.SaveAssets();
        if (only == null) File.WriteAllLines("docs/import/enemy_roster.txt", lines);
        else File.WriteAllLines("docs/import/enemy_roster_" + only + ".txt", lines);
        Debug.Log("[EnemyBuilder] built " + Roster.Length + " source prefabs in " + OutDir);
    }

    /// The demons beside the undead on Cold Harrow, from the game's high camera and from the front.
    public static void LineUp()
    {
        ShaderUtil.allowAsyncCompilation = false;
        string outDir = Path.GetFullPath(ShotDir); Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene(SceneDir + "Battle_ColdHarrow.unity", OpenSceneMode.Single);
        var walk = Clip(WalkClip); var cache = new Dictionary<Texture, Material>();
        void Stand(string path, Vector3 pos, float scale, float t)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!src) return;
            var holder = new GameObject("LU"); holder.transform.position = pos; holder.transform.rotation = Quaternion.Euler(0, 180, 0); holder.transform.localScale = Vector3.one * scale;
            var model = Object.Instantiate(src, holder.transform); model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
            var a = Humanoid(model, out _); Pose(a, walk, t); BakeForRender(model, cache);
        }
        // back row: the Pale Court's dead; front row: the Cinder Host
        for (int i = 0; i < 6; i++) Stand($"Assets/Synty/SidekickCharacters/Characters/SkeletonSpecies/SkeletonSpecies_0{1 + i % 5}/SkeletonSpecies_0{1 + i % 5}.prefab", new Vector3(-7.5f + i * 1.5f, 0, -3.5f), 1f, 0.1f + i * 0.13f);
        for (int i = 0; i < 6; i++) Stand(OutDir + (i % 2 == 0 ? "CH_Thrall_A" : "CH_Thrall_B") + ".prefab", new Vector3(1.0f + i * 1.5f, 0, -3.5f), i % 2 == 0 ? 1f : 0.9f, 0.1f + i * 0.13f);
        float x = -7f;
        foreach (var sp in Roster) { Stand(OutDir + sp.key + ".prefab", new Vector3(x, 0, -7.5f), sp.scale, 0.3f); x += 1.6f + sp.scale * 0.9f; }
        var cam = new GameObject("ShotCamera").AddComponent<Camera>();
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 700; cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true;
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        SimulateParticles(6f);
        HighCamera(cam, new Vector3(0.5f, 0, -5.5f), 180f, 17f); WarmUp(cam, outDir);
        Shot(cam, outDir, "enemies_01_high_camera_undead_left_demons_right");
        cam.fieldOfView = 34f; cam.transform.position = new Vector3(0.3f, 2.6f, -19f); cam.transform.LookAt(new Vector3(0.3f, 1.3f, -6f));
        Shot(cam, outDir, "enemies_02_front_roster");
        cam.transform.position = new Vector3(5f, 2.2f, -11.5f); cam.transform.LookAt(new Vector3(4.6f, 1.1f, -3.5f)); Shot(cam, outDir, "enemies_03_front_demon_horde");
        cam.transform.position = new Vector3(-4f, 2.2f, -11.5f); cam.transform.LookAt(new Vector3(-3.8f, 1.1f, -3.5f)); Shot(cam, outDir, "enemies_04_front_undead_horde");
    }

    /// Round 15b: every demon at the scale Core gives it (Enemy.cs), beside the hero's body and the undead, with a bar
    /// at the hero's head height. Heights go to docs/import/enemy_heights.txt.
    public static void HeightLineUp()
    {
        ShaderUtil.allowAsyncCompilation = false;
        string outDir = Path.GetFullPath(ShotDir); Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene(SceneDir + "Battle_ColdHarrow.unity", OpenSceneMode.Single);
        var walk = Clip(WalkClip); var cache = new Dictionary<Texture, Material>();
        const string SKC = "Assets/Synty/SidekickCharacters/Characters/";
        var row = new (string label, string path, float scale)[]
        {
            ("hero body", SKC + "HumanSpecies/HumanSpecies_01/HumanSpecies_01.prefab", 1f),
            ("skeleton", SKC + "SkeletonSpecies/SkeletonSpecies_01/SkeletonSpecies_01.prefab", 1f),
            ("CH_Thrall_A", OutDir + "CH_Thrall_A.prefab", 0.95f),
            ("CH_Thrall_B", OutDir + "CH_Thrall_B.prefab", 0.95f),
            ("CH_Gargoyle", OutDir + "CH_Gargoyle.prefab", 1.12f),
            ("CH_Fiend", OutDir + "CH_Fiend.prefab", 1.12f),
            ("CH_Witch", OutDir + "CH_Witch.prefab", 1.05f),
            ("CH_Captain", OutDir + "CH_Captain.prefab", 1.25f),
            ("undead lord", "Assets/Synty/PolygonDungeonRealms/Prefabs/Characters/Chr_Undead_Knight_01.prefab", 1.1f),
            ("CH_Tyrant", OutDir + "CH_Tyrant.prefab", 1.6f),
        };
        var lines = new List<string> { "Heights at Core's scales (EnemyBuilder.HeightLineUp), walk pose", "", "who\tscale\ttop of head bone m\ttop of everything m (horns, wings)\twidth m\trenderers" };
        float x = 0.5f - row.Sum(q => 0.45f + q.scale * 0.45f), heroHead = 1.8f; Vector3 thrall = Vector3.zero;
        foreach (var (label, path, scale) in row)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!src) { lines.Add(label + "\tMISSING " + path); continue; }
            x += 0.45f + scale * 0.45f;
            var holder = new GameObject("LU_" + label); holder.transform.position = new Vector3(x, 0, -7.5f); holder.transform.rotation = Quaternion.Euler(0, 180, 0); holder.transform.localScale = Vector3.one * scale;
            var model = Object.Instantiate(src, holder.transform); model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true).ToList()) if (r && (!r.enabled || !r.gameObject.activeInHierarchy)) Object.DestroyImmediate(r.gameObject);
            int rn = model.GetComponentsInChildren<Renderer>(true).Length;
            var a = Humanoid(model, out _); Pose(a, walk, 0.3f);
            var head = a ? a.GetBoneTransform(HumanBodyBones.Head) : null; float headTop = head ? head.position.y + 0.14f * scale : 0f;
            var b = BakeForRender(model, cache);
            if (label == "hero body") heroHead = headTop;
            if (label == "CH_Thrall_A" && head) thrall = head.position;
            lines.Add($"{label}\t{scale:0.00}\t{headTop:0.00}\t{b.max.y:0.00}\t{b.size.x:0.00}\t{rn}");
            x += 0.45f + scale * 0.45f;
        }
        var bar = GameObject.CreatePrimitive(PrimitiveType.Cube); bar.transform.position = new Vector3(0.5f, heroHead, -7.0f); bar.transform.localScale = new Vector3(24f, 0.025f, 0.025f);
        bar.GetComponent<Renderer>().sharedMaterial = UnlitColor(new Color(1f, 0.76f, 0.29f)); bar.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var fillGo = new GameObject("LU_Fill"); var fill = fillGo.AddComponent<Light>(); fill.type = LightType.Directional; fill.color = new Color(1f, 0.93f, 0.85f); fill.intensity = 0.9f; fill.shadows = LightShadows.None; fillGo.transform.rotation = Quaternion.Euler(18, 12, 0);
        var cam = new GameObject("ShotCamera").AddComponent<Camera>();
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 700; cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true;
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        SimulateParticles(6f);
        cam.fieldOfView = 40f; cam.transform.position = new Vector3(0.5f, 2.3f, -24f); cam.transform.LookAt(new Vector3(0.5f, 1.9f, -7.5f)); WarmUp(cam, outDir);
        Shot(cam, outDir, "enemies_05_heights_hero_skeleton_demons_lord_tyrant");
        HighCamera(cam, new Vector3(0.5f, 0, -7.5f), 180f, 22f); Shot(cam, outDir, "enemies_06_heights_high_camera");
        cam.fieldOfView = 30f; cam.transform.position = thrall + new Vector3(-0.9f, 0.35f, -1.5f); cam.transform.LookAt(thrall + Vector3.up * 0.1f); Shot(cam, outDir, "enemies_07_thrall_horns_one_mesh");
        File.WriteAllLines("docs/import/enemy_heights.txt", lines);
    }

    /// Round 15b: what casts shadows in each battlefield (LOD0 only), by group, height and distance from the arena.
    public static void ShadowReport()
    {
        var lines = new List<string>();
        foreach (var (scene, _) in Fields)
        {
            string path = SceneDir + scene + ".unity"; if (!File.Exists(path)) continue;
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var lower = new HashSet<Renderer>();
            foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) { var lods = lg.GetLODs(); for (int i = 1; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r) lower.Add(r); }
            var cast = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.shadowCastingMode != ShadowCastingMode.Off && !lower.Contains(r)).ToList();
            lines.Add($"{scene}: {cast.Count} shadow casters (LOD0)");
            string Grp(Renderer r) { var t = r.transform; while (t.parent && t.parent.parent) t = t.parent; return t.name; }
            foreach (var g in cast.GroupBy(Grp).OrderByDescending(g => g.Count()))
                lines.Add($"  {g.Key}: {g.Count()} | height under 0.4 m {g.Count(r => r.bounds.size.y < 0.4f)}, 0.4-0.8 {g.Count(r => r.bounds.size.y >= 0.4f && r.bounds.size.y < 0.8f)}, 0.8-1.5 {g.Count(r => r.bounds.size.y >= 0.8f && r.bounds.size.y < 1.5f)}, over 1.5 {g.Count(r => r.bounds.size.y >= 1.5f)} | farther than 45 m from the origin {g.Count(r => new Vector2(r.bounds.center.x, r.bounds.center.z).magnitude > 45f)}");
            foreach (var g in cast.GroupBy(r => r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh ? r.GetComponent<MeshFilter>().sharedMesh.name : "?").OrderByDescending(g => g.Count()).Take(14))
                lines.Add($"    {g.Count()} x {g.Key} (height {g.Average(r => r.bounds.size.y):0.0} m)");
        }
        File.WriteAllLines("docs/import/world_shadow_casters.txt", lines);
    }

    // ------------------------------------------------------------------ ground: "before" stills from the game's high camera

    public static readonly (string scene, Vector3[] spots)[] Fields =
    {
        ("Battle_ColdHarrow", new[] { new Vector3(0, 0, -6), new Vector3(-12, 0, 12), new Vector3(0, 0, 22) }),
        ("Battle_Blackfen", new[] { new Vector3(0, 0, 20), new Vector3(-18, 0, 80) }),
        ("Battle_Cinderwick", new[] { new Vector3(0, 0, 20), new Vector3(16, 0, 84) }),
        ("Battle_Rimewatch", new[] { new Vector3(0, 0, 18), new Vector3(30, 0, 72) }),
        ("Battle_VesperAbbey", new[] { new Vector3(0, 0, 20), new Vector3(-12, 0, 86) }),
    };

    /// The game's default camera: pitch 50, FOV 40, about 19 m from the hero (16 m, easing to 22 m in big crowds).
    public static void HighCamera(Camera cam, Vector3 hero, float yaw = 0f, float dist = 19f)
    {
        cam.orthographic = false; cam.fieldOfView = 40f;
        var rot = Quaternion.Euler(50f, yaw, 0); cam.transform.SetPositionAndRotation(hero + Vector3.up * 1.2f - rot * Vector3.forward * dist, rot);
    }

    public static void GroundShots(string tag)
    {
        ShaderUtil.allowAsyncCompilation = false;
        string outDir = Path.GetFullPath(ShotDir); Directory.CreateDirectory(outDir);
        foreach (var (scene, spots) in Fields)
        {
            string path = SceneDir + scene + ".unity"; if (!File.Exists(path)) continue;
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var cam = new GameObject("ShotCamera").AddComponent<Camera>();
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 700; cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true;
            var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            SimulateParticles(6f);
            HighCamera(cam, spots[0]); WarmUp(cam, outDir);
            for (int i = 0; i < spots.Length; i++) { HighCamera(cam, spots[i]); Shot(cam, outDir, $"ground_{scene.Replace("Battle_", "")}_{i + 1}_{tag}"); }
        }
    }

    public static void GroundBefore() { GroundShots("before"); }
    public static void GroundAfter() { GroundShots("after"); }
}
