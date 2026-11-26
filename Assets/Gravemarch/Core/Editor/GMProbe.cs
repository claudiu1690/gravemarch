using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Gravemarch.CoreEditor
{
    /// Fact-finding dump for the Core rebuild (2026-11-17): rigs, parts, blend shapes, colour-map swatches, model facing,
    /// clip lengths and hand-speed peaks. Writes docs/core_probe.txt. Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMProbe.Run
    public static class GMProbe
    {
        const string SK = "Assets/Synty/SidekickCharacters/Characters/";
        const string PARTS = "Assets/Synty/SidekickCharacters/Resources/Meshes/";
        const string SWD = "Assets/Synty/AnimationSwordCombat/Animations/Sidekick/";
        const string BL = "Assets/Synty/AnimationBaseLocomotion/Animations/Sidekick/Masculine/";
        static StringBuilder sb;

        public static void Run()
        {
            sb = new StringBuilder();
            Prefab(SK + "HumanSpecies/HumanSpecies_01/HumanSpecies_01.prefab", true);
            Prefab(SK + "SkeletonSpecies/SkeletonSpecies_01/SkeletonSpecies_01.prefab", false);
            Prefab("Assets/Synty/PolygonDarkFortress/Prefabs/Characters/SM_Chr_Colossus_01.prefab", true);
            Part(PARTS + "Species/Humans/SK_HUMN_BASE_01_10TORS_HU01.fbx", true);
            Part(PARTS + "Outfits/FantasyKnights/SK_FANT_KNGT_01_22AHED_HU01.fbx", false);
            Swatches();
            var walk = Clip(BL + "Locomotion/Walk/A_MOD_BL_Walk_F_Masc.fbx");
            var walkP = Clip("Assets/Synty/AnimationBaseLocomotion/Animations/Polygon/Masculine/Locomotion/Walk/A_Walk_F_Masc.fbx");
            sb.AppendLine("polygon walk clip: " + (walkP ? walkP.name : "MISSING"));
            foreach (var p in new[] {
                SK + "SkeletonSpecies/SkeletonSpecies_01/SkeletonSpecies_01.prefab", SK + "FantasySkeletons/FantasySkeletons_02/FantasySkeletons_02.prefab",
                SK + "FantasySkeletons/FantasySkeletons_04/FantasySkeletons_04.prefab", SK + "HumanSpecies/HumanSpecies_01/HumanSpecies_01.prefab",
                "Assets/Synty/PolygonDarkFortress/Prefabs/Characters/SM_Chr_Necromancer_01.prefab", "Assets/Synty/PolygonDarkFortress/Prefabs/Characters/SM_Chr_Wraith_01.prefab",
                "Assets/Synty/PolygonDarkFortress/Prefabs/Characters/SM_Chr_Plague_Lord_01.prefab", "Assets/Synty/PolygonDarkFortress/Prefabs/Characters/SM_Chr_Colossus_01.prefab",
                "Assets/Synty/PolygonDarkFortress/Prefabs/Characters/SM_Chr_Behemoth_01.prefab" })
                Facing(p, walk);
            foreach (var n in new[] { "Attack/LightCombo01/A_MOD_SWD_Attack_LightCombo01A", "Attack/LightCombo01/A_MOD_SWD_Attack_LightCombo01B", "Attack/LightCombo01/A_MOD_SWD_Attack_LightCombo01C",
                "Attack/HeavyCombo01/A_MOD_SWD_Attack_HeavyCombo01A", "Attack/HeavyStab01/A_MOD_SWD_Attack_HeavyStab01", "Attack/HeavyFlourish01/A_MOD_SWD_Attack_HeavyFlourish01",
                "Attack/LightLeaping01/A_MOD_SWD_Attack_LightLeaping01", "Attack/LightFencing01/A_MOD_SWD_Attack_LightFencing01" })
            {
                ClipInfo(SWD + n + "_Neut.fbx"); ClipInfo(SWD + n + "_ReturnToIdle_Neut.fbx");
            }
            foreach (var n in new[] { "Dodge/A_MOD_SWD_DodgeRoll_F_Neut", "Dodge/A_MOD_SWD_Dodge_F_Neut", "Hit/HitReact/A_MOD_SWD_Hit_F_React_Neut", "Death/A_MOD_SWD_Death_B_Neut", "Death/A_MOD_SWD_Death_F_Neut", "Idle/Base/A_MOD_SWD_Idle_Base_Neut" })
                ClipInfo(SWD + n + ".fbx");
            HandPeaks(SK + "HumanSpecies/HumanSpecies_01/HumanSpecies_01.prefab");
            foreach (var w in new[] { "Assets/Synty/AnimationSwordCombat/Samples/Prefabs/Wep_Sword_01.prefab", "Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Sword_01.prefab", "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Sword_01.prefab", "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_01.prefab" })
            {
                var g = AssetDatabase.LoadAssetAtPath<GameObject>(w); if (!g) { sb.AppendLine("weapon MISSING " + w); continue; }
                var mf = g.GetComponentInChildren<MeshFilter>(); var r = g.GetComponentInChildren<Renderer>();
                sb.AppendLine($"weapon {w}: mesh bounds {(mf ? mf.sharedMesh.bounds.ToString() : "-")} mat {(r ? r.sharedMaterial.name + " / " + r.sharedMaterial.shader.name : "-")}");
            }
            foreach (var f in new[] { "FX_SwordSlash_01", "FX_Slash_Large_01", "FX_ShardIce_Shooting_01", "FX_Ritual_Circle_01", "FX_BloodSplat_01" })
            {
                var g = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Synty/PolygonParticleFX/Prefabs/" + f + ".prefab");
                if (!g) { sb.AppendLine("fx MISSING " + f); continue; }
                var ps = g.GetComponentsInChildren<ParticleSystemRenderer>(true);
                sb.AppendLine($"fx {f}: {ps.Length} systems, shaders {string.Join(",", ps.Where(x => x.sharedMaterial).Select(x => x.sharedMaterial.shader.name + (x.sharedMaterial.shader.isSupported ? "" : "(UNSUPPORTED)")).Distinct())}, dur {g.GetComponentInChildren<ParticleSystem>(true)?.main.duration}, loop {g.GetComponentInChildren<ParticleSystem>(true)?.main.loop}");
            }
            Directory.CreateDirectory("docs");
            File.WriteAllText("docs/core_probe.txt", sb.ToString());
            Debug.Log("[GMProbe] done\n" + sb);
        }

        static void Prefab(string path, bool bones)
        {
            var g = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            sb.AppendLine("== prefab " + path + (g ? "" : " MISSING")); if (!g) return;
            Dump(g.transform, 0, 3);
            foreach (var smr in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = smr.sharedMesh;
                sb.AppendLine($"  smr {smr.name}: bones {smr.bones.Length} root {(smr.rootBone ? smr.rootBone.name : "-")} verts {m?.vertexCount} sub {m?.subMeshCount} blend {m?.blendShapeCount} [{(m ? string.Join(",", Enumerable.Range(0, m.blendShapeCount).Select(i => m.GetBlendShapeName(i)).Take(12)) : "")}] mats {string.Join(",", smr.sharedMaterials.Select(x => x ? x.name + "/" + x.shader.name + (x.shader.isSupported ? "" : "(UNSUP)") : "null"))}");
                if (bones) sb.AppendLine("    bone names: " + string.Join(" ", smr.bones.Select(b => b ? b.name : "null")));
            }
            var a = g.GetComponentInChildren<Animator>(true);
            sb.AppendLine($"  animator {(a ? a.name : "none")} avatar {(a && a.avatar ? a.avatar.name + " human " + a.avatar.isHuman : "none")} ctrl {(a && a.runtimeAnimatorController ? a.runtimeAnimatorController.name : "none")}");
        }

        static void Dump(Transform t, int depth, int max)
        {
            if (depth > max) return;
            sb.AppendLine(new string(' ', depth * 2 + 2) + t.name + $" pos {t.localPosition} rot {t.localEulerAngles} scale {t.localScale}" + (t.GetComponent<Renderer>() ? " [R]" : ""));
            foreach (Transform c in t) Dump(c, depth + 1, max);
        }

        static void Part(string path, bool bones)
        {
            var g = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            sb.AppendLine("== part " + path + (g ? "" : " MISSING")); if (!g) return;
            Dump(g.transform, 0, 2);
            foreach (var smr in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = smr.sharedMesh;
                sb.AppendLine($"  smr {smr.name}: bones {smr.bones.Length} root {(smr.rootBone ? smr.rootBone.name : "-")} verts {m.vertexCount} blend [{string.Join(",", Enumerable.Range(0, m.blendShapeCount).Select(i => m.GetBlendShapeName(i)))}] mats {string.Join(",", smr.sharedMaterials.Select(x => x ? x.name + "/" + x.shader.name : "null"))}");
                if (bones) sb.AppendLine("    bones: " + string.Join(" ", smr.bones.Select(b => b ? b.name : "null")));
            }
            var a = g.GetComponentInChildren<Animator>(true);
            sb.AppendLine($"  animator {(a ? "yes" : "no")} avatar {(a && a.avatar ? a.avatar.name + " " + a.avatar.isHuman : "none")}");
        }

        /// Which 32x32 colour-map cells each base part uses (by triangle count), plus the HumanSpecies_01 colours there.
        static void Swatches()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SK + "HumanSpecies/HumanSpecies_01/Textures/T_HumanSpecies_01ColorMap.png");
            var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
            sb.AppendLine($"== swatches (colormap readable {ti.isReadable}, size {tex.width})");
            Color[] px = null;
            if (ti.isReadable) px = tex.GetPixels();
            foreach (var part in new[] { "SK_HUMN_BASE_01_01HEAD_HU01", "SK_HUMN_BASE_02_01HEAD_HU01", "SK_HUMN_BASE_01_10TORS_HU01", "SK_HUMN_BASE_01_17HIPS_HU01", "SK_HUMN_BASE_01_02HAIR_HU01", "SK_HUMN_BASE_05_02HAIR_HU01", "SK_HUMN_BASE_01_09FCHR_HU01", "SK_HUMN_BASE_01_03EBRL_HU01", "SK_HUMN_BASE_01_05EYEL_HU01", "SK_HUMN_BASE_01_35NOSE_HU01" })
            {
                var g = AssetDatabase.LoadAssetAtPath<GameObject>(PARTS + "Species/Humans/" + part + ".fbx");
                if (!g) { sb.AppendLine("  " + part + " MISSING"); continue; }
                var m = g.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh;
                var uv = m.uv; var tris = m.triangles;
                var hist = new Dictionary<Vector2Int, int>();
                for (int i = 0; i < tris.Length; i += 3)
                {
                    var c = (uv[tris[i]] + uv[tris[i + 1]] + uv[tris[i + 2]]) / 3f;
                    var cell = new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(c.x * 32), 0, 31), Mathf.Clamp(Mathf.FloorToInt(c.y * 32), 0, 31));
                    hist[cell] = hist.TryGetValue(cell, out var n) ? n + 1 : 1;
                }
                sb.AppendLine($"  {part}: " + string.Join(" ", hist.OrderByDescending(k => k.Value).Take(8).Select(k => $"({k.Key.x},{k.Key.y})x{k.Value}" + (px != null ? "#" + ColorUtility.ToHtmlStringRGB(px[k.Key.y * 32 + k.Key.x]) : ""))));
            }
        }

        static AnimationClip Clip(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));

        static void ClipInfo(string path)
        {
            var c = Clip(path);
            if (!c) { sb.AppendLine("clip MISSING " + path); return; }
            var s = AnimationUtility.GetAnimationClipSettings(c);
            sb.AppendLine($"clip {Path.GetFileNameWithoutExtension(path)}: {c.length:0.000}s {c.frameRate}fps human {c.humanMotion} loop {s.loopTime} curves {AnimationUtility.GetCurveBindings(c).Length} events {c.events.Length}");
        }

        /// Model facing on the bind pose and while the walk clip plays: foot->toe and hips-right x up, in the root's space.
        static void Facing(string path, AnimationClip walk)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!src) { sb.AppendLine("facing MISSING " + path); return; }
            var go = (GameObject)Object.Instantiate(src);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var a = go.GetComponentInChildren<Animator>();
            string bind = Fwd(a, go.transform);
            string anim = "-";
            if (a && a.avatar && a.avatar.isHuman && walk)
            {
                a.runtimeAnimatorController = null; a.applyRootMotion = false;
                var g = PlayableGraph.Create("probe"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, walk); o.SetSourcePlayable(p);
                p.SetTime(walk.length * 0.3f); g.Evaluate(0);
                anim = Fwd(a, go.transform);
                g.Destroy();
            }
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            sb.AppendLine($"facing {Path.GetFileNameWithoutExtension(path)}: animator on '{(a ? a.name : "-")}' avatar {(a && a.avatar ? a.avatar.name : "none")} human {(a && a.avatar && a.avatar.isHuman)} | bind {bind} | walk {anim} | height {b.size.y:0.00}");
            Object.DestroyImmediate(go);
        }

        static string Fwd(Animator a, Transform root)
        {
            if (!a || !a.avatar || !a.avatar.isHuman) return "no human avatar";
            Transform lf = a.GetBoneTransform(HumanBodyBones.LeftFoot), lt = a.GetBoneTransform(HumanBodyBones.LeftToes);
            Transform rf = a.GetBoneTransform(HumanBodyBones.RightFoot), rt = a.GetBoneTransform(HumanBodyBones.RightToes);
            Transform lu = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg), ru = a.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            Transform head = a.GetBoneTransform(HumanBodyBones.Head);
            string toes = "-";
            if (lf && lt && rf && rt) { var v = (lt.position - lf.position) + (rt.position - rf.position); v.y = 0; toes = V(root.InverseTransformDirection(v.normalized)); }
            string hips = "-";
            if (lu && ru) { var v = Vector3.Cross(ru.position - lu.position, Vector3.up); v.y = 0; hips = V(root.InverseTransformDirection(v.normalized)); }
            string hd = head ? V(root.InverseTransformDirection(Flat(head.forward))) : "-";
            return $"toes {toes} hipsX {hips} headFwd {hd}";
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.zero; }
        static string V(Vector3 v) => $"({v.x:0.00},{v.z:0.00})";

        /// Right-hand speed per frame for the strike clips, sampled on a Sidekick model: where the blow lands.
        static void HandPeaks(string modelPath)
        {
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
            var a = go.GetComponentInChildren<Animator>(); a.runtimeAnimatorController = null; a.applyRootMotion = false;
            var hand = a.GetBoneTransform(HumanBodyBones.RightHand);
            foreach (var n in new[] { "Attack/LightCombo01/A_MOD_SWD_Attack_LightCombo01A", "Attack/LightCombo01/A_MOD_SWD_Attack_LightCombo01B", "Attack/LightCombo01/A_MOD_SWD_Attack_LightCombo01C", "Attack/HeavyCombo01/A_MOD_SWD_Attack_HeavyCombo01A", "Attack/HeavyStab01/A_MOD_SWD_Attack_HeavyStab01", "Attack/HeavyFlourish01/A_MOD_SWD_Attack_HeavyFlourish01" })
            {
                foreach (var suffix in new[] { "_Neut", "_ReturnToIdle_Neut" })
                {
                    var c = Clip(SWD + n + suffix + ".fbx"); if (!c) continue;
                    var g = PlayableGraph.Create("hp"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, c); o.SetSourcePlayable(p);
                    var line = new StringBuilder($"hand {Path.GetFileName(n)}{suffix}: ");
                    Vector3 prev = Vector3.zero; float step = 1f / 30f;
                    for (float t = 0; t <= c.length + 1e-4f; t += step)
                    {
                        p.SetTime(t); g.Evaluate(0);
                        var pos = hand.position;
                        if (t > 0) line.Append($"{t:0.00}:{(pos - prev).magnitude / step:0.0} ");
                        prev = pos;
                    }
                    p.SetTime(0); g.Evaluate(0); var first = hand.position; p.SetTime(c.length); g.Evaluate(0); var last = hand.position;
                    line.Append($"| first {first} last {last}");
                    sb.AppendLine(line.ToString());
                    g.Destroy();
                }
            }
            Object.DestroyImmediate(go);
        }
    }
}
