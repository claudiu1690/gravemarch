Shader "Gravemarch/Sandbox/Staff"
{
    Properties
    {
        _MainTex ("Staff atlas", 2D) = "white" {}
        _Gem ("Head stone", Color) = (.12,.44,.38,1)
        _Edge ("Stone edge", Color) = (.12,.44,.38,1)
        _GemMask ("Atlas gem pass", Float) = 0
        _GemOnly ("Stone material", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+1" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Offset -1,-1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Gem, _Edge;
            float _GemOnly, _GemMask;
            CBUFFER_END
            struct Vertex { float4 position:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct Fragment { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float2 uv:TEXCOORD2; };
            Fragment vert(Vertex v)
            {
                Fragment o;
                o.world=TransformObjectToWorld(v.position.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal); o.uv=v.uv;
                return o;
            }
            half4 frag(Fragment i):SV_Target
            {
                half3 col=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                half3 n=normalize(i.normal);
                half rim=pow(1-saturate(dot(n,normalize(GetCameraPositionWS()-i.world))),4);
                bool stone=col.r>1.8*col.g && col.r>1.4*col.b && col.r>.09;
                if(_GemOnly<.5 && (!stone || _GemMask<.5)) discard;
                return half4(lerp(_Gem.rgb,_Edge.rgb,rim)*(.76+.24*saturate(n.y)),1);
            }
            ENDHLSL
        }
    }
}
