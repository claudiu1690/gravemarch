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
using static GMMenuStyle;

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

    const int Hilt = 0, Tip = 1, FirstStone = 2, FirstRow = 14, Back = 18;

    sealed class Tile
    {
        internal RectTransform rect, jewel;
        internal Image ring, recess, imprint, stone, mark, sheen, light, flash;
        internal Domain? domain;
        internal TMP_Text name, points, count;
        internal GameObject countBadge;
        internal int countNow = -1, countFrom;
        internal float arrival = -99;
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
    GMMenuStyle style;
    RectTransform panel, hitShield, tipCard, detailPlate;
    TMP_Text hint, previewLabel, lookLabel, swordShare, detailText, tipText;
    ScrollRect detailScroll;
    AudioSource audio;
    internal bool ShowsStaff => sword != null && sword.ShowsStaff;
    SwordView sword;
    HeroPreview roadSwordSource;
    RawImage swordHalo;
    Tile[] sockets = new Tile[2], pouch = new Tile[12];
    readonly Dictionary<int, Hit> hits = new();
    readonly DomainRune[] actual = new DomainRune[2], trial = new DomainRune[2], shown = new DomainRune[2];
    readonly int[] totals = new int[4], projected = new int[4], earned = new int[4], beforeTotals = new int[4];
    Action close;
    bool roadEdits;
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
        return Create(root, root.canvas ? root.canvas.transform : root.transform, false, root.CloseOverlays);
    }

    internal static GMRunesScreen Create(GMUIRoot root, Transform parent, bool embedded, Action close)
    {
        var layer = Node(parent, "Runes", 0, 0, 0, 0);
        Stretch(layer);
        layer.gameObject.SetActive(false);
        var page = layer.gameObject.AddComponent<GMRunesScreen>();
        page.root = root;
        page.canvas = root.canvas;
        page.style = new GMMenuStyle(root);
        page.sprites = page.style.Art;
        page.standalone = !embedded;
        page.close = close;
        page.audio = layer.gameObject.AddComponent<AudioSource>();
        page.audio.playOnAwake = false;
        var bank = Resources.Load<GMSoundBank>("GMSoundBank");
        if (bank && bank.mixer) page.audio.outputAudioMixerGroup = bank.mixer.FindMatchingGroups("UI").FirstOrDefault();
        return page;
    }

    internal void AllowRoadEdits(bool allowed) => roadEdits = allowed;

    void OnEnable()
    {
        openedOn = Time.frameCount;
        lookOnly = !roadEdits && (!standalone || GameState.Flow is not (FlowState.ConquestMap or FlowState.MarchRoute));
#if GM_SANDBOX
        if (standalone) lookOnly = false; // J/U can edit while the arena is frozen.
#endif
        if (standalone)
        {
            prevEscape = root.handleEscape;
            root.handleEscape = false;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }
        RuneBook.Changed += Refresh;
        Reflow();
        sword.Visible(true);
        if (GameState.Flow == FlowState.MarchRoute && GM.I && GM.I.campaign?.look is HeroLook look)
        {
            roadSwordSource = HeroPreview.CreateStats(look);
            roadSwordSource.cam.enabled = false;
        }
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
        foreach (var tile in pouch) if (tile != null) tile.countNow = -1;
        sword?.Set(RuneBook.Socketed(Hilt), RuneBook.Socketed(Tip), RuneBladeGlow.Change.Preview, 0);
        sword?.Visible(false);
        if (roadSwordSource)
        {
            Destroy(roadSwordSource.gameObject);
            roadSwordSource = null;
        }
        if (tipCard) tipCard.gameObject.SetActive(false);
        if (root && standalone) root.handleEscape = prevEscape;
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
        if ((standalone || roadEdits) && Time.frameCount != openedOn) ReadInput();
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
        var hero = roadSwordSource ? roadSwordSource.body :
            GameState.Flow == FlowState.ConquestMap ? (GM.I ? GM.I.RuneMapBody : null) : Hero.I ? Hero.I.body : null;
        if (layoutStaff)
        {
            if (!hero || !hero.StaffAnchor || !hero.Held)
            {
                sword.HideModel();
                lookLabel.text = Weapons.Staff.name;
                return;
            }
            sword.ShowStaff(hero, shown[Hilt], shown[Tip]);
            if (swordHalo) swordHalo.enabled = shown[Hilt] != null || shown[Tip] != null;
            lookLabel.text = hero.RuneSwordName;
            return;
        }
        var model = hero && hero.WeaponOf == "sword_G" ? hero.Held : null;
        if (model) sword.Show(model, hero.rightHand ? hero.rightHand.position : model.transform.position);
        else
        {
            var fallback = GearLooks.I ? GearLooks.I.Weapon("sword_G") : null;
            if (fallback?.prefab) sword.Show(fallback.prefab, fallback.prefab.transform.TransformPoint(Vector3.up * .1f));
        }
        if (swordHalo) swordHalo.enabled = shown[Hilt] != null || shown[Tip] != null;
        if (Time.unscaledTime >= seatAt)
            sword.Set(shown[Hilt], shown[Tip], effect, effectTime);
        string name = (hero ? hero.RuneSwordName : null) ?? "Greatsword";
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
            else if (!roadEdits) RequestClose();
            return;
        }
        if ((key != null && key.gKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame))
        {
            if (!roadEdits) RequestClose();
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
        }
        if (pad == null) return;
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
        if (standalone || roadEdits) focus = -1;
        Acknowledge(id);
        Refresh();
    }

    void Acknowledge(int id)
    {
        if (!lookOnly && IsStone(id) && RuneBook.Available(StoneAt(id)) > 0) RuneBook.See(StoneAt(id));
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
            bonusAt = seatAt + .3f;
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
            hint.text = empty ? "No runes yet. Lords and treasure chests carry them." : lookOnly ?
                "You can change runes on the road." : "Pick a rune, then pick a socket.";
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
        foreach (var entry in hits) if (entry.Value.edge) entry.Value.edge.enabled = entry.Key == id;
        var domain = IsStone(id) ? StoneAt(id).Domain : IsSocket(id) ? (trial[id] ?? actual[id])?.Domain :
            id >= FirstRow && id < FirstRow + Domains.Length ? Domains[id - FirstRow] : null;
        UpdateDomains(domain ?? rune?.Domain ?? bonusDomain ?? (actual[Hilt] ?? actual[Tip])?.Domain);
        UpdateTip(id);
    }

    static string PointsText(DomainRune rune) => $"{rune.Points} {rune.Domain} {(rune.Points == 1 ? "point" : "points")}";

    void UpdateStone(Tile tile, DomainRune rune)
    {
        int count = RuneBook.Available(rune);
        SetJewel(tile, count > 0 ? rune : null, false);
        if (count > tile.countNow && tile.countNow >= 0)
        {
            tile.countFrom = tile.countNow;
            tile.arrival = Time.unscaledTime;
        }
        else if (count != tile.countNow) tile.arrival = -99;
        tile.countNow = count;
        tile.countBadge.SetActive(count > 0);
        tile.count.text = count.ToString();
        tile.imprint.enabled = count == 0;
        tile.jewel.anchoredPosition = Vector2.up * (held == rune ? 4 : 0);
        tile.ring.color = WithAlpha(Color.white, count > 0 ? 1 : .45f);
        tile.points.color = count > 0 ? DomainInk(rune.Domain) : Muted;
        tile.light.color = Color.clear;
    }

    void SetJewel(Tile tile, DomainRune rune, bool socket)
    {
        bool show = rune != null;
        tile.domain = rune?.Domain;
        tile.ring.color = WithAlpha(Color.white, show || socket ? 1 : .45f);
        tile.stone.enabled = tile.mark.enabled = show;
        tile.sheen.enabled = show && rune.Grade == RuneGrade.Grand;
        if (socket) tile.ring.sprite = show ? style.Dressing.RuneRing(rune.Grade, sprites.socket) : sprites.socket;
        if (!show) return;
        int index = Array.IndexOf(Domains, rune.Domain);
        tile.stone.sprite = sprites.Stone(index);
        tile.stone.color = JewelInk(rune.Domain);
        tile.mark.sprite = GMUIStyle.DomainIcon(rune.Domain);
        tile.mark.color = new Color(.08f, .07f, .10f, .8f);
    }

    void Animate()
    {
        float now = Time.unscaledTime;
        float pulse = .5f + .5f * Mathf.Sin(now * 3.4f);
        foreach (var tile in pouch)
        {
            float t = Mathf.Clamp01((now - tile.arrival) / .3f);
            tile.flash.enabled = t < 1;
            tile.flash.color = WithAlpha(Gold, 1 - t);
            if (tile.countNow > 0) tile.count.text = Mathf.RoundToInt(Mathf.Lerp(tile.countFrom, tile.countNow, t)).ToString();
            if (tile.sheen.enabled) tile.sheen.color = WithAlpha(Gold, .32f);
        }
        foreach (var tile in sockets)
        {
            Color glow = tile.domain.HasValue ? DomainInk(tile.domain.Value) : GMUIStyle.Gold;
            tile.light.color = WithAlpha(glow, held != null ? .28f + pulse * .26f :
                tile.domain.HasValue ? .37f : 0);
            if (tile.sheen.enabled) tile.sheen.color = WithAlpha(glow, .24f);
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

    internal IEnumerable<(int id, RectTransform rect)> PauseItems => hits.Select(entry => (entry.Key, entry.Value.rect));
    internal void FocusInPause(int id) => SetFocus(id);
    internal ScrollRect PauseDetail => detailScroll;
    internal bool PausePreview => pointPreview;
    internal bool RuneHeld => held != null;
    internal void DropHeldRune() => CancelHold();

#if GM_SANDBOX
    internal void TestPoint(DomainRune rune) => SetFocus(FirstStone + Array.IndexOf(RuneBook.Catalog.ToArray(), rune));
    internal void TestClearPoint() => Point(-1);
    internal void TestHold(DomainRune rune) => PickUp(FirstStone + Array.IndexOf(RuneBook.Catalog.ToArray(), rune), true);
    internal void TestRelease() { CancelHold(); Point(-1); }
    internal void TestSeat(bool tip) => Activate(tip ? Tip : Hilt, true);
    internal void TestPointSocket(bool tip) => SetFocus(tip ? Tip : Hilt);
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
