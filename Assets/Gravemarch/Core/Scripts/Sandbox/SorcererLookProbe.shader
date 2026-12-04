// Capture-only scene replacement. Keep depth, face culling and atlas cutouts
// while giving the background a known radiance or a visible enemy ID.
Shader "Hidden/Gravemarch/Sorcerer Look Probe"
{
    Properties
    {
        _ProbeMap ("Silhouette", 2D) = "white" {}
        _ProbeCut ("Cutout", Float) = 0
        _ProbeEnemy ("Enemy ID", Float) = 0
        _ProbeCull ("Cull", Float) = 2
        _ProbeDepthTest ("Depth test", Float) = 4
        _ProbeWriteDepth ("Write depth", Float) = 1
        _ProbeBackdrop ("Fullscreen backdrop", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull [_ProbeCull]
            ZTest [_ProbeDepthTest]
            ZWrite [_ProbeWriteDepth]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_ProbeMap); SAMPLER(sampler_ProbeMap);
            float _SorcProbeBackground;
            CBUFFER_START(UnityPerMaterial)
                float4 _ProbeMap_ST;
                float _ProbeCut, _ProbeEnemy, _ProbeBackdrop;
            CBUFFER_END
            struct V { float4 position:POSITION; float2 uv:TEXCOORD0; };
            struct F { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            F vert(V v)
            {
                F o;
                o.position = _ProbeBackdrop > .5 ? float4(v.position.xy,0,1) : TransformObjectToHClip(v.position.xyz);
                o.uv = TRANSFORM_TEX(v.uv,_ProbeMap);
                return o;
            }
            float4 frag(F i):SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_ProbeMap,sampler_ProbeMap,i.uv).a - _ProbeCut);
                float value = _SorcProbeBackground < 0 ? _ProbeEnemy : _SorcProbeBackground;
                return float4(value,value,value,1);
            }
            ENDHLSL
        }
    }
}
