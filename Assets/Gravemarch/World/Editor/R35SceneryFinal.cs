using System;
using System.Linq;
using UnityEngine;

namespace Gravemarch.WorldEditor
{
    public static partial class R35Scenery
    {
        static readonly Field[] FinalFields={Field.ColdHarrow,Field.PaleKeep,Field.KeepTerrace};

        // Each walkable pool is a visual cue for a separate grave-burst marker.
        internal static MeshRenderer NorthwestGravePool(GameObject field)
        {
            var dressing=field.transform.Find("Dressing");
            var pool=dressing.GetComponentsInChildren<MeshRenderer>(true).Single(r=>
                r.name=="SM_Env_Spirit_Pool_01" &&
                (r.transform.position-new Vector3(-17,-.02f,13)).sqrMagnitude<.0025f);
            if(pool.transform.parent!=dressing || pool.GetComponentsInChildren<Component>(true)
                .Any(c=>!(c is Transform || c is MeshFilter || c is MeshRenderer)) ||
                !pool.sharedMaterial || Original(pool.sharedMaterial).name!="Soul_Water_05")
                throw new InvalidOperationException("Unexpected components or material on the NW grave decoration.");
            return pool;
        }

        static void SetGravePoolVisible(GameObject field,bool visible)
        {
            var pool=NorthwestGravePool(field);
            if(pool.enabled==visible) return;
            pool.enabled=visible;
            Changed(pool);
        }

        internal static MeshRenderer[] ColdGraveCues(GameObject field)
        {
            var markers=field.GetComponent<BattleMarkers>().graveSpawns;
            var dressing=field.transform.Find("Dressing");
            var pools=dressing.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r=>r.transform.parent==dressing && r.name=="SM_Env_Spirit_Pool_01").ToArray();
            if(markers.Length!=6 || pools.Length!=6)
                throw new InvalidOperationException("Expected six grave-burst markers and six dressing pools.");
            var ordered=markers.Select(marker=>pools.Single(r=>
                (r.transform.position-(marker.position+Vector3.down*.02f)).sqrMagnitude<.0025f)).ToArray();
            if(ordered.Distinct().Count()!=6 || ordered.Any(r=>r.sharedMaterials.Length!=1 ||
                !r.sharedMaterial || Original(r.sharedMaterial).name!="Soul_Water_05"))
                throw new InvalidOperationException("Unexpected Cold Harrow grave cue bindings.");
            return ordered;
        }

        // The two outboard swamp pools keep the exact pass 5 material, including its original shader.
        internal static Material ColdPoolReference(GameObject field)
        {
            return field.transform.Find("Swamp").GetComponentsInChildren<MeshRenderer>(true)
                .Where(r=>r.name=="SM_Env_Spirit_Pool_01").Select(r=>r.sharedMaterial).Distinct().Single();
        }

        static void ApplyGraveCues(Site s,bool final,bool matchGraves)
        {
            var pools=ColdGraveCues(s.original);
            var reference=ColdPoolReference(s.original);
            var source=Original(reference);
            if(!source || source.name!="Soul_Water_05" || pools.Any(r=>Original(r.sharedMaterial)!=source))
                throw new InvalidOperationException("Grave cues and reference must use the same owned water source.");
            var material=reference;
            if(matchGraves)
            {
                material=Variant(s,source,"GraveCuesColdHarrow",m=>
                {
                    // This PolygonShader graph samples a greyscale water texture and multiplies
                    // it by _Emission_Color_Tint. The saved _Water_* colours belong to another graph.
                    m.SetColor("_Color_Tint",reference.GetColor("_Color_Tint"));
                    m.SetFloat("_Enable_Emission_Texture",1f);
                    m.SetColor("_Emission_Color_Tint",H("005E51"));
                    m.SetFloat("_Enable_Triplanar_Emission",0f);
                    m.SetFloat("_Metallic",0f);
                    m.SetFloat("_Smoothness",.24f);
                });
            }
            var northwest=NorthwestGravePool(s.original);
            foreach(var r in pools)
            {
                bool visible=matchGraves || !final || r!=northwest;
                if(r.sharedMaterial==material && r.enabled==visible) continue;
                r.sharedMaterial=material;
                r.enabled=visible;
                Changed(r);
            }
        }

        static void RefineFinalField(Site s,bool final,bool matchGraves)
        {
            PracticalFootprints footprints=null;
            if(s.field==Field.ColdHarrow) ApplyGraveCues(s,final,matchGraves);
            else
            {
                if(s.field==Field.PaleKeep)
                {
                    RenderSettings.ambientSkyColor=H(final ? "3E5382" : "454C89");
                    RenderSettings.ambientEquatorColor=H(final ? "304A63" : "344863");
                    RenderSettings.ambientGroundColor=H(final ? "262F49" : "2C274B");
                    RenderSettings.fogColor=H(final ? "36496C" : "3A4673");
                    var rig=s.original.transform.Find("Lighting");
                    foreach(var light in rig.GetComponentsInChildren<Light>(true).Where(l=>l.type==LightType.Directional))
                    {
                        bool fill=light.name=="EmberFill" || light.name=="NightFill";
                        string colour=final ? (light==RenderSettings.sun ? "B1C9E3" : fill ? "EFC68D" : "88AED8") :
                                              (light==RenderSettings.sun ? "ADB8DC" : fill ? "F1BD7A" : "83BBD7");
                        light.color=H(colour);
                        Changed(light);
                    }
                }
                var lamps=s.original.transform.Find("Lights").GetComponentsInChildren<Light>(true)
                    .Concat(s.dress.GetComponentsInChildren<Light>(true))
                    .Where(l=>l.isActiveAndEnabled && l.type==LightType.Point &&
                        (l.name=="Light_Bowl" || l.name=="Light_Throne" || l.name=="R35_Dress_Lamplight")).ToArray();
                if(lamps.Length==0) throw new InvalidOperationException("Terrace has no visible practicals.");
                foreach(var lamp in lamps)
                {
                    string colour=final ? (lamp.name=="Light_Throne" ? "FFD18B" : "FFCA80") :
                                          (lamp.name=="Light_Throne" ? "FFCE89" : lamp.name=="Light_Bowl" ? "FFCD88" : "FFCB84");
                    lamp.color=H(colour);
                    Changed(lamp);
                }
                if(final) footprints=new PracticalFootprints(lamps);
            }

            var ground=s.original.GetComponentsInChildren<MeshRenderer>(true)
                .Single(r=>(s.Terrace ? r.name=="Paving" : r.name=="GroundVisual") &&
                    r.sharedMaterials.Any(m=>m && Original(m).name==s.GroundKey));
            var slots=ground.sharedMaterials;
            for(int i=0;i<slots.Length;i++)
            {
                var source=Original(slots[i]);
                if(source && source.name==s.GroundKey) slots[i]=GroundMaterial(s,source,final,footprints);
            }
            ground.sharedMaterials=slots;
            Changed(ground);
        }

        // A small CPU grid of the existing bowls and lanterns. Only the generated
        // albedo uses it. It keeps the worn flagstones around a light warm-receptive
        // and leaves real-time falloff, actor lighting and cast shadows to URP.
        sealed class PracticalFootprints
        {
            const int Size=129;
            const float Scale=(Size-1)/50f;
            readonly float[] warmth=new float[Size*Size];
            public readonly string stamp;

            public PracticalFootprints(Light[] lamps)
            {
                stamp=string.Join("/",lamps.Select(l=>FormattableString.Invariant(
                    $"{l.transform.position.x:R},{l.transform.position.z:R},{l.range:R},{l.intensity:R}")).OrderBy(v=>v,StringComparer.Ordinal));
                foreach(var lamp in lamps)
                {
                    var p=lamp.transform.position;
                    float radius=Mathf.Min(lamp.range*.64f,Mathf.Sqrt(lamp.intensity)*1.80f);
                    for(int row=0;row<Size;row++)
                    for(int col=0;col<Size;col++)
                    {
                        float x=col/Scale-25-p.x,z=row/Scale-25-p.z;
                        float w=1-Fade(radius*.18f,radius,Mathf.Sqrt(x*x+z*z));
                        int i=row*Size+col;
                        warmth[i]=Mathf.Max(warmth[i],w);
                    }
                }
            }

            public float At(float x,float z)
            {
                float u=Mathf.Clamp((x+25)*Scale,0,Size-1.001f),v=Mathf.Clamp((z+25)*Scale,0,Size-1.001f);
                int i=(int)v*Size+(int)u;
                float t=u-(int)u;
                return Mathf.Lerp(Mathf.Lerp(warmth[i],warmth[i+1],t),Mathf.Lerp(warmth[i+Size],warmth[i+Size+1],t),v-(int)v);
            }
        }
    }
}
