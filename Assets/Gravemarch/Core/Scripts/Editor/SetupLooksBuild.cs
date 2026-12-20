// Owner: stream B (Deeds + Setups, round B3, 18 Dec). The 8 setup looks (4 Knight, 4 Sorcerer; the Bone-Reader in two
// versions for the owner to pick) from owned Sidekick parts (Fantasy Knights, Sorcerers, Skeletons), the parts list per
// look from docs/briefs/setup_looks_survey_2026-12-18.md with the 18 Dec fixes (Sorcerer Hex: ash-grey robe, violet
// cape, gold; Sorcerer Bone: bone wings or the Dungeon Realms bone shoulder instead of the skeleton on the back; Bone:
// dark brown and iron trim so ivory is not on ivory).
// Colour: one recoloured copy of a shipped 32 x 32 Sidekick colour map per pack per look (GearLooks.Recolour, the
// GearLooks metal / leather / cloth / gilt sorting), written as PNGs under Core/Generated/SetupLooks and put on each part
// through KnightLooks.Part.colourMapOverride. The Synty materials and shader are never changed.
// Editor methods (Tools/RunUnity.ps1 -Method ...):
//   Gravemarch.CoreEditor.SetupLooksBuild.BuildMaps   writes every map (also done on its own before a build and Play)
//   Gravemarch.CoreEditor.SetupLooksBuild.Audit       parts, slots, maps, materials (no pink); Logs/setup_looks/audit.txt
//   Gravemarch.CoreEditor.SetupLooksBuild.Render      front, back, mid-swing and hand close-ups; Logs/setup_looks/*.png
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Gravemarch.CoreEditor
{
    public sealed class SetupLooksBuild : IProcessSceneWithReport, IPreprocessBuildWithReport
    {
        const string Outfits = "Assets/Synty/SidekickCharacters/Resources/Meshes/Outfits/";
        const string Characters = "Assets/Synty/SidekickCharacters/Characters/";
        const string GeneratedFolder = "Assets/Gravemarch/Core/Generated";
        const string MapFolder = GeneratedFolder + "/SetupLooks";
        const string BoneShoulderPrefab = "Assets/Synty/PolygonDungeonRealms/Prefabs/Characters/Attachments/SM_Chr_Attach_Bone_Shoulder_01.prefab";

        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        static string Full(string assetPath) => Path.Combine(ProjectRoot, assetPath);

        // ---------------------------------------------------------------- the looks

        readonly struct Pal
        {
            public readonly Color metal, leather, cloth, gilt;
            public readonly float floor;
            public Pal(Color metal, Color leather, Color cloth, Color gilt, float floor = 0f)
            {
                this.metal = metal; this.leather = leather; this.cloth = cloth; this.gilt = gilt; this.floor = floor;
            }
        }

        static Color C(float r, float g, float b) => new(r, g, b);

        sealed class LookDef
        {
            public string setup, variant = "", name, finish;
            public bool sorcerer, closedHelm;
            /// "K05 22AHED", "B06 22AHED", "S04:alt 24ABAC": pack letter (K Knights, S Sorcerers, B Skeletons), part
            /// number, ":alt" = the look's accent palette, then the slots.
            public string[] groups;
            public Pal main;
            public Pal? bone, alt;
            public string prop;
            public Vector3 propLift, propEuler;
            public float propScale = 1f;
            public float backScale = 1f, backFold;

            public string Id => string.IsNullOrEmpty(variant) ? setup : setup + "_" + variant;
            public Pal Palette(char pack, bool accent) => accent && alt.HasValue ? alt.Value : pack == 'B' && bone.HasValue ? bone.Value : main;
        }

        readonly struct Group
        {
            public readonly char pack;
            public readonly string number;
            public readonly bool alt;
            public readonly string[] slots;
            public Group(char pack, string number, bool alt, string[] slots)
            {
                this.pack = pack; this.number = number; this.alt = alt; this.slots = slots;
            }
        }

        static readonly LookDef[] Looks =
        {
            // ---- Knight
            new()
            {
                setup = Setups.Rimebound, name = "Rimebound armour", finish = "Frost-white steel, pale ice-blue cloth and white fur",
                closedHelm = true,
                groups = new[]
                {
                    "K05 22AHED", "K06 10TORS 29ASHL 30ASHR",
                    "K01 11AUPL 12AUPR 13ALWL 14ALWR 15HNDL 16HNDR 17HIPS 20FOTL 21FOTR 31AEBL 32AEBR 33AKNL 34AKNR",
                    "K04 18LEGL 19LEGR", "K02 24ABAC",
                },
                main = new Pal(C(.62f, .70f, .80f), C(.20f, .27f, .36f), C(.42f, .62f, .80f), C(.80f, .88f, .96f)),
            },
            new()
            {
                setup = Setups.Headsman, name = "Headsman armour", finish = "Blackened steel, violet cloth and antique gold",
                // Lead (18 Dec): the B06 bat-winged helm carries a long dynamic ponytail. The B02 closed black helm is
                // one rigid piece (no hair, no loose bones), low enough to stay clear of the swing, and closed (no beard).
                closedHelm = true,
                groups = new[]
                {
                    "B02 22AHED", "B02 29ASHL 30ASHR 33AKNL 34AKNR", "K04 10TORS",
                    "K03 11AUPL 12AUPR 13ALWL 14ALWR 15HNDL 16HNDR 17HIPS 18LEGL 19LEGR 20FOTL 21FOTR", "B01 24ABAC",
                },
                main = new Pal(C(.17f, .17f, .20f), C(.13f, .10f, .09f), C(.28f, .14f, .36f), C(.50f, .38f, .20f)),
            },
            new()
            {
                setup = Setups.RedMarshal, name = "Red Marshal armour", finish = "Black iron, wine cloth and brass studs",
                closedHelm = true,
                groups = new[]
                {
                    "K03 22AHED 29ASHL 30ASHR 18LEGL 19LEGR 20FOTL 21FOTR", "K05 10TORS",
                    "K02 11AUPL 12AUPR 13ALWL 14ALWR 15HNDL 16HNDR 17HIPS", "K04 25AHPF 27AHPL 28AHPR", "K11 24ABAC",
                },
                main = new Pal(C(.22f, .21f, .21f), C(.15f, .09f, .07f), C(.46f, .07f, .10f), C(.52f, .40f, .22f)),
            },
            new()
            {
                setup = Setups.Gravebreaker, name = "Gravebreaker armour", finish = "Bone plate, iron trim and dark brown leather",
                groups = new[]
                {
                    "B07 22AHED", "B05 29ASHL 30ASHR 33AKNL 34AKNR", "K06 10TORS",
                    "K01 11AUPL 12AUPR 13ALWL 14ALWR 15HNDL 16HNDR 17HIPS 20FOTL 21FOTR", "K02 18LEGL 19LEGR", "B04 24ABAC",
                },
                // Lead (18 Dec): it read dark brown in Unity. Knight plate (metal) in aged ivory; tunic, straps and trims
                // dark brown and iron, so ivory never sits on ivory; the knight plate shapes keep it apart from skeleton foes.
                // Wings: smaller and folded back (see HeroBody.FoldBack) so they stay behind the shoulders in the finisher.
                main = new Pal(C(.70f, .64f, .52f), C(.22f, .15f, .09f), C(.26f, .17f, .11f), C(.30f, .28f, .27f)),
                // Skeleton helm, pauldrons, knee guards and wings: bone all over (their cells are near-black as shipped,
                // so lifted), two tones of aged ivory, iron only on the metal trim.
                bone = new Pal(C(.86f, .80f, .65f), C(.80f, .73f, .58f), C(.72f, .64f, .49f), C(.30f, .28f, .27f), .8f),
                backScale = .72f, backFold = 35f,
            },
            // ---- Sorcerer
            new()
            {
                setup = Setups.WinterSworn, sorcerer = true, name = "Winter-Sworn robes", finish = "White robes, ice-blue trim and white fur",
                groups = new[]
                {
                    "S08 22AHED", "S02 10TORS 11AUPL 12AUPR 13ALWL 14ALWR 17HIPS 18LEGL 19LEGR", "S06 15HNDL 16HNDR",
                    "S03 20FOTL 21FOTR", "K02 24ABAC",
                },
                main = new Pal(C(.66f, .74f, .84f), C(.22f, .29f, .38f), C(.86f, .89f, .92f), C(.45f, .66f, .84f)),
            },
            new()
            {
                setup = Setups.WitchMarked, sorcerer = true, name = "Witch-Marked robes", finish = "Ash-grey robes, a violet cape and antique gold",
                groups = new[]
                {
                    "B05 22AHED", "S06 10TORS 11AUPL 12AUPR 13ALWL 14ALWR 15HNDL 16HNDR 17HIPS", "S04 18LEGL 19LEGR",
                    "S02 20FOTL 21FOTR", "S04:alt 24ABAC",
                },
                // Owner fix (18 Dec): a lighter robe so it is not today's charcoal Sorcerer; violet on the cape, gold edging.
                main = new Pal(C(.46f, .44f, .48f), C(.27f, .14f, .34f), C(.40f, .38f, .43f), C(.60f, .46f, .22f)),
                bone = new Pal(C(.20f, .19f, .23f), C(.13f, .10f, .09f), C(.34f, .17f, .43f), C(.66f, .50f, .24f)),
                alt = new Pal(C(.20f, .19f, .23f), C(.13f, .10f, .09f), C(.32f, .16f, .40f), C(.66f, .50f, .24f)),
            },
            new()
            {
                setup = Setups.TideCaller, sorcerer = true, name = "Tide-Caller robes", finish = "Wine robes, black leather and brass",
                groups = new[]
                {
                    "S02 22AHED 23AFAC", "S03 10TORS", "S06 11AUPL 12AUPR 13ALWL 14ALWR 15HNDL 16HNDR 17HIPS 20FOTL 21FOTR",
                    "S04 18LEGL 19LEGR", "B03 24ABAC",
                },
                main = new Pal(C(.26f, .06f, .08f), C(.11f, .07f, .06f), C(.50f, .09f, .12f), C(.52f, .40f, .22f)),
            },
            new()
            {
                setup = Setups.BoneReader, variant = SetupLooks.BoneWings, sorcerer = true, name = "Bone-Reader robes",
                finish = "Ivory robes, bone wings and dark brown trim",
                groups = new[]
                {
                    "B08 22AHED", "B03 29ASHL 30ASHR", "S05 10TORS 11AUPL 12AUPR 13ALWL 14ALWR 17HIPS", "S02 15HNDL 16HNDR",
                    "S03 18LEGL 19LEGR 20FOTL 21FOTR", "B04 24ABAC",
                },
                main = BoneReaderRobe, bone = BoneReaderBone,
                // Wings smaller and folded back, clear of the staff throw.
                backScale = .72f, backFold = 35f,
            },
            new()
            {
                setup = Setups.BoneReader, variant = SetupLooks.BoneShoulder, sorcerer = true, name = "Bone-Reader robes",
                finish = "Ivory robes, a great bone shoulder and dark brown trim",
                groups = new[]
                {
                    "B08 22AHED", "B03 30ASHR", "S05 10TORS 11AUPL 12AUPR 13ALWL 14ALWR 17HIPS", "S02 15HNDL 16HNDR",
                    "S03 18LEGL 19LEGR 20FOTL 21FOTR",
                },
                main = BoneReaderRobe, bone = BoneReaderBone,
                // The static bone shoulder sits on the left shoulder joint, lifted (outward, up, forward in metres).
                prop = BoneShoulderPrefab, propLift = new Vector3(.03f, .05f, 0f), propEuler = Vector3.zero, propScale = 1.1f,
            },
        };

        static Pal BoneReaderRobe => new(C(.50f, .44f, .34f), C(.16f, .10f, .06f), C(.74f, .68f, .54f), C(.26f, .24f, .23f));
        static Pal BoneReaderBone => new(C(.86f, .80f, .64f), C(.16f, .10f, .06f), C(.28f, .18f, .11f), C(.26f, .24f, .23f));

        static IEnumerable<Group> Groups(LookDef look)
        {
            foreach (string group in look.groups)
            {
                string[] tokens = group.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                string head = tokens[0];
                bool alt = head.EndsWith(":alt", StringComparison.Ordinal);
                if (alt) head = head.Substring(0, head.Length - 4);
                yield return new Group(head[0], head.Substring(1), alt, tokens.Skip(1).ToArray());
            }
        }

        static string PartPath(char pack, string number, string slot) => pack switch
        {
            'K' => $"{Outfits}FantasyKnights/SK_FANT_KNGT_{number}_{slot}_HU01.fbx",
            'S' => $"{Outfits}FantasySorcerers/SK_FANT_SORC_{number}_{slot}_HU01.fbx",
            'B' => $"{Outfits}FantasySkeletons/SK_FANT_SKTN_{number}_{slot}_SN01.fbx",
            _ => throw new BuildFailedException("Unknown Sidekick pack " + pack),
        };

        static string BaseMapPath(char pack) => pack switch
        {
            'K' => Characters + "FantasyKnights/FantasyKnights_01/Textures/T_FantasyKnights_01ColorMap.png",
            'S' => Characters + "FantasySorcerers/FantasySorcerers_01/Textures/T_FantasySorcerers_01ColorMap.png",
            'B' => Characters + "FantasySkeletons/FantasySkeletons_01/Textures/T_FantasySkeletons_01ColorMap.png",
            _ => throw new BuildFailedException("Unknown Sidekick pack " + pack),
        };

        static string MapPath(LookDef look, char pack, bool alt) => $"{MapFolder}/SL_{look.setup}_{pack}{(alt ? "_alt" : "")}.png";

        /// The build moves the Sidekick Resources folder aside (SidekickBuildResources): load parts from where they are.
        static string Located(string path) =>
            AssetDatabase.IsValidFolder(SidekickBuildResources.Staged)
                ? path.Replace(SidekickBuildResources.Source + "/", SidekickBuildResources.Staged + "/")
                : path;

        // ---------------------------------------------------------------- colour maps

        [MenuItem("Gravemarch/Setups/Build setup look maps")]
        public static void BuildMaps()
        {
            int written = WriteMaps(true);
            Debug.Log($"[SetupLooks] {written} colour maps written to {MapFolder}");
        }

        /// Writes each map that is missing or differs from the palettes above; returns how many were written.
        internal static int WriteMaps(bool force)
        {
            if (!AssetDatabase.IsValidFolder(MapFolder)) AssetDatabase.CreateFolder(GeneratedFolder, "SetupLooks");
            var bases = new Dictionary<char, Texture2D>();
            var done = new HashSet<string>();
            int written = 0;
            try
            {
                foreach (var look in Looks)
                    foreach (var group in Groups(look))
                    {
                        string path = MapPath(look, group.pack, group.alt);
                        if (!done.Add(path)) continue;
                        if (!bases.TryGetValue(group.pack, out var source)) bases[group.pack] = source = ReadPng(BaseMapPath(group.pack));
                        var pal = look.Palette(group.pack, group.alt);
                        var map = GearLooks.Recolour(source, pal.metal, pal.leather, pal.cloth, pal.gilt, Path.GetFileNameWithoutExtension(path), pal.floor);
                        byte[] png = map.EncodeToPNG();
                        UnityEngine.Object.DestroyImmediate(map);
                        string full = Full(path);
                        bool same = File.Exists(full) && File.ReadAllBytes(full).SequenceEqual(png);
                        if (force || !same)
                        {
                            File.WriteAllBytes(full, png);
                            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                            written++;
                        }
                        else if (!AssetDatabase.LoadAssetAtPath<Texture2D>(path))
                            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                        Configure(path);
                    }
            }
            finally
            {
                foreach (var texture in bases.Values)
                    if (texture) UnityEngine.Object.DestroyImmediate(texture);
            }
            return written;
        }

        static Texture2D ReadPng(string assetPath)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!File.Exists(Full(assetPath)) || !texture.LoadImage(File.ReadAllBytes(Full(assetPath))) || texture.width != 32 || texture.height != 32)
            {
                UnityEngine.Object.DestroyImmediate(texture);
                throw new BuildFailedException("Setup looks need the shipped 32 x 32 Sidekick colour map " + assetPath);
            }
            return texture;
        }

        /// Point filter, no mips, no compression, sRGB: a flat-colour grid like the shipped maps.
        static void Configure(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return;
            bool right = importer.textureType == TextureImporterType.Default && importer.sRGBTexture && !importer.mipmapEnabled &&
                importer.filterMode == FilterMode.Point && importer.wrapMode == TextureWrapMode.Clamp &&
                importer.textureCompression == TextureImporterCompression.Uncompressed && importer.isReadable &&
                importer.npotScale == TextureImporterNPOTScale.None;
            if (right) return;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.isReadable = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        static Texture2D LoadMap(string path)
        {
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!map || map.width != 32 || map.height != 32)
                throw new BuildFailedException("Missing setup look map " + path + ": run Gravemarch.CoreEditor.SetupLooksBuild.BuildMaps");
            return map;
        }

        // ---------------------------------------------------------------- the catalogue in the scene

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => WriteMaps(false);

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report != null && scene.path == KnightLooksBuild.Boot) Install(scene);
        }

        [InitializeOnLoadMethod]
        static void InstallForEditorPlay()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode)
                {
                    try { WriteMaps(false); }
                    catch (Exception error) { Debug.LogException(error); }
                    return;
                }
                if (state != PlayModeStateChange.EnteredPlayMode) return;
                var boot = SceneManager.GetSceneByPath(KnightLooksBuild.Boot);
                if (!boot.IsValid() || !boot.isLoaded) return;
                try { UnityEngine.Object.DontDestroyOnLoad(Install(boot)); }
                catch (Exception error) { Debug.LogException(error); }
            };
        }

        internal static GameObject Install(Scene scene)
        {
            var knightPreset = GMCoreBuild.SidekickPreset("FantasyKnights", 1);
            // The Sorcerer's robe parts take the same shipped material as his Lord looks (FantasyKnights_02).
            var sorcererPreset = GMCoreBuild.SidekickPreset("FantasyKnights", 2);
            CheckMaterial(knightPreset, "FantasyKnights_01");
            CheckMaterial(sorcererPreset, "FantasyKnights_02");
            var entries = new List<SetupLooksCatalogue.Entry>();
            foreach (var look in Looks)
            {
                var parts = new List<KnightLooks.Part>();
                foreach (var group in Groups(look))
                {
                    var map = LoadMap(MapPath(look, group.pack, group.alt));
                    foreach (string slot in group.slots)
                    {
                        string path = PartPath(group.pack, group.number, slot);
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Located(path));
                        if (!prefab || !prefab.GetComponentInChildren<SkinnedMeshRenderer>(true))
                            throw new BuildFailedException("Missing setup look part " + path);
                        parts.Add(new KnightLooks.Part { path = path, prefab = prefab, sorcerer = group.pack == 'S', colourMapOverride = map });
                    }
                }
                var set = new KnightLooks.Set
                {
                    name = look.name, finish = look.finish, closedHelm = look.closedHelm, parts = parts.ToArray(),
                    colourSet = look.sorcerer ? 2 : 1, preset = look.sorcerer ? sorcererPreset : knightPreset,
                    knightMap = parts[0].colourMapOverride, sorcererMap = parts[0].colourMapOverride,
                };
                var entry = new SetupLooksCatalogue.Entry { setupId = look.setup, variant = look.variant, sorcerer = look.sorcerer, set = set };
                if (!string.IsNullOrEmpty(look.prop))
                {
                    entry.prop = AssetDatabase.LoadAssetAtPath<GameObject>(look.prop);
                    if (!entry.prop) throw new BuildFailedException("Missing setup look attachment " + look.prop);
                    foreach (var renderer in entry.prop.GetComponentsInChildren<Renderer>(true))
                        foreach (var material in renderer.sharedMaterials) CheckMaterial(material, look.prop);
                    entry.propBone = HumanBodyBones.LeftShoulder;
                    entry.propLift = look.propLift;
                    entry.propEuler = look.propEuler;
                    entry.propScale = look.propScale;
                }
                entry.backScale = look.backScale;
                entry.backFold = look.backFold;
                entries.Add(entry);
            }
            var catalogue = new GameObject("Setup looks");
            SceneManager.MoveGameObjectToScene(catalogue, scene);
            var component = catalogue.AddComponent<SetupLooksCatalogue>();
            component.entries = entries.ToArray();
            component.bones = BuildBones();
            return catalogue;
        }

        // ---------------------------------------------------------------- the circling bones (Bone setups)

        enum BoneMode { Long, Rib, Skull }

        /// Plate order: 1 long bone, 2 ribcage, 3 long bone, 4 skull (lead check 18 Dec: the Dark Fortress arm bones were
        /// too thin to see from the battle camera and the old skull chunk read as a crate). Owned Synty props, each with
        /// its own Synty material: the Swamp femur, the Dark Fortress ribcage and spine, the Fantasy Rivals skull.
        static readonly (string path, BoneMode mode)[] BoneProps =
        {
            ("Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Prefabs/Props/SM_Prop_Bone_01.prefab", BoneMode.Long),
            ("Assets/Synty/PolygonDarkFortress/Prefabs/Props/SM_Prop_Bone_03.prefab", BoneMode.Rib),
            ("Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Prefabs/Props/SM_Prop_Bone_01.prefab", BoneMode.Long),
            ("Assets/Synty/PolygonFantasyRivals/Prefabs/Props/SM_Prop_Skull_01.prefab", BoneMode.Skull),
        };

        /// Measures each bone in its upright prefab space. Long bones: the true long axis (principal axis of the vertices,
        /// not the bounds, as the femur lies diagonally in its mesh) becomes X, the thinnest axis Z (toward the camera), so
        /// the whole length shows from the high camera. Ribcage: its long axis up (Y), its thin side to the camera. Skull: as
        /// authored (+Z the face, +Y up), so the face turns to the camera.
        static SetupLooksCatalogue.BoneShape[] BuildBones()
        {
            var shapes = new List<SetupLooksCatalogue.BoneShape>();
            foreach (var (path, mode) in BoneProps)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var filter = prefab ? prefab.GetComponentInChildren<MeshFilter>(true) : null;
                var renderer = filter ? filter.GetComponent<MeshRenderer>() : null;
                if (!filter || !filter.sharedMesh || !renderer || !renderer.sharedMaterial)
                    throw new BuildFailedException("Missing circling bone prop " + path);
                CheckMaterial(renderer.sharedMaterial, path);
                var mesh = filter.sharedMesh;
                var upright = filter.transform.rotation;
                var points = mesh.vertices;
                if (points.Length == 0)
                {
                    // Not readable here: measure the bounds' corners instead (the long axis then follows the bounds).
                    Debug.LogWarning("[SetupLooks] circling bone " + path + ": vertices unreadable, measured from its bounds");
                    var b = mesh.bounds;
                    points = new Vector3[8];
                    for (int i = 0; i < 8; i++)
                        points[i] = b.center + Vector3.Scale(b.extents,
                            new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                }
                for (int i = 0; i < points.Length; i++) points[i] = upright * points[i];

                var frame = Quaternion.identity;
                if (mode != BoneMode.Skull)
                {
                    Principal(points, out var longest, out var middle);
                    if (Vector3.Dot(longest, Vector3.up) < 0f) longest = -longest;
                    if (Vector3.Dot(middle, Vector3.up) < 0f) middle = -middle;
                    var thin = Vector3.Cross(longest, middle).normalized;
                    frame = Quaternion.Inverse(mode == BoneMode.Rib
                        ? Quaternion.LookRotation(thin, longest)     // ribcage: spine up
                        : Quaternion.LookRotation(thin, middle));    // long bone: length along X
                }
                Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
                foreach (var point in points)
                {
                    var p = frame * point;
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
                shapes.Add(new SetupLooksCatalogue.BoneShape
                {
                    name = Path.GetFileNameWithoutExtension(path), mesh = mesh, material = renderer.sharedMaterial,
                    align = frame * upright, centre = (min + max) * .5f, size = max - min
                });
            }
            return shapes.ToArray();
        }

        /// The two largest principal axes of a point cloud (power iteration on the covariance).
        static void Principal(Vector3[] points, out Vector3 longest, out Vector3 middle)
        {
            var mean = Vector3.zero;
            foreach (var p in points) mean += p;
            mean /= points.Length;
            var c = new double[3, 3];
            foreach (var p in points)
            {
                var d = p - mean;
                for (int r = 0; r < 3; r++)
                    for (int k = 0; k < 3; k++) c[r, k] += (double)d[r] * d[k];
            }
            longest = Power(c, Vector3.right + Vector3.up * .3f + Vector3.forward * .7f);
            double l1 = Rayleigh(c, longest);
            for (int r = 0; r < 3; r++)
                for (int k = 0; k < 3; k++) c[r, k] -= l1 * longest[r] * longest[k];
            var seed = Mathf.Abs(Vector3.Dot(longest, Vector3.up)) < .9f ? Vector3.up : Vector3.right;
            middle = Power(c, seed - Vector3.Dot(seed, longest) * longest);
            middle = (middle - Vector3.Dot(middle, longest) * longest).normalized;

            static Vector3 Power(double[,] m, Vector3 v)
            {
                v = v.normalized;
                for (int i = 0; i < 64; i++)
                {
                    var next = new Vector3(
                        (float)(m[0, 0] * v.x + m[0, 1] * v.y + m[0, 2] * v.z),
                        (float)(m[1, 0] * v.x + m[1, 1] * v.y + m[1, 2] * v.z),
                        (float)(m[2, 0] * v.x + m[2, 1] * v.y + m[2, 2] * v.z));
                    if (next.sqrMagnitude < 1e-12f) break;
                    v = next.normalized;
                }
                return v;
            }

            static double Rayleigh(double[,] m, Vector3 v)
            {
                double sum = 0;
                for (int r = 0; r < 3; r++)
                    for (int k = 0; k < 3; k++) sum += v[r] * m[r, k] * v[k];
                return sum;
            }
        }

        static void CheckMaterial(Material material, string name)
        {
            if (!material || !material.shader || !material.shader.isSupported || material.shader.name == "Hidden/InternalErrorShader")
                throw new BuildFailedException("Setup look material would render pink: " + name + " (" + (material ? material.name : "none") + ")");
        }

        // ---------------------------------------------------------------- audit

        /// Every part loads and skins, one part per slot, maps are 32 x 32 and point-filtered, no pink materials.
        /// Writes Logs/setup_looks/audit.txt with the part list per look; throws (exit code 1) on a failure.
        [MenuItem("Gravemarch/Setups/Audit setup looks")]
        public static void Audit()
        {
            WriteMaps(false);
            var report = new StringBuilder("Setup looks audit " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\n");
            int failures = 0;
            void Fail(string line) { failures++; report.AppendLine("FAIL " + line); }
            var lib = AssetDatabase.LoadAssetAtPath<Library>(GMCoreBuild.Root + "Resources/GMCoreLibrary.asset");
            var rigBones = new HashSet<string>(lib && lib.heroSkeleton
                ? lib.heroSkeleton.GetComponentsInChildren<Transform>(true).Select(t => t.name) : Array.Empty<string>());
            if (rigBones.Count == 0) Fail("hero skeleton not found");
            try
            {
                CheckMaterial(GMCoreBuild.SidekickPreset("FantasyKnights", 1), "FantasyKnights_01");
                CheckMaterial(GMCoreBuild.SidekickPreset("FantasyKnights", 2), "FantasyKnights_02");
            }
            catch (Exception error) { Fail(error.Message); }
            var setupIds = new HashSet<string>();
            foreach (var look in Looks)
            {
                setupIds.Add(look.setup);
                var setup = Setups.Find(look.setup);
                report.AppendLine($"\n{look.Id}: {look.name} ({(look.sorcerer ? "Sorcerer" : "Knight")}, {setup?.Domain}) - {look.finish}");
                if (setup == null || !setup.HasDomain) Fail(look.Id + ": not a Domain setup");
                else if (setup.For(DeedsCatalogue.Sorcerer) != look.sorcerer) Fail(look.Id + ": wrong hero");
                var slots = new HashSet<string>();
                foreach (var group in Groups(look))
                {
                    string mapPath = MapPath(look, group.pack, group.alt);
                    var map = AssetDatabase.LoadAssetAtPath<Texture2D>(mapPath);
                    if (!map || map.width != 32 || map.height != 32 || map.filterMode != FilterMode.Point) Fail(look.Id + ": map " + mapPath);
                    foreach (string slot in group.slots)
                    {
                        string path = PartPath(group.pack, group.number, slot);
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                        var skinned = prefab ? prefab.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
                        string code = slot.Substring(2);
                        if (!slots.Add(code)) Fail($"{look.Id}: two parts on {code}");
                        if (!skinned || !skinned.sharedMesh) { Fail($"{look.Id}: missing or unskinned {path}"); continue; }
                        int missing = skinned.bones.Count(b => b && !rigBones.Contains(b.name));
                        report.AppendLine($"  {group.pack}{group.number} {slot}{(group.alt ? " (accent map)" : "")}  {Path.GetFileName(path)}" +
                            (missing > 0 ? $"  [{missing} extra bones added under their parents]" : ""));
                    }
                }
                if (!string.IsNullOrEmpty(look.prop))
                {
                    var prop = AssetDatabase.LoadAssetAtPath<GameObject>(look.prop);
                    if (!prop) Fail(look.Id + ": missing " + look.prop);
                    else
                    {
                        report.AppendLine($"  static {Path.GetFileName(look.prop)} on the left shoulder, lift {look.propLift}, scale {look.propScale}");
                        foreach (var renderer in prop.GetComponentsInChildren<Renderer>(true))
                            foreach (var material in renderer.sharedMaterials)
                            {
                                try { CheckMaterial(material, look.prop); }
                                catch (Exception error) { Fail(error.Message); }
                            }
                    }
                }
            }
            foreach (var setup in Setups.All.Where(s => s.HasDomain))
                if (!setupIds.Contains(setup.Id)) Fail("no look for " + setup.Id);
            report.AppendLine(failures == 0 ? "\nPASS" : $"\n{failures} FAILURES");
            string folder = Path.Combine(ProjectRoot, "Logs", "setup_looks");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "audit.txt"), report.ToString());
            Debug.Log("[SetupLooks] audit: " + (failures == 0 ? "PASS" : failures + " failures") + " (Logs/setup_looks/audit.txt)");
            if (failures > 0) throw new BuildFailedException("Setup looks audit failed: see Logs/setup_looks/audit.txt");
        }

        // ---------------------------------------------------------------- renders

        /// Every look on the hero rig with the hero's weapon (Lord look 1's sword or staff, as worn in game): front and
        /// back 3/4 in the idle, a hand close-up in the idle, and for the Knight two mid-swing frames of the 360-degree
        /// finisher (w_gs_turn) plus a hand close-up mid-swing; a front sheet of all nine. Logs/setup_looks/*.png.
        [MenuItem("Gravemarch/Setups/Render setup looks")]
        public static void Render()
        {
            WriteMaps(false);
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string folder = Path.Combine(ProjectRoot, "Logs", "setup_looks");
            Directory.CreateDirectory(folder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            KnightLooksBuild.Install(scene);
            var sorcererLooks = SorcererSandboxBuild.Install(scene).GetComponent<SorcererCatalogue>();
            sorcererLooks.PreviewSources();
            Install(scene);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.4f; sun.color = new Color(1f, .92f, .82f); sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            var back = new GameObject("Back light").AddComponent<Light>();
            back.type = LightType.Directional; back.intensity = .5f; back.color = new Color(.72f, .8f, 1f); back.shadows = LightShadows.None;
            back.transform.rotation = Quaternion.Euler(25f, 150f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.42f, .41f, .44f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = Vector3.one * 4f;
            var groundMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            groundMaterial.SetColor("_BaseColor", new Color(.24f, .21f, .19f));
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.13f, .12f, .13f);
            cam.nearClipPlane = .05f;
            const int W = 600, H = 900;
            var full = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var close = new RenderTexture(800, 800, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var sheet = new Texture2D(W * Looks.Length, H, TextureFormat.RGB24, false);
            var log = new StringBuilder();
            string keepVariant = SetupLooks.BoneReaderVariant;
            try
            {
                for (int i = 0; i < Looks.Length; i++)
                {
                    var look = Looks[i];
                    SetupLooks.BoneReaderVariant = string.IsNullOrEmpty(look.variant) ? SetupLooks.BoneWings : look.variant;
                    var holder = new GameObject(look.Id);
                    try
                    {
                        var body = HeroBody.Create(holder.transform,
                            look.sorcerer ? new HeroLook { masculine01 = 1, hair = 1 } : new HeroLook(), 0, true);
                        string hero = look.sorcerer ? DeedsCatalogue.Sorcerer : DeedsCatalogue.Knight;
                        if (!SetupLooks.DressPreview(body, hero, look.setup, 1))
                        {
                            log.AppendLine("NOT DRESSED " + look.Id);
                            continue;
                        }
                        var staff = look.sorcerer ? sorcererLooks.looks[1] : null;
                        var idle = Library.AnimClip(look.sorcerer ? "s_idle_cast" : "l_idle");
                        if (idle) Pose(body, idle, idle.length * .35f, staff, look.sorcerer);
                        var chest = holder.transform.position + Vector3.up * 1.0f;
                        cam.fieldOfView = 30f;
                        Shot(cam, full, holder.transform, 28f, 4.4f, .55f, chest, Path.Combine(folder, look.Id + "_front.png"), sheet, i * W);
                        Shot(cam, full, holder.transform, 200f, 4.4f, .55f, chest, Path.Combine(folder, look.Id + "_back.png"));
                        cam.fieldOfView = 26f;
                        Shot(cam, close, holder.transform, 40f, 1.0f, .25f, body.rightHand.position, Path.Combine(folder, look.Id + "_hand_idle.png"));
                        if (!look.sorcerer && Library.AnimClip("w_gs_turn") is AnimationClip turn)
                        {
                            cam.fieldOfView = 34f;
                            foreach (float at in new[] { .35f, .55f })
                            {
                                Pose(body, turn, turn.length * at, null, false);
                                Shot(cam, full, holder.transform, 28f, 5.2f, 1.2f, chest,
                                    Path.Combine(folder, $"{look.Id}_finisher_{Mathf.RoundToInt(at * 100)}.png"));
                            }
                            cam.fieldOfView = 26f;
                            Shot(cam, close, holder.transform, 40f, 1.0f, .25f, body.rightHand.position, Path.Combine(folder, look.Id + "_hand_swing.png"));
                        }
                        log.AppendLine($"{look.Id}: {body.SetupLookWorn} with {(look.sorcerer ? body.StaffShownName + " staff" : "sword " + body.Held?.name)}");
                    }
                    finally { UnityEngine.Object.DestroyImmediate(holder); }
                }
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(folder, "sheet_front.png"), sheet.EncodeToPNG());
            }
            finally
            {
                SetupLooks.BoneReaderVariant = keepVariant;
                RenderTexture.active = null;
                cam.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(sheet);
                full.Release(); close.Release();
                UnityEngine.Object.DestroyImmediate(full);
                UnityEngine.Object.DestroyImmediate(close);
                UnityEngine.Object.DestroyImmediate(groundMaterial);
            }
            File.WriteAllText(Path.Combine(folder, "render.txt"), log.ToString());
            Debug.Log("[SetupLooks] renders in Logs/setup_looks\n" + log);
        }

        static void Pose(HeroBody body, AnimationClip clip, float seconds, KnightLooks.Set staffSeat, bool sorcerer)
        {
            var animator = body.animator;
            animator.applyRootMotion = false;
            var graph = PlayableGraph.Create("Setup look pose");
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var output = AnimationPlayableOutput.Create(graph, "Setup look", animator);
                var playable = AnimationClipPlayable.Create(graph, clip);
                output.SetSourcePlayable(playable);
                playable.SetTime(seconds);
                graph.Evaluate(0f);
            }
            finally { graph.Destroy(); }
            var grip = animator.GetComponent<HandGrip>();
            if (grip)
            {
                grip.right = 1f;
                grip.left = sorcerer ? 0f : 1f;
                grip.ApplyNow();
            }
            if (staffSeat != null) body.SeatStaffAt(staffSeat);
        }

        /// Renders the posed body (skinned parts baked, their colour maps kept) from yaw degrees off its facing.
        static void Shot(Camera cam, RenderTexture target, Transform body, float yaw, float distance, float height, Vector3 lookAt,
            string file, Texture2D sheet = null, int sheetX = 0)
        {
            var baked = new List<GameObject>();
            var hidden = new List<SkinnedMeshRenderer>();
            foreach (var skinned in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skinned.enabled || !skinned.sharedMesh) continue;
                var mesh = new Mesh();
                skinned.BakeMesh(mesh, true);
                var go = new GameObject("Baked " + skinned.name);
                go.transform.SetPositionAndRotation(skinned.transform.position, skinned.transform.rotation);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = skinned.sharedMaterials;
                var block = new MaterialPropertyBlock();
                skinned.GetPropertyBlock(block);
                renderer.SetPropertyBlock(block);
                skinned.enabled = false;
                hidden.Add(skinned);
                baked.Add(go);
            }
            try
            {
                var direction = Quaternion.Euler(0f, yaw, 0f) * body.forward;
                cam.transform.position = lookAt + direction * distance + Vector3.up * height;
                cam.transform.LookAt(lookAt);
                cam.targetTexture = target;
                cam.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(file, image.EncodeToPNG());
                if (sheet && image.height == sheet.height) sheet.SetPixels(sheetX, 0, image.width, image.height, image.GetPixels());
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally
            {
                foreach (var go in baked)
                {
                    var filter = go.GetComponent<MeshFilter>();
                    if (filter && filter.sharedMesh) UnityEngine.Object.DestroyImmediate(filter.sharedMesh);
                    UnityEngine.Object.DestroyImmediate(go);
                }
                foreach (var skinned in hidden) if (skinned) skinned.enabled = true;
            }
        }
    }
}
