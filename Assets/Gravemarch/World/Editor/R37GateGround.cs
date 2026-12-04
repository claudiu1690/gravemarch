using System.Collections.Generic;
using UnityEngine;
using static R35FieldKit;
using static WorldKit;

namespace Gravemarch.WorldEditor
{
    public static partial class R37Gate
    {
        static readonly Color Mud = Hex("503922"), Rut = Hex("35291D"), Straw = Hex("AA8553"),
            Loam = Hex("463426"), Spoil = Hex("78583B"), Ash = Hex("625044"), Char = Hex("302637"),
            Mortar = Hex("4C3D30"), SlabDark = Hex("96835B"), SlabLight = Hex("D1BD86"),
            YardDark = Hex("745943"), YardLight = Hex("A48B69"), Moss = Hex("575737");

        // Quarry blocks vary in footprint. Cache the seed positions and stone tones once
        // for the millions of ground samples. Indexing in world space also joins the tiles.
        static readonly Vector3[] flagSeeds = FlagSeeds();
        static Vector3[] FlagSeeds()
        {
            var rng=new System.Random(37031);
            var seeds=new Vector3[32*32];
            for (int i=0;i<seeds.Length;i++)
                seeds[i]=new Vector3(.13f+.74f*(float)rng.NextDouble(),.13f+.74f*(float)rng.NextDouble(),
                    (float)rng.NextDouble());
            return seeds;
        }

        static Color Flagstones(float x,float z,float patch,float grain,float wear,float fields)
        {
            float u=(x+(patch-.5f)*.24f+(grain-.5f)*.065f)/1.82f;
            float v=(z+(wear-.5f)*.27f)/1.34f;
            int col=Mathf.FloorToInt(u), row=Mathf.FloorToInt(v);
            float first=10, second=10, localX=0, localZ=0, tone=0;
            for (int j=-1;j<=1;j++)
            for (int i=-1;i<=1;i++)
            {
                var seed=flagSeeds[(((row+j)&31)<<5)+((col+i)&31)];
                float dx=u-(col+i+seed.x), dz=v-(row+j+seed.y);
                float distance=dx*dx+dz*dz;
                if (distance<first)
                {
                    second=first; first=distance; localX=dx; localZ=dz; tone=seed.z;
                }
                else if (distance<second) second=distance;
            }
            float joint=second-first;
            float traffic=SS(6.1f,2.3f,Mathf.Abs(x)+(fields-.5f)*2.8f)*SS(198,226,z);
            Color face=Color.Lerp(YardDark,YardLight,.15f+.56f*tone+.18f*wear+.11f*traffic);
            if (tone>.68f)
            {
                float direction=Mathf.Repeat(tone*13.4f,1)*2.6f-1.3f;
                float fracture=Mathf.Abs(localZ-localX*direction+.39f*Mathf.Abs(localX+.13f)+(wear-.5f)*.19f);
                face=Color.Lerp(face,Mortar,SS(.030f,.006f,fracture)*SS(-.21f,.12f,localX+wear*.23f)*.72f);
            }
            float moss=SS(.42f,.68f,fields+(wear-.5f)*.46f)*(1-.85f*traffic);
            var bed=Color.Lerp(Mortar,Moss,moss);
            face=Color.Lerp(face,bed,SS(.26f,.03f,joint)*moss*.62f);
            face=Color.Lerp(bed,face,SS(.009f,.079f+(grain-.5f)*.035f,joint));
            float stain=SS(.57f,.77f,fields+(patch-.5f)*.49f);
            return Color.Lerp(face,Ash,stain*(.45f-.24f*traffic));
        }

        static float Trench(float x,float z)
        {
            // The passable ditch wings end at the existing blockers. The excavation spreads beyond the rails.
            float outer=SS(18,30,Mathf.Abs(x));
            return SS(6.6f+2.8f*outer,4.35f+1.45f*outer,Mathf.Abs(z-DitchZ));
        }
        static float GroundY(float x,float z)
        {
            float flank=Mathf.Abs(x);
            // Flat benches carry the outer tent streets; the banks rise between the rows.
            float ridge=6.7f*SS(52,56,flank)+
                SS(68,82,flank)*(5+9*Mathf.PerlinNoise(38+x*.045f,90+z*.039f));
            float spoilBank=SS(2.4f,.4f,Mathf.Abs(flank-51-.55f*Mathf.Sin(z*.065f)))*1.65f;
            float rampart=SS(62,90,flank)*(7+6*Mathf.Sin(z*.063f+x*.05f));
            float bank=(ridge+spoilBank+rampart)*SS(6,32,Mathf.Abs(z-GateZ));
            // A closed ridge around the two caps and both flanks. The outer ground descends
            // behind the crest. Even looking horizontally from the road cannot reveal the tile ends.
            float dz=Mathf.Max(0, Mathf.Max(-z,z-248));
            float radius=Mathf.Sqrt(x*x+dz*dz);
            float broken=Mathf.PerlinNoise(48+x*.025f,33+z*.021f);
            float ledge=Mathf.Sin(x*.069f+z*.035f)+.5f*Mathf.Sin(z*.10f-x*.063f);
            float toe=SS(52+11*broken,78+5*ledge,radius)*(2+3*broken);
            float shelf=SS(79+8*ledge,105+6*ledge,radius)*(4+4*broken);
            float crest=SS(100+5*ledge,121+3*ledge,radius)*(16+5*broken+2*ledge);
            // Keep the original camp benches along the road. Behind the camp, roll them
            // into a lower approach with two irregular terraces before the distant crown.
            bank*=SS(-63,-21,z)*SS(326,273,z);
            float land=Mathf.Max(bank,toe+shelf+crest)-3.15f*Trench(x,z);
            return .008f+Mathf.Lerp(land,Mathf.Max(land,21),SS(102,123,radius))*SS(170,143,radius);
        }
        static float Pocket(float x, float z, float centre, float radius) =>
            SS(radius, radius - 1.5f, Mathf.Sqrt(x*x + (z-centre)*(z-centre)));

        // The cap meshes have eight-metre rows. Reuse the actual diagonal chosen by f.Grid.
        sealed class GroundSurvey
        {
            internal readonly List<(Rect bounds,int cols,int rows,Vector3[] vertices)> tiles=new();
            internal float Height(float x,float z)
            {
                foreach (var (r,cols,rows,vertices) in tiles)
                {
                    if (x<r.xMin || x>r.xMax || z<r.yMin || z>r.yMax) continue;
                    float u=(x-r.xMin)*cols/r.width, v=(z-r.yMin)*rows/r.height;
                    int col=Mathf.Min((int)u,cols-1), row=Mathf.Min((int)v,rows-1);
                    u-=col; v-=row;
                    int i=row*(cols+1)+col;
                    float sw=vertices[i].y, se=vertices[i+1].y, nw=vertices[i+cols+1].y, ne=vertices[i+cols+2].y;
                    return u+v<=1 ? sw+(se-sw)*u+(nw-sw)*v : ne+(nw-ne)*(1-u)+(se-ne)*(1-v);
                }
                throw new System.InvalidOperationException($"Ridge footprint outside the painted ground at {x}, {z}");
            }
        }
        static GroundSurvey Ground(R35FieldKit f,IEnumerable<(Vector2 centre,float radius)> scorchSites)
        {
            var survey=new GroundSurvey();
            // Index actual hearths by ten-metre strips for the five texture bakes.
            var strips=new List<(Vector2 centre,float radius)>[30];
            foreach (var site in scorchSites)
            {
                int low=Mathf.Max(0,Mathf.FloorToInt((site.centre.y-5+32)/10));
                int high=Mathf.Min(strips.Length-1,Mathf.FloorToInt((site.centre.y+5+32)/10));
                for (int i=low;i<=high;i++)
                    (strips[i]??=new List<(Vector2,float)>()).Add(site);
            }
            // Homogeneous world coordinates across the joins, including the detail normals.
            // A one-metre lattice cuts a transverse V-sided ditch into the visual ground.
            float lowestCrest=float.PositiveInfinity, highestEdge=float.NegativeInfinity;
            int crestVertices=0;
            void Tile(string name, float left, float south, int width, int length, int w, int h,
                int stepX=1, int stepZ=1)
            {
                var mesh = f.Grid(name, width/stepX, length/stepZ, (u,v) =>
                {
                    float x = left + u*width, z = south + v*length;
                    return At(x,z,GroundY(x,z));
                });
                var ground=f.PaintFloor(mesh, new Vector2(width,length), name, null, w,h,
                    (u,v) => {
                        float z=south+v*length;
                        return (Surface(left+u*width,z,strips[Mathf.Clamp((int)((z+32)/10),0,strips.Length-1)]),Color.black);
                    }, name+"Ground",
                    new Vector2(left,south)/6, generateMissingDetail:true);
                // Every triangle crossing the closed 133 m contour has all its vertices in
                // this band (the largest mesh step on the contour is eight metres).
                var vertices=mesh.vertices;
                survey.tiles.Add((new Rect(left,south,width,length),width/stepX,length/stepZ,vertices));
                foreach (var p in vertices)
                {
                    float dz=Mathf.Max(0,Mathf.Max(-p.z,p.z-248));
                    float radius=Mathf.Sqrt(p.x*p.x+dz*dz);
                    if (radius>=124 && radius<=142)
                    {
                        lowestCrest=Mathf.Min(lowestCrest,p.y);
                        crestVertices++;
                    }
                    if (Mathf.Abs(p.x)>247.9f || p.z < -183.9f || p.z > 419.9f)
                        highestEdge=Mathf.Max(highestEdge,p.y);
                }
                // The shared normal/albedo pair also contains fine blade strokes. Keep their contrast low.
                ground.DisableKeyword("_DETAIL_MULX2");
                ground.EnableKeyword("_DETAIL_SCALED");
                ground.SetFloat("_DetailAlbedoMapScale",.22f);
                ground.SetFloat("_DetailNormalMapScale",.16f);
            }
            for (int i=0; i<3; i++)
                Tile("Road"+i, -32, -32+100*i, 64,100, 2048,3072);
            Tile("WestEarth", -184,-32,152,300, 1024,2048);
            Tile("EastEarth", 32,-32,152,300, 1024,2048);
            foreach (int south in new[]{-184,268})
            {
                string end=south<0?"Approach":"BeyondKeep";
                Tile(end+"Road",-32,south,64,152,1536,3072,1,8);
                Tile(end+"West",-248,south,216,152,1024,1024,1,8);
                Tile(end+"East",32,south,216,152,1024,1024,1,8);
            }
            // Both longitudinal joins at x=+/-184 are on the low, level back of the ridge.
            Tile("WestHills",-248,-32,64,300,256,1024,8,6);
            Tile("EastHills",184,-32,64,300,256,1024,8,6);
            f.notes.Add($"R38 skyline: {crestVertices} crest vertices, minimum {lowestCrest:F2} m; outer edge maximum {highestEdge:F2} m; painted x [-248,248], z [-184,420].");
            if (crestVertices==0 || lowestCrest<20f || !float.IsFinite(highestEdge) || highestEdge>.1f)
                throw new System.InvalidOperationException("Gate perimeter does not hide the outer ground at maximum camera height.");
            return survey;
        }

        static Color Surface(float x,float z,List<(Vector2 centre,float radius)> scorchSites)
        {
            float grain = Mathf.PerlinNoise(82+x*2.7f, 411+z*2.7f);
            float patch = Mathf.PerlinNoise(106+x*.24f, 87+z*.17f);
            float wear = Mathf.PerlinNoise(141+x*.63f, 316+z*.38f);
            float lateral = Mathf.Abs(x);
            float camp = SS(30,43,z) * SS(118,108,z);
            float ash = SS(109,130,z) * SS(178,159,z);
            float yard = SS(161,175,z+(patch-.5f)*3) * SS(37,27,lateral)*SS(305,269,z);
            float engine = Pocket(x,z,EngineYard,16);
            float court = Pocket(x,z,GateCourt,15);
            float bend=-8f*SS(-13,-42,z);
            float lane = SS(5.85f,5.15f,Mathf.Abs(x-bend) + (patch-.5f)*.55f)*SS(-46,-34,z+(patch-.5f)*2f+(wear-.5f))*SS(284,267,z);
            float cartTrack=x-2.7f*Mathf.Sin((z-60)*.042f)+(wear-.5f)*.28f;
            float rut = SS(.42f,.13f,Mathf.Abs(Mathf.Abs(cartTrack)-1.22f));
            float branch=lateral-(7.8f+4.4f*Mathf.Sin((z-78)*.069f))+(patch-.5f)*.37f;
            float outerRut = SS(.34f,.10f,Mathf.Abs(Mathf.Abs(branch)-1.15f));
            float fields=Mathf.PerlinNoise(78+x*.068f,209+z*.047f);
            Color soil=Color.Lerp(Loam,Spoil,SS(.22f,.76f,fields));
            // Seams of exposed earth and rubble across the shelf faces, painted from the same umber palette.
            float endDistance=Mathf.Max(0,Mathf.Max(-z,z-248));
            float hillside=SS(55,98,Mathf.Sqrt(x*x+endDistance*endDistance));
            float seam=SS(.25f,.65f,Mathf.Abs(Mathf.Sin(x*.067f+z*.118f+fields*3.6f))+wear*.18f);
            soil=Color.Lerp(soil,Color.Lerp(Rut,Ash,seam),hillside*(.24f+.42f*fields));
            soil=Color.Lerp(soil,Mud,(1-SS(8,23,lateral))*.32f);
            float traffic=SS(19,6,lateral);
            float hollow=SS(.52f,.67f,fields+.52f*(patch-.5f)+.33f*(wear-.5f)+.13f*outerRut);
            soil=Color.Lerp(soil,Rut,hollow*(.46f+.38f*traffic));
            float fan=SS(20,3,Mathf.Abs(lateral-15)+(GateZ-z)*.20f+(fields-.5f)*6);
            soil=Color.Lerp(soil,Ash,ash*(.26f+.50f*fan));
            soil=Color.Lerp(soil,Char,ash*(.15f+.74f*fan)*SS(.25f,.7f,fields+.20f*patch));
            // Split straw catches on the dry rims of the trampled patches.
            float bedSide=Mathf.Abs(lateral-11.8f-3.4f*Mathf.Sin(z*.12f+x*.035f));
            float bedAlong=Mathf.Abs(Mathf.Repeat(z+(x<0?3:8),14)-7);
            float straw=SS(1.14f,.26f,bedSide*bedSide*.12f+bedAlong*bedAlong*.065f+(patch-.5f)*1.8f+(wear-.5f)*.64f);
            if (straw>0 && z<123)
            {
                float u=x*2.9f, v=z*3.3f;
                int col=Mathf.FloorToInt(u), row=Mathf.FloorToInt(v);
                var seed=flagSeeds[((row&31)<<5)+(col&31)];
                float dx=u-col-.30f-.4f*seed.x, dz=v-row-.30f-.4f*seed.y;
                float slope=(seed.z-.5f)*2.8f;
                float stem=SS(.13f,.035f,Mathf.Abs(dz-slope*dx))*SS(.38f,.22f,Mathf.Abs(dx));
                soil=Color.Lerp(soil,Straw,straw*(.13f+.70f*stem)*(1-.56f*hollow)*SS(123,110,z));
            }
            float track=SS(-12,3,z)*SS(129,112,z)*Mathf.Max(rut,outerRut)*(.45f+.45f*patch);
            soil=Color.Lerp(soil,Rut,track);
            float face=Slab(x+(grain-.5f)*.09f,z+(wear-.5f)*.11f,1.85f,.79f,.085f,out float tone);
            Color road=Color.Lerp(Mortar,Color.Lerp(SlabDark,SlabLight,tone),face);
            float buried=camp*(.59f+.39f*SS(.29f,.64f,fields+.27f*(wear-.5f)));
            Color surface=Color.Lerp(soil,road,lane*(1-buried)*(1-ash*.70f));
            float flags=Mathf.Max(yard,court*.72f);
            if (flags>0) surface=Color.Lerp(surface,Flagstones(x,z,patch,grain,wear,fields),flags);
            float storeX = lateral-23.9f, storeZ = Mathf.Min(Mathf.Abs(z-197.25f),Mathf.Abs(z-223.25f));
            float soot = SS(27,2,storeX*storeX + storeZ*storeZ + (wear-.5f)*7);
            surface = Color.Lerp(surface,Char,soot*.87f);
            float cut=Trench(x,z);
            surface=Color.Lerp(surface,Color.Lerp(Ash,Char,SS(.12f,.8f,cut)),cut*.93f);
            // Crushed stone and soot collect outside the swept fighting circles.
            float apron = Mathf.Max(engine,court);
            surface = Color.Lerp(surface,Ash,apron*(1-apron)*(.68f+.75f*patch));
            if (scorchSites!=null)
                foreach (var (centre,radius) in scorchSites)
                {
                    float dx=x-centre.x, dz=z-centre.y;
                    if (Mathf.Abs(dx)>4 || Mathf.Abs(dz)>5) continue;
                    // The ash drifts downwind, then gives way to blackened fuel at the rim.
                    float dist=(dx+.25f*dz)* (dx+.25f*dz)+.68f*(dz-.37f)*(dz-.37f);
                    float edge=dist/(radius*radius)+(wear-.5f)*.66f+(patch-.5f)*.75f;
                    surface=Color.Lerp(surface,Ash,SS(2.9f,.7f,edge)*.52f);
                    surface=Color.Lerp(surface,Char,SS(1.32f,.25f,edge)*.87f);
                }
            surface *= .77f + .25f*grain + .21f*patch;
            // Cool the exposed quarry stone. The dark soil, ash and wheel ruts keep their colour.
            float paving = SS(7f, 5f, Mathf.Abs(x-bend)) * SS(-46f, -34f, z) * SS(284f, 267f, z)
                * SS(.30f, .52f, surface.r);
            float stone = .42f * (.25f*surface.r + .60f*surface.g + .15f*surface.b);
            surface = Color.Lerp(surface, new Color(.97f*stone, stone, 1.03f*stone), paving);
            surface.a = 1;
            return surface;
        }
    }
}
