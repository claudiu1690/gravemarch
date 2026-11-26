using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    /// Round 36 (owner note 5, the owner's pick "A+B" from docs/briefs/r36_lighting_options.md): the hero and every enemy
    /// are lit so the side the camera sees is never black, without changing the approved scenery by one pixel.
    ///  - Two unshadowed directional lights that only reach bodies (URP rendering layer 1), turning with the camera:
    ///    key 0.75 (pitch 38, camera yaw - 28, the field's tint) and top 0.45 (pitch 78, camera yaw + 180, #DCE6FF).
    ///  - Self-light: each body material glows with its own texture at 0.08 (emission map = base map).
    ///  - Edge glow: an additive fresnel pass, pow(1 - N.V, 3) * 0.9, hero #FFE2B0, Pale Court #BFEFD8, Cinder Host #FFB98A
    ///    (never red or magenta), drawn by BodyRimFeature for renderers on rendering layers 5/6/7; plain horde bodies only
    ///    within 25 m of the hero (red-ranked always). A dying enemy loses its
    ///    edge glow at once so the death fade stays clean; hit flash, frost and the attack tell use their own materials.
    /// Self-installing: active whenever a battle runs (every battlefield, the Arena, the Pale Keep). -nobodylight turns
    /// it off (frame-rate A/B only). Nothing in Enemy, Horde or the scenes is edited; the pipeline asset is changed in memory.
    public sealed class BodyLight : MonoBehaviour
    {
        public const float Key = 0.75f, Top = 0.45f, Self = 0.08f, RimStrength = 0.9f, RimPower = 3f;
        public const uint BodiesLayer = 1u << 1, RimRegent = 1u << 3, RimBoss = 1u << 4, RimHero = 1u << 5, RimPale = 1u << 6, RimHost = 1u << 7;
        /// Bosses and Lords (rank 4) get their own softer pale-gold edge: the Pale Court mint read the Regent's ivory plate as teal (owner rejects a teal Regent).
        public const float BossRimStrength = 0.55f;
        /// The Regent (the owner's blackened king: soot plate, violet-black cape) gets a cool pale violet edge so the dark plate reads;
        /// hue about 250, well away from the enrage magenta (about 300). Other bosses and Lords keep the pale gold.
        public const float RegentRimStrength = 0.5f;
        public static readonly Color HeroRim = new Color32(0xFF, 0xE2, 0xB0, 0xFF), PaleRim = new Color32(0xBF, 0xEF, 0xD8, 0xFF), HostRim = new Color32(0xFF, 0xB9, 0x8A, 0xFF), BossRim = new Color32(0xF2, 0xE2, 0xB8, 0xFF), RegentRim = new Color32(0xB8, 0xA8, 0xF0, 0xFF);
        public static bool Active { get; private set; }
        static readonly bool Off = Environment.GetCommandLineArgs().Contains("-nobodylight");
        static BodyLight inst;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Off || inst) return;
            var go = new GameObject("Body light"); DontDestroyOnLoad(go); inst = go.AddComponent<BodyLight>();
            Debug.Log("[BodyLight] installed: key " + Key + ", top " + Top + ", self-light " + Self + ", edge glow " + RimStrength);
        }

        Light key, top;
        float yaw; bool yawSet;
        Battle battle;
        readonly Dictionary<Enemy, bool> enemies = new();
        readonly HashSet<Material> glowing = new();
        readonly List<(Material m, Texture map, Color col, bool kw)> restore = new();
        readonly List<Renderer> heroRends = new();
        float heroScanAt;
        readonly List<Enemy> gone = new();

        void Update()
        {
            var bt = Battle.I;
            bool want = bt && bt.isActiveAndEnabled && Hero.I;
            if (want != Active) { if (want) Begin(bt); else End(); }
            if (!Active) return;
            if (bt != battle) { End(); Begin(bt); }
            Aim();
            Enemies(bt);
            if (Time.unscaledTime >= heroScanAt) { heroScanAt = Time.unscaledTime + 0.5f; HeroBodies(); }
        }

        void Begin(Battle bt)
        {
            battle = bt; Active = true; yawSet = false;
            BodyRimFeature.Ensure();
            Color tint = Tint(FieldScene());
            key = MakeLight("Body key", tint, Key);
            top = MakeLight("Body top", new Color32(0xDC, 0xE6, 0xFF, 0xFF), Top);
            enemies.Clear(); seen.Clear(); heroRends.Clear(); heroScanAt = 0;
        }

        void End()
        {
            Active = false; battle = null;
            if (key) Destroy(key.gameObject); if (top) Destroy(top.gameObject);
            enemies.Clear(); seen.Clear(); heroRends.Clear();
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

        /// Edge glow budget (lead, round 36): plain horde bodies only carry it within ~25 m of the camera's focus (the hero);
        /// elites, captains, bosses, Lords and the Warden (any red rank) always do. 24/26 m hysteresis so it never flickers.
        public const float RimNear = 24f, RimFar = 26f;
        readonly HashSet<Enemy> seen = new();

        void Enemies(Battle bt)
        {
            uint rim = bt.Host ? RimHost : RimPale;
            Vector3 focus = Hero.I ? Hero.I.transform.position : Vector3.zero;
            foreach (var e in Enemy.All)
            {
                if (!e) continue;
                bool alive = !e.Dead;
                if (!seen.Contains(e))
                {
                    // first sight: only in its own colours (not mid-tell, flash, fade or frost), so the self-light is set on the right material
                    if (!alive || e.state == Enemy.State.Tell || e.flashUntil > Time.time || e.matFlash || e.Frozen || e.rends == null) continue;
                    seen.Add(e);
                    foreach (var r in e.rends) Glow(r);
                    if (e.props != null) foreach (var r in e.props) Glow(r);
                    enemies[e] = false; Mark(e, 0u);
                }
                bool on = enemies[e];
                // no edge glow on a body that is down: the rim pass ignores the death fade and the Regent's dust-skin dissolve,
                // so it would draw the whole silhouette as a pale ghost (the Regent is not "Dead" while his ending plays)
                bool want = alive && e.hp > 0f && !(RegentEnding.Active && e.Rank >= 4);
                if (want && e.Rank == 0)
                {
                    float d2 = (e.Pos - focus).sqrMagnitude;
                    want = on ? d2 < RimFar * RimFar : d2 < RimNear * RimNear;
                }
                if (want == on) continue;
                Mark(e, want ? (e.kind != null && (e.kind.id == "regent" || e.kind.id == "colossus") ? RimRegent : e.Rank >= 4 ? RimBoss : rim) : 0u); enemies[e] = want;   // also: a dying body loses its glow at once, a pooled one gets it back
            }
            if (seen.Count > Enemy.All.Count + 64)
            {
                gone.Clear(); foreach (var k in seen) if (!k) gone.Add(k);
                foreach (var k in gone) { seen.Remove(k); enemies.Remove(k); }
            }
        }

        static void Mark(Enemy e, uint rim)
        {
            const uint clear = ~(RimHero | RimPale | RimHost | RimBoss | RimRegent);
            if (e.rends != null) foreach (var r in e.rends) if (r) r.renderingLayerMask = (r.renderingLayerMask & clear) | BodiesLayer | rim;
            if (e.props != null) foreach (var r in e.props) if (r && (r is SkinnedMeshRenderer || r is MeshRenderer)) r.renderingLayerMask = (r.renderingLayerMask & clear) | BodiesLayer | rim;
        }

        void HeroBodies()
        {
            var h = Hero.I; if (!h) return;
            heroRends.Clear();
            foreach (var r in h.GetComponentsInChildren<Renderer>())
            {
                if (!(r is SkinnedMeshRenderer || r is MeshRenderer)) continue;
                var m = r.sharedMaterial; if (!m || m.renderQueue >= 3000) continue;   // the hero's own VFX rings and glows stay as they are
                heroRends.Add(r);
                r.renderingLayerMask = (r.renderingLayerMask & ~(RimPale | RimHost | RimBoss | RimRegent)) | BodiesLayer | RimHero;
                Glow(r);
            }
        }

        void Glow(Renderer r)
        {
            if (!r) return;
            foreach (var m in r.sharedMaterials)
            {
                if (!m || glowing.Contains(m) || m.renderQueue >= 3000 || m == Library.FrostSkin || !m.HasProperty("_EmissionColor")) continue;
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
            BodyRimFeature.Remove();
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
            "Battle_VesperAbbey" => new Color32(0xE6, 0xDC, 0xF2, 0xFF),
            "Battle_GallowsHeath" => new Color32(0xFF, 0xE6, 0xBE, 0xFF),
            "Battle_Cinderwick" or "Battle_CinderSeat" => new Color32(0xFF, 0xDC, 0xC0, 0xFF),
            _ => new Color32(0xE2, 0xE0, 0xF0, 0xFF),
        };
    }

    /// The edge glow pass: bodies on rendering layers 5/6/7 drawn again with the additive R36BodyRim shader, after the
    /// skybox (before transparents, so smoke and spell effects still cover them). Added to the active URP renderer in memory.
    public sealed class BodyRimFeature : ScriptableRendererFeature
    {
        static BodyRimFeature added; static ScriptableRendererData addedTo;
        RimPass pass;

        public static void Ensure()
        {
            if (added) return;
            var urp = (QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            if (!urp) return;
            var f = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var list = f?.GetValue(urp) as ScriptableRendererData[];
            var data = list != null && list.Length > 0 ? list[0] : null;
            if (!data) { Debug.LogWarning("[BodyLight] no URP renderer data: edge glow off"); return; }
            var feat = CreateInstance<BodyRimFeature>(); feat.name = "Body edge glow (runtime)";
            data.rendererFeatures.Add(feat); data.SetDirty();
            added = feat; addedTo = data;
        }

        public static void Remove()
        {
            if (!added || !addedTo) return;
            addedTo.rendererFeatures.Remove(added); addedTo.SetDirty();
            Destroy(added); added = null; addedTo = null;
        }

        public override void Create() { pass = new RimPass(); }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!BodyLight.Active || renderingData.cameraData.cameraType != CameraType.Game) return;
            if (pass.Ready) renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) { pass?.Dispose(); }

        sealed class RimPass : ScriptableRenderPass
        {
            readonly Material hero, pale, host, boss, regent;
            static readonly ShaderTagId[] Tags = { new("UniversalForward"), new("UniversalForwardOnly"), new("SRPDefaultUnlit") };
            internal bool Ready => hero;

            internal RimPass()
            {
                renderPassEvent = RenderPassEvent.AfterRenderingSkybox;
                var sh = Resources.Load<Shader>("R36BodyRim");
                if (!sh) { Debug.LogWarning("[BodyLight] R36BodyRim shader missing: edge glow off"); return; }
                Material M(Color c, float strength) { var m = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; m.SetColor("_RimColor", c); m.SetFloat("_Power", BodyLight.RimPower); m.SetFloat("_Strength", strength); return m; }
                hero = M(BodyLight.HeroRim, BodyLight.RimStrength); pale = M(BodyLight.PaleRim, BodyLight.RimStrength); host = M(BodyLight.HostRim, BodyLight.RimStrength); boss = M(BodyLight.BossRim, BodyLight.BossRimStrength); regent = M(BodyLight.RegentRim, BodyLight.RegentRimStrength);
            }

            internal void Dispose() { foreach (var m in new[] { hero, pale, host, boss, regent }) if (m) CoreUtils.Destroy(m); }

            class PassData { internal RendererListHandle a, b, c, d, e; }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var rd = frameData.Get<UniversalRenderingData>();
                var cd = frameData.Get<UniversalCameraData>();
                var ld = frameData.Get<UniversalLightData>();
                var res = frameData.Get<UniversalResourceData>();
                RendererListHandle List(Material m, uint layer)
                {
                    var ds = RenderingUtils.CreateDrawingSettings(new List<ShaderTagId>(Tags), rd, cd, ld, SortingCriteria.CommonOpaque);
                    ds.overrideMaterial = m; ds.overrideMaterialPassIndex = 0;
                    var fs = new FilteringSettings(RenderQueueRange.opaque, ~0, layer);
                    return renderGraph.CreateRendererList(new RendererListParams(rd.cullResults, ds, fs));
                }
                using var builder = renderGraph.AddRasterRenderPass<PassData>("Body edge glow", out var data);
                data.a = List(hero, BodyLight.RimHero); data.b = List(pale, BodyLight.RimPale); data.c = List(host, BodyLight.RimHost); data.d = List(boss, BodyLight.RimBoss); data.e = List(regent, BodyLight.RimRegent);
                builder.UseRendererList(data.a); builder.UseRendererList(data.b); builder.UseRendererList(data.c); builder.UseRendererList(data.d); builder.UseRendererList(data.e);
                builder.SetRenderAttachment(res.activeColorTexture, 0);
                builder.SetRenderAttachmentDepth(res.activeDepthTexture, AccessFlags.Read);
                builder.SetRenderFunc((PassData d, RasterGraphContext ctx) =>
                {
                    ctx.cmd.DrawRendererList(d.a); ctx.cmd.DrawRendererList(d.b); ctx.cmd.DrawRendererList(d.c); ctx.cmd.DrawRendererList(d.d); ctx.cmd.DrawRendererList(d.e);
                });
            }
        }
    }
}
