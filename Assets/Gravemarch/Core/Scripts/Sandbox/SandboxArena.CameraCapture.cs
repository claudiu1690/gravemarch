#if GM_SANDBOX
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        sealed class CameraCapture : IDisposable
        {
            readonly RenderTexture target;
            readonly Texture2D pixels;

            internal CameraCapture() : this(Screen.width, Screen.height) { }
            internal CameraCapture(int width, int height)
            {
                target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
            }

            internal static void WriteOverlay(string path) => ClipCapture.WriteStill(path);

            internal void Write(Camera camera, string path)
            {
                Render(camera);
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }

            // Compare the saved frame against the same instant, suppressing one layer at a time.
            internal Dictionary<Renderer, int> MeasureLayerPixels(Camera camera, List<Renderer> layers)
            {
                var result = new Dictionary<Renderer, int>(layers.Count);
                if (layers.Count == 0) return result;
                var withLayers = pixels.GetPixels32();
                foreach (var layer in layers)
                {
                    bool forcedOff = layer.forceRenderingOff;
                    try
                    {
                        layer.forceRenderingOff = true;
                        Render(camera);
                        var withoutLayer = pixels.GetRawTextureData<Color32>();
                        int changed = 0;
                        for (int i = 0; i < withLayers.Length; i++)
                        {
                            var a = withLayers[i];
                            var b = withoutLayer[i];
                            if (Math.Abs(a.r - b.r) > 12 || Math.Abs(a.g - b.g) > 12 || Math.Abs(a.b - b.b) > 12) changed++;
                        }
                        result.Add(layer, changed);
                    }
                    finally { layer.forceRenderingOff = forcedOff; }
                }
                return result;
            }

            // Compare the saved RGB frame with the same instant, leaving all splashes and the staff flare on.
            internal bool MeasureBloodRay(Camera camera, LineRenderer ribbon, int distance)
            {
                var on = pixels.GetPixels32();
                var start = ribbon.transform.TransformPoint(ribbon.GetPosition(0));
                var end = ribbon.transform.TransformPoint(ribbon.GetPosition(1));
                var across = Vector3.Cross(end-start, camera.transform.position-start).normalized;
                int PixelAt(Vector3 point)
                {
                    var uv = camera.WorldToViewportPoint(point);
                    if (uv.z <= 0 || uv.x < 0 || uv.y < 0 || uv.x >= 1 || uv.y >= 1) return -1;
                    return (int)(uv.y * pixels.height) * pixels.width + (int)(uv.x * pixels.width);
                }

                // Use display RGB from the exact buffer encoded to PNG, before rendering the comparison.
                // Fix 9's hot-pink core could pass hue and saturation at over 90% value.
                bool DarkWine(Color32 pixel, out float hue, out float sat, out float val)
                {
                    Color.RGBToHSV(pixel, out hue, out sat, out val);
                    hue *= 360;
                    return hue >= 340 && hue <= 355 && sat < .75f && val <= .75f;
                }

                int mid = PixelAt((start + end) * .5f);
                if (mid < 0) return false;
                bool corePass = DarkWine(on[mid], out float h, out float s, out float v);
                Debug.Log(FormattableString.Invariant($"[RayColour] core hue={h:F1} sat={s*100:F1}% val={v*100:F1}% view={distance}m pixel=({mid%pixels.width},{mid/pixels.width})"));
                bool enabled = ribbon.enabled;
                try
                {
                    ribbon.enabled = false;
                    Render(camera);
                    var off = pixels.GetPixels32();
                    int ColourDelta(int i)
                    {
                        var a = on[i]; var b = off[i];
                        return Math.Max(Math.Abs(a.r-b.r), Math.Max(Math.Abs(a.g-b.g), Math.Abs(a.b-b.b)));
                    }
                    const int stations = 40, taps = 5;
                    int visible = 0, gap = 0, longestGap = 0, deltaSum = 0, sampled = 0;
                    int bodyStations = 0, wineCoreStations = 0;
                    int profiles = 0, centreSum = 0, shoulderSum = 0, edgeSum = 0;
                    for (int station = 0; station < stations; station++)
                    {
                        var center = Vector3.Lerp(start, end, (station+.5f)/stations);
                        int axis = PixelAt(center);
                        int left = PixelAt(center - across*.30f), right = PixelAt(center + across*.30f);
                        int leftEdge = PixelAt(center - across*.55f), rightEdge = PixelAt(center + across*.55f);
                        if (axis >= 0 && left >= 0 && right >= 0 && leftEdge >= 0 && rightEdge >= 0)
                        {
                            centreSum += ColourDelta(axis);
                            shoulderSum += ColourDelta(left) + ColourDelta(right);
                            edgeSum += ColourDelta(leftEdge) + ColourDelta(rightEdge);
                            profiles++;
                        }
                        int winePixels = 0, wings = 0;
                        for (int tap = 0; tap < taps; tap++)
                        {
                            // The outer taps straddle 0.90 m of body. The inner three are in the core.
                            bool outer = tap == 0 || tap == taps-1;
                            float offset = outer ? (tap == 0 ? -.45f : .45f) : (tap-2)*.08f;
                            int i = PixelAt(center + across * offset);
                            if (i < 0) continue;
                            var a = on[i];
                            int delta = ColourDelta(i);
                            deltaSum += delta;
                            sampled++;
                            if (outer)
                            {
                                if (delta >= 8) wings++;
                            }
                            else
                            {
                                if (delta >= 20 && a.r >= a.g+24 && a.b >= a.g+4) winePixels++;
                                if (tap == 2 && DarkWine(a, out _, out _, out _)) wineCoreStations++;
                            }
                        }
                        if (wings == 2) bodyStations++;
                        if (winePixels >= 2 && wings == 2) { visible++; gap = 0; }
                        else longestGap = Math.Max(longestGap, ++gap);
                    }
                    float mean = deltaSum / (float)Math.Max(1, sampled);
                    Debug.Log($"[BloodRayProof] {distance}m meanMaxChannelDelta={mean:F1}/255 wineStations={visible}/{stations} bodyAt0.90m={bodyStations}/{stations} darkWineCore={wineCoreStations}/{stations} longestGap={longestGap} samples={sampled}");
                    float count = Math.Max(profiles,1);
                    float centre = centreSum/count, shoulder = shoulderSum/(2*count), edge = edgeSum/(2*count);
                    Debug.Log(FormattableString.Invariant($"[BloodRayProof] {distance}m meanMaxChannelDelta/255 centre(0m)={centre:F1} shoulder(±0.30m)={shoulder:F1} edge(±0.55m)={edge:F1} stations={profiles}"));
                    bool soft = profiles == stations && centre > shoulder && shoulder > edge && edge < shoulder*.5f;
                    return soft && corePass && wineCoreStations == stations && sampled == stations*taps && visible >= 38 && longestGap <= 1;
                }
                finally { ribbon.enabled = enabled; }
            }

            // Compare the saved close frame with the same pose rendered without its two eyes.
            // Sample only the projected eye seats so teal scenery cannot pass this check.
            internal int VisibleSkullEyes(Camera camera, GameObject skull, Material eye)
            {
                var eyes = Array.FindAll(skull.GetComponentsInChildren<MeshRenderer>(),
                    r => r.enabled && r.sharedMaterial == eye);
                var seats = Array.ConvertAll(eyes, r => camera.WorldToViewportPoint(r.bounds.center));
                var on = pixels.GetPixels32();
                try
                {
                    foreach (var r in eyes) r.enabled = false;
                    Render(camera);
                    var off = pixels.GetPixels32();
                    int visible = 0;
                    foreach (var uv in seats)
                    {
                        int cx = Mathf.RoundToInt(uv.x * pixels.width - .5f);
                        int cy = Mathf.RoundToInt(uv.y * pixels.height - .5f);
                        int tealPixels = 0;
                        for (int y = Mathf.Max(0,cy-5); y <= Mathf.Min(pixels.height-1,cy+5); y++)
                        for (int x = Mathf.Max(0,cx-5); x <= Mathf.Min(pixels.width-1,cx+5); x++)
                        {
                            int i = y * pixels.width + x;
                            var c = on[i];
                            if (c.g > c.r+12 && c.b > c.r+8 && c.g > off[i].g+12) tealPixels++;
                        }
                        if (tealPixels >= 2) visible++;
                    }
                    return visible;
                }
                finally { foreach (var r in eyes) r.enabled = true; }
            }

            internal (double coverage, double peak, float whiteSpan, bool edge) CompareEffects(Camera camera, string stem)
            {
                Color32[] off = null;
                FxPool.CaptureWithoutEffects(() =>
                {
                    Write(camera, stem + "_off.png");
                    off = pixels.GetPixels32();
                });
                Write(camera, stem + "_on.png");
                var on = pixels.GetPixels32();
                int changed = 0, peak = 0, longestClip = 0, rowClip = 0;
                int[] columnClip = new int[target.width];
                bool edge = false;
                for (int i = 0; i < on.Length; i++)
                {
                    int x = i % target.width, y = i / target.width;
                    if (x == 0) rowClip = 0;
                    int before = Brightness(off[i]), after = Brightness(on[i]);
                    if (Mathf.Max(Mathf.Abs(on[i].r - off[i].r), Mathf.Abs(on[i].g - off[i].g), Mathf.Abs(on[i].b - off[i].b)) >= 8)
                        changed++;
                    int lift = after - before;
                    peak = Math.Max(peak, lift);
                    bool clipped = on[i].r >= 254 && on[i].g >= 254 && on[i].b >= 254 && lift > 8000;
                    rowClip = clipped ? rowClip + 1 : 0;
                    columnClip[x] = clipped ? columnClip[x] + 1 : 0;
                    longestClip = Math.Max(longestClip, Math.Max(rowClip, columnClip[x]));
                    if (lift > 8000 && (x == 0 || x == target.width - 1 || y == 0 || y == target.height - 1))
                        edge = true;
                }
                var at = Hero.I.transform.position + Vector3.up;
                float ppm = (camera.WorldToScreenPoint(at + camera.transform.right) - camera.WorldToScreenPoint(at)).magnitude;
                return (100.0 * changed / on.Length, 100.0 * peak / 255000.0, longestClip / Mathf.Max(1f, ppm), edge);

                // Rec.709 luma on the rendered, display-referred RGB values used for the PNGs.
                static int Brightness(Color32 color) => 213 * color.r + 715 * color.g + 72 * color.b;
            }

            // The graded pair measures colour change. For opacity, render the actual effects
            // over two known backgrounds with the original scene depth. Additive light cancels
            // in the subtraction. A difference below 0.5 means less than half transmits.
            internal sealed class LookPass : IDisposable
            {
                readonly CameraCapture capture;
                readonly Camera camera;
                readonly string skill, peakPath;
                readonly Renderer[] scenery;
                readonly Dictionary<(Material,int),Material> materials = new();
                readonly List<(Renderer,Material[])> swapped = new();
                readonly HashSet<GameObject> roots = new();
                readonly Dictionary<int,float> failingSince = new();
                readonly HashSet<int> failed = new();
                readonly RenderTexture hdr;
                readonly Texture2D probe;
                readonly float[] black;
                readonly List<(string layer, Renderer renderer)> candidates = new();
                readonly HashSet<string> sources = new(), played = new();
                readonly Color32[] peakOn, peakOff;
                bool sawEnemy;
                readonly int[] bodyTotal, bodyChanged;
                readonly Dictionary<Enemy,int> ids = new();
                readonly Color32[] before, after;
                float touched = -1, solid, white, maxSolid, maxWhite;
                internal bool Started => roots.Count != 0;
                internal bool Alive => roots.Any(go => go && go.activeInHierarchy);
                internal LookPass(CameraCapture capture, Camera camera, string skill, string stem)
                {
                    this.capture = capture; this.camera = camera; this.skill = skill; peakPath = stem;
                    int width = capture.target.width, height = capture.target.height;
                    before = new Color32[width*height]; after = new Color32[before.Length];
                    black = new float[before.Length];
                    peakOn = new Color32[before.Length]; peakOff = new Color32[before.Length];
                    hdr = new RenderTexture(width,height,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
                    probe = new Texture2D(width,height,TextureFormat.RGBAHalf,false,true);
                    scenery = FindObjectsByType<Renderer>();
                    foreach (var e in Enemy.All) if (e && e.Alive) ids[e] = ids.Count+1;
                    bodyTotal = new int[ids.Count+1]; bodyChanged = new int[bodyTotal.Length];
                    SorcererFx.Played += Observe;
                    SorcererFx.SourceLayer += TrackLayer;
                }
                void TrackLayer(string owner,string layer,Renderer r)
                {
                    if (owner != skill) return;
                    sources.Add(layer);
                    if (r && !played.Contains(layer)) candidates.Add((layer,r));
                }
                void Observe(string key,GameObject go)
                {
                    // The before-push marker points at the caster, not at a spell object.
                    if (go && key.StartsWith(skill+".",StringComparison.Ordinal) && key != "redtide.before") roots.Add(go);
                }
                internal void Sample(Vector3 focus)
                {
                    var position = camera.transform.position;
                    camera.transform.position = focus-camera.transform.forward*22;
                    var visible = new HashSet<Renderer>();
                    foreach (var root in roots.Concat(FxPool.LiveFrom(0).Select(pair=>pair.go)))
                        if (root) foreach (var r in root.GetComponentsInChildren<Renderer>())
                            if (r.enabled && !r.forceRenderingOff) visible.Add(r);
                    try
                    {
                        for (int n=candidates.Count-1; n>=0; n--)
                        {
                            var (layer,r) = candidates[n];
                            if (r && !played.Contains(layer))
                            {
                                if (r.name=="BlueBeam" && !r.enabled) r = r.GetComponentInParent<LineRenderer>();
                                if (!r || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy) continue;
                                if (r is ParticleSystemRenderer && r.GetComponent<ParticleSystem>().particleCount==0 ||
                                    r is TrailRenderer trail && trail.positionCount<2) continue;
                                played.Add(layer);
                            }
                            candidates.RemoveAt(n);
                        }
                        capture.Render(camera);
                        capture.pixels.GetRawTextureData<Color32>().CopyTo(after);
                        try
                        {
                            foreach (var r in visible) r.forceRenderingOff = true;
                            FxPool.CaptureWithoutEffects(()=>capture.Render(camera));
                        }
                        finally { foreach (var r in visible) r.forceRenderingOff = false; }
                        capture.pixels.GetRawTextureData<Color32>().CopyTo(before);
                        int changed = 0, clipped = 0;
                        for (int i=0; i<after.Length; i++)
                        {
                            var a = after[i]; var b = before[i];
                            if (Math.Max(Math.Abs(a.r-b.r),Math.Max(Math.Abs(a.g-b.g),Math.Abs(a.b-b.b)))>25) changed++;
                            if (a.r>=254 && a.g>=254 && a.b>=254) clipped++;
                        }
                        float area = 100f*changed/after.Length;
                        float whites = 100f*clipped/after.Length;
                        maxWhite = Mathf.Max(maxWhite,whites);
                        bool peak = area > touched;
                        if (peak)
                        {
                            touched = area; white = whites;
                            Array.Copy(before,peakOff,before.Length); Array.Copy(after,peakOn,after.Length);
                        }
                        Probe(visible,peak);
                    }
                    finally { camera.transform.position = position; }
                }

                void Probe(HashSet<Renderer> effects,bool peak)
                {
                    var urp = camera.GetUniversalAdditionalCameraData();
                    bool graded = urp.renderPostProcessing, highRange = camera.allowHDR;
                    var clear = camera.clearFlags; var background = camera.backgroundColor;
                    var aa = urp.antialiasing;
                    float oldProbe = Shader.GetGlobalFloat("_SorcProbeBackground");
                    var hidden = new List<Renderer>();
                    try
                    {
                        urp.renderPostProcessing = false; urp.antialiasing = AntialiasingMode.None;
                        camera.allowHDR = true; camera.clearFlags = CameraClearFlags.SolidColor;
                        var planes = GeometryUtility.CalculateFrustumPlanes(camera);
                        foreach (var r in scenery)
                        {
                            if (!r || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy ||
                                effects.Contains(r) || !GeometryUtility.TestPlanesAABB(planes,r.bounds)) continue;
                            if (!(r is MeshRenderer || r is SkinnedMeshRenderer))
                            { r.forceRenderingOff = true; hidden.Add(r); continue; }
                            var original = r.sharedMaterials;
                            var enemy = r.GetComponentInParent<Enemy>();
                            int id = enemy && ids.TryGetValue(enemy,out int n) ? n : 0;
                            swapped.Add((r,original));
                            r.sharedMaterials = Array.ConvertAll(original,m => Diagnostic(m,id));
                        }
                        foreach (var r in effects) r.forceRenderingOff = true;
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
                        foreach (var r in effects) r.forceRenderingOff = false;
                        ReadProbe(0);
                        raw = probe.GetRawTextureData<ushort>();
                        for (int i=0; i<black.Length; i++) black[i] = Radiance(raw,i);
                        ReadProbe(1);
                        raw = probe.GetRawTextureData<ushort>();
                        int blocked = 0;
                        for (int i=0; i<black.Length; i++)
                            if (Radiance(raw,i)-black[i]<.5f) blocked++;
                        float coverage = 100f*blocked/black.Length;
                        maxSolid = Mathf.Max(maxSolid,coverage);
                        if (peak) solid = coverage;
                    }
                    finally
                    {
                        foreach (var (r,mats) in swapped) r.sharedMaterials = mats;
                        swapped.Clear();
                        foreach (var r in hidden) r.forceRenderingOff = false;
                        foreach (var r in effects) r.forceRenderingOff = false;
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
                    camera.backgroundColor = value > 0 ? Color.white : Color.black;
                    Shader.SetGlobalFloat("_SorcProbeBackground",value);
                    var previous = RenderTexture.active;
                    try
                    {
                        RenderTo(camera,hdr); RenderTexture.active = hdr;
                        probe.ReadPixels(new Rect(0,0,hdr.width,hdr.height),0,0,false);
                    }
                    finally { RenderTexture.active = previous; }
                }
                internal void Report(string name)
                {
                    if (touched>=0)
                    {
                        capture.pixels.SetPixels32(peakOff);
                        File.WriteAllBytes(peakPath+"_off.png",capture.pixels.EncodeToPNG());
                        capture.pixels.SetPixels32(peakOn);
                        File.WriteAllBytes(peakPath+"_on.png",capture.pixels.EncodeToPNG());
                    }
                    int layers = played.Count, source = sources.Count;
                    Debug.Log(FormattableString.Invariant($"[LookPass] {name} touched={touched:F2}% solid={solid:F2}% white={white:F2}% enemyFail={failed.Count} layers={layers}/{source}"));
                    float cap = SorcererCatalogue.AreaSkill(skill) ? 30 : 25;
                    if (touched<=0 || touched>cap || maxSolid>8 || maxWhite>2 || failed.Count!=0 || layers==0 || !sawEnemy)
                        throw new InvalidOperationException(FormattableString.Invariant(
                            $"{name}: touched cap={cap}% maxSolid={maxSolid:F2}% maxWhite={maxWhite:F2}% visibleEnemy={sawEnemy}"));
                }
                public void Dispose()
                {
                    SorcererFx.Played -= Observe;
                    SorcererFx.SourceLayer -= TrackLayer;
                    foreach (var mat in materials.Values) Destroy(mat);
                    hdr.Release(); Destroy(hdr); Destroy(probe);
                }
            }

            internal static void RenderTo(Camera camera,RenderTexture target)
            {
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!camera || !RenderPipeline.SupportsRenderRequest(camera, request) || !target.IsCreated() && !target.Create())
                    throw new InvalidOperationException("Could not render the sandbox camera to a capture target.");
                RenderPipeline.SubmitRenderRequest(camera, request);
            }

            void Render(Camera camera)
            {
                var previous = RenderTexture.active;
                try
                {
                    RenderTo(camera,target);
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                }
                finally { RenderTexture.active = previous; }
            }

            public void Dispose()
            {
                target.Release();
                Destroy(target);
                Destroy(pixels);
            }
        }
    }
}
#endif
