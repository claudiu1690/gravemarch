#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEngine;

public partial class CameraOccluders
{
    string fadeShotDir;
    int[] fadeTimes;
    int nextFadeTime;
    HashSet<Renderer> initialScan;
    readonly HashSet<string> eventShots = new();

    void InitFadeShots()
    {
        if (!AutoPilot.Requested() || !Environment.GetCommandLineArgs().Contains("-fadeshots")) return;
        string path = GMMapUi.Argument("-fadeshots");
        if (!GMMapShots.Isolated(path) || !GMMapShots.Isolated(GMMapUi.Argument("-autotest")) ||
            !GMMapShots.Isolated(GMMapUi.Argument("-savedir")))
        {
            Debug.LogError("[Fade] Expected copy-local shot, bot and save directories.");
            Application.Quit(2);
            return;
        }
        var times = new SortedSet<int>();
        foreach (string word in (GMMapUi.Argument("-fadetimes") ?? "1,3,6,46").Split(','))
        {
            if (!int.TryParse(word, NumberStyles.None, CultureInfo.InvariantCulture, out int t))
            {
                Debug.LogError("[Fade] Expected whole battle seconds in -fadetimes.");
                Application.Quit(2);
                return;
            }
            times.Add(t);
        }
        fadeTimes = times.ToArray();
        initialScan = new HashSet<Renderer>(known);
        fadeShotDir = Directory.CreateDirectory(path).FullName;
    }

    void TickFadeShots(Ray sight, float distance)
    {
        var battle = Battle.I;
        if (!battle || battle.over || GameState.Flow != FlowState.Battle) return;
        while (nextFadeTime < fadeTimes.Length && battle.time >= fadeTimes[nextFadeTime])
        {
            int at = fadeTimes[nextFadeTime++];
            StartCoroutine(FadePhoto($"t{at:000}", sight, distance));
        }
        // The bot route can vary between runs. Also catch the actual obstruction on that route.
        if (!eventShots.Contains("gate") && beacons.Any(g => g.Key && g.Value.cards.Any(c => c && glowOff.Contains(c) && CoveredGate(c))))
            Event("gate");
        if (battle.time < 6f || eventShots.Count == 4) return;
        var banner = GMUIRoot.Instance ? GMUIRoot.Instance.banner : null;
        if (banner && banner.group && banner.group.gameObject.activeInHierarchy && banner.group.alpha > 0f) return;
        foreach (var r in hidden)
        {
            if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (!r.bounds.IntersectRay(sight, out float hit) || hit > distance) continue;
            if (!eventShots.Contains("statue") && solidSilhouettes.Contains(r) &&
                RendererPath(r.transform).IndexOf("Statue", StringComparison.OrdinalIgnoreCase) >= 0) Event("statue");
            if (!eventShots.Contains("foliage") && was.ContainsKey(r) && LandmarkShape(r) &&
                r.sharedMaterial && r.sharedMaterial.HasProperty("_Leaf_Texture")) Event("foliage");
            if (!eventShots.Contains("tall") && r.bounds.size.y >= 5f && !r.forceRenderingOff &&
                fadeA.TryGetValue(r, out float alpha) && alpha > 0f && alpha <= FadeAlpha + .001f) Event("tall");
        }
        void Event(string name)
        {
            eventShots.Add(name);
            StartCoroutine(FadePhoto(name, sight, distance));
        }
    }

    static string RendererPath(Transform t) => t.parent ? RendererPath(t.parent) + "/" + t.name : t.name;
    static string Describe(Material m)
    {
        if (!m) return "missing";
        var maps = m.GetTexturePropertyNames().Where(n => m.GetTexture(n)).Select(n => n + "=" + m.GetTexture(n).name);
        string cull = m.HasProperty("_Cull") ? m.GetFloat("_Cull").ToString("0") : "shader";
        string clip = m.HasProperty("_AlphaClip") ? m.GetFloat("_AlphaClip").ToString("0") : "shader";
        return $"{m.name}/{m.shader.name} queue={m.renderQueue} cull={cull} alphaClip={clip} textures=[{string.Join(",", maps)}]";
    }

    IEnumerator FadePhoto(string label, Ray sight, float distance)
    {
        yield return new WaitForEndOfFrame();
        var battle = Battle.I;
        if (!battle || !target) yield break;
        string scene = target.gameObject.scene.name;
        string file = $"{scene}_{label}_f{Time.frameCount}.png";
        var shot = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes(Path.Combine(fadeShotDir, file), shot.EncodeToPNG()); }
        finally { Destroy(shot); }

        int affected = 0, actors = 0;
        foreach (var r in FindObjectsByType<Renderer>())
        {
            bool changed = Covered(r) || glowOff.Contains(r);
            var b = r.bounds;
            bool hit = b.IntersectRay(sight, out float d) && d <= distance;
            if (!changed && (!(r is MeshRenderer) || !r.enabled || !hit)) continue;
            bool actor = r.transform.IsChildOf(target) || r.GetComponentInParent<Enemy>();
            if (actor && !changed) continue;
            if (changed) affected++;
            if (actor) actors++;
            Mesh mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh :
                r.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
            var applied = r.sharedMaterials;
            bool swapped = fadeOrig.TryGetValue(r, out var source);
            string state = glowOff.Contains(r) ? "off-glow" : offAtLens.Contains(r) ? "off-lens" :
                swapped ? (hidden.Contains(r) ? "fade" : "restoring") : was.ContainsKey(r) ?
                (solidSilhouettes.Contains(r) ? "off-silhouette" : r is MeshRenderer && LandmarkShape(r) ? "off-material" : "off-small") : "original";
            string discovered = initialScan.Contains(r) ? "initial" : known.Contains(r) ? "rescan" : "unscanned";
            float alpha = 1f;
            if (r.forceRenderingOff || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) alpha = 0f;
            else if (swapped)
            {
                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block, 0);
                alpha = block.GetColor(BaseColorId).a;
            }
            Debug.Log($"[Fade] frame={Time.frameCount} state={state} opacity={alpha:F3} path={RendererPath(r.transform)} " +
                $"id={r.GetEntityId()} mesh={(mesh ? mesh.name : "-")} layer={r.gameObject.layer} scan={discovered} rayHit={hit} visible={r.isVisible} " +
                $"forceOff={r.forceRenderingOff} shadow={r.shadowCastingMode} center={b.center:F2} size={b.size:F2} " +
                $"source=[{string.Join(" | ", (source ?? applied).Select(Describe))}] " +
                $"applied=[{(swapped ? string.Join(" | ", applied.Select(Describe)) : "source")}]");
        }
        Debug.Log(FormattableString.Invariant($"[Fade] shot={label} battle={battle.time:F3} step={Time.deltaTime:F3} frame={Time.frameCount} scene={scene} eye={sight.origin:F2} hero={target.position:F2} affected={affected} actorViolations={actors} file={file}"));
    }
}
#endif
