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
            static readonly string[] EmissionColors = { "_Emission_Color", "_Emission_Colour", "_EmissionColor" };
            static readonly string[] BaseTints = { "_BaseColor", "_Tint", "_Color" };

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

            public void CheckMaterials(List<string> errors)
            {
                int count=0, before=errors.Count;
                string prefix=GenDir+f.key+"_";
                var materials = f.root.GetComponentsInChildren<Renderer>(true)
                    .SelectMany(renderer => renderer.sharedMaterials).Where(material => material).Distinct();
                foreach (var mat in materials)
                {
                    string path=AssetDatabase.GetAssetPath(mat);
                    if (!path.StartsWith(prefix,StringComparison.Ordinal)) continue;
                    count++;
                    if (!mat || !mat.shader || mat.shader.name=="Hidden/InternalErrorShader")
                    {
                        errors.Add("Unreadable R37 material or shader: "+path);
                        continue;
                    }
                    string slot=AtlasSlots.FirstOrDefault(mat.HasProperty);
                    var map=slot==null ? null : mat.GetTexture(slot);
                    string mapPath=map ? AssetDatabase.GetAssetPath(map) ?? "" : "";
                    bool fireOrWindow=path==prefix+"EmberSlits.mat";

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
                        Check(prop,mat.GetColor(prop)*gain,1.5f);
                    }
                }
                if (count==0) errors.Add("No generated R37 materials bound under "+f.root.name);
                f.notes.Add($"R37 material luminance: {count} materials, {errors.Count-before} violations. " +
                    "Base limit 0.9 (mapped unit tint 1), emission 1.5. HDR exception: EmberSlits.");
            }

            public void ReportDensity()
            {
                // Count prefab instances once, after alignment, including the parts of composite towers.
                foreach (var parent in new[]{f.architecture,f.props})
                    foreach (Transform row in parent)
                        f.notes.Add($"{row.name}: {placed.Count(go=>go.transform.IsChildOf(row))} placed pieces.");
                var centres=placed.Select(go=>BoundsOf(go).center).ToArray();
                f.notes.Add("Dressing density by 40 m from HeroStart (prefab centres; west = -X, east = +X; near = within 25 m; verge = 6 to 15.5 m inclusive).");
                for (int start=-120;start<360;start+=40)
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
