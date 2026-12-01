using System;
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
        readonly MaterialPropertyBlock glowPaint = new();
        static readonly int GlowMid = Shader.PropertyToID("_ColorMid"), GlowEdge = Shader.PropertyToID("_ColorEdge");
        LineRenderer hiltBand, tipBand;
        GameObject source, model;
        RuneBladeGlow glow;
        bool measured;

        internal SwordView()
        {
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
            camera.allowMSAA = false;
            cameraObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            target = new RenderTexture(1280, 200, 24, RenderTextureFormat.ARGB32)
            {
                name = "Runes sword", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            camera.targetTexture = target;

            AddLight("Sword key light", new Vector3(-1.4f, 1.8f, -1.7f), new Color32(255, 228, 193, 255), 21);
            AddLight("Sword fill light", new Vector3(1, -.8f, -1.4f), new Color32(235, 231, 221, 255), 5);
        }

        void AddLight(string name, Vector3 at, Color color, float intensity)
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
        internal void Show(GameObject held, Vector3 grip)
        {
            if (!held || source == held) return;
            source = held;
            if (model)
            {
                model.SetActive(false);
                Destroy(model);
            }
            measured = RuneBladeGlow.Blade.Measure(held, grip, out var shape);
            if (!measured) return;

            // Copy the current mesh and finish only. Scripts and colliders stay with the real sword.
            model = Child("Greatsword model");
            var rotation = Quaternion.LookRotation(shape.face, Vector3.Cross(shape.face, shape.point - shape.pommel));
            model.transform.localRotation = Quaternion.Inverse(rotation);
            float length = Vector3.Distance(shape.pommel, shape.point);
            var center = (shape.pommel + shape.point) * .5f;
            model.transform.localPosition = -(model.transform.localRotation * center);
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
                part.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = original.sharedMaterials;
                renderer.renderingLayerMask = 2;
                original.GetPropertyBlock(block);
                renderer.SetPropertyBlock(block);
            }
            camera.transform.localPosition = new Vector3(0, 0, -5);
            camera.orthographicSize = Mathf.Max(length * .512f * target.height / target.width, shape.width * .53f);
            hiltBand = tipBand = null;
            glow = model.AddComponent<RuneBladeGlow>();
            glow.SetPreviewBlade(model, shape);
        }

        internal void Set(DomainRune hilt, DomainRune tip, RuneBladeGlow.Change change, float seconds)
        {
            if (glow) glow.SetRunes(hilt, tip, change, seconds);
        }

        internal void Draw()
        {
            if (!measured || !glow) return;
            glow.Draw(camera);
            if (!hiltBand) hiltBand = model.transform.Find("Hilt glow")?.GetComponent<LineRenderer>();
            if (!tipBand) tipBand = model.transform.Find("Tip glow")?.GetComponent<LineRenderer>();
            LiftGlow(hiltBand);
            LiftGlow(tipBand);
        }

        void LiftGlow(LineRenderer band)
        {
            if (!band || !band.enabled) return;
            // Dark Domains need more light to read against the preview steel. The
            // shared blade effect still drives the hue, blend and transitions.
            band.GetPropertyBlock(glowPaint);
            Color mid = glowPaint.GetColor(GlowMid);
            float lift = Mathf.Lerp(3.5f, 1, Mathf.InverseLerp(0, .53f, mid.maxColorComponent));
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
            if (target)
            {
                target.Release();
                Destroy(target);
            }
        }
    }
}
