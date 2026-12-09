using System.Collections;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RuneBladeGlow = Gravemarch.FX.RuneBladeGlow;
using static GMMenuDressingArt;
using static GMMenuStyle;
using Art = GMRewardScreenArt.Art;

internal sealed partial class GMRewardScreen
{
    const float RuneSeatTime = .6f, SocketHintDelay = .4f;
    const float SocketHintSize = 22;
    // UI fix 2 (2026-12-09)
    static readonly Rect WeaponBay = new(40, 235, 1040, 256);
    const float SocketTileTop = 494;
    const string ReturnToPouch = "It goes back to the pouch.";
    readonly HeroPreview[] figures = new HeroPreview[2];
    readonly RenderTexture[] portraits = new RenderTexture[2];
    readonly TMP_Text[] socketHints = new TMP_Text[RuneBook.SocketCount];
    readonly Image[] socketHintIcons = new Image[RuneBook.SocketCount];
    readonly Image[] socketTicks = new Image[RuneBook.SocketCount];
    GMRunesScreen.RewardWeaponStage weapon;
    HeroPreview weaponSource;
    float showSocketHintAt;
    bool IsSorcerer => SorcererCombat.IsSorcerer;

    string SocketName(int index) => IsSorcerer ? index == 0 ? "Head" : "Shaft" : index == 0 ? "Hilt" : "Tip";

    // UI redesign (2026-12-09): preview either tile without changing the saved sockets.
    void ShowRune()
    {
        OpenPage(2, "Rune taken", RuneSize);
        TitlePlate("RUNE TAKEN", 40, 30, 360, 62, 38, Sprite(Art.RuneTitle), Gold);
        string carrier = reward.kind == MarchSpoils.Kind.Elite ? reward.territory.Captain : reward.territory.Lord;
        if (!string.IsNullOrEmpty(carrier))
            Copy(page, $"from {carrier}", 420, 30, 650, 62, 21, Parchment);
        Divider(page, 40, 102, 1040, 14, Bronze);

        Socket(page, 48, 118, 86, RuneIcon(style, rune), RewardInk(rune.Domain));
        Copy(page, rune.Name, 152, 120, 920, 38, 30, Gold);
        Copy(page, rune.Line, 152, 160, 920, 48, 22, Parchment, alignment: TextAlignmentOptions.TopLeft, wrap: true);
        Section(IsSorcerer ? "CHOOSE A SOCKET ON YOUR STAFF" : "CHOOSE A SOCKET ON YOUR GREATSWORD",
            44, 210, 1032, Bronze, size: 19);

        style.Dress(page, Piece.Glow, 52, WeaponBay.center.y - 92, 1016, 184,
            WithAlpha(Gold, .17f), stretch: true, finish: Finish.Additive);
        var render = Node(page, "Weapon", WeaponBay.x, WeaponBay.y, WeaponBay.width, WeaponBay.height)
            .gameObject.AddComponent<RawImage>();
        render.material = style.Dressing.MaterialFor(Finish.Weapon);
        render.raycastTarget = false;
        if (IsSorcerer) render.uvRect = new Rect(1, 0, -1, 1);
        weapon = new GMRunesScreen.RewardWeaponStage(render);
        // The battle hero is destroyed during the road load. Reuse the equipped look on an offscreen preview body.
        weaponSource = HeroPreview.CreateStats(GM.I.campaign.look);
        weaponSource.cam.enabled = false;
        weaponSource.DressForMenu(IsSorcerer, GM.I.campaign.KnightLookIndex, RuneBook.Socketed(0), RuneBook.Socketed(1));

        for (int i = 0; i < RuneBook.SocketCount; i++) BuildSocketTile(i);

        Divider(page, 40, 644, 1040, 12, FootRule);
        const float pouchWidth = 330;
        int pouch = Choice("Keep it in the pouch", page, (RuneSize.x - pouchWidth) / 2, 661, pouchWidth, 40, 20, 1, ReturnToSpoils);

        cancel = () => Submit(pouch);
        onFocus = index =>
        {
            if (index >= 0 && index < RuneBook.SocketCount) lastRuneSocket = index;
            showSocketHintAt = Time.unscaledTime + SocketHintDelay;
            for (int i = 0; i < RuneBook.SocketCount; i++)
            {
                if (RuneBook.Socketed(i) == null) continue;
                GMBuildSheet.TL(socketHints[i].rectTransform, 170, 62, 314, 32);
                FitCopy(socketHints[i], ReturnToPouch, SocketHintSize, 314, 32, true);
                socketHintIcons[i].enabled = true;
            }
            RefreshWeapon(RuneBladeGlow.Change.Preview, index);
        };
        SetFocus(RuneBook.Socketed(0) == null ? 0 : RuneBook.Socketed(1) == null ? 1 : 0);
    }

    void BuildSocketTile(int socket)
    {
        var old = RuneBook.Socketed(socket);
        float x = 48 + 524 * socket;
        var tick = socketTicks[socket] = Picture(page, Sprite(Art.Tick), 0, 0, 6, 0, FootRule);
        tick.preserveAspect = false;
        var tile = Node(page, SocketName(socket) + " socket", x, SocketTileTop, 500, 144);
        var glow = style.Dress(tile, Piece.Glow, -60, -50, 620, 244, WithAlpha(Gold, .38f),
            stretch: true, finish: Finish.Additive);
        // UI fix 1 (2026-12-09): use the Runes tab's dark backing and grain under the resized socket rim.
        var fill = Layer(tile, style.Art.plateBack, Slate, true, PanelTrimScale);
        fill.rectTransform.offsetMin = Vector2.one * 4;
        fill.rectTransform.offsetMax = -Vector2.one * 4;
        var frame = Slice(tile, Art.SocketTile, Color.white, 6.25f, -2);
        var ring = Socket(tile, 26, 24, 96, RuneIcon(style, old), old == null ? Parchment : RewardInk(old.Domain));
        var title = Copy(tile, SocketName(socket).ToUpperInvariant() + " SOCKET", 140, 10, 340, 24, 21, Bronze);
        title.characterSpacing = 2;
        Copy(tile, old?.Name ?? "Empty", 140, 33, 344, 29, 27, Parchment);
        if (old != null)
            socketHintIcons[socket] = Picture(tile, Sprite(Art.Refresh), 141, 67, 22, 22, Parchment);
        socketHints[socket] = Copy(tile, old != null ? ReturnToPouch : "Free socket.", old != null ? 170 : 140, 62,
            old != null ? 314 : 344, 32, SocketHintSize, Parchment, wrap: true);

        var button = Node(tile, "Socket action", 294, 104, 186, 34);
        var paintButton = DrawButton(button, old != null ? "Swap" : "Set here", 19);
        BindAction(tile, 0, () => SeatRune(socket), (selected, pressed) =>
        {
            glow.enabled = selected;
            frame.color = ring.color = selected ? FocusTrim : Color.white;
            tick.color = title.color = selected ? Gold : Bronze;
            if (!selected) tick.color = Muted;
            fill.color = selected ? new Color32(58, 42, 18, 255) : Slate;
            paintButton(selected, pressed);
        });
    }

    void UpdateSocketHint()
    {
        // review R3 (2026-12-09): a pointer exit clears the socket preview and its follow-up hint.
        if (PageNumber != 2 || busy || !navigationFocus && hoveredAction < 0 ||
            focused >= RuneBook.SocketCount || Time.unscaledTime < showSocketHintAt) return;
        showSocketHintAt = float.PositiveInfinity;
        var old = RuneBook.Socketed(focused);
        if (old == null) return;
        GMBuildSheet.TL(socketHints[focused].rectTransform, 140, 62, 344, 42);
        FitCopy(socketHints[focused], old.Line, SocketHintSize, 344, 42, true);
        socketHintIcons[focused].enabled = false;
    }

    void SeatRune(int socket)
    {
        busy = true;
        if (RuneBook.Place(rune.Id, socket)) GM.I.SaveRewardChoices();
        RefreshWeapon(socket == 0 ? RuneBladeGlow.Change.SeatHilt : RuneBladeGlow.Change.SeatTip);
        StartCoroutine(ShowSeatedRune());
    }

    IEnumerator ShowSeatedRune()
    {
        yield return new WaitForSecondsRealtime(RuneSeatTime);
        ReturnToSpoils();
    }

    void ReturnToSpoils()
    {
        runePending = false;
        ShowDomain();
    }

    void RefreshWeapon(RuneBladeGlow.Change change, int preview = -1)
    {
        var first = preview == 0 ? rune : RuneBook.Socketed(0);
        var second = preview == 1 ? rune : RuneBook.Socketed(1);
        weapon.Show(weaponSource.body, IsSorcerer, first, second, change, RuneSeatTime);
        if (!weapon.Frame(WeaponBay.size, out var bounds)) return;
        float left = WeaponBay.x + bounds.xMin * WeaponBay.width;
        float right = WeaponBay.x + bounds.xMax * WeaponBay.width;
        float tickTop = Mathf.Clamp(WeaponBay.y + (1 - bounds.yMin) * WeaponBay.height + 5,
            SocketTileTop - 60, SocketTileTop - 14);
        GMBuildSheet.TL(socketTicks[0].rectTransform, left + 5, tickTop, 6, SocketTileTop - tickTop);
        GMBuildSheet.TL(socketTicks[1].rectTransform, right - 11, tickTop, 6, SocketTileTop - tickTop);
    }

    void ShowLook()
    {
        int worn = GM.I.campaign.KnightLookIndex;
        int unlocked = reward.lookIndex;
        string oldName = KnightLooks.NameOf(worn, IsSorcerer).ToUpperInvariant();
        string newName = KnightLooks.NameOf(unlocked, IsSorcerer).ToUpperInvariant();
        string title = $"NEW LOOK · {newName}";
        OpenPage(3, title, Large);
        var titlePlate = style.DressedTitle(page, title, 54, 25, 852, 76, Piece.Helmet, Gold);
        var titleLabel = titlePlate.GetComponentInChildren<TMP_Text>();
        var glyph = (RectTransform)titlePlate.GetChild(titlePlate.childCount - 1);
        float titleWidth = Mathf.Ceil(titleLabel.GetPreferredValues(title).x) + 8 + 2 * TextPadding + IconGap + glyph.rect.width;
        if (titleWidth > titlePlate.rect.width)
        {
            titlePlate.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, titleWidth);
            LayoutIconLabel(titlePlate, titleLabel, glyph, IconGap);
        }
        titleLabel.enableAutoSizing = false;
        style.BrassRule(page, Large.x / 2, 112, 1692, 18);
        BuildFigure(0, worn, 250, 133, 440, 637);
        BuildFigure(1, unlocked, 900, 118, 560, 682);
        style.Dress(page, Piece.RightArrow, 751, 389, 90, 90, Gold);
        style.Label(page, $"NOW: {oldName}", 250, 775, 440, 42, 27, Muted, center: true);
        style.Label(page, $"NEW: {newName}", 900, 801, 560, 39, 27, Gold, center: true);
        style.Label(page, "Looks change how you look, nothing else.", 425, 838, 950, 37, 27, Parchment, center: true);
        LookChoice("Wear it now", 453, () => { GM.I.WearRewardLook(unlocked); Complete(); });
        LookChoice("Keep my current look", 927, Complete);
        selection = style.SelectionMark(page, 420, 64, false);
        SetFocus(0);
    }

    void LookChoice(string text, float x, System.Action action)
    {
        int index = actions.Count;
        var button = style.Button(page, text, x, 880, 420, () => Submit(index), 64);
        button.Caption.enableAutoSizing = false;
        button.Caption.fontSize = 27;
        button.Caption.textWrappingMode = TextWrappingModes.Normal;
        var target = (RectTransform)button.transform;
        BindPointerFocus(target, index);
        actions.Add(new RewardAction { Target = target, Enabled = true, Invoke = action, Paint = (lit, _) => button.SetFocusHighlight(lit) });
    }

    void BuildFigure(int index, int look, int x, int y, int width, int height)
    {
        bool newLook = index == 1;
        var bay = style.DisplayBay(page, newLook ? "New look" : "Current look", x, y, width, height,
            new Vector2(width * .86f, height * .83f), new Vector2(width / 2f, height * .47f), (byte)(newLook ? 82 : 24));
        var portrait = portraits[index] = new RenderTexture(width - 16, height - 16, 24, RenderTextureFormat.ARGB32)
            { name = newLook ? "New look portrait" : "Current look portrait", antiAliasing = 4 };
        portrait.Create();
        var figure = figures[index] = HeroPreview.Create(GM.I.campaign.look, portrait, 180 + 60 * index);
        figure.DressForMenu(IsSorcerer, look, RuneBook.Socketed(0), RuneBook.Socketed(1));
        figure.cam.orthographic = true;
        figure.cam.orthographicSize = 1.36f;
        figure.rotating = newLook;
        var image = style.BayRender(bay, bay.Rect, "Portrait", 8, 8, width - 16, height - 16,
            newLook ? Color.white : new Color32(209, 195, 176, 255), Finish.Portrait);
        image.texture = portrait;
    }

    void LateUpdate() => weapon?.Draw();

    void ReleaseStages()
    {
        weapon?.Dispose();
        weapon = null;
        if (weaponSource)
        {
            weaponSource.gameObject.SetActive(false);
            Destroy(weaponSource.gameObject);
            weaponSource = null;
        }
        for (int i = 0; i < figures.Length; i++)
        {
            if (figures[i])
            {
                figures[i].cam.targetTexture = null;
                figures[i].gameObject.SetActive(false);
                Destroy(figures[i].gameObject);
                figures[i] = null;
            }
            if (!portraits[i]) continue;
            portraits[i].Release();
            Destroy(portraits[i]);
            portraits[i] = null;
        }
    }
}
