using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static WorldKit;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static partial class R37Gate
    {
        sealed partial class Dressing
        {
            static readonly string[] AtlasSlots = { "_Albedo_Map", "_Main_Texture", "_BaseMap", "_MainTex" };
            const string DungeonRealmsMaterialGuid = "2a12d3fc0532ba64e972160db18dfd99";
            static readonly string[] EmissionColors = { "_Emission_Color", "_Emission_Colour", "_EmissionColor" };
            static readonly string[] BaseTints = { "_BaseColor", "_Tint", "_Color" };
            readonly Dictionary<(Material,string),Material> finishes = new();
            readonly Dictionary<(Texture,string),Texture2D> palettes = new();

            void Recolour(GameObject go,string finish)
            {
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                    var slots=r.sharedMaterials;
                    for (int i=0;i<slots.Length;i++)
                    {
                        var src=slots[i];
                        if (!src) throw new InvalidDataException("Missing source material on "+go.name);
                        if (!finishes.TryGetValue((src,finish),out var mat))
                            finishes[(src,finish)]=mat=FieldMaterial(src,finish);
                        slots[i]=mat;
                    }
                    r.sharedMaterials=slots;
                }
            }

            Material FieldMaterial(Material src,string finish)
            {
                bool canvas=finish=="HostCanvas", basket=finish=="CourtHearth";
                // Brick, cut stone and tiled floors project multiple maps in world space.
                // Keep the actual shader, its tiling and its complete set of textures.
                if (!canvas && (src.HasProperty("_Triplanar_Texture_Side") || src.HasProperty("_Base_Texture")))
                    return src;
                string slot=AtlasSlots.FirstOrDefault(p=>src.HasProperty(p) && src.GetTexture(p));
                if (canvas && slot==null) throw new InvalidDataException("Missing tent albedo atlas on "+src.name);
                if (slot==null) return src;
                var original=src.GetTexture(slot);
                var copy=new Material(src);
                var atlas=FieldAtlas(original,basket?"Hearth":finish);
                foreach (var key in AtlasSlots)
                    if (src.HasProperty(key) && src.GetTexture(key)==original)
                        copy.SetTexture(key,atlas);
                string id=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(src));
                // The Dungeon Realms field pieces are poles, ropes, fences and spikes on the same atlas as its tents.
                if (canvas || basket || (id==DungeonRealmsMaterialGuid && finish=="Field"))
                    DisableSurfaceEmission(copy);
                else if (src.HasProperty("_Emission_Map") && src.GetTexture("_Emission_Map") is Texture emission)
                    copy.SetTexture("_Emission_Map",FieldAtlas(emission,finish=="Hearth"?"Coals":"Emissive"));
                if (basket)
                {
                    copy.SetColor("_BaseColor",Hex("976E48"));
                    copy.SetFloat("_Smoothness",.08f);
                }
                // Hold the weathered, pegged canvas taut where the ink meets its surface.
                if (canvas && copy.HasProperty("_Breeze_Amplitude")) copy.SetFloat("_Breeze_Amplitude",0);
                return f.Asset(finish+"_"+id,copy,".mat");
            }

            static void DisableSurfaceEmission(Material mat)
            {
                // Synty's graphs branch on floats. Their unassigned emission texture samples white.
                if (mat.HasProperty("_Enable_Emission")) mat.SetFloat("_Enable_Emission",0);
                if (mat.HasProperty("_Emission_Amount")) mat.SetFloat("_Emission_Amount",0);
                foreach (var prop in EmissionColors)
                    if (mat.HasProperty(prop)) mat.SetColor(prop,Color.black);
                mat.DisableKeyword("_EMISSION");
                mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            void UpgradeOldTentMaterials()
            {
                // Pass 2 left these two unused, generated variants on disk with the pack's 4.59 white tint.
                // Upgrade that exact signature so the same full-directory audit works on warm and clean builds.
                foreach (var role in new[]{"Canvas","Ochre"})
                {
                    string path=GenDir+f.key+"_"+role+"_"+DungeonRealmsMaterialGuid+".mat";
                    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (!mat || !mat.HasProperty("_Emission_Color")) continue;
                    var color=mat.GetColor("_Emission_Color");
                    if (!Mathf.Approximately(color.r,4.594794f) || color.r!=color.g || color.r!=color.b) continue;
                    DisableSurfaceEmission(mat);
                    EditorUtility.SetDirty(mat);
                }
            }

            Texture2D FieldAtlas(Texture source,string finish)
            {
                if (!palettes.TryGetValue((source,finish),out var result))
                    palettes[(source,finish)]=result=Palette(source,finish);
                return result;
            }

            static Color FinishColor(Color c,string finish)
            {
                Color.RGBToHSV(c,out float h,out float s,out float v);
                bool reserved=s>.19f && (h<.075f || h>.83f);
                switch (finish)
                {
                    case "Captured":
                    case "HostCanvas":
                        // Map every swatch, including the blue and yellow Dungeon Realms roofs.
                        // Value differences retain the patched panels, leather and timber grain.
                        h=.084f+.023f*c.g; s=.46f+.15f*v; v=.072f+.25f*v; break;
                    case "Standard":
                        h=.655f; s=.61f; v*=.44f; break;
                    case "Hearth":
                        h=.089f+.018f*v; v=.08f+(.32f+.15f*s)*v; s=.45f+.20f*s; break;
                    case "Coals":
                        h=.096f; s=.84f; v*=.44f; break;
                    case "Leather":
                        h=.099f; s=.37f+.20f*s; v=.18f+.57f*v; break;
                    default:
                        if (reserved) { h=.105f; s=Mathf.Max(.44f,s*.86f); }
                        else if (s<.15f && finish!="Emissive") { h=.62f; s=.22f; }
                        break;
                }
                var result=Color.HSVToRGB(h,s,v);
                result.a=c.a;
                return result;
            }

            Mesh EmberMark()
            {
                // The three tapered strokes echo the mark on the captured keep banner.
                var mesh=new Mesh {
                    vertices=new[]{new Vector3(-.47f,-.31f),new Vector3(-.52f,.31f),new Vector3(-.16f,-.06f),
                        new Vector3(-.13f,-.66f),new Vector3(.09f,.82f),new Vector3(.20f,-.28f),
                        new Vector3(.26f,-.12f),new Vector3(.56f,.42f),new Vector3(.49f,-.38f)},
                    triangles=new[]{0,1,2,3,4,5,6,7,8}
                };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return f.Asset("HostEmberMark",mesh);
            }

            void StampTent(GameObject tent)
            {
                // Fit the stencil inside one real roof triangle, including the posed camp-tent skins.
                // Its incircle is contained by the face even on the round tents and patched awnings.
                var bounds=BoundsOf(tent);
                Vector3 towardRoad=Vector3.left*Mathf.Sign(bounds.center.x);
                Vector3 centre=default, normal=Vector3.up;
                float best=0, radius=0;
                void Roof(Mesh mesh,Transform part)
                {
                    var v=mesh.vertices;
                    var tri=mesh.triangles;
                    for (int i=0;i<v.Length;i++) v[i]=part.TransformPoint(v[i]);
                    for (int i=0;i<tri.Length;i+=3)
                    {
                        Vector3 a=v[tri[i]], b=v[tri[i+1]], c=v[tri[i+2]];
                        var cross=Vector3.Cross(b-a,c-a);
                        if (cross.y<=0) continue;
                        var n=cross.normalized;
                        if (n.y<.18f) continue;
                        float la=(b-c).magnitude, lb=(a-c).magnitude, lc=(b-a).magnitude, perimeter=la+lb+lc;
                        var p=(la*a+lb*b+lc*c)/perimeter;
                        float elevation=(p.y-bounds.min.y)/bounds.size.y;
                        if (elevation<.42f) continue;
                        float r=cross.magnitude/perimeter;
                        float score=r*elevation*(1.1f+Vector3.Dot(n,towardRoad));
                        if (score<=best) continue;
                        best=score; centre=p; normal=n; radius=r;
                    }
                }
                foreach (var mf in tent.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh) Roof(mf.sharedMesh,mf.transform);
                foreach (var skin in tent.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var posed=new Mesh();
                    try { skin.BakeMesh(posed,false); Roof(posed,skin.transform); }
                    finally { Object.DestroyImmediate(posed); }
                }
                if (best<=0) throw new InvalidDataException("Missing roof face for ember mark on "+tent.name);
                var ink=f.MeshObject("Ember mark",tent.transform.parent,emberMark,emberInk).transform;
                var up=Vector3.ProjectOnPlane(normal.y>.96f ? -towardRoad : Vector3.up,normal);
                ink.SetPositionAndRotation(centre+normal*.016f,Quaternion.LookRotation(-normal,up));
                ink.localScale=Vector3.one*Mathf.Min(radius,1.55f);
            }

            Texture2D Palette(Texture source,string finish)
            {
                int w=source.width,h=source.height;
                var previous=RenderTexture.active;
                bool srgb=GL.sRGBWrite;
                var rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                var image=new Texture2D(w,h,TextureFormat.RGBA32,false);
                try
                {
                    GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                    Graphics.Blit(source,rt);
                    RenderTexture.active=rt;
                    image.ReadPixels(new Rect(0,0,w,h),0,0);
                    var pixels=image.GetPixels32();
                    for (int i=0;i<pixels.Length;i++) pixels[i]=FinishColor(pixels[i],finish);
                    if (finish=="HostCanvas")
                    {
                        // Even the lightest albedo swatch in the charred palette is only 82/255 sRGB.
                        byte peak=pixels.Max(p=>Math.Max(p.r,Math.Max(p.g,p.b)));
                        if (peak>102) throw new InvalidDataException($"Canvas atlas {source.name} peaks at {peak}/255 (limit 102).");
                        f.notes.Add($"Canvas atlas {source.name}: brightest RGB channel {peak}/255 sRGB.");
                    }
                    if (finish=="Deck") DeckBoards(pixels,w,h);
                    image.SetPixels32(pixels); image.Apply();
                    string id=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
                    return SaveTexture(f.key+"_"+finish+"_Atlas_"+id,image,source.wrapMode==TextureWrapMode.Clamp,true,Mathf.NextPowerOfTwo(Math.Max(w,h)));
                }
                finally
                {
                    RenderTexture.active=previous; GL.sRGBWrite=srgb;
                    RenderTexture.ReleaseTemporary(rt);
                    if (image) Object.DestroyImmediate(image);
                }
            }

            static void DeckBoards(Color32[] atlas,int width,int height)
            {
                // The drawbridge FBX unwraps its timber horizontally in this single swatch.
                // Rotate the pack's tiled planks into that chart. All iron, rivet and edge UVs stay on the atlas.
                const string path="Assets/Synty/PolygonDarkFortress/Textures/Env/Planks_Texture_01.png";
                var planks=new Texture2D(2,2,TextureFormat.RGBA32,false);
                try
                {
                    if (!planks.LoadImage(File.ReadAllBytes(path)))
                        throw new InvalidDataException("Unreadable deck planks: "+path);
                    planks.wrapMode=TextureWrapMode.Repeat;
                    var seam=Hex("42321F");
                    var oak=Hex("B49055");
                    for (int y=height*3/8;y<height/2;y++)
                    for (int x=width/2;x<width;x++)
                    {
                        float u=(x+.5f)/width-.5f, v=(y+.5f)/height-.375f;
                        float cut=planks.GetPixelBilinear(v*4.1f,u*6.7f).grayscale;
                        var original=(Color)atlas[y*width+x];
                        var board=Color.Lerp(seam,oak,Mathf.Clamp01((cut-.045f)*4.7f));
                        board*=.81f+.74f*original.grayscale;
                        board.a=original.a;
                        atlas[y*width+x]=board;
                    }
                }
                finally { Object.DestroyImmediate(planks); }
            }

            public void CheckMaterials(List<string> errors)
            {
                int count=0, before=errors.Count;
                string prefix=GenDir+f.key+"_";
                foreach (var guid in AssetDatabase.FindAssets("t:Material",new[]{GenDir.TrimEnd('/')}))
                {
                    string path=AssetDatabase.GUIDToAssetPath(guid);
                    if (!Path.GetFileName(path).StartsWith("R37_",StringComparison.Ordinal)) continue;
                    count++;
                    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (!mat || !mat.shader || mat.shader.name=="Hidden/InternalErrorShader")
                    {
                        errors.Add("Unreadable R37 material or shader: "+path);
                        continue;
                    }
                    string slot=AtlasSlots.FirstOrDefault(mat.HasProperty);
                    var map=slot==null ? null : mat.GetTexture(slot);
                    string mapPath=map ? AssetDatabase.GetAssetPath(map) ?? "" : "";
                    bool canvas=path.StartsWith(prefix+"HostCanvas_",StringComparison.Ordinal);
                    bool fireOrWindow=path==prefix+"Fire_FireFrames_01.mat" || path==prefix+"Fire_Ember_01.mat" ||
                        path==prefix+"EmberSlits.mat";
                    if (canvas && (!mapPath.StartsWith(prefix+"HostCanvas_Atlas_",StringComparison.Ordinal) ||
                        mat.IsKeywordEnabled("_EMISSION") ||
                        (mat.HasProperty("_Enable_Emission") && mat.GetFloat("_Enable_Emission")!=0) ||
                        (mat.HasProperty("_Emission_Amount") && mat.GetFloat("_Emission_Amount")!=0)))
                        errors.Add($"Tent requires its saved charred albedo atlas and disabled emission: {path}");

                    void Check(string property,Color color,float limit)
                    {
                        float y=.2126f*color.r+.7152f*color.g+.0722f*color.b;
                        if (float.IsNaN(y) || float.IsInfinity(y) || (!fireOrWindow && y>limit))
                            errors.Add($"{path} {property} luminance {y:G5} (limit {limit:G3}), RGB {color:F4}");
                    }
                    string tint=BaseTints.FirstOrDefault(mat.HasProperty);
                    if (tint==null) errors.Add("Unknown R37 base colour property: "+path);
                    else
                    {
                        var c=mat.GetColor(tint);
                        // Unit white multiplies a real albedo texture without changing it (including the ground).
                        bool identity=mapPath.StartsWith("Assets/",StringComparison.Ordinal) && c.r==1 && c.g==1 && c.b==1;
                        Check(tint,c,identity ? 1 : .9f);
                    }
                    foreach (var prop in EmissionColors)
                    {
                        if (!mat.HasProperty(prop)) continue;
                        float gain=mat.HasProperty("_Emission_Amount") ? Mathf.Max(1,mat.GetFloat("_Emission_Amount")) : 1;
                        Check(prop,mat.GetColor(prop)*gain,canvas ? 0 : 1.5f);
                    }
                }
                if (count==0) errors.Add("No generated R37 materials found in "+GenDir);
                f.notes.Add($"R37 material luminance: {count} materials, {errors.Count-before} violations. " +
                    "Base limit 0.9 (mapped unit tint 1), emission 1.5, tent emission 0. HDR exceptions: Fire_FireFrames_01, Fire_Ember_01, EmberSlits.");
            }

            public void ReportDensity()
            {
                // Count prefab instances once, after alignment, including the parts of composite towers.
                foreach (var parent in new[]{f.architecture,f.props})
                    foreach (Transform row in parent)
                        f.notes.Add($"{row.name}: {placed.Count(go=>go.transform.IsChildOf(row))} placed pieces.");
                var centres=placed.Select(go=>BoundsOf(go).center).ToArray();
                f.notes.Add("Dressing density by 40 m from HeroStart (prefab centres; west = -X, east = +X; near = within 25 m; verge = 6 to 15.5 m inclusive).");
                for (int start=-40;start<RoadEnd+40;start+=40)
                {
                    var band=centres.Where(p=>p.z>=start && p.z<start+40).ToArray();
                    int west=band.Count(p=>p.x<-.01f), east=band.Count(p=>p.x>.01f);
                    int nearWest=band.Count(p=>p.x<-.01f && p.x>=-25);
                    int nearEast=band.Count(p=>p.x>.01f && p.x<=25);
                    int vergeWest=band.Count(p=>p.x>=-15.5f && p.x<=-6);
                    int vergeEast=band.Count(p=>p.x>=6 && p.x<=15.5f);
                    f.notes.Add($"[{start},{start+40}) m: west {west} ({nearWest} near, {vergeWest} verge), east {east} ({nearEast} near, {vergeEast} verge), centre {band.Length-west-east}.");
                }
            }

            public void CheckBreach(List<string> errors)
            {
                int overhead=0, wet=0;
                bool Water(string label)
                {
                    string s=(label??"").Replace("RedwaterGate","").ToLowerInvariant();
                    return s.Contains("water") || s.Contains("river") || s.Contains("wading") || s.Contains("foam");
                }
                void CheckName(string label)
                {
                    if (Water(label)) { errors.Add("Water asset: "+label); wet++; }
                }
                bool InOpening(Bounds b) => b.min.x < Gap/2-.025f && b.max.x > -Gap/2+.025f &&
                    b.min.z < GateZ+1.8f && b.max.z > DitchZ-6.7f && b.max.y > .50f;
                foreach (var t in f.root.GetComponentsInChildren<Transform>(true)) CheckName(t.name);
                foreach (var mf in f.root.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh) CheckName(mf.sharedMesh.name);
                foreach (var behaviour in f.root.GetComponentsInChildren<MonoBehaviour>(true))
                    if (behaviour) CheckName(behaviour.GetType().Name);
                var checkedMats=new HashSet<Material>();
                foreach (var r in f.root.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials)
                        if (m && checkedMats.Add(m)) { CheckName(m.name); CheckName(m.shader.name); }
                    if (r is ParticleSystemRenderer) continue; // live bounds need simulation; check their emitters below
                    if (InOpening(r.bounds)) { errors.Add("Overhead in gate opening: "+r.name); overhead++; }
                    var b=r.bounds;
                    bool pocketEdge=(b.max.z>=EngineYard-16 && b.min.z<=EngineYard+16) ||
                        (b.max.z>=GateCourt-15 && b.min.z<=GateCourt+15);
                    float setback=pocketEdge ? 14 : 15.5f;
                    bool besideRoad=b.max.z>=-11 && b.min.z<=RoadEnd+14 && b.max.x>-setback && b.min.x<setback;
                    if (besideRoad && b.max.y>.51f) errors.Add("High road-side piece: "+r.name+" "+b);
                }
                foreach (var p in f.air.GetComponentsInChildren<ParticleSystem>(true))
                    if (Mathf.Abs(p.transform.position.x)<12 && p.transform.position.z>DitchZ-7 && p.transform.position.z<GateZ+2)
                    { errors.Add("Emitter in gate opening: "+p.name); overhead++; }
                foreach (var c in f.root.GetComponentsInChildren<Collider>(true))
                {
                    var b=c.bounds;
                    bool gatePlane=b.min.z<GateZ+1 && b.max.z>GateZ-1;
                    bool aboveDeck=b.min.x<5.5f && b.max.x>-5.5f;
                    if (InOpening(b) && (gatePlane || aboveDeck || b.min.y>.50f))
                    { errors.Add("Collider intrudes into gate opening: "+c.name); overhead++; }
                }
                foreach (var l in f.lights.GetComponentsInChildren<Light>(true))
                {
                    Color.RGBToHSV(l.color,out float hue,out float sat,out _);
                    if (sat>.30f && (hue<.055f || hue>.82f)) errors.Add("Red or magenta light: "+l.name);
                }
                for (int i=0;i<towers.Length;i++)
                {
                    if (!towers[i]) { errors.Add("Missing gate tower"); continue; }
                    var b=BoundsOf(towers[i]);
                    float edge=i==0 ? -b.max.x : b.min.x;
                    f.notes.Add($"Gate tower {i+1}: axis {Mathf.Abs(b.center.x):F2} m, nearest face {edge:F2} m from road centre.");
                    if (edge<14) errors.Add("Gate tower inside 14 m setback");
                }
                float gap=toes.All(g=>g) ? BoundsOf(toes[1]).min.x-BoundsOf(toes[0]).max.x : 0;
                if (Mathf.Abs(gap-Gap)>.025f) errors.Add("Expected 24 m clear between wall toes");
                if (!bridge) errors.Add("Missing fallen bridge");
                else
                {
                    var b=BoundsOf(bridge);
                    if (b.min.x>-5.5f || b.max.x<5.5f || b.min.z>DitchZ-6.6f ||
                        b.max.z<DitchZ+6.6f || b.max.y>.25f) errors.Add("Drawbridge does not span the dry ditch at road level");
                    f.notes.Add("Drawbridge bounds "+b);
                }
                f.notes.Add($"Measured breach {gap:F2} m. Overhead violations {overhead}. Water objects/materials {wet}.");
            }
        }
    }
}
