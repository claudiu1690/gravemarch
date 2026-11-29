using System.Collections.Generic;
using UnityEngine;

/// Keeps the sightline and the final lens position clear of battlefield scenery at every zoom.
[DefaultExecutionOrder(1000)] // Check the lens after CameraRig applies collision, ground clearance, blends and shake.
public partial class CameraOccluders : MonoBehaviour
{
    public Transform target;
    readonly List<(Renderer mesh, bool highOnly)> candidates = new(), nearby = new();
    readonly HashSet<Renderer> hidden = new();
    readonly Dictionary<Renderer, float> lensAlpha = new();
    Camera lens;
    Vector3 lastEye, lastAim;
    float next;
    string proofDir;

    void Start()
    {
        lens = GetComponent<Camera>();
        var args = System.Environment.GetCommandLineArgs();
        int test = System.Array.IndexOf(args, "-autotest");
        if (System.Array.IndexOf(args, "-r34camproof") >= 0 && test >= 0 && test + 1 < args.Length)
            proofDir = args[test + 1];
        foreach (var r in FindObjectsByType<Renderer>()) Consider(r);
#if GM_DEBUG
        InitFadeShots();
#endif
        if (!CameraRig.OldBlend) BuildCameraWalls(target);   // -oldcam: round 20 exactly
    }

    // Round 40 (Core A): props placed after the battle starts (the Purge's posts and shrines, field places) were never faded and
    // could stand between the camera and the hero (Cold Harrow at 1:30). New scenery renderers are picked up every 2 s; enemies
    // and the hero are never faded.
    readonly HashSet<Renderer> known = new();
    float nextScan;
    void Consider(Renderer r)
    {
        if (!r || !known.Add(r)) return;
        if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) return;   // round 9c: cloth banners are skinned
        // round 9b: shadowless set dressing too (most of Cold Harrow's pillars cast no shadow; the duel's pillar was one)
        int layer = r.gameObject.layer;
        if (layer == 2 || layer == 5 || layer == 8 || layer == 9) return;
        if (target && (r.gameObject.scene != target.gameObject.scene || r.transform.IsChildOf(target))) return;
        if (r.forceRenderingOff || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) return;
        if (r.GetComponentInParent<Gravemarch.Core.Enemy>() || r.transform.root.name == "[FxPool]") return;
        if (IsGroundSurface(r.name)) return;
        if (r.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh && IsSilhouette(filter.sharedMesh.name))
            solidSilhouettes.Add(r);
        for (var t = r.transform; t; t = t.parent)
        {
            if (IsSilhouette(t.name)) { solidSilhouettes.Add(r); break; }
        }
        // round 34 (Core A): see-through glow (World's Wightlight cards: additive, queue 3000) hides nothing and its fade
        // copy (lit, alpha blended) drew it as solid teal flames across the screen at Cold Harrow's north gate and statues
        if (!solidSilhouettes.Contains(r) && IsGlowOnly(r))
        {
            if (r is MeshRenderer)
            {
                var parent = r.transform.parent;
                if (parent && r.name.StartsWith("Card_"))
                {
                    if (!beacons.TryGetValue(parent, out var beacon))
                        beacons[parent] = beacon = (parent.GetComponentInParent<Renderer>(), new List<Renderer>());
                    beacon.cards.Add(r);
                }
                else glows.Add((r, parent ? parent.GetComponentInParent<Renderer>() : null));
            }
            return;
        }
        var s = r.bounds.size;
        float m = Mathf.Max(s.x, s.y, s.z);
        if (s.y < 0.6f || (OldFade && m > 30f)) return;
        if (IsWallName(r.name)) walls.Add(r);
        candidates.Add((r, m > 9f || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off));
    }
    void ScanNew()
    {
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 2f;
        int count = candidates.Count;
        foreach (var r in FindObjectsByType<Renderer>()) Consider(r);
        if (candidates.Count != count) next = 0f;
    }

    // Round 34 (Core A): a glow card the lens is in or within 2 m of is not drawn (its texture filled the screen as teal
    // flames when the high camera rose over Cold Harrow's north wall into the Wightlight beacon's cards).
    readonly HashSet<Renderer> solidSilhouettes = new(), walls = new();
    readonly List<(Renderer mesh, Renderer owner)> glows = new();
    readonly Dictionary<Transform, (Renderer owner, List<Renderer> cards)> beacons = new();
    readonly HashSet<Renderer> glowOff = new();
    bool Covered(Renderer r) => r && (hidden.Contains(r) || fadeOrig.ContainsKey(r));

    // The three crossed cards sit under Lighting/Wightlight, separate from the north wall.
    // The beacon stands behind the gatehouse. In Cold Harrow the front wall is 14 authored
    // metres from the beacon foot, farther than half a 22 m card. Both scale with the field.
    bool CoveredGate(Renderer card)
    {
        Vector3 foot = card.transform.parent.position;
        float radius = card.transform.TransformVector(Vector3.right).magnitude + 2f;
        foreach (var r in hidden)
            if (r && walls.Contains(r) && r.bounds.SqrDistance(foot) <= radius * radius) return true;
        foreach (var r in fadeA.Keys) // keep cards off until a returning wall is opaque
            if (r && walls.Contains(r) && r.bounds.SqrDistance(foot) <= radius * radius) return true;
        return false;
    }
    void UpdateGlows(Ray sight, float distance)
    {
        foreach (var (g, owner) in glows)
        {
            if (!g) continue;
            SetGlowOff(g, Covered(owner) || g.bounds.SqrDistance(sight.origin) < 4f);
        }
        foreach (var group in beacons)
        {
            if (!group.Key) continue;
            bool off = Covered(group.Value.owner);
            foreach (var card in group.Value.cards)
            {
                if (off) break;
                if (!card) continue;
                var b = card.bounds;
                off = b.SqrDistance(sight.origin) < 4f || (b.IntersectRay(sight, out var d) && d <= distance)
                    || CoveredGate(card);
            }
            foreach (var card in group.Value.cards) if (card) SetGlowOff(card, off);
        }
    }
    void SetGlowOff(Renderer r, bool off)
    {
        if (off && !r.forceRenderingOff) { r.forceRenderingOff = true; glowOff.Add(r); }
        else if (!off && glowOff.Remove(r)) r.forceRenderingOff = false;
    }

    static bool IsGlowOnly(Renderer r)
    {
        var mats = r.sharedMaterials;
        if (mats.Length == 0) return false;
        bool card = r.name.StartsWith("Card_");
        foreach (var m in mats)
        {
            if (!m || m.renderQueue < 3000 || m.HasProperty("_Leaf_Texture")) return false;
            if (!card && (!m.HasProperty("_DstBlend") || m.GetFloat("_DstBlend") != (float)UnityEngine.Rendering.BlendMode.One))
                return false;
        }
        return true;
    }

    static bool IsSilhouette(string name) =>
        name.IndexOf("Statue", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
        name.IndexOf("Crystal", System.StringComparison.OrdinalIgnoreCase) >= 0;

    static bool IsGroundSurface(string name) =>
        name == "Ground" || name == "GroundVisual" || name.StartsWith("Terrain", System.StringComparison.OrdinalIgnoreCase) ||
        name.IndexOf("_Floor", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
        name.IndexOf("_Road_", System.StringComparison.OrdinalIgnoreCase) >= 0;

    /// Round 21 (parked since round 18: "in Cold Harrow's corners the camera goes inside the boundary wall"). Cold Harrow's
    /// walls, battlements and gate pieces have no colliders at all (docs/shots/round21/coldharrow_walls.txt: 106 colliders in
    /// the scene, none on a wall), so the camera's collision ray never saw them. Every wall-like piece with no collider of its
    /// own gets a camera-only box (its mesh's own box, turned with it) on layer 1, which the hero and the horde ignore.
    /// Only straight slabs (walls, battlements, gates; the box's thin side at most 1.6 m): a first try that also boxed cliffs
    /// and ruins put boxes over open ground (an irregular mesh's box is mostly air) and pulled the mid-zoom camera in to 1.4 m.
    public const int CameraWallLayer = 1;
    static readonly string[] wallWords = { "Wall", "Battlement", "Gate", "Rampart" };
    /// A wall, battlement, gate or rampart piece by its name (not ruins, cliffs, rocks, fences or floors).
    public static bool IsWallName(string nm)
    {
        bool wall = false;
        foreach (var w in wallWords) if (nm.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0) { wall = true; break; }
        if (wall) foreach (var w in new[] { "Fence", "Floor", "Ruin", "Cliff", "Rock" }) if (nm.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0) return false;
        return wall;
    }
    public static int BuildCameraWalls(Transform target)
    {
        Physics.IgnoreLayerCollision(CameraWallLayer, 8, true); Physics.IgnoreLayerCollision(CameraWallLayer, 9, true);
        int n = 0;
        foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!mr.enabled || mr.gameObject.layer != 0 || mr.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
            if (target && mr.transform.IsChildOf(target)) continue;
            string nm = mr.name; bool wall = false;
            foreach (var w in wallWords) if (nm.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0) { wall = true; break; }
            if (!wall) continue;
            foreach (var w in new[] { "Fence", "Floor", "Ruin", "Cliff", "Rock" }) if (nm.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0) { wall = false; break; }
            if (!wall) continue;
            var b = mr.bounds; float horiz = Mathf.Max(b.size.x, b.size.z);
            if (b.size.y < 2f || horiz < 2.5f || Mathf.Max(horiz, b.size.y) > 40f) continue;
            if (mr.GetComponent<Collider>() || mr.GetComponentInChildren<Collider>()) continue;
            var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
            var lb = mf.sharedMesh.bounds;
            var ls = Vector3.Scale(lb.size, mr.transform.lossyScale); ls = new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z));
            if (Mathf.Min(ls.x, ls.z) > 1.6f) continue;   // not a slab
            var go = new GameObject("GM_CamWall") { layer = CameraWallLayer };
            go.transform.SetParent(mr.transform, false);
            var bc = go.AddComponent<BoxCollider>(); bc.center = lb.center; bc.size = lb.size;
            n++;
        }
        Physics.SyncTransforms();
        Debug.Log($"[CameraOccluders] camera walls: {n} boxes on walls with no collider");
        return n;
    }

    void LateUpdate()
    {
        if (!target || !lens) return;
        ScanNew();
        Vector3 cam = transform.position;
        Vector3 aim = target.position + Vector3.up * 1.3f;
        var ray = new Ray(cam, (aim - cam).normalized);
        float dist = Vector3.Distance(cam, aim);
        bool high = CameraRig.I && (CameraRig.OldBlend ? CameraRig.I.IsHigh : CameraRig.I.Zoom01 > 0.3f);
        // Only the broad search is throttled. Test nearby renderers against the actual pose every frame,
        // including the first frame after a zoom snap or a teleport. A tower's centre can be far outside the ray.
        if (Time.unscaledTime >= next || (lastEye - cam).sqrMagnitude > 1f || (lastAim - aim).sqrMagnitude > 1f)
        {
            lastEye = cam; lastAim = aim; next = Time.unscaledTime + 0.05f;
            nearby.Clear();
            float reach = dist + 5f;
            foreach (var item in candidates)
            {
                var r = item.mesh;
                if (!r) continue;
                if (r.bounds.SqrDistance(cam) <= reach * reach) nearby.Add(item);
                else Show(r);
            }
        }
        // Enclose the near-plane corners too: a mesh can cover the screen before the eye itself crosses it.
        float halfHeight = lens.nearClipPlane * Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad * 0.5f);
        float clipRadius = new Vector3(halfHeight * lens.aspect, halfHeight, lens.nearClipPlane).magnitude;
        lensAlpha.Clear();
        foreach (var item in nearby)
        {
            var r = item.mesh;
            if (!r) continue;
            if (!r.enabled || !r.gameObject.activeInHierarchy || (OldFade && item.highOnly && !high)) { Show(r); continue; }
            var bounds = r.bounds;
            float clearance = Mathf.Sqrt(bounds.SqrDistance(cam)) - clipRadius;
            if (clearance < 1f && !r.isPartOfStaticBatch)
            {
                // A rotated gate's world box also encloses the open space beside it.
                var localEye = r.transform.InverseTransformPoint(cam);
                var nearest = r.transform.TransformPoint(r.localBounds.ClosestPoint(localEye));
                clearance = Vector3.Distance(cam, nearest) - clipRadius;
            }
            // Cover the body from feet to head even at the end of the segment (e.g. during a leap).
            bool aboveFeet = bounds.max.y > target.position.y + .15f;
            bool crossesCentre = bounds.IntersectRay(ray, out float centre) && centre <= dist;
            bounds.Expand(OldFade ? Vector3.one * (high ? .9f : .5f) : new Vector3(1.1f, 2.6f, 1.1f));
            bool inSight = bounds.IntersectRay(ray, out float d) && (OldFade ? d < dist - .6f : aboveFeet && d <= dist);
            if (clearance >= 1f && !inSight) { Show(r); continue; }
            Hide(r);
            // Never leave a nearly opaque first frame across the hero. The margin still eases in.
            if (clearance < 1f) lensAlpha[r] = FadeAlpha * Mathf.Clamp01(clearance);
            else if (crossesCentre) lensAlpha[r] = FadeAlpha;
        }
        UpdateFades();
        UpdateGlows(ray, dist);
#if GM_DEBUG
        if (fadeShotDir != null) TickFadeShots(ray, dist);
#endif
        if (proofDir != null) CaptureLandmark();
    }

    // Passive proof during the normal seeded Hold. Take one settled obstructed view on the bot's actual route.
    void CaptureLandmark()
    {
        if (!CameraRig.I || !CameraRig.I.enabled || Time.timeScale == 0f) return;
        foreach (var pair in fadeA)
        {
            var r = pair.Key;
            if (!r || !r.isVisible || !hidden.Contains(r) || pair.Value < 0.01f || pair.Value > FadeAlpha + 0.01f) continue;
            string name = r.name;
            if (!name.Contains("Statue") && !name.Contains("Tower") && !name.Contains("Gates_Cemetary")) continue;
            var hp = lens.WorldToViewportPoint(target.position + Vector3.up);
            if (hp.z <= 0f || hp.x < 0f || hp.x > 1f || hp.y < 0f || hp.y > 1f) continue;
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(proofDir, "34_landmark.png"));
            Debug.Log($"[R34Fixes] 34_landmark.png: {name} at {r.bounds.center:F2}, alpha {pair.Value:F2}, " +
                $"camera {transform.position:F2}, hero {target.position:F2}, zoom {CameraRig.I.Zoom01:F2}");
            proofDir = null;
            break;
        }
    }

    // Keep the shape of textured landmarks such as the gallows tree. Layered silhouettes
    // and meshes whose materials cannot transfer to the fade shader only cast their shadow.
    public static readonly bool OldFade = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-oldfade") >= 0;
    public const float FadeAlpha = 0.12f, FadeTime = 0.25f;
    static Material fadeBase; static bool fadeLoaded;
    readonly Dictionary<Material, Material> fadeCopies = new();
    readonly Dictionary<Material, Color> fadeTint = new();
    readonly Dictionary<Renderer, Material[]> fadeOrig = new();
    readonly Dictionary<Renderer, float> fadeA = new();
    readonly List<Renderer> fadeDone = new();
    readonly List<Renderer> fading = new();
    readonly HashSet<Renderer> offAtLens = new();
    readonly List<Material> materialSlots = new();
    MaterialPropertyBlock mpb;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), BaseMapId = Shader.PropertyToID("_BaseMap");
    static readonly string[] texNames = { "_Albedo_Map", "_Base_Texture", "_Albedo_Texture", "_BaseMap", "_Albedo", "_AlbedoMap", "_MainTex" };

    public static bool IsSetPiece(Renderer r)
    {
        if (OldFade || !(r is MeshRenderer) || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) return false;
        return LandmarkShape(r);
    }
    static bool LandmarkShape(Renderer r)
    {
        var s = r.bounds.size;
        return s.y >= 5f || Mathf.Max(s.x, s.z) >= 9f ||
            r.name.IndexOf("Statue", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            r.name.IndexOf("Tower", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
    Material FadeCopy(Material src)
    {
        if (!src) return null;
        if (fadeCopies.TryGetValue(src, out var m)) return m;
        // A generic Lit material cannot reproduce leaf/trunk masks, double-sided cards or additive passes.
        // Cache rejection too: a multi-LOD tree can cross the sightline repeatedly.
        fadeCopies[src] = null;
        if (src.renderQueue >= 3000 || src.HasProperty("_Leaf_Texture") ||
            (src.HasProperty("_Cull") && src.GetFloat("_Cull") != (float)UnityEngine.Rendering.CullMode.Back)) return null;
        if (!fadeLoaded) { fadeLoaded = true; fadeBase = Resources.Load<Material>("GM_OccluderFade"); }
        if (!fadeBase) return null;
        string tn = null;
        foreach (var n in texNames) if (src.HasProperty(n) && src.GetTexture(n) is Texture2D) { tn = n; break; }
        if (tn == null) return null;
        m = new Material(fadeBase) { name = src.name + " (fade)" };
        m.SetTexture(BaseMapId, src.GetTexture(tn));
        m.SetTextureScale(BaseMapId, src.GetTextureScale(tn));
        m.SetTextureOffset(BaseMapId, src.GetTextureOffset(tn));
        Color c = src.HasProperty("_Color_Tint") ? src.GetColor("_Color_Tint") :
            src.HasProperty(BaseColorId) ? src.GetColor(BaseColorId) : src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
        c.a = 1f; fadeTint[m] = c; m.SetColor(BaseColorId, c);
        fadeCopies[src] = m; return m;
    }
    bool StartFade(Renderer r)
    {
        if (fadeOrig.ContainsKey(r)) return true;
        if (r.HasPropertyBlock()) return false; // authored per-renderer overrides must survive occlusion
        var orig = r.sharedMaterials; var copies = new Material[orig.Length];
        if (orig.Length == 0) return false;
        for (int i = 0; i < orig.Length; i++) { copies[i] = FadeCopy(orig[i]); if (!copies[i]) return false; }
        fadeOrig[r] = orig; fadeA[r] = 1f; r.sharedMaterials = copies;
        return true;
    }
    /// Test probe: how a renderer is shown now ("shown", "switched off", "faded to 30%" ...).
    public static string StateOf(Renderer r)
    {
        if (!r) return "missing";
        var o = FindAnyObjectByType<CameraOccluders>();
        if (o && o.fadeA.TryGetValue(r, out var a)) return $"faded to {a * 100f:0}% ({(o.hidden.Contains(r) ? "in the way" : "clear, coming back")})";
        if (r.forceRenderingOff || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) return "switched off (shadow only)";
        return "shown";
    }
    void UpdateFades()
    {
        if (fadeA.Count == 0) return;
        mpb ??= new MaterialPropertyBlock();
        float step = Time.unscaledDeltaTime / FadeTime * (1f - FadeAlpha);
        fadeDone.Clear();
        fading.Clear(); fading.AddRange(fadeA.Keys);
        foreach (var r in fading)
        {
            if (!r) { fadeDone.Add(r); continue; }
            float a = Mathf.MoveTowards(fadeA[r], hidden.Contains(r) ? FadeAlpha : 1f, step);
            if (lensAlpha.TryGetValue(r, out float limit)) a = Mathf.Min(a, limit);
            // A transparent URP material can still contribute specular highlights at zero alpha.
            if (a == 0f && !r.forceRenderingOff) { r.forceRenderingOff = true; offAtLens.Add(r); }
            if (a > 0f && offAtLens.Remove(r)) r.forceRenderingOff = false;
            fadeA[r] = a;
            if (a >= 1f && !hidden.Contains(r)) { fadeDone.Add(r); continue; }
            r.GetSharedMaterials(materialSlots);
            for (int i = 0; i < materialSlots.Count; i++)
            {
                var mat = materialSlots[i];
                var c = mat && fadeTint.TryGetValue(mat, out var t) ? t : Color.white; c.a = a;
                mpb.Clear(); mpb.SetColor(BaseColorId, c); r.SetPropertyBlock(mpb, i);
            }
        }
        foreach (var r in fadeDone)
        {
            fadeA.Remove(r);
            if (r && fadeOrig.TryGetValue(r, out var orig)) RestoreMaterials(r, orig);
            fadeOrig.Remove(r);
        }
    }
    static void RestoreMaterials(Renderer r, Material[] original)
    {
        r.sharedMaterials = original;
        for (int i = 0; i < original.Length; i++) r.SetPropertyBlock(null, i);
    }
    void OnDestroy()
    {
        foreach (var r in offAtLens) if (r) r.forceRenderingOff = false;
        foreach (var r in glowOff) if (r) r.forceRenderingOff = false;
        foreach (var kv in was) if (kv.Key) { kv.Key.shadowCastingMode = kv.Value; kv.Key.forceRenderingOff = false; }
        foreach (var kv in fadeOrig) if (kv.Key) RestoreMaterials(kv.Key, kv.Value);
        foreach (var copy in fadeCopies.Values)
        {
            if (!copy) continue;
            if (Application.isPlaying) Destroy(copy); else DestroyImmediate(copy);
        }
        fadeOrig.Clear(); fadeA.Clear();
    }

    // a shadow-casting piece keeps its shadow (ShadowsOnly); a shadowless one is switched off; both are restored as they were
    readonly Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode> was = new();
    void Hide(Renderer r)
    {
        if (!hidden.Add(r)) return;
        if (!solidSilhouettes.Contains(r) && IsSetPiece(r) && StartFade(r)) return;
        was[r] = r.shadowCastingMode;
        if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) r.forceRenderingOff = true;
        else r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
    }
    void Show(Renderer r)
    {
        if (!hidden.Remove(r)) return;
        if (fadeOrig.ContainsKey(r)) return;   // round 31: Update brings it back to full and restores its own materials
        if (was.TryGetValue(r, out var m)) { r.shadowCastingMode = m; was.Remove(r); }
        r.forceRenderingOff = false;
    }
}
