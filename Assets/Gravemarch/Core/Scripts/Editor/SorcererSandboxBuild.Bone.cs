using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    public sealed partial class SorcererSandboxBuild
    {
        // Preserve the pack's vertex streams, submeshes and material UVs. Shuriken
        // can then read the scene-owned mesh in a player with CPU access stripped.
        static Mesh ReadableParticleMesh(Mesh source)
        {
            using var input = MeshUtility.AcquireReadOnlyMeshData(source);
            var view = input[0];
            var mesh = new Mesh { name = source.name + " (Sorcerer particles)" };
            mesh.SetVertexBufferParams(view.vertexCount, source.GetVertexAttributes());
            for (int stream=0;stream<view.vertexBufferCount;stream++)
            {
                var bytes = view.GetVertexData<byte>(stream);
                mesh.SetVertexBufferData(bytes,0,0,bytes.Length,stream);
            }
            if (view.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16)
            {
                var indices = view.GetIndexData<ushort>();
                mesh.SetIndexBufferParams(indices.Length,view.indexFormat);
                mesh.SetIndexBufferData(indices,0,0,indices.Length);
            }
            else
            {
                var indices = view.GetIndexData<uint>();
                mesh.SetIndexBufferParams(indices.Length,view.indexFormat);
                mesh.SetIndexBufferData(indices,0,0,indices.Length);
            }
            mesh.subMeshCount = view.subMeshCount;
            for (int i=0;i<view.subMeshCount;i++) mesh.SetSubMesh(i,view.GetSubMesh(i));
            mesh.bounds = source.bounds;
            mesh.UploadMeshData(false);
            return mesh;
        }

        static void PrepareParticleMeshes(SorcererCatalogue cat)
        {
            var copies = new Dictionary<Mesh,Mesh>();
            var bindings = new List<SorcererCatalogue.ParticleMeshes>();
            foreach (var kit in cat.effects)
            {
                var renderers = kit.prefab.GetComponentsInChildren<ParticleSystemRenderer>(true);
                for (int i=0;i<renderers.Length;i++)
                {
                    var r = renderers[i];
                    if (r.renderMode != ParticleSystemRenderMode.Mesh || r.meshCount == 0) continue;
                    var slots = new Mesh[r.meshCount];
                    r.GetMeshes(slots);
                    if (!slots.Any(m => m && !m.isReadable)) continue;
                    for (int j=0;j<slots.Length;j++)
                    {
                        var original = slots[j];
                        if (!original || original.isReadable) continue;
                        if (!copies.TryGetValue(original,out var readable))
                            copies.Add(original,readable = ReadableParticleMesh(original));
                        slots[j] = readable;
                    }
                    bindings.Add(new SorcererCatalogue.ParticleMeshes { key = kit.key, renderer = i, meshes = slots });
                }
            }
            cat.particleMeshes = bindings.ToArray();
        }

        // Clip the owned crystal on its two central planes. Seal each cut so all four
        // falling pieces have solid interior faces, including in the shadow caster.
        static Mesh[] SplitIceCore(Mesh source)
        {
            using var data=MeshUtility.AcquireReadOnlyMeshData(source);
            using var vertices=new NativeArray<Vector3>(source.vertexCount,Allocator.Temp);
            using var uv=new NativeArray<Vector2>(source.vertexCount,Allocator.Temp);
            using var indices=new NativeArray<int>((int)source.GetIndexCount(0),Allocator.Temp);
            data[0].GetVertices(vertices);data[0].GetUVs(0,uv);data[0].GetIndices(indices,0);
            var center=source.bounds.center;
            var pieces=new Mesh[4];
            for(int part=0;part<4;part++)
            {
                var baked=new List<Vector3>();var coords=new List<Vector2>();var faces=new List<int>();
                var axes=new[]{Vector3.right*((part&1)==0?-1:1),Vector3.forward*((part&2)==0?-1:1)};
                for(int i=0;i<indices.Length;i+=3)
                {
                    var poly=new List<(Vector3 p,Vector2 uv)>();
                    for(int j=0;j<3;j++) poly.Add((vertices[indices[i+j]],uv[indices[i+j]]));
                    foreach(var axis in axes)
                    {
                        var clipped=new List<(Vector3,Vector2)>();
                        for(int j=0;j<poly.Count;j++)
                        {
                            var a=poly[j];var b=poly[(j+1)%poly.Count];
                            float da=Vector3.Dot(a.p-center,axis),db=Vector3.Dot(b.p-center,axis);
                            if(da>=0) clipped.Add(a);
                            if((da<0 && db>0)||(da>0 && db<0))
                            {
                                float t=da/(da-db);
                                clipped.Add((Vector3.Lerp(a.p,b.p,t),Vector2.Lerp(a.uv,b.uv,t)));
                            }
                        }
                        poly=clipped;
                    }
                    if(poly.Count<3) continue;
                    for(int j=1;j+1<poly.Count;j++) Tri(poly[0],poly[j],poly[j+1]);
                    for(int j=0;j<poly.Count;j++)
                    {
                        var a=poly[j];var b=poly[(j+1)%poly.Count];
                        if(axes.Any(axis=>Mathf.Abs(Vector3.Dot(axis,a.p-center))<.00001f &&
                            Mathf.Abs(Vector3.Dot(axis,b.p-center))<.00001f))
                            Tri(b,a,(center,Vector2.one*.5f));
                    }
                }
                var mesh=pieces[part]=new Mesh{name="Fractured ice "+part};
                mesh.SetVertices(baked);mesh.SetUVs(0,coords);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                void Tri((Vector3 p,Vector2 uv) a,(Vector3 p,Vector2 uv) b,(Vector3 p,Vector2 uv) c)
                {
                    if(Vector3.Cross(b.p-a.p,c.p-a.p).sqrMagnitude<1e-14f) return;
                    foreach(var v in new[]{a,b,c}) { faces.Add(baked.Count); baked.Add(v.p); coords.Add(v.uv); }
                }
            }
            return pieces;
        }

        // An original octahedron for the sockets and their separate glow geometry.
        static Mesh SocketMesh()
        {
            var mesh = new Mesh { name = "Sorcerer socket" };
            mesh.vertices = new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.forward, Vector3.right, Vector3.back };
            mesh.triangles = new[] { 0,2,3, 0,3,4, 0,4,5, 0,5,2, 1,3,2, 1,4,3, 1,5,4, 1,2,5 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void MeasureIce(SorcererCatalogue cat)
        {
            bool previous = cat.useFallbackIce;
            try
            {
                foreach (bool fallback in new[]{ false, true })
                {
                    cat.useFallbackIce = fallback;
                    var probe = new GameObject("Measure Glacier Heart");
                    probe.transform.SetParent(cat.transform, false);
                    try
                    {
                        var roll = SorcererProps.Boulder(probe.transform, cat);
                        var points = new HashSet<Vector3>();
                        foreach (var filter in roll.GetComponentsInChildren<MeshFilter>())
                        {
                            var mesh = filter.sharedMesh;
                            using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
                            using var vertices = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
                            data[0].GetVertices(vertices);
                            var toOrb = roll.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                            foreach (var vertex in vertices)
                                points.Add(toOrb.MultiplyPoint3x4(vertex));
                        }
                        // Measure the actual tip-to-tip diameter, independent of roll angle.
                        // Once two radii sum to less than the best chord, inner pairs cannot improve it.
                        var outer = points.Select(p => (p, radius: p.magnitude)).OrderByDescending(v => v.radius).ToArray();
                        float diameter = 0;
                        var chord = Vector3.zero;
                        for (int i = 0; i < outer.Length && 2 * outer[i].radius > diameter; i++)
                            for (int j = i + 1; j < outer.Length && outer[i].radius + outer[j].radius > diameter; j++)
                            {
                                var delta = outer[i].p - outer[j].p;
                                if (delta.sqrMagnitude <= chord.sqrMagnitude) continue;
                                chord = delta;
                                diameter = chord.magnitude;
                            }
                        if (diameter <= 0) throw new BuildFailedException("Glacier Heart has no measurable crust");
                        float scale = SorcererProps.GlacierDiameter / diameter;
                        if (fallback) { cat.fallbackIceScale=scale; cat.fallbackIceChord=chord; }
                        else { cat.primaryIceScale=scale; cat.primaryIceChord=chord; }
                    }
                    finally { Object.DestroyImmediate(probe); }
                }
            }
            finally { cat.useFallbackIce=previous; }
        }

        static void PrepareBone(SorcererCatalogue cat, int option)
        {
            var skeleton=Library.GetModel("SkeletonSpecies_01");
            if (skeleton==null) throw new BuildFailedException("Missing battle skeleton");
            var prop = option==3 ? skeleton.prefab : option==2 ?
                Load<GameObject>("Assets/Synty/PolygonDarkFortress/Prefabs/Props/SM_Prop_Skull_02.prefab") :
                cat.effects.First(x=>x.key=="charnelskull.skull").prefab;
            Mesh source; Material[] slots;
            Mesh baked=null; GameObject skeletonCopy=null;
            float cutoff=float.NegativeInfinity;
            try
            {
                if(option==3)
                {
                    skeletonCopy=Object.Instantiate(prop);
                    var skin=skeletonCopy.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.bones.Any(b=>b && b.name=="head"));
                    var neck=skin.bones.First(b=>b && b.name=="neck_01");
                    baked=new Mesh(); skin.BakeMesh(baked);
                    // Express the posed mesh in model coordinates before slicing at the base of its neck.
                    var toModel=skeletonCopy.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;
                    baked.vertices=baked.vertices.Select(toModel.MultiplyPoint3x4).ToArray();
                    var normalMatrix=toModel.inverse.transpose;
                    baked.normals=baked.normals.Select(n=>normalMatrix.MultiplyVector(n).normalized).ToArray();
                    baked.RecalculateBounds();
                    cutoff=skeletonCopy.transform.InverseTransformPoint(neck.position).y;
                    source=baked; slots=skin.sharedMaterials;
                }
                else
                {
                    var shell=prop.GetComponentInChildren<MeshFilter>(true);
                    source=shell.sharedMesh; slots=shell.GetComponent<Renderer>().sharedMaterials;
                }
                // Keep the selected head?s UVs and submesh material order when orienting it.
                using var data=MeshUtility.AcquireReadOnlyMeshData(source);
                using var positions=new NativeArray<Vector3>(source.vertexCount,Allocator.Temp);
                using var normals=new NativeArray<Vector3>(source.vertexCount,Allocator.Temp);
                using var uvs=new NativeArray<Vector2>(source.vertexCount,Allocator.Temp);
                data[0].GetVertices(positions); data[0].GetNormals(normals); data[0].GetUVs(0,uvs);
                var tris=new List<int>();
                var submeshStarts = new List<int>();
                for(int s=0;s<source.subMeshCount;s++)
                {
                    submeshStarts.Add(tris.Count);
                    using var indices=new NativeArray<int>((int)source.GetIndexCount(s),Allocator.Temp);
                    data[0].GetIndices(indices,s);
                    for(int i=0;i<indices.Length;i+=3)
                        if(Mathf.Min(positions[indices[i]].y,Mathf.Min(positions[indices[i+1]].y,positions[indices[i+2]].y))>=cutoff)
                        { tris.Add(indices[i]); tris.Add(indices[i+1]); tris.Add(indices[i+2]); }
                }
                if(tris.Count==0) throw new BuildFailedException("No skull faces for option "+option);
                var verts=tris.Select(i=>positions[i]).ToArray();
                var ns=tris.Select(i=>normals[i]).ToArray();
                var uv=tris.Select(i=>uvs[i]).ToArray();
                var bounds = new Bounds(verts[0], Vector3.zero);
                foreach (var vertex in verts) bounds.Encapsulate(vertex);
                float width = bounds.size.x;
                // The detailed jaw and socket faces identify the front on all three source heads.
                // Present that side along the projectile's +Z, including after a mesh swap.
                float facing = verts.Sum(v => v.z - bounds.center.z) < 0 ? -1 : 1;
                Vector3 FaceForward(Vector3 v) => new Vector3(v.x*facing, v.y, v.z*facing);
                for (int i=0; i<verts.Length; i++)
                {
                    verts[i] = FaceForward(verts[i] - bounds.center);
                    ns[i] = FaceForward(ns[i]);
                }
                cat.eyeSeats = new Vector3[2];
                for (int i=0; i<2; i++)
                {
                    var eye = new Vector2((i==0 ? -1 : 1)*width*.22f, bounds.size.y*.04f);
                    // Intersect the actual socket at this point, so the eye cannot be buried
                    // by a different cheek depth on the selected prop.
                    float depth = -bounds.extents.z;
                    for (int j=0; j<verts.Length; j+=3)
                    {
                        Vector3 a=verts[j], u=verts[j+1]-a, v=verts[j+2]-a;
                        float det=u.x*v.y-u.y*v.x;
                        if (Mathf.Abs(det)<1e-10f) continue;
                        Vector2 d=eye-(Vector2)a;
                        float b=(d.x*v.y-d.y*v.x)/det, c=(u.x*d.y-u.y*d.x)/det;
                        if (b>=0 && c>=0 && b+c<=1) depth=Mathf.Max(depth,a.z+b*u.z+c*v.z);
                    }
                    cat.eyeSeats[i]=new Vector3(eye.x,eye.y,depth);
                }
                var mesh = new Mesh { name = "Charnel skull "+option, indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,
                    vertices=verts, normals=ns, uv=uv, subMeshCount=source.subMeshCount };
                submeshStarts.Add(tris.Count);
                for (int i=0; i<mesh.subMeshCount; i++)
                    mesh.SetTriangles(Enumerable.Range(submeshStarts[i],submeshStarts[i+1]-submeshStarts[i]).ToArray(),i);
                mesh.RecalculateBounds();
                cat.boneMesh=mesh;
                cat.boneSlots=slots;
                cat.boneFinish=slots[0];
                var mat=skeleton.normal;
                cat.socket=new Material(mat);
                cat.socket.SetTexture(MapSlot(mat),Solid(new Color32(42,32,24,255),"Skull socket"));
                cat.eye=new Material(mat);
                var teal = Solid(new Color32(40,199,165,255),"Skull eye");
                cat.eye.SetTexture(MapSlot(cat.eye),teal);
                if (cat.eye.HasProperty("_EmissionMap"))
                {
                    cat.eye.SetTexture("_EmissionMap",teal);
                    if (cat.eye.HasProperty("_EmissionColor")) cat.eye.SetColor("_EmissionColor",Color.white*.5f);
                    cat.eye.EnableKeyword("_EMISSION");
                }
            }
            finally { if(baked) Object.DestroyImmediate(baked); if(skeletonCopy) Object.DestroyImmediate(skeletonCopy); }
        }

        static Texture2D ReadTexture(Texture source)
        {
            if(!source) throw new BuildFailedException("Missing skull atlas or Blood Ray dirt texture");
            var old=RenderTexture.active;
            var target=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            try
            {
                Graphics.Blit(source,target);RenderTexture.active=target;
                var pixels=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
                pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();return pixels;
            }
            finally { RenderTexture.active=old;RenderTexture.ReleaseTemporary(target); }
        }
        // Battle skeletons now use the Sidekick shader (colour map in _ColorMap); URP Lit reads _BaseMap.
        static string MapSlot(Material m) => m.HasProperty("_ColorMap") ? "_ColorMap" : "_BaseMap";
        static Texture2D Solid(Color c, string name)
        {
            var t=new Texture2D(4,4,TextureFormat.RGBA32,false){name=name,filterMode=FilterMode.Point};
            var px=new Color[16]; for(int i=0;i<16;++i) px[i]=c; t.SetPixels(px); t.Apply(false,true); return t;
        }

    }
}
