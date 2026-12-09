using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    /// Battle-only key and top lights follow the camera. Body materials keep their texture-based self-light.
    /// -nobodylight disables this rig for frame-rate comparisons.
    public sealed partial class BodyLight : MonoBehaviour
    {
        public const float Key = 0.75f, Top = 0.45f, Self = 0.08f;
        public const uint BodiesLayer = 1u << 1;
        public static bool Active { get; private set; }
        static readonly bool Off = Environment.GetCommandLineArgs().Contains("-nobodylight");
        static BodyLight inst;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Off || inst) return;
            var go = new GameObject("Body light"); DontDestroyOnLoad(go); inst = go.AddComponent<BodyLight>();
            Debug.Log("[BodyLight] installed: key " + Key + ", top " + Top + ", self-light " + Self + ", edge glow off");
        }

        Light key, top;
        float yaw; bool yawSet;
        Battle battle;
        readonly HashSet<Enemy> seen = new();
        readonly HashSet<Material> glowing = new();
        readonly List<(Material m, Texture map, Color col, bool kw)> restore = new();
        float heroScanAt;

        void Update()
        {
            var bt = Battle.I;
            bool want = bt && bt.isActiveAndEnabled && Hero.I;
            if (want != Active) { if (want) Begin(bt); else End(); }
            if (!Active) return;
            if (bt != battle) { End(); Begin(bt); }
            Aim();
            Enemies();
            if (Time.unscaledTime >= heroScanAt) { heroScanAt = Time.unscaledTime + 0.5f; HeroBodies(); }
        }

        void Begin(Battle bt)
        {
            battle = bt; Active = true; yawSet = false;
            Color tint = Tint(FieldScene());
            key = MakeLight("Body key", tint, Key);
            top = MakeLight("Body top", new Color32(0xDC, 0xE6, 0xFF, 0xFF), Top);
            seen.Clear(); heroScanAt = 0;
        }

        void End()
        {
            Active = false; battle = null;
            if (key) Destroy(key.gameObject); if (top) Destroy(top.gameObject);
            seen.Clear();
        }

        Light MakeLight(string name, Color c, float power)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var l = go.AddComponent<Light>(); l.type = LightType.Directional; l.color = c; l.intensity = power; l.shadows = LightShadows.None;
            l.renderingLayerMask = (int)BodiesLayer;
            var ad = go.GetComponent<UniversalAdditionalLightData>() ?? go.AddComponent<UniversalAdditionalLightData>();
            ad.renderingLayers = BodiesLayer;
            return l;
        }

        void Aim()
        {
            var cam = GM.I ? GM.I.cam : Camera.main; if (!cam) return;
            float want = cam.transform.eulerAngles.y;
            if (!yawSet) { yaw = want; yawSet = true; }
            else yaw = Mathf.LerpAngle(yaw, want, 1f - Mathf.Exp(-Time.unscaledDeltaTime / 0.15f));
            key.transform.rotation = Quaternion.Euler(38f, yaw - 28f, 0f);
            top.transform.rotation = Quaternion.Euler(78f, yaw + 180f, 0f);
        }

        void Enemies()
        {
            foreach (var e in Enemy.All)
            {
                if (!e || seen.Contains(e)) continue;
                // Wait for the normal body materials before applying self-light.
                if (e.Dead || e.state == Enemy.State.Tell || e.flashUntil > Time.time || e.matFlash || e.Frozen || e.rends == null) continue;
                seen.Add(e);
                foreach (var r in e.rends)
                {
                    if (r) r.renderingLayerMask |= BodiesLayer;
                    Glow(r);
                }
                if (e.props != null) foreach (var r in e.props)
                {
                    if (r && (r is SkinnedMeshRenderer || r is MeshRenderer)) r.renderingLayerMask |= BodiesLayer;
                    Glow(r);
                }
            }
            if (seen.Count > Enemy.All.Count + 64) seen.RemoveWhere(e => !e);
        }

        void HeroBodies()
        {
            var h = Hero.I; if (!h) return;
            foreach (var r in h.GetComponentsInChildren<Renderer>())
            {
                if (!(r is SkinnedMeshRenderer || r is MeshRenderer)) continue;
                var m = r.sharedMaterial; if (!m || m.renderQueue >= 3000) continue;   // the hero's own VFX rings and glows stay as they are
                r.renderingLayerMask |= BodiesLayer;
                Glow(r);
            }
        }

        void Glow(Renderer r)
        {
            if (!r) return;
            foreach (var m in r.sharedMaterials)
            {
                if (!m || m.HasProperty("_ColorMap") || glowing.Contains(m) || m.renderQueue >= 3000 || m == Library.FrostSkin || !m.HasProperty("_EmissionColor")) continue;
                glowing.Add(m);
                Color c = m.GetColor("_EmissionColor");
                bool kw = m.IsKeywordEnabled("_EMISSION");
                if (kw && c.maxColorComponent > Self) continue;   // a body with its own stronger glow (the Regent, cracks) keeps it
                Texture tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : m.mainTexture;
                restore.Add((m, m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null, c, kw));
                if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);
                m.SetColor("_EmissionColor", new Color(Self, Self, Self, 1f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.EnableKeyword("_EMISSION");
            }
        }

        void OnDestroy()
        {
            // the editor's play mode must not leave the material assets changed
            foreach (var (m, map, col, kw) in restore)
            {
                if (!m) continue;
                if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", map);
                m.SetColor("_EmissionColor", col);
                if (kw) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
            }
            restore.Clear(); Active = false;
        }

        static string FieldScene()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.name.StartsWith("Battle_")) return s.name; }
            return "";
        }

        /// The body key's colour per field (Fable: coloured, never white).
        public static Color Tint(string scene) => scene switch
        {
            "Battle_ColdHarrow" or "Battle_Blackfen" => new Color32(0xCF, 0xE8, 0xE4, 0xFF),
            "Battle_Rimewatch" or "Battle_PaleKeep" or "Battle_KeepTerrace" => new Color32(0xD6, 0xE2, 0xFF, 0xFF),
            "Battle_RedwaterGate" => new Color32(0xDA, 0xE2, 0xEA, 0xFF),   // steel dusk since the 2026-12-05 arena (was lilac E1D5FA)
            "Battle_RedwaterFord" => new Color32(0xE8, 0xE6, 0xDA, 0xFF),   // pale winter dawn since the 2026-12-05 arena (was the lilac default)
            "Battle_VesperAbbey" => new Color32(0xF6, 0xE2, 0xC8, 0xFF),   // warm candle-bone since the 2026-12-05 arena (was lilac E6DCF2)
            "Battle_GallowsHeath" => new Color32(0xFF, 0xE6, 0xBE, 0xFF),
            "Battle_Scorchmoor" => new Color32(0xF5, 0xE9, 0xD6, 0xFF),
            "Battle_Cinderwick" or "Battle_CinderSeat" => new Color32(0xFF, 0xDC, 0xC0, 0xFF),
            "Battle_Ironmaw" => new Color32(0xFF, 0xE4, 0xC0, 0xFF),        // brass lantern (2026-12-05)
            "Battle_Thornwald" => new Color32(0xFF, 0xE0, 0xB8, 0xFF),      // amber lantern (2026-12-05)
            "Battle_ChainedRing" => new Color32(0xEE, 0xEA, 0xD0, 0xFF),    // sulphur-white, no orange (2026-12-05)
            _ => new Color32(0xE2, 0xE0, 0xF0, 0xFF),
        };
    }
}
