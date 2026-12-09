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
using UnityEngine.Rendering.Universal;

/// Read-only roster stills (2026-12-05): one character-select render per enemy body the game spawns, in an unsaved
/// scene. Bodies come from GMCoreLibrary exactly as Horde.Spawn resolves them (model, then fallback), at the kind's
/// scale, with the prefab's own materials (Enemy.SetMat(0) leaves the prefab's slots), posed on the kind's idle clip
/// (R36AnimSet). Runtime VFX (rank rings, eye glints, weapon trims, Regent ward and blade flame) are not drawn.
///   RosterRender.Run   -> Logs/roster/enemy_<id>.png (1024x1024) + Logs/roster/roster.tsv
public static class RosterRender
{
    const string OutDir = "Logs/roster";

    class Entry
    {
        public string id, name, role, faction, note;
        public EnemyKind kind; public string model;
    }

    static Entry E(string id, string name, string role, string faction, EnemyKind kind, string model = null, string note = "")
        => new Entry { id = id, name = name, role = role, faction = faction, kind = kind, model = model ?? kind.models[0], note = note };

    static List<Entry> Roster()
    {
        var L = new List<Entry>();
        const string P = "undead (Pale Court)", H = "demon (Cinder Host)";
        // Pale Court: MarchWaves.PrepareMarchRoster / BattleArena.ArenaKinds / BattleRegent
        foreach (var m in EnemyKind.Skeleton.models)
            L.Add(E("risen_soldier_" + m.ToLowerInvariant(), "Risen Soldier", "grunt", P, EnemyKind.Skeleton, m, "one of 8 random bodies of the basic kind"));
        L.Add(E("grave_runner", "Grave Runner", "fast", P, EnemyKind.PaleRunner));
        L.Add(E("grave_ranger", "Grave Ranger", "archer", P, EnemyKind.SkeletonArcher));
        L.Add(E("grave_guard", "Grave Guard", "armoured", P, Battle.ArenaArmouredLook(false)));
        L.Add(E("grave_wraith", "Grave Wraith", "ranged caster", P, EnemyKind.GraveWraith));
        L.Add(E("grave_behemoth", "Grave Behemoth", "brute", P, EnemyKind.PaleBrute));
        L.Add(E("tomb_bearer", "Tomb-bearer", "giant", P, Battle.ArenaBigBruteLook(false, EnemyKind.PaleBrute)));
        L.Add(E("bone_captain", "Bone Captain", "captain", P, EnemyKind.Captain));
        L.Add(E("necromancer", "Necromancer", "elite caster", P, EnemyKind.Necromancer));
        L.Add(E("pale_warden", "The Warden", "warden", P, EnemyKind.PaleWarden));
        L.Add(E("banner_bearer", "Banner-bearer", "banner objective", P,
            EnemyKind.Captain.With("oathbearer", "Banner-bearer", EnemyKind.Captain.models, EnemyKind.Captain.scale * 1.2f, EnemyKind.Captain.fallback),
            null, "Bone Captain body at 1.2x scale"));
        L.Add(E("the_champion", "The Champion", "champion", P, EnemyKind.Champion));
        L.Add(E("lord_bone", "Lord (Bone, Frost)", "Lord boss", P, EnemyKind.LordFor(Domain.Bone, "Lord"), null,
            "Vael Marrowcrown, Osric the Ossuary King, Hrimgar the Pale Warden, Isolde Rimeheart"));
        var regent = EnemyKind.Colossus.With("regent", "The Pale Regent", new[] { "PaleRegent" }, EnemyKind.Colossus.scale * 1.6f, new[] { "PaleRegentColossus", "Colossus" });
        regent.behaviour = "regent"; regent.attackClip = "l_sweep";
        L.Add(E("pale_regent", "The Pale Regent", "final boss", P, regent));
        // Cinder Host
        L.Add(E("cinder_thrall_a", "Cinder Thrall", "grunt", H, EnemyKind.CinderThrall, "CH_Thrall_A", "body A of 2"));
        L.Add(E("cinder_thrall_b", "Cinder Thrall", "grunt", H, EnemyKind.CinderThrall, "CH_Thrall_B", "body B of 2"));
        L.Add(E("ember_runner", "Ember Runner", "fast", H, EnemyKind.CinderRunner));
        L.Add(E("cinder_hurler", "Cinder Hurler", "archer", H, EnemyKind.CinderHurler));
        L.Add(E("cinder_legionary", "Cinder Legionary", "armoured", H, Battle.ArenaArmouredLook(true)));
        L.Add(E("gargoyle", "Gargoyle", "flanker (in threes)", H,
            EnemyKind.CinderBrute.With("gargoyle", "Gargoyle", new[] { "CH_Gargoyle", "CH_Fiend" }, 1.12f), "CH_Gargoyle",
            "kind also draws the CH_Fiend body"));
        L.Add(E("cinder_fiend", "Cinder Fiend", "brute", H, EnemyKind.CinderBrute.With("fiend", "Cinder Fiend", new[] { "CH_Fiend" }, 1.2f)));
        L.Add(E("slag_golem", "Slag Golem", "giant", H, Battle.ArenaBigBruteLook(true, EnemyKind.CinderBrute)));
        L.Add(E("ember_captain", "Ember Captain", "captain", H, EnemyKind.CinderCaptain));
        L.Add(E("ash_witch", "Ash Witch", "elite caster", H, EnemyKind.CinderWitch));
        L.Add(E("lord_hex", "Lord (Hex)", "Lord boss", H, EnemyKind.LordFor(Domain.Hex, "Lord"), null,
            "Ysolde of the Black Verdict, Malachar Gravecant"));
        L.Add(E("lord_blood", "Lord (Blood)", "Lord boss", H, EnemyKind.LordFor(Domain.Blood, "Lord"), null,
            "Brand the Reeve, Sanguis the Tithe-Taker"));
        L.Add(E("cinder_warden", "The Warden (Cinder)", "warden", H, EnemyKind.CinderWarden, null, "not spawned in the March today (arena/campaign kinds only)"));
        L.Add(E("the_tyrant", "The Tyrant", "champion", H, EnemyKind.CinderTyrant, null, "not spawned in the March today (the Keep is Pale Court)"));
        return L;
    }

    static Library.Model Resolve(EnemyKind kind, ref string key)
    {
        var m = Library.GetModel(key);
        if ((m == null || !m.prefab) && kind.fallback != null)
            foreach (var fk in kind.fallback) { var fm = Library.GetModel(fk); if (fm != null && fm.prefab) { key = fk; m = fm; break; } }
        return m;
    }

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

    static Light Dir(string n, Color c, float i, Vector3 fromSubjectToLight, bool shadows)
    {
        var l = new GameObject(n).AddComponent<Light>(); l.type = LightType.Directional; l.color = c; l.intensity = i;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None; l.transform.rotation = Quaternion.LookRotation(-fromSubjectToLight.normalized);
        return l;
    }

    static void Shot(Camera cam, string path, int s)
    {
        var rt = new RenderTexture(s, s, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var t = new Texture2D(s, s, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, s, s), 0, 0); t.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); rt.Release(); Object.DestroyImmediate(rt);
    }

    public static void Run()
    {
        ShaderUtil.allowAsyncCompilation = false;
        string outDir = Path.GetFullPath(OutDir); Directory.CreateDirectory(outDir);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);   // never saved
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.30f, 0.28f, 0.27f); RenderSettings.fog = false;
        RenderSettings.skybox = null;

        // even, warm-neutral studio light in the camera's frame (the subject faces +Z; camera front-right)
        Dir("Key", new Color(1f, 0.90f, 0.78f), 1.7f, new Vector3(-0.55f, 0.75f, 0.85f), true);
        Dir("Fill", new Color(0.86f, 0.88f, 0.95f), 0.55f, new Vector3(0.9f, 0.25f, 0.5f), false);
        Dir("Rim", new Color(1f, 0.86f, 0.70f), 1.1f, new Vector3(0.35f, 0.6f, -1f), false);

        var cam = new GameObject("RosterCam").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.045f, 0.040f, 0.038f); cam.fieldOfView = 26f;
        cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f; cam.allowHDR = true;
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        var backMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); backMat.SetTexture("_BaseMap", Backdrop()); backMat.SetColor("_BaseColor", Color.white);
        var back = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(back.GetComponent<Collider>());
        back.GetComponent<Renderer>().sharedMaterial = backMat; back.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        var rows = new List<string> { "id\tname\trole\tfaction\tkind_id\tmodel_requested\tmodel_used\tprefab\tscale\theight_m\tidle_clip\tnote" };
        bool warm = false;
        foreach (var en in Roster())
        {
            string key = en.model; var m = Resolve(en.kind, ref key);
            if (m == null || !m.prefab) { rows.Add($"{en.id}\t{en.name}\t{en.role}\t{en.faction}\t{en.kind.id}\t{en.model}\tMISSING\t\t\t\t\t{en.note}"); Debug.LogWarning("[Roster] missing " + en.model); continue; }
            string prefabPath = AssetDatabase.GetAssetPath(m.prefab);
            var holder = new GameObject("H_" + en.id);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(m.prefab, holder.transform);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);   // scene copy only; asset untouched
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one * en.kind.scale;   // Enemy.Setup
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true)) ps.gameObject.SetActive(false);

            // pose: the kind's idle (R36AnimSet), sampled once
            string idleKey = "";
            var a = go.GetComponentInChildren<Animator>(true);
            if (a)
            {
                var set = new R36AnimSet(en.kind, key, false, Library.Clip);
                idleKey = set.idle ?? "e_idle";
                var clip = Library.AnimClip(idleKey) ?? Library.AnimClip("e_idle");
                a.enabled = true; a.runtimeAnimatorController = null; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (clip)
                {
                    a.Rebind();
                    var g = PlayableGraph.Create("roster"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
                    p.SetTime(clip.length * 0.3f); g.Evaluate(0); g.Destroy();
                }
            }
            // the live skins draw the pose (no baking: baked copies misplaced scaled parts); framing from the skinned
            // vertices in the pose (CPU, world space) plus the rigid props; materials stay the prefab's
            var b = new Bounds(); bool any = false;
            void Add(Vector3 p) { if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p); }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true).ToList())
            {
                if (!r || !r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh)
                {
                    smr.updateWhenOffscreen = true;
                    // skin on the CPU from the posed bones: world-space vertices, whatever the transforms' scales
                    var mesh = smr.sharedMesh; var bw = mesh.boneWeights; var bp = mesh.bindposes; var bones = smr.bones; var v = mesh.vertices;
                    if (bw.Length == v.Length && bones.Length > 0)
                    {
                        var mats = new Matrix4x4[bones.Length];
                        for (int k = 0; k < bones.Length; k++) mats[k] = (bones[k] ? bones[k].localToWorldMatrix : smr.transform.localToWorldMatrix) * (k < bp.Length ? bp[k] : Matrix4x4.identity);
                        for (int i = 0; i < v.Length; i += 5) { var w = bw[i]; Add(mats[Mathf.Min(w.boneIndex0, mats.Length - 1)].MultiplyPoint3x4(v[i])); }
                    }
                    else foreach (var t in bones) if (t) Add(t.position);
                }
                else if (r is MeshRenderer) { Add(r.bounds.min); Add(r.bounds.max); }
            }
            if (!any) { Object.DestroyImmediate(holder); rows.Add($"{en.id}\t{en.name}\t{en.role}\t{en.faction}\t{en.kind.id}\t{en.model}\t{key}\t{prefabPath}\t{en.kind.scale:0.00}\t\t{idleKey}\tNO RENDERERS"); continue; }

            // three-quarter front, slight high angle; fit the body with a margin
            var dir = new Vector3(Mathf.Sin(32f * Mathf.Deg2Rad), 0.16f, Mathf.Cos(32f * Mathf.Deg2Rad)).normalized;
            float halfV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float need = Mathf.Max(b.extents.y, Mathf.Max(b.extents.x, b.extents.z) * 0.95f) * 1.16f;
            float dist = need / halfV + Mathf.Max(b.extents.x, b.extents.z);
            var target = b.center + Vector3.down * b.size.y * 0.01f;
            cam.transform.position = target + dir * dist; cam.transform.LookAt(target);
            back.transform.position = target - dir * (Mathf.Max(b.extents.x, b.extents.z) + 6f);
            back.transform.rotation = Quaternion.LookRotation(-dir);
            float backSize = 2f * (dist + Mathf.Max(b.extents.x, b.extents.z) + 6f) * halfV * 1.1f;
            back.transform.localScale = new Vector3(backSize, backSize, 1f);

            if (!warm) { for (int i = 0; i < 2; i++) Shot(cam, Path.Combine(outDir, "_warmup.png"), 256); File.Delete(Path.Combine(outDir, "_warmup.png")); warm = true; }
            Shot(cam, Path.Combine(outDir, "enemy_" + en.id + ".png"), 1024);
            rows.Add($"{en.id}\t{en.name}\t{en.role}\t{en.faction}\t{en.kind.id}\t{en.model}\t{key}\t{prefabPath}\t{en.kind.scale:0.00}\t{b.size.y:0.00}\t{idleKey}\t{en.note}");
            Object.DestroyImmediate(holder);
        }
        File.WriteAllLines(Path.Combine(outDir, "roster.tsv"), rows);
        Debug.Log("[Roster] done: " + (rows.Count - 1) + " rows");
    }
}
