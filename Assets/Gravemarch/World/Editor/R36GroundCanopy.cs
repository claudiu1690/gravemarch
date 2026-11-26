using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static partial class R36Ground
    {
        // The shipped wind slot, its atlas and the FBX palette UVs match pass 8.
        // Test the actual lit cloth in the fixed camera before attempting an import-cache repair.
        internal static void CheckCanopy(Scene scene,string baseline,string raw,Texture2D image,
            Action<Texture2D> capture,TextWriter stats)
        {
            string shot="Battle_VesperAbbey_4_third.png";
            var reference=Read(Path.Combine(baseline,shot));
            var bad=Read(Path.GetFullPath(Path.Combine(raw,"..","..","pass1","raw",shot)));
            var mask=new List<int>();
            for (int y=178;y<294;y++)
            for (int x=982;x<1250;x++)
            {
                int i=(image.height-1-y)*image.width+x;
                if (Pink(bad[i]) && !Pink(reference[i])) mask.Add(i);
            }
            if (mask.Count<1000) throw new InvalidDataException("Unexpected canopy reference or camera framing.");

            var field=scene.GetRootGameObjects().Single(o=>o.name==Abbey);
            var tent=field.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="SM_Prop_Tent_01");
            var wind=tent.sharedMaterials[0];
            string shaderPath=AssetDatabase.GetAssetPath(wind.shader);
            var atlas=wind.GetTexture("_Main_Texture");
            string atlasPath=AssetDatabase.GetAssetPath(atlas);
            if (AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(wind))!="9a74ee9f68bece949b8544c16148ff53" ||
                AssetDatabase.AssetPathToGUID(atlasPath)!="b8535918e0b6c5046bfdffd40f5efbcb" ||
                AssetDatabase.AssetPathToGUID(shaderPath)!="a2cae5b0e99e16249b9a2163a7087bcb")
                throw new InvalidDataException("Vesper tent no longer uses the pass 8 Basic_Wind_01_A slot and atlas.");
            stats.WriteLine($"    canopy {tent.name}[0], {wind.name}, {atlas.name}; pass 1 affected samples {mask.Count}");
            if (Matches("first draw")) return;

            // CameraOccluders can use per-slot blocks in the staging scene. Distinguish an
            // actual override from a shader/atlas upload or resident-draw issue.
            var rendererBlock=new MaterialPropertyBlock();
            var slotBlock=new MaterialPropertyBlock();
            tent.GetPropertyBlock(rendererBlock);
            tent.GetPropertyBlock(slotBlock,0);
            stats.WriteLine($"      wind tint {wind.GetColor("_Tint"):F3}, tiling {wind.GetVector("_Tiling"):F3}, " +
                $"offset {wind.GetVector("_Offset"):F3}, renderer block {!rendererBlock.isEmpty}, slot block {!slotBlock.isEmpty}");
            bool hiddenTent=tent.forceRenderingOff;
            try
            {
                tent.forceRenderingOff=true;
                capture(image);
                Matches("without the suspected tent");
            }
            finally { tent.forceRenderingOff=hiddenTent; }
            capture(image);
            if (Matches("original tent drawn again")) return;

            // Reproduce the original scenery in this disposable capture only. No gameplay object
            // or collider is toggled. Report which ground change, if either, changes the cloth.
            var foliage=scene.GetRootGameObjects().Single(o=>o.name==RootName).GetComponentsInChildren<MeshRenderer>();
            var paving=field.transform.Find("GroundVisual").GetComponent<MeshRenderer>();
            var ground=paving.sharedMaterial;
            var hidden=Array.ConvertAll(foliage,r=>r.forceRenderingOff);
            try
            {
                foreach (var r in foliage) r.forceRenderingOff=true;
                capture(image);
                Matches("without R36 foliage");
                paving.sharedMaterial=Asset<Material>(WorldKit.GenDir+"R35Scenery/R35M_GroundVesperAbbey_161a144369a1b9a4e8182f3c5b96f304.mat");
                capture(image);
                Matches("pass 8 ground and no R36 foliage");
            }
            finally
            {
                paving.sharedMaterial=ground;
                for (int i=0;i<foliage.Length;i++) foliage[i].forceRenderingOff=hidden[i];
            }
            capture(image);
            if (Matches("restored pass 2 draw")) return;

            // Exercise the regular wind draw with its own uniforms, then verify a fresh
            // unmodified draw. Nothing applied to the tent here is kept in a scene or player.
            var explicitSlot=new MaterialPropertyBlock();
            tent.GetPropertyBlock(explicitSlot,0);
            explicitSlot.SetTexture("_Main_Texture",atlas);
            explicitSlot.SetColor("_Tint",wind.GetColor("_Tint"));
            explicitSlot.SetVector("_Tiling",wind.GetVector("_Tiling"));
            explicitSlot.SetVector("_Offset",wind.GetVector("_Offset"));
            try
            {
                tent.SetPropertyBlock(explicitSlot,0);
                capture(image);
                Matches("explicit original wind slot and atlas");
            }
            finally { tent.SetPropertyBlock(slotBlock.isEmpty ? null : slotBlock,0); }
            capture(image);
            if (Matches("unmodified slot after rebind")) return;

            // Refresh the imported GPU resources from the existing source. These calls write to
            // Unity's import cache; no source pixels, importer settings or material slots are edited.
            var paths=new[]{shaderPath,atlasPath,AssetDatabase.GetAssetPath(wind)};
            foreach (string path in paths)
            {
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
                wind=tent.sharedMaterials[0];
                for (int i=0;i<wind.passCount;i++) ShaderUtil.CompilePass(wind,i,true);
                capture(image);
                if (Matches("after synchronously importing "+Path.GetFileName(path))) return;
            }
            // Keep the genuine capture for diagnosis, including a residual failure.
            stats.WriteLine("      FAILED canopy comparison after restoring the original draw and refreshing its imported resources.");
            Debug.LogWarning("[R36Ground] Vesper canopy still differs from pass 8. See the canopy measurements in stats.txt.");

            Color32[] Read(string path)
            {
                var t=new Texture2D(2,2,TextureFormat.RGB24,false,true);
                try
                {
                    if (!ImageConversion.LoadImage(t,File.ReadAllBytes(path)) || t.width!=image.width || t.height!=image.height)
                        throw new InvalidDataException(path);
                    return t.GetPixels32();
                }
                finally { Object.DestroyImmediate(t); }
            }

            bool Matches(string label)
            {
                var pixels=image.GetPixels32();
                int pink=0;
                long error=0;
                foreach (int i in mask)
                {
                    var a=reference[i]; var b=pixels[i];
                    if (Pink(b)) pink++;
                    error+=Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b);
                }
                double mean=error/(3.0*mask.Count);
                stats.WriteLine($"      {label}: {pink}/{mask.Count} magenta, mean channel difference from pass 8 {mean:F2}/255");
                return pink<=mask.Count/200 && mean<=10;
            }
        }

        static bool Pink(Color32 p)
        {
            Color.RGBToHSV(p,out float h,out float s,out float v);
            return h>=285/360f && h<=335/360f && s>.45f && v>.25f;
        }
    }
}
