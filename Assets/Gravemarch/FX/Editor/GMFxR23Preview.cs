using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// Round 23 editor renders (the player versions come from GMFxSheet in a player): the enrage colour sheet (three candidates,
    /// each on an armoured skeleton and a Thrall beside a grave tell, a rift, a red-glowing captain, a Frost and a Hex effect,
    /// the war-table view and third person) and the pursuit look (faint wisps, then enraged beside a red captain).
    /// Writes docs/shots/round23/vfx/editor/*.png. Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxR23Preview.All
    public static class GMFxR23Preview
    {
        const int W = 1280, H = 720;
        static string Out => Path.GetFullPath("docs/shots/round23/vfx/editor");
        static Vector3 hp, fwd, side; static Transform stage; static float now;
        class Inst { public GameObject go; public ParticleSystem[] ps; }
        static readonly List<Inst> live = new();

        public static void All() { GMFxPursuitBuild.BuildOnly(); Sheet("Battle_ColdHarrow", "night"); Sheet("Battle_VesperAbbey", "abbey"); }

        static void Open(string scene)
        {
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/" + scene + ".unity", OpenSceneMode.Single);
            Physics.SyncTransforms();
            var m = Object.FindAnyObjectByType<BattleMarkers>();
            fwd = m && m.heroStart ? m.heroStart.forward : Vector3.forward; fwd.y = 0; fwd.Normalize(); side = Vector3.Cross(Vector3.up, fwd);
            hp = Ground((m ? m.centre : Vector3.zero) - fwd * 2f);
        }
        static Vector3 Ground(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var hit, 80f, ~((1 << 2) | (1 << 8) | (1 << 9)), QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
            return p;
        }
        static Vector3 At(float x, float z) => Ground(hp + side * x + fwd * z);

        static void Pose(Animator a, AnimationClip clip, float phase)
        {
            if (!a || !clip) return;
            a.Rebind();
            var g = PlayableGraph.Create("pose"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
            p.SetTime(clip.length * phase); g.Evaluate(0); g.Destroy();
        }

        class Foe { public GameObject go; public List<Renderer> body = new(), weapon = new(); }

        /// A posed enemy model, its skinned body baked (live skinned meshes render untextured in batch mode).
        static Foe Put(string key, Vector3 p, float scale, AnimationClip clip, float phase)
        {
            var m = Library.GetModel(key); if (m == null || !m.prefab) { Debug.LogError("[GMFxR23Preview] no model " + key); return null; }
            var f = new Foe { go = (GameObject)Object.Instantiate(m.prefab, stage) };
            f.go.transform.position = p; f.go.transform.localScale = Vector3.one * scale;
            Vector3 lk = hp - p; lk.y = 0; f.go.transform.rotation = Quaternion.LookRotation(lk.normalized) * Quaternion.Euler(0, m.yawFix, 0);
            Pose(f.go.GetComponentInChildren<Animator>(), clip, phase);
            foreach (var smr in f.go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr.enabled || !smr.sharedMesh) continue;
                bool wep = false; for (var t = smr.transform; t; t = t.parent) if (t.name.StartsWith("GM_Weapon") || t.name.StartsWith("GM_Bow")) { wep = true; break; }
                var b = new GameObject("baked_" + smr.name); b.transform.SetParent(stage, false);
                var mesh = new Mesh(); smr.BakeMesh(mesh, true);
                b.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = b.AddComponent<MeshRenderer>(); mr.sharedMaterials = smr.sharedMaterials;
                b.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                smr.enabled = false; (wep ? f.weapon : f.body).Add(mr);
            }
            foreach (var mr in f.go.GetComponentsInChildren<MeshRenderer>(true))
                for (var t = mr.transform; t; t = t.parent) if (t.name.StartsWith("GM_Weapon")) { f.weapon.Add(mr); break; }
            return f;
        }

        static void Overlay(IEnumerable<Renderer> rs, Material m) { foreach (var r in rs) { var a = r.sharedMaterials.ToList(); a.Add(m); r.sharedMaterials = a.ToArray(); } }
        static void Enraged(Foe f, Color c) { var (w, rim) = GMFxPursuit.Materials(c); Overlay(f.weapon, w); Overlay(f.body, rim); Wisp(f.go.transform.position, c, true); }
        static void RedCaptain(Foe f)
        {
            // as Enemy.TellGlow at the end of the wind-up: the weapon's emission deep red, and the red glint at the hand
            var mpb = new MaterialPropertyBlock(); mpb.SetColor("_EmissionColor", new Color(1f, 0.08f, 0.04f) * 2.2f);
            foreach (var r in f.weapon) { foreach (var mat in r.sharedMaterials) if (mat) mat.EnableKeyword("_EMISSION"); r.SetPropertyBlock(mpb); }
            var hand = f.go.GetComponentInChildren<Animator>()?.GetBoneTransform(HumanBodyBones.RightHand);
            Spawn("e_tell_glint", hand ? hand.position : f.go.transform.position + Vector3.up * 1.4f, Quaternion.identity, 1.25f);
        }

        static Inst Spawn(string key, Vector3 pos, Quaternion rot, float scale = 1f, float pre = 0f)
        {
            var pf = Library.Fx(key) ?? AssetDatabase.LoadAssetAtPath<GameObject>($"{GMFxKit.Root}Sigil/FX_Sigil_{key}.prefab");
            if (!pf) { Debug.LogError("[GMFxR23Preview] MISSING fx " + key); return null; }
            var go = (GameObject)Object.Instantiate(pf, stage); go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale = Vector3.one * scale;
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            var i = new Inst { go = go, ps = go.GetComponentsInChildren<ParticleSystem>(true) };
            foreach (var p in i.ps) { var m = p.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy; p.Simulate(pre, true, true, false); }
            live.Add(i); return i;
        }

        static void Wisp(Vector3 feet, Color c, bool enraged)
        {
            var i = Spawn(enraged ? "pursuit_wisp_enraged" : "pursuit_wisp", feet, Quaternion.identity, 1f, 2f);
            if (i == null) return;
            float k = enraged ? 1f : 0.3f; Color cl = c.linear; var mpb = new MaterialPropertyBlock();
            foreach (var r in i.go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith("fin_")) continue;
                mpb.Clear(); mpb.SetColor("_ColorEdge", cl * 0.25f * k); mpb.SetColor("_ColorMid", cl * 1.1f * k); mpb.SetColor("_ColorCore", Color.Lerp(cl, Color.white, 0.35f) * 1.6f * k);
                r.SetPropertyBlock(mpb);
            }
        }

        static Camera Cam(bool high)
        {
            var cg = new GameObject("cam"); cg.transform.SetParent(stage, false); var cam = cg.AddComponent<Camera>();
            // the game's cameras: the war-table (pitch 50, FOV 40, 19 m) and third person (6.4 m behind, pitch 14, FOV 62, shoulder 0.35)
            Quaternion rot; Vector3 look; float dist, fov;
            if (high) { rot = Quaternion.LookRotation(fwd) * Quaternion.Euler(50, 0, 0); look = hp + Vector3.up + fwd * 3f; dist = 19f; fov = 40f; }
            else { rot = Quaternion.LookRotation(fwd) * Quaternion.Euler(14, 0, 0); look = hp + Vector3.up * 1.55f + side * 0.35f; dist = 6.4f; fov = 62f; }
            cg.transform.SetPositionAndRotation(look - rot * Vector3.forward * dist, rot);
            cam.fieldOfView = fov; cam.nearClipPlane = 0.2f; cam.farClipPlane = 400f; cam.allowHDR = true;
            var d = cg.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.requiresDepthTexture = true;
            cam.targetTexture = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            return cam;
        }
        static void Shoot(Camera cam, string file)
        {
            cam.Render(); cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = cam.targetTexture;
            var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(Out, file), t.EncodeToPNG()); Object.DestroyImmediate(t);
        }

        static readonly (string name, Color c)[] Candidates = { ("A_teal", GMFxPursuit.Teal), ("B_magenta", GMFxPursuit.Magenta), ("C_sulphur", GMFxPursuit.Sulphur) };

        static void Sheet(string scene, string tag)
        {
            Directory.CreateDirectory(Out);
            Open(scene);
            var walk = Library.AnimClip("e_walk") ?? Library.AnimClip("e_idle");
            foreach (var (name, c) in Candidates)
            {
                live.Clear(); var sg = new GameObject("[R23]"); stage = sg.transform;
                // the hero is left out (his body needs the live skinning); everything in the sheet is enemies and effects
                var sk = Put("FantasySkeletons_04", At(-1.4f, 4.4f), 1.05f, walk, 0.3f);
                var th = Put("CH_Thrall_A", At(1.4f, 4.4f), 0.95f, walk, 0.6f);
                var cap = Put("BoneCaptain", At(0f, 6.4f), 1.3f, walk, 0.1f) ?? Put("FantasySkeletons_02", At(0f, 6.4f), 1.3f, walk, 0.1f);
                var sk2 = Put("SkeletonSpecies_02", At(-3.0f, 7.4f), 1f, walk, 0.8f); var th2 = Put("CH_Thrall_B", At(3.0f, 7.4f), 0.95f, walk, 0.2f);
                if (sk != null) Enraged(sk, c); if (th != null) Enraged(th, c); if (cap != null) RedCaptain(cap);
                if (sk2 != null) Wisp(sk2.go.transform.position, c, false); if (th2 != null) Wisp(th2.go.transform.position, c, false);
                Spawn("spawn_grave", At(-3.4f, 2.6f), Quaternion.Euler(0, 30, 0), 1f, 0.62f);
                Spawn("spawn_rift", At(3.4f, 2.6f), Quaternion.LookRotation(-fwd), 1f, 0.6f);
                Spawn("zone_frost", At(-4.4f, 5.6f), Quaternion.identity, 0.28f, 0.8f);
                Spawn("zone_hex", At(4.4f, 5.6f), Quaternion.identity, 0.28f, 0.8f);
                foreach (bool high in new[] { true, false }) { var cam = Cam(high); Shoot(cam, $"enrage_{name}_{tag}_{(high ? "high" : "third")}.png"); cam.targetTexture.Release(); }
                Object.DestroyImmediate(sg);
            }
            Debug.Log("[GMFxR23Preview] sheet " + tag + " done");
        }
    }
}
