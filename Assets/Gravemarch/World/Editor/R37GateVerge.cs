using System.Collections.Generic;
using UnityEngine;
using static R35FieldKit;
using static WorldKit;

namespace Gravemarch.WorldEditor
{
    public static partial class R37Gate
    {
        sealed partial class Dressing
        {
            const string Wheel = SWP+"SM_Prop_Junk_Wheel_01";
            const string Bolt = DFA+"Weapons/SM_Wep_Crossbow_01_Arrow_01";
            const string Shield = DFO+"Weapons/SM_Wep_Shield_02";
            enum Spill { Stores, Timber, Wheelwright, Volley, Chain, Shot, Masonry, Bones }

            public void Verge()
            {
                var row=Group(f.props,"Road shoulders and pocket rims");
                var occupied=new List<Rect>();
                foreach (var go in placed)
                {
                    var b=BoundsOf(go);
                    if (b.min.x<18 && b.max.x>-18 && b.min.y<.8f)
                        occupied.Add(Rect.MinMaxRect(b.min.x,b.min.z,b.max.x,b.max.z));
                }
                var camp=new[]{Spill.Stores,Spill.Timber,Spill.Volley,Spill.Wheelwright,Spill.Stores,Spill.Chain};
                var battery=new[]{Spill.Shot,Spill.Wheelwright,Spill.Chain,Spill.Volley,Spill.Timber};
                var rubble=new[]{Spill.Masonry,Spill.Bones,Spill.Timber,Spill.Chain,Spill.Masonry,Spill.Volley};
                var fort=new[]{Spill.Volley,Spill.Masonry,Spill.Stores,Spill.Chain,Spill.Bones,Spill.Wheelwright};

                foreach (int side in Sides)
                {
                    var rng=new System.Random(3730+side);
                    float Range(float lo,float hi) => Mathf.Lerp(lo,hi,(float)rng.NextDouble());
                    int phase=side<0?0:3;
                    void Cluster(Spill kind,float x,float z)
                    {
                        float yaw=Range(-66,66);
                        // Dimensions describe the piece after it has fallen. Fit rolls
                        // upright wheels, shields and broken frames onto their faces before yaw.
                        void Drop(string path,float dx,float dz,float w,float h,float l,float angle,
                            bool onFace=false,string finish="Field")
                        {
                            float a=angle*Mathf.Deg2Rad;
                            float spanX=Mathf.Abs(w*Mathf.Cos(a))+Mathf.Abs(l*Mathf.Sin(a));
                            float spanZ=Mathf.Abs(w*Mathf.Sin(a))+Mathf.Abs(l*Mathf.Cos(a));
                            for (int attempt=0;attempt<4;attempt++)
                            {
                                float px=side*(x+dx+(attempt==1?1.3f:attempt==2?-1.3f:0));
                                float pz=z+dz+(attempt==3?1.65f:0);
                                var foot=new Rect(px-spanX/2-.08f,pz-spanZ/2-.08f,spanX+.16f,spanZ+.16f);
                                float inner=Mathf.Abs(px)-foot.width/2;
                                if (inner<6 || Mathf.Abs(px)+foot.width/2>15.5f ||
                                    (foot.yMin<DitchZ+8 && foot.yMax>DitchZ-8)) continue;
                                bool InCircle(float centre)
                                {
                                    float offset=Mathf.Clamp(centre,foot.yMin,foot.yMax)-centre;
                                    return inner*inner+offset*offset<9*9;
                                }
                                if (InCircle(EngineYard) || InCircle(GateCourt) || occupied.Exists(r=>r.Overlaps(foot))) continue;
                                var size=onFace ? new Vector3(h,w,l) : new Vector3(w,h,l);
                                var go=f.Fit(path,row,At(px,pz,GroundY(px,pz)),size,angle,onFace?90:0);
                                if (Dress(go,finish)) occupied.Add(foot);
                                break;
                            }
                        }
                        switch (kind)
                        {
                            case Spill.Stores:
                                Drop(Supply+"Sack_03",0,0,.84f,.43f,1.10f,yaw,finish:"Leather");
                                Drop(Supply+"Sack_05",.74f,.57f,.64f,.35f,.86f,yaw+68,finish:"Leather");
                                Drop(Prop+"Crate_Destroyed_01",-.82f,-1.20f,1.04f,.42f,1.36f,yaw-31);
                                break;
                            case Spill.Timber:
                                if (z>108 && z<175)
                                    Drop(Supply+"Barricade_03",-.86f,-1.83f,1.36f,.39f,3.12f,yaw-18,true);
                                Drop(Loose+"Rubble_Plank_01",0,0,1.12f,.15f,2.35f,yaw);
                                Drop(Loose+"Rubble_Plank_02",1.06f,1.45f,.86f,.14f,1.62f,yaw+42);
                                Drop(Loose+"Rubble_Brick_03",-1.05f,-1.28f,.46f,.22f,.57f,yaw+81);
                                break;
                            case Spill.Wheelwright:
                                Drop(Wheel,0,0,1.35f,.21f,1.35f,yaw,true);
                                Drop(Loose+"Rubble_Plank_02",.95f,1.34f,.91f,.13f,1.74f,yaw+26);
                                Drop(Prop+"Chain_Pile_02",-.9f,-.75f,.54f,.11f,1.06f,yaw-70);
                                break;
                            case Spill.Volley:
                                Drop(Shield,0,0,1.12f,.21f,.83f,yaw,true);
                                for (int n=0;n<3;n++)
                                    Drop(Bolt,-.80f+n*.43f,1.20f+n*.42f,.14f,.07f,1.14f,yaw+Range(-24,26));
                                break;
                            case Spill.Chain:
                                Drop(Prop+"Chain_Pile_02",0,0,1.04f,.13f,1.70f,yaw);
                                Drop(Loose+"Rubble_Plank_01",1.03f,-1.38f,.65f,.14f,1.82f,yaw-58);
                                break;
                            case Spill.Shot:
                                Drop(Prop+"Crate_Destroyed_01",.9f,-1.03f,.95f,.39f,1.32f,yaw);
                                for (int n=0;n<5;n++)
                                    Drop(Prop+"Cannonball_01",(n%3)*.68f-.62f,(n/3)*.70f+.37f,.43f,.43f,.43f,0);
                                break;
                            case Spill.Masonry:
                                Drop(Loose+$"Rubble_Pile_{rng.Next(1,4):00}",0,0,1.45f,.43f,2.16f,yaw);
                                Drop(Loose+"Rubble_Brick_01",1.16f,1.04f,.64f,.27f,.93f,yaw+61);
                                Drop(Loose+"Rubble_Brick_04",-.94f,-1.26f,.49f,.22f,.75f,yaw-37);
                                break;
                            case Spill.Bones:
                                Drop(Prop+"Bone_Pile_01",0,0,.83f,.31f,1.23f,yaw,finish:"Leather");
                                Drop(Shield,1.02f,-.86f,1.06f,.19f,.79f,yaw-38,true);
                                Drop(Bolt,-.7f,.96f,.14f,.07f,1.14f,yaw+65);
                                break;
                        }
                    }

                    // Alternate the working edge and the inner verge, with independent offsets on each bank.
                    for (int i=0;i<42;i++)
                    {
                        float z=-8+i*6.12f+Range(-1.15f,1.15f)+phase*.65f;
                        if (Mathf.Abs(z-EngineYard)<12 || Mathf.Abs(z-GateCourt)<12 ||
                            Mathf.Abs(z-DitchZ)<8.5f) continue;
                        var stock=z<78?camp:z<113?battery:z<178?rubble:fort;
                        Cluster(stock[(i+phase)%stock.Length],(i%2==0?8.35f:12.35f)+Range(-.85f,.85f),z);
                        if ((z>40 && z<78 && i%2!=0) || (z>110 && z<134) || (z>215 && z<241))
                            Cluster(stock[(i+phase+2)%stock.Length],i%2==0?13.2f:8.1f,z+1.65f);
                    }
                    Cluster(Spill.Masonry,7.9f,126.5f+side*1.1f);
                    Cluster(Spill.Timber,8.65f,131.1f-side*.45f);
                    Cluster(Spill.Masonry,8.25f,152.4f+side*.63f);
                    foreach (float centre in new[]{EngineYard,GateCourt})
                    {
                        var stock=centre==EngineYard?battery:rubble;
                        for (int i=0;i<9;i++)
                        {
                            float angle=(33+i*14.2f+Range(-2,2))*Mathf.Deg2Rad;
                            float radius=Range(12.05f,13.8f);
                            Cluster(stock[(i+phase)%stock.Length],Mathf.Sin(angle)*radius,centre+Mathf.Cos(angle)*radius);
                        }
                    }
                }
            }
        }
    }
}
