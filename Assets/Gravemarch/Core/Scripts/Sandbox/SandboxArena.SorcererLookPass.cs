#if GM_SANDBOX
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        sealed class SorcererLookPass : IDisposable
        {
            const int Width = 1920, Height = 1080;
            readonly RenderTexture target = new(Width,Height,24,RenderTextureFormat.ARGB32);
            readonly Texture2D pixels = new(Width,Height,TextureFormat.RGBA32,false);
            Vector3? castTarget;
            bool targetAtPeak;
            internal void SetTarget(string id, Vector3 point) { if (id == skill) castTarget = point; }
            readonly Camera camera;
            readonly string skill, peakPath;
            readonly Renderer[] scenery;
            readonly Dictionary<(Material,int),Material> materials = new();
            readonly Dictionary<GameObject,int> originalLayers = new();
            readonly NativeProbePass nativeProbe = new();
            readonly int probeLayer;
            // A live particle or a populated trail can still render zero pixels.
            // Witness the pictured layers separately across the same measured cast.
            readonly Dictionary<string,List<Renderer>> witnesses = new();
            readonly HashSet<string> drawn = new();
            static string[] Required(string id) => id switch
            {
                "bolt" => new[] { "facet", "ProjGlowTrail", "ProjTrail2", "bolt.contact" },
                "lance" => new[] { "spear", "chips", "lance.streak" },
                "witchmark" => new[] { "witchmark.dart", "witchmark.chip" },
                "hoarfrost" => new[] { "crust", "hoarfrost.flurry" },
                "glacierheart" => new[] { "Ice core", "glacierheart.wake" },
                "glyph" => new[] { "wood", "glyph.splinters" },
                "witchfall" => new[] { "FX_LightningStrike_01", "witchfall.fork" },
                "bloodray" => new[] { "fix11 ribbon" },
                "redtide" => new[] { "MainSplash", "redtide.drops" },
                "bloodstones" => new[] { "Orbit blood crystal" },
                "spikes" => new[] { "ivory tusks", "spikes.debris" },
                "shards" => new[] { "needle", "shards.wakechips", "shards.splinters" },
                "charnelskull" => new[] { "charnelskull.skull", "charnelskull.fragments" },
                _ => throw new ArgumentOutOfRangeException(nameof(id))
            };
            readonly HashSet<GameObject> roots = new();
            readonly Dictionary<int,float> failingSince = new();
            readonly HashSet<int> failed = new();
            readonly RenderTexture hdr;
            readonly Texture2D probe;
            readonly float[] black, backgroundResponse;
            readonly List<(string layer, Renderer renderer)> candidates = new();
            readonly HashSet<string> sources = new(), played = new();
            readonly Color32[] peakOn, peakOff;
            bool sawEnemy;
            int maxReservedPixels, maxUncalibrated;
            readonly int[] bodyTotal, bodyChanged;
            readonly Dictionary<Enemy,int> ids = new();
            readonly Color32[] before, after;
            float touched = -1, solid, white, maxSolid, maxWhite;
            internal bool Started => roots.Count != 0;
            internal bool Alive => roots.Any(go => go && go.activeInHierarchy);
            internal SorcererLookPass(Camera camera, string skill, string stem)
            {
                this.camera = camera; this.skill = skill; peakPath = stem;
                int width = Width, height = Height;
                before = new Color32[width*height]; after = new Color32[before.Length];
                black = new float[before.Length]; backgroundResponse = new float[before.Length];
                peakOn = new Color32[before.Length]; peakOff = new Color32[before.Length];
                hdr = new RenderTexture(width,height,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
                probe = new Texture2D(width,height,TextureFormat.RGBAHalf,false,true);
                scenery = FindObjectsByType<Renderer>();
                // Select an unused layer for capture-only culling of the current cast.
                probeLayer=Enumerable.Range(11,21).First(layer=>string.IsNullOrEmpty(LayerMask.LayerToName(layer)) &&
                    !scenery.Any(r=>r && r.gameObject.layer==layer));
                foreach (var e in Enemy.All) if (e && e.Alive) ids[e] = ids.Count+1;
                bodyTotal = new int[ids.Count+1]; bodyChanged = new int[bodyTotal.Length];
                foreach (string required in Required(skill)) witnesses.Add(required,new List<Renderer>());
                SorcererFx.Played += Observe;
                SorcererFx.SourceLayer += TrackLayer;
            }
            void TrackLayer(string owner,string layer,Renderer r)
            {
                if (owner != skill) return;
                sources.Add(layer);
                if (r && witnesses.TryGetValue(layer.Substring(layer.LastIndexOf('/')+1),out var group)) group.Add(r);
                if (r && !played.Contains(layer)) candidates.Add((layer,r));
            }
            void Observe(string key,GameObject go)
            {
                // The before-push marker points at the caster, not at a spell object.
                if (!go || !key.StartsWith(skill+".",StringComparison.Ordinal) || key == "redtide.before") return;
                roots.Add(go);
                var renderers = go.GetComponentsInChildren<Renderer>(true);
                if (witnesses.TryGetValue(key,out var group))
                    group.AddRange(renderers.Where(r => key != "witchmark.dart" || r.gameObject == go));
                foreach (var r in renderers)
                    if (witnesses.TryGetValue(r.name,out var named) && !named.Contains(r)) named.Add(r);
            }
            internal void Sample(Vector3 focus)
            {
                var position = camera.transform.position;
                camera.transform.position = focus-camera.transform.forward*22;
                var visible = new HashSet<Renderer>();
                foreach (var root in roots)
                    if (root) foreach (var r in root.GetComponentsInChildren<Renderer>())
                        if (r.enabled && !r.forceRenderingOff) visible.Add(r);
                try
                {
                    if (visible.Count == 0) return;
                    for (int n=candidates.Count-1; n>=0; n--)
                    {
                        var (layer,r) = candidates[n];
                        if (r && !played.Contains(layer))
                        {
                            if (!r || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy) continue;
                            if (r is ParticleSystemRenderer && r.GetComponent<ParticleSystem>().particleCount==0 ||
                                r is TrailRenderer trail && trail.positionCount<2) continue;
                            played.Add(layer);
                        }
                        candidates.RemoveAt(n);
                    }
                    ReadColour();
                    pixels.GetRawTextureData<Color32>().CopyTo(after);
                    try
                    {
                        foreach (var r in visible) r.forceRenderingOff = true;
                        ReadColour();
                    }
                    finally { foreach (var r in visible) r.forceRenderingOff = false; }
                    pixels.GetRawTextureData<Color32>().CopyTo(before);
                    int changed = 0, clipped = 0, reserved = 0;
                    for (int i=0; i<after.Length; i++)
                    {
                        var a = after[i]; var b = before[i];
                        if (Changed(a,b))
                        {
                            changed++;
                            if (ReservedColour(a) && !ReservedColour(b)) reserved++;
                        }
                        if (a.r>=254 && a.g>=254 && a.b>=254) clipped++;
                    }
                    float area = 100f*changed/after.Length;
                    float whites = 100f*clipped/after.Length;
                    maxWhite = Mathf.Max(maxWhite,whites);
                    maxReservedPixels = Math.Max(maxReservedPixels,reserved);
                    bool peak = area > touched;
                    if (peak)
                    {
                        touched = area; white = whites;
                        targetAtPeak = changed > 0 && castTarget.HasValue && TargetPixels(visible,castTarget.Value);
                        Array.Copy(before,peakOff,before.Length); Array.Copy(after,peakOn,after.Length);
                    }
                    if (changed > 0) WitnessLayers(visible);
                    Probe(visible,peak);
                }
                finally { camera.transform.position = position; }
            }

            void WitnessLayers(HashSet<Renderer> visible)
            {
                foreach (var (label,group) in witnesses)
                {
                    if (drawn.Contains(label)) continue;
                    var live = group.Where(r => r && visible.Contains(r) &&
                        (r is not ParticleSystemRenderer || r.GetComponent<ParticleSystem>().particleCount > 0) &&
                        (r is not TrailRenderer trail || trail.positionCount >= 2)).Distinct().ToArray();
                    if (live.Length == 0) continue;
                    try
                    {
                        foreach (var r in live) r.forceRenderingOff = true;
                        ReadColour();
                        var muted = pixels.GetRawTextureData<Color32>();
                        int hits = 0;
                        for (int i=0;i<after.Length;i++)
                            if (Changed(after[i],before[i]) && Changed(after[i],muted[i]) && ++hits >= 8)
                            { drawn.Add(label); break; }
                    }
                    finally { foreach (var r in live) r.forceRenderingOff = false; }
                }
            }

            static bool Changed(Color32 a,Color32 b) =>
                Math.Max(Math.Abs(a.r-b.r),Math.Max(Math.Abs(a.g-b.g),Math.Abs(a.b-b.b))) > 25;

            static bool ReservedColour(Color32 pixel)
            {

                Color.RGBToHSV(pixel,out float h,out float s,out float v);
                float hue = h*360;
                // The approved near-neutral glint lies below the pink saturation band.
                return (hue<6 || hue>355) && s>=.85f && v>=.65f ||
                    hue >= 290 && hue < 335 && s >= .30f && v >= .45f ||
                    hue >= 330 && s >= .15f && s <= .72f && v >= .74f;
            }

            void ReadColour()
            {
                var previous = RenderTexture.active;
                try
                {
                    CameraCapture.RenderTo(camera,target);
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                }
                finally { RenderTexture.active = previous; }
            }

            // Compare only pixels already changed in the full gameplay frame. Render
            // the spell on/off again in thin depth slabs through the 3 m sphere.
            // Both ends of the pixel ray inside a slab must lie within the sphere:
            // a distant projectile lined up with the victim cannot pass.
            bool TargetPixels(HashSet<Renderer> effects,Vector3 point)
            {
                const float radius = 3;
                var centre = camera.WorldToViewportPoint(point);
                float near = camera.nearClipPlane, far = camera.farClipPlane;
                if (centre.z+radius <= near || centre.z-radius >= far) return false;
                try
                {
                    foreach (int slice in new[]{0,-1,1,-2,2,-3})
                    {
                        float front = Mathf.Max(near,centre.z+slice);
                        float back = Mathf.Min(far,centre.z+slice+1);
                        if (front >= back) continue;
                        camera.farClipPlane = far; camera.nearClipPlane = front; camera.farClipPlane = back;
                        // At each plane the sphere cross-section is a circle. Intersect
                        // their projected disks before looking at individual pixels.
                        var at = camera.transform.InverseTransformPoint(point);
                        Vector3 Front(float u,float v) => camera.ViewportToWorldPoint(new Vector3(u,v,front));
                        Vector3 Back(float u,float v) => camera.ViewportToWorldPoint(new Vector3(u,v,back));
                        var front0 = Front(0,0)-point; var back0 = Back(0,0)-point;
                        var fx = (Front(1,0)-point-front0)/Width; var fy = (Front(0,1)-point-front0)/Height;
                        var bx = (Back(1,0)-point-back0)/Width; var by = (Back(0,1)-point-back0)/Height;
                        // Bound the loop by the sphere's enclosing cube.
                        var lo = new Vector2(1,1); var hi = Vector2.zero;
                        for (int corner=0; corner<8; corner++)
                        {
                            var q = at + new Vector3((corner&1)==0?-radius:radius,(corner&2)==0?-radius:radius,
                                (corner&4)==0?-radius:radius);
                            var uv = (Vector2)camera.WorldToViewportPoint(camera.transform.TransformPoint(q));
                            lo = Vector2.Min(lo,uv); hi = Vector2.Max(hi,uv);
                        }
                        var indices = new List<int>();
                        for (int y=Mathf.Max(0,Mathf.FloorToInt(lo.y*Height)); y<Mathf.Min(Height,Mathf.CeilToInt(hi.y*Height)); y++)
                        for (int x=Mathf.Max(0,Mathf.FloorToInt(lo.x*Width)); x<Mathf.Min(Width,Mathf.CeilToInt(hi.x*Width)); x++)
                        {
                            int i=y*Width+x;
                            if (Changed(after[i],before[i]) &&
                                (front0+fx*(x+.5f)+fy*(y+.5f)).sqrMagnitude <= radius*radius &&
                                (back0+bx*(x+.5f)+by*(y+.5f)).sqrMagnitude <= radius*radius) indices.Add(i);
                        }
                        if (indices.Count==0) continue;
                        ReadColour();
                        var raw = pixels.GetRawTextureData<Color32>();
                        var on = new Color32[indices.Count];
                        for (int n=0;n<indices.Count;n++) on[n]=raw[indices[n]];
                        foreach (var r in effects) r.forceRenderingOff = true;
                        try { ReadColour(); }
                        finally { foreach (var r in effects) r.forceRenderingOff = false; }
                        raw = pixels.GetRawTextureData<Color32>();
                        for (int n=0;n<indices.Count;n++) if (Changed(on[n],raw[indices[n]])) return true;
                    }
                    return false;
                }
                finally { camera.farClipPlane = far; camera.nearClipPlane = near; }
            }

            // The main cull draws scenery depth. A second cull isolates this cast for
            // URP's native opaque and transparent passes over a known background.
            sealed class NativeProbePass : ScriptableRenderPass
            {
                static readonly List<ShaderTagId> tags = new()
                {
                    new ShaderTagId("SRPDefaultUnlit"), new ShaderTagId("UniversalForward"),
                    new ShaderTagId("UniversalForwardOnly")
                };
                internal readonly List<(Renderer renderer,Material id,int submesh)> enemyMeshes = new();
                internal CullingResults nativeCull;
                internal int layerMask;
                internal float background;
                internal bool drawEffects;
                internal bool executed;
                internal NativeProbePass() { renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing; }
                sealed class Data
                {
                    internal NativeProbePass owner;
                    internal RendererListHandle opaque, transparent;
                }
                public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame)
                {
                    var targets=frame.Get<UniversalResourceData>();
                    using var builder=graph.AddRasterRenderPass<Data>("Sorcerer coverage",out var data);
                    data.owner=this;
                    builder.SetRenderAttachment(targets.activeColorTexture,0,AccessFlags.ReadWrite);
                    builder.SetRenderAttachmentDepth(targets.activeDepthTexture,AccessFlags.ReadWrite);
                    builder.AllowPassCulling(false);
                    builder.UseAllGlobalTextures(true);
                    if (drawEffects)
                    {
                        RendererListHandle List(RenderQueueRange range,SortingCriteria sorting)
                        {
                            var draw=RenderingUtils.CreateDrawingSettings(tags,frame.Get<UniversalRenderingData>(),
                                frame.Get<UniversalCameraData>(),frame.Get<UniversalLightData>(),sorting);
                            var filter=new FilteringSettings(range,layerMask);
                            return graph.CreateRendererList(new RendererListParams(nativeCull,draw,filter));
                        }
                        data.opaque=List(RenderQueueRange.opaque,SortingCriteria.CommonOpaque);
                        data.transparent=List(RenderQueueRange.transparent,SortingCriteria.CommonTransparent);
                        builder.UseRendererList(data.opaque);
                        builder.UseRendererList(data.transparent);
                    }
                    builder.SetRenderFunc(static (Data pass,RasterGraphContext ctx)=>
                    {
                        var owner=pass.owner;
                        ctx.cmd.ClearRenderTarget(RTClearFlags.Color,owner.background>0 ? Color.white : Color.black,1,0);
                        if (owner.background<0)
                        {
                            foreach (var (renderer,material,slot) in owner.enemyMeshes)
                                if (renderer && material) ctx.cmd.DrawRenderer(renderer,material,slot,0);
                        }
                        else if (owner.drawEffects)
                        {
                            ctx.cmd.DrawRendererList(pass.opaque);
                            ctx.cmd.DrawRendererList(pass.transparent);
                        }
                        owner.executed=true;
                    });
                }
            }

            void EnqueueProbe(ScriptableRenderContext context,Camera renderingCamera)
            {
                if (renderingCamera!=camera) return;
                if (nativeProbe.drawEffects)
                {
                    if (!camera.TryGetCullingParameters(out var parameters))
                        throw new InvalidOperationException("Could not cull the Sorcerer effect layers");
                    parameters.cullingMask=(uint)nativeProbe.layerMask;
                    nativeProbe.nativeCull=context.Cull(ref parameters);
                }
                camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(nativeProbe);
            }

            void Probe(HashSet<Renderer> effects,bool peak)
            {
                var urp = camera.GetUniversalAdditionalCameraData();
                bool graded = urp.renderPostProcessing, highRange = camera.allowHDR;
                var clear = camera.clearFlags; var background = camera.backgroundColor;
                var aa = urp.antialiasing;
                float oldProbe = Shader.GetGlobalFloat("_SorcProbeBackground");
                int originalMask=camera.cullingMask;
                nativeProbe.layerMask=1<<probeLayer;
                try
                {
                    urp.renderPostProcessing = false; urp.antialiasing = AntialiasingMode.None;
                    camera.allowHDR = true; camera.clearFlags = CameraClearFlags.SolidColor;
                    foreach (var r in effects)
                    {
                        if (originalLayers.TryAdd(r.gameObject,r.gameObject.layer)) r.gameObject.layer=probeLayer;
                    }
                    camera.cullingMask=originalMask & ~nativeProbe.layerMask;
                    nativeProbe.enemyMeshes.Clear();
                    foreach (var (enemy,id) in ids)
                    {
                        if (!enemy || !enemy.Alive) continue;
                        foreach (var r in enemy.GetComponentsInChildren<Renderer>())
                        {
                            if (!r.enabled || r.forceRenderingOff ||
                                !(r is MeshRenderer || r is SkinnedMeshRenderer) ||
                                effects.Contains(r) || (camera.cullingMask & (1<<r.gameObject.layer))==0) continue;
                            var slots=r.sharedMaterials;
                            for (int i=0;i<slots.Length;i++)
                                if (slots[i]) nativeProbe.enemyMeshes.Add((r,Diagnostic(slots[i],id),i));
                        }
                    }
                    RenderPipelineManager.beginCameraRendering+=EnqueueProbe;
                    nativeProbe.drawEffects=false;
                    ReadProbe(-1);
                    var raw = probe.GetRawTextureData<ushort>();
                    Array.Clear(bodyTotal,0,bodyTotal.Length); Array.Clear(bodyChanged,0,bodyChanged.Length);
                    for (int i=0; i<after.Length; i++)
                    {
                        int id = Mathf.RoundToInt(halfValues[raw[i*4]]*1024);
                        if (id<=0 || id>=bodyTotal.Length) continue;
                        bodyTotal[id]++;
                        int luma = Luma(before[i]);
                        if (Math.Abs(Luma(after[i])-luma) >= .25f*Math.Max(1000,luma)) bodyChanged[id]++;
                    }
                    for (int id=1; id<bodyTotal.Length; id++)
                    {
                        if (bodyTotal[id]>0) sawEnemy = true;
                        if (bodyChanged[id]*10 <= bodyTotal[id]*3) { failingSince.Remove(id); continue; }
                        if (!failingSince.TryGetValue(id,out float since)) failingSince[id] = Time.time;
                        else if (Time.time-since > .10f) failed.Add(id);
                    }

                    // Verify the empty probe response before measuring transmission.
                    ReadProbe(0);
                    raw = probe.GetRawTextureData<ushort>();
                    for (int i=0; i<black.Length; i++) backgroundResponse[i] = Radiance(raw,i);
                    ReadProbe(1);
                    raw = probe.GetRawTextureData<ushort>();
                    for (int i=0; i<black.Length; i++) backgroundResponse[i] = Radiance(raw,i)-backgroundResponse[i];
                    nativeProbe.drawEffects=effects.Count>0;
                    ReadProbe(0);
                    raw = probe.GetRawTextureData<ushort>();
                    for (int i=0; i<black.Length; i++) black[i] = Radiance(raw,i);
                    ReadProbe(1);
                    raw = probe.GetRawTextureData<ushort>();
                    int blocked = 0, uncalibrated = 0;
                    for (int i=0; i<black.Length; i++)
                    {
                        if (!Changed(after[i],before[i])) continue;
                        if (backgroundResponse[i]<=.01f) uncalibrated++;
                        else if (Radiance(raw,i)-black[i] < .5f*backgroundResponse[i]) blocked++;
                    }
                    maxUncalibrated = Math.Max(maxUncalibrated,uncalibrated);
                    float coverage = 100f*blocked/black.Length;
                    maxSolid = Mathf.Max(maxSolid,coverage);
                    if (peak) solid = coverage;
                }
                finally
                {
                    RenderPipelineManager.beginCameraRendering-=EnqueueProbe;
                    camera.cullingMask=originalMask;
                    foreach (var (go,layer) in originalLayers) if (go) go.layer=layer;
                    originalLayers.Clear();
                    camera.clearFlags = clear; camera.backgroundColor = background;
                    camera.allowHDR = highRange; urp.renderPostProcessing = graded; urp.antialiasing = aa;
                    Shader.SetGlobalFloat("_SorcProbeBackground",oldProbe);
                }
            }
            static readonly float[] halfValues = Enumerable.Range(0,65536)
                .Select(n => Mathf.HalfToFloat((ushort)n)).ToArray();
            static float Radiance(Unity.Collections.NativeArray<ushort> raw,int pixel)
            {
                int i = pixel*4;
                return .213f*halfValues[raw[i]]+.715f*halfValues[raw[i+1]]+.072f*halfValues[raw[i+2]];
            }
            static int Luma(Color32 c) => 213*c.r+715*c.g+72*c.b;
            Material Diagnostic(Material src,int id)
            {
                if (!src) return null;
                if (materials.TryGetValue((src,id),out var mat)) return mat;
                mat = new Material(SorcererCatalogue.Current.lookProbe);
                mat.SetFloat("_ProbeEnemy", id/1024f);
                if (src.HasProperty("_Cull")) mat.SetFloat("_ProbeCull",src.GetFloat("_Cull"));
                string map = src.HasProperty("_Albedo_Map") ? "_Albedo_Map" :
                    src.HasProperty("_ColorMap") ? "_ColorMap" : src.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
                if (src.HasProperty(map))
                {
                    mat.SetTexture("_ProbeMap",src.GetTexture(map));
                    mat.SetTextureScale("_ProbeMap",src.GetTextureScale(map));
                    mat.SetTextureOffset("_ProbeMap",src.GetTextureOffset(map));
                }
                float cutoff = src.HasProperty("_Alpha_Clip_Threshold") ? src.GetFloat("_Alpha_Clip_Threshold") :
                    src.IsKeywordEnabled("_ALPHATEST_ON") && src.HasProperty("_Cutoff") ? src.GetFloat("_Cutoff") : 0;
                mat.SetFloat("_ProbeCut",cutoff);
                materials.Add((src,id),mat);
                return mat;
            }
            void ReadProbe(float value)
            {
                nativeProbe.background=value;
                nativeProbe.executed=false;
                camera.backgroundColor = value > 0 ? Color.white : Color.black;
                Shader.SetGlobalFloat("_SorcProbeBackground",value);
                var previous = RenderTexture.active;
                try
                {
                    CameraCapture.RenderTo(camera,hdr); RenderTexture.active = hdr;
                    if (!nativeProbe.executed) throw new InvalidOperationException("URP did not execute the Sorcerer coverage pass");
                    probe.ReadPixels(new Rect(0,0,hdr.width,hdr.height),0,0,false);
                }
                finally { RenderTexture.active = previous; }
            }
            internal void Report(string name)
            {
                if (touched>=0)
                {
                    pixels.SetPixels32(peakOff);
                    File.WriteAllBytes(peakPath+"_off.png",pixels.EncodeToPNG());
                    pixels.SetPixels32(peakOn);
                    File.WriteAllBytes(peakPath+"_on.png",pixels.EncodeToPNG());
                }
                int layers = played.Count, source = sources.Count;
                bool area = SorcererCatalogue.AreaSkill(skill);
                bool visible = touched >= (area ? 1.5f : .4f) && targetAtPeak && drawn.Count == witnesses.Count;
                float cap = area ? 30 : 25;
                Debug.Log(FormattableString.Invariant($"[LookPass] {name} advisory touched={touched:F2}% solid={solid:F2}% white={white:F2}% enemyFail={failed.Count} layers={layers}/{source} reservedPixels={maxReservedPixels} visible={(visible ? "true" : "false")} cap={cap}% maxSolid={maxSolid:F2}% maxWhite={maxWhite:F2}% visibleEnemy={sawEnemy} targetWithin3m={targetAtPeak} uncalibratedPixels={maxUncalibrated} missingDraws={string.Join(",",witnesses.Keys.Except(drawn))}"));
                if (touched < 0) throw new InvalidOperationException(name + " has no coverage frame");
            }
            public void Dispose()
            {
                SorcererFx.Played -= Observe;
                SorcererFx.SourceLayer -= TrackLayer;
                foreach (var mat in materials.Values) Destroy(mat);
                target.Release(); Destroy(target); Destroy(pixels);
                hdr.Release(); Destroy(hdr); Destroy(probe);
            }
        }

    }
}
#endif
