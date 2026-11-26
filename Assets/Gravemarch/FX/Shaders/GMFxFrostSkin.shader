// Gravemarch FX: frozen-enemy overlay. Added as an EXTRA material on the enemy renderer (its own URP Lit
// material and texture stay underneath and readable). Draws a thin cold wash, an ice crust on up-facing surfaces and a
// frosted rim. It is unlit on purpose: tinting the albedo blue goes near-black under the warm battle lights.
// _Amount (0..1) is meant for a MaterialPropertyBlock: snap it to 1 over ~0.12 s on freeze, to 0 on thaw.
Shader "Gravemarch/FX/FrostSkin"
{
    Properties
    {
        _WashColor ("Cold wash over the whole body (a = opacity)", Color) = (0.3,0.65,1,0.3)
        _CrustColor ("Crust colour (a = opacity)", Color) = (0.7,0.92,1,0.9)
        _CrustShade ("Crust shade colour", Color) = (0.25,0.6,0.95,1)
        _TopAt ("Crust starts at (0 = everywhere, 1.5 = none)", Range(0,1.5)) = 0.7
        _NoiseScale ("Crust cell size", Float) = 14
        _NoiseAmt ("Crust breakup", Range(0,1)) = 0.45
        _Cells ("Faceted cells (1) or smooth (0)", Range(0,1)) = 1
        [HDR] _RimColor ("Rim colour (a = opacity)", Color) = (0.5,0.85,1,0.9)
        _RimAt ("Rim starts at", Range(0,1)) = 0.55
        _RimSoft ("Rim softness", Range(0.001,1)) = 0.05
        _Amount ("Amount", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent-150" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off ZTest LEqual Cull Back
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _WashColor, _CrustColor, _CrustShade, _RimColor; float _TopAt, _NoiseScale, _NoiseAmt, _Cells, _RimAt, _RimSoft, _Amount;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; };
            float hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float vnoise(float3 p)
            {
                float3 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 vdir = normalize(_WorldSpaceCameraPos - i.ws);
                float3 p = i.ws * _NoiseScale;
                float nz = lerp(vnoise(p), hash(floor(p)), _Cells);
                float top = n.y * 0.5 + 0.5 + (nz - 0.5) * _NoiseAmt * 2.0;
                float crust = step(_TopAt + (1.0 - _Amount) * 1.2, top);
                float shade = step(0.5, frac(nz * 3.7));
                half3 cc = lerp(_CrustShade.rgb, _CrustColor.rgb, shade * 0.6 + 0.4 * saturate(n.y));
                float rim = smoothstep(_RimAt, _RimAt + _RimSoft, 1.0 - saturate(dot(n, vdir))) * _Amount;
                float ca = crust * _CrustColor.a, ra = rim * _RimColor.a;
                half3 c = lerp(cc, _RimColor.rgb, saturate(ra - ca * 0.5));
                float wa = _WashColor.a * _Amount, top2 = max(ca, ra);
                c = lerp(_WashColor.rgb, c, saturate(top2 * 4.0));
                return half4(c, max(top2, wa));
            }
            ENDHLSL
        }
    }
}
