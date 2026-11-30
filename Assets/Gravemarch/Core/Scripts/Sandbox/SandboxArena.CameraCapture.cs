#if GM_SANDBOX
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        sealed class CameraCapture : IDisposable
        {
            readonly RenderTexture target = new(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
            readonly Texture2D pixels = new(Screen.width, Screen.height, TextureFormat.RGB24, false);

            internal void Write(Camera camera, string path)
            {
                Render(camera);
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }

            internal (double coverage, double peak, float whiteSpan, bool edge) CompareEffects(Camera camera, string stem)
            {
                Color32[] off = null;
                FxPool.CaptureWithoutEffects(() =>
                {
                    Write(camera, stem + "_off.png");
                    off = pixels.GetPixels32();
                });
                Write(camera, stem + "_on.png");
                var on = pixels.GetPixels32();
                int changed = 0, peak = 0, longestClip = 0, rowClip = 0;
                int[] columnClip = new int[target.width];
                bool edge = false;
                for (int i = 0; i < on.Length; i++)
                {
                    int x = i % target.width, y = i / target.width;
                    if (x == 0) rowClip = 0;
                    int before = Brightness(off[i]), after = Brightness(on[i]);
                    if (Mathf.Max(Mathf.Abs(on[i].r - off[i].r), Mathf.Abs(on[i].g - off[i].g), Mathf.Abs(on[i].b - off[i].b)) >= 8)
                        changed++;
                    int lift = after - before;
                    peak = Math.Max(peak, lift);
                    bool clipped = on[i].r >= 254 && on[i].g >= 254 && on[i].b >= 254 && lift > 8000;
                    rowClip = clipped ? rowClip + 1 : 0;
                    columnClip[x] = clipped ? columnClip[x] + 1 : 0;
                    longestClip = Math.Max(longestClip, Math.Max(rowClip, columnClip[x]));
                    if (lift > 8000 && (x == 0 || x == target.width - 1 || y == 0 || y == target.height - 1))
                        edge = true;
                }
                var at = Hero.I.transform.position + Vector3.up;
                float ppm = (camera.WorldToScreenPoint(at + camera.transform.right) - camera.WorldToScreenPoint(at)).magnitude;
                return (100.0 * changed / on.Length, 100.0 * peak / 255000.0, longestClip / Mathf.Max(1f, ppm), edge);

                // Rec.709 luma on the rendered, display-referred RGB values used for the PNGs.
                static int Brightness(Color32 color) => 213 * color.r + 715 * color.g + 72 * color.b;
            }

            void Render(Camera camera)
            {
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!camera || !RenderPipeline.SupportsRenderRequest(camera, request) || !target.IsCreated() && !target.Create())
                    throw new InvalidOperationException("Could not render the sandbox camera to a capture target.");
                var previous = RenderTexture.active;
                try
                {
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                }
                finally { RenderTexture.active = previous; }
            }

            public void Dispose()
            {
                target.Release();
                Destroy(target);
                Destroy(pixels);
            }
        }
    }
}
#endif
