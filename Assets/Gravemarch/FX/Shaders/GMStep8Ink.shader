Shader "Gravemarch/FX/Step8 Ink"
{
    Properties
    {
        _MainTex ("Owned mask", 2D) = "white" {}
        [HDR] _Ink ("Ink", Color) = (.22,.02,.04,1)
        [HDR] _Dark ("Backing", Color) = (.02,.005,.008,1)
        _Beam ("Dark beam core", Range(0,1)) = 0
        _Across ("Width in mesh space", Vector) = (1,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _Ink, _Dark, _Across;
            float _Beam;
            CBUFFER_END
            struct Attributes { float4 pos:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 pos:SV_POSITION; half alpha:COLOR; float2 uv:TEXCOORD0; float across:TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(v.pos.xyz);
                o.uv=TRANSFORM_TEX(v.uv,_MainTex);
                o.across=dot(v.pos.xyz,_Across.xyz)+_Across.w;
                o.alpha=v.color.a;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                half4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                half mask=max(tex.r,max(tex.g,tex.b));
                half edge=smoothstep(.3,.46,abs(i.across));
                return half4(lerp(_Dark.rgb,_Ink.rgb,lerp(mask,edge,_Beam)), mask*tex.a*i.alpha);
            }
            ENDHLSL
        }
    }
}
