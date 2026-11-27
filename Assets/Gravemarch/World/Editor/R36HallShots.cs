using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static class R36HallShots
    {
        const int W=1600,H=900;
        public static void RenderPass1() => Render("pass1");
        public static void RenderPass2() => Render("pass2");
        public static void RenderPass3() => Render("pass3");
        public static void RenderFinal() => Render("final");
        public static void LanePlayer()
        {
            if(Environment.GetCommandLineArgs().Contains("-nodebugpanel")) throw new ArgumentException("LanePlayer requires GM_DEBUG.");
            R36Hall.OutputDirectory("Builds/Player_r36_hall");
            R35SceneryShots.BuildLanePlayer("Builds/Player_r36_hall/Gravemarch.exe");
        }

        struct View
        {
            internal string name;
            internal Vector3 focus,eye;
            internal Quaternion rotation;
            internal float fov,zoom;
        }

        internal static void Render(string pass)
        {
            string dir=Path.Combine(R36Hall.PassDirectory(pass),"editor");
            Directory.CreateDirectory(dir);
            using var stats=new StreamWriter(Path.Combine(dir,"stats.txt")) {AutoFlush=true};
            int oldQuality=QualitySettings.GetQualityLevel();
            bool oldAsync=ShaderUtil.allowAsyncCompilation;
            bool heroLayers=Physics.GetIgnoreLayerCollision(1,8),foeLayers=Physics.GetIgnoreLayerCollision(1,9);
            var random=UnityEngine.Random.state;
            var temporary=new List<Object>();
            View[] views=null; Vector3 start=default,seat=default;
            try
            {
                int pc=Array.IndexOf(QualitySettings.names,"PC");
                if(pc<0) throw new InvalidOperationException("Missing PC quality tier");
                if(pc!=oldQuality) QualitySettings.SetQualityLevel(pc,true);
                ShaderUtil.allowAsyncCompilation=false;
                var urp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if(!urp || !urp.supportsHDR) throw new InvalidOperationException("Expected HDR URP.");
                stats.WriteLine($"{pass}, Unity {Application.unityVersion}, PC {AssetDatabase.GetAssetPath(urp)}, {W}x{H} sRGB PNG");
                stats.WriteLine("HSV on encoded PNG pixels. Eligible S > .45, V > .25. Red 345..360 or 0..15 degrees; magenta 285..335. Percentages of entire frame and of eligible pixels; mean S over entire frame.");
                foreach(string path in new[]{R36Hall.ScenePath,WorldKit.SceneDir+"Battle_KeepTerrace.unity"})
                {
                    var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
                    var roots=scene.GetRootGameObjects();
                    stats.WriteLine(scene.name+" | "+R36Hall.Counts(scene));
                    var volumes=roots.SelectMany(o=>o.GetComponentsInChildren<Volume>()).Where(v=>v.isActiveAndEnabled && v.isGlobal && v.weight>0);
                    foreach(var volume in volumes) stats.WriteLine("  scene post "+AssetDatabase.GetAssetPath(volume.sharedProfile));
                    bool hall=path==R36Hall.ScenePath;
                    if(hall)
                    {
                        var bm=Object.FindAnyObjectByType<BattleMarkers>();
                        start=bm.heroStart.position; seat=bm.bossSeat.position;
                    }
                    var observer=new GameObject("Review observer"){layer=8};
                    var cam=new GameObject("R36 Review Camera"){tag="MainCamera"}.AddComponent<Camera>();
                    cam.enabled=false;cam.aspect=W/(float)H;cam.nearClipPlane=.1f;cam.farClipPlane=600;
                    cam.allowHDR=true;cam.allowMSAA=true;cam.clearFlags=CameraClearFlags.Skybox;
                    var data=cam.GetUniversalAdditionalCameraData();
                    data.renderPostProcessing=true;data.renderShadows=true;data.requiresDepthTexture=true;
                    data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;data.SetRenderer(-1);
                    var rig=observer.AddComponent<CameraRig>();
                    rig.cam=cam;rig.target=observer.transform;rig.SendMessage("Awake");
                    var occlusion=cam.gameObject.AddComponent<CameraOccluders>();
                    occlusion.target=observer.transform;occlusion.SendMessage("Start");
                    Physics.SyncTransforms();
                    if(hall) views=Views(rig,start,seat);
                    Body("Hero",start,0,1.85f,8,temporary,stats);
                    Body("Court",seat,180,3.30f,9,temporary,stats);
                    uint seed=3601;
                    foreach(var ps in roots.SelectMany(o=>o.GetComponentsInChildren<ParticleSystem>()).OrderBy(p=>p.transform.position.z).ThenBy(p=>p.name))
                    {
                        ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                        ps.useAutoRandomSeed=false; ps.randomSeed=++seed;
                    }
                    WorldKit.SimulateParticles(3.25f);
                    foreach(var view in views)
                    {
                        rig.SetZoom(view.zoom,true);
                        observer.transform.position=view.focus;
                        cam.transform.SetPositionAndRotation(view.eye,view.rotation); cam.fieldOfView=view.fov;
                        Settle(occlusion);
                        Capture(cam,urp,Path.Combine(dir,scene.name+"_"+view.name+".png"),stats,hall);
                    }
                    // Discard the stand-ins, rig, runtime camera-wall boxes and visual fade state.
                    // Both comparison scenes are opened afresh; rendering has no scene-save path.
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                    foreach(var obj in temporary) if(obj) Object.DestroyImmediate(obj);
                    temporary.Clear();
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                foreach(var obj in temporary) if(obj) Object.DestroyImmediate(obj);
                Physics.IgnoreLayerCollision(1,8,heroLayers); Physics.IgnoreLayerCollision(1,9,foeLayers);
                UnityEngine.Random.state=random;
                if(QualitySettings.GetQualityLevel()!=oldQuality) QualitySettings.SetQualityLevel(oldQuality,true);
                ShaderUtil.allowAsyncCompilation=oldAsync;
            }
        }

        static View[] Views(CameraRig rig,Vector3 start,Vector3 throne)
        {
            View Game(string name,Vector3 foot,float zoom,float yaw,bool widest=false)
            {
                float k=Mathf.SmoothStep(0,1,zoom);
                var dir=Quaternion.Euler(0,yaw,0);
                var safe=foot+Vector3.up*(rig.pivotHeight+.05f);
                var shoulder=safe+dir*Vector3.right*rig.shoulder;
                var high=foot+Vector3.up*1.05f-dir*Vector3.forward*1.2f;
                var rot=Quaternion.Euler(Mathf.Lerp(14,rig.highPitch,k),yaw,0);
                float dist=Mathf.Lerp(rig.distance,widest ? rig.highDistMax : rig.highDistMin,k);
                var eye=Vector3.Lerp(shoulder,high,k)+rot*Vector3.back*dist;
                var ray=eye-safe;
                float collision=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.3f,.6f,zoom));
                if(collision>0 && CameraRig.CamCast(safe,ray.normalized,ray.magnitude,out float hit,out _))
                    eye=Vector3.Lerp(eye,safe+ray.normalized*Mathf.Max(CameraRig.MinCamDist,hit-.25f),collision);
                if(CameraRig.GroundBelow(eye,out var ground)) eye.y=Mathf.Max(eye.y,ground+CameraRig.GroundClear);
                return new View{name=name,focus=foot,eye=eye,rotation=rot,fov=Mathf.Lerp(60,rig.highFov,k),zoom=zoom};
            }
            // At the maximum legal distance (22 m, 40 degrees) the room cannot fit in one
            // frame. Keep that measurement and provide a separately labelled whole-room plate.
            var overviewRot=Quaternion.Euler(54,0,0);
            return new[]{Game("1_high_start",start,1,0),Game("2_mid",Vector3.zero,.5f,0),
                Game("3_widest",Vector3.zero,1,0,true),Game("4_third",start,0,0),
                Game("5_low_east",Vector3.zero,0,90),Game("6_low_south_from_dais",throne+Vector3.left*2.8f,0,180),
                new View{name="7_whole_hall_overview",focus=Vector3.zero,eye=new Vector3(0,4,1)-overviewRot*Vector3.forward*109,
                         rotation=overviewRot,fov=40,zoom=1}};
        }

        static void Settle(CameraOccluders occlusion)
        {
            occlusion.SendMessage("LateUpdate");
            // R35's deterministic settle of the real runtime fade; batch frames have no game delta time.
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            if(typeof(CameraOccluders).GetField("fadeA",flags)?.GetValue(occlusion) is Dictionary<Renderer,float> alpha &&
                typeof(CameraOccluders).GetField("hidden",flags)?.GetValue(occlusion) is HashSet<Renderer> hidden)
                foreach(var r in alpha.Keys.ToArray()) alpha[r]=hidden.Contains(r) ? CameraOccluders.FadeAlpha : 1;
            occlusion.SendMessage("LateUpdate");
        }

        static void Body(string name,Vector3 foot,float yaw,float height,int layer,List<Object> temporary,TextWriter stats)
        {
            var root=new GameObject("Scale "+name);
            var graph=default(PlayableGraph);
            try
            {
                GameObject model;
                if(name=="Hero") model=HeroBody.Create(root.transform,new HeroLook()).gameObject;
                else
                {
                    var src=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gravemarch/Core/Generated/Prefabs/GM_PaleWarden.prefab");
                    if(!src) throw new FileNotFoundException("GM_PaleWarden.prefab");
                    model=Object.Instantiate(src,root.transform,false);
                }
                var animator=model.GetComponentInChildren<Animator>(true);
                var clip=Library.AnimClip(name=="Hero" ? "k_idle" : "e_idle");
                if(animator && clip)
                {
                    graph=PlayableGraph.Create("R36 proof pose");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    animator.applyRootMotion=false; animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                    var sample=AnimationClipPlayable.Create(graph,clip);
                    AnimationPlayableOutput.Create(graph,"idle",animator).SetSourcePlayable(sample);
                    sample.SetTime(clip.length*.32f);graph.Evaluate(0);
                }
                foreach(var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled && s.sharedMesh && !s.forceRenderingOff))
                {
                    var mesh=new Mesh();temporary.Add(mesh);skin.BakeMesh(mesh,false);
                    var pose=new GameObject("Idle pose");
                    pose.transform.SetParent(skin.transform,false);pose.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var r=pose.AddComponent<MeshRenderer>();r.sharedMaterials=skin.sharedMaterials;
                    var block=new MaterialPropertyBlock();skin.GetPropertyBlock(block);r.SetPropertyBlock(block);
                    skin.enabled=false;
                }
                if(!root.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled)) throw new InvalidOperationException("Empty pose");
            }
            catch(Exception ex)
            {
                foreach(Transform child in root.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
                var fallback=GameObject.CreatePrimitive(PrimitiveType.Capsule);
                fallback.transform.SetParent(root.transform,false);
                var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor",WorldKit.Hex("727B9A")); fallback.GetComponent<MeshRenderer>().sharedMaterial=m;
                temporary.Add(m); stats.WriteLine("  capsule stand-in for "+name+": "+ex.Message);
            }
            finally {if(graph.IsValid()) graph.Destroy();}
            foreach(var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach(var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer=layer;
            root.transform.rotation=Quaternion.Euler(0,yaw,0);
            Bounds BodyBounds()
            {
                var rs=root.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled && !r.forceRenderingOff && r.GetComponent<MeshFilter>()?.sharedMesh).ToArray();
                var b=rs[0].bounds; foreach(var r in rs.Skip(1)) b.Encapsulate(r.bounds);
                return b;
            }
            root.transform.localScale*=height/Mathf.Max(.01f,BodyBounds().size.y);
            var box=BodyBounds();
            root.transform.position+=foot-new Vector3(box.center.x,box.min.y,box.center.z);
        }

        internal static void Capture(Camera cam,UniversalRenderPipelineAsset urp,string file,TextWriter stats,bool hall)
        {
            var hdr=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.DefaultHDR,RenderTextureReadWrite.Linear,urp.msaaSampleCount);
            var output=RenderTexture.GetTemporary(W,H,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var active=RenderTexture.active; bool srgb=GL.sRGBWrite;
            var image=new Texture2D(W,H,TextureFormat.RGB24,false);
            try
            {
                cam.targetTexture=hdr; cam.Render(); cam.Render();
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(hdr,output); RenderTexture.active=output;
                image.ReadPixels(new Rect(0,0,W,H),0,0); image.Apply();
                File.WriteAllBytes(file,image.EncodeToPNG());
                int red=0,magenta=0,eligible=0;
                double saturation=0;
                var pixels=image.GetRawTextureData<byte>();
                for(int i=0;i<pixels.Length;i+=3)
                {
                    Color.RGBToHSV(new Color32(pixels[i],pixels[i+1],pixels[i+2],255),out var h,out var s,out var v);
                    saturation+=s;
                    if(s<=.45f || v<=.25f) continue;
                    eligible++;float degrees=h*360;
                    if(degrees>=345 || degrees<=15) red++;
                    if(degrees>=285 && degrees<=335) magenta++;
                }
                double norm=100.0/(W*H), selected=eligible>0 ? 100.0/eligible : 0;
                stats.WriteLine(FormattableString.Invariant($"{Path.GetFileName(file)} | eye {cam.transform.position:F3}, pitch/yaw {cam.transform.eulerAngles:F2}, vFOV {cam.fieldOfView:F2} | red {red*norm:F4}% magenta {magenta*norm:F4}% mean S {saturation/(W*H):F5} eligible {eligible*norm:F3}% | of eligible: red {red*selected:F4}% magenta {magenta*selected:F4}%"));
                if(hall)
                {
                    bool withinLimit=magenta*200L<(long)W*H;
                    stats.WriteLine("  Full-frame magenta < 0.5%: "+(withinLimit ? "PASS" : "FAIL"));
                    if(!withinLimit) Debug.LogWarning("[R36HallShots] Magenta limit failed in "+Path.GetFileName(file));
                }
            }
            finally
            {
                cam.targetTexture=null;GL.sRGBWrite=srgb;RenderTexture.active=active;
                Object.DestroyImmediate(image);RenderTexture.ReleaseTemporary(output);RenderTexture.ReleaseTemporary(hdr);
            }
        }
    }
}
