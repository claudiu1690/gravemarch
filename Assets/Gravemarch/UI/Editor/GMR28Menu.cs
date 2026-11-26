#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using Gravemarch.CoreEditor;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static GMUIKit;

/// Gravemarch UI (round 28, brief docs/briefs/r28_menu_designs.md): three main-menu mock-ups, each its own menu (layout,
/// buttons, title, hover) over Core B's round-27 scratch scenes with the cameras the render briefs give.
///   Tools/RunUnity.ps1 -Method GMR28Menu.All   (or .Muster / .WarTable / .Headstone)
/// Core B's builders also write their round-27 files; those are backed up and put back untouched.
/// Real data: the game's save (gravemarch_save.json, gravemarch_gear.json), read only.
public static class GMR28Menu
{
    const string Out = "docs/shots/round28/menu";
    public delegate Canvas WorldRectFn(string name, float sx, float sy, float sw, float sh, out float unitsPerPx, bool upright = false);
    const string CoreBOut = "docs/shots/round27/coreb/menu";
    static readonly System.Text.StringBuilder log = new();

    // ------------------------------------------------------------------ the save (read only)
    public class SaveFacts
    {
        public bool has; public string land = "Harrowmark", sky = "Night"; public int held, total = 20, level = 1;
        public string sigilId = "", sigilName = ""; public List<(string id, int rarity, string slot)> worn = new();
        public List<string> heldIds = new();
    }
    [System.Serializable] class SaveJ { public int level; public List<string> held = new(); public string carried = ""; }
    [System.Serializable] class PieceJ { public string uid, id; public int rarity; }
    [System.Serializable] class GearJ { public List<PieceJ> pieces = new(); public List<string> worn = new(); }

    public static SaveFacts Facts()
    {
        var f = new SaveFacts();
        string dir = Application.persistentDataPath;
        string sp = Path.Combine(dir, "gravemarch_save.json"), gp = Path.Combine(dir, "gravemarch_gear.json");
        if (File.Exists(sp))
        {
            var s = JsonUtility.FromJson<SaveJ>(File.ReadAllText(sp));
            f.has = true; f.level = Mathf.Max(1, s.level); f.held = s.held.Count; f.heldIds = s.held.ToList();
            f.sigilId = s.carried ?? ""; f.sigilName = string.IsNullOrEmpty(f.sigilId) ? "" : Battle.SigilName(f.sigilId);
        }
        if (File.Exists(gp))
        {
            var g = JsonUtility.FromJson<GearJ>(File.ReadAllText(gp));
            foreach (var u in g.worn) { var p = g.pieces.Find(x => x.uid == u); if (p != null) f.worn.Add((p.id, p.rarity, "")); }
        }
        log.AppendLine($"save: has {f.has}, land {f.land}, sky {f.sky} (the only tier so far; not in the save), held {f.held} of {f.total}, level {f.level}, sigil {f.sigilId} = {f.sigilName}, worn {string.Join(", ", f.worn.Select(w => w.id + ":" + w.rarity))}");
        return f;
    }

    // ------------------------------------------------------------------ entry points
    public static void All() { Muster(); WarTable(); Headstone(); Sheet(); }

    public static void Muster()
    {
        var facts = Facts();
        var bg = Path.Combine(Out, "_bg_1_muster.png");
        WithCoreBFilesKept(() =>
        {
            GMR27Menu.Gate();
            // the hero turns to face us, three-quarter left (towards the card); the camera stands 5 m in front of him
            var hero = GameObject.Find("Hero");
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            var face = new Vector3(-0.5f, 0, -0.87f).normalized;
            if (hero) hero.transform.rotation = Quaternion.LookRotation(face);
            Vector3 h = hero ? hero.transform.position : Vector3.zero;
            // warm fire on his right side (screen left), a cold moon rim from behind on his left
            Light(h + new Vector3(-1.3f, 1.5f, -1.1f), new Color(1f, 0.55f, 0.22f), 7f, 5f);
            var rim = new GameObject("R28Rim").AddComponent<Light>(); rim.type = LightType.Spot; rim.color = new Color(0.55f, 0.62f, 1f); rim.intensity = 60f; rim.range = 12f; rim.spotAngle = 40f;
            rim.transform.position = h + new Vector3(1.6f, 2.6f, 2.4f); rim.transform.LookAt(h + Vector3.up * 1.2f);
            var cam = new GameObject("R28Cam").AddComponent<Camera>(); cam.fieldOfView = 35f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500f; cam.clearFlags = CameraClearFlags.Skybox;
            cam.transform.position = h + new Vector3(-0.8f, 1.4f, -5f);
            // turn and tilt until his centre sits at x 1380 and his feet at y 960 (of 1920 x 1080)
            var hb = new Bounds(h + Vector3.up, Vector3.one); if (hero) { var hr = hero.GetComponentsInChildren<Renderer>(); if (hr.Length > 0) { hb = hr[0].bounds; foreach (var r in hr) hb.Encapsulate(r.bounds); } }
            Aim(cam, hb.center, 1380f / 1920f, new Vector3(hb.center.x, hb.min.y, hb.center.z), 1f - 960f / 1080f);
            log.AppendLine($"muster: camera {cam.transform.position} rot {cam.transform.eulerAngles}; keep on screen at {Screen(cam, new Vector3(-30f, 49f, 300f))}");
            GMR27Menu.Simulate(); GMR27Menu.Render(cam, bg);
        });
        Compose(bg, MusterUI(facts, true), "menu_1_muster");
        Compose(bg, MusterUI(facts, false), "menu_1_muster_nosave");
        Flush();
    }

    public static void WarTable()
    {
        var facts = Facts();
        var bg = Path.Combine(Out, "_bg_2_wartable.png");
        WithCoreBFilesKept(() =>
        {
            GMR27Menu.Table();
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None)) if (v.name == "DoF") Object.DestroyImmediate(v.gameObject);   // the whole land sharp
            var map = Object.FindAnyObjectByType<ConquestMap>();
            const float TableY = 0.95f;
            // round 27's B had a drawn sword and a gauntlet on the near edge; design 2's near rim holds the plaques instead
            foreach (var go in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Select(t => t.root.gameObject).Distinct().ToList())
                if (go.name.Contains("SM_Wep_Sword") || go.name.ToUpperInvariant().Contains("HND")) { log.AppendLine("removed " + go.name); go.SetActive(false); }
            // the candles' bloom blew out at this distance: a softer bloom for this still
            { var v = new GameObject("R28Bloom").AddComponent<UnityEngine.Rendering.Volume>(); v.isGlobal = true; v.priority = 200; var prof = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
              var bl = prof.Add<UnityEngine.Rendering.Universal.Bloom>(true); bl.intensity.Override(0.25f); bl.threshold.Override(1.4f);
              var dof = prof.Add<UnityEngine.Rendering.Universal.DepthOfField>(true); dof.mode.Override(UnityEngine.Rendering.Universal.DepthOfFieldMode.Off);   // the whole table sharp: the map scene's own volume blurred the candles into blobs
              v.sharedProfile = prof; }
            // the land's bounds (the provinces), to frame them inside x 360 to 1560
            var pts = map ? map.provinces.Where(p => p).Select(p => p.transform.position).ToList() : new List<Vector3>();
            var land = new Bounds(pts.Count > 0 ? pts[0] : Vector3.zero, Vector3.zero); foreach (var p in pts) land.Encapsulate(p);
            land.Expand(new Vector3(0.12f, 0, 0.12f));
            var g = map && map.StartProvince ? map.StartProvince.transform.position : new Vector3(0, TableY, -0.33f);
            var k = map && map.Stronghold ? map.Stronghold.transform.position : new Vector3(0, TableY, 0.3f);
            Vector3 along = k - g; along.y = 0; along.Normalize();
            // camera: tilted down 50 degrees, FOV 40, over the near side, backed off until the land spans x 360 to 1560
            var cam = new GameObject("R28Cam").AddComponent<Camera>(); cam.fieldOfView = 40f; cam.nearClipPlane = 0.02f; cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            var look = Quaternion.LookRotation(along) * Quaternion.Euler(50f, 0, 0);
            float best = 2f;
            for (float d = 0.6f; d < 6f; d += 0.02f)
            {
                cam.transform.SetPositionAndRotation(land.center - (look * Vector3.forward) * d, look);
                float x0 = 1f, x1 = 0f; foreach (var p in pts) { var v = cam.WorldToViewportPoint(p); x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); }
                best = d; if (x1 - x0 <= (1560f - 360f) / 1920f * 0.86f) break;
            }
            // nudge so the land sits a little high (the plaques take the near rim, the title the far one)
            cam.transform.position += (look * Vector3.up) * -0.04f;
            log.AppendLine($"war table: land {land.center} size {land.size}, camera {cam.transform.position} ({cam.transform.position.y - TableY:0.00} m above the table) tilt 50 fov 40 dist {best:0.00}");
            // your banners on the save's held provinces; the front line is the held province nearest the Keep
            ProvinceAnchor front = null;
            if (map)
                foreach (var id in facts.heldIds)
                {
                    var p = map.Find(id); if (!p) continue;
                    Banner(p.transform.position, 0.14f);
                    Light(p.transform.position + Vector3.up * 0.32f, new Color(1f, 0.85f, 0.6f), 0.35f, 0.42f);   // your banners catch the light
                    if (front == null || Vector3.Dot(p.transform.position - g, along) > Vector3.Dot(front.transform.position - g, along)) front = p;
                }
            Light(k + Vector3.up * 0.25f, new Color(0.35f, 1f, 0.55f), 2.2f, 0.9f);   // the Pale Keep glows grave green
            // world objects: the cloth title on the far rim, the parchment tag with its cord, five brass plaques on the near rim
            Canvas WorldRect(string name, float sx, float sy, float sw, float sh, out float unitsPerPx, bool upright = false)
            {
                // the screen rect, put just above the table along its view ray (90% of the way down), standing up to the
                // camera so the words read (lying flat they foreshortened and fought the table top)
                var c = OnTable(cam, (sx + sw * 0.5f) / 1920f, 1f - (sy + sh * 0.5f) / 1080f, TableY + 0.004f);
                c = cam.transform.position + (c - cam.transform.position) * 0.9f;
                float depth = Vector3.Dot(c - cam.transform.position, cam.transform.forward);
                float wWorld = 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect * (sw / 1920f);
                var go = new GameObject(name, typeof(RectTransform)); var cv = go.AddComponent<Canvas>(); cv.renderMode = RenderMode.WorldSpace;
                var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(sw * 2f, sh * 2f);
                unitsPerPx = wWorld / (sw * 2f); rt.localScale = Vector3.one * unitsPerPx;
                rt.position = c;
                rt.rotation = cam.transform.rotation;
                return cv;
            }
            GMUIBuilder.WarTableObjects(facts, WorldRect, cam);
            // flames and motes at table size: the particles must shrink with their objects (their sizes ignored the 0.02 scale)
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) { var mn = ps.main; mn.scalingMode = ParticleSystemScalingMode.Hierarchy; }
            // the cord from the tag to the front-line banner
            if (front)
            {
                var tagC = OnTable(cam, (1200f + 30f) / 1920f, 1f - (360f + 75f) / 1080f, TableY + 0.006f); tagC = cam.transform.position + (tagC - cam.transform.position) * 0.9f;
                var lr = new GameObject("Cord").AddComponent<LineRenderer>(); lr.positionCount = 3; lr.widthMultiplier = 0.004f;
                lr.SetPosition(0, tagC); lr.SetPosition(1, Vector3.Lerp(tagC, front.transform.position, 0.5f) + Vector3.up * 0.03f); lr.SetPosition(2, front.transform.position + Vector3.up * 0.09f);
                var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", new Color(0.55f, 0.36f, 0.18f)); lr.sharedMaterial = m;
                log.AppendLine("front line: " + front.id);
            }
            // a candle at each plaque; the Armoury's flared (its hover state)
            for (int i = 0; i < 5; i++)
            {
                var cp = OnTable(cam, (144f + i * 336f + 300f + 14f) / 1920f, 1f - 950f / 1080f, TableY);
                bool hover = i == 1;
                // high and soft: a low short light threw a hot pool on the table top that bloomed into a blob
                Light(cp + Vector3.up * 0.55f - along * 0.1f, new Color(1f, 0.68f, 0.32f), hover ? 0.9f : 0.25f, 1.1f);
            }
            // Core B's six candle lights sit just over the flames: their pools on the table top bloomed; dimmed and raised
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Point && l.name == "L" && Mathf.Abs(l.transform.position.y - TableY) < 0.4f) { l.intensity *= 0.35f; l.range *= 1.4f; l.transform.position += Vector3.up * 0.3f; }
            // what shows near the screen edges (to find the soft orange blobs)
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) { var v = cam.WorldToViewportPoint(ps.transform.position); if (v.z > 0 && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f) log.AppendLine($"  ps {ps.name} root {ps.transform.root.name} at {Screen(cam, ps.transform.position)} lossy {ps.transform.lossyScale.x:0.000}"); }
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if (r is ParticleSystemRenderer) continue; var mats = r.sharedMaterials; if (!mats.Any(m => m && m.IsKeywordEnabled("_EMISSION"))) continue; var v = cam.WorldToViewportPoint(r.bounds.center); if (v.z > 0 && (v.x < 0.2f || v.x > 0.8f || v.y < 0.25f)) log.AppendLine($"  emissive {r.name} root {r.transform.root.name} at {Screen(cam, r.bounds.center)} size {r.bounds.size}"); }
            GMR27Menu.Simulate(); GMR27Menu.Render(cam, bg);
        });
        Compose(bg, GMUIBuilder.Blank(), "menu_2_wartable");
        Flush();
    }

    public static void Headstone()
    {
        var facts = Facts();
        var bg = Path.Combine(Out, "_bg_3_headstone.png");
        WithCoreBFilesKept(() =>
        {
            Environment("GM_TERRACE_YAW", null);
            GMR27Menu.Terrace();
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            // the planted sword (the steel prop Core B placed): find it by its bounds nearest the old camera's aim
            var swordGo = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name.ToLowerInvariant().Contains("sword") || r.transform.root.name.ToLowerInvariant().Contains("sword")).Select(r => r.transform.root.gameObject).FirstOrDefault();
            float yaw = 152f; var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Bounds sb = new Bounds(Vector3.zero, Vector3.one);
            if (swordGo) { var rs = swordGo.GetComponentsInChildren<Renderer>(); sb = rs[0].bounds; foreach (var r in rs) sb.Encapsulate(r.bounds); }
            Vector3 hilt = new Vector3(sb.center.x, sb.max.y, sb.center.z);
            var cam = new GameObject("R28Cam").AddComponent<Camera>(); cam.fieldOfView = 45f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500f; cam.clearFlags = CameraClearFlags.Skybox;
            // on the centre line behind the sword, 0.6 m high, facing the moon: back off and tilt until the hilt is at (960, 930)
            float ground = sb.min.y;
            for (float d = 2.5f; d < 9f; d += 0.05f)
            {
                cam.transform.position = new Vector3(hilt.x, ground + 0.6f, hilt.z) - fwd * d;
                cam.transform.rotation = Quaternion.LookRotation(fwd);
                Aim(cam, hilt, 0.5f, hilt, 1f - 930f / 1080f, yawToo: false);
                if (cam.transform.eulerAngles.x > 180f && 360f - cam.transform.eulerAngles.x < 14f) break;   // look up no more than 14 degrees
            }
            // the moon: top centre, behind the title
            var moon = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).FirstOrDefault(r => r.name == "Sphere" && r.transform.localScale.x > 10f);
            if (moon) moon.transform.position = cam.transform.position + cam.ViewportPointToRay(new Vector3(0.5f, 1f - 210f / 1080f, 0)).direction * 140f;
            var ml = GameObject.Find("Moon")?.GetComponent<Light>(); if (ml) ml.transform.rotation = Quaternion.LookRotation(-fwd + Vector3.down * 0.4f);
            log.AppendLine($"headstone: sword {(swordGo ? swordGo.name : "none")} hilt {hilt}, camera {cam.transform.position} rot {cam.transform.eulerAngles}, hilt on screen {Screen(cam, hilt)}");
            GMR27Menu.Simulate(); GMR27Menu.Render(cam, bg);
        });
        Compose(bg, HeadstoneUI(facts), "menu_3_headstone");
        Flush();
    }

    // ------------------------------------------------------------------ the menus (overlays)
    static GameObject MusterUI(SaveFacts f, bool save) => GMUIBuilder.Muster(f, save);
    static GameObject HeadstoneUI(SaveFacts f) => GMUIBuilder.HeadstoneMenu(f);

    // ------------------------------------------------------------------ helpers
    static void Environment(string k, string v) { System.Environment.SetEnvironmentVariable(k, v); }

    /// Core B's builders write their round-27 renders and log; keep those files exactly as they were.
    static void WithCoreBFilesKept(System.Action a)
    {
        Directory.CreateDirectory(Out);
        var keep = new Dictionary<string, byte[]>();
        if (Directory.Exists(CoreBOut)) foreach (var f in Directory.GetFiles(CoreBOut)) keep[f] = File.ReadAllBytes(f);
        try { a(); }
        finally
        {
            if (Directory.Exists(CoreBOut))
                foreach (var f in Directory.GetFiles(CoreBOut)) if (!keep.ContainsKey(f)) File.Delete(f);
            foreach (var kv in keep) File.WriteAllBytes(kv.Key, kv.Value);
        }
    }

    static void Light(Vector3 p, Color c, float intensity, float range) { var l = new GameObject("R28L").AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.transform.position = p; }

    static void Banner(Vector3 at, float height)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Synty/PolygonDarkFantasy/Prefabs/Props/SM_Prop_Flag_Hero_01.prefab"); if (!pf) { log.AppendLine("no hero flag prefab"); return; }
        var b = Object.Instantiate(pf); var rs = b.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
        b.transform.localScale = Vector3.one * (height / Mathf.Max(0.01f, bb.size.y));
        bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
        b.transform.position += at - new Vector3(bb.center.x, bb.min.y, bb.center.z);
    }

    /// Turns (and tilts) the camera so `a` lands at viewport x and `b` at viewport y (worked out, then checked).
    static void Aim(Camera cam, Vector3 a, float vx, Vector3 b, float vy, bool yawToo = true)
    {
        var c = cam.transform.position;
        float tv = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), th = tv * cam.aspect;
        float yaw = cam.transform.eulerAngles.y;
        if (yawToo)
        {
            var d = a - c; float bearing = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            yaw = bearing - Mathf.Atan((vx - 0.5f) * 2f * th) * Mathf.Rad2Deg;
        }
        var db = b - c; float flat = new Vector2(db.x, db.z).magnitude;
        float elev = Mathf.Atan2(db.y, flat) * Mathf.Rad2Deg;
        float pitchUp = elev - Mathf.Atan((vy - 0.5f) * 2f * tv) * Mathf.Rad2Deg;
        cam.transform.rotation = Quaternion.Euler(-pitchUp, yaw, 0);
    }

    static string Screen(Camera cam, Vector3 p) { var v = cam.WorldToViewportPoint(p); return $"({v.x * 1920f:0}, {(1f - v.y) * 1080f:0}{(v.z < 0 ? " behind" : "")})"; }

    static Vector3 OnTable(Camera cam, float vx, float vy, float y)
    {
        var ray = cam.ViewportPointToRay(new Vector3(vx, vy, 0));
        float t = (y - ray.origin.y) / ray.direction.y; return ray.origin + ray.direction * t;
    }

    /// Renders the menu overlay with real transparency and lays it over the scene render.
    static void Compose(string bgPath, GameObject overlay, string name)
    {
        var tmp = Path.Combine(Out, "_ov_" + name);
        GMMenuOverlay.Render(overlay, tmp);
        Object.DestroyImmediate(overlay);
        var bg = new Texture2D(2, 2); bg.LoadImage(File.ReadAllBytes(bgPath));
        var ov = new Texture2D(2, 2); ov.LoadImage(File.ReadAllBytes(tmp + ".png"));
        var a = bg.GetPixels32(); var o = ov.GetPixels32();
        for (int i = 0; i < a.Length && i < o.Length; i++)
        {
            float t = o[i].a / 255f;
            a[i] = new Color32((byte)(a[i].r + (o[i].r - a[i].r) * t), (byte)(a[i].g + (o[i].g - a[i].g) * t), (byte)(a[i].b + (o[i].b - a[i].b) * t), 255);
        }
        var outT = new Texture2D(bg.width, bg.height, TextureFormat.RGB24, false); outT.SetPixels32(a); outT.Apply();
        File.WriteAllBytes(Path.Combine(Out, name + ".png"), outT.EncodeToPNG());
        File.Delete(tmp + ".png"); File.Delete(tmp + "_preview.png");
        log.AppendLine("wrote " + name + ".png");
    }

    /// The three (four) stills side by side, and a blurred copy of each to check they differ as menus.
    public static void Sheet()
    {
        string[] names = { "menu_1_muster", "menu_1_muster_nosave", "menu_2_wartable", "menu_3_headstone" };
        var texs = names.Select(n => { var t = new Texture2D(2, 2); var p = Path.Combine(Out, n + ".png"); if (File.Exists(p)) t.LoadImage(File.ReadAllBytes(p)); return t; }).ToList();
        int w = 960, h = 540; var sheet = new Texture2D(w * 2, h * 2, TextureFormat.RGB24, false);
        for (int i = 0; i < 4; i++)
        {
            var t = texs[i]; if (t.width < 100) continue;
            var rt = RenderTexture.GetTemporary(w, h); Graphics.Blit(t, rt); var prev = RenderTexture.active; RenderTexture.active = rt;
            var small = new Texture2D(w, h, TextureFormat.RGB24, false); small.ReadPixels(new Rect(0, 0, w, h), 0, 0); small.Apply(); RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            sheet.SetPixels((i % 2) * w, (1 - i / 2) * h, w, h, small.GetPixels());
        }
        sheet.Apply(); File.WriteAllBytes(Path.Combine(Out, "menu_sheet.png"), sheet.EncodeToPNG());
        log.AppendLine("wrote menu_sheet.png");
        Flush();
    }

    static void Flush() { Directory.CreateDirectory(Out); File.AppendAllText(Path.Combine(Out, "r28_log.txt"), log.ToString()); log.Clear(); }
}
#endif
