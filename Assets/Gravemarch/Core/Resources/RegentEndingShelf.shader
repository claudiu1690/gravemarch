Shader "Gravemarch/Ending/Northern shelf"
{
    Properties
    {
        _Layer("Layer",Float)=0
        _Edge("World Z of front",Float)=18
        _Keep("Keep X, protected Z, north rim, shelter",Vector)=(0,17,20,1)
        _Land("Strike XZ and pulse",Vector)=(0,0,0,0)
        _Glow("Internal light",Float)=0
        _Wind("Presentation seconds",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+60" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct In { float4 p:POSITION; };
            struct Out { float4 p:SV_POSITION; float2 ground:TEXCOORD0; float2 viewSlope:TEXCOORD1; };
            float _Layer,_Edge,_Glow,_Wind;
            float4 _Keep,_Land;
            Out Vert(In v)
            {
                Out o; float3 world=TransformObjectToWorld(v.p.xyz);
                o.p=TransformWorldToHClip(world); o.ground=world.xz;
                float3 eye=GetWorldSpaceViewDir(world);
                o.viewSlope=eye.xz/max(.5,eye.y); return o;
            }
            float Hash(float2 p) { float3 q=frac(p.xyx*.1031); q+=dot(q,q.yzx+33.33); return frac((q.x+q.y)*q.z); }
            float Noise(float2 p)
            {
                float2 c=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(Hash(c),Hash(c+float2(1,0)),f.x),lerp(Hash(c+float2(0,1)),Hash(c+1),f.x),f.y);
            }
            // Smooth compact lobes share a density field. Their summed gradients give the rolling
            // shoulders a common light direction, including where several heads join into one bank.
            float3 Billows(float2 p,float2 spacing,float layer)
            {
                float2 nearest=floor(p/spacing+.5);
                float3 volume=0;
                [unroll] for (int j=-1;j<=1;j++)
                {
                    [unroll] for (int k=-1;k<=1;k++)
                    {
                        float2 id=nearest+float2(k,j), seed=id+layer*21.3;
                        float2 center=(id+(float2(Hash(seed),Hash(seed+4.7))-.5)*.82)*spacing;
                        float2 radii=spacing*lerp(.66,1.03,float2(Hash(seed-3.1),Hash(seed+8.2)));
                        float amplitude=lerp(1.5,3.6,Hash(seed+7.1));
                        float2 d=(p-center)/radii;
                        float cap=saturate(1-dot(d,d));
                        volume+=amplitude*float3(4*cap*d/radii,cap*cap);
                    }
                }
                return volume;
            }
            float Mist(float2 p)
            {
                float2x2 turn=float2x2(1.64,-1.08,1.08,1.64);
                float n=.57*Noise(p); p=mul(turn,p)+4.8;
                n+=.28*Noise(p); return n+.15*Noise(mul(turn,p)-7.1);
            }
            half4 Frag(Out i):SV_Target
            {
                float2 xy=i.ground;
                float layer=max(_Layer,0), t=_Wind;
                float2 drift=float2(t*(.24+.19*layer),-t*(.055+.04*layer));
                float2 q=xy+drift+layer*18.4;
                float low=Noise(q*.14);
                float detail=Noise(q*.47+low*.73);
                float contour=.72*sin(q.x*.43+layer)+.94*sin(q.x*.22+layer*2.4)+1.8*(low-.5);
                float2 fromGate=xy-float2(_Keep.x+.32*sin(t*.45),_Keep.y-1.8);
                float pocket=_Keep.w*(1-smoothstep(.33,1.60,length(fromGate*float2(.26,.24))+.21*(low-.5)));
                float edge=_Edge+contour+pocket*2.8;
                if (_Layer<0)
                {
                    float shade=.31*smoothstep(-.75,1.6,xy.y-edge);
                    if (_Land.z<=0) return half4(.003,.006,.018,shade);
                    // This is the ground plane beneath the cloud lip. The still-visible territory ink catches the strike.
                    float2 d=(xy-_Land.xy)*float2(.86,1.12);
                    float d2=dot(d,d);
                    float pool=_Land.z*(.34*exp(-.65*d2)+.54*exp(-5*d2));
                    float alpha=shade*(1-pool)+pool;
                    float3 rgb=float3(.003,.006,.018)*shade*(1-pool)+float3(.33,.65,1)*pool;
                    return half4(rgb/max(alpha,.0001),alpha);
                }
                if (layer<.5) edge=_Keep.z-3.18+.26*contour;
                float h=xy.y-edge;
                clip(h+1.20);
                float2 spacing=lerp(float2(9.2,7.4),float2(5.7,4.8),layer*.5);
                float2 fineP=q*.33+float2(.34*low,-.52*low);
                float m=Mist(fineP);
                q+=float2(low-.5,m-.5)*float2(5.4,4.1)+i.viewSlope*(.5+1.9*low);
                float3 cap=Billows(q,spacing,layer);
                float crown=saturate(cap.z*.40);
                float lip=h+1.28*(crown-.50)+1.42*(m-.5);
                float density=smoothstep(-.72,.95,lip);
                // Smaller pockets break up the bent surfaces. Most light is lost on the lower side.
                float2 fineSlope=float2(m-Mist(fineP+float2(.22,0)),m-Mist(fineP+float2(0,.22)));
                float3 normal=normalize(float3(cap.x+2.0*fineSlope.x,.80,cap.y+2.0*fineSlope.y));
                float side=dot(normal,normalize(float3(-.74,.24,-.62)));
                float face=smoothstep(-.26,.78,side+.32*(m-.5));
                float baseShade=smoothstep(-.65,1.5,lip);
                float ridge=smoothstep(.31,.81,side+.27*(m-.5))*smoothstep(.19,.67,crown);
                float leading=exp(-abs(lip-.85)*1.05)*(.22+.78*face);
                float3 ink=lerp(float3(.004,.006,.028),float3(.008,.024,.047),baseShade*(.15+.85*face));
                ink+=float3(.001,.018,.017)*face+float3(.003,.034,.035)*ridge;
                ink+=float3(.002,.055,.052)*leading*(.32+.68*m);
                float spark=exp(-abs(xy.x-(-7+4*sin(.63*t)))*.12);
                ink+=float3(.075,.27,.41)*_Glow*spark*(.12+.72*ridge+.48*leading);
                float alpha=density*(layer<.5 ? 1 : layer<1.5 ? .96 : .64+.25*crown);
                if (layer>=.5) alpha*=1-.93*pocket;
                return half4(ink,alpha);
            }
            ENDHLSL
        }
    }
}
