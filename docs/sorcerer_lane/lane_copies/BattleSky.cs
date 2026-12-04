using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    // The dusk transition grades the scene while keeping its authored sky bound.
    public sealed class BattleSky : MonoBehaviour
    {
        public static bool IsHold => Battle.I && !Battle.I.march && !Battle.I.arena &&
            !Battle.I.regent && !Battle.I.stronghold && Battle.I.endKind != "Boss";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            GameEvents.FlowChanged -= Enter;
            GameEvents.FlowChanged += Enter;
        }

        static void Enter(FlowState flow)
        {
            if (flow != FlowState.Battle || !Battle.I || Battle.I.GetComponent<BattleSky>()) return;
            if (IsHold || SceneManager.GetActiveScene().name.StartsWith("Battle_", StringComparison.Ordinal))
                Battle.I.gameObject.AddComponent<BattleSky>();
        }

        readonly List<(Light light, Color colour, float power)> lights = new();
        Scene scene;
        Color sky, equator, ground, fog;
        float ambient, fogDensity, fogStart, fogEnd, reflection;
        AtmosphereVolume dusk;
        int act = 1;
        float from, target, weight, began;
        bool fading, restored;
        bool acts;
        Light marshSun;
        Quaternion marshCloseRotation;
        float lastMarshZoom = -1f;
        void Awake()
        {
            scene = SceneManager.GetActiveScene();
            acts = IsHold;
            if (acts)
                foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (light.type == LightType.Directional && light.gameObject.scene == scene &&
                        (light.renderingLayerMask & 1) != 0)
                        lights.Add((light, light.color, light.intensity));
            sky = RenderSettings.ambientSkyColor;
            equator = RenderSettings.ambientEquatorColor;
            ground = RenderSettings.ambientGroundColor;
            ambient = RenderSettings.ambientIntensity;
            fog = RenderSettings.fogColor;
            fogDensity = RenderSettings.fogDensity;
            fogStart = RenderSettings.fogStartDistance;
            fogEnd = RenderSettings.fogEndDistance;
            reflection = RenderSettings.reflectionIntensity;
            var camera = GM.I ? GM.I.cam : Camera.main;
            if (camera && RenderSettings.skybox) camera.clearFlags = CameraClearFlags.Skybox;
            var key = RenderSettings.sun;
            if (scene.name == "Battle_Blackfen" && key)
            {
                marshSun = key;
                marshCloseRotation = key.transform.rotation;
                SetMarshElevation();
            }
            // The winter landing and siege road have fixed sun bearings surveyed at the march gates.
            bool fixedBearing = scene.name is "Battle_PaleKeep" or "Battle_Blackfen" or
                "Battle_Rimewatch" or "Battle_RedwaterGate";
            if (!fixedBearing && Battle.I && key && CameraRig.I && scene.name.StartsWith("Battle_", StringComparison.Ordinal))
            {
                var angle = key.transform.eulerAngles;
                float bearing = CameraRig.I.highYaw;
                float separation = Mathf.Abs(Mathf.DeltaAngle(bearing, angle.y + 180f));
                if (separation < 100f || separation > 130f)
                    key.transform.rotation = Quaternion.Euler(angle.x, bearing - 65f, 0);
                if (scene.name == "Battle_RedwaterFord")
                {
                    var water = GameObject.Find("Moon on water");
                    if (water) water.transform.rotation = key.transform.rotation;
                }
            }
            GameEvents.RunEnded += End;
            GameEvents.FlowChanged += Flow;
        }

        void LateUpdate()
        {
            if (restored) return;
            SetMarshElevation();
            if (!acts || GameState.Flow != FlowState.Battle || !GameState.BattleWoke) return;
            var next = Mathf.Clamp(GameState.ActIndex, 1, 3);
            float clock = Battle.I.time;
            if (next != act)
            {
                act = next;
                began = clock;
                from = weight;
                target = act - 1;
                fading = true;
            }
            if (!fading) return;
            weight = Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, (clock - began) / 6f));
            Apply(weight);
            if (clock - began >= 6f)
            {
                fading = false;
#if GM_DEBUG
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-r39signals") >= 0)
                    Debug.Log(FormattableString.Invariant($"[Signals] sky act={act} begin={began:F3} end={clock:F3} duration={clock-began:F3}"));
#endif
            }
        }

        void SetMarshElevation()
        {
            if (!marshSun || !CameraRig.I) return;
            float zoom = CameraRig.I.Zoom01;
            if (zoom == lastMarshZoom) return;
            lastMarshZoom = zoom;
            // The approved over-the-shoulder view keeps the authored 28-degree amber sun.
            marshSun.transform.rotation = marshCloseRotation *
                Quaternion.Euler(Mathf.SmoothStep(0f, 7f, zoom), 0f, 0f);
        }

        // The tint is applied to the illuminant. Keep the field palette as the starting colour,
        // then deepen the low channels and shift progressively towards blue-violet.
        Color Dusk(Color c, float w)
        {
            var tint = Color.Lerp(Color.white, new Color(.79f, .70f, 1f), w * .5f);
            var v = new Vector3(c.r * tint.r, c.g * tint.g, c.b * tint.b);
            float peak = Mathf.Max(v.x, Mathf.Max(v.y, v.z));
            float sat = 1f + .09f * w;
            return new Color(Mathf.Max(0, peak + (v.x - peak) * sat),
                Mathf.Max(0, peak + (v.y - peak) * sat),
                Mathf.Max(0, peak + (v.z - peak) * sat), c.a);
        }

        void Apply(float w)
        {
            float sun = w <= 1 ? Mathf.Lerp(1f, .80f, w) : Mathf.Lerp(.80f, .62f, w - 1);
            float amb = 1f - .15f * w, density = 1f + .15f * w;
            foreach (var item in lights)
                if (item.light)
                {
                    item.light.intensity = item.power * sun;
                    item.light.color = Dusk(item.colour, w);
                }
            RenderSettings.ambientIntensity = ambient * amb;
            RenderSettings.ambientSkyColor = Dusk(sky, w) * amb;
            RenderSettings.ambientEquatorColor = Dusk(equator, w) * amb;
            RenderSettings.ambientGroundColor = Dusk(ground, w) * amb;
            RenderSettings.reflectionIntensity = reflection * amb;
            RenderSettings.fogColor = Dusk(fog, w) * amb;
            RenderSettings.fogDensity = fogDensity * density;
            if (RenderSettings.fogMode == FogMode.Linear)
            {
                RenderSettings.fogStartDistance = fogStart / density;
                RenderSettings.fogEndDistance = fogEnd / density;
            }
            dusk ??= new AtmosphereVolume("Battle dusk", transform, GM.I ? GM.I.cam : Camera.main,
                new Vector4(.89f, .85f, 1f, -.16f));
            dusk.SetWeight(w * .5f);
        }

        void Flow(FlowState flow)
        {
            if (flow != FlowState.Battle && flow != FlowState.LevelUp && flow != FlowState.Paused) Restore();
        }

        void End(RunResult result) => Restore();

        void Restore()
        {
            if (restored) return;
            restored = true;
            if (marshSun) marshSun.transform.rotation = marshCloseRotation;
            foreach (var item in lights)
                if (item.light) { item.light.color = item.colour; item.light.intensity = item.power; }
            if (SceneManager.GetActiveScene() == scene && scene.isLoaded)
            {
                if (acts)
                {
                    RenderSettings.ambientIntensity = ambient;
                    RenderSettings.ambientSkyColor = sky;
                    RenderSettings.ambientEquatorColor = equator;
                    RenderSettings.ambientGroundColor = ground;
                    RenderSettings.reflectionIntensity = reflection;
                    RenderSettings.fogDensity = fogDensity;
                }
                RenderSettings.fogColor = fog;
                RenderSettings.fogStartDistance = fogStart;
                RenderSettings.fogEndDistance = fogEnd;
            }
            dusk?.Release();
            dusk = null;
        }

        void OnDestroy()
        {
            GameEvents.RunEnded -= End;
            GameEvents.FlowChanged -= Flow;
            Restore();
        }
    }

    // A runtime grade blends over the scene profile. Only gain is overridden, so the authored
    // exposure, tonemapping and other post-processing settings still apply.
    internal sealed class AtmosphereVolume
    {
        readonly Volume volume;
        readonly VolumeProfile profile;
        readonly LiftGammaGain grade;

        internal AtmosphereVolume(string name, Transform parent, Camera camera, Vector4 gain)
        {
            if (!camera || !camera.TryGetComponent<UniversalAdditionalCameraData>(out var data)) return;
            int mask = data.volumeLayerMask.value;
            if (mask == 0) return;
            int layer = 0;
            while ((mask & (1 << layer)) == 0) layer++;

            var holder = new GameObject(name) { layer = layer };
            holder.SetActive(false);
            holder.transform.SetParent(parent, false);
            volume = holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            volume.weight = 0f;
            profile = volume.profile;
            grade = profile.Add<LiftGammaGain>();
            grade.gain.Override(gain);
            holder.SetActive(true);
        }

        internal void SetWeight(float weight)
        {
            if (volume) volume.weight = Mathf.Clamp01(weight);
        }

        internal void Release()
        {
            if (volume)
            {
                volume.enabled = false;
                UnityEngine.Object.Destroy(volume.gameObject);
            }
            if (grade) UnityEngine.Object.Destroy(grade);
            if (profile) UnityEngine.Object.Destroy(profile);
        }
    }
}
