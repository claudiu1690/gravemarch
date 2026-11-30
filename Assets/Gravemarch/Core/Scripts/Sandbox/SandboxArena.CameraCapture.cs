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
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!camera || !RenderPipeline.SupportsRenderRequest(camera, request) || !target.IsCreated() && !target.Create())
                    throw new InvalidOperationException("Could not render the sandbox camera to a capture target.");
                var previous = RenderTexture.active;
                try
                {
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    File.WriteAllBytes(path, pixels.EncodeToPNG());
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
