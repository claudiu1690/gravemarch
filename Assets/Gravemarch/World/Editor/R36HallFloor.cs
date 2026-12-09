using System.Linq;
using UnityEngine;
using static WorldKit;

namespace Gravemarch.WorldEditor
{
    public static partial class R36Hall
    {
        const float CompassRadius=3.5f;

        // Sample the distance to the real candle stands once. The nearest two metres
        // hold wax and soot; farther inside the worn flags are exposed to warm light.
        static float[,] CandleDistances()
        {
            var positions=hall.GetComponentsInChildren<Light>()
                .Where(l=>l.name=="R35_Dress_Lamplight" || l.name=="Light_Bowl")
                .Select(l=>new Vector2(l.transform.position.x,l.transform.position.z)).ToArray();
            const int cells=128;
            var grid=new float[cells+1,cells+1];
            for(int j=0;j<=cells;j++)
            for(int i=0;i<=cells;i++)
            {
                var p=new Vector2(i*50f/cells-25,j*50f/cells-25);
                float nearest=10000;
                foreach(var wick in positions) nearest=Mathf.Min(nearest,(p-wick).sqrMagnitude);
                grid[i,j]=Mathf.Sqrt(nearest);
            }
            return grid;
        }

        static Texture2D MarbleFloor()
        {
            var candleMap=CandleDistances();
            // Camera C follow-up (5 Dec, owner: no purple on scenery): the plum marble is now a dark, cold green-grey slate;
            // the warm brass, wax and lamp-worn stone stay. Was cut 2E2230, plum 3A2C3D, polished 4A3848, calcite 6C5A6E,
            // soot 352937, inset 312B39, honed 403540.
            var cut=Hex("1B2220"); var plum=Hex("27312D"); var polished=Hex("37443E");
            var calcite=Hex("5A675D");
            var brass=Hex("A58B5B"); var shadowBrass=Hex("655647"); var edgeStone=Hex("8C7857");
            var soot=Hex("252A27"); var wax=Hex("AB9C85");
            var insetStone=Hex("212927"); var honedStone=Hex("323E39"); var oldBrass=Hex("8C6E36");

            Color Compass(float x,float z,float radius,Color floor,float grain)
            {
                // Eight dark stone points with a fine brass edge and one worn collar.
                const float octant=Mathf.PI/4;
                float angle=Mathf.Atan2(x,z);
                int point=Mathf.RoundToInt(angle/octant);
                float offset=angle-point*octant;
                float along=radius*Mathf.Cos(offset),across=radius*Mathf.Abs(Mathf.Sin(offset));
                float tip=(point&1)==0 ? 2.96f : 2.18f;
                // In coordinates along the nearest point, the adjoining valley
                // lies at 22.5 degrees, 0.82 m from the centre.
                var flank=new Vector2(.758f-tip,.314f);
                var local=new Vector2(along-tip,across);
                float t=Mathf.Clamp01(Vector2.Dot(local,flank)/flank.sqrMagnitude);
                float edge=(local-t*flank).magnitude;
                float signedEdge=(local.x*flank.y-local.y*flank.x)/flank.magnitude;
                Color stone=Color.Lerp(floor,insetStone,.36f+.14f*grain);
                Color face=Color.Lerp(floor,offset<0 ? honedStone : insetStone,.66f);
                stone=Color.Lerp(face,stone,SS(-.025f,.025f,signedEdge));
                float collar=Mathf.Abs(radius-(CompassRadius-.085f));
                float line=Mathf.Min(edge,Mathf.Min(collar,Mathf.Abs(radius-.23f)));
                float metal=(1-SS(.012f,.035f,line))*(.46f+.24f*grain);
                var laid=Color.Lerp(stone,oldBrass,metal);
                return Color.Lerp(laid,floor,SS(CompassRadius-.035f,CompassRadius,radius));
            }

            const int resolution=2048;
            return Paint("Hall_Marble",resolution,resolution,(u,v)=>
            {
                float x=(u+.5f)*50/resolution-25,z=(v+.5f)*50/resolution-25;
                float ax=Mathf.Abs(x),az=Mathf.Abs(z);
                float cloud=Mathf.PerlinNoise(32+x*.19f,87+z*.14f);
                float grain=Mathf.PerlinNoise(50+x*1.05f,39+z*1.12f);
                float bend=(grain-.5f)*.072f;
                float joint=Slab(x+37+bend,z+39-bend,2.36f,1.81f,.093f,out float quarry);
                float path=1-SS(.35f,2.55f,Mathf.Abs(ax-4.0f-(cloud-.5f)*2.8f));
                float value=.04f+.48f*quarry+.24f*cloud+.10f*grain+.18f*path;
                Color c=Color.Lerp(plum,polished,value);
                // A sparse calcite seam fades along the stone and breaks at the joint.
                float stratum=z*.61f+x*.38f+(cloud-.5f)*2.3f+(grain-.5f)*.13f+quarry*2.8f;
                float seam=Mathf.Abs(Mathf.Repeat(stratum+1.8f,3.6f)-1.8f);
                float exposed=SS(.38f,.65f,cloud)*SS(.24f,.53f,quarry);
                c=Color.Lerp(c,calcite,(1-SS(.009f,.033f,seam))*exposed*.31f);
                if(quarry<.19f)
                {
                    float cleft=Mathf.Abs(Mathf.Sin(z*1.91f-x*.54f+grain*1.95f));
                    c=Color.Lerp(c,cut,(1-SS(.016f,.065f,cleft))*.85f);
                }
                float damp=SS(.54f,.78f,Mathf.PerlinNoise(55+x*.71f,30+z*.095f));
                c*=1-.075f*damp;
                float gx=(u+.5f)*128/resolution,gz=(v+.5f)*128/resolution;
                int i=(int)gx,j=(int)gz;
                float wick=Mathf.Lerp(Mathf.Lerp(candleMap[i,j],candleMap[i+1,j],gx-i),
                                      Mathf.Lerp(candleMap[i,j+1],candleMap[i+1,j+1],gx-i),gz-j);
                // A lighter mineral and worn wax take the colour of the actual lamp.
                // The soot edge stays irregular around each stand, even in shadow.
                float candle=1-SS(1.15f,6.05f,wick+(cloud-.5f)*1.1f);
                c=Color.Lerp(c,edgeStone,candle*(.74f+.18f*grain));
                c=Color.Lerp(c,soot,(1-SS(.65f,2.15f,wick))*(.24f+.48f*grain));
                c=Color.Lerp(c,wax,(1-SS(.4f,2.6f,wick))*SS(.64f,.79f,grain)*.84f);
                c=Color.Lerp(cut,c,joint);
                float dist=Mathf.Min(22.5f-Mathf.Max(ax,az),(40-ax-az)*.70710678f);
                float inlay=Mathf.Abs(dist-1.5f);
                if(z<22.35f) inlay=Mathf.Min(inlay,Mathf.Abs(Mathf.Max(ax-6.37f,14.22f-z)));
                c=Color.Lerp(c,Color.Lerp(shadowBrass,brass,.35f+.52f*grain),1-SS(.042f,.073f,inlay));
                if(ax<=CompassRadius && az<=CompassRadius)
                {
                    float radius=Mathf.Sqrt(x*x+z*z);
                    if(radius<CompassRadius) c=Compass(x,z,radius,c,grain);
                }
                c.a=1;
                return c;
            },true);
        }

        static Material RunnerMaterial(Transform field)
        {
            var texture=RunnerWeave(field);
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor",Hex("C7C9CD")); m.SetTexture("_BaseMap",texture);
            m.SetFloat("_Smoothness",.035f); m.SetFloat("_Metallic",0);
            m.SetFloat("_SpecularHighlights",0); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.SetFloat("_EnvironmentReflections",0); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.enableInstancing=true;
            return Save(m,"StairDamask.mat");
        }

        static Texture2D RunnerWeave(Transform field)
        {
            var dais=field.Find("Architecture/R35_Dress_Cloth").GetComponent<MeshRenderer>();
            var damask=dais.sharedMaterial.GetTexture("_BaseMap") as Texture2D;
            if(!damask || !damask.isReadable) throw new System.InvalidOperationException("Missing the dais damask weave.");
            var pattern=damask.GetPixels32();
            // Both blue dyes use 72% of their former value and 85% of their saturation.
            // Camera C follow-up (5 Dec): the indigo (1F2952 / 293563) read violet; now a deep navy that leans to blue-green.
            var indigo=Hex("15213A"); var warp=Hex("1B2D48"); var binding=Hex("514735");
            var bullion=Hex("A78D60");
            const int width=512,height=768;
            return Paint("ProcessionalWeave",width,height,(i,j)=>
            {
                float u=(i+.5f)/width,v=(j+.5f)/height;
                float x=(u-.5f)*3.92f,z=v*5.63f;
                float edge=1.96f-Mathf.Abs(x);
                int dx=Mathf.Min((int)(u*damask.width),damask.width-1);
                int dz=Mathf.Min((int)(v*damask.height),damask.height-1);
                float brocade=Mathf.InverseLerp(77,121,pattern[dz*damask.width+dx].b);
                float rib=.5f+.5f*Mathf.Cos((x*20+Mathf.Abs(Mathf.Repeat(z*5,2)-1))*2*Mathf.PI);
                float worn=SS(.64f,1.54f,Mathf.Abs(x))*.22f;
                Color c=Color.Lerp(indigo,warp,.07f+.63f*brocade+.23f*rib+worn);
                float diamond=Mathf.Abs(Mathf.Abs(x)*.92f+Mathf.Abs(Mathf.Repeat(v*2+.5f,1)-.5f)*2.14f-.82f);
                c=Color.Lerp(c,warp,(1-SS(.03f,.075f,diamond))*.71f);
                float thread=Mathf.Min(Mathf.Abs(edge-.09f)-.024f,Mathf.Abs(edge-.205f)-.013f);
                c=Color.Lerp(c,Color.Lerp(binding,bullion,.49f+.40f*rib),1-SS(-.005f,.012f,thread));
                if(edge>.12f && edge<.174f)
                    c=Color.Lerp(c,bullion,.55f*(1-SS(.015f,.05f,Mathf.Abs(Mathf.Repeat(z,.24f)-.12f))));
                c*=.95f+.05f*(j%3==0 ? 0 : 1);
                c.a=1;
                return c;
            });
        }

        /// Camera C follow-up (5 Dec): repaint only the two hall textures (Hall_Marble.png, ProcessionalWeave.png) in place.
        /// Marble.mat and StairDamask.mat keep pointing at them, so the scene itself is not rebuilt or saved.
        public static void RepaintFloor()
        {
            var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath,UnityEditor.SceneManagement.OpenSceneMode.Single);
            hall=scene.GetRootGameObjects().Single(o=>o.name==RootName).transform;
            var field=scene.GetRootGameObjects().Select(o=>o.GetComponent<BattleMarkers>()).Single(m=>m).transform;
            var marble=MarbleFloor(); var weave=RunnerWeave(field);
            Debug.Log($"[CamC] Pale Keep floor repainted: {marble.name} {marble.width}x{marble.height}, {weave.name} {weave.width}x{weave.height}");
        }
    }
}
