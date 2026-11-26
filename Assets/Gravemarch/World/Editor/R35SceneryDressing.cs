using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static partial class R35Scenery
    {
        const string Grass = WorldKit.DFA+"Environment/SM_Env_Plant_Grass_02";
        const string Fern = WorldKit.DFA+"Environment/SM_Env_Plant_Fern_01";
        const string Reeds = WorldKit.SWE+"SM_Env_Reeds_02";
        const string Shingle = "Assets/Synty/PolygonGeneric/Prefabs/Environment/SM_Gen_Env_Rock_Pebbles_02";
        const string Cinders = WorldKit.DFA+"Props/SM_Prop_Rubble_Pile_Burnt_02";
        const string Urn = WorldKit.DFO+"Props/SM_Prop_Urn_01_Damaged_01";
        const string Planks = WorldKit.DFO+"Props/SM_Prop_Scaffolding_Planks_01";
        const string Sack = WorldKit.DFA+"Props/SM_Prop_Sack_01";
        const string Vigil = WorldKit.DFA+"Props/SM_Prop_Statue_People_Damaged_01";
        const string Gantry = WorldKit.DFO+"Props/SM_Prop_Scaffolding_02_Damaged_01";
        const string Lantern = WorldKit.DFA+"Props/SM_Prop_Lantern_02";

        sealed class GroundSurface
        {
            readonly Vector3[] vertices;
            readonly float x0,z0,cell;
            readonly int cols, rows;
            public GroundSurface(Site s)
            {
                if(s.Terrace) return;
                var ground=s.original.transform.Find("GroundVisual");
                var mf=ground ? ground.GetComponent<MeshFilter>() : null;
                if(!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) throw new InvalidOperationException("Expected authored readable height mesh");
                vertices=mf.sharedMesh.vertices; x0=vertices[0].x; z0=vertices[0].z; cell=vertices[1].x-x0;
                cols=Array.FindIndex(vertices,v=>v.z!=z0);
                if(cell<=0 || cols<2) throw new InvalidOperationException("Unexpected ground topology");
                rows=vertices.Length/cols;
                if (rows<2 || cols*rows!=vertices.Length) throw new InvalidOperationException("Unexpected ground row count");
            }
            public float Height(float x,float z)
            {
                if(vertices==null) return Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))>23 ? -7.5f : 0;
                float u=Mathf.Clamp((x-x0)/cell,0,cols-1.001f),v=Mathf.Clamp((z-z0)/cell,0,rows-1.001f);
                int i=(int)v*cols+(int)u; float a=u-(int)u,b=v-(int)v;
                // Same diagonal as the generated triangles. A box collider under a March is flat even on its outer slopes.
                if(a+b<1) return vertices[i].y*(1-a-b)+vertices[i+1].y*a+vertices[i+cols].y*b;
                return vertices[i+cols+1].y*(a+b-1)+vertices[i+1].y*(1-b)+vertices[i+cols].y*(1-a);
            }
        }

        sealed class Dressing
        {
            public readonly Site site;
            public readonly GroundSurface ground;
            readonly System.Random random;
            int serial;
            public Dressing(Site s) { site=s; ground=new GroundSurface(s); random=new System.Random(84219+(int)s.field); }
            float Range(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
            public Transform Group(string name)
            {
                var g=new GameObject("R35_Dress_"+name).transform; g.SetParent(site.dress,false); return g;
            }
            public void Cluster(Transform group,float x,float z,string a,string b,float size=1)
            {
                Piece(group,a,x,z,Range(-180,180),size*Range(1.05f,1.65f),size*Range(.24f,.55f));
                float angle=Range(0,6.28f);
                for(int i=0;i<2;i++)
                {
                    angle+=2.1f; float radius=Range(.62f,1.34f)*size;
                    Piece(group,b,x+Mathf.Cos(angle)*radius,z+Mathf.Sin(angle)*radius,Range(-180,180),size*Range(.61f,1.20f),size*Range(.16f,.41f));
                }
            }

            public float Piece(Transform group,string asset,float x,float z,float yaw,float width,float height,float? baseY=null)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(asset+".prefab");
                if(!prefab) throw new InvalidOperationException("Missing owned dressing "+asset);
                var item=new GameObject("R35_Dress_"+(++serial).ToString("D3")).transform; item.SetParent(group,false);
                var exclude=new HashSet<Renderer>();
                foreach(var lod in prefab.GetComponentsInChildren<LODGroup>(true))
                {
                    var levels=lod.GetLODs();
                    foreach(var l in levels.Skip(1)) foreach(var r in l.renderers) exclude.Add(r);
                    if(levels.Length>0) foreach(var r in levels[0].renderers) exclude.Remove(r);
                }
                var meshes=new List<MeshRenderer>();
                // Copy visual components only. No prefab scripts, physics, nested lights or token-bearing source names.
                foreach(var src in prefab.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf=src.GetComponent<MeshFilter>();
                    if(!src.enabled || exclude.Contains(src) || !mf || !mf.sharedMesh) continue;
                    // A persistent prefab has no loaded scene. Read its authored activeSelf hierarchy explicitly.
                    bool visible=true;
                    for(var t=src.transform;t;t=t.parent) if(!t.gameObject.activeSelf) { visible=false; break; }
                    if(!visible) continue;
                    var part=new GameObject("R35_Dress_Mesh_"+meshes.Count).transform; part.SetParent(item,false);
                    Matrix4x4 matrix=prefab.transform.worldToLocalMatrix*src.transform.localToWorldMatrix;
                    part.localPosition=matrix.MultiplyPoint3x4(Vector3.zero); part.localRotation=matrix.rotation; part.localScale=matrix.lossyScale;
                    part.gameObject.AddComponent<MeshFilter>().sharedMesh=mf.sharedMesh;
                    var copy=part.gameObject.AddComponent<MeshRenderer>();
                    if(asset==Lantern && Has(src.name,"Glow"))
                    {
                        copy.sharedMaterials=src.sharedMaterials.Select(m=>m && !IsFireMaterial(m.name) ? Variant(site,m,"LanternPane",pane=>
                        {
                            Colours(pane,H("DCA65C"),"_BaseColor","_Color","_Color_Tint");
                            Colours(pane,H("F0B257")*.73f,"_EmissionColor","_Emission_Color","_Emission_Colour");
                            Number(pane,"_Enable_Emission",1);
                            TextureSlots(pane,Texture2D.whiteTexture,"_Emission_Map","_EmissionMap");
                            pane.EnableKeyword("_EMISSION");
                        }) : m).ToArray();
                    }
                    else if(asset==Vigil && site.field==Field.ColdHarrow)
                        copy.sharedMaterials=src.sharedMaterials.Select(m=>HarrowStatue(site,m)).ToArray();
                    else if(asset==Shingle || asset==Cinders || asset==Vigil || asset.EndsWith("SM_Prop_Statue_Base_01",StringComparison.Ordinal))
                        copy.sharedMaterials=src.sharedMaterials.Select(m=>QuarryStone(site,m)).ToArray();
                    else copy.sharedMaterials=src.sharedMaterials;
                    copy.shadowCastingMode=ShadowCastingMode.Off; copy.receiveShadows=true; meshes.Add(copy);
                }
                if(meshes.Count==0) throw new InvalidOperationException("No visible static mesh: "+asset);
                item.rotation=Quaternion.Euler(0,yaw,0);
                Bounds b=meshes[0].bounds; foreach(var m in meshes) b.Encapsulate(m.bounds);
                float scale=Mathf.Min(width/Mathf.Max(.01f,Mathf.Max(b.size.x,b.size.z)),height/Mathf.Max(.01f,b.size.y));
                item.localScale=Vector3.one*scale;
                item.position=new Vector3(x-b.center.x*scale,(baseY ?? ground.Height(x,z))-b.min.y*scale-.014f,z-b.center.z*scale);
                return item.position.y+b.max.y*scale;
            }

            public void Air(Transform parent,Weather weather,float x,float z,float height,uint seed)
            { PlaceAir(parent,weather,new Vector3(x,ground.Height(x,z)+height,z),seed); }

            public void WatchLamp(Transform group,float x,float z,float yaw,float power,float radius,float? floor=null)
            {
                float baseY=floor ?? ground.Height(x,z);
                Piece(group,Lantern,x,z,yaw,1.12f,.94f,baseY);
                var source=new GameObject("R35_Dress_Lamplight").transform;
                // Keep the visible oil lantern at the centre of the pool. A higher virtual
                // source broadens inverse-square falloff across the floor and clears the glass.
                source.SetParent(group,false); source.position=new Vector3(x,baseY+1.75f,z);
                var l=source.gameObject.AddComponent<Light>();
                l.type=LightType.Point; l.shadows=LightShadows.None; l.lightmapBakeType=LightmapBakeType.Realtime;
                l.color=H("FFCB84"); l.range=radius; l.intensity=power;
            }
        }

        static void Dress(Site s)
        {
            var d=new Dressing(s); var edge=d.Group("Margins"); var objects=d.Group("Details"); var air=d.Group("Air");
            if(s.Cemetery)
            {
                if(s.field==Field.Title_WightGate)
                {
                    // The title camera keeps its existing horizon and left/upper logo space.
                    d.Cluster(objects,-14,-10,Fern,Shingle); d.Cluster(objects,-8,2,Urn,Fern,.88f);
                    d.Cluster(objects,7,10,Fern,Shingle); d.Cluster(objects,14,24,Urn,Fern);
                    d.WatchLamp(objects,-15.1f,-14.3f,32,3.6f,9.5f);
                }
                else
                {
                    d.Cluster(objects,-8,16,Fern,Shingle); d.Cluster(objects,7.6f,23,Urn,Grass);
                    d.Cluster(objects,-12,-17,Shingle,Grass); d.Cluster(objects,12,-10,Fern,Urn);
                    d.Cluster(objects,-18,9,Grass,Shingle); d.Cluster(objects,21,11,Urn,Fern);
                    d.Piece(edge,Vigil,41,-15,240,2.4f,4.2f); d.Piece(edge,Vigil,42,-10,246,2.1f,3.1f);
                    d.WatchLamp(objects,-5.8f,-4.3f,24,6.6f,11);
                }
                d.Air(air,Weather.Spark,.5f,-42,1.4f,33);
                return;
            }
            if(s.field==Field.GallowsHeath)
            {
                foreach(var p in new[]{new Vector2(-8,22),new Vector2(8,19),new Vector2(10,8),new Vector2(-11,8),new Vector2(4,5),
                    new Vector2(-3,1),new Vector2(-10,-6),new Vector2(8,-13),new Vector2(19,-21),new Vector2(-20,-22)})
                    d.Cluster(objects,p.x,p.y,Grass,Shingle,1.10f);
                d.Piece(edge,Gantry,43,14,-65,4.8f,3.7f); d.Piece(edge,Planks,42,12,34,2.8f,.8f);
                d.Piece(edge,Shingle,-42,24,70,4.3f,1.5f);
                return;
            }
            if(s.Terrace)
            {
                bool royal=s.field==Field.PaleKeep;
                foreach(int sign in new[]{-1,1})
                {
                    d.Cluster(objects,sign*17.5f,9,royal ? Urn : Planks,Shingle);
                    d.Cluster(objects,sign*17.8f,-9,royal ? Shingle : Sack,royal ? Grass : Planks);
                    d.Cluster(objects,sign*8,17.6f,royal ? Urn : Sack,royal ? Shingle : Planks,.85f);
                    if(royal)
                    {
                        float plinth=d.Piece(edge,WorldKit.DFO+"Props/SM_Prop_Statue_Base_01",sign*11,28.3f,0,5.0f,3.4f);
                        d.Piece(edge,Vigil,sign*11,28.3f,180-sign*12,4.7f,9.25f,plinth);
                        d.Piece(edge,Urn,sign*16,27.6f,30,2.2f,3.3f);
                        d.Piece(objects,Urn,sign*4.5f,20.3f,sign*22,1.0f,.73f,1.0f);
                        d.WatchLamp(objects,sign*4.3f,17.2f,180-sign*18,11,12,1);
                    }
                    else
                    {
                        d.Cluster(objects,sign*6.7f,sign>0 ? -8.9f : 5.6f,Planks,Shingle,.85f);
                        d.Piece(edge,Gantry,sign*14.7f,30,90+sign*9,6.6f,8.1f);
                        d.Piece(edge,WorldKit.DFO+"Props/SM_Prop_Ballista_01",sign*28,11,sign*78,4.2f,3.2f);
                        d.Piece(edge,Planks,sign*27,14.7f,sign*17,3.6f,1.1f);
                    }
                }
                if(royal)
                {
                    DaisCloth(objects);
                    d.WatchLamp(objects,-6.4f,-11.8f,22,7.4f,11);
                    d.WatchLamp(objects,6.1f,1.8f,136,6.8f,10.5f);
                    d.Cluster(objects,-6.8f,3.4f,Urn,Shingle,.93f);
                }
                else
                {
                    // Stores and the watch lanterns form two asymmetric guard posts.
                    d.WatchLamp(objects,6.0f,-8.1f,-52,7.5f,11);
                    d.WatchLamp(objects,-6.6f,6.6f,24,7.5f,11.5f);
                    d.WatchLamp(objects,6.8f,15.5f,158,6.2f,10.5f);
                    d.Cluster(objects,7.7f,16.2f,Sack,Planks,.88f);
                }
                return;
            }

            var route=s.original.GetComponent<BattleMarkers>().route;
            bool fen=s.field==Field.Blackfen, forge=s.field==Field.Cinderwick, rime=s.field==Field.Rimewatch;
            if(fen || forge || rime)
            {
                var halt=route[3].position;
                d.WatchLamp(objects,halt.x+(fen ? -5.5f : 5.8f),halt.z-1.4f,126,7.2f,11);
                var bend=route[4].position;
                d.WatchLamp(objects,bend.x-5.8f,bend.z+1.8f,32,6.8f,10.5f);
            }
            string clump=fen ? Reeds : forge ? Cinders : rime ? Shingle : Fern;
            string detail=forge || rime ? Planks : fen ? Fern : Shingle;
            // Three specific stops and the sections in between. Leave the central paving free around each party.
            for(int i=0;i<route.Length;i++)
            {
                var centre=route[i].position;
                var along=(route[Mathf.Min(i+1,8)].position-route[Mathf.Max(0,i-1)].position).normalized;
                var across=new Vector3(along.z,0,-along.x);
                float sign=i%2==0 ? -1 : 1;
                var shoulder=centre+across*sign*(i==0 ? 10.8f : i==3 || i==6 || i==8 ? 14.4f : 7.4f);
                d.Cluster(objects,shoulder.x,shoulder.z,clump,detail,.98f);
                if(i!=0 && i!=3 && i!=6) continue;
                var far=centre-across*sign*(i==3 ? 39 : 35);
                d.Piece(edge,fen ? Reeds : forge ? Gantry : rime ? Gantry : Vigil,far.x,far.z,sign*56,
                        fen ? 3.8f : 4.7f,fen ? 1.7f : 4.8f);
                if(fen) d.Air(air,Weather.Mist,far.x,far.z,1.40f,(uint)(600+i));
                if(rime) d.Air(air,Weather.Snow,far.x,far.z,2.8f,(uint)(520+i));
            }
            if(forge)
            {
                // Actual burning-house positions, sorted by world position so particle seeds survive scene serialization.
                var fires=s.original.GetComponentsInChildren<Light>().Where(l=>l.name=="Light_House_Fire" &&
                    OutsideFootprint(s,l.transform.position,4f,2.5f))
                    .OrderBy(l=>l.transform.position.z).ThenBy(l=>l.transform.position.x).ToArray();
                int count=Math.Min(3,fires.Length);
                for(int i=0;i<count;i++)
                {
                    var at=fires[i*(fires.Length-1)/Math.Max(1,count-1)].transform.position;
                    PlaceAir(air,Weather.Ash,at+Vector3.up*1.2f,(uint)(410+i));
                }
            }
        }

        static void DaisCloth(Transform parent)
        {
            string path=Folder+"R35_PaleKeep_Cloth.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh) { mesh=new Mesh { name="R35_PaleKeep_Cloth" }; AssetDatabase.CreateAsset(mesh,path); }
            // Rewrite the owned pass-1 mesh in place so old braid strips disappear on existing scenes.
            const float half=1.96f, front=16.27f, back=21.9f;
            mesh.Clear(); mesh.subMeshCount=1;
            mesh.vertices=new[]{new Vector3(-half,0,front),new Vector3(-half,0,back),new Vector3(half,0,front),new Vector3(half,0,back)};
            mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.right,Vector2.one};
            mesh.triangles=new[]{0,1,2,2,1,3}; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh); AssetDatabase.SaveAssetIfDirty(mesh);

            string weavePath=Folder+"R35_PaleKeep_Damask.asset";
            const int width=256,height=384;
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(weavePath);
            if(!tex)
            {
                tex=new Texture2D(width,height,TextureFormat.RGBA32,true,false) {name="R35_PaleKeep_Damask",wrapMode=TextureWrapMode.Clamp,anisoLevel=4};
                AssetDatabase.CreateAsset(tex,weavePath);
            }
            var pixels=new Color32[width*height];
            for(int v=0;v<height;v++)
            for(int u=0;u<width;u++)
            {
                float x=Mathf.Lerp(-half,half,(u+.5f)/width), z=Mathf.Lerp(front,back,(v+.5f)/height);
                pixels[v*width+u]=RoyalCloth(x,z,Noise(x*.67f,z*.72f));
            }
            tex.SetPixels32(pixels); tex.Apply(); EditorUtility.SetDirty(tex); AssetDatabase.SaveAssetIfDirty(tex);
            var go=new GameObject("R35_Dress_Cloth");go.transform.SetParent(parent,false);go.transform.position=Vector3.up*1.017f;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.shadowCastingMode=ShadowCastingMode.Off;
            string woolPath=Folder+"R35_Wool.mat";
            var wool=AssetDatabase.LoadAssetAtPath<Material>(woolPath);
            if(!wool){wool=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(wool,woolPath);}
            wool.SetColor("_BaseColor",Color.white); wool.SetTexture("_BaseMap",tex); wool.SetFloat("_Smoothness",.12f);
            EditorUtility.SetDirty(wool); AssetDatabase.SaveAssetIfDirty(wool); r.sharedMaterial=wool;
        }
        enum Weather { Spark,Mist,Snow,Ash }
        static void PlaceAir(Transform parent,Weather kind,Vector3 spot,uint seed)
        {
            var go=new GameObject("R35_Dress_Air_"+seed);go.transform.SetParent(parent,false);go.transform.position=spot;
            var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            bool mist=kind==Weather.Mist,snow=kind==Weather.Snow,ash=kind==Weather.Ash;
            ps.useAutoRandomSeed=false;ps.randomSeed=seed;
            var main=ps.main;main.loop=true;main.playOnAwake=true;main.duration=5;main.maxParticles=mist ? 12 : 44;
            main.simulationSpace=ParticleSystemSimulationSpace.World; main.startLifetime=new ParticleSystem.MinMaxCurve(mist ? 3.5f : 1.7f,mist ? 5.3f : 3.0f);
            main.startSpeed=0;main.startSize=mist ? new ParticleSystem.MinMaxCurve(.32f,.82f) :
                snow ? new ParticleSystem.MinMaxCurve(.025f,.060f) : new ParticleSystem.MinMaxCurve(.018f,.046f);
            main.startColor=H(mist ? "56998C" : snow ? "A4CBE8" : ash ? "B87C47" : "FFC083");
            var em=ps.emission;em.rateOverTime=mist ? 1.35f : snow ? 6 : 3.4f;
            var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=mist ? new Vector3(4,.20f,1.3f) :
                snow ? new Vector3(4.2f,1,2.3f) : new Vector3(1.2f,.45f,1.2f);
            var vel=ps.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;
            vel.x=mist ? .26f : .34f;vel.y=mist ? .025f : snow ? -.65f : .51f;vel.z=.10f;
            var g=new Gradient();float alpha=mist ? .18f : snow ? .72f : .78f;
            g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(alpha,.24f),new GradientAlphaKey(alpha*.68f,.68f),new GradientAlphaKey(0,1)});
            var life=ps.colorOverLifetime;life.enabled=true;life.color=new ParticleSystem.MinMaxGradient(g);
            var r=go.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=AirMaterial();r.maxParticleSize=mist ? .038f : .009f;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        }
        static Material AirMaterial()
        {
            string path=Folder+"R35_Air.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m)return m;
            string maskPath=Folder+"R35_AirMask.asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            if(!tex)
            {
                const int size=32;tex=new Texture2D(size,size,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
                var pixels=new Color32[size*size];
                for(int y=0;y<size;y++)for(int x=0;x<size;x++){float u=(x+.5f)/size*2-1,v=(y+.5f)/size*2-1;
                    pixels[y*size+x]=new Color(1,1,1,1-Fade(.08f,1,Mathf.Sqrt(u*u+v*v)));}
                tex.SetPixels32(pixels);tex.Apply();AssetDatabase.CreateAsset(tex,maskPath);
            }
            m=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);m.SetOverrideTag("RenderType","Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=(int)RenderQueue.Transparent;
            m.SetTexture("_BaseMap",tex);m.SetColor("_BaseColor",Color.white);AssetDatabase.CreateAsset(m,path);return m;
        }

        static bool OutsideFootprint(Site s,Vector3 centre,float xRadius,float zRadius)
        {
            for(int j=-1;j<=1;j++)
            for(int i=-1;i<=1;i++)
                if(!s.Outside(centre.x+i*xRadius,centre.z+j*zRadius)) return false;
            return true;
        }

        static void ValidateDressing(Site s)
        {
            if(s.dress.GetComponentsInChildren<Collider>(true).Length!=0)
                throw new InvalidOperationException("Dressing introduced a collider");
            var lights=s.dress.GetComponentsInChildren<Light>(true);
            if(lights.Length>6 || lights.Any(l=>l.type!=LightType.Point || l.shadows!=LightShadows.None || l.lightmapBakeType!=LightmapBakeType.Realtime))
                throw new InvalidOperationException("Dressing exceeded the realtime point light budget");
            var ps=s.dress.GetComponentsInChildren<ParticleSystem>(true);
            if(ps.Length>6 || ps.Any(p=>p.main.maxParticles>200))throw new InvalidOperationException("Particle budget exceeded");
            foreach(var p in ps)
                if(!OutsideFootprint(s,p.transform.position,4f,2.5f))
                    throw new InvalidOperationException("Particle drift overlaps the playable footprint: "+p.name);
            foreach(var r in s.dress.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!r.name.StartsWith("R35_Dress_",StringComparison.Ordinal))throw new InvalidOperationException("Unexpected mesh name "+r.name);
                var b=r.bounds;
                if(b.size.y>=1 && (!r.transform.IsChildOf(s.dress.Find("R35_Dress_Margins")) ||
                    !OutsideFootprint(s,b.center,b.extents.x,b.extents.z)))
                    throw new InvalidOperationException("Interior dressing exceeds one metre: "+r.name);
            }
        }
    }
}

