using UnityEngine;
using System;
using Gravemarch.Core;
using Gravemarch.FX;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using static GMMenuStyle;

public class GMHeroSelectScreen : MonoBehaviour
{
    readonly HeroPreview[] previews = new HeroPreview[2];
    readonly RenderTexture[] portraits = new RenderTexture[2];
    readonly Image[] trims = new Image[2], washes = new Image[2];
    readonly RectTransform[] cards = new RectTransform[2];
    GMSelectMark brackets;
    readonly Campaign[] slots = new Campaign[2];
    readonly HeroDef[] heroes = { HeroKit.Knight, HeroKit.Sorcerer };
    GMMenuStyle style;
    RectTransform window, confirmation;
    TMP_Text tooltip;
    Canvas canvas;
    RuneBladeGlow blade;
    Action close;
    Action<string, bool> choose;
    int focus, portraitLook;
    bool leaving, training;
    int openedFrame;

    internal void Show(Action back, Action<string, bool> select, int knightLook, int sorcLook, Campaign knightSlot, Campaign sorcererSlot, bool training = false)
    {
        openedFrame = Time.frameCount;
        this.training = training;
        slots[0] = knightSlot; slots[1] = sorcererSlot;
        close = back; choose = select; portraitLook = sorcLook;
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
        window = style.MenuWindow(transform, canvas, "CHOOSE YOUR HERO", 552, Large);
        for (int i = 0; i < heroes.Length; i++)
        {
            BuildCard(i, i == 0 ? knightLook : sorcLook);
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
        style.Label(window, "Enter  Choose", 1480, 904, 242, 58, CaptionSize, Muted, true);
        brackets = style.SelectionMark(window, 855, 724, false);
        SetFocus(HeroKit.Current == HeroKit.Knight ? 0 : 1);
    }

    void BuildCard(int i, int look)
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
        var head = slot?.Runes.Socketed(0); var shaft = slot?.Runes.Socketed(1);
        if (i == 0)
        {
            KnightLooks.Dress(p.body, look);
            p.body.anim.SetStance(Library.AnimClip("l_idle"), null);
            if (p.body.Held && RuneBladeGlow.Blade.Measure(p.body.Held, p.body.rightHand.position, out var shape))
            {
                blade = p.body.Held.AddComponent<RuneBladeGlow>();
                blade.SetPreviewBlade(p.body.Held, shape); blade.SetRunes(head, shaft, RuneBladeGlow.Change.Preview, 0);
            }
        }
        else
        {
            p.body.DressSorcerer(look, head, shaft);
            p.body.anim.SetStance(Library.AnimClip("s_idle_cast"), null);
        }
        p.body.anim.EvaluateNow(0);
        if (i == 1) HeroBody.AnimateStaffPreview(p.body.Held);
        p.body.SetLayer(8);
        p.cam.allowHDR = false;
        var image = style.BayRender(bay, bay.Rect, "Portrait", 5, 5, 320, 510,
            Color.white, GMMenuDressingArt.Finish.Portrait);
        image.texture = portraits[i];
        var banner = Node(card, "Name banner", 372, 24, 458, 68);
        Layer(banner, cat.cardIcons[4], IronTrim);
        style.Label(banner, hero.name.ToUpperInvariant(), 10, 0, 438, 68, 37, Parchment, true, true);
        style.Rule(card, 376, 100, 448);
        Value("WEAPON", i == 0 ? "Greatsword" : "Staff", cat.cardIcons[i], 127);
        Value("ATTACK", i == 0 ? "Weapon Attack" : "Staff Bolt", cat.cardIcons[2 + i], 245);
        style.Label(card, "RUNES", 376, 370, 432, 36, CaptionSize, Muted);
        for (int j = 0; j < 2; j++)
        {
            var rune = slot?.Runes.Socketed(j);
            var socket = Node(card, "Socket " + (j + 1), 378 + 64 * j, 414, 52, 52);
            style.Socket(socket, 0, 0, 52, null, Bronze);
            if (rune != null)
            {
                Picture(socket, style.Art.Stone(Array.IndexOf(Domains, rune.Domain)),
                    10, 10, 32, 32, Color.white);
            }
            Hit(socket);
            var tip = socket.gameObject.AddComponent<GMHoverTip>(); tip.title = rune?.Name ?? "Empty socket"; tip.accent = Bronze;
            Hook(socket, EventTriggerType.PointerEnter, _ => { SetFocus(i); tooltip.text = tip.title; });
            Hook(socket, EventTriggerType.PointerExit, _ => tooltip.text = "");
        }
        style.Label(card, hero.line, 30, 536, 795, 62, BodySize, Parchment);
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
        void Value(string label, string name, Sprite icon, float y)
        {
            style.Label(card, label, 376, y, 432, 36, CaptionSize, Muted);
            Picture(card, icon, 378, y + 44, 36, 36, Bronze);
            style.Label(card, name, 430, y + 34, 385, 57, BodySize);
        }
    }

    void SetFocus(int index)
    {
        if (confirmation) return;
        focus = index;
        if (brackets) brackets.Follow(cards[index]);
        for (int i = 0; i < 2; i++)
        {
            if (trims[i]) trims[i].color = i == index ? Gold : IronTrim;
            if (washes[i]) washes[i].enabled = i == index;
            if (previews[i]) previews[i].rotating = i == index;
        }
    }

    void Confirm(int i)
    {
        var dialog = style.Dialog(window, "START ANEW", $"This ends the {heroes[i].name}’s campaign at battle {Mathf.Clamp((slots[i].march?.cleared ?? slots[i].taken) + 1, 1, 9)}. His runes and looks are kept.", out confirmation, 80);
        var end = style.Button(dialog, "END IT AND START ANEW", 32, 314, 432, () => { }, 64, true);
        end.gameObject.AddComponent<GMHoldButton>().onHeld = () => Select(i, true);
        style.Button(dialog, "KEEP IT", 480, 314, 244, Cancel, 64);
    }

    void Cancel() { if (confirmation) Destroy(confirmation.gameObject); confirmation = null; }
    internal void Select(int i, bool fresh) { if (leaving || training && heroes[i] != HeroKit.Sorcerer) return; leaving = true; choose(heroes[i].id, fresh); }

    protected void Update()
    {
        if (!canvas || Time.frameCount == openedFrame) return;
        var kb = Keyboard.current; var pad = Gamepad.current;
        if (kb?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
        { if (confirmation) Cancel(); else close(); return; }
        if (confirmation || leaving) return;
        if (kb?.digit1Key.wasPressedThisFrame == true || kb?.leftArrowKey.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true) SetFocus(0);
        if (kb?.digit2Key.wasPressedThisFrame == true || kb?.rightArrowKey.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true) SetFocus(1);
        if (kb?.enterKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true) Select(focus, false);
    }

    protected void LateUpdate()
    {
        if (blade && previews[0]) blade.Draw(previews[0].cam);
        if (previews[1]) previews[1].body.SeatStaff(SorcererCatalogue.Current.looks[portraitLook]);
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
