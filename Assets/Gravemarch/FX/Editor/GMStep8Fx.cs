using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gravemarch.FXEditor
{
    public static class GMStep8Fx
    {
        public const string Dir = "Assets/Gravemarch/FX/Step8/";
        const string Sigil = "Assets/Gravemarch/FX/Sigil/FX_Sigil_";
        const string All = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/";
        const string Synty = "Assets/Synty/PolygonParticleFX/Prefabs/";
        const string Rivals = "Assets/Synty/PolygonFantasyRivals/Prefabs/FX/";
        const string Hovl = "Assets/Hovl Studio/Sword slash VFX/Prefabs/";
        public enum Ink { Teal, Frost, Hex, Bone, Blood }
        public static readonly Color Bolt = new(.15f, .85f, .70f);
        static Color Colour(Ink ink) => ink switch {
            Ink.Frost => new(.44f,.76f,.98f), Ink.Hex => new(.59f,.32f,.89f),
            Ink.Blood => new(.52f,.015f,.03f), Ink.Bone => new(.81f,.82f,.69f), _ => Bolt };

        // Sources without a directory are Sigil keys. A second piece belongs to the same cast.
        // A gated row uses its fallback until reviewed in the Gate 0 decision table.
        public sealed class Row
        {
            public string key, skill, fallback, extra, alternate, source, approved;
            public Ink ink;
            public float size, height, sample;
            public bool Gate => source.StartsWith("Assets/", StringComparison.Ordinal) && key != "glyph_go";
            public IEnumerable<(string pick,string prefab)> Candidates()
            {
                yield return ("primary",source);
                if (alternate!=null) yield return ("alternate",alternate);
                if (key=="t_mark_prick")
                    for (int i=2;i<=5;i++) yield return ("prick"+i,Hovl+"Prick "+i);
                // Lead's Gate 0 pick: War Cry's ring and Red Tide's Undertow are one darker-backed wine ring,
                // a copy of the Sigil frost nova in Blood ink over the Sigil dark ground disc.
                if (key=="t_cry_ring" || key=="tide_pull") yield return ("sigil","nova_frost");
            }
            public Row(string skill, string key, Ink ink, string source, string fallback,
                float size=1, float height=0, float sample=.16f, string extra=null, string alternate=null, string approved="fallback")
            {
                this.skill=skill; this.key=key; this.ink=ink; this.source=source; this.fallback=fallback;
                this.size=size; this.height=height; this.sample=sample; this.extra=extra; this.alternate=alternate; this.approved=approved;
            }
        }

        // approved = the lead's Gate 0 picks (2026-11-28); docs/step8_proof/gate0/look/picks.tsv (local) may override.
        public static readonly Row[] Rows = {
            new("rimesweep","t_rime_arc",Ink.Frost,All+"Slash Blue","k_slash_fin",.72f,.85f,approved:"primary"),
            new("shatterblow","t_shatter_chop",Ink.Frost,"swing_axe_chop","k_slash",1,1),
            new("shatterblow","t_shatter_ice",Ink.Frost,Synty+"FX_ShardIce_Explosion_01","burst_frost",.55f,0,.18f,"frozen_snap"),
            new("markingthrust","t_mark_prick",Ink.Hex,Hovl+"Prick 1","sword_thrust",.65f,1,approved:"prick2"),
            new("headsmansleap","t_leap_dash",Ink.Hex,"dash","dash",1,1),
            // Lead: the landing is burst_hex + crack (the Knight lane plays both itself), no slash. The fallback
            // is an empty prefab so the lane's Fx("t_leap_slash","k_slash_fin") plays nothing instead of the slash.
            new("headsmansleap","t_leap_slash",Ink.Hex,All+"Slash Magic",null,.68f,.8f),
            new("bonebreaker","t_bone_kick",Ink.Bone,"mace_blunt","hit_puff",1,.8f,.12f,"bone_chips"),
            new("gravequake","t_quake_ring",Ink.Bone,Synty+"FX_GroundCrack_Blast_01","mace_ring",.8f,0,.23f,"mace_shock",approved:"primary"),
            new("rimestomp","t_stomp_ring",Ink.Frost,"nova_frost","burst_frost",.75f,0,.22f,"gs_dust_wave"),
            new("doomingblow","t_doom_hit",Ink.Hex,Hovl+"Prick 2","curse_hit",.34f,1,.12f,"mace_blunt",approved:"primary"),
            new("warcry","t_cry_ring",Ink.Blood,Rivals+"FX_EnergyPush_01","blood_cast",.55f,0,.23f,approved:"sigil"),
            new("warcry","t_cry_aura",Ink.Blood,All+"Evil Aura",null,.38f,0,.45f),
            new("bolt","bolt_cast",Ink.Teal,"hex_cast","hex_cast",1,1.65f,.08f),
            new("bolt","bolt",Ink.Teal,"missile_hex","missile_hex",1,1.2f,.14f),
            new("bolt","bolt_hit",Ink.Teal,"curse_hit","curse_hit",1,1,.12f),
            new("bolt","bolt_burst",Ink.Teal,"burst","burst_iron",1,.4f,.16f),
            new("glyph","glyph_set",Ink.Hex,Synty+"FX_Ritual_Circle_01","zone_hex",1,0,.55f,alternate:Rivals+"FX_Runes_01"),
            new("glyph","glyph_go",Ink.Hex,All+"Purple Area","burst_hex",.48f,0,.2f,"burst_hex"),
            new("bloodray","ray_blood",Ink.Blood,All+"Beam Blue","k_slash_blood",1,1,.34f,alternate:Synty+"FX_PowerBeam_01",approved:"primary"),
            new("redtide","tide_push",Ink.Blood,Rivals+"FX_EnergyPush_01","harvest",1,0,.23f),
            new("redtide","tide_pull",Ink.Blood,Rivals+"FX_EnergyPull_01","blood_cast",1,0,.26f,approved:"sigil"),
        };

        static readonly string[] BloodCopies = { "k_slash_blood", "blood_cast", "burst_blood", "harvest", "harvest_t2",
            "harvest_t3", "ward_blood", "ward_blood_t2", "ward_blood_t3" };
        static readonly Dictionary<string, Material> materials = new();
        public static string PathFor(string key, string pick)
        {
            // FxPool recognises this prefix and preserves the Sigil shader's particle data even when a caller supplies a tint.
            // The tide burst must accept caller scale (1 for the ward, 3 for the tide).
            bool fixedSigil = key.StartsWith("bolt",StringComparison.Ordinal) || pick=="wine" && key!="k_slash_blood" && key!="burst_blood";
            return Dir + (fixedSigil ? "FX_Sigil_Step8_" : "FX_Step8_") + key + "_" + pick + ".prefab";
        }
        public static string SourcePath(string name)
        {
            if (name.StartsWith("Assets/")) return name + ".prefab";
            if (File.Exists(Sigil + name + ".prefab")) return Sigil + name + ".prefab";
            var entry = Library.I.fx.Find(x => x.key == name && x.prefab && !AssetDatabase.GetAssetPath(x.prefab).StartsWith(Dir));
            if (entry != null) return AssetDatabase.GetAssetPath(entry.prefab);
            if (name == "k_slash_blood") return "Assets/Gravemarch/Core/Generated/Prefabs/FX_k_slash_blood.prefab";
            throw new InvalidOperationException("Missing source for " + name);
        }

        public static void Generate()
        {
            Directory.CreateDirectory(Dir + "Materials");
            AssetDatabase.Refresh();
            materials.Clear();
            foreach (var row in Rows) {
                foreach (var (pick,prefab) in row.Candidates()) Make(row,pick,prefab);
                if (row.Gate) Make(row,"fallback",row.fallback);
            }
            foreach (string key in BloodCopies) Make(new Row("blood",key,Ink.Blood,key,null),"wine",key);
            AssetDatabase.SaveAssets();
        }

        static void Make(Row row, string pick, string source)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(PathFor(row.key,pick)));
            root.SetActive(false);
            try {
                if (source != null) {
                    float size=pick=="fallback" ? (row.key=="glyph_set" ? 1.1f/4 : 1) : row.size;
                    if (pick=="sigil") size=WineRingRadius(row.key)/4; // the Sigil nova is about 4 m across its ring at scale 1
                    // A Hovl fallback is an existing key the game plays through FxPool.Play with a Domain tint:
                    // pack materials untouched, every system's start colour set to the tint. Copy exactly that.
                    bool asPlayed=pick=="fallback" && SourcePath(source).StartsWith(Hovl);
                    var piece=Piece(root.transform,source,row,size,asPlayed);
                    if (row.key=="glyph_set" && pick!="fallback") FitGlyph(piece,pick=="alternate");
                    if (pick != "fallback" && row.extra != null)
                        Piece(root.transform,row.extra,row, row.key == "t_stomp_ring" ? .75f : 1);
                    if (pick!="wine" && !piece.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="dark")) {
                        float radius=row.key switch {
                            "glyph_set"=>1.1f, "glyph_go"=>3, "t_quake_ring"=>3.5f, "t_cry_ring"=>2,
                            "tide_push" or "tide_pull"=>4.5f, _=>0 };
                        if (pick=="sigil") radius=WineRingRadius(row.key)*1.15f; // the darker backing reaches past the ring
                        if (radius>0) {
                            var original=Load(row.key=="glyph_set" ? "zone_hex" : "harvest").transform.Find("dark");
                            if (!original) throw new InvalidOperationException("Missing Sigil ground backing");
                            var disc=Object.Instantiate(original.gameObject,root.transform);
                            disc.transform.localScale*=radius/4;
                            Paint(disc,row,true);
                            if (pick=="sigil") Darken(disc);
                        }
                    }
                    if (row.key=="ray_blood") {
                        if (pick=="fallback") SlashRow(piece);
                        if (pick!="fallback") FitBeam(piece,pick=="alternate");
                    }
                    TrimFrequent(root,row);
                }
                root.SetActive(true);
                if (!PrefabUtility.SaveAsPrefabAsset(root,PathFor(row.key,pick)))
                    throw new IOException("Could not generate " + row.key);
            } finally { Object.DestroyImmediate(root); }
        }
        static float WineRingRadius(string key) => key=="t_cry_ring" ? 2f : 4.5f;
        // The wine ring's backing: the Sigil dark disc, held near-black wine and fully dense, so the ring
        // reads as a dark stain on the dark field rather than a red glow.
        static void Darken(GameObject disc)
        {
            // Its own material: the shared wine disc material also backs the Harvest copies.
            foreach (var r in disc.GetComponentsInChildren<Renderer>(true)) {
                var mats=r.sharedMaterials;
                for (int i=0;i<mats.Length;i++) {
                    if (!mats[i]) continue;
                    string path=Dir+"Materials/Blood_winering_dark_"+i+".mat";
                    if (materials.TryGetValue(path,out var done)) { mats[i]=done; continue; }
                    var m=new Material(mats[i]);
                    var c=Colour(Ink.Blood);
                    foreach (string prop in new[]{"_ColorEdge","_ColorMid","_ColorCore"})
                        if (m.HasProperty(prop)) m.SetColor(prop,(c*.035f).linear);
                    mats[i]=GMFxKit.Save(m,path);
                    materials.Add(path,mats[i]);
                }
                r.sharedMaterials=mats;
            }
        }
        static GameObject Load(string source) => AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath(source))
            ?? throw new FileNotFoundException(source);

        static GameObject Piece(Transform parent, string source, Row row, float size, bool asPlayed=false)
        {
            var go = Object.Instantiate(Load(source),parent,false);
            go.name = Path.GetFileName(source);
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale *= size;
            string path=SourcePath(source);
            if (path.StartsWith(Hovl)) {
                // FxPool.Play supplies the root rotation and scale even when the pack prefab has a rotated root.
                go.transform.localRotation=Quaternion.identity;
                go.transform.localScale=Vector3.one*size;
            }
            foreach (var script in go.GetComponentsInChildren<MonoBehaviour>(true)) if (script) Object.DestroyImmediate(script);
            foreach (var light in go.GetComponentsInChildren<Light>(true)) light.enabled=false;
            foreach (var audio in go.GetComponentsInChildren<AudioSource>(true)) audio.enabled=false;
            foreach (var collider in go.GetComponentsInChildren<Collider>(true)) collider.enabled=false;
            if (asPlayed) {
                var ink=Colour(row.ink); ink.a=1;
                foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true)) {
                    var main=p.main;
                    main.stopAction=ParticleSystemStopAction.None;
                    main.scalingMode=ParticleSystemScalingMode.Hierarchy;
                    main.startColor=new ParticleSystem.MinMaxGradient(ink);
                }
                return go;
            }
            Paint(go,row,path.StartsWith(Sigil),path.StartsWith(Hovl));
            return go;
        }
        // The Hovl particle shaders consume their original UV streams, normal maps and dissolve
        // curves. Put the Domain hue into particle colour while preserving their fades and intensity.
        static ParticleSystem.MinMaxGradient TintGradient(ParticleSystem.MinMaxGradient original, Color hue)
        {
            Color Tint(Color value) {
                var result=hue*value.maxColorComponent;
                result.a=value.a;
                return result;
            }
            Gradient Ramp(Gradient originalRamp) {
                var ramp=new Gradient { mode=originalRamp.mode, colorSpace=originalRamp.colorSpace };
                ramp.SetKeys(originalRamp.colorKeys.Select(k=>new GradientColorKey(Tint(k.color),k.time)).ToArray(),
                    originalRamp.alphaKeys);
                return ramp;
            }
            switch (original.mode) {
                case ParticleSystemGradientMode.Color: original.color=Tint(original.color); break;
                case ParticleSystemGradientMode.TwoColors:
                    original.colorMin=Tint(original.colorMin); original.colorMax=Tint(original.colorMax); break;
                case ParticleSystemGradientMode.TwoGradients:
                    original.gradientMin=Ramp(original.gradientMin); original.gradientMax=Ramp(original.gradientMax); break;
                default: original.gradient=Ramp(original.gradient); break;
            }
            return original;
        }

        static void Paint(GameObject go, Row row, bool sigil, bool hovl=false)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) {
                var mats = r.sharedMaterials;
                for (int i=0; i<mats.Length; i++)
                    if (mats[i]) mats[i] = MaterialCopy(mats[i],row.ink,sigil,row.key == "ray_blood" && go.name!="k_slash_blood");
                r.sharedMaterials=mats;
                if (r is ParticleSystemRenderer pr && pr.trailMaterial)
                    pr.trailMaterial=MaterialCopy(pr.trailMaterial,row.ink,sigil,false);
            }
            foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true)) {
                var main=p.main;
                main.stopAction=ParticleSystemStopAction.None;
                main.scalingMode=ParticleSystemScalingMode.Hierarchy;
                if (sigil) continue; // R, G and B encode the Sigil shader's erosion, brightness and wipe.
                if (hovl && row.ink!=Ink.Blood) {
                    main.startColor=TintGradient(main.startColor,Colour(row.ink));
                    var overLife=p.colorOverLifetime;
                    if (overLife.enabled) overLife.color=TintGradient(overLife.color,Color.white);
                    var bySpeed=p.colorBySpeed;
                    if (bySpeed.enabled) bySpeed.color=TintGradient(bySpeed.color,Color.white);
                    continue;
                }
                main.startColor=Color.white;
                var life=p.colorOverLifetime;
                if (life.enabled) {
                    var g=new Gradient();
                    var old=life.color.gradient;
                    g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                        old != null ? old.alphaKeys : new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});
                    life.color=g;
                }
                var speed=p.colorBySpeed; speed.enabled=false;
                if (row.key == "t_cry_ring") { main.loop=false; main.startLifetimeMultiplier=Mathf.Min(.4f,main.startLifetimeMultiplier); }
            }
        }

        static Material MaterialCopy(Material src, Ink ink, bool sigil, bool beam)
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(src,out string guid,out long local);
            string key=$"{ink}_{guid}_{local}_{(beam ? "beam" : "fx")}";
            if (materials.TryGetValue(key,out var cached)) return cached;
            var m=new Material(src);
            Color c=Colour(ink);
            bool shadow=src.name.IndexOf("dark",StringComparison.OrdinalIgnoreCase)>=0 || src.name.EndsWith("_Core");
            var edge=ink==Ink.Bone ? new Color(.24f,.36f,.23f) : c*.39f;
            if (sigil && m.HasProperty("_ColorCore")) {
                m.SetColor("_ColorEdge",(shadow ? c*.05f : edge).linear);
                m.SetColor("_ColorMid",(shadow ? c*.07f : c*.78f).linear);
                m.SetColor("_ColorCore",(shadow ? c*.08f : c).linear);
                if (ink==Ink.Teal) {
                    // Keep the Sigil stamp's authored blend. Its luminous band surrounds a near-black centre.
                    m.SetColor("_ColorMid",c.linear);
                    m.SetColor("_ColorEdge",(c*.65f).linear);
                }
                if (ink!=Ink.Teal && m.HasProperty("_Opaque")) m.SetFloat("_Opaque",1);
            } else if (ink==Ink.Frost && src.name=="FX_Ice_01" && m.HasProperty("_BaseColor")) {
                // The Shatter Blow shards use lit, faceted geometry with a smoothness response.
                m.SetColor("_BaseColor",c);
            } else if (sigil && ink==Ink.Bone && m.HasProperty("_ColorRoot")) {
                foreach (string prop in new[]{"_ColorRoot","_ColorBody","_ColorTip"})
                    m.SetColor(prop,(prop=="_ColorRoot" ? edge : c)*src.GetColor(prop).maxColorComponent);
            } else if (ink!=Ink.Blood && AssetDatabase.GetAssetPath(src).StartsWith("Assets/Hovl Studio/")) {
                // Preserve Hovl's shader, textures, blend state and keywords on this local copy.
                // Desaturate material tints so the particle stream supplies the hue.
                for (int i=0;i<m.shader.GetPropertyCount();i++) {
                    if (m.shader.GetPropertyType(i)!=UnityEngine.Rendering.ShaderPropertyType.Color) continue;
                    int prop=m.shader.GetPropertyNameId(i);
                    var value=m.GetColor(prop);
                    float v=value.maxColorComponent;
                    m.SetColor(prop,new Color(v,v,v,value.a));
                }
            } else if ((ink!=Ink.Blood || !beam) && m.HasProperty("_ShapeColor")) {
                // Blood keeps the All In 1 shape masks too (the generic ink shader drew Evil Aura as a flat
                // square); the copy below is alpha-blended with glow off, so it stays dark wine.
                // Preserve All In 1 UV scrolling, shape layers and erosion.
                m.SetColor("_Color",c);
                foreach (string prop in new[]{"_ShapeColor","_Shape2Color","_Shape3Color"})
                    if (m.HasProperty(prop)) m.SetColor(prop,Color.white);
                foreach (string prop in new[]{"_Glow","_DepthGlow","_ColorRampBlend"})
                    if (m.HasProperty(prop)) m.SetFloat(prop,0);
                m.SetFloat("_SrcMode",5); m.SetFloat("_DstMode",10);
                m.SetFloat("_Alpha",Mathf.Min(.8f,m.GetFloat("_Alpha")));
            } else {
                // Pack variants use incompatible additive blend modes and HDR tints. Retain their mesh,
                // UV transform and owned mask, then run the copy through one bounded alpha shader.
                string prop=new[]{"_MainTex","_BaseMap","_MaskTex","_Texture"}.FirstOrDefault(p=>src.HasProperty(p) && src.GetTexture(p));
                m.shader=Shader.Find("Gravemarch/FX/Step8 Ink") ?? throw new InvalidOperationException("Missing ink shader");
                if (prop!=null) {
                    m.SetTexture("_MainTex",src.GetTexture(prop));
                    m.SetTextureScale("_MainTex",src.GetTextureScale(prop));
                    m.SetTextureOffset("_MainTex",src.GetTextureOffset(prop));
                }
                m.SetColor("_Ink",c.linear); m.SetColor("_Dark",(beam ? c*.09f : edge).linear);
                m.SetFloat("_Beam",beam ? 1 : 0); m.renderQueue=3000;
            }
            var mat=GMFxKit.Save(m,Dir+"Materials/"+key+".mat");
            materials.Add(key,mat);
            return mat;
        }

        static void TrimFrequent(GameObject root, Row row)
        {
            if (row.ink != Ink.Teal && row.key != "ray_blood") return;
            string keep=row.key switch { "bolt"=>"core halo", "bolt_cast"=>"core triangle",
                "bolt_hit"=>"core eye", "bolt_burst"=>"core stamp", _=>null };
            var systems=root.GetComponentsInChildren<ParticleSystem>(true);
            var retained=(keep==null ? systems.Take(2) : systems.Where(p=>keep.Split(' ').Contains(p.name))).ToHashSet();
            foreach (var p in systems.Reverse()) {
                if (retained.Contains(p)) continue;
                // Remove systems as units. A retained descendant keeps its authored transform.
                var t=p.transform;
                for (int i=t.childCount-1;i>=0;i--) t.GetChild(i).SetParent(t.parent,true);
                Object.DestroyImmediate(p.gameObject);
            }
            int count=root.GetComponentsInChildren<ParticleSystem>(true).Length;
            if (count>2 || (keep!=null && count!=2)) throw new InvalidOperationException("Particle budget/shape: "+row.key+" "+count);
        }
        static void FitGlyph(GameObject piece,bool meshRune)
        {
            const float width=2.2f;
            if (meshRune) {
                var box=new Bounds(Vector3.zero,Vector3.zero);
                foreach (var mesh in piece.GetComponentsInChildren<MeshFilter>(true)) {
                    var b=mesh.sharedMesh.bounds;
                    for (int i=0;i<8;i++) {
                        var corner=new Vector3((i&1)==0 ? b.min.x : b.max.x,(i&2)==0 ? b.min.y : b.max.y,
                            (i&4)==0 ? b.min.z : b.max.z);
                        box.Encapsulate(piece.transform.InverseTransformPoint(mesh.transform.TransformPoint(corner)));
                    }
                }
                if (Mathf.Max(box.size.x,box.size.z)<.01f) throw new InvalidOperationException("Missing glyph surface");
                piece.transform.localScale*=width/Mathf.Max(box.size.x,box.size.z);
                return;
            }
            var ring=piece.GetComponent<ParticleSystem>();
            var main=ring.main; main.loop=true; main.duration=6; main.startDelay=0;
            main.startLifetime=6; main.startSize=width; main.startSpeed=0;
            var size=ring.sizeOverLifetime; size.enabled=false;
            var shape=ring.shape; shape.enabled=false;
            var em=ring.emission; em.rateOverTime=0; em.SetBursts(new[]{new ParticleSystem.Burst(0,1)});
            ring.GetComponent<ParticleSystemRenderer>().renderMode=ParticleSystemRenderMode.HorizontalBillboard;
        }

        static void FitBeam(GameObject piece,bool particleMesh)
        {
            // Both packs supply a different beam surface. Extract the mesh at the use size,
            // without the demonstration charge, electricity, spark fountain or impact flash.
            var parent=piece.transform.parent;
            var model=new GameObject("Held beam");
            model.transform.SetParent(parent,false);
            var mesh=model.AddComponent<MeshFilter>();
            var renderer=model.AddComponent<MeshRenderer>();
            if (particleMesh) {
                var beam=piece.GetComponent<ParticleSystemRenderer>();
                mesh.sharedMesh=beam.mesh;
                renderer.sharedMaterial=beam.sharedMaterial;
            } else {
                var beam=piece.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.name=="BlueBeam");
                mesh.sharedMesh=beam.sharedMesh;
                renderer.sharedMaterials=beam.GetComponent<MeshRenderer>().sharedMaterials;
            }
            if (!mesh.sharedMesh) throw new InvalidOperationException("Missing owned Blood Ray mesh");
            Object.DestroyImmediate(piece);
            var t=mesh.transform;
            var bounds=mesh.sharedMesh.bounds;
            var d=bounds.size;
            int axis=d.x>d.y && d.x>d.z ? 0 : d.y>d.z ? 1 : 2;
            int width=(axis+1)%3, other=(axis+2)%3;
            if (d[other]>d[width]) width=other;
            var across=Vector4.zero;
            across[width]=1/Mathf.Max(.01f,d[width]);
            across.w=-bounds.center[width]*across[width];
            foreach (var mat in renderer.sharedMaterials) {
                mat.SetVector("_Across",across);
                EditorUtility.SetDirty(mat);
            }
            var direction=axis==0 ? Vector3.right : axis==1 ? Vector3.up : Vector3.forward;
            var scale=new Vector3(1/Mathf.Max(.01f,d.x),1/Mathf.Max(.01f,d.y),1/Mathf.Max(.01f,d.z));
            scale[axis]=10/Mathf.Max(.01f,d[axis]);
            t.localScale=scale; t.localRotation=Quaternion.FromToRotation(direction,Vector3.forward);
            t.localPosition=Vector3.forward*5 - t.localRotation*Vector3.Scale(scale,bounds.center);
        }

        static void SlashRow(GameObject piece)
        {
            // One burst per system travels along the source shape's local forward line.
            foreach (var ps in piece.GetComponentsInChildren<ParticleSystem>(true)) {
                var shape=ps.shape; shape.enabled=true; shape.shapeType=ParticleSystemShapeType.SingleSidedEdge;
                shape.radius=5; shape.rotation=new Vector3(0,90,0); shape.position=new Vector3(0,0,5);
                shape.radiusMode=ParticleSystemShapeMultiModeValue.BurstSpread;
                var main=ps.main; main.loop=true; main.duration=.24f; main.startLifetime=.32f;
                main.maxParticles=Mathf.Max(main.maxParticles,12); // the source caps at 1, which drew one slash, not a row
                var em=ps.emission; em.rateOverTime=0; em.SetBursts(new[]{new ParticleSystem.Burst(0,5)});
            }
        }

        public const string Review="docs/step8_proof/gate0/look/picks.tsv";
        public static void Bind()
        {
            var lib=Library.I;
            var picks=Rows.Where(r=>r.Gate).ToDictionary(r=>r.key,r=>r.approved);
            if (File.Exists(Review)) {
                var seen=new HashSet<string>();
                foreach (var line in File.ReadAllLines(Review).Where(l=>l.Trim().Length>0 && !l.StartsWith("#"))) {
                    var cols=line.Split('\t');
                    if (cols.Length!=2 || !seen.Add(cols[0]) || !picks.ContainsKey(cols[0]) ||
                        cols[1]!="fallback" && !Rows.First(r=>r.key==cols[0]).Candidates().Any(c=>c.pick==cols[1]))
                        throw new FormatException("Bad Gate 0 decision: "+line);
                    picks[cols[0]]=cols[1];
                }
            }
            void Register(string key,string pick, string alias = null) {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PathFor(key,pick));
                if (!prefab) throw new FileNotFoundException(PathFor(key,pick));
                string binding = alias ?? key;
                lib.fx.RemoveAll(e=>e.key==binding);
                lib.fx.Add(new Library.Named{key=binding,prefab=prefab});
                Debug.Log($"[LookFX] {binding} {pick} {prefab.name}");
            }
            foreach (var r in Rows) Register(r.key,r.Gate ? picks[r.key] : "primary");
            foreach (var key in BloodCopies) Register(key,"wine");
            Register("t_rime_arc", "primary", "t_rime_arc_primary");
            Register("t_shatter_chop", "primary", "t_shatter_chop_primary");
            Register("t_shatter_ice", "primary", "t_shatter_ice_primary");
            Register("t_mark_prick", "prick2", "t_mark_prick_prick2");
            Register("t_quake_ring", "fallback", "t_quake_ring_fallback");
            Register("t_quake_ring", "primary", "t_quake_ring_primary");
            // Generate can run twice within one editor session.
            typeof(Library).GetField("fxMap",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(lib,null);
            EditorUtility.SetDirty(lib);
        }
    }
    // Resolve the sandbox kit independently of Step 8's audition picks. These
    // references live only in the build copy of the arena scene.
    public sealed class GMKnightFxBuild : UnityEditor.Build.IProcessSceneWithReport
    {
        const string Arena = "Assets/Gravemarch/World/Scenes/Battle_ColdHarrow.unity";
        const string Fx = "Assets/Gravemarch/FX/";
        const string Sigil = Fx + "Sigil/FX_Sigil_";
        const string Brush = Fx + "Brushwork/FX_Brushwork_";
        const string Hovl = "Assets/Hovl Studio/Sword slash VFX/Prefabs/";
        const string Toolkit = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/";
        const string Particles = "Assets/Synty/PolygonParticleFX/Prefabs/FX_";
        const string Rivals = "Assets/Synty/PolygonFantasyRivals/Prefabs/FX/";

        static readonly (string key, string path, string layers, float cap)[] Kits = {
            ("rimesweep.primary", Hovl + "Sword Slash 13", "Sword Slash 13|Slash2|SlashSmoke|Sparks", 1.4f),
            ("rimesweep.foe", Fx + "Hewn/FX_Hewn_frost_hit", "burst|chips", 1f),
            ("rimesweep.ground", Sigil + "gs_dust_wave", "dust", 1f),
            ("shatterblow.primary", Particles + "ShardIce_Shooting_01",
                "FX_ShardIce_Shooting_01|FX_ShardIce_Smaller_Trail_01|FX_ShardIce_Debris_02|FX_ShardIce_Blast_Trail_01|FX_ShardIce_Dust_Trail_01", 1f),
            ("shatterblow.blade", Hovl + "Sword Slash 8", "Sword Slash 8|Trail|Cut|Sparks", 1f),
            ("shatterblow.foe", Brush + "frost_hit", "star|spikes", 1f),
            ("shatterblow.frozen", Particles + "ShardIce_Explosion_01",
                "FX_ShardIce_Explosion_01|FX_ShardIce_Smaller_01|FX_ShardIce_Debris_End_01|FX_ShardIce_Debris_End_02", 1f),
            ("markingthrust.primary", Sigil + "swing_sword_thrust", "fin_streak", 1.3f),
            ("markingthrust.tip", Fx + "Step8/FX_Step8_t_mark_prick_prick5", "Prick 5|Trail|Sparks", 1f),
            ("markingthrust.foe", Fx + "Hewn/FX_Hewn_curse_hit", "burst|chips", 1f),
            ("headsmansleap.primary", Hovl + "Spikes attack", "Spikes attack|Spikes|SparksLong|SmokeDark", 1.5f),
            ("headsmansleap.foe", Toolkit + "Purple Impact", "Purple Impact|Sparks", 1f),
            ("headsmansleap.ground", Particles + "MagicBlast_02", "FX_MagicBlast_Ground_02", 1f),
            ("rendingflurry.primary", Hovl + "Sword Slash 11", "Sword Slash 11|SlashSmoke|Sparks", 1.3f),
            ("rendingflurry.foe", Sigil + "hit_sword_crit", "fin_line|fin_sparks", 1f),
            ("bonebreaker.primary", Sigil + "gate_open", "dust|fall", 1f),
            ("bonebreaker.boot", Rivals + "FX_Sparks_01", "FX_Sparks_01", 1f),
            ("bonebreaker.foe", Sigil + "bone_chips", "chips", 1.3f),
            ("gravequake.ground", Particles + "GroundCrack_Blast_01", "FX_GroundCrack_01|FX_GroundCrack_Dust_01", 1.4f),
            ("gravequake.primary", Particles + "ShardRock_Explosion_01",
                "FX_ShardRock_Smaller_01|FX_ShardRock_Debris_End_01|FX_ShardRock_Debris_End_02", 1f),
            ("gravequake.spikes", Sigil + "bone_burst_t3", "main|sides|clods|crumbs", 1f),
            ("gravequake.foe", Particles + "Impact_Stone_01", "FX_Impact_Stone_01|FX_Impact_Dust_01", 1f),
            ("harvest.primary", Hovl + "Sword Slash 7", "Sword Slash 7|Slash|Slashes", 1f),
            ("harvest.foe", Particles + "Explosion_Body_Bloody_01", "FX_Explosion_Body_Bloody_01|FX_Explosion_Body_Blood_01", 1f),
            ("cleave.primary", Toolkit + "Slash Blue", "Slash|Core|Sparks", 1f),
            ("cleave.foe", Sigil + "hit_spark", "fin_flash|fin_sparks", 1.5f),
            ("cleave.ground", Sigil + "hit_gs_push", "dust|streaks", 1f)
        };

        internal static void MeasureNative(string output)
        {
            var preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var cameraObject = new GameObject("Knight native measure camera");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, preview);
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.SetPositionAndRotation(new Vector3(0, 7, -9),
                Quaternion.LookRotation(new Vector3(0, -7, 9)));
            var mesh = new Mesh();
            var vertices = new List<Vector3>();
            var report = new List<string> { "key\tguid\tpath\trenderer\tpeak width m\tpeak height m\tpeak depth m\tpeak radius m\ttexture" };
            try
            {
                foreach (var (key, stem, layers, _) in Kits)
                {
                    string path = stem + ".prefab";
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(Require<GameObject>(path), preview);
                    try
                    {
                        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                        var systems = instance.GetComponentsInChildren<ParticleSystem>(true);
                        var subEmitters = new HashSet<ParticleSystem>();
                        foreach (var p in systems)
                        {
                            p.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                            var main = p.main;
                            main.stopAction = ParticleSystemStopAction.None;
                            main.loop = false;
                            p.useAutoRandomSeed = false;
                            p.randomSeed = (uint)(8741 + Array.IndexOf(systems, p) * 7919);
                            var sub = p.subEmitters;
                            if (sub.enabled)
                                for (int i = 0; i < sub.subEmittersCount; i++)
                                    subEmitters.Add(sub.GetSubEmitterSystem(i));
                        }

                        var roots = systems.Where(p => !subEmitters.Contains(p)).ToArray();
                        var wanted = new HashSet<string>(layers.Split('|'), StringComparer.Ordinal);
                        var renderers = instance.GetComponentsInChildren<ParticleSystemRenderer>(true)
                            .Where(r => wanted.Contains(r.name)).ToArray();
                        var largest = new Vector3[renderers.Length];
                        var radius = new float[renderers.Length];
                        var observed = new bool[renderers.Length];
                        const ParticleSystemBakeMeshOptions options = ParticleSystemBakeMeshOptions.BakePosition |
                            ParticleSystemBakeMeshOptions.BakeRotationAndScale;
                        for (int frame = 0; frame < 72; frame++)
                        {
                            foreach (var root in roots) root.Simulate(1f / 60f, false, frame == 0, false);
                            for (int i = 0; i < renderers.Length; i++)
                            {
                                var r = renderers[i];
                                if (!r.enabled || r.GetComponent<ParticleSystem>().particleCount == 0) continue;
                                mesh.Clear();
                                r.BakeMesh(mesh, camera, options);
                                if (mesh.vertexCount == 0) continue;
                                observed[i] = true;
                                mesh.RecalculateBounds();
                                mesh.GetVertices(vertices);
                                largest[i] = Vector3.Max(largest[i], mesh.bounds.size);
                                foreach (var vertex in vertices)
                                    radius[i] = Mathf.Max(radius[i], new Vector2(vertex.x, vertex.z).magnitude);
                            }
                        }
                        string guid = AssetDatabase.AssetPathToGUID(path);
                        for (int i = 0; i < renderers.Length; i++)
                        {
                            var r = renderers[i];
                            if (!observed[i])
                            {
                                report.Add($"{key}\t{guid}\t{path}\t{r.name}\tno native geometry observed");
                                continue;
                            }
                            var material = r.sharedMaterial;
                            var t = material ? material.mainTexture : null;
                            var size = largest[i];
                            report.Add(FormattableString.Invariant($"{key}\t{guid}\t{path}\t{r.name}\t{size.x:F3}\t{size.y:F3}\t{size.z:F3}\t{radius[i]:F3}\t{(t ? t.name : "none")}"));
                        }
                    }
                    finally { Object.DestroyImmediate(instance); }
                }
            }
            finally
            {
                Object.DestroyImmediate(mesh);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);
            }
            File.WriteAllLines(Path.Combine(output, "knight_native.tsv"), report);
        }

        public int callbackOrder => 1;

        public void OnProcessScene(UnityEngine.SceneManagement.Scene scene, UnityEditor.Build.Reporting.BuildReport report)
        {
            if (report == null || scene.path != Arena ||
                !PlayerSettings.productName.EndsWith(" Knight Sandbox", StringComparison.Ordinal)) return;

            var go = new GameObject("Knight sandbox effect sources");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            var catalogue = go.AddComponent<KnightFxSources>();
            catalogue.sources = new KnightFxSources.Source[Kits.Length];
            for (int i = 0; i < Kits.Length; i++)
            {
                var (key, path, layers, cap) = Kits[i];
                path += ".prefab";
                var prefab = Require<GameObject>(path);
                var renderers = prefab.GetComponentsInChildren<Renderer>(true);
                foreach (string layer in layers.Split('|'))
                    if (!renderers.Any(r => r.name == layer && r.sharedMaterial))
                        throw new UnityEditor.Build.BuildFailedException($"{key}: missing renderer/material {layer} in {path}");
                catalogue.sources[i] = new KnightFxSources.Source {
                    key = key, path = path, guid = AssetDatabase.AssetPathToGUID(path),
                    prefab = prefab, layers = layers.Split('|'), scaleCap = cap
                };
            }
            catalogue.spriteShader = Require<Shader>(Fx + "Shaders/GMFxSprite.shader");
            catalogue.facetShader = Require<Shader>(Fx + "Shaders/GMFxFacet.shader");
        }

        static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new UnityEditor.Build.BuildFailedException("Missing Knight FX asset: " + path);
            return asset;
        }
    }

}
