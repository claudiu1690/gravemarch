using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using Gravemarch.FX;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static GMMenuStyle;

/// Roadmap step 11: the Muster Hall, in the owner-approved look of v6_dir1_D (2026-12-05, docs/briefs/
/// hero_select_options_v2.md Direction 1): both heroes stand on one floor line in the armoury in their battle idle
/// (k_idle with the hero's upper-body idle, the two-hand grip and the finger curl every frame), seen by one fixed wide
/// camera (no zoom toward the chosen hero). Choosing a hero glides the key spotlight to him and lets the other fall to
/// 0.85 of the light rig; the panels fade out and in. Small UI (about 14% of the screen): BACK, one right info panel,
/// the LOOK row near the chosen hero (looks open at KnightLooks.WinsForIndex Lord wins), the HERO strip of portrait
/// plates at the bottom and one iron BEGIN / CONTINUE button with START ANEW beside it when a campaign exists.
/// Merged into main (2026-12-11): the info panel also carries main's DIFFICULTY picker (Night / Storm; Storm opens when the
/// Pale Regent falls), START ANEW offers the same choice, and clicking an owned look wears it on the slot (saved, as main's
/// hero select did).
public class GMMusterHall : MonoBehaviour
{
    /// Mock Lord wins for both heroes: the hall sandbox exe (2), or -hallwins N in a debug player. 0 in a release.
    internal static int MockWins
    {
        get
        {
#if GM_HALL_SANDBOX
            return 2;
#elif GM_DEBUG || UNITY_EDITOR
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-hallwins");
            return i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int n) ? Mathf.Clamp(n, 0, 9) : 0;
#else
            return 0;
#endif
        }
    }

    const int LookCount = 4, BustSize = 256, HeroLayer = 8;
    static readonly HeroDef[] Heroes = { HeroKit.Knight, HeroKit.Sorcerer };
    readonly Campaign[] slots = new Campaign[2];
    readonly int[] wins = new int[2], looks = new int[2];
    readonly HeroBody[] bodies = new HeroBody[2];
    readonly RenderTexture[,] busts = new RenderTexture[2, LookCount];
    GMMusterHallStage stage;
    Camera cam;
    GMMenuStyle style;
    Canvas canvas, dimCanvas;
    Image dim;
    RectTransform screen, confirmation, tip;
    TMP_Text tipTitle, tipBody;
    RuneBladeGlow blade;
    GameObject handFire;
    Action back;
    Action<string, bool, int, int> start;   // hero id, fresh, look, difficulty (1 Night, 2 Storm)
    Action<Campaign> onWear;
    readonly int[] tiers = { 1, 1 };
    GMMenuButton nightButton, stormButton;
    TMP_Text tierLine;
    int chosen, openedFrame;
    bool leaving;
    float lightT, lightV;   // 0 = the Knight-Marshal lit, 1 = the Sorcerer; eased toward `chosen` every frame
    readonly List<(RectTransform rect, CanvasGroup group)> fading = new();

    internal bool Ready { get; private set; }
    internal int Chosen => chosen;
    internal int LookOf(int hero) => looks[hero];
    internal int WinsOf(int hero) => wins[hero];
    internal HeroBody BodyOf(int hero) => bodies[hero];
    internal Camera HallCamera => cam;
    internal GameObject HandFire => handFire;
    internal float LightT => lightT;
    internal static int Unlocked(int lordWins) => KnightLooks.UnlockedIndex(lordWins);

    internal int TierOf(int hero) => tiers[hero];

    internal void Show(Camera camera, Action onBack, Action<string, bool, int, int> onStart, Campaign knight, Campaign sorcerer,
        int first, int mockWins, Action<Campaign> onWear = null)
    {
        openedFrame = Time.frameCount;
        cam = camera; back = onBack; start = onStart; this.onWear = onWear;
        slots[0] = knight; slots[1] = sorcerer;
        for (int i = 0; i < 2; i++)
        {
            tiers[i] = slots[i]?.CanContinue == true ? Mathf.Clamp(slots[i].Tier, 1, 2) : 1;
            wins[i] = Mathf.Max(slots[i]?.LordWins ?? 0, mockWins);
            looks[i] = Mathf.Clamp(slots[i]?.KnightLookIndex ?? 0, 0, Unlocked(wins[i]));
        }
        chosen = Mathf.Clamp(first, 0, 1);
        stage = GMMusterHallStage.Current;
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 300;
        gameObject.AddComponent<GraphicRaycaster>();
        if (!EventSystem.current)
        {
            var input = new GameObject("Muster Hall input", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            input.transform.SetParent(transform, false);
        }
        // The opening fade: a black veil under the panels.
        var veil = new GameObject("Muster Hall veil", typeof(RectTransform));
        veil.transform.SetParent(transform, false);
        dimCanvas = veil.AddComponent<Canvas>();
        dimCanvas.overrideSorting = true; dimCanvas.sortingOrder = 299;
        dim = veil.AddComponent<Image>(); dim.color = Color.black; dim.raycastTarget = false;
        Stretch((RectTransform)veil.transform);
        style = new GMMenuStyle(GMUIRoot.Instance);
        lightT = chosen;
        Stage(lightT);
        for (int i = 0; i < 2; i++) MakeBody(i);
        Build(false);
        StartCoroutine(Open());
    }

    IEnumerator Open()
    {
        // The look busts are rendered once, one per frame, from the same rig and looks as on the floor.
        for (int hero = 0; hero < 2; hero++)
            for (int look = 0; look < LookCount; look++)
                yield return RenderBust(hero, look);
        // A mouse click can open the overwrite dialog while the busts are rendering.
        while (confirmation && !leaving) yield return null;
        if (leaving) yield break;
        Build(false);
        float t = 0;
        while (t < .35f) { t += Time.unscaledDeltaTime; dim.color = new Color(0, 0, 0, 1 - t / .35f); yield return null; }
        dim.color = Color.clear;
        Ready = true;
    }

    // ------------------------------------------------------------------ the heroes on the floor

    void MakeBody(int hero)
    {
        if (bodies[hero])
        {
            Destroy(bodies[hero].transform.parent.gameObject); bodies[hero] = null;
            if (hero == 0) blade = null; else handFire = null;
        }
        var root = new GameObject(Heroes[hero].name + " (Muster Hall)");
        var body = HeroBody.Create(root.transform, new HeroLook { name = Heroes[hero].name }, HeroLayer, true);
        var head = slots[hero]?.Runes.Socketed(0); var shaft = slots[hero]?.Runes.Socketed(1);
        Dress(body, hero, looks[hero], head, shaft);
        Idle(body, hero);
        if (hero == 0 && body.Held && (head != null || shaft != null) &&
            RuneBladeGlow.Blade.Measure(body.Held, body.rightHand.position, out var shape))
        {
            blade = body.Held.AddComponent<RuneBladeGlow>();
            blade.SetPreviewBlade(body.Held, shape); blade.SetRunes(head, shaft, RuneBladeGlow.Change.Preview, 0);
        }
        body.SetLayer(HeroLayer);
        bodies[hero] = body;
        Place(hero);
        // The Sorcerer holds a small fire over his open left hand, here in the hall only (never in battle).
        if (hero == 1 && stage) handFire = stage.AttachHandFire(body.animator.GetBoneTransform(HumanBodyBones.LeftHand));
    }

    /// Dressed as GM.DressBody does in battle: the Knight's look with the two-hand seat, the Sorcerer's look and staff.
    internal static void Dress(HeroBody body, int hero, int look, DomainRune head, DomainRune shaft)
    {
        if (hero == 0)
        {
            if (!KnightLooks.Dress(body, look) && body.WeaponOf != "sword_G") body.ApplyWeapon("sword_G", -1, null);
            body.SetHeld(KnightLooks.HeldLength, true);
        }
        else
        {
            body.DressSorcerer(look, head, shaft);
            HeroBody.AnimateStaffPreview(body.Held);
        }
    }

    /// The battle idle as Hero.Init builds it: k_idle on the whole body and the hero's upper-body idle (Hero.UpperMask:
    /// body, arms, fingers) on top, here at full weight while standing. The grip and finger curl run in LateUpdate.
    internal static void Idle(HeroBody body, int hero)
    {
        var anim = body.anim;
        anim.InitDirectional(Library.AnimClip("k_idle"), null, 1.9f, null, null, null);
        anim.SetUpperLayer(Library.AnimClip(hero == 0 ? "l_idle" : "s_idle_cast"), Hero.UpperMask(), 1f);
        anim.UpperWhenStanding = true;
        var grip = body.animator.GetComponent<HandGrip>();
        if (grip) { grip.right = 1f; grip.left = hero == 0 ? 1f : 0f; }
        if (hero == 0 && body.TryGetComponent<TwoHandGrip>(out var two) && two.enabled) two.weight = 1f;
    }

    /// The heroes never move: each keeps his own mark on the floor line.
    void Place(int hero)
    {
        var mark = stage ? stage.spot[hero] : null;
        var root = bodies[hero].transform.parent;
        if (mark) root.SetPositionAndRotation(mark.position, mark.rotation);
        else root.SetPositionAndRotation(new Vector3(hero == 0 ? 0 : 2.5f, 0, 0), Quaternion.Euler(0, hero == 0 ? 172 : 190, 0));
    }

    /// Light for t (0 = the Knight-Marshal chosen, 1 = the Sorcerer); the camera holds its one wide pose.
    void Stage(float t)
    {
        stage?.Apply(t);
        if (!cam || !stage || !stage.cameraPose[0]) return;
        var rig = cam.transform.parent ? cam.transform.parent : cam.transform;
        cam.transform.localPosition = Vector3.zero; cam.transform.localRotation = Quaternion.identity;
        rig.SetPositionAndRotation(stage.cameraPose[0].position, stage.cameraPose[0].rotation);
        cam.fieldOfView = stage.fieldOfView;
        cam.nearClipPlane = .1f; cam.farClipPlane = 80f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.02f, .014f, .011f);
    }

    /// Choose a hero: the key spotlight glides to him (about half a second, eased; a new choice mid-glide retargets from
    /// where the light is), the fire beside him flares, and the panels fade out and in. The camera does not move.
    internal void Choose(int hero)
    {
        hero = Mathf.Clamp(hero, 0, 1);
        if (hero == chosen || confirmation || leaving) return;
        GMAudioButton.Click();
        chosen = hero;
        stage?.Flare(hero);
        Build(true);
    }

    internal void SetLook(int look)
    {
        if (look < 0 || look >= LookCount || look > Unlocked(wins[chosen]) || look == looks[chosen] || leaving || confirmation) return;
        GMAudioButton.Click();
        looks[chosen] = look;
        // An owned look is worn on the hero's slot at once (main's hero select saved it the same way).
        var slot = slots[chosen];
        if (slot != null && slot.KnightLookIndex != look && look <= KnightLooks.UnlockedIndex(slot.LordWins))
        {
            slot.WearLook(look);
            onWear?.Invoke(slot);
        }
        MakeBody(chosen);
        Build(true);
    }

    // ------------------------------------------------------------------ busts for the look row and the hero strip

    IEnumerator RenderBust(int hero, int look)
    {
        var holder = new GameObject("Muster Hall bust");
        holder.transform.SetPositionAndRotation(new Vector3(-4000, 0, -4000), Quaternion.Euler(0, 180f + 14f, 0));
        var stageRoot = new GameObject("Bust stage").transform;
        stageRoot.position = holder.transform.position;
        Camera bustCam = null;
        var rt = new RenderTexture(BustSize, BustSize, 24, RenderTextureFormat.ARGB32) { name = $"Bust {hero}.{look}", antiAliasing = 4 };
        rt.Create();
        busts[hero, look] = rt;
        try
        {
            var body = HeroBody.Create(holder.transform, new HeroLook(), HeroLayer, true);
            Dress(body, hero, look, null, null);
            Idle(body, hero);
            body.SetLayer(HeroLayer);
            BustLight(stageRoot, new Vector3(-.9f, 2.2f, -1.4f), new Color32(255, 214, 168, 255), 9f, 5f);
            BustLight(stageRoot, new Vector3(1.2f, 2.3f, 1.2f), new Color32(150, 170, 210, 255), 6f, 4f);
            yield return null;   // animation, grip and finger curl run once
            yield return null;
            var headBone = body.animator.GetBoneTransform(HumanBodyBones.Head);
            Vector3 aim = headBone.position + Vector3.down * .16f;
            var camGo = new GameObject("Bust camera");
            camGo.transform.SetParent(stageRoot, false);
            bustCam = camGo.AddComponent<Camera>();
            bustCam.fieldOfView = 24; bustCam.nearClipPlane = .05f; bustCam.farClipPlane = 20;
            bustCam.clearFlags = CameraClearFlags.SolidColor; bustCam.backgroundColor = new Color32(33, 25, 19, 255);
            bustCam.cullingMask = 1 << HeroLayer;
            bustCam.allowHDR = false;
            var data = bustCam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            bustCam.transform.position = aim + new Vector3(.25f, .06f, -1.75f);
            bustCam.transform.LookAt(aim);
            bustCam.targetTexture = rt;
            yield return new WaitForEndOfFrame();
            bustCam.enabled = false;
            bustCam.targetTexture = null;
        }
        finally
        {
            if (bustCam) bustCam.targetTexture = null;
            Destroy(holder); Destroy(stageRoot.gameObject);
        }
    }

    static void BustLight(Transform parent, Vector3 local, Color c, float intensity, float range)
    {
        var g = new GameObject("Bust light");
        g.transform.SetParent(parent, false); g.transform.localPosition = local;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
        l.cullingMask = 1 << HeroLayer;
    }

    // ------------------------------------------------------------------ panels (the game's menu style, small)

    // The approved still's layout (1920 x 1080 reference): the right info panel, BEGIN under it, the hero strip.
    const float PanelX = 1494, PanelY = 280, PanelW = 398, PanelH = 638;   // 140 taller than the still: DIFFICULTY
    const float BeginW = 300, BeginH = 50, BeginY = 984;
    const float PlateW = 148, PlateH = 96, PlateGap = 10, StripLabelW = 72, StripY = 974, StripCentre = 1080;
    const float LookW = 372, LookH = 124, LookY = 832, LookTile = 72;

    /// A label at one fixed size (no auto-size), as the approved still sets them.
    TMP_Text Text(Transform parent, string text, float x, float y, float w, float h, float size, Color color,
        bool center = false, bool heading = false)
    {
        var label = style.Label(parent, text, x, y, w, h, size, color, center, heading);
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax = label.fontSizeMin = size;
        return label;
    }

    /// A section caption: bronze label, a gold pip and a rule to the right edge (or to a right-hand label).
    void Cap(RectTransform parent, string text, float x, float y, float width, string right = null)
    {
        var label = Text(parent, text, x, y, width, 26, 17, Bronze);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        float lw = Mathf.Ceil(label.GetPreferredValues(text).x) + 4;
        GMBuildSheet.TL(label.rectTransform, x, y, lw, 26);
        float rightW = 0;
        if (right != null)
        {
            var r = Text(parent, right, x, y, width, 26, 16, Muted);
            r.textWrappingMode = TextWrappingModes.NoWrap;
            rightW = Mathf.Ceil(r.GetPreferredValues(right).x) + 4;
            GMBuildSheet.TL(r.rectTransform, x + width - rightW, y, rightW, 26);
            rightW += 10;
        }
        float start = x + lw + 10;
        style.Dress(parent, GMMenuDressingArt.Piece.Pip, start, y + 8, 10, 10, Gold);
        float end = x + width - rightW;
        if (end - start > 30) style.Rule(parent, start + 16, y + 11, end - start - 16, 5);
    }

    /// Rebuilds the panels for the chosen hero. With fade, the old panels fade out (0.15 s), then the new fade in (0.2 s).
    void Build(bool fade)
    {
        if (screen)
        {
            var old = screen.GetComponent<CanvasGroup>();
            old.interactable = false; old.blocksRaycasts = false;
            screen.name = "Muster Hall screen (old)";
            if (fade) fading.Add((screen, old));
            else { screen.gameObject.SetActive(false); Destroy(screen.gameObject); }
        }
        if (!fade) { foreach (var f in fading) if (f.rect) Destroy(f.rect.gameObject); fading.Clear(); }
        confirmation = null;
        screen = Node(transform, "Muster Hall screen", 0, 0, 1920, 1080);
        var group = screen.gameObject.AddComponent<CanvasGroup>();
        group.alpha = fade ? 0f : 1f;
        screen.anchorMin = screen.anchorMax = screen.pivot = new Vector2(.5f, .5f); screen.anchoredPosition = Vector2.zero;
        FitMenu(screen, canvas);
        var cat = SorcererCatalogue.Current;
        var hero = Heroes[chosen];
        var slot = slots[chosen];

        // BACK, top left: the game's iron button, small.
        var backButton = style.Button(screen, "BACK", 28, 26, 138, () => back?.Invoke(), 44, icon: GMMenuDressingArt.Piece.Back);
        StockArt(backButton, null);
        FixCaption(backButton, 18);

        // Right: the one info panel.
        const float pw = PanelW;
        var panel = style.Panel(screen, "Hero panel", PanelX, PanelY, pw, PanelH, Iron);
        var banner = Node(panel, "Name banner", 14, 14, pw - 28, 48);
        if (cat) Layer(banner, cat.cardIcons[4], IronTrim);
        Text(banner, hero.name.ToUpperInvariant(), 10, 0, pw - 48, 48, 30, Parchment, true, true);
        Text(panel, hero.line, 22, 68, pw - 44, 50, 19, Parchment);
        style.Rule(panel, 22, 124, pw - 44, 5);
        void Row(string label, string value, Sprite icon, float y)
        {
            Text(panel, label, 22, y, 110, 30, 17, Muted);
            float x = 136;
            if (icon) { Picture(panel, icon, x, y + 3, 24, 24, Bronze); x += 32; }
            Text(panel, value, x, y, pw - 22 - x, 30, 19, Parchment);
        }
        Row("LIFE", hero.life.ToString(), null, 134);
        Row("WEAPON", chosen == 1 ? "Staff" : "Greatsword", cat ? cat.cardIcons[chosen] : null, 166);
        Row("ATTACK", BuildData.Skill(hero.attackId)?.name ?? "", cat ? cat.cardIcons[2 + chosen] : null, 198);
        Cap(panel, "FIRST SKILL", 22, 240, pw - 54, "Domain");
        Text(panel, "You pick one by level 5:", 22, 268, pw - 44, 26, 18, Muted);
        var crowd = hero.Crowd.Select(id => BuildData.Skills.FirstOrDefault(s => s.id == id)).Where(s => s != null).Take(4).ToArray();
        for (int i = 0; i < crowd.Length; i++)
        {
            float y = 298 + i * 28;
            style.Dress(panel, GMMenuDressingArt.Piece.Pip, 26, y + 9, 10, 10, Gold);
            Text(panel, crowd[i].name, 44, y, 220, 28, 19, Parchment);
            Text(panel, crowd[i].domain.ToString(), pw - 32 - 90, y, 90, 28, 17, Muted).alignment = TextAlignmentOptions.MidlineRight;   // Domains stay neutral text
        }
        Cap(panel, "RUNES", 22, 418, pw - 44);
        for (int j = 0; j < RuneBook.SocketCount; j++)
        {
            var rune = slot?.Runes.Socketed(j);
            var socket = Node(panel, "Socket " + (j + 1), 24 + 50 * j, 446, 38, 38);
            style.Socket(socket, 0, 0, 38, null, Bronze);
            if (rune != null)
                Picture(socket, style.Art.Stone(Array.IndexOf(Domains, rune.Domain)), 8, 8, 22, 22, Color.white);
            Hit(socket);
            string title = rune?.Name ?? "Empty socket";
            string text = rune != null ? rune.Line : "Socket a rune on the march.";
            Hook(socket, EventTriggerType.PointerEnter, _ => ShowTip(socket, title, text));
            Hook(socket, EventTriggerType.PointerExit, _ => HideTip());
        }

        // DIFFICULTY (main's Night / Storm): Storm opens once the Pale Regent has fallen; a running campaign keeps its own.
        Cap(panel, "DIFFICULTY", 22, 500, pw - 44);
        float tw = (pw - 44 - 10) / 2;
        nightButton = style.Button(panel, "Night", 22, 530, tw, () => ChooseTier(1), 44, tab: true, compact: true);
        stormButton = style.Button(panel, "Storm", 22 + tw + 10, 530, tw, () => ChooseTier(2), 44, tab: true, compact: true);
        StockArt(nightButton, null); StockArt(stormButton, null);
        FixCaption(nightButton, 18); FixCaption(stormButton, 18);
        if (slot?.StormOpen != true)
            style.Dress((RectTransform)stormButton.transform, GMMenuDressingArt.Piece.Lock, 14, 12, 20, 20, Parchment);
        tierLine = Text(panel, "", 22, 580, pw - 44, 50, 16, Parchment);
        RefreshTier();

        // BEGIN / CONTINUE under the info panel: the game's iron button (Synty DarkFantasyMenus Basic_01, shipped
        // colours; red is for elites, captains, bosses and Lords) with the game's gold selection brackets.
        bool continuing = slot?.CanContinue == true;
        float bx = PanelX + (pw - BeginW) / 2;
        var begin = style.Button(screen, continuing ? "START ANEW" : "BEGIN", bx, BeginY, BeginW, PrimaryAction, BeginH);
        begin.SetPicked(true);
        StockArt(begin, null);
        FixCaption(begin, 22);
        var mark = style.SelectionMark(screen, BeginW, BeginH, false);
        if (mark) mark.Follow((RectTransform)begin.transform);
        if (continuing)
        {
            Text(screen, $"Battle {Mathf.Clamp((slot.march?.cleared ?? slot.taken) + 1, 1, 9)} of 9 · Level {slot.build.level}",
                PanelX, PanelY + PanelH + 14, pw, 30, 18, Parchment, true);
            var resume = style.Button(screen, "CONTINUE", 1308, BeginY + 3, 176, () => Select(chosen, false), 44);
            StockArt(resume, null);
            FixCaption(resume, 18);
        }

        // Bottom: the hero strip, one portrait plate per hero (room for more heroes later; it widens to the left).
        int n = Heroes.Length;
        float stripW = StripLabelW + n * PlateW + (n - 1) * PlateGap;
        float sx = Mathf.Clamp(StripCentre - stripW / 2, 24, (continuing ? 1296 : bx - 40) - stripW - 10);
        var strip = style.Panel(screen, "Heroes", sx - 12, StripY - 8, stripW + 22, PlateH + 16, Iron);
        Text(strip, "HERO", 22, 8 + 36, StripLabelW - 12, 28, 17, Bronze);
        for (int i = 0; i < n; i++) Plate(strip, i, 12 + StripLabelW + i * (PlateW + PlateGap), 8);

        // The look row, under the chosen hero.
        LookRow();

        // A small hover card for runes and looks.
        tip = style.Panel(screen, "Tip", 0, 0, 380, 112, Iron);
        tipTitle = Text(tip, "", 20, 10, 340, 40, 20, Gold);
        tipBody = Text(tip, "", 20, 52, 340, 50, 17, Parchment);
        tip.gameObject.SetActive(false);
        foreach (var g in tip.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        GMAudioButton.Bind(screen);
    }

    static void FixCaption(GMMenuButton button, float size)
    {
        var c = button.Caption;
        if (!c) return;
        c.enableAutoSizing = false;
        c.fontSize = c.fontSizeMax = c.fontSizeMin = size;
    }

    /// One hero's portrait plate on the strip: his bust in the look he wears, his name; the chosen one in gold.
    void Plate(RectTransform strip, int index, float x, float y)
    {
        bool on = index == chosen;
        var plate = Node(strip, Heroes[index].name, x, y, PlateW, PlateH);
        style.Bar(plate, on ? Gold : IronTrim, Iron).color = on ? Gold : IronTrim;
        const float b = 62;
        var frame = Node(plate, "Bust frame", (PlateW - b) / 2, 8, b, b);
        Picture(frame, style.Art.recess, 0, 0, b, b, Recess).preserveAspect = false;
        if (busts[index, looks[index]])
        {
            var img = Node(frame, "Bust", 4, 4, b - 8, b - 8).gameObject.AddComponent<RawImage>();
            img.texture = busts[index, looks[index]]; img.raycastTarget = false;
        }
        Text(plate, Heroes[index].name, 6, 70, PlateW - 12, 24, 16, on ? Gold : Parchment, true);
        if (on)
        {
            var mark = style.SelectionMark(strip, PlateW, PlateH, false);
            if (mark) mark.Follow(plate);
        }
        Hit(plate);
        Hook(plate, EventTriggerType.PointerClick, _ => Choose(index));
    }

    /// The chosen hero's centre on the 1920 x 1080 reference (the camera never moves, so this is stable).
    float HeroScreenX(int hero)
    {
        var body = bodies[hero];
        if (!body || !cam) return hero == 0 ? 640 : 1274;
        var v = cam.WorldToViewportPoint(body.transform.parent.position + Vector3.up * .9f);
        return v.x * 1920f;
    }

    void LookRow()
    {
        float x = Mathf.Clamp(HeroScreenX(chosen) - LookW / 2, 24, PanelX - LookW - 24);
        var row = style.Panel(screen, "Looks", x, LookY, LookW, LookH, Iron);
        const float left = 22;
        Text(row, "LOOK", left, 8, 60, 26, 17, Bronze);
        Text(row, LookName(chosen, looks[chosen]), left + 58, 8, LookW - left - 70, 26, 19, Parchment);
        int open = Unlocked(wins[chosen]);
        for (int i = 0; i < LookCount; i++)
        {
            int index = i;
            float fx = left + i * (LookTile + 8);
            var frame = Node(row, "Look " + i, fx, 38, LookTile, LookTile);
            bool unlocked = i <= open;
            Picture(frame, style.Art.recess, 0, 0, LookTile, LookTile, Recess).preserveAspect = false;
            if (busts[chosen, i])
            {
                var img = Node(frame, "Bust", 4, 4, LookTile - 8, LookTile - 8).gameObject.AddComponent<RawImage>();
                img.texture = busts[chosen, i]; img.raycastTarget = false;
                // A locked look: the real bust, lit low but readable.
                img.color = unlocked ? Color.white : new Color(.42f, .40f, .38f, 1f);
            }
            // GMMenuStyle.SpriteInk keeps pack plates white; the edge colour goes on the image itself so the gold reads.
            style.Edge(frame, Gold).color = i == looks[chosen] ? Gold : unlocked ? IronTrim : Empty;
            Hit(frame);
            if (unlocked) Hook(frame, EventTriggerType.PointerClick, _ => SetLook(index));
            Hook(frame, EventTriggerType.PointerEnter, _ => ShowTip(frame, LookName(chosen, index),
                unlocked ? (index == looks[chosen] ? "Worn now." : "Click to wear it.") : $"Beat {KnightLooks.WinsForIndex(index)} Lords to open it."));
            Hook(frame, EventTriggerType.PointerExit, _ => HideTip());
            if (!unlocked)
            {
                style.Dress(frame, GMMenuDressingArt.Piece.Lock, (LookTile - 20) / 2, 5, 20, 20, Parchment);
                Text(frame, $"Beat {KnightLooks.WinsForIndex(i)} Lords", 10, 26, LookTile - 20, LookTile - 30, 16, Parchment, true);
            }
        }
    }

    /// The Synty button prefab's own plates, laid straight onto the button: inside this screen the prefab's nested
    /// containers collapse to a few pixels (seen in the player), so its images are moved up one level with the same
    /// anchors at the half scale GMMenuStyle uses. Shipped sprites and colours; the primary frame takes the gold edge.
    static void StockArt(GMMenuButton button, Color? frame)
    {
        var rect = (RectTransform)button.transform;
        var stock = rect.childCount > 0 ? rect.GetComponentInChildren<Animator>(true) : null;
        if (!stock) return;
        int at = 0;
        foreach (var image in stock.GetComponentsInChildren<Image>(true).Where(im => im.sprite && im.name.StartsWith("SPR_")).ToArray())
        {
            var t = image.rectTransform;
            Vector2 aMin = t.anchorMin, aMax = t.anchorMax, size = t.sizeDelta, pos = t.anchoredPosition, pivot = t.pivot;
            Vector3 scale = t.localScale;
            t.SetParent(rect, false);
            t.SetSiblingIndex(at++);
            t.anchorMin = aMin; t.anchorMax = aMax; t.pivot = pivot; t.localScale = scale;
            t.sizeDelta = size * .5f; t.anchoredPosition = pos * .5f;
            if (image.type == Image.Type.Sliced) image.pixelsPerUnitMultiplier *= 2f;
            if (frame.HasValue && image.name.StartsWith("SPR_Frame")) image.color = frame.Value;
            image.raycastTarget = false;
        }
    }

    internal static string LookName(int hero, int look)
    {
        var cat = SorcererCatalogue.Current;
        return hero == 1 ? (cat && cat.looks != null && look < cat.looks.Length ? cat.looks[look].name : "Sorcerer") : KnightLooks.NameOf(look);
    }

    void ShowTip(RectTransform anchor, string title, string body)
    {
        if (!tip) return;
        tipTitle.text = title; tipBody.text = body;
        var corners = new Vector3[4];
        anchor.GetWorldCorners(corners);
        tip.gameObject.SetActive(true);
        tip.SetAsLastSibling();
        // Above the hovered control, kept on screen.
        Vector3 local = screen.InverseTransformPoint(corners[1]);
        float x = Mathf.Clamp(local.x + 960, 10, 1920 - 390), y = Mathf.Clamp(540 - local.y - 120, 10, 1080 - 122);
        GMBuildSheet.TL(tip, x, y, 380, 112);
    }

    void HideTip() { if (tip) tip.gameObject.SetActive(false); }

    void PrimaryAction()
    {
        if (slots[chosen]?.CanContinue == true) Confirm(chosen);
        else Select(chosen, false);
    }

    void Confirm(int i)
    {
        if (confirmation || leaving) return;
        HideTip();
        var slot = slots[i];
        int newTier = tiers[i];
        var dialog = style.Dialog(screen, "START ANEW", $"This ends the {Heroes[i].name}’s campaign at battle {Mathf.Clamp((slot.march?.cleared ?? slot.taken) + 1, 1, 9)}. His looks are kept. His runes are lost.", out confirmation, slot.StormOpen ? 174 : 80);
        float footer = 314;
        if (slot.StormOpen)
        {
            style.CaptionPip(dialog, "DIFFICULTY", 54, 337, 652);
            GMMenuButton night = null, storm = null;
            night = style.Button(dialog, "Night", 54, 377, 314, () => Pick(1), 44, tab: true, compact: true);
            storm = style.Button(dialog, "Storm", 392, 377, 314, () => Pick(2), 44, tab: true, compact: true);
            StockArt(night, null); StockArt(storm, null);
            Pick(newTier);
            footer = 452;

            void Pick(int tier)
            {
                newTier = tier;
                night.SetPicked(tier == 1);
                storm.SetPicked(tier == 2);
            }
        }
        var end = style.Button(dialog, "END IT AND START ANEW", 32, footer, 432, () => Select(i, true, newTier), 64, true);
        confirmation.SetAsLastSibling();
        StockArt(end, null);
        StockArt(style.Button(dialog, "KEEP IT", 480, footer, 244, Cancel, 64), null);
        GMAudioButton.Bind(confirmation);
    }

    void Cancel() { if (confirmation) Destroy(confirmation.gameObject); confirmation = null; }

    /// Night (1) or Storm (2) for the chosen hero's next campaign; locked while his campaign runs or before Storm opens.
    internal void ChooseTier(int tier)
    {
        var slot = slots[chosen];
        if (leaving || confirmation || slot?.CanContinue == true || (tier == 2 && slot?.StormOpen != true) || tiers[chosen] == tier) return;
        GMAudioButton.Click();
        tiers[chosen] = tier;
        RefreshTier();
    }

    void RefreshTier()
    {
        if (!nightButton) return;
        var slot = slots[chosen];
        bool running = slot?.CanContinue == true, open = slot?.StormOpen == true;
        int tier = tiers[chosen];
        nightButton.interactable = !running || tier == 1;
        stormButton.interactable = open && (!running || tier == 2);
        nightButton.SetPicked(tier == 1);
        stormButton.SetPicked(tier == 2);
        tierLine.text = running ? $"This campaign: {(tier == 2 ? "Storm" : "Night")}" :
            !open ? "Defeat the Pale Regent to open the Storm." : tier == 1 ? "Storm: the Regent has fallen" :
            "Tougher foes. More elite battles. A captain in every last wave.";
    }

    /// BEGIN / CONTINUE (fresh = false) or START ANEW (fresh = true) with the chosen look and difficulty.
    internal void Select(int hero, bool fresh) => Select(hero, fresh, tiers[hero]);

    void Select(int hero, bool fresh, int tier)
    {
        if (leaving) return;
        leaving = true;
        start?.Invoke(Heroes[hero].id, fresh, looks[hero], Mathf.Clamp(tier, 1, 2));
    }

    // ------------------------------------------------------------------ input

    protected void Update()
    {
        if (!canvas || Time.frameCount == openedFrame || leaving) return;
        var kb = Keyboard.current; var pad = Gamepad.current; var mouse = Mouse.current;
        if (kb?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
        { if (confirmation) Cancel(); else back?.Invoke(); return; }
        if (confirmation || !Ready) return;
        if (kb?.digit1Key.wasPressedThisFrame == true || kb?.numpad1Key.wasPressedThisFrame == true || kb?.leftArrowKey.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true) Choose(0);
        else if (kb?.digit2Key.wasPressedThisFrame == true || kb?.numpad2Key.wasPressedThisFrame == true || kb?.rightArrowKey.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true) Choose(1);
        else if ((kb?.enterKey.wasPressedThisFrame == true || kb?.numpadEnterKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)) PrimaryAction();
        // A click on the other hero standing in the room chooses him.
        else if (mouse != null && mouse.leftButton.wasPressedThisFrame && !(EventSystem.current && EventSystem.current.IsPointerOverGameObject()))
        {
            int other = 1 - chosen;
            if (ScreenRect(other).Contains(mouse.position.ReadValue())) Choose(other);
        }
    }

    /// The hero's on-screen box (pixels), from his renderers.
    internal Rect ScreenRect(int hero)
    {
        var body = bodies[hero];
        if (!body || !cam) return Rect.zero;
        bool any = false; var b = new Bounds();
        foreach (var r in body.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!r.enabled) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any) return Rect.zero;
        Vector2 min = new(float.MaxValue, float.MaxValue), max = new(float.MinValue, float.MinValue);
        for (int i = 0; i < 8; i++)
        {
            var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector2 p = cam.WorldToScreenPoint(c);
            min = Vector2.Min(min, p); max = Vector2.Max(max, p);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    protected void LateUpdate()
    {
        // The light eases toward the chosen hero (SmoothDamp keeps the motion smooth when retargeted; ~0.45 s).
        lightT = Mathf.SmoothDamp(lightT, chosen, ref lightV, .16f, Mathf.Infinity, Time.unscaledDeltaTime);
        if (Mathf.Abs(lightT - chosen) < .0005f && Mathf.Abs(lightV) < .001f) { lightT = chosen; lightV = 0; }
        Stage(lightT);
        // Panels: the old ones fade out first (0.15 s), then the new ones fade in (0.2 s); text never overlaps.
        if (screen && screen.TryGetComponent<CanvasGroup>(out var now) && now.alpha < 1f)
        {
            bool oldShowing = false;
            foreach (var f in fading)
                if (f.rect && f.group)
                {
                    f.group.alpha = Mathf.MoveTowards(f.group.alpha, 0f, Time.unscaledDeltaTime / .15f);
                    oldShowing |= f.group.alpha > 0f;
                }
            if (!oldShowing)
            {
                foreach (var f in fading) if (f.rect) Destroy(f.rect.gameObject);
                fading.Clear();
                now.alpha = Mathf.MoveTowards(now.alpha, 1f, Time.unscaledDeltaTime / .2f);
            }
        }
        if (blade && cam) blade.Draw(cam);
        var cat = SorcererCatalogue.Current;
        if (bodies[1] && cat) bodies[1].SeatStaff(cat.looks[looks[1]]);
        if (handFire && bodies[1] && stage) stage.HoldHandFire(handFire.transform, bodies[1].animator.GetBoneTransform(HumanBodyBones.LeftHand));
    }

    internal void VerifyTextFit()
    {
        Canvas.ForceUpdateCanvases();
        foreach (var label in screen.GetComponentsInChildren<TMP_Text>())
        {
            if (string.IsNullOrEmpty(label.text)) continue;
            label.ForceMeshUpdate();
            var size = label.rectTransform.rect.size;
            var bounds = label.textBounds.size;
            if (bounds.x > size.x + 2 || bounds.y > size.y + 2 || label.isTextTruncated)
                throw new InvalidOperationException($"Muster Hall text exceeds its box at {Screen.width}x{Screen.height}: {label.text}");
        }
    }

    internal string Describe() =>
        $"chosen {Heroes[chosen].name}, looks {LookName(0, looks[0])} / {LookName(1, looks[1])}, Lord wins {wins[0]} / {wins[1]}, " +
        $"campaigns {(slots[0]?.CanContinue == true ? "yes" : "no")} / {(slots[1]?.CanContinue == true ? "yes" : "no")}, " +
        $"hand fire {(handFire ? "on" : "off")}, difficulty {(tiers[chosen] == 2 ? "Storm" : "Night")}";

    protected void OnDestroy()
    {
        for (int i = 0; i < 2; i++)
            if (bodies[i]) Destroy(bodies[i].transform.parent.gameObject);
        foreach (var rt in busts) if (rt) { rt.Release(); Destroy(rt); }
    }
}
