#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: renders Synty's INTERFACE Dark Fantasy prefabs as shipped and dumps their hierarchies,
/// so the UI is composed from what the kit really looks like. Output: docs/ui2_survey/.
public static class GMUISurvey
{
    const string Hud = "Assets/Synty/InterfaceDarkFantasyHUD/Prefabs/";
    const string Men = "Assets/Synty/InterfaceDarkFantasyMenus/Prefabs/";
    const string OutDir = "docs/ui2_survey";

    public static void EnsureTMP()
    {
        if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro")) return;
        string pkg = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
        AssetDatabase.ImportPackage(pkg, false);
        AssetDatabase.Refresh();
        Debug.Log("[GMUI] imported TMP Essential Resources");
    }

    public static void ImportTMP() { EnsureTMP(); }

    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        var full = new[]
        {
            Hud + "_PreMadeHUDs/Screen_DarkFantasy_HUD_ARPG_01", Hud + "_PreMadeHUDs/Screen_DarkFantasy_HUD_ARPG_02",
            Hud + "_PreMadeHUDs/Screen_DarkFantasy_HUD_3rdPerson_01", Hud + "_PreMadeHUDs/Screen_DarkFantasy_HUD_SoulsLike_01",
            Hud + "Input_Interactions/HUD_DarkFantasy_Inventory_Character_01",
            Men + "Screens/Screen_DarkFantasyMenus_Title_01", Men + "Screens/Screen_DarkFantasyMenus_Title_02",
            Men + "Screens/Screen_DarkFantasyMenus_MainMenu_01", Men + "Screens/Screen_DarkFantasyMenus_MainMenu_02",
            Men + "Screens/Screen_DarkFantasyMenus_MainMenu_03", Men + "Screens/Screen_DarkFantasyMenus_MainMenu_04",
            Men + "Screens/Screen_DarkFantasyMenus_Settings_01", Men + "Screens/Screen_DarkFantasyMenus_Credits_01",
            Men + "Screens/Screen_DarkFantasyMenus_Death_01", Men + "Screens/Screen_DarkFantasyMenus_SelectDifficulty_01",
            Men + "Screens/Screen_DarkFantasyMenus_Load_Game_01",
        };
        foreach (var p in full) RenderSheet(Path.GetFileName(p), new[] { p }, 1, 1);

        Sheet("hud_arpgbars", 2, 4, Hud + "ActionBar/HUD_DarkFantasy_ARPGBar_0{0}", 1, 7);
        Sheet("hud_hotbars", 2, 3, Hud + "ActionBar/HUD_DarkFantasy_HotBar_0{0}", 1, 5);
        Sheet("hud_flasks", 3, 2, Hud + "Flasks/HUD_DarkFantasy_Flask_0{0}_Ortho", 1, 6);
        Sheet("hud_bossbars", 2, 3, Hud + "Events/HUD_DarkFantasy_Event_BossBar_0{0}", 1, 5);
        Sheet("hud_health", 2, 4, Hud + "Player_Health_Equipment/HUD_DarkFantasy_HealthStats_0{0}", 1, 8);
        RenderSheet("hud_events", new[]
        {
            Hud + "Events/HUD_DarkFantasy_Event_LevelUp_01", Hud + "Events/HUD_DarkFantasy_Event_LevelUp_02",
            Hud + "Events/HUD_DarkFantasy_Event_NewLocation_01", Hud + "Events/HUD_DarkFantasy_Event_NewLocation_02",
            Hud + "Events/HUD_DarkFantasy_Event_ChapterTitle_01", Hud + "Events/HUD_DarkFantasy_Event_QuestComplete_01",
            Hud + "Events/HUD_DarkFantasy_Event_QuestCurrent_01", Hud + "Events/HUD_DarkFantasy_Event_QuestUpdate_01",
            Hud + "Events/HUD_DarkFantasy_Event_Tooltip_01",
        }, 3, 3);
        RenderSheet("hud_misc", new[]
        {
            Hud + "Objectives_Story_Location/HUD_DarkFantasy_Objectives_01", Hud + "Objectives_Story_Location/HUD_DarkFantasy_Objectives_02",
            Hud + "Timed/HUD_DarkFantasy_GameTime_01", Hud + "Timed/HUD_DarkFantasy_GameTime_02", Hud + "Timed/HUD_DarkFantasy_TimedAction_01",
            Hud + "Player_Health_Equipment/HUD_DarkFantasy_StatsList_01", Hud + "Player_Health_Equipment/HUD_DarkFantasy_StatsList_02",
            Hud + "Player_Health_Equipment/HUD_DarkFantasy_StatsList_03", Hud + "Player_Health_Equipment/HUD_DarkFantasy_XPLog_01",
            Hud + "Input_Interactions/HUD_DarkFantasy_ItemPickupInfo_01", Hud + "Input_Interactions/HUD_DarkFantasy_ItemPickupInfo_03",
            Hud + "Input_Interactions/HUD_DarkFantasy_ItemPickupInfo_05",
        }, 4, 3);
        RenderSheet("hud_parts", new[]
        {
            Hud + "ActionBar/_Parts/Button_DarkFantasy_ActionBar_Item_01", Hud + "ActionBar/_Parts/Button_DarkFantasy_ActionBar_Item_02",
            Hud + "ActionBar/_Parts/Button_DarkFantasy_ActionBar_Item_03", Hud + "ActionBar/_Parts/Button_DarkFantasy_ActionBar_Item_04",
            Hud + "ActionBar/_Parts/Button_DarkFantasy_ActionBar_Item_05", Hud + "ActionBar/_Parts/Button_DarkFantasy_ActionBar_Item_06",
            Hud + "ActionBar/_Parts/Button_DarkFantasy_ActionBar_Item_07", Hud + "ActionBar/_Parts/Button_DarkFantasy_HotBar_Item_01",
            Hud + "ActionBar/_Parts/Button_DarkFantasy_HotBar_Item_03", Hud + "ActionBar/_Parts/Button_DarkFantasy_HotBar_Item_05",
            Hud + "ActionBar/_Parts/HUD_DarkFantasy_PlayerLevel_01", Hud + "ActionBar/_Parts/HUD_DarkFantasy_PlayerLevel_03",
            Hud + "ActionBar/_Parts/Input_DarkFantasy_Hotkey_01", Hud + "ActionBar/_Parts/Input_DarkFantasy_Hotkey_02",
            Hud + "Player_Health_Equipment/_Parts/HUD_DarkFantasy_Stat_Bar_01", Hud + "Player_Health_Equipment/_Parts/HUD_DarkFantasy_Stat_Bar_03",
            Hud + "Player_Health_Equipment/_Parts/HUD_DarkFantasy_Stat_Bar_05", Hud + "Player_Health_Equipment/_Parts/HUD_DarkFantasy_Stat_Bar_07",
            Hud + "Player_Health_Equipment/_Parts/HUD_DarkFantasy_Stat_Dial_01", Hud + "Player_Health_Equipment/_Parts/HUD_DarkFantasy_Stat_Dial_02",
            Hud + "Player_Health_Equipment/_Parts/HUD_DarkFantasy_Stat_Dial_03", Hud + "Player_Health_Equipment/_Parts/HUD_DarkFantasy_Stat_Box_01",
            Hud + "NPC_HealthBars_EnemyData/HUD_DarkFantasy_WorldSpace_Damage_Toaster_01", Hud + "NPC_HealthBars_EnemyData/HUD_DarkFantasy_WorldSpace_EnemyInfo_01",
            Hud + "Buttons/HUD_DarkFantasy_Button_Simple_01", Hud + "Buttons/HUD_DarkFantasy_Button_Item_01",
            Hud + "Buttons/HUD_DarkFantasy_Button_ItemWide_01", Hud + "Input_Interactions/_Parts/Input_DarkFantasy_KeyButton_01",
            Hud + "Player_Health_Equipment/_Parts/HUD_DarkFantasy_ToggleBullet_01", Hud + "Player_Health_Equipment/_Parts/HUD_DarkFantasy_ToggleBullet_03",
        }, 6, 5);
        Sheet("men_buttons_basic", 4, 3, Men + "Buttons/Button_DarkFantasyMenus_Basic_{0:00}", 1, 10);
        RenderSheet("men_buttons_other", new[]
        {
            Men + "Buttons/Button_DarkFantasyMenus_Menu_Item_01", Men + "Buttons/Button_DarkFantasyMenus_Menu_Item_02",
            Men + "Buttons/Button_DarkFantasyMenus_Menu_Item_03", Men + "Buttons/Button_DarkFantasyMenus_Menu_Item_04",
            Men + "Buttons/Button_DarkFantasyMenus_Menu_Item_05", Men + "Buttons/Button_DarkFantasyMenus_Menu_Item_06",
            Men + "Buttons/Button_DarkFantasyMenus_Start_01", Men + "Buttons/Button_DarkFantasyMenus_Simple_01",
            Men + "Buttons/Button_DarkFantasyMenus_Toggle_01", Men + "Buttons/Button_DarkFantasyMenus_Toggle_02",
            Men + "Buttons/Button_DarkFantasyMenus_Arrow_Horizontal_01_Left", Men + "Buttons/Button_DarkFantasyMenus_Arrow_Horizontal_03_Right",
            Men + "Buttons/Button_DarkFantasyMenus_Icon_01", Men + "Buttons/Button_DarkFantasyMenus_Input_01_Left",
            Men + "Buttons/Input_DarkFantasyMenus_Footer_01", Men + "Buttons/Menu_DarkFantasyMenus_Button_Navigation_01",
        }, 4, 4);
        RenderSheet("men_panels", new[]
        {
            Men + "Panels/Panel_DarkFantasyMenus_Popup_01", Men + "Panels/Panel_DarkFantasyMenus_Popup_02", Men + "Panels/Panel_DarkFantasyMenus_Popup_03",
            Men + "Panels/Panel_DarkFantasyMenus_Popup_04", Men + "Panels/Panel_DarkFantasyMenus_Popup_05", Men + "Panels/Panel_DarkFantasyMenus_Popup_06",
            Men + "Panels/Panel_DarkFantasyMenus_Menu_Item_01", Men + "Panels/Panel_DarkFantasyMenus_Menu_Item_02", Men + "Panels/Panel_DarkFantasyMenus_Menu_Item_03",
            Men + "Panels/Panel_DarkFantasyMenus_Menu_Item_04", Men + "Panels/Panel_DarkFantasyMenus_Difficulty_01", Men + "Panels/Panel_DarkFantasyMenus_Save_Details_01",
        }, 4, 3);
        RenderSheet("men_settings", new[]
        {
            Men + "Settings/Settings_DarkFantasyMenus_Item_Array_01", Men + "Settings/Settings_DarkFantasyMenus_Item_Array_02",
            Men + "Settings/Settings_DarkFantasyMenus_Item_Slider_01", Men + "Settings/Settings_DarkFantasyMenus_Item_Toggle_01",
            Men + "Settings/Settings_DarkFantasyMenus_Item_Input_01", Men + "Settings/Settings_DarkFantasyMenus_Section_Header_01",
            Men + "_CommonComponents/Slider_DarkFantasyMenus_Horizontal_01", Men + "_CommonComponents/Slider_DarkFantasyMenus_Horizontal_02",
            Men + "_CommonComponents/Slider_DarkFantasyMenus_Horizontal_03", Men + "_CommonComponents/Input_DarkFantasyMenus_Hotkey_Prompt_01",
            Men + "_CommonComponents/Input_DarkFantasyMenus_KeyButton_01", Men + "Credits/Credits_DarkFantasyMenus_Section_01",
            Men + "Section_Breaks/Component_DarkFantasyMenus_Section_Break_02", Men + "Section_Breaks/Component_DarkFantasyMenus_Section_Break_03",
            Men + "Section_Breaks/Component_DarkFantasyMenus_Section_Break_04", Men + "Section_Breaks/Component_DarkFantasyMenus_Section_Break_01_Top",
        }, 4, 4);
        Sheet("men_crest_banner", 3, 2, Men + "Crests/Crest_DarkFantasyMenus_Banner_0{0}", 1, 5);
        Sheet("men_crest_large", 3, 2, Men + "Crests/Crest_DarkFantasyMenus_Large_0{0}", 1, 5);
        Sheet("men_crest_medium", 4, 2, Men + "Crests/Crest_DarkFantasyMenus_Medium_0{0}", 1, 7);
        RenderSheet("men_crest_small", new[]
        {
            Men + "Crests/Crest_DarkFantasyMenus_Small_01", Men + "Crests/Crest_DarkFantasyMenus_Small_02", Men + "Crests/Crest_DarkFantasyMenus_Small_03",
            Men + "Crests/Crest_DarkFantasyMenus_Small_04", Men + "Crests/Crest_DarkFantasyMenus_Small_05", Men + "Crests/Crest_DarkFantasyMenus_Small_06",
            Men + "Crests/Crest_DarkFantasyMenus_Small_08", Men + "Crests/Crest_DarkFantasyMenus_Small_09",
            Men + "Crests/Crest_DarkFantasyMenus_Difficulty_01", Men + "Crests/Crest_DarkFantasyMenus_Difficulty_02", Men + "Crests/Crest_DarkFantasyMenus_Difficulty_03",
            Men + "Greebles/Greeble_DarkFantasyMenus_Ring_Medium_01",
        }, 4, 3);
        Debug.Log("[GMUI] survey done");
    }

    static void Sheet(string name, int cols, int rows, string fmt, int from, int to)
    {
        var l = new List<string>();
        for (int i = from; i <= to; i++) l.Add(string.Format(fmt, i));
        RenderSheet(name, l.ToArray(), cols, rows);
    }

    static void RenderSheet(string name, string[] prefabs, int cols, int rows)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = GMUIShots.MakeCamera(new Color(0.16f, 0.13f, 0.17f));
        var canvas = GMUIShots.MakeCanvas(cam);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Synty/InterfaceDarkFantasyMenus/Fonts/LT Museum/LTMuseum-Bold SDF.asset");
        float cw = 3840f / cols, ch = 2160f / rows;
        var dump = new StringBuilder();
        for (int i = 0; i < prefabs.Length; i++)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabs[i] + ".prefab");
            if (asset == null) { Debug.LogWarning("[GMUI] missing " + prefabs[i]); continue; }
            var cell = new GameObject("cell", typeof(RectTransform)).GetComponent<RectTransform>();
            cell.SetParent(canvas.transform, false);
            cell.anchorMin = cell.anchorMax = new Vector2(0, 1); cell.pivot = new Vector2(0.5f, 0.5f);
            cell.sizeDelta = new Vector2(cw, ch);
            cell.anchoredPosition = new Vector2((i % cols + 0.5f) * cw, -(i / cols + 0.5f) * ch);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, cell);
            var rt = go.GetComponent<RectTransform>();
            dump.AppendLine("##### " + prefabs[i]);
            if (rt != null)
            {
                Canvas.ForceUpdateCanvases();
                var sz = rt.rect.size;
                dump.AppendLine($"root rect {sz} anchors {rt.anchorMin}-{rt.anchorMax} pivot {rt.pivot}");
                if (cols * rows > 1)
                {
                    bool stretch = rt.anchorMin != rt.anchorMax;
                    if (!stretch)
                    {
                        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                        float s = Mathf.Min(1f, (cw - 40) / Mathf.Max(1, sz.x), (ch - 100) / Mathf.Max(1, sz.y));
                        rt.localScale = Vector3.one * s;
                        rt.anchoredPosition = new Vector2((rt.pivot.x - 0.5f) * sz.x, (rt.pivot.y - 0.5f) * sz.y) * s;
                    }
                }
            }
            Dump(go.transform, 0, dump);
            if (cols * rows > 1)
            {
                var lab = new GameObject("label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                lab.transform.SetParent(cell, false);
                lab.font = font; lab.fontSize = 34; lab.color = Color.yellow; lab.alignment = TextAlignmentOptions.Bottom;
                lab.text = Path.GetFileName(prefabs[i]).Replace("HUD_DarkFantasy_", "").Replace("DarkFantasyMenus_", "");
                var lr = lab.rectTransform; lr.anchorMin = new Vector2(0, 0); lr.anchorMax = new Vector2(1, 0); lr.pivot = new Vector2(0.5f, 0);
                lr.sizeDelta = new Vector2(0, 48); lr.anchoredPosition = new Vector2(0, 2);
            }
        }
        File.WriteAllText(OutDir + "/" + name + ".txt", dump.ToString());
        foreach (var rt in canvas.GetComponentsInChildren<RectTransform>(true)) LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        GMUIShots.Capture(cam, OutDir + "/" + name + ".png");
    }

    static void Dump(Transform t, int depth, StringBuilder sb)
    {
        if (depth > 9) return;
        var sbl = new StringBuilder();
        sbl.Append(' ', depth * 2).Append(t.name);
        if (!t.gameObject.activeSelf) sbl.Append(" [OFF]");
        var rt = t as RectTransform;
        if (rt != null) sbl.Append($" <{rt.rect.width:0}x{rt.rect.height:0} a{rt.anchorMin.x:0.##},{rt.anchorMin.y:0.##}-{rt.anchorMax.x:0.##},{rt.anchorMax.y:0.##} p{rt.anchoredPosition.x:0},{rt.anchoredPosition.y:0}>");
        foreach (var c in t.GetComponents<Component>())
        {
            if (c == null) { sbl.Append(" |MISSING"); continue; }
            if (c is Transform || c is CanvasRenderer) continue;
            if (c is Image im) sbl.Append($" |Image({(im.sprite ? im.sprite.name : "-")},{im.type}{(im.type == Image.Type.Filled ? "/" + im.fillMethod + "=" + im.fillAmount.ToString("0.##") : "")},#{ColorUtility.ToHtmlStringRGBA(im.color)}{(im.material != null && im.material != im.defaultMaterial ? ",mat=" + im.material.name : "")})");
            else if (c is TMP_Text tx) sbl.Append($" |TMP(\"{(tx.text ?? "").Replace('\n', ' ')}\",{(tx.font ? tx.font.name : "-")},{tx.fontSize:0},{(tx.fontSharedMaterial ? tx.fontSharedMaterial.name : "-")},#{ColorUtility.ToHtmlStringRGBA(tx.color)},{tx.alignment})");
            else if (c is Animator an) sbl.Append($" |Animator({(an.runtimeAnimatorController ? an.runtimeAnimatorController.name : "-")})");
            else if (c is CanvasGroup cg) sbl.Append($" |CanvasGroup(a={cg.alpha:0.##})");
            else if (c is MeshRenderer mr) sbl.Append($" |MeshRenderer({(mr.sharedMaterial ? mr.sharedMaterial.name : "-")})");
            else if (c is RawImage ri) sbl.Append($" |RawImage({(ri.texture ? ri.texture.name : "-")})");
            else sbl.Append(" |" + c.GetType().Name);
        }
        sb.AppendLine(sbl.ToString());
        foreach (Transform ch in t) Dump(ch, depth + 1, sb);
    }
}
#endif
