using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    // Applies the battlefield camera and light adjustments.
    public sealed class BattleSky : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            GameEvents.FlowChanged -= Enter;
            GameEvents.FlowChanged += Enter;
        }

        static void Enter(FlowState flow)
        {
            if (flow != FlowState.Battle || !Battle.I || Battle.I.GetComponent<BattleSky>()) return;
            if (SceneManager.GetActiveScene().name.StartsWith("Battle_", StringComparison.Ordinal))
                Battle.I.gameObject.AddComponent<BattleSky>();
        }

        Scene scene;
        Color fog;
        float fogStart, fogEnd;
        bool restored;
        Light marshSun;
        Quaternion marshCloseRotation;
        float lastMarshZoom = -1f;
        void Awake()
        {
            scene = SceneManager.GetActiveScene();
            fog = RenderSettings.fogColor;
            fogStart = RenderSettings.fogStartDistance;
            fogEnd = RenderSettings.fogEndDistance;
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
            if (!restored) SetMarshElevation();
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
            if (SceneManager.GetActiveScene() == scene && scene.isLoaded)
            {
                RenderSettings.fogColor = fog;
                RenderSettings.fogStartDistance = fogStart;
                RenderSettings.fogEndDistance = fogEnd;
            }
        }

        void OnDestroy()
        {
            GameEvents.RunEnded -= End;
            GameEvents.FlowChanged -= Flow;
            Restore();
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
    }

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
