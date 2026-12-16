using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    /// Battle-scoped weather. Every animated object and the sky material are private instances.
    [DefaultExecutionOrder(110)]
    public sealed class StormWeather : MonoBehaviour
    {
        // Storm precipitation tuning
        // 2026-12-11 owner: rain too distracting
        const float RainStreaksPerSecond = 1050f;
        const int RainParticleCap = 630;
        const float RainMinWidth = .012f, RainMaxWidth = .024f;
        const float RainMinAlpha = .22f, RainMaxAlpha = .36f;
        const float RainMaxScreenSize = .024f;
        const int RainSortingOrder = -1;
        const float SplashRadius = 15f;
        const float SplashInterval = .04f;
        const int SplashSitesPerTick = 2, SplashParticlesPerSite = 2, SplashParticleCap = 72;

        const float FlashDuration = .22f;
        const float KeyScale = .58f;
        readonly System.Random weatherRandom = new();
        readonly List<Bounds> pools = new();
        Scene scene;
        Camera camera;
        Light sun;
        Material nightSky, stormSky, stormBolt;
        Color nightFog, nightSun, stormSun, nightAmbientSky, nightAmbientEquator, nightAmbientGround;
        float nightSunIntensity, stormExposure, nextFlash, flashEnds, nextSplash;
        GameObject rain, splash, lightning;
        ParticleSystem[] splashSystems, lightningSystems;
        float marshWaterY = float.NegativeInfinity;
        bool restored;

        void Awake()
        {
            scene = SceneManager.GetActiveScene();
            camera = GM.I && GM.I.cam ? GM.I.cam : Camera.main;
            nightSky = RenderSettings.skybox;
            if (nightSky)
            {
                stormSky = new Material(nightSky) { name = "Storm sky", hideFlags = HideFlags.HideAndDontSave };
                if (stormSky.HasProperty("_Exposure"))
                {
                    stormExposure = nightSky.GetFloat("_Exposure") * .48f;
                    stormSky.SetFloat("_Exposure", stormExposure);
                    if (stormSky.HasProperty("_Tint"))
                        stormSky.SetColor("_Tint", nightSky.GetColor("_Tint") * new Color(.73f, .86f, 1.15f, 1f));
                }
                DarkenGradient("_Top_Color", true);
                DarkenGradient("_Bottom_Color", false);
                RenderSettings.skybox = stormSky;
            }
            nightFog = RenderSettings.fogColor;
            RenderSettings.fogColor = Darken(nightFog, .66f, .18f);
            nightAmbientSky = RenderSettings.ambientSkyColor;
            nightAmbientEquator = RenderSettings.ambientEquatorColor;
            nightAmbientGround = RenderSettings.ambientGroundColor;
            RenderSettings.ambientSkyColor = Darken(nightAmbientSky, .71f, .32f);
            RenderSettings.ambientEquatorColor = Darken(nightAmbientEquator, .65f, .22f);
            RenderSettings.ambientGroundColor = Darken(nightAmbientGround, .69f, .17f);
            sun = RenderSettings.sun;
            if (sun)
            {
                nightSun = sun.color;
                nightSunIntensity = sun.intensity;
                sun.intensity = nightSunIntensity * KeyScale;
                stormSun = Color.Lerp(nightSun, new Color(.56f, .74f, 1f), .67f);
                sun.color = stormSun;
            }

            var assets = EnemyWeaponLibrary.Shared;
            // The Keep's apse has roof remnants over the floor. Keep the precipitation outside the hall.
            if (assets && scene.name != "Battle_PaleKeep")
            {
                rain = Make(assets.rain);
                if (rain)
                {
                    foreach (var ps in rain.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        if (ps.gameObject != rain) { ps.gameObject.SetActive(false); continue; }
                        ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                        ConfigureRain(ps);
                        ps.Play(false);
                    }
                    MoveRain();
                }
                splash = Make(assets.splash);
                splashSystems = ManualEmitters(splash, true);
                if (scene.name == "Battle_Blackfen") FindMarshWater();
            }
            if (assets && camera)
            {
                lightning = Make(assets.lightning);
                lightningSystems = ManualEmitters(lightning, false);
                ConfigureLightningMaterial();
            }

            nextFlash = Time.time + Range(8f, 20f);
            GameEvents.RunEnded += End;
            GameEvents.FlowChanged += Flow;
        }

        void ConfigureLightningMaterial()
        {
            if (!lightning || !lightning.TryGetComponent<ParticleSystemRenderer>(out var renderer)) return;
            var source = renderer.sharedMaterial;
            var sprite = Shader.Find("Gravemarch/FX/Sprite");
            if (!sprite || !source || !source.HasProperty("_BaseMap")) return;
            var atlas = source.GetTexture("_BaseMap");
            if (!atlas) return;

            // URP's particle fog brightens the black backing of the additive atlas at distance.
            // The game's additive mask shader keeps the owned flipbook transparent between the bolts.
            stormBolt = new Material(sprite) { name = "Storm lightning", hideFlags = HideFlags.HideAndDontSave };
            stormBolt.SetTexture("_MainTex", atlas);
            stormBolt.SetColor("_ColorEdge", new Color(.20f, .34f, .70f));
            stormBolt.SetColor("_ColorMid", new Color(.53f, .73f, 1.20f));
            stormBolt.SetColor("_ColorCore", new Color(1.06f, 1.24f, 1.62f));
            stormBolt.SetFloat("_Cut", .01f);
            stormBolt.SetFloat("_Soft", .08f);
            renderer.sharedMaterial = stormBolt;
        }

        static void ConfigureRain(ParticleSystem ps)
        {
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            // Start the march at the same density as the rest of the battle.
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.38f, .66f);
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(RainMinWidth, RainMaxWidth);
            main.startSizeY = new ParticleSystem.MinMaxCurve(.37f, .59f);
            main.startSizeZ = 1f;
            main.startRotation = new ParticleSystem.MinMaxCurve(.14f, .23f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(.51f, .69f, .92f, RainMinAlpha), new Color(.72f, .85f, 1f, RainMaxAlpha));
            main.maxParticles = RainParticleCap;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = shape.rotation = Vector3.zero;
            shape.scale = new Vector3(27f, 12f, 24f);
            var emission = ps.emission;
            emission.rateOverTime = RainStreaksPerSecond;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = 6f;
            velocity.y = -19f;
            velocity.z = 3f;
            var noise = ps.noise;
            noise.enabled = false;
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = false;
            var spin = ps.rotationOverLifetime;
            spin.enabled = false;
            var velocitySpin = ps.rotationBySpeed;
            velocitySpin.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = false;
            var color = ps.colorOverLifetime;
            color.enabled = false;
            var collision = ps.collision;
            collision.enabled = false;
            var subEmitters = ps.subEmitters;
            subEmitters.enabled = false;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.maxParticleSize = RainMaxScreenSize;
            renderer.sortingOrder = RainSortingOrder;
        }

        void DarkenGradient(string property, bool upper)
        {
            if (stormSky.HasProperty(property))
                stormSky.SetColor(property, Darken(nightSky.GetColor(property), upper ? .55f : .65f, upper ? .18f : .06f));
        }

        static Color Darken(Color baseColor, float brightness, float stormMix)
        {
            Color.RGBToHSV(baseColor, out float hue, out float saturation, out float value);
            hue = Mathf.LerpAngle(hue * 360f, 215f, stormMix) % 360f / 360f;
            var dark = Color.HSVToRGB(Mathf.Repeat(hue, 1f), Mathf.Min(1f, saturation + .1f), value * brightness, true);
            dark.a = baseColor.a;
            return dark;
        }

        GameObject Make(GameObject prefab)
        {
            if (!prefab) return null;
            var instance = Instantiate(prefab, transform, false);
            foreach (var light in instance.GetComponentsInChildren<Light>(true)) light.enabled = false;
            return instance;
        }

        static ParticleSystem[] ManualEmitters(GameObject instance, bool worldSpace)
        {
            if (!instance) return null;
            var systems = instance.GetComponentsInChildren<ParticleSystem>(false);
            foreach (var ps in systems)
            {
                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var emission = ps.emission;
                emission.enabled = false;
                var main = ps.main;
                main.loop = true;
                main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
                main.maxParticles = worldSpace ? SplashParticleCap : 1;
                if (worldSpace)
                {
                    main.startSize = new ParticleSystem.MinMaxCurve(.04f, .085f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(.15f, .26f);
                    var velocity = ps.velocityOverLifetime;
                    velocity.y = new ParticleSystem.MinMaxCurve(.55f, 1.15f);
                }
                else
                {
                    main.startLifetime = FlashDuration;
                    main.startRotation = 0f;
                    var lights = ps.lights;
                    lights.enabled = false;
                }
                ps.Play(false);
            }
            return systems;
        }

        void FindMarshWater()
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                    if (renderer.name == "Black water pool") pools.Add(renderer.bounds);
                    else if (renderer.name == "Black water") marshWaterY = renderer.bounds.max.y;
        }

        void LateUpdate()
        {
            if (restored) return;
            MoveRain();
            float now = Time.time;
            if (Time.deltaTime <= 0f) return;
            if (flashEnds > 0f && now >= flashEnds)
            {
                if (sun)
                {
                    sun.intensity = nightSunIntensity * KeyScale;
                    sun.color = stormSun;
                }
                if (stormExposure > 0f) stormSky.SetFloat("_Exposure", stormExposure);
                flashEnds = 0f;
            }
            if (now >= nextFlash) Flash(now);
            if (Hero.I && splashSystems != null && now >= nextSplash)
            {
                nextSplash = now + SplashInterval;
                for (int i = 0; i < SplashSitesPerTick; i++) Splash(Hero.I.transform.position);
            }
        }

        void MoveRain()
        {
            if (rain && camera) rain.transform.position = camera.transform.position + CameraHeading() * 12f - Vector3.up * 2f;
        }

        Vector3 CameraHeading()
        {
            if (!camera) return Vector3.forward;
            var heading = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
            return heading.sqrMagnitude > .001f ? heading.normalized : Vector3.forward;
        }

        float Range(float low, float high) => Mathf.Lerp(low, high, (float)weatherRandom.NextDouble());

        void Flash(float now)
        {
            nextFlash = now + Range(8f, 20f);
            if (lightningSystems == null || lightningSystems.Length == 0 || !camera) return;
            var battle = Battle.I;
            var ray = camera.ViewportPointToRay(new Vector3(Range(.28f, .72f), .86f, 0f));
            var direction = ray.direction;
            direction.y = Mathf.Max(direction.y, .04f);
            // Put the billboard in the sky band, beyond the field even when viewed across the whole arena.
            float distance = (battle ? battle.fieldRadius + Vector3.Distance(battle.centre, camera.transform.position) : 70f) + 45f;
            lightning.transform.position = camera.transform.position + direction * distance;
            foreach (var ps in lightningSystems)
            {
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = Vector3.zero,
                    startSize3D = new Vector3(distance * .32f, distance * .38f, 1f)
                }, 1);
            }
            flashEnds = now + FlashDuration;
            if (sun)
            {
                sun.intensity = nightSunIntensity * 1.24f;
                sun.color = Color.Lerp(stormSun, new Color(.48f, .68f, 1f), .65f);
            }
            if (stormExposure > 0f) stormSky.SetFloat("_Exposure", stormExposure * 1.5f);
            AutoPilot.I?.CaptureStormFlash(battle);
        }

        void Splash(Vector3 hero)
        {
            float angle = Range(0f, Mathf.PI * 2f);
            float distance = SplashRadius * Mathf.Sqrt(Range(0f, 1f));
            var at = hero + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            float floor = Horde.GroundY(at, float.NegativeInfinity);
            var battle = Battle.I;
            bool outside = battle && Vector3.ProjectOnPlane(at - battle.centre, Vector3.up).sqrMagnitude > battle.fieldRadius * battle.fieldRadius;
            if (outside) floor = Mathf.Max(floor, marshWaterY);
            foreach (var pool in pools)
                if (at.x >= pool.min.x && at.x <= pool.max.x && at.z >= pool.min.z && at.z <= pool.max.z)
                    floor = Mathf.Max(floor, pool.max.y);
            if (float.IsNegativeInfinity(floor)) return;
            at.y = floor + .018f;
            foreach (var ps in splashSystems)
                ps.Emit(new ParticleSystem.EmitParams { position = at }, SplashParticlesPerSite);
        }

        void Flow(FlowState flow)
        {
            if (flow != FlowState.Battle && flow != FlowState.LevelUp && flow != FlowState.Paused) Restore();
        }

        void End(RunResult _) => Restore();
        void OnDestroy() => Restore();

        void Restore()
        {
            if (restored) return;
            restored = true;
            GameEvents.RunEnded -= End;
            GameEvents.FlowChanged -= Flow;
            if (rain) rain.SetActive(false);
            if (splash) splash.SetActive(false);
            if (lightning) lightning.SetActive(false);
            if (sun) { sun.color = nightSun; sun.intensity = nightSunIntensity; }
            if (scene.isLoaded && SceneManager.GetActiveScene() == scene)
            {
                if (RenderSettings.skybox == stormSky) RenderSettings.skybox = nightSky;
                RenderSettings.fogColor = nightFog;
                RenderSettings.ambientSkyColor = nightAmbientSky;
                RenderSettings.ambientEquatorColor = nightAmbientEquator;
                RenderSettings.ambientGroundColor = nightAmbientGround;
            }
            if (stormSky) Destroy(stormSky);
            if (stormBolt) Destroy(stormBolt);
        }
    }
}
