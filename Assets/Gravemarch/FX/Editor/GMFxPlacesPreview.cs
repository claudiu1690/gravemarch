using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// Round 21: stills of the field-place effects (Core C) in Vesper Abbey, with Core C's own props from GMFieldPlaces:
    /// docs/shots/round21/vfx/places_<take>_<cam>/still_*.png and f_*.png.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxPlacesPreview.All   (build the place effects, then render)
    public static class GMFxPlacesPreview
    {
        const int W = 1280, H = 720, Fps = 30, Sub = 4;
        static string Out => Path.GetFullPath("docs/shots/round21/vfx");

        public static void All() { GMFxPlaces.BuildOnly(); Shots(); }
        /// Both round-21 rebuilds and renders in one Unity run (places, then the loot chest at GMFX_LOOTSCALE).
        public static void AllWithChest() { GMFxLootBuild.BuildOnly(); GMFxPlaces.BuildOnly(); Shots(); GMFxR21Preview.Shots(); }

        static Vector3 centre, fwd, right; static Transform stage; static float now;
        class Inst { public GameObject go; public ParticleSystem[] ps; public float kill; }
        static readonly List<Inst> live = new();
        static readonly List<(float t, Action a)> events = new();

        public static void Shots()
        {
            string only = Environment.GetEnvironmentVariable("GMFX_ONLY") ?? "";
            Directory.CreateDirectory(Out);
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/Battle_VesperAbbey.unity", OpenSceneMode.Single);
            Physics.SyncTransforms();
            var markers = Object.FindAnyObjectByType<BattleMarkers>();
            fwd = markers && markers.heroStart ? markers.heroStart.forward : Vector3.forward; fwd.y = 0; fwd.Normalize();
            right = Vector3.Cross(Vector3.up, fwd);
            centre = Ground(markers ? markers.centre : Vector3.zero);
            foreach (var t in new[] { "urn", "shrine", "altar_blood", "altar_due", "reliquary" })
                if (only.Length == 0 || only.Contains(t)) Take(t);
            Debug.Log("[GMFxPlacesPreview] done");
        }

        static Vector3 Ground(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var hit, 80f, ~((1 << 2) | (1 << 8) | (1 << 9)), QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
            return p;
        }

        static Inst Spawn(string key, Vector3 pos, Quaternion rot, float life)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GMFxKit.Root}Sigil/FX_Sigil_{key}.prefab");
            if (!prefab) { Debug.LogError("[GMFxPlacesPreview] MISSING prefab " + key); return null; }
            var go = (GameObject)Object.Instantiate(prefab, stage); go.transform.SetPositionAndRotation(pos, rot);
            var i = new Inst { go = go, ps = go.GetComponentsInChildren<ParticleSystem>(true), kill = now + life };
            foreach (var p in i.ps) { var m = p.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy; p.Simulate(0f, false, true, false); }
            live.Add(i); return i;
        }

        static GameObject Prop(GameObject pf, Vector3 p, float yaw, float scale)
        {
            if (!pf) return null;
            var go = (GameObject)Object.Instantiate(pf, stage); go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); go.transform.localScale *= scale;
            return go;
        }

        static void Foe(Library.Model m, Vector3 p, Vector3 face)
        {
            var go = (GameObject)Object.Instantiate(m.prefab, stage); go.transform.position = p;
            go.transform.localScale = Vector3.one * (1.9f / Mathf.Max(1.6f, m.height));
            face.y = 0; go.transform.rotation = Quaternion.LookRotation(face.normalized);
            var a = go.GetComponentInChildren<Animator>(); var clip = Library.AnimClip("e_idle") ?? Library.AnimClip("e_walk");
            if (a && clip)
            {
                var g = PlayableGraph.Create("pose"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var o = AnimationPlayableOutput.Create(g, "o", a); var pl = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(pl);
                pl.SetTime(0.3f); g.Evaluate(0); g.Destroy();
            }
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr.enabled || !smr.sharedMesh) continue;
                var b = new GameObject("baked"); b.transform.SetParent(stage, false);
                var mesh = new Mesh(); smr.BakeMesh(mesh, true);
                b.AddComponent<MeshFilter>().sharedMesh = mesh; b.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
                b.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation); smr.enabled = false;
            }
        }

        static Camera MakeCam(Vector3 look, Quaternion rot, float dist, float fov)
        {
            var camGo = new GameObject("cam"); camGo.transform.SetParent(stage, false);
            var cam = camGo.AddComponent<Camera>();
            camGo.transform.SetPositionAndRotation(look - rot * Vector3.forward * dist, rot);
            cam.fieldOfView = fov; cam.nearClipPlane = 0.2f; cam.farClipPlane = 400f; cam.allowHDR = true;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.requiresDepthTexture = true;
            cam.targetTexture = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            return cam;
        }

        static void Take(string name)
        {
            now = 0; live.Clear(); events.Clear();
            var sg = new GameObject("[PlacesStage]"); stage = sg.transform;
            var lib = FieldPlacesLib.I;
            Vector3 p = Ground(centre + fwd * 4f);
            float yawToCam = Quaternion.LookRotation(-fwd).eulerAngles.y;
            var stills = new List<(float t, string label)>(); float total = 3f; float closeDist = 6f, closeH = 0.6f;
            void At(float t, Action a) => events.Add((t, a));
            Inst Kill(Inst i) { if (i != null) i.kill = now; return null; }
            switch (name)
            {
                case "urn":
                    {
                        var urn = Prop(lib ? lib.urns.FirstOrDefault() : null, p, 20f, 1f);
                        At(0.5f, () => { if (urn) Object.DestroyImmediate(urn); if (lib && lib.urnsBroken.Length > 0) Prop(lib.urnsBroken[0], p, 20f, 1f); Spawn("urn_break", p, Quaternion.identity, 2f); });
                        stills.AddRange(new[] { (0.4f, "1_urn"), (0.6f, "2_shatter"), (0.85f, "3_shards_wisp"), (1.3f, "4_wisp_rises"), (2.0f, "5_after") });
                        total = 2.3f; closeDist = 4.2f; closeH = 0.6f;
                    }
                    break;
                case "shrine":
                    {
                        Inst d = null;
                        At(0.01f, () => d = Spawn("shrine_dark", p, Quaternion.LookRotation(fwd), 900f));
                        At(2.0f, () => { d = Kill(d); Spawn("shrine_circle", p, Quaternion.LookRotation(fwd), 47f); });
                        stills.AddRange(new[] { (1.5f, "1_dormant"), (2.3f, "2_waking"), (3.0f, "3_awake") });
                        total = 3.2f; closeDist = 16f; closeH = 0.2f;
                    }
                    break;
                case "altar_blood": case "altar_due":
                    {
                        Prop(lib ? lib.altar : null, p, yawToCam, 1.1f);
                        Inst aw = null;
                        At(0.3f, () => { Spawn("altar_wake", p, Quaternion.identity, 2.5f); aw = Spawn("altar_awake", p, Quaternion.identity, 900f); });
                        At(3.2f, () => { aw = Kill(aw); Spawn(name == "altar_due" ? "altar_pact_due" : "altar_pact", p, Quaternion.identity, 2f); });
                        stills.AddRange(new[] { (0.2f, "1_asleep"), (0.55f, "2_wakes"), (1.2f, "3_burning"), (2.9f, "4_awake_held"), (3.65f, "5_pact"), (4.1f, "6_pact_shaft"), (5.0f, "7_after") });
                        total = 5.2f; closeDist = 6.5f; closeH = 0.9f;
                    }
                    break;
                case "reliquary":
                    {
                        Prop(lib ? lib.reliquary : null, p, yawToCam, 0.85f);
                        foreach (float s in new[] { -1.6f, 1.6f }) Prop(lib ? lib.brazier : null, Ground(p + right * s), yawToCam, 1.1f);
                        var sk = Library.I.models.Where(m => m.key.StartsWith("SkeletonSpecies_")).ToList();
                        for (int i = 0; i < 8 && sk.Count > 0; i++) { float a = i * 45f + 20f; var q = Ground(p + Quaternion.Euler(0, a, 0) * fwd * 3.2f); Foe(sk[i % sk.Count], q, q - p); }
                        At(0.01f, () => Spawn("reliquary_guard", p, Quaternion.identity, 900f));
                        stills.AddRange(new[] { (1.0f, "1_guarded"), (2.6f, "2_guarded_later") });
                        total = 2.8f; closeDist = 12f; closeH = 0.4f;
                    }
                    break;
            }
            var cams = new[]
            {
                (MakeCam(p + Vector3.up * closeH, Quaternion.LookRotation(Quaternion.Euler(0, 25f, 0) * fwd) * Quaternion.Euler(28, 0, 0), closeDist, 45f), "close"),
                (MakeCam(p + Vector3.up - fwd * 1.2f, Quaternion.LookRotation(fwd) * Quaternion.Euler(50, 0, 0), 19f, 40f), "high"),
            };
            var dirs = cams.Select(c => Path.Combine(Out, $"places_{name}_{c.Item2}")).ToArray();
            foreach (var d in dirs) { if (Directory.Exists(d)) foreach (var f in Directory.GetFiles(d, "*.png")) File.Delete(f); Directory.CreateDirectory(d); }
            int frames = Mathf.CeilToInt(total * Fps);
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            for (int fr = 0; fr < frames; fr++)
            {
                for (int s = 0; s < Sub; s++)
                {
                    float dt = 1f / (Fps * Sub); now += dt;
                    for (int i = 0; i < events.Count; i++) if (events[i].t <= now) { var e = events[i]; events.RemoveAt(i); i--; e.a(); }
                    for (int i = live.Count - 1; i >= 0; i--)
                    {
                        var l = live[i];
                        if (now >= l.kill || !l.go) { if (l.go) Object.DestroyImmediate(l.go); live.RemoveAt(i); continue; }
                        foreach (var ps in l.ps) ps.Simulate(dt, false, false, false);
                    }
                }
                for (int c = 0; c < cams.Length; c++)
                {
                    var cam = cams[c].Item1; cam.Render();
                    var prev = RenderTexture.active; RenderTexture.active = cam.targetTexture;
                    tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = prev;
                    File.WriteAllBytes(Path.Combine(dirs[c], $"f_{fr:0000}.png"), tex.EncodeToPNG());
                }
            }
            foreach (var d in dirs)
                foreach (var (t, label) in stills)
                {
                    int k = Mathf.Clamp(Mathf.RoundToInt(t * Fps) - 1, 0, frames - 1);
                    File.Copy(Path.Combine(d, $"f_{k:0000}.png"), Path.Combine(d, $"still_{label}.png"), true);
                }
            foreach (var (cam, _) in cams) { var rt = cam.targetTexture; cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); }
            Object.DestroyImmediate(tex); Object.DestroyImmediate(sg);
            Debug.Log($"[GMFxPlacesPreview] {name} done");
        }
    }
}
