using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravemarch.CoreEditor
{
    /// Round 31 (Core B, owner note 14): the see-through material CameraOccluders copies when a big set piece fades partly
    /// (Resources/GM_OccluderFade: URP Lit, transparent, alpha blend). Kept as an asset so the player build keeps the
    /// transparent Lit variant. Run before a build: GMCoreBuild.PlayerR31CoreBTest calls it.
    public static class GMR31CoreB
    {
        public const string FadePath = "Assets/Gravemarch/Core/Camera/Resources/GM_OccluderFade.mat";

        public static void FadeMaterial()
        {
            System.IO.Directory.CreateDirectory("Assets/Gravemarch/Core/Camera/Resources");
            var m = AssetDatabase.LoadAssetAtPath<Material>(FadePath);
            bool fresh = !m;
            if (fresh) m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "GM_OccluderFade" };
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_AlphaClip", 0f); m.SetFloat("_Cull", (float)CullMode.Back);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Smoothness", 0.1f); m.SetFloat("_Metallic", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); m.DisableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.3f));
            if (fresh) AssetDatabase.CreateAsset(m, FadePath); else EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            Debug.Log("[GMR31CoreB] fade material ready: " + FadePath);
        }
    }
}
