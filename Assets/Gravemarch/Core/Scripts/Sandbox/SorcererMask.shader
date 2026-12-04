Shader "Gravemarch/Sandbox/Sorcerer Mask"
{
    Properties
    {
        _MainTex ("Owned mask", 2D) = "white" {}
        _RayCoreTex ("Blood Ray core mask", 2D) = "black" {}
        _Body ("Body (linear)", Vector) = (1,1,1,1)
        _Edge ("Stroke (linear)", Vector) = (1,1,1,1)
        _Alpha ("Opacity", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZTest LEqual
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_RayCoreTex); SAMPLER(sampler_RayCoreTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Body, _Edge;
                float _Alpha;
            CBUFFER_END
            struct Vertex { float4 position:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Fragment { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half alpha:COLOR; float eyeDepth:TEXCOORD1; };
            Fragment vert(Vertex v)
            {
                Fragment o;
                o.pos = TransformObjectToHClip(v.position.xyz);
                o.uv = v.uv;
                o.eyeDepth = -TransformWorldToView(TransformObjectToWorld(v.position.xyz)).z;
                o.alpha = v.color.a;
                return o;
            }
            half4 frag(Fragment i):SV_Target
            {
                // U repeats along the ten-metre line. V clamps to transparent borders.
                float time = _Time.y, u = i.uv.x;
                float pulse = .97 + .03*sin(14*u - 7*time);
                float v = (i.uv.y - .5)/pulse;
                half4 wash = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(2.3*u-.64*time, .5+v));
                half4 vein = SAMPLE_TEXTURE2D(_RayCoreTex, sampler_RayCoreTex,
                    float2(3.1*u-1.12*time, .5+v*(1.16/.35)));
                // Let opaque bodies keep their contour even where the view-facing
                // ribbon crosses just in front of their surface.
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)),_ZBufferParams);
                half separation = smoothstep(.10,1.10,sceneDepth-i.eyeDepth);
                // Keep both shoulders continuous inside 0.90 m of the 1.16 m
                // ribbon. The outer fringe still falls away before the hard edge.
                half shoulder = (1-smoothstep(.35,.47,abs(v))) * lerp(.38,.52,wash.r);
                half body = max(wash.a * .54,shoulder);
                half3 bodyRGB = lerp(_Body.rgb,_Body.rrr,half3(0,.045,.009)) * lerp(.72,1.08,wash.r);
                // The battle grade deepens shadows and shifts wine toward violet.
                half3 coreRGB = lerp(_Edge.rgb, _Edge.rrr, half3(0,.125,.045)) * lerp(.86,1.24,vein.r);
                half3 rgb = lerp(bodyRGB * body, coreRGB, vein.a);
                half ends = smoothstep(0,.01,min(u,1-u));
                return half4(rgb, lerp(body,1,vein.a)) * (ends*separation*_Alpha*i.alpha);
            }
            ENDHLSL
        }
    }
}
