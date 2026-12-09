using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    /// Enemy variants (docs/briefs/demon_fields_and_roster.md section B; owner 2026-12-05). Builds the variant SOURCE bodies into
    /// Assets/Gravemarch/World/Enemies/Variants/ from owned Synty prefabs:
    ///  - Sidekick bakes: preset rig + Sidekick part meshes combined into ONE skinned renderer with ONE shipped preset material
    ///    (the Creator's "Combine Character Meshes" result; the mesh is saved next to the prefab);
    ///  - Polygon bodies on their shipped colourway materials (Alts), attachments on their bones, props seated in the idle pose.
    /// GMCoreBuild.Models then builds GM_<key> from each source (weapon seat, materials, facing) like every other enemy, so
    /// GMCoreBuild.Generate (and PlayerFinal) keeps them. Recipes follow the approved mockups (Sandbox/RosterMockups).
    ///   Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMVariants.BuildGenerateProof
    public static class GMVariants
    {
        public class VDress { public string key, body, weapon; public float weaponScale = 1f; }
        const string Dir = "Assets/Gravemarch/World/Enemies/Variants/";
        const string S = "Assets/Synty/";
        const string DF = S + "PolygonDarkFantasy/Prefabs/", DK = S + "PolygonDarkFortress/Prefabs/", DR = S + "PolygonDungeonRealms/Prefabs/", FR = S + "PolygonFantasyRivals/Prefabs/";
        const string SKC = S + "SidekickCharacters/";
        const string DRA = DR + "Characters/Attachments/", DFA = DF + "Characters/Attachments/", DKA = DK + "Characters/Chr_Attach/";
        const string DRW = DR + "Weapons/", DFW = DF + "Weapons/", DKW = DK + "Weapons/", FRW = FR + "Weapons/";
        const string CHe = "Assets/Gravemarch/World/Enemies/";
        const string KI = "Assets/Kevin Iglesias/Human Animations/Animations/Male/";
        static readonly StringBuilder log = new();
        static void L(string s) { log.AppendLine(s); Debug.Log("[Variants] " + s); }

        // ------------------------------------------------------------------ the list (weapon seated by GMCoreBuild.BuildModel)

        static readonly List<(string key, string weapon, float ws, Func<GameObject> make)> specs = new();
        static void V(string key, string weapon, Func<GameObject> make, float ws = 1f) => specs.Add((key, weapon, ws, make));

        /// Lane B behaviour components per body (type names; attached by reflection when the class exists).
        static readonly Dictionary<string, string[]> behaviours = new();

        static void Define()
        {
            specs.Clear();
            const string SS = "SkeletonSpecies_01";
            // ---------------- Pale Court: the Risen pool (P-fix 1)
            V("V_P1", DFW + "SM_Wep_Sickle_01.prefab", () => Bake(SS, SS, "FantasySkeletons_01", O("HIPS", "FANT_SKTN_01_17HIPS", "ALWL", "FANT_SKTN_04_13ALWL", "ALWR", "FANT_SKTN_04_14ALWR", "AFAC", "FANT_SKTN_01_23AFAC")));
            V("V_P2", DRW + "SM_Wep_Axe_Small_01.prefab", () => Bake(SS, SS, "FantasySkeletons_03", O("AHED", "FANT_SKTN_03_22AHED")));
            V("V_P3", DFW + "SM_Wep_Cleaver_01.prefab", () => Bake(SS, SS, "FantasySkeletons_01", O("TORS", "FANT_SKTN_05_10TORS", "AKNL", "FANT_SKTN_03_33AKNL")));
            V("V_P4", DRW + "SM_Wep_Sword_Small_02.prefab", () => Bake(SS, SS, "FantasySkeletons_03", O("ASHL", "FANT_SKTN_04_29ASHL", "ABAC", "FANT_SKTN_06_24ABAC")));
            // FantasySkeletons_01: its red hood goes (Fantasy Skeletons 03 colour map, a shipped map)
            V("V_P5", DRW + "SM_Wep_Axe_Small_02.prefab", () => Bake(SS, "FantasySkeletons_01", "FantasySkeletons_03", null));
            V("V_P6", DKW + "SM_Wep_Club_01.prefab", () => Raw(DF + "Characters/SM_Chr_Skeleton_01.prefab", 1.8f), 0.85f);
            V("V_FS04", DRW + "SM_Wep_Sword_Small_01.prefab", () => Bake(SS, "FantasySkeletons_04", "FantasySkeletons_03", null));
            V("V_FS05", DRW + "SM_Wep_Axe_Small_04.prefab", () => Bake(SS, "FantasySkeletons_05", "FantasySkeletons_01", null));
            // fast, archer, armoured, caster, brute, giant
            V("V_P7", DRW + "SM_Wep_Knife_Medium_01.prefab", () => Raw(DK + "Characters/SM_Chr_Corpse_01.prefab", 1.65f));
            V("V_P8", DRW + "SM_Wep_Knife_Large_01.prefab", () => Cw(Raw(DF + "Characters/SM_Chr_Skeleton_Flesh_01.prefab"), "B"));
            V("SkeletonArcherP9", null, () => Cw(Src(CHe + "SkeletonArcherRanger.prefab"), "C"));
            V("V_P10a", DRW + "SM_Wep_Sword_Medium_01.prefab", () => ShieldGuard(Src(CHe + "GraveGuard.prefab"), DRW + "SM_Wep_Shield_01.prefab"));
            V("V_P10b", DRW + "SM_Wep_Sword_Medium_03.prefab", () => ShieldGuard(Src(CHe + "GraveGuard.prefab"), DRW + "SM_Wep_Shield_02.prefab"));
            V("V_P11a", DFW + "SM_Wep_Halberd_01.prefab", () => Helm(Raw(DF + "Characters/SM_Chr_Skeleton_LightArmor_01.prefab", 2.0f), DKA + "SM_Chr_Attach_Helmet_01.prefab"));   // shipped body, no hip mace (the Grave Guard source has it baked in)
            V("V_P11b", DFW + "SM_Wep_Halberd_02.prefab", () => Helm(Raw(DF + "Characters/SM_Chr_Skeleton_LightArmor_01.prefab", 2.0f), DKA + "SM_Chr_Attach_Helmet_02.prefab"));
            V("V_P12", null, () => Cw(Raw(DK + "Characters/SM_Chr_Wraith_01.prefab"), "B"));
            V("V_Behemoth", null, () => Cw(Raw(DK + "Characters/SM_Chr_Behemoth_01.prefab"), "A"));
            V("V_P13", DKW + "SM_Wep_Club_01.prefab", () => Cw(Raw(DK + "Characters/SM_Chr_Behemoth_01.prefab"), "A"), 1.25f);
            V("V_TombBearer", CHe + "R35_Hammer_Tomb.prefab", () => Cw(Src(CHe + "TombBearer.prefab"), "C"), 0.82f);
            V("V_P14", null, () => Carry(Cw(Raw(DK + "Characters/SM_Chr_Behemoth_01.prefab"), "A"), DF + "Props/SM_Prop_Bell_Large_01.prefab", 1.35f, false, 0.45f));
            V("V_P15", null, () => Carry(Cw(Raw(DK + "Characters/SM_Chr_Behemoth_01.prefab"), "C"), DK + "Props/SM_Prop_Coffin_01.prefab", 2.1f, true, 0.08f));
            // captains, banner, casters (P-fix 2, P16, P17; Necromancer off the lilac colourway B)
            V("V_BoneCaptain", DRW + "SM_Wep_Axe_Small_02.prefab", () => Flag(Bake(SS, "FantasySkeletons_02", "FantasySkeletons_01", null), DF + "Props/SM_Prop_Flag_Dark_Damaged_01.prefab"));
            V("V_P16", DFW + "SM_Wep_Halberd_01.prefab", () => Flag(Bake(SS, "FantasySkeletons_02", "FantasySkeletons_01", O("AHED", "FANT_SKTN_05_22AHED", "ABAC", "FANT_SKTN_03_24ABAC")), DF + "Props/SM_Prop_Flag_Dark_Damaged_01.prefab"));
            V("V_Banner", null, () => Bake(SS, "FantasySkeletons_01", "FantasySkeletons_01", O("AHED", "FANT_SKTN_07_22AHED", "ABAC", "")));   // weapon: the standard (Standard())
            V("V_Necro", DKW + "SM_Wep_Staff_02.prefab", () => Cw(Raw(DK + "Characters/SM_Chr_Necromancer_01.prefab"), "C"), 0.5f);
            V("V_P17", DKW + "SM_Wep_Staff_03.prefab", () => Cw(Raw(DK + "Characters/SM_Chr_Necromancer_01.prefab"), "A"), 0.55f);
            // Lords (2.4 m by VariantRoster's height factor)
            V("Lord_Vael", DRW + "SM_Wep_Sword_Large_02.prefab", () => Att(Raw(DR + "Characters/Chr_Undead_Knight_01.prefab", 0, true), DRA + "SM_Chr_Attach_Undead_Knight_Crown_01.prefab"));
            V("Lord_Osric", DRW + "SM_Wep_Mace_Large_01.prefab", () => Att(Raw(DR + "Characters/Chr_Undead_Knight_01.prefab", 0, true), DRA + "SM_Chr_Attach_Undead_Knight_Skull_01.prefab"));
            V("Lord_Hrimgar", DRW + "SM_Wep_Sword_Large_02.prefab", () => Cw(Att(Raw(DR + "Characters/Chr_Undead_Knight_01.prefab", 0, true), DRA + "SM_Chr_Attach_Undead_Knight_Helmet_01.prefab"), "B"));
            V("Lord_Isolde", DRW + "SM_Wep_Sword_Large_06.prefab", () => Cw(Att(Raw(DR + "Characters/Chr_Undead_Knight_01.prefab", 0, true), DRA + "SM_Chr_Attach_Undead_Knight_Head_01.prefab"), "C"));
            V("Lord_Ysolde", DFW + "SM_Wep_Scythe_01.prefab", () => Att(Raw(DF + "Characters/SM_Chr_DarkLord_Male_01.prefab"), DFA + "SM_Chr_Attach_DarkLord_Mask_01.prefab"));
            V("Lord_Malachar", DRW + "SM_Wep_Staff_01.prefab", () => Cw(Att(Strip(Raw(DF + "Characters/SM_Chr_DarkLord_Male_01.prefab"), "Mask"), DFA + "SM_Chr_Attach_Witch_Crown_01.prefab"), "C"));
            V("Lord_Brand", DRW + "SM_Wep_Sword_Large_03.prefab", () => Cw(Raw(FR + "Characters/SM_Chr_AncientWarrior_01.prefab"), "A"));
            V("Lord_Sanguis", FRW + "SM_Wep_AncientWarrior_01.prefab", () => Cw(Raw(FR + "Characters/SM_Chr_AncientWarrior_01.prefab"), "C"));
            // ---------------- Cinder Host
            V("V_H2a", DFW + "SM_Wep_Sickle_01.prefab", () => Acolyte(1));
            V("V_H2b", DRW + "SM_Wep_Knife_Medium_01.prefab", () => Acolyte(2));
            V("V_H2c", DFW + "SM_Wep_Sickle_01.prefab", () => Acolyte(3));
            V("V_H3a", DRW + "SM_Wep_PickAxe_Large_01.prefab", () => Nomad("Chr_Nomad_Male_01", 1.85f, DRA + "SM_Chr_Attach_Mask_01.prefab"));
            V("V_H3b", DRW + "SM_Wep_Axe_Small_03.prefab", () => Nomad("Chr_Nomad_Female_01", 1.8f, DRA + "SM_Chr_Attach_Headwrap_02.prefab"));
            V("V_H3c", null, () => Nomad("Chr_Nomad_Female_02", 1.8f, DRA + "SM_Chr_Attach_Headwrap_01.prefab"));
            V("V_H4", null, () => Cw(Src(CHe + "CH_Runner.prefab"), "C"));
            V("V_H5", DF + "Props/SM_Prop_Torch_01.prefab", () => Nomad("Chr_Nomad_Male_01", 1.75f));
            V("V_H6a", null, () => Nomad("Chr_Nomad_Male_02", 1.9f, DRA + "SM_Chr_Attach_Hood_01.prefab", DRA + "SM_Chr_Attach_Mask_02.prefab"));
            V("V_H6b", null, () => Nomad("Chr_Nomad_Male_03", 1.9f, DRA + "SM_Chr_Attach_Hood_02.prefab", DRA + "SM_Chr_Attach_Mask_03.prefab"));
            V("V_H7", DRW + "SM_Wep_Staff_01.prefab", () => Hexer());
            V("V_H8", R35Looks.LegionaryWeapon, () => Cw(Src(CHe + "CinderLegionary.prefab"), "B"), 0.88f);
            V("V_H9", DRW + "SM_Wep_Sword_Medium_03.prefab", () => ShieldGuard(Cw(Src(CHe + "CinderLegionary.prefab"), "B"), DRW + "SM_Wep_Shield_05.prefab", "r36_military"));
            V("V_H10", DFW + "SM_Wep_Halberd_02.prefab", () => Cw(Src(CHe + "CinderLegionary.prefab"), "B"));
            V("V_H11", DRW + "SM_Wep_Sword_Large_02.prefab", () => ScaleTo(Bake("HumanSpecies_01", "FantasyKnights_05", "FantasyKnights_05", O("ABAC", "")), 1.95f));
            V("V_H12", null, () => Src(CHe + "CH_Gargoyle.prefab"));
            V("V_H13", null, () => Cw(Src(CHe + "CH_Gargoyle.prefab"), "B"));
            V("V_H14", DFW + "SM_Wep_Cleaver_01.prefab", () => Cw(Src(CHe + "CH_Fiend.prefab"), "B"), 1.2f);
            V("V_H15", FRW + "SM_Wep_PigButcher_01.prefab", () => Raw(FR + "Characters/SM_Chr_BR_PigButcher_01.prefab", 2.6f / 1.2f));
            V("V_H16", FRW + "SM_Wep_ForestGuardian_01.prefab", () => Raw(FR + "Characters/SM_Chr_ForestGuardian_01.prefab", 2.7f / 1.2f));
            V("V_H17", null, () => Cw(Src(CHe + "CH_Golem.prefab"), "D"));
            V("V_H18", FRW + "SM_Wep_FortGolem_01.prefab", () => Raw(FR + "Characters/SM_Chr_BR_FortGolem_01.prefab", 3.2f / 1.51f));
            V("V_H19", DFW + "SM_Wep_Halberd_01.prefab", () => ScaleTo(Bake("HumanSpecies_01", "FantasyKnights_04", "FantasyKnights_04", null), 2.95f / 1.3f));   // no witch flag: it reads purple (2026-12-05 line-up)
            V("V_H20", FRW + "SM_Wep_Slayer_01.prefab", () => Raw(FR + "Characters/SM_Chr_BR_Slayer_01.prefab", 2.95f / 1.3f));   // no witch flag (purple)
            V("V_H21", DRW + "SM_Wep_Staff_01.prefab", () => Att(Att(Raw(DF + "Characters/SM_Chr_Witch_Female_01.prefab", 2.55f / 1.3f, true), DFA + "SM_Chr_Attach_Witch_Crown_01.prefab"), DFA + "SM_Chr_Attach_Witch_Hair_01.prefab"));
            V("V_H22", FRW + "SM_Wep_ForestWitch_01.prefab", () => Raw(FR + "Characters/SM_Chr_ForestWitch_01.prefab", 2.55f / 1.3f));
            V("V_Warden", DFW + "SM_Wep_Cleaver_01.prefab", () => Raw(FR + "Characters/SM_Chr_EvilGod_01.prefab", 3.0f / 1.5f));
        }

        // ------------------------------------------------------------------ entry points

        /// For GMCoreBuild.Models: every variant whose source exists.
        public static IEnumerable<VDress> Dresses()
        {
            if (specs.Count == 0) Define();
            foreach (var s in specs)
            {
                string body = Dir + s.key + ".prefab";
                if (!File.Exists(body)) continue;
                string w = s.key == "V_Banner" ? Dir + "V_Standard_Pole.prefab" : s.weapon;
                yield return new VDress { key = s.key, body = body, weapon = w != null && File.Exists(w) ? w : null, weaponScale = s.ws };
            }
        }

        /// Builds the source bodies, the dark-rust Thrall A (owner's one own-material exception) and the banner standard.
        public static void Build()
        {
            log.Clear();
            ShaderUtil.allowAsyncCompilation = false;
            Directory.CreateDirectory(Dir); Directory.CreateDirectory(Dir + "Meshes");
            AssetDatabase.Refresh();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Define(); LoadBehaviours();
            try { ThrallARed.Apply(); L("Thrall A: dark rust applied"); } catch (Exception e) { L("FAILED Thrall A rust: " + e.Message); }
            try { Standard(); } catch (Exception e) { L("FAILED standard: " + e); }
            int ok = 0;
            foreach (var s in specs)
            {
                GameObject go = null;
                try
                {
                    currentKey = s.key;
                    go = s.make();
                    if (!go) { L("FAILED " + s.key + ": no body"); continue; }
                    go.name = s.key;
                    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    // a variant with its own weapon drops the source's (the Grave Guard's mace hung in the left hand under the
                    // halberd, the Legionary's axe: 2026-12-05 grip close-ups)
                    if (s.weapon != null || s.key == "V_Banner")
                        foreach (var r in go.GetComponentsInChildren<Renderer>(true).ToList())
                            if (r && r.name.StartsWith("SM_Wep_")) { L($"  {s.key}: source weapon {r.name} removed"); Object.DestroyImmediate(r.gameObject); }
                    AttachBehaviours(go, s.key);
                    PrefabUtility.SaveAsPrefabAsset(go, Dir + s.key + ".prefab");
                    ok++;
                    L($"built {s.key}: {Describe(go)}");
                }
                catch (Exception e) { L("FAILED " + s.key + ": " + e.Message + "\n" + e.StackTrace); }
                finally { if (go) Object.DestroyImmediate(go); }
            }
            AssetDatabase.SaveAssets();
            L($"sources: {ok}/{specs.Count}");
            Directory.CreateDirectory("Logs/variants");
            File.WriteAllText("Logs/variants/laneA_build_log.txt", log.ToString());
        }

        /// Follow-up 2026-12-05: sources (no witch flags, no hip mace), the one final player build, then the captain proof.
        public static void BuildFinalProof()
        {
            Build();
            GMCoreBuildStep8A.PlayerFinal();
            ShaderUtil.allowAsyncCompilation = false;
            Directory.CreateDirectory(ProofDir2);
            try
            {
                Stage();
                foreach (var (k, s, idle) in new[] { ("V_H19", 1.3f, "r36_polearm_idle"), ("V_H20", 1.3f, "r36_menacing"), ("V_P11a", 1.05f, "r36_polearm_idle"), ("V_P11b", 1.05f, "r36_polearm_idle") })
                {
                    var g = Spawn(k, s, idle, Vector3.zero, 0f);
                    if (!g) continue;
                    var bb = Measure(g, true);
                    cam.orthographic = true; cam.orthographicSize = bb.size.y * 0.58f; cam.aspect = 1f;
                    foreach (var (yaw, tag) in new[] { (0f, "back"), (150f, "front"), (90f, "side") })
                    {
                        var rot = Quaternion.Euler(12f, yaw, 0);
                        cam.transform.SetPositionAndRotation(bb.center - rot * Vector3.forward * 30f, rot);
                        Shot($"{ProofDir2}/{k}_{tag}.png", 1400, 1400);
                    }
                    L($"proof2 {k}: body {Measure(g, false).size.y:0.00} m, with props {bb.size.y:0.00} m");
                    Object.DestroyImmediate(g);
                }
            }
            catch (Exception e) { L("PROOF2 FAILED: " + e); }
            File.AppendAllText("Logs/variants/laneA_build_log.txt", log.ToString());
        }
        const string ProofDir2 = "Logs/variants/proof2";

        public static void BuildGenerateProof()
        {
            Build();
            GMCoreBuild.Generate();
            Proof();
        }
        public static void GenerateProof() { GMCoreBuild.Generate(); Proof(); }

        static string currentKey;
        static string Describe(GameObject go)
        {
            var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var mats = go.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name).Distinct();
            return $"{smr.Length} skinned renderer(s), materials {string.Join(", ", mats.Take(4))}, scale {go.transform.localScale.x:0.00}";
        }

        // ------------------------------------------------------------------ Lane B behaviours

        static void LoadBehaviours()
        {
            behaviours.Clear();
            // Logs/variants/laneB_ready.md (Lane B): ShieldBlock P10/H9, HalberdReach P11/H10, SentinelWake H12, CoffinRise P15,
            // BellToll P14, PyreFire H5
            void B(string type, params string[] keys) { foreach (var k in keys) { behaviours.TryGetValue(k, out var l); behaviours[k] = (l ?? new string[0]).Append(type).ToArray(); } }
            B("ShieldBlock", "V_P10a", "V_P10b", "V_H9");
            B("HalberdReach", "V_P11a", "V_P11b", "V_H10");
            B("SentinelWake", "V_H12");
            B("CoffinRise", "V_P15");
            B("BellToll", "V_P14");
            B("PyreFire", "V_H5");
        }
        static Type FindType(string name)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types; try { types = asm.GetTypes(); } catch { continue; }
                var t = types.FirstOrDefault(x => x.Name == name && typeof(MonoBehaviour).IsAssignableFrom(x));
                if (t != null) return t;
            }
            return null;
        }
        static void AttachBehaviours(GameObject go, string key)
        {
            if (!behaviours.TryGetValue(key, out var names)) return;
            foreach (var n in names)
            {
                var t = FindType(n);
                if (t == null) { L($"  {key}: behaviour {n} not found (Lane B not in yet)"); continue; }
                if (!go.GetComponent(t)) go.AddComponent(t);
                L($"  {key}: + {n}");
            }
        }

        // ------------------------------------------------------------------ makers

        static T Load<T>(string p) where T : Object
        {
            var o = AssetDatabase.LoadAssetAtPath<T>(p);
            if (!o) throw new FileNotFoundException("missing " + p);
            return o;
        }
        static Dictionary<string, string> O(params string[] kv) { var d = new Dictionary<string, string>(); for (int i = 0; i + 1 < kv.Length; i += 2) d[kv[i]] = kv[i + 1]; return d; }

        static void Clean(GameObject root)
        {
            foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = group.GetLODs();
                if (lods.Length > 0) foreach (var r in lods.Skip(1).SelectMany(l => l.renderers).Except(lods[0].renderers)) if (r) Object.DestroyImmediate(r.gameObject);
                Object.DestroyImmediate(group);
            }
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true).ToList())
                if (r && !(r is ParticleSystemRenderer) && (!r.enabled || !r.gameObject.activeInHierarchy)) Object.DestroyImmediate(r.gameObject);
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
            a.runtimeAnimatorController = null; a.applyRootMotion = false;
            return a;
        }

        /// A World enemy source or a Synty prefab, as it ships (its own materials), cleaned.
        static GameObject Src(string path)
        {
            var go = Object.Instantiate(Load<GameObject>(path)); Clean(go); Rig(go);
            foreach (var t in go.GetComponentsInChildren<Transform>(true).Where(t => t && (t.name == "R35_HandheldSocket" || t.name.StartsWith("SM_Wep_") || t.name == "GM_Weapon")).ToList())
                if (t) Object.DestroyImmediate(t.gameObject);
            return go;
        }
        static GameObject Raw(string path, float height = 0f, bool stripAttach = false)
        {
            var go = Src(path);
            if (stripAttach)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true).ToList())
                    if (r && r.name.Contains("_Attach_")) Object.DestroyImmediate(r.gameObject);
            if (height > 0f) ScaleTo(go, height);
            return go;
        }
        static GameObject Strip(GameObject go, string part)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true).ToList()) if (r && r.name.Contains(part)) Object.DestroyImmediate(r.gameObject);
            return go;
        }

        static Animator A(GameObject go) => go.GetComponentInChildren<Animator>(true);

        static GameObject Att(GameObject go, string path, HumanBodyBones bone = HumanBodyBones.Head)
        {
            var t = A(go).GetBoneTransform(bone);
            if (!t) { L($"  {currentKey}: no bone {bone}"); return go; }
            var g = Object.Instantiate(Load<GameObject>(path), t);
            g.name = Path.GetFileNameWithoutExtension(path);
            g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one;
            Clean(g);
            return go;
        }
        static GameObject Helm(GameObject go, string helmet)
        {
            Strip(go, "Helmet");
            return Att(go, helmet);
        }

        // shipped colourways (Synty Alts materials)
        static readonly Regex CW = new(@"^(PolygonDarkFantasy_|PolygonDarkFortress_Mat_|PolygonDungeonRealms_|FantasyRivals_)(0\d)_([A-D])(?: \d+)?$");
        static GameObject Cw(GameObject go, string letter)
        {
            var used = new SortedSet<string>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is SkinnedMeshRenderer)) continue;   // the body; props keep theirs
                var mats = r.sharedMaterials; bool ch = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    var mm = CW.Match(mats[i].name); if (!mm.Success) continue;
                    string pre = mm.Groups[1].Value;
                    string folder = pre == "PolygonDarkFantasy_" ? "PolygonDarkFantasy" : pre == "PolygonDarkFortress_Mat_" ? "PolygonDarkFortress" : pre == "PolygonDungeonRealms_" ? "PolygonDungeonRealms" : "PolygonFantasyRivals";
                    var nm = AssetDatabase.LoadAssetAtPath<Material>($"{S}{folder}/Materials/Alts/{pre}{mm.Groups[2].Value}_{letter}.mat");
                    if (nm) { mats[i] = nm; ch = true; used.Add(nm.name); }
                }
                if (ch) r.sharedMaterials = mats;
            }
            if (used.Count == 0) L($"  {currentKey}: no shipped colourway {letter} found");
            return go;
        }

        // ------------------------------------------------------------------ Sidekick bake, combined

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
        static List<string> SkParts(string preset) => File.ReadAllLines(Find(preset + ".sk")).Where(l => l.TrimStart().StartsWith("- Name:")).Select(l => l.Split(':')[1].Trim()).ToList();
        static string Code(string n) { var m = Regex.Match(n, @"_\d\d([A-Z]{4})_"); return m.Success ? m.Groups[1].Value : n; }

        /// Preset rig + parts (over: part code -> part, "" removes) on one shipped preset material, combined into one renderer.
        static GameObject Bake(string rigPreset, string partsPreset, string matPreset, Dictionary<string, string> over)
        {
            var go = Object.Instantiate(Load<GameObject>(Find(rigPreset + ".prefab")));
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(smr.gameObject);
            var bones = new Dictionary<string, Transform>();
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (!bones.ContainsKey(t.name)) bones[t.name] = t;
            string suffix = rigPreset.StartsWith("Skeleton") ? "_SN01" : "_HU01";
            var list = new Dictionary<string, string>();
            foreach (var n in SkParts(partsPreset)) list[Code(n)] = n;
            if (over != null) foreach (var kv in over) { if (string.IsNullOrEmpty(kv.Value)) list.Remove(kv.Key); else list[kv.Key] = kv.Value.StartsWith("SK_") ? kv.Value : "SK_" + kv.Value + suffix; }
            if (rigPreset.StartsWith("Human")) list.Remove("HAIR");
            var mat = Load<Material>(Find(matPreset + ".mat"));
            var pieces = new List<(Mesh mesh, Transform[] bones)>();
            foreach (var n in list.Values)
            {
                var p = PartPath(n);
                if (p == null) { L($"  {currentKey}: MISSING part {n}"); continue; }
                var inst = Object.Instantiate(Load<GameObject>(p));
                foreach (var s in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!s.sharedMesh) continue;
                    Transform MapBone(Transform src)
                    {
                        if (!src) return go.transform;
                        if (bones.TryGetValue(src.name, out var t)) return t;
                        var parent = MapBone(src.parent);
                        var nt = new GameObject(src.name).transform; nt.SetParent(parent, false);
                        nt.SetLocalPositionAndRotation(src.localPosition, src.localRotation); nt.localScale = src.localScale;
                        bones[src.name] = nt; return nt;
                    }
                    pieces.Add((s.sharedMesh, s.bones.Select(b => b ? MapBone(b) : go.transform).ToArray()));
                }
                Object.DestroyImmediate(inst);
            }
            Combine(go, pieces, mat);
            Rig(go);
            Outward(go);
            return go;
        }

        /// The skinned body must face outward: the 2026-12-05 proof showed every bake vanish from the front (seen only from
        /// behind), i.e. the rebound skin came out mirrored and inside-out. Measure the signed volume of the skinned (baked)
        /// body; a negative volume flips the triangle winding.
        static void Outward(GameObject go)
        {
            var r = go.GetComponentInChildren<SkinnedMeshRenderer>(true); if (!r || !r.sharedMesh) return;
            var baked = new Mesh(); r.BakeMesh(baked, true);
            var vs = baked.vertices; var t = r.sharedMesh.triangles; double vol = 0;
            var c = Vector3.zero; foreach (var p in vs) c += p; if (vs.Length > 0) c /= vs.Length;
            for (int i = 0; i + 2 < t.Length; i += 3)
                vol += Vector3.Dot(vs[t[i]] - c, Vector3.Cross(vs[t[i + 1]] - c, vs[t[i + 2]] - c)) / 6.0;
            Object.DestroyImmediate(baked);
            var lossy = r.transform.lossyScale; bool mirrored = lossy.x * lossy.y * lossy.z < 0;
            if (vol < 0)
            {
                for (int i = 0; i + 2 < t.Length; i += 3) { int k = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = k; }
                r.sharedMesh.triangles = t; r.sharedMesh.RecalculateBounds();
                EditorUtility.SetDirty(r.sharedMesh); AssetDatabase.SaveAssetIfDirty(r.sharedMesh);
            }
            L($"  {currentKey}: skinned volume {vol:0.000} m3{(vol < 0 ? " -> winding flipped" : "")}{(mirrored ? " (renderer mirrored)" : "")}");
        }

        /// One skinned renderer, one material (the Creator's "Combine Character Meshes").
        static void Combine(GameObject go, List<(Mesh mesh, Transform[] bones)> pieces, Material mat)
        {
            var boneList = new List<Transform>(); var index = new Dictionary<Transform, int>(); var binds = new List<Matrix4x4>();
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tg = new List<Vector4>(); var col = new List<Color>();
            var uvs = new List<Vector4>[4]; for (int c = 0; c < 4; c++) uvs[c] = new List<Vector4>();
            var tris = new List<int>(); var bw = new List<BoneWeight>();
            foreach (var (mesh, bns) in pieces)
            {
                int vb = v.Count, cnt = mesh.vertexCount;
                var map = new int[bns.Length]; var bp = mesh.bindposes;
                for (int i = 0; i < bns.Length; i++)
                {
                    if (!index.TryGetValue(bns[i], out int gi)) { gi = boneList.Count; index[bns[i]] = gi; boneList.Add(bns[i]); binds.Add(i < bp.Length ? bp[i] : Matrix4x4.identity); }
                    map[i] = gi;
                }
                v.AddRange(mesh.vertices);
                var nn = mesh.normals; n.AddRange(nn.Length == cnt ? nn : new Vector3[cnt]);
                var tt = mesh.tangents; tg.AddRange(tt.Length == cnt ? tt : new Vector4[cnt]);
                var cc = mesh.colors; col.AddRange(cc.Length == cnt ? cc : Enumerable.Repeat(Color.white, cnt));
                for (int c = 0; c < 4; c++) { var l = new List<Vector4>(); mesh.GetUVs(c, l); uvs[c].AddRange(l.Count == cnt ? l : new List<Vector4>(new Vector4[cnt])); }
                for (int s = 0; s < mesh.subMeshCount; s++) tris.AddRange(mesh.GetTriangles(s).Select(t => t + vb));
                var w = mesh.boneWeights;
                for (int i = 0; i < cnt; i++)
                {
                    var x = i < w.Length ? w[i] : new BoneWeight { weight0 = 1 };
                    int M(int b) => b >= 0 && b < map.Length ? map[b] : 0;
                    x.boneIndex0 = M(x.boneIndex0); x.boneIndex1 = M(x.boneIndex1); x.boneIndex2 = M(x.boneIndex2); x.boneIndex3 = M(x.boneIndex3);
                    bw.Add(x);
                }
            }
            var m = new Mesh { name = "SK_" + currentKey, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(n); m.SetTangents(tg); m.SetColors(col);
            for (int c = 0; c < 4; c++) if (uvs[c].Any(u => u != Vector4.zero)) m.SetUVs(c, uvs[c]);
            m.SetTriangles(tris, 0);
            m.boneWeights = bw.ToArray(); m.bindposes = binds.ToArray();
            m.RecalculateBounds();
            string mp = Dir + "Meshes/" + m.name + ".asset";
            if (File.Exists(mp)) AssetDatabase.DeleteAsset(mp);
            AssetDatabase.CreateAsset(m, mp);
            var body = new GameObject("Body"); body.transform.SetParent(go.transform, false);
            var r = body.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = m; r.bones = boneList.ToArray(); r.sharedMaterial = mat;
            r.rootBone = boneList.FirstOrDefault(b => b.name.ToLowerInvariant().Contains("hip") || b.name.ToLowerInvariant() == "pelvis") ?? boneList.FirstOrDefault();
            r.updateWhenOffscreen = false;
            var lb = new Bounds(Vector3.up, new Vector3(2.4f, 2.6f, 2.4f));
            // the box is in the root bone's space: undo that bone's scale (FantasySkeletons rigs carry 0.01/100 scales; a world-size
            // box there culled the whole body in tight camera frames, 2026-12-05 proof), as a cube so the bone's turn cannot matter
            float k = 1f;
            if (r.rootBone) { var ls = r.rootBone.lossyScale; float mn = Mathf.Max(1e-4f, Mathf.Min(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z))); k = 1f / mn; }
            r.localBounds = new Bounds(r.rootBone ? r.rootBone.InverseTransformPoint(go.transform.TransformPoint(lb.center)) : lb.center, Vector3.one * 3.2f * k);
        }

        static GameObject Acolyte(int k)
        {
            var (sorc, map, fac) = k switch { 1 => ("01", "FantasySorcerers_01", "01"), 2 => ("03", "FantasySorcerers_03", "02"), _ => ("06", "FantasySorcerers_06", "03") };
            var go = Bake("HumanSpecies_01", "HumanSpecies_01", map, O("TORS", $"FANT_SORC_{sorc}_10TORS", "HIPS", $"FANT_SORC_{sorc}_17HIPS", "AUPL", $"FANT_SORC_{sorc}_11AUPL",
                "AUPR", $"FANT_SORC_{sorc}_12AUPR", "AFAC", $"FANT_SORC_{fac}_23AFAC"));
            return ScaleTo(go, 1.8f / 0.95f);
        }
        static GameObject Hexer()
        {
            var go = Bake("HumanSpecies_01", "FantasySorcerers_01", "FantasySorcerers_01", null);   // long robe and hood as the preset ships
            return ScaleTo(go, 1.9f / 0.9f);
        }
        static GameObject Nomad(string nomad, float height, params string[] heads)
        {
            var go = Raw(DR + "Characters/" + nomad + ".prefab", 0f, true);
            foreach (var h in heads) Att(go, h);
            return ScaleTo(go, height / (heads.Length == 0 && height < 1.8f ? 0.85f : nomad.Contains("Male_02") || nomad.Contains("Male_03") ? 0.9f : 0.95f));
        }

        // ------------------------------------------------------------------ pose, measure, props

        static AnimationClip Clip(string key)
        {
            if (key.EndsWith(".fbx")) return AssetDatabase.LoadAllAssetsAtPath(key).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            return Library.AnimClip(key) ?? Library.AnimClip("e_idle");
        }
        public static void Pose(Animator a, string key, float t01 = 0.3f)
        {
            if (!a || !a.avatar) return;
            var clip = Clip(key); if (!clip) return;
            a.enabled = true; a.runtimeAnimatorController = null; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            var g = PlayableGraph.Create("variants"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
            p.SetTime(clip.length * t01); g.Evaluate(0); g.Destroy();
        }
        public static Bounds Measure(GameObject go, bool rigid)
        {
            var b = new Bounds(); bool any = false;
            void Add(Vector3 p) { if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p); }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r || !r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh)
                {
                    var baked = new Mesh(); smr.BakeMesh(baked, true);
                    var vv = baked.vertices; for (int i = 0; i < vv.Length; i += 3) Add(smr.transform.TransformPoint(vv[i]));
                    Object.DestroyImmediate(baked);
                }
                else if (rigid && r is MeshRenderer) { Add(r.bounds.min); Add(r.bounds.max); }
            }
            return b;
        }
        static GameObject ScaleTo(GameObject go, float height)
        {
            Pose(A(go), "e_idle");
            float h = Measure(go, false).size.y;
            if (h > 0.01f) go.transform.localScale *= height / h;
            return go;
        }
        static Bounds RendBounds(GameObject g)
        {
            var b = new Bounds(); bool first = true;
            foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            return b;
        }

        /// A shield on the left forearm, face out, long axis up, seated in the body's idle pose (mockup 06/07 recipe).
        static GameObject ShieldGuard(GameObject go, string shield, string idle = "k_idle")
        {
            var a = A(go); Pose(a, idle);
            var w = Object.Instantiate(Load<GameObject>(shield)); Clean(w); w.name = "GM_Extra_" + Path.GetFileNameWithoutExtension(shield);
            SeatShield(a, go.transform, w, go.transform.localScale.x);
            foreach (var r in w.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        internal static void SeatShield(Animator a, Transform body, GameObject w, float s)
        {
            var la = a.GetBoneTransform(HumanBodyBones.LeftLowerArm); var lh = a.GetBoneTransform(HumanBodyBones.LeftHand);
            var mf = w.GetComponentInChildren<MeshFilter>(true);
            w.transform.localScale = Vector3.one * s;
            var bb = mf.sharedMesh.bounds; var sz = bb.size;
            Vector3 outward = -body.right, up = Vector3.up;
            Quaternion rot; float thin;
            if (sz.z <= sz.x && sz.z <= sz.y) { rot = Quaternion.LookRotation(outward, up); thin = sz.z; }
            else if (sz.x <= sz.y) { rot = Quaternion.LookRotation(Vector3.Cross(outward, up), up); thin = sz.x; }
            else { rot = Quaternion.LookRotation(up, outward); thin = sz.y; }
            w.transform.rotation = rot;
            var centre = Vector3.Lerp(la.position, lh.position, 0.45f) + outward * (thin * s * 0.5f + 0.05f * s);
            w.transform.position += centre - mf.transform.TransformPoint(bb.center);
            w.transform.SetParent(la, true);
        }

        /// A prop carried on the back (bell upright, coffin across the shoulders), in the slumped idle (mockup 10 recipe).
        static GameObject Carry(GameObject go, string path, float span, bool horizontal, float topAboveBody)
        {
            var a = A(go); Pose(a, "r36_slumped");
            var body = Measure(go, false);
            var chest = a.GetBoneTransform(HumanBodyBones.Chest) ?? a.GetBoneTransform(HumanBodyBones.Spine);
            var g = Object.Instantiate(Load<GameObject>(path)); Clean(g); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            g.name = "GM_Extra_" + Path.GetFileNameWithoutExtension(path);
            var pb = RendBounds(g); var sz = pb.size;
            int longest = sz.x >= sz.y && sz.x >= sz.z ? 0 : sz.y >= sz.z ? 1 : 2;
            var from = longest == 0 ? Vector3.right : longest == 1 ? Vector3.up : Vector3.forward;
            var to = horizontal ? go.transform.right : Vector3.up;
            g.transform.rotation = Quaternion.FromToRotation(from, to);
            if (!horizontal && longest == 1) g.transform.rotation = Quaternion.LookRotation(go.transform.forward, Vector3.up);
            g.transform.localScale = Vector3.one * (span / Mathf.Max(0.01f, sz[longest]));
            pb = RendBounds(g);
            var target = new Vector3(chest.position.x, body.max.y + topAboveBody - pb.extents.y, body.min.z - pb.extents.z + 0.12f);
            g.transform.position += target - pb.center;
            g.transform.SetParent(chest, true);
            return go;
        }

        /// A captain's back banner (the Bone Captain's own seat: GMCoreBuild Dressed BoneCaptain/EmberCaptain extras).
        static GameObject Flag(GameObject go, string flag)
        {
            var a = A(go); a.Rebind();
            var chest = a.GetBoneTransform(HumanBodyBones.Chest);
            var g = Object.Instantiate(Load<GameObject>(flag)); Clean(g); g.name = "GM_Extra_" + Path.GetFileNameWithoutExtension(flag);
            var root = go.transform; float s = root.localScale.x;
            g.transform.position = chest.position + root.rotation * new Vector3(0.05f, -0.45f, -0.22f) * s;
            g.transform.rotation = root.rotation * Quaternion.Euler(0, 180, 0);
            g.transform.localScale = Vector3.one * 0.2f * s;
            g.transform.SetParent(chest, true);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// The Banner-bearer's standard (P-fix 2): a plain wooden pole (DR camp pole, no ground foot) with DR banner 03 hung
        /// at its top; seated as a pole weapon (grip low on the shaft), the left hand laid on it by TwoHandGrip.
        static void Standard()
        {
            var root = new GameObject("V_Standard_Pole");
            var pole = Object.Instantiate(Load<GameObject>(DR + "Props/SM_Prop_Camp_Wood_Pole_01.prefab"), root.transform); Clean(pole); pole.name = "pole";
            pole.transform.localPosition = Vector3.zero; pole.transform.localRotation = Quaternion.identity; pole.transform.localScale = Vector3.one;
            var pb = RendBounds(pole); var sz = pb.size;
            int longest = sz.x >= sz.y && sz.x >= sz.z ? 0 : sz.y >= sz.z ? 1 : 2;
            var from = longest == 0 ? Vector3.right : longest == 1 ? Vector3.up : Vector3.forward;
            pole.transform.localRotation = Quaternion.FromToRotation(from, Vector3.up);
            pole.transform.localScale = Vector3.one * (2.75f / Mathf.Max(0.01f, sz[longest]));
            pb = RendBounds(pole);
            pole.transform.position += new Vector3(-pb.center.x, -pb.min.y, -pb.center.z);   // butt at the origin, +Y up
            pb = RendBounds(pole);
            var flag = Object.Instantiate(Load<GameObject>(DR + "Props/SM_Prop_Banner_03.prefab"), root.transform); Clean(flag); flag.name = "banner";
            flag.transform.localRotation = Quaternion.identity;
            var fb = RendBounds(flag); var fs = fb.size;
            if (fs.x < fs.z) flag.transform.localRotation = Quaternion.Euler(0, 90, 0);
            flag.transform.localScale = Vector3.one * (1.15f / Mathf.Max(0.01f, fs.y));
            fb = RendBounds(flag);
            var target = new Vector3(pb.center.x, pb.max.y - 0.1f - fb.extents.y, pb.center.z + fb.extents.z + 0.04f);
            flag.transform.position += target - fb.center;
            PrefabUtility.SaveAsPrefabAsset(root, Dir + "V_Standard_Pole.prefab");
            Object.DestroyImmediate(root);
            L($"standard: pole {pb.size.y:0.00} m, banner {fb.size.y:0.00} m");
        }

        // ------------------------------------------------------------------ proof renders (editor; camera C style)

        const string ProofDir = "Logs/variants/proof";
        static Camera cam; static UniversalAdditionalCameraData camData; static GameObject ground;
        static Material black;

        static void Stage()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.30f, 0.28f, 0.27f); RenderSettings.fog = false; RenderSettings.skybox = null;
            void DL(Color c, float i, Vector3 d, bool sh) { var l = new GameObject("L").AddComponent<Light>(); l.type = LightType.Directional; l.color = c; l.intensity = i; l.shadows = sh ? LightShadows.Soft : LightShadows.None; l.transform.rotation = Quaternion.LookRotation(-d.normalized); }
            DL(new Color(1f, 0.90f, 0.78f), 1.7f, new Vector3(-0.55f, 0.75f, 0.85f), true);
            DL(new Color(0.86f, 0.88f, 0.95f), 0.55f, new Vector3(0.9f, 0.25f, 0.5f), false);
            DL(new Color(1f, 0.86f, 0.70f), 1.1f, new Vector3(0.35f, 0.6f, -1f), false);
            cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.07f, 0.06f, 0.055f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
            camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); camData.renderPostProcessing = true; camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane); Object.DestroyImmediate(ground.GetComponent<Collider>());
            var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.11f, 0.095f, 0.08f)); gm.SetFloat("_Smoothness", 0.08f);
            ground.GetComponent<Renderer>().sharedMaterial = gm; ground.transform.localScale = Vector3.one * 40f;
            black = new Material(Shader.Find("Universal Render Pipeline/Unlit")); black.SetColor("_BaseColor", Color.black);
        }
        static void Shot(string path, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); rt.Release(); Object.DestroyImmediate(rt);
        }

        /// A GM_ enemy as the game spawns it: kind scale x body factor, its idle pose, two hands on poles.
        static GameObject Spawn(string key, float kindScale, string idle, Vector3 pos, float yaw, int serial = 1)
        {
            var m = Library.GetModel(key);
            if (m == null || !m.prefab) { L("proof: no model " + key); return null; }
            var go = Object.Instantiate(m.prefab); go.name = key;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true)) ps.gameObject.SetActive(false);
            var a = go.GetComponentInChildren<Animator>(true);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = Vector3.one * kindScale * VariantRoster.BodyScale(key, serial);
            Pose(a, idle, 0.3f + 0.05f * (serial % 7));
            foreach (var pc in go.GetComponentsInChildren<ParentConstraint>(true))
            {
                if (pc.sourceCount == 0) continue; var src = pc.GetSource(0).sourceTransform; if (!src) continue;
                pc.transform.SetPositionAndRotation(src.TransformPoint(pc.GetTranslationOffset(0)), src.rotation * Quaternion.Euler(pc.GetRotationOffset(0)));
            }
            if (VariantRoster.TwoHanded(key) && a.isHuman)
            {
                var wpn = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GM_Weapon");
                if (wpn)
                {
                    var rh = a.GetBoneTransform(HumanBodyBones.RightHand); var lh = a.GetBoneTransform(HumanBodyBones.LeftHand);
                    float nat = Vector3.Dot(lh.position - rh.position, wpn.up);   // where the clip puts the left hand along the shaft
                    float gap = VariantRoster.GripGap(key);
                    if (Mathf.Abs(nat) > 0.15f && Mathf.Abs(nat) < 0.9f) gap = -nat;
                    var g2 = a.gameObject.AddComponent<TwoHandGrip>(); g2.gap = gap;
                    g2.Set(wpn, rh, lh, a);
                    g2.weight = 1f;
                    var lu = typeof(TwoHandGrip).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    for (int i = 0; i < 3; i++) lu?.Invoke(g2, null);
                    L($"grip {key} ({idle}): left hand natural {nat:+0.00;-0.00} m along the shaft (+ head side of weapon.up), gap used {gap:0.00}, solve error {TwoHandGrip.LastError:0.000} m");
                }
            }
            if (key == "V_Banner" && a.isHuman)
            {
                var wpn = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GM_Weapon");
                if (wpn)
                {
                    var su = go.AddComponent<StandardUpright>(); su.pole = wpn; su.fist = a.GetBoneTransform(HumanBodyBones.RightHand);
                    typeof(StandardUpright).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(su, null);
                }
            }
            float lift = -Measure(go, false).min.y + pos.y; go.transform.position += Vector3.up * lift;
            return go;
        }

        // (key, kind scale, idle clip)
        static readonly (string k, float s, string idle)[] PaleRow =
        {
            ("SkeletonSpecies_01", 1f, "e_idle"), ("V_P1", 1f, "e_idle"), ("V_P2", 1f, "e_idle"), ("V_P3", 1f, "e_idle"), ("V_P4", 1f, "e_idle"), ("V_P5", 1f, "e_idle"),
            ("V_P6", 1f, "e_idle"), ("V_FS04", 1f, "e_idle"), ("V_FS05", 1f, "e_idle"), ("V_P7", 1f, "r36_crouch_idle"), ("V_P8", 1f, "r36_crouch_idle"),
            ("SkeletonArcherP9", 1f, "b_idle"), ("V_P10a", 1.05f, "k_idle"), ("V_P11a", 1.05f, "r36_polearm_idle"), ("V_P12", 1f, "r36_casting_idle"),
            ("V_Behemoth", 1.15f, "r36_slumped"), ("V_P13", 1.15f, "r36_slumped"), ("V_TombBearer", 1.55f, "r36_slumped"), ("V_P14", 1.55f, "r36_slumped"),
            ("V_P15", 1.55f, "r36_slumped"), ("V_BoneCaptain", 1.3f, "r36_menacing"), ("V_P16", 1.3f, "r36_polearm_idle"), ("V_Banner", 1.56f, "r36_polearm_idle"),
            ("V_Necro", 1.3f, "r36_casting_idle"), ("V_P17", 1.3f, "r36_casting_idle"),
            ("Lord_Vael", 1.1f, "l_idle"), ("Lord_Osric", 1.1f, "l_idle"), ("Lord_Hrimgar", 1.1f, "l_idle"), ("Lord_Isolde", 1.1f, "l_idle"),
        };
        static readonly (string k, float s, string idle)[] HostRow =
        {
            ("CH_Thrall_A", 0.95f, "r36_aggressive"), ("V_H2a", 0.95f, "r36_aggressive"), ("V_H2b", 0.95f, "r36_aggressive"), ("V_H2c", 0.95f, "r36_aggressive"),
            ("V_H3a", 0.95f, "r36_aggressive"), ("V_H3b", 0.95f, "r36_aggressive"), ("V_H3c", 0.95f, "r36_aggressive"), ("V_H4", 0.85f, "r36_crouch_idle"),
            ("V_H5", 0.85f, "r36_crouch_idle"), ("V_H6a", 0.9f, "r36_combat_idle"), ("V_H6b", 0.9f, "r36_combat_idle"), ("V_H7", 0.9f, "r36_casting_idle"),
            ("V_H8", 1f, "r36_military"), ("V_H9", 1f, "r36_military"), ("V_H10", 1f, "r36_polearm_idle"), ("V_H11", 1f, "r36_military"),
            ("V_H12", 1.12f, "r36_aggressive"), ("V_H13", 1.12f, "r36_aggressive"), ("V_H14", 1.2f, "r36_aggressive"), ("V_H15", 1.2f, "r36_aggressive"),
            ("V_H16", 1.2f, "r36_aggressive"), ("V_H17", 1.51f, "r36_plain_idle"), ("V_H18", 1.51f, "r36_plain_idle"), ("EmberCaptain", 1.3f, "r36_menacing"),
            ("V_H19", 1.3f, "r36_polearm_idle"), ("V_H20", 1.3f, "r36_menacing"), ("V_H21", 1.3f, "r36_casting_idle"), ("V_H22", 1.3f, "r36_casting_idle"),
            ("V_Warden", 1.5f, "k_idle"), ("Lord_Ysolde", 1.1f, "l_idle"), ("Lord_Malachar", 1.1f, "l_idle"), ("Lord_Brand", 1.1f, "l_idle"), ("Lord_Sanguis", 1.1f, "l_idle"),
        };

        /// Line-up from camera C's direction (pitch 37), colour and black shapes, labelled heights in the log.
        static void LineUp(string id, (string k, float s, string idle)[] row)
        {
            var bodies = new List<GameObject>(); float x = 0;
            var heights = new StringBuilder();
            for (int i = 0; i < row.Length; i++)
            {
                var g = Spawn(row[i].k, row[i].s, row[i].idle, Vector3.zero, 0f, i + 3);   // facing the camera
                if (!g) continue;
                var b = Measure(g, true); float hb = Measure(g, false).size.y;
                g.transform.position += new Vector3(-x - b.max.x, 0, 0);   // camera looks down -Z: world -X is screen right
                x += b.size.x + 0.35f;
                bodies.Add(g); heights.AppendLine($"{id}: {row[i].k} body {hb:0.00} m, with props {b.size.y:0.00} m");
            }
            L(heights.ToString());
            float W = x; var centre = new Vector3(W * 0.5f, 1.4f, 0);
            cam.orthographic = true; cam.orthographicSize = 2.3f;
            int half = 2; // two halves for readability
            for (int part = 0; part < half; part++)
            {
                float x0 = W * part / half, x1 = W * (part + 1) / half;
                var c = new Vector3(-(x0 + x1) * 0.5f, 1.65f, 0);
                var rot = Quaternion.Euler(12f, 180f, 0);
                cam.transform.SetPositionAndRotation(c - rot * Vector3.forward * 60f, rot);
                cam.orthographicSize = 2.2f; cam.aspect = (x1 - x0 + 0.6f) / 4.4f;
                int pw = Mathf.Clamp(Mathf.RoundToInt(1000 * cam.aspect), 800, 3600);
                ground.SetActive(true);
                Shot($"{ProofDir}/{id}_{part + 1}_colour.png", pw, 1000);
                // black shapes on a light ground
                var saved = new Dictionary<Renderer, Material[]>();
                foreach (var g in bodies) foreach (var r in g.GetComponentsInChildren<Renderer>()) { saved[r] = r.sharedMaterials; r.sharedMaterials = Enumerable.Repeat(black, r.sharedMaterials.Length).ToArray(); }
                ground.SetActive(false); var bg = cam.backgroundColor; cam.backgroundColor = new Color(0.86f, 0.84f, 0.80f); camData.renderPostProcessing = false;
                Shot($"{ProofDir}/{id}_{part + 1}_black.png", pw, 1000);
                cam.backgroundColor = bg; camData.renderPostProcessing = true; ground.SetActive(true);
                foreach (var kv in saved) kv.Key.sharedMaterials = kv.Value;
            }
            foreach (var g in bodies) Object.DestroyImmediate(g);
        }

        /// A crowd of 40 from camera C (pitch 37, FOV 58, 14 m), drawn from VariantRoster for one field and line.
        static void Crowd(string id, string field, string domain, int line, (EnemyKind kind, int n)[] mix, int seed)
        {
            VariantRoster.FieldOverride = field; VariantRoster.DomainOverride = domain; VariantRoster.LineOverride = line;
            UnityEngine.Random.InitState(seed);
            var rnd = new System.Random(seed); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var spots = new List<Vector3>(); var bodies = new List<GameObject>(); int serial = 10;
            foreach (var (kind, n) in mix)
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = Vector3.zero; for (int g = 0; g < 400; g++) { p = new Vector3(R(-6.5f, 6.5f), 0, R(-4.5f, 4.5f)); if (spots.All(s => (s - p).sqrMagnitude > 1.3f)) break; }
                    spots.Add(p);
                    string key = VariantRoster.Pick(kind) ?? kind.models[0];
                    var set = new R36AnimSet(kind, key, false, Library.Clip);
                    var go = Spawn(key, kind.scale, set.idle ?? "e_idle", p, R(-35, 35), serial++);   // facing the hero (camera C behind him)
                    if (go) bodies.Add(go);
                }
            VariantRoster.FieldOverride = null; VariantRoster.DomainOverride = null; VariantRoster.LineOverride = 0;
            ground.SetActive(true);
            cam.orthographic = false; cam.fieldOfView = 58f; cam.aspect = 16f / 9f;
            var crot = Quaternion.Euler(37f, 180f, 0f);
            cam.transform.SetPositionAndRotation(new Vector3(0, 0.9f, 0) - crot * Vector3.forward * 14f, crot);
            Shot($"{ProofDir}/{id}.png", 1920, 1080);
            L($"{id}: crowd of {bodies.Count} ({field}, line {line}): {string.Join(", ", bodies.GroupBy(b => b.name).Select(g => g.Key + " x" + g.Count()))}");
            foreach (var g in bodies) Object.DestroyImmediate(g);
        }

        /// Full-resolution close-up of the hands (grip check).
        static void CloseUp(string key, float s, string idle)
        {
            var g = Spawn(key, s, idle, Vector3.zero, 30f);
            if (!g) return;
            var a = g.GetComponentInChildren<Animator>();
            var rh = a.GetBoneTransform(HumanBodyBones.RightHand).position; var lh = a.GetBoneTransform(HumanBodyBones.LeftHand).position;
            var c = (rh + lh) * 0.5f; float span = Mathf.Max(0.9f, (rh - lh).magnitude + 0.7f);
            var bb = Measure(g, true); bool tall = key == "V_Banner" || key == "V_P14" || key == "V_P15";
            if (tall) { c = bb.center; span = bb.size.y * 0.55f; }
            cam.orthographic = true; cam.orthographicSize = span; cam.aspect = 1f;
            var rot = Quaternion.Euler(15f, 180f, 0);
            cam.transform.SetPositionAndRotation(c - rot * Vector3.forward * 30f, rot);
            Shot($"{ProofDir}/grip_{key}.png", 1400, 1400);
            // and from the side
            rot = Quaternion.Euler(15f, 120f, 0); cam.transform.SetPositionAndRotation(c - rot * Vector3.forward * 30f, rot);
            Shot($"{ProofDir}/grip_{key}_side.png", 1400, 1400);
            Object.DestroyImmediate(g);
        }

        public static void Proof()
        {
            ShaderUtil.allowAsyncCompilation = false;
            Directory.CreateDirectory(ProofDir);
            try
            {
                Stage();
                LineUp("lineup_pale", PaleRow);
                LineUp("lineup_host", HostRow);
                var mixPale = new[] { (EnemyKind.Skeleton, 24), (EnemyKind.PaleRunner, 4), (EnemyKind.SkeletonArcher, 3), (Battle.ArenaArmouredLook(false), 5), (EnemyKind.PaleBrute, 2), (EnemyKind.Captain, 1), (EnemyKind.Necromancer, 1) };
                Crowd("crowd_bone", "ColdHarrow", "Bone", 4, mixPale, 41);
                Crowd("crowd_frost", "KeepTerrace", "Frost", 7, mixPale, 42);
                var mixHost = new[] { (EnemyKind.CinderThrall, 22), (EnemyKind.CinderRunner, 5), (EnemyKind.CinderHurler, 4), (Battle.ArenaArmouredLook(true), 5), (EnemyKind.CinderBrute.With("fiend", "Cinder Fiend", new[] { "CH_Fiend" }, 1.2f), 2), (EnemyKind.CinderCaptain, 1), (EnemyKind.CinderWitch, 1) };
                Crowd("crowd_ironmaw", "Ironmaw", "Blood", 8, mixHost, 43);
                Crowd("crowd_hex", "Cinderwick", "Hex", 4, mixHost, 44);
                foreach (var (k, s, idle) in new[] { ("V_P11a", 1.05f, "r36_polearm_idle"), ("V_H10", 1f, "r36_polearm_idle"), ("V_P10a", 1.05f, "k_idle"), ("V_H9", 1f, "r36_military"),
                    ("V_Banner", 1.56f, "r36_polearm_idle"), ("V_P14", 1.55f, "r36_slumped"), ("V_P15", 1.55f, "r36_slumped"), ("V_P16", 1.3f, "r36_polearm_idle"), ("V_H19", 1.3f, "r36_polearm_idle"),
                    ("Lord_Ysolde", 1.1f, "l_idle"), ("V_H5", 0.85f, "r36_crouch_idle") })
                    CloseUp(k, s, idle);
            }
            catch (Exception e) { L("PROOF FAILED: " + e); }
            File.AppendAllText("Logs/variants/laneA_build_log.txt", log.ToString());
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }
}
