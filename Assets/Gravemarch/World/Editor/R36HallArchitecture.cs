using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static WorldKit;

namespace Gravemarch.WorldEditor
{
    public static partial class R36Hall
    {
        static readonly float[] bays = {-23,-15.2f,-7.8f,7.2f,14.3f,21.5f,28};
        static void Architecture()
        {
            var walls=Group(hall,"Long walls and broken cornices");
            var vault=Group(hall,"Roof remnants");
            var north=Group(hall,"Apse and Great Window");
            var gallery=Group(hall,"Arcades of the old kings");
            var doors=Group(hall,"Three open portals");
            var vaultMasonry=VaultMasonry();
            for (int side=-1;side<=1;side+=2)
            {
                float yaw=side*90f;
                // A fourteen-metre wall assembled in bays. Sills and cornices stop at the breaches.
                for (int j=0;j<10;j++)
                {
                    bool south=j<5;
                    float length=south ? 23.3f/5 : 25.3f/5;
                    float z=(south ? -31 : 7.7f)+(j%5+.5f)*length;
                    bool breach=j==1 || j==4 || j==8;
                    string style=breach ? "Wall_L_Damaged_"+N(1+(j+(side+1))%6) :
                        j%2==0 ? "Wall_L_Window_"+N(1+j%4) : "Wall_L_"+N(1+j%3);
                    float head=breach ? (j==4 ? 7.6f : 10.6f) : 13.55f;
                    Piece(walls,"Wall bay "+j,FB+style,V(31*side,-.15f,z),V(length+.04f,head+.15f,1.2f),yaw);
                    if (!breach) Piece(walls,"Wall cornice",FB+"Wall_L_Trim_"+N(1+j%4),V(31*side,head,z),V(length+.08f,.47f,1.5f),yaw);
                    Piece(walls,"Wall foot course",FB+"Wall_L_Trim_02",V(30.85f*side,-.03f,z),V(length,.48f,1.5f),yaw);
                    if (!breach)
                        Piece(walls,"Wall engaged shaft",FB+"L_Pillar_02",V(30.45f*side,0,z-length*.46f),
                              V(1.35f,13.5f,1.05f),yaw);
                }
                Portal(doors,V(31*side,0,0),yaw,false);
                Stairwell(doors,side,vaultMasonry);
                for (int i=0;i<bays.Length;i++)
                {
                    float z=bays[i];
                    bool broken=(side<0 && i==1) || (side>0 && i==5);
                    float h=broken ? (side<0 ? 4.8f : 6.3f) : 11.18f;
                    string shaft=broken ? "L_Pillar_Half_"+N(side<0 ? 1 : 2) : "L_Pillar_"+N(1+(i+(side+1)/2)%3);
                    Piece(gallery,"Octagonal plinth",FP+"Statue_Base_01",V(side*25.5f,0,z),V(2.55f,.65f,2.5f),yaw);
                    Piece(gallery,"Arcade shaft",FB+shaft,V(side*25.5f,.56f,z),V(2.05f,h-.56f,2.2f),yaw);
                    if (!broken)
                    {
                        Piece(gallery,"Leaf capital",FB+"L_Pillar_Top_01",V(side*25.5f,h-.12f,z),V(2.9f,.94f,2.8f),yaw);
                        Piece(vault,"Aisle tie",FB+"Rafters_"+N(i%2+1),V(side*28.15f,11.93f,z),
                              V(6.9f,.66f,2.4f),0,"Timber");
                    }
                    else
                        Piece(gallery,"Fallen carved drum",DB+"Ruin_Pillar_Broken_"+N(side<0 ? 1 : 3),
                              V(side*27.6f,.02f,z+1.65f),V(1.15f,1.25f,3.4f),16,"Stone",FB+"L_Pillar_Half_01",Quaternion.Euler(82,0,9));
                    if (i<6)
                        Piece(vault,"Splintered rafter",FB+"Rafters_Half_"+N(1+i%2),V(side*29.65f,12.95f,z+2.8f),
                              V(3.15f,.49f,1.52f),side>0 ? 0 : 180,"Timber");
                }
                // Buttressed outer turrets are behind the north corners, clear of the throne sightline.
                Piece(north,"North watchtower",FB+"Corner_Tower_"+N(side<0 ? 1 : 2),V(side*33.4f,-.1f,35.3f),V(7.3f,17.6f,7.5f),side<0 ? 0 : 90);
                for (int j=0;j<5;j++)
                {
                    float w=(31-5.5f)/5;
                    float x=side*(5.5f+(j+.5f)*w);
                    Piece(north,"Wall apse masonry",FB+"Wall_L_"+N(1+j%3),V(x,-.15f,33),V(w+.06f,13.75f,1.4f),180);
                    Piece(north,"Wall coping",FB+"Wall_L_Trim_"+N(1+j%4),V(x,13.57f,33),V(w+.10f,.49f,1.65f),180);
                    if (j==0 || j==3)
                        Piece(north,"Apse responds",FB+"L_Pillar_03",V(x-side*w*.45f,-.1f,32.32f),V(1.05f,14.3f,1.4f),180);
                    Piece(vault,"Apse roof timbers",FB+"Rafters_02",V(x,13.28f,31.3f),V(w,.53f,3.65f),0,"Timber");
                }
            }
            // The huge window FBX includes a separate pane. The unglazed frame sits on a real sill,
            // with no wall or former keep tower behind it. Its authored opening is ~79% of its width.
            Piece(north,"Wall under Great Window",FB+"Wall_L_02",V(0,-.15f,33),V(11,2.55f,1.4f),180);
            Piece(north,"Lower lancets",AB+"Wall_Window_Tall_Double_01",V(0,2.38f,33),V(11.05f,5.99f,1.4f),180,
                  "Carving",AB+"Wall_Window_Tall_Double_02");
            // The main petal in the stock rose is halfway up its wall mesh. A dais chest
            // ray meets this plane at 13.15 m. A low sill and a raised rose serve both views.
            // Thick tracery closes the oblique 38-degree light path even through a
            // face-on opening. Recess the thin carved screen into the full-depth jambs.
            Piece(north,"Great Window",AB+"Wall_Window_Huge_01",V(0,8.35f,33),V(11.05f,9.5f,.28f),180,
                  "Carving",AB+"Wall_Window_Huge_02");
            var southWall=Group(hall,"Ruined south entrance");
            for (int sign=-1;sign<=1;sign+=2)
            {
                for (int j=0;j<7;j++)
                {
                    float w=23.3f/7;
                    float x=sign*(7.7f+(j+.5f)*w);
                    string rubble=j==6 ? "Wall_L_Damaged_Double_"+N(sign<0 ? 1 : 3) : j%2==0 ? "Wall_L_Rubble_01" : "Wall_Rubble_Flat_"+N(1+j%2);
                    Piece(southWall,"South breach",FB+rubble,V(x,-.05f,-31),V(w+.05f,j==6 ? 2.65f : .64f+.14f*(j%3),1.38f),180);
                }
                // Broken returns at the jambs taper into loose stones on the hall side.
                Piece(southWall,"Broken jamb return",FB+"Wall_L_Rubble_01",V(sign*7.72f,-.04f,-30.06f),
                      V(4.3f,sign<0 ? 2.12f : 1.54f,1.96f),sign<0 ? 12 : 166,"SouthStone",FB+"Wall_Rubble_Flat_01");
                Piece(southWall,"Fallen jamb stones",DFO+"Environment/SM_Env_Rubble_Brick_"+N(sign<0 ? 2 : 3),
                      V(sign*6.48f,.008f,-28.65f),V(2.36f,.54f,1.57f),sign*23,"SouthStone",FB+"Wall_Rubble_Flat_02");
            }
            Portal(doors,V(0,0,-31),0,true);
            // The slatted rafters project a repeated tooth every few decimetres. Exclude
            // the source meshes before merging, otherwise their old silhouette still casts.
            foreach(var timbers in vault.GetComponentsInChildren<MeshRenderer>())
                timbers.shadowCastingMode=ShadowCastingMode.Off;
            report.Add("Slatted aisle ties, rafter stubs and apse roof timbers excluded before shadow merging; the solid masonry, shafts and rose still cast.");
            report.Add("14 shafts at x +/-25.5. Stations straddle the E/W stairs; 2 broken shafts. South gate uses the open arch mesh (gate prefab has a portcullis).");
        }

        static void Portal(Transform group,Vector3 centre,float yaw,bool south)
        {
            float baseY=-7.55f;
            Piece(group,"Open arch",FB+"Wall_L_Arch_01",centre+Vector3.up*baseY,
                  V(15.4f,south ? 16.3f : 20.9f,1.5f),yaw,south ? "SouthStone" : "Carving");
            var rotation=Quaternion.Euler(0,yaw,0);
            foreach (int side in new[]{-1,1})
            {
                var p=centre+rotation*V(side*5.45f,-6.46f,-1.45f);
                Piece(group,"Open oak leaf",FB+"Door_Large_"+N(south ? 2 : 1),p,
                      V(3.1f,south ? 11.4f : 12.6f,.29f),yaw+side*86,"Timber",FB+"Door_Large_01");
            }
        }

        static void Stairwell(Transform doors,int side,Material masonry)
        {
            var passage=Group(doors,side>0 ? "East stairwell" : "West stairwell");
            float yaw=90*side;
            var turn=Quaternion.Euler(0,yaw,0);
            Piece(passage,"Lower stair return",FB+"Wall_L_02",turn*V(0,-8.3f,42.55f),
                  V(11.7f,14.5f,1.2f),yaw,"Undercroft",FB+"Wall_L_01");
            foreach(int flank in new[]{-1,1})
                Piece(passage,"Stair cheek",FB+"Wall_L_02",turn*V(flank*4.55f,-8.27f,26.61f),
                      V(8.25f,8.30f,.63f),yaw+90,"Undercroft",FB+"Wall_L_01");
            // Inward-facing stone shell in passage coordinates (+z descends the stair).
            // It starts within the original portal and continues past the landing.
            var verts=new List<Vector3>(); var uv=new List<Vector2>(); var tris=new List<int>();
            const int segments=12;
            for(int row=0;row<2;row++)
            {
                float depth=row==0 ? 30.65f : 42.15f;
                float spring=row==0 ? 2.15f : .45f;
                float distance=0; Vector3 last=default;
                for(int i=-1;i<=segments+1;i++)
                {
                    float theta=Mathf.Clamp01(i/(float)segments)*Mathf.PI;
                    float h=i<0 || i>segments ? -8.3f : spring+5.15f*Mathf.Sin(theta);
                    var p=V(-5.35f*Mathf.Cos(theta),h,depth);
                    if(i>-1) distance+=Vector3.Distance(last,p);
                    last=p; verts.Add(p);uv.Add(new Vector2(depth/4.5f,distance/4.5f));
                }
            }
            int stride=segments+3;
            for(int i=0;i<stride-1;i++) tris.AddRange(new[]{i,i+1,i+1+stride,i,i+1+stride,i+stride});
            // Close the rear behind the landing arch with a solid tympanum. A prefab
            // can have an arrow slit; this lining covers every ray through the portal.
            int fan=verts.Count;
            verts.Add(V(0,-4,42.15f)); uv.Add(new Vector2(0,-4/4.5f));
            for(int i=0;i<stride;i++)
            {
                var p=verts[stride+i];
                verts.Add(p); uv.Add(new Vector2(p.x,p.y)/4.5f);
            }
            for(int i=0;i<stride;i++) tris.AddRange(new[]{fan,fan+1+i,fan+1+(i+1)%stride});
            // Fill the spandrels just behind the old arch. The silhouette remains
            // enclosed even when a shoulder camera looks up into the arch crown.
            void Spandrel(Vector3 a,Vector3 b)
            {
                int k=verts.Count;
                foreach(var p in new[]{a,V(a.x,13.21f,a.z),V(b.x,13.21f,b.z),b})
                {
                    verts.Add(p);uv.Add(new Vector2(p.x,p.y)/4.5f);
                }
                tris.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            const float portalDepth=31.81f;
            float depthFraction=Mathf.InverseLerp(30.65f,42.15f,portalDepth);
            for(int i=1;i<stride-2;i++)
                Spandrel(Vector3.Lerp(verts[i],verts[stride+i],depthFraction),
                         Vector3.Lerp(verts[i+1],verts[stride+i+1],depthFraction));
            Spandrel(V(-7.52f,-8.3f,portalDepth),V(-5.35f,-8.3f,portalDepth));
            Spandrel(V(5.35f,-8.3f,portalDepth),V(7.52f,-8.3f,portalDepth));
            var vault=MakeMesh(passage,"Undercroft vault",verts,uv,tris,masonry);
            vault.transform.rotation=turn;
            // The ceiling rises into view through the portal. The terminal door and
            // warm sconces lead the eye down the flight and show where the stair turns.
            Piece(passage,"Landing arch",FB+"Wall_L_Arch_01",turn*V(0,-7.65f,41.57f),
                  V(8.45f,11.4f,.75f),yaw,"Undercroft");
            Piece(passage,"Underkeep door",FB+"Door_Large_01",turn*V(0,-7.56f,41.88f),
                  V(4.5f,7.45f,.22f),yaw,"Timber",FB+"Door_Large_02");
            for(int i=0;i<2;i++)
            {
                float lateral=i==0 ? -4.9f : 4.9f;
                var p=turn*V(lateral,i==0 ? .22f : -4.3f,i==0 ? 32.2f : 37.7f);
                Piece(passage,"Stairwell sconce",FP+"Torch_04",p,V(.55f,1.08f,.55f),yaw+(i==0 ? 90 : -90),"Bronze",FP+"Torch_03");
                Fire(passage,"FX_Fire_01",p+Vector3.up*1.03f,.34f);
                Practical(passage,"Light_Stairwell",p+Vector3.up*1.1f+turn*Vector3.right*(-Mathf.Sign(lateral)*.6f),
                          "FFD18B",9,17);
            }
        }

        static void Aisles()
        {
            var floors=Group(hall,"Aisle flagstones");
            int tile=0;
            void Tiles(float x0,float x1,float z0,float z1,int cols,int rows)
            {
                float dx=(x1-x0)/cols,dz=(z1-z0)/rows;
                for(int row=0;row<rows;row++)
                for(int col=0;col<cols;col++,tile++)
                {
                    bool worn=tile%13==4 || tile%19==11;
                    string type=worn ? "Floor_Damaged_"+N(1+tile%2) : "Floor_Tile_"+N(1+(tile+row)%4);
                    Piece(floors,"Aisle flag",FB+type,V(x0+(col+.5f)*dx,-.32f,z0+(row+.5f)*dz),
                          V(dx+.012f,.31f,dz+.012f),tile%2*180,"Paving",FB+"Floor_Tile_01");
                }
            }
            for (int s=-1;s<=1;s+=2)
            {
                float x0=s<0 ? -31.5f : 22.5f, x1=s<0 ? -22.5f : 31.5f;
                Tiles(x0,x1,-31.5f,-4.85f,3,9); Tiles(x0,x1,4.85f,33.5f,3,10);
                Tiles(s<0 ? -22.5f : 4.85f,s<0 ? -4.85f : 22.5f,-31.5f,-22.5f,6,3);
            }
            Tiles(-22.5f,22.5f,22.5f,33.5f,15,4);
            CornerFlags(floors);
            var kings=Group(hall,"Effigies of the dead court");
            var votives=Group(hall,"Candles and chandeliers");
            var dress=Group(hall,"Last feast and court burials");
            int candle=0,torch=0;
            foreach(int s in new[]{-1,1})
            {
                float face=-90*s;
                for(int i=0;i<7;i++,candle++)
                {
                    float z=bays[i];
                    float x=23.32f*s;
                    string path=i%2==0 ? FP+"Candle_Stand_"+N(i%3+1) : AP+"Candelabra_"+N(i%3+1);
                    Piece(votives,"Votive stand",path,V(x,.015f,z+.5f),V(.9f,1.48f,.9f),face,"Bronze",FP+"Candle_Stand_01");
                    Practical(votives,candle%4==0 ? "R35_Dress_Lamplight" : "Light_Bowl",
                              V(x-s*.60f,1.92f,z+.5f),"FFCA80",9.5f,21f);
                    Fire(votives,"Flame_Bowl",V(x,1.45f,z+.5f),.19f);
                    if (candle%2==0)
                    {
                        float ty=(s<0 && i==1 || s>0 && i==5) ? 3.5f : 5.55f;
                        Piece(votives,"Sconce",FP+"Torch_"+N(3+torch%4),V(24.46f*s,ty,z),V(.53f,1.05f,.65f),face,"Bronze",FP+"Torch_03");
                        Fire(votives,"FX_Fire_01",V(24.35f*s,ty+1,z),.31f);
                        Practical(votives,"Light_Wall",V(24.05f*s,ty+1,z),"FFCA80",7.5f,2f);
                        torch++;
                    }
                }
                // Flank the south ward so the first game camera picks up two broken
                // pools of candlelight. Keep all furniture beyond the protected stone.
                foreach(var foot in new[]{V(s*5.95f,.01f,-23.13f),V(s*14.4f,.01f,-23.15f),V(s*12.8f,.01f,23.15f)})
                {
                    Piece(votives,"Processional candelabrum",AP+"Candelabra_02",foot,V(1.12f,1.64f,1.04f),
                          s*12,"Bronze",FP+"Candle_Stand_01");
                    Fire(votives,"Flame_Bowl",foot+Vector3.up*1.59f,.18f);
                    var inward=foot.z<0 ? Vector3.forward : Vector3.back;
                    Practical(votives,"Light_Bowl",foot+Vector3.up*1.94f+inward*.95f,"FFD18B",9.6f,24f);
                }
                float[] zKings={-26.4f,-19.1f,-11.6f,10.8f,24.9f};
                string[] royals={AP+"Statue_People_01",AP+"Statue_People_Damaged_02",FP+"Statue_02",
                                 AP+"Statue_People_03",FP+"Statue_04_Damaged_01"};
                for (int i=0;i<5;i++)
                {
                    float z=zKings[i],x=s*26.05f;
                    Piece(kings,"Carved socle",FP+"Statue_Base_01",V(x,0,z),V(2.45f,1.03f,2.25f),face);
                    Piece(kings,"Ancestor effigy",royals[(i+(s+1))%5],V(x,1,z),V(1.85f,i==1 ? 2.65f : 3.55f,1.72f),face,"Carving",FP+"Statue_01");
                }
                for(int i=0;i<3;i++)
                {
                    float z=bays[i*2];
                    Piece(votives,"Suspension chain",FP+"Chain_"+N(5+i),V(s*28.12f,8.35f,z),V(.22f,3.75f,.22f),0,"Bronze",FP+"Chain_05");
                    Piece(votives,"Candle crown",FP+"Chandelier_01",V(s*28.12f,6.3f,z),V(2.82f,2.12f,2.82f),i*17,"Bronze",AP+"Chandelier_01");
                    Practical(votives,"Light_Landing_"+(2*i+(i==2 ? 2 : 0)),V(s*28.12f,6.45f,z),"FFD18B",14,2.4f);
                }
                Piece(dress,"Fallen candle crown",FP+"Chandelier_01_Damaged_01",V(28.15f*s,.02f,s<0 ? 10 : -8.8f),
                      V(2.5f,.84f,2.1f),24,"Bronze",FP+"Chandelier_01");
                for(int j=0;j<4;j++)
                {
                    float z=new[]{-25.5f,-12.6f,10.7f,25.2f}[j];
                    string path=j==1 ? DP+"Banner_Damaged_"+N(s<0 ? 1 : 4) : FP+"Banner_"+N(1+(j+(s+1))%5);
                    Piece(dress,"Court hanging",path,V(30.22f*s,4.4f,z),V(2.32f,6.15f,.56f),face,"Livery",FP+"Banner_05");
                }
                float feast=s<0 ? -17.8f : 17.7f;
                Piece(dress,"Abandoned board",FP+(s<0 ? "Table_01_Damaged_01" : "Table_02"),V(s*28.9f,.02f,feast),
                      V(1.6f,1.03f,3.55f),s*8,"Timber",FP+"Table_02",s>0 ? Quaternion.Euler(0,0,76) : (Quaternion?)null);
                for(int j=0;j<3;j++)
                    Piece(dress,"Feast chair",FP+(j==0 ? "Chair_01_Damaged_01" : "Chair_"+N(3+j)),
                          V(s*(j==1 ? 30 : 27.6f),.02f,feast+j-1),V(.74f,j==0 ? .52f : 1.28f,.8f),
                          face+j*29,"Timber",FP+"Chair_03");
                Piece(dress,"Feast bench",FP+"Bench_01",V(29.5f*s,0,feast+2.5f),V(1.86f,.65f,.63f),s*26,"Timber",FP+"Chair_03");
                for(int j=0;j<3;j++)
                {
                    float z=(s<0 ? 1 : -1)*(12+j*5.9f);
                    Piece(dress,"Court sarcophagus",FP+(j==1 ? "Coffin_01_Damaged_01" : "Coffin_01"),
                          V(29.45f*s,0,z),V(1.02f,.91f,2.51f),j*9,"Timber",FP+"Coffin_01");
                    Piece(dress,"Ossuary remains",FP+(j==0 ? "Bone_Pile_01" : "Skull_Pile_"+N(j)),V(28.45f*s,.02f,z+.7f),
                          V(.9f,.32f,.78f),j*31,"Carving",FP+"Bone_Pile_01");
                }
                for(int j=0;j<5;j++)
                {
                    float z=new[]{-28.3f,-20.8f,-6.15f,19.9f,29.7f}[j];
                    Piece(dress,"Roof fall",j%2==0 ? FB+"Floor_Destroyed_"+N(1+j%3) : FB+"Rafters_Half_01",
                          V(s*27.8f,.015f,z),V(2.3f,.35f,1.8f),j*23,j%2==1 ? "Timber" : "Stone");
                    Piece(dress,"Scattered bricks",DFO+"Environment/SM_Env_Rubble_Brick_"+N(1+j%4),V(s*29.65f,.01f,z+.55f),
                          V(1.42f,.34f,1.12f),j*27,"Stone",FB+"Wall_Rubble_Flat_01");
                }
            }
        }

        static void ThroneEnd(Transform field)
        {
            var apse=Group(hall,"Royal seat");
            // Bridge the old gap into the bailey behind the dais. These stones start
            // beyond the original north blocker and meet the front of the pedestal.
            for(int i=0;i<4;i++)
                Piece(apse,"Royal landing",FB+"Floor_Tile_"+N(i+1),V((i-1.5f)*2.26f,.01f,23.86f),
                      V(2.265f,.985f,2.705f),0,"Paving",FB+"Floor_Tile_01");
            var chair=field.Find("Props/SM_Prop_Throne_01").gameObject;
            FitHeight(chair,4.5f);
            var b=DrawnBounds(chair);
            chair.transform.position+=markers.throne.position-V(b.center.x,b.min.y,b.center.z);
            foreach (int s in new[]{-1,1})
            {
                Piece(apse,"Royal plinth",FP+"Statue_Base_01",V(7.55f*s,0,27.7f),V(2.9f,1.1f,2.72f),180);
                Piece(apse,"Apse effigy",FP+"Statue_"+N(s<0 ? 1 : 3),V(7.55f*s,1.07f,27.7f),
                      V(2.48f,4.05f,2.2f),180+s*8,"Carving",FP+"Statue_01");
                Piece(apse,"Royal brazier",FP+"Brazier_03",V(3.62f*s,0,25.6f),V(1.24f,2.44f,1.24f),0,"Bronze",FP+"Brazier_04");
                Fire(apse,"ThroneFlame",V(3.62f*s,2.37f,25.6f),.72f);
                Practical(apse,"Light_Throne",V(3.62f*s,3.05f,25.2f),"FFD18B",10,2.6f);
                Piece(apse,"Apse standard",FP+"Banner_"+N(s<0 ? 2 : 5),V(7.35f*s,4.78f,32.08f),
                      V(2.88f,8,.57f),180,"Livery",FP+"Banner_01");
            }
            var dust=Put(Resolve(DFA+"FX/FX_Dust_Spots_01",DFA+"FX/FX_Fireflies_01"),apse,V(0,4.2f,23),0,1,false,true);
            TintParticles(dust,Hex("CFE0FF"),.25f);
            foreach (var ps in dust.GetComponentsInChildren<ParticleSystem>())
            {
                var main=ps.main; main.maxParticles=36;
                var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Box; shape.scale=V(6,4,9);
            }
        }

        static void Fire(Transform group,string name,Vector3 position,float scale)
        {
            var fx=Put(Resolve(DFO+"FX/FX_Fire_01",DFA+"FX/FX_Fire_01"),group,position,0,scale,false,true);
            fx.name=name;
            TintParticles(fx,Hex("FFE3AD"));
            foreach(var r in fx.GetComponentsInChildren<ParticleSystemRenderer>(true))
                r.sharedMaterials=r.sharedMaterials.Select(m=>FlameFinish(m)).ToArray();
        }
        static void Practical(Transform parent,string name,Vector3 p,string color,float range,float power)
            => PointLight(parent,name,p,Hex(color),range,power,false);

        static void Lighting(Transform field)
        {
            var rig=field.Find("Lighting");
            var moon=rig.Find("Moon").GetComponent<Light>();
            moon.color=Hex("B1C9E3"); moon.intensity=1.75f; moon.shadows=LightShadows.Soft;
            moon.transform.rotation=Quaternion.Euler(38,172,0); RenderSettings.sun=moon;
            void Fill(string name,string color,float power)
            {
                var l=rig.Find(name).GetComponent<Light>(); l.color=Hex(color); l.intensity=power; l.shadows=LightShadows.None;
            }
            Fill("WightRim","83BBD7",.39f); Fill("EmberFill","F1BD7A",.27f);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=Hex("3E5382"); RenderSettings.ambientEquatorColor=Hex("4A3A52");
            RenderSettings.ambientGroundColor=Hex("2A2030");
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogColor=Hex("36496C"); RenderSettings.fogStartDistance=70; RenderSettings.fogEndDistance=239;
            RenderSettings.skybox=NightSky();
        }
    }
}
