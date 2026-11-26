// Gravemarch FX: flat-shaded solid for hewn crystal, bone and obsidian meshes (mesh particles).
// Faces are shaded per triangle (screen-space derivatives) into three flat tones by a camera-relative key light,
// plus a rim. Particle colour is DATA: G = brightness, A = dissolve (1 = whole, 0 = gone); R and B unused.
Shader "Gravemarch/FX/Facet"
{
    Properties
    {
        [HDR] _ColorLight ("Light tone", Color) = (0.75,0.95,1,1)
        [HDR] _ColorMid ("Mid tone", Color) = (0.25,0.7,1,1)
        [HDR] _ColorDark ("Dark tone", Color) = (0.05,0.25,0.6,1)
        [HDR] _RimColor ("Rim colour", Color) = (0.6,0.9,1,1)
        _RimPower ("Rim power", Range(0.5,8)) = 3
        _NoiseScale ("Dissolve cell size", Float) = 9
        [HDR] _BurnColor ("Dissolve edge colour", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-100" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _ColorLight, _ColorMid, _ColorDark, _RimColor, _BurnColor; float _RimPower, _NoiseScale;
            CBUFFER_END
            struct A { float4 pos : POSITION; float4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; float4 col : COLOR; float3 ws : TEXCOORD0; };
            float hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.col = i.col; return o; }
            half4 frag(V i) : SV_Target
            {
                float cell = hash(floor(i.ws * _NoiseScale));
                float d = i.col.a - cell * 0.98 - 0.01;
                clip(d);
                float3 n = normalize(cross(ddx(i.ws), ddy(i.ws)));
                float3 vdir = normalize(_WorldSpaceCameraPos - i.ws);
                if (dot(n, vdir) < 0) n = -n;
                float3 camR = UNITY_MATRIX_V[0].xyz, camU = UNITY_MATRIX_V[1].xyz;
                float3 L = normalize(camU * 0.75 - camR * 0.45 + vdir * 0.5);
                float ndl = dot(n, L);
                half3 c = ndl > 0.78 ? _ColorLight.rgb : ndl > 0.3 ? _ColorMid.rgb : _ColorDark.rgb;
                float rim = pow(saturate(1.0 - dot(n, vdir)), _RimPower);
                c += _RimColor.rgb * rim;
                c *= i.col.g;
                c = lerp(c, _BurnColor.rgb, step(d, 0.06) * step(i.col.a, 0.97));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
