using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static WorldKit;

namespace Gravemarch.WorldEditor
{
    public static partial class R36Hall
    {
        // Each ledger is a single instanced mesh. Separate vertices around the bevels
        // give the cut brass, the stone lip and the sleeping figure their own highlights.
        sealed class CarvedLid
        {
            readonly List<Vector3> verts=new();
            readonly List<Vector2> uv=new();
            readonly List<int>[] faces={new(),new(),new(),new()};

            void Face(int material,params Vector3[] points)
            {
                int first=verts.Count;
                foreach(var p in points)
                {
                    verts.Add(p);
                    uv.Add(new Vector2(p.x/1.65f+.5f,p.z/2.85f+.5f));
                }
                for(int i=1;i+1<points.Length;i++)
                    faces[material].AddRange(new[]{first,first+i,first+i+1});
            }

            static Vector2[] Corners(float x,float z,float chamfer) => new[]{
                new Vector2(-x+chamfer,z),new Vector2(x-chamfer,z),new Vector2(x,z-chamfer),new Vector2(x,-z+chamfer),
                new Vector2(x-chamfer,-z),new Vector2(-x+chamfer,-z),new Vector2(-x,-z+chamfer),new Vector2(-x,z-chamfer)};

            static Vector3[] Level(IEnumerable<Vector2> outline,float y) =>
                outline.Select(p=>V(p.x,y,p.y)).ToArray();

            void Edge(int material,Vector3[] a,Vector3[] b)
            {
                for(int i=0;i<a.Length;i++)
                {
                    int j=(i+1)%a.Length;
                    Face(material,a[i],a[j],b[j],b[i]);
                }
            }

            // Domed convex cuts with a faceted central ridge. Outlines run clockwise
            // looking down the lid; the cap and lip both face up or out.
            void Relief(int mat,float x,float z,float bottom,float top,float width,float depth)
            {
                var outline=Corners(width,depth,Mathf.Min(width,depth)*.62f)
                    .Select(p=>p+new Vector2(x,z)).ToArray();
                var inner=outline.Select(p=>Vector2.Lerp(new Vector2(x,z),p,.77f)).ToArray();
                Edge(mat,Level(outline,bottom),Level(inner,top-.006f));
                var cap=Level(inner,top-.006f);
                for(int i=0;i<cap.Length;i++) Face(mat,V(x,top,z),cap[i],cap[(i+1)%cap.Length]);
            }

            void Kite(int material,float x,float z,float w,float d,float baseY,float apex)
            {
                var outline=Level(new[]{new Vector2(x,z+d),new Vector2(x+w,z),new Vector2(x,z-d),new Vector2(x-w,z)},baseY);
                for(int i=0;i<4;i++) Face(material,V(x,apex,z),outline[i],outline[(i+1)%4]);
            }

            internal Mesh Build(bool royal)
            {
                float w=royal ? .83f : .69f, d=royal ? 1.43f : 1.15f;
                Vector3[] Ring(float inset,float y)=>Level(Corners(w-inset,d-inset,.21f),y);
                var foot=Ring(0,.009f);
                var sill=Ring(0,.043f);
                var brass=Ring(.063f,.088f);
                var band=Ring(.14f,.088f);
                var bevel=Ring(.21f,.113f);
                var rebate=Ring(.245f,.081f);
                Edge(0,foot,sill); Edge(2,sill,brass); Edge(2,brass,band);
                Edge(1,band,bevel); Edge(0,bevel,rebate);
                Face(1,rebate);
                for(int sx=-1;sx<=1;sx+=2)
                for(int sz=-1;sz<=1;sz+=2)
                    Relief(3,sx*(w-.117f),sz*(d-.19f),.084f,.105f,.047f,.055f);
                if(royal)
                {
                    // Pillow, head and shoulders above the folded mantle; the sword
                    // lies down its axis with a short crossguard under the hands.
                    Relief(0,0,.71f,.082f,.11f,.32f,.35f);
                    Relief(3,0,.72f,.102f,.176f,.161f,.205f);
                    Relief(2,0,.90f,.145f,.183f,.195f,.064f);
                    Relief(3,0,.22f,.082f,.148f,.31f,.225f);
                    Kite(3,0,-.28f,.278f,.67f,.085f,.15f);
                    Kite(2,0,-.44f,.067f,.52f,.139f,.162f);
                    Relief(2,0,.015f,.147f,.165f,.19f,.04f);
                    foreach(int hand in new[]{-1,1})
                        Relief(3,hand*.095f,.14f,.143f,.176f,.086f,.067f);
                    foreach(int fold in new[]{-1,1})
                        Kite(1,fold*.185f,-.37f,.046f,.37f,.087f,.125f);
                }
                else
                {
                    // Heraldic memorial. A six-petal rosette sits on a recessed field.
                    Relief(0,0,.16f,.082f,.103f,.31f,.39f);
                    for(int petal=0;petal<6;petal++)
                    {
                        float angle=petal*Mathf.PI/3;
                        Kite(2,.16f*Mathf.Sin(angle),.16f+.19f*Mathf.Cos(angle),.073f,.105f,.105f,.132f);
                    }
                    Relief(3,0,.16f,.106f,.144f,.09f,.09f);
                    for(int line=0;line<3;line++)
                        Relief(2,0,-.4f-line*.088f,.0815f,.092f,.23f-.038f*line,.012f);
                }
                var mesh=new Mesh(); mesh.SetVertices(verts); mesh.SetUVs(0,uv);
                mesh.subMeshCount=faces.Length;
                for(int i=0;i<faces.Length;i++) mesh.SetTriangles(faces[i],i);
                mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                return Save(mesh,royal ? "CarvedRoyalLid.asset" : "HeraldicMemorial.asset");
            }
        }

        static Material LedgerFinish(string name,string pigment,float polish,float metal,Texture2D map=null)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor",Hex(pigment)); m.SetFloat("_Smoothness",polish); m.SetFloat("_Metallic",metal);
            if(map) m.SetTexture("_BaseMap",map);
            m.enableInstancing=true;
            return Save(m,name+".mat");
        }

        static void Ledgers()
        {
            var floor=Group(hall,"Carved floor slabs");
            var royal=new CarvedLid().Build(true);
            var memorial=new CarvedLid().Build(false);
            var deep=Hex("402443"); var high=Hex("685374"); var fleck=Hex("968096");
            var stone=Paint("LidStone",128,256,(i,j)=>
            {
                float u=(i+.5f)/128f,v=(j+.5f)/256f;
                float grain=Mathf.PerlinNoise(u*4+5,v*6+8);
                var c=Color.Lerp(deep,high,grain*.73f+v*.17f);
                float vein=Mathf.Abs(Mathf.Sin(v*15+u*5+grain*3.8f));
                return Color.Lerp(c,fleck,(1-SS(.025f,.14f,vein))*.4f);
            });
            var materials=new[]{LedgerFinish("LedgerUndercut","2F2338",.14f,.02f),
                LedgerFinish("LedgerMarble","FFFFFF",.22f,.03f,stone),
                LedgerFinish("LedgerBrass","9D8055",.33f,.30f),LedgerFinish("LedgerRelief","938092",.22f,.10f)};
            var royalMaterials=(Material[])materials.Clone();
            // Tint the panel's existing grain from its median #523959 toward #4A3848.
            royalMaterials[1]=LedgerFinish("RoyalLidMarble","E9FBD3",.22f,.03f,stone);
            void Place(string name,Mesh mesh,Vector3 location,Quaternion rotation)
            {
                var t=Group(floor,name); t.SetPositionAndRotation(location,rotation);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=t.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterials=mesh==royal ? royalMaterials : materials; r.shadowCastingMode=ShadowCastingMode.Off;
            }
            for(int i=0;i<markers.graveSpawns.Length;i++)
            {
                var at=markers.graveSpawns[i];
                Place("Royal ledger "+N(i+1),royal,at.position,at.rotation);
            }
            foreach(int side in new[]{-1,1})
            {
                Place("Chapel memorial",memorial,V(side*8.1f,0,9.0f),Quaternion.Euler(0,side*6,0));
                Place("Aisle memorial",memorial,V(side*9.7f,0,-8.8f),Quaternion.Euler(0,-side*9,0));
            }
            SpiltWax(floor);
            report.Add($"{markers.graveSpawns.Length} brass-edged ledger stones at the existing emergence markers (crest 0.183 m); 4 heraldic memorials. Existing grave fires and lights retained.");
        }

        static void SpiltWax(Transform floor)
        {
            var rnd=new System.Random(3602);
            float Range(float a,float b)=>Mathf.Lerp(a,b,(float)rnd.NextDouble());
            var verts=new List<Vector3>(); var uv=new List<Vector2>(); var tris=new List<int>();
            void Drop(float x,float z,float radius)
            {
                int start=verts.Count;
                verts.Add(V(x,.015f+radius*.13f,z)); uv.Add(new Vector2(.5f,.5f));
                const int sides=9;
                for(int n=0;n<sides;n++)
                {
                    float a=n*2*Mathf.PI/sides,r=radius*Range(.78f,1.12f);
                    float dx=Mathf.Sin(a),dz=Mathf.Cos(a);
                    verts.Add(V(x+dx*r,.008f,z+dz*r*.78f));
                    uv.Add(new Vector2(dx*.5f+.5f,dz*.5f+.5f));
                }
                for(int n=0;n<sides;n++) tris.AddRange(new[]{start,start+1+n,start+1+(n+1)%sides});
            }
            foreach(int side in new[]{-1,1})
            foreach(var spill in new[]{V(side*6.1f,0,-20.68f),V(side*14.2f,0,-21.27f),
                                      V(side*21.05f,0,-14.4f),V(side*20.94f,0,7.91f),V(side*12.6f,0,21.03f)})
            {
                Drop(spill.x,spill.z,Range(.14f,.24f));
                for(int j=0;j<7;j++) Drop(spill.x+Range(-.58f,.58f),spill.z+Range(-.65f,.65f),Range(.028f,.094f));
            }
            var wax=LedgerFinish("OldBeeswax","9B8673",.27f,.015f);
            MakeMesh(floor,"Candle wax",verts,uv,tris,wax);
        }
    }
}
