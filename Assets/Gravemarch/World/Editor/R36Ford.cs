using System;
using System.IO;
using System.Linq;
using Gravemarch.CoreEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class R36Ford
{
    internal const string ReportDir = "docs/shots/round36/ford";
    const string Scene = "Battle_RedwaterFord";
    const string Player = "Builds/Player_r36_ford/Gravemarch.exe";

    [MenuItem("Gravemarch/Round 36/Ford/Render")]
    public static void Render()
    {
        string pass = Environment.GetEnvironmentVariable("GM_R36_FORD_PASS");
        if (string.IsNullOrWhiteSpace(pass)) pass = "pass1";
        if (pass == "." || pass == ".." || pass != Path.GetFileName(pass) || pass.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("GM_R36_FORD_PASS must be one directory name");
        string dir = Path.Combine(ReportDir,pass);
        Directory.CreateDirectory(dir);
        bool async = ShaderUtil.allowAsyncCompilation;
        string depth = null;
        void Observe(ScriptableRenderContext context,Camera cam)
        {
            if (cam.name != "Review camera" || !cam.targetTexture || cam.targetTexture.width != 1920) return;
            string Dimensions(string key)
            {
                var tex = Shader.GetGlobalTexture(key);
                return tex && tex.width > 8 && tex.height > 8 ? $"{tex.width}x{tex.height}" : null;
            }
            depth = Dimensions("_CameraDepthTexture") ?? depth;
        }
        RenderPipelineManager.endCameraRendering += Observe;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            R35FieldShots.Review(Scene,dir,true);
        }
        finally
        {
            RenderPipelineManager.endCameraRendering -= Observe;
            ShaderUtil.allowAsyncCompilation = async;
        }
        var evidence = $"Ford review camera requests depth only. Depth binding at camera end: {depth ?? "unconfirmed"}. The water shader has no opaque-colour input.";
        if (depth == null)
            Debug.LogWarning("[R36Ford] " + evidence + " Check shallow and deep colour in the player pair.");
        File.WriteAllText(Path.Combine(dir,"render_inputs.txt"),evidence);
    }

    [MenuItem("Gravemarch/Round 36/Ford/Lane player")]
    public static void LanePlayer()
    {
        if (!File.Exists(WorldKit.SceneDir + Scene + ".unity")) throw new FileNotFoundException(Scene);
        var library = AssetDatabase.LoadAssetAtPath<Gravemarch.Core.Library>(GMCoreBuild.Root + "Resources/GMCoreLibrary.asset");
        if (!library || !library.sceneNames.Contains(Scene)) throw new InvalidDataException("Existing Core library lacks " + Scene);
        GMCoreBuild.BuildExe(false,Player);
    }

    [MenuItem("Gravemarch/Round 36/Ford/Build render player")]
    public static void BuildRenderPlayer()
    {
        R35FieldFord.Build();
        Render();
        LanePlayer();
    }
}
