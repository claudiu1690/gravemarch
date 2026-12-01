using System;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;

public partial class GMUIRoot
{
    internal RectTransform LoadingMenu { get; private set; }
    internal RectTransform RegentMapNotice { get; private set; }

    void BuildIronCredits()
    {
        if (!credits) return;
        var oldText = credits.transform.Find("Panel_Credits/Label_Body")?.GetComponent<TMP_Text>();
        if (!oldText)
            foreach (var label in credits.GetComponentsInChildren<TMP_Text>(true))
                if (label.name == "Label_Body") { oldText = label; break; }

        HidePrefabChildren(credits.transform);
        var style = new GMMenuStyle(this);
        var window = style.MenuWindow(credits.transform, canvas, "CREDITS", 220, Medium);
        var panel = style.Panel(window, "Credits list", 54, 112, 992, 522);
        var scroll = Scroll(panel, 34, 29, 924, 464);
        if (oldText)
        {
            string creditsText = oldText.text.Replace("\r\n", "\n").Replace("#F2C25A", "#B98C58");
            float y = 20;
            foreach (string entry in creditsText.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                style.Label(scroll.content, entry, 20, y, 884, 72, name: "Credits entry");
                y += 84;
            }
            scroll.content.sizeDelta = new Vector2(924, Mathf.Max(464, y + 20));
        }
        creditsBack = style.Button(window, "BACK", 54, 680, 204, () => { });
        creditsBack.navigation = new Navigation { mode = Navigation.Mode.Automatic };
    }

    internal void SetLoadingMenu(bool showing)
    {
        if (!LoadingMenu && showing)
        {
            var style = new GMMenuStyle(this);
            LoadingMenu = Node(canvas.transform, "Scene loading", 0, 0, 0, 0);
            Stretch(LoadingMenu);
            var backdrop = style.Shade(LoadingMenu);
            backdrop.sprite = null;
            backdrop.color = InsetIron;
            var window = style.Window(LoadingMenu, "Loading window", new Vector2(560, 220));
            FitMenu(window, canvas);
            style.Title(window, "LOADING", 54, 64, 452, 92, WindowTitleSize);
        }
        if (!LoadingMenu) return;
        if (showing) LoadingMenu.SetAsLastSibling();
        LoadingMenu.gameObject.SetActive(showing);
    }

    void SetRegentMapNotice(bool onMap)
    {
        bool show = onMap && GM.I && GM.I.campaign?.regionTaken == true;
        if (show && !RegentMapNotice)
        {
            var style = new GMMenuStyle(this);
            var layout = Node(canvas.transform, "Conquered map", 0, 0, 1920, 1080);
            layout.anchorMin = layout.anchorMax = layout.pivot = Vector2.one * .5f;
            layout.anchoredPosition = Vector2.zero;
            FitMenu(layout, canvas);
            style.Title(layout, "PALE KEEP HELD", 1558, 24, 328, 72, PanelTitleSize);
            RegentMapNotice = layout;
        }
        Set(RegentMapNotice, show && string.IsNullOrEmpty(GameState.SelectedProvinceId));
    }
}
