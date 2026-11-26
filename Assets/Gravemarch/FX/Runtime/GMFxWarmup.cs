using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Gravemarch.FX
{
    /// Draws every effect in Core's library once, off-screen, when a battle scene loads, so the GPU builds each
    /// material's shader variant and pipeline state before the fight instead of on the first frame an effect shows
    /// (round 15: a 61 ms GPU spike at Marrowgate with nothing newly instantiated; pool pre-warming instantiates effects
    /// but never renders them). It hooks itself to scene loads: Core needs no call. Skip it with -nofxwarm.
    /// The effects are drawn by a copy of the game camera into a render texture with the same MSAA, so the passes,
    /// formats and particle vertex layouts match what the battle will use.
    public class GMFxWarmup : MonoBehaviour
    {
        public static float LastMs; public static int LastEffects, LastMaterials;

        static bool Off => System.Environment.GetCommandLineArgs().Any(a => a == "-nofxwarm");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded += (s, m) => Maybe(s);
            Maybe(SceneManager.GetActiveScene());
        }

        static void Maybe(Scene s)
        {
            if (Off || !s.name.StartsWith("Battle_")) return;
            new GameObject("[GMFxWarmup]").AddComponent<GMFxWarmup>();
        }

        IEnumerator Start()
        {
            yield return null;   // let Core build its camera and pools first
            try { Run(); }
            catch (System.Exception e) { Debug.LogWarning("[GMFxWarmup] skipped: " + e.Message); }   // a warm-up must never break a battle
            Destroy(gameObject);
        }

        public static void Run()
        {
            float t0 = Time.realtimeSinceStartup;
            var lib = Core.Library.I; if (!lib) return;
            var stage = new GameObject("[GMFxWarmupStage]").transform; stage.position = new Vector3(0, -400f, 0);
            var holder = new GameObject("holder"); holder.transform.SetParent(stage, false); holder.SetActive(false);
            var mats = new System.Collections.Generic.HashSet<Material>();
            int n = 0;
            foreach (var f in lib.fx)
            {
                if (f == null || !f.prefab) continue;
                var go = Instantiate(f.prefab, holder.transform);
                foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);   // pack demo scripts move, destroy or shake
                foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
                foreach (var a in go.GetComponentsInChildren<AudioSource>(true)) a.enabled = false;
                go.transform.SetParent(stage, false);
                go.transform.localPosition = new Vector3((n % 12 - 5.5f) * 1.5f, 0, (n / 12) * 1.5f);
                go.transform.localScale = Vector3.one * 0.3f;
                go.SetActive(true);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m) mats.Add(m);
                n++;
            }
            var systems = stage.GetComponentsInChildren<ParticleSystem>(true);
            foreach (var p in systems) { var m = p.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy; p.Simulate(m.startDelay.constantMax + 0.12f, false, true, false); }

            var main = Camera.allCameras.FirstOrDefault(c => c.enabled && c.targetTexture == null);
            var camGo = new GameObject("cam"); camGo.transform.SetParent(stage, false);
            var cam = camGo.AddComponent<Camera>();
            if (main) cam.CopyFrom(main);
            cam.enabled = false; cam.cullingMask = ~0; cam.fieldOfView = 40f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 300f;
            float depthRows = (n / 12 + 1) * 1.5f;
            camGo.transform.position = stage.position + new Vector3(0, 30f, depthRows * 0.5f - 34f);
            camGo.transform.LookAt(stage.position + new Vector3(0, 0, depthRows * 0.5f));
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            var mainData = main ? main.GetComponent<UniversalAdditionalCameraData>() : null;
            data.renderPostProcessing = !mainData || mainData.renderPostProcessing;
            data.requiresDepthTexture = true; data.requiresColorTexture = mainData && mainData.requiresColorTexture;
            int msaa = Mathf.Max(1, UniversalRenderPipeline.asset ? UniversalRenderPipeline.asset.msaaSampleCount : 1);
            var rt = new RenderTexture(256, 256, 24, RenderTextureFormat.Default) { antiAliasing = msaa, name = "GMFxWarmupRT" };
            cam.targetTexture = rt;
            cam.Render();
            foreach (var p in systems) if (p) p.Simulate(0.4f, false, false, false);   // late and delayed systems
            cam.Render();

            cam.targetTexture = null; rt.Release(); Destroy(rt);
            Destroy(stage.gameObject);
            LastMs = (Time.realtimeSinceStartup - t0) * 1000f; LastEffects = n; LastMaterials = mats.Count;
            Debug.Log($"[GMFxWarmup] drew {n} effects ({systems.Length} particle systems, {mats.Count} materials) off-screen twice in {LastMs:0} ms");
        }
    }
}
