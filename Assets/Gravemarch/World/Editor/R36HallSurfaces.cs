using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using static WorldKit;

namespace Gravemarch.WorldEditor
{
    public static partial class R36Hall
    {
        static readonly Dictionary<(Material,string),Material> surfaceCache=new();
        static readonly Dictionary<(Texture2D,string),Texture2D> atlasCache=new();

        static T Save<T>(T fresh,string file) where T:Object
        {
            string path=Folder+file;
            var old=AssetDatabase.LoadAssetAtPath<T>(path);
            fresh.name=Path.GetFileNameWithoutExtension(file);
            if (!old) { AssetDatabase.CreateAsset(fresh,path); return fresh; }
            EditorUtility.CopySerialized(fresh,old);
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(old);
            AssetDatabase.SaveAssetIfDirty(old);
            return old;
        }

        static Texture2D Paint(string file,int w,int h,Func<int,int,Color32> sample,bool clamp=false)
        {
            var image=new Texture2D(w,h,TextureFormat.RGBA32,false);
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) pixels[y*w+x]=sample(x,y);
            image.SetPixels32(pixels); image.Apply();
            string path=Folder+file+".png";
            File.WriteAllBytes(path,image.EncodeToPNG());
            Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture=true; importer.wrapMode=clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.maxTextureSize=Mathf.Max(1024,Mathf.NextPowerOfTwo(Math.Max(w,h)));
            importer.anisoLevel=8; importer.mipmapEnabled=true;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static (Color lo,Color hi) Pigments(string finish) => finish switch
        {
            "Paving" => (Hex("292539"),Hex("766A81")),
            "Carving" => (Hex("302B42"),Hex("B0A6BE")),
            "SouthStone" => (Hex("171827"),Hex("3A3448")),
            "Undercroft" => (Hex("211E30"),Hex("68576B")),
            "Bronze" => (Hex("241F30"),Hex("A59A81")),
            "Fire" => (Color.black,Color.white),
            "Timber" => (Hex("241C2A"),Hex("847063")),
            "Livery" => (Hex("101321"),Hex("535566")),
            "Blue" => (Hex("162346"),Hex("344A8F")),
            "Plum" => (Hex("302639"),Hex("60516F")),
            _ => (Hex("2A283C"),Hex("8F85A2"))
        };

        static Texture2D Atlas(Texture2D tex,string finish)
        {
            if (atlasCache.TryGetValue((tex,finish),out var saved)) return saved;
            string path=AssetDatabase.GetAssetPath(tex);
            var palette=Pigments(finish);
            // Read the source image as bytes; never change the import settings on a pack texture.
            if (!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase) &&
                !path.EndsWith(".tga",StringComparison.OrdinalIgnoreCase) &&
                !path.EndsWith(".jpg",StringComparison.OrdinalIgnoreCase)) return null;
            Texture2D copy=null;
            try
            {
                if (!path.EndsWith(".tga",StringComparison.OrdinalIgnoreCase))
                {
                    copy=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    if (!ImageConversion.LoadImage(copy,File.ReadAllBytes(path))) return null;
                }
                else
                {
                    // Graphics readback also handles the few TGA albedo maps.
                    var last=RenderTexture.active;
                    var rt=RenderTexture.GetTemporary(tex.width,tex.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                    try
                    {
                        Graphics.Blit(tex,rt); RenderTexture.active=rt;
                        copy=new Texture2D(tex.width,tex.height,TextureFormat.RGBA32,false);
                        copy.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0); copy.Apply();
                    }
                    finally { RenderTexture.active=last; RenderTexture.ReleaseTemporary(rt); }
                }
                var src=copy.GetPixels32(); int sw=copy.width,sh=copy.height;
                float ratio=Mathf.Min(1,1024f/Math.Max(sw,sh));
                int w=Math.Max(1,Mathf.RoundToInt(sw*ratio)), h=Math.Max(1,Mathf.RoundToInt(sh*ratio));
                // Palette ramp keeps UV-painted crevices, masonry courses and cloth embroidery.
                var ramp=new Color32[256];
                for(int i=0;i<256;i++) ramp[i]=Color.Lerp(palette.lo,palette.hi,Mathf.Pow(i/255f,.86f));
                string id=AssetDatabase.AssetPathToGUID(path);
                saved=Paint(finish+"_"+id,w,h,(x,y)=>
                {
                    Color32 p=src[(int)((y+.5f)*sh/h)*sw+(int)((x+.5f)*sw/w)];
                    int grey=(54*p.r+183*p.g+19*p.b)>>8;
                    var c=ramp[grey]; c.a=p.a;
                    // Keep the pack's heraldic motif as subdued green thread on black cloth.
                    if (finish=="Livery" && (p.g>p.r*1.18f && p.g>p.b*1.16f || p.r>p.g*1.35f && p.r>p.b*1.3f))
                        c=new Color32((byte)(21+grey*.17f),(byte)(33+grey*.27f),(byte)(34+grey*.21f),p.a);
                    return c;
                });
            }
            finally { if(copy) Object.DestroyImmediate(copy); }
            atlasCache[(tex,finish)]=saved;
            return saved;
        }

        static Material Finish(Material src,string finish)
        {
            if (!src) throw new InvalidOperationException("Missing source material on "+finish);
            if (surfaceCache.TryGetValue((src,finish),out var result)) return result;
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            string slot=new[]{"_Base_Texture","_Albedo_Map","_Main_Texture","_BaseMap","_MainTex","_Albedo"}
                .FirstOrDefault(s=>src.HasProperty(s) && src.GetTexture(s) is Texture2D);
            var atlas=slot!=null ? Atlas((Texture2D)src.GetTexture(slot),finish) : null;
            m.SetColor("_BaseColor",atlas ? Color.white : Color.Lerp(Pigments(finish).lo,Pigments(finish).hi,.52f));
            if (atlas)
            {
                m.SetTexture("_BaseMap",atlas); m.SetTextureScale("_BaseMap",src.GetTextureScale(slot));
                m.SetTextureOffset("_BaseMap",src.GetTextureOffset(slot));
            }
            string normal=new[]{"_Normal_Texture","_Normal_Map","_BumpMap"}.FirstOrDefault(s=>src.HasProperty(s) && src.GetTexture(s));
            if (normal!=null) { m.SetTexture("_BumpMap",src.GetTexture(normal)); m.SetFloat("_BumpScale",.68f); m.EnableKeyword("_NORMALMAP"); }
            m.SetFloat("_Smoothness",finish=="Bronze" ? .47f : finish=="Paving" ? .28f : .21f);
            m.SetFloat("_Metallic",finish=="Bronze" ? .43f : .04f);
            if(finish=="SouthStone")
            {
                // This face looks straight into the moon. Leave the chipped
                // atlas and normals visible without a pale dielectric sheen.
                m.SetFloat("_Metallic",0); m.SetFloat("_Smoothness",.10f);
                m.SetFloat("_SpecularHighlights",0); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                m.SetFloat("_EnvironmentReflections",0); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            }
            if(finish=="Blue" || finish=="Plum")
            {
                m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",.045f);
                m.SetFloat("_BumpScale",.19f);
                m.SetFloat("_SpecularHighlights",0);m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
            if(finish=="Livery")
            {
                m.SetFloat("_Cull",0); m.doubleSidedGI=true;
                if(src.IsKeywordEnabled("_ALPHATEST_ON"))
                {
                    m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.4f);
                    m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=(int)RenderQueue.AlphaTest;
                }
            }
            m.enableInstancing=true;
            if (src.name.IndexOf("Flame",StringComparison.OrdinalIgnoreCase)>=0 || src.name.IndexOf("Glow",StringComparison.OrdinalIgnoreCase)>=0)
            {
                m.SetColor("_EmissionColor",Hex("FFD59B")*1.4f); m.EnableKeyword("_EMISSION");
            }
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(src,out string guid,out long local);
            result=Save(m,finish+"_"+guid+"_"+local+".mat");
            surfaceCache[(src,finish)]=result;
            return result;
        }

        static Material FlameFinish(Material src)
        {
            if (!src) return null;
            if(surfaceCache.TryGetValue((src,"Flame"),out var result)) return result;
            var m=new Material(src);
            foreach(var slot in new[]{"_BaseMap","_MainTex","_Main_Texture","_Base_Texture","_Albedo_Map"})
                if(m.HasProperty(slot) && src.GetTexture(slot) is Texture2D tex)
                {
                    // Preserve sprite-sheet silhouettes; neutralise the orange/red frames.
                    var t=Atlas(tex,"Fire"); if(t) m.SetTexture(slot,t);
                }
            foreach(var key in new[]{"_Color","_BaseColor","_TintColor","_Tint_Color","_Emission_Color","_EmissionColor"})
                if(m.HasProperty(key))
                {
                    var original=m.GetColor(key);
                    var tint=Hex("FFDD9D")*original.maxColorComponent; tint.a=original.a; m.SetColor(key,tint);
                }
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(src,out string guid,out long local);
            result=Save(m,"Flame_"+guid+"_"+local+".mat");
            surfaceCache[(src,"Flame")]=result; return result;
        }

        static void Surfaces(Transform field)
        {
            var pavement=field.Find("Architecture/Paving").GetComponent<MeshRenderer>();
            var stone=new Material(pavement.sharedMaterial);
            var marble=MarbleFloor();
            stone.SetTexture("_BaseMap",marble); stone.SetTexture("_MainTex",marble);
            stone.SetColor("_BaseColor",Color.white);
            stone.SetColor("_EmissionColor",Color.black);
            stone.DisableKeyword("_EMISSION");
            stone.SetFloat("_DetailNormalMapScale",.14f);
            stone.SetFloat("_DetailAlbedoMapScale",.18f);
            stone.SetFloat("_Smoothness",.18f);
            stone.SetFloat("_EnvironmentReflections",0);
            stone.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            pavement.sharedMaterial=Save(stone,"Marble.mat");
            var cloth=Group(hall,"Floor textiles");
            Drapes(cloth,RunnerMaterial(field));
            Ledgers();
            Piece(cloth,"Blue memorial rug",FP+"Rug_02",V(-11,.014f,3.1f),V(2.65f,.036f,5.65f),7,"Blue",AP+"Rug_02");
            Piece(cloth,"Plum memorial rug",FP+"Rug_03_Alt_01",V(11,.014f,3.1f),V(2.7f,.036f,5.7f),-6,"Plum",AP+"Rug_03_Alt_01");
        }

        static MeshRenderer MakeMesh(Transform parent,string label,List<Vector3> verts,List<Vector2> uv,List<int> triangles,Material material)
        {
            var mesh=new Mesh();
            mesh.SetVertices(verts); mesh.SetUVs(0,uv); mesh.SetTriangles(triangles,0);
            mesh.RecalculateBounds(); mesh.RecalculateNormals(); mesh.RecalculateTangents();
            var obj=Group(parent,label).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh=Save(mesh,label+".asset");
            var mr=obj.AddComponent<MeshRenderer>(); mr.sharedMaterial=material; mr.shadowCastingMode=ShadowCastingMode.Off;
            return mr;
        }

        static Material VaultMasonry()
        {
            var cut=Hex("292236"); var stone=Hex("413849"); var high=Hex("766678");
            var tex=Paint("BarrelVaultCourses",512,512,(i,j)=>
            {
                float x=(i+.5f)*5/512f,z=(j+.5f)*8/512f;
                int course=(int)z;
                x+=(course%2)*.5f;
                int block=(int)x;
                float s=x-block,t=z-course;
                float edge=Mathf.Min(Mathf.Min(s,1-s),Mathf.Min(t,1-t)*.8f);
                float grit=Mathf.PerlinNoise(19+x*6,85+z*4);
                float quarry=Mathf.PerlinNoise(17+(block%5)*3.19f,59+course*5.13f);
                var face=Color.Lerp(stone,high,.23f+.42f*quarry+.28f*grit);
                face*=1-.12f*(1-SS(.05f,.16f,1-t));
                var colour=Color.Lerp(cut,face,SS(.009f,.053f,edge+(grit-.5f)*.032f));
                colour.a=1; return colour;
            });
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap",tex); m.SetFloat("_Smoothness",.16f);
            return Save(m,"StairwellMasonry.mat");
        }

        static void Drapes(Transform parent,Material wool)
        {
            void Strip(string name,List<Vector2> profile)
            {
                var verts=new List<Vector3>(); var uvs=new List<Vector2>(); var tris=new List<int>();
                for(int j=1;j<profile.Count;j++)
                {
                    int k=verts.Count;
                    foreach(var pt in new[]{profile[j-1],profile[j]})
                    foreach(float x in new[]{-1.96f,1.96f})
                    {
                        verts.Add(V(x,pt.y,pt.x));
                        uvs.Add(new Vector2(x<0 ? 0 : 1,(pt.x+32)/5.63f));
                    }
                    tris.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});
                }
                MakeMesh(parent,name,verts,uvs,tris,wool);
            }
            // Two cut lengths leave the inlaid arms of the royal seal visible.
            // A shallow folded hem closes each end without adding a physics surface.
            // Set the floor cloth 2 cm in from the south lip. The stair check includes its boundary.
            const float hem=CompassRadius+.02f;
            Strip("South processional runner",new List<Vector2>{new(-22.48f,.022f),new(-hem-.03f,.022f),new(-hem,.009f)});
            Strip("North processional runner",new List<Vector2>{new(hem,.009f),new(hem+.03f,.022f),new(14.696f,.022f)});
            // Exact risers of the protected stair meshes. A stock staircase rug has a different
            // rise/run and floats through this three-step dais if it is just scaled to its bounds.
            var dais=new List<Vector2>{new Vector2(14.696f,.016f)};
            for(int i=0;i<3;i++)
            {
                dais.Add(new Vector2(14.696f+i*.5f,.266f+i*.25f));
                dais.Add(new Vector2(15.196f+i*.5f,.266f+i*.25f));
            }
            dais.Add(new Vector2(16.196f,1.018f)); dais.Add(new Vector2(16.28f,1.018f));
            Strip("Dais stair damask",dais);
            var south=new List<Vector2>();
            for(int k=15;k>=0;k--)
            {
                float z=-22.5f-k*.5625f,h=-(k+1)*.375f+.016f;
                south.Add(new Vector2(z-.5625f-.004f,h)); south.Add(new Vector2(z-.004f,h));
            }
            Strip("South stair damask",south);
            report.Add("Runner continues over 16 south treads and 3 dais treads with fitted damask; R35 dais cloth retained.");
        }

        static void CornerFlags(Transform parent)
        {
            var material=parent.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            var vs=new List<Vector3>(); var uv=new List<Vector2>(); var tri=new List<int>();
            foreach(int sx in new[]{-1,1}) foreach(int sz in new[]{-1,1})
            {
                int n=vs.Count;
                vs.Add(V(sx*22.5f,-.025f,sz*22.5f)); vs.Add(V(sx*17.5f,-.025f,sz*22.5f)); vs.Add(V(sx*22.5f,-.025f,sz*17.5f));
                tri.AddRange(sx*sz<0 ? new[]{n,n+1,n+2} : new[]{n,n+2,n+1});
            }
            uv.AddRange(vs.Select(p=>new Vector2(p.x/2.1f,p.z/2.1f)));
            MakeMesh(parent,"Corner paving",vs,uv,tri,material);
        }

        static Material NightSky()
        {
            // Panoramic UV convention from WorldSky.Build. Centre the lunar disc in a light
            // of the tracery as seen from the shoulder, keeping the landscape at infinity.
            const int w=2048,h=1024;
            var eye=V(.35f,2.858f,-21.046f);
            var moon=(V(0,13.1f,33)-eye).normalized;
            var sky=Paint("WindowNight",w,h,(x,y)=>
            {
                float lat=(1-(y+.5f)/h)*Mathf.PI, lon=(.5f-(x+.5f)/w)*2*Mathf.PI;
                var d=V(Mathf.Sin(lat)*Mathf.Cos(lon),Mathf.Cos(lat),Mathf.Sin(lat)*Mathf.Sin(lon));
                float separation=Vector3.Angle(d,moon);
                // A 3-degree disc fits inside the rose from HeroStart. Keep the
                // existing painted night at its original scale outside the lunar halo.
                var skyDirection=separation<11 ? (moon+(d-moon)*Mathf.Lerp(1.6f,1,SS(4.8f,11,separation))).normalized : d;
                var old=WorldSky.SkyColor(skyDirection,moon);
                float value=.23f*old.r+.55f*old.g+.22f*old.b;
                var c=Color.Lerp(new Color(.036f,.048f,.12f),new Color(.27f,.34f,.54f),Mathf.Clamp01(value*1.55f));
                c=Color.Lerp(c,old,1-SS(3.8f,8.2f,separation));
                uint key=unchecked(((uint)x*2654435761u)^((uint)y*1597334677u));
                key=unchecked((key^(key>>16))*2246822519u);
                if(d.y>.09f && separation>7 && key%1609u==0) c+=new Color(.39f,.44f,.56f)*(.35f+(key%67u)/100f);
                return c;
            });
            var m=new Material(Shader.Find("Skybox/Panoramic"));
            m.SetTexture("_MainTex",sky); m.SetFloat("_Mapping",1); m.SetFloat("_Rotation",0);
            m.SetColor("_Tint",new Color(.5f,.5f,.5f,.5f)); m.SetFloat("_Exposure",1);
            m.DisableKeyword("_MAPPING_6_FRAMES_LAYOUT");
            return Save(m,"WindowSky.mat");
        }
    }
}
