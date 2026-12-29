using System;
using System.Collections;
using System.Collections.Generic;
#if GM_SANDBOX
using System.IO;
#endif
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GMMenuStyle;

/// The march's map screen on the territory map (March_Harrowmark, built by MarchLandBuilder; approved round-5 look).
/// UI redesign (2026-12-09): territories are the route choices; one adjacent card explains the focused field.
/// Geometry is authored top-left in the same 1920 x 1080 space as the rest of the UI.
[DefaultExecutionOrder(-150)]
internal sealed partial class GMMarchMap : MonoBehaviour
{
    const float HalfFade = .2f, ConfirmBeat = .24f, HoverDelay = .12f, CardReveal = .12f;
    static readonly Rect Verdict = new(535, 336, 850, 408);
    static readonly Color EmberGold = new Color32(255, 180, 90, 255),
        EmberFlare = new Color32(255, 232, 173, 255),
        WordInk = new(0.93f, 0.8f, 0.55f, 0.72f),
        // Past territories stay on the map, with green where the player won.
        TakenBack = new Color32(47, 122, 69, 255), PassedBack = new Color32(61, 64, 71, 255);

    sealed class Choice
    {
        internal MarchRun.Node field;
        internal MarchSpoils.Kind kind;
        internal RectTransform node, socket, tag, detail;
        internal Image marker, glow, nameFrame;
        internal TMP_Text nameLabel;
        internal CanvasGroup nodeFade, detailFade;
        internal Vector2 point;
        internal int index;
    }

    GMMenuStyle style;
    GMUIRoot root;
    Canvas canvas;
    RectTransform page, routeUi, locationMark, locationPlate;
    ScrollRect marchBonuses;
    Image curtain;
    Coroutine reveal;
    MarchLand land;
    RuneTabArt art;
    Choice[] choices;
    // Fixed marks and Domain words are re-projected every frame.
    readonly List<(RectTransform mark, Vector3 world, bool won)> pinned = new();
    int[] choiceOrder;
    int focus = -1, detailIndex = -1, pointerIndex = -1, uiHover = -1, openedFrame;
    int focusedButton = -1, hoveredButton = -1, pressedButton = -1;
    float detailAt;
    bool pointerFocused;
    internal RectTransform Page => routeUi ? routeUi : page;
    // UI redesign (2026-12-09): the capture bots can find a reward attached to the live route.
    internal GMRewardScreen RewardScreen => page ? page.GetComponentInChildren<GMRewardScreen>() : null;
    internal bool TakenVisible => RewardScreen && RewardScreen.isActiveAndEnabled;
    // 2026-12-11 owner cleanup: the road build and spoils windows keep their own Back handling.
    internal bool CanPause => choices != null && routeUi && routeUi.gameObject.activeInHierarchy &&
        pressedButton < 0 && !TakenVisible && root.pause && !root.pause.RoadOpen;

    // UI fix 1 (2026-12-09): suspend the route UI under the modal while the 3D map stays live.
    internal RectTransform RewardHost(RectTransform route) => route == routeUi ? page : route;

    internal void SetRewardOverlay(RectTransform route, bool shown)
    {
        if (route != page || !routeUi) return;
        bool reopening = !shown && !routeUi.gameObject.activeSelf;
        routeUi.gameObject.SetActive(!shown);
        if (reopening) RefreshMarchBonuses();
    }

    internal int ChoiceCount => choices == null ? 0 : choiceOrder.Length;
    internal int Focus => focus;

    internal static GMMarchMap Install(GMUIRoot root)
    {
        var map = root.GetComponent<GMMarchMap>() ?? root.gameObject.AddComponent<GMMarchMap>();
        map.root = root;
        map.canvas = root.canvas;
        map.style = new GMMenuStyle(root);
        map.art = RuneTabArt.Load();
#if UNITY_EDITOR
        map.LoadRouteArt();
#endif
        return map;
    }

    void BeginPage()
    {
        Hide();
        page = Node(canvas.transform, "March", 0, 0, 1920, 1080);
        page.anchorMin = page.anchorMax = page.pivot = Vector2.one * .5f;
        page.anchoredPosition = Vector2.zero;
        page.localScale = Vector3.one * Scale(canvas);
        openedFrame = Time.frameCount;
    }

    internal void Hide()
    {
        if (root.pause) root.pause.CloseRoad();
        routeUi = null;
        marchBonuses = null;
        locationMark = locationPlate = null;
        detailTick = null;
        choices = null;
        choiceOrder = null;
        routeButtons = null;
        pinned.Clear();
        focus = detailIndex = pointerIndex = uiHover = -1;
        focusedButton = hoveredButton = pressedButton = -1;
        pointerFocused = false;
        if (land) land.Hover(-1);
        land = null;
        if (!page) return;
        page.gameObject.SetActive(false);
        Destroy(page.gameObject);
        page = null;
    }

    internal IEnumerator FadeOut(int chosen = -1)
    {
        if (reveal != null)
        {
            StopCoroutine(reveal);
            reveal = null;
        }
        if (!curtain)
        {
            var layer = Node(canvas.transform, "March fade", 0, 0, 0, 0);
            Stretch(layer);
            curtain = Layer(layer, style.Art.oak, Color.clear, true);
            // The parchment sprite has feathered edges. Overscan at every resolution.
            curtain.rectTransform.offsetMin = Vector2.one * -120;
            curtain.rectTransform.offsetMax = Vector2.one * 120;
        }
        curtain.transform.parent.SetAsLastSibling();
        if (choices != null && chosen >= 0 && chosen < choices.Length)
        {
            curtain.color = Color.clear;
            FocusChoice(chosen, showDetails: false);
            float start = Time.unscaledTime;
            while (true)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - start) / ConfirmBeat);
                AnimateMarkers(t);
                if (t >= 1f) break;
                yield return null;
            }
        }
        yield return Fade(curtain.color.a, 1f);
    }

    internal void Reveal()
    {
        if (!curtain) return;
        if (reveal != null) StopCoroutine(reveal);
        // 2026-12-11 owner cleanup: the hall transition already owns the reveal.
        if (root.HeroTravelCovered)
        {
            reveal = null;
            curtain.color = Color.clear;
            return;
        }
        curtain.transform.parent.SetAsLastSibling();
        reveal = StartCoroutine(Fade(1, 0));
    }

    IEnumerator Fade(float from, float to)
    {
        float start = Time.unscaledTime;
        Color ink = new Color32(7, 8, 11, 255);
        do
        {
            float t = Mathf.Clamp01((Time.unscaledTime - start) / HalfFade);
            curtain.color = WithAlpha(ink, Mathf.Lerp(from, to, t));
            if (t >= 1f) break;
            yield return null;
        } while (true);
        reveal = null;
    }

    void Update()
    {
        if (!page) return;
        page.localScale = Vector3.one * Scale(canvas);
        if (GM.I.LoadingScene) return;
        FitLens();
        if (root.HeroTravelCovered) return;
        if (routeUi && !routeUi.gameObject.activeSelf) return;
        if (root.pause && root.pause.RoadOpen) return;
        var kb = Keyboard.current;
        if (GameState.Flow == FlowState.MarchResult && openedFrame != Time.frameCount)
        {
            bool noSelection = !EventSystem.current || !EventSystem.current.currentSelectedGameObject;
            bool submit = kb?.enterKey.wasPressedThisFrame == true || Gamepad.current?.buttonSouth.wasPressedThisFrame == true;
            // C5: step 2 (Change Loadout) and the DEEDS page over the march end read their own keys.
            bool covered = GMLoadoutScreen.Busy || GMDeedsScreen.Busy;
            if (!covered && (kb?.rKey.wasPressedThisFrame == true || (noSelection && submit))) GM.I.RestartMarch();
        }
        if (GameState.Flow != FlowState.MarchRoute || choices == null || openedFrame == Time.frameCount || pressedButton >= 0) return;
        var pad = Gamepad.current;
        if (marchBonuses && marchBonuses.verticalScrollbar)
        {
            float travel = marchBonuses.content.rect.height - marchBonuses.viewport.rect.height;
            float scroll = pad?.rightStick.ReadValue().y ?? 0;
            if (travel > 0 && Mathf.Abs(scroll) > .15f)
                marchBonuses.verticalNormalizedPosition = Mathf.Clamp01(marchBonuses.verticalNormalizedPosition +
                    scroll * Time.unscaledDeltaTime * 420 / travel);
        }
        // UI redesign (2026-12-09): spatial navigation uses display order; game rules and bots keep territory slots.
        if (kb != null && (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame)) PickNumber(0);
        else if (kb != null && (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame)) PickNumber(1);
        else if (kb != null && (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame)) PickNumber(2);
        else if (kb?.gKey.wasPressedThisFrame == true || pad?.buttonNorth.wasPressedThisFrame == true) PressRouteButton(0);
        else if (kb?.tabKey.wasPressedThisFrame == true) PressRouteButton(1);
        else if (kb?.upArrowKey.wasPressedThisFrame == true || pad?.dpad.up.wasPressedThisFrame == true)
            FocusRouteButton(focusedButton < 0 && hoveredButton < 0 ? 0 : 1);
        else if (kb?.downArrowKey.wasPressedThisFrame == true || pad?.dpad.down.wasPressedThisFrame == true)
        {
            hoveredButton = -1;
            FocusChoice(focus);
        }
        else if (kb?.leftArrowKey.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true) MoveFocus(-1);
        else if (kb?.rightArrowKey.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true) MoveFocus(1);
        else if (kb?.enterKey.wasPressedThisFrame == true || kb?.numpadEnterKey.wasPressedThisFrame == true ||
            pad?.buttonSouth.wasPressedThisFrame == true)
        {
            int button = hoveredButton >= 0 ? hoveredButton : focusedButton;
            if (button >= 0) PressRouteButton(button);
            else Pick(focus);
        }
    }

    internal void PickNumber(int order)
    {
        if (choiceOrder != null && order >= 0 && order < choiceOrder.Length) Pick(choiceOrder[order]);
    }

    void MoveFocus(int direction)
    {
        int button = hoveredButton >= 0 ? hoveredButton : focusedButton;
        if (button >= 0) FocusRouteButton(Mathf.Clamp(button + direction, 0, 1));
        else FocusChoice(choiceOrder[Mathf.Clamp(Array.IndexOf(choiceOrder, focus) + direction, 0, choiceOrder.Length - 1)]);
    }

    /// Chooses a territory offered for the next battle (the bot uses this too, as a click would).
    internal void Pick(int index)
    {
        if (GameState.Flow != FlowState.MarchRoute || choices == null || index < 0 || index >= choices.Length ||
            choices[index] == null || pressedButton >= 0) return;
        GM.I.ChooseMarchNode(index);
    }

    /// A narrower screen than 16:9 widens the lens so the whole land, camp to Keep, stays in frame.
    void FitLens()
    {
        var cam = GM.I.cam;
        if (!land || !cam || !land.mapCamera) return;
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        float baseFov = land.mapCamera.fieldOfView;
        float wide = 2f * Mathf.Atan(Mathf.Tan(baseFov * .5f * Mathf.Deg2Rad) * (16f / 9f) / aspect) * Mathf.Rad2Deg;
        cam.fieldOfView = Mathf.Max(baseFov, wide);
    }

    int PointAtLand(Mouse mouse)
    {
        var cam = GM.I.cam;
        if (!land || !cam || EventSystem.current && EventSystem.current.IsPointerOverGameObject()) return -1;
        var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        if (Mathf.Abs(ray.direction.y) < 1e-4f) return -1;
        float t = (0.45f - ray.origin.y) / ray.direction.y;
        if (t < 0) return -1;
        int hit = land.Nearest(ray.origin + ray.direction * t);
        for (int i = 0; i < choices.Length; i++)
            if (choices[i]?.index == hit) return i;
        return -1;
    }

    void TrackPointer()
    {
        if (pressedButton >= 0) return;
        var mouse = Mouse.current;
        int landIndex = mouse == null ? -1 : PointAtLand(mouse);
        int index = uiHover >= 0 ? uiHover : landIndex;
        if (index != pointerIndex || (index >= 0 && index != focus && mouse?.delta.ReadValue().sqrMagnitude > 0))
        {
            pointerIndex = index;
            if (index >= 0)
            {
                FocusChoice(index, delay: HoverDelay);
                pointerFocused = true;
            }
            else if (pointerFocused)
            {
                FocusChoice(focus, showDetails: false);
            }
        }
        if (landIndex >= 0 && mouse.leftButton.wasPressedThisFrame) Pick(landIndex);
    }

#if GM_SANDBOX
    internal void ShowMenu(Action march, Action training)
    {
        BeginPage();
        var panel = style.Window(page, "Sandbox menu", Small);
        style.Title(panel, "GRAVEMARCH", 160, 42, 440, 70, WindowTitleSize);
        style.Button(panel, "The March", 130, 156, 500, march, primary: true);
        style.Button(panel, "Knight sandbox", 130, 246, 500, () => { Hide(); training(); });
    }
#endif

    RectTransform Plate(RectTransform parent, string name, float x, float y, float w, float h) =>
        style.Panel(parent, name, x, y, w, h, Iron, style.Art.oak);

    TMP_Text Text(RectTransform parent, string text, float x, float y, float w, float h, float size = BodySize,
        Color? ink = null, bool heading = false, bool center = false, bool wrap = false)
    {
        var label = style.Label(parent, text, x, y, w, h, size, ink, center, heading);
        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Min(size, CaptionSize);
        label.fontSizeMax = size;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        return label;
    }

    internal GMRewardScreen BeginReward()
    {
        BeginPage();
        return page.gameObject.AddComponent<GMRewardScreen>();
    }

    // ------------------------------------------------------------------ the map

    /// Dresses the land for this moment of the run: every territory's dealt field, the choices lit, your land
    /// inside the gold border, your standards on the territories you fought for.
    void DressLand(int nextRow, ISet<int> available = null, int current = -1)
    {
        land = FindAnyObjectByType<MarchLand>();
        if (!land) return;
        var fields = MarchRun.Deal.Select(t => (MarchLand.Field)t.field).ToList();
        // Keep unavailable territories dim even while their neighbours are offered.
        int litRow = available != null && available.Count < MarchLand.Count[nextRow] ? 0 : nextRow;
        land.Apply(fields, MarchRun.Path.Visits, litRow, GM.I.campaign.march.cleared, available, current);
        FitLens();
    }

    void LateUpdate()
    {
        if (!page || !page.gameObject.activeSelf || GM.I.LoadingScene) return;
        if (routeUi && !routeUi.gameObject.activeSelf) return;
        if (GameState.Flow == FlowState.MarchRoute && !root.HeroTravelCovered && choices != null && openedFrame != Time.frameCount)
        {
            TrackPointer();
            if (GameState.Flow == FlowState.MarchRoute) AnimateMarkers();
        }
        Pin();
    }

    void Pin()
    {
        if (land && GM.I.cam)
            foreach (var (mark, world, _) in pinned)
                if (mark) { var p = ToPage(world); mark.anchoredPosition = new Vector2(p.x - 960, 540 - p.y); }
        if (choices != null) PlaceRouteOverlays();
    }

    Vector2 ToPage(Vector3 world)
    {
        var s = GM.I.cam.WorldToScreenPoint(world);
        // one page unit is canvas.scaleFactor * Scale(canvas) screen pixels
        float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
        return new Vector2(960 + (s.x - Screen.width * .5f) / scale, 540 - (s.y - Screen.height * .5f) / scale);
    }

    internal void ShowRoute(bool firstLook = false)
    {
        BeginPage();
        routeUi = Node(page, "March map UI", 0, 0, 1920, 1080);
        int next = MarchRun.Stage + 1;
        int row = MarchRun.RowAt(next);
        var visits = MarchRun.Path.Visits;
        var position = visits.Count == 0 ? default : visits[visits.Count - 1];
        int current = MarchLand.Index(position.row, position.slot);
        int count = MarchRun.Choices(next);
        var offered = Enumerable.Range(0, count).Where(slot => MarchRun.Offered(next, slot)).ToArray();
        var available = new HashSet<int>(offered.Select(slot => MarchLand.Index(row, slot)));
        DressLand(row, available, current);
        Words(routeUi);
        // UI redesign (2026-12-09): attach the choice UI to the land's real territory sockets.
        RouteHeader(next, offered.Length);
        RefreshMarchBonuses();
        PastMarks(routeUi, row, current);
        if (land)
        {
            locationMark = Node(routeUi, "Current position", 0, 0, 54, 54);
            Glow(locationMark, -28, -28, 110, 110, WithAlpha(Positive, .45f));
            Diamond(locationMark, 0, 0, 54, TakenBack, flagIcon, Parchment);
            Centre(locationMark);
            pinned.Add((locationMark, land.spots[current].socket, false));
            locationPlate = MapPlate(routeUi, "Current position plate", 0, 0, 156, 38, Slate, out _, 14f, 3f);
            RouteLabel(locationPlate, "You are here", 8, 0, 140, 38, 19, Parchment, center: true);
        }
        choices = new Choice[count];
        foreach (int i in offered)
        {
            var field = MarchRun.NodeAt(next, i);
            int index = MarchLand.Index(row, i);
            choices[i] = new Choice
            {
                field = field, index = index, kind = MarchSpoils.For(field).kind,
                point = land ? ToPage(land.spots[index].socket) : new Vector2(700 + 240 * i, 570),
            };
        }
        choiceOrder = offered.OrderBy(i => choices[i].point.x).ToArray();
        foreach (int slot in choiceOrder) BuildChoice(choices[slot], slot, next + 1);
        detailTick = Node(routeUi, "Detail connector", 0, 0, 40, 8).gameObject.AddComponent<Image>();
        detailTick.color = Gold;
        detailTick.raycastTarget = false;
        detailTick.enabled = false;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        FocusChoice(choiceOrder[0], sound: false);
        AnimateMarkers();
        Pin();
    }

    void RefreshMarchBonuses()
    {
        if (marchBonuses)
        {
            marchBonuses.gameObject.SetActive(false);
            Destroy(marchBonuses.gameObject);
            marchBonuses = null;
        }

        var campaign = GM.I.campaign;
        var bonuses = new List<(string name, string effect)>();
        foreach (var bonus in BuildData.Dominions)
            if (campaign.build.Dominion(bonus.domain, bonus.rank))
                bonuses.Add((bonus.name, GMMapWords.BonusLine(bonus)));
        if (!string.IsNullOrEmpty(campaign.carried))
            bonuses.Add(($"Lord’s Sigil · {Battle.SigilName(campaign.carried)}", Battle.SigilLine(campaign.carried)));
        foreach (var visit in campaign.march.road.Take(campaign.march.cleared))
        {
            var territory = MarchRun.TerritoryAt(campaign.march, visit);
            if (!string.IsNullOrEmpty(territory.wonRuneId) && RuneBook.Find(territory.wonRuneId) is DomainRune rune)
                bonuses.Add((rune.Name, rune.Line));
            // 15 Dec: the owner wants no skills in THIS MARCH; won skills live on the Your Build Skills tab.
        }
        foreach (var domain in Domains)
            if (campaign.marchPoints.TryGetValue(domain, out int points) && points > 0)
                bonuses.Add(($"{domain} points", Stats.Describe(domain, points)));
        if (bonuses.Count == 0) return;

        const float width = 420, maxListHeight = 296, listTop = 67, listWidth = 362, bottomInset = 20;
        // The left margin below the map buttons stays clear of the camp-to-Keep route.
        var panel = Plate(routeUi, "This march bonuses", MarchHeader.x, MarchHeader.yMax + 18, width, maxListHeight + listTop + bottomInset);
        RouteLabel(panel, "THIS MARCH", 16, 10, width - 32, 50, 27, Gold, heading: true).margin = new Vector4(6, 0, 6, 0);   // 16 Dec: room for the blackletter glyphs on every side, same place on screen
        MapImage(panel, SpriteFor(RouteArt.Rule), 22, 54, width - 44, 8, Bronze, preserveAspect: false);

        marchBonuses = Scroll(panel, 19, listTop, listWidth, maxListHeight);
        var content = marchBonuses.content;
        float y = 0;
        foreach (var (name, effect) in bonuses)
        {
            AddCopy(name, 19, Gold);   // 16 Dec: owner found 23/20 too big
            AddCopy(effect, 17, Parchment);
            y += 14;
        }

        float contentHeight = y - 10;
        float listHeight = Mathf.Min(contentHeight, maxListHeight);
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
        marchBonuses.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, listHeight);
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, listTop + listHeight + bottomInset);
        if (contentHeight > listHeight)
        {
            var rail = Node(panel, "Bonus scroll bar", 390, listTop, 12, listHeight);
            Fill(rail, style.Art.plateBack, Iron, true).raycastTarget = true;
            var handle = Node(rail, "Scroll thumb", 0, 0, 12, 0);
            var thumb = Fill(handle, SpriteFor(RouteArt.VerticalTick), Gold);
            thumb.raycastTarget = true;
            var bar = rail.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle;
            bar.targetGraphic = thumb;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            marchBonuses.verticalScrollbar = bar;
            marchBonuses.verticalNormalizedPosition = 1;
        }

        void AddCopy(string copy, float fontSize, Color ink)
        {
            const float inset = 4, textWidth = listWidth - 2 * inset;
            var label = RouteLabel(content, copy, inset, y, textWidth, 0, fontSize, ink, wrap: true);
            label.alignment = TextAlignmentOptions.TopLeft;
            label.enableAutoSizing = false;
            float height = Mathf.Ceil(label.GetPreferredValues(copy, textWidth - 2, Mathf.Infinity).y) + 4;
            label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            y += height;
        }
    }

    /// Won territories keep their flags. Draw passed marks only after moving beyond the row.
    void PastMarks(RectTransform parent, int nextRow, int current = -1)
    {
        if (!land || MarchRun.Path is not { Count: > 0 } path) return;
        var visits = path.Visits;
        int cleared = GM.I.campaign.march.cleared;
        var wonSpots = new HashSet<int>(visits.Take(cleared).Select(visit => MarchLand.Index(visit.row, visit.slot)));
        var last = visits[visits.Count - 1];
        int lastSpot = MarchLand.Index(last.row, last.slot);
        for (int row = 1; row <= last.row; row++)
        {
            for (int slot = 0; slot < MarchLand.Count[row]; slot++)
            {
                int index = MarchLand.Index(row, slot);
                bool won = wonSpots.Contains(index);
                if (index == current || (!won && (row == nextRow || MarchRun.Deal[index].closed))) continue;
                bool taken = won || index == lastSpot;
                float size = taken ? 44 : 34;
                var mark = Node(parent, (taken ? "Taken_" : "Passed_") + row + "_" + (slot + 1), 0, 0, size, size);
                var frame = Diamond(mark, 0, 0, size, won ? TakenBack : PassedBack, won ? flagIcon : null, Parchment);
                frame.color = taken ? Color.white : WithAlpha(Color.white, .7f);
                Centre(mark);
                pinned.Add((mark, land.spots[index].socket, won));
            }
        }
    }

    void Words(RectTransform parent)
    {
        if (!land || land.words == null) return;
        float ang = Mathf.Atan2(950f - 200f, 1605f - 250f) * Mathf.Rad2Deg;   // along the land, camp to Keep (as the approved still)
        for (int i = 0; i < land.words.Length; i++)
        {
            var p = ToPage(land.wordPos[i]);
            var lt = Label(parent, land.words[i], p.x - 110, p.y - 26, 220, 52, 40, WordInk, true, TextAlignmentOptions.Center);
            lt.characterSpacing = 24; lt.enableAutoSizing = false; lt.overflowMode = TextOverflowModes.Overflow;
            Centre(lt.rectTransform);
            lt.rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
            pinned.Add((lt.rectTransform, land.wordPos[i], false));
        }
    }

    /// Anchors a mark at the page centre with a centre pivot, so Pin can place it by its middle.
    static void Centre(RectTransform r) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); }

    static Image Fill(RectTransform parent, Sprite sp, Color col, bool sliced = false, float mult = 8f, float inset = 0f)
    {
        var r = Node(parent, sp ? sp.name : "Image", 0, 0, 0, 0); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.one * inset; r.offsetMax = -Vector2.one * inset;
        var im = r.gameObject.AddComponent<Image>(); im.sprite = sp; im.color = col; im.raycastTarget = false;
        if (sliced) { im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = mult; }
        if (!sp) im.enabled = false;
        return im;
    }

    TMP_Text Label(RectTransform parent, string s, float x, float y, float w, float h, float size, Color col, bool heading = false,
        TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
    {
        var t = Node(parent, s, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        var font = land ? heading ? land.displayFont : land.bodyFont : null;
        if (font) t.font = font;
        t.text = s; t.fontSize = size; t.color = col; t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Ellipsis; t.raycastTarget = false;
        t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * .7f;
        return t;
    }

    static string FieldName(MarchLand.Field field) => field switch
    {
        MarchLand.Field.Harrow => "Cold Harrow",
        MarchLand.Field.Terrace => "Keep Terrace",
        MarchLand.Field.Gallows => "Gallows Heath",
        MarchLand.Field.Scorch => "Scorchmoor",
        MarchLand.Field.Cinder => "The Cinder Seat",
        MarchLand.Field.Keep => "The Pale Keep",
        MarchLand.Field.Fen => "Blackfen",
        MarchLand.Field.Rime => "Rimewatch",
        MarchLand.Field.Vesper => "Vesper Abbey",
        MarchLand.Field.Ford => "Redwater Ford",
        MarchLand.Field.Gate => "Redwater Gate",
        MarchLand.Field.Ring => "The Chained Ring",
        _ => field.ToString()
    };

    void Target(RectTransform target, int i)
    {
        Hit(target);
        var button = target.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => Pick(i));
        var hover = target.gameObject.AddComponent<GMMenuHover>();
        hover.Enter = () => uiHover = i;
        hover.Exit = () => { if (uiHover == i) uiHover = -1; };
    }

    /// Points at a territory slot without waiting for the mouse hover timer (also used by capture bots).
    internal void Hover(int i) => FocusChoice(i);

    void FocusChoice(int i, bool showDetails = true, float delay = 0, bool sound = true)
    {
        if (choices == null || i < 0 || i >= choices.Length || choices[i] == null || !page) return;
        pointerFocused = false;
        focusedButton = -1;
        focus = i;
        SetDetail(showDetails ? i : -1, delay, sound);
        if (land) land.Hover(showDetails || GameState.Flow == FlowState.MarchTravel ? choices[i].index : -1);
    }

    void SetDetail(int index, float delay, bool sound)
    {
        if (detailIndex == index)
        {
            if (index >= 0 && delay == 0) detailAt = Mathf.Min(detailAt, Time.unscaledTime);
            return;
        }
        if (detailIndex >= 0) choices[detailIndex].detail.gameObject.SetActive(false);
        if (detailTick) detailTick.enabled = false;
        detailIndex = index;
        detailAt = Time.unscaledTime + delay;
        if (index >= 0 && sound) GMAudioHover.Hover();
    }

    void AnimateMarkers(float confirmation = -1)
    {
        bool confirming = confirmation >= 0;
        float pulse = .5f - .5f * Mathf.Cos(Time.unscaledTime * Mathf.PI);
        float flare = confirming ? Mathf.Sin(Mathf.PI * Mathf.Sqrt(confirmation)) : 0;
        for (int i = 0; i < choices.Length; i++)
        {
            var c = choices[i];
            if (c == null) continue;
            bool lit = i == (confirming ? focus : detailIndex);
            bool threat = c.kind != MarchSpoils.Kind.Ordinary;
            c.nodeFade.alpha = confirming && !lit ? 1f - confirmation : 1f;
            c.socket.localScale = Vector3.one * ((lit ? 76f : 68f) / 68f) * (1f + .1f * flare * (lit ? 1 : 0));
            float glow = lit ? .5f + .1f * pulse + .35f * flare : (.24f + .1f * pulse) * (detailIndex >= 0 ? .5f : 1f);
            c.glow.color = WithAlpha(lit ? Gold : EmberGold, glow);
            c.marker.color = threat ? Color.Lerp(Color.white, new Color32(255, 172, 142, 255), flare * (lit ? 1 : 0))
                : lit ? Color.Lerp(Gold, EmberFlare, flare) : Color.white;
            c.nameFrame.color = lit ? Gold : Color.white;
            c.nameLabel.color = lit ? Gold : Parchment;
        }
        DrawRouteButtons();
    }

#if GM_SANDBOX
    internal IEnumerator CaptureTestRoad(int step)
    {
        if (step != 0 && step != 3 && step != 6) yield break;
        yield return new WaitForEndOfFrame();
        Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes(Path.Combine(GMMapUi.Argument("-marchtest"), "road-step" + (step + 1) + ".png"), frame.EncodeToPNG()); }
        finally { if (frame) Destroy(frame); }
    }
#endif

    internal void OpenRunes() => OpenBuild(3);

    internal void OpenBuild(int tab)
    {
        if (GameState.Flow != FlowState.MarchRoute || !page || !page.gameObject.activeSelf || !root.pause) return;
        int lastChoice = focus;
        page.gameObject.SetActive(false);
        root.pause.OpenRoad(tab, () =>
        {
            if (!page || GameState.Flow != FlowState.MarchRoute) return;
            ShowRoute();
            FocusChoice(lastChoice, sound: false);
            AnimateMarkers();
            Pin();
        });
    }

    internal void ShowResult(RunResult result)
    {
        BeginPage();
        DressLand(0);
        Words(page);
        PastMarks(page, 0);
        var field = MarchRun.Current;
        // A7: the march's Deeds under the verdict (only here, on the march's last result). The verdict moves up to make room.
        var deeds = GMDeedsNews.ThisMarch(GMDeedsNews.HeroNow);
        float deedsHeight = deeds.Any ? GMDeedsReport.Height(deeds) + 72 : 0;
        float verdictTop = deeds.Any ? Mathf.Max(36, (1080 - Verdict.height - 24 - deedsHeight) / 2) : Verdict.y;
        var panel = Plate(page, "March result", Verdict.x, verdictTop, Verdict.width, Verdict.height);
        if (deeds.Any)
        {
            float deedsTop = verdictTop + Verdict.height + 24;
            var deedsPlate = Plate(page, "Deeds this march plate", (1920 - GMDeedsReport.Width - 80) / 2, deedsTop,
                GMDeedsReport.Width + 80, deedsHeight);
            GMDeedsReport.Build(deedsPlate, 40, 36, deeds, style);
        }
        style.PanelCap(panel);
        string title = result.won ? "THE PALE KEEP HAS FALLEN" : "YOU FELL AT " + field.Name.ToUpperInvariant();
        Text(panel, title, 44, 44, 762, 62, WindowTitleSize, result.won ? Gold : Parchment, heading: true, center: true);
        // UI redesign (2026-12-09): use battle wording in the march summary.
        string progress = GMMapWords.BattleProgress(MarchRun.Stage + 1);
        if (result.won) progress += "  ·  March time " + GMUIStyle.Clock(MarchRun.BattleSeconds);
        else
        {
            if (MarchRun.LastWave > 0) progress += field.Keep ? $"  ·  Court wave {MarchRun.LastWave}" :
                $"  ·  Wave {MarchRun.LastWave} of {MarchRun.Waves(field, MarchRun.Stage + 1)}";
            if (field.Lord != null || field.Keep) progress += "  ·  " + (field.Lord ?? "The Pale Regent");
        }
        Text(panel, progress, 44, 123, 762, 55, center: true, wrap: true);
        style.Rule(panel, 90, 193, 670);
        Text(panel, $"Level {result.level}   ·   " + string.Join("   ·   ", Domains.Select(d =>
            Ink($"{d} {GMMapWords.Points(d)}", GMMapWords.MarchInk(d)))), 44, 213, 762, 45, center: true);
        if (result.won && result.fieldLines.Contains("The Storm has opened."))
            Text(panel, "The Storm has opened.", 44, 252, 762, 36, BodySize, Gold, center: true);
        // C5: March again · Change Loadout · Main menu, three owned plates of 228 in the 762 text width (44..806).
        const float ButtonW = 228, ButtonGap = 39;
        var again = style.Button(panel, "March again", 44, 294, ButtonW, GM.I.RestartMarch, primary: true);
        var change = style.Button(panel, "Change Loadout", 44 + ButtonW + ButtonGap, 294, ButtonW, OpenChangeLoadout);
        var menu = style.Button(panel, "Main menu", 44 + 2 * (ButtonW + ButtonGap), 294, ButtonW, GameRequests.QuitToTitle.Invoke);
        foreach (var button in new[] { again, change, menu }) FitEndCaption(button);
        again.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = change };
        change.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = again, selectOnRight = menu };
        menu.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = change };
        // "New" (the DEEDS button's pip) when this march opened a Loadout or its armour, or opened the Storm.
        bool stormOpened = result.won && result.fieldLines.Contains("The Storm has opened.");
        if (deeds.opened.Count > 0 || deeds.looks.Count > 0 || stormOpened)
            GMDeedsScreen.Pip(Node((RectTransform)change.transform, "New Loadout", ButtonW - 30, -6, 20, 20), 0, 0, 16);
        changeLoadout = change;
        again.Select(); // InputSystemUIInputModule submits the selected button with Enter or gamepad A.
    }
    // ------------------------------------------------------------------ C5: Change Loadout on the march end

    GMMenuButton changeLoadout;

    /// The march-end captions on one row at their own size (24 or more): the plate keeps 12 px each side.
    static void FitEndCaption(GMMenuButton button)
    {
        var label = button ? button.Caption : null;
        if (!label) return;
        var plate = ((RectTransform)button.transform).rect;
        float w = plate.width - 24;
        GMBuildSheet.TL(label.rectTransform, 12, 0, w, plate.height);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = false;
        if (label.GetPreferredValues(label.text, 9999, 9999).x > w + .5f)
            Debug.LogWarning($"[MarchEnd] \"{label.text}\" is wider than its {w:0} px plate at {label.fontSize:0} px.");
    }

    /// Change Loadout: step 2 for this march's hero in new-march mode over the march map (no hall), on the last march's
    /// Loadout and difficulty, his runes on the portraits (kept by the new march). MARCH restarts the march with the
    /// picked Loadout, difficulty and look (GM.RestartMarch); Back returns here.
    internal void OpenChangeLoadout()
    {
        if (GameState.Flow != FlowState.MarchResult || GM.I.LoadingScene || GMLoadoutScreen.IsOpen || GMDeedsScreen.IsOpen) return;
        var slot = GM.I.campaign;
        if (slot == null) return;
        int heroIndex = slot.HeroId == HeroKit.Sorcerer.id ? 1 : 0;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null); // Enter in step 2 must not press March again
        var screen = GMLoadoutScreen.Open(heroIndex, slot.KnightLookIndex, slot,
            (id, tier, look) =>
            {
                Debug.Log($"[MarchEnd] change loadout: march again with {id}, tier {tier}, look {look}");
                GMLoadoutScreen.Current?.Dismiss();
                GM.I.RestartMarch(id, tier, look);
            },
            null, null,
            () =>
            {
                if (!this || GameState.Flow != FlowState.MarchResult) return;
                if (changeLoadout) changeLoadout.Select();
                Debug.Log("[MarchEnd] change loadout: back to the march end");
            },
            slot.Tier, newMarch: true, openOn: slot.SetupId);
        Debug.Log($"[MarchEnd] change loadout for {slot.HeroId} ({(screen ? screen.CurrentMode.ToString() : "not opened")}), " +
            $"last loadout {slot.SetupId}, tier {slot.Tier}");
        if (!screen && changeLoadout) changeLoadout.Select();
    }
}
