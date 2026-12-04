using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravemarch.WorldEditor
{
    public static partial class R35Scenery
    {
        static readonly HashSet<string> ArtGroups = new HashSet<string> {
            "Architecture","Backdrop","Props","Dressing","Swamp","Surround","Fx","Lighting","GroundVisual","Bailey","Keep","Parapet","Stairs"
        };
        static bool AuthoredArt(Transform t, Transform root)
        {
            while (t.parent && t.parent!=root) t=t.parent;
            return t.parent==root && ArtGroups.Contains(t.name);
        }
        static bool Family(Transform t,string token)
        {
            for (;t;t=t.parent) if (Has(t.name,token)) return true;
            return false;
        }
        static Material Original(Material m)
        {
            if (!m) return null;
            string path=AssetDatabase.GetAssetPath(m);
            if (!path.StartsWith(Folder,StringComparison.Ordinal) || !m.name.StartsWith("R35M_",StringComparison.Ordinal)) return m;
            int split=m.name.LastIndexOf('_');
            var original=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(m.name.Substring(split+1)));
            if (!original) throw new InvalidOperationException("Missing original for "+path);
            return original;
        }
        static Material Variant(Site s,Material source,string treatment,Action<Material> setup)
        {
            string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
            if (string.IsNullOrEmpty(guid) || !AssetDatabase.IsMainAsset(source)) throw new InvalidOperationException("Expected material asset: "+source.name);
            string key="R35M_"+treatment+"_"+guid;
            if (s.materials.TryGetValue(key,out var cached)) return cached;
            string path=Folder+key+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) EditorUtility.CopySerialized(source,m);
            else { m=new Material(source); AssetDatabase.CreateAsset(m,path); }
            m.name=key; setup(m); EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); s.materials.Add(key,m);
            return m;
        }

        static void Colours(Material m,Color c,params string[] names)
        {
            foreach (string p in names) if (m.HasProperty(p)) m.SetColor(p,c);
        }
        static void Number(Material m,string p,float n) { if(m.HasProperty(p)) m.SetFloat(p,n); }
        static void TextureSlots(Material m,Texture tex,params string[] names)
        {
            foreach (string p in names) if(m.HasProperty(p)) m.SetTexture(p,tex);
        }

        static void Surfaces(Site s)
        {
            GMSceneryPackRebind.RestorePackSky();
            int grounds=0;
            RestoreFlames(s);
            foreach (var r in s.original.GetComponentsInChildren<Renderer>(true))
            {
                if (!AuthoredArt(r.transform,s.original.transform)) continue;
                if (r is ParticleSystemRenderer particles)
                {
                    TuneAtmosphere(s,particles);
                    continue;
                }
                if (GMSceneryPackRebind.IsPackMesh(r)) continue;
                var slots=r.sharedMaterials; bool changed=false;
                for (int i=0;i<slots.Length;i++)
                {
                    var src=Original(slots[i]); if (!src) continue;
                    var dest=Surface(s,src);
                    if (src.name==s.GroundKey) grounds++;
                    if (dest!=slots[i]) { slots[i]=dest; changed=true; }
                }
                if (changed) { r.sharedMaterials=slots; Changed(r); }
            }
            if (grounds==0) throw new InvalidOperationException("Cannot locate ground material "+s.GroundKey);
        }

        static Material Surface(Site s,Material src)
        {
            string n=src.name;
            if (IsFireMaterial(n)) return FireMeshBinding(src);
            if (n==s.GroundKey) return GroundMaterial(s,src);
            bool forge=s.field==Field.Cinderwick;
            if (n.StartsWith("World_Wightlight",StringComparison.Ordinal) || n=="KeepTerrace_GraveSlot" ||
                n=="GallowsHeath_GravePool" || n=="PaleKeep_DaisRune")
                return Variant(s,src,"Glow"+s.field,m=>
                {
                    bool beam=n.StartsWith("World_Wightlight",StringComparison.Ordinal);
                    bool gold=forge || n.EndsWith("Gold") || n=="PaleKeep_DaisRune";
                    Color glow=H(gold ? "E8AA51" : n.EndsWith("Frost") ? "65BFE5" :
                        s.Cemetery && beam ? "47BA85" : s.field==Field.Blackfen ? "3B9C7D" : "6094A3");
                    var tex=m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") as Texture2D : null;
                    if (tex)
                    {
                        string id=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(tex));
                        var t=PaintTexture("R35_Glow_"+id,tex,"neutral-glow",(w,h)=>(x,y,p)=>
                        { byte v=Math.Max(p.r,Math.Max(p.g,p.b)); return new Color32(v,v,v,p.a); });
                        TextureSlots(m,t,"_BaseMap","_MainTex");
                    }
                    glow*=beam ? 1.12f : .71f; glow.a=beam ? .78f : n=="PaleKeep_DaisRune" ? .09f : .56f;
                    Colours(m,glow,"_BaseColor","_Color");
                });
            if (n=="PaleKeep_DaisStone" || n=="KeepTerrace_Stone")
                return Variant(s,src,s.field==Field.PaleKeep ? "RoyalStone" : "WatchStone",m=>
                {
                    Colours(m,H(s.field==Field.PaleKeep ? "8292BC" : "80AC91"),"_BaseColor","_Color");
                    // The old dais emitted lavender over its entire surface, even in shade.
                    if(n=="PaleKeep_DaisStone") { Colours(m,Color.black,"_EmissionColor"); m.DisableKeyword("_EMISSION"); }
                    Number(m,"_Smoothness",.22f);
                });
            if(n=="GallowsHeath_DryStone") return Variant(s,src,"HeathMasonry",m=>
                Colours(m,H("BCA36E"),"_BaseColor","_Color"));
            return src;
        }

        static Material GroundMaterial(Site s,Material src,bool final=false,PracticalFootprints footprints=null)
        {
            return Variant(s,src,(final ? "FinalGround" : "Ground")+s.field,m=>
            {
                var tex=src.GetTexture("_BaseMap") as Texture2D;
                TextureSlots(m,GroundPaint(s,tex,final,footprints),"_BaseMap","_MainTex");
                Number(m,"_Smoothness",s.field==Field.Blackfen ? .19f : s.field==Field.Rimewatch ? .12f : s.Terrace ? .13f : .10f);
                if(s.field==Field.Cinderwick)
                {
                    m.SetTexture("_EmissionMap",CinderEmission(s,tex));
                    m.SetColor("_EmissionColor",H("FFB946")*2.35f); m.EnableKeyword("_EMISSION");
                    Number(m,"_EnvironmentReflections",0); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                }
                Number(m,"_DetailAlbedoMapScale",.44f); Number(m,"_DetailNormalMapScale",.56f);
                m.DisableKeyword("_DETAIL_MULX2"); m.EnableKeyword("_DETAIL_SCALED");
            });
        }

        static bool IsFireMaterial(string name) => Has(name,"Flame") || Has(name,"Ember") ||
            (Has(name,"Fire") && !Has(name,"Fireflies")) || name=="Generic_Candle_Glow_01";

        static Material FireMeshBinding(Material src)
        {
            // The old wight-coloured lamp beads were converted to amber in pass 1.
            // Use the project's intact amber HDR bead for those lamps as well.
            if (src.name!="World_Ember_3DFF8A" && src.name!="World_Ember_B45CFF") return src;
            var amber=AssetDatabase.LoadAssetAtPath<Material>(WorldKit.GenDir+"World_Ember_FF8A2B.mat");
            if (!amber) throw new InvalidOperationException("Missing authored amber core.");
            return amber;
        }

        // WorldKit instantiates and renames the prefab roots. The spread and ember child
        // names identify the original size even where both sizes were named Flame_House.
        static string FlamePrefab(Transform root)
        {
            if (root.Find("FX_Fire_Embers_01")) return WorldKit.DFO+"FX/FX_Fire_01";
            if (root.Find("FX_Fire_Large_Embers_01")) return WorldKit.DFO+"FX/FX_Fire_Large_01";
            if (root.Find("FX_Fire_Huge_Embers_01")) return WorldKit.DFO+"FX/FX_Fire_Huge_01";
            if (root.Find("FX_SpiritFire_Embers_03")) return WorldKit.DFO+"FX/FX_SpiritFire_01";
            switch (root.name)
            {
                case "FX_Fire_Embers_01":
                case "FX_Fire_Embers_Large_01":
                case "FX_Candle_Flame_Vert_01":
                case "FX_Ash_01": return WorldKit.DFA+"FX/"+root.name;
                default: return null;
            }
        }

        static void RestoreFlames(Site s)
        {
            int count=0;
            foreach (var ps in s.original.GetComponentsInChildren<ParticleSystem>(true))
            {
                var root=ps.transform;
                if (!AuthoredArt(root,s.original.transform) || root.parent.GetComponentInParent<ParticleSystem>(true)) continue;
                string path=FlamePrefab(root);
                if (path==null) continue;
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path+".prefab");
                if (!prefab) throw new InvalidOperationException("Missing owned effect "+path);
                foreach (var target in ps.GetComponentsInChildren<ParticleSystem>(true))
                {
                    // Cinderwick keeps its separate smoke grade. Restore only the ember child.
                    if (root.name=="FX_Ash_01" && target.name!="FX_Ash_Embers_01") continue;
                    string child=AnimationUtility.CalculateTransformPath(target.transform,root);
                    var source=target==ps ? prefab.transform : prefab.transform.Find(child);
                    if (!source || !source.TryGetComponent<ParticleSystem>(out var authored))
                        throw new InvalidOperationException("Cannot match emitter "+child+" in "+path);
                    // Copy serialized gradients to preserve HDR values, key timings, alpha,
                    // gradient mode and the authored enable flag. Leave simulation state alone.
                    var dest=new SerializedObject(target);
                    var from=new SerializedObject(authored);
                    dest.CopyFromSerializedPropertyIfDifferent(from.FindProperty("InitialModule.startColor"));
                    dest.CopyFromSerializedPropertyIfDifferent(from.FindProperty("ColorModule"));
                    if (dest.ApplyModifiedPropertiesWithoutUndo()) Changed(target);
                    var renderer=target.GetComponent<ParticleSystemRenderer>();
                    var original=authored.GetComponent<ParticleSystemRenderer>();
                    if (renderer.minParticleSize!=original.minParticleSize || renderer.maxParticleSize!=original.maxParticleSize ||
                        !renderer.sharedMaterials.SequenceEqual(original.sharedMaterials))
                    {
                        renderer.sharedMaterials=original.sharedMaterials;
                        renderer.minParticleSize=original.minParticleSize;
                        renderer.maxParticleSize=original.maxParticleSize;
                        Changed(renderer);
                    }
                    count++;
                }
            }
            Debug.Log(Log+s.field+" matched "+count+" flame, candle and ember emitters to their source prefabs.");
        }

        static void TuneAtmosphere(Site s,ParticleSystemRenderer r)
        {
            if (IsFireMaterial(r.name)) return;
            var ps=r.GetComponent<ParticleSystem>(); if (!ps) return;
            bool mote=Family(r.transform,"WightMotes") || Family(r.transform,"Fireflies");
            bool smoke=s.field==Field.Cinderwick && (Family(r.transform,"FX_Smoke") || r.name=="FX_Ash_01");
            if (!mote && !smoke) return;
            if (mote && s.field==Field.ColdHarrow && (r.transform.position-new Vector3(0,1.2f,22)).sqrMagnitude<.15f)
            {
                // This mesh emitter (old screen limit .5) is in front of the shoulder lens; the gate is behind it.
                // Retain the GameObject and particle system. Only this purely decorative renderer is suppressed.
                if (r.GetComponent<Collider>() || r.GetComponentInChildren<Collider>(true)) throw new InvalidOperationException("Unexpected collider on causeway motes");
                r.enabled=false; Changed(r); return;
            }
            var main=ps.main;
            main.startColor=mote ? H("A1C4B2") : Color.white;
            if (mote) { main.startSize3D=false; main.startSize=new ParticleSystem.MinMaxCurve(.018f,.047f); }
            var life=ps.colorOverLifetime;
            var grad=new Gradient();
            Color a=mote ? H("78AB9B") : H("C09260");
            Color b=mote ? H("628C85") : H("715036");
            grad.SetKeys(new[]{new GradientColorKey(a,0),new GradientColorKey(b,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(mote ? .65f : .39f,.16f),
                      new GradientAlphaKey(smoke ? .19f : .72f,.65f),new GradientAlphaKey(0,1)});
            life.enabled=true; life.color=new ParticleSystem.MinMaxGradient(grad);
            r.minParticleSize=0; r.maxParticleSize=mote ? .009f : .08f;
            Changed(ps); Changed(r);
        }
    }
}

