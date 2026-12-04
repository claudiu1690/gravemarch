Shader "Gravemarch/Sidekick Combat Overlay"
{
    Properties
    {
        _CombatMap ("Combat map", 2D) = "white" {}
        [HDR] _CombatColor ("Combat colour", Color) = (0,0,0,0)
        _CombatRim ("Rim weighting", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest LEqual
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_CombatMap);
            SAMPLER(sampler_CombatMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _CombatColor;
                half _CombatRim;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fog : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half3 normalWS : TEXCOORD3;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 glow = SAMPLE_TEXTURE2D(_CombatMap, sampler_CombatMap, i.uv).rgb * _CombatColor.rgb;
                half facing = saturate(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.positionWS)));
                half rim = smoothstep(0.35h, 0.9h, 1.0h - facing);
                glow *= lerp(1.0h, lerp(0.16h, 1.0h, rim), _CombatRim);
                return half4(MixFogColor(glow, half3(0,0,0), i.fog), 0);
            }
            ENDHLSL
        }
    }
}
