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
    /// Round 20 shots: each weapon type's full combo (three combo swings and the heavy, plus Cleave's form) on the hero holding
    /// the matching weapon, in a crowd of skeletons in Vesper Abbey, with the GMFxSwing effects fired at each clip's hit frame
    /// (the right hand's peak speed, as round 19's clip probe) and the hit marks on the foes the swing really reaches.
    /// Two cameras per take: the war-table camera (pitch 50, FOV 40, 19 m) and a close 3/4 view. Also one light swing per
    /// finish (Worn, Tempered, Lordly, Ancient) per type.
    /// Writes docs/shots/round20/vfx/<type>_<take>_<cam>/f_0000.png, still_*.png, and timing.txt.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxR20Preview.All   (build the weapon effects, then render)
    ///      Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxR20Preview.Shots
    /// GMFX_ONLY (e.g. "axe" or "finish") renders a subset.
    public static class GMFxR20Preview
    {
        const int W = 1280, H = 720, Fps = 30, Sub = 4;
        static string Out => Path.GetFullPath(Environment.GetEnvironmentVariable("GMFX_OUT") ?? "docs/shots/round20/vfx");
        const string KM = "Assets/Kevin Iglesias/Human Animations/Animations/Male/", SW = "Assets/Synty/AnimationSwordCombat/Animations/Sidekick/";
        static string SA(string n) => SW + "Attack/" + n.Substring(0, n.Length - 1) + "/A_MOD_SWD_Attack_" + n + "_Neut.fbx";
        static string SA1(string n) => SW + "Attack/" + n + "/A_MOD_SWD_Attack_" + n + "_Neut.fbx";
        static string K(string sub) => KM + sub + ".fbx";

        class Move { public string label, clip; public SwingMove move; public float reach, arc, ring; public int dir, foes; public float roll; public bool crit; }
        class TypeDef { public string name, weapon; public SwingType type; public Domain domain; public Move[] combo; }

        // Moves and numbers from the brief (r19_weapon_types section 1). Clips are this harness's picks from the survey; Core's
        // movesets (docs/core_state_r20.md) decide the game. dir: +1 = the blade travels toward the hero's right.
        static TypeDef[] Types => new[]
        {
            new TypeDef { name = "sword", weapon = "sword_B", type = SwingType.Sword, domain = Domain.Iron, combo = new[] {
                new Move { label = "1_cut_right", clip = SA("LightCombo01A"), move = SwingMove.Light, reach = 2.3f, arc = 100f, dir = -1, foes = 2 },
                new Move { label = "2_cut_left", clip = SA("LightCombo01B"), move = SwingMove.Light, reach = 2.3f, arc = 100f, dir = 1, foes = 2 },
                new Move { label = "3_rising", clip = SA("LightCombo01C"), move = SwingMove.Finisher, reach = 2.6f, arc = 150f, dir = 1, foes = 3, roll = 20f, crit = true },
                new Move { label = "4_thrust", clip = SA1("HeavyStab01"), move = SwingMove.Heavy, reach = 3.4f, arc = 0f, foes = 4 } } },
            new TypeDef { name = "axe", weapon = "axe_B", type = SwingType.Axe, domain = Domain.Hex, combo = new[] {
                new Move { label = "1_sweep", clip = K("Combat/1H/HumanM@Attack1H01_R"), move = SwingMove.Light, reach = 2.4f, arc = 150f, dir = -1, foes = 4 },
                new Move { label = "2_backhand", clip = K("Combat/1H/HumanM@Attack1H02_R"), move = SwingMove.Light, reach = 2.4f, arc = 150f, dir = 1, foes = 4 },
                new Move { label = "3_chop", clip = K("Combat/1H/HumanM@Attack1H05_R"), move = SwingMove.Finisher, reach = 2.6f, arc = 90f, foes = 3 },
                new Move { label = "4_hew", clip = K("Combat/2H/HumanM@Attack2H02"), move = SwingMove.Heavy, reach = 2.8f, arc = 70f, foes = 3 } } },
            new TypeDef { name = "mace", weapon = "mace_B", type = SwingType.Mace, domain = Domain.Bone, combo = new[] {
                new Move { label = "1_cross", clip = K("Combat/1H/HumanM@Attack1H03_R"), move = SwingMove.Light, reach = 2.2f, arc = 80f, foes = 2 },
                new Move { label = "2_backhand", clip = K("Combat/1H/HumanM@Attack1H02_R"), move = SwingMove.Light, reach = 2.2f, arc = 80f, foes = 2 },
                new Move { label = "3_smash", clip = K("Combat/1H/HumanM@Attack1H05_R"), move = SwingMove.Finisher, reach = 2.4f, arc = 80f, foes = 2, ring = 1.6f },
                new Move { label = "4_slam", clip = K("Combat/2H/HumanM@Attack2H04"), move = SwingMove.Heavy, reach = 2.6f, arc = 80f, foes = 3, ring = 2.2f } } },
            new TypeDef { name = "greatsword", weapon = "sword_D", type = SwingType.Greatsword, domain = Domain.Blood, combo = new[] {
                new Move { label = "1_sweep", clip = SA("HeavyCombo01A"), move = SwingMove.Light, reach = 3.1f, arc = 200f, dir = -1, foes = 5 },
                new Move { label = "2_sweep_back", clip = SA("HeavyCombo01B"), move = SwingMove.Light, reach = 3.1f, arc = 200f, dir = 1, foes = 5 },
                new Move { label = "3_turn", clip = SA1("HeavyFlourish01"), move = SwingMove.Finisher, reach = 3.3f, arc = 360f, dir = -1, foes = 7 },
                new Move { label = "4_heavy", clip = K("Combat/2H/HumanM@Attack2H04"), move = SwingMove.Heavy, reach = 3.6f, arc = 220f, dir = -1, foes = 8 } } },
        };

        public static void All() { GMFxWeapons.BuildOnly(); Shots(); }

        public static void Shots()
        {
            string only = Environment.GetEnvironmentVariable("GMFX_ONLY") ?? "";
            Directory.CreateDirectory(Out);
            OpenScene("Battle_VesperAbbey");
            var timing = new StringBuilder();
            GMFxSwing.PlayOverride = (key, pos, rot, life) => Spawn(key, pos, rot, life)?.go;
            try
            {
                // round 20 polish (mace only, owner): only when asked by name, so the approved takes stay as they are
                if (only.IndexOf("polish", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var tm = Types.First(t => t.type == SwingType.Mace);
                    Take(tm, "combo_polish", tm.combo, Enumerable.Repeat(Finish.Tempered, tm.combo.Length).ToArray(), timing);
                    var fm = new[] { tm.combo[2], tm.combo[3], tm.combo[2], tm.combo[3] };   // the finishes on the smash and the slam (the ring shows them)
                    Take(tm, "finish_polish", fm, new[] { Finish.Worn, Finish.Tempered, Finish.Lordly, Finish.Ancient }, timing);
                }
                else
                foreach (var td in Types)
                {
                    if (Want(only, td.name + "_combo")) Take(td, "combo", td.combo, Enumerable.Repeat(Finish.Tempered, td.combo.Length).ToArray(), timing);
                    if (Want(only, td.name + "_finish"))
                    {
                        var light = td.combo[0];
                        Take(td, "finish", new[] { light, td.combo[1], light, td.combo[1] }, new[] { Finish.Worn, Finish.Tempered, Finish.Lordly, Finish.Ancient }, timing);
                    }
                }
            }
            finally { GMFxSwing.PlayOverride = null; }
            File.WriteAllText(Path.Combine(Out, only.Length > 0 ? "timing_partial.txt" : "timing.txt"), timing.ToString());
            Debug.Log("[GMFxR20Preview] done -> " + Out);
        }

        static bool Want(string only, string id) => only.Length == 0 || only.Split(',').Any(o => id.IndexOf(o.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);

        // ------------------------------------------------------------------ scene, foes, effects

        static Vector3 centre, fwd, right;
        static Transform stage;
        static float now;
        class Inst { public GameObject go; public ParticleSystem[] ps; public float kill; }
        static readonly List<Inst> live = new();
        static readonly List<(float t, Action a)> events = new();
        static readonly List<Action> updates = new();

        static void OpenScene(string scene)
        {
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/" + scene + ".unity", OpenSceneMode.Single);
            Physics.SyncTransforms();
            var markers = Object.FindAnyObjectByType<BattleMarkers>();
            fwd = markers && markers.heroStart ? markers.heroStart.forward : Vector3.forward; fwd.y = 0; fwd.Normalize();
            right = Vector3.Cross(Vector3.up, fwd);
            centre = Ground(markers ? markers.centre : Vector3.zero);
        }

        static Vector3 Ground(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var hit, 80f, ~((1 << 2) | (1 << 8) | (1 << 9)), QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
            return p;
        }

        static AnimationClip FullClip(string path)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToList();
            return all.FirstOrDefault(c => c.name == Path.GetFileNameWithoutExtension(path)) ?? all.OrderByDescending(c => c.length).FirstOrDefault();
        }

        static GameObject AddFoe(Library.Model m, Vector3 pos, Vector3 face, AnimationClip clip, float phase)
        {
            var go = (GameObject)Object.Instantiate(m.prefab, stage);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * (1.9f / Mathf.Max(1.6f, m.height));
            face.y = 0; go.transform.rotation = Quaternion.LookRotation(face.sqrMagnitude > 1e-4f ? face.normalized : fwd) * Quaternion.Euler(0, m.yawFix, 0);
            var a = go.GetComponentInChildren<Animator>();
            if (a && clip)
            {
                var g = PlayableGraph.Create("foe"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
                p.SetTime(clip.length * phase); g.Evaluate(0); g.Destroy();
            }
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr.enabled) continue;
                var b = new GameObject("baked_" + smr.name);
                var mf = b.AddComponent<MeshFilter>(); mf.sharedMesh = new Mesh();
                b.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
                smr.BakeMesh(mf.sharedMesh, true);
                b.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                b.transform.SetParent(go.transform, true);
                smr.enabled = false;
            }
            return go;
        }

        static Inst Spawn(string key, Vector3 pos, Quaternion rot, float life)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GMFxKit.Root}Sigil/FX_Sigil_{key}.prefab");
            if (!prefab) { Debug.LogError("[GMFxR20Preview] MISSING prefab " + key); return null; }
            var go = (GameObject)Object.Instantiate(prefab, stage);
            go.transform.SetPositionAndRotation(pos, rot);
            var i = new Inst { go = go, ps = go.GetComponentsInChildren<ParticleSystem>(true), kill = now + life };
            foreach (var p in i.ps) { var m = p.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy; p.Simulate(0f, false, true, false); }
            live.Add(i);
            return i;
        }

        static void Step(float dt)
        {
            now += dt;
            for (int i = 0; i < events.Count; i++) if (events[i].t <= now) { var e = events[i]; events.RemoveAt(i); i--; e.a(); }
            foreach (var u in updates) u();
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var l = live[i];
                if (now >= l.kill || !l.go) { if (l.go) Object.DestroyImmediate(l.go); live.RemoveAt(i); continue; }
                foreach (var p in l.ps) p.Simulate(dt, false, false, false);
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

        // ------------------------------------------------------------------ one take

        static void Take(TypeDef td, string takeName, Move[] moves, Finish[] finishes, StringBuilder timing)
        {
            now = 0; live.Clear(); events.Clear(); updates.Clear();
            var sg = new GameObject("[R20Stage]"); stage = sg.transform;
            var lib = Library.I;
            var horde = lib.models.Where(m => (m.key.StartsWith("SkeletonSpecies_") || m.key.StartsWith("FantasySkeletons_")) && m.key != "FantasySkeletons_02").ToList();
            var walk = Library.AnimClip("e_walk");
            var rnd = new System.Random(20); float R() => (float)rnd.NextDouble();

            Vector3 hp = Ground(centre + fwd * 3.5f);
            // the hero, armour C, holding the type's weapon (Tempered look; the swing colour carries the finish)
            var holder = new GameObject("hero"); holder.transform.SetParent(stage, false); holder.transform.SetPositionAndRotation(hp, Quaternion.LookRotation(fwd));
            var body = HeroBody.Create(holder.transform, new HeroLook { hair = 3, beard = 2 }, 0, false);
            body.ApplyGear(HeroBody.Look.Armour, "armour_C", 1); body.ApplyGear(HeroBody.Look.Gloves, "gloves_C", 1); body.ApplyGear(HeroBody.Look.Boots, "boots_C", 1);
            body.ApplyWeapon(td.weapon, 1);
            var a = body.animator; var grip = a.GetComponent<HandGrip>();
            var heroSmrs = holder.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(x => x.enabled && x.sharedMesh).ToArray();
            GameObject proxy = null;
            var rh = a.GetBoneTransform(HumanBodyBones.RightHand);

            // a crowd round the hero: a front rank inside the reach, the rest out to 13 m
            var foes = new List<(GameObject go, Vector3 pos)>();
            for (int i = 0; i < 95; i++)
            {
                float ang = R() * 360f, r = i < 22 ? Mathf.Lerp(1.7f, 3.4f, R()) : Mathf.Lerp(3.6f, 13f, Mathf.Sqrt(R()));
                if (i < 22) ang = Mathf.Lerp(-150f, 150f, R());
                var p = Ground(hp + Quaternion.Euler(0, ang, 0) * fwd * r);
                foes.Add((AddFoe(horde[i % horde.Count], p, hp - p, walk, R()), p));
            }

            // the clips, back to back: each starts when the previous one could cancel (hit + 0.5 s, or its end)
            var clips = moves.Select(m => FullClip(m.clip)).ToArray();
            var starts = new float[moves.Length]; var hits = new float[moves.Length];
            var gr = PlayableGraph.Create("hero"); gr.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(gr, "o", a);
            var mixer = AnimationMixerPlayable.Create(gr, clips.Length);
            var pls = new AnimationClipPlayable[clips.Length];
            for (int i = 0; i < clips.Length; i++) { pls[i] = AnimationClipPlayable.Create(gr, clips[i]); pls[i].SetApplyFootIK(true); gr.Connect(pls[i], 0, mixer, i); }
            output.SetSourcePlayable(mixer);
            float tcur = 0.25f;
            for (int i = 0; i < clips.Length; i++)
            {
                hits[i] = HitTime(gr, mixer, pls, i, clips[i], rh);
                starts[i] = tcur;
                tcur += Mathf.Min(clips[i].length, hits[i] + 0.5f);
                timing.AppendLine($"{td.name} {takeName} {moves[i].label}: {Path.GetFileNameWithoutExtension(moves[i].clip)} length {clips[i].length:0.00} s, hit {hits[i]:0.00} s (right hand peak), starts {starts[i]:0.00} s, finish {finishes[i]}");
            }
            float total = tcur + (td.type == SwingType.Greatsword ? 1.0f : 0.7f);

            // the effects at each hit frame, and the hit marks on the foes the swing reaches (nearest first, the type's foe limit, at most 6 marks)
            var stills = new List<(float t, string label)>();
            Color domain = GMFxWeaponHook.DomainTrail(td.domain);   // the same muted cloth colours the game hook uses
            for (int i = 0; i < moves.Length; i++)
            {
                var mv = moves[i]; var fin = finishes[i]; float th = starts[i] + hits[i];
                events.Add((th, () =>
                {
                    Vector3 aim = fwd;
                    Vector3 impact = hp + aim * mv.reach * 0.75f;
                    GMFxSwing.Swing(td.type, mv.move, fin, domain, hp, aim, mv.reach, mv.arc, mv.dir, mv.roll, Ground(impact));
                    if (mv.ring > 0) GMFxSwing.Ring(fin, domain, Ground(impact), mv.ring);
                    var struck = foes.Where(f => Reached(hp, aim, f.pos, mv)).OrderBy(f => (f.pos - hp).sqrMagnitude).Take(mv.foes).ToList();
                    int n = 0;
                    foreach (var f in struck)
                    {
                        if (n++ >= 6) break;
                        GMFxSwing.Hit(td.type, fin, domain, f.pos, f.pos - hp, mv.crit && n == 1);
                        if (td.type == SwingType.Greatsword) { var go = f.go; Vector3 start = go.transform.position, push = (f.pos - hp); push.y = 0; push = push.normalized * 1.2f; float t0 = now;
                            updates.Add(() => { float k = Mathf.Clamp01((now - t0) / 0.22f); k = 1f - (1f - k) * (1f - k); go.transform.position = Ground(start + push * k); }); }
                    }
                    if (mv.ring > 0)
                        foreach (var f in foes.Where(f => { var d = f.pos - Ground(impact); d.y = 0; return d.magnitude <= mv.ring; }).Except(struck).Take(6))
                            GMFxSwing.Hit(td.type, fin, domain, f.pos, f.pos - Ground(impact));
                }));
                bool big = td.type == SwingType.Greatsword;
                stills.Add((th + (big ? 0.2f : 0.1f), $"{mv.label}_{fin.ToString().ToLower()}_a"));
                stills.Add((th + (big ? 0.4f : 0.2f), $"{mv.label}_{fin.ToString().ToLower()}_b"));
            }

            // pose every frame from the clip under way
            updates.Add(() =>
            {
                int k = -1; for (int i = 0; i < starts.Length; i++) if (now >= starts[i]) k = i;
                for (int i = 0; i < pls.Length; i++) mixer.SetInputWeight(i, i == Mathf.Max(0, k) ? 1f : 0f);
                float lt = k < 0 ? 0f : Mathf.Min(now - starts[k], clips[k].length - 0.01f);
                foreach (var smr in heroSmrs) smr.enabled = true;
                pls[Mathf.Max(0, k)].SetTime(lt); gr.Evaluate(0);
                if (grip) grip.ApplyNow();
                // bake the posed hero every frame (live skinned meshes render untextured in batch mode)
                if (proxy) { foreach (var mf in proxy.GetComponentsInChildren<MeshFilter>()) Object.DestroyImmediate(mf.sharedMesh); Object.DestroyImmediate(proxy); }
                proxy = new GameObject("heroProxy"); proxy.transform.SetParent(stage, false);
                foreach (var smr in heroSmrs)
                {
                    var b = new GameObject("baked_" + smr.name); b.transform.SetParent(proxy.transform, false);
                    var mesh = new Mesh(); smr.BakeMesh(mesh, true);
                    b.AddComponent<MeshFilter>().sharedMesh = mesh; b.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
                    b.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                    smr.enabled = false;
                }
            });

            var high = MakeCam(hp + Vector3.up - fwd * 1.2f, Quaternion.LookRotation(fwd) * Quaternion.Euler(50, 0, 0), 19f, 40f);
            var close = MakeCam(hp + Vector3.up * 0.9f + fwd * 1.2f, Quaternion.LookRotation(Quaternion.Euler(0, -35f, 0) * fwd) * Quaternion.Euler(32, 0, 0), 8.5f, 45f);
            int frames = Mathf.CeilToInt(total * Fps);
            var dirs = new List<(Camera, string)> { (high, Path.Combine(Out, $"{td.name}_{takeName}_high")), (close, Path.Combine(Out, $"{td.name}_{takeName}_close")) };
            // round 22: the game's third-person camera (CameraRig: 6.4 m behind, pitch 14, FOV 62, shoulder 0.35), which is
            // what the arcs lean toward; GMFX_LEAN=0 renders the round-20 flat arcs for the before shot
            if (Environment.GetEnvironmentVariable("GMFX_GAMECAM") == "1")
            {
                var game = MakeCam(hp + Vector3.up * 1.55f + right * 0.35f, Quaternion.LookRotation(fwd) * Quaternion.Euler(14, 0, 0), 6.4f, 62f);
                bool lean = Environment.GetEnvironmentVariable("GMFX_LEAN") != "0";
                GMFxSwing.ViewOverride = lean ? game : null;
                dirs = new List<(Camera, string)> { (game, Path.Combine(Out, $"{td.name}_{takeName}_game{(lean ? "" : "_flat")}")), (high, Path.Combine(Out, $"{td.name}_{takeName}_high{(lean ? "_r22" : "")}")) };
                foreach (var (c, _) in new[] { (close, "") }) { var rt0 = c.targetTexture; c.targetTexture = null; rt0.Release(); Object.DestroyImmediate(c.gameObject); }
            }
            foreach (var (_, d) in dirs) { if (Directory.Exists(d)) foreach (var f in Directory.GetFiles(d, "*.png")) File.Delete(f); Directory.CreateDirectory(d); }
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            for (int fr = 0; fr < frames; fr++)
            {
                for (int s = 0; s < Sub; s++) Step(1f / (Fps * Sub));
                foreach (var (cam, d) in dirs)
                {
                    cam.Render();
                    var prev = RenderTexture.active; RenderTexture.active = cam.targetTexture;
                    tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = prev;
                    File.WriteAllBytes(Path.Combine(d, $"f_{fr:0000}.png"), tex.EncodeToPNG());
                }
            }
            foreach (var (cam, d) in dirs)
                foreach (var (t, label) in stills)
                {
                    int k = Mathf.Clamp(Mathf.RoundToInt(t * Fps) - 1, 0, frames - 1);
                    File.Copy(Path.Combine(d, $"f_{k:0000}.png"), Path.Combine(d, $"still_{label}.png"), true);
                }
            gr.Destroy();
            foreach (var (cam, _) in dirs) { var rt = cam.targetTexture; cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); }
            GMFxSwing.ViewOverride = null;
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(sg);
            Debug.Log($"[GMFxR20Preview] {td.name}_{takeName} done ({frames} frames)");
        }

        /// What the resolve would strike: inside the reach and the arc (or the thrust's 0.9 m wide line).
        static bool Reached(Vector3 hp, Vector3 aim, Vector3 p, Move mv)
        {
            Vector3 d = p - hp; d.y = 0;
            if (mv.move == SwingMove.Heavy && mv.arc <= 0f) { float along = Vector3.Dot(d, aim); return along > 0 && along <= mv.reach && (d - aim * along).magnitude <= 0.45f + 0.4f; }
            if (d.magnitude > mv.reach + 0.4f) return false;
            return Vector3.Angle(aim, d) <= mv.arc * 0.5f;
        }

        /// The clip's hit frame on the hero rig: the right hand's peak speed (as GMGearSurvey's clip probe).
        static float HitTime(PlayableGraph gr, AnimationMixerPlayable mixer, AnimationClipPlayable[] pls, int i, AnimationClip clip, Transform rh)
        {
            for (int j = 0; j < pls.Length; j++) mixer.SetInputWeight(j, j == i ? 1f : 0f);
            const int N = 48; float peak = 0f, peakT = clip.length * 0.4f; Vector3 prev = Vector3.zero;
            for (int k = 0; k <= N; k++)
            {
                float t = clip.length * k / N; pls[i].SetTime(t); gr.Evaluate(0);
                if (k > 0) { float sp = (rh.position - prev).magnitude; if (sp > peak) { peak = sp; peakT = t; } }
                prev = rh.position;
            }
            return peakT;
        }
    }
}
