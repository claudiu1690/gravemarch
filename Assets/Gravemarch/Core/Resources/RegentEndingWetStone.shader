Shader "Gravemarch/Ending/Rain on stone"
{
    Properties { _Rain("Water",Range(0,1))=0 _Flash("Sky reflection",Range(0,1))=0 }
    SubShader
    {
        Tags { "Queue"="Transparent-35" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Offset -1,-1 Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct In { float4 p:POSITION; float2 uv:TEXCOORD0; };
            struct Out { float4 p:SV_POSITION; float2 world:TEXCOORD0; float2 uv:TEXCOORD1; };
            float _Rain,_Flash;
            Out Vert(In v) { Out o; float3 w=TransformObjectToWorld(v.p.xyz); o.p=TransformWorldToHClip(w); o.world=w.xz; o.uv=v.uv; return o; }
            float Hash(float2 p) { float3 q=frac(p.xyx*.1031); q+=dot(q,q.yzx+33.33); return frac((q.x+q.y)*q.z); }
            float Glint(float2 p,float t)
            {
                float2 cell=floor(p);
                float localTime=t+Hash(cell)*2.13;
                float cycle=floor(localTime/1.65);
                float age=localTime-cycle*1.65;
                float2 seed=cell+cycle*float2(9,17);
                float2 d=frac(p)-lerp(.16,.84,float2(Hash(seed+4),Hash(seed-13)));
                float r=length(d);
                float ring=1-smoothstep(.008,.024,abs(r-(.014+age*.23)));
                float litArc=saturate(.15+.85*abs(dot(d/max(r,.001),float2(.86,.5))));
                return step(.45,Hash(seed))*smoothstep(0,.027,age)*(1-smoothstep(.065,.28,age))*ring*litArc;
            }
            half4 Frag(Out i):SV_Target
            {
                float t=_Time.y; float2 p=i.world;
                float glint=Glint(p*1.26,t);
                float grain=.50+.27*sin(p.x*3.6+p.y*1.7+sin(p.y*2.1))+.21*sin(p.x*6.1-p.y*2.4+t*.31);
                float sheen=smoothstep(.40,.86,grain)*(.58+.42*sin(p.y*.65+p.x*.94));
                float4 edge=saturate(float4(i.uv,1-i.uv)*27);
                float border=min(min(edge.x,edge.y),min(edge.z,edge.w));
                float3 color=lerp(float3(.008,.027,.058),float3(.057,.156,.215),sheen);
                color+=float3(.10,.22,.25)*glint;
                float a=saturate(_Rain)*border*(.06+.12*sheen+.12*glint+_Flash*.04*sheen);
                return half4(color,a);
            }
            ENDHLSL
        }
    }
}
