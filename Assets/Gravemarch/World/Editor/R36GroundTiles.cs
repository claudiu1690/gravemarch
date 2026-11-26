using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static partial class R36Ground
    {
        const string Masonry="Assets/Synty/PolygonDarkFortress/Textures/Env/";
        const string Marsh="Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/";
        const string Terrain=Marsh+"Terrain/";
        const string Generic="Assets/Synty/PolygonGeneric/Textures/";
        const string Blades=Marsh+"Textures/Plants/Grass_Swamp_01.tga";

        // Each filtered texel stores albedo relief and the two signed tangent normal
        // components. The PNGs are decoded as source bytes, independent of GPU packing
        // and source importer readability. A box filter prefilters detail before baking.
        sealed class Tile
        {
            const int Size=256;
            readonly Vector3[] pixels=new Vector3[Size*Size];

            public Tile(string albedo,string normal)
            {
                var a=ReadMip(albedo); var n=ReadMip(normal);
                double sum=0,squares=0;
                for (int i=0;i<a.Length;i++)
                {
                    float y=(a[i].r*.24f+a[i].g*.65f+a[i].b*.11f)/255;
                    sum+=y; squares+=y*y;
                    pixels[i]=new Vector3(y,n[i].r/127.5f-1,n[i].g/127.5f-1);
                }
                float mean=(float)(sum/a.Length);
                float deviation=Mathf.Max(.008f,Mathf.Sqrt(Mathf.Max(0,(float)(squares/a.Length)-mean*mean)));
                for (int i=0;i<pixels.Length;i++) pixels[i].x=Mathf.Clamp((pixels[i].x-mean)/deviation,-2.8f,2.4f);
            }

            public static Color32[] ReadMip(string file,int size=Size)
            {
                var tex=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
                try
                {
                    if (!ImageConversion.LoadImage(tex,File.ReadAllBytes(file))) throw new IOException("Cannot decode "+file);
                    int width=tex.width,step=width/size;
                    if (width!=tex.height || step<1 || step*size!=width) throw new InvalidDataException("Expected a square tiling map: "+file);
                    var source=tex.GetPixels32(); var reduced=new Color32[size*size];
                    Parallel.For(0,size,y=>
                    {
                        for (int x=0;x<size;x++)
                        {
                            int r=0,g=0,b=0,count=step*step;
                            for (int j=0;j<step;j++)
                            {
                                int idx=(y*step+j)*width+x*step;
                                for (int k=0;k<step;k++)
                                {
                                    var c=source[idx+k]; r+=c.r; g+=c.g; b+=c.b;
                                }
                            }
                            reduced[y*size+x]=new Color32((byte)((r+count/2)/count),(byte)((g+count/2)/count),(byte)((b+count/2)/count),255);
                        }
                    });
                    return reduced;
                }
                finally { Object.DestroyImmediate(tex); }
            }

            public Vector3 Sample(float u,float v)
            {
                u=u*Size-.5f; v=v*Size-.5f;
                int x=Mathf.FloorToInt(u),y=Mathf.FloorToInt(v);
                int x0=x&255,x1=(x+1)&255,y0=(y&255)*Size,y1=((y+1)&255)*Size;
                return Vector3.LerpUnclamped(Vector3.LerpUnclamped(pixels[y0+x0],pixels[y0+x1],u-x),
                    Vector3.LerpUnclamped(pixels[y1+x0],pixels[y1+x1],u-x),v-y);
            }
        }

        // Identify intact face interiors in the owned masonry. Extend each label into
        // its bevel and mortar so that colour and wear follow whole stones, including
        // the stones split by a tile seam. All segmentation is done once per bake.
        sealed class SettFaces
        {
            const int N=128, Last=N-1;
            readonly int[] labels=new int[N*N];
            readonly float[] rounded=new float[N*N];
            static int Index(int x,int y) => (x&Last)+(y&Last)*N;

            public SettFaces(Tile stone)
            {
                var solid=new bool[N*N];
                for (int y=0;y<N;y++)
                for (int x=0;x<N;x++)
                    solid[Index(x,y)]=stone.Sample((x+.5f)/N,(y+.5f)/N).x>-.50f;
                var inside=new bool[solid.Length];
                for (int y=0;y<N;y++)
                for (int x=0;x<N;x++)
                {
                    int hits=0;
                    for (int j=-2;j<=2;j++)
                    for (int i=-2;i<=2;i++)
                        if (i*i+j*j<=5 && solid[Index(x+i,y+j)]) hits++;
                    rounded[Index(x,y)]=Ramp(.43f,.91f,hits/21f);
                    inside[Index(x,y)]=hits==21;
                }

                Array.Fill(labels,-1);
                var queue=new int[labels.Length];
                int tail=0;
                for (int seed=0;seed<labels.Length;seed++)
                {
                    if (!inside[seed] || labels[seed]>=0) continue;
                    int start=tail;
                    labels[seed]=seed; queue[tail++]=seed;
                    for (int head=start;head<tail;head++) Grow(queue[head],true);
                    // Tiny isolated highlights belong to a neighbouring stone.
                    if (tail-start<4)
                    {
                        for (int j=start;j<tail;j++) { inside[queue[j]]=false; labels[queue[j]]=-1; }
                        tail=start;
                    }
                }
                if (tail==0) throw new InvalidDataException("No sett faces in the masonry source.");
                for (int head=0;head<tail;head++) Grow(queue[head],false);

                void Grow(int index,bool cores)
                {
                    int x=index&Last,y=index/N;
                    Add(Index(x-1,y)); Add(Index(x+1,y)); Add(Index(x,y-1)); Add(Index(x,y+1));
                    void Add(int next)
                    {
                        if (labels[next]>=0 || (cores && !inside[next])) return;
                        labels[next]=labels[index]; queue[tail++]=next;
                    }
                }
            }

            public float Pick(float u,float v)
            {
                int x=Mathf.FloorToInt(u*N),y=Mathf.FloorToInt(v*N);
                int seed=labels[Index(x,y)];
                int sx=x+(((seed%N-x+N/2)&Last)-N/2);
                int sy=y+(((seed/N-y+N/2)&Last)-N/2);
                unchecked
                {
                    uint h=(uint)sx*0x9e3779b1u ^ (uint)sy*0x85ebca77u;
                    h^=h>>16; h*=0x7feb352du; h^=h>>15;
                    return (h&65535u)/65536f;
                }
            }

            public float ShoulderFace(float u,float v)
            {
                u=u*N-.5f; v=v*N-.5f;
                int x=Mathf.FloorToInt(u),y=Mathf.FloorToInt(v);
                return Mathf.LerpUnclamped(
                    Mathf.LerpUnclamped(rounded[Index(x,y)],rounded[Index(x+1,y)],u-x),
                    Mathf.LerpUnclamped(rounded[Index(x,y+1)],rounded[Index(x+1,y+1)],u-x),v-y);
            }
        }

        // Lay the owned blade silhouette in short, irregular tufts. Wrap stamps at the
        // patch boundary. Its taper and green-channel shading provide the blade detail
        // between the standing meshes; the underlying turf still supplies its own normal.
        sealed class BladeBed
        {
            const int Size=256;
            readonly float[] values=new float[Size*Size];

            public BladeBed()
            {
                var data=File.ReadAllBytes(Blades);
                int w=BitConverter.ToUInt16(data,12),h=BitConverter.ToUInt16(data,14),offset=18+data[0];
                if (data[1]!=0 || data[2]!=2 || data[16]!=32 || (data[17]&0x30)!=0 || data.Length<offset+4*w*h)
                    throw new InvalidDataException("Expected the owned bottom-up BGRA grass sheet.");
                var rng=new System.Random(36036);
                for (int i=0;i<84;i++)
                {
                    int x=rng.Next(Size),y=rng.Next(Size);
                    float angle=(float)rng.NextDouble()*Mathf.PI*2,co=Mathf.Cos(angle),si=Mathf.Sin(angle);
                    float width=rng.Next(16,33),length=rng.Next(9,22);
                    for (int j=-20;j<=20;j++)
                    for (int k=-20;k<=20;k++)
                    {
                        float u=.5f+(co*j+si*k)/width,v=.5f+(co*k-si*j)/length;
                        if (u<0 || u>=1 || v<0 || v>=1) continue;
                        int p=offset+4*((int)(v*h)*w+(int)(u*w));
                        float alpha=data[p+3]/255f;
                        int idx=((y+k)&255)*Size+((x+j)&255);
                        values[idx]=Mathf.Lerp(values[idx],-.19f+.42f*v+.10f*data[p+1]/255f,alpha);
                    }
                }
            }
            public float Sample(float u,float v)
            {
                u*=Size; v*=Size;
                int x=Mathf.FloorToInt(u),y=Mathf.FloorToInt(v);
                int a=(y&255)*Size,b=((y+1)&255)*Size;
                return Mathf.LerpUnclamped(Mathf.LerpUnclamped(values[a+(x&255)],values[a+((x+1)&255)],u-x),
                    Mathf.LerpUnclamped(values[b+(x&255)],values[b+((x+1)&255)],u-x),v-y);
            }
        }
    }
}
