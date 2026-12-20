// Roadmap step 11 (owner, 2026-12-04): the Muster Hall. Builds the hall scene from owned Synty props (as the approved mock
// still v6_dir1_D, Sandbox/HeroSelectMock), the lane's test players, editor light previews and the Sorcerer robe sheet.
// Run: Tools\RunUnity.ps1 -Method GMMusterHallBuild.<Method>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravemarch.Core;
using Gravemarch.CoreEditor;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class GMMusterHallBuild
{
    const string ScenePath = GMCoreBuild.MusterHallScene;
    const string GradePath = "Assets/Gravemarch/UI/Scenes/MusterHall_Grade.asset";
    const string DF = "Assets/Synty/PolygonDarkFortress/Prefabs/";
    const string DFa = "Assets/Synty/PolygonDarkFantasy/Prefabs/";
    const string DR = "Assets/Synty/PolygonDungeonRealms/Prefabs/";
    const string FX = "Assets/Synty/PolygonParticleFX/Prefabs/";
    const string Out = "Logs/hero_select_mock";
    static readonly StringBuilder Log = new();

    static float Env(string key, float fallback) =>
        float.TryParse(Environment.GetEnvironmentVariable(key), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : fallback;

    // ------------------------------------------------------------------ the scene

    // Owner-approved still v6_dir1_D (2026-12-05), ported from Sandbox/HeroSelectMock (V2 Direction 1, V3 Armoury D,
    // V4 floor line, V6 hand fire): the armoury with the hearth on the left, both heroes on one floor line in front of
    // the arches (Knight-Marshal at x 0, Sorcerer at x 2.5, z 0), turned toward the camera; one fixed wide camera.
    static readonly Vector3[] HeroAt = { new(0, 0, 0), new(2.5f, 0, 0) };
    // The mock's camera, solved there for the Knight's body box 395..800 px centred at x 640 (v4..v6 report):
    // fov 34, 7.21 m back, 1.35 m high, pitch 2.67, x 1.21.
    static readonly Vector3 CameraAt = new(1.21f, 1.35f, -7.21f);
    const float CameraPitch = 2.67f, CameraFov = 34f;
    static readonly Vector3 FaceToward = new(1.05f, 1.5f, -8f);   // the mock's camera guess both heroes turn toward
    static readonly Color32 Ember = new(255, 146, 62, 255);
    const float WallZ = .7f;
    static readonly List<ParticleSystem> Fires = new();

    [MenuItem("Gravemarch/UI/Build Muster Hall scene")]
    public static void BuildScene()
    {
        Log.Clear();
        Fires.Clear();
        if (!AssetDatabase.IsValidFolder("Assets/Gravemarch/UI/Scenes")) AssetDatabase.CreateFolder("Assets/Gravemarch/UI", "Scenes");
        int pc = Array.IndexOf(QualitySettings.names, "PC");
        if (pc >= 0) QualitySettings.SetQualityLevel(pc, true);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // The look catalogues, only to dress and pose the heroes for the measurements; removed before the save.
        var temp = new List<GameObject> { KnightLooksBuild.Install(scene) };
        var sorc = SorcererSandboxBuild.Install(scene);
        sorc.GetComponent<SorcererCatalogue>().PreviewSources();
        temp.Add(sorc);
        var hall = new GameObject("Muster Hall").transform;
        var stageGo = new GameObject("Muster Hall stage");
        var stage = stageGo.AddComponent<GMMusterHallStage>();
        var marks = new Transform[2];
        var chest = new Vector3[2];
        for (int i = 0; i < 2; i++)
        {
            var dir = FaceToward - HeroAt[i]; dir.y = 0;
            var rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            var (lift, c) = GMMusterHallRender.Probe(i, HeroAt[i], rot);
            marks[i] = new GameObject(i == 0 ? "Knight-Marshal" : "Sorcerer").transform;
            marks[i].SetParent(stageGo.transform, false);
            marks[i].SetPositionAndRotation(HeroAt[i] + Vector3.up * lift, rot);
            chest[i] = c;
            Log.AppendLine($"hero {i}: mark {marks[i].position.ToString("F3")} yaw {rot.eulerAngles.y:F1}, feet lift {lift * 100:F1} cm, chest {c.ToString("F2")}");
        }
        stage.spot = marks;
        stage.fieldOfView = Env("GM_HALL_FOV", CameraFov);
        var pose = new GameObject("Camera").transform;
        pose.SetParent(stageGo.transform, false);
        pose.SetPositionAndRotation(CameraAt, Quaternion.Euler(CameraPitch, 0, 0));
        stage.cameraPose = new[] { pose, pose };
        Armoury(hall, stage, chest);
        stage.flare = AssetDatabase.LoadAssetAtPath<GameObject>(FX + "FX_Sparks_01.prefab");
        float k = Env("GM_HALL_HANDFIRE", 1.3f);
        stage.handFire = GMMusterHallRender.BuildHandFire(stageGo.transform, marks[1].position, marks[1].rotation, k, Log, out stage.handFireAnchor);
        // The room's fires: fixed seeds (children too), so every visit starts the same.
        uint seed = 4100;
        foreach (var ps in Fires.Where(p => p).OrderBy(p => p.transform.position.x).ThenBy(p => p.transform.position.y))
            foreach (var c in ps.GetComponentsInChildren<ParticleSystem>(true)) { c.useAutoRandomSeed = false; c.randomSeed = ++seed; }
        stage.fires = Fires.Where(p => p).ToArray();
        foreach (var t in temp) Object.DestroyImmediate(t);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory(Out);
        File.WriteAllText(Path.Combine(Out, "hall_build.txt"), Log.ToString());
        Debug.Log("[MusterHall] scene saved " + ScenePath + "\n" + Log);
    }

    static GameObject Place(Transform parent, string path, Vector3 pos, float yaw = 0, float scale = 1)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? throw new FileNotFoundException(path);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        go.transform.localScale *= scale;
        return go;
    }

    static Bounds RendererBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
        var b = rs[0].bounds; foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds);
        return b;
    }

    /// Places a prefab so its renderer bounds' bottom-centre sits at `at` after the yaw (HeroSelectMockV3.PB).
    static GameObject PB(Transform parent, string path, Vector3 at, float yaw = 0, float scale = 1)
    {
        var go = Place(parent, path, Vector3.zero, yaw, scale);
        var b = RendererBounds(go);
        go.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
        return go;
    }

    static ParticleSystem FireOf(GameObject fx) => fx.GetComponent<ParticleSystem>() ?? fx.GetComponentInChildren<ParticleSystem>(true);

    static GameObject Flame(Transform parent, GameObject holder, float scale, float dim)
    {
        var b = RendererBounds(holder);
        var f = Place(parent, DF + "FX/FX_Fire_01.prefab", new Vector3(b.center.x, b.max.y - .06f, b.center.z), 0, scale);
        Dim(f, dim);
        Fires.Add(FireOf(f));
        return f;
    }

    /// A wall bowl-torch (SM_Prop_Torch_02) at a pillar face, facing the camera, flame dimmed, small warm light.
    static Light Bowl(Transform set, Transform rig, Vector3 at, float light, float range, float fire)
    {
        var t = Place(set, DF + "Props/SM_Prop_Torch_02.prefab", at, 180);
        Flame(set, t, fire, .3f);
        var b = RendererBounds(t);
        var l = PointLight(rig, new Vector3(b.center.x, b.max.y + .25f, b.min.z - .25f), Ember, light, range, false);
        l.name = "Sconce light";
        return l;
    }

    static void Floor(Transform set, float x0, float x1, float z0, float z1)
    {
        for (float x = x0; x < x1; x += 2.5f)
            for (float z = z0; z < z1; z += 2.5f)
                Place(set, DF + "Buildings/SM_Bld_Floor_Tile_0" + (1 + (int)Mathf.Abs(x * 7 + z * 3) % 4) + ".prefab", new Vector3(x + 2.5f, 0, z));
    }

    static Light Spot(Transform parent, string name, Vector3 from, Vector3 at, Color c, float intensity, float angle, float range, bool shadows)
    {
        var spot = new GameObject(name).AddComponent<Light>();
        spot.transform.SetParent(parent);
        spot.type = LightType.Spot; spot.color = c;
        spot.transform.position = from; spot.transform.LookAt(at);
        spot.spotAngle = angle; spot.innerSpotAngle = angle * .4f; spot.intensity = intensity; spot.range = range;
        spot.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        return spot;
    }

    /// HeroSelectMockV3.Armoury (variant D) with the v4 floor line and the mock's Direction 1 light rig per hero.
    static void Armoury(Transform set, GMMusterHallStage stage, Vector3[] chest)
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.25f, .19f, .155f) * Env("GM_HALL_AMBIENT", 1f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(.08f, .06f, .045f); RenderSettings.fogDensity = .014f;
        Floor(set, -22.5f, 22.5f, -15f, 5f);
        for (int k = -7; k <= 7; k++)
        {
            float pivot = 2.5f * k + 1.25f;
            bool hearth = k == -1 || k == -2;
            Place(set, DF + "Buildings/" + (hearth ? "SM_Bld_Wall_01" : "SM_Bld_Wall_Arch_02") + ".prefab", new Vector3(pivot, 0, hearth ? WallZ + .9f : WallZ));
            if (!hearth) Place(set, DF + "Buildings/SM_Bld_Wall_01.prefab", new Vector3(pivot, 0, WallZ + 1.2f));
            Place(set, DF + "Buildings/SM_Bld_Wall_01.prefab", new Vector3(pivot, 3f, WallZ));
            Place(set, DF + "Buildings/SM_Bld_Wall_01.prefab", new Vector3(pivot, 6f, WallZ));
            if (k != -1) Place(set, DF + "Buildings/SM_Bld_Pillar_01.prefab", new Vector3(pivot, 0, WallZ - .28f));
            Place(set, DF + "Buildings/SM_Bld_Pillar_01.prefab", new Vector3(pivot, 3.01f, WallZ - .28f));
        }
        // The hearth: the Dungeon Realms wall fireplace, set into the wall left of the Knight-Marshal, its fire dimmed.
        var fire = PB(set, DR + "Environments/SM_Env_Dwarf_Wall_Fireplace_01.prefab", new Vector3(-2.65f, 0, WallZ + .55f), 180, .55f);
        var fb = RendererBounds(fire);
        var mouth = new Vector3(fb.center.x, .18f, fb.min.z + .75f);
        var fl = Place(set, DF + "FX/FX_Fire_01.prefab", mouth, 0, .8f);
        Dim(fl, .2f);
        Fires.Add(FireOf(fl));
        Log.AppendLine($"hearth bounds {fb.min.ToString("F2")}..{fb.max.ToString("F2")}");
        // Weapon racks and shields in the niches and on the pillars; dark banners above.
        PB(set, DR + "Props/SM_Prop_Dwarf_Weapon_Rack_04.prefab", new Vector3(1.2f, 0, .1f), 90, .5f);
        PB(set, DR + "Props/SM_Prop_Dwarf_Weapon_Rack_04.prefab", new Vector3(3.95f, 0, .3f), 90, .6f);
        PB(set, DFa + "Props/SM_Prop_Rack_Weapon_01.prefab", new Vector3(-.95f, 0, .55f), 180, .8f);
        string[] shields = { "SM_Wep_Shield_05", "SM_Wep_Shield_02", "SM_Wep_Shield_06", "SM_Wep_Shield_02", "SM_Wep_Shield_05" };
        float[] sx = { -1.25f, 1.25f, 3.75f, 6.25f, 8.75f };
        for (int i = 0; i < sx.Length; i++)
            PB(set, DR + "Weapons/" + shields[i] + ".prefab", new Vector3(sx[i], 2.6f, -.12f), 180, .6f);
        foreach (float x in new[] { 0f, 2.5f })
            Place(set, DF + "Props/SM_Prop_Banner_02.prefab", new Vector3(x, 4.75f, WallZ - .05f), 0, .5f);

        var rig = new GameObject("Light rig").transform;
        rig.SetParent(stage.transform, false);
        HeroLights(stage, rig, chest);
        // Hearth: the main warm source, broad, reaching the Knight-Marshal's side and the floor.
        PointLight(rig, new Vector3(fb.center.x + .9f, 1.1f, fb.min.z - 1.7f), new Color32(255, 140, 60, 255), 4.5f, 9f, true).name = "Hearth light";
        var hearthMouth = PointLight(rig, mouth + new Vector3(0, .35f, -.1f), new Color32(255, 120, 50, 255), 1.1f, 1.5f, false);
        hearthMouth.name = "Hearth mouth";
        var bowls = new List<Light>();
        foreach (float x in new[] { 3.75f, 6.25f })
            bowls.Add(Bowl(set, rig, new Vector3(x, 1.75f, -.06f), 1.1f, 3.4f, .05f));
        PointLight(rig, new Vector3(4.2f, 2.2f, -1.2f), new Color32(255, 180, 120, 255), 1.6f, 5f, false).name = "Right warm fill";
        PointLight(rig, new Vector3(2.5f, 4.2f, WallZ - 1.3f), new Color32(255, 170, 110, 255), 2.2f, 6f, false).name = "Wall warm";
        PointLight(rig, new Vector3(1f, 3.8f, -4.2f), new Color32(255, 205, 165, 255), 3.5f, 12f, false).name = "Room fill";
        var cold = new GameObject("Cold window").AddComponent<Light>();
        cold.transform.SetParent(rig);
        cold.type = LightType.Directional; cold.color = new Color32(150, 172, 200, 255); cold.intensity = .3f;
        cold.transform.rotation = Quaternion.Euler(50, 220, 0); cold.shadows = LightShadows.Soft;
        // A choice flares the fire beside the chosen hero: the hearth for the Knight-Marshal, the near wall bowl for the Sorcerer.
        stage.brazier = new[] { hearthMouth, bowls[0] };
        stage.flareAt = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            var t = new GameObject("Flare " + i).transform;
            t.SetParent(stage.transform);
            t.position = i == 0 ? mouth + new Vector3(0, .2f, -.15f) : bowls[0].transform.position + Vector3.down * .2f;
            stage.flareAt[i] = t;
        }
        GradeD(stage.transform);
    }

    /// The mock's Direction 1 rig per hero: a warm key spot high in front, a rim spot from behind and a soft face key.
    /// The chosen hero's key is one spotlight that glides between the two poses; the other keeps his own key at
    /// `otherLight` (0.85, the mock's Sorcerer strength) and his rim and face key at the same share.
    static void HeroLights(GMMusterHallStage stage, Transform rig, Vector3[] chest)
    {
        const float key = 85f, other = .85f;
        Color keyColour = new Color32(255, 226, 186, 255);
        Color[] rimColour = { new Color32(200, 215, 230, 255), new Color32(232, 220, 196, 255) };
        stage.otherLight = other;
        stage.spotPose = new Transform[2];
        stage.lit = new GameObject[2]; stage.shade = new GameObject[2];
        for (int hero = 0; hero < 2; hero++)
        {
            Vector3 c = chest[hero];
            var pose = new GameObject(hero == 0 ? "Key, Knight-Marshal" : "Key, Sorcerer").transform;
            pose.SetParent(rig);
            pose.position = c + new Vector3(-.4f, 4.4f, -3.0f);
            pose.LookAt(c + Vector3.down * .3f);
            stage.spotPose[hero] = pose;
            var lit = new GameObject(hero == 0 ? "Own lights, Knight-Marshal" : "Own lights, Sorcerer");
            lit.transform.SetParent(rig, false);
            Spot(lit.transform, "Rim spot", c + new Vector3(.6f, .95f, 1.05f), c + Vector3.down * .15f, rimColour[hero], 5f, 70f, 2.4f, false);
            PointLight(lit.transform, c + new Vector3(.3f, .35f, -1.5f), new Color32(255, 214, 176, 255), 1.8f, 2.8f, false).name = "Face key";
            stage.lit[hero] = lit;
            var shade = new GameObject(hero == 0 ? "Key aside, Knight-Marshal" : "Key aside, Sorcerer");
            shade.transform.SetParent(rig, false);
            Spot(shade.transform, "Key", pose.position, c + Vector3.down * .3f, keyColour, key * other, 24f, 7.5f, true);
            stage.shade[hero] = shade;
        }
        stage.spotlight = Spot(rig, "Hero spotlight", stage.spotPose[0].position, chest[0] + Vector3.down * .3f, keyColour, key, 24f, 7.5f, true);
        // Saved at full strength; GMMusterHallStage.Apply scales them from these values at run time.
        stage.shade[0].SetActive(false);
    }

    /// HeroSelectMockV3.GradeV3 with the variant D values.
    static void GradeD(Transform parent)
    {
        var volume = new GameObject("Grade").AddComponent<Volume>();
        volume.transform.SetParent(parent);
        volume.isGlobal = true; volume.priority = 100;
        AssetDatabase.DeleteAsset(GradePath);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, GradePath);
        var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
        var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(1.1f); bloom.intensity.Override(.35f); bloom.scatter.Override(.6f);
        var vig = profile.Add<Vignette>(true); vig.intensity.Override(.18f); vig.smoothness.Override(.45f); vig.color.Override(Color.black);
        var adjust = profile.Add<ColorAdjustments>(true);
        adjust.postExposure.Override(Env("GM_HALL_EXPOSURE", .35f)); adjust.contrast.Override(10f); adjust.saturation.Override(14f);
        foreach (var c in profile.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        volume.sharedProfile = profile;
        Log.AppendLine("grade: exposure .35, vignette .18, saturation 14, contrast 10, ACES, bloom threshold 1.1 intensity .35");
    }

    /// Owner: the fire must not outshine the chosen hero. The flames keep their shipped material; only the particle
    /// systems' own start colour is darkened (alpha kept).
    static void Dim(GameObject fx, float k)
    {
        foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main; var c = main.startColor;
            Color D(Color x) => new(x.r * k, x.g * k, x.b * k, x.a);
            switch (c.mode)
            {
                case ParticleSystemGradientMode.Color: main.startColor = D(c.color); break;
                case ParticleSystemGradientMode.TwoColors: main.startColor = new ParticleSystem.MinMaxGradient(D(c.colorMin), D(c.colorMax)); break;
                default: Log.AppendLine($"fire {ps.name}: start colour mode {c.mode} kept"); break;
            }
        }
    }

    static Light PointLight(Transform parent, Vector3 world, Color c, float intensity, float range, bool shadows)
    {
        var g = new GameObject("Light");
        g.transform.SetParent(parent, true); g.transform.position = world;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        return l;
    }

    // ------------------------------------------------------------------ the GMUIRoot prefab: drop the create-hero layer

    public static void RemoveCreateHeroLayer()
    {
        const string path = "Assets/Gravemarch/UI/GMUIRoot.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var layers = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "CreateHero").ToArray();
            foreach (var t in layers) Object.DestroyImmediate(t.gameObject);
            int missing = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Debug.Log($"[MusterHall] GMUIRoot: removed {layers.Length} CreateHero layer(s); missing scripts left: {missing}");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // ------------------------------------------------------------------ players

    /// The lane's test player (debug panel on) with its own product name, so it never shares the game's save folder,
    /// PlayerPrefs or Player.log.
    public static void Player() { BuildScene(); RemoveCreateHeroLayer(); Build("Builds/HeroSelect/Gravemarch.exe", " HeroSelect", "GM_DEBUG"); }
    public static void PlayerOnly() => Build("Builds/HeroSelect/Gravemarch.exe", " HeroSelect", "GM_DEBUG");
    /// The owner's sandbox: opens straight on step 1 of character select (the hall's hero step) with 2 Lords beaten (saves
    /// beside the exe). C6: the launch files in tools/CharselSandbox (one .bat per state, each with its own -savedir beside
    /// the exe) are copied next to Gravemarch.exe.
    public static void SandboxPlayer()
    {
        const string exe = "Builds/HeroSelectSandbox/Gravemarch.exe";
        Build(exe, " Hall Sandbox", "GM_DEBUG", "GM_HALL_SANDBOX");
        CopyLaunchFiles(Path.GetDirectoryName(exe));
    }

    /// tools/CharselSandbox/*.bat -> the sandbox exe's folder (overwrites older copies; nothing else is touched).
    static void CopyLaunchFiles(string exeDir)
    {
        string source = Path.Combine(Directory.GetCurrentDirectory(), "tools", "CharselSandbox");
        if (!Directory.Exists(source)) { Debug.LogWarning("[MusterHall] no launch files at " + source); return; }
        var files = Directory.GetFiles(source, "*.bat");
        foreach (string file in files) File.Copy(file, Path.Combine(exeDir, Path.GetFileName(file)), true);
        Debug.Log($"[MusterHall] {files.Length} charsel launch file(s) copied beside the sandbox exe ({exeDir})");
    }
    public static void SceneAndPreview() { BuildScene(); RemoveCreateHeroLayer(); Preview(); }
    public static void BothPlayers() { Player(); SandboxPlayer(); }
    public static void SceneAndPlayers() { BuildScene(); Preview(); PlayerOnly(); SandboxPlayer(); }
    public static void SceneAndBothPlayers() { BuildScene(); PlayerOnly(); SandboxPlayer(); }
    public static void PlayersOnly() { PlayerOnly(); SandboxPlayer(); }
    public static void PlayersAndSheet() { PlayerOnly(); SandboxPlayer(); RobeSheet(); }
    public static void PlayersAndRobes() { Player(); SandboxPlayer(); RobeCandidatesRender(); }

    static void Build(string path, string productSuffix, params string[] defines)
    {
        GMSandboxBuild.CheckClips();
        var scenes = GMCoreBuild.SceneList();
        if (!scenes.Contains(ScenePath)) throw new BuildFailedException("The Muster Hall scene is missing: run BuildScene first.");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string product = PlayerSettings.productName;
        bool timing = PlayerSettings.enableFrameTimingStats;
        try
        {
            PlayerSettings.productName = product + productSuffix;
            PlayerSettings.enableFrameTimingStats = true;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes, locationPathName = path, target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None, extraScriptingDefines = defines,
            });
            Debug.Log($"[MusterHall] player {r.summary.result}, {r.summary.totalSize / 1048576f:0.0} MB, {r.summary.totalErrors} errors, into {path} ({string.Join(" ", defines)})");
            if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
        finally
        {
            PlayerSettings.productName = product;
            PlayerSettings.enableFrameTimingStats = timing;
        }
    }

    // ------------------------------------------------------------------ editor renders (GMMusterHallRender, game assembly)

    static void OpenWithCatalogues()
    {
        int pc = Array.IndexOf(QualitySettings.names, "PC");
        if (pc >= 0) QualitySettings.SetQualityLevel(pc, true);
        ShaderUtil.allowAsyncCompilation = false;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        KnightLooksBuild.Install(scene);
        SorcererSandboxBuild.Install(scene).GetComponent<SorcererCatalogue>().PreviewSources();
    }

    static void Rendered(Action render)
    {
        try { OpenWithCatalogues(); render(); }
        finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
    }

    /// Both chosen states rendered in the editor with brightness readings (light tuning before a player build).
    public static void Preview() => Rendered(() => GMMusterHallRender.Preview(Out));
    /// Every shipped colour-set candidate for the Sorcerer robe, one tile each, to pick from.
    public static void RobeCandidatesRender() => Rendered(() => GMMusterHallRender.RobeCandidates(Out + "/robe_candidates"));
    /// The owner's side sheet: GM_ROBE_PICK = 4 to 6 comma-separated preset ids.
    public static void RobeSheet() => Rendered(() => GMMusterHallRender.RobeSheet(Out, Environment.GetEnvironmentVariable("GM_ROBE_PICK") ?? ""));
}
