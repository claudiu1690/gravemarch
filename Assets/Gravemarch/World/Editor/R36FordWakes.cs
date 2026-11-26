using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static R35FieldKit;

public static partial class R35FieldFord
{
    // One unlit draw. The wake envelope stays attached to the obstacle while the
    // owned foam texture travels through it. Position supplies the phase in metres.
    const string WakeShader = @"Shader ""Gravemarch/R36 Ford wake""
{
    Properties { _Crests (""Moving foam crests"",2D) = ""black"" {} _Tint (""Foam"",Color) = (1,1,1,0.29) }
    SubShader
    {
        Tags { ""RenderPipeline""=""UniversalPipeline"" ""Queue""=""Transparent"" ""RenderType""=""Transparent"" }
        Pass
        {
            Tags { ""LightMode""=""SRPDefaultUnlit"" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include ""Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl""
            TEXTURE2D(_Crests); SAMPLER(sampler_Crests);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct Input { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Vary { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 worldXZ : TEXCOORD1; half fog : TEXCOORD2; };
            Vary Vert(Input i)
            {
                Vary o;
                float3 world = TransformObjectToWorld(i.pos);
                o.pos = TransformWorldToHClip(world);
                o.worldXZ = world.xz;
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(Vary i) : SV_Target
            {
                float2 uv = (i.worldXZ - float2(1.3 * _Time.y,0)) * float2(0.54,1.25);
                half crest = SAMPLE_TEXTURE2D(_Crests,sampler_Crests,uv).r;
                half edge = 1 - smoothstep(0.12,0.5,abs(i.uv.y - 0.5));
                half ends = smoothstep(0,0.08,i.uv.x) * (1 - smoothstep(0.26,1,i.uv.x));
                return half4(MixFog(_Tint.rgb,i.fog),_Tint.a * ends * edge * (0.20 + 0.80 * crest));
            }
            ENDHLSL
        }
    }
}";
    // A fitted, tilted mesh's outer bounds can lie well beyond its submerged face.
    // Intersect its triangle edges with the sheet and attach foam at the downstream lip.
    static bool DownstreamContact(GameObject obstacle,out Vector3 contact)
    {
        Vector3 tip = new Vector3(float.NegativeInfinity,WaterLevel,0);
        if (obstacle)
            foreach (var filter in obstacle.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (!mesh || !filter.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled) continue;
                var bounds = renderer.bounds;
                if (bounds.min.y > WaterLevel || bounds.max.y < WaterLevel) continue;
                var points = mesh.vertices;
                var matrix = filter.transform.localToWorldMatrix;
                for (int i = 0; i < points.Length; ++i) points[i] = matrix.MultiplyPoint3x4(points[i]);
                var triangles = mesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                    for (int j = 0; j < 3; ++j)
                    {
                        var a = points[triangles[i+j]];
                        var b = points[triangles[i+(j+1)%3]];
                        if ((a.y > WaterLevel) == (b.y > WaterLevel)) continue;
                        var crossing = Vector3.Lerp(a,b,(WaterLevel-a.y)/(b.y-a.y));
                        if (crossing.x > tip.x) tip = crossing;
                    }
            }
        contact = tip - Vector3.right * 0.07f;
        return !float.IsNegativeInfinity(tip.x);
    }

    static int WakeMesh(R35FieldKit f,RoadLine road,List<Vector3> piers,List<Vector3> others)
    {
        string path = FordAssets + "Wake.shader";
        if (!File.Exists(path) || File.ReadAllText(path) != WakeShader)
        {
            File.WriteAllText(path,WakeShader);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        }
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException("Wake shader import failed: " + path);
        var mat = new Material(shader) { renderQueue = 2990 };
        mat.SetTexture("_Crests",CurrentMask(f));
        var foam = WorldKit.Hex("C9D6D2");
        foam.a = 0.29f;
        mat.SetColor("_Tint",foam);
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var indices = new List<int>();
        void Quad(Vector3 p,float spread,float length)
        {
            p.y = WaterLevel + 0.01f;
            var forward = At(1,spread).normalized;
            var halfWidth = Vector3.Cross(forward,Vector3.up) * 0.13f;
            var end = p + forward * length;
            // Include the full width and the spacing between samples in the clearance margin.
            for (int i = 0; i <= 4; ++i)
            {
                var q = Vector3.Lerp(p,end,i / 4f);
                if (road.Distance(q.x,q.z) < 6.05f || BedHeight(road,q.x,q.z) >= WaterLevel)
                    return;
            }
            int n = v.Count;
            v.Add(p - halfWidth); v.Add(p + halfWidth);
            v.Add(end - halfWidth * 0.6f); v.Add(end + halfWidth * 0.6f);
            uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.right); uv.Add(Vector2.one);
            indices.AddRange(new[]{n,n+1,n+2,n+2,n+1,n+3});
        }
        foreach (var pier in piers)
        {
            Quad(pier + At(0,0.35f),0.24f,2.15f);
            Quad(pier - At(0,0.35f),-0.24f,2.15f);
        }
        foreach (var p in others) Quad(p,0,1.65f);
        var mesh = new Mesh();
        mesh.SetVertices(v); mesh.SetUVs(0,uv); mesh.SetTriangles(indices,0);
        mesh.RecalculateBounds();
        f.MeshObject("Foam trailing into the current",f.ground,f.Asset("ObstacleWakes",mesh),f.Asset("WakeFoam",mat,".mat"));
        return v.Count / 4;
    }
}
