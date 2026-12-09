using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        static Quaternion StoreViewOrbit(StoreShotSpec spec, StoreShotSpec.View view, Hero hero)
        {
            var yaw = Quaternion.Euler(0f, view.Yaw ?? 0f, 0f);
            return spec.cameraRelative && view.Mode == "free" ? hero.transform.rotation * yaw : yaw;
        }

        static Vector3 StoreViewOffset(StoreShotSpec spec, StoreShotSpec.View view, Hero hero, Vector3 gameEye)
        {
            Vector3 offset = view.Mode == "free" ? view.Offset.Value : gameEye - hero.transform.position;
            return StoreViewOrbit(spec, view, hero) * offset;
        }

        IEnumerator CaptureStoreFrames(StoreShotSpec spec, string moment, Hero hero, Hero.StoreSwing swing,
            Dictionary<string, string> frames, List<string> notices)
        {
            var gm = GM.I;
            var cam = gm.cam;
            bool rigEnabled = gm.rig.enabled;
            Vector3 position = cam.transform.position;
            Quaternion rotation = cam.transform.rotation;
            float fov = cam.fieldOfView, timeScale = Time.timeScale;
            int captureRate = Time.captureFramerate;
            bool cursor = Cursor.visible;
            var restore = new Stack<Action>();
            try
            {
                Time.captureFramerate = 0;
                Time.timeScale = 0f;
                Cursor.visible = false;
                gm.rig.enabled = false;
                if (!spec.hud)
                {
                    foreach (var canvas in FindObjectsByType<Canvas>()) Hide(canvas);
                    Hide(gm.GetComponent<FallbackUI>());
                    foreach (var enemy in Enemy.All)
                    {
                        if (!enemy) continue;
                        HideRenderers(enemy.rankFx, restore);
                        HideRenderers(enemy.aimFx, restore);
                    }
                }

                // Finish the contact frame's LateUpdate before sampling a pose or changing the view.
                yield return null;
                CheckStoreCrowd();
                if (spec.heroAnim != null && swing.Clip) hero.PoseStoreSwing(swing);
                else if (spec.heroAnim == "idle") hero.PoseStoreIdle();
                if (spec.fillLight is { } fill)
                {
                    var light = new GameObject("Store shot fill light").AddComponent<Light>();
                    restore.Push(() => { if (light) { light.enabled = false; Destroy(light.gameObject); } });
                    light.type = LightType.Point;
                    light.transform.position = hero.transform.position + hero.transform.rotation * fill.offset.Value;
                    light.intensity = fill.intensity;
                    light.range = fill.range;
                    light.color = spec.FillColor;
                    light.shadows = LightShadows.None;
                }
                int enemies = CountStoreEnemies(hero, spec.Radius);
                float battleSeconds = Battle.I.time;
                // Submit all offscreen cameras in one render frame so unscaled effects also match across views.
                // The legacy screen capture still needs its camera and visibility set before the screen renders.
                if (!spec.Views[0].ScreenHud) yield return new WaitForEndOfFrame();
                foreach (var view in spec.Views)
                {
                    Vector3 feet = hero.transform.position;
                    var orbit = StoreViewOrbit(spec, view, hero);
                    Vector3 from = view.Mode == "free" ? view.Offset.Value : position - feet;
                    Quaternion facing = view.Mode == "free"
                        ? Quaternion.LookRotation(view.LookAt.Value - from) : rotation;
                    cam.transform.SetPositionAndRotation(feet + orbit * from, orbit * facing);
                    cam.fieldOfView = view.Fov ?? fov;

                    var hiddenRenderers = new Stack<Action>();
                    try
                    {
                        int hidden = HideStoreOccluders(spec, cam, hero, hiddenRenderers);
                        if (view.ScreenHud) yield return new WaitForEndOfFrame();
                        string file = view.FileName(moment) + ".png";
                        var (clip, normalized) = hero.StoreAnimation();
                        var effects = FxPool.LiveFrom(0)
                            .Where(effect => effect.go && effect.go.activeInHierarchy)
                            .Select(effect => effect.key)
                            .Concat(hero.StoreBladeEffects())
                            .Distinct(StringComparer.Ordinal).OrderBy(key => key, StringComparer.Ordinal).ToArray();
                        try
                        {
                            CaptureTargets.WriteStore(cam, view, spec.hud, Path.Combine(dir, file));
                            frames.Add(file, FormattableString.Invariant(
                                $"enemiesNear={enemies} hiddenByClearLineOfSight={hidden} battleSeconds={battleSeconds:0.000} heroClip={JsonSerializer.Serialize(clip)} heroNormalizedTime={normalized:0.000} effectsAlive={JsonSerializer.Serialize(effects)}"));
                            shots++;
                        }
                        catch (Exception ex)
                        {
                            notices.Add(file + ": " + ex.Message);
                            Debug.LogException(ex);
                        }
                    }
                    finally
                    {
                        while (hiddenRenderers.Count > 0) hiddenRenderers.Pop()();
                    }
                }
            }
            finally
            {
                while (restore.Count > 0) restore.Pop()();
                cam.transform.SetPositionAndRotation(position, rotation);
                cam.fieldOfView = fov;
                gm.rig.enabled = rigEnabled;
                Time.captureFramerate = captureRate;
                Time.timeScale = timeScale;
                Cursor.visible = cursor;
            }

            void Hide(Behaviour item)
            {
                if (!item || !item.enabled) return;
                item.enabled = false;
                restore.Push(() => { if (item) item.enabled = true; });
            }

        }

        static int HideStoreOccluders(StoreShotSpec spec, Camera cam, Hero hero, Stack<Action> restore)
        {
            float radius = spec.clearLineOfSight?.radius ?? 0f, near = spec.NearClear;
            if (radius <= 0f && near <= 0f) return 0;
            Vector3 eye = cam.transform.position;
            var chestBone = hero.body.animator.GetBoneTransform(HumanBodyBones.Chest);
            Vector3 chest = chestBone ? chestBone.position : hero.transform.position + Vector3.up * 1.3f;
            int hidden = 0;
            foreach (var enemy in Enemy.All)
            {
                if (!enemy || enemy.hidden) continue;
                // Use the enemy's body radius and posed head so knees, large bodies and crouches are included.
                float body = enemy.Radius;
                Vector3 head = enemy.MarkerPoint - Vector3.up * (.35f * enemy.scaleMul);
                Vector3 lower = Vector3.MoveTowards(enemy.Pos, head, body);
                bool blocks = radius > 0f && SegmentDistanceSquared(eye, chest, lower, head) <= (radius + body) * (radius + body);
                bool tooNear = near > 0f && SegmentDistanceSquared(eye, eye, lower, head) <= (near + body) * (near + body);
                if (!blocks && !tooNear) continue;
                if (HideRenderers(enemy.gameObject, restore)) hidden++;
                HideRenderers(enemy.rankFx, restore);
                HideRenderers(enemy.aimFx, restore);
                HideRenderers(enemy.eyesFx, restore);
            }
            return hidden;
        }

        // Closest points on two finite segments, including a camera point when start equals end.
        static float SegmentDistanceSquared(Vector3 start, Vector3 end, Vector3 lower, Vector3 upper)
        {
            Vector3 ray = end - start, body = upper - lower, delta = start - lower;
            float a = ray.sqrMagnitude, b = Vector3.Dot(ray, body), c = body.sqrMagnitude;
            float d = Vector3.Dot(ray, delta), e = Vector3.Dot(body, delta);
            float denominator = a * c - b * b;
            float alongRay = denominator > 1e-6f ? Mathf.Clamp01((b * e - c * d) / denominator) : 0f;
            float alongBody = c > 1e-6f ? Mathf.Clamp01((b * alongRay + e) / c) : 0f;
            if (a > 1e-6f) alongRay = Mathf.Clamp01((b * alongBody - d) / a);
            return (delta + ray * alongRay - body * alongBody).sqrMagnitude;
        }

        static bool HideRenderers(GameObject root, Stack<Action> restore)
        {
            if (!root) return false;
            bool hidden = false;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || renderer.forceRenderingOff) continue;
                renderer.forceRenderingOff = true;
                restore.Push(() => { if (renderer) renderer.forceRenderingOff = false; });
                hidden = true;
            }
            return hidden;
        }

        sealed partial class CaptureTargets
        {
            internal static void WriteStore(Camera cam, StoreShotSpec.View view, bool hud, string file)
            {
                int scale = view.ScreenHud ? 1 : view.Supersample;
                int width = view.Width * scale, height = view.Height * scale;
                if (view.ScreenHud && (Screen.width != width || Screen.height != height))
                    throw new IOException($"The window must be {width}x{height} for the HUD screen shot; it is {Screen.width}x{Screen.height}.");
                var previous = RenderTexture.active;
                var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                Texture2D source = null, result = null;
                try
                {
                    if (!target.Create()) throw new IOException($"Could not create the {width}x{height} store-shot target.");
                    if (view.ScreenHud) ScreenCapture.CaptureScreenshotIntoRenderTexture(target);
                    else RenderStoreCamera(cam, target, hud);

                    source = new Texture2D(width, height, TextureFormat.RGB24, false);
                    ReadTarget(target, source, view.ScreenHud);
                    result = scale == 1 ? source : Downsample(source, view.Width, view.Height, scale);
                    File.WriteAllBytes(file, result.EncodeToPNG());
                }
                finally
                {
                    RenderTexture.active = previous;
                    target.Release();
                    Destroy(target);
                    if (result && result != source) Destroy(result);
                    if (source) Destroy(source);
                }
            }

            static void RenderStoreCamera(Camera cam, RenderTexture target, bool hud)
            {
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(cam, request))
                    throw new IOException("The battle camera does not support a URP render request.");
                var previousTarget = cam.targetTexture;
                var overlays = new List<(Canvas canvas, Camera camera, float distance, int order, float scale)>();
                try
                {
                    cam.targetTexture = target;
                    cam.aspect = target.width / (float)target.height;
                    if (hud)
                    {
                        foreach (var canvas in FindObjectsByType<Canvas>())
                        {
                            if (!canvas.isRootCanvas || !canvas.isActiveAndEnabled || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                            int order = canvas.sortingOrder;
                            overlays.Add((canvas, canvas.worldCamera, canvas.planeDistance, order, canvas.scaleFactor));
                            canvas.renderMode = RenderMode.ScreenSpaceCamera;
                            canvas.worldCamera = cam;
                            canvas.planeDistance = cam.nearClipPlane + .02f;
                            canvas.sortingOrder = order;
                            // CanvasScaler uses the camera's target size on its normal update. Refresh layout for this request.
                            if (canvas.TryGetComponent<UnityEngine.UI.CanvasScaler>(out var scaler) &&
                                scaler.uiScaleMode == UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize)
                                ResizeStoreCanvas(canvas, scaler, target);
                        }
                        Canvas.ForceUpdateCanvases();
                    }
                    RenderPipeline.SubmitRenderRequest(cam, request);
                }
                finally
                {
                    cam.targetTexture = previousTarget;
                    cam.ResetAspect();
                    foreach (var (canvas, camera, distance, order, scale) in overlays)
                    {
                        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                        canvas.worldCamera = camera;
                        canvas.planeDistance = distance;
                        canvas.sortingOrder = order;
                        canvas.scaleFactor = scale;
                    }
                }
            }

            static void ResizeStoreCanvas(Canvas canvas, UnityEngine.UI.CanvasScaler scaler, RenderTexture target)
            {
                float x = target.width / scaler.referenceResolution.x;
                float y = target.height / scaler.referenceResolution.y;
                canvas.scaleFactor = scaler.screenMatchMode switch
                {
                    UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand => Mathf.Min(x, y),
                    UnityEngine.UI.CanvasScaler.ScreenMatchMode.Shrink => Mathf.Max(x, y),
                    _ => Mathf.Pow(x, 1f - scaler.matchWidthOrHeight) * Mathf.Pow(y, scaler.matchWidthOrHeight)
                };
            }

            // Average each exact supersample footprint in linear light and encode to sRGB RGB24.
            static Texture2D Downsample(Texture2D source, int width, int height, int scale)
            {
                var output = new Texture2D(width, height, TextureFormat.RGB24, false);
                var from = source.GetRawTextureData<byte>();
                var to = output.GetRawTextureData<byte>();
                var linear = new int[256];
                for (int i = 0; i < linear.Length; i++)
                    linear[i] = Mathf.RoundToInt(Mathf.GammaToLinearSpace(i / 255f) * 65535f);
                var srgb = new byte[65536];
                for (int i = 0; i < srgb.Length; i++)
                    srgb[i] = (byte)Mathf.RoundToInt(Mathf.LinearToGammaSpace(i / 65535f) * 255f);

                int row = source.width * 3, n = scale * scale, next = 0;
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        int red = 0, green = 0, blue = 0;
                        int start = y * scale * row + x * scale * 3;
                        for (int dy = 0; dy < scale; dy++)
                            for (int i = start + dy * row, end = i + scale * 3; i < end; i += 3)
                            {
                                red += linear[from[i]];
                                green += linear[from[i + 1]];
                                blue += linear[from[i + 2]];
                            }
                        to[next++] = srgb[(red + n / 2) / n];
                        to[next++] = srgb[(green + n / 2) / n];
                        to[next++] = srgb[(blue + n / 2) / n];
                    }
                return output;
            }
        }
    }
}
