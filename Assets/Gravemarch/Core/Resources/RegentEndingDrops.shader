Shader "Gravemarch/Ending/Water and dust"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct In { float4 p:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Out { float4 p:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            Out Vert(In i) { Out o; o.p=TransformObjectToHClip(i.p.xyz); o.color=i.color; o.uv=i.uv; return o; }
            half4 Frag(Out i):SV_Target
            {
                half2 d=abs(i.uv*2-1);
                half mask=1-smoothstep(0.38,1.0,d.x*0.82+d.y*d.y);
                return half4(i.color.rgb,i.color.a*mask);
            }
            ENDHLSL
        }
    }
}
