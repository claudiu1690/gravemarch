using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GMMenuStyle;

public partial class GMResultScreen
{
    RectTransform regentView, regentQuitShade;
    RectTransform regentRuneArea;
    ScrollRect regentRuneList;
    CanvasGroup regentPresentation;
    Button regentReturn, regentQuit, regentStay;
    readonly TMP_Text[] regentStats = new TMP_Text[4];
    TMP_Text regentProvince, regentReward, regentField, regentDamage;
    Image regentRewardIcon;
    RunResult regentResult;
    int regentQuitOpened;
    Button normalReturn, normalQuit;
    GMMenuStyle regentStyle;
    readonly List<DomainRune> regentRunes = new();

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
        var shares = r.damageShare?.Where(s => s.share > 0).OrderByDescending(s => s.share).Take(5);
        regentDamage.text = shares == null ? "" : string.Join("  ·  ",
            shares.Select(s => $"{(s.skill == "sword" ? "Sword" : s.skill)} {Mathf.RoundToInt(s.share * 100)}%"));
        RefreshRegentRunes();
        regentView.gameObject.SetActive(true);
        EvaluateRegentResult(0);
    }

    void BuildRegentResult(GMUIRoot root)
    {
        normalReturn = returnToMap;
        normalQuit = quitToTitle;
        var style = regentStyle = new GMMenuStyle(root);
        var window = style.MenuWindow(transform, root.canvas, "VICTORY", 224, Medium);
        regentView = (RectTransform)window.parent;
        regentPresentation = window.gameObject.AddComponent<CanvasGroup>();
        var body = style.Panel(window, "Battle report", 54, 112, 992, 522);
        style.Title(body, "THE PALE KEEP HAS FALLEN", 28, 16, 392, 69, PanelTitleSize);
        regentProvince = style.Label(body, "", 454, 20, 490, 60, color: Muted, name: "Province");
        style.Socket(body, 36, 104, 56, null, IronTrim);
        regentRewardIcon = Picture(body, null, 47, 115, 34, 34, Color.white);
        regentRewardIcon.preserveAspect = true;
        regentReward = style.Label(body, "", 112, 104, 800, 56, name: "Province reward");
        style.Rule(body, 36, 174, 920);

        var stats = new[] { "Time", "Kills", "Elites slain", "Level reached" };
        for (int i = 0; i < stats.Length; i++)
        {
            float x = 36 + 232 * i;
            style.Label(body, stats[i], x, 194, 215, 54, color: Muted);
            regentStats[i] = style.Label(body, "", x, 248, 215, 56, name: stats[i] + " value");
        }
        style.Caption(body, "Damage by skill", 36, 307, 920);
        regentDamage = style.Label(body, "", 36, 336, 920, 62, CaptionSize, name: "Damage by skill");
        regentField = style.Label(body, "", 36, 397, 920, 40, CaptionSize, Muted, name: "Field events");
        regentRuneArea = Node(body, "Runes found", 36, 439, 920, 60);
        regentRuneList = Scroll(regentRuneArea, 0, 0, 920, 60);
        regentRuneList.horizontal = true;
        regentRuneList.vertical = false;
        regentReturn = style.Button(window, "CONTINUE", 786, 671, 260, () => GameRequests.ReturnToMap?.Invoke(),
            height: 72, primary: true);
        regentQuit = style.Button(window, "QUIT TO TITLE", 54, 678, 260, OpenRegentQuit);
        Navigate(regentReturn, regentQuit, null, null, null);
        Navigate(regentQuit, null, regentReturn, null, null);

        var dialog = style.Dialog(regentView, "QUIT TO TITLE", "Your victory is saved.", out regentQuitShade);
        FitMenu(dialog, root.canvas);
        regentStay = style.Button(dialog, "KEEP PLAYING", 100, 269, 270, CloseRegentQuit);
        var quit = style.Button(dialog, "QUIT TO TITLE", 390, 269, 270, () => GameRequests.QuitToTitle?.Invoke());
        Navigate(regentStay, null, quit, null, null);
        Navigate(quit, regentStay, null, null, null);
        regentQuitShade.gameObject.SetActive(false);
        GMAudioButton.Bind(regentView);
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
        foreach (Transform child in content)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        float x = 20;
        foreach (var group in regentRunes.GroupBy(rune => rune))
        {
            var rune = group.Key;
            int count = group.Count();
            string label = count == 1 ? $"Found {rune.Name}" : $"Found {rune.Name} ×{count}";
            var stone = regentStyle.Art.Stone(Array.IndexOf(Domains, rune.Domain));
            var material = regentStyle.Art.StoneMaterial;
            if (stone && material)
            {
                regentStyle.Socket(content, x, 6, 48, null, IronTrim);
                Picture(content, stone, x + 9, 15, 30, 30, DomainInk(rune.Domain)).material = material;
            }
            else regentStyle.Socket(content, x, 6, 48, GMUIStyle.DomainIcon(rune.Domain), IronTrim, DomainInk(rune.Domain));
            regentStyle.Label(content, label, x + 60, 0, 230, 60, CaptionSize);
            x += 300;
        }
        content.sizeDelta = new Vector2(Mathf.Max(920, x + 20), 60);
        regentRuneArea.gameObject.SetActive(regentRunes.Count > 0);
        regentRuneList.horizontalNormalizedPosition = 0;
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
