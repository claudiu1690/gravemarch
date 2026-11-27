using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Gravemarch.CoreEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using D = System.Drawing;
using Object = UnityEngine.Object;
using static R35FieldKit;

public static class R35FieldShots
{
    const int W = 1920, H = 1080;
    static readonly string[] Scenes =
    {
        "Battle_RedwaterFord",
        "Battle_CinderSeat"
    };
    [MenuItem("Gravemarch/Round 35/Render both fields")]
    public static void All()
    {
        string pass = Environment.GetEnvironmentVariable("GM_R35_PASS");
        if (string.IsNullOrWhiteSpace(pass))
            pass = "pass1";
        if (pass == "." || pass == ".." || pass != Path.GetFileName(pass) || pass.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("GM_R35_PASS must be a directory name");
        string dir = Path.Combine(Reports, pass);
        Directory.CreateDirectory(dir);
        bool asyncCompilation = ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            foreach (string scene in Scenes)
                Review(scene, dir);
        }
        finally
        {
            ShaderUtil.allowAsyncCompilation = asyncCompilation;
        }
    }

    internal static void Review(string scene, string dir, bool ford36 = false)
    {
        var sc = EditorSceneManager.OpenScene(WorldKit.SceneDir + scene + ".unity", OpenSceneMode.Single);
        var bm = sc.GetRootGameObjects().Select(g => g.GetComponent<BattleMarkers>()).Single(b => b);
        bool ford = bm.kind == "March";
        string prefix = ford ? "ford" : "seat";
        var frames = new List<(string file, string label)>();
        var temp = new GameObject("Review only")
        {
            hideFlags = HideFlags.DontSave
        };
        var owned = new List<Object>();
        bool fog = RenderSettings.fog;
        try
        {
            var cam = WorldKit.Group(temp.transform, "Review camera").gameObject.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.allowHDR = true;
            cam.nearClipPlane = 0.10f;
            cam.farClipPlane = 620;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.aspect = 16f / 9;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            if (ford36)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                data.requiresDepthTexture = true;
                data.requiresColorTexture = false;
                cam.depthTextureMode |= DepthTextureMode.Depth;
            }
            var hero = Figure(temp.transform, "Hero 1.8 m", WorldKit.Hex("BCA783"), 1.8f, owned);
            var dummy = Figure(temp.transform, "Marked foe", WorldKit.Hex("6A4353"), 2.1f, owned);
            var foe = ford ? bm.route[3].position + At(8, -13) : At(5.6f, 29);
            if (ford36) foe = At(8.3f,61.5f);
            dummy.position = foe;
            var ring = WorldKit.RingMesh(0.73f, 0.86f, 56);
            owned.Add(ring);
            var red = WorldKit.UnlitColor(WorldKit.Hex("E0442E"));
            owned.Add(red);
            var mark = WorldKit.Group(dummy, "Rank ring");
            mark.localPosition = Vector3.up * 0.084f;
            mark.gameObject.AddComponent<MeshFilter>().sharedMesh = ring;
            mark.gameObject.AddComponent<MeshRenderer>().sharedMaterial = red;
            hero.position = bm.heroStart.position;
            WorldKit.SimulateParticles(6);
            var wheel = bm.GetComponentInChildren<Animation>();
            if (wheel && wheel.clip)
                wheel.clip.SampleAnimation(wheel.gameObject, 3.5f);
            void Capture(string id, string label)
            {
                string name = prefix + "_" + id;
                WorldKit.Shot(cam, dir, name, W, H);
                string file = Path.Combine(dir, name + ".png");
                if (ford36 && id == "mid_high")
                    R35FieldFord.ReportWaterBands(file, cam, WorldKit.BoundsOf(hero.gameObject), WorldKit.BoundsOf(dummy.gameObject));
                if (ford36 && id == "rank_high")
                    CheckFordRankColours(file, cam, hero, dummy);
                if (id.StartsWith("rank_", StringComparison.Ordinal))
                    RankGlyph(file, cam.WorldToViewportPoint(foe + Vector3.up * 2.42f));
                if (id.EndsWith("_high", StringComparison.Ordinal))
                    LogFloorValue(file, name);
                frames.Add((file, label));
            }

            void Pair(string id, string label, Vector3 p, Vector3 face)
            {
                hero.position = p;
                float yaw = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg;
                GamePose(cam, p, yaw, true);
                Capture(id + "_high", label + "  /  High");
                GamePose(cam, p, yaw, false);
                Capture(id + "_third", label + "  /  Third person");
            }

            GamePose(cam, hero.position, bm.heroStart.eulerAngles.y, false);
            WorldKit.WarmUp(cam, dir);
            if (ford36)
            {
                void View(string id,string label,Vector3 feet,float yaw,bool high)
                {
                    hero.position = feet;
                    GamePose(cam,feet,yaw,high);
                    Capture(id,label);
                }
                View("start_high","Landing / the closed bridge road",bm.heroStart.position,0,true);
                View("mid_high","Ford / submerged shingle",At(6.8f,60),-19,true);
                View("bar_high","Gravel bar / the two wrecks",bm.route[3].position,-35,true);
                View("join_high","North bank / the roads rejoin",At(10,173),-23,true);
                View("start_third","Landing / along the broken bridge",bm.heroStart.position,-19,false);
                View("bar_third","Gravel bar / back to the south bank",bm.route[3].position,208,false);
                View("rank_high","Red rank / cold shallows",foe - At(2.8f,2.8f),45,true);
                View("rank_third","Red rank / cold shallows",foe - At(2.8f,2.8f),45,false);
                hero.position = bm.heroStart.position;
                cam.fieldOfView = 52;
                cam.transform.position = At(85,58,66);
                cam.transform.LookAt(At(-19,82,2));
                Capture("wide","Drowned Bridge / both bridgeheads and the ford");
                Sheet(Path.Combine(dir,"ford_sheet.png"),frames);
                return;
            }
            Pair("start", ford ? "Landing" : "Hero start", bm.heroStart.position, bm.heroStart.forward);
            if (ford)
            {
                Pair("bar", "Wreck on the gravel bar", bm.route[3].position + At(3, -3), At(0.82f, 0.57f));
                Pair("stakes", "Far-bank stakes", bm.route[6].position + At(-5, -1), At(-0.60f, 0.80f));
                Pair("site", "Site and fire column", bm.site.position, Vector3.forward);
                Pair("reverse", "Return road", bm.roadEndStart.position, bm.roadEndStart.forward);
            }
            else
            {
                Pair("court", "Forge-court", bm.centre, Vector3.forward);
                Pair("bridge", "North casting bridge", bm.stairFeet[0].position, bm.stairFeet[0].forward);
            }

            Vector3 dirToEnemy = ford ? At(0.94f, 0.342f).normalized : At(0.2f, 0.98f).normalized;
            Pair("rank", "Red rank over " + (ford ? "the shallows" : "the slag"), foe - dirToEnemy * 4.2f, dirToEnemy);
            hero.position = bm.heroStart.position;
            cam.orthographic = false;
            cam.fieldOfView = 51;
            cam.transform.position = ford ? At(63, 17, 30) : At(-52, -66, 35);
            cam.transform.LookAt(ford ? At(-8, 92, 4.8f) : At(1, 8, 3.5f));
            Capture("wide", ford ? "The Drowned Bridge" : "The Tyrant's foundry");
            cam.orthographic = true;
            cam.orthographicSize = ford ? 74 : 53;
            cam.transform.SetPositionAndRotation(ford ? At(0, 104, 175) : At(0, 0, 134), Quaternion.LookRotation(Vector3.down, ford ? Vector3.left : Vector3.forward));
            RenderSettings.fog = false;
            Capture("markers", "Marker map");
            AnnotateMap(frames[frames.Count - 1].file, cam, bm, ford);
            Sheet(Path.Combine(dir, prefix + "_sheet.png"), frames);
        }
        finally
        {
            RenderSettings.fog = fog;
            Object.DestroyImmediate(temp);
            foreach (var asset in owned)
                if (asset)
                    Object.DestroyImmediate(asset);
            // Discard the sampled VFX and wheel pose too; review objects never enter either saved scene.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }

    static void CheckFordRankColours(string file, Camera cam, Transform hero, Transform dummy)
    {
        using var frame = new D.Bitmap(file);
        var waterPlane = new Plane(Vector3.up, Vector3.up * 0.06f);
        var heroBounds = WorldKit.BoundsOf(hero.gameObject);
        var dummyBounds = WorldKit.BoundsOf(dummy.gameObject);
        heroBounds.Expand(0.20f);
        dummyBounds.Expand(0.20f);
        int samples = 0, redOrMagenta = 0, redRing = 0;
        for (int y = 2; y < frame.Height; y += 4)
            for (int x = 2; x < frame.Width; x += 4)
            {
                var ray = cam.ViewportPointToRay(new Vector3((x + 0.5f) / frame.Width, 1 - (y + 0.5f) / frame.Height, 0));
                if (!waterPlane.Raycast(ray, out float depth)) continue;
                var p = ray.GetPoint(depth);
                if (p.x < -1 || p.x > 19 || p.z < 52 || p.z > 66) continue;
                var c = frame.GetPixel(x, y);
                int hi = Math.Max(c.R, Math.Max(c.G, c.B)), lo = Math.Min(c.R, Math.Min(c.G, c.B));
                float hue = c.GetHue();
                bool vivid = hi >= 66 && hi - lo >= hi * 0.5f;
                bool red = vivid && (hue <= 14 || hue >= 348);
                if (dummyBounds.IntersectRay(ray))
                {
                    float radius = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(dummy.position.x, dummy.position.z));
                    if (red && radius >= 0.68f && radius <= 0.91f) redRing++;
                    continue;
                }
                if (heroBounds.IntersectRay(ray)) continue;
                samples++;
                if (red || (vivid && hue >= 285 && hue < 348)) redOrMagenta++;
            }
        string result = $"Ford at z=52..66 m, before HUD. {redRing} red ring samples. " +
            $"{redOrMagenta}/{samples} saturated red or magenta samples outside staged figures.";
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(file), "ford_rank_colour.txt"), result);
        if (samples == 0 || redRing == 0 || redOrMagenta > 0) Debug.LogWarning(result);
        else Debug.Log(result);
    }

    static void LogFloorValue(string file, string name)
    {
        // Sample the post-processed PNG, including the vignette, using the same grid each pass.
        using var frame = new D.Bitmap(file);
        double value = 0, saturation = 0;
        int samples = 0;
        for (int y = 10; y < frame.Height; y += 19)
            for (int x = 10; x < frame.Width; x += 23)
            {
                var c = frame.GetPixel(x, y);
                int max = Math.Max(c.R, Math.Max(c.G, c.B));
                int min = Math.Min(c.R, Math.Min(c.G, c.B));
                value += max / 255.0;
                if (max > 0) saturation += (max - min) / (double)max;
                samples++;
            }
        Debug.Log($"[R35Fields] {name} post-graded mean HSV value {value / samples:P1}, saturation {saturation / samples:P1}");
    }

    static Transform Figure(Transform parent, string name, Color color, float height, List<Object> owned)
    {
        var t = WorldKit.Group(parent, name);
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.transform.SetParent(t, false);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.transform.localScale = new Vector3(height * 0.38f, height / 2, height * 0.38f);
        body.transform.localPosition = Vector3.up * (height / 2);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        owned.Add(m);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", 0.15f);
        body.GetComponent<Renderer>().sharedMaterial = m;
        return t;
    }

    // CameraRig.RigPose endpoints, default pitch, no input, no crowd or duel. Includes the high camera's rearward focus.
    internal static void GamePose(Camera cam, Vector3 feet, float yaw, bool high)
    {
        var heading = Quaternion.Euler(0, yaw, 0);
        var rot = Quaternion.Euler(high ? 50 : 14, yaw, 0);
        var pivot = high ? feet + Vector3.up - heading * Vector3.forward * 1.2f : feet + Vector3.up * 1.55f + heading * Vector3.right * 0.35f;
        cam.orthographic = false;
        cam.fieldOfView = high ? 40 : 60;
        cam.transform.SetPositionAndRotation(pivot + rot * Vector3.back * (high ? 16 : 5.2f), rot);
    }

    // GMRankMarkers draws on the HUD after post. Exercise the same champion glyph, disc, tint and pixel size.
    static void RankGlyph(string file, Vector3 view)
    {
        if (view.z <= 0 || view.x < 0 || view.x > 1 || view.y < 0 || view.y > 1)
            throw new InvalidDataException("Rank proof dummy outside the frame");
        using var map = new D.Bitmap(W, H);
        using var g = D.Graphics.FromImage(map);
        using (var src = D.Image.FromFile(file))
            g.DrawImageUnscaled(src, 0, 0);
        const string icons = "Assets/Gravemarch/UI/Resources/Markers/";
        using var disc = D.Image.FromFile(icons + "marker_disc.png");
        using var glyph = D.Image.FromFile(icons + "marker_champion.png");
        using var tint = new D.Imaging.ImageAttributes();
        tint.SetColorMatrix(new D.Imaging.ColorMatrix { Matrix00 = 224f / 255, Matrix11 = 68f / 255, Matrix22 = 46f / 255 });
        int x = Mathf.RoundToInt(W * view.x), y = Mathf.RoundToInt(H * (1 - view.y));
        g.DrawImage(disc, new D.Rectangle(x - 22, y - 22, 44, 44));
        g.DrawImage(glyph, new D.Rectangle(x - 17, y - 17, 34, 34), 0, 0, glyph.Width, glyph.Height, D.GraphicsUnit.Pixel, tint);
        map.Save(file, D.Imaging.ImageFormat.Png);
    }

    // The Windows editor references System.Drawing. Map overlays are in proof pixels.
    static void AnnotateMap(string file, Camera cam, BattleMarkers bm, bool ford)
    {
        D.PointF Screen(Vector3 p)
        {
            var v = cam.WorldToViewportPoint(p);
            return new D.PointF(W * v.x, H * (1 - v.y));
        }

        using var map = new D.Bitmap(W, H);
        using var g = D.Graphics.FromImage(map);
        using (var src = D.Image.FromFile(file))
            g.DrawImageUnscaled(src, 0, 0);
        g.SmoothingMode = D.Drawing2D.SmoothingMode.AntiAlias;
        using var font = new D.Font("Segoe UI", 18, D.FontStyle.Bold, D.GraphicsUnit.Pixel);
        using var shade = new D.SolidBrush(D.Color.FromArgb(225, 18, 13, 29));
        using var border = new D.Pen(D.Color.FromArgb(235, 21, 14, 31), 2.3f);
        using var roadPen = new D.Pen(D.Color.Wheat, 3);
        using var boundsPen = new D.Pen(D.Color.FromArgb(175, 235, 228, 248), 1.6f);
        foreach (var box in bm.GetComponentsInChildren<BoxCollider>().Where(c => c.name.StartsWith("B_Rail") || c.name.StartsWith("B_Cap") || c.name.StartsWith("B_Parapet") || c.name.StartsWith("B_Ward")))
        {
            var delta = box.transform.forward * box.size.z * 0.5f;
            g.DrawLine(boundsPen, Screen(box.transform.position - delta), Screen(box.transform.position + delta));
        }

        void Pin(Transform t, D.Color fill, float r, string label = null, float dx = 8, float dy = -23)
        {
            var p = Screen(t.position);
            using var brush = new D.SolidBrush(fill);
            g.FillEllipse(brush, p.X - r, p.Y - r, 2 * r, 2 * r);
            g.DrawEllipse(border, p.X - r, p.Y - r, 2 * r, 2 * r);
            if (label == null)
                return;
            var size = g.MeasureString(label, font);
            g.FillRectangle(shade, p.X + dx - 2, p.Y + dy, size.Width + 4, size.Height);
            g.DrawString(label, font, D.Brushes.White, p.X + dx, p.Y + dy);
        }

        if (ford)
        {
            g.DrawLines(roadPen, bm.route.Select(t => Screen(t.position)).ToArray());
            foreach (var t in bm.ambushSpawns)
                Pin(t, D.Color.DarkOrange, 5);
            for (int i = 1; i < bm.route.Length - 1; i++)
                Pin(bm.route[i], D.Color.Wheat, 6, $"{i + 1:00}");
            Pin(bm.roadEndStart, D.Color.CornflowerBlue, 7, "09 / reverse start", 2, 15);
            Pin(bm.site, D.Color.Gold, 7, "Site", 7, -38);
        }
        else
        {
            for (int i = 0; i < 4; i++)
            {
                var foot = bm.stairFeet[i];
                g.DrawLine(roadPen, Screen(foot.position), Screen(bm.stairSpawns[i].position));
                Pin(foot, D.Color.CornflowerBlue, 6, foot.name.Substring("StairFoot_".Length) + " foot", 8, 4);
            }

            foreach (var t in bm.archerSpots)
                Pin(t, D.Color.Plum, 6);
        }

        foreach (var t in bm.edgeSpawns)
            Pin(t, D.Color.Turquoise, 7);
        foreach (var t in bm.graveSpawns)
            Pin(t, D.Color.SandyBrown, 6);
        Pin(bm.captainSpot, D.Color.Crimson, 7);
        Pin(bm.heroStart, D.Color.PaleGreen, 8, ford ? "01 / start / reverse site" : "Hero start", 7, 14);
        g.FillRectangle(shade, 22, 22, ford ? 900 : 1030, 67);
        g.DrawString(bm.provinceName + "    |    " + (ford ? "North to the right" : "North up"), font, D.Brushes.White, 32, 26);
        g.DrawString(ford ? "Gold road   /   Orange ambush   /   Teal edge   /   Sand grave   /   Red captain" : "Teal mouth   /   Blue foot   /   Lilac archer   /   Sand fire scar   /   Red captain", font, D.Brushes.Wheat, 32, 55);
        map.Save(file, D.Imaging.ImageFormat.Png);
    }

    static void Sheet(string file, List<(string file, string label)> frames)
    {
        const int cols = 3, w = 640, h = 360, caption = 36;
        int rows = (frames.Count + cols - 1) / cols;
        using var sheet = new D.Bitmap(cols * w, rows * (h + caption));
        using var g = D.Graphics.FromImage(sheet);
        g.Clear(D.Color.FromArgb(21, 16, 28));
        g.InterpolationMode = D.Drawing2D.InterpolationMode.HighQualityBicubic;
        using var font = new D.Font("Segoe UI", 19, D.FontStyle.Regular, D.GraphicsUnit.Pixel);
        for (int i = 0; i < frames.Count; i++)
        {
            int x = i % cols * w, y = i / cols * (h + caption);
            using var tile = D.Image.FromFile(frames[i].file);
            if (tile.Width != W || tile.Height != H)
                throw new InvalidDataException(frames[i].file);
            g.DrawImage(tile, new D.Rectangle(x, y, w, h));
            g.DrawString(frames[i].label, font, D.Brushes.Wheat, x + 10, y + h + 5);
        }

        sheet.Save(file, D.Imaging.ImageFormat.Png);
    }

    [MenuItem("Gravemarch/Round 35/Build fields test player")]
    public static void LanePlayer()
    {
        foreach (string scene in Scenes)
            if (!File.Exists(WorldKit.SceneDir + scene + ".unity"))
                throw new FileNotFoundException("Build the field first", scene);
        Gravemarch.Core.Editor.GMAudioAudit.Check();
        GMR21C.Prepare();
        GMGearLooksBuild.Generate();
        GMCoreBuild.Generate();
        GMR20.TypeCheck();
        var library = AssetDatabase.LoadAssetAtPath<Gravemarch.Core.Library>(GMCoreBuild.Root + "Resources/GMCoreLibrary.asset");
        if (!library || !Scenes.All(name => library.sceneNames.Contains(name)))
            throw new InvalidDataException("Field missing from Core library");
        var build = typeof(GMCoreBuild).GetMethod("BuildExe", BindingFlags.Static | BindingFlags.NonPublic, null, new[] { typeof(bool), typeof(string) }, null);
        if (build == null)
            throw new MissingMethodException(typeof(GMCoreBuild).FullName, "BuildExe(bool,string)");
        build.Invoke(null, new object[] { false, "Builds/Player_r35_fields/Gravemarch.exe" });
    }
}
