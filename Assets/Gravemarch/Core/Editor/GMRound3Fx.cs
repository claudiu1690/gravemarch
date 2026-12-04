using Gravemarch.FXEditor;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class GMRound3Fx
    {
        public static void Run()
        {
            Debug.Log("[Round3Fx] Regenerating older skill masks");
            foreach (string name in new[] { "T_Runes", "T_RuneBand", "T_RuneRing", "T_ShrineRunes" })
                AssetDatabase.SaveAssetIfDirty(GMFxMasks.Get(name));

            // Existing prefabs share these materials. Rebind in place so their particle settings
            // and serialized references survive the regeneration.
            int rebound = 0;
            string[] folders = { GMFxKit.Root + "Materials", GMStep8Fx.Dir + "Materials" };
            foreach (string guid in AssetDatabase.FindAssets("t:Material", folders))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (!material || !material.shader || material.shader.name is not
                    ("Gravemarch/FX/Sprite" or "Gravemarch/FX/Facet" or "Gravemarch/FX/Ground" or "Gravemarch/FX/Bone"))
                    continue;

                bool changed = false;
                foreach (string property in material.GetTexturePropertyNames())
                {
                    var source = material.GetTexture(property);
                    var mask = GMFxMasks.ReplaceLegacy(source);
                    if (!mask || mask == source) continue;
                    material.SetTexture(property, mask);
                    changed = true;
                }
                if (!changed) continue;
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
                rebound++;
            }

            GMStep8Fx.Generate();
            Debug.Log($"[Round3Fx] Rebuilt four rune textures and Step 8 copies. Rebound {rebound} project materials.");
        }
    }
}
