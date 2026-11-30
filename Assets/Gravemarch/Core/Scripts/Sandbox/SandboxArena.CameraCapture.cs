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

            internal (double coverage, double peak) CompareEffects(Camera camera, string stem)
            {
                Color32[] off = null;
                FxPool.CaptureWithoutEffects(() =>
                {
                    Write(camera, stem + "_off.png");
                    off = pixels.GetPixels32();
                });
                Write(camera, stem + "_on.png");
                var on = pixels.GetPixels32();
                int brighter = 0, peak = 0;
                for (int i = 0; i < on.Length; i++)
                {
                    int before = Brightness(off[i]), after = Brightness(on[i]);
                    if (after * 4 > before * 5) brighter++;
                    peak = Math.Max(peak, after - before);
                }
                return (100.0 * brighter / on.Length, 100.0 * peak / 255000.0);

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
