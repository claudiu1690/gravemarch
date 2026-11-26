Shader "Gravemarch/Ending/Bone dust"
{
    Properties { _BaseMap("Body",2D)="white"{} _BaseColor("Colour",Color)=(1,1,1,1) _Dissolve("Dissolve",Range(0,1))=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor;
            float _Dissolve;
            CBUFFER_END
            struct In { float4 p:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct Out { float4 p:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
            Out Vert(In v) { Out o; o.world=TransformObjectToWorld(v.p.xyz); o.p=TransformWorldToHClip(o.world); o.n=TransformObjectToWorldNormal(v.normal); o.uv=TRANSFORM_TEX(v.uv,_BaseMap); return o; }
            half4 Frag(Out i):SV_Target
            {
                float3 cell=floor(i.world*21.0);
                float3 seed=frac(cell*float3(0.1031,0.1030,0.0973)); seed+=dot(seed,seed.yxz+33.33);
                float grain=frac((seed.x+seed.y)*seed.z);
                clip(grain-_Dissolve);
                Light sun=GetMainLight();
                float3 light=SampleSH(normalize(i.n))+sun.color*saturate(dot(normalize(i.n),sun.direction));
                half4 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor;
                c.rgb*=max(light,float3(0.14,0.17,0.19));
                float ash=smoothstep(.02,.55,_Dissolve);
                c.rgb=lerp(c.rgb,float3(.040,.034,.052)*(.70+.60*grain),ash*.90);   // round 36 Core A: dark ash for the blackened king, in linear colour (about #3A3640 on screen; was pale bone .80,.78,.60)
                // round 36 Core A: violet embers at the dissolving edge (was a green-to-bone band .14 wide). Late in the dissolve
                // that band covered nearly every remaining grain and the whole body read as a pale ghost; now the band is
                // narrow and only about four grains in ten light up, so the body stays dark ash with sparse violet sparks.
                float edge=(1-smoothstep(0,.05,grain-_Dissolve))*step(frac(grain*13.7),.4);
                c.rgb=lerp(c.rgb,lerp(float3(.36,.24,.86),float3(.58,.46,1.0),grain),edge);
                return c;
            }
            ENDHLSL
        }
    }
}
