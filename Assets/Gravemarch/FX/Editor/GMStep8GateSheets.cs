using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Gravemarch.Core;
using Gravemarch.FX;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Gravemarch.FXEditor
{
    public static class GMStep8GateSheets
    {
        const string Output="docs/step8_proof/gate0/look";
        public static void Render()
        {
            Directory.CreateDirectory(Output);
            var setup=EditorSceneManager.GetSceneManagerSetup();
            var previousGM=GM.I; var previousBattle=Battle.I;
            bool asyncShaders=ShaderUtil.allowAsyncCompilation;
            bool forceTextures=Texture.streamingTextureForceLoadAll;
            bool restore=setup.All(s=>!string.IsNullOrEmpty(s.path)) && setup.Count(s=>s.isActive && s.isLoaded)==1;
            for (int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++) {
                var scene=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (scene.isDirty || (!Application.isBatchMode && scene.isLoaded && string.IsNullOrEmpty(scene.path) && scene.rootCount>0))
                    throw new InvalidOperationException("Save the open scene before rendering Gate 0: "+scene.name);
            }
            bool opened=false;
            try {
                ShaderUtil.allowAsyncCompilation=false;
                // Streaming mips can leave props unlit-black on the first frames of a batch render.
                Texture.streamingTextureForceLoadAll=true;
                EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/Battle_ColdHarrow.unity");
                opened=true;
                using var stage=new Field();
                // GM_GATE0_SKILLS=warcry,redtide re-renders only those sheets (no bolt sheets, picks.example kept).
                string filter=Environment.GetEnvironmentVariable("GM_GATE0_SKILLS");
                var only=string.IsNullOrWhiteSpace(filter) ? null : filter.Split(',').Select(x=>x.Trim()).ToHashSet();
                foreach (var group in GMStep8Fx.Rows.Where(r=>r.Gate && (only==null || only.Contains(r.skill))).GroupBy(r=>r.skill)) {
                    var cells=new List<(GMStep8Fx.Row row,string version,string source)>();
                    foreach (var r in group) {
                        void Pair(string pick,string source) {
                            cells.Add((r,pick,source)); cells.Add((r,"fallback",r.fallback ?? "omitted"));
                        }
                        foreach (var (pick,prefab) in r.Candidates()) Pair(pick,prefab);
                    }
                    stage.Sheet(group.Key,cells);
                }
                if (only!=null) {
                    if (stage.failures.Count>0) throw new InvalidOperationException("Gate 0 visibility: "+string.Join(", ",stage.failures));
                    Debug.Log("[Gate0] complete partial sheets: "+string.Join(",",only)+"; crowd=80");
                    return;
                }
                var bolt=GMStep8Fx.Rows.Where(r=>r.skill=="bolt").Select(r=>(r,"primary",r.source)).ToList();
                stage.Comparison();
                stage.Sheet("bolt_act1",bolt);
                stage.ActThree();
                stage.Sheet("bolt_act3",bolt);
                if (stage.failures.Count>0) throw new InvalidOperationException("Gate 0 visibility: "+string.Join(", ",stage.failures));
                File.WriteAllLines(Path.Combine(Output,"picks.example.tsv"),
                    GMStep8Fx.Rows.Where(r=>r.Gate).Select(r=>r.key+"\t"+r.approved));
            } finally {
                GM.I=previousGM; Battle.I=previousBattle;
                ShaderUtil.allowAsyncCompilation=asyncShaders;
                Texture.streamingTextureForceLoadAll=forceTextures;
                if (opened) {
                    if (restore) EditorSceneManager.RestoreSceneManagerSetup(setup);
                    else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                }
            }
            Debug.Log("[Gate0] complete 10 skill sheets + 2 bolt sheets; crowd=80 boltViews=16 sceneCleanup=ok");
        }

        sealed class Field : IDisposable
        {
            readonly GameObject root=new("Step 8 Gate 0 study");
            readonly Transform stage;
            readonly Camera camera;
            readonly Text label;
            readonly List<Mesh> baked=new();
            readonly Vector3 centre, forward, right, staffHead;
            RenderTexture target;
            Texture2D cell;
            int W=>cell.width;
            int H=>cell.height;
            readonly GM previousGM=GM.I;
            readonly Battle previousBattle=Battle.I;
            readonly BattleSky sky;
            public readonly List<string> failures=new();

            public Field()
            {
                stage=root.transform;
                Physics.SyncTransforms();
                var markers=Object.FindAnyObjectByType<BattleMarkers>();
                if (!markers || !markers.heroStart) throw new InvalidOperationException("Missing Cold Harrow battle markers");
                forward=Vector3.ProjectOnPlane(markers.heroStart.forward,Vector3.up).normalized;
                right=Vector3.Cross(Vector3.up,forward);
                centre=ChooseSite(markers);
                camera=Child("Camera").AddComponent<Camera>();
                var urp=camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                urp.renderPostProcessing=true; urp.requiresDepthTexture=true; urp.requiresColorTexture=true;
                camera.enabled=false; camera.allowHDR=true; camera.nearClipPlane=.15f; camera.farClipPlane=400;
                SetResolution(960,540);
                // Run the production Hold lighting against this unsaved battle scene. Its Awake captures
                // the authored field colours, and Apply(2) is the settled third act after the six-second fade.
                var context=Child("Edit-only Hold context"); context.SetActive(false);
                GM.I=context.AddComponent<GM>(); GM.I.cam=camera;
                Battle.I=context.AddComponent<Battle>(); sky=context.AddComponent<BattleSky>();
                InvokeSky("Awake");
                // Pin the field's sun before adding the body-only directional lights. URP selects
                // the strongest directional as its main light when a scene has no explicit sun.
                if (!RenderSettings.sun) RenderSettings.sun=Object.FindObjectsByType<Light>()
                    .Where(l=>l.enabled && l.type==LightType.Directional && (l.renderingLayerMask&1)!=0)
                    .OrderByDescending(l=>l.intensity).FirstOrDefault();
                float yaw=Quaternion.LookRotation(forward).eulerAngles.y;
                BodyLamp("Body key",BodyLight.Tint("Battle_ColdHarrow"),BodyLight.Key,38,yaw-28);
                BodyLamp("Body top",new Color32(0xdc,0xe6,0xff,255),BodyLight.Top,78,yaw+180);
                var models=Library.I.models.Where(m=>m.prefab && m.key.StartsWith("SkeletonSpecies_")).ToArray();
                if (models.Length==0) throw new InvalidOperationException("Missing generated horde models");
                var walk=Library.AnimClip("e_walk");
                for (int i=0;i<80;i++) {
                    float angle=i*2.399963f, radius=4.2f+5.1f*Mathf.Sqrt(i/79f);
                    Vector3 offset=i==0 ? right*-2.8f+forward*1.9f : i==1 ? right*3.3f+forward*2.5f :
                        i==2 ? ShotDirection*2.9f :
                        right*Mathf.Cos(angle)*radius+forward*Mathf.Sin(angle)*radius;
                    var model=i==0 ? Library.GetModel("BoneCaptain") : models[i%models.Length];
                    var go=Object.Instantiate(model.prefab,stage);
                    go.transform.SetPositionAndRotation(Floor(centre+offset),Quaternion.LookRotation(-offset)*Quaternion.Euler(0,model.yawFix,0));
                    go.transform.localScale=Vector3.one*((i==0 ? 2.25f : 1.83f)/Mathf.Max(.5f,model.height));
                    Pose(go,walk,Mathf.Repeat(i*.37f,1));
                    if (i<2) {
                        var rim=i==0 ? GMFxPursuit.Materials(new Color(.95f,.065f,.035f)).rim : GMFxPursuit.Materials(GMFxPursuit.EnrageColour).rim;
                        foreach(var r in go.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials=r.sharedMaterials.Append(rim).ToArray();
                        Fixture(i==0 ? "rank_ring_captain" : "pursuit_wisp_enraged",go.transform.position,.7f);
                    }
                }
                var hero=Child("Caster");
                hero.transform.SetPositionAndRotation(Floor(centre-forward*.9f),Quaternion.LookRotation(ShotDirection));
                var body=HeroBody.Create(hero.transform,new HeroLook(),8,false);
                Pose(body.gameObject,Library.AnimClip("k_c_bolt") ?? Library.AnimClip("k_idle"),.37f);
                var staff=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Staff_01.prefab"),stage);
                staff.transform.SetPositionAndRotation(body.rightHand.position,Quaternion.identity);
                var bounds=staff.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
                staffHead=new Vector3(bounds.center.x,bounds.max.y,bounds.center.z);
                var overlay=Child("Proof legend").AddComponent<Canvas>();
                overlay.renderMode=RenderMode.ScreenSpaceCamera; overlay.worldCamera=camera; overlay.planeDistance=.4f;
                var scaler=overlay.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution=new Vector2(W,H);
                var caption=new GameObject("Caption",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));
                caption.transform.SetParent(overlay.transform,false);
                label=caption.GetComponent<Text>(); label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.fontSize=18; label.supportRichText=true; label.alignment=TextAnchor.UpperLeft;
                label.rectTransform.anchorMin=Vector2.zero; label.rectTransform.anchorMax=Vector2.one;
                label.rectTransform.offsetMin=new Vector2(10,0); label.rectTransform.offsetMax=new Vector2(-8,-6);
                var shadow=caption.AddComponent<Outline>(); shadow.effectColor=Color.black; shadow.effectDistance=new Vector2(1,-1);
            }

            GameObject Child(string name) { var go=new GameObject(name);go.transform.SetParent(stage,false);return go; }
            void BodyLamp(string name,Color colour,float intensity,float pitch,float yaw)
            {
                var l=Child(name).AddComponent<Light>();
                l.type=LightType.Directional; l.shadows=LightShadows.None;
                l.color=colour; l.intensity=intensity;
                l.renderingLayerMask=(int)BodyLight.BodiesLayer;
                var data=l.GetComponent<UniversalAdditionalLightData>() ?? l.gameObject.AddComponent<UniversalAdditionalLightData>();
                data.renderingLayers=BodyLight.BodiesLayer;
                l.transform.rotation=Quaternion.Euler(pitch,yaw,0);
            }
            static Vector3 Floor(Vector3 pos)
            {
                if (Physics.Raycast(pos+Vector3.up*24,Vector3.down,out var hit,50,Horde.GroundMask,QueryTriggerInteraction.Ignore)) pos.y=hit.point.y;
                return pos;
            }
            Vector3 ShotDirection => (right*.74f+forward*.67f).normalized;
            Vector3 ChooseSite(BattleMarkers markers)
            {
                var props=Object.FindObjectsByType<MeshRenderer>()
                    .Where(r=>r.enabled).Select(r=>r.bounds).ToArray();
                var heading=Quaternion.LookRotation(forward);
                var candidates=new[] { markers.centre+right*6-forward*2, markers.centre-right*6-forward*2,
                    Vector3.Lerp(markers.heroStart.position,markers.centre,.55f), markers.heroStart.position+forward*5 };
                int least=int.MaxValue;
                Vector3 best=default;
                foreach (var candidate in candidates) {
                    var site=Floor(candidate);
                    int blocked=0;
                    foreach (float pitch in new[]{50f,23f}) {
                        var eye=site+Vector3.up+(heading*Quaternion.Euler(pitch,0,0))*Vector3.back*(pitch==50 ? 22 : 6.4f);
                        foreach (var offset in new[]{-forward,Vector3.zero,ShotDirection*3,right*2.8f,-right*2.8f}) {
                            var focus=site+offset+Vector3.up*.85f;
                            var ray=new Ray(eye,(focus-eye).normalized);
                            foreach (var b in props) {
                                if (b.max.y<=site.y+.4f || b.size.x>35 && b.size.z>35) continue;
                                if (b.IntersectRay(ray,out float d) && d<Vector3.Distance(eye,focus)) blocked++;
                            }
                        }
                    }
                    if (blocked<least) { least=blocked; best=site; }
                    if (blocked==0) break;
                }
                Debug.Log($"[Gate0] Cold Harrow field={best} sightlineIntersections={least}");
                return best;
            }
            void Pose(GameObject go, AnimationClip clip,float phase)
            {
                var animator=go.GetComponentInChildren<Animator>();
                if (animator && clip) {
                    var graph=PlayableGraph.Create("Gate pose");
                    try {
                        var output=AnimationPlayableOutput.Create(graph,"body",animator);
                        var playable=AnimationClipPlayable.Create(graph,clip); output.SetSourcePlayable(playable);
                        playable.SetTime(phase*clip.length); graph.Evaluate(0);
                    } finally { graph.Destroy(); }
                }
                foreach (var skin in go.GetComponentsInChildren<SkinnedMeshRenderer>()) {
                    if (!skin.enabled || !skin.sharedMesh) continue;
                    var model=new GameObject("Posed "+skin.name);
                    model.transform.SetParent(skin.transform,false);
                    var mesh=new Mesh(); skin.BakeMesh(mesh); baked.Add(mesh);
                    model.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=model.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials=skin.sharedMaterials;
                    renderer.renderingLayerMask=skin.renderingLayerMask|BodyLight.BodiesLayer;
                    skin.enabled=false;
                }
            }
            void InvokeSky(string method,params object[] args) =>
                typeof(BattleSky).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(sky,args);
            public void ActThree() => InvokeSky("Apply",2f);
            public void Comparison()
            {
                SetResolution(1920,1080);
                foreach (var (key,offset) in new[]{("missile_frost",-right*1.9f),("missile_hex",right*3.5f-forward*1.2f),
                             ("missile_bone",-right*3.7f)}) {
                    var end=Floor(centre+offset)+Vector3.up*1.2f;
                    var fixture=Sample(Library.Fx(key),end-ShotDirection*2,Quaternion.LookRotation(ShotDirection),ShotDirection*10,.2f);
                    references.Add((key,fixture));
                }
                Fixture("ground_lit",Floor(centre+right*7.5f),.85f);
            }
            readonly List<(string key,GameObject go)> references=new();
            void CheckReferences(string sheet,GMStep8Fx.Row bolt)
            {
                label.text=""; Canvas.ForceUpdateCanvases();
                foreach (var (key,go) in references) {
                    var view=View(bolt,go.transform.position,false);
                    var renderers=go.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && !r.forceRenderingOff).ToArray();
                    foreach (var r in renderers) r.forceRenderingOff=true;
                    Settle("reference "+key);
                    var off=Capture();
                    foreach (var r in renderers) r.forceRenderingOff=false;
                    var (pixels,_,_)=Measure(off,Capture(),view,true,W,H);
                    Debug.Log($"[Gate0] reference={key} sheet={sheet} changedPx={pixels}");
                    if (pixels<52 || view.z<=0 || view.x<=0 || view.x>=1 || view.y<=0 || view.y>=1)
                        failures.Add(sheet+"/reference/"+key);
                }
            }
            void SetResolution(int width,int height)
            {
                camera.targetTexture=null;
                if (target) { target.Release(); Object.DestroyImmediate(target); }
                if (cell) Object.DestroyImmediate(cell);
                target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);
                cell=new Texture2D(width,height,TextureFormat.RGB24,false);
                camera.targetTexture=target;
            }
            void Fixture(string key,Vector3 pos,float seconds)
            {
                var prefab=Library.I.fx.Single(e=>e.key==key).prefab;
                Sample(prefab,pos,Quaternion.LookRotation(forward),Vector3.zero,seconds);
            }
            GameObject Sample(GameObject prefab,Vector3 from,Quaternion rotation,Vector3 velocity,float seconds)
            {
                var go=Object.Instantiate(prefab,stage);
                go.transform.SetPositionAndRotation(from,rotation);
                go.transform.localScale=Vector3.one;
                // FxPool.SeatMarks supplies the contact plane to depth-tested marks at spawn.
                var point=from;
                var normal=Vector3.up;
                if (Physics.Raycast(from+Vector3.up*4,Vector3.down,out var hit,12,Horde.GroundMask,QueryTriggerInteraction.Ignore) && hit.normal.y>.1f) {
                    point=hit.point; normal=hit.normal;
                }
                var block=new MaterialPropertyBlock();
                foreach (var renderer in go.GetComponentsInChildren<ParticleSystemRenderer>()) {
                    var m=renderer.sharedMaterial;
                    if (!m || !m.HasProperty("_ReceiverTest") || m.GetFloat("_ReceiverTest")!=4) continue;
                    renderer.GetPropertyBlock(block);
                    block.SetVector("_ContactPlane",new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(normal,point)));
                    renderer.SetPropertyBlock(block);
                }
                var systems=go.GetComponentsInChildren<ParticleSystem>();
                uint seed=82;
                foreach (var ps in systems) {
                    ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.useAutoRandomSeed=false; ps.randomSeed=seed++;
                    var main=ps.main; main.scalingMode=ParticleSystemScalingMode.Hierarchy;
                    ps.Simulate(0,false,true,false);
                }
                int steps=Mathf.Max(1,Mathf.CeilToInt(seconds*60));
                float dt=seconds/steps;
                for (int step=1;step<=steps;step++) {
                    go.transform.position=from+velocity*(dt*step);
                    foreach (var ps in systems) ps.Simulate(dt,false,false,false);
                }
                return go;
            }

            int settleWarned;
            void Settle(string what)
            {
                Color32[] prev=null;
                for (int i=0;i<120;i++) {
                    var cur=Capture();
                    if (prev!=null && Changed(prev,cur)<W*H/4000 && SceneryJump(prev,cur)==0 && i>=3) return;
                    prev=cur;
                    if (i>=3) System.Threading.Thread.Sleep(20);
                }
                if (settleWarned++<4) Debug.LogWarning("[Gate0] backdrop did not settle: "+what);
            }
            static int Changed(Color32[] a,Color32[] b)
            {
                int n=0;
                for (int i=0;i<a.Length;i++)
                    if (Math.Abs(a[i].r-b[i].r)>=12 || Math.Abs(a[i].g-b[i].g)>=12 || Math.Abs(a[i].b-b[i].b)>=12) n++;
                return n;
            }

            Color32[] Capture()
            {
                var prev=RenderTexture.active;
                try {
                    camera.Render();
                    RenderTexture.active=target;
                    cell.ReadPixels(new Rect(0,0,W,H),0,0,false);
                    return cell.GetPixels32();
                } finally { RenderTexture.active=prev; }
            }

            // Transient unlit scenery on the first draw can look like a valid FX difference.
            // Compare the empty backdrop again after the sample, with the effect hidden both times.
            static int SceneryJump(Color32[] before,Color32[] after)
            {
                int count=0;
                for (int i=0;i<before.Length;i++) {
                    var a=before[i]; var b=after[i];
                    int first=Math.Max(a.r,Math.Max(a.g,a.b)), last=Math.Max(b.r,Math.Max(b.g,b.b));
                    if (first<=4 && last>=32 || last<=4 && first>=32) count++;
                }
                return count;
            }

            // Measure only pixels changed by enabling the sampled effect. The same frozen crowd,
            // other spells, caption, camera and light are in both exposures.
            static (int changed,int teal,int flat) Measure(Color32[] off,Color32[] on,Vector3 viewport,bool bolt,int width,int height)
            {
                int x0=Mathf.RoundToInt(viewport.x*width), y0=Mathf.RoundToInt(viewport.y*height);
                int changed=0,teal=0,flat=0;
                var colours=new int[32768];
                for (int y=0;y<height-height/12;y++) for (int x=0;x<width;x++) {
                    int i=y*width+x;
                    var a=off[i]; var b=on[i];
                    if (Math.Abs(a.r-b.r)<12 && Math.Abs(a.g-b.g)<12 && Math.Abs(a.b-b.b)<12) continue;
                    int bin=((b.r>>3)<<10)|((b.g>>3)<<5)|(b.b>>3);
                    flat=Math.Max(flat,++colours[bin]);
                    if (bolt && (Math.Abs(x-x0)>width/9 || Math.Abs(y-y0)>height/6)) continue;
                    changed++;
                    if (b.g-b.r>=18 && b.b-b.r>=12 && b.g-b.b>=2 &&
                        (b.g-b.r)-(a.g-a.r)>=10 && b.g>=50) teal++;
                }
                return (changed,teal,flat);
            }

            Vector3 View(GMStep8Fx.Row row,Vector3 pos,bool close)
            {
                bool bolt=row.skill=="bolt", ray=row.key=="ray_blood";
                var rot=Quaternion.LookRotation(forward)*Quaternion.Euler(close ? (bolt ? 38 : 23) : 50,0,0);
                var focus=ray ? pos+forward*5 : pos;
                Vector3 pivot=close ? focus : centre+Vector3.up-forward*2.1f;
                float distance=close ? (bolt ? 4.2f : ray ? 11 : 6.4f) : 22;
                camera.transform.SetPositionAndRotation(pivot-rot*Vector3.forward*distance,rot);
                camera.fieldOfView=close ? (bolt ? 38 : 46) : 40;
                return camera.WorldToViewportPoint(focus);
            }

            void Panels(Texture2D sheet,int index,string name,GMStep8Fx.Row row,string pick,string source)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(GMStep8Fx.PathFor(row.key,pick));
                if (!prefab) throw new FileNotFoundException(row.key+"/"+pick);
                bool bolt=row.skill=="bolt", empty=source=="omitted";
                if (!empty && pick!="fallback") CheckHovlCopy(source,prefab,row);
                Vector3 origin=row.key switch {
                    "bolt_cast" or "bolt"=>staffHead,
                    "bolt_hit" or "bolt_burst"=>Floor(centre+ShotDirection*2.9f)-ShotDirection*.4f+Vector3.up*row.height,
                    _=>Floor(centre+forward*.25f)+Vector3.up*row.height };
                Vector3 velocity=row.key=="bolt" ? ShotDirection*22 : Vector3.zero;
                // Strikes face the enraged body (side-on to the camera); the ray keeps its 10 m run up the field.
                var rot=Quaternion.LookRotation(row.key=="ray_blood" ? forward : ShotDirection);
                // Pack effects are judged at their authored sample. A later, faded frame would pass the pixel
                // checks while hiding the look (the tide's 4.5 m dark backing counts as a flat area).
                var samples=bolt ? new[]{row.sample,.075f,.12f,.2f,.32f,.5f,.9f}.Distinct() : new[]{row.sample};
                foreach (float t in samples) {
                    if (row.key=="bolt" && 22*t>14) continue;
                    var go=Sample(prefab,origin,rot,velocity,t);
                    try {
                        var renderers=go.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && !r.forceRenderingOff).ToArray();
                        int live=go.GetComponentsInChildren<ParticleSystem>().Sum(p=>p.particleCount);
                        bool both=true;
                        for (int a=0;a<2;a++) {
                            bool close=a==1;
                            var view=View(row,go.transform.position,close);
                            string angle=close ? "Close" : "Battle";
                            label.text=$"{name}   {row.key}   {pick}  /  {Path.GetFileName(source)}   {angle}   {t:F2}s";
                            if (bolt && !close) label.text+="\nFrost left   /   Witchmark right   /   Bone far left     <color=#58E0A0>Better</color>   <color=#7BD650>Set</color>";
                            Canvas.ForceUpdateCanvases();
                            foreach (var renderer in renderers) renderer.forceRenderingOff=true;
                            // Warm the new camera pose and the field's shadows, opaque texture and probes
                            // until the backdrop stops changing (props first draw black in a fresh batch editor).
                            Settle(angle);
                            var off=Capture();
                            foreach (var renderer in renderers) renderer.forceRenderingOff=false;
                            var on=Capture();
                            foreach (var renderer in renderers) renderer.forceRenderingOff=true;
                            int sceneryJump=SceneryJump(off,Capture());
                            foreach (var renderer in renderers) renderer.forceRenderingOff=false;
                            var (changed,teal,flat)=Measure(off,on,view,bolt,W,H);
                            int tealFloor=(close ? 180 : 52)*(W/960)*(H/540);
                            bool framed=view.z>camera.nearClipPlane && view.x>.02f && view.x<.98f && view.y>.02f && view.y<.9f;
                            bool visible=empty ? renderers.Length==0 : framed && changed>=(close ? 24 : 8) &&
                                flat<W*H*(close ? .12f : .05f) && (!bolt || live>0 && teal>=tealFloor);
                            visible &= sceneryJump<W*H/1000;
                            both &= visible;
                            Debug.Log($"[Gate0] {row.key} {source} pick={pick} sheet={name} view={angle} sample={t:F3} scale={go.transform.localScale.x:F2} particles={live} changedPx={changed} tealPx={teal} flatPx={flat} sceneryJumpPx={sceneryJump} visible={visible}");
                            int y=sheet.height-(index/2*2+a+1)*H;
                            sheet.SetPixels32(index%2*W,y,W,H,on);
                        }
                        if (both || !bolt) {
                            if (!both) Debug.Log($"[Gate0] review {name}/{row.key}/{pick}: pixel checks not met at the authored sample (see the panel)");
                            return;
                        }
                    } finally { Object.DestroyImmediate(go); }
                }
                failures.Add(name+"/"+row.key+"/"+pick);
            }

            static void CheckHovlCopy(string source,GameObject prefab,GMStep8Fx.Row row)
            {
                string path=GMStep8Fx.SourcePath(source);
                if (!path.StartsWith("Assets/Hovl Studio/")) return;
                var original=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var copies=prefab.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).ToHashSet();
                var originals=original.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct();
                foreach (var src in originals) {
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(src,out string guid,out long id);
                    var copy=AssetDatabase.LoadAssetAtPath<Material>($"{GMStep8Fx.Dir}Materials/{row.ink}_{guid}_{id}_fx.mat");
                    if (!copy || !copies.Contains(copy) || copy.shader!=src.shader ||
                        copy.renderQueue!=src.renderQueue || !src.shaderKeywords.ToHashSet().SetEquals(copy.shaderKeywords) ||
                        src.GetTexturePropertyNames().Any(p=>src.GetTexture(p)!=copy.GetTexture(p) ||
                            src.GetTextureScale(p)!=copy.GetTextureScale(p) || src.GetTextureOffset(p)!=copy.GetTextureOffset(p)))
                        throw new InvalidDataException($"Gate 0 {row.key}: {src.name} lost its shader, keywords or texture bindings");
                }
            }

            public void Sheet(string name,List<(GMStep8Fx.Row row,string version,string source)> cells)
            {
                if (cells[0].row.skill=="bolt") CheckReferences(name,cells[0].row);
                var sheet=new Texture2D(W*2,H*cells.Count,TextureFormat.RGB24,false);
                try {
                    for (int i=0;i<cells.Count;i++) {
                        var (row,pick,source)=cells[i];
                        Panels(sheet,i,name,row,pick,source);
                    }
                    sheet.Apply(); File.WriteAllBytes(Path.Combine(Output,name+".png"),sheet.EncodeToPNG());
                } finally { Object.DestroyImmediate(sheet); }
            }
            public void Dispose()
            {
                const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
                var liveField=typeof(BattleSky).GetField("liveSky",flags);
                var live=(Material)liveField.GetValue(sky);
                if (live) {
                    RenderSettings.skybox=(Material)typeof(BattleSky).GetField("authoredSky",flags).GetValue(sky);
                    liveField.SetValue(sky,null);
                }
                InvokeSky("OnDestroy");
                if (live) Object.DestroyImmediate(live);
                GM.I=previousGM; Battle.I=previousBattle;
                camera.targetTexture=null; target.Release();Object.DestroyImmediate(target);
                Object.DestroyImmediate(cell); Object.DestroyImmediate(root);
                foreach (var mesh in baked) Object.DestroyImmediate(mesh);
            }
        }
    }
}
