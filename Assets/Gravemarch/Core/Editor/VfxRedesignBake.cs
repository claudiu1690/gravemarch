using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.FX;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Beat = Gravemarch.FX.VfxRedesignSequence.Beat;
using Motion = Gravemarch.FX.VfxRedesignSequence.Motion;
using Range = UnityEngine.Vector2;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    // VFX redesign (2026-12-09)
    public static partial class VfxRedesignBake
    {
        const string Fx = "Assets/Gravemarch/FX/";
        const string Root = Fx + "Redesign/";
        const string ResourcesFolder = Root + "Resources/VfxRedesign/";
        const string Toolkit = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/";
        const string Art = Toolkit + "Demo & Assets/";
        const string Fortress = "Assets/Synty/PolygonDarkFortress/";
        const string Blizzard = "Assets/Synty/PolygonParticleFX/Prefabs/FX_Blizzard_Snow_01.prefab";

        [MenuItem("Gravemarch/VFX/Bake 2026-12-09 Redesign")]
        public static void Bake()
        {
            Folder(ResourcesFolder);
            Folder(Root + "Materials");
            Folder(Root + "Meshes");
            BakeRunes();
            BakeBone();
            BakeBlood();
            BakeHex();
            BakeFrost();
            AssetDatabase.SaveAssets();
            Debug.Log("[VfxRedesignBake] Baked rune weapon and four Sigils into " + Root);
        }

        static void Folder(string path)
        {
            path = path.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            Folder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("VFX redesign source missing: " + path);
            return asset;
        }

        static T Write<T>(T draft, string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset)
            {
                AssetDatabase.CreateAsset(draft, path);
                return draft;
            }
            EditorUtility.CopySerialized(draft, asset);
            EditorUtility.SetDirty(asset);
            Object.DestroyImmediate(draft);
            return asset;
        }

        static Color Ink(uint hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        static Texture Texture(string path) => Load<Texture>(Art + "Textures/" + path + ".png");
        static Material Pack(string name) => Load<Material>(Art + "Demo/Materials/" + name + ".mat");
        static Material Save(Material material, string name)
        {
            material.name = name;
            return Write(material, Root + "Materials/" + name + ".mat");
        }

        static Material Copy(string name, string source, Action<Material> adjust = null)
        {
            var material = new Material(Pack(source));
            adjust?.Invoke(material);
            return Save(material, name);
        }

        static Material AllInOne() => new(Load<Shader>(Toolkit + "Shaders/AllIn1Vfx.shader"));

        static void Blend(Material material, bool additive)
        {
            material.DisableKeyword("ADDITIVECONFIG_ON");
            material.DisableKeyword("PREMULTIPLYCOLOR_ON");
            material.DisableKeyword("PREMULTIPLYALPHA_ON");
            material.SetFloat("_SrcMode", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstMode", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0);
            material.SetFloat("_CullingOption", 0);
        }

        static void Grade(Material material, Color low, Color mid, Color high)
        {
            foreach (string keyword in new[] { "HSV_ON", "COLORRAMP_ON", "COLORRAMPGRAD_ON", "COLORRAMPTEX_ON" })
                material.DisableKeyword(keyword);
            material.EnableKeyword("COLORGRADING_ON");
            material.SetColor("_Color", Color.white);
            material.SetColor("_ColorGradingDark", low);
            material.SetColor("_ColorGradingMiddle", mid);
            material.SetColor("_ColorGradingLight", high);
        }

        static void Erode(Material material)
        {
            material.EnableKeyword("FADE_ON");
            material.EnableKeyword("ALPHAFADEINPUTSTREAM_ON");
            material.SetTexture("_FadeTex", Texture("Noise/Noise11"));
            material.SetFloat("_FadeAmount", -.1f);
            material.SetFloat("_FadeTransition", .18f);
        }

        static Material Sprite(string name, string image, bool additive = false, bool erosion = false)
        {
            var material = AllInOne();
            material.SetTexture("_MainTex", Texture(image));
            Blend(material, additive);
            material.EnableKeyword("PREMULTIPLYCOLOR_ON");
            if (erosion) Erode(material);
            return Save(material, name);
        }

        // Iteration 2 (2026-12-09): soft, textured ground stains instead of banded paint. Alpha follows the
        // mask's own gradient (wide _Soft), the colour bands blend widely, and a noise breaks the fill up.
        static Material GroundMaterial(string name, string image, uint dark, uint middle, uint core,
            float soft = .55f, float noise = .45f)
        {
            var material = new Material(Load<Shader>(Fx + "Shaders/GMFxGround.shader"));
            material.SetTexture("_MainTex", Texture(image));
            material.SetTexture("_NoiseTex", Texture("Noise/Noise10"));
            material.SetFloat("_NoiseScale", 2.3f);
            material.SetFloat("_NoiseAmt", noise);
            material.SetColor("_ColorEdge", Ink(dark));
            material.SetColor("_ColorMid", Ink(middle));
            material.SetColor("_ColorCore", Ink(core));
            material.SetFloat("_Cut", 0f);
            material.SetFloat("_MidAt", .12f);
            material.SetFloat("_CoreAt", .42f);
            material.SetFloat("_BandSoft", .30f);
            material.SetFloat("_Opaque", 1f);
            material.SetFloat("_Soft", soft);
            material.SetFloat("_BodyClip", 1f);
            return Save(material, name);
        }

        // A multiply stain: darkens and tints the lit ground under it instead of painting over it.
        static Material Stain(string name, string image, uint dark, uint middle, uint core, float soft = .55f, float noise = .45f)
        {
            var material = GroundMaterial(name, image, dark, middle, core, soft, noise);
            material.SetFloat("_Multiply", 1f);
            material.SetFloat("_SrcBlend", (float)BlendMode.DstColor);
            material.SetFloat("_DstBlend", (float)BlendMode.Zero);
            return material;
        }

        static ParticleSystem System(GameObject root, string name, Material material, int count,
            Range life, Range size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            Configure(ps, count, life, size);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.minParticleSize = 0f;
            renderer.maxParticleSize = 5f;
            return ps;
        }

        static void Configure(ParticleSystem ps, int count, Range life, Range size)
        {
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 4f;
            main.startDelay = 0f;
            main.startLifetime = RandomRange(life);
            main.startSize3D = false;
            main.startSize = RandomRange(size);
            main.startSpeed = 0f;
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.stopAction = ParticleSystemStopAction.None;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = count;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
        }

        static ParticleSystem.MinMaxCurve RandomRange(Range range) => range.x == range.y ? new(range.x) : new(range.x, range.y);
        static Range Fixed(float value) => new(value, value);
        static AnimationCurve Curve(params Keyframe[] keys) => new(keys);
        static Keyframe K(float t, float value) => new(t, value);
        static Gradient Gradient(Color from, Color to, params GradientAlphaKey[] alpha)
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(from, 0), new GradientColorKey(to, 1) }, alpha);
            return gradient;
        }
        static GradientAlphaKey A(float t, float alpha) => new(alpha, t);

        static void Colour(ParticleSystem ps, Color from, Color to, params GradientAlphaKey[] alpha)
        {
            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            colour.color = Gradient(from, to, alpha);
        }

        static void Size(ParticleSystem ps, AnimationCurve curve)
        {
            var module = ps.sizeOverLifetime;
            module.enabled = true;
            module.size = new ParticleSystem.MinMaxCurve(1f, curve);
        }

        static void SizeAxes(ParticleSystem ps, Vector3 size, AnimationCurve x, AnimationCurve y, AnimationCurve z)
        {
            var main = ps.main;
            main.startSize3D = true;
            main.startSizeX = size.x;
            main.startSizeY = size.y;
            main.startSizeZ = size.z;
            var module = ps.sizeOverLifetime;
            module.enabled = true;
            module.separateAxes = true;
            module.x = new ParticleSystem.MinMaxCurve(1f, x);
            module.y = new ParticleSystem.MinMaxCurve(1f, y);
            module.z = new ParticleSystem.MinMaxCurve(1f, z);
        }

        static AnimationCurve One() => Curve(K(0, 1), K(1, 1));

        static void Sheet(ParticleSystem ps, int x = 2, int y = 2)
        {
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = x;
            sheet.numTilesY = y;
            sheet.frameOverTime = 0f;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, .99999f);
        }

        static void ErosionStream(ParticleSystem ps, float end)
        {
            var custom = ps.customData;
            custom.enabled = true;
            custom.SetMode(ParticleSystemCustomData.Custom1, ParticleSystemCustomDataMode.Vector);
            custom.SetVectorComponentCount(ParticleSystemCustomData.Custom1, 2);
            custom.SetVector(ParticleSystemCustomData.Custom1, 1,
                new ParticleSystem.MinMaxCurve(1f, Curve(K(0, 1), K(.40f, 1), K(1, 1f - end))));
            ps.GetComponent<ParticleSystemRenderer>().SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV, ParticleSystemVertexStream.Custom1XY
            });
        }

        static void Stretch(ParticleSystem ps, float length)
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = length;
            r.velocityScale = 0f;
            r.cameraVelocityScale = 0f;
        }

        static void Meshes(ParticleSystem ps, params Mesh[] meshes)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.SetMeshes(meshes);
            renderer.enableGPUInstancing = true;
        }

        static Mesh Normalize(Mesh source, string name, Quaternion rotation, bool upright)
        {
            var copy = Object.Instantiate(source);
            copy.name = name;
            var points = copy.vertices;
            var normals = copy.normals;
            var tangents = copy.tangents;
            for (int i = 0; i < points.Length; i++) points[i] = rotation * points[i];
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (var point in points) bounds.Encapsulate(point);
            Vector3 scale;
            Vector3 origin = bounds.center;
            if (upright)
            {
                origin.y = bounds.min.y;
                scale = new Vector3(1f / bounds.extents.x, 1f / bounds.size.y, 1f / bounds.extents.z);
            }
            else scale = Vector3.one / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            for (int i = 0; i < points.Length; i++) points[i] = Vector3.Scale(points[i] - origin, scale);
            for (int i = 0; i < normals.Length; i++)
                normals[i] = Vector3.Scale(rotation * normals[i], new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z)).normalized;
            for (int i = 0; i < tangents.Length; i++)
            {
                var tangent = Vector3.Scale(rotation * (Vector3)tangents[i], scale).normalized;
                tangents[i] = new Vector4(tangent.x, tangent.y, tangent.z, tangents[i].w);
            }
            copy.vertices = points;
            copy.normals = normals;
            copy.tangents = tangents;
            copy.RecalculateBounds();
            return Write(copy, Root + "Meshes/" + name + ".asset");
        }

        static Mesh FortressMesh(string name)
        {
            var mesh = AssetDatabase.LoadAllAssetsAtPath(Fortress + "Models/" + name + ".fbx").OfType<Mesh>().FirstOrDefault();
            if (!mesh) throw new InvalidOperationException("VFX redesign mesh missing: " + name);
            return Normalize(mesh, name, Quaternion.identity, false);
        }

        static Material FortressMaterial(string name) => Load<GameObject>(Fortress + "Prefabs/Props/" + name + ".prefab")
            .GetComponentInChildren<MeshRenderer>(true).sharedMaterial;

        static void Spin(ParticleSystem ps, float min, float max)
        {
            var main = ps.main;
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
            var spin = ps.rotationOverLifetime;
            spin.enabled = spin.separateAxes = true;
            var rate = new ParticleSystem.MinMaxCurve(min * Mathf.Deg2Rad, max * Mathf.Deg2Rad);
            spin.x = spin.y = spin.z = rate;
        }

        static void Trail(ParticleSystem ps, Material material, float life, float width, Color ink)
        {
            var trail = ps.trails;
            trail.enabled = true;
            trail.lifetime = life;
            trail.dieWithParticles = false;
            trail.worldSpace = true;
            trail.inheritParticleColor = false;
            trail.sizeAffectsLifetime = trail.sizeAffectsWidth = false;
            trail.widthOverTrail = new ParticleSystem.MinMaxCurve(width, Curve(K(0, 1), K(1, .08f)));
            trail.colorOverTrail = Gradient(ink, ink, A(0, .50f), A(1, 0));
            ps.GetComponent<ParticleSystemRenderer>().trailMaterial = material;
        }

        static void Drag(ParticleSystem ps, float gravity, float drag)
        {
            var main = ps.main; main.gravityModifier = gravity;
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = drag > 0;
            limit.limit = 1000f;
            limit.drag = drag;
        }

        static Beat At(ParticleSystem ps, int count, float delay, Motion motion = Motion.Static,
            Range annulus = default, Range height = default, Range speed = default, Range lift = default)
            => new() { system = ps, count = count, delay = delay, motion = motion, inner = annulus.x,
                outer = annulus.y, height = height, speed = speed, lift = lift };

        static Beat Decal(GameObject root, string name, Material material, float delay, float radius,
            float grow, float hold, float fade, float opacity, float startRadius = 0f, int count = 1)
        {
            float life = hold + fade;
            var ps = System(root, name, material, count, Fixed(life), Fixed(radius * 2f));
            Meshes(ps, Load<Mesh>(Fx + "Meshes/M_DecalCube.asset"));
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.enableGPUInstancing = false;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV, ParticleSystemVertexStream.Center
            });
            var spread = Curve(K(0, startRadius / radius), K(grow / life, 1), K(1, 1));
            SizeAxes(ps, new Vector3(radius * 2, 1.6f, radius * 2), spread, One(), spread);
            Colour(ps, Color.white, Color.white, A(0, 0), A(Mathf.Min(.05f, grow) / life, opacity),
                A(hold / life, opacity), A(1, 0));
            return new Beat { system = ps, count = count, delay = delay, yaw = true, height = Fixed(.04f) };
        }

        static void Prefab(string key, string name, Action<GameObject> configure)
        {
            var root = new GameObject(name);
            try
            {
                configure(root);
                if (!PrefabUtility.SaveAsPrefabAsset(root, ResourcesFolder + key + ".prefab"))
                    throw new InvalidOperationException("Could not save VFX redesign prefab " + key);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void Sequence(string key, float lifetime, Func<GameObject, IEnumerable<Beat>> layers)
        {
            Prefab(key, "FX_Sigil_" + key, root =>
            {
                var sequence = root.AddComponent<VfxRedesignSequence>();
                sequence.beats = layers(root).ToArray();
                sequence.lifetime = lifetime;
            });
        }
    }
}
