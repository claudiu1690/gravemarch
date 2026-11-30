using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using Gravemarch.FX;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-90)]
public sealed partial class GMRunesScreen : MonoBehaviour
{
    // Existing generated UI builders bind these fonts. The owned art is a player Resource.
    [Serializable]
    public sealed class Art
    {
        public Sprite oak, bronze, frame, sword;
        public TMP_FontAsset display, body;
    }

    static readonly Domain[] Domains = { Domain.Frost, Domain.Hex, Domain.Blood, Domain.Bone };
    static readonly Color Oak = new Color32(72, 45, 26, 255);
    static readonly Color Bronze = new Color32(185, 140, 88, 255);
    static readonly Color Muted = new Color32(189, 183, 170, 255);
    const int Hilt = 0, Tip = 1, FirstStone = 2, FirstRow = 14, Swap = 18, Back = 19, Options = 20, Quit = 21;

    sealed class Tile
    {
        internal RectTransform rect, jewel;
        internal Image ring, recess, imprint, stone, mark, sheen, light, flash;
        internal Domain? domain;
        internal TMP_Text name, points, count;
    }

    sealed class Hit
    {
        internal RectTransform rect;
        internal Image edge;
        internal Action action;
    }

    GMUIRoot root;
    Canvas canvas;
    RuneTabArt sprites;
    TMP_FontAsset display, body;
    RectTransform panel, hitShield, tipCard, detailPlate;
    TMP_Text hint, previewLabel, lookLabel, swordShare, detailText, tipText;
    ScrollRect detailScroll;
    AudioSource audio;
    Image swapPlate;
    SwordView sword;
    RawImage swordImage;
    Tile[] sockets = new Tile[2], pouch = new Tile[12];
    readonly Dictionary<int, Hit> hits = new();
    readonly DomainRune[] actual = new DomainRune[2], trial = new DomainRune[2], shown = new DomainRune[2];
    readonly int[] totals = new int[4], projected = new int[4], earned = new int[4], beforeTotals = new int[4];
    Action close;
    Action<int> selectTab;
    bool lookOnly, standalone, layoutLookOnly, prevEscape, pointPreview, closing;
    int hover = -1, focus = -1, drag = -1, holdA = -1, pressedStone = -1;
    float heldAt, clickedAt, nextMove;
    bool quickFired, stickRepeating;
    DomainRune held;
    RuneBladeGlow.Change effect;
    float effectAt = -99, effectTime, seatAt, bonusAt = -99;
    int effectSlot = -1, newBonusRank, previousBonusRank;
    DomainRune feedbackRune;
    string swordLabel;
    Domain? bonusDomain, detailDomain;
    bool detailIsPreview;
    string previousDetail;
    int openedOn;

    public static GMRunesScreen Create(GMUIRoot root)
    {
        return Create(root, root.canvas ? root.canvas.transform : root.transform, false, root.CloseOverlays, null);
    }

    internal static GMRunesScreen Create(GMUIRoot root, Transform parent, bool embedded, Action close, Action<int> selectTab)
    {
        var layer = Node(parent, "Runes", 0, 0, 0, 0);
        Stretch(layer);
        layer.gameObject.SetActive(false);
        var page = layer.gameObject.AddComponent<GMRunesScreen>();
        page.root = root;
        page.canvas = root.canvas;
        page.sprites = RuneTabArt.Load();
        page.standalone = !embedded;
        page.close = close;
        page.selectTab = selectTab;
        page.audio = layer.gameObject.AddComponent<AudioSource>();
        page.audio.playOnAwake = false;
        var bank = Resources.Load<GMSoundBank>("GMSoundBank");
        if (bank && bank.mixer) page.audio.outputAudioMixerGroup = bank.mixer.FindMatchingGroups("UI").FirstOrDefault();
        var fallbackTitle = root.pause ? root.pause.transform.Find("Panel_Menu/Label_Header")?.GetComponent<TMP_Text>() : null;
        var fallbackBody = root.pause && root.pause.resume ? root.pause.resume.GetComponentInChildren<TMP_Text>(true) : null;
        page.display = root.runeArt?.display ? root.runeArt.display : fallbackTitle ? fallbackTitle.font : null;
        page.body = root.runeArt?.body ? root.runeArt.body : fallbackBody ? fallbackBody.font : null;
        return page;
    }

    void OnEnable()
    {
        openedOn = Time.frameCount;
        lookOnly = !standalone || GameState.Flow != FlowState.ConquestMap;
#if GM_SANDBOX
        if (standalone) lookOnly = false; // J/U can edit while the arena is frozen.
#endif
        prevEscape = root.handleEscape;
        root.handleEscape = false;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        RuneBook.Changed += Refresh;
        Reflow();
        sword.Visible(true);
        Refresh();
    }

    void OnDisable()
    {
        RuneBook.Changed -= Refresh;
        held = null;
        hover = focus = drag = holdA = pressedStone = -1;
        quickFired = stickRepeating = false;
        pointPreview = closing = false;
        effectAt = bonusAt = -99;
        effectSlot = -1;
        seatAt = -99;
        effectTime = 0;
        effect = RuneBladeGlow.Change.Preview;
        feedbackRune = null;
        bonusDomain = null;
        previousDetail = null;
        detailDomain = null;
        sword?.Set(RuneBook.Socketed(Hilt), RuneBook.Socketed(Tip), RuneBladeGlow.Change.Preview, 0);
        sword?.Visible(false);
        if (tipCard) tipCard.gameObject.SetActive(false);
        if (root) root.handleEscape = prevEscape;
        ClearSelection();
        if (root && root.skillTip) root.skillTip.Hide();
    }

    void OnDestroy() => sword?.Dispose();

    void ClearSelection()
    {
        var es = EventSystem.current;
        if (es && es.currentSelectedGameObject && es.currentSelectedGameObject.transform.IsChildOf(transform))
            es.SetSelectedGameObject(null);
    }

    void Update()
    {
        if (Reflow()) Refresh();
        if (Time.frameCount != openedOn) ReadInput();
        if (!isActiveAndEnabled) return;
        Animate();
    }

    void LateUpdate()
    {
        if (closing)
        {
            closing = false;
            close();
            return;
        }
        UpdateSword();
        sword.Draw();
    }

    void UpdateSword()
    {
        var hero = GameState.Flow == FlowState.ConquestMap ? (GM.I ? GM.I.RuneMapBody : null) : Hero.I ? Hero.I.body : null;
        var model = hero && hero.WeaponOf == "sword_G" ? hero.Held : null;
        if (model) sword.Show(model, hero.rightHand ? hero.rightHand.position : model.transform.position);
        else
        {
            var fallback = GearLooks.I ? GearLooks.I.Weapon("sword_G") : null;
            if (fallback?.prefab) sword.Show(fallback.prefab, fallback.prefab.transform.TransformPoint(Vector3.up * .1f));
        }
        if (Time.unscaledTime >= seatAt)
            sword.Set(shown[Hilt], shown[Tip], effect, effectTime);
        string name = "Dark knight's greatsword";
#if GM_SANDBOX
        if (Hero.I && Hero.I.body) name = Hero.I.body.RuneSwordName ?? name;
#endif
        if (swordLabel == name) return;
        lookLabel.text = swordLabel = name;
    }

    void ReadInput()
    {
        var key = Keyboard.current;
        var pad = Gamepad.current;
        if ((key != null && key.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
        {
            if (held != null) CancelHold();
            else RequestClose();
            return;
        }
        if ((key != null && key.gKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame))
        {
            RequestClose();
            return;
        }

        var direction = Vector2.zero;
        if (key != null)
        {
            if (key.leftArrowKey.wasPressedThisFrame || key.aKey.wasPressedThisFrame) direction.x--;
            if (key.rightArrowKey.wasPressedThisFrame || key.dKey.wasPressedThisFrame) direction.x++;
            if (key.upArrowKey.wasPressedThisFrame || key.wKey.wasPressedThisFrame) direction.y++;
            if (key.downArrowKey.wasPressedThisFrame || key.sKey.wasPressedThisFrame) direction.y--;
        }
        if (pad != null)
        {
            if (pad.dpad.left.wasPressedThisFrame) direction.x--;
            if (pad.dpad.right.wasPressedThisFrame) direction.x++;
            if (pad.dpad.up.wasPressedThisFrame) direction.y++;
            if (pad.dpad.down.wasPressedThisFrame) direction.y--;
            var stick = pad.leftStick.ReadValue();
            if (stick.sqrMagnitude < .13f) stickRepeating = false;
            if (stick.sqrMagnitude > .35f && (!stickRepeating || Time.unscaledTime >= nextMove))
            {
                direction = Mathf.Abs(stick.x) > Mathf.Abs(stick.y) ? new Vector2(Mathf.Sign(stick.x), 0) : new Vector2(0, Mathf.Sign(stick.y));
                nextMove = Time.unscaledTime + (stickRepeating ? .12f : .29f);
                stickRepeating = true;
            }
        }
        if (direction != Vector2.zero) Move(direction.normalized);
        if (pad != null && Mathf.Abs(pad.rightStick.y.ReadValue()) > .3f)
            detailScroll.verticalNormalizedPosition = Mathf.Clamp01(detailScroll.verticalNormalizedPosition +
                pad.rightStick.y.ReadValue() * Time.unscaledDeltaTime * 1.7f);
        if (key != null)
        {
            if ((key.enterKey.wasPressedThisFrame && !key.leftAltKey.isPressed && !key.rightAltKey.isPressed) ||
                key.spaceKey.wasPressedThisFrame) Activate(focus, true);
            if (key.fKey.wasPressedThisFrame && IsStone(focus)) QuickSocket(focus);
            if (key.backspaceKey.wasPressedThisFrame || key.deleteKey.wasPressedThisFrame) Unsocket(focus);
            if (key.xKey.wasPressedThisFrame) SwapSockets();
        }
        if (pad == null) return;
        if (pad.buttonNorth.wasPressedThisFrame) SwapSockets();
        if (pad.buttonWest.wasPressedThisFrame) Unsocket(focus);
        if (pad.buttonSouth.wasPressedThisFrame)
        {
            holdA = focus;
            heldAt = Time.unscaledTime;
            quickFired = false;
            if (!IsStone(holdA))
            {
                Activate(holdA, true);
                quickFired = true;
            }
        }
        if (IsStone(holdA) && !quickFired && pad.buttonSouth.isPressed && Time.unscaledTime - heldAt >= .42f)
        {
            quickFired = true;
            QuickSocket(holdA);
        }
        if (pad.buttonSouth.wasReleasedThisFrame)
        {
            if (!quickFired && IsStone(holdA)) Activate(holdA, true);
            holdA = -1;
        }
    }

    void Move(Vector2 direction)
    {
        hover = -1;
        if (focus < 0) { SetFocus(held != null ? Hilt : FirstStone); return; }
        if (held != null && Mathf.Abs(direction.x) > .5f && IsSocket(focus))
        {
            SetFocus(direction.x < 0 ? Hilt : Tip);
            return;
        }
        var from = Center(hits[focus].rect);
        float nearest = float.MaxValue;
        int best = focus;
        foreach (var entry in hits)
        {
            var delta = Center(entry.Value.rect) - from;
            float forward = Vector2.Dot(delta, direction);
            if (forward <= 4) continue;
            float side = Mathf.Abs(delta.x * direction.y - delta.y * direction.x);
            float cost = forward + side * 2f + side * side / forward;
            if (cost >= nearest) continue;
            nearest = cost;
            best = entry.Key;
        }
        SetFocus(best);
    }

    static Vector2 Center(RectTransform rect) => rect.TransformPoint(rect.rect.center);

    void SetFocus(int id)
    {
        hover = -1;
        focus = id;
        Acknowledge(id);
        Refresh();
    }

    void Point(int id)
    {
        hover = id;
        focus = -1;
        Acknowledge(id);
        Refresh();
    }

    void Acknowledge(int id)
    {
        if (IsStone(id) && RuneBook.Available(StoneAt(id)) > 0) RuneBook.See(StoneAt(id));
    }

    void Click(int id, PointerEventData pointer)
    {
        if (pointer.button == PointerEventData.InputButton.Right)
        {
            if (IsSocket(id)) Unsocket(id);
            if (IsStone(id)) QuickSocket(id);
            return;
        }
        if (pointer.button != PointerEventData.InputButton.Left) return;
        if (IsStone(id))
        {
            float now = Time.unscaledTime;
            if (id == pressedStone && now - clickedAt <= .32f)
            {
                pressedStone = -1;
                QuickSocket(id);
                return;
            }
            pressedStone = id;
            clickedAt = now;
        }
        else pressedStone = -1;
        Activate(id, false);
    }

    void Activate(int id, bool byFocus)
    {
        if (!hits.TryGetValue(id, out var hit)) return;
        if (hit.action != null) { hit.action(); return; }
        if (lookOnly) return;
        if (IsSocket(id) && held != null) PlaceRune(held, id);
        else if (IsStone(id)) PickUp(id, byFocus);
    }

    void PickUp(int id, bool focusSockets)
    {
        var rune = StoneAt(id);
        if (RuneBook.Available(rune) == 0) return;
        held = rune;
        if (focusSockets) SetFocus(Hilt);
        else Refresh();
    }

    void CancelHold()
    {
        held = null;
        drag = -1;
        pressedStone = -1;
        Refresh();
    }

    // The map and pause screens also read G/Esc. Hand control back after their Update.
    void RequestClose() => closing = true;

    void QuickSocket(int id)
    {
        if (lookOnly || RuneBook.Available(StoneAt(id)) <= 0) return;
        int slot = FirstEmpty();
        if (slot < 0) PickUp(id, hover < 0);
        else PlaceRune(StoneAt(id), slot);
    }

    void PlaceRune(DomainRune rune, int slot)
    {
        if (lookOnly || actual[slot] == rune) return;
        int oldRank = CurrentEarned(rune.Domain);
        RecordPoints();
        held = null;
        hover = -1;
        effect = slot == Hilt ? RuneBladeGlow.Change.SeatHilt : RuneBladeGlow.Change.SeatTip;
        effectSlot = slot;
        effectAt = Time.unscaledTime;
        seatAt = effectAt + .12f;
        effectTime = .4f;
        feedbackRune = rune;
        if (!RuneBook.Socket(rune, slot))
        {
            effectAt = seatAt = -99;
            feedbackRune = null;
        }
        else
        {
            newBonusRank = CurrentEarned(rune.Domain);
            previousBonusRank = oldRank;
            bonusDomain = newBonusRank > oldRank ? rune.Domain : null;
            bonusAt = seatAt + .38f;
        }
        Refresh();
    }

    void Unsocket(int slot)
    {
        if (lookOnly || !IsSocket(slot) || actual[slot] == null) return;
        RecordPoints();
        CancelHold();
        effect = slot == Hilt ? RuneBladeGlow.Change.RemoveHilt : RuneBladeGlow.Change.RemoveTip;
        effectSlot = slot;
        effectAt = seatAt = Time.unscaledTime;
        effectTime = .3f;
        feedbackRune = null;
        bonusDomain = null;
        Play(sprites.scrape, .42f);
        RuneBook.Unsocket(slot);
    }

    void SwapSockets()
    {
        if (lookOnly || FirstEmpty() >= 0) return;
        RecordPoints();
        held = null;
        if (IsStone(hover) || IsSocket(hover)) hover = -1;
        if (IsStone(focus) || IsSocket(focus)) focus = Swap;
        effectAt = seatAt = Time.unscaledTime;
        effect = RuneBladeGlow.Change.Swap;
        effectTime = .4f;
        effectSlot = -1;
        feedbackRune = null;
        bonusDomain = null;
        Play(sprites.slide, .54f);
        RuneBook.Swap();
    }

    void RecordPoints() => Array.Copy(totals, beforeTotals, totals.Length);
    void Play(AudioClip clip, float gain) { if (clip) audio.PlayOneShot(clip, gain); }

    static bool IsStone(int id) => id >= FirstStone && id < FirstRow;
    static bool IsSocket(int id) => id is Hilt or Tip;
    static DomainRune StoneAt(int id) => RuneBook.Catalog[id - FirstStone];
    int FirstEmpty() => actual[Hilt] == null ? Hilt : actual[Tip] == null ? Tip : -1;

    void Refresh()
    {
        if (!isActiveAndEnabled || !panel) return;
        actual[Hilt] = RuneBook.Socketed(Hilt);
        actual[Tip] = RuneBook.Socketed(Tip);
        if (held != null && RuneBook.Available(held) == 0) held = null;
        int id = hover >= 0 ? hover : focus;
        int previewSlot = -1;
        DomainRune rune = null;
        if (IsStone(id) && RuneBook.Available(StoneAt(id)) > 0)
        {
            rune = StoneAt(id);
            previewSlot = FirstEmpty();
            if (previewSlot < 0) previewSlot = Hilt;
            if (actual[previewSlot] == rune && actual[1 - previewSlot] != rune && FirstEmpty() < 0)
                previewSlot = 1 - previewSlot;
        }
        else if (held != null)
        {
            rune = held;
            previewSlot = IsSocket(id) ? id : FirstEmpty();
            if (previewSlot < 0) previewSlot = Hilt;
        }
        trial[Hilt] = actual[Hilt];
        trial[Tip] = actual[Tip];
        if (previewSlot >= 0) trial[previewSlot] = rune;
        bool wasPreview = pointPreview;
        pointPreview = previewSlot >= 0 && actual[previewSlot] != rune &&
            Time.unscaledTime >= seatAt + effectTime;
        shown[Hilt] = pointPreview ? trial[Hilt] : actual[Hilt];
        shown[Tip] = pointPreview ? trial[Tip] : actual[Tip];
        if (pointPreview || wasPreview && Time.unscaledTime >= seatAt + effectTime)
        {
            effect = RuneBladeGlow.Change.Preview;
            effectTime = .15f;
        }
        previewLabel.gameObject.SetActive(pointPreview);

        if (held != null) hint.text = FirstEmpty() < 0 ? "Both sockets are full. Pick the one to replace." :
            held.Name + " held. Pick a socket.";
        else
        {
            bool empty = actual[Hilt] == null && actual[Tip] == null;
            foreach (var stone in RuneBook.Catalog) if (RuneBook.Available(stone) > 0) { empty = false; break; }
            hint.text = lookOnly ? "You can change runes on the campaign map." : empty ?
                "No runes yet. Lords and treasure chests carry them." : "Pick a rune, then pick a socket.";
        }
        for (int i = 0; i < pouch.Length; i++) UpdateStone(pouch[i], StoneAt(i + FirstStone));
        for (int i = 0; i < sockets.Length; i++)
        {
            bool replacement = pointPreview && i == previewSlot;
            var stone = replacement ? trial[i] : actual[i];
            SetJewel(sockets[i], stone, true);
            sockets[i].name.text = stone?.Name ?? "Empty socket";
            sockets[i].points.text = replacement && actual[i] != null ? "replaces " + actual[i].Name :
                stone != null ? PointsText(stone) : "";
        }
        if (swapPlate) swapPlate.color = FirstEmpty() < 0 ? PlateTrim : new Color32(86, 85, 86, 255);
        foreach (var entry in hits) if (entry.Value.edge) entry.Value.edge.enabled = entry.Key == id;
        if (swapPlate) hits[Swap].edge.color = FirstEmpty() < 0 ? GMUIStyle.Gold : Bronze;
        var domain = IsStone(id) ? StoneAt(id).Domain : IsSocket(id) ? (trial[id] ?? actual[id])?.Domain :
            id >= FirstRow && id < Swap ? Domains[id - FirstRow] : null;
        UpdateDomains(domain ?? rune?.Domain ?? bonusDomain ?? (actual[Hilt] ?? actual[Tip])?.Domain);
        UpdateTip(id);
    }

    static string PointsText(DomainRune rune) => $"{rune.Points} {rune.Domain} {(rune.Points == 1 ? "point" : "points")}";

    void UpdateStone(Tile tile, DomainRune rune)
    {
        int count = RuneBook.Available(rune);
        SetJewel(tile, count > 0 ? rune : null, false);
        tile.count.text = count > 0 ? count.ToString() : "";
        tile.imprint.enabled = count == 0;
        tile.jewel.anchoredPosition = Vector2.up * (held == rune ? 4 : 0);
        tile.light.sprite = rune.Grade == RuneGrade.Grand ? sprites.claw :
            rune.Grade == RuneGrade.Greater ? sprites.bronzeRing : sprites.socket;
        tile.light.color = count > 0 ? WithAlpha(DomainInk(rune.Domain), held == rune ? .75f : .38f) : Color.clear;
    }

    void SetJewel(Tile tile, DomainRune rune, bool socket)
    {
        bool show = rune != null;
        tile.domain = rune?.Domain;
        Color rim = socket ? IronTrim : new Color32(61, 63, 70, 255);
        tile.ring.color = show ? Color.Lerp(rim, GMFxWeaponHook.RuneTint(rune.Domain), .53f) : rim;
        tile.stone.enabled = tile.mark.enabled = show;
        tile.sheen.enabled = show && (rune.Grade == RuneGrade.Grand || !socket && RuneBook.IsUnseen(rune));
        if (!show) return;
        int index = Array.IndexOf(Domains, rune.Domain);
        tile.stone.sprite = sprites.Stone(index);
        tile.stone.color = StoneTint(rune);
        tile.mark.sprite = GMUIStyle.DomainIcon(rune.Domain);
        tile.mark.color = new Color(.08f, .07f, .10f, .8f);
    }

    void Animate()
    {
        float now = Time.unscaledTime;
        float pulse = .5f + .5f * Mathf.Sin(now * 3.4f);
        foreach (var tile in pouch)
            if (tile.sheen.enabled && tile.domain.HasValue)
                tile.sheen.color = WithAlpha(DomainInk(tile.domain.Value), .18f + pulse * .31f);
        foreach (var tile in sockets)
        {
            Color glow = tile.domain.HasValue ? DomainInk(tile.domain.Value) : GMUIStyle.Gold;
            tile.light.color = WithAlpha(glow, held != null ? .28f + pulse * .26f :
                tile.domain.HasValue ? .32f + pulse * .15f : 0);
            if (tile.sheen.enabled) tile.sheen.color = WithAlpha(glow, .14f + pulse * .2f);
            if (tile.flash) tile.flash.enabled = false;
        }
        if (feedbackRune != null && effectSlot >= 0)
        {
            var socket = sockets[effectSlot];
            float since = now - seatAt;
            socket.jewel.anchoredPosition = Vector2.up * (Mathf.Clamp01(-since / .12f) * 13);
            if (since >= 0 && since < .15f)
            {
                float t = since / .15f;
                socket.flash.enabled = true;
                socket.flash.color = WithAlpha(GMFxWeaponHook.RuneTint(feedbackRune.Domain), 1 - t);
                socket.flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(.72f, 1.14f, t);
            }
            if (since >= 0 && effectAt < seatAt)
            {
                effectAt = seatAt;
                Play(sprites.seat, .7f);
                Play(sprites.DomainSound(Array.IndexOf(Domains, feedbackRune.Domain)), .48f);
            }
            if (since >= .49f) feedbackRune = null;
        }
        if (bonusDomain.HasValue && now >= bonusAt)
        {
            if (now - bonusAt <= Time.unscaledDeltaTime)
            {
                Play(sprites.bell, .5f);
                Refresh();
            }
            if (now - bonusAt >= .65f)
            {
                bonusDomain = null;
                Refresh();
            }
        }
        if (now >= seatAt + effectTime && effect != RuneBladeGlow.Change.Preview)
        {
            effect = RuneBladeGlow.Change.Preview;
            effectTime = .15f;
            Refresh();
        }
        AnimateDomains(pulse);
    }

    static Color WithAlpha(Color tint, float alpha) => new Color(tint.r, tint.g, tint.b, alpha);

    static Color DomainInk(Domain domain) => domain switch
    {
        Domain.Frost => new Color32(143, 215, 255, 255),
        Domain.Hex => new Color32(177, 141, 247, 255),
        Domain.Blood => new Color32(218, 141, 163, 255),
        _ => new Color32(242, 230, 196, 255)
    };

    static Color StoneTint(DomainRune rune) =>
        Color.Lerp(GMFxWeaponHook.RuneTint(rune.Domain), DomainInk(rune.Domain), rune.Domain == Domain.Blood ? .36f : .65f);

#if GM_SANDBOX
    internal void TestPoint(DomainRune rune) => SetFocus(FirstStone + Array.IndexOf(RuneBook.Catalog.ToArray(), rune));
    internal void TestClearPoint() => Point(-1);
    internal void TestHold(DomainRune rune) => PickUp(FirstStone + Array.IndexOf(RuneBook.Catalog.ToArray(), rune), true);
    internal void TestRelease() { CancelHold(); Point(-1); }
    internal void TestSwap() => SwapSockets();
    internal void TestPointSocket(bool tip) => SetFocus(tip ? Tip : Hilt);
    internal void TestPointSwap() => SetFocus(Swap);
    internal bool TestShowingPreview => pointPreview;

    internal void TestLongNames()
    {
        const string frost = "Greater Frost Rune of the Frozen Citadel";
        const string blood = "Grand Blood Rune of the Scarlet Dominion";
        sockets[Hilt].name.text = blood;
        sockets[Hilt].points.text = "replaces " + frost;
        sockets[Tip].name.text = "Greater Hex Rune of the Silent Watch";
        tipText.text = tipText.text.Replace(StoneAt(focus).Name.ToUpperInvariant(), blood.ToUpperInvariant());
    }
#endif
}
