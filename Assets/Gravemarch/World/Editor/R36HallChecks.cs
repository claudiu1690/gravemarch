using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Gravemarch.WorldEditor
{
    public static partial class R36Hall
    {
        static Mesh MeshFor(Renderer r) => r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;

        internal static string Counts(Scene scene)
        {
            var roots=scene.GetRootGameObjects();
            var all=roots.SelectMany(o=>o.GetComponentsInChildren<Renderer>()).ToArray();
            var lower=new HashSet<Renderer>();
            foreach(var lg in roots.SelectMany(o=>o.GetComponentsInChildren<LODGroup>()))
            {
                var lods=lg.GetLODs();
                if(lods.Length>0) lower.UnionWith(lods.Skip(1).SelectMany(l=>l.renderers).Except(lods[0].renderers));
            }
            var meshes=all.Where(r=>(r is MeshRenderer || r is SkinnedMeshRenderer) && r.enabled && !r.forceRenderingOff &&
                                      r.shadowCastingMode!=ShadowCastingMode.ShadowsOnly && !lower.Contains(r) && MeshFor(r)).ToArray();
            long Tris(Renderer r)
            {
                var m=MeshFor(r); long result=0;
                for(int i=0;i<m.subMeshCount;i++) if(m.GetTopology(i)==MeshTopology.Triangles) result+=m.GetIndexCount(i)/3;
                return result;
            }
            long tris=meshes.Sum(Tris);
            var proxies=all.Where(r=>r.enabled && r.shadowCastingMode==ShadowCastingMode.ShadowsOnly && MeshFor(r)).ToArray();
            var lights=roots.SelectMany(o=>o.GetComponentsInChildren<Light>()).Where(l=>l.isActiveAndEnabled).ToArray();
            int shadowLights=lights.Count(l=>l.shadows!=LightShadows.None);
            return $"visible LOD0 mesh renderers {meshes.Length} (mesh {meshes.Count(r=>r is MeshRenderer)}, skinned {meshes.Count(r=>r is SkinnedMeshRenderer)}); "+
                   $"visible LOD0 triangles {tris}; additional shadow proxies {proxies.Length} / {proxies.Sum(Tris)} triangles; "+
                   $"lights {lights.Length}, shadow lights {shadowLights}; authored colliders {roots.Sum(o=>o.GetComponentsInChildren<Collider>(true).Length)}; "+
                   $"hall targets {(meshes.Length>=500 && meshes.Length<=800 && tris<900000 && shadowLights==1 ? "met" : "outside target")}";
        }

        static Plane Side(Vector3 normal,float planeOffset) => new Plane(normal,normal*planeOffset);
        static Plane[] PlayVolume() => new[]{
            Side(Vector3.right,-22.499f),Side(Vector3.left,-22.499f),Side(Vector3.forward,-22.499f),Side(Vector3.back,-22.499f),
            Side(V(1,0,1).normalized,-39.998f/Mathf.Sqrt(2)),Side(V(-1,0,1).normalized,-39.998f/Mathf.Sqrt(2)),
            Side(V(1,0,-1).normalized,-39.998f/Mathf.Sqrt(2)),Side(V(-1,0,-1).normalized,-39.998f/Mathf.Sqrt(2)),
            Side(Vector3.up,.501f),Side(Vector3.down,-19.999f)};

        static Plane[] Route(Vector3 forward,bool landing)
        {
            var across=Vector3.Cross(Vector3.up,forward);
            var ceiling=landing ? Side(Vector3.down,3.5f) :
                new Plane((-Vector3.up-forward*(7.5f/11.25f)).normalized,forward*22.5f+Vector3.up*4);
            return new[]{Side(forward,landing ? 33.75f : 22.499f),Side(-forward,landing ? -39.75f : -33.75f),
                         Side(across,-3.999f),Side(-across,-3.999f),Side(Vector3.up,-7.49f),ceiling};
        }

        // Clip actual triangles against each convex test volume. A whole-arch AABB closes
        // an open door, and a rectangular play-floor AABB includes the four cut corners.
        static bool Intersects(Renderer r,Plane[] planes)
        {
            if(!GeometryUtility.TestPlanesAABB(planes,r.bounds)) return false;
            var mesh=MeshFor(r);
            if(!mesh) return false;
            var vertices=mesh.vertices; var matrix=r.localToWorldMatrix;
            for(int i=0;i<vertices.Length;i++) vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);
            var triangles=mesh.triangles;
            var poly=new List<Vector3>(16); var next=new List<Vector3>(16);
            for(int i=0;i<triangles.Length;i+=3)
            {
                poly.Clear(); poly.Add(vertices[triangles[i]]); poly.Add(vertices[triangles[i+1]]); poly.Add(vertices[triangles[i+2]]);
                foreach(var plane in planes)
                {
                    next.Clear();
                    var a=poly[poly.Count-1]; float da=plane.GetDistanceToPoint(a);
                    foreach(var b in poly)
                    {
                        float db=plane.GetDistanceToPoint(b);
                        if((da>=0)!=(db>=0)) next.Add(Vector3.LerpUnclamped(a,b,da/(da-db)));
                        if(db>=0) next.Add(b);
                        a=b;da=db;
                    }
                    (poly,next)=(next,poly);
                    if(poly.Count==0) break;
                }
                if(poly.Count!=0) return true;
            }
            return false;
        }

        // Two-sided Moller-Trumbore against authored render meshes. Physics rays cannot
        // prove that the rose admits light: scenery deliberately has no physics geometry.
        static bool BlocksRay(Renderer renderer,Ray ray)
        {
            if(!renderer.bounds.IntersectRay(ray)) return false;
            var mesh=MeshFor(renderer);
            var vertices=mesh.vertices; var faces=mesh.triangles;
            var matrix=renderer.worldToLocalMatrix;
            var origin=matrix.MultiplyPoint3x4(ray.origin);var direction=matrix.MultiplyVector(ray.direction);
            for(int i=0;i<faces.Length;i+=3)
            {
                var a=vertices[faces[i]];var ab=vertices[faces[i+1]]-a;var ac=vertices[faces[i+2]]-a;
                var p=Vector3.Cross(direction,ac);float det=Vector3.Dot(ab,p);
                if(Mathf.Abs(det)<1e-8f) continue;
                var from=origin-a;
                float u=Vector3.Dot(from,p)/det;
                if(u<0 || u>1) continue;
                var q=Vector3.Cross(from,ab);float v=Vector3.Dot(direction,q)/det;
                if(v>=0 && u+v<=1 && Vector3.Dot(ac,q)/det>.001f) return true;
            }
            return false;
        }

        static void ValidateGeometry(Scene scene)
        {
            var play=PlayVolume();
            var stairs=new[]{Vector3.right,Vector3.back,Vector3.left}.SelectMany(d=>new[]{Route(d,false),Route(d,true)}).ToArray();
            var errors=new List<string>();
            var field=markers.transform;
            var oldDais=field.Find("Architecture/Dais");
            var oldCloth=field.Find("Architecture/R35_Dress_Cloth");
            var wards=field.Find("Fx");
            var oldStairs=field.Find("Stairs");
            var ledgers=hall.Find("Carved floor slabs");
            var cloth=hall.Find("Floor textiles");
            var all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Renderer>()).Where(r=>
                r.enabled && !r.forceRenderingOff && r.shadowCastingMode!=ShadowCastingMode.ShadowsOnly &&
                (r is MeshRenderer || r is SkinnedMeshRenderer) && MeshFor(r)).ToArray();
            foreach (var r in all)
            {
                if (r.transform.IsChildOf(oldDais) || r.transform.IsChildOf(oldCloth) || r.transform.IsChildOf(oldStairs) ||
                    (r.transform.IsChildOf(wards) && (r.name=="DaisRune" || r.transform.parent.name.StartsWith("Ward_")))) continue;
                if(r.name=="Dais stair damask" || r.name=="South stair damask")
                {
                    var mf=r.GetComponent<MeshFilter>();
                    // Each corner must rest on a real tread or riser (profiles are in world metres).
                    bool dais=r.name.StartsWith("Dais");
                    foreach(var v in mf.sharedMesh.vertices)
                    {
                        float tread=dais ? .5f : .5625f, rise=dais ? .25f : .375f;
                        float station=(v.z-(dais ? 14.7f : -22.5f))/tread;
                        float top=dais ? Mathf.Clamp((Mathf.FloorToInt(station)+1)*rise,0,1) : Mathf.Floor(station)*rise;
                        bool atRiser=Mathf.Abs(station-Mathf.Round(station))*tread<=.008f;
                        float allowance=atRiser ? rise+.026f : .026f;
                        if(Mathf.Abs(v.y-top)>allowance) { errors.Add(r.name+" above a stair tread"); break; }
                    }
                    continue;
                }
                if((r.transform.IsChildOf(ledgers) || r.transform.IsChildOf(cloth)) && r.bounds.max.y>=.2f)
                    errors.Add(r.name+" crosses the 0.2 m floor dressing limit");
                if(Intersects(r,play)) errors.Add(r.name+" crosses the playable octagon above 0.5 m and below 20 m");
                if(r.transform.IsChildOf(hall))
                    for(int i=0;i<stairs.Length;i++) if(Intersects(r,stairs[i])) errors.Add(r.name+" intrudes in "+"ESW"[i/2]+" stair");
            }
            // Trace only against the new corridor geometry: the distant sky, a
            // foreground jamb or a proxy cannot produce a false positive here.
            foreach(string name in new[]{"East stairwell","West stairwell"})
            {
                var corridor=hall.Find("Three open portals/"+name);
                var lining=corridor.GetComponentsInChildren<MeshRenderer>()
                    .Where(r=>r.name=="Undercroft vault" && r.enabled).ToArray();
                float sign=name.StartsWith("East") ? 1 : -1;
                int covered=0,total=0;
                foreach(float shoulder in new[]{-2.8f,0,2.8f})
                foreach(float y in new[]{1.5f,2.85f})
                foreach(float slope in new[]{-.14f,0,.10f})
                {
                    total++;
                    var ray=new Ray(V(20*sign,y,shoulder),V(sign,slope,0).normalized);
                    if(lining.Any(r=>BlocksRay(r,ray))) covered++;
                }
                report.Add($"{name}: stone behind {covered}/{total} sampled eye-height portal rays.");
                if(covered!=total) errors.Add(name+" opens to sky behind the flight");
            }
            report.Add("Bounds/triangle clearance: "+(errors.Count==0 ? "PASS" : "FAIL")+"; protected dais, stairs, wards and flush textiles accounted for. E/S/W width 8 m. "+
                       $"Checked {all.Length} active mesh renderers.");
            report.AddRange(errors.Distinct());
            if(hall.GetComponentsInChildren<Collider>(true).Length!=0) errors.Add("Collider on new hall");
            var lamps=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Light>()).Where(l=>l.enabled && l.shadows!=LightShadows.None).ToArray();
            if(lamps.Length!=1 || lamps[0]!=RenderSettings.sun) errors.Add("Expected Moon as the sole shadow light");
            if(errors.Count!=0) throw new InvalidOperationException(string.Join("\n",errors.Distinct()));
            var opening=hall.GetComponentsInChildren<Transform>().Single(t=>t.name=="Great Window");
            var b=DrawnBounds(opening.gameObject);
            var start=markers.bossSeat.position+Vector3.up*1.5f;
            var towardMoon=-RenderSettings.sun.transform.forward;
            var at=start+towardMoon*((b.center.z-start.z)/towardMoon.z);
            // Probe the actual merged shadow proxies and any unmerged casters.
            // The visible slats remain in the shot after their shadow was removed.
            var castMeshes=hall.GetComponentsInChildren<MeshRenderer>()
                .Where(r=>r.enabled && r.shadowCastingMode!=ShadowCastingMode.Off && MeshFor(r)).ToArray();
            int lit=0,probes=0;
            foreach(float height in new[]{.8f,1.5f,2.4f,3.1f}) foreach(float x in new[]{-.4f,0,.4f})
            {
                var ray=new Ray(markers.bossSeat.position+V(x,height,0),towardMoon);
                if(!castMeshes.Any(r=>BlocksRay(r,ray))) lit++;
                probes++;
            }
            report.Add($"BossSeat chest ray meets the window plane at {at:F2}; unblocked body samples {lit}/{probes}. Unglazed frame {b}.");
            var shafts=all.Where(r=>r.name.StartsWith("Arcade shaft")).ToArray();
            var wallBays=all.Where(r=>r.name.StartsWith("Wall bay") || r.name.StartsWith("Wall Wall bay")).ToArray();
            bool Eligible(Renderer r) => r.gameObject.layer==0 && r.bounds.size.y>=.6f &&
                !r.forceRenderingOff && r.sharedMaterials.Any(m=>m && m.renderQueue<3000);
            report.Add($"CameraOccluders opaque fade candidates: shafts {shafts.Count(Eligible)}/{shafts.Length}, wall bays {wallBays.Count(Eligible)}/{wallBays.Length}. Arch openings omit the wall keyword to avoid solid camera boxes across the stairs.");
            report.Add("Roofless throughout the fighting octagon. North wall head 14 m; raised rose crown 17.85 m above the lower lancets; towers beyond the apse.");
        }
    }
}
