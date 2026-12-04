using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static partial class R35Scenery
    {
        // All raster edits run on private CPU copies of immutable source PNGs. Source import settings stay intact.
        // Preserve the hand-painted UVs, route pockets and complete source resolution, including the stone joints.
        static Texture2D PaintTexture(string key, Texture2D source, string recipe, Func<int,int,Func<int,int,Color32,Color32>> brushFactory)
        {
            string src = AssetDatabase.GetAssetPath(source);
            if (!src.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Expected source PNG: " + src);
            string path = Folder + key + ".png";
            string stamp = "r35.1.5/" + recipe + "/" + AssetDatabase.GetAssetDependencyHash(src);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer && importer.userData == stamp) return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var pixels = new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            try
            {
                if (!ImageConversion.LoadImage(pixels,File.ReadAllBytes(src))) throw new IOException("Cannot decode " + src);
                int w = pixels.width, h = pixels.height;
                var data = pixels.GetPixels32();
                var paint = brushFactory(w,h);
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) data[y*w+x] = paint(x,y,data[y*w+x]);
                pixels.SetPixels32(data); pixels.Apply(false);
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(pixels); }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var original = (TextureImporter)AssetImporter.GetAtPath(src);
            importer.sRGBTexture = original.sRGBTexture; importer.alphaSource = original.alphaSource; importer.npotScale=original.npotScale;
            importer.alphaIsTransparency = original.alphaIsTransparency; importer.mipmapEnabled = original.mipmapEnabled;
            importer.wrapModeU = original.wrapModeU; importer.wrapModeV = original.wrapModeV;
            importer.filterMode = original.filterMode; importer.anisoLevel = original.anisoLevel;
            importer.maxTextureSize = original.maxTextureSize; importer.textureCompression = original.textureCompression;
            // Round 35 Core A (texture size): cap the painted copies like GMCoreBuildR35.CapSceneryTextures (2048, flames 1024, normal compression).
            importer.maxTextureSize = Mathf.Min(importer.maxTextureSize, path.Contains("Flame") ? 1024 : 2048); importer.textureCompression = TextureImporterCompression.Compressed;
            importer.userData = stamp; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Signed distance on the same one-metre grid used by MarchBuilder. Route_01..09 are only read.
        internal sealed class Road
        {
            const int Width = 172;
            readonly float[] distance;
            readonly float[] centreX;
            readonly int rows;
            public readonly float extentZ;
            public Road(Vector2[] stops)
            {
                extentZ = stops[8].y + 50 + 34;
                rows = Mathf.CeilToInt(extentZ)+2; distance = new float[rows*Width];
                var curve = new Vector2[65];
                for (int i=0; i<8; i++)
                {
                    var a=stops[Mathf.Max(0,i-1)]; var b=stops[i]; var c=stops[i+1]; var d=stops[Mathf.Min(8,i+2)];
                    for (int j=0;j<8;j++)
                    {
                        float t=j/8f;
                        curve[i*8+j]=.5f*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);
                    }
                }
                curve[64]=stops[8];
                centreX=new float[rows];
                int segment=1;
                for(int z=0;z<rows;z++)
                {
                    float worldZ=z-34;
                    while(segment<64 && worldZ>curve[segment].y) segment++;
                    var a=curve[segment-1]; var b=curve[segment];
                    centreX[z]=Mathf.Lerp(a.x,b.x,Mathf.InverseLerp(a.y,b.y,worldZ));
                }
                for (int z=0; z<rows; z++)
                for (int x=0; x<Width; x++)
                {
                    var p=new Vector2(x-85,z-34); float sq=float.MaxValue;
                    for (int i=1;i<curve.Length;i++)
                    {
                        var start=curve[i-1]; var dir=curve[i]-start;
                        float t=Mathf.Clamp01(Vector2.Dot(p-start,dir)/Mathf.Max(.0001f,dir.sqrMagnitude));
                        sq=Mathf.Min(sq,(p-start-dir*t).sqrMagnitude);
                    }
                    float edge=Mathf.Sqrt(sq)-5.5f;
                    edge=Mathf.Min(edge,Vector2.Distance(p,stops[0])-10,Vector2.Distance(p,stops[3])-13);
                    distance[z*Width+x]=Mathf.Min(edge,Vector2.Distance(p,stops[6])-12,Vector2.Distance(p,stops[8])-17);
                }
            }
            public float Edge(float x,float z)
            {
                float u=Mathf.Clamp(x+85,0,Width-1.001f), v=Mathf.Clamp(z+34,0,rows-1.001f);
                int i=(int)v*Width+(int)u; float t=u-(int)u;
                return Mathf.Lerp(Mathf.Lerp(distance[i],distance[i+1],t),Mathf.Lerp(distance[i+Width],distance[i+Width+1],t),v-(int)v);
            }
            public float CentreX(float z)
            {
                float row=Mathf.Clamp(z+34,0,rows-1.001f);
                return Mathf.Lerp(centreX[(int)row],centreX[(int)row+1],row-(int)row);
            }
        }

        static Color Tone(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        static float Noise(float x, float z) => Mathf.PerlinNoise(x+173.3f,z+347.2f);
        static float Fade(float a,float b,float x) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        static float Luma(Color c) => c.r*.24f+c.g*.63f+c.b*.13f;

        static Texture2D GroundPaint(Site s,Texture2D source,bool final,PracticalFootprints footprints)
        {
            bool march=s.March;
            string key=s.field.ToString();
            var stops = march ? s.Stops : null;
            if (march && stops.Length!=9) throw new InvalidOperationException("Expected nine authored March route stops");
            string routeStamp = march ? string.Join("/", stops.Select(p => FormattableString.Invariant($"{p.x:R},{p.y:R}"))) : "";
            string recipe=final ? "final-ground-v6/"+key+"/"+footprints?.stamp : "worn-ground-v5/"+key+routeStamp;
            if (s.field == Field.Rimewatch) recipe += "/packed-snow-v1";
            return PaintTexture("R35_"+key+(final ? "_FinalGround" : "_Ground"),source,recipe,(w,h)=>
            {
                var road=march ? s.Road : null;
                float span=s.Cemetery ? 220 : s.Terrace ? 50 : 200;
                float dx=(march ? 170 : span)/w, dz=(march ? road.extentZ : span)/h;
                float x0=march ? -85 : -span/2, z0=march ? -34 : -span/2;
                bool title=s.field==Field.Title_WightGate;
                float[] pathX=null;
                if(s.Cemetery || march)
                {
                    pathX=new float[h];
                    for(int i=0;i<h;i++)
                    {
                        float z=z0+(i+.5f)*dz;
                        pathX[i]=march ? road.CentreX(z) : 1.1f*Mathf.Sin(z*.11f)+.5f*Mathf.Sin(z*.31f+1.3f);
                    }
                }
                return (col,row,raw)=>
                {
                    float x=x0+(col+.5f)*dx, z=z0+(row+.5f)*dz;
                    float broad=Noise(x*.062f,z*.048f), grain=Noise(x*.67f,z*.72f);
                    Color src=raw, c;
                    if (march)
                    {
                        float edge = road.Edge(x,z);
                        c = MarchPaint(s.field,x,z,edge,x-pathX[row],broad,grain,src);
                        if (s.field == Field.Rimewatch) c = PackedSnow((Color32)c, edge);
                    }
                    else if (s.Terrace) c=DeckPaint(s.field==Field.PaleKeep,x,z,broad,grain,src,footprints);
                    else if (s.Cemetery)
                    {
                        // Use the original grass/earth boundary. Moss gathers in broad beds at the
                        // plots and the walls; compressed turf follows the winding central footpath.
                        float green=Fade(.003f,.055f,src.g-Mathf.Max(src.r,src.b));
                        float wall=Fade(16,36,Mathf.Max(Mathf.Abs(x),Mathf.Abs(z)));
                        float shoulder=(1-Fade(2,4.6f,Mathf.Abs(x-pathX[row])))*(1-Fade(31,37,Mathf.Abs(z)));
                        Color meadow=Color.Lerp(title ? Tone(0x174932) : Tone(0x0C3226),
                                                title ? Tone(0x455D29) : Tone(0x314023),Fade(.30f,.70f,broad));
                        meadow=Color.Lerp(meadow,title ? Tone(0x655128) : Tone(0x4F4225),shoulder*.58f);
                        meadow*=(1-wall*(title ? .10f : .23f))*(.96f+.06f*grain);
                        float coolStone=Fade(-.015f,.05f,src.b-src.r);
                        Color pathStone=title ? Tone(0x4D7183) : Tone(0x48929A);
                        if(final)
                        {
                            float causeway=Fade(13,16,z)*(1-Fade(4.4f,5.1f,Mathf.Abs(x)+(grain-.5f)*1.5f));
                            pathStone=Color.Lerp(pathStone,Tone(0x417F85),causeway);
                        }
                        Color earth=Color.Lerp(title ? Tone(0x77582F) : Tone(0x513A21),pathStone,coolStone)*(.30f+2.42f*Luma(src));
                        c=Color.Lerp(earth,meadow,.96f*green);
                        if(!title)
                        {
                            float track=shoulder*(1-Fade(12.5f,15,z))*(1-coolStone);
                            Color tread=Color.Lerp(Tone(0x203E40),Tone(0x355453),broad)*(.96f+.07f*grain);
                            c=Color.Lerp(c,tread,track*.63f);
                            // Walked earth around the three pairs of north braziers and the
                            // grave lantern keeps their gold bounce off the saturated turf.
                            float ax=Mathf.Abs(x);
                            float side=ax-6.5f, along=Mathf.Min(Mathf.Abs(z-17),Mathf.Abs(z-25));
                            float bowl=Mathf.Min(side*side+along*along,(ax-6)*(ax-6)+(z-32.6f)*(z-32.6f));
                            float lantern=(x+5.8f)*(x+5.8f)+(z+4.3f)*(z+4.3f);
                            float bare=1-Fade(.40f,5.3f,Mathf.Min(bowl,lantern)*(.90f+.2f*grain));
                            c=Color.Lerp(c,Tone(0x694A28)*(.93f+.12f*grain),bare*.80f);
                            // Damp ground on the sheltered side of the central burial court.
                            float damp=(1-Fade(-9,12,z))*(1-Fade(12,30,Mathf.Abs(x)))*Fade(-32,-19,z);
                            c*=1-.22f*damp;
                        }
                    }
                    else
                    {
                        float tz=Mathf.Clamp(z,-40,40);
                        float track=Mathf.Abs(x+.60f*tz-7*Mathf.Sin(tz*.09f)+6)*.86f;
                        float peat=Fade(.30f,.57f,Noise(x*.067f+3,z*.14f));
                        Color turf=Color.Lerp(Tone(0x665735),Tone(0xA98944),Fade(.26f,.75f,broad));
                        c=Color.Lerp(turf,Tone(0x346545),peat*.96f);
                        float crown=Mathf.Sqrt(x*x+(z-4)*(z-4));
                        c=Color.Lerp(c,Tone(0x655338),(1-Fade(3,8,crown))*.72f);
                        float gravel=1-Fade(1.65f,3.15f,track+(grain-.5f)*.94f);
                        Color trail=Color.Lerp(Tone(0x80653D),Tone(0xB09360),broad);
                        trail*=1-.22f*(1-Fade(.10f,.42f,Mathf.Abs(track-.92f)));
                        c=Color.Lerp(c,trail,gravel)*(.86f+.21f*grain+.08f*Luma(src));
                    }
                    c.a=1; return (Color32)c;
                };
            });
        }

        static Color PackedSnow(Color paint, float edge)
        {
            // Frost lifts the dark paving. Compress the bright drifts on the ten-metre
            // fighting shelf so a bone torso still separates from the ground at its feet.
            float value = Luma(paint);
            float packed = Mathf.Min(value, .22f) + .12f * Mathf.Max(0, value - .22f);
            var frost = new Color(packed + .10f, packed + .075f, packed + .045f);
            frost += .15f * (paint - new Color(value, value, value));
            return Color.Lerp(frost, paint, Fade(10f, 18f, edge));
        }

        static Color MarchPaint(Field f,float x,float z,float edge,float across,float broad,float grain,Color src)
        {
            Color low,high,stone,worn;
            switch (f)
            {
                case Field.VesperAbbey: low=Tone(0x0B3224); high=Tone(0x394B23); stone=Tone(0x64452B); worn=Tone(0x594D28); break;
                case Field.Blackfen: low=Tone(0x0D3E38); high=Tone(0x355D36); stone=Tone(0x204C42); worn=Tone(0x344367); break;
                case Field.Cinderwick: low=Tone(0x131D36); high=Tone(0x45351A); stone=Tone(0x412C19); worn=Tone(0x393117); break;
                default: low=Tone(0x5979AC); high=Tone(0x85B6CA); stone=Tone(0x1E3D46); worn=Tone(0x36324E); break;
            }
            float drift=f==Field.Rimewatch ? Noise(x*.048f+z*.022f,z*.023f) : broad;
            float deposit=f==Field.Rimewatch ? Fade(.33f,.67f,drift) :
                          f==Field.Cinderwick ? Fade(.40f,.58f,broad) : Fade(.22f,.78f,broad);
            Color margin=Color.Lerp(low,high,deposit)*(.94f+.11f*grain);
            float ash=0;
            if(f==Field.VesperAbbey)
            {
                float verge=(1-Fade(.4f,4.8f,edge))*Fade(.25f,.69f,broad+.12f*(grain-.5f));
                margin=Color.Lerp(margin,Tone(0x525026),verge*.56f);
            }
            else if (f==Field.Cinderwick)
            {
                // Fine ash collects against the leeward gutter and out into the ruins.
                // It takes the blue skylight while the swept street shows warm umber.
                ash=1-Fade(-4.6f,-1.3f,across+2.5f*(broad-.5f));
                margin=Color.Lerp(margin,low,ash*.90f);
                margin=Color.Lerp(margin,Tone(0xCF923A),EmberFissure(src,broad)*.88f);
            }
            else if(f==Field.Rimewatch)
            {
                // Compacted blue-green ice at the toe of a drift. On the exposed side of
                // the road, wind cuts occasional long strips down to grit and brown shale.
                float toe=(1-Fade(.8f,4.4f,edge))*Fade(.28f,.66f,drift);
                margin=Color.Lerp(margin,Tone(0x459A9D),toe*.68f);
                float bank=2.8f+1.9f*(drift-.5f);
                float scour=(1-Fade(.22f,1.5f,Mathf.Abs(edge-bank)))*Fade(.42f,.63f,broad+.15f*(grain-.5f));
                margin=Color.Lerp(margin,Tone(0x766D58)*(.87f+.22f*grain),scour*.85f);
            }
            else if(f==Field.Blackfen)
            {
                float waterline=1-Fade(.18f,2.8f,Mathf.Abs(edge-3.4f-2.2f*(broad-.5f)));
                margin=Color.Lerp(margin,Tone(0x255C58),waterline*Fade(.30f,.60f,grain)*.72f);
            }
            if(edge>1.1f) return margin;
            // Keep the authored coursing only. The original RGB also encodes a tile hash,
            // so reusing its luminance would print the checkerboard back into this paint.
            float joint=WorldKit.Slab(x,z,1.4f,.9f,.065f,out _);
            float wheelWear=1-Fade(-4.8f,-.8f,edge);
            // Oxide and damp stone are exposed in continuous wheel tracks. The mask has
            // metre-scale transitions independent of the individual slab index.
            float patina=Fade(.30f,.70f,.66f*broad+.34f*wheelWear);
            patina=Mathf.Lerp(patina,Fade(-4.5f,5.5f,across+2*(broad-.5f)),.77f);
            stone=Color.Lerp(stone,worn,patina);
            if(f==Field.Cinderwick) stone=Color.Lerp(stone,Tone(0x202E3B),ash);
            float faceValue=1+.036f*(2*broad-1)+.04f*(wheelWear-.5f);
            Color paving=stone*faceValue*Mathf.Lerp(.78f,1,joint);
            return Color.Lerp(paving,margin,Fade(-.48f,.72f,edge+(grain-.5f)*.55f));
        }

        // The immutable Cinder ground contains painted orange fissures. Only their hot cores emit.
        static float EmberFissure(Color source,float broad) =>
            Fade(.20f,.59f,source.r-source.b)*Fade(.30f,.68f,source.r)*Mathf.Lerp(.46f,1,Fade(.26f,.66f,broad));

        static Texture2D CinderEmission(Site s,Texture2D source)
        {
            var road=s.Road;
            return PaintTexture("R35_Cinderwick_EmberMask",source,"banked-coals-v2-"+string.Join("/",s.Stops.Select(p=>FormattableString.Invariant($"{p.x:R},{p.y:R}"))),(w,h)=>
                (u,v,pixel)=>
                {
                    float x=-85+(u+.5f)*170/w, z=-34+(v+.5f)*road.extentZ/h;
                    float heat=EmberFissure(pixel,Noise(x*.062f,z*.048f))*Fade(.35f,2.25f,road.Edge(x,z));
                    byte value=(byte)Mathf.RoundToInt(255*heat);
                    return new Color32(value,value,value,255);
                });
        }

        // Low-contrast paired leaves woven in indigo thread; no metallic outline or continuous side stripe.
        static Color RoyalCloth(float x,float z,float grain)
        {
            float row=Mathf.Floor((z+.4f)/1.65f);
            float v=Mathf.Repeat((z+.4f)/1.65f,1)-.50f;
            float u=Mathf.Abs(Mathf.Repeat(x/1.12f+.5f+.5f*(Mathf.Abs(row)%2),1)-.5f);
            float leafX=(u-.16f-.28f*v)/.12f, leafZ=v/.32f;
            float brocade=1-Fade(.55f,1,leafX*leafX+leafZ*leafZ);
            float nap=Noise(x*.7f+13,z*.13f+2);
            return Color.Lerp(Tone(0x102557),Tone(0x214785),.18f+.40f*nap+.35f*brocade)*(.94f+.09f*grain);
        }

        static Color DeckPaint(bool royal,float x,float z,float broad,float grain,Color src,PracticalFootprints footprints)
        {
            // One body colour per quarry. All face wear crosses joints, over several courses.
            float skew=(grain-.5f)*.09f;
            float joint=WorldKit.Slab((royal ? x : z)+40+skew,(royal ? z : x)+40-skew,
                                      royal ? 2.45f : 1.70f,royal ? 1.40f : .94f,.082f,out _);
            float travel=1-Fade(2,9,royal ? Mathf.Abs(x) : Mathf.Abs(x+.44f*z-1.7f));
            // The travelled face exposes the quarry colour. Damp, sheltered beds pick up
            // verdigris on the garrison walk and an inky violet on the throne terrace.
            float bed=Fade(.30f,.70f,.70f*broad+.30f*(1-travel));
            // The sheltered side of the dais retains the violet patina. Runoff exposes
            // blue slate on the open side over a ten-metre transition across the flags.
            if(royal) bed=Mathf.Lerp(bed,Fade(-4.5f,5.5f,x+.12f*z+4*(broad-.5f)),.78f);
            Color slate=royal ? Color.Lerp(Tone(0x31596B),Tone(0x614679),bed) :
                                Color.Lerp(Tone(0x255B55),Tone(0x465A33),bed);
            float lampWear=0;
            if(footprints!=null)
            {
                slate=royal ? Color.Lerp(Tone(0x335473),Tone(0x414D70),bed) :
                              Color.Lerp(Tone(0x255650),Tone(0x345356),bed);
                lampWear=footprints.At(x,z);
                // Stone around the oil stands is worn and ash-stained. Raising red and
                // green together here lets direct firelight read gold on both quarries.
                slate=Color.Lerp(slate,Tone(0x6E5F44),lampWear);
            }
            Color mortar=slate*.76f;
            float wear=.055f*(.68f*(2*broad-1)+.32f*(2*travel-1));
            Color c=Color.Lerp(mortar,slate*(1+wear),joint);
            float mossBed=Fade(.46f,.66f,Noise(x*.20f+3,z*.105f))*(1-travel*.80f);
            float moss=mossBed*(.36f*(1-joint)+.20f*Fade(.43f,.69f,grain));
            Color mossColour=royal ? Tone(0x275449) : footprints==null ? Tone(0x52612D) : Tone(0x275545);
            c=Color.Lerp(c,mossColour,moss*(1-lampWear));
            // Broken shear fractures in metre-scale patches. An offset lip catches the light on one side.
            float fault=Noise(x*.135f+.065f*z,z*.22f)+.075f*(grain-.5f)-.50f;
            float broken=Fade(.46f,.65f,broad)*(1-travel*.46f);
            float split=(1-Fade(.003f,.012f,Mathf.Abs(fault)))*broken;
            c=Color.Lerp(c,mortar*.73f,split*.64f);
            c*=1+.042f*(1-Fade(.003f,.012f,Mathf.Abs(fault-.017f)))*broken;
            // Source paint records the six grave apertures. Preserve these in both pavements.
            if(Luma(src)<.18f)
            {
                foreach(var grave in TerraceBuilder.Graves)
                {
                    float outside=Mathf.Max(Mathf.Abs(x-grave.x)-1.15f,Mathf.Abs(z-grave.y)-.65f);
                    if(outside>.06f) continue;
                    c=Color.Lerp(c,Tone(0x23312D),1-Fade(-.04f,.06f,outside));
                    break;
                }
            }
            if (royal)
            {
                float tassel=.16f*Noise(x*11,17)+.08f*Mathf.Cos(x*35);
                float runner=(1-Fade(1.92f,2.01f,Mathf.Abs(x)+(grain-.5f)*.12f))*Fade(-8.5f,-8.4f,z+tassel)*(1-Fade(14.36f,14.49f,z-tassel));
                c=Color.Lerp(c,RoyalCloth(x,z,grain),runner);
            }
            return c;
        }
    }
}

