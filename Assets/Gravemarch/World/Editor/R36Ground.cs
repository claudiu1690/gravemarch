using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static partial class R36Ground
    {
        const string Folder = WorldKit.GenDir + "R36Ground/";
        const string RootName = "R36_Ground";
        const string Abbey = "Battle_VesperAbbey", Town = "Battle_Cinderwick";

        public static void ApplyPass1() => ApplyFields(1);
        public static void ApplyPass2() => ApplyFields(2);
        public static void ApplyPass3() => ApplyFields(3);
        public static void ApplyPass4() => ApplyFields(4);

        static void ApplyFields(int pass)
        {
            CheckEditMode();
            if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
                AssetDatabase.CreateFolder(WorldKit.GenDir.TrimEnd('/'),"R36Ground");
            try
            {
                Apply(Abbey,pass);
                Apply(Town,pass);
            }
            catch
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                throw;
            }
        }

        public static void Render(string tag)
        {
            if (string.IsNullOrEmpty(tag) || !System.Text.RegularExpressions.Regex.IsMatch(tag,@"\A[A-Za-z0-9][A-Za-z0-9_-]{0,48}\z"))
                throw new ArgumentException("Expected a single capture tag, such as pass1.",nameof(tag));
            CheckEditMode();
            R35SceneryShots.RenderGround(tag);
        }

        public static void LanePlayer()
        {
            const string directory="Builds/Player_r36_ground";
            R35SceneryShots.OutputDirectory(directory,"2026-11-26");
            R35SceneryShots.BuildLanePlayer(directory+"/Gravemarch.exe");
        }
        public static void Pass1AndPlayer()
        {
            ApplyPass1();
            Render("pass1");
            LanePlayer();
        }

        public static void Pass2AndPlayer()
        {
            ApplyPass2();
            Render("pass2");
            LanePlayer();
        }

        public static void Pass3AndPlayer()
        {
            ApplyPass3();
            Render("pass3");
            LanePlayer();
        }

        public static void Pass4AndPlayer()
        {
            ApplyPass4();
            Render("pass4");
            LanePlayer();
        }

        static void CheckEditMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use edit mode.");
            for (int i=0;i<SceneManager.sceneCount;i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("An open scene has unsaved edits.");
        }

        static T Asset<T>(string path) where T:Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException("Missing owned ground source",path);

        static Material MaterialCopy(string name,Material source)
        {
            string path=Folder+name+".mat";
            var copy=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (copy) EditorUtility.CopySerialized(source,copy);
            else { copy=new Material(source); AssetDatabase.CreateAsset(copy,path); }
            copy.name=name;
            return copy;
        }

        static void Apply(string sceneName,int pass)
        {
            var scene=EditorSceneManager.OpenScene(WorldKit.SceneDir+sceneName+".unity",OpenSceneMode.Single);
            var roots=scene.GetRootGameObjects();
            var field=roots.Single(o=>o.name==sceneName);
            var ground=field.transform.Find("GroundVisual").GetComponent<MeshRenderer>();
            var site=new Site(field,ground,sceneName==Abbey,pass);
            string original=WorldKit.GenDir+"R35Scenery/R35M_Ground"+(site.abbey
                ? "VesperAbbey_161a144369a1b9a4e8182f3c5b96f304" : "Cinderwick_90f09b497f4678b4aa5f18f58fd24c0a")+".mat";
            var baseMaterial=Asset<Material>(original);
            if (ground.sharedMaterials.Length!=1 || (ground.sharedMaterial!=baseMaterial &&
                AssetDatabase.GetAssetPath(ground.sharedMaterial)!=Folder+site.key+".mat"))
                throw new InvalidOperationException("Unexpected ground binding in "+sceneName);
            var old=roots.SingleOrDefault(o=>o.name==RootName);
            if (old && old.GetComponentsInChildren<Component>(true).Any(c=>!c ||
                !(c is Transform || c is MeshRenderer || c is MeshFilter) ||
                (c.gameObject!=old && !c.name.StartsWith("R36_Ground_",StringComparison.Ordinal))))
                throw new InvalidOperationException("Unexpected object in "+RootName);

            var material=BakeMaterial(site,baseMaterial);
            if (old) Object.DestroyImmediate(old);
            var root=new GameObject(RootName);
            if (site.abbey) PlantShoulders(site,root.transform);
            ground.sharedMaterial=material;
            EditorUtility.SetDirty(ground);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save "+scene.path);
            Debug.Log($"[R36Ground] {sceneName}: one ground material, {root.GetComponentsInChildren<MeshRenderer>().Length} shoulder clumps.");
        }

        sealed class Site
        {
            public readonly bool abbey,pass2,pass3,pass4;
            public readonly string key;
            public readonly Bounds bounds;
            public readonly R35Scenery.Road road;
            public readonly Vector2[] stops;
            public readonly List<Vector3> fires=new List<Vector3>(); // x/z in xy, scorch radius in z
            public readonly List<Vector2> doors=new List<Vector2>();
            public readonly List<Vector2> rubble=new List<Vector2>();
            public readonly List<Vector2> ruinEdges=new List<Vector2>();
            public readonly List<Vector2> fence=new List<Vector2>(), graves=new List<Vector2>();
            public readonly Vector2[] clearings;
            readonly Vector3[] vertices;
            readonly int cols,rows;
            readonly float cell;

            public Site(GameObject field,MeshRenderer ground,bool abbey,int pass)
            {
                this.abbey=abbey;
                pass2=pass>=2;
                pass3=pass>=3;
                pass4=pass>=4;
                key=field.name.Substring("Battle_".Length);
                var mesh=ground.GetComponent<MeshFilter>().sharedMesh;
                if (!mesh || !mesh.isReadable || ground.localToWorldMatrix!=Matrix4x4.identity)
                    throw new InvalidOperationException("Expected the original world-aligned March terrain.");
                vertices=mesh.vertices; bounds=mesh.bounds;
                cols=Array.FindIndex(vertices,v=>v.z!=vertices[0].z);
                if (cols<2 || vertices.Length%cols!=0) throw new InvalidOperationException("Unknown ground grid.");
                rows=vertices.Length/cols; cell=vertices[1].x-vertices[0].x;
                var markers=field.GetComponent<BattleMarkers>();
                stops=markers.route.Select(t=>new Vector2(t.position.x,t.position.z)).ToArray();
                clearings=field.transform.Find("Markers").GetComponentsInChildren<Transform>(true)
                    .Where(t=>t.name=="HeroStart" || t.name=="CaptainSpot" || t.name.StartsWith("StartCorner_") ||
                        t.name.StartsWith("Spawn_") || t.name.StartsWith("Place_"))
                    .Select(t=>new Vector2(t.position.x,t.position.z)).ToArray();
                if (stops.Length!=9) throw new InvalidOperationException("Expected the nine authored route stops.");
                road=new R35Scenery.Road(stops);
                foreach (Transform t in field.transform.Find("Fx"))
                {
                    var p=t.position;
                    if (!t.gameObject.activeInHierarchy || !t.name.StartsWith("Flame_",StringComparison.Ordinal) ||
                        p.y>Height(p.x,p.z)+5) continue;
                    float radius=t.name=="Flame_House" || t.name=="Flame_Pyre" || t.name=="Flame_Furnace" ? 5.2f : 2.15f;
                    fires.Add(new Vector3(p.x,p.z,radius));
                }
                foreach (var t in field.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.StartsWith("SM_Bld_Wall_",StringComparison.Ordinal) && t.name.Contains("Door") &&
                        t.position.y<Height(t.position.x,t.position.z)+2)
                        doors.Add(new Vector2(t.position.x,t.position.z));
                    if (!pass2 || !t.gameObject.activeInHierarchy) continue;
                    var xz=new Vector2(t.position.x,t.position.z);
                    if (pass3 && !abbey && (t.name.StartsWith("SM_Bld_Wall_Ruin_",StringComparison.Ordinal) ||
                        t.name.StartsWith("SM_Bld_Wall_Door_Ruin_",StringComparison.Ordinal) ||
                        t.name.StartsWith("SM_Env_Rubble_Brick_",StringComparison.Ordinal)))
                        ruinEdges.Add(xz);
                    if (t.name.StartsWith("SM_Prop_Rubble_Pile_Burnt_",StringComparison.Ordinal)) rubble.Add(xz);
                    else if (t.name.StartsWith("SM_Bld_Fence_Cemetary_",StringComparison.Ordinal)) fence.Add(xz);
                    else if (t.name.StartsWith("SM_Prop_Tomb_Stone_",StringComparison.Ordinal)) graves.Add(xz);
                }
                foreach (var gate in new[]{markers.holdGateA,markers.holdGateB})
                    if (gate) doors.Add(new Vector2(gate.transform.position.x,gate.transform.position.z));
                if (fires.Count==0 || doors.Count==0) throw new InvalidOperationException("Missing authored fire or doorway locations in "+key);
            }

            public float Height(float x,float z)
            {
                float u=Mathf.Clamp((x-vertices[0].x)/cell,0,cols-1.001f);
                float v=Mathf.Clamp((z-vertices[0].z)/cell,0,rows-1.001f);
                int i=(int)v*cols+(int)u; float a=u-(int)u,b=v-(int)v;
                if (a+b<=1) return vertices[i].y*(1-a-b)+vertices[i+1].y*a+vertices[i+cols].y*b;
                return vertices[i+cols+1].y*(a+b-1)+vertices[i+1].y*(1-b)+vertices[i+cols].y*(1-a);
            }
        }

        static void PlantShoulders(Site site,Transform root)
        {
            var grass=Asset<GameObject>(WorldKit.DFA+"Environment/SM_Env_Plant_Grass_02.prefab");
            var fern=Asset<GameObject>(WorldKit.DFA+"Environment/SM_Env_Plant_Fern_01.prefab");
            var plantMaterial=MaterialCopy("VesperAbbey_Foliage",grass.GetComponent<MeshRenderer>().sharedMaterial);
            if (grass.GetComponent<MeshRenderer>().sharedMaterial!=fern.GetComponent<MeshRenderer>().sharedMaterial)
                throw new InvalidOperationException("The two plants require different atlas bindings.");
            plantMaterial.enableInstancing=true;
            EditorUtility.SetDirty(plantMaterial); AssetDatabase.SaveAssetIfDirty(plantMaterial);
            var rng=new System.Random(3601);
            float Range(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
            // Include the landing and the broad fight pockets as well as the long road.
            float[] stations={-.025f,.018f,.051f,.084f,.14f,.22f,.305f,.34f,.41f,.49f,.52f,.61f,.71f,.79f,.89f,.97f};
            for (int i=0;i<stations.Length;i++)
            foreach (int side in new[]{-1,1})
            for (int j=0;j<2;j++)
            {
                float z=Mathf.LerpUnclamped(site.stops[0].y,site.stops[8].y,stations[i])+Range(-1.5f,1.5f)+j*1.1f;
                float x=site.road.CentreX(z), edge=Range(1.35f,2.9f)+j*.6f;
                while (site.road.Edge(x,z)<edge || site.clearings.Any(p=>(p-new Vector2(x,z)).sqrMagnitude<4f))
                {
                    x+=side*.32f;
                    if (Mathf.Abs(x)>80) throw new InvalidOperationException("No free shoulder at z="+z);
                }
                bool frond=j==1 && i%2==0;
                Place(x,z,frond,i+"_"+(side<0 ? "W" : "E")+j,.32f,.56f);
            }
            if (!site.pass2) return;
            // Put groups at the feet of the existing fence and burial stones. Even a
            // grave inside a paved fight pocket cannot pull a clump onto the floor.
            Margins(site.fence,"Fence",16);
            Margins(site.graves,"Grave",16);
            for (int i=0;i<stations.Length;i++)
            foreach (int side in new[]{-1,1})
            {
                float z=Mathf.LerpUnclamped(site.stops[0].y,site.stops[8].y,stations[i])+Range(-2,2);
                float x=site.road.CentreX(z);
                while (site.road.Edge(x,z)<.22f && Mathf.Abs(x)<80) x+=side*.20f;
                if (site.road.Edge(x,z)<.22f || !Clear(x,z)) continue;
                Place(x,z,false,"Verge"+i+"_"+(side<0 ? "W" : "E"),.42f,.64f);
            }

            bool Clear(float x,float z) => !site.clearings.Any(p=>(p-new Vector2(x,z)).sqrMagnitude<4f);

            void Margins(List<Vector2> anchors,string label,int groups)
            {
                var sites=anchors.Where(p=>site.road.Edge(p.x,p.y)>2 && site.road.Edge(p.x,p.y)<32)
                    .OrderBy(p=>p.y).ThenBy(p=>p.x).ToArray();
                int n=Math.Min(groups,sites.Length);
                for (int i=0;i<n;i++)
                {
                    var p=sites[(2*i+1)*sites.Length/(2*n)];
                    var toward=new Vector2(Mathf.Sign(site.road.CentreX(p.y)-p.x),0);
                    for (int j=0;j<3;j++)
                    {
                        var q=p+toward*Range(.8f,1.7f)+new Vector2(0,(j-1)*.85f+Range(-.25f,.25f));
                        if (site.road.Edge(q.x,q.y)<1 || !Clear(q.x,q.y)) continue;
                        Place(q.x,q.y,j==1,label+i+"_"+j,.46f,.80f);
                    }
                }
            }

            void Place(float x,float z,bool frond,string suffix,float minHeight,float maxHeight)
            {
                var mesh=(frond ? fern : grass).GetComponent<MeshFilter>().sharedMesh;
                var plant=new GameObject("R36_Ground_"+(frond ? "Fern_" : "Tuft_")+suffix);
                plant.transform.SetParent(root,false);
                var b=mesh.bounds;
                float height=Range(minHeight,maxHeight);
                float width=maxHeight>.56f ? Range(1.1f,1.7f) : Range(.78f,1.24f);
                float scale=Mathf.Min(height/b.size.y,width/Mathf.Max(b.size.x,b.size.z));
                plant.transform.localScale=Vector3.one*scale;
                plant.transform.rotation=Quaternion.Euler(0,Range(0,360),0);
                plant.transform.position=new Vector3(x,site.Height(x,z)-b.min.y*scale-.025f,z);
                plant.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=plant.AddComponent<MeshRenderer>(); r.sharedMaterial=plantMaterial;
                r.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
    }
}
