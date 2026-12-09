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
        readonly Light gleam;
        float bladeLength, faceZ;
        GameObject source, model;
        RuneBladeGlow glow;
        bool measured;

        internal SwordView()
        {
            stage = new GameObject("Runes sword stage") { layer = StageLayer };
            DontDestroyOnLoad(stage);
            stage.transform.position = new Vector3(0, -3000, 0);
            var cameraObject = Child("Sword camera");
            cameraObject.transform.localPosition = new Vector3(0, 0, -5);
            camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << StageLayer;
            camera.orthographic = true;
            camera.nearClipPlane = .03f;
            camera.farClipPlane = 12;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.SetRenderer(0); // PC Forward+ and mobile Forward both use renderer slot zero.
            cameraData.renderPostProcessing = false;
            cameraData.volumeLayerMask = 0;
            cameraData.requiresColorOption = CameraOverrideOption.Off;
            target = new RenderTexture(1800, 280, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "Runes sword", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 4
            };
            camera.targetTexture = target;

            AddLight("Weapon key light", new Vector3(-.9f, .95f, -1.4f), new Color32(255, 232, 205, 255), 4.5f);
            AddLight("Weapon fill light", new Vector3(.8f, -.6f, -1.1f), new Color32(171, 197, 221, 255), .75f);
            AddLight("Weapon rim light", new Vector3(.6f, .4f, .65f), new Color32(157, 189, 226, 255), 4f);
            gleam = AddLight("Sword specular pass", Vector3.zero, new Color32(235, 223, 199, 255), 0);
            gleam.range = .43f;
            gleam.enabled = false;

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
            light.shadows = LightShadows.None;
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
        // VFX redesign (2026-12-09)
        internal void ShowStaff(HeroBody hero, DomainRune head, DomainRune shaft,
            RuneBladeGlow.Change change = RuneBladeGlow.Change.Preview, float seconds = 0f)
        {
            if (source != hero.Held || !lastStaff)
            {
                if (model) { model.SetActive(false); Destroy(model); }
                gleam.enabled = false;
                lastStaff = true;
                source = hero.Held;
                model = Instantiate(source, stage.transform, false);
                var t = model.transform;
                t.localRotation = Quaternion.Euler(0, 0, -90);
                t.localScale = source.transform.lossyScale;
                t.localPosition = Vector3.zero;
                var shaftSocket = t.Find("Shaft socket");
                var headSocket = t.Find("Head socket");
                var bounds = new Bounds();
                bool first = true;
                foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!r.enabled) continue;
                    if (first) bounds = r.bounds;
                    else bounds.Encapsulate(r.bounds);
                    first = false;
                }
                t.position += stage.transform.position - bounds.center;
                faceZ = stage.transform.position.z - bounds.extents.z;
                foreach (var child in t.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = StageLayer;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask = 2;
                camera.orthographicSize = Mathf.Max(bounds.size.x * .53f * target.height / target.width, bounds.size.y * .60f);
                glow = model.GetComponent<RuneBladeGlow>();
                measured = headSocket && shaftSocket;
                if (measured)
                {
                    if (!glow) glow = model.AddComponent<RuneBladeGlow>();
                    glow.SetPreviewStaff(model, shaftSocket, headSocket);
                }
                else if (glow) glow.enabled = false;
                PaintStaff(head, shaft);
            }
            else if (head != lastHead || shaft != lastShaft) PaintStaff(head, shaft);
            if (glow) glow.SetRunes(shaft, head, StaffChange(change), seconds);
        }

        static RuneBladeGlow.Change StaffChange(RuneBladeGlow.Change change) => change switch
        {
            RuneBladeGlow.Change.SeatHilt => RuneBladeGlow.Change.SeatTip,
            RuneBladeGlow.Change.SeatTip => RuneBladeGlow.Change.SeatHilt,
            RuneBladeGlow.Change.RemoveHilt => RuneBladeGlow.Change.RemoveTip,
            RuneBladeGlow.Change.RemoveTip => RuneBladeGlow.Change.RemoveHilt,
            _ => change
        };

        void PaintStaff(DomainRune head, DomainRune shaft)
        {
            lastHead = head;
            lastShaft = shaft;
            var shaftSocket = model.transform.Find("Shaft socket");
            var shaftStone = shaftSocket ? shaftSocket.Find("Shaft rune stone") : null;
            if (shaftStone) shaftStone.gameObject.SetActive(shaft != null);
            var paint = new MaterialPropertyBlock();
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled) continue;
                r.GetPropertyBlock(paint);
                var rune = shaftSocket && r.transform.IsChildOf(shaftSocket) ? shaft : head;
                var ink = SorcererFx.Palette(rune);
                paint.SetColor("_Gem", rune != null ? ink.body : SorcererFx.RGB(0x1F6F60));
                paint.SetColor("_Edge", rune != null ? ink.edge : SorcererFx.RGB(0x1F6F60));
                r.SetPropertyBlock(paint);
            }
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
            measured = RuneBladeGlow.Blade.Measure(held, grip, out var shape);
            if (!measured) return;

            // Copy the equipped meshes and their live battle materials without running gameplay components.
            model = Child("Greatsword model");
            Vector3 lengthwise = shape.point - shape.pommel;
            var rotation = Quaternion.LookRotation(shape.face, Vector3.Cross(shape.face, lengthwise));
            model.transform.localRotation = Quaternion.Euler(-8, 0, 0) * Quaternion.Inverse(rotation);
            bladeLength = KnightLooks.HeldLength;
            float previewScale = bladeLength / lengthwise.magnitude;
            model.transform.localScale = Vector3.one * previewScale;
            var center = (shape.pommel + shape.point) * .5f;
            model.transform.localPosition = -(model.transform.localRotation * center) * previewScale;
            var block = new MaterialPropertyBlock();
            faceZ = stage.transform.position.z;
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
                // Keep the shipped vertex streams, including the atlas UVs used by the vendor shader.
                part.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                var renderer = part.AddComponent<MeshRenderer>();
                var materials = original.sharedMaterials;
                renderer.sharedMaterials = materials;
                renderer.renderingLayerMask = 2;
                faceZ = Mathf.Min(faceZ, renderer.bounds.min.z);
                original.GetPropertyBlock(block);
                renderer.SetPropertyBlock(block);
                for (int i = 0; i < materials.Length; i++)
                {
                    original.GetPropertyBlock(block, i);
                    if (!block.isEmpty) renderer.SetPropertyBlock(block, i);
                }
            }
            camera.orthographicSize = Mathf.Max(bladeLength * .53f * target.height / target.width, shape.width * previewScale * .62f);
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
            glow.Draw(camera, faceZ);
            if (lastStaff) return;
            float pass = Time.unscaledTime % 8f / .9f;
            gleam.enabled = pass < 1;
            if (gleam.enabled)
            {
                gleam.transform.localPosition = new Vector3(Mathf.Lerp(-bladeLength / 2, bladeLength / 2, pass), .16f, -.37f);
                gleam.intensity = .55f * Mathf.Sin(Mathf.PI * pass);
            }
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
