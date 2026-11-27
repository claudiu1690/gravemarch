using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static R35FieldKit;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static partial class R37Gate
    {
        [MenuItem("Gravemarch/Round 37/Gate/Pass 1 shots")]
        public static void ShotsPass1() => Shots("pass1");

        [MenuItem("Gravemarch/Round 37/Gate/Pass 2 shots")]
        public static void ShotsPass2() => Shots("pass2");

        [MenuItem("Gravemarch/Round 37/Gate/Pass 3 shots")]
        public static void ShotsPass3() => Shots("pass3");

        [MenuItem("Gravemarch/Round 37/Gate/Pass 4 shots")]
        public static void ShotsPass4() => Shots("pass4");

        public static void Shots(string pass)
        {
            if (pass==null || !Regex.IsMatch(pass,@"\A[A-Za-z0-9][A-Za-z0-9_-]{0,48}\z"))
                throw new ArgumentException("Expected one pass directory name.", nameof(pass));
            CheckEditor();
            EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            string dir=Path.Combine(ReportDir,pass);
            Directory.CreateDirectory(dir);
            using var stats=new StreamWriter(Path.Combine(dir,"views.txt"));
            bool async=ShaderUtil.allowAsyncCompilation, fog=RenderSettings.fog;
            int quality=QualitySettings.GetQualityLevel();
            var random=UnityEngine.Random.state;
            var meshes=new List<Mesh>();
            try
            {
                ShaderUtil.allowAsyncCompilation=false;
                int pc=Array.IndexOf(QualitySettings.names,"PC");
                if (pc>=0 && pc!=quality) QualitySettings.SetQualityLevel(pc,true);
                var urp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if (!urp || !urp.supportsHDR) throw new InvalidOperationException("Expected PC HDR URP.");
                var cam=new GameObject("Gate review camera"){ tag="MainCamera" }.AddComponent<Camera>();
                cam.enabled=false; cam.aspect=16f/9; cam.nearClipPlane=.1f; cam.farClipPlane=600;
                cam.allowHDR=true; cam.clearFlags=CameraClearFlags.Skybox;
                var data=cam.GetUniversalAdditionalCameraData();
                data.requiresDepthTexture=true; data.renderPostProcessing=true;
                data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                var figures=Stage(meshes);
                WorldKit.SimulateParticles(3.25f);
                void Capture(string name) => R36HallShots.Capture(cam,urp,Path.Combine(dir,name+".png"),stats,false);
                void Pair(string name,Vector3 foot,float yaw,bool cast=false)
                {
                    figures.gameObject.SetActive(cast);
                    figures.SetPositionAndRotation(foot,Quaternion.Euler(0,yaw,0));
                    R35FieldShots.GamePose(cam,foot,yaw,true);
                    Capture(name+"_high");
                    R35FieldShots.GamePose(cam,foot,yaw,false);
                    Capture(name+"_close");
                }
                Pair("01_start",At(0,0),0);
                Pair("02_camp",At(5.5f,55),20);
                Pair("03_engine_yard",At(-7,EngineYard-5),-27,true);
                Pair("04_breach_approach",At(0,127),0);
                Pair("05_in_breach",At(2,DitchZ+3,.09f),14,true);
                Pair("06_last_stand",At(0,RoadEnd-3),0);
                figures.gameObject.SetActive(false);
                cam.transform.position=At(39,122,17);
                cam.transform.LookAt(At(0,GateZ-5,2.4f));
                cam.fieldOfView=48;
                Capture("07_breach_side");
                cam.orthographic=true; cam.orthographicSize=79;
                cam.transform.SetPositionAndRotation(At(0,115,220),Quaternion.LookRotation(Vector3.down,Vector3.left));
                RenderSettings.fog=false;
                Capture("08_plan");
            }
            finally
            {
                RenderSettings.fog=fog;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                foreach (var m in meshes) if (m) Object.DestroyImmediate(m);
                if (QualitySettings.GetQualityLevel()!=quality) QualitySettings.SetQualityLevel(quality,true);
                UnityEngine.Random.state=random;
                ShaderUtil.allowAsyncCompilation=async;
            }
        }

        static Transform Stage(List<Mesh> meshes)
        {
            var group=new GameObject("Review figures").transform;
            var hero=HeroBody.Create(group,new HeroLook());
            R35SceneryShots.PoseAndBake(hero.gameObject,Library.AnimClip("k_idle"),.30f,meshes);
            var cast=new[] { ("GM_CinderLegionary",-1.8f,3.7f,1.88f),
                ("GM_CinderHurler",2.4f,5.4f,1.94f), ("GM_EmberCaptain",.5f,3.8f,2.30f) };
            foreach (var (name,x,z,height) in cast)
            {
                string path="Assets/Gravemarch/Core/Generated/Prefabs/"+name+".prefab";
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab) throw new FileNotFoundException("Missing review figure",path);
                var actor=Object.Instantiate(prefab,group,false);
                actor.transform.rotation=Quaternion.LookRotation(-At(x,z));
                R35SceneryShots.PoseAndBake(actor,Library.AnimClip("e_walk"),.37f+x*.075f,meshes);
                var b=PoseBounds(actor);
                actor.transform.localScale*=height/Mathf.Max(.01f,b.size.y);
                b=PoseBounds(actor);
                actor.transform.position+=At(x,z)-new Vector3(b.center.x,b.min.y,b.center.z);
                if (name=="GM_EmberCaptain")
                {
                    var ring=Library.Fx("rank_ring_champion");
                    if (!ring) throw new InvalidOperationException("Missing captain rank ring");
                    Object.Instantiate(ring,group,false).transform.localPosition=At(x,z,.04f);
                }
            }
            return group;
        }

        static Bounds PoseBounds(GameObject actor)
        {
            var renderers=actor.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled && !r.forceRenderingOff).ToArray();
            if (renderers.Length==0) throw new InvalidDataException("Empty baked pose on "+actor.name);
            var b=renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
