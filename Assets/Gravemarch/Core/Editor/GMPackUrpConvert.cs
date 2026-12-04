#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Rendering.Universal;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;
using UnityEngine.Rendering;
using Blend = UnityEditor.BaseShaderGUI.BlendMode;
using BlendFactor = UnityEngine.Rendering.BlendMode;

namespace Gravemarch.CoreEditor
{
    public static class GMPackUrpConvert
    {
        const string ReportPath = "docs/audits/pack_urp_convert.md";
        const string Urp = "Universal Render Pipeline/";
        const string Lit = Urp + "Lit";
        const string Unlit = Urp + "Unlit";
        const string ParticleUnlit = Urp + "Particles/Unlit";
        const string ParticleLit = Urp + "Particles/Simple Lit";
        const string BowPack = "Assets/Synty/AnimationBowCombat/";
        const string SidekickResources = "Assets/Synty/SidekickCharacters/Resources/";
        static readonly string[] PackRoots =
        {
            "Assets/Synty", "Assets/Hovl Studio", "Assets/Plugins/AllIn1Assets", "Assets/Kevin Iglesias"
        };
        static readonly string[] BowBuildInputs =
        {
            BowPack + "Prefabs/Bows/Recurve/Wep_RecurveBow_01.prefab",
            BowPack + "Prefabs/Arrows/Wep_Arrow_Medieval_01.prefab"
        };
        static readonly string[] DemoAvatarModels =
        {
            "Assets/Synty/AnimationBaseLocomotion/Meshes/PolygonSyntyCharacter.fbx",
            "Assets/Synty/AnimationBaseLocomotion/Meshes/SidekickSyntyCharacter.fbx",
            BowPack + "Samples/Meshes/PolygonSyntyCharacter.fbx",
            BowPack + "Samples/Meshes/SidekickSyntyCharacter.fbx"
        };
        static readonly Regex GrabPass = new Regex(@"(?m)^\s*GrabPass\s*\{");

        sealed class Entry
        {
            public string Path;
            public Material Material;
            public bool Used;
            public string OldShader;
            public string NewShader;
            public string Skip;
        }

        public static void DryRun() => Process(false);
        public static void Run() => Process(true);

        static void Process(bool apply)
        {
            var entries = Inventory();
            using var report = new StreamWriter(ReportPath, append: true, new UTF8Encoding(false));
            report.WriteLine();
            report.WriteLine($"## {(apply ? "Run" : "Dry run")} ({DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC)");
            report.WriteLine();
            report.WriteLine("| Material | Old shader | New shader | Used by game | Result |");
            report.WriteLine("| --- | --- | --- | --- | --- |");
            report.Flush();

            int converted = 0, planned = 0, skipped = 0, failed = 0;
            foreach (var entry in entries)
            {
                string result = entry.Skip;
                string newShader = entry.OldShader;
                if (entry.Skip != null)
                {
                    skipped++;
                }
                else if (!apply)
                {
                    planned++;
                    newShader = entry.NewShader;
                    result = "Would convert";
                }
                else
                {
                    try
                    {
                        ConvertAndSave(entry);
                        converted++;
                        newShader = entry.NewShader;
                        result = "Converted";
                    }
                    catch (Exception exception)
                    {
                        failed++;
                        newShader = entry.Material.shader ? entry.Material.shader.name : "(missing)";
                        result = "Failed targeting " + entry.NewShader + ". " + exception.Message;
                        Debug.LogError($"[Pack URP] {entry.Path}: {exception}");
                    }
                }
                string label = entry.Path;
                if (entry.Material && AssetDatabase.IsSubAsset(entry.Material))
                    label += " # " + entry.Material.name;
                report.WriteLine($"| `{Cell(label)}` | `{Cell(entry.OldShader)}` | `{Cell(newShader)}` | {(entry.Used ? "Yes" : "No")} | {Cell(result)} |");
            }
            report.WriteLine();
            string summary = $"Scanned {entries.Count}. Planned {planned}. Converted {converted}. Skipped {skipped}. Failed {failed}.";
            report.WriteLine(summary);
            Debug.Log($"[Pack URP] {summary} See {ReportPath}");
            if (failed != 0)
                throw new InvalidOperationException($"Pack material conversion failed for {failed} asset(s). See {ReportPath}.");
        }

        static string Cell(string value) => value.Replace("|", "&#124;").Replace("`", "'").Replace("\r", "").Replace("\n", " ");

        static List<Entry> Inventory()
        {
            var paths = AssetDatabase.GetAllAssetPaths();
            var game = GameDependencies(paths);
            var packRoots = PackRoots.Where(AssetDatabase.IsValidFolder).ToArray();
            if (packRoots.Length == 0)
                throw new InvalidOperationException("No pack roots were found in this project.");

            var materialPaths = AssetDatabase.FindAssets("t:Material", packRoots).Select(AssetDatabase.GUIDToAssetPath)
                .Concat(paths.Where(p => p.EndsWith(".mat", StringComparison.OrdinalIgnoreCase)))
                .Where(p => packRoots.Any(root => p.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase)))
                .Distinct(StringComparer.OrdinalIgnoreCase);
            var grabPassShaders = new Dictionary<Shader, bool>();
            var entries = new List<Entry>();
            foreach (string path in materialPaths.OrderBy(p => p, StringComparer.Ordinal))
            {
                var materials = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().OrderBy(m => m.name, StringComparer.Ordinal).ToArray();
                if (materials.Length == 0 && path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
                {
                    entries.Add(new Entry { Path = path, Used = game.Contains(path), OldShader = "(unknown)", Skip = "Material could not be loaded" });
                }
                foreach (var material in materials)
                {
                    var shader = material.shader;
                    var entry = new Entry
                    {
                        Path = path, Material = material, Used = game.Contains(path),
                        OldShader = shader ? shader.name : "(null)"
                    };
                    entry.Skip = SkipReason(entry, shader, grabPassShaders);
                    entries.Add(entry);
                }
            }
            return entries;
        }

        static HashSet<string> GameDependencies(string[] paths)
        {
            // GMCoreBuild writes its own scene list. Include those inputs even before the next build.
            var roots = new HashSet<string>(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path), StringComparer.OrdinalIgnoreCase);
            roots.UnionWith(BowBuildInputs);
            roots.UnionWith(paths.Where(p => p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) &&
                p.StartsWith("Assets/Gravemarch/World/Scenes/", StringComparison.OrdinalIgnoreCase)));
            foreach (string path in paths)
            {
                if (path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) &&
                    path.IndexOf("/Resources/", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    path.IndexOf("/Editor/", StringComparison.OrdinalIgnoreCase) < 0 &&
                    !path.StartsWith(SidekickResources, StringComparison.OrdinalIgnoreCase) &&
                    !AssetDatabase.IsValidFolder(path))
                    roots.Add(path);
            }
            roots.RemoveWhere(p => string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(p)));
            var game = new HashSet<string>(AssetDatabase.GetDependencies(roots.ToArray(), true), StringComparer.OrdinalIgnoreCase);

            // Animation imports depend on the demo avatar FBXs. Their mesh material remaps are not used by the clips.
            var avatarModels = DemoAvatarModels.Where(game.Contains).ToArray();
            if (avatarModels.Length != 0)
            {
                var demoRemaps = new HashSet<string>(AssetDatabase.GetDependencies(avatarModels, false)
                    .Where(p => p.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) && DemoAsset(p)),
                    StringComparer.OrdinalIgnoreCase);
                if (demoRemaps.Count != 0)
                {
                    var otherAssets = game.Except(avatarModels, StringComparer.OrdinalIgnoreCase).Except(demoRemaps, StringComparer.OrdinalIgnoreCase);
                    demoRemaps.ExceptWith(AssetDatabase.GetDependencies(otherAssets.ToArray(), false));
                    game.ExceptWith(demoRemaps);
                }
            }
            return game;
        }

        static bool DemoAsset(string path)
        {
            // Kevin Iglesias ships these shared materials for the demo characters. Gameplay uses animation clips.
            if (path.StartsWith("Assets/Kevin Iglesias/Human Animations/Materials/", StringComparison.OrdinalIgnoreCase) ||
                path.Equals(SidekickResources + "Materials/M_RuntimeDemo.mat", StringComparison.OrdinalIgnoreCase))
                return true;

            return path.Split('/').Any(folder => folder.Equals("Samples", StringComparison.OrdinalIgnoreCase) ||
                folder.Equals("SampleScenes", StringComparison.OrdinalIgnoreCase) ||
                folder.Equals("Unity Demo Scenes", StringComparison.OrdinalIgnoreCase) ||
                folder.Equals("_Demos", StringComparison.OrdinalIgnoreCase) ||
                folder.Equals("Demo", StringComparison.OrdinalIgnoreCase) ||
                folder.Equals("Demos", StringComparison.OrdinalIgnoreCase) ||
                folder.Equals("DemoScene", StringComparison.OrdinalIgnoreCase) ||
                folder.Equals("DemoScenes", StringComparison.OrdinalIgnoreCase));
        }

        static string SkipReason(Entry entry, Shader shader, Dictionary<Shader, bool> grabPassShaders)
        {
            if (!shader || shader.name == "Hidden/InternalErrorShader")
                return "Missing or null shader";
            string shaderPath = AssetDatabase.GetAssetPath(shader);
            if (shader.name.StartsWith(Urp, StringComparison.Ordinal) ||
                entry.Material.GetTag("RenderPipeline", false) == "UniversalPipeline")
                return "Already URP";
            if (shaderPath.StartsWith("Assets/Synty/", StringComparison.OrdinalIgnoreCase) &&
                shaderPath.EndsWith(".shadergraph", StringComparison.OrdinalIgnoreCase))
                return "Synty Shader Graph";
            if (shaderPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) &&
                shaderPath.EndsWith(".shader", StringComparison.OrdinalIgnoreCase))
            {
                if (!grabPassShaders.TryGetValue(shader, out bool hasPass))
                    grabPassShaders[shader] = hasPass = GrabPass.IsMatch(File.ReadAllText(shaderPath));
                if (hasPass)
                    return "Vendor GrabPass distortion";
            }
            if (!entry.Used && DemoAsset(entry.Path))
                return "Demo-only and unused";

            entry.NewShader = TargetShader(entry.OldShader);
            if (entry.NewShader == null)
                return "Shader outside the approved conversion families";
            if (!entry.Path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) || !AssetDatabase.IsMainAsset(entry.Material))
                return "Embedded material. An importer remap would be required.";
            if (entry.Material.isVariant)
                return "Material variant. The shader is inherited from its parent.";
            if (!Shader.Find(entry.NewShader))
                return "Destination shader unavailable (" + entry.NewShader + ")";
            return null;
        }

        static string TargetShader(string name)
        {
            if (name == "Standard" || name == "Standard (Specular setup)")
                return Lit;
            if (name.StartsWith("Unlit/", StringComparison.Ordinal))
                return Unlit;
            if (!name.StartsWith("Particles/", StringComparison.Ordinal) &&
                !name.StartsWith("Legacy Shaders/Particles/", StringComparison.Ordinal) &&
                !name.StartsWith("Mobile/Particles/", StringComparison.Ordinal))
                return null;
            return name.EndsWith("/Standard Surface", StringComparison.Ordinal) ||
                   name.IndexOf("VertexLit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.EndsWith("/Lit", StringComparison.OrdinalIgnoreCase)
                ? ParticleLit : ParticleUnlit;
        }

        static void ConvertAndSave(Entry entry)
        {
            var source = entry.Material;
            var shader = Shader.Find(entry.NewShader);
            if (!shader)
                throw new InvalidOperationException("Destination shader is unavailable.");
            // Finalize a transient material before changing the project asset or its renderer references.
            var target = new Material(shader);
            try
            {
                target.enableInstancing = source.enableInstancing;
                target.globalIlluminationFlags = source.globalIlluminationFlags;
                if (entry.NewShader == Lit)
                    ConvertStandard(source, target);
                else if (entry.NewShader == Unlit)
                    ConvertUnlit(source, target);
                else
                    ConvertParticle(source, target, entry.NewShader == ParticleLit);

                if (source.rawRenderQueue >= 0)
                    target.renderQueue = source.rawRenderQueue;
                source.shader = shader;
                source.CopyPropertiesFromMaterial(target);
                source.SetOverrideTag("RenderType", target.GetTag("RenderType", false));
                source.SetShaderPassEnabled("DepthOnly", target.GetShaderPassEnabled("DepthOnly"));
                source.SetShaderPassEnabled("ShadowCaster", target.GetShaderPassEnabled("ShadowCaster"));
                EditorUtility.SetDirty(source);
                AssetDatabase.SaveAssetIfDirty(source);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        static void ConvertStandard(Material source, Material target)
        {
            var upgrader = new StandardUpgrader(source.shader.name);
            foreach (string map in new[] { "_BumpMap", "_MetallicGlossMap", "_SpecGlossMap", "_EmissionMap",
                "_OcclusionMap", "_ParallaxMap", "_DetailMask", "_DetailAlbedoMap", "_DetailNormalMap" })
                CopyTexture(source, target, map, map);
            CopyFloats(source, target, "_Cutoff", "_BumpScale", "_Metallic", "_Glossiness", "_GlossMapScale",
                "_SmoothnessTextureChannel", "_OcclusionStrength", "_Parallax", "_DetailNormalMapScale", "_SpecularHighlights");
            CopyColor(source, target, "_SpecColor", "_SpecColor");
            CopyColor(source, target, "_EmissionColor", "_EmissionColor");
            upgrader.Convert(source, target);
            upgrader.Finalizer(target);

            // Preserve cutout from the render mode even when an old .mat has stale shader keywords.
            int mode = (int)source.GetFloat("_Mode");
            target.SetFloat("_AlphaClip", mode == 1 ? 1f : 0f);
            // URP's Alpha + Preserve Specular gives Standard Transparent's physical premultiply.
            target.SetFloat("_Blend", (float)Blend.Alpha);
            target.SetFloat("_BlendModePreserveSpecular", mode == 3 ? 1f : 0f);
            if (source.GetFloat("_SmoothnessTextureChannel") >= 0.5f)
                target.SetFloat("_Smoothness", source.GetFloat("_GlossMapScale"));
            BaseShaderGUI.SetMaterialKeywords(target, LitGUI.SetMaterialKeywords);
            SetKeyword(target, "_DETAIL_MULX2", target.GetTexture("_DetailAlbedoMap") || target.GetTexture("_DetailNormalMap"));
            SetKeyword(target, "_EMISSION", source.IsKeywordEnabled("_EMISSION"));
        }

        static void ConvertUnlit(Material source, Material target)
        {
            CopyBase(source, target);
            CopyFloats(source, target, "_Cutoff", "_Cull");
            string renderType = source.GetTag("RenderType", false);
            bool cutout = renderType == "TransparentCutout" || source.shader.name.Contains("Cutout");
            bool transparent = !cutout && (renderType == "Transparent" || source.shader.name.Contains("Transparent"));
            SetSurface(target, transparent, cutout, Blend.Alpha);
            BaseShaderGUI.SetMaterialKeywords(target);
        }

        static void ConvertParticle(Material source, Material target, bool lit)
        {
            string shader = source.shader.name;
            bool standard = shader == "Particles/Standard Unlit" || shader == "Particles/Standard Surface";
            CopyBase(source, target);
            CopyFloats(source, target, "_Cutoff", "_Cull", "_BumpScale", "_ColorMode", "_SoftParticlesEnabled",
                "_SoftParticlesNearFadeDistance", "_SoftParticlesFarFadeDistance",
                "_CameraFadingEnabled", "_CameraNearFadeDistance", "_CameraFarFadeDistance",
                "_DistortionEnabled", "_DistortionStrength", "_DistortionBlend");
            CopyTexture(source, target, "_BumpMap", "_BumpMap");
            CopyTexture(source, target, "_EmissionMap", "_EmissionMap");
            CopyColor(source, target, "_EmissionColor", "_EmissionColor");
            if (lit)
            {
                CopyTexture(source, target, "_SpecGlossMap", "_SpecGlossMap");
                CopyColor(source, target, "_SpecColor", "_SpecColor");
                if (source.HasProperty("_Glossiness"))
                    target.SetFloat("_Smoothness", source.GetFloat("_Glossiness"));
                if (!source.HasProperty("_SpecColor"))
                    target.SetFloat("_SpecularHighlights", (float)SimpleLitGUI.SpecularSource.NoSpecular);
            }

            int mode = standard ? (int)source.GetFloat("_Mode") : -1;
            bool softAdd = shader.EndsWith("/Additive (Soft)", StringComparison.Ordinal);
            bool multiplyDouble = shader.EndsWith("/Multiply (Double)", StringComparison.Ordinal);
            bool additiveMultiply = shader.EndsWith("/~Additive-Multiply", StringComparison.Ordinal);
            Blend blend = standard ? mode switch
            {
                3 => Blend.Premultiply,
                4 or 5 => Blend.Additive,
                6 => Blend.Multiply,
                _ => Blend.Alpha
            } : LegacyParticleBlend(shader);
            if (standard)
            {
                if (!lit)
                    new ParticleUpgrader(shader).Convert(source, target);
                target.SetFloat("_FlipbookBlending", source.GetFloat("_FlipbookMode"));
            }
            else
            {
                if (!source.HasProperty("_Cull"))
                    target.SetFloat("_Cull", (float)CullMode.Off);
                // These Built-in shaders multiply the sampled tint by two.
                if (source.HasProperty("_TintColor") && (additiveMultiply ||
                    shader == "Legacy Shaders/Particles/Additive" || shader == "Legacy Shaders/Particles/Alpha Blended"))
                    target.SetColor("_BaseColor", source.GetColor("_TintColor") * 2f);
                // Double multiplication used 2x in the fragment and 2x in the blend.
                if (multiplyDouble)
                    target.SetColor("_BaseColor", new Color(4f, 4f, 4f, 1f));
                if (source.HasProperty("_InvFade") && source.GetFloat("_InvFade") > 0f)
                {
                    target.SetFloat("_SoftParticlesEnabled", 1f);
                    target.SetFloat("_SoftParticlesFarFadeDistance", 1f / source.GetFloat("_InvFade"));
                }
            }

            bool cutout = standard ? mode == 1 : shader.Contains("Cutout");
            SetSurface(target, standard ? mode >= 2 : !cutout, cutout, blend);
            BaseShaderGUI.SetMaterialKeywords(target, lit ? SimpleLitGUI.SetMaterialKeywords : null, ParticleGUI.SetMaterialKeywords);
            SetKeyword(target, "_EMISSION", source.IsKeywordEnabled("_EMISSION"));
            if ((standard && mode == 3) || softAdd)
                target.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            if (softAdd)
            {
                target.SetFloat("_SrcBlend", (float)BlendFactor.One);
                target.SetFloat("_DstBlend", (float)BlendFactor.OneMinusSrcColor);
            }
            if (standard && mode == 5)
                target.SetFloat("_BlendOp", (float)BlendOp.ReverseSubtract);
        }

        static Blend LegacyParticleBlend(string shader)
        {
            if (shader.IndexOf("Premultiply", StringComparison.OrdinalIgnoreCase) >= 0 ||
                shader.EndsWith("/~Additive-Multiply", StringComparison.Ordinal))
                return Blend.Premultiply;
            if (shader.IndexOf("Additive", StringComparison.OrdinalIgnoreCase) >= 0)
                return Blend.Additive;
            if (shader.IndexOf("Multiply", StringComparison.OrdinalIgnoreCase) >= 0)
                return Blend.Multiply;
            return Blend.Alpha;
        }

        static void SetSurface(Material target, bool transparent, bool cutout, Blend blend)
        {
            target.SetFloat("_Surface", (float)(transparent ? BaseShaderGUI.SurfaceType.Transparent : BaseShaderGUI.SurfaceType.Opaque));
            target.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            target.SetFloat("_Blend", (float)blend);
        }

        static void CopyBase(Material source, Material target)
        {
            CopyTexture(source, target, "_MainTex", "_BaseMap");
            CopyColor(source, target, source.HasProperty("_TintColor") ? "_TintColor" : "_Color", "_BaseColor");
        }

        static void CopyTexture(Material source, Material target, string from, string to)
        {
            if (!source.HasProperty(from) || !target.HasProperty(to))
                return;
            target.SetTexture(to, source.GetTexture(from));
            target.SetTextureScale(to, source.GetTextureScale(from));
            target.SetTextureOffset(to, source.GetTextureOffset(from));
        }

        static void CopyColor(Material source, Material target, string from, string to)
        {
            if (source.HasProperty(from) && target.HasProperty(to))
                target.SetColor(to, source.GetColor(from));
        }

        static void CopyFloats(Material source, Material target, params string[] names)
        {
            foreach (string name in names)
                if (source.HasProperty(name) && target.HasProperty(name))
                    target.SetFloat(name, source.GetFloat(name));
        }

        static void SetKeyword(Material target, string name, bool enabled)
        {
            if (enabled)
                target.EnableKeyword(name);
            else
                target.DisableKeyword(name);
        }
    }
}
#endif
