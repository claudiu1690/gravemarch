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

        static Color32 NightSky(Field field,Color32 pixel,float latitude)
        {
            Color c=pixel;
            Color.RGBToHSV(c,out float hue,out float sat,out float value);
            if(field==Field.Cinderwick)
            {
                // Keep the panorama's directional clouds and light them from below, including
                // the blue-facing half of the original panorama seen down the street.
                float heat=1-Fade(.49f,.62f,latitude);
                float lit=Fade(.07f,.78f,value);
                Color smoke=Color.Lerp(Tone(0x442C18),Tone(0xD79B46),lit);
                Color vault=Color.Lerp(Tone(0x14223F),Tone(0x526E8C),lit);
                Color result=Color.Lerp(vault,smoke,heat);
                float stars=Fade(.76f,.995f,value)*(1-Fade(.10f,.42f,sat));
                result=Color.Lerp(result,Tone(0xE8BB76),stars*.78f);
                result.a=c.a; return (Color32)result;
            }
            // Keep the authored cloud, moon and star colours. Bring only scarlet/pink or
            // highly violet regions into the dusk palette. Keep blue and aqua distinct.
            float dusk=Mathf.Max(1-Fade(.08f,.16f,hue),Fade(.73f,.89f,hue));
            float skyHue=Mathf.Lerp(hue,.665f,Fade(.66f,.75f,hue));
            // Roll the saturated green horizon towards petrol so the emerald gate remains distinct.
            float green=Fade(.22f,.36f,hue)*(1-Fade(.49f,.56f,hue));
            skyHue=Mathf.Lerp(skyHue,.522f,green*.83f);
            Color sky=Color.HSVToRGB(skyHue,sat*(1-.19f*Fade(.59f,.89f,sat)),value);
            float horizonWeight=field==Field.GallowsHeath ? .96f : field==Field.VesperAbbey ? .07f : .67f;
            Color twilight=Color.HSVToRGB(.658f,sat*.70f,value*.88f);
            Color afterglow=Color.HSVToRGB(.102f,sat*.79f,value*.95f);
            Color duskColour=Color.Lerp(twilight,afterglow,horizonWeight*(1-Fade(.52f,.66f,latitude)));
            c=Color.Lerp(sky,duskColour,dusk*Fade(.03f,.18f,sat));
            c.a=pixel.a/255f; return (Color32)c;
        }

        static void Surfaces(Site s)
        {
            var sky=Original(RenderSettings.skybox);
            if (sky)
            {
                string skyRecipe=s.Cemetery || s.Terrace || s.field==Field.Blackfen ? "WightNight" : s.field.ToString();
                RenderSettings.skybox=Variant(s,sky,"Sky"+skyRecipe,m=>
                {
                    var tex=sky.GetTexture("_MainTex") as Texture2D;
                    if (!tex) throw new InvalidOperationException("Missing panorama "+sky.name);
                    string textureId=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(tex));
                    string skyVersion=s.field==Field.Cinderwick ? "ember-haze-v5/" : "local-dusk-v3/";
                    var painted=PaintTexture("R35_Sky_"+skyRecipe+"_"+textureId,tex,skyVersion+skyRecipe,
                        (w,h)=>(x,y,pixel)=>NightSky(s.field,pixel,(y+.5f)/h));
                    m.SetTexture("_MainTex",painted); m.SetColor("_Tint",new Color(.5f,.5f,.5f,.5f));
                    m.SetFloat("_Exposure",s.field==Field.Cinderwick ? 1.06f : .99f);
                });
            }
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
                var slots=r.sharedMaterials; bool changed=false;
                for (int i=0;i<slots.Length;i++)
                {
                    var src=Original(slots[i]); if (!src) continue;
                    var dest=Surface(s,r,src);
                    if (src.name==s.GroundKey) grounds++;
                    if (dest!=slots[i]) { slots[i]=dest; changed=true; }
                }
                if (changed) { r.sharedMaterials=slots; Changed(r); }
            }
            if (grounds==0) throw new InvalidOperationException("Cannot locate ground material "+s.GroundKey);
        }

        static Material Surface(Site s,Renderer r,Material src)
        {
            string n=src.name;
            // SpiritPool_Ember is grave water. Its independent water treatment follows below.
            if (IsFireMaterial(n) && n!="SpiritPool_Ember") return FireMeshBinding(src);
            if (n==s.GroundKey) return GroundMaterial(s,src);
            bool forge=s.field==Field.Cinderwick;
            if(s.field==Field.ColdHarrow && r is MeshRenderer && Has(n,"PolygonDarkFantasy") &&
               (Family(r.transform,"SM_Prop_Statue_") || Family(r.transform,"SM_Bld_Pillar_03")))
                return HarrowStatue(s,src);
            if(n=="Blackfen_Water")
                return Variant(s,src,"ReedWater",m=>
                {
                    Colours(m,H("093C37"),"_BaseColor","_Color"); Number(m,"_Smoothness",.48f);
                });
            if (n=="Soul_Water_05" || n=="SpiritPool_Ember")
                return Variant(s,src,"Pool"+s.field,m=>
                {
                    Color dark=H(forge ? "553416" : s.Cemetery ? "172F3E" : "153E38");
                    Color glint=H(forge ? "B8752C" : s.Cemetery ? "426C86" : "398D70");
                    Colours(m,dark,"_Water_Near_Color","_Color_Tint","_Color","_BaseColor");
                    Colours(m,glint*.76f,"_Water_Far_Color","_Shore_Wave_Color","_Emission_Color_Tint","_Triplanar_Emission_Color_Tint");
                    Number(m,"_Triplanar_Emission_Intensity",.28f);
                });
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
            if (Has(n,"Window_Glass") || ((Family(r.transform,"Crystal") || Family(r.transform,"Banner") || Family(r.transform,"SM_Prop_Flag_") || Family(r.transform,"Throne") ||
                 Family(r.transform,"Shrine")) && (Has(n,"PolygonDark") || Has(n,"Basic_Wind"))))
                return Variant(s,src,"CourtLivery",m=>CourtLivery(m));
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
            if(r is MeshRenderer && (Has(n,"PolygonDark") || Has(n,"PolygonGeneric")) && IsMasonry(r.transform))
                return QuarryStone(s,src);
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

        static bool IsMasonry(Transform t)
        {
            for(;t;t=t.parent)
            {
                string n=t.name;
                if(Has(n,"SM_Env_Path_Tiles") || Has(n,"SM_Env_Rock") || Has(n,"SM_Env_Basalt") ||
                   Has(n,"SM_Env_Rubble_Brick") || Has(n,"SM_Env_Rubble_Pile") || Has(n,"SM_Bld_Wall_") ||
                   Has(n,"SM_Bld_Pillar_") || Has(n,"SM_Bld_Ruin_") || Has(n,"SM_Env_Ruin_") ||
                   Has(n,"SM_Prop_Tomb_") || Has(n,"SM_Bld_Railing_")) return true;
            }
            return false;
        }

        // Loose cobbles, headstones and wall faces use the pack's own UV islands. Recolour
        // only the low-chroma swatches on those meshes, preserving coloured trim, alpha,
        // normal maps and the authored shader. One atlas per quarry and source texture.
        static Material QuarryStone(Site s,Material src)
        {
            if(!src) return null;
            if(IsFireMaterial(src.name) || !AssetDatabase.IsMainAsset(src)) return src;
            string slot=src.HasProperty("_Albedo_Map") ? "_Albedo_Map" : "_BaseMap";
            if(!src.HasProperty(slot) || !(src.GetTexture(slot) is Texture2D tex) ||
               !AssetDatabase.GetAssetPath(tex).EndsWith(".png",StringComparison.OrdinalIgnoreCase)) return src;
            string tint=s.Cemetery ? "497975" : s.field==Field.GallowsHeath ? "856D47" :
                s.field==Field.VesperAbbey ? "856B50" : s.field==Field.Blackfen ? "436E76" :
                s.field==Field.Cinderwick ? "795735" : s.field==Field.Rimewatch ? "486988" :
                s.field==Field.PaleKeep ? "665D87" : "4A715E";
            return Variant(s,src,"Masonry"+tint,m=>
            {
                string id=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(tex));
                var pigment=H(tint);
                pigment*=1/Luma(pigment);
                var atlas=PaintTexture("R35_Masonry_"+tint+"_"+id,tex,"mineral-v5/"+tint,(w,h)=>(x,y,pixel)=>
                {
                    Color c=pixel;
                    float peak=Mathf.Max(c.r,Mathf.Max(c.g,c.b));
                    if(peak<.04f) return pixel;
                    float saturation=1-Mathf.Min(c.r,Mathf.Min(c.g,c.b))/peak;
                    if(saturation>=.38f) return pixel;
                    Color stained=Color.Lerp(c,pigment*Luma(c),.93f*(1-Fade(.12f,.38f,saturation)));
                    stained.a=c.a; return (Color32)stained;
                });
                TextureSlots(m,atlas,slot);
            });
        }

        static Material HarrowStatue(Site s,Material src)
        {
            return src && !IsFireMaterial(src.name) && src.HasProperty("_Albedo_Map") && src.GetTexture("_Albedo_Map") is Texture2D
                ? Variant(s,src,"HarrowStatue",WeatheredStone) : src;
        }

        static void WeatheredStone(Material m)
        {
            // The POLYGON shader samples _Albedo_Map directly. Preserve the carving's original
            // swatches and UVs while bringing pale limestone down into a blue-green stone range.
            var src=m.GetTexture("_Albedo_Map") as Texture2D;
            string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(src));
            var atlas=PaintTexture("R35_HarrowStatue_"+guid,src,"carved-slate-v5",(w,h)=>(x,y,pixel)=>
            {
                Color old=pixel;
                float relief=Luma(old);
                Color body=Color.Lerp(Tone(0x0F2939),Tone(0x569496),relief);
                // The source swatches isolate weather stains from clean chisel faces.
                float stain=Fade(.025f,.21f,old.r-old.b);
                Color lichen=Color.Lerp(Tone(0x1C3729),Tone(0x668649),relief);
                body=Color.Lerp(body,lichen,stain*.78f);
                body.a=old.a; return (Color32)body;
            });
            TextureSlots(m,atlas,"_Albedo_Map","_BaseMap","_MainTex");
        }

        static void CourtLivery(Material m)
        {
            foreach (string slot in new[]{"_Albedo_Map","_Main_Texture","_MainTex","_BaseMap","_Emission_Map","_EmissionMap"})
            {
                if (!m.HasProperty(slot) || !(m.GetTexture(slot) is Texture2D tex)) continue;
                string src=AssetDatabase.GetAssetPath(tex);
                if (src.StartsWith(Folder,StringComparison.Ordinal) || !src.EndsWith(".png",StringComparison.OrdinalIgnoreCase)) continue;
                string id=AssetDatabase.AssetPathToGUID(src);
                var t=PaintTexture("R35_Livery_"+id,tex,"court-livery",(w,h)=>(x,y,p)=>
                {
                    Color c=p; Color.RGBToHSV(c,out float hue,out float sat,out float v);
                    if (sat<.15f || hue>.065f && hue<.68f) return p;
                    c=Color.HSVToRGB(.55f,Mathf.Lerp(.26f,.62f,sat),Mathf.Min(.78f,v*.85f+.045f)); c.a=p.a/255f; return (Color32)c;
                });
                m.SetTexture(slot,t);
            }
            Colours(m,H("9DBCB6")*.65f,"_Emission_Color","_EmissionColor","_Emission_Colour");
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
            if (mote)
            {
                var slots=r.sharedMaterials;
                for (int i=0;i<slots.Length;i++)
                {
                    var src=Original(slots[i]);
                    if (src && src.name=="Fireflies_01") slots[i]=Variant(s,src,"Motes",m=>
                    {
                        Colours(m,H("88ABA2"),"_Color","_BaseColor");
                        Colours(m,H("88ABA2")*.42f,"_EmissionColor","_Emission_Color");
                    });
                }
                r.sharedMaterials=slots;
            }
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

