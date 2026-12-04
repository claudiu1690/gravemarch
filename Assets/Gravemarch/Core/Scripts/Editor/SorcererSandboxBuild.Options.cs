using System;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Drawing = System.Drawing;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    public sealed partial class SorcererSandboxBuild
    {
        const string Options = "docs/shots/sorc_options";
        const string Tusk = "Assets/Gravemarch/FX/Meshes/M_BoneSpike_Main_a.asset";
        static readonly string[] SpikeOptions = {
            Tusk, "Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Bone_Rib_01.prefab",
            "Assets/Synty/PolygonDungeonRealms/Prefabs/Props/SM_Prop_HornSmall_01.prefab"
        };

        // Bake the comparison models' local transforms and centre the root at soil level.
        // Read the import data without requiring Read/Write on the pack FBX.
        static Mesh ComparisonMesh(string path)
        {
            var model=Load<GameObject>(path);
            var filter=model.GetComponentInChildren<MeshFilter>(true);
            var source=filter.sharedMesh;
            using var data=MeshUtility.AcquireReadOnlyMeshData(source);
            using var points=new NativeArray<Vector3>(source.vertexCount,Allocator.Temp);
            data[0].GetVertices(points);
            var vertices=points.ToArray();
            var transform=model.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            for (int i=0;i<vertices.Length;i++) vertices[i]=transform.MultiplyPoint3x4(vertices[i]);
            var bounds=new Bounds(vertices[0],Vector3.zero);
            foreach (var v in vertices) bounds.Encapsulate(v);
            var origin=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            for (int i=0;i<vertices.Length;i++) vertices[i]-=origin;
            var mesh=new Mesh { name=source.name, indexFormat=source.indexFormat, vertices=vertices };
            if (source.HasVertexAttribute(VertexAttribute.TexCoord0))
            {
                using var uv=new NativeArray<Vector2>(vertices.Length,Allocator.Temp);
                data[0].GetUVs(0,uv);
                mesh.SetUVs(0,uv);
            }
            mesh.subMeshCount=source.subMeshCount;
            for (int i=0;i<source.subMeshCount;i++)
            {
                using var indices=new NativeArray<int>((int)source.GetIndexCount(i),Allocator.Temp);
                data[0].GetIndices(indices,i);
                mesh.SetIndices(indices.ToArray(),source.GetTopology(i),i,false);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Material PropTemplate() => Load<Material>("Assets/Synty/PolygonDarkFantasy/Materials/Alts/PolygonDarkFantasy_01_A.mat");

        static Material SpikeFinish()
        {
            var finish = new Material(PropTemplate()) { name = "Grave Spikes ivory" };
            var map = new Texture2D(1,32,TextureFormat.RGBA32,false) { name = "Tusk root to tip", wrapMode = TextureWrapMode.Clamp };
            Color root = new Color32(102,88,70,255), body = new Color32(232,220,192,255), tip = new Color32(247,239,216,255);
            for (int y=0; y<32; y++)
            {
                float height = y/31f;
                map.SetPixel(0,y,Color.Lerp(Color.Lerp(root,body,Mathf.SmoothStep(0,1,height/.22f)),tip,
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,height))));
            }
            map.Apply(false,true);
            finish.SetTexture("_Albedo_Map",map);
            finish.SetFloat("_Normal_Amount",0);
            finish.SetFloat("_Enable_Emission",0);
            return finish;
        }

        [MenuItem("Gravemarch/Sorcerer/Render Spike Options")]
        public static void RenderSpikeOptions()
        {
            WithField((stage, camera) =>
            {
                var finish = SpikeFinish();
                try
                {
                    for (int i = 0; i < SpikeOptions.Length; i++)
                    {
                        var mesh = i == 0 ? Load<Mesh>(Tusk) : ComparisonMesh(SpikeOptions[i]);
                        var slots = i==0 ? new[]{finish} : Load<GameObject>(SpikeOptions[i]).GetComponentInChildren<MeshRenderer>(true).sharedMaterials;
                        var row = new GameObject("Spike row");
                        row.transform.SetParent(stage, false);
                        try
                        {
                            for (int n = 0; n < 7; n++)
                            {
                                var tooth = SorcererCatalogue.AddSpike(row.transform, mesh, slots[0], 1.35f + .12f * (n % 3));
                                tooth.GetComponent<MeshRenderer>().sharedMaterials=slots;
                                tooth.localPosition = new Vector3(n - 3, 0, (n - 3) * .28f);
                                tooth.localRotation = Quaternion.Euler(0, 74, 0);
                            }
                            BattleView(camera, stage, stage.position + Vector3.up * .7f);
                            Capture(camera, $"spikes_{i + 1}", 1920, 1080);
                        }
                        finally { Object.DestroyImmediate(row); if (i != 0) Object.DestroyImmediate(mesh); }
                    }
                }
                finally { Object.DestroyImmediate(finish); }
            });
        }

        // Hips 01 is the full skirt. Its authored hem is two centimetres above the sole.
        static readonly (int outfit, bool longSkirt, int beard, int hat, string label)[] WizardParts =
        {
            (1, true,  2, 0, "Floor-length robe and beard"),
            (2, false, 0, 0, "Fitted robe, bare head"),
            (3, true,  4, 0, "Padded robe, long skirt and beard"),
            (4, false, 0, 0, "Layered sleeves and open face"),
            (5, true,  0, 0, "Long skirt and uncovered hair"),
            (6, false, 4, 0, "Belted robe and beard"),
            (1, true,  2, 3, "Wide wizard hat, long robe and beard"),
            (5, false, 0, 5, "Pointed wizard hat and belted skirt")
        };

        [MenuItem("Gravemarch/Sorcerer/Render Wizard Options")]
        public static void RenderWizardOptions()
        {
            WithField((stage, camera) =>
            {
                var cat = stage.gameObject.AddComponent<SorcererCatalogue>();
                cat.staffGemShader = Load<Shader>("Assets/Gravemarch/Core/Scripts/Sandbox/SorcererStaff.shader");
                cat.socketMesh = SocketMesh();
                cat.headSeats = new Vector3[1];
                var staff = Load<GameObject>("Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Staff_05.prefab");
                cat.hasHeadGem = new[] { FindGem(staff, out cat.headSeats[0]) };
                using var sheet = new Drawing.Bitmap(1920, 1280);
                using var draw = Drawing.Graphics.FromImage(sheet);
                using var font = new Drawing.Font("Segoe UI", 20, Drawing.FontStyle.Regular, Drawing.GraphicsUnit.Pixel);
                draw.Clear(Drawing.Color.FromArgb(25, 23, 32));
                for (int i = 0; i < WizardParts.Length; i++)
                {
                    var (outfit, longSkirt, beard, hat, label) = WizardParts[i];
                    var parts = WizardPartsFor(outfit,longSkirt,beard,hat);
                    HeroBody body = null;
                    try
                    {
                        body = HeroBody.Create(stage, new HeroLook { masculine01 = 1, hair = 1 }, withSword: false);
                        GMCoreBuild.Grip(body.animator, out var palm, out _);
                        var set = new KnightLooks.Set {
                            name = label, sword = staff, rightPalm = palm, preset = RobePreset(2),

                            parts = parts.Values.Select(n => new KnightLooks.Part { prefab = Load<GameObject>(Parts + n + ".fbx"), sorcerer = true }).ToArray()
                        };
                        var idle = Library.AnimClip("s_idle_cast");
                        if (!idle) throw new BuildFailedException("RegisterSorcererCasts must supply s_idle_cast before rendering");
                        idle.SampleAnimation(body.animator.gameObject, idle.length * .35f);
                        body.DressWizardOption(cat, set);
                        var center = stage.position + Vector3.up * 1.06f;
                        FrontView(camera, body, stage);
                        string stem = $"wizard_{i + 1}";
                        Capture(camera, stem + "_front", 720, 864);
                        BattleView(camera, stage, center);
                        Capture(camera, stem + "_battle", 1920, 1080);
                        int x = i % 4 * 480, y = i / 4 * 640;
                        using var front = Drawing.Image.FromFile(Path.Combine(Options, stem + "_front.png"));
                        draw.DrawImage(front, x + 5, y, 470, 564);
                        draw.DrawString($"{i + 1}. Outfit {outfit:00}   |   Look 1 wood staff", font, Drawing.Brushes.Wheat, x + 10, y + 568);
                        draw.DrawString(label, font, Drawing.Brushes.WhiteSmoke, x + 10, y + 598);
                    }
                    finally { if (body) Object.DestroyImmediate(body.gameObject);  }
                }
                sheet.Save(Path.Combine(Options, "wizard_sheet.png"), Drawing.Imaging.ImageFormat.Png);
            });
        }

        static void WithField(Action<Transform, Camera> render)
        {
            Directory.CreateDirectory(Options);
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Gravemarch/World/Scenes/Battle_ColdHarrow.unity");
            bool asyncShaders = ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                var field = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<BattleMarkers>(true)).First();
                var root = new GameObject("Sorcerer review");
                SceneManager.MoveGameObjectToScene(root, scene);
                root.transform.SetPositionAndRotation(field.heroStart.position + field.heroStart.forward * 5, field.heroStart.rotation);
                var view = new GameObject("Review camera");
                view.transform.SetParent(root.transform, false);
                var camera = view.AddComponent<Camera>();
                camera.enabled = false;
                camera.scene = scene;
                camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
                camera.nearClipPlane = .08f;
                view.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
                camera.clearFlags=CameraClearFlags.Skybox;
                firstReviewFrame=true;
                render(root.transform, camera);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncShaders;
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static void FrontView(Camera camera, HeroBody figure, Transform stage)
        {
            // HeroBody uses generous animation culling bounds. Fit to the posed vertices
            // and the actual staff so a tall hat cannot push the boots out of the picture.
            var bounds = new Bounds(figure.transform.position, Vector3.zero);
            var baked = new Mesh();
            try
            {
                foreach (var skin in figure.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!skin.enabled) continue;
                    skin.BakeMesh(baked);
                    foreach (var vertex in baked.vertices) bounds.Encapsulate(skin.transform.TransformPoint(vertex));
                }
                foreach (var renderer in figure.Held.GetComponentsInChildren<MeshRenderer>())
                    bounds.Encapsulate(renderer.bounds);
            }
            finally { Object.DestroyImmediate(baked); }
            camera.fieldOfView = 30;
            var direction = stage.TransformDirection(new Vector3(.52f, .12f, 1)).normalized;
            var rot = Quaternion.LookRotation(-direction, Vector3.up);
            var right = rot * Vector3.right;
            var up = rot * Vector3.up;
            float Span(Vector3 axis) => Vector3.Dot(bounds.extents, new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z)));
            float halfHeight = Mathf.Max(Span(up), Span(right) * 864f / 720);
            float distance = Span(direction) + halfHeight * 1.08f / Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad / 2);
            camera.transform.SetPositionAndRotation(bounds.center + direction * distance, rot);
        }

        static void BattleView(Camera camera, Transform stage, Vector3 center)
        {
            var rotation = stage.rotation * Quaternion.Euler(50, 0, 0);
            camera.transform.SetPositionAndRotation(center - rotation * Vector3.forward * 22, rotation);
            camera.fieldOfView = 40;
        }

        static bool firstReviewFrame;
        static void Capture(Camera camera, string stem, int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) throw new BuildFailedException("URP camera capture unavailable");
                // The first URP request initializes the preview camera, scene lighting and streamed atlas mips.
                // Discard it and synchronize the GPU before reading the presentation frame.
                if (firstReviewFrame)
                {
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    RenderTexture.active=target;
                    pixels.ReadPixels(new Rect(0,0,width,height),0,0);
                    firstReviewFrame=false;
                }
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                if (stem.StartsWith("wizard_") || stem.StartsWith("palette_"))
                {
                    bool Broken()
                    {
                        var data=pixels.GetPixels32();
                        int red=0,black=0,samples=0;
                        for(int i=0;i<data.Length;i+=37)
                        {
                            var c=data[i]; samples++;
                            if(c.r>100 && c.r>2*c.g && c.r>2*c.b) red++;
                            if(c.r<7 && c.g<7 && c.b<7) black++;
                        }
                        return red>samples*.025f && black>samples*.12f;
                    }
                    if(Broken())
                    {
                        RenderPipeline.SubmitRenderRequest(camera,request); RenderTexture.active=target;
                        pixels.ReadPixels(new Rect(0,0,width,height),0,0);
                        if(Broken()) throw new BuildFailedException("Red cloth / black field render: "+stem);
                    }
                }
                File.WriteAllBytes(Path.Combine(Options, stem + ".png"), pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels);
            }
        }
    }
}
