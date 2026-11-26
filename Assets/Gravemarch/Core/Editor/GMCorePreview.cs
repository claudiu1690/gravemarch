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
    /// Batch-mode verification renders for Core (2026-11-17), written to docs/shots/core_preview/:
    /// enemies walking (facing check), attack clip sheets on the assembled hero, hero looks and gear.
    /// Skinned meshes are baked each frame because batch mode has no player loop.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMCorePreview.All
    public static class GMCorePreview
    {
        static string Out => Path.GetFullPath("docs/shots/core_preview");
        static readonly Dictionary<SkinnedMeshRenderer, MeshFilter> proxies = new();

        public static void GenerateAndPreview() { GMCoreBuild.Generate(); All(); }
        public static void Everything() { GMCoreBuild.Generate(); All(); GMCoreBuild.BuildExe(); }

        public static void All()
        {
            Directory.CreateDirectory(Out);
            Walkers();
            Sheets();
            Looks();
            Debug.Log("[GMCorePreview] done -> " + Out);
        }

        // ------------------------------------------------------------------ stage

        static Camera Stage(int w, int h, out RenderTexture rt)
        {
            proxies.Clear();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.5f; sun.color = new Color(1f, 0.9f, 0.8f); sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(40, -30, 0);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.5f, 0.48f, 0.52f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 10;
            var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.28f, 0.22f, 0.18f));
            ground.GetComponent<Renderer>().sharedMaterial = gm;
            var cam = new GameObject("cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.16f, 0.13f, 0.15f);
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            return cam;
        }

        static PlayableGraph Graph(Animator a, AnimationClip clip, out AnimationClipPlayable p)
        {
            var g = PlayableGraph.Create("pv"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a); p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
            return g;
        }

        static void Bake(GameObject root)
        {
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr.enabled && !proxies.ContainsKey(smr)) continue;
                if (!proxies.TryGetValue(smr, out var mf) || !mf)
                {
                    var go = new GameObject("baked_" + smr.name);
                    mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = new Mesh();
                    go.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
                    proxies[smr] = mf;
                }
                smr.BakeMesh(mf.sharedMesh, true);
                mf.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                mf.transform.localScale = Vector3.one;
                var mr = mf.GetComponent<MeshRenderer>(); mr.sharedMaterials = smr.sharedMaterials;
                var mpb = new MaterialPropertyBlock(); smr.GetPropertyBlock(mpb); mr.SetPropertyBlock(mpb);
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

        // ------------------------------------------------------------------ enemies walking: are they facing their way?

        /// Every enemy model walks to the RIGHT of the image (+X): its root faces +X exactly as Horde turns it, and the
        /// walk clip is sampled at four phases. A correct model shows its face and toes pointing right.
        static void Walkers()
        {
            var lib = Library.I;
            var walk = Library.AnimClip("e_walk");
            var models = lib.models;
            var cam = Stage(240 * models.Count, 420, out var rt);
            for (int m = 0; m < models.Count; m++)
            {
                var go = (GameObject)Object.Instantiate(models[m].prefab);
                go.transform.position = new Vector3(m * 2.4f, 0, 0);
                go.transform.localScale = Vector3.one * (1.9f / Mathf.Max(1.6f, models[m].height));
                go.transform.rotation = Quaternion.LookRotation(Vector3.right);   // travelling +X, as Horde.Face turns it
                var a = go.GetComponentInChildren<Animator>();
                var g = Graph(a, walk, out var p); p.SetTime(walk.length * 0.3f); g.Evaluate(0); Bake(go); g.Destroy();
            }
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(1.25f, models.Count * 2.4f / (2f * cam.aspect));
            cam.transform.rotation = Quaternion.Euler(4, 0, 0);
            cam.transform.position = new Vector3((models.Count - 1) * 1.2f, 1.1f, -20f);
            Save(cam, rt, "enemies_walking_right");
            File.WriteAllText(Path.Combine(Out, "enemies_walking_right.txt"), "Left to right: " + string.Join(", ", models.Select(x => $"{x.key} (yaw fix {x.yawFix:0})")) +
                "\nEach root faces +X (image right) the way Horde.Face turns it while walking. Faces/toes must point right.\n" +
                string.Join("\n", models.Select(x => $"{x.key}: walking toes yaw after fix = {MeasureFacing(x, walk):0} deg (0 = forward)")));
        }

        static float MeasureFacing(Library.Model m, AnimationClip walk)
        {
            var go = (GameObject)Object.Instantiate(m.prefab);
            var a = go.GetComponentInChildren<Animator>();
            float y = GMCoreBuild.MeasureYaw(a, go.transform, walk);
            Object.DestroyImmediate(go);
            return y;
        }

        // ------------------------------------------------------------------ attack sheets

        static void Sheets()
        {
            foreach (var key in new[] { "k_atk1", "k_atk2", "k_atk3", "k_atk4", "k_atk5", "k_atk2h", "k_roll", "k_run_F", "k_walk", "k_idle", "h_idle", "h_a1", "h_a2", "h_a3", "h_heavy", "h_cleave", "h_spin", "h_thrust", "h_stab", "h_ward", "h_dodge", "e_attack", "e_slam" })
            {
                var c = Library.Clip(key); if (c == null) continue;
                int frames = 10;
                var cam = Stage(240 * frames, 400, out var rt);
                var holder = new GameObject("hero");
                var body = HeroBody.Create(holder.transform, new HeroLook(), 0, true);
                holder.transform.rotation = Quaternion.Euler(0, 150, 0);
                var a = body.animator;
                var g = Graph(a, c.clip, out var p);
                cam.fieldOfView = 32; cam.transform.position = new Vector3(0, 1.2f, -5.6f); cam.transform.LookAt(new Vector3(0, 1.0f, 0));
                var sheet = new Texture2D(240 * frames, 400, TextureFormat.RGB24, false);
                var single = new RenderTexture(240, 400, 24) { antiAliasing = 4 };
                cam.targetTexture = single;
                for (int i = 0; i < frames; i++)
                {
                    float t = c.clip.length * i / (frames - 1);
                    p.SetTime(t); g.Evaluate(0); Fist(body); Bake(body.gameObject);
                    cam.Render(); RenderTexture.active = single;
                    var f = new Texture2D(240, 400, TextureFormat.RGB24, false); f.ReadPixels(new Rect(0, 0, 240, 400), 0, 0); f.Apply();
                    // mark the hit frame with a red bar
                    if (c.hit > 0 && Mathf.Abs(t - c.hit) <= c.clip.length / (frames - 1) * 0.5f) for (int x = 0; x < 240; x++) for (int y = 0; y < 6; y++) f.SetPixel(x, y, Color.red);
                    sheet.SetPixels(240 * i, 0, 240, 400, f.GetPixels()); Object.DestroyImmediate(f);
                }
                // close-up of the sword hand at the hit frame (or mid-idle)
                if (key == "h_idle" || key == "h_a1" || key == "h_heavy")
                {
                    p.SetTime(key == "h_idle" ? 0.6f : c.hit); g.Evaluate(0); Bake(body.gameObject);
                    var hand = body.rightHand.position; var tr = holder.transform;
                    var close = new RenderTexture(640, 640, 24) { antiAliasing = 4 };
                    cam.targetTexture = close; cam.fieldOfView = 24f;
                    cam.transform.position = hand + tr.right * 1.0f + tr.forward * 0.9f + Vector3.up * 0.3f; cam.transform.LookAt(hand);
                    cam.Render(); RenderTexture.active = close;
                    var ct = new Texture2D(640, 640, TextureFormat.RGB24, false); ct.ReadPixels(new Rect(0, 0, 640, 640), 0, 0); ct.Apply();
                    File.WriteAllBytes(Path.Combine(Out, "grip_closeup_" + key + ".png"), ct.EncodeToPNG());
                    cam.targetTexture = single; cam.fieldOfView = 32; cam.transform.position = new Vector3(0, 1.2f, -5.6f); cam.transform.LookAt(new Vector3(0, 1.0f, 0));
                }
                RenderTexture.active = null; g.Destroy(); sheet.Apply();
                File.WriteAllBytes(Path.Combine(Out, "sheet_" + key + ".png"), sheet.EncodeToPNG());
            }
        }

        // ------------------------------------------------------------------ sword and fist (owner: "hands are not closed")

        static readonly string[] SwordCandidates =
        {
            "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_01.prefab", "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_02.prefab",
            "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_03.prefab", "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_04.prefab",
            "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_05.prefab", "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_06.prefab",
            "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_07.prefab", "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_08.prefab",
            "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_09.prefab", "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Small_01.prefab",
            "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Small_02.prefab", "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Small_03.prefab",
            "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Sword_01.prefab", "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Sword_02.prefab",
            "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Sword_03.prefab", "Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Sword_03.prefab",
        };

        /// grip_swords.png: every candidate sword upright, numbered left to right (see grip_swords.txt).
        /// grip_hands.png: close-ups of the hero's right hand on the sword in the idle and at the first hit, with the
        /// fist muscle at -0.9 / 0 / +0.9, to read which sign closes the hand.
        public static void Grips()
        {
            Directory.CreateDirectory(Out);
            var cam = Stage(150 * SwordCandidates.Length, 1040, out var rt);
            foreach (var pl in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (pl.name == "Plane") pl.enabled = false;
            var lines = new List<string>();
            for (int i = 0; i < SwordCandidates.Length; i++)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(SwordCandidates[i]);
                if (!src) { lines.Add($"{i + 1}: MISSING {SwordCandidates[i]}"); continue; }
                var go = (GameObject)Object.Instantiate(src);
                go.transform.position = new Vector3(i * 0.5f, 0.05f, 0); go.transform.rotation = Quaternion.identity;
                var flat = (GameObject)Object.Instantiate(src);
                flat.transform.position = new Vector3(i * 0.5f, -1.75f, 0); flat.transform.rotation = Quaternion.Euler(0, 90, 0);
                var b = new Bounds(go.transform.position, Vector3.zero); foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                lines.Add($"{i + 1}: {Path.GetFileNameWithoutExtension(SwordCandidates[i])} ({SwordCandidates[i].Split('/')[2]}) height {b.size.y:0.00}");
            }
            cam.orthographic = true; cam.orthographicSize = 1.7f;
            cam.transform.position = new Vector3((SwordCandidates.Length - 1) * 0.25f, -0.25f, -10f); cam.transform.rotation = Quaternion.identity;
            Save(cam, rt, "grip_swords");
            File.WriteAllLines(Path.Combine(Out, "grip_swords.txt"), lines);

            // hands
            var clips = new[] { Library.AnimClip("h_idle"), Library.AnimClip("h_a1"), Library.AnimClip("h_run") };
            var times = new[] { 0.5f, Library.Clip("h_a1")?.hit ?? 0.4f, 0.2f };
            var values = new[] { 0f, 0.6f, 1f };
            int cols = clips.Length * values.Length;
            var pixels = new Color[360 * cols * 420];
            int col = 0; var curl = new List<string>();
            foreach (var v in values)
                for (int c = 0; c < clips.Length; c++)
                {
                    var camC = Stage(360, 420, out var rtC);      // a fresh scene per close-up, as the attack sheets do
                    var holder = new GameObject("hero"); holder.transform.rotation = Quaternion.Euler(0, 150, 0);
                    var body = HeroBody.Create(holder.transform, new HeroLook(), 0, true);
                    var g = Graph(body.animator, clips[c], out var p); p.SetTime(times[c]); g.Evaluate(0); g.Destroy();
                    var hg = body.animator.GetComponent<HandGrip>();
                    hg.right = v; hg.left = v * 0.35f; hg.Setup(); hg.ApplyNow();
                    var tip = body.animator.GetBoneTransform(HumanBodyBones.RightIndexDistal); var palmB = body.rightHand;
                    curl.Add($"fist {v:0.0}, {clips[c].name}: index tip to wrist {(tip && palmB ? (tip.position - palmB.position).magnitude : -1):0.000} m");
                    Bake(body.gameObject);
                    var hand = body.rightHand.position;
                    var tr = holder.transform;
                    camC.fieldOfView = 26f;
                    camC.transform.position = hand + tr.right * 0.9f + tr.forward * 0.8f + Vector3.up * 0.2f; camC.transform.LookAt(hand + Vector3.up * 0.05f);
                    camC.Render(); RenderTexture.active = rtC;
                    var f = new Texture2D(360, 420, TextureFormat.RGB24, false); f.ReadPixels(new Rect(0, 0, 360, 420), 0, 0); f.Apply();
                    var fp = f.GetPixels(); Object.DestroyImmediate(f);
                    for (int y = 0; y < 420; y++) for (int x = 0; x < 360; x++) pixels[y * 360 * cols + col * 360 + x] = fp[y * 360 + x];
                    col++;
                }
            RenderTexture.active = null;
            var sheet = new Texture2D(360 * cols, 420, TextureFormat.RGB24, false); sheet.SetPixels(pixels); sheet.Apply();
            File.WriteAllBytes(Path.Combine(Out, "grip_hands.png"), sheet.EncodeToPNG());
            File.WriteAllText(Path.Combine(Out, "grip_hands.txt"), "Columns: fist 0 (idle, hit, run), 0.6 (idle, hit, run), 1.0 (idle, hit, run): the hero's fist amount is 1. Sword: " + GMCoreBuild.HeroSwordPath + "\n" + string.Join("\n", curl));
        }

        // ------------------------------------------------------------------ round 6: candidate clips (casts, strikes, runs)

        const string KM = "Assets/Kevin Iglesias/Human Animations/Animations/Male/";
        const string SP = KM + "Combat/Spellcasting/";
        static readonly (string name, string path)[] Candidates =
        {
            ("direct1h_L", SP + "MagicAttacks/Directional/HumanM@MagicAttackDirect1H01_L.fbx"),
            ("call1h01_L", SP + "MagicAttacks/Call/HumanM@MagicAttackCall1H01_L.fbx"),
            ("call1h02_L", SP + "MagicAttacks/Call/HumanM@MagicAttackCall1H02_L.fbx"),
            ("ground01_L", SP + "MagicAttacks/Ground/HumanM@MagicAttackGround01_L.fbx"),
            ("omni01", SP + "MagicAttacks/Omnidirectional/HumanM@MagicAttackOmni01.fbx"),
            ("special01", SP + "MagicAttacks/Special/HumanM@SpecialMagicAttack01.fbx"),
            ("castblock_L_hit", SP + "HumanM@CastingBlock01_L - Hit.fbx"),
            ("castblock_L_loop", SP + "HumanM@CastingBlock01_L - Loop.fbx"),
            ("casting_enter", SP + "HumanM@CastingEnter01.fbx"),
            ("casting_exit", SP + "HumanM@CastingExit01.fbx"),
            ("atk2h01", KM + "Combat/2H/HumanM@Attack2H01.fbx"),
            ("atk2h02", KM + "Combat/2H/HumanM@Attack2H02.fbx"),
            ("atk2h03", KM + "Combat/2H/HumanM@Attack2H03.fbx"),
            ("atk2h04", KM + "Combat/2H/HumanM@Attack2H04.fbx"),
            ("atkdw01", KM + "Combat/1H/HumanM@AttackDW01.fbx"),
            ("atkdw02", KM + "Combat/1H/HumanM@AttackDW02.fbx"),
            ("atk1h03_R", KM + "Combat/1H/HumanM@Attack1H03_R.fbx"),
            ("sprint_F", KM + "Movement/Sprint/HumanM@Sprint01_Forward.fbx"),
            ("straferun_FL", KM + "Movement/Strafe/StrafeRun/HumanM@StrafeRun01_ForwardLeft.fbx"),
            ("run_F", KM + "Movement/Run/HumanM@Run01_Forward.fbx"),
        };

        /// docs/shots/core_preview/cand_<name>.png: 12 frames of each candidate on the hero (side-front view), plus
        /// cand_clips.txt with lengths, root-motion speeds and the left/right hand peak times (the cast / hit frames).
        public static void CandidateSheets()
        {
            Directory.CreateDirectory(Out);
            var lines = new List<string>();
            foreach (var (name, path) in Candidates)
            {
                var clip = GMCoreBuild.FbxClip(path);
                if (!clip) { lines.Add($"{name}: MISSING {path}"); continue; }
                string rmPath = path.Replace("/HumanM@", "/RootMotion/HumanM@").Replace(".fbx", " [RM].fbx");
                var rm = GMCoreBuild.FbxClip(rmPath);
                Sheet("cand_" + name, clip, 12, 0f, false, out float lPeak, out float rPeak);
                lines.Add($"{name}: {clip.length:0.000}s loop {clip.isLooping} | left-hand peak {lPeak:0.000}s, right-hand peak {rPeak:0.000}s" +
                          (rm ? $" | root-motion speed {rm.averageSpeed.magnitude:0.00} m/s" : ""));
            }
            // run variant a: Run01 with the arms (and optionally the body) from the 1H combat idle on a masked layer
            var run = GMCoreBuild.FbxClip(KM + "Movement/Run/HumanM@Run01_Forward.fbx");
            var guard = GMCoreBuild.FbxClip(KM + "Combat/1H/HumanM@CombatIdle1H01.fbx");
            var sprint = GMCoreBuild.FbxClip(KM + "Movement/Sprint/HumanM@Sprint01_Forward.fbx");
            foreach (var (n, w, body) in new[] { ("run_guard_arms70", 0.7f, false), ("run_guard_arms85", 0.85f, false), ("run_guard_armsbody70", 0.7f, true) })
                Sheet("cand_" + n, run, 12, w, body, out _, out _, guard);
            Sheet("cand_sprint_guard70", sprint, 12, 0.7f, false, out _, out _, guard);
            File.WriteAllLines(Path.Combine(Out, "cand_clips.txt"), lines);
        }

        public static AvatarMask Mask(bool body)
        {
            var m = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) m.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            m.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            m.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            m.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            m.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            if (body) m.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            return m;
        }

        static void Sheet(string file, AnimationClip clip, int frames, float layerW, bool maskBody, out float lPeak, out float rPeak, AnimationClip over = null)
        {
            var cam = Stage(240 * frames, 400, out _);
            var holder = new GameObject("hero");
            var body = HeroBody.Create(holder.transform, new HeroLook(), 0, true);
            holder.transform.rotation = Quaternion.Euler(0, 110, 0);
            var a = body.animator;
            var g = PlayableGraph.Create("cand"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a);
            var p = AnimationClipPlayable.Create(g, clip);
            AnimationClipPlayable q = default;
            if (over)
            {
                var lm = AnimationLayerMixerPlayable.Create(g, 2);
                q = AnimationClipPlayable.Create(g, over);
                g.Connect(p, 0, lm, 0); g.Connect(q, 0, lm, 1);
                lm.SetInputWeight(0, 1); lm.SetInputWeight(1, layerW);
                lm.SetLayerMaskFromAvatarMask(1, Mask(maskBody));   // made after Stage: a new scene unloads loose objects
                o.SetSourcePlayable(lm);
            }
            else o.SetSourcePlayable(p);
            // hand peaks
            var lh = a.GetBoneTransform(HumanBodyBones.LeftHand); var rh = a.GetBoneTransform(HumanBodyBones.RightHand);
            float step = 1f / 60f, lb = 0, rb = 0; lPeak = rPeak = 0;
            p.SetTime(0); g.Evaluate(0); Vector3 lp = lh.position, rp = rh.position;
            for (float t = step; t <= clip.length; t += step)
            {
                p.SetTime(t); g.Evaluate(0);
                float lv = (lh.position - lp).magnitude / step, rv = (rh.position - rp).magnitude / step; lp = lh.position; rp = rh.position;
                if (lv > lb) { lb = lv; lPeak = t; }
                if (rv > rb) { rb = rv; rPeak = t; }
            }
            cam.fieldOfView = 32; cam.transform.position = new Vector3(0, 1.2f, -5.6f); cam.transform.LookAt(new Vector3(0, 1.0f, 0));
            var sheet = new Texture2D(240 * frames, 400, TextureFormat.RGB24, false);
            var single = new RenderTexture(240, 400, 24) { antiAliasing = 4 };
            cam.targetTexture = single;
            for (int i = 0; i < frames; i++)
            {
                float t = clip.length * i / (frames - 1);
                p.SetTime(t); if (over) q.SetTime(t * over.length / Mathf.Max(0.01f, clip.length)); g.Evaluate(0); Fist(body); Bake(body.gameObject);
                cam.Render(); RenderTexture.active = single;
                var f = new Texture2D(240, 400, TextureFormat.RGB24, false); f.ReadPixels(new Rect(0, 0, 240, 400), 0, 0); f.Apply();
                if (Mathf.Abs(t - lPeak) <= clip.length / (frames - 1) * 0.5f) for (int x = 0; x < 240; x++) for (int y = 0; y < 6; y++) f.SetPixel(x, y, Color.cyan);
                if (Mathf.Abs(t - rPeak) <= clip.length / (frames - 1) * 0.5f) for (int x = 0; x < 240; x++) for (int y = 6; y < 12; y++) f.SetPixel(x, y, Color.red);
                sheet.SetPixels(240 * i, 0, 240, 400, f.GetPixels()); Object.DestroyImmediate(f);
            }
            RenderTexture.active = null; g.Destroy(); sheet.Apply();
            File.WriteAllBytes(Path.Combine(Out, file + ".png"), sheet.EncodeToPNG());
        }

        // ------------------------------------------------------------------ round 9: lord candidates

        static readonly string[] LordCandidates =
        {
            "Assets/Synty/PolygonDarkFantasy/Prefabs/Characters/SM_Chr_DarkLord_Male_01.prefab",
            "Assets/Synty/PolygonFantasyRivals/Prefabs/Characters/SM_Chr_EvilGod_01.prefab",
            "Assets/Synty/PolygonFantasyRivals/Prefabs/Characters/SM_Chr_AncientWarrior_01.prefab",
            "Assets/Synty/PolygonDungeonRealms/Prefabs/Characters/Chr_Undead_Knight_01.prefab",
            "Assets/Synty/PolygonDarkFortress/Prefabs/Characters/SM_Chr_Plague_Lord_01.prefab",
            "Assets/Synty/PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Skeleton_HeavyArmor_01.prefab",
            "Assets/Synty/PolygonDarkFortress/Prefabs/Characters/SM_Chr_Knight_01.prefab",
            "Assets/Synty/PolygonDarkFortress/Prefabs/Characters/SM_Chr_Undead_02.prefab",
        };

        /// docs/shots/core_preview/lord_lineup.png: each candidate in the Kevin 2H combat idle, front and three-quarter.
        public static void LordLineup()
        {
            Directory.CreateDirectory(Out);
            int n = LordCandidates.Length;
            var cam = Stage(320 * n, 760, out var rt);
            var idle = GMCoreBuild.FbxClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/2H/HumanM@CombatIdle2H01.fbx");
            var lines = new List<string>();
            for (int i = 0; i < n; i++)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(LordCandidates[i]);
                if (!src) { lines.Add($"{i + 1}: MISSING {LordCandidates[i]}"); continue; }
                for (int row = 0; row < 2; row++)
                {
                    var go = (GameObject)Object.Instantiate(src);
                    go.transform.position = new Vector3(i * 3f, row == 0 ? 0f : -2.8f, 0);
                    go.transform.rotation = Quaternion.Euler(0, row == 0 ? 180f : 140f, 0);
                    var a = go.GetComponentInChildren<Animator>();
                    if (a && a.avatar && a.avatar.isHuman && idle) { var g = Graph(a, idle, out var p); p.SetTime(0.3f); g.Evaluate(0); g.Destroy(); }
                    Bake(go);
                    if (row == 0)
                    {
                        var b = new Bounds(go.transform.position, Vector3.zero); foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                        lines.Add($"{i + 1}: {Path.GetFileNameWithoutExtension(LordCandidates[i])} height {b.size.y:0.00} m, humanoid {(a && a.avatar && a.avatar.isHuman)}");
                    }
                }
            }
            foreach (var pl in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (pl.name == "Plane") pl.enabled = false;
            cam.orthographic = true; cam.orthographicSize = 2.8f;
            cam.transform.position = new Vector3((n - 1) * 1.5f, -0.35f, -20f); cam.transform.rotation = Quaternion.identity;
            Save(cam, rt, "lord_lineup");
            File.WriteAllLines(Path.Combine(Out, "lord_lineup.txt"), lines);
        }

        public static void GenerateAndGrips() { GMCoreBuild.Generate(); Grips(); All(); }
        public static void GripsOnly() { Grips(); Sheets(); Looks(); }
        public static void GenerateAndSheets() { GMCoreBuild.Generate(); Sheets(); }
        public static void SwordsAndSheets() { GMCoreBuild.Generate(); Grips(); Sheets(); }
        public static void EverythingWithGrips() { GMCoreBuild.Generate(); Grips(); All(); GMCoreBuild.BuildExe(); }

        // ------------------------------------------------------------------ clothing candidates (owner: not naked)

        /// One figure per outfit number: torso, arms, hips, legs and feet of that number from Sorcerers (top row) and
        /// Knights (bottom row), each with its preset colour map. Used to pick the plainest cloth parts.
        public static void Clothes()
        {
            Directory.CreateDirectory(Out);
            const string O = "Assets/Synty/SidekickCharacters/Resources/Meshes/Outfits/";
            var idle = Library.AnimClip("h_idle_plain");
            var rows = new[] { ("FantasySorcerers", "SORC", 6), ("FantasyKnights", "KNGT", 6) };
            var cam = Stage(260 * 7, 520 * 2, out var rt);
            var lines = new List<string>();
            for (int r = 0; r < rows.Length; r++)
            {
                var (pack, code, n) = rows[r];
                var tex = GMCoreBuild.ReadableCopy(AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Synty/SidekickCharacters/Characters/{pack}/{pack}_01/Textures/T_{pack}_01ColorMap.png"), "cand_" + code);
                for (int i = 0; i <= n; i++)
                {
                    var holder = new GameObject("c"); holder.transform.position = new Vector3(i * 1.3f, r * -2.4f + 2.4f, 0); holder.transform.rotation = Quaternion.Euler(0, 180, 0);
                    var body = HeroBody.Create(holder.transform, new HeroLook { hair = 3, beard = 2 }, 0, false);
                    if (i > 0)
                    {
                        var g = new Library.Gear { id = "cand", slot = HeroBody.Slot.Chest, colorMap = tex };
                        var g2 = new Library.Gear { id = "cand2", slot = HeroBody.Slot.Legs, colorMap = tex };
                        var g3 = new Library.Gear { id = "cand3", slot = HeroBody.Slot.Arms, colorMap = tex };
                        foreach (var c in new[] { "10TORS" }) Add(g, O + pack + $"/SK_FANT_{code}_{i:00}_{c}_HU01.fbx");
                        foreach (var c in new[] { "11AUPL", "12AUPR", "13ALWL", "14ALWR", "15HNDL", "16HNDR" }) Add(g3, O + pack + $"/SK_FANT_{code}_{i:00}_{c}_HU01.fbx");
                        foreach (var c in new[] { "17HIPS", "18LEGL", "19LEGR", "20FOTL", "21FOTR" }) Add(g2, O + pack + $"/SK_FANT_{code}_{i:00}_{c}_HU01.fbx");
                        body.Equip(g); body.Equip(g2); body.Equip(g3);
                        lines.Add($"{code} {i:00}: chest {g.parts.Count}, arms {g3.parts.Count}, legs {g2.parts.Count}");
                    }
                    var gr = Graph(body.animator, idle, out var p); p.SetTime(0.4f); gr.Evaluate(0); gr.Destroy();
                    Bake(body.gameObject);
                }
            }
            cam.orthographic = true; cam.orthographicSize = 2.5f;
            cam.transform.position = new Vector3(3 * 1.3f, 1.3f, -20f); cam.transform.rotation = Quaternion.identity;
            Save(cam, rt, "clothes_candidates");
            File.WriteAllLines(Path.Combine(Out, "clothes_candidates.txt"), lines);
            Debug.Log("[GMCorePreview] clothes candidates " + string.Join(" | ", lines));
        }

        /// Single-part rows for the lower body: which Knights / Sorcerers legs, feet and hips are cloth.
        public static void ClothesLegs()
        {
            Directory.CreateDirectory(Out);
            const string O = "Assets/Synty/SidekickCharacters/Resources/Meshes/Outfits/";
            var idle = Library.AnimClip("h_idle_plain");
            var rows = new (string pack, string code, string[] parts, int n)[]
            {
                ("FantasyKnights", "KNGT", new[] { "17HIPS" }, 5), ("FantasyKnights", "KNGT", new[] { "18LEGL", "19LEGR" }, 4),
                ("FantasyKnights", "KNGT", new[] { "20FOTL", "21FOTR" }, 4), ("FantasySorcerers", "SORC", new[] { "18LEGL", "19LEGR" }, 6),
                ("FantasySorcerers", "SORC", new[] { "20FOTL", "21FOTR" }, 6), ("FantasySorcerers", "SORC", new[] { "10TORS", "11AUPL", "12AUPR", "13ALWL", "14ALWR" }, 6),
            };
            var cam = Stage(200 * 6, 360 * rows.Length, out var rt);
            for (int r = 0; r < rows.Length; r++)
            {
                var row = rows[r];
                var tex = GMCoreBuild.ReadableCopy(AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Synty/SidekickCharacters/Characters/{row.pack}/{row.pack}_01/Textures/T_{row.pack}_01ColorMap.png"), "cand_" + row.code);
                for (int i = 1; i <= row.n; i++)
                {
                    var holder = new GameObject("c"); holder.transform.position = new Vector3((i - 1) * 1.2f, -r * 2.1f, 0); holder.transform.rotation = Quaternion.Euler(0, 180, 0);
                    var body = HeroBody.Create(holder.transform, new HeroLook(), 0, false);
                    var g = new Library.Gear { id = "cand", slot = row.parts[0].Contains("TORS") ? HeroBody.Slot.Chest : HeroBody.Slot.Legs, colorMap = tex };
                    foreach (var c in row.parts) Add(g, O + row.pack + $"/SK_FANT_{row.code}_{i:00}_{c}_HU01.fbx");
                    body.Equip(g);
                    var gr = Graph(body.animator, idle, out var p); p.SetTime(0.4f); gr.Evaluate(0); gr.Destroy();
                    Bake(body.gameObject);
                }
            }
            cam.orthographic = true; cam.orthographicSize = rows.Length * 2.1f * 0.5f;
            cam.transform.position = new Vector3(2.5f * 1.2f, 1.0f - (rows.Length - 1) * 1.05f, -20f); cam.transform.rotation = Quaternion.identity;
            Save(cam, rt, "clothes_legs");
        }

        static void Fist(HeroBody body)
        {
            var hg = body.animator.GetComponent<HandGrip>();
            if (hg) hg.ApplyNow();
        }

        static void Add(Library.Gear g, string path)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (fbx) g.parts.Add(fbx);
        }

        // ------------------------------------------------------------------ hero creation and gear

        static void Looks()
        {
            var idle = Library.AnimClip("h_idle_plain") ?? Library.AnimClip("h_idle");
            var looks = new[]
            {
                new HeroLook(),
                new HeroLook { masculine01 = 1f, heavy01 = 0.8f, muscular01 = 0.3f, head = 1, hair = 0, beard = 4, skinTone = 4, hairColour = 0 },
                new HeroLook { masculine01 = 0.9f, heavy01 = 0.1f, muscular01 = 0.9f, head = 0, hair = 5, beard = 7, skinTone = 1, hairColour = 2 },
                new HeroLook { masculine01 = 0.0f, heavy01 = 0.3f, muscular01 = 0.4f, head = 3, hair = 8, beard = 0, skinTone = 2, hairColour = 4 },
                new HeroLook { masculine01 = 0.2f, heavy01 = 0.6f, muscular01 = 0.8f, head = 2, hair = 2, beard = 0, skinTone = 5, hairColour = 5 },
            };
            var lib = Library.I;
            // gear steps: plain, +helm, +chest, +arms, +legs (set 1), then full set 2
            var gearSteps = new List<List<Library.Gear>>();
            var set1 = lib.gear.Where(g => g.id.StartsWith("knight1_")).ToList();
            var set2 = lib.gear.Where(g => g.id.StartsWith("knight4_")).ToList();
            for (int i = 0; i <= set1.Count; i++) gearSteps.Add(set1.Take(i).ToList());
            gearSteps.Add(set2);
            int n = looks.Length + gearSteps.Count;
            var cam = Stage(300 * n, 560, out var rt);
            var report = new List<string>();
            for (int i = 0; i < n; i++)
            {
                var holder = new GameObject("hero" + i);
                holder.transform.position = new Vector3(i * 1.5f, 0, 0);
                holder.transform.rotation = Quaternion.Euler(0, 165, 0);
                var look = i < looks.Length ? looks[i] : looks[0];
                var body = HeroBody.Create(holder.transform, look, 0, true);
                if (i >= looks.Length) foreach (var g in gearSteps[i - looks.Length]) body.Equip(g);
                var gr = Graph(body.animator, idle, out var p); p.SetTime(0.4f); gr.Evaluate(0); gr.Destroy();
                Fist(body);
                Bake(body.gameObject);
                report.Add($"#{i}: parts {body.PartCount}, gear [{string.Join(", ", body.equipped.Values.Select(g => g.name))}]");
            }
            cam.orthographic = true; cam.orthographicSize = 1.25f * 1.05f;
            cam.orthographicSize = Mathf.Max(1.2f, n * 1.5f / (2f * cam.aspect));
            cam.transform.position = new Vector3((n - 1) * 0.75f, 1.0f, -20f); cam.transform.rotation = Quaternion.identity;
            Save(cam, rt, "hero_looks_and_gear");
            File.WriteAllLines(Path.Combine(Out, "hero_looks_and_gear.txt"), report);
        }
    }
}
