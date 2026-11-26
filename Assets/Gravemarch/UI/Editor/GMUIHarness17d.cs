#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI round 17d: every menu screen, shot "before" (the prefab as it is) or "after" (rebuilt), so the owner
/// sees each screen move to the dark-oak family in pairs.
///   Tools/RunUnity.ps1 -Method GMUIHarness17d.ShootBefore      (the current prefab, no rebuild)
///   Tools/RunUnity.ps1 -Method GMUIHarness17d.BuildAndShootAfter
/// Output docs/shots/round17d/before_*.png and after_*.png (fake GameState; stage pictures are World's renders).
public static class GMUIHarness17d
{
    const string Out = "docs/shots/round17d";
    static Camera cam;
    static GMUIRoot root;
    static Image stage;
    static StringBuilder notes;
    static string prefix;

    public static void ShootBefore() { Shoot("before_"); }
    public static void BuildAndShootAfter() { GMUIBuilder.Build(); Shoot("after_"); }
    public static void BuildAndShootCrest() { GMUIBuilder.Build(); crestOnly = true; Shoot("after_"); crestOnly = false; }
    static bool crestOnly;

    static void Shoot(string pre)
    {
        prefix = pre;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory(Out);
        notes = new StringBuilder();
        cam = GMUIShots.MakeCamera(Color.black);
        var sc = GMUIShots.MakeCanvas(cam); sc.sortingOrder = 0; sc.planeDistance = 20;
        stage = new GameObject("Stage_Plate", typeof(RectTransform)).AddComponent<Image>();
        stage.transform.SetParent(sc.transform, false);
        stage.rectTransform.anchorMin = stage.rectTransform.anchorMax = stage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        stage.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GMUIBuilder.PrefabPath));
        root = go.GetComponent<GMUIRoot>();
        root.canvas.renderMode = RenderMode.ScreenSpaceCamera; root.canvas.worldCamera = cam; root.canvas.planeDistance = 5; root.canvas.sortingOrder = 100;
        PlayerPrefs.DeleteKey("gm.volume"); PlayerPrefs.DeleteKey("gm.vsync"); PlayerPrefs.DeleteKey("gm.dmgnum");
        root.Init();
        GMUIFake.Fill();

        Stage(null);
        if (crestOnly)
        {
            Shot("title_crest", FlowState.Title, "Title menu with the crimson rail and crest back");
            root.OpenOptions(); Shot("title_options_crest", FlowState.Title, "Options with the rail and crest"); root.CloseOverlays();
            Stage("battle_04_gameplay_chapel.png");
            Shot("pause_crest", FlowState.Paused, "Pause with the rail and crest on the Paused menu");
            File.AppendAllText(Out + "/README.txt", "\n" + notes.ToString());
            return;
        }
        Shot("title", FlowState.Title, "Title menu");
        root.OpenOptions(); Shot("title_options", FlowState.Title, "Options from the title"); root.CloseOverlays();
        root.OpenCredits(); Shot("credits", FlowState.Title, "Credits"); root.CloseOverlays();

        root.Apply(FlowState.CreateHero); Canvas.ForceUpdateCanvases(); GMUIFake.Fill();
        string heroFile = "docs/shots/core2/02_preview_default.png";
        if (File.Exists(heroFile))
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false); tex.LoadImage(File.ReadAllBytes(heroFile));
            var rt = new RenderTexture(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(tex, rt);
            GameState.HeroPreviewRT = rt;
        }
        Shot("create_hero", FlowState.CreateHero, "Create Hero (the preview is Core's render from docs/shots/core2)");
        GameState.HeroPreviewRT = null;

        Stage("wide_02_full_mid_5held_1selected.png");
        Shot("map_selected", FlowState.ConquestMap, "Conquest map, a Lord province selected: the left column, the legend, the province panel with its pickers");
        GameState.SelectedProvinceId = null;
        Shot("map_nothing_selected", FlowState.ConquestMap, "Conquest map, nothing selected (hint plate, tags)");
        GMUIFake.Fill();

        Stage("battle_04_gameplay_chapel.png");
        Shot("pause", FlowState.Paused, "Pause (already dark oak in round 17c)");
        root.OpenOptions(); Shot("pause_options", FlowState.Paused, "Options from the pause menu"); root.CloseOverlays();

        GameState.Flow = FlowState.Result; root.Apply(FlowState.Result);
        root.result.Show(GMUIFake.Result(true));
        Shot("result_won", FlowState.Result, "Province taken", () => root.result.Evaluate(6.3f));
        root.result.Show(GMUIFake.Result(false));
        Shot("result_lost", FlowState.Result, "Defeat", () => root.result.Evaluate(6.3f));

        File.AppendAllText(Out + "/README.txt", "\n" + notes.ToString());
        Debug.Log("[GMUI] round 17d harness done (" + pre + ")");
    }

    static void Stage(string sprite)
    {
        var s = sprite != null ? GMUIBuilder.WorldPlate(sprite) : null;
        stage.gameObject.SetActive(s != null);
        if (s == null) return;
        stage.sprite = s; stage.GetComponent<AspectRatioFitter>().aspectRatio = s.rect.width / s.rect.height;
    }

    static void Shot(string name, FlowState flow, string note, System.Action after = null)
    {
        GameState.Flow = flow;
        root.Apply(flow);
        if (root.battle.gameObject.activeInHierarchy) root.battle.Refresh();
        if (root.map.gameObject.activeInHierarchy) root.map.Refresh();
        if (root.createHero.gameObject.activeInHierarchy) root.createHero.Load();
        if (root.pause.gameObject.activeInHierarchy) root.pause.Refresh();
        if (root.options.gameObject.activeInHierarchy) root.options.Load();
        if (root.objectiveMarker) root.objectiveMarker.Refresh();
        for (int pass = 0; pass < 3; pass++)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var lg in root.GetComponentsInChildren<LayoutGroup>(false)) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)lg.transform);
        }
        if (root.map.gameObject.activeInHierarchy) root.map.Refresh();
        after?.Invoke();
        Canvas.ForceUpdateCanvases();
        GMUIShots.Capture(cam, Out + "/" + prefix + name + ".png");
        notes.AppendLine(prefix + name + ".png  " + note);
    }
}
#endif
