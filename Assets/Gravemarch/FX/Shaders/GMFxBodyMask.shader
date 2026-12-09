// Gravemarch FX (2026-12-05 owner review): writes stencil bit 8 where the hero and the enemies are visible. Drawn by the
// "GM Body Mask" Render Objects feature on PC_Renderer (layers Hero 8 and Enemies 9, opaque queue, after the opaques) as an
// override material, so the bodies keep their own Synty materials and shaders untouched. Gravemarch/FX/Ground tests the bit
// and never paints its projected rings and zones onto a body, standing or fallen. No colour, no depth write.
Shader "Gravemarch/FX/BodyMask"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "BodyMask"
            ColorMask 0 ZWrite Off ZTest LEqual Cull Off
            Stencil { Ref 8 WriteMask 8 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 pos : POSITION; };
            float4 vert(A i) : SV_POSITION { return TransformObjectToHClip(i.pos.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
