using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static class GMSceneryPackRebind
    {
        const string SceneFolder = "Assets/Gravemarch/World/Scenes";
        const string ReportPath = "docs/audits/scenery_rebind.md";
        const string Generated = "Assets/Gravemarch/World/Generated/";
        const string SwampWaterPath = "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Materials/Water_Swamp.mat";
        const string OverlayName = "Ford surface crests and shore";
        const string OverlayShader = "Assets/Gravemarch/World/Shaders/GMFordWaterOverlay.shader";
        const string OverlayMaterial = Generated + "R36_RedwaterFord_SeparateFoam.mat";
        const string FoundryPrefix = Generated + "R35_CinderSeat_";
        const string SmelterPrefabs = "Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/";
        static readonly string[] PackRoots =
        {
            "Assets/Synty", "Assets/Hovl Studio", "Assets/Kevin Iglesias", "Assets/Plugins/AllIn1Assets",
            "Assets/TextMesh Pro"
        };
        static readonly Regex SourceId = new(@"_([0-9a-f]{32})(?:_(-?\d+))?$", RegexOptions.CultureInvariant);

        public static void DryRun() => Process(false);
        public static void Run() => Process(true);

        static bool IsPackPath(string path) => !string.IsNullOrEmpty(path) &&
            PackRoots.Any(root => path.StartsWith(root + "/", StringComparison.Ordinal));

        static Mesh MeshOf(Renderer renderer)
        {
            if (renderer is SkinnedMeshRenderer skin) return skin.sharedMesh;
            if (renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter)) return filter.sharedMesh;
            return null;
        }

        internal static bool IsPackMesh(Renderer renderer)
        {
            var mesh = MeshOf(renderer);
            return mesh && IsPackPath(AssetDatabase.GetAssetPath(mesh));
        }

        static Material LoadMaterial(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) throw new FileNotFoundException("Missing material", path);
            return material;
        }

        internal static Material SwampWater() => LoadMaterial(SwampWaterPath);

        internal static void AddFordOverlay(MeshFilter tile)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(OverlayShader);
            if (!shader || ShaderUtil.ShaderHasError(shader))
                throw new InvalidDataException("Ford overlay shader failed to import: " + OverlayShader);
            var material = AssetDatabase.LoadAssetAtPath<Material>(OverlayMaterial);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, OverlayMaterial);
            }
            if (tile.transform.Find(OverlayName)) return;
            var child = new GameObject(OverlayName);
            child.layer = tile.gameObject.layer;
            child.transform.SetParent(tile.transform, false);
            child.transform.localPosition = Vector3.up * .01f;
            child.AddComponent<MeshFilter>().sharedMesh = tile.sharedMesh;
            var draw = child.AddComponent<MeshRenderer>();
            draw.sharedMaterial = material;
            draw.shadowCastingMode = ShadowCastingMode.Off;
            draw.receiveShadows = false;
            draw.lightProbeUsage = LightProbeUsage.Off;
            draw.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        // GUIDs in the old copy names point to the original material or an earlier copy.
        // Look up the local file ID as well when the builder recorded it.
        static Material PackOriginal(Material material)
        {
            var visited = new HashSet<Material>();
            while (material && visited.Add(material))
            {
                string path = AssetDatabase.GetAssetPath(material);
                if (IsPackPath(path)) return material;
                if (material.name == "SpiritPool_Ember")
                    return LoadMaterial("Assets/Synty/PolygonDarkFortress/Materials/Misc/Soul_Water_05.mat");

                var match = SourceId.Match(material.name);
                if (!match.Success) break;
                path = AssetDatabase.GUIDToAssetPath(match.Groups[1].Value);
                if (string.IsNullOrEmpty(path)) break;
                if (match.Groups[2].Success && long.TryParse(match.Groups[2].Value, out long localId))
                {
                    material = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().FirstOrDefault(candidate =>
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(candidate, out _, out long id) && id == localId);
                }
                else material = AssetDatabase.LoadAssetAtPath<Material>(path);
            }
            return null;
        }

        internal static bool RestorePackSky(bool apply = true)
        {
            var sky = RenderSettings.skybox;
            if (!sky || sky.name.StartsWith("BattleSky_", StringComparison.Ordinal)) return false;
            var source = PackOriginal(sky);
            if (!source || source == sky) return false;
            if (apply) RenderSettings.skybox = source;
            return true;
        }

        static bool IsPackSlot(Material material)
        {
            if (!material) return true; // Some shipped renderers explicitly contain empty slots.
            string path = AssetDatabase.GetAssetPath(material);
            return IsPackPath(path) || path == "Resources/unity_builtin_extra" || path == "Library/unity default resources";
        }

        sealed class Bindings
        {
            readonly Dictionary<string, List<string>> prefabsByAsset = new();
            readonly HashSet<string> loadedPrefabs = new();
            readonly Dictionary<Mesh, List<(string path, Material[] slots)>> prefabs = new();
            readonly Dictionary<Mesh, Material[][]> imported = new();
            readonly Dictionary<Material, Material> originals = new();

            public Bindings()
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", PackRoots.Where(AssetDatabase.IsValidFolder).ToArray()))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) continue;
                    // Index dependencies before loading prefab objects. This keeps unrelated pack
                    // textures and models out of memory and includes nested prefab variants.
                    foreach (string dependency in AssetDatabase.GetDependencies(path, true))
                    {
                        if (!IsPackPath(dependency) || dependency == path) continue;
                        if (!prefabsByAsset.TryGetValue(dependency, out var paths))
                            prefabsByAsset[dependency] = paths = new();
                        paths.Add(path);
                    }
                }
            }

            void LoadCandidates(string meshPath)
            {
                if (!prefabsByAsset.TryGetValue(meshPath, out var paths)) return;
                foreach (string path in paths)
                {
                    if (!loadedPrefabs.Add(path)) continue;
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!prefab) continue;
                    foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
                    {
                        var mesh = MeshOf(renderer);
                        if (!mesh || !IsPackPath(AssetDatabase.GetAssetPath(mesh))) continue;
                        var slots = renderer.sharedMaterials;
                        if (!Fits(mesh, slots)) continue;
                        if (!prefabs.TryGetValue(mesh, out var candidates)) prefabs[mesh] = candidates = new();
                        if (!candidates.Any(candidate => candidate.path == path && candidate.slots.SequenceEqual(slots)))
                            candidates.Add((path, slots));
                    }
                }
            }

            public Material Original(Material material)
            {
                if (!material) return null;
                if (!originals.TryGetValue(material, out var source))
                    originals[material] = source = PackOriginal(material);
                return source;
            }

            static bool Fits(Mesh mesh, Material[] slots) =>
                slots.Length >= mesh.subMeshCount && slots.All(IsPackSlot);

            public Material[] Find(Renderer renderer, Mesh mesh, Material[] current, out string reason)
            {
                reason = "shipped binding";
                var linked = PrefabUtility.GetCorrespondingObjectFromSource(renderer);
                if (linked && IsPackPath(AssetDatabase.GetAssetPath(linked)) && MeshOf(linked) == mesh)
                {
                    var slots = linked.sharedMaterials;
                    if (Fits(mesh, slots)) return slots;
                }

                string path = AssetDatabase.GetAssetPath(mesh);
                LoadCandidates(path);
                var hints = current.Select(Original).ToArray();
                if (prefabs.TryGetValue(mesh, out var candidates))
                {
                    // Material lineage disambiguates alternate pack prefabs that share the same mesh.
                    int Score(Material[] slots)
                    {
                        int score = 0;
                        for (int i = 0; i < slots.Length && i < current.Length; i++)
                        {
                            if (!slots[i] || !current[i]) continue;
                            if (hints[i] == slots[i]) score += 2;
                            else if (!hints[i] && !EditorUtility.IsPersistent(current[i]) &&
                                current[i].name.EndsWith(" " + slots[i].name, StringComparison.Ordinal)) score++;
                        }
                        return score;
                    }

                    int best = candidates.Max(candidate => Score(candidate.slots));
                    var matches = candidates.Where(candidate => Score(candidate.slots) == best).ToArray();
                    var sameModel = matches.Where(candidate =>
                        Path.GetFileNameWithoutExtension(candidate.path) == Path.GetFileNameWithoutExtension(path)).ToArray();
                    if (sameModel.Length != 0) matches = sameModel;
                    var slots = Unique(matches.Select(candidate => candidate.slots));
                    if (slots != null) return slots;

                    // An FBX default can't establish which of two different prefab variants was placed.
                    reason = "ambiguous vendor prefab bindings";
                    return null;
                }

                if (!imported.TryGetValue(mesh, out var modelSlots))
                {
                    // Unity exposes the model importer's effective remapped/embedded slots on its renderers.
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    modelSlots = model ? model.GetComponentsInChildren<Renderer>(true)
                        .Where(source => MeshOf(source) == mesh).Select(source => source.sharedMaterials)
                        .Where(slots => Fits(mesh, slots)).ToArray() : Array.Empty<Material[]>();
                    imported[mesh] = modelSlots;
                }
                var fallback = Unique(modelSlots);
                if (fallback != null) return fallback;
                if (hints.Length >= mesh.subMeshCount && hints.All(material => material)) return hints;
                reason = "vendor mesh has no unique material binding";
                return null;
            }

            static Material[] Unique(IEnumerable<Material[]> options)
            {
                var first = options.FirstOrDefault();
                return first != null && options.All(slots => first.SequenceEqual(slots)) ? first : null;
            }
        }

        sealed class SceneReport
        {
            public int rebound, restored, overlays, removedSlots, unresolved;
            public bool skyChanged;
            public string skyReason;
            public readonly SortedDictionary<string, int> left = new();
            public readonly SortedDictionary<string, int> problems = new();
            public bool Changed => rebound != 0 || restored != 0 || overlays != 0 || removedSlots != 0 || skyChanged;

            static void Add(IDictionary<string, int> counts, string key, int count) =>
                counts[key] = (counts.TryGetValue(key, out int sum) ? sum : 0) + count;

            public void Keep(string reason, int count)
            {
                if (count != 0) Add(left, reason, count);
            }

            public void Problem(string reason, string asset, Renderer renderer)
            {
                Add(problems, reason + " — " + asset + " (e.g. " + renderer.name + ")", 1);
                unresolved++;
            }

            public void Compare(Renderer renderer, Material[] old, Material[] shipped, bool apply)
            {
                int changed = 0;
                for (int i = 0; i < shipped.Length; i++)
                    if (i >= old.Length || old[i] != shipped[i]) changed++;
                rebound += changed;
                removedSlots += Math.Max(0, old.Length - shipped.Length);
                Keep("shipped slot already assigned (including authored empty/built-in slots)", shipped.Length - changed);
                if (apply && (changed != 0 || old.Length != shipped.Length))
                {
                    renderer.sharedMaterials = shipped;
                    if (PrefabUtility.IsPartOfPrefabInstance(renderer))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
            }

            public void Write(StringBuilder report, string scene)
            {
                report.AppendLine($"## {scene}").AppendLine();
                report.AppendLine($"- Slots rebound: {rebound}. Surplus slots removed: {removedSlots}.");
                report.AppendLine($"- Foundry meshes restored: {restored}. Ford overlay layers added: {overlays}.");
                report.AppendLine($"- Scene skybox: {skyReason}.");
                foreach (var entry in left) report.AppendLine($"- Slots left in place ({entry.Key}): {entry.Value}.");
                report.AppendLine($"- Unresolved renderers: {unresolved}.");
                foreach (var entry in problems) report.AppendLine($"  - {entry.Value} × {entry.Key}");
                report.AppendLine();
            }
        }

        static void Process(bool apply)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the scenery rebind in edit mode.");
            var paths = Directory.GetFiles(SceneFolder, "Battle_*.unity")
                .Append(SceneFolder + "/Title_WightGate.unity")
                .Select(path => path.Replace('\\', '/')).OrderBy(path => path, StringComparer.Ordinal).ToArray();
            if (paths.Length != 13 || paths.Any(path => !File.Exists(path)))
                throw new InvalidDataException("Expected 12 battle scenes and Title_WightGate.");
            foreach (string path in paths)
                if (SceneManager.GetSceneByPath(path).isDirty)
                    throw new InvalidOperationException("Save or close the dirty target scene first: " + path);

            var report = new StringBuilder("# Scenery pack material rebind\n\n");
            report.AppendLine(apply ? "Editor apply run." : "Editor dry run. These changes are predicted.")
                .AppendLine("Counts cover mesh renderers and the identified scenery particle copies.").AppendLine();
            var bindings = new Bindings();
            var previous = SceneManager.GetActiveScene();
            int unresolved = 0;
            try
            {
                foreach (string path in paths)
                {
                    var scene = SceneManager.GetSceneByPath(path);
                    bool alreadyInSetup = scene.IsValid();
                    bool opened = !alreadyInSetup || !scene.isLoaded;
                    if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    try
                    {
                        if (!SceneManager.SetActiveScene(scene)) throw new InvalidOperationException("Cannot activate " + path);
                        var sky = RenderSettings.skybox;
                        var result = new SceneReport { skyChanged = RestorePackSky(apply) };
                        result.skyReason = result.skyChanged ? "pack source restored" :
                            !sky ? "no skybox assigned" :
                            sky.name.StartsWith("BattleSky_", StringComparison.Ordinal) ? "BattleSky binding kept for lane B" :
                            IsPackPath(AssetDatabase.GetAssetPath(sky)) ? "shipped skybox kept" : "no pack skybox source found";
                        var renderers = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Renderer>(true)).ToArray();
                        var retired = new HashSet<Renderer>();
                        // Plan repairs before walking renderers so the old cut insert is never counted twice.
                        foreach (var renderer in renderers)
                            if (renderer && renderer is MeshRenderer && renderer.name != "Molten iron")
                                RestoreFoundry(renderer, result, retired, apply);
                        foreach (var renderer in renderers)
                            if (renderer && !retired.Contains(renderer))
                                Rebind(path, renderer, bindings, result, apply);

                        if (apply && result.Changed)
                        {
                            EditorSceneManager.MarkSceneDirty(scene);
                            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save " + path);
                        }
                        result.Write(report, Path.GetFileNameWithoutExtension(path));
                        unresolved += result.unresolved;
                    }
                    finally
                    {
                        if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                        if (opened) EditorSceneManager.CloseScene(scene, !alreadyInSetup);
                    }
                }
                WriteLegacyMaterials(report);
            }
            finally
            {
                File.WriteAllText(ReportPath, report.ToString());
            }
            Debug.Log($"[SceneryPackRebind] {(apply ? "Applied" : "Dry run")}. {unresolved} unresolved renderers. {ReportPath}");
            if (unresolved != 0) Debug.LogWarning("[SceneryPackRebind] See the scene report for unresolved bindings.");
        }

        static void Rebind(string scene, Renderer renderer, Bindings bindings, SceneReport report, bool apply)
        {
            var old = renderer.sharedMaterials;
            var mesh = MeshOf(renderer);
            string meshPath = mesh ? AssetDatabase.GetAssetPath(mesh) : "";
            if (IsPackPath(meshPath))
            {
                var source = bindings.Find(renderer, mesh, old, out string reason);
                if (source != null) report.Compare(renderer, old, source, apply);
                else
                {
                    report.Keep(reason, old.Length);
                    report.Problem(reason, meshPath, renderer);
                }
                return;
            }

            if (scene.EndsWith("/Battle_RedwaterFord.unity", StringComparison.Ordinal) &&
                meshPath.StartsWith(Generated + "R35_RedwaterFord_RiverTile_", StringComparison.Ordinal) &&
                renderer.name.StartsWith("Water ", StringComparison.Ordinal))
            {
                report.Compare(renderer, old, new[] { SwampWater() }, apply);
                if (!renderer.transform.Find(OverlayName))
                {
                    if (apply) AddFordOverlay(renderer.GetComponent<MeshFilter>());
                    report.overlays++;
                }
                return;
            }
            if (scene.EndsWith("/Battle_Blackfen.unity", StringComparison.Ordinal) && renderer.name == "FenWaterBed")
            {
                report.Compare(renderer, old, new[] { SwampWater() }, apply);
                return;
            }
            if (renderer is ParticleSystemRenderer)
            {
                var slots = (Material[])old.Clone();
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!old[i]) continue;
                    string path = AssetDatabase.GetAssetPath(old[i]);
                    if (!IsSceneryParticleCopy(path)) continue;
                    var source = bindings.Original(old[i]);
                    if (!source && path.StartsWith(Generated + "R37_RedwaterGate_", StringComparison.Ordinal))
                    {
                        string name = path.EndsWith("_Ember_01.mat", StringComparison.Ordinal) ? "Ember_01.mat" : "FireFrames_01.mat";
                        source = LoadMaterial("Assets/Synty/PolygonDarkFortress/Materials/FX/Fire/" + name);
                    }
                    if (source) slots[i] = source;
                    else report.Problem("scenery particle copy has no source", path, renderer);
                }
                int unchanged = slots.Where((material, index) => material == old[index]).Count();
                report.Keep("existing particle binding outside the replacement set", unchanged);
                report.rebound += slots.Length - unchanged;
                if (apply && !slots.SequenceEqual(old))
                {
                    renderer.sharedMaterials = slots;
                    if (PrefabUtility.IsPartOfPrefabInstance(renderer))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                return;
            }

            if (renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly &&
                (meshPath.Contains("ShadowProxy_") || renderer.name.StartsWith("ShadowProxy_", StringComparison.Ordinal)))
                report.Keep("combined shadow-only proxy; the original visible renderers are separate", old.Length);
            else if (IsCutMesh(meshPath))
            {
                report.Problem("foundry insert has no restored parent", meshPath, renderer);
                report.Keep("unresolved foundry insert", old.Length);
            }
            else if (meshPath.StartsWith(Generated, StringComparison.Ordinal) &&
                Regex.IsMatch(Path.GetFileName(meshPath), @"(?:^|_)(?:Combined|Merged)(?:_|\.)", RegexOptions.IgnoreCase))
            {
                report.Problem("possible combined visible mesh has no source record", meshPath, renderer);
                report.Keep("visible combined mesh needs source verification", old.Length);
            }
            else
                report.Keep(mesh ? "project-authored or built-in mesh" : "no pack mesh", old.Length);
        }

        static bool IsSceneryParticleCopy(string path) =>
            path.StartsWith(Generated + "R35Scenery/R35M_Motes_", StringComparison.Ordinal) ||
            path.StartsWith(Generated + "R36Hall/Flame_", StringComparison.Ordinal) ||
            Regex.IsMatch(path, @"^Assets/Gravemarch/World/Generated/R37_RedwaterGate_(CourtFire|Fire)_(Ember|FireFrames)_01\.mat$");

        static bool IsCutMesh(string path) => path.StartsWith(FoundryPrefix, StringComparison.Ordinal) &&
            (path.EndsWith("_Bath.asset", StringComparison.Ordinal) || path.EndsWith("_Shell.asset", StringComparison.Ordinal));

        static void RestoreFoundry(Renderer renderer, SceneReport report, HashSet<Renderer> handled, bool apply)
        {
            var mesh = MeshOf(renderer);
            if (!mesh) return;
            string path = AssetDatabase.GetAssetPath(mesh);
            if (!IsCutMesh(path)) return;
            handled.Add(renderer);

            string cutName = Path.GetFileNameWithoutExtension(path);
            string part = cutName.Substring("R35_CinderSeat_".Length, cutName.Length - "R35_CinderSeat_".Length -
                (cutName.EndsWith("_Shell", StringComparison.Ordinal) ? "_Shell".Length : "_Bath".Length));
            string prefabName = Regex.Replace(part, @"^(SM_Env_Dwarf_Forge_Smelter_\d\d)_.+$", "$1");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SmelterPrefabs + prefabName + ".prefab");
            var sources = prefab ? prefab.GetComponentsInChildren<MeshRenderer>(true)
                .Where(source => source.name == part && MeshOf(source)).ToArray() : Array.Empty<MeshRenderer>();
            if (sources.Length != 1 || !sources[0].sharedMaterials.All(IsPackSlot) ||
                sources[0].sharedMaterials.Length < MeshOf(sources[0]).subMeshCount)
            {
                report.Problem("foundry cut mesh has no unique vendor part", path, renderer);
                report.Keep("unresolved foundry cut mesh", renderer.sharedMaterials.Length);
                return;
            }

            var sourceRenderer = sources[0];
            report.Compare(renderer, renderer.sharedMaterials, sourceRenderer.sharedMaterials, apply);
            report.restored++;
            if (apply)
            {
                var filter = renderer.GetComponent<MeshFilter>();
                filter.sharedMesh = MeshOf(sourceRenderer);
                if (PrefabUtility.IsPartOfPrefabInstance(filter))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            }

            foreach (Transform child in renderer.transform.Cast<Transform>().ToArray())
            {
                if (child.name != "Molten iron" || !child.TryGetComponent<MeshRenderer>(out var insert)) continue;
                var insertMesh = MeshOf(insert);
                if (!insertMesh || AssetDatabase.GetAssetPath(insertMesh) != FoundryPrefix + part + "_Bath.asset" ||
                    child.childCount != 0 || child.GetComponents<Component>().Length != 3) continue;
                handled.Add(insert);
                report.removedSlots += insert.sharedMaterials.Length;
                if (apply) Object.DestroyImmediate(child.gameObject);
            }
        }

        static bool IsLegacyMaterial(string path)
        {
            if (path == "Assets/Gravemarch/FX/Materials/SpiritPool_Ember.mat") return true;
            if (!path.StartsWith(Generated, StringComparison.Ordinal) || !path.EndsWith(".mat", StringComparison.Ordinal)) return false;
            string name = Path.GetFileNameWithoutExtension(path);
            return path.StartsWith(Generated + "R35Scenery/R35M_", StringComparison.Ordinal) ||
                (path.StartsWith(Generated + "R36Hall/", StringComparison.Ordinal) && SourceId.IsMatch(name)) ||
                (name.StartsWith("R37_RedwaterGate_", StringComparison.Ordinal) && (SourceId.IsMatch(name) || IsSceneryParticleCopy(path))) ||
                name.StartsWith("R35_RedwaterFord_Stone_", StringComparison.Ordinal) ||
                name is "R35_RedwaterFord_ColdShard" or "R35_RedwaterFord_Water" or "R36_RedwaterFord_Water" or
                    "Blackfen_Water" or "VesperAbbey_Foliage" or "Scorchmoor_Obsidian" or "Scorchmoor_StandingStraw" or "R35_CinderSeat_CrucibleHeat";
        }

        static void WriteLegacyMaterials(StringBuilder report)
        {
            var paths = AssetDatabase.GetAllAssetPaths();
            var candidates = paths.Where(IsLegacyMaterial).OrderBy(path => path, StringComparer.Ordinal).ToArray();
            // GetDependencies over the full asset set includes each input. Exclude the candidates as
            // roots, then query them singly as well to catch references between candidate materials.
            var roots = paths.Where(path => path.StartsWith("Assets/", StringComparison.Ordinal) &&
                !IsLegacyMaterial(path) && !AssetDatabase.IsValidFolder(path)).ToArray();
            var referenced = new HashSet<string>(AssetDatabase.GetDependencies(roots, false));
            foreach (string candidate in candidates)
                foreach (string dependency in AssetDatabase.GetDependencies(candidate, false))
                    if (dependency != candidate) referenced.Add(dependency);
            report.AppendLine("## Legacy copies without serialized project asset references").AppendLine();
            report.AppendLine("Based on saved assets. A dry run leaves its current references in this count. Assets are retained.").AppendLine();
            foreach (string candidate in candidates)
                if (!referenced.Contains(candidate)) report.AppendLine("- " + candidate);
        }
    }
}
