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
            const string Building = DFO+"Buildings/SM_Bld_", Prop = DFO+"Props/SM_Prop_";
            const string Vehicle = DFO+"Vehicles/SM_Veh_", Loose = DFO+"Environment/SM_Env_";
            const string Supply = DFA+"Props/SM_Prop_", CampProp = DR+"Props/SM_Prop_Camp_";
            const string Wagon = DFA+"Vehicles/SM_Veh_Wagon_01";
            readonly R35FieldKit f;
            readonly GameObject[] towers = new GameObject[2], toes = new GameObject[2];
            readonly List<(Vector3 wick, float size, bool friendly, bool courtBasket)> fires = new();
            readonly List<GameObject> placed = new();
            readonly Material window;
            readonly Mesh aperture;
            readonly Material emberInk;
            readonly Mesh emberMark;
            GameObject bridge;

            public Dressing(R35FieldKit field)
            {
                f = field;
                UpgradeOldTentMaterials();
                window = Lit(f.key+"_EmberSlits", Hex("FFCA77"), .18f, Hex("FFCB79"), 2.3f);
                window.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                aperture = f.Grid("ArrowSlit", 1, 1, (u,v) => new Vector3(u-.5f,v,0));
                emberInk = Lit(f.key+"_EmberInk", Hex("D08E43"), .08f, Hex("C48034"), .18f);
                emberMark = EmberMark();
            }

            GameObject Dress(GameObject go,string finish)
            {
                if (go)
                {
                    Recolour(go,finish);
                    placed.Add(go);
                    if (finish=="HostCanvas") StampTent(go);
                }
                return go;
            }

            // Model retains the prefab's proportions. All positions refer to the centre of its footprint.
            GameObject Model(string path,Transform row,float x,float z,float yaw=0,float baseY=0,
                float pitch=0,float scale=1,string finish="Field")
            {
                return Dress(f.Model(path,row,At(x,z,GroundY(x,z)+baseY),yaw,pitch,scale),finish);
            }

            GameObject Piece(string path,Transform row,float x,float z,float width,float height,
                float length,float yaw=0,float baseY=0,string finish="Field")
            {
                return Dress(f.Fit(path,row,At(x,z,GroundY(x,z)+baseY),new Vector3(width,height,length),yaw),finish);
            }

            void Fire(Transform group,float x,float z,float width,float height,bool friendly=false,bool courtBasket=false)
            {
                // The camp bowl has an octagonal rim and heaped coals. The fort basket
                // has two open iron hoops. Sink each stand to the surveyed rim height.
                bool camp=z<DitchZ;
                float stand=width*(camp?1.06f:1.12f);
                var bowl=Piece(camp?Prop+"Brazier_03":Supply+"Brazier_01",group,x,z,width,stand,width,
                    baseY:height-stand,finish:courtBasket?"CourtHearth":"Hearth");
                if (bowl) fires.Add((At(x,z,BoundsOf(bowl).max.y-height*.20f),width*.48f,friendly,courtBasket));
            }

            public IEnumerable<(Vector2 centre,float radius)> ScorchSites()
            {
                foreach (var (wick,size,_,_) in fires)
                    yield return (new Vector2(wick.x,wick.z),.85f+size*.89f);
            }

            public void Lines()
            {
                var line=Group(f.props,"Roadside pickets and supply bays");
                foreach (int s in Sides)
                {
                    Piece(Supply+"Flag_Dark_02",line,s*18.8f,-5,2.7f,5.7f,1,12*s,finish:"Standard");
                    Fire(line,s*7,-4,1.25f,.45f,true);
                    for (int i=0;i<20;i++)
                    {
                        float z=-3+i*5.9f+(s>0?.9f:0);
                        Piece(Supply+"Barricade_03",line,s*17.6f,z,1.5f,1.85f,4.6f,s*(i%4==0?17:5));
                    }
                }
            }

            public void Approach(GroundSurvey ground)
            {
                var rear=Group(f.props,"Rear siege camp and road");
                var skyline=Group(f.architecture,"Wooded siege ridges");
                const string land=DFA+"Environment/SM_Env_";
                int rocks=0, trees=0;
                float worstGap=float.NegativeInfinity;
                void Rooted(string asset,bool tree,float x,float z,float width,float height,float length,float yaw)
                {
                    var go=Piece(land+asset,skyline,x,z,width,height,length,yaw);
                    if (!go) throw new System.InvalidOperationException("Missing ridge piece "+asset);
                    // Use vertices around the actual root or underside, including on asymmetric
                    // imported models. A single centre height leaves the downhill half suspended.
                    float minY=float.PositiveInfinity, maxY=float.NegativeInfinity;
                    var points=new List<Vector3>();
                    foreach (var filter in go.GetComponentsInChildren<MeshFilter>())
                    {
                        if (!filter.sharedMesh) continue;
                        using var data=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                        using var verts=new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount,Unity.Collections.Allocator.Temp);
                        data[0].GetVertices(verts);
                        foreach (var v in verts)
                        {
                            var w=filter.transform.TransformPoint(v);
                            minY=Mathf.Min(minY,w.y); maxY=Mathf.Max(maxY,w.y); points.Add(w);
                        }
                    }
                    if (points.Count==0) throw new System.InvalidOperationException("Empty ridge piece "+asset);
                    float band=minY+(maxY-minY)*(tree ? .055f : .20f);
                    float gap=float.NegativeInfinity;
                    foreach (var w in points)
                        if (w.y<=band) gap=Mathf.Max(gap,w.y-ground.Height(w.x,w.z));
                    Vector3 original=go.transform.position;
                    go.transform.position-=Vector3.up*(gap+(tree ? .20f : .32f));
                    Vector3 translation=go.transform.position-original;
                    float exposed=float.NegativeInfinity;
                    foreach (var w in points)
                    {
                        Vector3 final=w+translation;
                        float clearance=final.y-ground.Height(final.x,final.z);
                        if (w.y<=band) worstGap=Mathf.Max(worstGap,clearance);
                        exposed=Mathf.Max(exposed,clearance);
                    }
                    if (exposed<.25f)
                        throw new System.InvalidOperationException("Buried ridge piece "+asset);
                    if (tree)
                    {
                        if (Vector3.Dot(go.transform.up,Vector3.up)<.999f)
                            throw new System.InvalidOperationException("Tilted tree "+asset);
                        trees++;
                    }
                    else rocks++;
                }
                foreach (int side in Sides)
                {
                    // The supply road bends among tents and ends below the south ridge.
                    for (int i=0;i<5;i++)
                    {
                        float z=-21-i*10+(side>0?2:0);
                        float x=side*(15+i%3*3);
                        Piece(Prop+$"Tent_{1+i%3:00}",rear,x,z,6.3f,3.9f,7.5f,side*(64+i*8),finish:"HostCanvas");
                        Piece(Supply+"Barricade_03",rear,x-side*4,z+2,1.1f,1.45f,3.7f,side*(21+i*11));
                        Piece(Loose+$"Rubble_Pile_{1+i%3:00}",rear,side*(8+i%2*3),z-2,1.8f,.4f,2.7f,i*47);
                        if (i==1 || i==4) Piece(Wagon,rear,x+side*5,z+4,2.6f,2.7f,5.7f,side*38);
                    }
                    // Two gate uprights and a parked wagon mark the broken end of the paving.
                    Piece(CampProp+"Wood_Pole_01",rear,-8+side*4.7f,-42,.55f,4.25f,.55f);
                    Piece(Supply+"Barricade_03",rear,-8+side*7,-43,1.2f,1.6f,5.4f,side*78);
                    Piece(Loose+"Rubble_Pile_02",rear,-8+side*3,-44,2.9f,.6f,3.6f,side*24);
                    Piece(Wagon,rear,side*24,-57,2.7f,2.8f,5.6f,side*52);
                    // A supply stack and canvas lean against the low toe beyond the wagon bay.
                    Piece(Prop+"Tent_02",rear,side*28,-66,5.2f,3.1f,6.7f,side*36,-.32f,"HostCanvas");
                    Piece(Prop+"Crate_01",rear,side*24,-64,2.1f,1.4f,2.6f,side*29,-.15f);
                    for (int i=0;i<13;i++)
                    {
                        float z=-28+i*25+side*4;
                        float x=side*(79+11*Mathf.Sin(i*1.8f+side));
                        Rooted($"Rock_{1+i%3:00}",false,x,z,8+i%4,4+i%3,10+i%5,i*37);
                        if (i%2==0)
                            Rooted($"Rock_{1+(i+1)%3:00}",false,x-side*9,z+6,4,2.4f,6,i*63);
                        Rooted($"Tree_Dead_{1+i%4:00}",true,side*(110+10*Mathf.Sin(i*1.3f)),z-4,4,6+i%3,4.5f,i*59);
                    }
                    foreach (int end in new[]{-1,1})
                        for (int i=0;i<6;i++)
                        {
                            float x=side*(5+i*13), cap=end<0?0:248;
                            float z=cap+end*(68+17*Mathf.Sin(i*1.83f+side));
                            Rooted($"Rock_{1+i%3:00}",false,x,z,6+i%4,3+i%3,8+i%5,side*(61+i*19));
                            Rooted($"Rock_{1+(i+1)%3:00}",false,x+side*3,z+end*(19+i%2*9),5,3.4f,7,i*57);
                            Rooted($"Tree_Dead_{1+i%4:00}",true,x-side*2,cap+end*(111+8*Mathf.Sin(i+side)),
                                4.4f,6.5f+i%3,4.6f,i*41);
                        }
                }
                if (worstGap>.01f) throw new System.InvalidOperationException("Floating ridge geometry");
                f.notes.Add($"R38 seated: {rocks} rocks, {trees} upright trees; maximum lower-foot vertex gap {worstGap:F3} m.");
            }

            public void Camp()
            {
                var tents=Group(f.architecture,"Tent streets");
                var stores=Group(f.props,"Quartermaster streets");
                var works=Group(f.architecture,"Outer earthworks");
                foreach (int s in Sides)
                {
                    for (int i=0;i<13;i++)
                    {
                        float z=-13+i*10+(s>0?2:0);
                        // The engine batteries occupy the inner rank from 80 m onward.
                        if (z<80)
                        {
                            Piece(Prop+$"Tent_{1+i%3:00}",tents,s*23,z,7.4f,4.6f,8.9f,s*(84+i%3*4),
                                finish:"HostCanvas");
                            Piece(Supply+"Rack_Weapon_01",stores,s*19.5f,z+4.5f,1.2f,2.1f,2.65f,s*76);
                        }
                        float laneZ=z+(i%2==0?1.1f:-.8f);
                        Piece(DR+$"Buildings/SM_Bld_Camp_Tent_{1+i%4:00}",tents,s*39,laneZ,
                            7.3f,5.3f,9.7f,s*(83+i%3*6),finish:"HostCanvas");
                        Piece(CampProp+"Wood_Fence_01",works,s*51,z,1.25f,2.7f,9.2f,s*4);
                        Piece(Supply+"Barrel_01",stores,s*32.4f,z-.8f,1.45f,1.65f,1.45f);
                        Piece(Prop+"Crate_01",stores,s*33.2f,z+1.7f,1.8f,1.5f,2.2f,s*11);
                        if (i%2==0)
                        {
                            // Lash a sagging guy line between two pegged poles along the street.
                            foreach (int end in Sides)
                                Piece(CampProp+"Wood_Pole_01",stores,s*29,z+end*3.4f,.24f,3.2f,.25f);
                            Piece(CampProp+"String_01",stores,s*29,z,.16f,.63f,6.9f,baseY:2.53f);
                            Piece(Wagon,stores,s*46.5f,z+2,2.4f,2.7f,5.5f,s*12);
                        }
                        if (i%2==1)
                            Piece(DR+$"Buildings/SM_Bld_Camp_Tent_Round_{1+(i/2)%2:00}",tents,s*60,z,
                                9.2f,6.6f,10.5f,s*51,finish:"HostCanvas");
                        if (i%3==1) Fire(stores,s*16.9f,z+3.4f,1.65f,1.45f,i<5);
                    }
                    for (int i=0;i<15;i++)
                    {
                        float z=-18+i*20;
                        if (z<135 || z>158)
                            Piece(CampProp+"Wood_Fence_02",works,s*66,z,1.8f,3.6f,17,s*4,-.35f);
                    }
                    for (int i=0;i<4;i++)
                    {
                        float z=116+i*5.1f;
                        Piece(Supply+"Barricade_02",works,s*(21+i*.8f),z,2.1f,2.7f,4.8f,s*19);
                        Piece(Supply+"Rubble_Pile_Burnt_02",works,s*11,z,2.8f,.32f,3.4f,s*(i*38));
                    }
                    // Forward siege trenches turn towards the curtain. Keep the 07 side view open above them.
                    for (int i=0;i<6;i++)
                    {
                        float x=s*(30+i*6.5f), z=127-3.5f*Mathf.Cos(i*.93f);
                        Piece(Supply+"Barricade_03",works,x,z,1.7f,2.35f,6.3f,s*(67+i%3*12));
                        Piece(Prop+"Crate_01",works,x,z-2.6f,1.6f,1.1f,2.6f,s*12);
                        Piece(CampProp+"Wood_Fence_01",works,x,z+2.9f,1.1f,2.25f,5.95f,s*76);
                    }
                }
                EnginePark();
            }

            void EnginePark()
            {
                var yard=Group(f.props,"Engine yard");
                // Left battery in the high shot: the wheels and the reload pile frame the actors at (-7,89).
                Piece(Vehicle+"Catapult_01",yard,-18.9f,91.8f,6.6f,6.8f,9.3f,9);
                Piece(Prop+"Ballista_01",yard,19.3f,85.5f,5.4f,3.8f,7.4f,-19);
                Piece(Vehicle+"Cannon_01",yard,18.6f,98,5.2f,3.6f,8.4f,-14);
                Piece(Prop+"Crane_01",yard,-26,104,6.5f,10.4f,8.8f,31);
                foreach (int s in Sides)
                {
                    Piece(Prop+"Scaffolding_03",yard,s*25,96.4f,3.3f,8.7f,6.2f,s*7);
                    Piece(Prop+"Scaffolding_01",yard,s*20.3f,106,4.2f,4.9f,7.6f,s*10);
                    Piece(Wagon,yard,s*22.4f,81.8f,2.5f,3.2f,6.7f,s*24);
                    Piece(Wagon,yard,s*29.8f,91,2.8f,3.3f,6.5f,-s*17);
                    Piece(Supply+"Rack_Weapon_01",yard,s*17.2f,102.5f,1.3f,2.45f,3.1f,s*17);
                    for (int i=0;i<3;i++)
                    {
                        Piece(Supply+"Barrel_01",yard,s*16.9f,82+i*1.45f,1.3f,1.55f,1.3f);
                        Piece(Prop+"Crate_01",yard,s*(13.3f+i*1.45f),87,1.35f,.45f,2.25f,s*6);
                        Piece(Prop+"Ballista_Harpoon_01",yard,s*(11.9f+i*.30f),90.3f,.26f,.24f,3.4f,s*12);
                    }
                    // A triangular stack on a square bed, and a spilled first layer inside the low verge.
                    for (int layer=0;layer<3;layer++)
                    for (int a=0;a<3-layer;a++)
                    for (int b=0;b<3-layer;b++)
                        Piece(Prop+"Cannonball_01",yard,s*(15.4f+(a+.5f*layer)*.64f),94+(b+.5f*layer)*.64f,
                            .64f,.64f,.64f,baseY:layer*.45f);
                    for (int i=0;i<5;i++)
                        Piece(Prop+"Cannonball_01",yard,s*(10.6f+i%3*.47f),93.3f+i/3*.46f,.45f,.45f,.45f);
                    Fire(yard,s*16.9f,100,1.6f,1.28f);
                }
                Fire(yard,-12.7f,87.7f,1.35f,.44f);
                Fire(yard,7.8f,54,1.25f,.43f);
                Fire(yard,8.1f,123,1.4f,.44f);
            }

            public void Breach()
            {
                var wall=Group(f.architecture,"Curtain wall");
                var ditch=Group(f.props,"Dry ditch and fallen drawbridge");
                // The model is already fallen, with its irons at +0.448 m and boards at +0.29 m.
                // Seat the hinges on the banks with the walking surface just above the collision plane.
                bridge=Model(Building+"Drawbridge_01",ditch,0,DitchZ,finish:"Deck");
                if (bridge) bridge.transform.position+=Vector3.up*(.235f-BoundsOf(bridge).max.y);
                foreach (int s in Sides)
                {
                    var chain=Model(Building+"Drawbridge_Chains_01",ditch,s*5.18f,DitchZ+.1f,
                        s*2,pitch:90,scale:.53f);
                    if (chain) chain.transform.position+=Vector3.up*(.49f-BoundsOf(chain).max.y);
                    var second=Model(Building+"Drawbridge_Chains_01",ditch,s*5.03f,DitchZ-6.4f,
                        -s*5,pitch:90,scale:.53f);
                    if (second) second.transform.position+=Vector3.up*(.48f-BoundsOf(second).max.y);
                    var heel=Model(Building+"Drawbridge_Grate_01",ditch,0,DitchZ+s*8.55f,s<0?0:180);
                    if (heel) heel.transform.position+=Vector3.up*(.248f-BoundsOf(heel).max.y);

                    // Two staggered spike beds follow the floor. The closest teeth finish below road level.
                    for (int i=0;i<19;i++)
                    {
                        float x=s*(6.75f+i*3.8f);
                        float z=DitchZ-1.8f+.7f*Mathf.Sin(i*1.6f+s);
                        Piece(DR+"Props/SM_Prop_Hell_Spikes_01",ditch,x,z,1.8f,2.8f,3.0f,s*11);
                        Piece(Supply+"Barricade_03",ditch,x+s*.7f,DitchZ+2.3f,1.9f,2.97f,3.0f,s*68);
                        if (i%3==0)
                            Piece(Prop+"Chain_Pile_01",ditch,x,DitchZ+.3f,1.5f,.6f,1.8f,s*28);
                    }
                    int idx=s<0?0:1;
                    // The foot is the surviving low ledge of the broken curtain, aligned to the surveyed gap.
                    toes[idx]=Piece(Building+"Wall_Rubble_Flat_01",wall,s*15,GateZ,4.6f,.45f,6.2f,s*15);
                    if (toes[idx]) Face(toes[idx],'x',s<0,s*Gap/2);
                    towers[idx]=Watchtower(wall,s*23,GateZ+5.2f,s);
                    Face(towers[idx],'x',s<0,s*17.2f);
                    Model(Building+"Wall_L_Damaged_07",wall,s*19.2f,GateZ+2);
                    for (int i=0;i<31;i++)
                    {
                        float x=s*(30+i*5);
                        string section=i%7==3?"Wall_L_Damaged_04":i%4==2?"Wall_L_Window_03":"Wall_L_01";
                        Model(Building+section,wall,x,GateZ);
                        bool broken=i%7==3;
                        Model(Building+(broken?"Battlements_Damaged_02":"Battlements_01"),wall,x,GateZ-.08f,
                            baseY:5.40f);
                        if (i%2==0) Model(Building+"L_Pillar_05",wall,x-s*2.25f,GateZ-.4f);
                        if (i%9==4)
                        {
                            Model(Building+"Corner_Tower_03",wall,x,GateZ-.98f,180,baseY:-1.3f);
                            Model(Building+"Tower_Roof_Base_01",wall,x,GateZ-.68f,baseY:8.5f);
                        }
                    }

                    for (int i=0;i<9;i++)
                    {
                        float x=s*(6.9f+i*1.13f);
                        // Follow both sloping lips, leaving broken masonry exposed above the cut.
                        Piece(Loose+$"Rubble_Pile_{1+i%3:00}",ditch,x,GateZ-1.3f-i%3*.83f,
                            1.8f,.33f,2.6f,s*(25+i*18),-.08f);
                        Piece(Loose+$"Rubble_Brick_{1+i%4:00}",ditch,x,GateZ+1.6f+i%4*.8f,
                            1.3f,.38f,1.9f,-s*(17+i*12));
                        Piece(Loose+"Rubble_Plank_03",ditch,x,DitchZ-7.4f+i%3*.32f,
                            1.6f,.42f,2.7f,s*(28+i*9),-.17f);
                    }
                    Fire(ditch,s*16.9f,GateZ+6.7f,1.8f,1.65f);
                    Fire(ditch,s*12.8f,DitchZ+9.8f,1.19f,.43f);
                }
            }

            GameObject Watchtower(Transform parent,float x,float z,int side)
            {
                var tower=Group(parent,side<0?"West watchtower":"East watchtower");
                // Two 5 m bays per face and two 6 m storeys. Windows, quoins and parapets retain native texel scale.
                for (int face=0;face<4;face++)
                {
                    float yaw=face*90;
                    var rotation=Quaternion.Euler(0,yaw,0);
                    foreach (int bay in Sides)
                    {
                        var p=At(x,z)+rotation*At(2.5f*bay,-4.95f);
                        Model(Building+"Wall_L_02",tower,p.x,p.z,yaw);
                        Model(Building+"Wall_L_Window_01",tower,p.x,p.z,yaw,6);
                        Model(Building+"Battlements_01",tower,p.x,p.z,yaw,11.42f);
                        if (face==0) Slit(tower,p.x,p.z+.38f,7,4.6f,4.2f);
                    }
                    var corner=At(x,z)+rotation*At(4.7f,-4.7f);
                    Model(Building+"L_Pillar_05",tower,corner.x,corner.z,yaw);
                    Model(Building+"Corner_Tower_01",tower,corner.x,corner.z,yaw+45,5.55f);
                }
                Model(Building+(side<0?"Tower_Roof_01":"Tower_Roof_02"),tower,x,z,baseY:12.15f);
                return tower.gameObject;
            }

            void Slit(Transform row,float x,float z,float y,float width,float height)
            {
                var go=f.MeshObject("Ember opening",row,aperture,window);
                go.transform.position=At(x,z,y);
                go.transform.localScale=new Vector3(width,height,1);
            }

            public void Yard()
            {
                var yard=Group(f.architecture,"Fort courtyard");
                var stores=Group(f.props,"Garrison stores and wagons");
                foreach (int s in Sides)
                {
                    for (int i=0;i<19;i++)
                    {
                        float z=157+i*5;
                        Model(Building+(i%3==0?"Wall_L_Window_02":"Wall_L_02"),yard,s*32,z,s*90);
                        Model(Building+"Battlements_02",yard,s*32,z,s*90,5.45f);
                        if (i%2==0) Model(Building+"L_Pillar_04",yard,s*31.45f,z-2.3f,s*90);
                    }
                    for (int i=0;i<6;i++)
                    {
                        float z=167+i*13;
                        Piece(Prop+"Scaffolding_01",stores,s*24.4f,z,4.4f,4.1f,6.4f,s*3);
                        Piece(Wagon,stores,s*19.7f,z+1.1f,2.6f,2.65f,5.4f,-s*16);
                        Piece(Prop+"Crate_01",stores,s*23.9f,z+4.25f,2.2f,1.5f,2.4f,s*8);
                        Piece(Prop+"Crate_01",stores,s*23.9f,z+4.25f,1.8f,1.2f,1.8f,-s*4,1.5f);
                        Piece(Supply+"Barrel_01",stores,s*17.3f,z+3.6f,1.25f,1.55f,1.25f);
                        Piece(Supply+"Barrel_Open_01",stores,s*18.7f,z+4.7f,1.24f,1.45f,1.24f);
                        if (i==2 || i==4) fires.Add((At(s*23.9f,z+4.25f,2.65f),1.9f,false,false));
                        if (i%2==0) Fire(stores,s*16.85f,z-3.3f,1.74f,1.3f,courtBasket:true);
                    }
                    // Barracks roofs continue beyond the courtyard parapets in plan and side views.
                    for (int i=0;i<8;i++)
                    {
                        float z=163+i*12;
                        Piece(DR+$"Buildings/SM_Bld_Camp_Tent_{1+i%4:00}",yard,s*39,z,8,5.3f,9.6f,
                            s*87,finish:"HostCanvas");
                        Piece(Prop+"Tent_02",yard,s*50,z+2,7.6f,5.1f,8.7f,s*84,finish:"HostCanvas");
                        Piece(CampProp+"Wood_Fence_02",yard,s*57,z,1.2f,2.9f,10.8f);
                    }
                    for (int i=0;i<8;i++)
                    {
                        float x=s*(30+i*5);
                        Model(Building+"Wall_L_02",yard,x,253);
                        Model(Building+"Battlements_02",yard,x,253,baseY:5.45f);
                    }
                    // Pairs of low fire basins and shattered shields mark the captain's assembly place.
                    foreach (float z in new[]{216f,230f,241f})
                        Fire(yard,s*7.7f,z,1.6f,.44f,courtBasket:true);
                }
                Keep(yard);
            }

            void Keep(Transform yard)
            {
                // The same worn flagstones run under the captain and meet the first rising tread.
                // Eight adjacent runs of masonry stairs ascend along +Z. The foot clears the north camera shelf.
                for (int i=0;i<8;i++)
                    Model(Building+"Stairs_L_01",yard,(i-3.5f)*1.248f,249.7f,90);
                for (int i=0;i<4;i++)
                {
                    float x=(i-1.5f)*2.5f;
                    Model(Building+"Floor_01",yard,x,255.85f,baseY:5.85f);
                }
                for (int i=-1;i<=1;i++) Model(Building+"Wall_L_02",yard,i*5,255.0f);
                Model(Building+"Wall_L_Gate_02",yard,0,258.98f,180,6);
                foreach (int s in Sides)
                {
                    for (int i=0;i<3;i++)
                    {
                        float x=s*(10+i*5);
                        Model(Building+"Wall_L_02",yard,x,256);
                        Model(Building+"Wall_L_Window_01",yard,x,256,baseY:6);
                        Model(Building+"Battlements_03",yard,x,256,baseY:10.98f);
                        Slit(yard,x,256.48f,6.85f,4.4f,4.3f);
                    }
                    Watchtower(yard,s*23.2f,258.5f,s);
                    Model(Building+"L_Pillar_05",yard,s*5.8f,254.8f);
                    Model(Building+"L_Pillar_05",yard,s*5.8f,254.8f,baseY:6);
                    var plinth=Model(Prop+"Statue_Base_01",yard,s*8.5f,252.9f);
                    if (plinth)
                        Model(Prop+"Statue_03",yard,s*8.5f,252.9f,180,BoundsOf(plinth).max.y-.02f,scale:.70f);
                    Fire(yard,s*6.6f,247.5f,1.75f,1.4f,courtBasket:true);
                }
                const float bannerX=-5.8f;
                var banner=Piece(Prop+"Banner_02",yard,bannerX,253.72f,3.1f,4.55f,.4f,baseY:6.85f,finish:"Captured");
                if (banner)
                {
                    var b=BoundsOf(banner);
                    Slit(yard,bannerX,b.min.z-.04f,b.center.y-.65f,.25f,1.3f);
                    Slit(yard,bannerX-.31f,b.min.z-.04f,b.center.y+.04f,.18f,.56f);
                    Slit(yard,bannerX+.31f,b.min.z-.04f,b.center.y+.04f,.18f,.56f);
                }
            }

            public void NightWatch()
            {
                f.Night("C8B4F6",1.06f,"FFD384","A6ACEE","293A4B",62,220,130,.19f,1.3f,.09f);
                // Paint the skyline as a gate asset; only the small shared sky material
                // is needed on a checkout where the Cold Harrow panorama PNG is absent.
                Vector3 moon=new Vector3(.27f,.32f,.91f).normalized;
                var low=Hex("263E55"); var high=Hex("171338"); var halo=Hex("C7B5EB");
                var sky=f.Paint("WatchSky",2048,1024,(u,v)=>
                {
                    float lat=(v-.5f)*Mathf.PI, lon=(.5f-u)*Mathf.PI*2;
                    var d=new Vector3(Mathf.Cos(lat)*Mathf.Cos(lon),Mathf.Sin(lat),Mathf.Cos(lat)*Mathf.Sin(lon));
                    var source=WorldSky.SkyColor(d,moon);
                    var dusk=Color.Lerp(low,high,SS(-.04f,.42f,d.y));
                    var c=dusk*(.60f+source.maxColorComponent*1.42f);
                    float angle=Vector3.Angle(moon,d);
                    c+=halo*(Mathf.Exp(-angle/9)*.27f);
                    return Color.Lerp(c,halo*(.7f+.3f*source.maxColorComponent),SS(4.9f,4.6f,angle));
                });
                RenderSettings.skybox.SetTexture("_MainTex",sky);
                RenderSettings.skybox.SetFloat("_Rotation",0);
                RenderSettings.skybox.SetColor("_Tint",new Color(.5f,.5f,.5f,.5f));
                RenderSettings.ambientGroundColor=Hex("4D4437");
                RenderSettings.ambientEquatorColor=Hex("344754");
                RenderSettings.sun.shadowStrength=.63f;
                uint seed=3703;
                foreach (var (wick,size,friendly,courtBasket) in fires)
                {
                    string role=courtBasket?"CourtFire":"Fire";
                    var fx=f.Fx(DFO+"FX/FX_Fire_01",wick,size,Color.white,courtBasket ? .72f : 1f);
                    if (fx)
                    {
                        foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
                        {
                            ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                            ps.useAutoRandomSeed=false;
                            ps.randomSeed=++seed;
                            var over=ps.colorOverLifetime;
                            var gradient=new Gradient();
                            gradient.SetKeys(new[] {new GradientColorKey(Hex("FFF1BE"),0),
                                new GradientColorKey(Hex(friendly?"FFC15E":"FFB45B"),.72f),
                                new GradientColorKey(Hex("F1BA68"),1)},
                                new[] {new GradientAlphaKey(.94f,0),new GradientAlphaKey(.83f,.55f),new GradientAlphaKey(0,1)});
                            over.enabled=true; over.color=gradient;
                            var pr=ps.GetComponent<ParticleSystemRenderer>();
                            if (pr && pr.sharedMaterial && pr.sharedMaterial.HasProperty("_BaseColor"))
                            {
                                var src=pr.sharedMaterial;
                                if (!finishes.TryGetValue((src,role),out var fireMat))
                                {
                                    var copy=new Material(src);
                                    // The fort basket exposes the overlapping additive cards right down to the coals.
                                    var hdr=Mathf.Min(3f,src.GetColor("_BaseColor").maxColorComponent);
                                    copy.SetColor("_BaseColor",courtBasket ? new Color(1f,.43f,.085f,1) :
                                        new Color(hdr,hdr,hdr,1));
                                    fireMat=f.Asset(role+"_"+src.name,copy,".mat");
                                    finishes[(src,role)]=fireMat;
                                }
                                pr.sharedMaterial=fireMat;
                            }
                        }
                    }
                    bool raised=wick.y>1.05f || size>1.1f;
                    PointLight(f.lights,"Pale gold fire pool",wick+Vector3.up*(raised?1.35f:1.65f),
                        Hex(friendly?"FFD092":"FFE0AC"),raised ? 15 : 12,raised ? 50 : 30,false);
                }
            }
        }
    }
}
