using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    internal static class MarchFieldCapture
    {
        // Single-scene captures need the field's RenderSettings. Restore the editor's original
        // setup even on failure, and never discard dirty work in a lead's interactive session.
        internal static void InEditorScenes(Action work)
        {
            for (int i=0; i<SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save your open scene changes before running the march editor tools.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            bool async = ShaderUtil.allowAsyncCompilation;
            var random = UnityEngine.Random.state;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                UnityEngine.Random.InitState(2711);
                work();
            }
            finally
            {
                try
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                    var saved = setup.Where(s => !string.IsNullOrEmpty(s.path)).ToArray();
                    if (saved.Length != 0) EditorSceneManager.RestoreSceneManagerSetup(saved);
                }
                finally
                {
                    ShaderUtil.allowAsyncCompilation = async;
                    UnityEngine.Random.state = random;
                }
            }
        }

        internal static Camera CaptureCamera(int width, int height)
        {
            var cam = new GameObject("March capture camera").AddComponent<Camera>();
            cam.enabled = false; cam.allowHDR = true; cam.allowMSAA = true;
            cam.aspect = width/(float)height; cam.nearClipPlane = .1f; cam.farClipPlane = 620;
            cam.clearFlags = CameraClearFlags.Skybox;
            var urp = cam.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing = true; urp.renderShadows = true; urp.requiresDepthTexture = true;
            urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            return cam;
        }

        internal static Texture2D Capture(Camera cam,int width,int height)
        {
            var oldActive = RenderTexture.active;
            var oldTarget = cam.targetTexture;
            bool oldSRGB = GL.sRGBWrite;
            var rt = RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.DefaultHDR,RenderTextureReadWrite.Linear);
            var output = RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var image = new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                cam.targetTexture = rt;
                cam.Render(); cam.Render();
                GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Graphics.Blit(rt,output);
                RenderTexture.active = output;
                image.ReadPixels(new Rect(0,0,width,height),0,0); image.Apply();
                return image;
            }
            catch { Object.DestroyImmediate(image); throw; }
            finally
            {
                cam.targetTexture = oldTarget; RenderTexture.active = oldActive;
                GL.sRGBWrite = oldSRGB;
                RenderTexture.ReleaseTemporary(rt);
                RenderTexture.ReleaseTemporary(output);
            }
        }
    }
}
