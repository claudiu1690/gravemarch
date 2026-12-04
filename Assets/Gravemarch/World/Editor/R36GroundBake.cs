using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static partial class R36Ground
    {
        static float Ramp(float lo,float hi,float v)
        {
            float t=Mathf.Clamp01((v-lo)/(hi-lo));
            return t*t*(3-2*t);
        }

        // Maps between route stops remain in world metres. Only these broad masks use a
        // one-metre grid. Every albedo and tangent-normal sample below uses the full bake.
        sealed class Deposits
        {
            readonly int width,height;
            readonly float left,bottom;
            // Abbey pass 4 uses y for its pass 2 turf phase, independent of the road.
            // Town pass 4 uses xy for raised-brazier soot and fly ash. Larger fires use town.
            readonly Vector4[] field; // ordinarily char, leeward ash, doorway tread, large-scale variation
            readonly Vector4[] roadFrame; // signed cross-road distance, chainage, unit tangent x/z
            readonly Vector4[] town; // char, ash, loose grit, actual fire contact

            public Deposits(Site site)
            {
                left=site.bounds.min.x; bottom=site.bounds.min.z;
                width=Mathf.CeilToInt(site.bounds.size.x)+1; height=Mathf.CeilToInt(site.bounds.size.z)+1;
                field=new Vector4[width*height];
                if (site.pass3 && !site.abbey) town=new Vector4[field.Length];
                if (site.pass2 && site.abbey)
                {
                    roadFrame=new Vector4[field.Length];
                    var spine=new Vector2[height];
                    var chain=new float[height];
                    for (int j=0;j<height;j++)
                    {
                        spine[j]=new Vector2(site.road.CentreX(bottom+j),bottom+j);
                        if (j>0) chain[j]=chain[j-1]+Vector2.Distance(spine[j-1],spine[j]);
                    }
                    for (int j=0;j<height;j++)
                    for (int i=0;i<width;i++)
                    {
                        var p=new Vector2(left+i,bottom+j);
                        float best=float.PositiveInfinity;
                        // Only the road and the verge sample masonry. The widest route
                        // pocket is 17 m, so a further segment cannot be its nearest course.
                        for (int k=Math.Max(0,j-21);k<Math.Min(height-1,j+22);k++)
                        {
                            var dir=spine[k+1]-spine[k];
                            float length=chain[k+1]-chain[k];
                            var tangent=dir/length;
                            float along=Mathf.Clamp(Vector2.Dot(p-spine[k],tangent),0,length);
                            var delta=p-(spine[k]+tangent*along);
                            if (delta.sqrMagnitude>=best) continue;
                            best=delta.sqrMagnitude;
                            roadFrame[j*width+i]=new Vector4(delta.x*tangent.y-delta.y*tangent.x,
                                chain[k]+along,tangent.x,tangent.y);
                        }
                    }
                }
                for (int j=0;j<height;j++)
                for (int i=0;i<width;i++)
                {
                    float x=left+i,z=bottom+j;
                    float noise=.65f*Mathf.PerlinNoise(13+x*.079f,71+z*.068f)+.35f*Mathf.PerlinNoise(51+x*.21f,33+z*.19f);
                    if (site.pass2 && site.abbey)
                        noise=.60f*Mathf.PerlinNoise(9+x/14.5f,41+z/12f)+.40f*Mathf.PerlinNoise(27+x/7f,68+z/8f);
                    float turfPhase=noise;
                    if (site.pass3 && site.abbey)
                    {
                        float bend=3.2f*(Mathf.PerlinNoise(12+x*.22f,8+z*.19f)-.5f);
                        float ribbons=Mathf.PerlinNoise(54+(.78f*x+.62f*z)/8.5f,23+(.78f*z-.62f*x+bend)/4.6f);
                        noise=Mathf.Lerp(noise,.38f*noise+.62f*ribbons,Ramp(.30f,.56f,noise));
                    }
                    Vector4 v=new Vector4(0,0,0,noise);
                    if (town!=null)
                    {
                        town[j*width+i]=TownDeposits(site,x,z,noise,out var brazier);
                        v.x=brazier.x; v.y=brazier.y;
                        field[j*width+i]=v;
                        continue;
                    }
                    foreach (var fire in site.fires)
                    {
                        float dx=x-fire.x,dz=z-fire.y,r=fire.z;
                        float dist=Mathf.Sqrt(dx*dx+dz*dz)/r;
                        v.x=Mathf.Max(v.x,1-Ramp(.16f,1.12f,dist+(noise-.5f)*.32f));
                        float down=(dx*.88f+dz*.47f)/r,cross=(-dx*.47f+dz*.88f)/r;
                        float plume=Mathf.Sqrt(Mathf.Pow((down-1.10f)/2.1f,2)+cross*cross/.62f);
                        v.y=Mathf.Max(v.y,1-Ramp(.12f,1.14f,plume+(noise-.5f)*.45f));
                    }
                    foreach (var door in site.doors)
                    {
                        float dx=x-door.x,dz=z-door.y;
                        v.z=Mathf.Max(v.z,1-Ramp(1,4.2f,Mathf.Sqrt(dx*dx+dz*dz)));
                    }
                    foreach (var pile in site.rubble)
                    {
                        float dx=x-pile.x,dz=z-pile.y;
                        if (Mathf.Abs(dx)>9 || Mathf.Abs(dz)>7) continue;
                        float down=(.88f*dx+.47f*dz-2.7f)/4.2f,side=(-.47f*dx+.88f*dz)/1.6f;
                        v.y=Mathf.Max(v.y,1-Ramp(.15f,1.15f,Mathf.Sqrt(down*down+side*side)+(noise-.5f)*.4f));
                    }
                    if (site.abbey && site.pass4) v.y=turfPhase;
                    field[j*width+i]=v;
                }
            }

            static Vector4 TownDeposits(Site site,float x,float z,float noise,out Vector2 brazier)
            {
                brazier=Vector2.zero;
                float charred=0,ash=0,grit=0,contact=0;
                // The same prevailing wind carries the ash east-southeast at each source.
                // Offset the outline with ground noise, leaving the fire/source fixed.
                float ragged=(noise-.5f)*.50f+.22f*(Mathf.PerlinNoise(33+x*.62f,57+z*.62f)-.5f);
                void Stamp(Vector2 anchor,float radius,bool burning)
                {
                    float dx=x-anchor.x,dz=z-anchor.y;
                    if (Mathf.Abs(dx)>11 || Mathf.Abs(dz)>10) return;
                    float wind=.86f*dx-.51f*dz,cross=.51f*dx+.86f*dz;
                    float a=wind/radius,b=cross/(.80f*radius);
                    float reach=1-Ramp(.44f,1.04f,Mathf.Sqrt(a*a+b*b)+ragged);
                    charred=Mathf.Max(charred,reach*(burning ? 1f : .91f));
                    if (burning) contact=Mathf.Max(contact,reach);
                    float tail=burning ? 2.7f : 3.8f;
                    a=(wind-radius*.56f-tail*.53f)/tail;
                    b=(cross-.23f*Mathf.Sin(1.1f*wind))/(burning ? 1.35f : 1.8f);
                    ash=Mathf.Max(ash,(burning ? .74f : 1f)*(1-Ramp(.35f,1.12f,Mathf.Sqrt(a*a+b*b)+ragged)));
                    grit=Mathf.Max(grit,1-Ramp(1,6.5f,Mathf.Sqrt(dx*dx+dz*dz)));
                }
                foreach (var f in site.fires)
                {
                    if (!site.pass4 || f.z>3)
                    {
                        Stamp(new Vector2(f.x,f.y),f.z>3 ? 3.85f : 2.75f,true);
                        continue;
                    }
                    float dx=x-f.x,dz=z-f.y;
                    if (Mathf.Abs(dx)>7 || Mathf.Abs(dz)>7) continue;
                    grit=Mathf.Max(grit,1-Ramp(1,6.5f,Mathf.Sqrt(dx*dx+dz*dz)));
                    float wind=.86f*dx-.51f*dz,cross=.51f*dx+.86f*dz;
                    float skew=Mathf.Sin(f.x*.47f+f.y*.39f);
                    float bend=.30f*Mathf.Sin(wind*1.35f+skew)+skew*.20f*wind;
                    // Two joined lobes of fallen soot. The fire is up in the bowl.
                    float body=Blot((wind-.58f)/2.10f,(cross-bend)/1.15f,ragged);
                    float tail=Blot((wind-2.03f)/1.48f,(cross-bend-.49f*skew)/.71f,ragged);
                    brazier.x=Mathf.Max(brazier.x,Mathf.Max(body,.83f*tail));
                    float flyAsh=Blot((wind-2.68f)/1.65f,(cross+.64f*skew-.24f*bend)/.81f,ragged);
                    brazier.y=Mathf.Max(brazier.y,flyAsh);
                }
                foreach (var p in site.rubble) Stamp(p,2.5f,false);
                foreach (var p in site.ruinEdges)
                {
                    float dx=x-p.x,dz=z-p.y;
                    if (Mathf.Abs(dx)>7 || Mathf.Abs(dz)>7) continue;
                    grit=Mathf.Max(grit,1-Ramp(.8f,6.4f,Mathf.Sqrt(dx*dx+dz*dz)));
                }
                return new Vector4(charred,ash,grit,contact);
            }

            static float Blot(float along,float across,float ragged) =>
                1-Ramp(.12f,1.12f,Mathf.Sqrt(along*along+across*across)+ragged);

            public Vector4 At(float x,float z,bool courses=false)
                => Sample(courses ? roadFrame : field,x,z);

            public Vector4 TownAt(float x,float z) => Sample(town,x,z);

            Vector4 Sample(Vector4[] map,float x,float z)
            {
                float u=Mathf.Clamp(x-left,0,width-1.001f),v=Mathf.Clamp(z-bottom,0,height-1.001f);
                int i=(int)v*width+(int)u;
                return Vector4.LerpUnclamped(Vector4.LerpUnclamped(map[i],map[i+1],u-(int)u),
                    Vector4.LerpUnclamped(map[i+width],map[i+width+1],u-(int)u),v-(int)v);
            }
        }

        sealed class Painter
        {
            readonly Site site;
            readonly Tile stone,earth,turf,underlay,burnedSoil,pebbles;
            readonly SettFaces setts;
            readonly BladeBed blades;
            readonly Deposits deposits;
            readonly float turfMidtoneLift;
            public Painter(Site site)
            {
                this.site=site;
                deposits=new Deposits(site);
                string brick=site.abbey ? "Brick_Medium" : "Brick_Small";
                stone=new Tile(Masonry+brick+"_Texture_01.png",Masonry+brick+"_Normals_01.png");
                if (site.pass3) setts=new SettFaces(stone);
                earth=new Tile(Terrain+"Mud_Debris_Texture_01.png",Terrain+"Mud_Debris_Normals_01.png");
                if (site.abbey)
                {
                    turf=new Tile(Generic+"Generic_Grass.png",Generic+"Generic_Grass_Normals.png");
                    underlay=new Tile(Terrain+"Grass_Swamp_Texture_01.png",Terrain+"Ground_Normals_Swamp_01.png");
                    blades=new BladeBed();
                    if (site.pass4) turfMidtoneLift=MatchPass2TurfValue();
                }
                else underlay=new Tile(Masonry+"Chipped_Stone_01.png",Masonry+"Chipped_Stone_Normals_01.png");
                if (site.pass3 && !site.abbey)
                {
                    burnedSoil=new Tile(Terrain+"Mud_Texture_01.png",Terrain+"Mud_Normals_01.png");
                    pebbles=new Tile(Terrain+"Mud_Rocks_Texture_01.png",Terrain+"Pebbles_Swamp_Normals.png");
                }
            }

            static Vector3 Pass2Turf(float blend) => Vector3.Lerp(new Vector3(23,52,36),new Vector3(79,96,48),blend);

            static Vector3 DryTurf(Vector3 basis,float grassBroad,float broken)
            {
                var dry=Vector3.Lerp(new Vector3(62,82,46),new Vector3(70,89,51),Ramp(.50f,.84f,broken));
                return Vector3.Lerp(basis,dry,Ramp(.46f,.90f,grassBroad));
            }

            float MatchPass2TurfValue()
            {
                // Return any value lost at the brightest patches to the green midtones.
                // Sample open turf only. The blade multiplier and phase match pass 2.
                double deficit=0,midtones=0;
                for (float z=site.bounds.min.z+1;z<site.bounds.max.z;z+=2)
                for (float x=site.bounds.min.x+1;x<site.bounds.max.x;x+=2)
                {
                    var d=deposits.At(x,z);
                    if (site.road.Edge(x,z)<3 || d.x>.05f || d.z>.05f) continue;
                    float t=Ramp(.28f,.72f,d.y);
                    var basis=Pass2Turf(t);
                    var dry=DryTurf(basis,t,Ramp(.28f,.72f,d.w));
                    var weights=new Vector3(.2126f,.7152f,.0722f);
                    deficit+=Vector3.Dot(basis-dry,weights);
                    midtones+=Vector3.Dot(dry,weights)*4*t*(1-t);
                }
                return midtones>0 ? Mathf.Max(0,(float)(deficit/midtones)) : 0;
            }

            public void Paint(float x,float z,float across,float course,
                out Color32 albedo,out Color32 normal,out Color32 coalMap)
            {
                var d=deposits.At(x,z);
                float broad=Ramp(.28f,.72f,d.w);
                var mud=earth.Sample(x/3.7f+.37f,z/3.7f+.59f);
                // Rotate both the sampling axes and normals. Slow changes of phase hide
                // repeated chipped corners while keeping complete courses of laid stone.
                float u=(.992f*x+.126f*z+.78f*d.w)/course,v=(-.126f*x+.992f*z+.54f*broad)/course;
                var roadAxis=Vector2.up;
                if (site.pass2)
                {
                    u=x/course; v=z/course;
                    if (site.abbey)
                    {
                        var frame=deposits.At(x,z,true);
                        across=frame.x;
                        u=across/course; v=frame.y/course;
                        roadAxis=new Vector2(frame.z,frame.w);
                    }
                }
                float authoredEdge=site.road.Edge(x,z);
                float shoulderWear=Ramp(-4.7f,-.55f,authoredEdge);
                if (site.pass3 && site.abbey)
                {
                    float shift=Mathf.Lerp(.018f,.11f,shoulderWear)/course;
                    u+=shift*Mathf.Sin(v*5.6f+2.2f*broad);
                    v+=shift*.8f*Mathf.Sin(u*4.1f+v*2.8f);
                }
                var brick=stone.Sample(u,v);
                Vector2 bn=new Vector2(.992f*brick.y-.126f*brick.z,.126f*brick.y+.992f*brick.z);
                if (site.pass2)
                    bn=site.abbey ? new Vector2(roadAxis.y*brick.y+roadAxis.x*brick.z,-roadAxis.x*brick.y+roadAxis.y*brick.z)
                                  : new Vector2(brick.y,brick.z);
                float edge=authoredEdge+(d.w-.5f)*2.8f+.21f*mud.x;
                float laid=1-Ramp(-1.65f,.62f,edge+Mathf.Clamp(-brick.x,-1,1)*.30f);
                if (site.pass2 && site.abbey)
                {
                    // The face of a surviving sett extends into the verge. Its low joint
                    // stays filled with loam. Clusters disappear gradually into the turf.
                    float verge=edge+.65f*mud.x;
                    float piece=Ramp(-.6f,.33f,brick.x)*(1-Ramp(-.25f,1.9f,verge));
                    laid=Mathf.Max(1-Ramp(-1.65f,-.30f,verge),piece);
                }
                float reach=Ramp(site.stops[0].y-5,site.stops[0].y+1,z)*(1-Ramp(site.stops[8].y-4,site.stops[8].y+2,z));
                float rut=(1-Ramp(.09f,.43f,Mathf.Abs(Mathf.Abs(across+.22f*(broad-.5f))-1.06f)))*reach*laid;
                float detail=Mathf.Lerp(.12f,.20f,Ramp(1.8f,5.8f,Mathf.Abs(across)));
                Vector3 colour; Vector2 slope;
                float heat=0;
                float intact=1;
                float stonePick=site.pass3 ? setts.Pick(u,v) : .5f;
                if (site.abbey)
                {
                    float grassPhase=site.pass4 ? d.y : d.w;
                    float grassBroad=site.pass4 ? Ramp(.28f,.72f,grassPhase) : broad;
                    var grass=turf.Sample(x/2.8f+.45f*grassPhase,z/2.8f);
                    var bed=underlay.Sample((.8f*x+.6f*z)/6.4f,(-.6f*x+.8f*z)/6.4f);
                    float bladesValue=blades.Sample(x/5.3f+.40f*grassPhase,z/5.3f+.21f*grassBroad);
                    var green=site.pass2
                        ? Pass2Turf(grassBroad)
                        : Vector3.Lerp(new Vector3(26,59,37),new Vector3(63,84,42),grassBroad);
                    if (site.pass4)
                    {
                        // Only the bright tail uses the smaller, wind-broken patch pattern.
                        // Apply the blade, grass and bed contrast below, even on dry turf.
                        green=DryTurf(green,grassBroad,broad)*(1+turfMidtoneLift*4*grassBroad*(1-grassBroad));
                    }
                    else if (site.pass3)
                        green=Vector3.Lerp(new Vector3(23,52,36),new Vector3(56,72,49),grassBroad);
                    green*=1+.105f*grass.x+.063f*bed.x+bladesValue;
                    var dirt=Vector3.Lerp(new Vector3(64,46,30),new Vector3(89,69,40),broad)*(1+.14f*mud.x);
                    float shoulder=1-Ramp(.2f,2.8f,edge+.35f*grass.x);
                    // Damp loam on the low landing shoulders, where the road meets the bank.
                    float low=1-Ramp(.04f,1.5f,site.Height(x,z));
                    float damp=low*shoulder*(1-laid)*(.30f+.70f*(1-broad));
                    dirt*=1-.22f*damp;
                    float bare=Mathf.Max(shoulder,Mathf.Max(d.z*.92f,d.x*.88f));
                    var paving=Vector3.Lerp(new Vector3(82,68,52),new Vector3(104,86,60),broad);
                    bool missingSett=false;
                    if (site.pass2)
                    {
                        paving=Vector3.Lerp(new Vector3(79,56,36),new Vector3(116,86,49),broad);
                        float face=Ramp(-1.4f,-.15f,brick.x);
                        if (site.pass3)
                        {
                            float rounded=setts.ShoulderFace(u,v);
                            float joint=Ramp(-1.4f+stonePick*.48f,-.22f+stonePick*.55f,brick.x);
                            face=Mathf.Lerp(joint,rounded,shoulderWear*.83f);
                            float missing=Mathf.Lerp(.003f,.048f,shoulderWear);
                            if (stonePick<missing)
                            {
                                missingSett=true;
                                bn=new Vector2(mud.y,mud.z)*.46f;
                            }
                            else if (stonePick<missing+.045f)
                            {
                                paving*=.83f; bn*=.62f;
                            }
                            paving=Vector3.Lerp(dirt*.59f,paving,1-shoulderWear*(1-rounded)*.68f);
                        }
                        paving*=Mathf.Lerp(.64f,1,face)+.16f*face*rut;
                    }
                    paving*=1+brick.x*detail+.033f*bed.x;
                    paving=Vector3.Lerp(paving,dirt,.28f*rut+.18f*d.z);
                    if (missingSett) paving=dirt*.73f;
                    colour=Vector3.Lerp(Vector3.Lerp(green,dirt,bare),paving,laid)*(1-.19f*d.x);
                    Vector2 turfSlope=new Vector2(grass.y*.62f+(.8f*bed.y-.6f*bed.z)*.25f,
                        grass.z*.62f+(.6f*bed.y+.8f*bed.z)*.25f);
                    slope=Vector2.Lerp(Vector2.Lerp(turfSlope,new Vector2(mud.y,mud.z)*.68f,bare),bn*.84f,laid);
                }
                else if (site.pass3)
                {
                    var grit=underlay.Sample(x/2.6f,z/2.6f+.22f*d.w);
                    var streak=earth.Sample((.51f*x+.86f*z)/2.1f,(.86f*x-.51f*z)/6.8f);
                    PaintBurnedTown(x,z,across,broad,edge,brick,mud,grit,streak,bn,stonePick,new Vector2(d.x,d.y),
                        rut,reach,out colour,out slope,out heat,out intact);
                }
                else
                {
                    // Grit in the street shoulders, directional ash in the lee of a fire.
                    var grit=underlay.Sample(x/2.6f,z/2.6f+.22f*d.w);
                    var streak=earth.Sample((-.47f*x+.88f*z)/2.1f,(.88f*x+.47f*z)/6.8f);
                    var coal=Vector3.Lerp(new Vector3(24,38,46),new Vector3(61,47,28),broad);
                    coal*=1+.14f*grit.x+.11f*mud.x;
                    float ash=d.y*Mathf.Clamp01(.49f+.22f*streak.x+.14f*grit.x)*(1-.65f*d.x);
                    // Only the broken seams inside a source footprint carry banked coals.
                    // The mask is identically zero beyond that footprint.
                    float fracture=1-Ramp(-2.15f,-.95f,Mathf.Lerp(streak.x+.30f*grit.x,brick.x,laid));
                    heat=d.x*d.x*fracture*Ramp(-.92f,.68f,grit.x);
                    slope=Vector2.Lerp(new Vector2(mud.y+grit.y,mud.z+grit.z)*.46f,bn*.90f,laid)*(1-.42f*ash);
                    if (site.pass2)
                    {
                        float face=Ramp(-1.75f,-.18f,brick.x);
                        float traffic=reach*(1-Ramp(1.2f,4.6f,Mathf.Abs(across)));
                        var slate=Vector3.Lerp(new Vector3(29,43,57),new Vector3(83,61,38),Ramp(.32f,.67f,d.w));
                        var joints=new Vector3(22,22,27)*(1+.06f*grit.x);
                        var street=Vector3.Lerp(joints,slate,Mathf.Lerp(.22f,1,face))*(1+.055f*brick.x+.04f*grit.x);
                        street+=new Vector3(15,13,9)*traffic*face+new Vector3(9,7,3)*rut*face;
                        colour=Vector3.Lerp(coal,street,laid);
                        float charCore=Ramp(.15f,.83f,d.x+.045f*grit.x);
                        colour=Vector3.Lerp(colour,new Vector3(83,53,27),d.x*(1-charCore)*.86f);
                        colour=Vector3.Lerp(colour,new Vector3(17,14,11)*(1+.13f*grit.x),charCore*.96f);
                        float drift=d.y*Ramp(-1.8f,.80f,streak.x*.65f+grit.x*.25f+.55f)*(1-charCore);
                        var warmAsh=Vector3.Lerp(new Vector3(101,78,51),new Vector3(148,119,79),broad);
                        colour=Vector3.Lerp(colour,warmAsh,drift*.84f);
                        colour=Vector3.Lerp(colour,new Vector3(163,95,32),heat*.68f);
                    }
                    else
                    {
                        var paving=Vector3.Lerp(new Vector3(53,43,30),new Vector3(86,65,39),broad);
                        paving*=1+brick.x*(detail+.026f)+.055f*grit.x;
                        colour=Vector3.Lerp(coal,paving,laid)*(1-.13f*rut-.08f*d.z);
                        var soot=new Vector3(37,30,21)*(1+.14f*grit.x+.08f*brick.x);
                        colour=Vector3.Lerp(colour,soot,d.x*.75f);
                        var deposit=Vector3.Lerp(new Vector3(48,63,69),new Vector3(100,82,58),broad);
                        colour=Vector3.Lerp(colour,deposit,ash*.75f);
                        colour=Vector3.Lerp(colour,new Vector3(171,108,38),heat*.80f);
                    }
                }
                if (!site.abbey) colour += new Vector3(12, 12, 10); // Ash and soot retain detail between house fires.
                albedo=new Color32(Byte(colour.x),Byte(colour.y),Byte(colour.z),255);
                float nz=Mathf.Sqrt(Mathf.Max(.001f,1-slope.sqrMagnitude));
                normal=new Color32(Byte(127.5f+127.5f*slope.x),Byte(127.5f+127.5f*slope.y),Byte(nz*127.5f+127.5f),255);
                byte e=Byte(255*heat);
                float coverage=site.pass3 && !site.abbey ? intact : laid*(1-.74f*d.x)*(1-.65f*d.y);
                coalMap=new Color32(e,e,e,site.pass2 ? Byte(255*coverage) : (byte)255);
            }
            void PaintBurnedTown(float x,float z,float across,float broad,float edge,Vector3 brick,
                Vector3 mud,Vector3 grit,Vector3 streak,Vector2 brickSlope,float stonePick,Vector2 brazier,float rut,float reach,
                out Vector3 colour,out Vector2 slope,out float heat,out float intact)
            {
                var marks=deposits.TownAt(x,z);
                var soil=burnedSoil.Sample((.8f*x+.6f*z)/5.4f,(-.6f*x+.8f*z)/5.4f);
                var gravel=pebbles.Sample(x/3.25f+.31f,z/3.25f+.77f);
                var earthSlope=new Vector2(.8f*soil.y-.6f*soil.z,.6f*soil.y+.8f*soil.z);
                float rubble=marks.z;
                float dirtGrain=.46f*soil.x+.31f*mud.x+.23f*gravel.x;
                var earthColour=Vector3.Lerp(new Vector3(45,32,25),new Vector3(77,54,33),broad);
                earthColour*=Mathf.Max(.34f,1+.34f*dirtGrain+.09f*soil.x);
                float chips=rubble*Ramp(.10f,1.35f,gravel.x+.24f*grit.x);
                earthColour=Vector3.Lerp(earthColour,new Vector3(97,73,47)*(1+.12f*grit.x),chips*.74f);
                var earthRelief=earthSlope*.76f+new Vector2(mud.y,mud.z)*.35f+
                    new Vector2(gravel.y,gravel.z)*Mathf.Lerp(.29f,.82f,rubble);

                // Surviving setts continue into the dirt. Soil and aggregate show
                // through their joints first and cover entire stones further out.
                float verge=edge+.68f*soil.x+.42f*gravel.x+.52f*(stonePick-.5f);
                float face=Ramp(-1.65f,-.15f,brick.x);
                float laid=Mathf.Max(1-Ramp(-2.1f,-.38f,verge),
                    face*(1-Ramp(-.95f,1.6f,verge)));
                // Keep face values close. The stone mix survives the key light without
                // turning alternate courses into a bright/dark checkerboard.
                var slate=Vector3.Lerp(new Vector3(48,44,40),new Vector3(61,54,46),broad);
                var umber=site.pass4 ? Vector3.Lerp(new Vector3(56,42,32),new Vector3(69,51,39),broad)
                                     : Vector3.Lerp(new Vector3(64,40,24),new Vector3(83,55,32),broad);
                float warmShare=.51f+(broad-.5f)*.10f;
                float warm=1-Ramp(warmShare-.035f,warmShare+.035f,stonePick);
                float centre=site.pass4 ? 1-Ramp(4,5.6f,Mathf.Abs(across)) : 0;
                var stoneColour=Vector3.Lerp(slate,umber,Mathf.Lerp(warm,.5f,.76f*centre));
                if (site.pass4)
                {
                    if (stonePick<.032f)
                        stoneColour=Vector3.Lerp(stoneColour,new Vector3(79,55,35),.60f*(1-centre)*Ramp(-2.8f,-.4f,edge));
                }
                else if (stonePick<.085f) stoneColour=Vector3.Lerp(stoneColour,new Vector3(89,59,32),.64f);
                var jointColour=new Vector3(26,21,19)*(1+.08f*grit.x);
                var street=Vector3.Lerp(jointColour,stoneColour,Mathf.Lerp(.16f,1,face));
                street*=1+.06f*brick.x+.035f*grit.x;
                float traffic=reach*(1-Ramp(1.2f,4.6f,Mathf.Abs(across)));
                street+=(new Vector3(12,9,5)*traffic+new Vector3(7,5,2)*rut)*face;
                colour=Vector3.Lerp(earthColour,street,laid);
                slope=Vector2.Lerp(earthRelief,brickSlope*.9f,laid);

                // Even when a rubble pile sits on the road, keep its drift to the
                // side of the cart line. Only live fire footprints can emit light.
                float margin=Mathf.Max(1-reach,Ramp(1.8f,4.5f,Mathf.Abs(across)));
                float burn=marks.x*margin;
                float core=Ramp(.25f,.82f,burn+.075f*dirtGrain);
                float rim=Ramp(.04f,.38f,burn)*(1-core);
                colour=Vector3.Lerp(colour,new Vector3(77,45,22)*(1+.16f*soil.x),rim*.91f);
                colour=Vector3.Lerp(colour,new Vector3(21,15,12)*(1+.24f*dirtGrain),core*.98f);
                float bands=.73f+.22f*streak.x+.15f*soil.x;
                float drift=Ramp(.09f,.84f,marks.y*margin)*Mathf.Clamp(bands,.28f,1)*(1-.90f*core);
                var ashColour=Vector3.Lerp(new Vector3(113,87,66),new Vector3(144,116,85),
                    Mathf.Clamp01(.43f+.32f*streak.x+.13f*gravel.x));
                colour=Vector3.Lerp(colour,ashColour,drift*.93f);
                if (site.pass4 && (brazier.x>0 || brazier.y>0))
                {
                    float soot=Ramp(.03f,.90f,brazier.x*margin*(1+.13f*dirtGrain));
                    var charcoal=new Vector3(21,16,13)*(1+.19f*dirtGrain);
                    colour=Vector3.Lerp(colour,Vector3.Min(colour,charcoal),soot*.96f);
                    // Thin ribbons of fly ash break into grains at the close camera.
                    // Only the raised bowls use this lower-value, non-emissive deposit.
                    var grain=earth.Sample((.51f*x+.86f*z)/.92f,(.86f*x-.51f*z)/3.6f);
                    float flecks=brazier.y*margin*Ramp(-.04f,.92f,.78f*grain.x+.27f*gravel.x);
                    colour=Vector3.Lerp(colour,new Vector3(94,74,54)*(1+.09f*grit.x),.58f*flecks);
                    core=Mathf.Max(core,soot);
                    drift=Mathf.Max(drift,.58f*flecks);
                }
                slope=Vector2.Lerp(slope,earthRelief*.56f,Mathf.Max(.8f*core,.76f*drift));
                float fracture=1-Ramp(-2.15f,-.95f,Mathf.Lerp(streak.x+.3f*grit.x,brick.x,laid));
                heat=marks.w*marks.w*margin*fracture*Ramp(-.92f,.68f,grit.x)*(1-drift);
                colour=Vector3.Lerp(colour,new Vector3(163,95,32),heat*.68f);
                intact=laid*(1-.89f*core)*(1-.82f*drift)*(1-.16f*centre);
            }

            static byte Byte(float value)=>(byte)Mathf.Clamp(Mathf.RoundToInt(value),0,255);
        }

        static Material BakeMaterial(Site site,Material original)
        {
            const int w=2048,h=4096;
            var colour=new Color32[w*h]; var normals=new Color32[w*h];
            var hot=site.abbey ? null : new Color32[w*h];
            var painter=new Painter(site);
            var bounds=site.bounds;
            float dx=bounds.size.x/w,dz=bounds.size.z/h;
            float left=bounds.min.x,bottom=bounds.min.z,course=site.abbey ? (site.pass2 ? 4.48f : 6.4f) : 5.6f;
            Parallel.For(0,h,row=>
            {
                float z=bottom+(row+.5f)*dz,cx=site.road.CentreX(z);
                float tilt=site.road.CentreX(z+.5f)-site.road.CentreX(z-.5f);
                float perpendicular=1/Mathf.Sqrt(1+tilt*tilt);
                for (int col=0;col<w;col++)
                {
                    float x=left+(col+.5f)*dx; int i=row*w+col;
                    painter.Paint(x,z,(x-cx)*perpendicular,course,
                        out colour[i],out normals[i],out var coalSample);
                    if (hot!=null) hot[i]=coalSample;
                }
            });
            string name=site.key;
            int anisotropy=site.pass2 ? 16 : 6;
            var baseMap=SaveMap(name+"_Albedo",colour,w,h,false,anisotropy:anisotropy);
            var normalMap=SaveMap(name+"_Normal",normals,w,h,true,anisotropy:anisotropy);
            var emberMap=hot==null ? null : SaveMap(name+"_CoalSeams",hot,w,h,false,true,site.pass2,anisotropy:anisotropy);
            var m=MaterialCopy(name,original);
            m.SetTexture("_BaseMap",baseMap); m.SetTexture("_MainTex",baseMap);
            m.SetTexture("_BumpMap",normalMap); m.SetFloat("_BumpScale",1); m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_DetailAlbedoMap",null); m.DisableKeyword("_DETAIL_MULX2");
            m.SetFloat("_DetailAlbedoMapScale",0);
            // A modest tiled grain remains resolved closer than the world-space bake.
            m.SetTexture("_DetailNormalMap",Asset<Texture2D>(Masonry+"Chipped_Stone_Normals_01.png"));
            m.SetTextureScale("_DetailAlbedoMap",new Vector2(bounds.size.x/2.2f,bounds.size.z/2.2f));
            m.SetFloat("_DetailNormalMapScale",.18f); m.EnableKeyword("_DETAIL_SCALED");
            if (emberMap)
            {
                if (site.pass2)
                {
                    var detail=MakeBrickDetail();
                    m.SetTexture("_DetailMask",emberMap); // coverage in alpha, heat in RGB
                    m.SetTexture("_DetailAlbedoMap",detail);
                    var detailNormals=Tile.ReadMip(Masonry+"Brick_Small_Normals_01.png",1024);
                    m.SetTexture("_DetailNormalMap",SaveMap("Cinderwick_StreetRelief",detailNormals,1024,1024,true,repeat:true));
                    m.SetTextureScale("_DetailAlbedoMap",new Vector2(bounds.size.x/course,bounds.size.z/course));
                    m.SetTextureOffset("_DetailAlbedoMap",new Vector2(left/course,bottom/course));
                    m.SetFloat("_DetailAlbedoMapScale",.42f);
                    m.SetFloat("_DetailNormalMapScale",.48f);
                }
                m.SetTexture("_EmissionMap",emberMap);
                m.SetColor("_EmissionColor",new Color(1.55f,.71f,.12f,1));
                m.EnableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m);
            return m;
        }

        static Texture2D MakeBrickDetail()
        {
            const int size=1024;
            var pixels=Tile.ReadMip(Masonry+"Brick_Small_Texture_01.png",size);
            double sum=0,squares=0;
            float Luma(Color32 c) => .24f*c.r+.65f*c.g+.11f*c.b;
            foreach (var pixel in pixels) { float l=Luma(pixel); sum+=l; squares+=l*l; }
            float mean=(float)(sum/pixels.Length);
            float deviation=Mathf.Max(2,Mathf.Sqrt((float)(squares/pixels.Length)-mean*mean));
            for (int i=0;i<pixels.Length;i++)
            {
                byte tone=(byte)Mathf.Clamp(Mathf.RoundToInt(128+46*(Luma(pixels[i])-mean)/deviation),18,222);
                pixels[i]=new Color32(tone,tone,tone,255);
            }
            return SaveMap("Cinderwick_StreetDetail",pixels,size,size,false,true,false,true);
        }

        static Texture2D SaveMap(string name,Color32[] pixels,int w,int h,bool normal,bool mask=false,bool keepAlpha=false,bool repeat=false,int anisotropy=16)
        {
            string path=Folder+name+".png";
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false,true);
            try
            {
                t.SetPixels32(pixels); t.Apply(false,false);
                byte[] png=t.EncodeToPNG();
                if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(png)) File.WriteAllBytes(path,png);
            }
            finally { Object.DestroyImmediate(t); }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture=!normal && !mask; importer.convertToNormalmap=false;
            importer.alphaSource=keepAlpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency=false;
            importer.wrapMode=repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; importer.filterMode=FilterMode.Trilinear;
            importer.mipmapEnabled=true; importer.anisoLevel=anisotropy; importer.isReadable=false;
            importer.maxTextureSize=4096; importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return Asset<Texture2D>(path);
        }
    }
}
