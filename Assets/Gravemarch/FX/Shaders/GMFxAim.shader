// Gravemarch FX: an archer's aim line (round 18). Drawn by a LineRenderer (alignment View, texture mode Stretch), so
// UV.x runs 0 at the bow to 1 at the target and UV.y crosses the line. The vertex colour's ALPHA is data: the draw,
// 0 = the archer starts to draw, 1 = release (GMFxDrive.Aim writes it every frame). RGB of the vertex colour is unused.
// Look: a thin bright core with a soft glow, inside a dark edge so it reads on pale paving and on black grass alike.
// While the draw runs, the taut part creeps from the bow to the target; in the last 15% the whole line brightens and
// narrows (the release cue). Behind bodies it is still drawn, at _Hidden opacity (reads the camera depth texture), so a
// line through a crowd stays readable without looking like it is painted on top of everything.
Shader "Gravemarch/FX/Aim"
{
    Properties
    {
        [HDR] _ColorCore ("Core colour", Color) = (1,0.95,0.85,1)
        [HDR] _ColorGlow ("Glow colour", Color) = (0.6,0.8,0.5,1)
        _Core ("Core width (fraction of the line width)", Range(0.02,1)) = 0.22
        _DarkAlpha ("Dark edge opacity", Range(0,1)) = 0.45
        _Slack ("Brightness of the slack part", Range(0,1)) = 0.35
        _Flash ("Brightness at release", Float) = 1.8
        _Hidden ("Opacity behind bodies", Range(0,1)) = 0.4
        _Alpha ("Alpha", Range(0,1)) = 1
        _Dashes ("Dashes along the slack part", Float) = 14
        _Glow ("Glow strength", Range(0,1)) = 0.3
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _ColorCore, _ColorGlow;
            float _Core, _DarkAlpha, _Slack, _Flash, _Hidden, _Alpha, _Dashes, _Glow;
            CBUFFER_END
            struct A { float4 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float eye : TEXCOORD1; };
            V vert(A i)
            {
                V o; float3 ws = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(ws); o.col = i.col; o.uv = i.uv;
                o.eye = -TransformWorldToView(ws).z;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float draw = saturate(i.col.a);
                float u = i.uv.x, d = abs(i.uv.y - 0.5) * 2.0;
                float ends = smoothstep(0.0, 0.035, u) * (1.0 - smoothstep(0.88, 1.0, u));   // soft at the bow, tapers into the target
                float front = smoothstep(0.0, 0.85, draw);                                    // the taut part creeps toward the target
                float taut = 1.0 - smoothstep(front - 0.08, front + 0.02, u);
                float rel = smoothstep(0.8, 1.0, draw);                                       // release cue: brighter and tighter
                float cw = _Core * lerp(1.0, 0.7, rel);
                float core = 1.0 - smoothstep(cw * 0.45, cw, d);
                float glow = exp(-d * d * 10.0);
                float dark = (1.0 - smoothstep(0.5, 1.0, d)) * _DarkAlpha;
                // the slack part ahead of the tension is broken into dashes; the taut part is a solid thread
                float fu = frac(u * _Dashes);
                float dash = smoothstep(0.0, 0.06, fu) * (1.0 - smoothstep(0.52, 0.58, fu));
                float solid = max(taut, dash);
                float lit = lerp(_Slack, 1.0, taut) * (1.0 + rel * (_Flash - 1.0));
                half3 c = (_ColorCore.rgb * core * lit + _ColorGlow.rgb * glow * _Glow * lit) * solid;
                float a = max(dark * lerp(0.55, 1.0, taut) * lerp(0.6, 1.0, solid), core * lerp(0.5, 1.0, taut) * solid);
                float2 suv = GetNormalizedScreenSpaceUV(i.pos);
                float scene = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float vis = i.eye <= scene + 0.05 ? 1.0 : _Hidden;
                float k = ends * smoothstep(0.0, 0.08, draw) * vis * _Alpha;
                return half4(c * k, a * k);
            }
            ENDHLSL
        }
    }
}
