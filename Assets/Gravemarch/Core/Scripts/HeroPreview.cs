using UnityEngine;
using UnityEngine.Rendering.Universal;
using Gravemarch.FX;

namespace Gravemarch.Core
{
    /// The hero-creation preview: the Sidekick body on a small lit stage far from the map, rendered by its own
    /// camera into GameState.HeroPreviewRT (portrait, transparent background). The UI shows the texture.
    public class HeroPreview : MonoBehaviour
    {
        public HeroBody body;
        public Camera cam;
        bool customDress;
        float spin;
        RenderTexture statsTarget;
        RuneBladeGlow menuBlade;
        KnightLooks.Set menuStaff;
        public static readonly Vector3 Stage = new(4000f, 0f, 4000f);

        public bool rotating = true;

        public static HeroPreview Create(HeroLook look, RenderTexture portrait = null, float stageOffset = 0) => Create(look, false, portrait, stageOffset);

        internal static HeroPreview CreateStats(HeroLook look) => Create(look, true, null, 0);

        static HeroPreview Create(HeroLook look, bool stats, RenderTexture portrait, float stageOffset)
        {
            var root = new GameObject(stats ? "[StatsHeroPreview]" : "[HeroPreview]");
            root.transform.position = (stats ? Stage + Vector3.down * 2000 : Stage) + Vector3.right * stageOffset;
            var p = root.AddComponent<HeroPreview>();
            if (stats)
                p.statsTarget = new RenderTexture(330, 630, 24, RenderTextureFormat.ARGB32)
                    { name = "Stats hero", antiAliasing = 4 };
            else if (!portrait && !GameState.HeroPreviewRT)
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
            p.cam.fieldOfView = 25.5f;
            p.cam.nearClipPlane = .1f;
            p.cam.farClipPlane = 30f;
            p.cam.targetTexture = stats ? p.statsTarget : portrait ? portrait : GameState.HeroPreviewRT;
            camGo.transform.localPosition = new Vector3(0f, 1.25f, 5.6f);
            camGo.transform.LookAt(root.transform.position + Vector3.up * 0.97f);
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            Light(root.transform, new Vector3(1.7f, 2.4f, 2.2f), new Color32(255, 226, 190, 255), 16f, 7f);
            Light(root.transform, new Vector3(-1.65f, 1.8f, -1.4f), new Color32(150, 190, 255, 255), 16f, 7f);
            Light(root.transform, new Vector3(-1.5f, .65f, 1.9f), new Color32(230, 219, 203, 255), 6f, 6f);
            p.customDress = portrait != null;
            p.Rebuild(look);
            if (stats)
            {
                p.cam.orthographic = true;
                p.cam.orthographicSize = 1.42f;
                p.body.transform.localRotation = Quaternion.Euler(0, -22f, 0);
                p.FitStats();
            }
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
                if (!customDress) GM.DressBody(body);
            }
            else body.Apply(look);
            body.SetLayer(8);
        }

        internal void DressForMenu(bool sorcerer, int index, DomainRune first, DomainRune second)
        {
            // Setups (A2 seam, B3 fills): the march's setup look when its whole banner is full; else the Lord look.
            string hero = sorcerer ? DeedsCatalogue.Sorcerer : DeedsCatalogue.Knight;
            bool setupLook = SetupLooks.Resolve(body, hero, Setups.CurrentId, menu: true);
            if (sorcerer)
            {
                menuStaff = setupLook ? SetupLooks.Staff(hero, Setups.CurrentId) ?? SorcererCatalogue.Current.looks[index]
                    : SorcererCatalogue.Current.looks[index];
                if (!setupLook) body.DressSorcerer(index, first, second, preview: true);
                body.anim.SetStance(Library.AnimClip("s_idle_cast"), null);
                HeroBody.AnimateStaffPreview(body.Held);
            }
            else
            {
                if (!setupLook) KnightLooks.Dress(body, index);
                body.anim.SetStance(Library.AnimClip("l_idle"), null);
                if (body.Held && RuneBladeGlow.Blade.Measure(body.Held, body.rightHand.position, out var shape))
                {
                    menuBlade = body.Held.GetComponent<RuneBladeGlow>();
                    if (!menuBlade) menuBlade = body.Held.AddComponent<RuneBladeGlow>();
                    menuBlade.SetPreviewBlade(body.Held, shape);
                    menuBlade.SetRunes(first, second, RuneBladeGlow.Change.Preview, 0);
                }
            }
            body.anim.EvaluateNow(0);
            if (menuStaff != null) body.SeatStaff(menuStaff);
            body.SetLayer(8);
            cam.allowHDR = false;
        }

        /// Deeds + Setups A7: the reward screen's setup look (its DEEDS DONE page and its New look page). As DressForMenu,
        /// then this setup's own look over it (SetupLooks.DressPreview, the Lord look's weapon kept), worn or not yet.
        /// False when the setup has no look built (the Lord look stays).
        internal bool DressForSetup(bool sorcerer, int index, string setupId, DomainRune first, DomainRune second)
        {
            DressForMenu(sorcerer, index, first, second);
            string hero = sorcerer ? DeedsCatalogue.Sorcerer : DeedsCatalogue.Knight;
            if (!SetupLooks.DressPreview(body, hero, setupId, index)) return false;
            if (sorcerer)
            {
                menuStaff = SetupLooks.Staff(hero, setupId) ?? menuStaff;
                body.anim.SetStance(Library.AnimClip("s_idle_cast"), null);
            }
            else body.anim.SetStance(Library.AnimClip("l_idle"), null);
            body.anim.EvaluateNow(0);
            if (menuStaff != null) body.SeatStaff(menuStaff);
            body.SetLayer(8);
            return true;
        }

        void LateUpdate()
        {
            if (menuStaff != null) body.SeatStaff(menuStaff);
            if (menuBlade) menuBlade.Draw(cam);
        }

        void FitStats()
        {
            // Frame the actual body and weapon in the narrow portrait.
            var bounds = new Bounds();
            bool found = false;
            foreach (var renderer in body.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || renderer is ParticleSystemRenderer) continue;
                if (!found) { bounds = renderer.bounds; found = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            if (!found) return;
            Vector3 right = cam.transform.right, up = cam.transform.up, size = bounds.extents;
            float halfWidth = Mathf.Abs(right.x) * size.x + Mathf.Abs(right.y) * size.y + Mathf.Abs(right.z) * size.z;
            float halfHeight = Mathf.Abs(up.x) * size.x + Mathf.Abs(up.y) * size.y + Mathf.Abs(up.z) * size.z;
            cam.orthographicSize = .77f * Mathf.Max(halfHeight / .87f, halfWidth / (.86f * statsTarget.width / statsTarget.height));
            cam.transform.position = bounds.center - cam.transform.forward * 5.6f;
        }

        void Update()
        {
            if (statsTarget) return;
            // a slow turntable so the player sees the body from every side
            if (!rotating) return;
            spin += Time.unscaledDeltaTime * 14f;
            if (body) body.transform.localRotation = Quaternion.Euler(0, 15f + Mathf.Sin(spin * Mathf.Deg2Rad) * 35f, 0);
        }

        void OnDestroy()
        {
            if (cam) cam.targetTexture = null;
            if (!statsTarget) return;
            statsTarget.Release();
            Destroy(statsTarget);
        }
    }
}
