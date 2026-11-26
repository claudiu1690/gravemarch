using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    /// Round 19 gear survey (roadmap step 4, editor only): renders the owned Sidekick armour parts and POLYGON weapons on
    /// the hero and writes docs/shots/round19/gear_survey/. Read-only on assets: colour maps are copied in memory and
    /// nothing is saved into the project.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMGearSurvey.All   (or .Tiers for the outfit renders only)
    public static class GMGearSurvey
    {
        static string Out => Path.GetFullPath("docs/shots/round19/gear_survey");
        const string O = "Assets/Synty/SidekickCharacters/Resources/Meshes/Outfits/";
        const string CH = "Assets/Synty/SidekickCharacters/Characters/";
        static readonly (string pc, string pack)[] Packs = { ("KNGT", "FantasyKnights"), ("SORC", "FantasySorcerers"), ("SKTN", "FantasySkeletons") };
        static readonly List<string> missing = new();

        public static void All() { Directory.CreateDirectory(Out); Probe(); Slots(); Weapons(); Tiers(); Debug.Log("[GMGearSurvey] done -> " + Out); }
        public static void Renders() { Directory.CreateDirectory(Out); Slots(); Weapons(); Tiers(); }
        /// Round 19 phase 5 check: builds GMGearLooks.asset, then renders every family in every finish through HeroBody.
        public static void BuildAndLooks() { GMGearLooksBuild.Generate(); Looks(); }
        public static void LooksOnly() { Looks(); }
        public static void BuildLooksSwings() { GMGearLooksBuild.Generate(); Looks(); Swings(); }
        public static void SwingsOnly() { Swings(); }
        public static void SlotsAndWeapons() { Directory.CreateDirectory(Out); Probe(); Slots(); Weapons(); }
        public static void SlotsOnly() { Directory.CreateDirectory(Out); Slots(); }
        public static void WeaponsTiers() { Directory.CreateDirectory(Out); Weapons(); Tiers(); }
        public static void SlotsWeapons() { Directory.CreateDirectory(Out); Slots(); Weapons(); }

        // ------------------------------------------------------------------ parts and maps

        class Cell
        {
            public string label;
            public List<(List<string> paths, System.Func<Texture2D> map)> groups = new();   // maps resolved at build time (a new scene drops in-memory textures)
            public string weapon, shield, trim;
            public bool sword, hafted, hideBeard;   // hideBeard: a closed helm (the beard pokes through visors)
            public HeroLook look;
            // round 19: through the real API (HeroBody.ApplyGear / ApplyWeapon)
            public List<(HeroBody.Look slot, string fam, int rarity, Domain? dom)> gear = new();
            public string weaponLook; public int weaponRarity; public Domain? weaponDomain;
        }

        static readonly Dictionary<string, Texture2D> maps = new();

        /// A readable in-memory copy of a Sidekick preset colour map (not saved).
        static Texture2D Map(string pack, int preset)
        {
            string key = pack + preset;
            if (maps.TryGetValue(key, out var t) && t) return t;
            var src = AssetDatabase.LoadAssetAtPath<Texture2D>($"{CH}{pack}/{pack}_{preset:00}/Textures/T_{pack}_{preset:00}ColorMap.png");
            if (!src) { missing.Add("map " + key); return null; }
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { name = key, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };   // NewScene would unload it
            t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); t.Apply(false);
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            maps[key] = t;
            return t;
        }

        static Texture2D PackMap(string pack) => pack == "FantasyKnights" ? Map(pack, 4) : pack == "FantasySorcerers" ? Map(pack, 2) : Map(pack, 1);

        static List<string> Files(string pack, string code) =>
            Directory.GetFiles(O + pack, "*.fbx").Select(p => p.Replace('\\', '/')).Where(p => HeroBody.Code(Path.GetFileName(p)) == code).OrderBy(p => p).ToList();

        static int Num(string path) { var m = Regex.Match(Path.GetFileName(path), @"_(\d\d)_\d\d[A-Z]{4}_"); return m.Success ? int.Parse(m.Groups[1].Value) : 0; }

        /// A part path from its pack code, number and type code, e.g. P("KNGT", 4, "22AHED").
        static string P(string pc, int n, string typed)
        {
            string pack = Packs.First(x => x.pc == pc).pack;
            return $"{O}{pack}/SK_FANT_{pc}_{n:00}_{typed}_{(pc == "SKTN" ? "SN01" : "HU01")}.fbx";
        }

        static IEnumerable<(string pack, string pc, int num, List<string> paths)> ByNum(params string[] codes)
        {
            foreach (var (pc, pack) in Packs)
            {
                var files = codes.SelectMany(c => Files(pack, c)).ToList();
                foreach (var g in files.GroupBy(Num).OrderBy(g => g.Key)) yield return (pack, pc, g.Key, g.ToList());
            }
        }

        static List<Cell> Cells(string tag, params string[] codes) =>
            ByNum(codes).Select(x => new Cell { label = $"{x.pc} {x.num:00} {tag}", groups = { (x.paths, () => PackMap(x.pack)) }, look = new HeroLook { hair = 3 } }).ToList();

        // ------------------------------------------------------------------ probe: part stats, weapon stats, swap timing

        public static void Probe()
        {
            Directory.CreateDirectory(Out);
            var lib = Library.I;
            var rigBones = new HashSet<string>(lib.heroSkeleton.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            var sb = new StringBuilder("file,pack,code,num,verts,tris,submeshes,blendshapes,masc_heavy_skinny_buff,bones,bones_not_in_hero_rig\n");
            foreach (var (pc, pack) in Packs)
                foreach (var p in Directory.GetFiles(O + pack, "*.fbx").Select(x => x.Replace('\\', '/')).OrderBy(x => x))
                {
                    var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                    var smr = fbx ? fbx.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
                    if (!smr || !smr.sharedMesh) { sb.AppendLine($"{Path.GetFileNameWithoutExtension(p)},{pack},NO MESH"); continue; }
                    var m = smr.sharedMesh;
                    var names = Enumerable.Range(0, m.blendShapeCount).Select(m.GetBlendShapeName).ToList();
                    string keys = string.Concat(new[] { "masculineFeminine", "defaultHeavy", "defaultSkinny", "defaultBuff" }.Select(k => names.Any(n => n.EndsWith(k)) ? "Y" : "-"));
                    var extra = smr.bones.Where(b => b && !rigBones.Contains(b.name)).Select(b => b.name).ToList();
                    sb.AppendLine($"{Path.GetFileNameWithoutExtension(p)},{pack},{HeroBody.Code(p)},{Num(p)},{m.vertexCount},{m.triangles.Length / 3},{m.subMeshCount},{m.blendShapeCount},{keys},{smr.bones.Length},{string.Join(" ", extra)}");
                }
            File.WriteAllText(Path.Combine(Out, "parts_probe.csv"), sb.ToString());

            // weapons: size, triangles, shaders
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var wb = new StringBuilder("prefab,pack,height_m,length_m,tris,materials\n");
            foreach (var path in AllWeapons())
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!src) continue;
                var go = (GameObject)Object.Instantiate(src);
                var b = new Bounds(go.transform.position, Vector3.zero);
                int tris = 0;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) b.Encapsulate(r.bounds);
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) tris += mf.sharedMesh.triangles.Length / 3;
                var mats = go.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(x => x).Select(x => $"{x.name}[{x.shader.name}{(x.shader.isSupported ? "" : " UNSUPPORTED")}]").Distinct();
                wb.AppendLine($"{Path.GetFileNameWithoutExtension(path)},{path.Split('/')[2]},{b.size.y:0.00},{Mathf.Max(b.size.x, b.size.y, b.size.z):0.00},{tris},{string.Join(" ", mats)}");
                Object.DestroyImmediate(go);
            }
            File.WriteAllText(Path.Combine(Out, "weapons_probe.csv"), wb.ToString());

            // swap cost (editor, not a player measurement)
            var rep = new List<string>();
            var holder = new GameObject("t");
            var sw = Stopwatch.StartNew();
            var body = HeroBody.Create(holder.transform, new HeroLook { hair = 3, beard = 2 }, 0, true);
            rep.Add($"HeroBody.Create (plain): {sw.Elapsed.TotalMilliseconds:0.0} ms, skinned renderers {body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length}, parts {body.PartCount}");
            var set = lib.gear.Where(g => g.id.StartsWith("knight4_")).ToList();
            foreach (var g in set) body.Equip(g);
            foreach (var g in set) body.Unequip(g.slot);
            sw.Restart();
            const int N = 20;
            for (int i = 0; i < N; i++) { foreach (var g in set) body.Equip(g); foreach (var g in set) body.Unequip(g.slot); }
            rep.Add($"full outfit ({set.Count} slots) equip + unequip: {sw.Elapsed.TotalMilliseconds / N:0.00} ms per cycle (editor, DestroyImmediate)");
            foreach (var g in set) body.Equip(g);
            var chest = set.FirstOrDefault(g => g.slot == HeroBody.Slot.Chest);
            sw.Restart();
            for (int i = 0; i < 50; i++) body.Equip(chest);
            rep.Add($"one slot swap (chest, {chest?.parts.Count} parts): {sw.Elapsed.TotalMilliseconds / 50:0.00} ms");
            var smrs = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            rep.Add($"full knight4 outfit: skinned renderers {smrs.Length} (enabled {smrs.Count(r => r.enabled)}), vertices (enabled) {smrs.Where(r => r.enabled && r.sharedMesh).Sum(r => r.sharedMesh.vertexCount)}, materials {smrs.Where(r => r.enabled).SelectMany(r => r.sharedMaterials).Distinct().Count()}");
            Object.DestroyImmediate(holder);
            File.WriteAllLines(Path.Combine(Out, "swap_timing.txt"), rep);
            Debug.Log("[GMGearSurvey] probe " + string.Join(" | ", rep));
        }

        static readonly string[] SkipWeapons = { "Arrow", "Rigged", "Sheath", "Cannon", "Pitchfork", "Shovel", "Spade", "Pickaxe", "PickAxe", "Saw", "Cross_01", "Crossbow" };

        static List<string> AllWeapons() =>
            Directory.GetFiles("Assets/Synty", "*.prefab", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/'))
                .Where(p => p.Split('/')[2].StartsWith("Polygon") && Regex.IsMatch(Path.GetFileName(p), @"^SM_(Gen_)?Wep_"))
                .Where(p => !SkipWeapons.Any(s => Path.GetFileName(p).Contains(s))).OrderBy(p => p).ToList();

        // ------------------------------------------------------------------ slot sheets

        public static void Slots()
        {
            Directory.CreateDirectory(Out);
            Sheet("slot_helms", Cells("helm", "AHED").Concat(Cells("face", "AFAC")).ToList(), 9, 200, 220, 1.64f, 0.34f, -30f);
            Sheet("slot_torso", Cells("torso", "TORS"), 10, 220, 240, 1.25f, 0.55f, -20f);
            Sheet("slot_shoulders", Cells("shoulders", "ASHL", "ASHR"), 8, 240, 220, 1.40f, 0.45f, -20f);
            Sheet("slot_arms_hands", Cells("arms+hands", "AUPL", "AUPR", "ALWL", "ALWR", "HNDL", "HNDR"), 8, 260, 260, 1.15f, 0.60f, -15f);
            Sheet("slot_lower", Cells("hips", "HIPS").Concat(Cells("legs", "LEGL", "LEGR")).Concat(Cells("feet", "FOTL", "FOTR")).ToList(), 12, 200, 240, 0.55f, 0.62f, -25f);
            Sheet("slot_pads_hipplates", Cells("elbows", "AEBL", "AEBR").Concat(Cells("knees", "AKNL", "AKNR")).Concat(Cells("hip plates", "AHPF", "AHPB", "AHPL", "AHPR")).ToList(), 10, 200, 380, 0.95f, 1.0f, -35f);
            Sheet("slot_back", Cells("back", "ABAC"), 11, 200, 380, 1.0f, 1.0f, 150f);
        }

        // ------------------------------------------------------------------ weapons in hand

        public static void Weapons()
        {
            Directory.CreateDirectory(Out);
            var all = AllWeapons();
            string Kind(string p)
            {
                string n = Path.GetFileName(p);
                if (p.Contains("/PolygonFantasyRivals/")) return "rivals";
                if (n.Contains("Shield")) return "shields";
                if (Regex.IsMatch(n, "Staff|Spear|Halberd|Polearm|Scythe")) return "staffs_polearms";
                if (Regex.IsMatch(n, "Axe|Mace|Hammer|Club")) return "axes_maces";
                return "swords";
            }
            foreach (var grp in all.GroupBy(Kind))
            {
                var cells = grp.Select(p => new Cell
                {
                    label = $"{Path.GetFileNameWithoutExtension(p).Replace("SM_Wep_", "").Replace("SM_Gen_Wep_", "Gen_")} ({Short(p)})",
                    weapon = grp.Key == "shields" ? null : p, shield = grp.Key == "shields" ? p : null, sword = grp.Key == "shields",
                    hafted = grp.Key is "axes_maces" or "staffs_polearms",
                    look = new HeroLook { hair = 3 },
                }).ToList();
                Sheet("weapons_" + grp.Key, cells, grp.Key == "swords" ? 10 : 8, 260, 300, 1.05f, 0.95f, grp.Key == "shields" ? 70f : -100f, "h_idle", 0.5f);   // side views: blade across the frame / shield face
            }
        }

        static string Short(string path) => path.Split('/')[2].Replace("Polygon", "") switch { "DungeonRealms" => "DR", "DarkFantasy" => "DF", "DarkFortress" => "DFort", "FantasyRivals" => "Rivals", "Generic" => "Gen", var s => s };

        // ------------------------------------------------------------------ four tiers by look

        /// Outfits per tier, picked from the slot sheets. Each group = (parts, colour map); at most four groups per figure.
        public static void Tiers()
        {
            Directory.CreateDirectory(Out);
            var look = new HeroLook { hair = 3, beard = 2, masculine01 = 1f, heavy01 = 0.4f, muscular01 = 0.6f };
            var cells = TierCells(look);
            Sheet("tiers_front", cells, cells.Count, 420, 640, 0.98f, 1.05f, -20f, "h_idle_plain", 0.4f);
            Sheet("tiers_back", cells, cells.Count, 420, 640, 0.98f, 1.05f, 160f, "h_idle_plain", 0.4f);
            Sheet("tiers_battle", cells.Select(c => { var d = Clone(c); return d; }).ToList(), cells.Count, 420, 640, 0.98f, 1.05f, -35f, "h_idle", 0.5f);
            var pal = PaletteCells(look);
            Sheet("palette_variants", pal, pal.Count, 300, 560, 0.98f, 1.05f, -20f, "h_idle_plain", 0.4f);
        }

        static Cell Clone(Cell c) => new() { label = c.label, groups = c.groups.ToList(), weapon = c.weapon, shield = c.shield, trim = c.trim, sword = c.sword, look = c.look, hideBeard = c.hideBeard };

        static List<string> L(params string[] a) => a.ToList();

        const string DR = "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/", DF = "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/", DFO = "Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/";

        static List<string> K(params (int n, string typed)[] a) => a.Select(x => P("KNGT", x.n, x.typed)).ToList();

        public static readonly List<string> T2 = K((2, "22AHED"), (5, "10TORS"), (2, "13ALWL"), (2, "14ALWR"), (2, "15HNDL"), (2, "16HNDR"), (1, "18LEGL"), (1, "19LEGR"), (2, "20FOTL"), (2, "21FOTR"));
        public static readonly List<string> T3 = K((4, "22AHED"), (3, "10TORS"), (4, "29ASHL"), (4, "30ASHR"), (3, "11AUPL"), (3, "12AUPR"), (3, "13ALWL"), (3, "14ALWR"), (3, "15HNDL"), (3, "16HNDR"),
            (3, "31AEBL"), (3, "32AEBR"), (3, "17HIPS"), (3, "18LEGL"), (3, "19LEGR"), (3, "20FOTL"), (3, "21FOTR"), (4, "33AKNL"), (4, "34AKNR"));
        public static readonly List<string> T4 = K((7, "22AHED"), (4, "10TORS"), (5, "29ASHL"), (5, "30ASHR"), (1, "11AUPL"), (1, "12AUPR"), (1, "13ALWL"), (1, "14ALWR"), (1, "15HNDL"), (1, "16HNDR"),
            (1, "31AEBL"), (1, "32AEBR"), (2, "17HIPS"), (2, "18LEGL"), (2, "19LEGR"), (4, "20FOTL"), (4, "21FOTR"), (2, "33AKNL"), (2, "34AKNR"), (4, "25AHPF"), (4, "27AHPL"), (4, "28AHPR"), (11, "24ABAC"));

        static List<Cell> TierCells(HeroLook look)
        {
            return new List<Cell>
            {
                new() { label = "T1 plain: start clothes, DR Sword_Small_03", look = look, weapon = GMCoreBuild.HeroSwordPath },
                new() { label = "T2 soldier: KNGT 02 helm, 05 torso, 02 bracers+gloves, 01 greaves, 02 boots; Knights_06 map; DF Sword_03", look = look, weapon = DF + "SM_Wep_Sword_03.prefab", groups = { (T2, () => Map("FantasyKnights", 6)) } },
                new() { label = "T3 knight: KNGT 04 helm, 03 plate, 04 pauldrons, 03 arms/hips/legs/feet; Knights_02 map; DF Sword_02", look = look, hideBeard = true, weapon = DF + "SM_Wep_Sword_02.prefab", groups = { (T3, () => Map("FantasyKnights", 2)) } },
                new() { label = "T4 legendary: KNGT 07 helm, 04 torso, 05 pauldrons, 01 arms, 02 legs, 04 tabard, 11 cape; blackened+gold map, soft champion trim; DR Sword_Medium_09", look = look, hideBeard = true,
                    weapon = DR + "SM_Wep_Sword_Medium_09.prefab", trim = "champion", groups = { (T4, () => Recoloured(Map("FantasyKnights", 4), T4, true)) } },
            };
        }

        static List<Cell> PaletteCells(HeroLook look)
        {
            var parts = L(P("KNGT", 3, "22AHED"), P("KNGT", 3, "10TORS"), P("KNGT", 3, "29ASHL"), P("KNGT", 3, "30ASHR"), P("KNGT", 3, "11AUPL"), P("KNGT", 3, "12AUPR"),
                P("KNGT", 3, "13ALWL"), P("KNGT", 3, "14ALWR"), P("KNGT", 3, "15HNDL"), P("KNGT", 3, "16HNDR"), P("KNGT", 3, "18LEGL"), P("KNGT", 3, "19LEGR"), P("KNGT", 3, "20FOTL"), P("KNGT", 3, "21FOTR"));
            var cells = new List<Cell>();
            for (int i = 1; i <= 6; i++) { int n = i; cells.Add(new Cell { label = $"Knights_{i:00} map", look = look, hideBeard = true, groups = { (parts, () => Map("FantasyKnights", n)) } }); }
            cells.Add(new Cell { label = "blackened (recoloured)", look = look, hideBeard = true, groups = { (parts, () => Recoloured(Map("FantasyKnights", 4), parts, false)) } });
            cells.Add(new Cell { label = "blackened + gold", look = look, hideBeard = true, groups = { (parts, () => Recoloured(Map("FantasyKnights", 4), parts, true)) } });
            cells.Add(new Cell { label = "blackened + gold + soft trim", look = look, hideBeard = true, trim = "champion", groups = { (parts, () => Recoloured(Map("FantasyKnights", 4), parts, true)) } });
            return cells;
        }

        /// A rarity tint the way the plain clothes are made: the parts' colour cells recoloured in a copy of the map.
        /// Grey metal cells -> blackened steel; warm or saturated cells -> gold (gold = true) or dark leather.
        static Texture2D Recoloured(Texture2D src, List<string> parts, bool gold)
        {
            var t = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "recol", hideFlags = HideFlags.DontUnloadUnusedAsset };
            var px = src.GetPixels();
            var skin = new HashSet<Vector2Int>(Library.I.skinCells);
            var cells = new HashSet<Vector2Int>();
            foreach (var p in parts)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                var smr = fbx ? fbx.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
                if (!smr || !smr.sharedMesh) continue;
                var uv = smr.sharedMesh.uv;
                foreach (var u in uv) cells.Add(new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(u.x * 32), 0, 31), Mathf.Clamp(Mathf.FloorToInt(u.y * 32), 0, 31)));
            }
            foreach (var c in cells)
            {
                if (skin.Contains(c)) continue;
                int i = c.y * 32 + c.x; var o = px[i];
                Color.RGBToHSV(o, out var h, out var s, out var v);
                if (s < 0.22f) { float k = Mathf.Lerp(0.10f, 0.30f, v); px[i] = new Color(k, k * 0.98f, k * 1.02f, 1f); }      // steel -> blackened
                else if (h > 0.08f && h < 0.18f && gold) px[i] = new Color(0.78f, 0.58f, 0.24f) * Mathf.Lerp(0.7f, 1.1f, v);  // brass -> gold
                else if (h < 0.05f || h > 0.92f) px[i] = new Color(0.42f, 0.05f, 0.05f) * Mathf.Lerp(0.7f, 1.2f, v);          // reds -> crimson
                else px[i] = new Color(0.16f, 0.11f, 0.08f) * Mathf.Lerp(0.8f, 1.3f, v);                                         // other -> dark leather
                px[i].a = 1f;
            }
            t.SetPixels(px); t.Apply(false);
            return t;
        }


        // ------------------------------------------------------------------ round 19: look families x finishes (HeroBody API)

        static readonly string[] RarityName = { "Worn", "Tempered", "Lordly", "Ancient" };
        static readonly Domain?[] RowDomain = { Domain.Iron, Domain.Frost, Domain.Blood, Domain.Hex, Domain.Bone };

        static List<Cell> FamilyGrid(HeroBody.Look slot, HeroLook look)
        {
            var cells = new List<Cell>();
            var fams = GearLooks.I.families.Where(f => f.slot == slot).ToList();
            for (int r = 0; r < fams.Count; r++)
                for (int k = 0; k < 4; k++)
                {
                    var dom = RowDomain[r % RowDomain.Length];
                    cells.Add(new Cell { label = $"{fams[r].id} {fams[r].name}, {RarityName[k]}{(k >= 2 ? " " + dom : "")}", look = look, gear = { (slot, fams[r].id, k, dom) } });
                }
            return cells;
        }

        public static void Looks()
        {
            Directory.CreateDirectory(Out);
            if (!GearLooks.I) { Debug.LogError("[GMGearSurvey] no GMGearLooks asset: run GMGearLooksBuild.Generate"); return; }
            var look = new HeroLook { hair = 3, beard = 2, masculine01 = 1f, heavy01 = 0.4f, muscular01 = 0.6f };
            Sheet("looks_helm", FamilyGrid(HeroBody.Look.Helm, look), 4, 260, 260, 1.66f, 0.36f, -25f);
            Sheet("looks_armour", FamilyGrid(HeroBody.Look.Armour, look), 4, 300, 460, 0.98f, 1.05f, -25f);
            Sheet("looks_armour_back", FamilyGrid(HeroBody.Look.Armour, look), 4, 300, 460, 0.98f, 1.05f, 155f);
            Sheet("looks_gloves", FamilyGrid(HeroBody.Look.Gloves, look), 4, 300, 300, 1.05f, 0.55f, -35f, "h_idle", 0.5f);
            Sheet("looks_boots", FamilyGrid(HeroBody.Look.Boots, look), 4, 260, 220, 0.25f, 0.32f, -30f);

            var wcells = new List<Cell>();
            foreach (var w in GearLooks.I.weapons)
            {
                wcells.Add(new Cell { label = $"{w.id} {w.name} (Worn-Lordly)", look = look, weaponLook = w.id, weaponRarity = 1 });
                wcells.Add(new Cell { label = $"{w.id} Ancient Blood", look = look, weaponLook = w.id, weaponRarity = 3, weaponDomain = Domain.Blood });
            }
            Sheet("looks_weapons", wcells, 8, 260, 300, 1.05f, 0.95f, -100f, "h_idle", 0.5f);

            // Domain cloth and glow on one family: Lordly row, Ancient row
            var dcells = new List<Cell>();
            var doms = new Domain?[] { null, Domain.Iron, Domain.Frost, Domain.Blood, Domain.Hex, Domain.Bone, Domain.Ash };
            foreach (int k in new[] { 2, 3 })
                foreach (var d in doms)
                    dcells.Add(new Cell { label = $"{RarityName[k]} {(d?.ToString() ?? "no Domain")}", look = look,
                        gear = { (HeroBody.Look.Helm, "helm_B", k, d), (HeroBody.Look.Armour, "armour_B", k, d), (HeroBody.Look.Gloves, "gloves_B", k, d), (HeroBody.Look.Boots, "boots_B", k, d) } });
            Sheet("looks_domains", dcells, 7, 280, 460, 0.98f, 1.05f, -25f);

            // one family per tier, full sets (the survey's four tiers through the API)
            var tcells = new List<Cell> { new() { label = "plain (no gear)", look = look } };
            string[] fam = { "A", "B", "C", "D" };
            for (int i = 0; i < 4; i++)
                tcells.Add(new Cell { label = $"family {fam[i]}, {RarityName[i]} Blood", look = look, weaponLook = new[] { "sword_A", "sword_B", "sword_C", "sword_D" }[i], weaponRarity = i, weaponDomain = Domain.Blood,
                    gear = { (HeroBody.Look.Helm, "helm_" + fam[i], i, Domain.Blood), (HeroBody.Look.Armour, "armour_" + fam[i], i, Domain.Blood), (HeroBody.Look.Gloves, "gloves_" + fam[i], i, Domain.Blood), (HeroBody.Look.Boots, "boots_" + fam[i], i, Domain.Blood) } });
            Sheet("looks_tiers", tcells, 5, 360, 560, 0.98f, 1.05f, -25f);

            // three mixed outfits, front, back and in the sword idle
            var mixed = new List<Cell>
            {
                new() { label = "Frost knight: great helm Tempered, plate+tabard Lordly Frost, plate gauntlets Tempered, mail boots Worn, black longsword", look = look,
                    weaponLook = "sword_C", weaponRarity = 1,
                    gear = { (HeroBody.Look.Helm, "helm_C", 1, Domain.Frost), (HeroBody.Look.Armour, "armour_B", 2, Domain.Frost), (HeroBody.Look.Gloves, "gloves_C", 1, Domain.Frost), (HeroBody.Look.Boots, "boots_B", 0, null) } },
                new() { label = "Blood reaver: hood Worn, black plate Ancient Blood, war gauntlets Lordly Blood, sabatons Tempered, ember axe Ancient", look = look,
                    weaponLook = "axe_D", weaponRarity = 3, weaponDomain = Domain.Blood,
                    gear = { (HeroBody.Look.Helm, "helm_A", 0, null), (HeroBody.Look.Armour, "armour_D", 3, Domain.Blood), (HeroBody.Look.Gloves, "gloves_D", 2, Domain.Blood), (HeroBody.Look.Boots, "boots_C", 1, null) } },
                new() { label = "Hex wanderer: bascinet Lordly Hex, brigandine Tempered, bracers Ancient Hex, riding boots Worn, flanged mace", look = look,
                    weaponLook = "mace_B", weaponRarity = 2, weaponDomain = Domain.Hex,
                    gear = { (HeroBody.Look.Helm, "helm_B", 2, Domain.Hex), (HeroBody.Look.Armour, "armour_A", 1, null), (HeroBody.Look.Gloves, "gloves_B", 3, Domain.Hex), (HeroBody.Look.Boots, "boots_A", 0, null) } },
            };
            Sheet("looks_mixed_front", mixed, 3, 420, 640, 0.98f, 1.05f, -20f);
            Sheet("looks_mixed_back", mixed, 3, 420, 640, 0.98f, 1.05f, 160f);
            Sheet("looks_mixed_battle", mixed, 3, 420, 640, 0.98f, 1.05f, -35f, "h_idle", 0.5f);

            // swap cost through the API (editor, DestroyImmediate)
            var rep = new List<string>();
            var holder = new GameObject("t");
            var body = HeroBody.Create(holder.transform, look, 0, true);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            const int N = 20;
            for (int i = 0; i < N; i++)
            {
                body.ApplyGear(HeroBody.Look.Helm, "helm_D", 3, Domain.Blood); body.ApplyGear(HeroBody.Look.Armour, "armour_D", 3, Domain.Blood);
                body.ApplyGear(HeroBody.Look.Gloves, "gloves_D", 3, Domain.Blood); body.ApplyGear(HeroBody.Look.Boots, "boots_D", 3, Domain.Blood); body.ApplyWeapon("sword_D", 3, Domain.Blood);
            }
            rep.Add($"ApplyGear x4 + ApplyWeapon (family D Ancient, re-applied over itself): {sw.Elapsed.TotalMilliseconds / N:0.00} ms per full outfit");
            sw.Restart();
            for (int i = 0; i < 50; i++) body.ApplyGear(HeroBody.Look.Armour, i % 2 == 0 ? "armour_C" : "armour_D", i % 4, Domain.Frost);
            rep.Add($"one ApplyGear (armour, 8-12 parts): {sw.Elapsed.TotalMilliseconds / 50:0.00} ms");
            body.ApplyGear(HeroBody.Look.Armour, "armour_D", 3, Domain.Blood);
            var smrs = body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.enabled).ToList();
            rep.Add($"family D Ancient full: enabled skinned renderers {smrs.Count}, vertices {smrs.Sum(r => r.sharedMesh ? r.sharedMesh.vertexCount : 0)}, material slots {smrs.Sum(r => r.sharedMaterials.Length)}, distinct materials {smrs.SelectMany(r => r.sharedMaterials).Distinct().Count()}");
            body.ClearAllGear();
            smrs = body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.enabled).ToList();
            rep.Add($"after ClearAllGear: enabled skinned renderers {smrs.Count}, children under Parts {body.PartCount}, weapon {body.WeaponOf ?? "start sword"}");
            Object.DestroyImmediate(holder);
            File.WriteAllLines(Path.Combine(Out, "looks_swap_timing.txt"), rep);
            Debug.Log("[GMGearSurvey] looks " + string.Join(" | ", rep));
        }


        // ------------------------------------------------------------------ round 19: weapons through the swing clips

        /// swing_<clip>.png: rows = weapons, columns = frames across the clip (3/4 front view, camera pitched down 12 deg
        /// so the ground shows). swing_check.txt: per weapon and clip, the lowest point of the weapon (ground = 0) and the
        /// largest share of weapon vertices inside the hero's torso / head (capsule from hips to neck r 0.15, head r 0.12).
        public static void Swings()
        {
            Directory.CreateDirectory(Out);
            if (!GearLooks.I) { Debug.LogError("[GMGearSurvey] no GMGearLooks asset"); return; }
            var look = new HeroLook { hair = 3, beard = 2 };
            string[] weapons = { "sword_A", "sword_C", "sword_D", "sword_R", "axe_C", "axe_D", "mace_B", "mace_C", "mace_D", "cleaver_A" };
            string[] clips = { "h_a1", "h_a2", "h_a3", "h_heavy", "h_thrust" };
            const int F = 9, W = 200, H = 260;
            var report = new List<string> { "clip\tweapon\tlowest point (m, ground 0)\tat frame\tmax share inside torso/head\tat frame\tmax share inside legs\tat frame", "(h_cleave and h_heavy are the same clip; h_spin = h_a2; h_stab = h_a3)" };
            foreach (var key in clips)
            {
                var ce = Library.Clip(key); var clip = ce?.clip;
                if (!clip) { report.Add(key + "\tMISSING"); continue; }
                var cam = Stage(W, H, out var rt);
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 3f;
                var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.24f, 0.2f, 0.17f)); ground.GetComponent<Renderer>().sharedMaterial = gm;
                cam.orthographic = true; cam.orthographicSize = 1.25f;
                cam.transform.rotation = Quaternion.Euler(12f, 0f, 0f);
                cam.transform.position = new Vector3(0f, 1.0f, 0f) - cam.transform.forward * 10f;
                var sheet = new Texture2D(F * W, weapons.Length * H, TextureFormat.RGB24, false);
                var lines = new List<string> { $"{F} {weapons.Length} {W} {H}" };
                for (int wi = 0; wi < weapons.Length; wi++)
                {
                    var holder = new GameObject("fig"); holder.transform.rotation = Quaternion.Euler(0, 180f - 35f, 0);
                    var body = HeroBody.Create(holder.transform, look, 0, false);
                    body.ApplyGear(HeroBody.Look.Armour, "armour_C", 1); body.ApplyGear(HeroBody.Look.Gloves, "gloves_C", 1); body.ApplyGear(HeroBody.Look.Boots, "boots_C", 1);
                    body.ApplyWeapon(weapons[wi], 1);
                    var a = body.animator;
                    var hips = a.GetBoneTransform(HumanBodyBones.Hips); var neck = a.GetBoneTransform(HumanBodyBones.Neck); var head = a.GetBoneTransform(HumanBodyBones.Head);
                    var mfs = body.rightHand.GetComponentsInChildren<MeshFilter>(true);
                    float low = 9f, lowT = 0f, inside = 0f, insideT = 0f, leg = 0f, legT = 0f;
                    var gr = PlayableGraph.Create("sw"); gr.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var o = AnimationPlayableOutput.Create(gr, "o", a); var pl = AnimationClipPlayable.Create(gr, clip); o.SetSourcePlayable(pl);
                    const int Probe = 48;
                    for (int k = 0; k <= Probe; k++)
                    {
                        float t = clip.length * k / Probe;
                        pl.SetTime(t); gr.Evaluate(0);
                        var hg = a.GetComponent<HandGrip>(); if (hg) hg.ApplyNow();
                        Measure(mfs, hips, neck, head, a, out float lo, out float ins, out float lg);
                        if (lg > leg) { leg = lg; legT = t; }
                        if (lo < low) { low = lo; lowT = t; }
                        if (ins > inside) { inside = ins; insideT = t; }
                    }
                    for (int f = 0; f < F; f++)
                    {
                        float t = clip.length * (f + 0.5f) / F;
                        pl.SetTime(t); gr.Evaluate(0);
                        var hg = a.GetComponent<HandGrip>(); if (hg) hg.ApplyNow();
                        var proxyRoot = new GameObject("proxies");
                        var baked = new List<SkinnedMeshRenderer>();
                        foreach (var smr in holder.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (smr.enabled) baked.Add(smr);
                        Bake(holder, proxyRoot.transform);
                        if (wi == 0 && f == 0) { cam.Render(); cam.Render(); }
                        cam.Render();
                        var prev = RenderTexture.active; RenderTexture.active = rt;
                        var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                        RenderTexture.active = prev;
                        sheet.SetPixels(f * W, (weapons.Length - 1 - wi) * H, W, H, tex.GetPixels());
                        Object.DestroyImmediate(tex); Object.DestroyImmediate(proxyRoot);
                        foreach (var smr in baked) smr.enabled = true;
                        lines.Add($"{wi * F + f}\t{(f == 0 ? weapons[wi] + " " : "")}{t:0.00}s");
                    }
                    gr.Destroy();
                    Object.DestroyImmediate(holder);
                    report.Add($"{key}\t{weapons[wi]}\t{low:0.00}\t{lowT:0.00}s / {clip.length:0.00}s\t{inside:P0}\t{insideT:0.00}s\t{leg:P0}\t{legT:0.00}s{(low < -0.02f ? "\tBELOW GROUND" : "")}{(inside > 0.05f ? "\tIN BODY" : "")}{(leg > 0.05f ? "\tIN LEGS" : "")}");
                }
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(Out, "swing_" + key + ".png"), sheet.EncodeToPNG());
                File.WriteAllLines(Path.Combine(Out, "swing_" + key + ".txt"), lines);
            }
            File.WriteAllLines(Path.Combine(Out, "swing_check.txt"), report);
            Debug.Log("[GMGearSurvey] swings\n" + string.Join("\n", report));
        }

        static float SegDist(Vector3 p, Vector3 a, Vector3 b) { var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude)); return (p - (a + ab * t)).magnitude; }

        /// legs: thigh (r 0.09) and shin (r 0.07) capsules of both legs, from the animator.
        static void Measure(MeshFilter[] mfs, Transform hips, Transform neck, Transform head, Animator legs, out float lowest, out float insideShare, out float legShare)
        {
            lowest = 9f; int n = 0, inside = 0, inLeg = 0;
            var segs = new List<(Vector3 a, Vector3 b, float r)>();
            if (legs)
                foreach (var (u, l, f) in new[] { (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot), (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot) })
                {
                    var U = legs.GetBoneTransform(u); var Lw = legs.GetBoneTransform(l); var Ft = legs.GetBoneTransform(f);
                    if (U && Lw && Ft) { segs.Add((U.position, Lw.position, 0.09f)); segs.Add((Lw.position, Ft.position, 0.07f)); }
                }
            Vector3 a = hips.position + Vector3.up * 0.05f, b = neck.position;
            foreach (var mf in mfs)
            {
                if (!mf.sharedMesh) continue;
                var m = mf.transform.localToWorldMatrix; var v = mf.sharedMesh.vertices;
                for (int i = 0; i < v.Length; i++)
                {
                    var p = m.MultiplyPoint3x4(v[i]);
                    if (p.y < lowest) lowest = p.y;
                    n++;
                    var ab = b - a; float tt = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                    if ((p - (a + ab * tt)).magnitude < 0.15f || (head && (p - (head.position + Vector3.up * 0.08f)).magnitude < 0.12f)) inside++;
                    foreach (var sg in segs) if (SegDist(p, sg.a, sg.b) < sg.r) { inLeg++; break; }
                }
            }
            insideShare = n > 0 ? (float)inside / n : 0f;
            legShare = n > 0 ? (float)inLeg / n : 0f;
        }


        // ------------------------------------------------------------------ round 19: owned movesets per weapon type

        const string KM_ = "Assets/Kevin Iglesias/Human Animations/Animations/Male/";
        const string SW_ = "Assets/Synty/AnimationSwordCombat/Animations/Sidekick/";
        static string Out2 => Path.GetFullPath("docs/shots/round19/weapon_types");

        static string SA(string name) => SW_ + "Attack/" + name.Substring(0, name.Length - 1) + "/A_MOD_SWD_Attack_" + name + "_Neut.fbx";   // "LightCombo01A"
        static string SA1(string name) => SW_ + "Attack/" + name + "/A_MOD_SWD_Attack_" + name + "_Neut.fbx";                            // "HeavyFlourish01"
        static string K(string sub) => KM_ + sub + ".fbx";

        class TypeSet
        {
            public string file, label, lookWeapon, prefab, shield; public bool hafted;
            public (string name, string path)[] clips;
        }

        static TypeSet[] TypeSets => new[]
        {
            new TypeSet { file = "sword_1h", label = "One-handed sword (Synty Sword Combat, Sidekick rig)", lookWeapon = "sword_B", clips = new[] {
                ("Synty Idle_Base", SW_ + "Idle/Base/A_MOD_SWD_Idle_Base_Neut.fbx"), ("Synty LightCombo01A", SA("LightCombo01A")), ("Synty LightCombo01B", SA("LightCombo01B")), ("Synty LightCombo01C", SA("LightCombo01C")),
                ("Synty HeavyCombo01A", SA("HeavyCombo01A")), ("Synty HeavyCombo01B", SA("HeavyCombo01B")), ("Synty HeavyCombo01C", SA("HeavyCombo01C")), ("Synty HeavyFlourish01", SA1("HeavyFlourish01")), ("Synty LightLeaping01", SA1("LightLeaping01")) } },
            new TypeSet { file = "sword_2h", label = "Two-handed sword (Kevin Melee 2H)", prefab = "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Sword_01.prefab", clips = new[] {
                ("Kevin CombatIdle2H01", K("Combat/2H/HumanM@CombatIdle2H01")), ("Kevin Attack2H01", K("Combat/2H/HumanM@Attack2H01")), ("Kevin Attack2H02", K("Combat/2H/HumanM@Attack2H02")),
                ("Kevin Attack2H03", K("Combat/2H/HumanM@Attack2H03")), ("Kevin Attack2H04", K("Combat/2H/HumanM@Attack2H04")) } },
            new TypeSet { file = "axe_1h", label = "One-handed axe (Kevin Melee 1H)", lookWeapon = "axe_B", clips = new[] {
                ("Kevin CombatIdle1H01", K("Combat/1H/HumanM@CombatIdle1H01")), ("Kevin Attack1H01_R", K("Combat/1H/HumanM@Attack1H01_R")), ("Kevin Attack1H02_R", K("Combat/1H/HumanM@Attack1H02_R")),
                ("Kevin Attack1H03_R", K("Combat/1H/HumanM@Attack1H03_R")), ("Kevin Attack1H04_R", K("Combat/1H/HumanM@Attack1H04_R")), ("Kevin Attack1H05_R", K("Combat/1H/HumanM@Attack1H05_R")) } },
            new TypeSet { file = "axe_2h", label = "Two-handed axe (Kevin Melee 2H + tree chopping)", prefab = "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Axe_01.prefab", hafted = true, clips = new[] {
                ("Kevin Attack2H01", K("Combat/2H/HumanM@Attack2H01")), ("Kevin Attack2H02", K("Combat/2H/HumanM@Attack2H02")), ("Kevin Attack2H03", K("Combat/2H/HumanM@Attack2H03")),
                ("Kevin Attack2H04", K("Combat/2H/HumanM@Attack2H04")), ("Kevin TreeChopping01 Loop (work)", K("Work/Chopping/HumanM@TreeChopping01 - Loop")) } },
            new TypeSet { file = "mace_1h", label = "One-handed mace (Synty heavy combo + Kevin 1H)", lookWeapon = "mace_B", clips = new[] {
                ("Synty HeavyCombo01A", SA("HeavyCombo01A")), ("Synty HeavyCombo01B", SA("HeavyCombo01B")), ("Synty HeavyCombo01C", SA("HeavyCombo01C")),
                ("Kevin Attack1H03_R", K("Combat/1H/HumanM@Attack1H03_R")), ("Kevin Attack1H05_R", K("Combat/1H/HumanM@Attack1H05_R")) } },
            new TypeSet { file = "hammer_2h", label = "Two-handed warhammer (Kevin Melee 2H + hammering)", prefab = "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Hammer_01.prefab", hafted = true, clips = new[] {
                ("Kevin Attack2H01", K("Combat/2H/HumanM@Attack2H01")), ("Kevin Attack2H02", K("Combat/2H/HumanM@Attack2H02")), ("Kevin Attack2H03", K("Combat/2H/HumanM@Attack2H03")),
                ("Kevin Attack2H04", K("Combat/2H/HumanM@Attack2H04")), ("Kevin HammeringGround01_R Loop (work)", K("Work/Hammering/HumanM@HammeringGround01_R - Loop")) } },
            new TypeSet { file = "polearm", label = "Spear / polearm (Kevin Melee Polearm)", prefab = "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Halberd_01.prefab", hafted = true, clips = new[] {
                ("Kevin CombatIdlePolearm01", K("Combat/Polearm/HumanM@CombatIdlePolearm01")), ("Kevin AttackPolearm01", K("Combat/Polearm/HumanM@AttackPolearm01")), ("Kevin AttackPolearm02", K("Combat/Polearm/HumanM@AttackPolearm02")),
                ("Kevin AttackPolearm03", K("Combat/Polearm/HumanM@AttackPolearm03")), ("Kevin AttackPolearm04", K("Combat/Polearm/HumanM@AttackPolearm04")) } },
            new TypeSet { file = "sword_shield", label = "Sword and shield (Kevin Shield + 1H, Synty block)", lookWeapon = "sword_B", shield = "Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Shield_02.prefab", clips = new[] {
                ("Kevin AttackShield01", K("Combat/Shield/HumanM@AttackShield01")), ("Kevin AttackShield02", K("Combat/Shield/HumanM@AttackShield02")), ("Kevin BlockShield01 Loop", K("Combat/Shield/HumanM@BlockShield01 - Loop")),
                ("Kevin Attack1H02_R", K("Combat/1H/HumanM@Attack1H02_R")), ("Synty Block_Loop", SW_ + "Block/A_MOD_SWD_Block_Loop_Neut.fbx") } },
        };

        /// docs/shots/round19/weapon_types/<type>.png: rows = clips, columns = 8 frames, the hero (armour C, Tempered) holding
        /// the type's weapon; clip_probe.csv: every owned melee clip (length, loop, root motion, hand gap and hips travel
        /// measured on the hero rig).
        public static void WeaponTypes()
        {
            Directory.CreateDirectory(Out2);
            ClipProbe();
            foreach (var ts in TypeSets) TypeSheet(ts);
            Debug.Log("[GMGearSurvey] weapon types -> " + Out2);
        }

        static HeroBody TypeHero(Transform holder, TypeSet ts)
        {
            var body = HeroBody.Create(holder, new HeroLook { hair = 3, beard = 2 }, 0, false);
            body.ApplyGear(HeroBody.Look.Armour, "armour_C", 1); body.ApplyGear(HeroBody.Look.Gloves, "gloves_C", 1); body.ApplyGear(HeroBody.Look.Boots, "boots_C", 1);
            if (ts.lookWeapon != null) body.ApplyWeapon(ts.lookWeapon, 1);
            else if (ts.prefab != null)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(ts.prefab);
                if (src)
                {
                    Vector3 pos; Quaternion rot;
                    if (ts.hafted) GMGearLooksBuild.SeatHafted(body.animator, src, out pos, out rot, out _);
                    else GMCoreBuild.SeatSword(body.animator, src, out pos, out rot, out _);
                    var w = Weapon(src, body.rightHand); w.transform.localPosition = pos; w.transform.localRotation = rot;
                }
            }
            return body;
        }

        static void TypeSheet(TypeSet ts)
        {
            const int F = 8, W = 210, H = 270;
            var cam = Stage(W, H, out var rt);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 3f;
            var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.24f, 0.2f, 0.17f)); ground.GetComponent<Renderer>().sharedMaterial = gm;
            cam.orthographic = true; cam.orthographicSize = 1.35f;
            cam.transform.rotation = Quaternion.Euler(12f, 0f, 0f);
            cam.transform.position = new Vector3(0f, 1.0f, 0f) - cam.transform.forward * 10f;
            int rows = ts.clips.Length;
            var sheet = new Texture2D(F * W, rows * H, TextureFormat.RGB24, false);
            var lines = new List<string> { $"{F} {rows} {W} {H}" };
            for (int ri = 0; ri < rows; ri++)
            {
                var (name, path) = ts.clips[ri];
                var clip = FullClip(path);
                var holder = new GameObject("fig"); holder.transform.rotation = Quaternion.Euler(0, 180f - 35f, 0);
                var body = TypeHero(holder.transform, ts);
                var a = body.animator;
                if (!clip) { lines.Add($"{ri * F}\t{name} MISSING {path}"); Object.DestroyImmediate(holder); continue; }
                var gr = PlayableGraph.Create("wt"); gr.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var o = AnimationPlayableOutput.Create(gr, "o", a); var pl = AnimationClipPlayable.Create(gr, clip); pl.SetApplyFootIK(true); o.SetSourcePlayable(pl);
                if (ts.shield != null) { pl.SetTime(0); gr.Evaluate(0); Shield(body, holder.transform, ts.shield); }
                for (int f = 0; f < F; f++)
                {
                    float t = clip.length * (f + 0.5f) / F;
                    pl.SetTime(t); gr.Evaluate(0);
                    var hg = a.GetComponent<HandGrip>(); if (hg) hg.ApplyNow();
                    var proxyRoot = new GameObject("proxies");
                    var baked = new List<SkinnedMeshRenderer>();
                    foreach (var smr in holder.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (smr.enabled) baked.Add(smr);
                    Bake(holder, proxyRoot.transform);
                    if (ri == 0 && f == 0) { cam.Render(); cam.Render(); }
                    cam.Render();
                    var prev = RenderTexture.active; RenderTexture.active = rt;
                    var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                    RenderTexture.active = prev;
                    sheet.SetPixels(f * W, (rows - 1 - ri) * H, W, H, tex.GetPixels());
                    Object.DestroyImmediate(tex); Object.DestroyImmediate(proxyRoot);
                    foreach (var smr in baked) smr.enabled = true;
                    lines.Add($"{ri * F + f}\t{(f == 0 ? name + " " : "")}{t:0.00}s");
                }
                gr.Destroy();
                Object.DestroyImmediate(holder);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Out2, ts.file + ".png"), sheet.EncodeToPNG());
            File.WriteAllLines(Path.Combine(Out2, ts.file + ".txt"), lines);
        }

        /// Every owned melee clip measured on the hero rig: length, loop, the importer's rig type, root motion (the clip's
        /// average speed and the hips' travel when played in place), the gap between the hands (two-handed grips need
        /// ~0.10-0.30 m), the lowest head height (slams, crouches) and the right hand's peak speed and its time (the hit).
        static void ClipProbe()
        {
            var paths = new List<string>();
            foreach (var d in new[] { "Combat/1H", "Combat/2H", "Combat/Polearm", "Combat/Shield", "Combat/Unarmed" })
                paths.AddRange(Directory.GetFiles(KM_ + d, "*.fbx").Select(x => x.Replace('\\', '/')));
            paths.AddRange(new[] { K("Combat/HumanM@CombatIdle01"), K("Combat/HumanM@Dodge01"), K("Movement/HumanM@Roll01"), K("Movement/HumanM@Roll01 [RM]"),
                K("Work/Chopping/HumanM@TreeChopping01 - Loop"), K("Work/Chopping/HumanM@TreeChopping02 - Loop"), K("Work/Hammering/HumanM@HammeringGround01_R - Loop"),
                K("Movement/Run/HumanM@Run01_Forward"), K("Movement/Walk/HumanM@Walk01_Forward") });
            foreach (var d in new[] { "Attack", "Idle", "Dodge", "Block" })
                paths.AddRange(Directory.GetFiles(SW_ + d, "*.fbx", SearchOption.AllDirectories).Select(x => x.Replace('\\', '/')).Where(x => !x.Contains("_RM")));
            var sb = new System.Text.StringBuilder("source,clip,length_s,loop,rig,avg_speed_mps,hips_travel_m,hand_gap_min_m,hand_gap_mean_m,hand_gap_max_m,head_min_m,rhand_peak_mps,rhand_peak_t\n");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var holder = new GameObject("probe");
            var body = HeroBody.Create(holder.transform, new HeroLook(), 0, false);
            var a = body.animator;
            Transform hips = a.GetBoneTransform(HumanBodyBones.Hips), lh = a.GetBoneTransform(HumanBodyBones.LeftHand), rh = a.GetBoneTransform(HumanBodyBones.RightHand), head = a.GetBoneTransform(HumanBodyBones.Head);
            foreach (var path in paths.Distinct())
            {
                var clip = FullClip(path);
                if (!clip) { sb.AppendLine($"{Src(path)},{Path.GetFileNameWithoutExtension(path)},MISSING"); continue; }
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                var gr = PlayableGraph.Create("pr"); gr.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var o = AnimationPlayableOutput.Create(gr, "o", a); var pl = AnimationClipPlayable.Create(gr, clip); o.SetSourcePlayable(pl);
                const int N = 40;
                float gmin = 9f, gmax = 0f, gsum = 0f, hmin = 9f, peak = 0f, peakT = 0f;
                Vector3 h0 = Vector3.zero, h1 = Vector3.zero, prevR = Vector3.zero;
                for (int i = 0; i <= N; i++)
                {
                    float t = clip.length * i / N;
                    pl.SetTime(t); gr.Evaluate(0);
                    float g = (lh.position - rh.position).magnitude; gmin = Mathf.Min(gmin, g); gmax = Mathf.Max(gmax, g); gsum += g;
                    hmin = Mathf.Min(hmin, head.position.y);
                    if (i == 0) h0 = hips.position; if (i == N) h1 = hips.position;
                    if (i > 0) { float sp = (rh.position - prevR).magnitude / (clip.length / N); if (sp > peak) { peak = sp; peakT = t; } }
                    prevR = rh.position;
                }
                gr.Destroy();
                var trav = h1 - h0; trav.y = 0;
                sb.AppendLine($"{Src(path)},{clip.name},{clip.length:0.00},{(clip.isLooping ? 1 : 0)},{(imp ? imp.animationType.ToString() : "?")},{clip.averageSpeed.magnitude:0.00},{trav.magnitude:0.00},{gmin:0.00},{gsum / (N + 1):0.00},{gmax:0.00},{hmin:0.00},{peak:0.0},{peakT:0.00}");
            }
            Object.DestroyImmediate(holder);
            File.WriteAllText(Path.Combine(Out2, "clip_probe.csv"), sb.ToString());
        }

        /// The whole take of an FBX: Synty's Sword Combat files hold the full take plus WindUp / Hit / FollowThrough
        /// sub-clips, and GMCoreBuild.FbxClip returns whichever comes first (often a 0.13-0.33 s fragment).
        static AnimationClip FullClip(string path)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToList();
            return all.FirstOrDefault(c => c.name == Path.GetFileNameWithoutExtension(path)) ?? all.OrderByDescending(c => c.length).FirstOrDefault();
        }

        static string Src(string path) => path.Contains("Kevin") ? "Kevin" : path.Contains("Synty") ? "Synty" : "?";

        // ------------------------------------------------------------------ rendering

        static Camera Stage(int w, int h, out RenderTexture rt)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Sun(new Vector3(35, 25, 0), 1.45f, new Color(1f, 0.9f, 0.8f), LightShadows.Soft);
            Sun(new Vector3(10, -50, 0), 0.45f, new Color(0.65f, 0.72f, 0.9f), LightShadows.None);
            Sun(new Vector3(25, 200, 0), 0.9f, new Color(0.7f, 0.8f, 1f), LightShadows.None);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.42f, 0.40f, 0.44f);
            var cam = new GameObject("cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.16f, 0.13f, 0.15f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 40f;
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            return cam;
        }

        static void Sun(Vector3 euler, float intensity, Color c, LightShadows sh)
        {
            var l = new GameObject("sun").AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = intensity; l.color = c; l.shadows = sh;
            l.transform.rotation = Quaternion.Euler(euler);
        }

        static void Sheet(string file, List<Cell> cells, int cols, int w, int h, float cy, float half, float yaw, string clip = "h_idle_plain", float time = 0.4f)
        {
            if (cells.Count == 0) return;
            cols = Mathf.Min(cols, cells.Count);
            var cam = Stage(w, h, out var rt);
            cam.orthographic = true; cam.orthographicSize = half;
            cam.transform.position = new Vector3(0, cy, -10); cam.transform.rotation = Quaternion.identity;
            int rows = (cells.Count + cols - 1) / cols;
            var sheet = new Texture2D(cols * w, rows * h, TextureFormat.RGB24, false);
            var bg = new Color[cols * w * rows * h]; for (int i = 0; i < bg.Length; i++) bg[i] = new Color(0.08f, 0.07f, 0.08f);
            sheet.SetPixels(bg);
            var lines = new List<string> { $"{cols} {rows} {w} {h}" };
            for (int i = 0; i < cells.Count; i++)
            {
                var c = cells[i];
                var holder = new GameObject("fig"); holder.transform.rotation = Quaternion.Euler(0, 180f + yaw, 0);
                string info;
                try { info = Build(holder.transform, c, clip, time); }
                catch (System.Exception e) { info = "ERROR " + e.Message; Debug.LogException(e); }
                var proxyRoot = new GameObject("proxies");
                Bake(holder, proxyRoot.transform);
                if (i == 0) { cam.Render(); cam.Render(); }   // the first render after a new scene can show unready materials
                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var f = new Texture2D(w, h, TextureFormat.RGB24, false); f.ReadPixels(new Rect(0, 0, w, h), 0, 0); f.Apply();
                RenderTexture.active = prev;
                int col = i % cols, row = i / cols;
                sheet.SetPixels(col * w, (rows - 1 - row) * h, w, h, f.GetPixels());
                Object.DestroyImmediate(f); Object.DestroyImmediate(holder); Object.DestroyImmediate(proxyRoot);
                lines.Add($"{i}\t{c.label}\t{info}");
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Out, file + ".png"), sheet.EncodeToPNG());
            if (missing.Count > 0) { lines.Add("MISSING: " + string.Join("; ", missing.Distinct())); missing.Clear(); }
            File.WriteAllLines(Path.Combine(Out, file + ".txt"), lines);
            Debug.Log($"[GMGearSurvey] {file}: {cells.Count} cells");
        }

        static readonly FieldInfo BaseF = typeof(HeroBody).GetField("baseParts", BindingFlags.NonPublic | BindingFlags.Instance);

        static string Build(Transform holder, Cell c, string clip, float time)
        {
            var body = HeroBody.Create(holder, c.look ?? new HeroLook(), 0, c.sword);
            var slots = new[] { HeroBody.Slot.Helm, HeroBody.Slot.Chest, HeroBody.Slot.Arms, HeroBody.Slot.Legs };
            for (int k = 0; k < c.groups.Count && k < 4; k++)
            {
                var g = new Library.Gear { id = "sv" + k, name = c.label, slot = slots[k], colorMap = c.groups[k].map?.Invoke() };
                foreach (var p in c.groups[k].paths) { var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (fbx) g.parts.Add(fbx); else missing.Add(p); }
                if (g.parts.Count > 0 && g.colorMap) body.Equip(g);
                else Debug.LogWarning($"[GMGearSurvey] {c.label}: group {k} parts {g.parts.Count}/{c.groups[k].paths.Count}, map {(g.colorMap ? g.colorMap.name : "NULL")}");
            }
            if (c.groups.Count > 0) Hide(body, c.hideBeard);
            foreach (var g in c.gear) if (!body.ApplyGear(g.slot, g.fam, g.rarity, g.dom)) missing.Add("look " + g.fam);
            if (c.weaponLook != null && !body.ApplyWeapon(c.weaponLook, c.weaponRarity, c.weaponDomain)) missing.Add("weapon look " + c.weaponLook);
            string winfo = "";
            if (c.weapon != null)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(c.weapon);
                if (src)
                {
                    Vector3 pos; Quaternion rot;
                    if (c.hafted) GMGearLooksBuild.SeatHafted(body.animator, src, out pos, out rot, out winfo);
                    else GMCoreBuild.SeatSword(body.animator, src, out pos, out rot, out winfo);
                    var w = Weapon(src, body.rightHand);
                    w.transform.localPosition = pos; w.transform.localRotation = rot;
                }
                else missing.Add(c.weapon);
            }
            var an = Library.AnimClip(clip) ?? Library.AnimClip("h_idle");
            if (an)
            {
                var gr = PlayableGraph.Create("sv"); gr.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var o = AnimationPlayableOutput.Create(gr, "o", body.animator); var p = AnimationClipPlayable.Create(gr, an); o.SetSourcePlayable(p);
                p.SetTime(time); gr.Evaluate(0); gr.Destroy();
            }
            var hg = body.animator.GetComponent<HandGrip>(); if (hg) hg.ApplyNow();
            if (c.shield != null) Shield(body, holder, c.shield);
            if (c.trim != null) Trim(body, c.trim);
            body.SetLayer(0);
            var smrs = body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.enabled).ToList();
            return $"renderers {smrs.Count}, verts {smrs.Where(r => r.sharedMesh).Sum(r => r.sharedMesh.vertexCount)}, gear parts {body.equipped.Values.Sum(g => g.parts.Count)}{(winfo != "" ? ", weapon " + winfo : "")}";
        }

        /// Hide the base part of every code a gear part brings (and hair under a helm, beard under a face piece), so a
        /// piece without hands or feet keeps the hero's own (HeroBody's fixed per-slot list would hide them).
        static void Hide(HeroBody body, bool hideBeard = false)
        {
            var bp = (Dictionary<string, SkinnedMeshRenderer>)BaseF.GetValue(body);
            var codes = new HashSet<string>(body.equipped.Values.SelectMany(g => g.parts).Where(p => p).Select(p => HeroBody.Code(p.name)));
            foreach (var kv in bp)
                if (kv.Value) kv.Value.enabled = !(codes.Contains(kv.Key) || (kv.Key == "HAIR" && codes.Contains("AHED")) || (kv.Key == "FCHR" && (codes.Contains("AFAC") || (hideBeard && codes.Contains("AHED")))));
        }

        static GameObject Weapon(GameObject src, Transform parent)
        {
            var go = (GameObject)Object.Instantiate(src, parent);
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (!m || (m.shader.isSupported && m.shader.name != "Standard" && !m.shader.name.StartsWith("Hidden/"))) continue;
                    var n = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = m.name + "_urp" };
                    n.SetTexture("_BaseMap", GMCoreBuild.SourceTexture(m)); n.SetFloat("_Smoothness", 0.3f);
                    mats[i] = n;
                }
                r.sharedMaterials = mats;
            }
            return go;
        }

        /// A shield on the left forearm (after the pose): its thinnest axis points out from the body, its long axis up.
        static void Shield(HeroBody body, Transform holder, string path)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!src) { missing.Add(path); return; }
            var la = body.animator.GetBoneTransform(HumanBodyBones.LeftLowerArm); var lh = body.leftHand;
            var w = Weapon(src, la);
            w.transform.localScale = Vector3.one;
            var mf = w.GetComponentInChildren<MeshFilter>(true); if (!mf || !mf.sharedMesh) return;
            var b = mf.sharedMesh.bounds; var s = b.size;
            Vector3 outward = -holder.right, up = Vector3.up;
            Quaternion rot;
            float thin;
            if (s.z <= s.x && s.z <= s.y) { rot = Quaternion.LookRotation(outward, up); thin = s.z; }
            else if (s.x <= s.y) { rot = Quaternion.LookRotation(Vector3.Cross(outward, up), up); thin = s.x; }
            else { rot = Quaternion.LookRotation(up, outward); thin = s.y; }
            w.transform.rotation = rot;
            var centre = Vector3.Lerp(la.position, lh.position, 0.45f) + outward * (thin * 0.5f + 0.06f);
            w.transform.position = centre - (mf.transform.TransformPoint(b.center) - w.transform.position);
        }

        /// The VFX lane's edge trim (Gravemarch/FX/Trim) appended as an extra material on every gear part and the weapon.
        static void Trim(HeroBody body, string rank)
        {
            var trim = Gravemarch.FX.GMFxDrive.TrimMaterial(rank);
            if (!trim) { missing.Add("trim " + rank); return; }
            // the weapon keeps the VFX lane's trim; armour gets a softer, tighter copy (the full trim on whole plates
            // turns the hero into a red silhouette: first tier render, round 19)
            var soft = new Material(trim) { name = trim.name + "_armour" };
            soft.SetFloat("_Intensity", 0.3f); soft.SetFloat("_Power", 6f); soft.SetFloat("_Pulse", 0.2f);
            void Add(Renderer r, Material t) { var mats = r.sharedMaterials; var arr = new Material[mats.Length + 1]; mats.CopyTo(arr, 0); arr[mats.Length] = t; r.sharedMaterials = arr; }
            foreach (var r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.enabled && r.sharedMaterial && r.sharedMaterial.name.StartsWith("gear_")) Add(r, soft);
            foreach (var r in body.rightHand.GetComponentsInChildren<MeshRenderer>(true)) Add(r, trim);
        }

        static void Bake(GameObject root, Transform into)
        {
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr.enabled || !smr.sharedMesh) continue;
                var go = new GameObject("baked_" + smr.name); go.transform.SetParent(into, false);
                var mesh = new Mesh(); smr.BakeMesh(mesh, true);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                go.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
                smr.enabled = false;
            }
        }
    }
}
