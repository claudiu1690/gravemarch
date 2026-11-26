using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using static WorldKit;

namespace Gravemarch.WorldEditor
{
    public static partial class R36Hall
    {
        internal const string ScenePath = "Assets/Gravemarch/World/Scenes/Battle_PaleKeep.unity";
        internal const string Folder = "Assets/Gravemarch/World/Generated/R36Hall/";
        const string RootName = "R36_Hall";
        const string FB = DFO + "Buildings/SM_Bld_", FP = DFO + "Props/SM_Prop_";
        const string AB = DFA + "Building/SM_Bld_", AP = DFA + "Props/SM_Prop_";
        const string DB = "Assets/Synty/PolygonDungeonRealms/Prefabs/Buildings/SM_Bld_";
        const string DP = "Assets/Synty/PolygonDungeonRealms/Prefabs/Props/SM_Prop_";
        static readonly List<string> report = new();
        static readonly HashSet<string> missingPaths = new();
        static Transform hall;
        static BattleMarkers markers;

        internal static string Pass
        {
            get
            {
                var args = Environment.GetCommandLineArgs();
                int i = Array.FindIndex(args, a => a.Equals("-hallpass", StringComparison.OrdinalIgnoreCase));
                if (i < 0) return "final";
                if (i + 1 < args.Length && new[] {"pass1","pass2","pass3","final"}.Contains(args[i+1])) return args[i+1];
                throw new ArgumentException("-hallpass expects pass1, pass2, pass3 or final.");
            }
        }

        internal static string OutputDirectory(string relative)
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", relative));
            return Directory.CreateDirectory(path).FullName;
        }

        internal static string PassDirectory(string pass) => OutputDirectory("docs/shots/round36/hall/" + pass);

        public static void BuildRenderAndPlayer()
        {
            Build();
            R36HallShots.Render(Pass);
            R36HallShots.LanePlayer();
        }

        public static void Build()
        {
            string dir = PassDirectory(Pass);
            report.Clear();
            missingPaths.Clear();
            surfaceCache.Clear();
            atlasCache.Clear();
            try
            {
                OutputDirectory(Folder);
                AssetDatabase.ImportAsset(Folder.TrimEnd('/'), ImportAssetOptions.ForceSynchronousImport);
                var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                markers = scene.GetRootGameObjects().Select(o => o.GetComponent<BattleMarkers>()).Single(m => m);
                var field = markers.transform;
                var before = ColliderState(scene);
                var markerJson = EditorJsonUtility.ToJson(markers);
                var anchors = field.Find("Markers").GetComponentsInChildren<Transform>(true).ToDictionary(t=>t,t=>t.localToWorldMatrix);
                report.Add("Before: " + Counts(scene));
                report.Add("Collider census before: " + string.Join(" | ", before.Values.OrderBy(v=>v)));
                var previous = scene.GetRootGameObjects().FirstOrDefault(o=>o.name == RootName);
                // Battle.FindSources also discovers some buried bailey graves by renderer name and XZ.
                // Keep those legacy source coordinates as non-drawing sockets across independent rebuilds.
                var sockets = new List<Vector3>();
                var oldGraves = previous ? previous.transform.Find("Court emergence sockets") : field.Find("Bailey");
                if (oldGraves)
                    foreach (var r in oldGraves.GetComponentsInChildren<MeshRenderer>(true))
                        if (r.name.Contains("Grave")) sockets.Add(r.transform.position);
                string proxySet = previous && previous.GetComponentsInChildren<MeshFilter>().Any(f=>f.sharedMesh &&
                    AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Folder+"A_ShadowProxy_")) ? "B" : "A";
                if (previous) Object.DestroyImmediate(previous);
                hall = new GameObject(RootName).transform;
                RemoveOutdoors(scene,field);
                var socketGroup = Group(hall,"Court emergence sockets");
                foreach (var position in sockets)
                {
                    var socket = Group(socketGroup,"Grave emergence");
                    socket.position = position;
                    socket.gameObject.AddComponent<MeshRenderer>().enabled = false;
                }
                Architecture();
                Aisles();
                ThroneEnd(field);
                Surfaces(field);
                Lighting(field);
                Merge(hall,proxySet);
                ValidateGeometry(scene);
                if (!anchors.All(pair=>pair.Key && pair.Value.Equals(pair.Key.localToWorldMatrix)) ||
                    markerJson != EditorJsonUtility.ToJson(markers))
                    throw new InvalidOperationException("A battle marker changed.");
                var after = ColliderState(scene);
                report.Add("Collider census after: " + string.Join(" | ",after.Values.OrderBy(v=>v)));
                if (after.Count != before.Count || before.Any(p=>!after.TryGetValue(p.Key,out var value) || value!=p.Value))
                    throw new InvalidOperationException("The authored collision changed.");
                Physics.SyncTransforms();
                int added = NavGrid.Solidify();
                Physics.SyncTransforms();
                var grid = NavGrid.Build(markers.heroStart.position,markers.radius);
                var transient = GameObject.Find("GM_SolidProps");
                if (transient) Object.DestroyImmediate(transient);
                report.Add($"Round 35 player / new editor: walkable 2358 / {grid.Walkable} m2; solid props 0 / {added}.");
                if (grid.Walkable != 2358 || added != 0) throw new InvalidOperationException("Navigation differs from the R35 player.");
                report.Add("After: " + Counts(scene));
                if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("Could not save "+ScenePath);
                report.Add("Saved " + ScenePath);
            }
            catch (Exception ex) { report.Add("FAILED " + ex); throw; }
            finally
            {
                foreach (string p in missingPaths.OrderBy(s=>s)) report.Add("Missing prefab: "+p);
                File.WriteAllLines(Path.Combine(dir,"build_report.txt"),report);
                Debug.Log("[R36Hall] " + report.LastOrDefault() + " | " + dir);
            }
        }

        static Dictionary<Collider,string> ColliderState(Scene scene) => scene.GetRootGameObjects()
            .SelectMany(o=>o.GetComponentsInChildren<Collider>(true)).ToDictionary(c=>c,
                c=>c.name+" layer="+c.gameObject.layer+" world="+c.transform.localToWorldMatrix.ToString("R")+" "+EditorJsonUtility.ToJson(c));

        static Transform[] Children(Transform t) => t ? t.Cast<Transform>().ToArray() : Array.Empty<Transform>();

        static void RemoveOutdoors(Scene scene, Transform field)
        {
            var removed = new Dictionary<string,int>();
            void Cut(Transform t)
            {
                if (!t) return;
                if (t.GetComponentInChildren<Collider>(true)) throw new InvalidOperationException("Collider in removal candidate "+t.name);
                string key=t.parent ? t.parent.name+"/"+t.name : t.name;
                removed.TryGetValue(key,out int n); removed[key]=n+1;
                Object.DestroyImmediate(t.gameObject);
            }
            foreach (string name in new[]{"Parapet","Bailey","Keep","Shadows","Lighting/Wightlight"}) Cut(field.Find(name));
            foreach (var p in Children(field.Find("Props")))
            {
                if (p.name=="SM_Prop_Throne_01") continue;
                if (p.name.StartsWith("SM_Env_Bones"))
                {
                    float h = BoundsOf(p.gameObject).size.y;
                    if (h>.18f) FitHeight(p.gameObject,.18f);
                    continue;
                }
                Cut(p);
            }
            foreach (var f in Children(field.Find("Fx")))
                if (!(f.name.StartsWith("Ward_") || f.name=="DaisRune" || f.name=="GraveFlame" ||
                      f.name=="WightMotes" || f.name=="FX_Fog_01")) Cut(f);
            foreach (var l in Children(field.Find("Lights"))) if (l.name!="Light_Grave") Cut(l);
            var oldDress = scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="R35_Scenery");
            if (oldDress)
            {
                var cloth = oldDress.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="R35_Dress_Cloth");
                cloth.SetParent(field.Find("Architecture"),true);
                Cut(oldDress.transform);
            }
            // The old joint exterior casters also included the steps and chair.
            foreach (var t in new[]{field.Find("Stairs"),field.Find("Architecture/Dais"),field.Find("Architecture/ThronePedestal"),
                                     field.Find("Props/SM_Prop_Throne_01")})
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode=ShadowCastingMode.On;
            report.Add("Removed: "+(removed.Count==0 ? "(no outdoor groups present)" :
                string.Join(", ",removed.OrderBy(p=>p.Key).Select(p=>p.Key+" x"+p.Value))));
        }

        static void Merge(Transform root,string set)
        {
            // MergeShadows normally sets up the shared material even when it already exists.
            // Verify those exact properties first and never save or change the shared asset's contents.
            var shared = AssetDatabase.LoadAssetAtPath<Material>(GenDir+"World_ShadowProxy.mat");
            if (!shared || shared.shader.name!="Universal Render Pipeline/Lit" ||
                shared.GetFloat("_Cull")!=0 || shared.GetColor("_BaseColor")!=Color.black)
                throw new InvalidOperationException("Expected the existing two-sided World_ShadowProxy material.");
            bool dirty = EditorUtility.IsDirty(shared);
            try { report.Add(MergeShadows(root,"R36Hall/"+set)); }
            finally { if (!dirty) EditorUtility.ClearDirty(shared); }
        }

        static string Resolve(params string[] choices)
        {
            foreach (var candidate in choices)
            {
                string p = candidate+".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(p)) return p;
                if (missingPaths.Add(p)) Debug.LogWarning("[R36Hall] Missing "+p);
            }
            throw new FileNotFoundException("Missing all owned alternatives: "+string.Join(", ",choices));
        }

        static string BuildingFallback(string path)
        {
            if(path.Contains("Rafters")) return FB+"Rafters_02";
            if(path.Contains("Corner_Tower")) return FB+"Corner_Tower_03";
            if(path.Contains("Pillar_Top")) return FB+"L_Pillar_Top_02";
            if(path.Contains("Pillar_Half")) return FB+"L_Pillar_Half_03";
            if(path.Contains("Pillar")) return FB+"L_Pillar_04";
            if(path.Contains("Floor")) return FB+"Floor_Tile_02";
            if(path.Contains("Rubble") || path.Contains("Damaged")) return FB+"Wall_L_Damaged_03";
            if(path.Contains("Trim")) return FB+"Wall_L_Trim_03";
            if(path.Contains("Window")) return FB+"Wall_L_Window_03";
            if(path.Contains("Statue_Base")) return FB+"L_Pillar_Top_02";
            return FB+"Wall_L_01";
        }

        static GameObject Piece(Transform parent,string label,string path,Vector3 foot,Vector3 size,
                                float yaw=0,string finish="Stone",string fallback=null,Quaternion? tip=null)
        {
            var go=Put(Resolve(path,fallback ?? BuildingFallback(path)),parent,Vector3.zero,0,1,true,true,isStatic:false);
            if(go.GetComponentInChildren<ParticleSystem>(true))
            {
                TintParticles(go,Hex("FFE3AD"));
                foreach(var particles in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    particles.sharedMaterials=particles.sharedMaterials.Select(FlameFinish).ToArray();
            }
            // Remove coloured glass, leaving the actual Synty tracery. No renderer with a
            // NavGrid solid keyword survives under a decorative shaft, effigy or ruined drum.
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (r.name.IndexOf("Glass",StringComparison.OrdinalIgnoreCase)>=0) { r.enabled=false; continue; }
                bool flag=r.name.EndsWith("_Flag",StringComparison.Ordinal);
                bool wall=label.StartsWith("Wall",StringComparison.Ordinal);
                r.sharedMaterials=r.sharedMaterials.Select(m=>Finish(m,finish)).ToArray();
                r.name=flag ? r.name : (wall ? "Wall " : "")+label+" mesh";
                r.receiveShadows=true;
                if (size.y<.5f && foot.y<.1f) r.shadowCastingMode=ShadowCastingMode.Off;
            }
            go.name=label;
            if (tip.HasValue) go.transform.rotation=tip.Value;
            var b=DrawnBounds(go);
            float Factor(float dim,float desired) => dim>.0001f && desired>0 ? desired/dim : 1;
            // Scale in the pre-yaw room axes, including pieces lying on their sides.
            var mount=Group(parent,label+" mounting");
            go.transform.SetParent(mount,true);
            mount.localScale=new Vector3(Factor(b.size.x,size.x),Factor(b.size.y,size.y),Factor(b.size.z,size.z));
            mount.rotation=Quaternion.Euler(0,yaw,0);
            b=DrawnBounds(go);
            mount.position+=foot-new Vector3(b.center.x,b.min.y,b.center.z);
            return go;
        }

        static Bounds DrawnBounds(GameObject go)
        {
            var renderers=go.GetComponentsInChildren<Renderer>().Where(r=>r.enabled &&
                (r is MeshRenderer || r is SkinnedMeshRenderer)).ToArray();
            if (renderers.Length==0) throw new InvalidOperationException("No visible mesh on "+go.name);
            var b=renderers[0].bounds;
            foreach (var r in renderers.Skip(1)) b.Encapsulate(r.bounds);
            return b;
        }

        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static string N(int i) => i.ToString("00");
    }
}
