#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

/// Gravemarch UI (round 21, owner: "we need to see the actual item"): a still render of every item that has a model, in
/// each of the four rarities, through Core's real gear API (HeroBody.ApplyGear / ApplyWeapon, the same parts and finishes
/// the hero wears). Weapons are shown alone; helm, armour, gloves and boots on a plain hero framed on that slot.
/// Rendered on black and on white and matted, so the background is transparent.
///   Tools/RunUnity.ps1 -Method GMItemRenders.All
/// Output: Assets/Gravemarch/UI/Resources/GearRenders/<itemId>_<rarity>.png (trinkets have no model: the card keeps its icon).
public static class GMItemRenders
{
    const string Dir = "Assets/Gravemarch/UI/Resources/GearRenders";
    const int Size = 1024;   // rendered large, then cropped to the visible pixels (round 21)

    /// Renders, then the round 21 UI shots (one Unity run).
    public static void AllThenShoot() { All(); GMUIHarness19.BuildAndShoot21(); }

    public static void All()
    {
        if (!GearLooks.I) { Debug.LogError("[GMItemRenders] no GMGearLooks asset"); return; }
        Directory.CreateDirectory(Dir);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Sun(new Vector3(35, 25, 0), 1.4f, new Color(1f, 0.9f, 0.8f));
        Sun(new Vector3(10, -50, 0), 0.5f, new Color(0.65f, 0.72f, 0.9f));
        Sun(new Vector3(25, 200, 0), 0.9f, new Color(0.7f, 0.8f, 1f));
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.45f, 0.42f, 0.46f);
        var cam = new GameObject("cam").AddComponent<Camera>();
        cam.orthographic = true; cam.nearClipPlane = 0.05f; cam.farClipPlane = 40f; cam.clearFlags = CameraClearFlags.SolidColor;
        var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        var look = new HeroLook { hair = 3, beard = 2, masculine01 = 1f, heavy01 = 0.4f, muscular01 = 0.6f };
        int made = 0; var log = new List<string>();
        foreach (var it in GearTable.Items)
        {
            if (string.IsNullOrEmpty(it.look) || it.slot == GearSlot.Trinket) continue;
            for (int r = 0; r < 4; r++)
            {
                var holder = new GameObject("fig");
                string err = null;
                try { if (!Pose(holder, cam, it, r, look)) err = "unknown look " + it.look; }
                catch (System.Exception e) { err = e.Message; }
                if (err == null)
                {
                    var full = Matte(cam, rt);
                    var tex = Crop(full, 0.075f);   // centred by its visible pixels, even padding (owner, round 21)
                    Object.DestroyImmediate(full);
                    File.WriteAllBytes($"{Dir}/{it.id}_{r}.png", tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                    made++;
                }
                else log.Add(it.id + " " + r + ": " + err);
                Object.DestroyImmediate(holder);
            }
        }
        AssetDatabase.Refresh();
        foreach (var p in Directory.GetFiles(Dir, "*.png"))
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(p.Replace('\\', '/'));
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true; imp.maxTextureSize = 512; imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
        File.WriteAllLines("docs/ui_item_renders.txt", log.Prepend("item renders made: " + made));
        Debug.Log("[GMItemRenders] " + made + " renders, " + log.Count + " problems");
    }

    static bool Pose(GameObject holder, Camera cam, ItemDef it, int r, HeroLook look)
    {
        Domain? dom = it.noDomain ? (Domain?)null : it.domain;
        bool weapon = it.slot == GearSlot.Weapon;
        holder.transform.rotation = Quaternion.Euler(0, weapon ? 90f : 180f, 0);   // weapons side-on, gear front-on
        var body = HeroBody.Create(holder.transform, look, 0, true);
        if (weapon) { if (!body.ApplyWeapon(it.look, r, dom)) return false; }
        // round 24 (Core B; owner: "i only need to see the item on the card not the character wearing the item"): note what
        // the bare body draws before the gear goes on; only what the gear adds or changes is kept in the picture
        var bare = new Dictionary<Renderer, Mesh>();
        foreach (var x in holder.GetComponentsInChildren<Renderer>(true))
            if (x.enabled && x.gameObject.activeInHierarchy) bare[x] = x is SkinnedMeshRenderer sk ? sk.sharedMesh : x.GetComponent<MeshFilter>() ? x.GetComponent<MeshFilter>().sharedMesh : null;
        if (weapon) { }
        else
        {
            var slot = it.slot == GearSlot.Helm ? HeroBody.Look.Helm : it.slot == GearSlot.Armour ? HeroBody.Look.Armour : it.slot == GearSlot.Gloves ? HeroBody.Look.Gloves : HeroBody.Look.Boots;
            if (!body.ApplyGear(slot, it.look, r, dom)) return false;
        }
        var clip = Library.AnimClip("h_idle_plain") ?? Library.AnimClip("h_idle");
        if (clip)
        {
            var g = PlayableGraph.Create("ir"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", body.animator); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
            p.SetTime(0.4f); g.Evaluate(0); g.Destroy();
        }
        body.SetLayer(0);
        // bake the skinned parts so the pose shows in an editor render
        var baked = new GameObject("baked"); baked.transform.SetParent(holder.transform, true);
        foreach (var smr in holder.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (!smr.enabled || !smr.sharedMesh) continue;
            var go = new GameObject("b_" + smr.name); go.transform.SetParent(baked.transform, false);
            var mesh = new Mesh(); smr.BakeMesh(mesh, true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
            go.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
            smr.enabled = false;
            if (weapon || !IsGear(smr)) go.SetActive(false);   // a weapon alone; a piece of gear alone (round 24: no body, head or skin)
        }
        if (!weapon) foreach (var mr in holder.GetComponentsInChildren<MeshRenderer>(true)) if (mr.transform.parent != baked.transform && !IsGear(mr)) mr.enabled = false;
        bool IsGear(Renderer x)
        {
            if (!bare.TryGetValue(x, out var m0)) return true;   // added by the gear
            var m1 = x is SkinnedMeshRenderer sk ? sk.sharedMesh : x.GetComponent<MeshFilter>() ? x.GetComponent<MeshFilter>().sharedMesh : null;
            return m1 != m0;   // a body part the gear replaced
        }
        // frame: the weapon's bounds, or the slot's region on the body
        Bounds b;
        if (weapon)
        {
            var held = body.Held;
            var rs = held ? held.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            if (rs.Length == 0) return false;
            b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
        }
        else if (it.slot == GearSlot.Gloves)
        {
            // the gloves on the hand nearer the camera, framed on the hand and forearm
            var hand = body.rightHand.position.x < body.leftHand.position.x ? body.rightHand : body.leftHand;
            var fore = body.animator.GetBoneTransform(hand == body.rightHand ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            var c = Vector3.Lerp(hand.position, fore ? fore.position : hand.position, 0.35f);
            b = new Bounds(new Vector3(c.x, c.y, 0), new Vector3(0.5f, 0.5f, 0.5f));
        }
        else
        {
            float cy = it.slot == GearSlot.Helm ? 1.66f : it.slot == GearSlot.Armour ? 1.22f : it.slot == GearSlot.Gloves ? 0.98f : 0.22f;
            float half = it.slot == GearSlot.Helm ? 0.30f : it.slot == GearSlot.Armour ? 0.52f : it.slot == GearSlot.Gloves ? 0.42f : 0.30f;
            b = new Bounds(new Vector3(0, cy, 0), new Vector3(half * 2f, half * 2f, half * 2f));
        }
        // weapons lie on a diagonal (rising to the right, about 35 degrees) so long blades fill a panel; gear stays upright.
        // The frame is generous: the picture is cropped to its visible pixels afterwards.
        cam.orthographicSize = weapon ? new Vector2(b.extents.x, b.extents.y).magnitude * 1.15f : Mathf.Max(b.extents.y, b.extents.x) * 1.12f;
        cam.transform.position = b.center + new Vector3(0, 0, -10f);
        cam.transform.rotation = weapon ? Quaternion.Euler(0, 0, -35f) : Quaternion.identity;
        return true;
    }

    /// Crops a picture to its visible pixels (alpha above 2%) and adds the same padding on every side (pad x the longer side).
    static Texture2D Crop(Texture2D src, float pad)
    {
        int w = src.width, h = src.height, x0 = w, y0 = h, x1 = -1, y1 = -1;
        var px = src.GetPixels32();
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (px[y * w + x].a > 5) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        if (x1 < 0) return Object.Instantiate(src);
        int cw = x1 - x0 + 1, ch = y1 - y0 + 1, p = Mathf.RoundToInt(Mathf.Max(cw, ch) * pad);
        var o = new Texture2D(cw + 2 * p, ch + 2 * p, TextureFormat.RGBA32, false);
        var clear = new Color32[o.width * o.height]; o.SetPixels32(clear);
        o.SetPixels(p, p, cw, ch, src.GetPixels(x0, y0, cw, ch)); o.Apply();
        return o;
    }

    /// Renders on black and on white; alpha = 1 - (white - black), colour = black / alpha.
    static Texture2D Matte(Camera cam, RenderTexture rt)
    {
        var black = Grab(cam, rt, Color.black); var white = Grab(cam, rt, Color.white);
        var bp = black.GetPixels(); var wp = white.GetPixels();
        var o = new Color[bp.Length];
        for (int i = 0; i < bp.Length; i++)
        {
            float a = 1f - ((wp[i].r - bp[i].r) + (wp[i].g - bp[i].g) + (wp[i].b - bp[i].b)) / 3f;
            a = Mathf.Clamp01(a);
            o[i] = a > 0.004f ? new Color(Mathf.Clamp01(bp[i].r / a), Mathf.Clamp01(bp[i].g / a), Mathf.Clamp01(bp[i].b / a), a) : new Color(0, 0, 0, 0);
        }
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false); t.SetPixels(o); t.Apply();
        Object.DestroyImmediate(black); Object.DestroyImmediate(white);
        return t;
    }

    static Texture2D Grab(Camera cam, RenderTexture rt, Color bg)
    {
        cam.backgroundColor = bg; cam.Render(); cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
        RenderTexture.active = prev;
        return t;
    }

    static void Sun(Vector3 euler, float intensity, Color c)
    {
        var l = new GameObject("sun").AddComponent<Light>();
        l.type = LightType.Directional; l.intensity = intensity; l.color = c; l.shadows = LightShadows.None;
        l.transform.rotation = Quaternion.Euler(euler);
    }
}
#endif
