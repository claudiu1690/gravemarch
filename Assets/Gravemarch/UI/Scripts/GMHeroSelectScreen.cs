using UnityEngine;
using System;
using Gravemarch.Core;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using static GMMenuStyle;
using static GMMenuDressingArt;

public class GMHeroSelectScreen : MonoBehaviour
{
    readonly HeroPreview[] previews = new HeroPreview[2];
    readonly RenderTexture[] portraits = new RenderTexture[2];
    readonly Image[] trims = new Image[2], washes = new Image[2];
    readonly RectTransform[] cards = new RectTransform[2];
    readonly int[] looks = new int[2];
    readonly int[] tiers = { 1, 1 };
    readonly GMMenuButton[] lookButtons = new GMMenuButton[2];
    readonly GMMenuButton[,] tierButtons = new GMMenuButton[2, 2];
    readonly TMP_Text[] lookLines = new TMP_Text[2], tierLines = new TMP_Text[2];
    readonly Image[] lookLocks = new Image[2];
    enum Control { Campaign, Look, Difficulty }
    Control control;
    GMSelectMark brackets;
    readonly Campaign[] slots = new Campaign[2];
    readonly HeroDef[] heroes = { HeroKit.Knight, HeroKit.Sorcerer };
    GMMenuStyle style;
    Sprite closedLock;
    RectTransform window, confirmation;
    TMP_Text tooltip, controls;
    Canvas canvas;
    Action close;
    Action<string, bool, int> choose;
    Action<Campaign> onWear;
    int focus;
    bool leaving, training;
    int openedFrame;

    internal void Show(Action back, Action<string, bool> select, int knightLook, int sorcLook, Campaign knightSlot, Campaign sorcererSlot, bool training = false)
        => Show(back, (id, fresh, _) => select(id, fresh), knightLook, sorcLook, knightSlot, sorcererSlot, training);

    internal void Show(Action back, Action<string, bool, int> select, int knightLook, int sorcLook,
        Campaign knightSlot, Campaign sorcererSlot, bool training = false, Action<Campaign> onWear = null)
    {
        openedFrame = Time.frameCount;
        this.training = training;
        this.onWear = onWear;
        slots[0] = knightSlot; slots[1] = sorcererSlot;
        close = back; choose = select;
        looks[0] = knightLook; looks[1] = sorcLook;
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 300;
        gameObject.AddComponent<GraphicRaycaster>();
        // Training hides the normal UI root, including its input module.
        if (!EventSystem.current)
        {
            var input = new GameObject("Hero picker input", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            input.transform.SetParent(transform, false);
        }
        style = new GMMenuStyle(GMUIRoot.Instance);
        var rewardArt = Resources.Load<GMRewardScreenArt>("GMRewardScreenArt");
        closedLock = rewardArt ? rewardArt.closedLock : style.DressingSprite(Piece.Lock);
        window = style.MenuWindow(transform, canvas, "CHOOSE YOUR HERO", 552, Large);
        for (int i = 0; i < heroes.Length; i++)
        {
            if (slots[i]?.CanContinue == true) tiers[i] = slots[i].Tier;
            BuildCard(i);
        }
        style.Button(window, "BACK", 54, 904, 212, back);
        tooltip = style.Label(window, "", 314, 902, 720, 58, CaptionSize, Gold);
        var badge = SorcererCatalogue.Current.cardIcons[5];
        for (int i = 0; i < heroes.Length; i++)
        {
            float x = 1086 + 190 * i;
            Picture(window, badge, x, 910, 46, 46, Bronze);
            style.Label(window, (i + 1).ToString(), x, 910, 46, 46, CaptionSize, Parchment, true);
            style.Label(window, i == 0 ? "Knight" : "Sorcerer", x + 56, 904, 130, 58, CaptionSize, Muted);
        }
        controls = style.Label(window, "", 1490, 897, 250, 71, CaptionSize, Parchment, true);
        brackets = style.SelectionMark(window, 855, 724, false);
        SetFocus(HeroKit.Current == HeroKit.Knight ? 0 : 1);
    }

    void BuildCard(int i)
    {
        var hero = heroes[i]; var slot = slots[i];
        var cat = SorcererCatalogue.Current;
        var card = style.Panel(window, hero.name, 30 + i * 885, 136, 855, 724, Iron);
        trims[i] = card.GetChild(card.childCount - 1).GetComponent<Image>();
        washes[i] = style.SelectionWash(card, out _, .12f, false);
        cards[i] = card;
        Hit(card);
        Hook(card, EventTriggerType.PointerEnter, _ => SetFocus(i));
        var bay = style.DisplayBay(card, "Hero preview", 24, 18, 330, 520,
            new Vector2(270, 410), new Vector2(165, 255));
        portraits[i] = new RenderTexture(330, 520, 24, RenderTextureFormat.ARGB32) { name = hero.name + " portrait", antiAliasing = 4 };
        portraits[i].Create();
        var p = previews[i] = HeroPreview.Create(slot?.look ?? new HeroLook(), portraits[i], 60 * (i + 1));
        p.DressForMenu(i == 1, looks[i], slot?.Runes.Socketed(0), slot?.Runes.Socketed(1));
        var image = style.BayRender(bay, bay.Rect, "Portrait", 5, 5, 320, 510,
            Color.white, GMMenuDressingArt.Finish.Portrait);
        image.texture = portraits[i];
        var banner = Node(card, "Name banner", 372, 24, 458, 68);
        Layer(banner, cat.cardIcons[4], IronTrim);
        style.Label(banner, hero.name.ToUpperInvariant(), 10, 0, 438, 68, 37, Parchment, true, true);
        style.Rule(card, 376, 100, 448);
        Value("WEAPON", i == 0 ? "Greatsword" : "Staff", cat.cardIcons[i], 376);
        Value("ATTACK", i == 0 ? "Weapon Attack" : "Staff Bolt", cat.cardIcons[2 + i], 606);
        style.CaptionPip(card, "RUNES", 376, 208, 448);
        for (int j = 0; j < 2; j++)
        {
            var rune = slot?.Runes.Socketed(j);
            var socket = Node(card, "Socket " + (j + 1), 378 + 64 * j, 247, 52, 52);
            style.Socket(socket, 0, 0, 52, GMRewardScreen.RuneIcon(style, rune), Bronze);
            Hit(socket);
            var tip = socket.gameObject.AddComponent<GMHoverTip>(); tip.title = rune?.Name ?? "Empty socket"; tip.accent = Bronze;
            Hook(socket, EventTriggerType.PointerEnter, _ => { SetFocus(i); tooltip.text = tip.title; });
            Hook(socket, EventTriggerType.PointerExit, _ => tooltip.text = "");
        }
        BuildLookPicker(card, i);
        BuildTierPicker(card, i);
        style.Label(card, hero.line, 30, 567, 795, 34, BodySize, Parchment);
        style.Label(card, "CAMPAIGN", 30, 603, 155, 38, CaptionSize, Muted);
        bool continuing = slot != null && (training || slot.CanContinue);
        style.Label(card, !continuing ? "None yet." : $"Battle {Mathf.Clamp((slot.march?.cleared ?? slot.taken) + 1, 1, 9)} of 9 · Level {slot.build.level}", 195, 603, 600, 38, BodySize);
        if (training && i == 0)
        {
            style.Label(card, "Preview only in this training field", 30, 647, 795, 64, BodySize, Muted);
            return;
        }
        style.Button(card, !continuing ? "START A CAMPAIGN" : "CONTINUE CAMPAIGN", 30, 647, 385, () => Select(i, false), 64, primary: true);
        if (continuing) style.Button(card, "START A NEW ONE", 435, 647, 385, () => Confirm(i), 64);
        void Value(string label, string name, Sprite icon, float x)
        {
            style.Label(card, label, x, 111, 218, 34, CaptionSize, Muted);
            Picture(card, icon, x, 154, 30, 30, Bronze);
            style.Label(card, name, x + 36, 144, 182, 50, 25);
        }
    }

    void BuildLookPicker(RectTransform card, int i)
    {
        style.CaptionPip(card, "LOOK", 376, 308, 448);
        var picker = style.Panel(card, "Look picker", 376, 345, 448, 49, surface: style.Art.oak);
        Arrow(0, Piece.LeftArrow, -1);
        lookButtons[i] = style.Button(picker, "", 44, 0, 360, () => Wear(i), 49);
        Arrow(404, Piece.RightArrow, 1);
        lookLocks[i] = Picture(card, closedLock, 376, 397, 28, 28, Bronze);
        lookLines[i] = style.Label(card, "", 414, 393, 410, 36, CaptionSize, Parchment);
        RefreshLook(i);

        void Arrow(float x, Piece art, int direction)
        {
            var target = Node(picker, direction < 0 ? "Previous look" : "Next look", x, 0, 44, 49);
            var arrow = style.Dress(target, art, 8, 4, 28, 41, Gold);
            Hit(target);
            var button = target.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => CycleLook(i, direction));
            var hover = target.gameObject.AddComponent<GMMenuHover>();
            hover.Enter = () => arrow.color = SpriteInk(arrow.sprite, Parchment);
            hover.Exit = () => arrow.color = SpriteInk(arrow.sprite, Gold);
        }
    }

    void BuildTierPicker(RectTransform card, int i)
    {
        style.CaptionPip(card, "DIFFICULTY", 376, 427, 448);
        tierButtons[i, 0] = style.Button(card, "Night", 376, 460, 216, () => ChooseTier(i, 1), 44, tab: true, compact: true);
        tierButtons[i, 1] = style.Button(card, "Storm", 606, 460, 218, () => ChooseTier(i, 2), 44, tab: true, compact: true);
        if (slots[i]?.StormOpen != true) Picture(tierButtons[i, 1].transform, closedLock, 46, 9, 26, 26, Bronze);
        tierLines[i] = style.Label(card, "", 376, 505, 448, 60, CaptionSize, Parchment);
        RefreshTier(i);
    }

    bool OwnsLook(int i) => looks[i] <= KnightLooks.UnlockedIndex(slots[i]?.LordWins ?? 0);

    void RefreshLook(int i)
    {
        bool owned = OwnsLook(i);
        bool worn = looks[i] == (slots[i]?.KnightLookIndex ?? 0);
        var button = lookButtons[i];
        button.SetCaption(KnightLooks.NameOf(looks[i], i == 1));
        button.Caption.enableAutoSizing = false;
        button.Caption.fontSize = 27;
        button.interactable = owned && !worn;
        lookLocks[i].enabled = !owned;
        GMBuildSheet.TL(lookLines[i].rectTransform, owned ? 376 : 414, 393, owned ? 448 : 410, 36);
        int wins = KnightLooks.WinsForIndex(looks[i]);
        lookLines[i].text = owned ? worn ? "Worn." : "Enter to wear it." :
            $"Defeat {wins} {(wins == 1 ? "Lord" : "Lords")} ({slots[i]?.LordWins ?? 0} so far)";
    }

    void CycleLook(int i, int direction)
    {
        SetFocus(i);
        SetControl(Control.Look);
        int count = KnightLooks.LastIndex + 1;
        looks[i] = (looks[i] + direction + count) % count;
        var slot = slots[i];
        previews[i].DressForMenu(i == 1, looks[i], slot?.Runes.Socketed(0), slot?.Runes.Socketed(1));
        RefreshLook(i);
    }

    void Wear(int i)
    {
        SetFocus(i);
        SetControl(Control.Look);
        var slot = slots[i];
        if (slot == null || !OwnsLook(i) || slot.KnightLookIndex == looks[i]) return;
        slot.WearLook(looks[i]);
        onWear?.Invoke(slot);
        RefreshLook(i);
    }

    void ChooseTier(int i, int tier)
    {
        SetFocus(i);
        SetControl(Control.Difficulty);
        if (slots[i]?.CanContinue == true || (tier == 2 && slots[i]?.StormOpen != true)) return;
        tiers[i] = tier;
        RefreshTier(i);
    }

    void RefreshTier(int i)
    {
        bool running = slots[i]?.CanContinue == true;
        bool open = slots[i]?.StormOpen == true;
        tierButtons[i, 0].interactable = !running || tiers[i] == 1;
        tierButtons[i, 1].interactable = open && (!running || tiers[i] == 2);
        for (int j = 0; j < 2; j++) tierButtons[i, j].SetPicked(tiers[i] == j + 1);
        tierLines[i].text = running ? $"This campaign: {(tiers[i] == 2 ? "Storm" : "Night")}" :
            !open ? "Defeat the Pale Regent to open the Storm." : tiers[i] == 1 ? "Storm: the Regent has fallen" :
            "Tougher foes. More elite battles. A captain in every last wave.";
    }

    void SetFocus(int index)
    {
        if (confirmation) return;
        bool changed = focus != index;
        focus = index;
        if (changed || string.IsNullOrEmpty(controls.text)) SetControl(Control.Campaign);
        if (brackets) brackets.Follow(cards[index]);
        for (int i = 0; i < 2; i++)
        {
            if (trims[i]) trims[i].color = i == index ? Gold : IronTrim;
            if (washes[i]) washes[i].enabled = i == index;
            if (previews[i]) previews[i].rotating = i == index;
        }
    }

    void SetControl(Control value)
    {
        control = value;
        controls.text = value switch
        {
            Control.Look => "← → Browse looks\n↑ ↓ Change row",
            Control.Difficulty => "← → Difficulty\n↑ ↓ Change row",
            _ => "Enter  Choose\n↑ ↓ Look or difficulty"
        };
        for (int i = 0; i < lookButtons.Length; i++) lookButtons[i].SetPicked(i == focus && value == Control.Look);
    }

    void Confirm(int i)
    {
        var slot = slots[i];
        int battle = Mathf.Clamp((slot.march?.cleared ?? slot.taken) + 1, 1, 9);
        int newTier = tiers[i];
        var dialog = style.Dialog(window, "START ANEW",
            $"This ends the {heroes[i].name}’s campaign at battle {battle}. His runes and looks are kept.",
            out confirmation, slot.StormOpen ? 174 : 80);
        float footer = 314;
        if (slot.StormOpen)
        {
            style.CaptionPip(dialog, "DIFFICULTY", 54, 337, 652);
            GMMenuButton night = null, storm = null;
            night = style.Button(dialog, "Night", 54, 377, 314, () => Pick(1), 44, tab: true, compact: true);
            storm = style.Button(dialog, "Storm", 392, 377, 314, () => Pick(2), 44, tab: true, compact: true);
            Pick(newTier);
            footer = 452;

            void Pick(int tier)
            {
                newTier = tier;
                night.SetPicked(tier == 1);
                storm.SetPicked(tier == 2);
            }
        }
        var end = style.Button(dialog, "END IT AND START ANEW", 32, footer, 432, () => { }, 64, true);
        end.gameObject.AddComponent<GMHoldButton>().onHeld = () => Select(i, true, newTier);
        style.Button(dialog, "KEEP IT", 480, footer, 244, Cancel, 64);
    }

    void Cancel() { if (confirmation) Destroy(confirmation.gameObject); confirmation = null; }
    internal void Select(int i, bool fresh) => Select(i, fresh, tiers[i]);

    void Select(int i, bool fresh, int tier)
    {
        if (leaving || training && heroes[i] != HeroKit.Sorcerer) return;
        leaving = true;
        choose(heroes[i].id, fresh, tier);
    }

    protected void Update()
    {
        if (!canvas || Time.frameCount == openedFrame) return;
        var kb = Keyboard.current; var pad = Gamepad.current;
        if (kb?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
        { if (confirmation) Cancel(); else close(); return; }
        if (confirmation || leaving) return;
        if (kb?.digit1Key.wasPressedThisFrame == true) { SetFocus(0); SetControl(Control.Campaign); }
        if (kb?.digit2Key.wasPressedThisFrame == true) { SetFocus(1); SetControl(Control.Campaign); }
        if (kb?.downArrowKey.wasPressedThisFrame == true || pad?.dpad.down.wasPressedThisFrame == true)
            SetControl((Control)(((int)control + 1) % 3));
        if (kb?.upArrowKey.wasPressedThisFrame == true || pad?.dpad.up.wasPressedThisFrame == true)
            SetControl((Control)(((int)control + 2) % 3));
        if (kb?.leftArrowKey.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true) Move(-1);
        if (kb?.rightArrowKey.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true) Move(1);
        if (kb?.enterKey.wasPressedThisFrame != true && pad?.buttonSouth.wasPressedThisFrame != true) return;
        if (control == Control.Look) Wear(focus);
        else if (control == Control.Campaign) Select(focus, false);
    }

    void Move(int direction)
    {
        if (control == Control.Look) CycleLook(focus, direction);
        else if (control == Control.Difficulty) ChooseTier(focus, direction < 0 ? 1 : 2);
        else SetFocus(direction < 0 ? 0 : 1);
    }

    internal void VerifyTextFit()
    {
        Canvas.ForceUpdateCanvases();
        foreach (var label in window.GetComponentsInChildren<TMP_Text>())
        {
            if (string.IsNullOrEmpty(label.text)) continue;
            label.ForceMeshUpdate();
            var size = label.rectTransform.rect.size;
            var bounds = label.textBounds.size;
            if (bounds.x > size.x + 2 || bounds.y > size.y + 2 || label.isTextTruncated)
                throw new InvalidOperationException($"Hero picker text exceeds its box at {Screen.width}x{Screen.height}: {label.text}");
        }
    }

    protected void OnDestroy()
    {
        if (close == null) return;
        for (int i = 0; i < 2; i++)
        {
            if (previews[i]) { previews[i].cam.targetTexture = null; Destroy(previews[i].gameObject); }
            if (portraits[i]) { portraits[i].Release(); Destroy(portraits[i]); }
        }
    }
}
