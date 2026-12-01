using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    // Scene lighting belongs to the field. Gameplay lights, emissive materials and HUD colours
    // never pass through a screen-wide exposure or saturation filter.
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
            if (IsHold || GameObject.Find("/R40_Edge"))
                Battle.I.gameObject.AddComponent<BattleSky>();
        }

        readonly List<(Light light, Color colour, float power)> lights = new();
        Scene scene;
        Color sky, equator, ground, fog;
        float ambient, fogDensity, fogStart, fogEnd, reflection;
        Material authoredSky, liveSky;
        Color actTwoGain, actThreeGain;
        static readonly int Tint = Shader.PropertyToID("_Tint");
        int act = 1;
        float from, target, weight, began;
        bool fading, restored;
        bool hasEdge, acts, oldFogEnabled;
        FogMode oldFogMode;
        Camera battleCamera;
        CameraClearFlags oldClear;
        Color oldBackground;

        void Awake()
        {
            scene = SceneManager.GetActiveScene();
            // Display measurements from the fixed camera. Gate's violet key loses green fastest.
            // On Heath the amber key needs more blue to carry the dusk past the neutral midpoint.
            (actTwoGain, actThreeGain) = scene.name switch
            {
                "Battle_ColdHarrow" => (Color.white * 1.07f, Color.white * 1.18f),
                "Battle_GallowsHeath" => (new Color(.89f, 1.14f, .91f), new Color(1.18f, 1.045f, 1.84f)),
                "Battle_Scorchmoor" => (new Color(1.07f, 1.03f, 1.08f), new Color(1.16f, 1.07f, 1.18f)),
                "Battle_RedwaterGate" => (Color.white * 1.11f, Color.white * 1.35f),
                _ => (Color.white, Color.white)
            };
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
            authoredSky = RenderSettings.skybox;
            hasEdge = GameObject.Find("/R40_Edge") != null;
            if (hasEdge)
            {
                battleCamera = GM.I.cam;
                oldClear = battleCamera.clearFlags;
                oldBackground = battleCamera.backgroundColor;
                oldFogMode = RenderSettings.fogMode;
                oldFogEnabled = RenderSettings.fog;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogStartDistance = 38f;
                RenderSettings.fogEndDistance = 85f;
                SetHorizon(fog);
            }
            GameEvents.RunEnded += End;
            GameEvents.FlowChanged += Flow;
        }

        void LateUpdate()
        {
            if (hasEdge && battleCamera)
            {
                battleCamera.clearFlags = CameraClearFlags.SolidColor;
                battleCamera.backgroundColor = RenderSettings.fogColor;
            }
            if (restored || !acts || GameState.Flow != FlowState.Battle || !GameState.BattleWoke) return;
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

        // The tint is applied to the illuminant. Keep the field palette as the starting colour,
        // then deepen the low channels and shift progressively towards blue-violet.
        Color Dusk(Color c, float w)
        {
            var tint = Color.Lerp(Color.white, new Color(.79f, .70f, 1f), w * .5f);
            var v = new Vector3(c.r * tint.r, c.g * tint.g, c.b * tint.b);
            float peak = Mathf.Max(v.x, Mathf.Max(v.y, v.z));
            float sat = 1f + .09f * w;
            Color gain = w <= 1 ? Color.Lerp(Color.white, actTwoGain, w) : Color.Lerp(actTwoGain, actThreeGain, w - 1);
            return new Color(gain.r * Mathf.Max(0, peak + (v.x - peak) * sat),
                gain.g * Mathf.Max(0, peak + (v.y - peak) * sat),
                gain.b * Mathf.Max(0, peak + (v.z - peak) * sat), c.a);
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
            SetHorizon(Dusk(fog, w) * amb);
            RenderSettings.fogDensity = fogDensity * density;
            if (!hasEdge && RenderSettings.fogMode == FogMode.Linear)
            {
                RenderSettings.fogStartDistance = fogStart / density;
                RenderSettings.fogEndDistance = fogEnd / density;
            }
            if (!authoredSky || !authoredSky.HasProperty(Tint)) return;
            if (!liveSky)
            {
                liveSky = new Material(authoredSky) { hideFlags = HideFlags.DontSave };
                RenderSettings.skybox = liveSky;
            }
            liveSky.SetColor(Tint, Dusk(authoredSky.GetColor(Tint), w) * amb);
        }

        void SetHorizon(Color colour)
        {
            if (hasEdge)
            {
                // Preserve the scene hue and keep the overcast horizon low in value even on the amber heath.
                colour *= Mathf.Min(.54f, .18f / Mathf.Max(.01f, colour.maxColorComponent));
                colour.a = 1f;
                if (battleCamera)
                {
                    battleCamera.clearFlags = CameraClearFlags.SolidColor;
                    battleCamera.backgroundColor = colour;
                }
            }
            RenderSettings.fogColor = colour;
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
                    if (liveSky) RenderSettings.skybox = authoredSky;
                }
                // The result can still show the field. Its horizon lasts as long as the scenery.
                SetHorizon(fog);
                if (!hasEdge)
                {
                    RenderSettings.fogStartDistance = fogStart;
                    RenderSettings.fogEndDistance = fogEnd;
                }
            }
            if (liveSky) Destroy(liveSky);
        }

        void OnDestroy()
        {
            GameEvents.RunEnded -= End;
            GameEvents.FlowChanged -= Flow;
            Restore();
            if (!hasEdge || SceneManager.GetActiveScene() != scene || !scene.isLoaded) return;
            RenderSettings.fog = oldFogEnabled;
            RenderSettings.fogMode = oldFogMode;
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            if (battleCamera)
            {
                battleCamera.clearFlags = oldClear;
                battleCamera.backgroundColor = oldBackground;
            }
        }
    }
}
