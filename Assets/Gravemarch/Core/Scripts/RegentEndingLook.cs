using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Gravemarch.Core
{
    internal sealed class RegentEndingLook
    {
        readonly List<Behaviour> muted = new();
        readonly Dictionary<Material,Material> skins=new();
        readonly List<Renderer> sheddingBody=new();
        readonly GameObject overlay;
        readonly Canvas ownCanvas;
        readonly Material veil;
        readonly CanvasGroup banner;
        readonly GameObject gameplayUI;
        readonly RegentEndingKit kit;
        readonly Camera cam;
        readonly ParticleSystem drops;
        readonly Transform parent;
        ParticleSystem dust;
        Vector3[] dustSites;
        int grains;
        readonly ParticleSystem.Particle[] plume = new ParticleSystem.Particle[620];
        readonly TextMeshProUGUI title;
        readonly Texture2D bandTexture;
        readonly Light strikeLight;
        Material wet;
        int driftFrame=-1;
        float driftClock, flightClock, flightLens;
        readonly List<ParticleSystem> embers = new();
        readonly List<(Transform prop, Quaternion rest, float sway)> windProps = new();
        readonly List<(Light light, Color color)> yardLamps = new();
        Light sun;
        Color sunColor, fogColor, ambientSky, ambientEquator, ambientGround;
        float sunPower, ambient, skyExposure, lastYardShade;
        Material skyOriginal, skyCopy;
        bool fog, rainInYard, gradientAmbient, onMap, rainFlight;
        readonly List<Light> dais = new();
        readonly List<float> daisPower = new();
        readonly List<GameObject> runes = new();

        internal RegentEndingLook(Transform root, Camera camera, RegentEndingKit settings)
        {
            parent = root; cam = camera; kit = settings;
            var ui = GMUIRoot.Instance;
            overlay = new GameObject("Ending frame", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            overlay.transform.SetParent(root, false);
            ownCanvas = overlay.GetComponent<Canvas>();
            ownCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            ownCanvas.sortingOrder = 32000;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080);
            scaler.matchWidthOrHeight = 1f;
            var cover = Graphic<RawImage>("Passing cloud", overlay.transform);
            Fill(cover.rectTransform);
            veil = new Material(kit.veil);
            cover.material = veil;
            var frame = Graphic<RawImage>("Keep banner", overlay.transform);
            var rt = frame.rectTransform;
            rt.anchorMin=rt.anchorMax=new Vector2(.5f,.885f);   // round 36 (Core A): was .916; the lead saw the title touch the top edge, now a clear margin above it, still over the roof line
            rt.sizeDelta=new Vector2(1020,92);
            bandTexture=new Texture2D(96,1,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
            for (int x=0;x<bandTexture.width;x++)
            {
                float u=x/(bandTexture.width-1f);
                bandTexture.SetPixel(x,0,new Color(1,1,1,Mathf.SmoothStep(0,1,Mathf.Min(u,1-u)*5.1f)));
            }
            bandTexture.Apply(false,true);
            frame.texture=bandTexture;
            frame.color=new Color(.027f,.048f,.091f,.87f);
            banner=frame.gameObject.AddComponent<CanvasGroup>();
            banner.alpha=0; banner.blocksRaycasts=false;
            foreach (float y in new[]{.07f,.93f})
            {
                var rule=Graphic<RawImage>("Banner rule",frame.transform);
                rule.texture=bandTexture; rule.color=new Color(.64f,.74f,.68f,.60f);
                rule.rectTransform.anchorMin=rule.rectTransform.anchorMax=new Vector2(.5f,y);
                rule.rectTransform.sizeDelta=new Vector2(910,1.7f);
            }
            var style=ui ? ui.banner : null;
            title=Graphic<TextMeshProUGUI>("Title",frame.transform);
            Fill(title.rectTransform);
            if (style && style.title) { title.font=style.title.font; title.fontSharedMaterial=style.title.fontSharedMaterial; }
            title.fontSize=65f; title.alignment=TextAlignmentOptions.Center;
            title.color = GMUIStyle.Parchment;
            title.text = "The Pale Keep has fallen";

            // Leave the current HUD drawn while the dying Regent settles. Suppress pause and clicks from impact.
            if (ui && ui.gameObject.activeSelf)
            {
                gameplayUI=ui.gameObject;
                if (ui.damageNumbers) ui.damageNumbers.Clear();
                Mute(ui);
            }
            var daisRune=GameObject.Find("DaisRune");
            if (daisRune) daisRune.SetActive(false);
            foreach (var e in Object.FindObjectsByType<EventSystem>()) Mute(e);
            drops = Particles("Rain at the lens", cam.transform, true);
            var main = drops.main;
            main.maxParticles = 950;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f,0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.011f,0.027f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f,0.66f,0.84f,0.31f),new Color(0.68f,0.88f,1f,0.59f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var shape = drops.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(19f,10f,7.8f);
            drops.transform.localPosition = new Vector3(0f,1.7f,8.3f);
            var velocity = drops.velocityOverLifetime; velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            // Constant screen width at either camera height, with parallax from a deep volume.
            velocity.x = -3.1f; velocity.y = -9.5f; velocity.z = -2.4f;
            var renderer = drops.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.043f; renderer.lengthScale = 1.4f;
            drops.Play();
            var source=new GameObject("Lightning on stone");
            source.transform.SetParent(root,false);
            strikeLight=source.AddComponent<Light>();
            strikeLight.type=LightType.Point;
            strikeLight.renderMode=LightRenderMode.ForcePixel;
            strikeLight.color=new Color(.54f,.76f,1f);
            strikeLight.range=18f; strikeLight.intensity=0; strikeLight.enabled=false;
            RememberLight();
        }

        static T Graphic<T>(string name, Transform root) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(root, false);
            var graphic = go.AddComponent<T>(); graphic.raycastTarget = false; return graphic;
        }
        static void Fill(RectTransform r)
        { r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.offsetMin=r.offsetMax=Vector2.zero; }

        void Mute(Behaviour b)
        {
            if (!b || !b.enabled) return;
            muted.Add(b);
            b.enabled = false;
        }
        internal void TakeOver()
        {
            if (gameplayUI) gameplayUI.SetActive(false);
            Mute(Object.FindAnyObjectByType<FallbackUI>());
#if GM_DEBUG
            Mute(DebugPanel.I);
#endif
            MuteSceneUI();
        }

        // Preview the real map UI while the game flow and input still belong to the ending.
        internal GMMapScreen RevealMapMenus()
        {
            var ui=GMUIRoot.Instance;
            if (!gameplayUI || !ui || !ui.map) return null;
            ui.Apply(FlowState.ConquestMap);
            gameplayUI.SetActive(true);
            foreach (var b in muted)
                if (b is Canvas canvas && canvas && canvas.transform.IsChildOf(gameplayUI.transform)) canvas.enabled=true;
            return ui.map;
        }

        internal void MuteSceneUI()
        {
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include)) if (c != ownCanvas) Mute(c);
            foreach (var e in Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include)) Mute(e);
        }

        internal void RememberLight()
        {
            // Scene activation switches RenderSettings. Release the departing rain sky after it is unbound.
            if (skyCopy) { Object.Destroy(skyCopy); skyCopy=null; }
            sun = RenderSettings.sun;
            if (!sun) foreach (var light in Object.FindObjectsByType<Light>())
                if (light.type == LightType.Directional && light.enabled) { sun = light; break; }
            if (sun) { sunColor = sun.color; sunPower = sun.intensity; }
            ambient = RenderSettings.ambientIntensity;
            gradientAmbient=RenderSettings.ambientMode==AmbientMode.Trilight;
            ambientSky=RenderSettings.ambientSkyColor;
            ambientEquator=RenderSettings.ambientEquatorColor;
            ambientGround=RenderSettings.ambientGroundColor;
            fog = RenderSettings.fog; fogColor = RenderSettings.fogColor;
            skyOriginal = RenderSettings.skybox;
            if (skyOriginal && skyOriginal.HasProperty("_Exposure"))
            {
                skyCopy = new Material(skyOriginal); skyExposure = skyCopy.GetFloat("_Exposure");
                RenderSettings.skybox = skyCopy;
            }
        }

        // Both the project and its lights are linear. Attenuating emitted colour leaves FireFlicker's
        // intensity animation intact and also works for the constant lamps in the new courtyard dressing.
        static Color UnderRain(Color authored,float amount)
        {
            if (amount<=0) return authored;
            Color radiance=authored.linear;
            radiance.r*=1f-.54f*amount;
            radiance.g*=1f-.46f*amount;
            radiance.b*=1f-.40f*amount;
            return radiance.gamma;
        }

        internal void Light(float storm, float flash = 0f)
        {
            if (sun)
            {
                Color overcast=rainInYard ? new Color(.56f,.80f,.83f) : new Color(.35f,.67f,.81f);
                sun.color = Color.Lerp(Color.Lerp(sunColor,overcast,storm*.72f),new Color(.68f,.84f,1f),flash);
                sun.intensity = sunPower * (1f-(rainInYard ? .46f : .42f)*storm) + flash*1.95f;
            }
            if (rainInYard && storm!=lastYardShade)
            {
                if (gradientAmbient)
                {
                    RenderSettings.ambientSkyColor=UnderRain(ambientSky,storm);
                    RenderSettings.ambientEquatorColor=UnderRain(ambientEquator,storm);
                    RenderSettings.ambientGroundColor=UnderRain(ambientGround,storm);
                }
                else RenderSettings.ambientIntensity=ambient*(1f-.46f*storm);
                foreach (var lamp in yardLamps) if (lamp.light) lamp.light.color=UnderRain(lamp.color,storm);
                lastYardShade=storm;
            }
            else if (!rainInYard) RenderSettings.ambientIntensity=ambient*(1f-.25f*storm);
            if (fog) RenderSettings.fogColor = Color.Lerp(fogColor,new Color(0.037f,0.13f,0.20f),storm*0.8f);
            if (skyCopy) skyCopy.SetFloat("_Exposure",skyExposure*(1-0.5f*storm));
            strikeLight.enabled=flash>.001f;
            strikeLight.intensity=flash*(onMap ? 13f : 29f);
            veil.SetFloat("_Flash",flash);
        }

        internal void RestoreLight()
        {
            Light(0f);
            if (skyCopy) { RenderSettings.skybox = skyOriginal; Object.Destroy(skyCopy); skyCopy=null; }
        }
        internal void LeaveBattle()
        {
            if (!rainInYard) RestoreLight();
            rainInYard=false;
            yardLamps.Clear();
            strikeLight.enabled=false;
        }
        internal void Frame(float cover, float opacity = 0f, float titleIn = 0f)
        {
            veil.SetFloat("_Cover",cover);
            if (driftFrame!=Time.frameCount)
            {
                // A slow activation should hold the same part of the cloud on both sides of the hitch.
                float step=Mathf.Min(RegentEnding.Dt,.085f);
                driftClock+=step;
                if (cover>0f) flightClock+=step;
                float lens=Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
                flightLens=flightLens>0f ? Mathf.MoveTowards(flightLens,lens,.16f*step) : lens;
                driftFrame=Time.frameCount;
            }
            veil.SetFloat("_Drift",driftClock);
            // Ray slope through the actual vertical camera lens; the passage keeps one clock across scene activation.
            veil.SetVector("_FlightView",new Vector4(flightClock,flightLens,0,0));
            if (rainFlight && cover>0f)
                veil.SetFloat("_Inside",RegentEnding.Burst(Mathf.Repeat(flightClock,2.83f)-.85f));
            banner.alpha=opacity;
            if (opacity>0)
            {
                title.characterSpacing=Mathf.Lerp(4.8f,1.3f,titleIn);
                title.rectTransform.localScale=Vector3.one*Mathf.Lerp(.955f,1f,titleIn);
            }
        }
        internal void CloudLight(float glow,float approach=0f)
        {
            veil.SetFloat("_Inside",glow);
            veil.SetFloat("_Approach",approach);
        }

        internal void MapFrame(RegentEndingWeather front,float strength)
        {
            onMap=true;
            Vector3 window=front.Window;
            var p=cam.WorldToViewportPoint(window);
            veil.SetFloat("_Map",1f);
            float radius=cam.WorldToViewportPoint(window+cam.transform.up*.94f).y-p.y;
            veil.SetVector("_Court",new Vector4(p.x,p.y,strength,radius));
            Vector3 foot=front.StrikeFoot;
            var tip=cam.WorldToViewportPoint(foot);
            var head=cam.WorldToViewportPoint(foot+new Vector3(-6.4f,5.5f,9.1f));
            veil.SetVector("_Bolt",new Vector4(tip.x,tip.y,head.x,head.y));
            strikeLight.transform.position=foot+Vector3.up*1.9f;
            strikeLight.range=8.5f;
        }

        internal float Cover => veil.GetFloat("_Cover");
        internal void Rain(float intensity)
        { var e=drops.emission; e.rateOverTime=intensity*760f; }

        ParticleSystem Particles(string name, Transform root, bool loop)
        {
            var go = new GameObject(name); go.transform.SetParent(root, false);
            var ps=go.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main; main.playOnAwake=false; main.loop=loop; main.useUnscaledTime=true; main.startSpeed=0f;
            var e=ps.emission; e.rateOverTime=0f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=kit.streak;
            return ps;
        }

        internal void DressBattle(bool rain,Vector3 focus)
        {
            rainFlight=rainInYard=rain;
            veil.SetFloat("_Flight",rain ? 1f : 0f);
            var field=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            strikeLight.transform.position=focus+new Vector3(-4.3f,6.2f,-2f);
            foreach (var t in Object.FindObjectsByType<Transform>())
            {
                // Scene-local marsh fog uses an additive circle which blooms on the left as the camera rises.
                // The lens vapor replaces both emitters during this shot.
                if (t.name=="FX_Fog_01")
                    foreach (var fogRenderer in t.GetComponentsInChildren<ParticleSystemRenderer>())
                        fogRenderer.forceRenderingOff=true;
                if (rain && (t.name.EndsWith("_Flag",System.StringComparison.Ordinal) || t.name=="Flame_Bowl" || t.name=="GraveFlame"))
                    windProps.Add((t,t.localRotation,t.name.EndsWith("_Flag",System.StringComparison.Ordinal) ? 6f : 14f));
                if (rain && t.name.StartsWith("FX_Fire_",System.StringComparison.Ordinal) &&
                    t.TryGetComponent(out ParticleSystem flame) && !flame.forceOverLifetime.enabled)
                    embers.Add(flame);
                if (rain && t.name=="B_Dais" && t.TryGetComponent(out BoxCollider daisBlock))
                    WetStone(daisBlock);
                if (rain && t.gameObject.scene==field &&
                    t.TryGetComponent(out Light lamp) && lamp!=sun && lamp.enabled &&
                    (lamp.type==LightType.Directional || t.name=="R35_Dress_Lamplight" ||
                     t.name.StartsWith("Light_",System.StringComparison.Ordinal)))
                    yardLamps.Add((lamp,lamp.color));
            }
        }

        internal void PrepareDust()
        {
            foreach (var t in Object.FindObjectsByType<Transform>())
            {
                if (t.name=="ThroneFlame") runes.Add(t.gameObject);
                if (t.name=="Light_Throne" && t.TryGetComponent(out Light lamp))
                { dais.Add(lamp); daisPower.Add(lamp.intensity); }
            }
            dust=Particles("Northbound bone dust",parent,false);
            var main=dust.main; main.simulationSpace=ParticleSystemSimulationSpace.World; main.maxParticles=620;
            var size=dust.sizeOverLifetime; size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.EaseInOut(0,1,1,0.04f));
            var force=dust.forceOverLifetime; force.enabled=true; force.space=ParticleSystemSimulationSpace.World;
            force.y=.72f; force.z=4.7f;
            var noise=dust.noise; noise.enabled=true; noise.strength=0.085f; noise.frequency=0.65f;
            dust.Play();
        }

        void WetStone(BoxCollider block)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name="Rain on the dais stone";
            var collider=go.GetComponent<Collider>(); collider.enabled=false; Object.Destroy(collider);
            var b=block.bounds;
            go.transform.position=new Vector3(b.center.x,b.max.y+.025f,b.center.z);
            go.transform.rotation=Quaternion.Euler(90f,0,0);
            go.transform.localScale=new Vector3(b.size.x,b.size.z,1f);
            var mr=go.GetComponent<MeshRenderer>();
            wet=new Material(kit.wetStone);
            mr.sharedMaterial=wet; mr.shadowCastingMode=ShadowCastingMode.Off; mr.receiveShadows=false;
        }

        internal void Courtyard(float water,float gust,float flash,float t)
        {
            if (wet) { wet.SetFloat("_Rain",water); wet.SetFloat("_Flash",flash); }
            foreach (var ps in embers)
            {
                if (!ps) continue;
                var force=ps.forceOverLifetime;
                force.enabled=true;
                force.space=ParticleSystemSimulationSpace.World;
                force.x=-gust*(2.3f+.75f*Mathf.Sin(t*2.7f+ps.transform.position.z*.18f));
            }
            foreach (var item in windProps)
            {
                if (!item.prop) continue;
                float wave=.58f+.30f*Mathf.Sin(t*3f+item.prop.position.x*.23f)+.12f*Mathf.Sin(t*7.9f);
                item.prop.localRotation=item.rest*Quaternion.Euler(gust*wave*item.sway*.4f,0,gust*wave*item.sway);
            }
        }

        void GatherBody(Enemy regent)
        {
            foreach (var part in regent.GetComponentsInChildren<Renderer>(true))
            {
                if (!(part is SkinnedMeshRenderer || part is MeshRenderer)) continue;
                sheddingBody.Add(part);
                var materials=part.sharedMaterials;
                for (int i=0;i<materials.Length;i++)
                {
                    var original=materials[i];
                    if (!original) continue;
                    if (!skins.TryGetValue(original,out var skin))
                    {
                        skin=new Material(kit.dustSkin);
                        if (original.mainTexture) skin.SetTexture("_BaseMap",original.mainTexture);
                        skin.SetColor("_BaseColor",original.HasProperty("_BaseColor") ? original.GetColor("_BaseColor") : Color.white);
                        skins.Add(original,skin);
                    }
                    materials[i]=skin;
                }
                part.sharedMaterials=materials;
            }
        }

        void SampleBody(Enemy regent)
        {
            var sites=new List<Vector3>();
            var baked=new Mesh();
            var random=new System.Random(719);
            foreach (var part in sheddingBody)
            {
                if (!part || !part.enabled || !part.gameObject.activeInHierarchy || part.forceRenderingOff) continue;
                Mesh mesh=null;
                if (part is SkinnedMeshRenderer skinned && skinned.sharedMesh)
                {
                    skinned.BakeMesh(baked);
                    mesh=baked;
                }
                else if (part.TryGetComponent(out MeshFilter filter)) mesh=filter.sharedMesh;
                var verts=mesh && mesh.isReadable ? mesh.vertices : null;
                // Unreadable static player meshes still supply local bounds, including attached helmets and weapons.
                Bounds bounds=part.localBounds;
                Matrix4x4 toRoot=regent.transform.worldToLocalMatrix*part.transform.localToWorldMatrix;
                for (int i=0;i<72;i++)
                {
                    Vector3 at;
                    if (verts!=null && verts.Length>0) at=verts[random.Next(verts.Length)];
                    else at=bounds.min+Vector3.Scale(bounds.size,new Vector3((float)random.NextDouble(),
                        (float)random.NextDouble(),(float)random.NextDouble()));
                    sites.Add(toRoot.MultiplyPoint3x4(at));
                }
            }
            Object.Destroy(baked);
            if (sites.Count==0) sites.Add(Vector3.up);
            dustSites=sites.ToArray();
        }

        internal void Shed(Enemy regent,float fraction,bool shortPlume=false)
        {
            if (fraction<=0f || !regent) return;
            if (sheddingBody.Count==0) GatherBody(regent);
            if (dustSites==null || (grains<150 && fraction*560>=150)) SampleBody(regent);
            foreach (var skin in skins.Values) skin.SetFloat("_Dissolve",fraction);
            if (fraction>=1f && grains<560)
                foreach (var part in sheddingBody) if (part) part.forceRenderingOff=true;
            for (int i=0;i<dais.Count;i++) if (dais[i]) dais[i].intensity=daisPower[i]*(1f-fraction);
            if (fraction>=.85f) foreach (var r in runes) if (r && r.activeSelf) r.SetActive(false);
            int total=Mathf.FloorToInt(fraction*560);
            for (;grains<total;grains++)
            {
                float a=grains*2.39996f, h=Mathf.Repeat(grains*0.618034f,1f);
                var seed=new ParticleSystem.EmitParams
                {
                    position=regent.transform.TransformPoint(dustSites[(grains*113)%dustSites.Length]),
                    velocity=new Vector3(Mathf.Cos(a)*.13f,1.55f+1.05f*h,.68f+.55f*h),
                    startLifetime=shortPlume ? .54f+h*.52f : 1.25f+h*.78f, startSize=.038f+.047f*h,
                    startColor=h>.72f ? Color.Lerp(new Color(.49f,.36f,1f),new Color(.80f,.70f,1f),(h-.72f)*3.5f) : Color.Lerp(new Color(.20f,.18f,.24f),new Color(.36f,.33f,.40f),h*1.4f)   // round 36 Core A: dark ash with violet embers (was pale green bone)
                };
                dust.Emit(seed,1);
            }
            int count=dust.GetParticles(plume);
            for (int i=0;i<count;i++)
            {
                var v=plume[i].velocity;
                float age=plume[i].startLifetime-plume[i].remainingLifetime;
                float spine=regent.Pos.x+.15f*Mathf.Sin(age*4f);
                v.x=(spine-plume[i].position.x)*2.6f;
                plume[i].velocity=v;
            }
            dust.SetParticles(plume,count);
        }

        internal void Close()
        {
            RestoreLight();
            overlay.SetActive(false);
            if (drops) Object.Destroy(drops.gameObject);
            foreach (var b in muted) if (b) b.enabled=true;
            if (gameplayUI) gameplayUI.SetActive(true);
            foreach (var m in skins.Values) Object.Destroy(m);
            Object.Destroy(bandTexture);
            if (wet) Object.Destroy(wet);
            Object.Destroy(veil);
        }
    }
}
