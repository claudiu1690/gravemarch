using UnityEngine;

namespace Gravemarch.Core
{
    /// The hero-creation preview: the Sidekick body on a small lit stage far from the map, rendered by its own
    /// camera into GameState.HeroPreviewRT (portrait, transparent background). The UI shows the texture.
    public class HeroPreview : MonoBehaviour
    {
        public HeroBody body;
        public Camera cam;
        float spin;
        public static readonly Vector3 Stage = new(4000f, 0f, 4000f);

        public static HeroPreview Create(HeroLook look)
        {
            var root = new GameObject("[HeroPreview]");
            root.transform.position = Stage;
            var p = root.AddComponent<HeroPreview>();
            if (!GameState.HeroPreviewRT)
            {
                // the UI's frame opening is ~1070 x 920 canvas units (aspect 1.16): render at that size and aspect
                GameState.HeroPreviewRT = new RenderTexture(1070, 920, 24, RenderTextureFormat.ARGB32) { name = "HeroPreviewRT", antiAliasing = 4 };
                GameState.HeroPreviewRT.Create();
            }
            var camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(root.transform, false);
            p.cam = camGo.AddComponent<Camera>();
            p.cam.clearFlags = CameraClearFlags.SolidColor;
            p.cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            p.cam.cullingMask = 1 << 8;
            p.cam.fieldOfView = 23.5f;   // vertical FOV at 5.6 m shows ~2.33 m: the clothed body (~1.9 m with hair) fills ~80% of the height p.cam.nearClipPlane = 0.1f; p.cam.farClipPlane = 30f;
            p.cam.targetTexture = GameState.HeroPreviewRT;
            camGo.transform.localPosition = new Vector3(0f, 1.25f, 5.6f);
            camGo.transform.LookAt(root.transform.position + Vector3.up * 0.97f);
            var data = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            Light(root.transform, new Vector3(2.2f, 2.6f, 2.6f), new Color(1f, 0.78f, 0.55f), 9f, 7f);      // warm key
            Light(root.transform, new Vector3(-2.4f, 2.2f, -1.8f), new Color(0.45f, 0.6f, 1f), 7f, 7f);     // cold rim
            Light(root.transform, new Vector3(-1.5f, 0.6f, 2.5f), new Color(0.9f, 0.5f, 0.35f), 2.2f, 5f);  // low fill
            p.Rebuild(look);
            return p;
        }

        static void Light(Transform parent, Vector3 pos, Color c, float intensity, float range)
        {
            var g = new GameObject("PreviewLight");
            g.transform.SetParent(parent, false); g.transform.localPosition = pos;
            var l = g.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            l.cullingMask = 1 << 8;
        }

        public void Rebuild(HeroLook look)
        {
            if (!body)
            {
                body = HeroBody.Create(transform, look, 8, true);
                body.transform.localRotation = Quaternion.Euler(0, 15f, 0);
                var idle = Library.AnimClip("h_idle_plain") ?? Library.AnimClip("h_idle");
                body.anim.Init(idle, null, null, 1, 1, null);
                GM.DressBody(body);
            }
            else body.Apply(look);
            body.SetLayer(8);
        }

        void Update()
        {
            // a slow turntable so the player sees the body from every side
            spin += Time.unscaledDeltaTime * 14f;
            if (body) body.transform.localRotation = Quaternion.Euler(0, 15f + Mathf.Sin(spin * Mathf.Deg2Rad) * 35f, 0);
        }

        void OnDestroy() { if (cam) cam.targetTexture = null; }
    }
}
