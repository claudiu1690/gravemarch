Shader "Gravemarch/Sandbox/Hanging Tree Veins"
{
    Properties
    {
        _Range ("Height minimum and inverse span", Vector) = (0,1,0,0)
        _Glow ("Vein strength", Range(0,1)) = 0.65
        _Tip ("Vein colour", Color) = (.60,.49,.94,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Offset -1,-1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Range, _Tip;
                float _Glow;
            CBUFFER_END
            struct V { float4 position:POSITION; };
            struct F { float4 position:SV_POSITION; float3 local:TEXCOORD0; };
            F vert(V v)
            {
                F o;
                o.position=TransformObjectToHClip(v.position.xyz);
                o.local=v.position.xyz;
                return o;
            }
            half4 frag(F i):SV_Target
            {
                float3 p=i.local*_Range.y;
                float ridge=sin(95*(p.x+.67*p.z)+3*sin(13*p.y+9*p.z)+1.4*sin(27*p.x+7*p.y));
                float veins=smoothstep(.78,.97,ridge)*smoothstep(.48,.97,(i.local.y-_Range.x)*_Range.y);
                return half4(_Tip.rgb, veins*_Glow);
            }
            ENDHLSL
        }
    }
}
