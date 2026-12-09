using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    public sealed partial class KnightFxBuild
    {
        static readonly (string key, string path)[] ForkKits2 =
        {
            ("rimesweep.b.crescent", Hovl + "Sword Slash 2"),
            ("rimesweep.b.trail", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Smoke_Trail_Small_01"),
            ("shatterblow.a.snap", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Steam_03"),
            ("rimestomp.a.pillar", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Air Column"),
            ("gravecircle.b.stakes", "Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Dwarf_Obelisk_01"),
            ("gravecircle.b.rise", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Heal_02"),
            ("bulwark.a.plate", "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Shield_06"),
        };

        const string PathArtFolder = Fx + "Knight/PathRebuild";
        const string Sigil = Fx + "Sigil/FX_Sigil_";
        const string HovlMaterials = "Assets/Hovl Studio/HSFiles/Materials/";
        const string HovlTextures = "Assets/Hovl Studio/HSFiles/Textures/";
        const string ToolkitUrpShader = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Shaders/AllIn1VfxSRPBatch.shader";
        enum PathInk { Keep, Steel, Gold, Frost, Blood, DarkSteel, Dust, SteelGold }

        sealed class PathLook
        {
            internal readonly string Key, Source;
            internal readonly PathInk Ink;
            internal readonly string[] Layers;

            internal PathLook(string key, string source, PathInk ink, params string[] layers)
            {
                Key = key;
                Source = source;
                Ink = ink;
                Layers = layers;
            }
        }

        static readonly PathLook[] PathLooks =
        {
            new("cleave.b.wave", Hovl + "Slash wave", PathInk.SteelGold, "Slash wave", "SlashPath", "SlashSparks"),
            new("cleave.b.wake", Sigil + "gs_dust_wave", PathInk.Dust, "dust"),
            new("cleave.b.contact", Hovl + "Sword Slash 3", PathInk.Gold, "SparksCore"),
            new("weapon.slash", Hovl + "Sword Slash 1", PathInk.Steel, "Sword Slash 1", "SparksCore"),
            new("weapon.hit", Toolkit + "Blue Impact", PathInk.Steel, "ImpactShape", "ImpactShapeLong", "RandomBrokenPieces"),
            new("harvest.a.drag", Hovl + "Sword Slash 10", PathInk.Blood, "Sword Slash 10"),
            new("harvest.a.drops", Sigil + "hit_axe_blood", PathInk.Blood, "drops"),
            new("harvest.b.blade", Hovl + "Sword Slash 12", PathInk.Steel, "Sword Slash 12"),
            new("harvest.b.trail", Sigil + "sword_thrust", PathInk.Steel, "streak"),
            new("harvest.b.spark", Hovl + "Sword Slash 3", PathInk.Steel, "SparksCore"),
            new("harvest.foe", Particles + "Explosion_Body_Bloody_01", PathInk.Blood, "FX_Explosion_Body_Blood_01"),
            new("rimesweep.ground", Hovl + "Sword Slash 10", PathInk.Frost, "Slash"),
            new("rimesweep.a.crystals", Hovl + "Sword Slash 15", PathInk.Frost, "SwordSparks"),
            new("shatterblow.blade", Hovl + "Sword Slash 8", PathInk.Frost, "Sword Slash 8", "Cut", "Trail", "Sparks"),
            new("shatterblow.primary", Particles + "ShardIce_Shooting_01", PathInk.Frost,
                "FX_ShardIce_Shooting_01", "FX_ShardIce_Explosion_01", "FX_ShardIce_Smaller_01", "FX_ShardIce_Debris_02"),
            new("shatterblow.frozen", Particles + "ShardIce_Explosion_01", PathInk.Frost,
                "FX_ShardIce_Explosion_01", "FX_ShardIce_Smaller_01", "FX_ShardIce_Debris_End_01", "FX_ShardIce_Debris_End_02"),
            new("shatterblow.b.spray", Particles + "ShardIce_Explosion_01", PathInk.Frost,
                "FX_ShardIce_Explosion_01", "FX_ShardIce_Smaller_01", "FX_ShardIce_Debris_End_01"),
            new("shatterblow.b.rock", Particles + "ShardRock_Explosion_01", PathInk.Frost,
                "FX_ShardRock_Explosion_01", "FX_ShardRock_Smaller_01"),
            new("shatterblow.b.powder", Particles + "Explosion_01", PathInk.Frost, "FX_Explosion_01"),
            new("rimestomp.b.road", Sigil + "crack", PathInk.Frost, "mark"),
            new("rimestomp.b.trail", Sigil + "hit_spark", PathInk.Frost, "fin_flash"),
            new("markingthrust.primary", Sigil + "sword_thrust", PathInk.Gold, "streak"),
            new("markingthrust.tip", Hovl + "Prick 5", PathInk.Gold, "Prick 5", "Glow", "Sparks"),
            new("markingthrust.foe", Sigil + "sword_thrust", PathInk.Gold, "streak", "tip"),
            new("markingthrust.b.soot", Sigil + "spawn_rift", PathInk.DarkSteel, "char", "glow", "licks", "embers"),
            new("markingthrust.b.core", Sigil + "sword_thrust", PathInk.Gold, "streak"),
            new("headsmansleap.primary", Hovl + "Spikes attack", PathInk.SteelGold, "Spikes", "Sparks", "SparksLong"),
            new("headsmansleap.foe", Toolkit + "Fire Impact", PathInk.Gold, "ImpactBigSparks"),
            new("headsmansleap.a.cut", Hovl + "Sword Slash 5", PathInk.SteelGold, "Sword Slash 5"),
            new("headsmansleap.b.streak", Sigil + "sword_thrust", PathInk.SteelGold, "streak"),
            new("headsmansleap.b.dust", Sigil + "gs_dust_wave", PathInk.Dust, "dust"),
            new("doomingblow.blade", Hovl + "Sword Slash 5", PathInk.Gold, "Sword Slash 5", "Trail", "Cut", "Sparks"),
            new("doomingblow.star", Toolkit + "Fire Impact", PathInk.Gold, "ImpactMark", "ImpactFlare", "ImpactSparks"),
            new("doomingblow.strand", Sigil + "regent_hexed", PathInk.Gold, "sigil"),
            new("doomingblow.a.mark", Sigil + "missile_hex", PathInk.Gold, "runes", "core"),
            new("doomingblow.spread", Sigil + "sword_thrust", PathInk.Gold, "streak"),
            new("doomingblow.b.mark", Sigil + "hex_cast", PathInk.Gold, "triangle"),
            new("doomingblow.b.cut", Hovl + "Sword Slash 5", PathInk.Gold, "Sword Slash 5", "Cut"),
            new("doomingblow.b.shaft", DarkFantasy + "FX_SunBeam_01", PathInk.Gold, "FX_SunBeam_01"),
            new("doomingblow.b.end", Toolkit + "Fire Impact", PathInk.Gold, "ImpactMark", "ImpactBigSparks", "ImpactFlare"),
            new("gravecircle.b.rim", Step8("zone_hex_t3"), PathInk.Gold, "runes", "rim", "runes2"),
            new("warcry.mouth", Hovl + "Prick 2", PathInk.Steel, "Prick 2", "SparksCore"),
            new("warcry.air", Hovl + "Prick 2", PathInk.Steel, "Trail"),
            new("warcry.base.arc", Sigil + "sword_thrust", PathInk.Steel, "streak"),
            new("warcry.foe", Sigil + "gs_dust_wave", PathInk.Dust, "dust"),
            new("warcry.a.flame", Toolkit + "Fire Muzzle Flash", PathInk.Blood, "FireMuzzleCone", "FireSparks"),
            new("warcry.b.mouth", Hovl + "Slash wave", PathInk.Steel, "Slash wave"),
            new("warcry.b.streaks", Hovl + "Slash wave", PathInk.SteelGold, "SlashPath", "SlashSparks"),
            new("warcry.b.dust", Sigil + "gs_dust_wave", PathInk.Dust, "dust"),
            new("gravequake.ground", Particles + "GroundCrack_Blast_01", PathInk.Keep, "FX_GroundCrack_01"),
            new("gravequake.spikes", Step8("bone_burst_t3"), PathInk.Keep, "main", "sides", "crack"),
            new("gravequake.foe", Particles + "Impact_Stone_01", PathInk.Dust, "FX_Impact_Dust_01"),
            new("gravequake.b.spikes", Step8("bone_burst_t3"), PathInk.Keep, "main", "sides"),
            new("gravequake.b.fall", Step8("bone_chips"), PathInk.Keep, "chips"),
        };

        static readonly System.Collections.Generic.Dictionary<string, PathLook> PathLooksByKey =
            PathLooks.ToDictionary(look => look.Key, StringComparer.Ordinal);

        static GameObject PreparePathLook(PathLook look, GameObject source, out int checkedRenderers)
        {
            if (!AssetDatabase.IsValidFolder(PathArtFolder))
                AssetDatabase.CreateFolder(Fx + "Knight", "PathRebuild");
            string stem = PathArtFolder + "/" + look.Key;
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var copy = (GameObject)PrefabUtility.InstantiatePrefab(source, preview);
                var materialsByPath = new System.Collections.Generic.Dictionary<string, Material>();
                foreach (var light in copy.GetComponentsInChildren<Light>(true)) light.enabled = false;
                foreach (var renderer in copy.GetComponentsInChildren<Renderer>(true))
                {
                    bool keep = look.Layers.Contains(renderer.name);
                    if (keep && renderer is ParticleSystemRenderer particleRenderer &&
                        particleRenderer.renderMode == ParticleSystemRenderMode.Mesh &&
                        particleRenderer.mesh && particleRenderer.mesh.name == "TriPoints")
                        keep = false;

                    renderer.enabled = keep;
                    if (renderer.TryGetComponent<ParticleSystem>(out var particle))
                    {
                        var trails = particle.trails;
                        trails.enabled = false;
                        if (!keep)
                        {
                            var emission = particle.emission;
                            emission.enabled = false;
                            var sub = particle.subEmitters;
                            sub.enabled = false;
                        }
                        else if (look.Key != "shatterblow.primary" && look.Key != "shatterblow.frozen" &&
                            look.Key != "gravequake.spikes")
                        {
                            var sub = particle.subEmitters;
                            sub.enabled = false;
                        }
                    }
                    if (!keep) continue;

                    // Some Hovl packs ship alternate active flags on retained child layers.
                    for (var node = renderer.transform; node != null; node = node.parent)
                    {
                        if (!node.gameObject.activeSelf) node.gameObject.SetActive(true);
                        if (node == copy.transform) break;
                    }
                    var materials = renderer.sharedMaterials;
                    // The particle renderer's second slot is reserved for trails.
                    int materialCount = renderer is ParticleSystemRenderer ? Math.Min(1, materials.Length) : materials.Length;
                    for (int i = 0; i < materialCount; i++)
                        materials[i] = CopyPathMaterial(look, materials[i], renderer.name, stem, materialsByPath);
                    renderer.sharedMaterials = materials;
                    if (particle && materialCount > 0 && look.Ink != PathInk.Keep &&
                        !materials[0].shader.name.StartsWith("Gravemarch/", StringComparison.Ordinal))
                        NeutralizeParticleInk(particle);
                }

                checkedRenderers = CheckPathTextures(look, copy);
                var prefab = PrefabUtility.SaveAsPrefabAsset(copy, stem + ".prefab");
                if (!prefab) throw new BuildFailedException($"Could not save Knight FX copy for {look.Key}.");
                return prefab;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        static Material CopyPathMaterial(PathLook look, Material source, string layer, string stem,
            System.Collections.Generic.Dictionary<string, Material> materialsByPath)
        {
            if (!source) throw new BuildFailedException($"Knight FX {look.Key}/{layer} has no material.");
            var ink = look.Ink == PathInk.SteelGold && layer is "SlashPath" or "SlashSparks" or "Hit" or "Flare"
                ? PathInk.Gold : look.Ink;
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long fileId);
            string path = $"{stem}_{guid}_{fileId}_{ink}.mat";
            if (materialsByPath.TryGetValue(path, out var cached)) return cached;
            var copy = new Material(source);
            if (source.shader.name == "Gravemarch/FX/Bone")
            {
                copy.shader = Require<Shader>(Fx + "Knight/GMFxKnightBone.shader");
                copy.SetTexture("_BoneGrain", Require<Texture>(Fx + "Textures/T_Noise.asset"));
            }
            else if (source.shader.name.StartsWith("AllIn1Vfx/", StringComparison.Ordinal))
            {
                copy.shader = Require<Shader>(ToolkitUrpShader);
                copy.renderQueue = source.renderQueue;
            }
            else if (!HasPathTexture(copy) && copy.HasTexture("_Albedo_Map"))
            {
                // Synty mesh shards keep their shipped URP shader, cutout and render state.
                var surface = source.name.Contains("Rock", StringComparison.Ordinal) ? "Stone1HSlit" : "Ice4lf";
                var skin = Require<Material>(HovlMaterials + surface + ".mat").GetTexture("_Albedo");
                copy.SetTexture("_Albedo_Map", skin);
            }
            if (ink != PathInk.Keep) TintPathMaterial(copy, ink);
            TuneReviewedPathMaterial(look.Key, layer, copy);

            var saved = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (saved)
            {
                copy.name = saved.name;
                EditorUtility.CopySerialized(copy, saved);
                EditorUtility.SetDirty(saved);
                AssetDatabase.SaveAssetIfDirty(saved);
                Object.DestroyImmediate(copy);
            }
            else
            {
                copy.name = System.IO.Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(copy, path);
                saved = copy;
            }
            materialsByPath.Add(path, saved);
            return saved;
        }

        // Keep catalogue regeneration in sync with the installed role materials.
        static void TuneReviewedPathMaterial(string key, string layer, Material material)
        {
            switch (key)
            {
                case "gravecircle.b.rim":
                    bool runes = layer is "runes" or "runes2";
                    material.SetTexture("_MainTex", Require<Texture>(Fx + (runes
                        ? "Textures/T_RegentMarks.asset" : "Textures/T_ShrineBand.asset")));
                    SetMaskInk(material, new Color(.53f, .39f, .20f),
                        new Color(.39f, .26f, .11f), new Color(.14f, .089f, .032f),
                        runes ? .56f : .76f, .65f);
                    material.SetFloat("_Cut", runes ? .12f : .23f);
                    material.SetFloat("_Soft", .24f);
                    material.SetFloat("_NoiseAmt", runes ? .50f : .85f);
                    material.SetFloat("_NoiseScale", 6f);
                    material.SetFloat("_MidAt", .07f);
                    material.SetFloat("_CoreAt", .42f);
                    material.SetFloat("_BandSoft", .14f);
                    material.SetFloat("_BodyClip", 1f);
                    material.SetFloat("_KnightMaxRise", .36f);
                    break;
                case "rimestomp.b.road":
                    material.shader = Require<Shader>(Fx + "Shaders/GMFxSprite.shader");
                    material.SetTexture("_MainTex", Require<Texture>("Assets/Synty/PNB_Core/Textures/IceWall_01 copy.png"));
                    SetMaskInk(material, new Color(.85f, .96f, 1f),
                        new Color(.28f, .56f, .79f), new Color(.084f, .24f, .40f), .89f, .90f);
                    material.SetFloat("_Cut", .10f);
                    material.SetFloat("_Soft", .10f);
                    material.SetFloat("_MidAt", .095f);
                    material.SetFloat("_CoreAt", .29f);
                    material.SetFloat("_BandSoft", .16f);
                    material.SetFloat("_NoiseAmt", .12f);
                    material.SetFloat("_NoiseScale", 3.2f);
                    break;
                case "harvest.a.drag":
                    material.SetColor("_AddColor", new Color(.46f, .065f, .079f, 1f));
                    material.SetFloat("_Opacity", .91f);
                    material.SetFloat("_Emission", .94f);
                    break;
                case "harvest.a.drops":
                    material.SetColor("_ColorCore", new Color(.39f, .071f, .075f));
                    material.SetColor("_ColorMid", new Color(.28f, .035f, .045f));
                    material.SetColor("_ColorEdge", new Color(.16f, .023f, .03f));
                    break;
                case "headsmansleap.a.cut":
                    material.shader = Require<Shader>(Fx + "Shaders/GMFxSprite.shader");
                    material.SetTexture("_MainTex", Require<Texture>(HovlTextures + "Slash3.png"));
                    SetMaskInk(material, new Color(1.02f, .75f, .35f),
                        new Color(.58f, .68f, .74f), new Color(.079f, .089f, .098f), .94f, .90f);
                    material.SetFloat("_Cut", .07f);
                    material.SetFloat("_Soft", .14f);
                    material.SetFloat("_MidAt", .14f);
                    material.SetFloat("_CoreAt", .79f);
                    material.SetFloat("_BandSoft", .09f);
                    material.SetFloat("_NoiseAmt", 0f);
                    break;
                case "headsmansleap.b.streak":
                    material.SetColor("_ColorCore", new Color(.62f, .70f, .74f));
                    material.SetColor("_ColorMid", new Color(.24f, .31f, .35f));
                    material.SetColor("_ColorEdge", new Color(.11f, .16f, .19f));
                    material.SetFloat("_Alpha", .74f);
                    break;
                case "headsmansleap.b.dust":
                    material.SetColor("_ColorCore", new Color(.42f, .35f, .28f));
                    material.SetColor("_ColorMid", new Color(.24f, .20f, .16f));
                    break;
                case "doomingblow.b.cut" when layer == "Sword Slash 5":
                    material.SetFloat("_Desaturation", 1f);
                    material.SetColor("_AddColor", new Color(.66f, .43f, .16f, .42f));
                    material.SetFloat("_Emission", 1.26f);
                    break;
                case "markingthrust.b.soot":
                    switch (layer)
                    {
                        case "char":
                            SetMaskInk(material, new Color(.027f, .025f, .021f),
                                new Color(.045f, .043f, .037f), new Color(.10f, .091f, .078f), .87f, .96f);
                            material.SetFloat("_Cut", .018f);
                            material.SetFloat("_Soft", .045f);
                            break;
                        case "glow":
                            SetMaskInk(material, new Color(.81f, .56f, .23f),
                                new Color(.34f, .20f, .064f), new Color(.087f, .06f, .029f), .75f, 0f);
                            material.SetFloat("_Cut", .26f);
                            material.SetFloat("_Soft", .12f);
                            break;
                        case "licks":
                            SetMaskInk(material, new Color(.74f, .51f, .21f),
                                new Color(.12f, .095f, .060f), new Color(.035f, .032f, .029f), .70f, .70f);
                            break;
                        case "embers":
                            SetMaskInk(material, new Color(.84f, .60f, .27f),
                                new Color(.54f, .35f, .12f), new Color(.22f, .13f, .05f), .82f, .12f);
                            break;
                    }
                    break;
                case "markingthrust.b.core":
                    material.SetColor("_ColorCore", new Color(1.48f, 1.04f, .38f));
                    material.SetColor("_ColorMid", new Color(.63f, .36f, .10f));
                    break;
                case "warcry.base.arc":
                    material.SetTexture("_MainTex", Require<Texture>(HovlTextures + "Trail71.png"));
                    SetMaskInk(material, new Color(.83f, .94f, 1f),
                        new Color(.43f, .58f, .69f), new Color(.14f, .22f, .31f), .72f, 0f);
                    material.SetFloat("_Cut", .015f);
                    material.SetFloat("_Soft", .09f);
                    material.SetFloat("_MidAt", .12f);
                    material.SetFloat("_CoreAt", .47f);
                    material.SetFloat("_BandSoft", .11f);
                    material.SetFloat("_NoiseAmt", .15f);
                    material.SetFloat("_NoiseScale", 3.4f);
                    break;
                case "warcry.a.flame":
                    material.DisableKeyword("SHAPEDEBUG_ON");
                    material.SetColor("_Color", new Color(.29f, .032f, .025f));
                    foreach (string field in new[] { "_ShapeColor", "_Shape2Color", "_Shape3Color",
                        "_ColorGradingDark", "_ColorGradingMiddle", "_ColorGradingLight" })
                        material.SetColor(field, new Color(.86f, .86f, .86f));
                    material.SetColor("_GlowColor", new Color(.12f, .015f, .012f));
                    break;
            }
        }

        static void SetMaskInk(Material material, Color core, Color mid, Color edge, float alpha, float blend)
        {
            material.SetColor("_ColorCore", core);
            material.SetColor("_ColorMid", mid);
            material.SetColor("_ColorEdge", edge);
            material.SetFloat("_Alpha", alpha);
            material.SetFloat("_Opaque", blend);
        }

        static void TintPathMaterial(Material material, PathInk ink)
        {
            Color hue = ink switch
            {
                PathInk.Gold => new(1f, .74f, .32f),
                PathInk.Frost => new(.71f, .86f, .96f),
                PathInk.Blood => new(.45f, .067f, .076f),
                PathInk.DarkSteel => new(.21f, .24f, .27f),
                PathInk.Dust => new(.68f, .58f, .45f),
                _ => new(.90f, .94f, .98f)
            };
            var shader = material.shader;
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                if (shader.GetPropertyType(i) != ShaderPropertyType.Color) continue;
                string field = shader.GetPropertyName(i);
                Color from = material.GetColor(field);
                float value = Mathf.Max(.12f, from.maxColorComponent);
                Color tint = hue * value;
                if (ink == PathInk.SteelGold && field is "_AddColor" or "_ColorMid" or "_ColorEdge")
                    tint = new Color(.90f, .64f, .26f) * value;
                tint.a = from.a;
                material.SetColor(field, tint);
            }
            if (shader.name == "Shader Graphs/HS_SwordSlash")
            {
                material.SetFloat("_Opacity", ink == PathInk.Blood ? .66f : .89f);
                material.SetFloat("_Emission", ink == PathInk.Blood ? .75f : 1.48f);
            }
            // The Toolkit's stock fire ramp carries saturated red in a texture.
            material.DisableKeyword("_COLORRAMP_ON");
            material.DisableKeyword("COLORRAMP_ON");
            material.DisableKeyword("COLORRAMPGRAD_ON");
        }

        static void NeutralizeParticleInk(ParticleSystem particle)
        {
            var main = particle.main;
            main.startColor = Neutral(main.startColor);
            var life = particle.colorOverLifetime;
            if (life.enabled) life.color = Neutral(life.color);
            var speed = particle.colorBySpeed;
            if (speed.enabled) speed.color = Neutral(speed.color);

            static ParticleSystem.MinMaxGradient Neutral(ParticleSystem.MinMaxGradient source)
            {
                static Color Value(Color color)
                {
                    float value = color.maxColorComponent;
                    return new Color(value, value, value, color.a);
                }

                static Gradient GradientValue(Gradient gradient)
                {
                    if (gradient == null) return new Gradient();
                    var keys = gradient.colorKeys;
                    for (int i = 0; i < keys.Length; i++) keys[i].color = Value(keys[i].color);
                    var result = new Gradient { mode = gradient.mode, colorSpace = gradient.colorSpace };
                    result.SetKeys(keys, gradient.alphaKeys);
                    return result;
                }

                return source.mode switch
                {
                    ParticleSystemGradientMode.Color => new ParticleSystem.MinMaxGradient(Value(source.color)),
                    ParticleSystemGradientMode.TwoColors => new ParticleSystem.MinMaxGradient(Value(source.colorMin), Value(source.colorMax)),
                    ParticleSystemGradientMode.TwoGradients => new ParticleSystem.MinMaxGradient(GradientValue(source.gradientMin), GradientValue(source.gradientMax)),
                    _ => new ParticleSystem.MinMaxGradient(GradientValue(source.gradient)) { mode = source.mode }
                };
            }
        }

        static bool HasPathTexture(Material material)
            => material && material.shader && material.GetTexturePropertyNames().Any(property =>
            {
                var texture = material.GetTexture(property);
                return texture && AssetDatabase.GetAssetPath(texture).StartsWith("Assets/", StringComparison.Ordinal);
            });

        static int CheckPathTextures(PathLook look, GameObject copy)
        {
            var layers = copy.GetComponentsInChildren<Renderer>(true).Where(renderer => renderer.enabled).ToArray();
            if (layers.Length == 0 || look.Layers.Any(name => layers.All(renderer => renderer.name != name)))
                throw new BuildFailedException($"Knight FX {look.Key} is missing a requested layer in {look.Source}.");
            foreach (var layer in layers)
            {
                var materials = layer.sharedMaterials;
                if (materials.Length == 0 || (layer is ParticleSystemRenderer
                    ? !HasPathTexture(materials[0])
                    : materials.Any(material => !HasPathTexture(material))))
                    throw new BuildFailedException($"Knight FX texture check failed for {look.Key}/{layer.name}.");
            }
            return layers.Length;
        }
    }
}
