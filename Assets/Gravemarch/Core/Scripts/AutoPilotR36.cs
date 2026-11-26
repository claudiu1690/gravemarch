using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    /// Round 36 (Core A, owner note 5, Fable's docs/briefs/r36_lighting_options.md): the body-lighting comparison, test runs only.
    ///   -lightshots <s>   at <s> battle seconds (once 15+ enemies are within 18 m and a red-ranked one within 16 m; a captain
    ///                     is spawned if none came by <s>+15) the game is paused (timeScale 0) and the same moment is captured
    ///                     with each option: now, a, b, c, ab, from the high camera and the third-person camera:
    ///                     36L_<cam>_<opt>.png (as the player sees it) and 36L_<cam>_<opt>_nohud.png (HUD off, for the
    ///                     measurements), plus 36L_<cam>_mask_hero.png / _mask_enemies.png (those bodies drawn only into the
    ///                     shadow map, so a diff against "now" finds their pixels). Then the game quits. Nothing changes on disk.
    ///   Options: A = two body-only directionals (rendering layer 1) turning with the camera, key 0.95 + top 0.55;
    ///   B = body self-light (emission = own texture, 0.16, hero 0.13) + edge glow (R36BodyRim pass);
    ///   C = each field's post retuned (+0.35 EV, contrast 8, lifted shadows, bloom threshold +0.25), SSAO 0.6, fill 0.60;
    ///   AB = A at key 0.75 / top 0.45 + self-light 0.08 (Fable's pick).
    public partial class AutoPilot
    {
        static readonly string[] R36Args = Environment.GetCommandLineArgs();
        static readonly float LightShotsAt = Array.IndexOf(R36Args, "-lightshots") is int li && li >= 0 && li + 1 < R36Args.Length &&
            float.TryParse(R36Args[li + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lv) ? lv : -1f;
        bool r36LightStarted;
        const int BodiesLayer = 1 << 1;   // URP rendering layer 1, "Bodies"

        float r36ReadyAt = -1f;
        void R36Tick(Battle bt, Hero hero)
        {
            if (LightShotsAt <= 0 || r36LightStarted || !bt || !hero) return;
            if (bt.time >= LightShotsAt - 6f) Hero.ClipInvulnerable = true;
            if (bt.time < LightShotsAt || GameState.Flow != FlowState.Battle) return;
            // not inside a March ambush (its ward wall fills the low camera), unless 30 s pass
            bool ambush = (GameState.ObjectiveText ?? "").ToUpperInvariant().Contains("AMBUSH");
            if (ambush && bt.time < LightShotsAt + 30f) return;
            Vector3 hp = hero.transform.position;
            if (r36ReadyAt < 0)
            {
                // the same composition on every field: 20+ ordinary enemies within 12 m and one red-ranked one close by
                Vector3 f = hero.transform.forward; f.y = 0; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
                int near = Enemy.All.Count(e => e && !e.Dead && e.state != Enemy.State.Rising && (e.Pos - hp).sqrMagnitude < 12f * 12f);
                bool rankNear = Enemy.All.Any(e => e && !e.Dead && e.Rank > 0 && (e.Pos - hp).sqrMagnitude < 12f * 12f);
                int added = 0;
                if (Horde.I != null)
                {
                    if (!rankNear)
                    {
                        Vector3 p = hp + f * 6f; if (NavGrid.I != null && NavGrid.I.Snap(p, 5f, out var sp)) p = sp; p.y = Horde.GroundY(p, hp.y);
                        if (Horde.I.Spawn(bt.kCaptain, p, Quaternion.LookRotation(-f), false, 50f, 0.01f)) added++;
                    }
                    for (int i = 0; near + i < 22 && i < 30; i++)
                    {
                        float a = (i * 137.5f) * Mathf.Deg2Rad; Vector3 p = hp + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (5f + (i % 4) * 1.8f);
                        if (NavGrid.I != null && NavGrid.I.Snap(p, 4f, out var sp)) p = sp; p.y = Horde.GroundY(p, hp.y);
                        if (Horde.I.Spawn(bt.kHorde, p, Quaternion.LookRotation(Flat(hp - p)), false, 50f, 0.01f)) added++;
                    }
                }
                Note($"-lightshots at {bt.time:0} s: {near} enemies within 12 m, red-ranked near: {rankNear}; added {added} for the composition (ambush {ambush})");
                r36ReadyAt = Time.time + 2.5f;
                return;
            }
            if (Time.time < r36ReadyAt) return;
            r36LightStarted = true;
            var rank = Enemy.All.Where(e => e && !e.Dead && e.Rank > 0).OrderBy(e => (e.Pos - hp).sqrMagnitude).FirstOrDefault();
            StartCoroutine(R36Light(bt, hero, rank));
        }

        static string FieldScene()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.name.StartsWith("Battle_")) return s.name; }
            return "";
        }

        static Color KeyTint(string scene) => scene switch
        {
            "Battle_ColdHarrow" or "Battle_Blackfen" => Hex36("CFE8E4"),
            "Battle_Rimewatch" or "Battle_PaleKeep" or "Battle_KeepTerrace" => Hex36("D6E2FF"),
            "Battle_VesperAbbey" => Hex36("E6DCF2"),
            "Battle_GallowsHeath" => Hex36("FFE6BE"),
            "Battle_Cinderwick" or "Battle_CinderSeat" => Hex36("FFDCC0"),
            "Battle_RedwaterFord" => Hex36("E2E0F0"),
            _ => Hex36("E2E0F0"),
        };
        static Color Hex36(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        // ------------------------------------------------------------------ the bodies
        List<Renderer> heroBodies = new(), enemyBodies = new();
        void R36CollectBodies(Hero hero)
        {
            heroBodies = hero.GetComponentsInChildren<Renderer>(true).Where(r => r is SkinnedMeshRenderer || r is MeshRenderer).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToList();
            enemyBodies = new List<Renderer>();
            foreach (var e in Enemy.All)
            {
                if (!e || e.Dead) continue;
                if (e.rends != null) enemyBodies.AddRange(e.rends.Where(r => r));
                if (e.props != null) enemyBodies.AddRange(e.props.Where(r => r && (r is SkinnedMeshRenderer || r is MeshRenderer)));
            }
        }

        // ------------------------------------------------------------------ option A: body lights
        readonly List<Light> bodyLights = new();
        void BodyLightsOn(float key, float top, Color tint, float camYaw)
        {
            foreach (var r in heroBodies.Concat(enemyBodies)) if (r) r.renderingLayerMask |= (uint)BodiesLayer;
            Light Make(string name, Vector3 euler, Color c, float power)
            {
                var go = new GameObject(name); go.transform.rotation = Quaternion.Euler(euler);
                var l = go.AddComponent<Light>(); l.type = LightType.Directional; l.color = c; l.intensity = power; l.shadows = LightShadows.None;
                l.renderingLayerMask = BodiesLayer;
                var ad = go.GetComponent<UniversalAdditionalLightData>() ?? go.AddComponent<UniversalAdditionalLightData>();
                ad.renderingLayers = (uint)BodiesLayer;
                bodyLights.Add(l); return l;
            }
            Make("R36 Body key", new Vector3(38f, camYaw - 28f, 0), tint, key);
            Make("R36 Body top", new Vector3(78f, camYaw + 180f, 0), Hex36("DCE6FF"), top);
        }
        void BodyLightsOff() { foreach (var l in bodyLights) if (l) Destroy(l.gameObject); bodyLights.Clear(); }

        // ------------------------------------------------------------------ option B: self-light (+ rim)
        readonly Dictionary<Material, (Texture map, Color col, bool kw, MaterialGlobalIlluminationFlags gi)> savedMats = new();
        readonly Dictionary<Renderer, Material[]> savedSlots = new();
        Material rimHero, rimEnemy;
        void SelfLight(float enemyAmount, float heroAmount)
        {
            void Glow(Renderer r, float amount)
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (!m || savedMats.ContainsKey(m) || !m.HasProperty("_EmissionColor")) continue;
                    savedMats[m] = (m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null, m.GetColor("_EmissionColor"), m.IsKeywordEnabled("_EMISSION"), m.globalIlluminationFlags);
                    var tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : m.mainTexture;
                    if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);
                    m.SetColor("_EmissionColor", new Color(amount, amount, amount, 1f));
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    m.EnableKeyword("_EMISSION");
                }
            }
            foreach (var r in heroBodies) if (r) Glow(r, heroAmount);
            foreach (var r in enemyBodies) if (r) Glow(r, enemyAmount);
        }
        void Rim(bool host)
        {
            var sh = Resources.Load<Shader>("R36BodyRim");
            if (!sh) { Note("R36BodyRim shader not found: option B without the edge glow"); return; }
            rimHero ??= new Material(sh); rimHero.SetColor("_RimColor", Hex36("FFE2B0"));
            rimEnemy ??= new Material(sh); rimEnemy.SetColor("_RimColor", host ? Hex36("FFB98A") : Hex36("BFEFD8"));
            foreach (var r in heroBodies) AddSlot(r, rimHero);
            foreach (var r in enemyBodies) AddSlot(r, rimEnemy);
            void AddSlot(Renderer r, Material m)
            {
                if (!r || savedSlots.ContainsKey(r)) return;
                var s = r.sharedMaterials; savedSlots[r] = s;
                r.sharedMaterials = s.Append(m).ToArray();
            }
        }
        void SelfLightOff()
        {
            foreach (var kv in savedMats)
            {
                var m = kv.Key; if (!m) continue;
                if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", kv.Value.map);
                m.SetColor("_EmissionColor", kv.Value.col); m.globalIlluminationFlags = kv.Value.gi;
                if (kv.Value.kw) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
            }
            savedMats.Clear();
            foreach (var kv in savedSlots) if (kv.Key) kv.Key.sharedMaterials = kv.Value;
            savedSlots.Clear();
        }

        // ------------------------------------------------------------------ option C: the whole picture
        readonly List<Action> undoC = new();
        void OptionC()
        {
            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (!v || !v.isActiveAndEnabled || !v.sharedProfile || v.gameObject.scene.name != FieldScene()) continue;
                var prof = v.sharedProfile;
                if (prof.TryGet(out ColorAdjustments ca))
                {
                    bool eo = ca.postExposure.overrideState, co = ca.contrast.overrideState; float e0 = ca.postExposure.value, c0 = ca.contrast.value;
                    ca.postExposure.Override(e0 + 0.35f); ca.contrast.Override(8f);
                    undoC.Add(() => { ca.postExposure.value = e0; ca.postExposure.overrideState = eo; ca.contrast.value = c0; ca.contrast.overrideState = co; });
                    Note($"C: {prof.name} exposure {e0:0.00} -> {e0 + 0.35f:0.00}, contrast {c0:0} -> 8");
                }
                if (prof.TryGet(out Bloom bl))
                {
                    bool o = bl.threshold.overrideState; float t0 = bl.threshold.value;
                    bl.threshold.Override(t0 + 0.25f);
                    undoC.Add(() => { bl.threshold.value = t0; bl.threshold.overrideState = o; });
                }
                bool added = false;
                if (!prof.TryGet(out ShadowsMidtonesHighlights smh)) { smh = prof.Add<ShadowsMidtonesHighlights>(); added = true; }
                bool so = smh.shadows.overrideState; Vector4 s0 = smh.shadows.value;
                smh.shadows.Override(new Vector4(1.00f, 1.02f, 1.08f, 0.10f));
                undoC.Add(() => { if (added) prof.Remove<ShadowsMidtonesHighlights>(); else { smh.shadows.value = s0; smh.shadows.overrideState = so; } });
            }
            // SSAO: PC_Renderer's feature (in memory only)
            try
            {
                var urp = (QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
                var list = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(urp) as ScriptableRendererData[];
                foreach (var data in list ?? new ScriptableRendererData[0])
                    foreach (var f in data ? data.rendererFeatures : new List<ScriptableRendererFeature>())
                    {
                        if (!f || f.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                        var sf = f.GetType().GetField("m_Settings", BindingFlags.NonPublic | BindingFlags.Instance);
                        var settings = sf?.GetValue(f); var inf = settings?.GetType().GetField("Intensity", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        if (inf == null) { Note("C: SSAO intensity field not found"); continue; }
                        float i0 = (float)inf.GetValue(settings);
                        inf.SetValue(settings, 0.6f);
                        undoC.Add(() => inf.SetValue(settings, i0));
                        Note($"C: SSAO intensity {i0:0.00} -> 0.60 ({data.name})");
                    }
            }
            catch (Exception ex) { Note("C: SSAO not changed: " + ex.Message); }
            // the fill: the field's dimmest enabled directional that is not the key (the sun)
            var dirs = FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l && l.enabled && l.type == LightType.Directional && l.gameObject.scene.name == FieldScene()).ToList();
            Note("C: field directionals: " + string.Join(", ", dirs.Select(l => $"{l.name} {l.intensity:0.00}{(l == RenderSettings.sun ? " (sun)" : "")}")));
            var fill = dirs.Where(l => l != RenderSettings.sun && !bodyLights.Contains(l)).OrderBy(l => l.intensity).FirstOrDefault();
            if (fill) { float f0 = fill.intensity; fill.intensity = 0.60f; undoC.Add(() => fill.intensity = f0); Note($"C: fill {fill.name} {f0:0.00} -> 0.60"); }
            else Note("C: no fill directional found");
        }
        void OptionCOff() { for (int i = undoC.Count - 1; i >= 0; i--) undoC[i](); undoC.Clear(); }

        // ------------------------------------------------------------------ the capture
        IEnumerator R36Light(Battle bt, Hero hero, Enemy rank)
        {
            string scene = FieldScene();
            Color tint = KeyTint(scene);
            var rig = CameraRig.I; var cam = GM.I ? GM.I.cam : Camera.main;
            float keepScale = Time.timeScale;
            Time.timeScale = 0f;
            R36CollectBodies(hero);
            Vector3 hp = hero.transform.position;
            var near = Enemy.All.Where(e => e && !e.Dead && (e.Pos - hp).sqrMagnitude < 18f * 18f).ToList();
            Vector3 centroid = near.Count > 0 ? near.Aggregate(Vector3.zero, (a, e) => a + e.Pos) / near.Count : hp + hero.transform.forward;
            if (rank) centroid = Vector3.Lerp(centroid, rank.Pos, 0.5f);
            Vector3 look = centroid - hp; look.y = 0;
            float yaw = look.sqrMagnitude > 0.01f ? Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg : hero.transform.eulerAngles.y;
            Note($"-lightshots at {bt.time:0} s on {scene}: paused; {near.Count} enemies within 18 m, red-ranked: {(rank ? rank.kind.name + $" {Vector3.Distance(rank.Pos, hp):0} m" : "none")}; " +
                 $"{heroBodies.Count} hero renderers, {enemyBodies.Count} enemy renderers; body key tint #{ColorUtility.ToHtmlStringRGB(tint)}");
            var hud = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(cv => cv.enabled && cv.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
            var opts = new[] { "now", "a", "b", "c", "ab" };
            foreach (var camName in new[] { "high", "low" })
            {
                if (rig) { rig.lockTarget = null; rig.SetZoom(camName == "high" ? 1f : 0f, true); rig.yaw = yaw; rig.highYaw = yaw; }
                yield return new WaitForSecondsRealtime(1.2f);
                float camYaw = cam.transform.eulerAngles.y;
                if (rank) { var sp = cam.WorldToViewportPoint(rank.MarkerPoint); Note($"{camName}: red-ranked {rank.kind.name} at viewport ({sp.x:0.00}, {sp.y:0.00}, depth {sp.z:0.0}); camera yaw {camYaw:0}"); }
                // body masks (HUD off): the bodies only cast shadows, so their pixels differ from "now"
                foreach (var cv in hud) if (cv) cv.enabled = false;
                foreach (var (label, set) in new[] { ("hero", heroBodies), ("enemies", enemyBodies) })
                {
                    var keep = set.Where(r => r).ToDictionary(r => r, r => r.shadowCastingMode);
                    foreach (var r in keep.Keys) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    yield return R36Capture($"36L_{camName}_mask_{label}");
                    foreach (var kv in keep) if (kv.Key) kv.Key.shadowCastingMode = kv.Value;
                }
                foreach (var cv in hud) if (cv) cv.enabled = true;
                foreach (var o in opts)
                {
                    switch (o)
                    {
                        case "a": BodyLightsOn(0.95f, 0.55f, tint, camYaw); break;
                        case "b": SelfLight(0.16f, 0.13f); Rim(bt.Host); break;
                        case "c": OptionC(); break;
                        case "ab": BodyLightsOn(0.75f, 0.45f, tint, camYaw); SelfLight(0.08f, 0.08f); break;
                    }
                    yield return R36Capture($"36L_{camName}_{o}");
                    foreach (var cv in hud) if (cv) cv.enabled = false;
                    yield return R36Capture($"36L_{camName}_{o}_nohud");
                    foreach (var cv in hud) if (cv) cv.enabled = true;
                    BodyLightsOff(); SelfLightOff(); OptionCOff();
                }
            }
            File.WriteAllText(Path.Combine(dir, "lightshots_scene.txt"), scene);
            Note("-lightshots done; quitting");
            Time.timeScale = keepScale;
            Application.Quit(0);
        }

        IEnumerator R36Capture(string name)
        {
            yield return null; yield return null;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            Note("shot " + name);
        }
    }
}
