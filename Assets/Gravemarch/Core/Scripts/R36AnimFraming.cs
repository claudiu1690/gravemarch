#if !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Gravemarch.Core
{
    // Only constructed by the stills harness. All proof passes and the PNG see the same
    // camera and simulation instant, after LateUpdate. The horde never uses this camera code.
    internal sealed class R36AnimFraming : IDisposable
    {
        readonly Camera cam;
        readonly UniversalAdditionalCameraData urp;
        readonly int layer, width, height = 180;
        readonly RenderTexture target;
        readonly Texture2D readback;
        readonly Material bodyInk, propInk;
        readonly Light[] lights;
        readonly GameObject floor;
        static readonly int[] angles = { 0, -14, 14, -30, 30, -54, 54, -68, 82, -96, 110, -124, 140, -154, 180 };
        Enemy lastSubject;
        readonly int[] lastAngle = new int[2];

        sealed class Mark
        {
            public Renderer r;
            public int layer;
            public Material[] original;
            public MaterialPropertyBlock block;
            public MaterialPropertyBlock[] slots;

            public void Restore()
            {
                r.gameObject.layer = layer; r.sharedMaterials = original; r.SetPropertyBlock(block);
                for (int i=0; i<slots.Length; i++) r.SetPropertyBlock(slots[i],i);
            }
        }

        public R36AnimFraming(Camera camera)
        {
            cam = camera; urp = camera.GetUniversalAdditionalCameraData();
            int occupied = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>()) occupied |= 1 << r.gameObject.layer;
            for (layer=30; layer>0 && (occupied & (1<<layer))!=0; layer--) { }
            if (layer==0) throw new InvalidOperationException("No free layer for preview silhouette.");
            lights = Object.FindObjectsByType<Light>();
            width = Mathf.RoundToInt(height * cam.aspect);
            target = new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            readback = new Texture2D(width,height,TextureFormat.RGBA32,false);
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) throw new InvalidOperationException("Missing URP Unlit for preview silhouette.");
            bodyInk = new Material(shader); bodyInk.SetColor("_BaseColor",Color.magenta);
            propInk = new Material(shader); propInk.SetColor("_BaseColor",Color.green);
            // Reference only: do not count soles or a fallen arm sunk under the stage as occluders.
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name="R36 proof ground"; floor.SetActive(false); floor.layer=layer;
            floor.GetComponent<Collider>().enabled=false;
            floor.GetComponent<Renderer>().sharedMaterial=bodyInk;
            var block=new MaterialPropertyBlock(); block.SetColor("_BaseColor",Color.black);
            floor.GetComponent<Renderer>().SetPropertyBlock(block);
            floor.transform.localScale=new Vector3(60,.1f,60);
        }

        static MaterialPropertyBlock Block(Renderer r, int slot)
        {
            var block=new MaterialPropertyBlock();
            if (slot<0) r.GetPropertyBlock(block); else r.GetPropertyBlock(block,slot);
            return block.isEmpty ? null : block;
        }

        void MarkRenderer(Renderer r, Material ink, List<Mark> marks)
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff) return;
            var mats=r.sharedMaterials;
            var mark=new Mark { r=r, original=mats, layer=r.gameObject.layer, block=Block(r,-1),
                slots=new MaterialPropertyBlock[mats.Length] };
            var replacement=new Material[mats.Length];
            for (int i=0; i<mats.Length; i++) { mark.slots[i]=Block(r,i); replacement[i]=ink; }
            marks.Add(mark);
            r.gameObject.layer=layer; r.sharedMaterials=replacement; r.SetPropertyBlock(null);
            for (int i=0; i<mats.Length; i++) r.SetPropertyBlock(null,i);
        }

        Color32[] Proof(int mask, bool groundPlane=false)
        {
            cam.cullingMask=mask;
            floor.SetActive(groundPlane);
            try { Render(cam,target,readback); return readback.GetPixels32(); }
            finally { floor.SetActive(false); }
        }

        static void Render(Camera c, RenderTexture rt, Texture2D tex)
        {
            var old=RenderTexture.active; var oldTarget=c.targetTexture;
            try
            {
                RenderPipeline.SubmitRenderRequest(c,new RenderPipeline.StandardRequest {destination=rt});
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
                tex.Apply(false);
            }
            finally { RenderTexture.active=old; c.targetTexture=oldTarget; }
        }

        public void Save(string path)
        {
            var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try { Render(cam,rt,tex); File.WriteAllBytes(path,tex.EncodeToPNG()); }
            finally { Object.Destroy(tex); RenderTexture.ReleaseTemporary(rt); }
        }

        static bool Body(Color32 p) => p.r>155 && p.b>155 && p.g<85;
        static bool Prop(Color32 p) => p.g>155 && p.r<85 && p.b<85;

        Rect Silhouette(Color32[] pixels)
        {
            int x0=width,y0=height,x1=-1,y1=-1;
            for(int y=0;y<height;y++) for(int x=0;x<width;x++)
            {
                if (!Body(pixels[y*width+x])) continue;
                x0=Math.Min(x0,x); y0=Math.Min(y0,y); x1=Math.Max(x1,x); y1=Math.Max(y1,y);
            }
            return x1<0 ? default : Rect.MinMaxRect((float)x0/width,(float)y0/height,(float)(x1+1)/width,(float)(y1+1)/height);
        }

        bool CentreClear(Color32[] scene)
        {
            // Test the whole middle vertical third of the empty view, even behind the head.
            // This catches emissive fire cards and particles with neither a light nor a collider.
            for (int y=0; y<height; y++) for (int x=width/3; x<2*width/3; x++)
            {
                var p=scene[y*width+x];
                if (p.r>214 && p.g>90 && p.b<p.g*.80f || p.r>234 && p.g>228 && p.b>209 ||
                    p.g>200 && p.b>160 && p.r<.68f*p.g) return false;
            }
            foreach (var light in lights)
            {
                if (!light || !light.isActiveAndEnabled || light.intensity<=0 ||
                    light.type!=LightType.Point && light.type!=LightType.Spot) continue;
                var point=cam.WorldToViewportPoint(light.transform.position);
                if (point.z<cam.nearClipPlane || point.z>cam.farClipPlane || point.x<1f/3 || point.x>2f/3 ||
                    point.y<=0 || point.y>=1) continue;
                if (!Physics.Linecast(cam.transform.position,light.transform.position,~0,QueryTriggerInteraction.Ignore)) return false;
            }
            return true;
        }

        static bool SightLines(Enemy e, Vector3 eye, Vector3[] landmarks)
        {
            for (int i=0; i<landmarks.Length; i++)
            {
                var ray=landmarks[i]-eye;
                const float radius=.025f;
                foreach (var hit in Physics.SphereCastAll(eye,radius,ray.normalized,Mathf.Max(0,ray.magnitude-radius),~0,QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(e.transform)) return false;
            }
            return true;
        }

        bool Visible(Color32[] expected, Color32[] scene)
        {
            // A missing interior ID pixel indicates a renderer actually drew in front of the
            // body or equipment. Compare like pixels to avoid MSAA edges at this proof resolution.
            for (int i=width+1;i<expected.Length-width-1;i++)
            {
                var a=expected[i]; var b=scene[i];
                if (Math.Abs(a.r-b.r)<20 && Math.Abs(a.g-b.g)<20 && Math.Abs(a.b-b.b)<20) continue;
                if (Body(a) && Body(expected[i-1]) && Body(expected[i+1]) &&
                    Body(expected[i-width]) && Body(expected[i+width])) return false;
                if (Prop(a) && Prop(expected[i-1]) && Prop(expected[i+1]) &&
                    Prop(expected[i-width]) && Prop(expected[i+width])) return false;
            }
            return true;
        }

        public bool Frame(Enemy e, bool death, Vector3 bearing, out string report)
        {
            if (lastSubject != e) { lastSubject=e; Array.Clear(lastAngle,0,lastAngle.Length); }
            var animator=e.anim.GetComponent<Animator>();
            Vector3 Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone).position;
            var chest=animator.GetBoneTransform(HumanBodyBones.Chest);
            if (!chest) chest=animator.GetBoneTransform(HumanBodyBones.Spine);
            var landmarks=new[] { Bone(HumanBodyBones.Head),chest.position,Bone(HumanBodyBones.LeftFoot),Bone(HumanBodyBones.RightFoot) };
            float floorY = Horde.GroundY(e.Pos,e.Pos.y);
            for (int i=0;i<landmarks.Length;i++) landmarks[i].y=Mathf.Max(landmarks[i].y,floorY+.045f);
            var bounds=new Bounds(landmarks[0],Vector3.zero);
            foreach (var p in landmarks) bounds.Encapsulate(p);
            floor.transform.position=new Vector3(bounds.center.x,floorY-.045f,bounds.center.z);
            var marks=new List<Mark>();
            int oldMask=cam.cullingMask; var flags=cam.clearFlags; var bg=cam.backgroundColor;
            var aa=urp.antialiasing; bool post=urp.renderPostProcessing, fog=RenderSettings.fog;
            int casts=0, lamps=0, hidden=0, sizeMiss=0;
            try
            {
                foreach (var r in e.rends) MarkRenderer(r,bodyInk,marks);
                foreach (var r in e.props) MarkRenderer(r,propInk,marks);
                urp.antialiasing=AntialiasingMode.None; urp.renderPostProcessing=false;
                RenderSettings.fog=false; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=Color.black;
                float span=Mathf.Max(.5f,bounds.size.magnitude);
                bool prone=death && bounds.size.y<span*.75f;
                int slot=prone ? 1 : 0;
                int preferred=lastAngle[slot];
                foreach (float pitch in prone ? new[] { 30f,48f,65f } : new[] { 6f,19f,36f })
                for (int index=-1; index<angles.Length; index++)
                {
                    int angle=index<0 ? preferred : angles[index];
                    if (index>=0 && angle==preferred) continue;
                    var away=Quaternion.Euler(0,angle,0)*bearing;
                    away=(away+Vector3.up*Mathf.Tan(pitch*Mathf.Deg2Rad)).normalized;
                    var aim=bounds.center;
                    float dist=span/(1.24f*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad));
                    for (int attempt=0; attempt<9; attempt++)
                    {
                        cam.transform.SetPositionAndRotation(aim+away*dist,Quaternion.LookRotation(-away,Vector3.up));
                        var isolated=Proof(1<<layer,true);
                        var box=Silhouette(isolated);
                        if (box.height==0) { sizeMiss++; break; }
                        bool clipped=box.xMin<=0 || box.xMax>=1 || box.yMin<=0 || box.yMax>=1;
                        if (!clipped && box.width*.68f/box.height>.98f) { sizeMiss++; break; }
                        if (clipped || box.height<.66f || box.height>.74f || (box.center-new Vector2(.5f,.5f)).magnitude>.025f)
                        {
                            var offset=cam.ViewportToWorldPoint(new Vector3(box.center.x,box.center.y,dist))-aim;
                            aim+=offset;
                            dist*=clipped ? 1.40f : Mathf.Clamp(box.height/.70f,.5f,1.8f);
                            if (attempt==8) sizeMiss++;
                            continue;
                        }
                        if (!SightLines(e,cam.transform.position,landmarks)) { casts++; break; }
                        // Test the background with the actual sky, fog and colour treatment.
                        cam.clearFlags=flags; cam.backgroundColor=bg; urp.renderPostProcessing=post; RenderSettings.fog=fog;
                        bool clear=CentreClear(Proof(oldMask & ~(1<<layer)));
                        cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=Color.black;
                        urp.renderPostProcessing=false; RenderSettings.fog=false;
                        if (!clear) { lamps++; break; }
                        if (!Visible(isolated,Proof(oldMask | (1<<layer)))) { hidden++; break; }
                        lastAngle[slot]=Math.Abs(angle)<=82 ? angle : 0;
                        report=$"body {box.height:P1}, orbit {angle}, pitch {pitch}, four sight lines clear, centre clear, silhouette clear";
                        return true;
                    }
                }
            }
            finally
            {
                for (int i=marks.Count-1;i>=0;i--) marks[i].Restore();
                cam.cullingMask=oldMask; cam.clearFlags=flags; cam.backgroundColor=bg;
                urp.antialiasing=aa; urp.renderPostProcessing=post; RenderSettings.fog=fog;
            }
            report=$"no clear view (size {sizeMiss}, sight lines {casts}, lights {lamps}, foreground {hidden})";
            return false;
        }

        public void Dispose()
        {
            Object.Destroy(floor); Object.Destroy(bodyInk); Object.Destroy(propInk);
            Object.Destroy(readback); target.Release(); Object.Destroy(target);
        }
    }
}
#endif
