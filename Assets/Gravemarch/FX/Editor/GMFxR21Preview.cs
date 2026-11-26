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
    /// Round 21 shots: the Warden's chest as loot (GMFxLoot.Loot), once per rarity, in Vesper Abbey: the hero 4 m from the
    /// chest with a few skeletons about. Two cameras (close 3/4, war-table). Writes docs/shots/round21/vfx/<rarity>_<cam>/
    /// f_0000.png, still_<n>_<moment>.png. Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxR21Preview.All
    public static class GMFxR21Preview
    {
        const int W = 1280, H = 720, Fps = 30, Sub = 4;
        static string Out => Path.GetFullPath("docs/shots/round21/vfx");

        public static void All() { GMFxLootBuild.BuildOnly(); Shots(); }

        static readonly (string name, int rarity, Domain? domain, string item)[] Takes =
        {
            ("worn", 0, null, "helm"), ("tempered", 1, Domain.Iron, "axe_B"), ("lordly", 2, Domain.Hex, "sword_B"), ("ancient", 3, Domain.Blood, "sword_D"),
        };

        public static void Shots()
        {
            string only = Environment.GetEnvironmentVariable("GMFX_ONLY") ?? "";
            Directory.CreateDirectory(Out);
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/Battle_VesperAbbey.unity", OpenSceneMode.Single);
            Physics.SyncTransforms();
            var markers = Object.FindAnyObjectByType<BattleMarkers>();
            fwd = markers && markers.heroStart ? markers.heroStart.forward : Vector3.forward; fwd.y = 0; fwd.Normalize();
            centre = Ground(markers ? markers.centre : Vector3.zero);
            GMFxLoot.PlayOverride = (key, pos, rot, life) => Spawn(key, pos, rot, life)?.go;
            GMFxLoot.StopOverride = go => { foreach (var l in live) if (l.go == go) l.kill = now; };
            // GMFX_LOOTSCALE (e.g. 1.4): the chest at that size, into <rarity>_<cam>_scaled (the war-table zoom check, round 21)
            float.TryParse(Environment.GetEnvironmentVariable("GMFX_LOOTSCALE") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out lootScale);
            try { foreach (var t in Takes) if (only.Length == 0 || only.Contains(t.name)) Take(t.name, t.rarity, t.domain, t.item); }
            finally { GMFxLoot.PlayOverride = null; GMFxLoot.StopOverride = null; }
            Debug.Log("[GMFxR21Preview] done -> " + Out);
        }

        static Vector3 centre, fwd; static Transform stage; static float now; static float lootScale;
        class Inst { public GameObject go; public ParticleSystem[] ps; public float kill; }
        static readonly List<Inst> live = new();

        static Vector3 Ground(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var hit, 80f, ~((1 << 2) | (1 << 8) | (1 << 9)), QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
            return p;
        }

        static Inst Spawn(string key, Vector3 pos, Quaternion rot, float life)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GMFxKit.Root}Sigil/FX_Sigil_{key}.prefab");
            if (!prefab) { Debug.LogError("[GMFxR21Preview] MISSING prefab " + key); return null; }
            var go = (GameObject)Object.Instantiate(prefab, stage);
            go.transform.SetPositionAndRotation(pos, rot);
            var i = new Inst { go = go, ps = go.GetComponentsInChildren<ParticleSystem>(true), kill = now + life };
            foreach (var p in i.ps) { var m = p.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy; p.Simulate(0f, false, true, false); }
            live.Add(i);
            return i;
        }

        static void Bake(GameObject root)
        {
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr.enabled || !smr.sharedMesh) continue;
                var b = new GameObject("baked_" + smr.name); b.transform.SetParent(stage, false);
                var mesh = new Mesh(); smr.BakeMesh(mesh, true);
                b.AddComponent<MeshFilter>().sharedMesh = mesh; b.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
                b.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                smr.enabled = false;
            }
        }

        static void Pose(Animator a, AnimationClip clip, float phase)
        {
            if (!a || !clip) return;
            var g = PlayableGraph.Create("pose"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
            p.SetTime(clip.length * phase); g.Evaluate(0); g.Destroy();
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

        static void Take(string name, int rarity, Domain? domain, string itemId)
        {
            now = 0; live.Clear();
            var sg = new GameObject("[R21Stage]"); stage = sg.transform;
            Vector3 hp = Ground(centre + fwd * 2f), cp = Ground(hp + fwd * 4f);
            var holder = new GameObject("hero"); holder.transform.SetParent(stage, false); holder.transform.SetPositionAndRotation(hp, Quaternion.LookRotation(fwd));
            var body = HeroBody.Create(holder.transform, new HeroLook { hair = 3, beard = 2 }, 0, false);
            body.ApplyGear(HeroBody.Look.Armour, "armour_C", 1); body.ApplyGear(HeroBody.Look.Gloves, "gloves_C", 1); body.ApplyGear(HeroBody.Look.Boots, "boots_C", 1);
            body.ApplyWeapon("sword_A", 1);
            Pose(body.animator, Library.AnimClip("k_idle") ?? Library.AnimClip("h_idle"), 0.3f);
            Bake(holder);
            // a few skeletons standing off, for scale
            var lib = Library.I; var rnd = new System.Random(21);
            var horde = lib.models.Where(m => m.key.StartsWith("SkeletonSpecies_")).ToList();
            for (int i = 0; i < 10 && horde.Count > 0; i++)
            {
                float a = (float)rnd.NextDouble() * 360f, r = 6f + (float)rnd.NextDouble() * 5f;
                var p = Ground(cp + Quaternion.Euler(0, a, 0) * Vector3.forward * r);
                var go = (GameObject)Object.Instantiate(horde[i % horde.Count].prefab, stage); go.transform.position = p;
                go.transform.localScale = Vector3.one * (1.9f / Mathf.Max(1.6f, horde[i % horde.Count].height));
                Vector3 lk = hp - p; lk.y = 0; go.transform.rotation = Quaternion.LookRotation(lk.normalized);
                Pose(go.GetComponentInChildren<Animator>(), Library.AnimClip("e_walk"), (float)rnd.NextDouble()); Bake(go);
            }
            // the item the chest holds: a weapon look's prefab, or a gear family's first part (a helm)
            GameObject model = null;
            if (itemId == "helm") { var f = GearLooks.I ? GearLooks.I.families.FirstOrDefault(x => x.slot == HeroBody.Look.Helm && x.parts.Count > 0) : null; model = f?.parts[0]; }
            else model = GearLooks.I?.Weapon(itemId)?.prefab;

            float t0 = 0.3f; bool started = false; float picked = -1f;
            var cams = new[]
            {
                (MakeCam((hp + cp) * 0.5f + Vector3.up * 0.9f, Quaternion.LookRotation(Quaternion.Euler(0, -60f, 0) * fwd) * Quaternion.Euler(24, 0, 0), 7.5f, 45f), "close"),
                (MakeCam(hp + Vector3.up - fwd * 1.2f + fwd * 2f, Quaternion.LookRotation(fwd) * Quaternion.Euler(50, 0, 0), 19f, 40f), "high"),
            };
            var dirs = cams.Select(c => Path.Combine(Out, $"{name}_{c.Item2}{(lootScale > 0 ? "_scaled" : "")}")).ToArray();
            foreach (var d in dirs) { if (Directory.Exists(d)) foreach (var f in Directory.GetFiles(d, "*.png")) File.Delete(f); Directory.CreateDirectory(d); }
            float total = t0 + GMFxLoot.FadeAt + GMFxLoot.FadeTime + 0.4f;
            int frames = Mathf.CeilToInt(total * Fps);
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            for (int fr = 0; fr < frames; fr++)
            {
                for (int s = 0; s < Sub; s++)
                {
                    float dt = 1f / (Fps * Sub); now += dt;
                    if (!started && now >= t0) { started = true; GMFxLoot.Loot(cp, Quaternion.LookRotation((hp - cp).normalized), holder.transform, rarity, domain, model, null, () => picked = now, lootScale > 0 ? lootScale : 1f); }
                    GMFxLoot.Tick(dt);
                    for (int i = live.Count - 1; i >= 0; i--)
                    {
                        var l = live[i];
                        if (now >= l.kill || !l.go) { if (l.go) Object.DestroyImmediate(l.go); live.RemoveAt(i); continue; }
                        foreach (var p in l.ps) if (p && p.gameObject.activeInHierarchy) p.Simulate(dt, false, false, false);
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
            var moments = new (float t, string label)[] { (0.05f, "1_closed"), (0.2f, "2_lid_bursts"), (0.55f, "3_light_spills"), (0.75f, "4_item_rises"), (1.0f, "5_item_arcs"),
                (1.45f, "6_landed_beam"), (1.9f, "7_streak_to_hero"), (2.1f, "8_pickup_burst"), (2.9f, "9_chest_dissolving"), (3.4f, "10_almost_gone"), (3.95f, "11_gone") };
            foreach (var d in dirs)
                foreach (var (t, label) in moments)
                {
                    int k = Mathf.Clamp(Mathf.RoundToInt((t0 + t) * Fps) - 1, 0, frames - 1);
                    File.Copy(Path.Combine(d, $"f_{k:0000}.png"), Path.Combine(d, $"still_{label}.png"), true);
                }
            foreach (var (cam, _) in cams) { var rt = cam.targetTexture; cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); }
            Object.DestroyImmediate(tex);
            GMFxLoot.Clear();
            Object.DestroyImmediate(sg);
            Debug.Log($"[GMFxR21Preview] {name} done ({frames} frames, item {(model ? model.name : "default")}, picked up at {picked:0.00} s)");
        }
    }
}
