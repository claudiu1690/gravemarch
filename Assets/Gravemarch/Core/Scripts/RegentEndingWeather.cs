using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravemarch.Core
{
    // The shelf and its shadow cross province boundaries in map space and remain anchored during MapPan.
    internal sealed class RegentEndingWeather : MonoBehaviour
    {
        readonly Material[] vapor=new Material[4];
        readonly List<(Light lamp,float power)> keepLamps=new();
        Transform glimmer;
        Light throat, standardLight, towerRim;
        Vector3 gate;
        internal Vector3 StrikeFoot { get; private set; }
        float north, standardPower, wind;
        bool dimmedStandard, composing;

        internal static RegentEndingWeather LeaveBand(ConquestMap map)
        {
            var w=map.GetComponent<RegentEndingWeather>();
            if (w) return w;
            w=map.gameObject.AddComponent<RegentEndingWeather>();
            var kit=Resources.Load<RegentEndingKit>("RegentEndingKit");
            if (kit && kit.shelf && map.Stronghold) w.Build(kit,map.Stronghold);
            return w;
        }

        void Build(RegentEndingKit kit,ProvinceAnchor keep)
        {
            var socket=GameObject.Find("Light_KeepThroat");
            gate=socket ? socket.transform.position : keep.MapPosition+Vector3.up;
            StrikeFoot=keep.MapPosition+new Vector3(-3.4f,.12f,-4.9f);
            north=keep.MapPosition.z+5;
            if (keep.territory!=null && keep.territory.Length>0 && keep.territory[0])
                north=keep.territory[0].bounds.max.z;
            for (int i=0;i<vapor.Length;i++)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name=i==0 ? "Shadow ahead of storm" : "Northern cloud "+i;
                var collider=go.GetComponent<Collider>();
                collider.enabled=false; Destroy(collider);
                go.transform.SetParent(transform,true);
                // The ink is at about y=.32. Keep models depth-test in front of the low clouds.
                float height=keep.MapPosition.y+(i==0 ? .12f : 2.45f-(i-1)*.78f);
                go.transform.SetPositionAndRotation(new Vector3(gate.x,height,north+13f),Quaternion.Euler(90,0,0));
                go.transform.localScale=new Vector3(154,90,1);
                var mr=go.GetComponent<MeshRenderer>();
                // Territory tints use queue 3000. Film the weather over the ink, with its shadow underneath.
                vapor[i]=new Material(kit.shelf) { renderQueue=3060+i };
                vapor[i].SetFloat("_Layer",i-1);
                mr.sharedMaterial=vapor[i]; mr.shadowCastingMode=ShadowCastingMode.Off; mr.receiveShadows=false;
            }
            standardLight=keep.glow;
            foreach (string name in new[]{"Light_KeepThroat","Light_KeepFace","Light_KeepCrown","Light_Domain_pale_keep"})
            {
                var found=GameObject.Find(name);
                if (found && found.TryGetComponent(out Light lamp)) keepLamps.Add((lamp,lamp.intensity));
            }
            var slit=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            slit.name="Court light inside the gate";
            var solid=slit.GetComponent<Collider>(); solid.enabled=false; Destroy(solid);
            glimmer=slit.transform;
            glimmer.SetParent(transform,true);
            glimmer.position=gate+new Vector3(0,.56f,-.94f);
            var pane=slit.GetComponent<Renderer>();
            pane.sharedMaterial=kit.cloud;
            var tint=new MaterialPropertyBlock();
            // Round 35 Core A: the gate window was Court green (the Court's own territory colour), so the Keep read green -> ours -> green.
            // It now burns in our ember so the Keep turns ours once and stays.
            tint.SetColor("_BaseColor",new Color(.86f,.47f,.17f));
            tint.SetColor("_EmissionColor",new Color(1.15f,.46f,.08f));
            pane.SetPropertyBlock(tint);
            var bounce=new GameObject("Court light on gate masonry");
            bounce.transform.SetParent(transform,false);
            bounce.transform.position=glimmer.position+new Vector3(0,.25f,-1.18f);
            throat=bounce.AddComponent<Light>();
            throat.renderMode=LightRenderMode.ForcePixel;
            throat.color=new Color(1f,.56f,.2f); throat.range=7f;
            var rim=new GameObject("Storm light on western battlements");
            rim.transform.SetParent(transform,false);
            rim.transform.position=gate+new Vector3(-2.8f,5.1f,1.35f);
            towerRim=rim.AddComponent<Light>();
            towerRim.color=new Color(.29f,.58f,.93f); towerRim.range=6.4f;
            towerRim.shadows=LightShadows.None;
            Settle();
        }

        internal void UseCourtWindow()
        {
            if (!glimmer) return;
            var pane=glimmer.GetComponent<Renderer>();
            var tint=new MaterialPropertyBlock();
            tint.SetColor("_BaseColor",new Color(.30f,.94f,.47f));
            tint.SetColor("_EmissionColor",new Color(.22f,1.25f,.40f));
            pane.SetPropertyBlock(tint);
            throat.color=new Color(.43f,1f,.57f);
        }

        internal Vector3 Window => glimmer ? glimmer.position : gate;

        internal void Compose(float arrival,float protect,float glow,float window,float strike=0f)
        {
            composing=true;
            if (!vapor[0]) return;
            for (int i=0;i<vapor.Length;i++)
            {
                // A continuous backing covers the straight north edge even while the closer wisps part.
                float edge=i==0 ? Mathf.Lerp(north-2.4f,north-13.4f,arrival)
                         : i==1 ? north-1.9f
                         : i==2 ? Mathf.Lerp(north-.55f,north-8.8f,arrival)
                                : Mathf.Lerp(north+.40f,north-9.8f,arrival);
                vapor[i].SetFloat("_Edge",edge);
                vapor[i].SetVector("_Keep",new Vector4(gate.x,gate.z+.14f,north,i==0 ? .32f*protect : protect));
                vapor[i].SetFloat("_Glow",glow);
            }
            vapor[0].SetVector("_Land",new Vector4(StrikeFoot.x,StrikeFoot.z,strike,0));
            towerRim.enabled=arrival>.01f;
            towerRim.intensity=arrival*2.2f;
            glimmer.gameObject.SetActive(window>.002f);
            if (window>.002f) glimmer.localScale=new Vector3(.68f,.99f,.23f)*Mathf.Sqrt(window);
            throat.intensity=window*9f;
            foreach (var item in keepLamps) if (item.lamp)
                item.lamp.intensity=item.power*Mathf.Lerp(1f,.12f,protect)*(1-window*.65f);
            if (standardLight && window>0 && !dimmedStandard)
            { standardPower=standardLight.intensity; dimmedStandard=true; }
            if (dimmedStandard && standardLight)
            {
                standardLight.intensity=standardPower*(1-.80f*window);
                if (window<=0) dimmedStandard=false;
            }
        }

        internal void Settle()
        {
            Compose(0,0,0,0);
            composing=false;
        }

        void LateUpdate()
        {
            // Continue slowly over the northern edge after controls return.
            wind+=Mathf.Min(RegentEnding.Dt,.085f)*(composing ? 1f : .38f);
            foreach (var mat in vapor) if (mat) mat.SetFloat("_Wind",wind);
        }

        void OnDestroy() { foreach (var mat in vapor) if (mat) Destroy(mat); }
    }
}
