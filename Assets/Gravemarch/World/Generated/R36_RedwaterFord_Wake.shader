Shader "Gravemarch/R36 Ford wake"
{
    Properties { _Crests ("Moving foam crests",2D) = "black" {} _Tint ("Foam",Color) = (1,1,1,0.29) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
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
}