using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gravemarch.Core
{
    public sealed class LooksLighting : MonoBehaviour
    {
        public VolumeProfile afterPost;
        public Material sky;
        public ScriptableRendererFeature ao;
        [HideInInspector] public string aoAfter;

        Camera view;
        Light sun;
        Volume post;
        GameObject accents;
        Material beforeSky, afterSky;
        AmbientMode ambientMode;
        Color upper, middle, lower, fogColour, sunColour, background;
        FogMode fogMode;
        CameraClearFlags clear;
        LightShadows shadows;
        LightBakingOutput beforeBake;
        float ambientPower, density, sunPower, shadowPower;
        bool fog;
        Quaternion beforeAngle, afterAngle;
        string aoBefore;
        static readonly Color Haze = new(.09f,.19f,.17f);

        public void Prepare(Camera camera, Vector3 fight, Vector3 forward)
        {
            view = camera;
            // The real scene now starts in AFTER. Reconstruct the R35/R40 reference
            // in the comparison player only (R35Scenery.ApplyBlackfen and the R40 edge pass).
            sun = RenderSettings.sun;
            beforeSky = RenderSettings.skybox;
            ambientMode = AmbientMode.Trilight;
            upper = new Color32(48,77,121,255); middle = new Color32(32,97,77,255);
            lower = new Color32(27,43,59,255); ambientPower = 1;
            fog = true; fogMode = FogMode.Linear; density = .01f;
            fogColour = new Color32(36,89,90,255);
            fogColour *= Mathf.Min(.54f,.18f / fogColour.maxColorComponent);
            fogColour.a = 1;
            clear = CameraClearFlags.SolidColor; background = fogColour;
            RenderSettings.fogStartDistance = 38; RenderSettings.fogEndDistance = 85;
            beforeAngle = Quaternion.Euler(38,148,0);
            sunColour = new Color32(152,202,206,255); sunPower = 1.4f;
            shadows = LightShadows.Soft; shadowPower = .80f; beforeBake = sun.bakingOutput;
            aoBefore = JsonUtility.ToJson(ao);
            float yaw = 325;
            float bearing = Quaternion.LookRotation(forward).eulerAngles.y;
            // Light travels along its forward axis. The visible sun is in the opposite direction.
            float separation = Mathf.Abs(Mathf.DeltaAngle(bearing, yaw + 180));
            if (separation < 100 || separation > 130) yaw = bearing + 115 - 180;
            afterAngle = Quaternion.Euler(28, yaw, 0);
            afterSky = new Material(sky);
            if (afterSky.GetColor("_Bottom_Color").maxColorComponent > Haze.maxColorComponent)
                afterSky.SetColor("_Bottom_Color", Haze);

            var baseline = GameObject.Find("PostFX").GetComponent<Volume>();
            var reference = baseline.profile;
            // The Blackfen arena's profile (A43_Blackfen_Post, 2026-12-05) has no White Balance or Split Toning: skip what is missing.
            if (reference.TryGet<ColorAdjustments>(out var grade))
            { grade.postExposure.Override(.03f); grade.contrast.Override(16); grade.saturation.Override(21); }
            if (reference.TryGet<WhiteBalance>(out var wb)) { wb.temperature.Override(0); wb.tint.Override(0); }
            if (reference.TryGet<SplitToning>(out var split))
            { split.shadows.Override(Color.gray); split.highlights.Override(Color.gray); split.balance.Override(0); }
            if (reference.TryGet<ShadowsMidtonesHighlights>(out var smh))
            { smh.shadows.Override(new Vector4(1,1,1,0)); smh.highlights.Override(new Vector4(1,1,1,0)); }
            if (reference.TryGet<Bloom>(out var bloom))
            { bloom.threshold.Override(1.3f); bloom.intensity.Override(.27f); bloom.scatter.Override(.48f);
              bloom.tint.Override(Color.white); bloom.clamp.Override(5); }
            if (reference.TryGet<Vignette>(out var vignette))
            { vignette.intensity.Override(.18f); vignette.smoothness.Override(.48f); }
            accents = new GameObject("AFTER lighting");
            accents.transform.SetParent(transform);
            accents.layer = baseline.gameObject.layer;
            post = accents.AddComponent<Volume>();
            post.isGlobal = true; post.priority = baseline.priority + 1; post.sharedProfile = afterPost;
            var pools = FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name == "SM_Env_Spirit_Pool_01")
                .OrderBy(t => (t.position - fight).sqrMagnitude).Take(4)
                .OrderByDescending(t => {
                    var r = t.GetComponentInChildren<Renderer>();
                    return r ? r.bounds.size.x * r.bounds.size.z : 0f;
                }).Take(2);
            foreach (var pool in pools)
                Accent("Marsh glow", pool.position + Vector3.up * .6f, new Color(.35f,1,.65f), 3, 9);
            // The road's B_ShackRuin is gone (Blackfen arena, 2026-12-05); the ember sits on the arena's fen-watch hut.
            var ruin = GameObject.Find("Fen-watch hut");
            if (ruin) Accent("Ruin ember", ruin.transform.position + Vector3.up * 1.5f, new Color(1,.55f,.22f), 4, 12);
        }

        void Accent(string title, Vector3 at, Color colour, float intensity, float range)
        {
            var light = new GameObject(title).AddComponent<Light>();
            light.transform.SetParent(accents.transform);
            light.transform.position = at; light.type = LightType.Point;
            light.shadows = LightShadows.None; light.color = colour;
            light.intensity = intensity; light.range = range;
        }

        public void Apply(bool after)
        {
            accents.SetActive(after);
            RenderSettings.skybox = after ? afterSky : beforeSky;
            RenderSettings.ambientMode = after ? AmbientMode.Trilight : ambientMode;
            RenderSettings.ambientSkyColor = after ? new Color(.20f,.36f,.42f) : upper;
            RenderSettings.ambientEquatorColor = after ? new Color(.15f,.26f,.21f) : middle;
            RenderSettings.ambientGroundColor = after ? new Color(.10f,.08f,.05f) : lower;
            RenderSettings.ambientIntensity = after ? 1 : ambientPower;
            RenderSettings.fog = after || fog;
            RenderSettings.fogMode = after ? FogMode.ExponentialSquared : fogMode;
            RenderSettings.fogColor = after ? Haze : fogColour;
            RenderSettings.fogDensity = after ? .012f : density;
            sun.transform.rotation = after ? afterAngle : beforeAngle;
            var output = beforeBake;
            if (after) { output.lightmapBakeType = LightmapBakeType.Realtime; output.isBaked = false; }
            sun.bakingOutput = output;
            sun.color = after ? new Color(1,.76f,.50f) : sunColour;
            sun.intensity = after ? 1.6f : sunPower;
            sun.shadows = after ? LightShadows.Soft : shadows;
            sun.shadowStrength = after ? .85f : shadowPower;
            view.clearFlags = after ? CameraClearFlags.Skybox : clear;
            view.backgroundColor = after ? Haze : background;
            JsonUtility.FromJsonOverwrite(after ? aoAfter : aoBefore, ao);
            DynamicGI.UpdateEnvironment();
        }

        void OnDestroy()
        {
            if (ao && aoBefore != null) JsonUtility.FromJsonOverwrite(aoBefore, ao);
            if (afterSky) Destroy(afterSky);
        }
    }
}
