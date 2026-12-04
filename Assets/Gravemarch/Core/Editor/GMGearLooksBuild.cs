using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravemarch.Core;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    /// Round 19: builds Resources/GMGearLooks.asset, the look families gear items name (docs/gear_parts_survey.md):
    /// Sidekick parts per family, a readable base colour map per family (sub-asset), and the weapon looks with their
    /// grips measured on the hero's rig. Editor only; touches no other asset.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMGearLooksBuild.Generate
    public static class GMGearLooksBuild
    {
        public const string AssetPath = "Assets/Gravemarch/Core/Resources/GMGearLooks.asset";
        const string O = "Assets/Synty/SidekickCharacters/Resources/Meshes/Outfits/";
        const string CH = "Assets/Synty/SidekickCharacters/Characters/";
        const string DR = "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/", DF = "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/", DFO = "Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/";

        /// "KNGT 03 TORS" style part ids -> Sidekick fbx path.
        static string Part(string id)
        {
            var a = id.Split(' ');
            string pc = a[0]; int n = int.Parse(a[1]); string code = a[2];
            string pack = pc == "KNGT" ? "FantasyKnights" : pc == "SORC" ? "FantasySorcerers" : "FantasySkeletons";
            string num = code switch
            {
                "HAIR" => "02", "FCHR" => "09", "TORS" => "10", "AUPL" => "11", "AUPR" => "12", "ALWL" => "13", "ALWR" => "14", "HNDL" => "15", "HNDR" => "16",
                "HIPS" => "17", "LEGL" => "18", "LEGR" => "19", "FOTL" => "20", "FOTR" => "21", "AHED" => "22", "AFAC" => "23", "ABAC" => "24", "AHPF" => "25",
                "AHPB" => "26", "AHPL" => "27", "AHPR" => "28", "ASHL" => "29", "ASHR" => "30", "AEBL" => "31", "AEBR" => "32", "AKNL" => "33", _ => "34",
            };
            return $"{O}{pack}/SK_FANT_{pc}_{n:00}_{num}{code}_{(pc == "SKTN" ? "SN01" : "HU01")}.fbx";
        }

        static string[] Pair(string pc, int n, string l, string r) => new[] { $"{pc} {n:00} {l}", $"{pc} {n:00} {r}" };

        public class FamilyDef
        {
            public string id, name, map; public HeroBody.Look slot; public bool closed;
            public string[] parts, lordly = new string[0];
        }

        /// The families (survey tiers: A plain, B soldier, C knight, D legendary; R relic). Owner 2026-11-20: Boots carry the
        /// shins (greaves) and knees as well as the feet, so boots read from the game camera; Armour keeps torso, upper
        /// arms, hips, tabards, cape. Base maps: Knights_01 for
        /// Knights parts (light steel, gold trims, blue cloth: the finish sorts cells by those; Knights_04 paints the trims
        /// grey and the cloth grey, so gilt and Domain cloth barely showed), Sorcerers_02
        /// for Sorcerers parts.
        public static readonly FamilyDef[] Families =
        {
            new() { id = "helm_A", name = "Hood", slot = HeroBody.Look.Helm, map = "FantasySorcerers 2", parts = new[] { "SORC 06 AHED" } },
            new() { id = "helm_B", name = "Bascinet", slot = HeroBody.Look.Helm, map = "FantasyKnights 1", parts = new[] { "KNGT 02 AHED" } },
            new() { id = "helm_C", name = "Great helm", slot = HeroBody.Look.Helm, map = "FantasyKnights 1", closed = true, parts = new[] { "KNGT 04 AHED" } },
            new() { id = "helm_D", name = "Spired helm", slot = HeroBody.Look.Helm, map = "FantasyKnights 1", closed = true, parts = new[] { "KNGT 07 AHED" } },
            new() { id = "helm_R", name = "Crowned helm (relic)", slot = HeroBody.Look.Helm, map = "FantasyKnights 1", closed = true, parts = new[] { "KNGT 03 AHED" } },

            new() { id = "armour_A", name = "Brigandine", slot = HeroBody.Look.Armour, map = "FantasyKnights 1",
                parts = new[] { "KNGT 05 TORS", "KNGT 05 HIPS" }, lordly = Pair("KNGT", 6, "ASHL", "ASHR") },
            new() { id = "armour_B", name = "Plate and tabard", slot = HeroBody.Look.Armour, map = "FantasyKnights 1",
                parts = new[] { "KNGT 02 TORS", "KNGT 02 AUPL", "KNGT 02 AUPR", "KNGT 02 HIPS" }, lordly = Pair("KNGT", 2, "ASHL", "ASHR") },
            new() { id = "armour_C", name = "Full plate", slot = HeroBody.Look.Armour, map = "FantasyKnights 1",
                parts = new[] { "KNGT 03 TORS", "KNGT 03 AUPL", "KNGT 03 AUPR", "KNGT 03 HIPS" }, lordly = Pair("KNGT", 4, "ASHL", "ASHR") },
            new() { id = "armour_D", name = "Black plate", slot = HeroBody.Look.Armour, map = "FantasyKnights 1",
                parts = new[] { "KNGT 04 TORS", "KNGT 01 AUPL", "KNGT 01 AUPR", "KNGT 02 HIPS", "KNGT 04 AHPF", "KNGT 04 AHPL", "KNGT 04 AHPR", "KNGT 11 ABAC" }, lordly = Pair("KNGT", 5, "ASHL", "ASHR") },

            new() { id = "gloves_A", name = "Leather bracers", slot = HeroBody.Look.Gloves, map = "FantasySorcerers 2", parts = new[] { "SORC 02 ALWL", "SORC 02 ALWR", "SORC 02 HNDL", "SORC 02 HNDR" } },
            new() { id = "gloves_B", name = "Bracers", slot = HeroBody.Look.Gloves, map = "FantasyKnights 1", parts = new[] { "KNGT 02 ALWL", "KNGT 02 ALWR", "KNGT 02 HNDL", "KNGT 02 HNDR" }, lordly = Pair("KNGT", 2, "AEBL", "AEBR") },
            new() { id = "gloves_C", name = "Plate gauntlets", slot = HeroBody.Look.Gloves, map = "FantasyKnights 1", parts = new[] { "KNGT 03 ALWL", "KNGT 03 ALWR", "KNGT 03 HNDL", "KNGT 03 HNDR" }, lordly = Pair("KNGT", 3, "AEBL", "AEBR") },
            new() { id = "gloves_D", name = "War gauntlets", slot = HeroBody.Look.Gloves, map = "FantasyKnights 1", parts = new[] { "KNGT 01 ALWL", "KNGT 01 ALWR", "KNGT 01 HNDL", "KNGT 01 HNDR" }, lordly = Pair("KNGT", 1, "AEBL", "AEBR") },

            new() { id = "boots_A", name = "Wrapped boots", slot = HeroBody.Look.Boots, map = "FantasySorcerers 2", parts = new[] { "SORC 02 LEGL", "SORC 02 LEGR", "SORC 02 FOTL", "SORC 02 FOTR" } },
            new() { id = "boots_B", name = "Greaves", slot = HeroBody.Look.Boots, map = "FantasyKnights 1", parts = new[] { "KNGT 01 LEGL", "KNGT 01 LEGR", "KNGT 02 FOTL", "KNGT 02 FOTR" } },
            new() { id = "boots_C", name = "Plate greaves", slot = HeroBody.Look.Boots, map = "FantasyKnights 1", parts = new[] { "KNGT 03 LEGL", "KNGT 03 LEGR", "KNGT 03 FOTL", "KNGT 03 FOTR", "KNGT 04 AKNL", "KNGT 04 AKNR" } },
            new() { id = "boots_D", name = "War greaves", slot = HeroBody.Look.Boots, map = "FantasyKnights 1", parts = new[] { "KNGT 02 LEGL", "KNGT 02 LEGR", "KNGT 04 FOTL", "KNGT 04 FOTR", "KNGT 02 AKNL", "KNGT 02 AKNR" } },
        };

        /// One-hand weapons only (brief: staffs, halberds and scythes sit sideways on the sword grip).
        public static readonly (string id, string name, string kind, string path)[] Weapons =
        {
            ("sword_A", "Short sword", "sword", DR + "SM_Wep_Sword_Small_03.prefab"),
            ("sword_B", "Arming sword", "sword", DF + "SM_Wep_Sword_03.prefab"),
            ("sword_C", "Black longsword", "sword", DF + "SM_Wep_Sword_02.prefab"),
            ("sword_D", "Ember-veined blade", "sword", DR + "SM_Wep_Sword_Medium_09.prefab"),
            ("sword_R", "Oathbreaker (relic)", "sword", DR + "SM_Wep_Sword_Medium_08.prefab"),
            ("sword_G", "Greatsword", "sword", DR + "SM_Wep_Sword_Large_03.prefab"),   // round 20: the non-relic greatsword (seated two-handed by Hero)
            ("axe_A", "Hatchet", "axe", DR + "SM_Wep_Axe_Small_06.prefab"),
            ("axe_B", "Bearded axe", "axe", DF + "SM_Wep_Axe_02.prefab"),
            ("axe_C", "Fortress axe", "axe", DFO + "SM_Wep_Axe_01.prefab"),
            ("axe_D", "Ember axe", "axe", DR + "SM_Wep_Axe_Large_06.prefab"),
            ("mace_A", "Mace", "mace", DR + "SM_Wep_Mace_Medium_01.prefab"),
            ("mace_B", "Flanged mace", "mace", DF + "SM_Wep_Mace_02.prefab"),
            ("mace_C", "Morning star", "mace", DFO + "SM_Wep_Mace_02.prefab"),
            ("mace_D", "Ember maul", "mace", DR + "SM_Wep_Mace_Large_05.prefab"),
            ("cleaver_A", "Cleaver", "cleaver", DF + "SM_Wep_Cleaver_01.prefab"),
        };

        public static void Generate()
        {
            var report = new StringBuilder();
            AssetDatabase.DeleteAsset(AssetPath);
            var looks = ScriptableObject.CreateInstance<GearLooks>();
            AssetDatabase.CreateAsset(looks, AssetPath);
            var mapCache = new Dictionary<string, Texture2D>();
            foreach (var f in Families)
            {
                var fam = new GearLooks.Family { id = f.id, name = f.name, slot = f.slot, closedHelm = f.closed };
                foreach (var p in f.parts) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(Part(p)); if (g) fam.parts.Add(g); else report.AppendLine($"MISSING {f.id}: {p} ({Part(p)})"); }
                foreach (var p in f.lordly) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(Part(p)); if (g) fam.lordlyParts.Add(g); else report.AppendLine($"MISSING {f.id} lordly: {p}"); }
                if (!mapCache.TryGetValue(f.map, out var map))
                {
                    var a = f.map.Split(' '); int n = int.Parse(a[1]);
                    var src = AssetDatabase.LoadAssetAtPath<Texture2D>($"{CH}{a[0]}/{a[0]}_{n:00}/Textures/T_{a[0]}_{n:00}ColorMap.png");
                    map = Readable(src, "base_" + a[0] + "_" + n);
                    if (map) AssetDatabase.AddObjectToAsset(map, looks); else report.AppendLine("MISSING map " + f.map);
                    mapCache[f.map] = map;
                }
                var preset = f.map.Split(' ');
                fam.material = GMCoreBuild.SidekickPreset(preset[0], int.Parse(preset[1]));
                fam.baseMap = map;
                looks.families.Add(fam);
                report.AppendLine($"{f.id} '{f.name}' ({f.slot}): {fam.parts.Count} parts + {fam.lordlyParts.Count} at Lordly, map {f.map}{(f.closed ? ", closed helm" : "")}");
            }

            // grips on the hero's rig (the same Sidekick skeleton GMCoreBuild seats the hero sword on)
            var probe = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CH + "HumanSpecies/HumanSpecies_01/HumanSpecies_01.prefab"));
            var an = probe.GetComponentInChildren<Animator>();
            foreach (var (id, name, kind, path) in Weapons)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!pf) { report.AppendLine($"MISSING weapon {id}: {path}"); continue; }
                Vector3 pos; Quaternion rot; string info;
                if (kind == "sword") GMCoreBuild.SeatSword(an, pf, out pos, out rot, out info);   // a cleaver is gripped like an axe: its widest slice is the blade
                else SeatHafted(an, pf, out pos, out rot, out info);
                var b = new Bounds(); bool first = true;
                foreach (var mf in pf.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) { if (first) { b = mf.sharedMesh.bounds; first = false; } else b.Encapsulate(mf.sharedMesh.bounds); }
                looks.weapons.Add(new GearLooks.WeaponLook { id = id, name = name, kind = kind, prefab = pf, gripPos = pos, gripEuler = rot.eulerAngles, length = Mathf.Max(b.size.x, b.size.y, b.size.z) });
                report.AppendLine($"{id} '{name}' ({kind}) {Path.GetFileNameWithoutExtension(path)}: {info}");
            }
            Object.DestroyImmediate(probe);

            EditorUtility.SetDirty(looks);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("docs/shots/round19/gear_survey");
            File.WriteAllText("docs/shots/round19/gear_survey/gear_looks_build.txt", report.ToString());
            Debug.Log("[GMGearLooksBuild] " + AssetPath + "\n" + report);
        }

        /// A readable point-filtered copy of a colour map (sub-asset of the looks asset).
        static Texture2D Readable(Texture2D src, string name)
        {
            if (!src) return null;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); t.Apply(false, false);
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            return t;
        }

        /// Axes, maces, hammers: GMCoreBuild.SeatSword takes the widest slice for a sword's cross-guard and grips beside
        /// it, which puts the fist at an axe's head with the haft forward. Here the widest slice is the head and the grip
        /// sits near the butt (22% of the way to the head), head out on the index side like a sword's blade.
        public static void SeatHafted(Animator a, GameObject weapon, out Vector3 pos, out Quaternion rot, out string info)
        {
            GMCoreBuild.Grip(a, out var gp, out var gr);
            pos = gp; rot = gr; info = "no mesh";
            var mf = weapon ? weapon.GetComponentInChildren<MeshFilter>(true) : null;
            if (!mf || !mf.sharedMesh) return;
            var v = mf.sharedMesh.vertices;
            var m = weapon.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            for (int i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]);
            float y0 = v.Min(q => q.y), y1 = v.Max(q => q.y);
            const int Bins = 48;
            var width = new float[Bins];
            foreach (var q in v) { int b = Mathf.Clamp((int)((q.y - y0) / (y1 - y0) * Bins), 0, Bins - 1); width[b] = Mathf.Max(width[b], Mathf.Abs(q.x), Mathf.Abs(q.z)); }
            int head = 0; for (int b = 1; b < Bins; b++) if (width[b] > width[head]) head = b;
            float headY = y0 + (head + 0.5f) / Bins * (y1 - y0);
            bool headUp = headY > (y0 + y1) * 0.5f;
            float gripY = Mathf.Lerp(headUp ? y0 : y1, headY, 0.22f);
            rot = gr * (headUp ? Quaternion.identity : Quaternion.Euler(180f, 0f, 0f));
            pos = gp - rot * new Vector3(0f, gripY, 0f);
            info = $"hafted, length {y1 - y0:0.00} m, head at {headY:0.00}, grip at {gripY:0.00}";
        }
    }
}
