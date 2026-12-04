using System;
using System.Collections.Generic;
using Gravemarch.Core;
using Gravemarch.FX;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public sealed partial class GMRunesScreen
{
    sealed class SwordView : IDisposable
    {
        const int StageLayer = 30;
        readonly GameObject stage;
        readonly Camera camera;
        readonly RenderTexture target;
        readonly Light gleam, hiltLight, tipLight;
        readonly GMMenuDressingArt art;
        float bladeLength;
        readonly MaterialPropertyBlock glowPaint = new();
        readonly List<Mesh> previewMeshes = new();
        static readonly int GlowMid = Shader.PropertyToID("_ColorMid"), GlowEdge = Shader.PropertyToID("_ColorEdge");
        LineRenderer hiltBand, tipBand;
        GameObject source, model;
        RuneBladeGlow glow;
        bool measured;

        internal SwordView(GMMenuDressingArt art)
        {
            this.art = art;
            stage = new GameObject("Runes sword stage") { layer = StageLayer };
            DontDestroyOnLoad(stage);
            stage.transform.position = new Vector3(0, -3000, 0);
            var cameraObject = Child("Sword camera");
            camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << StageLayer;
            camera.orthographic = true;
            camera.nearClipPlane = .03f;
            camera.farClipPlane = 12;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            cameraObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            target = new RenderTexture(1800, 280, 24, RenderTextureFormat.ARGB32)
            {
                name = "Runes sword", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 4
            };
            camera.targetTexture = target;

            AddLight("Sword key light", new Vector3(-1.1f, 1.35f, -2.15f), new Color32(255, 228, 193, 255), 2.5f);
            AddLight("Sword fill light", new Vector3(1, -.8f, -2.45f), new Color32(171, 197, 221, 255), .8f);
            AddLight("Sword rim light", new Vector3(.3f, -.9f, 1.15f), new Color32(143, 163, 184, 255), 3.2f);
            gleam = AddLight("Sword specular pass", Vector3.zero, new Color32(235, 223, 199, 255), 0);
            gleam.range = .43f;
            gleam.enabled = false;
            hiltLight = AddLight("Hilt rune colour", Vector3.zero, Color.white, .65f);
            tipLight = AddLight("Tip rune colour", Vector3.zero, Color.white, .65f);
            hiltLight.range = tipLight.range = .87f;
            hiltLight.enabled = tipLight.enabled = false;
        }

        Light AddLight(string name, Vector3 at, Color color, float intensity)
        {
            var go = Child(name);
            go.transform.localPosition = at;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = 8;
            light.cullingMask = camera.cullingMask;
            light.renderingLayerMask = 2;
            go.AddComponent<UniversalAdditionalLightData>().renderingLayers = 2;
            return light;
        }

        GameObject Child(string name)
        {
            var go = new GameObject(name) { layer = StageLayer };
            go.transform.SetParent(stage.transform, false);
            return go;
        }

        internal void Attach(RawImage image) => image.texture = target;
        internal void Visible(bool on)
        {
            if (stage) stage.SetActive(on);
        }
        internal bool ShowsStaff => model && source && lastStaff;
        internal void HideModel()
        {
            if (model && model.activeSelf) model.SetActive(false);
            source = null;
            measured = false;
        }
        bool lastStaff;
        DomainRune lastHead, lastShaft;
        internal void ShowStaff(HeroBody hero, DomainRune head, DomainRune shaft)
        {
            if (source == hero.Held && lastHead == head && lastShaft == shaft) return;
            if (model) { model.SetActive(false); Destroy(model); }
            ReleaseMeshes();
            hiltBand = tipBand = null;
            gleam.enabled = hiltLight.enabled = tipLight.enabled = false;
            lastStaff = true;
            lastHead=head; lastShaft=shaft; source=hero.Held;
            model=UnityEngine.Object.Instantiate(source,stage.transform,false);
            HeroBody.AnimateStaffPreview(model);
            var t=model.transform;
            t.localRotation=Quaternion.Euler(0,0,-90);
            t.localScale=source.transform.lossyScale;
            t.localPosition=Vector3.zero;
            var shaftSocket = t.Find("Shaft socket");
            var shaftStone = shaftSocket ? shaftSocket.Find("Shaft rune stone") : null;
            if (shaftStone) shaftStone.gameObject.SetActive(shaft != null);
            var bounds=new Bounds();
            bool first=true;
            foreach(var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                if(first){bounds=r.bounds;first=false;}else bounds.Encapsulate(r.bounds);
                var paint=new MaterialPropertyBlock();
                r.GetPropertyBlock(paint);
                bool stone=shaftSocket && r.transform.IsChildOf(shaftSocket);
                var rune=stone?shaft:head;
                var ink=SorcererFx.Palette(rune);
                paint.SetColor("_Gem",rune!=null?ink.body:SorcererFx.RGB(0x1F6F60));
                paint.SetColor("_Edge",rune!=null?ink.edge:SorcererFx.RGB(0x1F6F60));
                r.SetPropertyBlock(paint);
            }
            t.position+=stage.transform.position-bounds.center;
            foreach(var child in t.GetComponentsInChildren<Transform>(true)) child.gameObject.layer=StageLayer;
            foreach(var r in t.GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask=2;
            camera.transform.localPosition=new Vector3(0,0,-5);
            camera.orthographicSize=Mathf.Max(bounds.size.x*.53f*target.height/target.width,bounds.size.y*.55f);
            glow=null; measured=true;
        }
        internal void Show(GameObject held, Vector3 grip)
        {
            if (!held || source == held) return;
            lastStaff = false;
            source = held;
            if (model)
            {
                model.SetActive(false);
                Destroy(model);
            }
            ReleaseMeshes();
            measured = RuneBladeGlow.Blade.Measure(held, grip, out var shape);
            if (!measured) return;

            // Copy the equipped meshes and their live battle materials without running gameplay components.
            model = Child("Greatsword model");
            Vector3 lengthwise = shape.point - shape.pommel;
            var rotation = Quaternion.LookRotation(shape.face, Vector3.Cross(shape.face, lengthwise));
            model.transform.localRotation = Quaternion.Inverse(rotation);
            bladeLength = KnightLooks.HeldLength;
            float previewScale = bladeLength / lengthwise.magnitude;
            model.transform.localScale = Vector3.one * previewScale;
            var center = (shape.pommel + shape.point) * .5f;
            model.transform.localPosition = -(model.transform.localRotation * center) * previewScale;
            var block = new MaterialPropertyBlock();
            foreach (var mesh in held.GetComponentsInChildren<MeshFilter>())
            {
                var original = mesh.GetComponent<MeshRenderer>();
                if (!original || !original.enabled || !mesh.sharedMesh) continue;
                var part = new GameObject(mesh.name) { layer = StageLayer };
                part.transform.SetParent(model.transform, false);
                part.transform.localPosition = held.transform.InverseTransformPoint(mesh.transform.position);
                part.transform.localRotation = Quaternion.Inverse(held.transform.rotation) * mesh.transform.rotation;
                var scale = held.transform.lossyScale;
                var meshScale = mesh.transform.lossyScale;
                part.transform.localScale = new Vector3(meshScale.x / scale.x, meshScale.y / scale.y, meshScale.z / scale.z);
                part.AddComponent<MeshFilter>().sharedMesh = SmoothPreview(mesh.sharedMesh);
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = original.sharedMaterials;
                renderer.renderingLayerMask = 2;
                original.GetPropertyBlock(block);
                renderer.SetPropertyBlock(block);
            }
            camera.transform.localPosition = new Vector3(0, 0, -5);
            camera.orthographicSize = Mathf.Max(bladeLength * .515f * target.height / target.width, shape.width * previewScale * .53f);
            hiltBand = tipBand = null;
            glow = model.AddComponent<RuneBladeGlow>();
            glow.SetPreviewBlade(model, shape);
        }

        Mesh SmoothPreview(Mesh sourceMesh)
        {
            var baked = art.SwordPreview(sourceMesh);
            if (baked) return baked;
            if (!sourceMesh.isReadable) return sourceMesh;
            var copy = Instantiate(sourceMesh);
            previewMeshes.Add(copy);
            SmoothSwordNormals(copy);
            return copy;
        }

        void ReleaseMeshes()
        {
            foreach (var mesh in previewMeshes) Destroy(mesh);
            previewMeshes.Clear();
        }

        internal void Set(DomainRune hilt, DomainRune tip, RuneBladeGlow.Change change, float seconds)
        {
            if (glow) glow.SetRunes(hilt, tip, change, seconds);
            bool paired = hilt != null && tip != null;
            float power = paired ? .06f : .25f;
            Illuminate(hiltLight, hilt, -.08f, power);
            Illuminate(tipLight, tip, .31f, power);
        }

        void Illuminate(Light light, DomainRune rune, float at, float power)
        {
            light.enabled = rune != null;
            if (!light.enabled) return;
            light.intensity = power;
            light.color = Color.Lerp(GMFxWeaponHook.RuneTint(rune.Domain), GMMenuStyle.DomainInk(rune.Domain), .22f);
            light.transform.localPosition = new Vector3(bladeLength * at, 0, -.45f);
        }

        internal void Draw()
        {
            if (!measured || !glow) return;
            glow.Draw(camera);
            float pass = Time.unscaledTime % 8f / .9f;
            gleam.enabled = pass < 1;
            if (gleam.enabled)
            {
                gleam.transform.localPosition = new Vector3(Mathf.Lerp(-bladeLength / 2, bladeLength / 2, pass), .16f, -.37f);
                gleam.intensity = .55f * Mathf.Sin(Mathf.PI * pass);
            }
            if (!hiltBand) hiltBand = model.transform.Find("Hilt glow")?.GetComponent<LineRenderer>();
            if (!tipBand) tipBand = model.transform.Find("Tip glow")?.GetComponent<LineRenderer>();
            LiftGlow(hiltBand);
            LiftGlow(tipBand);
        }

        void LiftGlow(LineRenderer band)
        {
            if (!band || !band.enabled) return;
            // Dark Domains need more light to read against the preview steel.
            band.GetPropertyBlock(glowPaint);
            Color mid = glowPaint.GetColor(GlowMid);
            float lift = Mathf.Lerp(1.35f, 1, Mathf.InverseLerp(0, .53f, mid.maxColorComponent));
            glowPaint.SetColor(GlowMid, mid * lift);
            glowPaint.SetColor(GlowEdge, glowPaint.GetColor(GlowEdge) * lift);
            band.SetPropertyBlock(glowPaint);
        }

        public void Dispose()
        {
            // Unity can destroy the persistent preview stage before the UI during shutdown.
            if (camera) camera.targetTexture = null;
            Visible(false);
            Destroy(stage);
            ReleaseMeshes();
            if (target)
            {
                target.Release();
                Destroy(target);
            }
        }
    }

    internal static void SmoothSwordNormals(Mesh copy)
    {
        var vertices = copy.vertices;
        var normals = copy.normals;
        if (normals.Length != vertices.Length)
        {
            copy.RecalculateNormals();
            normals = copy.normals;
        }
        var faces = new Dictionary<Vector3, List<Vector3>>();
        var triangles = copy.triangles;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            var a = vertices[triangles[i]];
            var b = vertices[triangles[i + 1]];
            var c = vertices[triangles[i + 2]];
            var normal = Vector3.Cross(b - a, c - a).normalized;
            AddFace(a, normal);
            AddFace(b, normal);
            AddFace(c, normal);
        }
        // Include split UV vertices, while leaving edges sharper than 60 degrees intact.
        for (int i = 0; i < vertices.Length; i++)
        {
            if (!faces.TryGetValue(vertices[i], out var adjacent)) continue;
            Vector3 sum = Vector3.zero;
            foreach (var normal in adjacent)
                if (Vector3.Dot(normals[i], normal) >= .5f) sum += normal;
            if (sum.sqrMagnitude > 0) normals[i] = sum.normalized;
        }
        copy.normals = normals;
        if (copy.uv.Length == vertices.Length) copy.RecalculateTangents();

        void AddFace(Vector3 at, Vector3 normal)
        {
            if (!faces.TryGetValue(at, out var adjacent)) faces[at] = adjacent = new List<Vector3>();
            if (!adjacent.Contains(normal)) adjacent.Add(normal);
        }
    }
}
