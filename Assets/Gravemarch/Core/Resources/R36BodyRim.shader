// Round 36 (Core A, lighting options render only, -bodylight): option B's edge glow as an extra additive pass on a body
// renderer: rim = pow(1 - saturate(dot(N, V)), _Power) * _Strength, in the side's colour. Test players only; nothing ships.
Shader "Gravemarch/R36BodyRim"
{
    Properties { _RimColor("Rim colour", Color) = (1, 0.886, 0.69, 1) _Power("Power", Float) = 3 _Strength("Strength", Float) = 0.9 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Rim"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _RimColor;
                half _Power;
                half _Strength;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half rim = pow(1.0h - saturate(dot(normalize(i.normalWS), v)), _Power) * _Strength;
                return half4(_RimColor.rgb * rim, 1);
            }
            ENDHLSL
        }
    }
}
