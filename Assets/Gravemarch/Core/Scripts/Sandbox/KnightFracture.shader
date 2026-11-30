Shader "Hidden/Gravemarch/KnightFracture"
{
    Properties
    {
        _MainTex ("Fracture mask", 2D) = "white" {}
        _Fissure ("Fissure", Color) = (0.19, 0.16, 0.13, 1)
        _Edge ("Edge", Color) = (0.85, 0.73, 0.53, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Front ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_TexelSize, _Fissure, _Edge;
            CBUFFER_END

            struct Input { float4 position : POSITION; float4 color : COLOR; float4 uvCentre : TEXCOORD0; float centreZ : TEXCOORD1; };
            struct Varyings { float4 position : SV_POSITION; float3 centre : TEXCOORD0; float3 size : TEXCOORD1; half opacity : TEXCOORD2; };

            Varyings Vert(Input i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.position.xyz);
                o.position = TransformWorldToHClip(ws);
                o.centre = float3(i.uvCentre.zw, i.centreZ);
                o.size = 2.0 * abs(ws - o.centre);
                o.opacity = i.color.a;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.position);
                float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, depth);
                #endif
                float3 world = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 rel = world - i.centre;
                float3 normal = normalize(cross(ddx(world), ddy(world)));
                clip(abs(normal.y) - .50);
                clip(min(i.size.y * .5, .24 + .045 * length(rel.xz)) - abs(rel.y));
                float2 maskUv = rel.xz / max(i.size.xz, .01) + .5;
                clip(min(maskUv, 1.0 - maskUv));
                // The source is black on transparent. Its alpha contains the fissures.
                half fissure = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, maskUv, 1).a;
                float2 d = _MainTex_TexelSize.xy * 2.2;
                half rim = max(max(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, maskUv + float2(d.x, 0), 1).a,
                                   SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, maskUv - float2(d.x, 0), 1).a),
                               max(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, maskUv + float2(0, d.y), 1).a,
                                   SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, maskUv - float2(0, d.y), 1).a));
                rim = saturate(rim - fissure) * .88;
                half opacity = saturate(fissure + rim) * i.opacity;
                return half4((_Fissure.rgb * fissure + _Edge.rgb * rim) * i.opacity, opacity);
            }
            ENDHLSL
        }
    }
}
