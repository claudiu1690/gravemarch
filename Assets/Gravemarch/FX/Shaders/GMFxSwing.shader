// Gravemarch FX: a weapon swing drawn as a band of a flat ring (round 20, weapon types).
// Mesh: an annulus (r 0.3 to 1.0) in the effect's local XZ plane; UV.x = angle (0.5 = +Z, increasing toward +X), UV.y = r.
// The effect's scale is the reach, so the outer rim is the true reach of the blow, and _ArcDeg (set per swing through a
// property block by GMFxSwing) is the true arc: what is drawn is what hits.
// Particle colour is DATA: R = the sweep's head (0 = start of the arc, 1 = end), B = its tail (what has faded behind it),
// G = brightness, A = opacity. _Dir = +1 sweeps toward +X, -1 toward -X.
// Colours: _ColorCore = the crisp leading rim, _ColorMid = the band's body, _ColorEdge = the dark after-smear (premultiplied
// blend, so a dark smear darkens). Rarity changes these colours, never the shape.
Shader "Gravemarch/FX/Swing"
{
    Properties
    {
        _NoiseTex ("Ragged noise", 2D) = "gray" {}
        [HDR] _ColorEdge ("Smear (dark)", Color) = (0.05,0.05,0.06,1)
        [HDR] _ColorMid ("Body", Color) = (0.6,0.65,0.7,1)
        [HDR] _ColorCore ("Leading rim", Color) = (1,1,1,1)
        _Alpha ("Alpha", Range(0,1)) = 1
        _Opaque ("Opaque (0 add, 1 blend)", Range(0,1)) = 0.6
        _ArcDeg ("Arc (degrees)", Float) = 130
        _Dir ("Sweep direction", Float) = 1
        _Inner ("Inner edge of the band (0.3..1)", Range(0.3,1)) = 0.82
        _RimW ("Rim width", Range(0.005,0.3)) = 0.04
        _Ragged ("Ragged inner edge", Range(0,1)) = 0
        _NoiseScale ("Noise scale", Float) = 1
        _Smear ("Dark after-smear", Range(0,1)) = 0
        _Body ("Body strength", Range(0,3)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _NoiseTex_ST; float4 _ColorEdge, _ColorMid, _ColorCore;
            float _Alpha, _Opaque, _ArcDeg, _Dir, _Inner, _RimW, _Ragged, _NoiseScale, _Smear, _Body;
            CBUFFER_END
            struct A { float4 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.col = i.col; o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float arc = max(_ArcDeg, 1.0);
                float ang = (i.uv.x - 0.5) * 360.0;
                float s = (ang * _Dir + arc * 0.5) / arc;                 // 0 at the start of the arc, 1 at its end
                clip(s); clip(1.0 - s);
                float ends = arc >= 359.0 ? 1.0 : smoothstep(0.0, 0.025, s) * (1.0 - smoothstep(0.975, 1.0, s));
                float p = i.col.r, q = i.col.b;
                float span = smoothstep(q, q + 0.12, s) * (1.0 - smoothstep(p - 0.012, p + 0.012, s));
                float fromHead = saturate((p - s) / max(p - q, 0.08));     // 0 at the head, 1 at the tail
                float r = i.uv.y;
                float n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, float2(s * arc / 50.0, r * 1.3) * _NoiseScale).r;
                float inner = _Inner + _Ragged * (n - 0.35) * (1.0 - _Inner) * (0.5 + fromHead);
                float body = smoothstep(inner, inner + 0.06, r) * (1.0 - smoothstep(0.985, 1.0, r));
                float rim = smoothstep(1.0 - _RimW - 0.012, 1.0 - _RimW, r) * (1.0 - smoothstep(0.985, 1.0, r));
                float depth = saturate((r - inner) / max(1.0 - inner, 1e-3));
                float bodyA = saturate(body * lerp(0.2, 0.8, depth) * lerp(1.0, 0.2, fromHead) * _Body);
                float rimA = rim * lerp(1.0, 0.3, fromHead);
                float smearA = _Smear * body * fromHead * 0.85;
                half3 c = _ColorCore.rgb * rimA + _ColorMid.rgb * bodyA * (1.0 - rim) + _ColorEdge.rgb * smearA * (1.0 - rim);
                float a = saturate(max(rimA, max(bodyA, smearA)));
                float k = span * ends * i.col.a * _Alpha;
                return half4(c * k * i.col.g, a * k * _Opaque);
            }
            ENDHLSL
        }
    }
}
