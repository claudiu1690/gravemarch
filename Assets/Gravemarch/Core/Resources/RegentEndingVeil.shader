Shader "Gravemarch/Ending/Cloud passage"
{
    Properties { _MainTex("White",2D)="white"{} _Cover("Passage",Range(0,1))=0 _Flight("Rain flight",Float)=0 _FlightView("Flight seconds and lens slope",Vector)=(0,.42,0,0) _Drift("Time",Float)=0 _Approach("Wind at the lens",Float)=0 _Flash("Sheet lightning",Float)=0 _Map("Map",Float)=0 _Inside("Cloud light",Float)=0 _Court("Gate",Vector)=(.5,.65,0,0) _Bolt("Ground contact and cloud origin",Vector)=(.43,.46,.30,.8) }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct In { float4 p:POSITION; float2 uv:TEXCOORD0; };
            struct Out { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            Out Vert(In v) { Out o; o.p=TransformObjectToHClip(v.p.xyz); o.uv=v.uv; return o; }
            float _Cover,_Drift,_Approach,_Flash,_Map,_Inside;
            float4 _Court,_Bolt,_FlightView;
            float _Flight;
            float Hash(float2 p) { float3 q=frac(p.xyx*.1031); q+=dot(q,q.yzx+33.33); return frac((q.x+q.y)*q.z); }
            float Noise(float2 p)
            {
                float2 c=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(Hash(c),Hash(c+float2(1,0)),f.x),lerp(Hash(c+float2(0,1)),Hash(c+1),f.x),f.y);
            }
            float Folds(float2 p)
            {
                float2x2 r=float2x2(1.76,-.83,.83,1.76);
                float n=.53*Noise(p); p=mul(r,p)+7.1; n+=.27*Noise(p); p=mul(r,p)+3.2;
                return n+.14*Noise(p)+.06*Noise(mul(r,p));
            }
            // alpha-over accumulated in premultiplied form so the glow, ink and bolt retain independent contrast.
            float4 Over(float4 under,float3 col,float a) { return under*(1-a)+float4(col,1)*a; }
            // Cubic interpolation of a 3D lattice. Return the density and its derivative towards the light.
            // This lets each sample shade its sunward surface without a second march along the light ray.
            float2 VaporNoise(float3 p,float3 lightDir)
            {
                float3 cell=floor(p), f=frac(p);
                float3 w=f*f*(3-2*f), dw=6*f*(1-f)*lightDir;
                float2 c=cell.xy+cell.z*float2(37,71);
                float4 z0=float4(Hash(c),Hash(c+float2(1,0)),Hash(c+float2(0,1)),Hash(c+1));
                c+=float2(37,71);
                float4 z1=float4(Hash(c),Hash(c+float2(1,0)),Hash(c+float2(0,1)),Hash(c+1));
                float4 xy=lerp(z0,z1,w.z);
                float2 y=lerp(xy.xz,xy.yw,w.x);
                float4 dz=z1-z0;
                float2 zy=lerp(dz.xz,dz.yw,w.x);
                return float2(lerp(y.x,y.y,w.y),
                    dw.x*lerp(xy.y-xy.x,xy.w-xy.z,w.y)+dw.y*(y.y-y.x)+dw.z*lerp(zy.x,zy.y,w.y));
            }

            // Squared distance and slope of an ellipsoidal lobe towards the key light.
            float2 Puff(float3 delta,float3 axes,float3 key)
            {
                float3 q=delta/axes;
                return float2(dot(q,q),2*dot(q,key/axes));
            }
            float2 JoinPuffs(float2 a,float2 b)
            {
                float h=saturate(.5+.5*(b.x-a.x)/.48);
                return lerp(b,a,h)-float2(.48*h*(1-h),0);
            }
            float2 CloudShoulder(float3 p,float3 key)
            {
                float2 head=Puff(p,float3(1.7,1.33,1.73),key);
                float2 upper=Puff(p-float3(.83,.75,.43),float3(1.26,1.10,1.25),key);
                float2 lower=Puff(p-float3(1.28,-.23,-.44),float3(1.16,.93,1.36),key);
                float2 lip=Puff(p-float3(.59,.36,-1.05),float3(.93,.85,1.11),key);
                return JoinPuffs(JoinPuffs(head,upper),JoinPuffs(lower,lip));
            }
            float DeckEntry(float2 uv,float cover,float shape,float depth)
            {
                if (cover>=1) return 1; // activation must be opaque for every pixel and any length of hold
                // A wide, off-centre sightline closes from the corners to the dais.
                float2 d=(uv-float2(.54,.46))*float2(1.50,1.16);
                float edge=length(d)+.37*(shape-.5)+.11*sin(d.x*4.6+d.y*3.3);
                float front=lerp(1.25,-.32,cover)+.09*depth;
                return smoothstep(front-.12,front+.12,edge);
            }

            float4 FlightCloud(float2 uv)
            {
                float seconds=_FlightView.x;
                float exit=_Map*(1-_Cover);
                float2 film=(uv-float2(.50,.48))*float2(_ScreenParams.x/_ScreenParams.y,1);
                float2 ray=film*(2*_FlightView.y);
                // Travel in three dimensions. Nearby vapour expands quickly and leaves the lens while the
                // deep banks keep their silhouette. The same flight continues on both sides of activation.
                // Keep the corner entry, then pass alternating shoulders 3.7 units apart every 0.39 s.
                // Integrating the speed ramp keeps the eye's position and speed continuous.
                float rush=max(0,seconds-.36);
                float travel=3.45*seconds+6.10*(rush-(1-exp(-5*rush))*.20);
                float3 eye=float3(.23*sin(seconds*.93),.18*cos(seconds*1.07),1.5+travel);
                float3 lightDir=float3(-.42,.80,-.43);
                float rough=Folds(uv*2.85+float2(.31*seconds,1.3));
                // The distant mist thins over a wide area behind the shoulders. The first view of
                // the board comes through their optical depth, without cutting a hole in the image.
                float flank=abs(uv.x-.53)+.16*abs(uv.y-.44)+.11*(rough-.5);
                float seal=_Map>.5 ? 1-smoothstep(0,.37+.35*flank,exit) :
                    DeckEntry(uv,_Cover,rough,1)*smoothstep(.48,.98,_Cover);
                float part=exit*exit*(3-2*exit);
                float deepLight=Noise(ray*2.1+eye.xz*.29);
                float3 deep=lerp(float3(.002,.003,.027),float3(.010,.022,.073),deepLight);
                float4 cloud=0;
                const int steps=28;
                const float stride=.36;
                [loop] for (int j=0;j<steps;j++)
                {
                    float depth=(j+.5)*stride+.34;
                    float far=saturate(depth/(steps*stride));
                    float3 pos=eye+float3(ray*depth,depth);
                    // Stagger the opposing banks along the ascent. Their crowns touch in places and
                    // leave deep irregular openings elsewhere. The viewer moves through this fixed volume.
                    float3 west=pos-float3(-2.24,-.30+.83*sin(.68*pos.z),0);
                    west.x+=part*(2.8+.14*depth);
                    west.z=frac(pos.z/7.4+.5)*7.4-3.7;
                    float3 east=pos-float3(2.47,.25+.76*cos(.83*pos.z),0);
                    east.x=part*(3.35+.19*depth)-east.x;
                    east.z=frac(pos.z/7.4)*7.4-3.7;
                    east.yz+=float2(-.27*east.x,.22*east.y);
                    float2 cloudShape=JoinPuffs(CloudShoulder(west,lightDir),
                        CloudShoulder(east,lightDir*float3(-1,1,1)));
                    // Across the far sightline a lower, broken bank catches light behind the passing shoulders.
                    float3 rear=pos-float3(.85*sin(pos.z*.49),-1.87,0);
                    rear.y+=part*(1.8+.12*depth);
                    rear.x+=part*1.45;
                    rear.z=frac(pos.z/6.42+.28)*6.42-3.21;
                    cloudShape=JoinPuffs(cloudShape,Puff(rear,float3(1.94,1.52,1.48),lightDir));
                    // The overhanging lip passes close overhead between the two larger shoulders.
                    float3 lip=pos-float3(-.50,1.49+.34*pos.x,0);
                    lip.y-=part*(1.38+.10*depth);
                    lip.x-=part*2.25;
                    lip.z=frac(pos.z/8.6-.15)*8.6-4.3;
                    cloudShape=JoinPuffs(cloudShape,Puff(lip,float3(2.48,1.10,1.66),lightDir));
                    if (cloudShape.x>2.48) continue; // well outside the maximum feather and noise displacement
                    float2 folds=VaporNoise(pos*1.64+3.67,lightDir*1.64);
                    float2 curls=VaporNoise(pos*3.12+8.24,lightDir*3.12);
                    float variation=(folds.x-.5)*.94+(curls.x-.5)*.39;
                    float shell=1.0-cloudShape.x+variation;
                    float feather=lerp(.74,.39,smoothstep(.40,4.5,depth));
                    float density=smoothstep(-feather,feather,shell);
                    float normal=cloudShape.y-.82*folds.y-.27*curls.y;
                    float facing=saturate(.41+.52*normal);
                    float rim=1-smoothstep(-.18,.86,shell);
                    float light=facing*(.26+.74*rim);
                    float bounce=smoothstep(.22,.80,folds.x+.26*pos.y);
                    float3 shade=lerp(float3(.003,.004,.043),float3(.004,.031,.070),bounce);
                    float3 scatter=lerp(shade,float3(.024,.220,.218),light);
                    scatter+=float3(.017,.079,.11)*rim*light;
                    scatter*=1-.32*far;
                    float flashSide=saturate(.66-.22*pos.x+.14*pos.y);
                    scatter+=_Inside*float3(.068,.30,.39)*(.09+.64*rim+.40*light)*flashSide*(.43+.57*far);
                    float silhouette=.60*rough+.40*folds.x;
                    // The thin edges scatter in the same light as their parent banks and linger at
                    // the flanks. Lower the density gradually as the camera clears the finite deck.
                    float mask=_Map>.5 ? 1-smoothstep(.08+.20*flank,.93+.05*silhouette,exit) :
                        DeckEntry(uv,_Cover,silhouette,far);
                    float opacity=1-exp2(-density*mask*stride*2.80);
                    cloud+=(1-cloud.a)*float4(scatter,1)*opacity;
                    if (cloud.a>.995) break;
                }
                return cloud+(1-cloud.a)*float4(deep,1)*seal;
            }
            float Strand(float h,float2 tip,float2 head,float seed)
            {
                float g=saturate(h)*12;
                float j=lerp(Hash(float2(floor(g),seed)),Hash(float2(floor(g)+1,seed)),frac(g))-.5;
                return lerp(tip.x,head.x,h)+j*.048*sin(saturate(h)*3.14159);
            }
            float2 Channel(float2 uv,float2 tip,float2 head,float seed,float width)
            {
                float h=(uv.y-tip.y)/(head.y-tip.y);
                if (uv.y<tip.y-.025 || uv.y>head.y+.025 || abs(uv.x-lerp(tip.x,head.x,saturate(h)))>.067) return 0;
                // Measure across the channel. A nearly horizontal fork must be as solid as the main trunk.
                float2 aspect=float2(_ScreenParams.x/_ScreenParams.y,1);
                float nearest=1, segment=clamp(floor(h*12),0,11);
                [unroll] for (int offset=-1;offset<=1;offset++)
                {
                    float u=clamp(segment+offset,0,11)/12, v=u+1.0/12.0;
                    float2 a=float2(Strand(u,tip,head,seed),lerp(tip.y,head.y,u));
                    float2 b=float2(Strand(v,tip,head,seed),lerp(tip.y,head.y,v));
                    float2 ab=(b-a)*aspect, ap=(uv-a)*aspect;
                    float2 delta=ap-ab*saturate(dot(ap,ab)/max(1e-8,dot(ab,ab)));
                    nearest=min(nearest,dot(delta,delta));
                }
                float d=sqrt(nearest)/width;
                float core=1-smoothstep(.00125,.0037,d);
                float halo=exp(-d*141);
                return float2(core,halo);
            }
            half4 Frag(Out i):SV_Target
            {
                float2 uv=i.uv;
                float t=_Drift;
                float4 outp=0;
                if (_Flight>.5 && _Cover>0)
                    outp=FlightCloud(uv);
                else if (_Cover>0 || _Approach>0)
                {
                    float2 p=(uv-float2(.53,.55))*float2(3.9,2.8);
                    float2 drift=float2(t*.28,-t*.19);
                    p*=1+.10*sin(.81*t);
                    float far=Folds(p*.82+drift*.61);
                    float mid=Folds(p*1.53+drift*1.86+float2(far,-far)*2.1);
                    float near=Folds(p*2.26-drift*2.7+float2(mid,far)*2.45);
                    float rolls=smoothstep(.23,.78,mid+.28*(far-.5));
                    float curls=smoothstep(.31,.71,near);
                    float breakup=.64*(mid-.5)+.36*(far-.5)+.18*(near-.5);
                    // Open a ragged aperture near the standard, across the board's straight north edge.
                    float2 d=(uv-float2(.51,.45))*float2(1.15,.95);
                    float openField=.87-.80*length(d+float2(far-.5,near-.5)*.32)+breakup;
                    float closeField=.24+.34*(1-uv.x)+.18*(1-uv.y)+breakup;
                    float threshold=clamp(lerp(closeField,openField,_Map),.15,.85);
                    float mask=smoothstep(threshold-.145,threshold+.145,_Cover);
                    float lead=smoothstep(1.16-.99*_Approach,1.54-.99*_Approach,uv.x+.27*uv.y+breakup);
                    mask=max(mask,_Approach*lead*(.09+.27*rolls));
                    float3 vapor=lerp(float3(.003,.004,.034),float3(.003,.128,.087),rolls);
                    vapor=lerp(vapor,float3(.005,.011,.055),curls*.72);
                    vapor+=float3(.001,.045,.021)*rolls*(1-curls)*far;
                    float litEdge=saturate((mid-near)*2.5+.25)*(.45+.55*rolls);
                    vapor+=_Inside*litEdge*float3(.045,.24,.29);
                    outp=Over(outp,vapor,mask);
                }
                if (_Flash>0 && _Map>.5)
                {
                    float2 tip=_Bolt.xy, head=_Bolt.zw;
                    float2 bolt=Channel(uv,tip,head,9,1);
                    float2 forkA=float2(Strand(.60,tip,head,9),lerp(tip.y,head.y,.60));
                    float2 forkB=float2(Strand(.76,tip,head,9),lerp(tip.y,head.y,.76));
                    bolt=max(bolt,.85*Channel(uv,lerp(tip,head,.24)+float2(.072,0),forkA,3,.56));
                    bolt=max(bolt,.76*Channel(uv,lerp(tip,head,.45)-float2(.065,0),forkB,11,.45));
                    // The hot channel stays legible as the room light falls off within each return stroke.
                    float stroke=sqrt(sqrt(saturate(_Flash)));
                    outp=Over(outp,float3(.17,.48,1),saturate(bolt.y*stroke*.88));
                    outp=Over(outp,float3(.85,.96,1),saturate(bolt.x*stroke*1.55));
                }
                if (_Court.z>.001)
                {
                    float2 d=(uv-_Court.xy)*float2(_ScreenParams.x/_ScreenParams.y,1)/max(.0075,_Court.w);
                    float aura=exp(-dot(d,d)*.51);
                    float2 arch=d*float2(1.70,.95);
                    float core=exp(-dot(arch,arch)*2.85);
                    outp=Over(outp,lerp(float3(.66,.27,.05),float3(.047,.66,.15),_Flight),aura*_Court.z*.59);
                    outp=Over(outp,lerp(float3(.95,.63,.31),float3(.23,.91,.39),_Flight),core*_Court.z*.87);
                }
                return half4(outp.rgb/max(.0001,outp.a),outp.a);
            }
            ENDHLSL
        }
    }
}
