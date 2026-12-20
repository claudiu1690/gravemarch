using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static GMMenuStyle;
using Art = GMDeedsArt.Art;

/// Character select C3 (2026-12-19): step 1, HERO ("The Two Steps", docs/briefs/charsel_design3_v2_2026-12-19.md flow
/// and section 5; mockups charsel_redesign/v2_1_step1_first_launch.png and v2_6_step1_march_running.png, generators
/// _build/v2_a.py step1 / hero_half and v2_b.py hero_half / v2_6). An overlay canvas (310: over the Muster Hall's 300,
/// under step 2's 320, the DEEDS page's 350 and the travel cover's 400) in the 1920 x 1080 frame (FitMenu): BACK, DEEDS,
/// the HERO / LOADOUT trail (LOADOUT dim: no hero picked yet) and two big hero cards in the owned window frame. Each
/// card's portrait is the hall itself: an extra camera framed on that hero's GMMusterHallStage.spot renders the real
/// arch, room and light into a texture. The focused hero takes the hall's chosen light (GMMusterHall.Choose). Under the
/// portrait: his name, his own two-row line (HeroDef.line), "On the march" with the battle row when his march runs, and
/// "Loadouts open N of 7"; "New" sits on the portrait while one of his Loadouts is new. Left / right (or 1 / 2) move
/// between the heroes, up reaches the top row, Enter or a click opens step 2 for the focused hero, Esc / BACK goes to
/// the title. No key caps anywhere.
internal sealed class GMHeroStep : MonoBehaviour
{
    internal static GMHeroStep Current { get; private set; }
    internal static bool IsOpen => Current && Current.shown;

    /// The frame step 1 hid or shut on: a screen under it ignores that frame's Esc so one press does not act twice.
    internal static int ClosedFrame { get; private set; } = -1;
    internal static bool Busy => IsOpen || ClosedFrame == Time.frameCount;

    /// Set by the captures: the mouse never takes focus there.
    internal static bool IgnoreMouse;

    // The mockups' colours (charsel_redesign/_build/lib.py).
    static readonly Color ParchmentInk = Hex("#F1E3C2"), GoldInk = Hex("#F2C25A"), BronzeInk = Hex("#B98C58"),
        WindowFill = Hex("#262b2e"), PlateFill = Hex("#181d24"), MarchFill = Hex("#3a2a12"),
        PortraitBack = Hex("#0d0f12");
    static readonly HeroDef[] Heroes = { HeroKit.Knight, HeroKit.Sorcerer };

    // The mockups' layout (v2_a.py / v2_b.py hero_half), in the 1920 x 1080 frame.
    const float TopY = 24, TopH = 56, CardY = 112, CardW = 600, CardH = 928, PortraitW = 480, PortraitY = 32;
    /// v2_1: 640 tall when no march runs; v2_6: 560 on both cards when one does (room for "On the march").
    const float TallPortrait = 640, ShortPortrait = 560;
    static readonly float[] CardCentre = { 480, 1440 };

    sealed class Cell
    {
        public RectTransform rect;
        public GMMenuButton button;
        public int hero = -1;
        public Action submit;
        public string key;
    }

    sealed class HeroCard
    {
        public Image glow, frame, portraitFrame;
        public TMP_Text name;
    }

    GMMusterHall hall;
    Action<int> pick;
    Action back;
    Canvas canvas;
    GMMenuStyle style;
    RectTransform content, screen;
    CanvasGroup fade;
    readonly List<Cell> cells = new();
    readonly HeroCard[] heroCards = new HeroCard[2];
    readonly Camera[] cams = new Camera[2];
    readonly RenderTexture[] textures = new RenderTexture[2];
    int focus = -1, hero, shownFrame, hovered = -1;
    bool shown, mouseLive, stickRepeating, closing;
    float nextMove, portraitH = TallPortrait;

    internal bool Ready { get; private set; }
    internal bool Shown => shown;
    /// C5: the hall under step 1 (step 2's LOOK arrows wear a look through it, as its look row did).
    internal GMMusterHall Hall => hall;
    internal int FocusedHero => hero;
    internal RectTransform ScreenRoot => screen;
    /// C6: a cell's box on the screen ("back", "deeds", "hero0", "hero1"), for the mouse tests; null when none.
    internal RectTransform CellRect(string key) => cells.Find(c => c.key == key)?.rect;
    internal string FocusedKey => focus >= 0 && focus < cells.Count ? cells[focus].key : null;
    bool MouseLive => mouseLive && !IgnoreMouse;

    // ------------------------------------------------------------------ open, hide, show

    /// Opens step 1 over the hall on hero `first` (0 the Knight-Marshal, 1 the Sorcerer). onPick gets the hero to open
    /// step 2 for; onBack runs on BACK / Esc (the title).
    internal static GMHeroStep Open(GMMusterHall hall, int first, Action<int> onPick, Action onBack)
    {
        if (Current)
        {
            Current.Show();
            return Current;
        }
        var host = new GameObject("Hero step", typeof(RectTransform));
        var step = host.AddComponent<GMHeroStep>();
        step.hall = hall;
        step.pick = onPick;
        step.back = onBack;
        step.hero = Mathf.Clamp(first, 0, 1);
        Current = step;
        step.Build();
        return step;
    }

    /// Step 2 opened over the hall: step 1 stands down (canvas, keys and its two cameras off).
    internal void Hide()
    {
        if (!shown) return;
        shown = false;
        ClosedFrame = Time.frameCount;
        if (canvas) canvas.enabled = false;
        foreach (var c in cams) if (c) c.enabled = false;
    }

    /// Back from step 2 (or the DEEDS page): step 1 again on the same hero, redrawn (a Deed may have opened a Loadout).
    internal void Show()
    {
        if (closing) return;
        shown = true;
        shownFrame = Time.frameCount;
        if (canvas) canvas.enabled = true;
        string key = hero == 1 ? "hero1" : "hero0";
        Rebuild();
        FocusKey(key);
        Debug.Log($"[HeroStep] shown, focus {key}");
    }

    /// Redraws the cards (a capture's mock slot, a new look); keeps the focus.
    internal void Refresh()
    {
        if (!shown || closing) return;
        string key = FocusedKey;
        Rebuild();
        if (key != null) FocusKey(key);
    }

    void Build()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 310; // over the Muster Hall (300), under step 2 (320), the DEEDS page (350), the cover (400)
        gameObject.AddComponent<GraphicRaycaster>();
        if (!EventSystem.current)
        {
            var input = new GameObject("Hero step input", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            input.transform.SetParent(transform, false);
        }
        style = new GMMenuStyle(GMUIRoot.Instance);
        var shade = Node(transform, "Hero step shade", 0, 0, 0, 0);
        Stretch(shade);
        var veil = shade.gameObject.AddComponent<Image>();
        // The mockup's room reads at a little under half behind the cards; the cards carry the picture.
        veil.color = new Color(.024f, .027f, .04f, .62f);
        veil.raycastTarget = true;
        var vignette = GMDeedsScreen.Img(shade, Art.Vignette, 0, 0, 0, 0, new Color(0, 0, 0, .75f));
        vignette.preserveAspect = false;
        Stretch(vignette.rectTransform);
        TopShade(shade);

        content = Node(transform, "Hero step content", 0, 0, 0, 0);
        Stretch(content);
        GMLoadoutScreen.ScaleContent(content); // C7: 80%, centred, the hall around it
        fade = content.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 0;
        fade.blocksRaycasts = fade.interactable = false;

        shown = true;
        shownFrame = Time.frameCount;
        Rebuild();
        StartCoroutine(Opening());
        Debug.Log($"[HeroStep] open, focus {Heroes[hero].id}, open loadouts {OpenCount(0)} / {OpenCount(1)} of " +
            $"{TotalCount(0)} / {TotalCount(1)}, marches {(Slot(0)?.CanContinue == true ? "yes" : "no")} / {(Slot(1)?.CanContinue == true ? "yes" : "no")}");
    }

    /// The portraits render a few frames (the hall's idle settles), then the cards fade in and input is live.
    IEnumerator Opening()
    {
        for (int i = 0; i < 3; i++) yield return null;
        float t = 0;
        while (t < .25f && !closing)
        {
            t += Time.unscaledDeltaTime;
            fade.alpha = Mathf.Clamp01(t / .25f);
            yield return null;
        }
        fade.alpha = 1;
        fade.blocksRaycasts = fade.interactable = true;
        Ready = true;
    }

    /// A soft dark band over the top of the screen behind the top row (two owned FX glows tinted black): the hall's
    /// wall shields (3D set dressing, lit orange by the braziers) stay under the veil instead of glowing through it.
    /// Step 2 lays the same band (GMLoadoutScreen.BuildScreen).
    internal static void TopShade(Transform shade)
    {
        for (int i = 0; i < 2; i++)
        {
            var band = GMDeedsScreen.Img(shade, Art.Glow, 0, 0, 0, 0, new Color(0, 0, 0, .9f));
            band.preserveAspect = false;
            band.raycastTarget = false;
            var r = band.rectTransform;
            r.anchorMin = new Vector2(i == 0 ? -.25f : .25f, .70f);
            r.anchorMax = new Vector2(i == 0 ? .75f : 1.25f, 1.30f);
            r.pivot = new Vector2(.5f, .5f);
            r.sizeDelta = Vector2.zero;
            r.anchoredPosition = Vector2.zero;
        }
    }

    void OnDestroy()
    {
        closing = true;
        if (Current == this) Current = null;
        for (int i = 0; i < 2; i++)
        {
            if (cams[i])
            {
                cams[i].targetTexture = null;
                Destroy(cams[i].gameObject);
            }
            if (textures[i])
            {
                textures[i].Release();
                Destroy(textures[i]);
            }
        }
    }

    // ------------------------------------------------------------------ what the cards read

    Campaign Slot(int index) => hall ? hall.SlotOf(index) : null;
    static string HeroId(int index) => index == 1 ? DeedsCatalogue.Sorcerer : DeedsCatalogue.Knight;
    static int OpenCount(int index) => Setups.For(HeroId(index)).Count(s => Setups.Unlocked(HeroId(index), s));
    static int TotalCount(int index) => Setups.For(HeroId(index)).Count();
    static bool HasNew(int index) => Setups.For(HeroId(index)).Any(s => GMDeedsScreen.SetupIsNew(HeroId(index), s));

    /// The running march's row, as step 2 shows it ("Battle 5 of 14 · Level 12 · Rimebound"); a march from before
    /// Loadouts reads as the plain Loadout.
    internal static string MarchLine(string heroId, Campaign slot)
    {
        if (slot == null) return "";
        int battle = Mathf.Clamp((slot.march?.cleared ?? slot.taken) + 1, 1, MarchRun.Steps);
        return $"Battle {battle} of {MarchRun.Steps} · Level {slot.build.level} · {Setups.Resolve(heroId, slot.SetupId).Name}";
    }

    // ------------------------------------------------------------------ the screen

    void Rebuild()
    {
        if (screen)
        {
            screen.gameObject.SetActive(false);
            Destroy(screen.gameObject);
        }
        cells.Clear();
        hovered = -1;
        focus = -1;
        screen = Node(content, "Hero step frame", 0, 0, 1920, 1080);
        screen.anchorMin = screen.anchorMax = screen.pivot = new Vector2(.5f, .5f);
        screen.anchoredPosition = Vector2.zero;
        FitMenu(screen, canvas);
        bool anyMarch = Slot(0)?.CanContinue == true || Slot(1)?.CanContinue == true;
        portraitH = anyMarch ? ShortPortrait : TallPortrait;
        Cameras();
        BuildTopRow();
        for (int i = 0; i < 2; i++) BuildCard(i, anyMarch);
        GMLoadoutScreen.FloorType(screen);
        int index = cells.FindIndex(c => c.hero == hero);
        Focus(Mathf.Max(0, index));
        GMAudioButton.Bind(screen);
    }

    /// BACK · DEEDS · HERO (this step, gold) · LOADOUT (dim until a hero is picked): v2_a.py topbar(1).
    void BuildTopRow()
    {
        var backButton = style.Button(screen, "BACK", 28, TopY, 170, Back, TopH);
        Caption(backButton, 26);
        AddButtonCell(backButton, "back", Back);

        var deeds = style.Button(screen, "DEEDS", 210, TopY, 250, OpenDeeds, TopH, icon: GMMenuDressingArt.Piece.Trophy);
        Caption(deeds, 26);
        AddButtonCell(deeds, "deeds", OpenDeeds);
        if (DeedsStore.UnreadCount > 0)
            GMDeedsScreen.Pip(Node((RectTransform)deeds.transform, "New Deed", 228, -6, 20, 20), 0, 0, 16);

        var tab = style.Button(screen, "HERO", 490, TopY, 200, () => { }, TopH);
        Caption(tab, 26);
        tab.SetPicked(true);
        tab.SetFocusHighlight(true); // the step he is on
        GMDeedsScreen.Img(screen, Art.Pip, 700, 46, 12, 12, BronzeInk);
        var next = style.Button(screen, "LOADOUT", 722, TopY, 200, () => { }, TopH);
        Caption(next, 26);
        next.interactable = false;   // dim: step 2 opens once a hero is picked
    }

    /// One hero's card: v2_b.py hero_half (v2_a.py when no march runs).
    void BuildCard(int index, bool anyMarch)
    {
        var def = Heroes[index];
        var slot = Slot(index);
        bool running = slot?.CanContinue == true;
        float x = CardCentre[index] - CardW / 2, cx = CardW / 2;
        var rect = Node(screen, "Hero " + def.id, x, CardY, CardW, CardH);
        var card = heroCards[index] = new HeroCard();

        card.glow = GMDeedsScreen.Img(rect, Art.Glow, -90, -70, CardW + 180, CardH + 140, WithAlpha(GoldInk, .42f));
        card.glow.preserveAspect = false;
        card.glow.raycastTarget = false;
        // The window: Frame_Box_Large_04's back tinted #262b2e, the leather grain and the window's own shading.
        GMDeedsScreen.Img(rect, Art.WindowBack, 14, 14, CardW - 28, CardH - 28, WindowFill, scale: .2f);
        GMDeedsScreen.Grain(rect, 20, 20, CardW - 40, CardH - 40);
        var shading = GMDeedsScreen.Img(rect, Art.Vignette, 16, 16, CardW - 32, CardH - 32, new Color(0, 0, 0, .38f));
        shading.preserveAspect = false;

        // The portrait: the hall itself, through this hero's camera.
        float pw = PortraitW, ph = portraitH, px = (CardW - pw) / 2, py = PortraitY;
        GMDeedsScreen.Img(rect, Art.PlateBack, px, py, pw, ph, PortraitBack, slice: 120, scale: .14f);   // under the texture
        var picture = Node(rect, "Portrait", px, py, pw, ph).gameObject.AddComponent<RawImage>();
        picture.texture = textures[index];
        picture.raycastTarget = false;
        var edge = GMDeedsScreen.Img(rect, Art.Vignette, px, py, pw, ph, new Color(0, 0, 0, .45f));
        edge.preserveAspect = false;
        if (HasNew(index))
        {
            var shadow = GMDeedsScreen.Img(rect, Art.Glow, px + pw - 150, py + 6, 150, 60, new Color(0, 0, 0, .75f));
            shadow.preserveAspect = false;
            GMDeedsScreen.Img(rect, Art.LockOpen, px + pw - 52, py + 18, 34, 34, GoldInk);
            Text(rect, "New", px + pw - 136, py + 18, 80, 34, 26, GoldInk, TextAlignmentOptions.MidlineRight, false);
        }
        card.portraitFrame = GMDeedsScreen.Img(rect, Art.DetailFrame, px - 6, py - 6, pw + 12, ph + 12, Color.white, slice: 248, scale: .14f);

        // His name, a rule, his line in two rows.
        float ty = py + ph + (anyMarch ? 12 : 14);
        card.name = Text(rect, def.name.ToUpperInvariant(), 20, ty, CardW - 40, 72, 62, ParchmentInk,
            TextAlignmentOptions.Midline, false, heading: true);
        GMDeedsScreen.FitHeading(card.name, 44);
        GMDeedsScreen.Img(rect, Art.Line, cx - 200, ty + 72, 400, 12, WithAlpha(BronzeInk, .9f), scale: .22f);
        var line = Text(rect, GMLoadoutScreen.NoBreak(def.line), 40, ty + 86, CardW - 80, 72, 28, ParchmentInk,
            TextAlignmentOptions.Top, true);
        Shrink(line, 72);
        GMLoadoutScreen.NoWidow(line);

        // On the march: the gold plate with the battle row.
        if (running)
        {
            float my = ty + 160;
            var halo = GMDeedsScreen.Img(rect, Art.Glow, cx - 290, my - 26, 580, 132, WithAlpha(GoldInk, .30f));
            halo.preserveAspect = false;
            var plate = GMDeedsScreen.Plate(rect, "On the march", cx - 250, my, 500, 80, MarchFill, Art.CardFrame);
            var plateFrame = plate.GetChild(plate.childCount - 1).GetComponent<Image>();
            if (plateFrame) plateFrame.color = GoldInk;
            Text(plate, "On the march", 10, 6, 480, 34, 28, GoldInk, TextAlignmentOptions.Midline, false);
            var row = Text(plate, MarchLine(def.id, slot), 10, 40, 480, 34, 26, ParchmentInk, TextAlignmentOptions.Midline, false);
            FitWidth(row);
        }

        // Loadouts open N of 7.
        float vy = ty + (anyMarch ? 252 : 174);
        var vows = GMDeedsScreen.Plate(rect, "Loadouts open", cx - 160, vy, 320, 56, PlateFill, Art.CardFrame);
        var count = Text(vows, $"Loadouts open <color=#F2C25A>{OpenCount(index)} of {TotalCount(index)}</color>", 10, 0, 300, 56, 26,
            ParchmentInk, TextAlignmentOptions.Midline, false);
        FitWidth(count);

        // The window's frame over its edges: iron, gold on the focused hero.
        card.frame = GMDeedsScreen.Img(rect, Art.WindowFrame, -22, -22, CardW + 44, CardH + 44, Color.white, scale: .2f);
        card.frame.raycastTarget = false;
        AddHeroCell(rect, index);
    }

    /// The focused hero's card in gold (glow, frames, name); the other in iron.
    void Paint()
    {
        for (int i = 0; i < 2; i++)
        {
            var card = heroCards[i];
            if (card == null) continue;
            bool on = i == hero;
            if (card.glow) card.glow.enabled = on;
            if (card.frame) card.frame.color = on ? GoldInk : Color.white;
            if (card.portraitFrame) card.portraitFrame.color = on ? GoldInk : Color.white;
            if (card.name) card.name.color = on ? GoldInk : ParchmentInk;
        }
    }

    // ------------------------------------------------------------------ the hall's cameras, one per hero

    /// Each hero's portrait camera: a copy of the hall camera (its post, volumes and culling) moved toward him along
    /// the hall camera's own line of sight and framed full length, his arch behind him. Sized from the screen height.
    void Cameras()
    {
        float scale = Mathf.Clamp(Screen.height / 1080f, .5f, 2f);
        int w = Mathf.Max(64, Mathf.RoundToInt(PortraitW * scale)), h = Mathf.Max(64, Mathf.RoundToInt(portraitH * scale));
        for (int i = 0; i < 2; i++)
        {
            if (textures[i] && (textures[i].width != w || textures[i].height != h))
            {
                if (cams[i]) cams[i].targetTexture = null;
                textures[i].Release();
                Destroy(textures[i]);
                textures[i] = null;
            }
            if (!textures[i])
            {
                textures[i] = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "Hero step " + Heroes[i].id, antiAliasing = 4 };
                textures[i].Create();
            }
            if (!cams[i]) cams[i] = MakeCamera(i);
            cams[i].targetTexture = textures[i];
            cams[i].aspect = (float)w / h;
            Frame(cams[i], i);
            cams[i].enabled = shown;
        }
    }

    Camera MakeCamera(int index)
    {
        var main = hall ? hall.HallCamera : null;
        var go = new GameObject("Hero step camera " + Heroes[index].id);
        var cam = go.AddComponent<Camera>();
        if (main)
        {
            cam.CopyFrom(main);
            var from = main.GetUniversalAdditionalCameraData();
            var to = cam.GetUniversalAdditionalCameraData();
            to.renderPostProcessing = from.renderPostProcessing;
            to.antialiasing = from.antialiasing;
            to.volumeLayerMask = from.volumeLayerMask;
            to.renderShadows = from.renderShadows;
        }
        cam.targetTexture = null;
        cam.depth = main ? main.depth - 1 : -2;
        return cam;
    }

    void Frame(Camera cam, int index)
    {
        var stage = GMMusterHallStage.Current;
        var spot = stage && stage.spot != null && index < stage.spot.Length ? stage.spot[index] : null;
        var body = hall ? hall.BodyOf(index) : null;
        Vector3 feet = spot ? spot.position : body ? body.transform.parent.position : new Vector3(index == 0 ? 0 : 2.5f, 0, 0);
        // About 2.85 m of the room in a 640-tall portrait (the mockup: he stands about two thirds of it, feet near the foot).
        float viewH = 2.85f * portraitH / TallPortrait;
        var aim = feet + Vector3.up * (.42f * viewH);
        var main = hall ? hall.HallCamera : null;
        Vector3 toward = main ? main.transform.position - aim : spot ? spot.forward : Vector3.back;
        toward.y = 0;
        if (toward.sqrMagnitude < .01f) toward = Vector3.back;
        toward.Normalize();
        const float Distance = 4.6f;
        cam.transform.position = aim + toward * Distance + Vector3.up * .15f;
        cam.transform.LookAt(aim);
        cam.fieldOfView = 2f * Mathf.Atan(viewH * .5f / Distance) * Mathf.Rad2Deg;
        cam.nearClipPlane = .1f;
        cam.farClipPlane = 80f;
    }

    // ------------------------------------------------------------------ actions

    void Back()
    {
        if (!Ready || closing || !shown || (hall && hall.Leaving)) return;
        ClosedFrame = Time.frameCount;
        Debug.Log("[HeroStep] back to the title");
        back?.Invoke();
    }

    /// Enter or a click on a hero: step 2 for him.
    void PickHero(int index)
    {
        if (!Ready || closing || !shown || (hall && hall.Leaving) || GMDeedsScreen.IsOpen) return;
        if (index != hero) FocusKey(index == 1 ? "hero1" : "hero0");
        Debug.Log($"[HeroStep] pick {Heroes[index].id}");
        pick?.Invoke(index);
    }

    void OpenDeeds()
    {
        if (!Ready || closing || !shown || GMDeedsScreen.IsOpen) return;
        string key = FocusedKey;
        Action closed = () =>
        {
            if (!this || closing || !shown) return;
            Rebuild();
            if (key != null) FocusKey(key);
        };
        // The DEEDS page draws over this step (350 over 310) and reads its own keys; this step waits (Update).
        var root = GMUIRoot.Instance;
        if (root) root.OpenDeeds(HeroId(hero), closed);
        else GMDeedsScreen.Open(HeroId(hero), closed);
    }

    // ------------------------------------------------------------------ focus and input

    void AddButtonCell(GMMenuButton button, string key, Action submit)
    {
        var rect = (RectTransform)button.transform;
        HoverCell(rect, cells.Count);
        cells.Add(new Cell { rect = rect, button = button, key = key, submit = submit });
    }

    void AddHeroCell(RectTransform rect, int index)
    {
        Hit(rect);
        HoverCell(rect, cells.Count);
        Hook(rect, EventTriggerType.PointerClick, _ => PickHero(index));
        cells.Add(new Cell { rect = rect, hero = index, key = index == 1 ? "hero1" : "hero0", submit = () => PickHero(index) });
    }

    void HoverCell(RectTransform rect, int index)
    {
        Hook(rect, EventTriggerType.PointerEnter, _ =>
        {
            hovered = index;
            if (MouseLive && Ready) Focus(index);
        });
        Hook(rect, EventTriggerType.PointerExit, _ => { if (hovered == index) hovered = -1; });
    }

    /// Focus moves the highlight; a hero card takes the hall's light (GMMusterHall.Choose glides it to him).
    void Focus(int index)
    {
        if (index < 0 || index >= cells.Count) return;
        if (focus >= 0 && focus < cells.Count && cells[focus].button) cells[focus].button.SetFocusHighlight(false);
        focus = index;
        var cell = cells[index];
        if (cell.button) cell.button.SetFocusHighlight(true);
        if (cell.hero >= 0 && cell.hero != hero)
        {
            hero = cell.hero;
            if (hall) hall.Choose(hero);
        }
        Paint();
    }

    /// Focus a cell by its key: "back", "deeds", "hero0", "hero1".
    internal bool FocusKey(string key)
    {
        int index = cells.FindIndex(c => c.key == key);
        if (index < 0) return false;
        Focus(index);
        return true;
    }

    void Update()
    {
        if (!shown || !Ready || closing || Time.frameCount == shownFrame || (hall && hall.Leaving)) return;
        // DEEDS over this step, or step 2 open or shut this very frame: their keys, not ours.
        if (GMDeedsScreen.Busy || GMLoadoutScreen.Busy) return;
        var key = Keyboard.current;
        var pad = Gamepad.current;
        TrackMouse(key, pad);
        if (key?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
        {
            Back();
            return;
        }
        if (key != null && (key.digit1Key.wasPressedThisFrame || key.numpad1Key.wasPressedThisFrame))
        {
            FocusKey("hero0");
            return;
        }
        if (key != null && (key.digit2Key.wasPressedThisFrame || key.numpad2Key.wasPressedThisFrame))
        {
            FocusKey("hero1");
            return;
        }
        var direction = Direction(key, pad);
        if (direction != Vector2.zero) Move(direction);
        bool submit = key?.enterKey.wasPressedThisFrame == true || key?.numpadEnterKey.wasPressedThisFrame == true ||
            key?.spaceKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true;
        if (submit && focus >= 0 && focus < cells.Count) cells[focus].submit?.Invoke();
    }

    /// Left / right along the row (BACK ↔ DEEDS, Knight-Marshal ↔ Sorcerer); up from a hero to DEEDS; down from the top
    /// row to the focused hero.
    void Move(Vector2 direction)
    {
        string now = FocusedKey;
        string to = now switch
        {
            "back" => direction.x > 0 ? "deeds" : direction.y < 0 ? FocusedHeroKey : null,
            "deeds" => direction.x < 0 ? "back" : direction.y < 0 ? FocusedHeroKey : null,
            "hero0" => direction.x > 0 ? "hero1" : direction.y > 0 ? "deeds" : null,
            "hero1" => direction.x < 0 ? "hero0" : direction.y > 0 ? "deeds" : null,
            _ => FocusedHeroKey,
        };
        if (to != null) FocusKey(to);
    }

    string FocusedHeroKey => hero == 1 ? "hero1" : "hero0";

    void TrackMouse(Keyboard key, Gamepad pad)
    {
        if (IgnoreMouse) return;
        if (key?.anyKey.wasPressedThisFrame == true || pad != null && pad.wasUpdatedThisFrame &&
            (pad.dpad.ReadValue() != Vector2.zero || pad.leftStick.ReadValue().sqrMagnitude > .13f ||
             pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame))
        {
            mouseLive = false;
            return;
        }
        var mouse = Mouse.current;
        if (mouse == null || mouse.delta.ReadValue().sqrMagnitude < .01f) return;
        mouseLive = true;
        if (hovered >= 0 && hovered < cells.Count && hovered != focus) Focus(hovered);
    }

    Vector2 Direction(Keyboard key, Gamepad pad)
    {
        if (key?.leftArrowKey.wasPressedThisFrame == true || key?.aKey.wasPressedThisFrame == true ||
            pad?.dpad.left.wasPressedThisFrame == true) return Vector2.left;
        if (key?.rightArrowKey.wasPressedThisFrame == true || key?.dKey.wasPressedThisFrame == true ||
            pad?.dpad.right.wasPressedThisFrame == true) return Vector2.right;
        if (key?.upArrowKey.wasPressedThisFrame == true || key?.wKey.wasPressedThisFrame == true ||
            pad?.dpad.up.wasPressedThisFrame == true) return Vector2.up;
        if (key?.downArrowKey.wasPressedThisFrame == true || key?.sKey.wasPressedThisFrame == true ||
            pad?.dpad.down.wasPressedThisFrame == true) return Vector2.down;
        if (pad == null) return Vector2.zero;
        var stick = pad.leftStick.ReadValue();
        if (stick.sqrMagnitude < .13f) stickRepeating = false;
        if (stick.sqrMagnitude <= .35f || stickRepeating && Time.unscaledTime < nextMove) return Vector2.zero;
        nextMove = Time.unscaledTime + (stickRepeating ? .12f : .29f);
        stickRepeating = true;
        return Mathf.Abs(stick.x) > Mathf.Abs(stick.y) ? new Vector2(Mathf.Sign(stick.x), 0) : new Vector2(0, Mathf.Sign(stick.y));
    }

    // ------------------------------------------------------------------ test hooks (the captures)

    /// As Enter on this hero's card.
    internal void PressHero(int index) => PickHero(Mathf.Clamp(index, 0, 1));

    /// As BACK.
    internal void PressBack() => Back();

    // ------------------------------------------------------------------ drawing helpers

    static Color Hex(string html) => ColorUtility.TryParseHtmlString(html, out var colour) ? colour : Color.magenta;

    static void Caption(GMMenuButton button, float size)
    {
        var label = button.Caption;
        if (!label) return;
        float type = Mathf.Max(GMLoadoutScreen.MinType, size);
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax = label.fontSizeMin = type;
        button.LayoutCaption(); // C7: re-measure at the new size, else "DEEDS" ends in "…"
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax = label.fontSizeMin = type;
    }

    TMP_Text Text(Transform parent, string text, float x, float y, float w, float h, float size, Color ink,
        TextAlignmentOptions align, bool wrap, bool heading = false)
    {
        var label = style.Label(parent, text, x, y, w, h, size, ink, heading: heading);
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax = Mathf.Max(GMLoadoutScreen.MinType, size);
        label.alignment = align;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    /// A wrapped label shrinks (never under 24) until it fits its height.
    static void Shrink(TMP_Text label, float maxH)
    {
        float w = label.rectTransform.rect.width;
        while (label.GetPreferredValues(label.text, w, 9999).y > maxH + .5f && label.fontSize > GMLoadoutScreen.MinType)
            label.fontSize = label.fontSizeMax = Mathf.Max(GMLoadoutScreen.MinType, label.fontSize - 1);
    }

    /// A one-row label shrinks (never under 24) until it fits its width.
    static void FitWidth(TMP_Text label)
    {
        float w = label.rectTransform.rect.width;
        while (label.GetPreferredValues(label.text, 9999, 9999).x > w + .5f && label.fontSize > GMLoadoutScreen.MinType)
            label.fontSize = label.fontSizeMax = Mathf.Max(GMLoadoutScreen.MinType, label.fontSize - 1);
    }
}

#if GM_DEBUG
/// C3 check: -herostepshot <dir inside the project> -savedir <dir inside the project> [-herostepmock running] [-deedsmock].
/// Goes from the title to the Muster Hall as NEW GAME does, waits for step 1, runs GMTextAudit and saves
/// herostep_<state>_1920.png and _1280.png (when the window reaches 1280 x 720) and herostep_shot.txt; quits 0 when
/// clean, 2 on any finding. <state>: first (as the saves say) or running (-herostepmock running: the Knight-Marshal on a
/// fake march at battle 5, level 12, on his Frost Loadout; in memory only, never saved). Nothing here writes LocalLow.
internal sealed class GMHeroStepShot : MonoBehaviour
{
    static readonly System.Text.RegularExpressions.Regex Forbidden = new(
        @"\b(?:forks?|pays?|lines?|setups?|at rank|empty socket|first battle|no domain)\b|→|…",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (!Environment.GetCommandLineArgs().Any(a => string.Equals(a, "-herostepshot", StringComparison.OrdinalIgnoreCase))) return;
        string dir = GMMapUi.Argument("-herostepshot"), save = GMMapUi.Argument("-savedir");
        if (!GMMapShots.Isolated(save) || !GMMapShots.Isolated(dir))
        {
            Debug.LogError("[HeroStepShot] Supply -herostepshot and -savedir folders inside the project (never the player's own saves).");
            Application.Quit(2);
            return;
        }
        var host = new GameObject("Hero step shot");
        DontDestroyOnLoad(host);
        var shot = host.AddComponent<GMHeroStepShot>();
        GMHeroStep.IgnoreMouse = true;
        GMLoadoutScreen.IgnoreMouse = true;
        shot.output = System.IO.Directory.CreateDirectory(dir).FullName;
    }

    /// The Knight-Marshal on the march at battle 5, level 12, on his Frost Loadout (v2_6), held in memory only.
    internal static Campaign FakeMarch(string hero)
    {
        var campaign = new Campaign();
        campaign.march = new MarchRun.Checkpoint { cleared = 4 };
        string frost = Setups.For(hero).FirstOrDefault(s => s.HasDomain && s.Domain == Domain.Frost)?.Id;
        campaign.SetupId = Setups.Resolve(hero, frost).Id;
        campaign.build.level = 12;
        campaign.Tier = 1;
        return campaign;
    }

    readonly List<string> report = new();
    readonly WaitForEndOfFrame end = new();
    string output;
    int violations, width, height;
    float deadline;
    bool finished;

    void Awake()
    {
        Application.runInBackground = true;
        deadline = Time.realtimeSinceStartup + 240;
        Application.logMessageReceived += OnLog;
    }

    void OnDestroy() => Application.logMessageReceived -= OnLog;

    void OnLog(string line, string stack, LogType type)
    {
        if (type is not (LogType.Exception or LogType.Assert)) return;
        report.Add(line + "\n" + stack);
        Finish(violations + 1);
    }

    void Update()
    {
        if (!finished && Time.realtimeSinceStartup > deadline)
        {
            report.Add("Timed out in " + GameState.Flow);
            Finish(violations + 1);
        }
    }

    IEnumerator Start()
    {
        string mock = (GMMapUi.Argument("-herostepmock") ?? "").ToLowerInvariant();
        if (mock != "" && mock != "running")
        {
            report.Add($"FAIL unknown -herostepmock {mock} (running).");
            Finish(1);
            yield break;
        }
        string state = mock == "running" ? "running" : "first";
        report.Add($"Hero step (C3) capture, state {state}. Mock Deeds: {DeedsStore.Mock}, {DeedsStore.DoneCount} of {DeedsCatalogue.Count} done.");
        while (!GM.I || GM.I.LoadingScene || GameState.Flow != FlowState.Title || !GMUIRoot.Instance) yield return null;
        yield return new WaitForSecondsRealtime(.5f);
        GameRequests.StartNewGame?.Invoke();
        float giveUp = Time.realtimeSinceStartup + 120;
        while (!(GM.I.HeroPicker && GM.I.HeroPicker.Ready && GMHeroStep.Current && GMHeroStep.Current.Ready) &&
               Time.realtimeSinceStartup < giveUp) yield return null;
        var hall = GM.I.HeroPicker;
        var step = GMHeroStep.Current;
        if (!hall || !step || !step.Ready)
        {
            report.Add("FAIL NEW GAME did not reach step 1.");
            Finish(violations + 1);
            yield break;
        }
        if (state == "running") hall.MockSlot(0, FakeMarch(DeedsCatalogue.Knight));
        step.FocusKey("hero0");
        foreach (var size in new[] { (1920, 1080), (1280, 720) })
        {
            bool reached = false;
            yield return Resize(size.Item1, size.Item2, ok => reached = ok);
            if (!reached)
            {
                report.Add($"Skipped {size.Item1}x{size.Item2}: the player window could not reach it on this screen.");
                continue;
            }
            step.Refresh(); // the portrait textures follow the screen height
            yield return new WaitForSecondsRealtime(.8f);
            yield return end;
            violations += GMTextAudit.Check(step.ScreenRoot, $"step 1 {state} {width}x{height}", report, Forbidden);
            report.Add($"step 1 {state} {width}x{height}: focus {step.FocusedKey}, hall {hall.Describe()}.");
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                if (!frame || frame.width != width || frame.height != height)
                {
                    violations++;
                    report.Add($"FAIL no capture at {width}x{height}.");
                }
                else
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, $"herostep_{state}_{width}.png"), frame.EncodeToPNG());
            }
            finally { if (frame) Destroy(frame); }
        }
        Finish(violations);
    }

    IEnumerator Resize(int w, int h, Action<bool> done)
    {
        width = w;
        height = h;
        foreach (var mode in new[] { FullScreenMode.Windowed, FullScreenMode.FullScreenWindow })
        {
            Screen.SetResolution(width, height, mode);
            float giveUp = Time.realtimeSinceStartup + 8;
            while (Time.realtimeSinceStartup < giveUp)
            {
                yield return end;
                if (Screen.width == width && Screen.height == height)
                {
                    yield return end;
                    done(true);
                    yield break;
                }
            }
        }
        done(false);
    }

    void Finish(int failed)
    {
        if (finished) return;
        finished = true;
        report.Add(failed == 0 ? "Hero step capture clean." : $"{failed} finding(s).");
        try { System.IO.File.WriteAllLines(System.IO.Path.Combine(output ?? ".", "herostep_shot.txt"), report); }
        catch (Exception e) { Debug.LogError("[HeroStepShot] " + e.Message); }
        Debug.Log("[HeroStepShot] " + report.Last());
        Application.Quit(failed == 0 ? 0 : 2);
    }
}

/// C3 check: -charselflow <dir inside the project> -savedir <dir inside the project>. From the title it drives the real
/// flow: NEW GAME → step 1 → Knight-Marshal → step 2 → BACK → step 1 → Sorcerer → step 2 → MARCH (CONTINUE when the
/// test save already holds his march), then picks the first territory on the march route and waits until battle 1 has
/// loaded. Each step writes a "[CharselFlow]" log line and a shot (flow_<nn>_<screen>.png) plus charsel_flow.txt; quits 0
/// when every step was reached, 2 otherwise. Saves go to -savedir only (the march's BEGIN saves there, never LocalLow).
internal sealed class GMCharselFlow : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (!Environment.GetCommandLineArgs().Any(a => string.Equals(a, "-charselflow", StringComparison.OrdinalIgnoreCase))) return;
        string dir = GMMapUi.Argument("-charselflow"), save = GMMapUi.Argument("-savedir");
        if (!GMMapShots.Isolated(save) || !GMMapShots.Isolated(dir))
        {
            Debug.LogError("[CharselFlow] Supply -charselflow and -savedir folders inside the project (never the player's own saves).");
            Application.Quit(2);
            return;
        }
        var host = new GameObject("Charsel flow");
        DontDestroyOnLoad(host);
        var flow = host.AddComponent<GMCharselFlow>();
        GMHeroStep.IgnoreMouse = true;
        GMLoadoutScreen.IgnoreMouse = true;
        flow.output = System.IO.Directory.CreateDirectory(dir).FullName;
    }

    readonly List<string> report = new();
    readonly WaitForEndOfFrame end = new();
    string output;
    int shots;
    float deadline;
    bool finished;

    void Awake()
    {
        Application.runInBackground = true;
        deadline = Time.realtimeSinceStartup + 420;
        Application.logMessageReceived += OnLog;
    }

    void OnDestroy() => Application.logMessageReceived -= OnLog;

    void OnLog(string line, string stack, LogType type)
    {
        if (type is not (LogType.Exception or LogType.Assert)) return;
        report.Add(line + "\n" + stack);
        Finish(false);
    }

    void Update()
    {
        if (!finished && Time.realtimeSinceStartup > deadline)
        {
            Step("FAIL timed out in " + GameState.Flow);
            Finish(false);
        }
    }

    void Step(string line)
    {
        report.Add(line);
        Debug.Log("[CharselFlow] " + line);
    }

    IEnumerator Shot(string name)
    {
        yield return end;
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            if (frame) System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, $"flow_{++shots:00}_{name}.png"), frame.EncodeToPNG());
        }
        finally { if (frame) Destroy(frame); }
    }

    IEnumerator Until(Func<bool> done, float seconds)
    {
        float giveUp = Time.realtimeSinceStartup + seconds;
        while (!done() && Time.realtimeSinceStartup < giveUp) yield return null;
    }

    IEnumerator Start()
    {
        yield return Until(() => GM.I && !GM.I.LoadingScene && GameState.Flow == FlowState.Title && GMUIRoot.Instance, 120);
        if (GameState.Flow != FlowState.Title) { Step("FAIL the title never came up."); Finish(false); yield break; }
        yield return new WaitForSecondsRealtime(.8f);
        Step("title");
        yield return Shot("title");

        GameRequests.StartNewGame?.Invoke();
        Step("NEW GAME");
        yield return Until(() => GMHeroStep.Current && GMHeroStep.Current.Ready && GMHeroStep.Current.Shown, 120);
        var step = GMHeroStep.Current;
        if (!step || !step.Ready) { Step("FAIL step 1 never opened."); Finish(false); yield break; }
        yield return new WaitForSecondsRealtime(.6f);
        Step($"step 1, focus {step.FocusedKey}");
        yield return Shot("step1");

        // Knight-Marshal → step 2.
        step.FocusKey("hero0");
        yield return new WaitForSecondsRealtime(.4f);
        step.PressHero(0);
        yield return Until(() => GMLoadoutScreen.Current && GMLoadoutScreen.Current.Ready, 30);
        var loadout = GMLoadoutScreen.Current;
        if (!loadout || loadout.Hero != DeedsCatalogue.Knight) { Step("FAIL step 2 did not open for the Knight-Marshal."); Finish(false); yield break; }
        Step($"step 2 knight, mode {loadout.CurrentMode}, chosen {loadout.Selected?.Id}, step 1 shown {step.Shown}");
        yield return Shot("step2_knight");

        // BACK → step 1.
        loadout.Close();
        yield return Until(() => !GMLoadoutScreen.Current && step && step.Shown, 10);
        yield return new WaitForSecondsRealtime(.4f);
        if (!step || !step.Shown) { Step("FAIL BACK did not return to step 1."); Finish(false); yield break; }
        Step($"BACK -> step 1, focus {step.FocusedKey}");
        yield return Shot("step1_again");

        // Sorcerer → step 2.
        step.FocusKey("hero1");
        yield return new WaitForSecondsRealtime(.7f);
        Step($"step 1 focus {step.FocusedKey}, hall chosen {GM.I.HeroPicker?.Chosen}");
        step.PressHero(1);
        yield return Until(() => GMLoadoutScreen.Current && GMLoadoutScreen.Current.Ready, 30);
        loadout = GMLoadoutScreen.Current;
        if (!loadout || loadout.Hero != DeedsCatalogue.Sorcerer) { Step("FAIL step 2 did not open for the Sorcerer."); Finish(false); yield break; }
        Step($"step 2 sorcerer, mode {loadout.CurrentMode}, chosen {loadout.Selected?.Id}, hero kit {HeroKit.Current?.id}");
        yield return Shot("step2_sorcerer");

        // MARCH → the march route → battle 1.
        string chosen = loadout.Selected?.Id;
        loadout.PressMain();
        Step($"MARCH sorcerer loadout {chosen}");
        yield return Until(() => GameState.Flow == FlowState.MarchRoute && GM.I && !GM.I.LoadingScene && GM.I.MarchMapView, 120);
        if (GameState.Flow != FlowState.MarchRoute) { Step("FAIL the march route never came up (flow " + GameState.Flow + ")."); Finish(false); yield break; }
        yield return new WaitForSecondsRealtime(1f);
        Step($"march route, hero {HeroKit.Current?.id}, loadout {Setups.Describe(Setups.Current)}");
        yield return Shot("route");
        GM.I.MarchMapView.PickNumber(0);
        Step("picked the first territory");
        yield return Until(() => GameState.Flow == FlowState.Battle && !GM.I.LoadingScene, 120);
        if (GameState.Flow != FlowState.Battle) { Step("FAIL battle 1 never loaded (flow " + GameState.Flow + ")."); Finish(false); yield break; }
        yield return new WaitForSecondsRealtime(2f);
        Step($"battle 1 loaded: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        yield return Shot("battle1");
        Finish(true);
    }

    void Finish(bool clean)
    {
        if (finished) return;
        finished = true;
        report.Add(clean ? "Character select flow clean." : "Character select flow FAILED.");
        try { System.IO.File.WriteAllLines(System.IO.Path.Combine(output ?? ".", "charsel_flow.txt"), report); }
        catch (Exception e) { Debug.LogError("[CharselFlow] " + e.Message); }
        Debug.Log("[CharselFlow] " + report.Last());
        Application.Quit(clean ? 0 : 2);
    }
}
#endif
