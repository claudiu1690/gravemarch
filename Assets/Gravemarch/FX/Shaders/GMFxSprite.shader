// Gravemarch FX: banded sprite. One greyscale mask (texture red x alpha) is mapped to three colour bands
// (edge, mid, core) and eroded by the particle colour. Particle colour is DATA, not tint:
//   R = erosion (1 = whole shape, 0 = eaten away)   G = brightness   B = radial wipe (1 = full circle)   A = opacity
// _Opaque: 0 = additive, 1 = alpha blended (dark cores need 1).
Shader "Gravemarch/FX/Sprite"
{
    Properties
    {
        _MainTex ("Mask", 2D) = "white" {}
        _NoiseTex ("Erosion noise", 2D) = "gray" {}
        _NoiseScale ("Noise scale", Float) = 1
        _NoiseAmt ("Noise amount", Range(0,1)) = 0
        [HDR] _ColorEdge ("Edge colour", Color) = (0.1,0.2,0.6,1)
        [HDR] _ColorMid ("Mid colour", Color) = (0.3,0.7,1,1)
        [HDR] _ColorCore ("Core colour", Color) = (0.8,0.95,1,1)
        _Cut ("Cut", Range(0,1)) = 0.05
        _Soft ("Edge softness", Range(0.001,1)) = 0.05
        _MidAt ("Mid band at", Range(0,1)) = 0.15
        _CoreAt ("Core band at", Range(0,1)) = 0.5
        _BandSoft ("Band softness", Range(0.001,1)) = 0.03
        _Opaque ("Opaque (0 add, 1 blend)", Range(0,1)) = 0
        _Alpha ("Alpha", Range(0,1)) = 1
        _Wipe ("Radial wipe", Float) = 0
        _Offset ("Depth offset", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Off
            Offset [_Offset], [_Offset]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; float4 _ColorEdge, _ColorMid, _ColorCore;
            float _NoiseScale, _NoiseAmt, _Cut, _Soft, _MidAt, _CoreAt, _BandSoft, _Opaque, _Alpha, _Wipe, _Offset;
            CBUFFER_END
            struct A { float4 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float2 uv0 : TEXCOORD1; };
            V vert(A i)
            {
                V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.col = i.col;
                o.uv = i.uv * _MainTex_ST.xy + _MainTex_ST.zw; o.uv0 = i.uv; return o;
            }
            half4 frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float v = t.r * t.a;
                float n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.uv0 * _NoiseScale).r;
                v *= lerp(1.0, n * 1.7, _NoiseAmt);
                float thr = _Cut + (1.0 - i.col.r) * (1.0 - _Cut);
                float x = v - thr;
                float a = smoothstep(0.0, _Soft, x);
                if (_Wipe > 0.5)
                {
                    float2 d = i.uv0 - 0.5;
                    float ang = atan2(d.x, d.y) / 6.2831853 + 0.5;
                    a *= smoothstep(0.0, 0.02, i.col.b * 1.02 - ang);
                }
                half3 c = lerp(_ColorEdge.rgb, _ColorMid.rgb, smoothstep(_MidAt, _MidAt + _BandSoft, x));
                c = lerp(c, _ColorCore.rgb, smoothstep(_CoreAt, _CoreAt + _BandSoft, x));
                a *= i.col.a * _Alpha;
                c *= i.col.g;
                return half4(c * a, a * _Opaque);
            }
            ENDHLSL
        }
    }
}
