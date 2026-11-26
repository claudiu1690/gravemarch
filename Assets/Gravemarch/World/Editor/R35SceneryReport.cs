using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static partial class R35SceneryShots
    {
        readonly struct ViewColours
        {
            public readonly FrameColour? before,pass4,pass5,pass6;
            public readonly FrameColour current,noEnemies;
            public ViewColours(FrameColour? b,FrameColour? p4,FrameColour? p5,FrameColour? p6,FrameColour full,FrameColour clean)
            { before=b; pass4=p4; pass5=p5; pass6=p6; current=full; noEnemies=clean; }
        }

        static FrameColour? WithoutCrowd(GameObject[] crowd,Action<Texture2D> capture)
        {
            if(crowd==null) return null;
            var active=crowd.Where(a=>a && a.activeInHierarchy).ToArray();
            if(active.Length==0) return null; // Title and shoulder views already have no review enemies.
            var renderers=active.SelectMany(a=>a.GetComponentsInChildren<Renderer>()).Where(r=>r.enabled && !r.forceRenderingOff).ToArray();
            var lights=active.SelectMany(a=>a.GetComponentsInChildren<Light>()).Where(l=>l.enabled).ToArray();
            var frame=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            try
            {
                foreach(var r in renderers) r.forceRenderingOff=true;
                foreach(var l in lights) l.enabled=false;
                UnityEngine.Random.InitState(35001);
                capture(frame);
                return MeasureColour(frame.GetPixels32());
            }
            finally
            {
                foreach(var l in lights) l.enabled=true;
                foreach(var r in renderers) r.forceRenderingOff=false;
                Object.DestroyImmediate(frame);
            }
        }

        // Re-enable only the isolated decorative mesh in the disposable review scene.
        // The crop uses top-left PNG coordinates and the same fixed wide camera as BEFORE.
        static void CheckNorthwestPool(Scene scene,Texture2D full,Action<Texture2D> capture,TextWriter stats)
        {
            var pool=R35Scenery.NorthwestGravePool(scene.GetRootGameObjects().Single(o=>o.name=="Battle_ColdHarrow"));
            int Count(Texture2D frame)
            {
                var raw=frame.GetRawTextureData<byte>();
                int count=0;
                for(int y=51;y<=122;y++)
                for(int x=61;x<=144;x++)
                {
                    int i=3*((Height-1-y)*Width+x);
                    if(raw[i]>128 && raw[i+1]*100<22*raw[i] && raw[i+2]*100<22*raw[i]) count++;
                }
                return count;
            }
            bool saved=pool.enabled;
            var test=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            try
            {
                pool.enabled=!saved;
                UnityEngine.Random.InitState(35001);
                capture(test);
                int original=Count(full), toggled=Count(test);
                int off=saved ? toggled : original, on=saved ? original : toggled;
                stats.WriteLine($"    NW grave A/B {Hierarchy(pool.transform)} at {pool.transform.position:F2}, material {pool.sharedMaterial.name}. Bright red pixels in crop (61,51)..(144,122) with mesh off {off}, mesh on {on}.");
                if(off>0 || on<=off)
                    stats.WriteLine("    Review the NW crop. This capture did not isolate all of the red pixels to the grave mesh.");
            }
            finally { pool.enabled=saved; Object.DestroyImmediate(test); }
        }

        // Coordinates are in the saved 1600x900 wide PNG, measured from its top left.
        static int GraveRed(Texture2D image,RectInt box)
        {
            var data=image.GetRawTextureData<byte>();
            int count=0;
            for(int y=box.yMin;y<box.yMax;y++)
            for(int x=box.xMin;x<box.xMax;x++)
            {
                int i=3*((Height-1-y)*Width+x);
                if(data[i]>128 && 100*data[i+1]<22*data[i] && 100*data[i+2]<22*data[i]) count++;
            }
            return count;
        }

        static void CheckGraveCues(Camera cam,string raw,Texture2D full,Action<Texture2D> capture,TextWriter stats)
        {
            var field=cam.gameObject.scene.GetRootGameObjects().Single(o=>o.name=="Battle_ColdHarrow");
            var pools=R35Scenery.ColdGraveCues(field);
            var materials=pools.Select(p=>p.sharedMaterial).ToArray();
            if(pools.Any(p=>!p.enabled || !p.gameObject.activeInHierarchy || p.forceRenderingOff) ||
                materials.Distinct().Count()!=1)
                throw new InvalidDataException("The six Cold Harrow grave cues must all be enabled and share one material.");
            var ground=field.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="GroundVisual");
            var savedGround=ground.sharedMaterial;
            string path=AssetDatabase.GetAssetPath(savedGround);
            string oldPath=path.Replace("/R35M_FinalGroundColdHarrow_","/R35M_GroundColdHarrow_");
            var oldGround=oldPath==path ? null : AssetDatabase.LoadAssetAtPath<Material>(oldPath);
            var oldPool=R35Scenery.ColdPoolReference(field);
            var eye=cam.transform.position;
            var nw=new RectInt(61,51,84,72);
            var ne=new RectInt(1390,30,160,110);
            string Pair(Texture2D frame)=>$"NW {GraveRed(frame,nw)}, NE {GraveRed(frame,ne)}";
            var temp=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            void Repeat() { UnityEngine.Random.InitState(35001); capture(temp); }
            try
            {
                stats.WriteLine($"    Grave cue audit: all six enabled, material {materials[0].name}. Pass 7 wide {Pair(full)}.");
                // Check every spawn under the same camera angle and distance, even the ones off screen in the wide shot.
                var centre=new RectInt(Width/2-84,Height/2-64,168,128);
                float distance=(eye.y-pools[0].transform.position.y)/-cam.transform.forward.y;
                foreach(var pool in pools)
                {
                    cam.transform.position=pool.transform.position-cam.transform.forward*distance;
                    Repeat();
                    int onCue=GraveRed(temp,centre);
                    stats.WriteLine($"    Grave cue at {pool.transform.position:F2}: {onCue} bright red pixels in centred 168x128 crop.");
                    if(onCue>0)
                    {
                        pool.forceRenderingOff=true; Repeat(); pool.forceRenderingOff=false;
                        stats.WriteLine($"      Same crop with just this pool hidden: {GraveRed(temp,centre)}.");
                    }
                }
                cam.transform.position=eye;
                // Reconstruct exactly the two Cold Harrow scenery changes between passes 5 and 7.
                // Test both northern pools together. All changes below are in the disposable render scene.
                if(!oldGround || !oldPool)
                    throw new InvalidDataException("Cannot reconstruct pass 5 Cold Harrow material bindings.");
                ground.sharedMaterial=oldGround;
                foreach(var pool in pools) pool.sharedMaterial=oldPool;
                Repeat(); string on=Pair(temp);
                foreach(var pool in pools) pool.forceRenderingOff=true;
                Repeat(); string off=Pair(temp);
                if(GraveRed(temp,nw)>0 || GraveRed(temp,ne)>0)
                {
                    var motes=field.GetComponentsInChildren<ParticleSystemRenderer>().Where(r=>r.enabled && !r.forceRenderingOff &&
                        r.name=="WightMotes" && pools.Any(p=>(p.transform.position-r.transform.position).sqrMagnitude<2f)).ToArray();
                    var lamps=field.GetComponentsInChildren<Light>().Where(l=>l.enabled &&
                        l.name.StartsWith("Light_Wight_Grave_",StringComparison.Ordinal)).ToArray();
                    try
                    {
                        foreach(var r in motes) r.forceRenderingOff=true;
                        Repeat(); stats.WriteLine($"    Pass 5 replay without pools or grave motes [{Pair(temp)}].");
                        foreach(var r in motes) r.forceRenderingOff=false;
                        foreach(var l in lamps) l.enabled=false;
                        Repeat(); stats.WriteLine($"    Pass 5 replay without pools or grave lights [{Pair(temp)}].");
                    }
                    finally
                    {
                        foreach(var r in motes) r.forceRenderingOff=false;
                        foreach(var l in lamps) l.enabled=true;
                    }
                }
                foreach(var pool in pools) pool.forceRenderingOff=false;
                Repeat(); string again=Pair(temp);
                stats.WriteLine($"    Pass 5 material replay on [{on}], off [{off}], on again [{again}].");
                string archive=Path.GetFullPath(Path.Combine(raw,"..","..","pass5","raw","Battle_ColdHarrow_3_wide.png"));
                if(File.Exists(archive)) CompareGraveSilhouettes(archive,pools,temp,Repeat,nw,ne,stats);
            }
            finally
            {
                cam.transform.position=eye;
                ground.sharedMaterial=savedGround;
                for(int i=0;i<pools.Length;i++) { pools[i].sharedMaterial=materials[i]; pools[i].forceRenderingOff=false; }
                Object.DestroyImmediate(temp);
            }
        }

        // Test archived red pixels against the visible geometry independently of whether its old colour reproduces.
        static void CompareGraveSilhouettes(string archive,MeshRenderer[] pools,Texture2D frame,Action capture,
            RectInt nw,RectInt ne,TextWriter stats)
        {
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(!shader) throw new InvalidDataException("Missing URP Unlit for grave silhouette comparison.");
            var id=new Material(shader) { hideFlags=HideFlags.HideAndDontSave };
            var png=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            var bindings=pools.Select(p=>p.sharedMaterial).ToArray();
            try
            {
                if(!ImageConversion.LoadImage(png,File.ReadAllBytes(archive)) || png.width!=Width || png.height!=Height)
                    throw new InvalidDataException("Invalid pass 5 wide PNG for silhouette comparison.");
                var old=png.GetPixels32();
                foreach(var pool in pools) pool.sharedMaterial=id;
                id.SetColor("_BaseColor",Color.black); capture(); var dark=frame.GetPixels32();
                id.SetColor("_BaseColor",Color.white); capture(); var light=frame.GetPixels32();
                foreach(var box in new[]{nw,ne})
                {
                    int red=0,overlap=0;
                    for(int y=box.yMin;y<box.yMax;y++)
                    for(int x=box.xMin;x<box.xMax;x++)
                    {
                        int i=(Height-1-y)*Width+x;
                        var p=old[i];
                        if(p.r<=128 || 100*p.g>=22*p.r || 100*p.b>=22*p.r) continue;
                        red++;
                        if(light[i].g-dark[i].g>100) overlap++;
                    }
                    stats.WriteLine($"    {(box.xMin==nw.xMin ? "NW" : "NE")} grave: {overlap} of {red} archived bright-red pixels overlap the visible pool silhouette (white minus black > 100 green codes).");
                }
            }
            finally
            {
                for(int i=0;i<pools.Length;i++) pools[i].sharedMaterial=bindings[i];
                Object.DestroyImmediate(png); Object.DestroyImmediate(id);
            }
        }

        static void WriteHueTable(TextWriter w,string tag,IEnumerable<string> views,Dictionary<string,ViewColours> rows)
        {
            w.WriteLine();
            w.WriteLine("Each pair gives red % / magenta % of all image pixels, with S > 0.45 and V > 0.25. The inclusive hue bands are 345°–15° through zero for red and 285°–335° for magenta. The full frames include the champion ring and demons when present. The last column hides the review enemies and their attached effects and lights. The hero stays visible.");
            w.WriteLine();
            bool includeSix=tag!="pass6";
            string current="Pass "+tag.Substring(4);
            w.WriteLine($"| View | BEFORE full | Pass 5 full | {(includeSix ? "Pass 6 full | " : "")}{current} full | {current} without enemies |");
            w.WriteLine(includeSix ? "|---|---:|---:|---:|---:|---:|" : "|---|---:|---:|---:|---:|");
            string Pair(FrameColour? m)=>m.HasValue ? FormattableString.Invariant($"{m.Value.redPercent:F4} / {m.Value.magentaPercent:F4}") : "unavailable";
            foreach(var view in views)
            {
                if(!rows.TryGetValue(view,out var r)) w.WriteLine($"| {view} | – | – | {(includeSix ? "– | " : "")}missing capture | – |");
                else w.WriteLine($"| {view} | {Pair(r.before)} | {Pair(r.pass5)} | {(includeSix ? Pair(r.pass6)+" | " : "")}{Pair(r.current)} | {Pair(r.noEnemies)} |");
            }
        }

        readonly struct SceneCounts
        {
            public readonly int renderers,particles,lights,shadowed;
            public SceneCounts(int r,int p,int l,int s) { renderers=r; particles=p; lights=l; shadowed=s; }
        }

        static void UpdateStateReport(string tag,string raw,Dictionary<string,ViewColours> rows,Dictionary<string,SceneCounts> counts)
        {
            string doc=Path.GetFullPath(Path.Combine(Application.dataPath,"..","docs","scenery_state_r35.md"));
            const string begin="<!-- r35-render-results -->",end="<!-- /r35-render-results -->";
            string content=File.ReadAllText(doc);
            int start=content.IndexOf(begin,StringComparison.Ordinal),stop=content.IndexOf(end,StringComparison.Ordinal);
            if(start<0 || stop<start || rows.Count!=34 || counts.Count!=9)
                throw new InvalidDataException("Cannot refresh the capture section in "+doc);
            string baseline=File.ReadAllText(Path.GetFullPath(Path.Combine(raw,"..","..","before","raw","stats.txt")));
            var names=Fields.Select(f=>f.scene).Concat(new[]{Title}).ToArray();
            using var w=new StringWriter(CultureInfo.InvariantCulture);
            string label="Pass "+tag.Substring(4);
            w.WriteLine($"{label} captured all 34 views. Counts below are BEFORE → {label} (delta), taken before staging the review characters. Renderers and particle systems include inactive components. Lights count active realtime and mixed lights.");
            w.WriteLine();
            w.WriteLine("| Scene | Renderers | Particle systems | Lights | Shadow-casting lights |");
            w.WriteLine("|---|---:|---:|---:|---:|");
            foreach(var n in names)
            {
                var m=Regex.Match(baseline,@"(?m)^"+Regex.Escape(n)+@" \(authored scene[^\n]*\nrenderers (\d+), particle systems (\d+), active realtime/mixed lights (\d+), shadow casters (\d+)");
                if(!m.Success) throw new InvalidDataException("Missing BEFORE counts for "+n);
                string Cell(int group,int value)
                {
                    int original=int.Parse(m.Groups[group].Value,CultureInfo.InvariantCulture);
                    return $"{original} → {value} ({(value-original):+0;-0;0})";
                }
                var c=counts[n];
                w.WriteLine($"| {n} | {Cell(1,c.renderers)} | {Cell(2,c.particles)} | {Cell(3,c.lights)} | {Cell(4,c.shadowed)} |");
            }
            WriteHueTable(w,tag,rows.Keys.Where(k=>k.StartsWith("Battle_ColdHarrow_",StringComparison.Ordinal) ||
                k.StartsWith("Battle_PaleKeep_",StringComparison.Ordinal)).OrderBy(k=>k,StringComparer.Ordinal),rows);
            int after=start+begin.Length;
            string updated=content.Substring(0,after)+"\n\n"+w.ToString().TrimEnd()+"\n\n"+content.Substring(stop);
            // Replace only the delimited capture section after all nine scenes succeed.
            string staged=Path.Combine(Path.GetDirectoryName(doc),"scenery_"+Guid.NewGuid().ToString("N")+"_r35.md");
            try
            {
                File.WriteAllText(staged,updated,new UTF8Encoding(false));
                File.Replace(staged,doc,null);
            }
            finally { if(File.Exists(staged)) File.Delete(staged); }
        }
    }
}
