using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GMMenuDressingArt;
using static GMMenuStyle;

public partial class GMResultScreen
{
    RectTransform regentView, regentQuitShade;
    RectTransform regentWindow, regentBody, regentDamage, regentRuneArea, regentFooter;
    ScrollRect regentRuneList;
    CanvasGroup regentPresentation;
    Button regentReturn, regentQuit, regentStay;
    readonly TMP_Text[] regentStats = new TMP_Text[4];
    TMP_Text regentProvince, regentReward, regentField;
    Image regentRewardIcon;
    RunResult regentResult;
    int regentQuitOpened;
    Button normalReturn, normalQuit;
    GMMenuStyle regentStyle;
    readonly List<DomainRune> regentRunes = new();
    readonly List<Image> regentRuneGlints = new();
    const float RegentSectionsTop = 304, RegentContentWidth = 920, RegentInset = 36;

    void ShowRegentResult(RunResult r)
    {
        if (!regentView) BuildRegentResult(GMUIRoot.Instance);
        result = null;
        regentResult = r;
        if (resultPanel) resultPanel.gameObject.SetActive(false);
        if (mapUnderlay) mapUnderlay.gameObject.SetActive(false);
        if (GMUIRoot.Instance.dim) GMUIRoot.Instance.dim.SetActive(false);
        returnToMap = regentReturn;
        quitToTitle = regentQuit;
        regentProvince.text = r.provinceName;
        Color ink = DomainInk(r.domain);
        regentRewardIcon.sprite = GMUIStyle.DomainIcon(r.domain);
        regentRewardIcon.color = ink;
        regentReward.text = $"+1 {Ink(GMUIStyle.DomainName(r.domain), ink)} rank while held";
        regentField.text = r.fieldLines == null || r.fieldLines.Count == 0 ? "" : string.Join("  ·  ", r.fieldLines);
        BuildRegentDamage(r);
        RefreshRegentRunes();
        regentView.gameObject.SetActive(true);
        EvaluateRegentResult(0);
    }

    void BuildRegentResult(GMUIRoot root)
    {
        normalReturn = returnToMap;
        normalQuit = quitToTitle;
        var style = regentStyle = new GMMenuStyle(root);
        var window = regentWindow = style.DressedMedium(transform, root.canvas, "VICTORY", 224, Medium.y,
            Piece.Trophy, crown: false, crest: 132, footer: false);
        var crest = (RectTransform)window.Find("GMCrest");
        style.Dress(crest, Piece.Crown, (132 - 300) / 2f, -23, 300, 150, IronTrim).transform.SetAsFirstSibling();
        regentView = (RectTransform)window.parent;
        regentPresentation = window.gameObject.AddComponent<CanvasGroup>();
        var body = regentBody = style.Panel(window, "Battle report", LeftColumn, DressedBodyTop, 992, 522);
        style.Neutralize(body);
        style.Title(body, "THE PALE KEEP HAS FALLEN", 28, 16, 392, 72, PanelTitleSize);
        regentProvince = style.Label(body, "", 454, 16, 490, 72, color: Muted, name: "Province");
        style.Socket(body, RegentInset, 99, 44, null, IronTrim);
        regentRewardIcon = style.NeutralPicture(body, null, RegentInset + 9, 108, 26, Color.white);
        regentRewardIcon.preserveAspect = true;
        regentReward = style.Label(body, "", 96, 99, 800, 44, name: "Province reward");
        style.Rule(body, RegentInset, 154, RegentContentWidth);

        var stats = new[] { "Time", "Kills", "Elites slain", "Level reached" };
        var icons = new[] { style.DressingSprite(Piece.Time), style.DressingSprite(Piece.Kills),
            style.DressingSprite(Piece.Elite), style.DressingSprite(Piece.Star) };
        float statWidth = RegentContentWidth / stats.Length;
        for (int i = 0; i < stats.Length; i++)
        {
            float x = RegentInset + statWidth * i;
            style.DressedWell(body, icons[i], x + (statWidth - 44) / 2, 170, 44, Bronze);
            style.Label(body, stats[i].ToUpperInvariant(), x, 218, statWidth, 32, CaptionSize, Muted, center: true);
            regentStats[i] = style.Label(body, "", x, 250, statWidth, 50, WindowTitleSize,
                center: true, heading: true, name: stats[i] + " value");
        }
        regentDamage = Node(body, "Damage by skill", RegentInset, RegentSectionsTop, RegentContentWidth, 0);
        regentField = style.Label(body, "", RegentInset, 0, RegentContentWidth, 0, CaptionSize, Muted, name: "Field events");
        regentRuneArea = Node(body, "Runes found", RegentInset, 0, RegentContentWidth, 114);
        style.CaptionPip(regentRuneArea, "RUNES FOUND", TextPadding, 8, RegentContentWidth - 2 * TextPadding);
        regentRuneList = Scroll(regentRuneArea, 0, 44, RegentContentWidth, 70);
        regentRuneList.horizontal = true;
        regentRuneList.vertical = false;

        regentFooter = Node(window, "Result actions", LeftColumn, 0, RegentContentWidth + 72, 90);
        style.Rule(regentFooter, 0, 0, regentFooter.rect.width);
        var march = style.DressedAction(regentFooter, "CONTINUE TO MAP", regentFooter.rect.width - 320, 12, 320,
            () => GameRequests.ReturnToMap?.Invoke(), Piece.Flag, height: 72, primary: true);
        var leave = style.DressedAction(regentFooter, "QUIT TO TITLE", 0, 19, 260, OpenRegentQuit, Piece.Quit);
        style.FitDressedAction(march, trailing: true);
        style.FitDressedAction(leave);
        regentReturn = march;
        regentQuit = leave;
        Navigate(regentReturn, regentQuit, null, null, null);
        Navigate(regentQuit, null, regentReturn, null, null);

        regentStay = style.DressedQuitDialog(regentView, root.canvas, "QUIT TO TITLE", "Your victory is saved.",
            "KEEP PLAYING", Piece.Resume, CloseRegentQuit, () => GameRequests.QuitToTitle?.Invoke(),
            out regentQuitShade, out _);
        regentQuitShade.gameObject.SetActive(false);
        GMAudioButton.Bind(regentView);
    }

    void BuildRegentDamage(RunResult result)
    {
        ClearRows(regentDamage);
        var shares = result.damageShare?.Where(s => s.share > 0).OrderByDescending(s => s.share).Take(5).ToArray();
        int count = shares?.Length ?? 0;
        regentDamage.gameObject.SetActive(count > 0);
        if (count == 0) return;

        const float gap = 20, rowHeight = 46, rowTop = 42;
        float width = (RegentContentWidth - gap) / 2;
        regentDamage.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rowTop + (count + 1) / 2 * rowHeight);
        regentStyle.CaptionPip(regentDamage, "DAMAGE BY SKILL", TextPadding, 8, RegentContentWidth - 2 * TextPadding);
        for (int i = 0; i < count; i++)
        {
            var (key, share) = shares[i];
            var skill = BuildData.Skill(key) ?? BuildData.Skills.Find(item => item.name == key);
            var icon = Library.Icon(skill?.icon ?? "attack");
            var row = Node(regentDamage, "Damage share", i % 2 * (width + gap), rowTop + i / 2 * rowHeight, width, rowHeight);
            regentStyle.Socket(row, 0, 10, 26, null, IronTrim);
            if (icon) regentStyle.NeutralPicture(row, icon, 4, 14, 18, Bronze);
            else regentStyle.Dress(row, Piece.Attack, 4, 14, 18, 18, Bronze);
            string name = skill?.name ?? (key == "sword" ? "Sword" : key);
            var label = regentStyle.Label(row, name, 34, 0, 200, rowHeight, CaptionSize);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 18;
            const float barWidth = 125;
            var bar = Node(row, "Damage bar", 246, 20, barWidth, 7);
            Layer(bar, null, Track);
            float fraction = Mathf.Clamp01(share);
            Picture(bar, null, 0, 0, fraction * barWidth, 7, Bronze);
            regentStyle.Label(row, Mathf.RoundToInt(100 * fraction) + "%", 379, 0, 56, rowHeight, CaptionSize);
        }
    }

    static void ClearRows(RectTransform group)
    {
        foreach (Transform child in group)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    void LayoutRegentResult()
    {
        float y = RegentSectionsTop;
        if (regentDamage.gameObject.activeSelf) y += regentDamage.rect.height;
        if (!string.IsNullOrEmpty(regentField.text))
        {
            float h = Mathf.Max(40, Mathf.Ceil(regentField.GetPreferredValues(regentField.text, RegentContentWidth, 0).y) + 20);
            GMBuildSheet.TL(regentField.rectTransform, RegentInset, y, RegentContentWidth, h);
            y += h;
        }
        if (regentRuneArea.gameObject.activeSelf)
        {
            regentRuneArea.anchoredPosition = new Vector2(RegentInset, -y);
            y += regentRuneArea.rect.height;
        }
        float bodyHeight = y + 24;
        regentBody.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, bodyHeight);
        regentFooter.anchoredPosition = new Vector2(LeftColumn, -(DressedBodyTop + bodyHeight + 20));
        regentWindow.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, DressedBodyTop + bodyHeight + DressedFooterHeight);
    }

    internal void SetRegentRunes(IEnumerable<DomainRune> runes)
    {
        regentRunes.Clear();
        regentRunes.AddRange(runes);
        if (regentView && regentView.gameObject.activeSelf) RefreshRegentRunes();
    }

    void RefreshRegentRunes()
    {
        var content = regentRuneList.content;
        ClearRows(content);
        regentRuneGlints.Clear();
        float x = 20;
        foreach (var group in regentRunes.GroupBy(rune => rune))
        {
            var rune = group.Key;
            int count = group.Count();
            string label = count == 1 ? $"Found {rune.Name}" : $"Found {rune.Name} ×{count}";
            var stone = regentStyle.Art.Stone(Array.IndexOf(Domains, rune.Domain));
            var material = regentStyle.Art.StoneMaterial;
            Color ink = DomainInk(rune.Domain);
            regentStyle.Dress(content, Piece.Glow, x - 7, 0, 70, 70, WithAlpha(ink, .18f), finish: Finish.Additive);
            regentStyle.Socket(content, x, 7, 56, null, IronTrim);
            if (stone && material)
            {
                Picture(content, stone, x + 10, 17, 36, 36, ink).material = material;
            }
            else regentStyle.NeutralPicture(content, GMUIStyle.DomainIcon(rune.Domain), x + 10, 17, 36, ink);
            regentRuneGlints.Add(regentStyle.Dress(content, Piece.Glow, x + 14, 21, 28, 28,
                WithAlpha(Parchment, .1f), finish: Finish.Additive));
            regentStyle.Label(content, label, x + 68, 0, 220, 70, CaptionSize);
            x += 300;
        }
        content.sizeDelta = new Vector2(Mathf.Max(RegentContentWidth, x + 20), 70);
        regentRuneArea.gameObject.SetActive(regentRunes.Count > 0);
        regentRuneList.horizontalNormalizedPosition = 0;
        LayoutRegentResult();
    }

    void EvaluateRegentResult(float time)
    {
        t = time;
        float progress = Ease(Seg(time, .25f, 1.65f));
        regentPresentation.alpha = Seg(time, 0f, .4f);
        regentStats[0].text = GMUIStyle.Clock(regentResult.time * progress);
        regentStats[1].text = Mathf.RoundToInt(regentResult.kills * progress).ToString("N0");
        regentStats[2].text = Mathf.RoundToInt(regentResult.elitesSlain * progress).ToString();
        regentStats[3].text = Mathf.RoundToInt(regentResult.level * progress).ToString();
        regentPresentation.interactable = time > 1f && !regentQuitShade.gameObject.activeSelf;
    }

    void OpenRegentQuit()
    {
        regentQuitOpened = Time.frameCount;
        regentPresentation.interactable = regentPresentation.blocksRaycasts = false;
        regentQuitShade.gameObject.SetActive(true);
        regentStay.Select();
    }

    void CloseRegentQuit()
    {
        if (!regentQuitShade.gameObject.activeSelf) return;
        regentQuitShade.gameObject.SetActive(false);
        regentPresentation.interactable = regentPresentation.blocksRaycasts = true;
        if (isActiveAndEnabled) regentQuit.Select();
    }

    bool UpdateRegentResult()
    {
        if (!regentView || !regentView.gameObject.activeSelf) return false;
        if (regentQuitShade.gameObject.activeSelf && Time.frameCount > regentQuitOpened &&
            (Keyboard.current?.escapeKey.wasPressedThisFrame == true || Gamepad.current?.buttonEast.wasPressedThisFrame == true))
            CloseRegentQuit();
        if (t < 2f) EvaluateRegentResult(t + RegentEnding.Dt);
        for (int i = 0; i < regentRuneGlints.Count; i++)
            regentRuneGlints[i].color = WithAlpha(Parchment, .06f + .08f * Mathf.Pow(
                .5f + .5f * Mathf.Sin(Time.unscaledTime * 2.8f - i * .65f), 4));
        return true;
    }

    void CloseRegentResult()
    {
        if (!regentView) return;
        CloseRegentQuit();
        regentView.gameObject.SetActive(false);
        regentRunes.Clear();
        returnToMap = normalReturn;
        quitToTitle = normalQuit;
    }

    internal RectTransform RegentQuitDialog => regentQuitShade;
}
