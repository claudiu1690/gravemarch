#if UNITY_EDITOR
// Roadmap step 11: editor-only renders of the Muster Hall (light previews and the Sorcerer robe sheet). Game assembly,
// so it can use the game's internal dressing; GMMusterHallBuild (editor) opens the scene and installs the catalogues.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravemarch.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class GMMusterHallRender
{
    static readonly StringBuilder Log = new();
    static float Env(string key, float fallback) =>
        float.TryParse(Environment.GetEnvironmentVariable(key), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : fallback;
    static readonly Vector3[] DaisBraziers = { new(-2.45f, 0, 2.75f), new(2.45f, 0, 2.75f) };

    /// How far the battle idle's feet sit below the body root (the stage marks are raised by it).
    public static float FootLift()
    {
        var holder = new GameObject("Foot probe");
        try
        {
            var body = HeroBody.Create(holder.transform, new HeroLook(), 8, true);
            PoseBattle(body, "l_idle", .41f, .41f);
            var b = Baked(body);
            return -b.min.y;
        }
        finally { Object.DestroyImmediate(holder); }
    }

    static Bounds Baked(HeroBody body)
    {
        var b = new Bounds(body.transform.position, Vector3.zero);
        var mesh = new Mesh();
        try
        {
            foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.enabled) continue;
                skin.BakeMesh(mesh, true);
                foreach (var v in mesh.vertices) b.Encapsulate(skin.transform.TransformPoint(v));
            }
        }
        finally { Object.DestroyImmediate(mesh); }
        return b;
    }

    // ------------------------------------------------------------------ editor previews (light tuning)

    static readonly HumanBodyBones[] LowerBones =
    {
        HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg,
        HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes,
        HumanBodyBones.RightToes, HumanBodyBones.Neck, HumanBodyBones.Head,
    };

    /// Batch mode has no player loop: the in-game idle (k_idle with the upper-body idle on Hero.UpperMask) sampled once.
    static void PoseBattle(HeroBody body, string upperKey, float tLegs, float tUpper)
    {
        var a = body.animator;
        Vector3 p = a.transform.localPosition; Quaternion r = a.transform.localRotation;
        var legs = Library.AnimClip("k_idle"); var upper = Library.AnimClip(upperKey);
        legs.SampleAnimation(a.gameObject, Mathf.Clamp(tLegs, 0, legs.length));
        var keep = new Dictionary<Transform, (Vector3, Quaternion)>();
        foreach (var hb in LowerBones)
        {
            var bone = a.GetBoneTransform(hb);
            if (!bone) continue;
            var chain = hb == HumanBodyBones.Hips ? new[] { bone } : bone.GetComponentsInChildren<Transform>(true);
            foreach (var t in chain) keep[t] = (t.localPosition, t.localRotation);
        }
        upper.SampleAnimation(a.gameObject, Mathf.Clamp(tUpper, 0, upper.length));
        foreach (var kv in keep) { kv.Key.localPosition = kv.Value.Item1; kv.Key.localRotation = kv.Value.Item2; }
        a.transform.localPosition = p; a.transform.localRotation = r;
        if (body.TryGetComponent<TwoHandGrip>(out var grip) && grip.enabled)
        {
            grip.weight = 1f;
            typeof(TwoHandGrip).GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(grip, null);
        }
        var fingers = body.animator.GetComponent<HandGrip>();
        fingers.left = upperKey == "l_idle" ? 1 : 0; fingers.right = 1;
        fingers.ApplyNow();
    }

    static HeroBody Hero(int hero, Transform mark, int look = 0) => Hero(hero, mark.position, mark.rotation, look);

    static HeroBody Hero(int hero, Vector3 position, Quaternion rotation, int look = 0)
    {
        var root = new GameObject(hero == 0 ? "Knight-Marshal" : "Sorcerer");
        root.transform.SetPositionAndRotation(position, rotation);
        var body = HeroBody.Create(root.transform, new HeroLook(), 8, true);
        body.animator.GetComponent<HandGrip>().Setup();
        if (hero == 0)
        {
            KnightLooks.Dress(body, look);
            body.SetHeld(KnightLooks.HeldLength, true);
            PoseBattle(body, "l_idle", .41f, .41f);
        }
        else
        {
            try { body.DressSorcerer(look, null, null); }
            catch (Exception e) { Log.AppendLine("Sorcerer staff effects skipped in edit mode: " + e.Message); }
            PoseBattle(body, "s_idle_cast", .41f, .35f);
            body.SeatStaff(SorcererCatalogue.Current.looks[look]);
        }
        return body;
    }

    // ------------------------------------------------------------------ build-time probes (GMMusterHallBuild)

    /// The hero dressed (look 0) and posed in his battle idle with the root at `position`: how far his feet sit below
    /// the root (the mark is raised by it, so the feet stand on the floor) and where his chest is once lifted.
    public static (float lift, Vector3 chest) Probe(int hero, Vector3 position, Quaternion rotation)
    {
        var body = Hero(hero, position, rotation);
        try
        {
            var b = Baked(body);
            float lift = position.y - b.min.y;
            var chest = body.animator.GetBoneTransform(HumanBodyBones.Chest).position + Vector3.up * lift;
            return (lift, chest);
        }
        finally { Object.DestroyImmediate(body.transform.parent.gameObject); }
    }

    static readonly System.Text.RegularExpressions.Regex Drift = new("Ember|Spark|Smoke|Distortion|Trail");

    /// Approved mock v6 (HeroSelectMockV6.FireV6Part), the picked hand fire: the Rivals FX_Fireball_01 core and the
    /// AllIn1 VFX Real Fire, each sized from its own measured particle bounds and centred `up` over the open left palm,
    /// nudged 16 cm toward his facing; simulated in the effect's own space; ember / spark / smoke / trail children and the
    /// prefabs' own lights off; a small warm point light. `k` scales the v6 size (1.3 = a third larger). Built as an
    /// inactive world-sized template under `parent`; `anchor` = its root in the left-hand bone's space at this pose.
    public static GameObject BuildHandFire(Transform parent, Vector3 position, Quaternion rotation, float k, StringBuilder log, out Vector3 anchor)
    {
        var body = Hero(1, position, rotation);
        try
        {
            var hand = body.animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var root = new GameObject("Sorcerer hand fire (template)");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(PalmTop(body, 0), Quaternion.identity);
            root.transform.localScale = Vector3.one;
            (string path, float size, float up)[] parts =
            {
                ("Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Fireball_01.prefab", .15f * k, .12f * k),
                ("Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Real Fire.prefab", .40f * k, .19f * k),
            };
            uint seed = 51;
            foreach (var (path, size, up) in parts) FirePart(body, path, size, up, 2.6f, seed, root.transform, log);
            var b = FxBounds(root);
            var light = new GameObject("Hand fire light").AddComponent<Light>();
            light.transform.SetParent(root.transform, true); light.transform.position = b.center;
            light.type = LightType.Point; light.color = new Color32(255, 168, 86, 255); light.intensity = .15f; light.range = 1.1f;
            light.shadows = LightShadows.None;
            log?.AppendLine($"hand fire (x{k:F2} of v6): bounds {b.size.x * 100:F0} x {b.size.y * 100:F0} x {b.size.z * 100:F0} cm, centre {(b.center.y - PalmTop(body, 0).y) * 100:F0} cm over the palm; light .15 / 1.1 m");
            anchor = hand.InverseTransformPoint(root.transform.position);
            root.SetActive(false);
            return root;
        }
        finally { Object.DestroyImmediate(body.transform.parent.gameObject); }
    }

    static Vector3 PalmTop(HeroBody sorc, float up)
    {
        var hand = sorc.animator.GetBoneTransform(HumanBodyBones.LeftHand);
        var mid = sorc.animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
        return Vector3.Lerp(hand.position, mid.position, .6f) + Vector3.up * up;
    }

    static Bounds FxBounds(GameObject fx)
    {
        var rs = fx.GetComponentsInChildren<ParticleSystemRenderer>().Where(r => r.enabled && r.GetComponent<ParticleSystem>().particleCount > 0).ToArray();
        if (rs.Length == 0) return new Bounds(fx.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds);
        return b;
    }

    /// HeroSelectMockV5.ScaleFx: the root and every Local-mode system get the same factor; the others follow the root.
    static void ScaleFx(GameObject fx, float s)
    {
        fx.transform.localScale *= s;
        foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            if (main.scalingMode == ParticleSystemScalingMode.Local) { if (ps.transform != fx.transform) ps.transform.localScale *= s; }
            else main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }
    }

    /// Fixed seeds on every system (children too) and a warm-up simulation, so the effect always looks the same.
    public static void SeedAll(GameObject root, uint seed, float t)
    {
        foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (ps.transform.parent && ps.transform.parent.GetComponentInParent<ParticleSystem>(true)) continue;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (var c in ps.GetComponentsInChildren<ParticleSystem>(true)) { c.useAutoRandomSeed = false; c.randomSeed = ++seed; }
            ps.Simulate(t, true, true);
        }
    }

    static void FirePart(HeroBody sorc, string path, float size, float up, float t, uint seed, Transform parent, StringBuilder log)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? throw new FileNotFoundException(path);
        var target = PalmTop(sorc, up) + sorc.transform.parent.forward * .16f;
        GameObject Make(float s, Vector3 at)
        {
            var fx = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            fx.name = "Hand fire " + src.name;
            fx.transform.position = at; fx.transform.rotation = Quaternion.identity;
            ScaleFx(fx, s);
            foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true)) { var m = ps.main; m.simulationSpace = ParticleSystemSimulationSpace.Local; }
            foreach (var l in fx.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
                if (ps.transform != fx.transform && Drift.IsMatch(ps.name)) ps.gameObject.SetActive(false);
            SeedAll(fx, seed, t);
            return fx;
        }
        var trial = Make(1, target);
        var b = FxBounds(trial);
        float side = Mathf.Max(b.size.x, b.size.y, b.size.z);
        Vector3 offset = b.center - trial.transform.position;
        Object.DestroyImmediate(trial);
        float k = side > .001f ? size / side : 1;
        var made = Make(k, target - offset * k);
        var fb = FxBounds(made);
        for (int it = 0; it < 3 && fb.size.sqrMagnitude > 1e-6f; it++)
        {
            float got = Mathf.Max(fb.size.x, fb.size.y, fb.size.z);
            if (Mathf.Abs(got / size - 1) < .08f) break;
            var off = fb.center - made.transform.position;
            Object.DestroyImmediate(made);
            k *= size / got;
            made = Make(k, target - off * (size / got));
            fb = FxBounds(made);
        }
        log?.AppendLine($"  {Path.GetFileNameWithoutExtension(path)}: scale {k:F2}, bounds {fb.size.x * 100:F0} x {fb.size.y * 100:F0} x {fb.size.z * 100:F0} cm, centre {(fb.center.y - PalmTop(sorc, 0).y) * 100:F0} cm over palm");
    }

    static void SimulateParticles()
    {
        uint seed = 4100;
        foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).OrderBy(p => p.transform.position.x))
        {
            if (ps.transform.parent && ps.transform.parent.GetComponentInParent<ParticleSystem>()) continue;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed = false; ps.randomSeed = ++seed;
            ps.Simulate(2.6f, true, true);
        }
    }

    static Camera StageCamera(GMMusterHallStage stage, int hero)
    {
        var cam = new GameObject("Preview camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = stage.fieldOfView; cam.nearClipPlane = .1f; cam.farClipPlane = 80f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.02f, .014f, .011f);
        cam.cullingMask = ~(1 << 5); cam.allowHDR = true; cam.allowMSAA = true;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true; data.renderShadows = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        cam.transform.SetPositionAndRotation(stage.cameraPose[hero].position, stage.cameraPose[hero].rotation);
        return cam;
    }

    static Texture2D Render3D(Camera cam, int w, int h)
    {
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        var hdr = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.DefaultHDR, RenderTextureReadWrite.Linear, urp ? urp.msaaSampleCount : 1);
        var output = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var active = RenderTexture.active; bool srgb = GL.sRGBWrite;
        var image = new Texture2D(w, h, TextureFormat.RGB24, false);
        try
        {
            cam.aspect = w / (float)h;
            cam.targetTexture = hdr; cam.Render(); cam.Render();
            GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Graphics.Blit(hdr, output); RenderTexture.active = output;
            image.ReadPixels(new Rect(0, 0, w, h), 0, 0); image.Apply();
            return image;
        }
        finally
        {
            cam.targetTexture = null; GL.sRGBWrite = srgb; RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(output); RenderTexture.ReleaseTemporary(hdr);
        }
    }

    static float Luma(Color c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;

    /// Brightness of a screen box (mean and 98th percentile luma, 0..1 in the 8-bit output).
    static (float mean, float p98, float clipped) Region(Texture2D img, Vector2 centre, int half)
    {
        var values = new List<float>();
        for (int y = (int)centre.y - half; y <= centre.y + half; y++)
            for (int x = (int)centre.x - half; x <= centre.x + half; x++)
                if (x >= 0 && y >= 0 && x < img.width && y < img.height) values.Add(Luma(img.GetPixel(x, y)));
        if (values.Count == 0) return (0, 0, 0);
        values.Sort();
        return (values.Average(), values[(int)(values.Count * .98f) - 1 < 0 ? 0 : (int)(values.Count * .98f) - 1], values.Count(v => v > .97f) / (float)values.Count);
    }

    /// Both chosen states rendered in the editor (no UI) with brightness readings of the chosen hero's face, his body
    /// and the brightest fire, so the light can be tuned before a player build.
    public static void Preview(string Out)
    {
        Log.Clear();
        Directory.CreateDirectory(Out);
        try
        {
            var stage = Object.FindAnyObjectByType<GMMusterHallStage>();
            for (int chosen = 0; chosen < 2; chosen++)
            {
                var bodies = new HeroBody[2];
                for (int i = 0; i < 2; i++) bodies[i] = Hero(i, stage.spot[i]);
                stage.Apply(chosen);
                SimulateParticles();
                var fire = stage.AttachHandFire(bodies[1].animator.GetBoneTransform(HumanBodyBones.LeftHand));
                if (fire) Log.AppendLine($"hand fire attached, {Vector3.Distance(fire.transform.position, bodies[1].leftHand.position) * 100:F0} cm from the left hand");
                var cam = StageCamera(stage, chosen);
                const int w = 1920, h = 1080;
                var img = Render3D(cam, w, h);
                string name = chosen == 0 ? "editor_hall_knight.png" : "editor_hall_sorcerer.png";
                File.WriteAllBytes(Path.Combine(Out, name), img.EncodeToPNG());
                var head = bodies[chosen].animator.GetBoneTransform(HumanBodyBones.Head).position + Vector3.up * .06f;
                var chest = bodies[chosen].animator.GetBoneTransform(HumanBodyBones.Chest).position;
                Vector2 Px(Vector3 p) { cam.aspect = w / (float)h; var s = cam.WorldToViewportPoint(p); return new Vector2(s.x * w, s.y * h); }
                var face = Region(img, Px(head), 14);
                var torso = Region(img, Px(chest), 30);
                float fireBest = 0;
                foreach (var b in DaisBraziers)
                {
                    var f = Region(img, Px(new Vector3(b.x, stage.spot[0].position.y + 1.3f, b.z)), 30);
                    fireBest = Mathf.Max(fireBest, f.p98);
                }
                Log.AppendLine($"{name}: face mean {face.mean:F2} p98 {face.p98:F2} clipped {face.clipped:P0}; chest mean {torso.mean:F2} p98 {torso.p98:F2}; dais fire p98 {fireBest:F2}");
                Object.DestroyImmediate(cam.gameObject);
                foreach (var b in bodies) Object.DestroyImmediate(b.transform.parent.gameObject);
            }
        }
        catch (Exception e) { Log.AppendLine("FAILED " + e); throw; }
        finally
        {
            File.WriteAllText(Path.Combine(Out, "hall_preview.txt"), Log.ToString());
            Debug.Log("[MusterHall] preview\n" + Log);
        }
    }

    // ------------------------------------------------------------------ the Sorcerer robe side sheet

    static readonly string[] RobeCandidateIds =
        Enumerable.Range(1, 6).Select(n => $"FantasySorcerers_{n:00}").Concat(Enumerable.Range(1, 6).Select(n => $"FantasyKnights_{n:00}")).ToArray();

    static Material Preset(string id)
    {
        string collection = id.Substring(0, id.LastIndexOf('_'));
        return AssetDatabase.LoadAssetAtPath<Material>($"Assets/Synty/SidekickCharacters/Characters/{collection}/{id}/Materials/{id}.mat")
            ?? throw new FileNotFoundException("Missing Sidekick preset " + id);
    }

    /// The Sorcerer (shipped look 0, the Hedge sorcerer) on the hall dais in one shipped Sidekick colour set.
    static Texture2D RobeTile(GMMusterHallStage stage, string preset, int w, int h)
    {
        var cat = SorcererCatalogue.Current;
        var keep = cat.looks[0].preset;
        try
        {
            cat.looks[0].preset = Preset(preset);
            stage.Apply(1);
            var body = Hero(1, stage.spot[1]);
            try
            {
                var cam = StageCamera(stage, 1);
                var b = Baked(body);
                cam.fieldOfView = 16f;
                cam.transform.LookAt(b.center + Vector3.up * .05f);
                var img = Render3D(cam, w, h);
                Object.DestroyImmediate(cam.gameObject);
                return img;
            }
            finally { Object.DestroyImmediate(body.transform.parent.gameObject); }
        }
        finally { cat.looks[0].preset = keep; }
    }

    /// Every candidate shipped colour set, one tile each, to pick from (Logs/hero_select_mock/robe_candidates/).
    public static void RobeCandidates(string dir)
    {
        Directory.CreateDirectory(dir);
        var stage = Object.FindAnyObjectByType<GMMusterHallStage>();
        SimulateParticles();
        foreach (var id in RobeCandidateIds)
        {
            var tile = RobeTile(stage, id, 600, 900);
            File.WriteAllBytes($"{dir}/{id}.png", tile.EncodeToPNG());
            Object.DestroyImmediate(tile);
        }
    }

    /// The side sheet for the owner: GM_ROBE_PICK = comma-separated preset ids (4 to 6), each labelled with its name.
    public static void RobeSheet(string Out, string pickList)
    {
        var picks = pickList.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
        if (picks.Length < 4 || picks.Length > 6) throw new ArgumentException("GM_ROBE_PICK needs 4 to 6 preset ids");
        const int tw = 600, th = 900, label = 90, W = 1920;
        int cols = picks.Length <= 3 ? picks.Length : 3, rows = (picks.Length + cols - 1) / cols;
        int H = rows * (th + label) + 120;
        {
            var stage = Object.FindAnyObjectByType<GMMusterHallStage>();
            SimulateParticles();
            var tiles = picks.Select(id => RobeTile(stage, id, tw, th)).ToArray();
            // Lay the tiles and their labels out on a canvas in the game's menu style and render it.
            var uiCam = new GameObject("Sheet camera").AddComponent<Camera>();
            uiCam.enabled = false; uiCam.cullingMask = 1 << 5; uiCam.orthographic = true;
            uiCam.clearFlags = CameraClearFlags.SolidColor; uiCam.backgroundColor = new Color32(14, 12, 11, 255);
            uiCam.transform.position = new Vector3(0, -900, 0);
            var udata = uiCam.GetUniversalAdditionalCameraData(); udata.renderPostProcessing = false; udata.antialiasing = AntialiasingMode.None;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            uiCam.targetTexture = rt;
            var go = new GameObject("Robe sheet", typeof(RectTransform)) { layer = 5 };
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = uiCam; canvas.planeDistance = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            var style = new GMMenuStyle(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gravemarch/UI/GMUIRoot.prefab").GetComponent<GMUIRoot>());
            var root = GMMenuStyle.Node(go.transform, "Sheet", 0, 0, W, H);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f); root.anchoredPosition = Vector2.zero;
            style.Label(root, "SORCERER ROBE OPTIONS: shipped Sidekick colour sets (none purple, indigo or blue with gold)", 40, 20, W - 80, 80, 34, GMMenuStyle.Parchment, true, true);
            float left = (W - cols * tw - (cols - 1) * 20) / 2f;
            for (int i = 0; i < picks.Length; i++)
            {
                float x = left + (i % cols) * (tw + 20), y = 120 + (i / cols) * (th + label);
                var img = GMMenuStyle.Node(root, picks[i], x, y, tw, th).gameObject.AddComponent<RawImage>();
                img.texture = tiles[i];
                style.Label(root, picks[i].Replace('_', ' '), x, y + th + 6, tw, label - 12, GMMenuStyle.BodySize, GMMenuStyle.Gold, true);
            }
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
            Canvas.ForceUpdateCanvases();
            uiCam.Render();
            var active = RenderTexture.active; RenderTexture.active = rt;
            var sheet = new Texture2D(W, H, TextureFormat.RGB24, false);
            sheet.ReadPixels(new Rect(0, 0, W, H), 0, 0); sheet.Apply();
            RenderTexture.active = active;
            File.WriteAllBytes(Path.Combine(Out, "sorcerer_robe_options.png"), sheet.EncodeToPNG());
            Debug.Log("[MusterHall] robe sheet: " + string.Join(", ", picks));
        }
    }
}
#endif
