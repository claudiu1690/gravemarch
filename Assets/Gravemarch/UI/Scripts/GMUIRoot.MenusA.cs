using System;
using System.Collections;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GMMenuDressingArt;
using static GMMenuStyle;

public partial class GMUIRoot
{
    internal RectTransform LoadingMenu { get; private set; }
    internal RectTransform RegentMapNotice { get; private set; }
    Image heroTravelCover;
    internal bool HeroTravelCovered => heroTravelCover && heroTravelCover.gameObject.activeSelf;

    // 2026-12-11 owner cleanup: this opaque cover lives on the persistent UI above the Muster Hall canvas.
    internal void SetHeroTravelCover(bool showing)
    {
        if (!heroTravelCover && showing)
        {
            var layer = Node(canvas.transform, "Hero travel cover", 0, 0, 0, 0);
            Stretch(layer);
            var overlay = layer.gameObject.AddComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = 400;
            layer.gameObject.AddComponent<GraphicRaycaster>();
            heroTravelCover = layer.gameObject.AddComponent<Image>();
        }
        if (!heroTravelCover) return;
        heroTravelCover.color = Color.clear;
        heroTravelCover.gameObject.SetActive(showing);
        if (showing && EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
    }

    internal IEnumerator FadeHeroTravelCover(float from, float to)
    {
        const float duration = .2f;
        float start = Time.unscaledTime;
        while (true)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - start) / duration);
            heroTravelCover.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t));
            if (t >= 1f) yield break;
            yield return null;
        }
    }

    void BuildIronCredits()
    {
        if (!credits) return;
        var oldText = credits.transform.Find("Panel_Credits/Label_Body")?.GetComponent<TMP_Text>();
        if (!oldText)
            foreach (var label in credits.GetComponentsInChildren<TMP_Text>(true))
                if (label.name == "Label_Body") { oldText = label; break; }

        HidePrefabChildren(credits.transform);
        var style = new GMMenuStyle(this);
        var window = style.DressedMedium(credits.transform, canvas, "CREDITS", 220, Medium.y, Piece.Scroll, foot: false);
        var panel = style.Panel(window, "Credits list", LeftColumn, DressedBodyTop,
            Medium.x - 2 * LeftColumn, Medium.y - DressedBodyTop - DressedFooterHeight);
        const float inset = 28, textInset = 20;
        float scrollWidth = panel.rect.width - 2 * inset, scrollHeight = panel.rect.height - 2 * inset;
        float lineWidth = scrollWidth - 2 * textInset;
        var scroll = Scroll(panel, inset, inset, scrollWidth, scrollHeight);
        var skull = style.Dress(scroll.content, Piece.Skull, (scrollWidth - 72) / 2, 0, 72, 72, WithAlpha(Bone, .85f));
        Mark(skull.rectTransform, GMMenuOrnament.Foot);
        if (oldText)
        {
            string creditsText = oldText.text.Replace("\r\n", "\n");
            float y = 88;
            foreach (string entry in creditsText.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                int lineBreak = entry.IndexOf('\n');
                string heading = lineBreak < 0 ? entry : entry.Substring(0, lineBreak);
                heading = System.Text.RegularExpressions.Regex.Replace(heading, "</?color[^>]*>", "");
                style.CaptionPip(scroll.content, heading.ToUpperInvariant(), textInset, y, lineWidth);
                y += 26;
                if (lineBreak < 0) continue;
                string copy = entry.Substring(lineBreak + 1);
                var label = style.Label(scroll.content, copy, textInset, y, lineWidth, 48, name: "Credits entry");
                float height = Mathf.Max(35, Mathf.Ceil(label.GetPreferredValues(copy, lineWidth, 0).y) + 7);
                label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                y += height + 7;
            }
            scroll.content.sizeDelta = new Vector2(scrollWidth, Mathf.Max(scrollHeight, y + 20));
        }
        var back = style.DressedAction(window, "BACK", LeftColumn, Medium.y - 80, 204, () => { }, Piece.Back);
        style.FitDressedAction(back);
        creditsBack = back;
        creditsBack.navigation = new Navigation { mode = Navigation.Mode.Automatic };
    }

    internal void SetLoadingMenu(bool showing)
    {
        if (showing && HeroTravelCovered) return;
        if (!LoadingMenu && showing)
        {
            var style = new GMMenuStyle(this);
            LoadingMenu = Node(canvas.transform, "Scene loading", 0, 0, 0, 0);
            Stretch(LoadingMenu);
            style.Shade(LoadingMenu);
            var plate = style.DressedStoryPlate(LoadingMenu, "LOADING", 460, loading: true);
            plate.anchorMin = plate.anchorMax = plate.pivot = Vector2.one * .5f;
            plate.anchoredPosition = Vector2.zero;
            FitMenu(plate, canvas);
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
            var plate = style.DressedStoryPlate(layout, "PALE KEEP HELD", 328);
            GMBuildSheet.TL(plate, 1558, 48, plate.rect.width, plate.rect.height);
            RegentMapNotice = layout;
        }
        Set(RegentMapNotice, show && string.IsNullOrEmpty(GameState.SelectedProvinceId));
    }
}
