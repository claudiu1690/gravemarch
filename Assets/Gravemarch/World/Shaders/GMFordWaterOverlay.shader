Shader "Gravemarch/World/Ford Water Overlay"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+25" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float separation = depth + TransformWorldToView(input.positionWS).z;
                float2 world = input.positionWS.xz;
                float2 flow = world - float2(_Time.y * 1.3, 0);
                float bend = sin(flow.x * 0.21 + flow.y * 0.73);
                float tips = smoothstep(0.82, 0.99, sin(flow.x * 4.1 + flow.y * 1.8 + bend));
                float breaks = smoothstep(0.15, 0.8, sin(flow.x * 0.65 - flow.y * 1.37 + bend));
                float distanceFade = 1 - smoothstep(22, 105, distance(_WorldSpaceCameraPos, input.positionWS));
                float waves = tips * breaks * distanceFade * 0.13;
                float shore = smoothstep(0.01, 0.07, separation) * (1 - smoothstep(0.09, 0.36, separation));
                shore *= 0.08 + 0.1 * (0.5 + 0.5 * sin(flow.x * 0.9 + world.y * 1.7 + bend));
                return half4(0.71, 0.83, 0.81, saturate(waves + shore) * distanceFade);
            }
            ENDHLSL
        }
    }
}
