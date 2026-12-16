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

    // Runes panel polish (2026-12-09)
    const int Hilt = 0, Tip = 1, FirstStone = 2;
    static readonly int PouchTarget = FirstStone + RuneBook.All.Count, Back = PouchTarget + 1;

    sealed class Tile
    {
        internal RectTransform rect, setting, jewel;
        internal Image ring, recess, sigil, stone, mark, light, flash;
        internal Image upper, lower, plateFrame;
        internal CanvasGroup group;
        internal TMP_Text name, replacement;
        internal bool present;
        internal float arrival = -99;
    }

    sealed class Hit
    {
        internal RectTransform rect;
        internal Action action;
    }

    GMUIRoot root;
    Canvas canvas;
    RuneTabArt sprites;
    GMMenuStyle style;
    RectTransform panel, hitShield, detailPlate;
    TMP_Text notice, lookLabel;
    ScrollRect detailScroll;
    AudioSource audio;
    internal bool ShowsStaff => sword != null && sword.ShowsStaff;
    SwordView sword;
    HeroPreview roadSwordSource;
    RawImage swordHalo;
    Tile[] sockets = new Tile[2], pouch = new Tile[RuneBook.All.Count];
    readonly Dictionary<int, Hit> hits = new();
    readonly DomainRune[] actual = new DomainRune[2], trial = new DomainRune[2], shown = new DomainRune[2];
    Action close;
    bool roadEdits;
    bool lookOnly, standalone, layoutLookOnly, prevEscape, pointPreview, closing;
    int hover = -1, focus = -1, holdA = -1, pressedStone = -1, recentSlot = -1;
    float heldAt, clickedAt, nextMove;
    bool quickFired, stickRepeating;
    DomainRune held;
    RuneBladeGlow.Change effect;
    float effectAt = -99, effectTime, seatAt;
    int effectSlot = -1;
    DomainRune feedbackRune;
    string swordLabel;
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
        page.style = new GMMenuStyle(root, buildWindow: embedded);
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
        lookOnly = !RuneBook.CanEdit || (!standalone && !roadEdits);
        if (standalone)
        {
            prevEscape = root.handleEscape;
            root.handleEscape = false;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }
        RuneBook.Changed += Refresh;
        Reflow();
        sword.Visible(true);
        // 2026-12-11 owner cleanup: use the same preview source for both map windows.
        if (GM.I && (GameState.Flow == FlowState.MarchRoute || GM.I.MarchPaused) && GM.I.campaign?.look is HeroLook look)
        {
            roadSwordSource = HeroPreview.CreateStats(look);
            roadSwordSource.cam.enabled = false;
        }
        Refresh();
    }

    void OnDisable()
    {
        RuneBook.Changed -= Refresh;
        ResetCarry();
        hover = focus = holdA = pressedStone = recentSlot = -1;
        quickFired = stickRepeating = false;
        pointPreview = closing = false;
        effectAt = -99;
        effectSlot = -1;
        seatAt = -99;
        effectTime = 0;
        effect = RuneBladeGlow.Change.Preview;
        feedbackRune = null;
        previousDetail = null;
        sword?.Set(RuneBook.Socketed(Hilt), RuneBook.Socketed(Tip), RuneBladeGlow.Change.Preview, 0);
        sword?.Visible(false);
        if (roadSwordSource)
        {
            Destroy(roadSwordSource.gameObject);
            roadSwordSource = null;
        }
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
        lookOnly = !RuneBook.CanEdit || (!standalone && !roadEdits);
        if (Reflow()) Refresh();
        bool readInput = Time.frameCount != openedOn;
#if GM_DEBUG || DEVELOPMENT_BUILD
        readInput &= !MockInput;
#endif
        if (readInput)
        {
            if (standalone || roadEdits) ReadInput();
            if (!isActiveAndEnabled) return;
            ReadPointer();
        }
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
            // VFX redesign (2026-12-09)
            if (Time.unscaledTime >= seatAt) sword.ShowStaff(hero, shown[Hilt], shown[Tip], effect, effectTime);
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
            // The enclosing road pause screen handles East and Escape itself.
            if (!roadEdits)
            {
                if (held != null) CancelHold();
                else RequestClose();
            }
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
        }
        if (pad == null) return;
        if (pad.buttonSouth.wasPressedThisFrame)
        {
            if (held != null && !carryByFocus)
            {
                carryByFocus = true;
                SetFocus(IsSocket(hover) ? hover : PreferredSocket());
            }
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
        recentSlot = -1;
        if (held != null)
        {
            carryByFocus = true;
            if (direction.y < -.5f) SetFocus(PouchTarget);
            else if (IsSocket(focus) && Mathf.Abs(direction.x) > .5f)
                SetFocus((direction.x < 0) != layoutStaff ? Hilt : Tip);
            else if (!IsSocket(focus)) SetFocus(PreferredSocket());
            else SetFocus(focus);
            return;
        }
        if (!hits.TryGetValue(focus, out var current) || !current.rect.gameObject.activeInHierarchy)
        {
            int first = PauseItems.Where(entry => IsStone(entry.id)).Select(entry => entry.id).DefaultIfEmpty(Hilt).First();
            SetFocus(first);
            return;
        }
        if (IsSocket(focus) && Mathf.Abs(direction.x) > .5f)
        {
            SetFocus((direction.x < 0) != layoutStaff ? Hilt : Tip);
            return;
        }
        var from = Center(current.rect);
        float nearest = float.MaxValue;
        int best = focus;
        foreach (var entry in hits)
        {
            if (entry.Key == PouchTarget || !entry.Value.rect.gameObject.activeInHierarchy) continue;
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

    int Selected => hover >= 0 ? hover : focus;

    void SetFocus(int id)
    {
        int previous = Selected;
        hover = -1;
        focus = id;
        recentSlot = -1;
        Refresh();
        Tick(previous, id);
    }

    void Point(int id)
    {
        int previous = Selected;
        hover = id;
        if (id >= 0 && (standalone || roadEdits)) focus = -1;
        if (held != null && id >= 0) carryByFocus = false;
        if (id >= 0) recentSlot = -1;
        Refresh();
        Tick(previous, id);
    }

    void Tick(int previous, int id)
    {
        if (lookOnly || id == previous) return;
        if (held == null ? IsStone(id) || IsSocket(id) && actual[id] != null : IsSocket(id))
            GMAudio.Play("hover", boostDb: -7f);
    }

    void Click(int id, PointerEventData pointer)
    {
        if (pointer.button == PointerEventData.InputButton.Right)
        {
            CancelHold();
            return;
        }
        if (pointer.button != PointerEventData.InputButton.Left || lookOnly) return;
        if (IsStone(id) && (held == null || heldFrom == id))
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
        if (held != null)
        {
            if (IsSocket(id)) PlaceRune(held, id);
            else if (id == PouchTarget || IsStone(id)) ReturnToPouch();
        }
        else if (IsStone(id) || IsSocket(id)) PickUp(id, byFocus);
    }

    // The map and pause screens also read G/Esc. Hand control back after their Update.
    void RequestClose()
    {
        if (outsideClickFrame == Time.frameCount) return;
        if (held != null) CancelHold();
        else closing = true;
    }

    void QuickSocket(int id)
    {
        if (lookOnly || !IsStone(id) || RuneBook.Available(StoneAt(id)) <= 0 || held != null && heldFrom != id) return;
        int slot = FirstEmpty();
        if (slot >= 0) PlaceRune(StoneAt(id), slot);
        else if (held == null) PickUp(id, true);
    }

    void Play(AudioClip clip, float gain)
    {
        if (clip) audio.PlayOneShot(clip, gain);
    }

    static bool IsStone(int id) => id >= FirstStone && id < PouchTarget;
    static bool IsSocket(int id) => id is Hilt or Tip;
    static DomainRune StoneAt(int id) => RuneBook.All[id - FirstStone];
    int FirstEmpty() => actual[Hilt] == null ? Hilt : actual[Tip] == null ? Tip : -1;
    int PreferredSocket()
    {
        int empty = FirstEmpty();
        return empty >= 0 ? empty : Hilt;
    }
    static int PouchIndex(DomainRune rune)
    {
        for (int i = 0; i < RuneBook.All.Count; i++) if (RuneBook.All[i] == rune) return i;
        return -1;
    }

    void Refresh()
    {
        if (!isActiveAndEnabled || !panel) return;
        actual[Hilt] = RuneBook.Socketed(Hilt);
        actual[Tip] = RuneBook.Socketed(Tip);
        if (held != null && (lookOnly || (IsSocket(heldFrom) ? actual[heldFrom] != held : RuneBook.Available(held) == 0)))
            ClearHand();
        if (IsStone(hover) && RuneBook.Available(StoneAt(hover)) == 0) hover = -1;
        if (IsStone(focus) && RuneBook.Available(StoneAt(focus)) == 0) focus = -1;
        int id = Selected;
        int previewSlot = -1;
        DomainRune preview = null;
        if (!lookOnly && held != null && IsSocket(id))
        {
            preview = held;
            previewSlot = id;
        }
        else if (!lookOnly && held == null && IsStone(id))
        {
            preview = StoneAt(id);
            previewSlot = PreferredSocket();
        }
        for (int i = 0; i < sockets.Length; i++)
            trial[i] = held != null && i == heldFrom ? null : actual[i];
        if (previewSlot >= 0) trial[previewSlot] = preview;
        bool previewReady = !lookOnly && effect == RuneBladeGlow.Change.Preview;
        pointPreview = previewReady && previewSlot >= 0;
        for (int i = 0; i < sockets.Length; i++)
            shown[i] = previewReady ? trial[i] : actual[i];
        RefreshTiles(id);
        var pointedRune = held == null && IsStone(id) ? StoneAt(id) : null;
        int outgoingSlot = held != null && IsSocket(id) && id != heldFrom && actual[id] != null ? id : -1;
        UpdateRuneDetail(pointedRune, outgoingSlot);
    }

    internal IEnumerable<(int id, RectTransform rect)> PauseItems => hits
        .Where(entry => entry.Key != PouchTarget && entry.Value.rect.gameObject.activeInHierarchy).Select(entry => (entry.Key, entry.Value.rect));
    internal void FocusInPause(int id)
    {
        // The enclosing pause screen supplies focus in battle. The editable road tab reads its own input.
        if (!roadEdits || id < 0) SetFocus(id);
    }
    internal ScrollRect PauseDetail => detailScroll;
    internal bool PausePreview => pointPreview;
    internal bool RuneHeld => held != null;
    internal void DropHeldRune() => CancelHold();

#if GM_DEBUG || DEVELOPMENT_BUILD
    internal bool MockInput { private get; set; }
    internal void MockPointRune(string id) => SetFocus(FirstStone + PouchIndex(RuneBook.Find(id)));
    internal void MockHoldFirstSocket() => Activate(Hilt, true);
    internal void MockTargetSecondSocket() => SetFocus(Tip);
    internal void MockTargetPouch() => SetFocus(PouchTarget);
    internal void MockConfirmTarget() => Activate(focus, true);
#endif

#if GM_SANDBOX
    internal void TestPoint(DomainRune rune) => SetFocus(FirstStone + Array.IndexOf(RuneBook.All.ToArray(), rune));
    internal void TestClearPoint() => SetFocus(-1);
    internal void TestHold(DomainRune rune) => PickUp(FirstStone + Array.IndexOf(RuneBook.All.ToArray(), rune), true);
    internal void TestRelease() { CancelHold(); SetFocus(-1); }
    internal void TestSeat(bool tip) => Activate(tip ? Tip : Hilt, true);
    internal void TestPointSocket(bool tip) => SetFocus(tip ? Tip : Hilt);
    internal bool TestShowingPreview => pointPreview;

    internal void TestLongNames()
    {
        sockets[Hilt].name.text = "Scarlet Dominion";
        sockets[Hilt].replacement.text = FitCaption("Scarlet Dominion");
        sockets[Tip].name.text = "Silent Watch";
    }
#endif
}
