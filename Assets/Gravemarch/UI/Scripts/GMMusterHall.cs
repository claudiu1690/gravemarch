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
/// Character select C3 (2026-12-19, "The Two Steps"): the hall's own panels, LOOK row, look busts, hero strip, BEGIN /
/// CONTINUE / START ANEW, difficulty and confirm are gone. The hall is now the scene (room, heroes, light, Dress, Idle,
/// Choose) under two overlays: step 1 HERO (GMHeroStep, canvas 310) and step 2 LOADOUT (GMLoadoutScreen, canvas 320).
/// It wires them: step 1 → step 2 → the `start` callback (MARCH, CONTINUE, END IT AND START ANEW), step 2 Back → step 1,
/// step 1 BACK → the title. The hall reads no keys of its own any more; the steps do.
public class GMMusterHall : MonoBehaviour
{
    /// Deeds + Setups (A1 seam, filled in round A6): the info panel's setup line for a hero ("knight" / "sorcerer") and
    /// his saved slot (null when none). Null or "" draws nothing.
    internal static Func<string, Campaign, string> SetupLine;

    /// Mock Lord wins for both heroes: the hall sandbox exe (2, or -hallwins N: its launch files), or -hallwins N in a
    /// debug player. 0 in a release.
    internal static int MockWins
    {
        get
        {
#if GM_HALL_SANDBOX || GM_DEBUG || UNITY_EDITOR
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-hallwins");
            if (i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int n)) return Mathf.Clamp(n, 0, 9);
#if GM_HALL_SANDBOX
            return 2;
#else
            return 0;
#endif
#else
            return 0;
#endif
        }
    }

    const int LookCount = 4, HeroLayer = 8;
    static readonly HeroDef[] Heroes = { HeroKit.Knight, HeroKit.Sorcerer };
    readonly Campaign[] slots = new Campaign[2];
    readonly int[] wins = new int[2], looks = new int[2];
    readonly HeroBody[] bodies = new HeroBody[2];
    GMMusterHallStage stage;
    Camera cam;
    Canvas canvas, dimCanvas;
    Image dim;
    RuneBladeGlow blade;
    GameObject handFire;
    Action back;
    Action<string, bool, int, int, string> start;   // hero id, fresh, look, difficulty (1 Night, 2 Storm), setup id
    Action<Campaign> onWear;
    readonly int[] tiers = { 1, 1 };
    GMHeroStep heroStep;   // C3: step 1 over the hall
    int chosen, openedFrame;
    bool leaving;
    float lightT, lightV;   // 0 = the Knight-Marshal lit, 1 = the Sorcerer; eased toward `chosen` every frame

    internal bool Ready { get; private set; }
    internal bool Leaving => leaving;
    internal GMHeroStep HeroStep => heroStep;
    internal Campaign SlotOf(int hero) => slots[Mathf.Clamp(hero, 0, 1)];
    internal int Chosen => chosen;
    internal int LookOf(int hero) => looks[hero];
    internal int WinsOf(int hero) => wins[hero];
    internal HeroBody BodyOf(int hero) => bodies[hero];
    internal Camera HallCamera => cam;
    internal GameObject HandFire => handFire;
    internal float LightT => lightT;
    internal static int Unlocked(int lordWins) => KnightLooks.UnlockedIndex(lordWins);

    internal int TierOf(int hero) => tiers[hero];

    internal void Show(Camera camera, Action onBack, Action<string, bool, int, int, string> onStart, Campaign knight, Campaign sorcerer,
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
        lightT = chosen;
        Stage(lightT);
        for (int i = 0; i < 2; i++) MakeBody(i);
        StartCoroutine(Open());
    }

    IEnumerator Open()
    {
        // C3: the heroes take their idle pose behind the black veil (two frames), then step 1 opens over the hall and
        // the veil lifts. (The look busts and the hall's panels left with C3.)
        yield return null;
        yield return null;
        if (leaving) yield break;
        heroStep = GMHeroStep.Open(this, chosen, OpenLoadout, () => back?.Invoke());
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
    /// setupId (A2 seam for A6, B3 fills SetupLooks): a setup whose whole banner is full wears its own look instead.
    internal static void Dress(HeroBody body, int hero, int look, DomainRune head, DomainRune shaft, string setupId = null)
    {
        if (SetupLooks.Resolve(body, hero == 0 ? DeedsCatalogue.Knight : DeedsCatalogue.Sorcerer, setupId, menu: true)) return;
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
    /// where the light is) and the fire beside him flares. The camera does not move. C3: step 1's focus calls this.
    internal void Choose(int hero)
    {
        hero = Mathf.Clamp(hero, 0, 1);
        if (hero == chosen || leaving) return;
        GMAudioButton.Click();
        chosen = hero;
        stage?.Flare(hero);
    }

    internal void SetLook(int look)
    {
        if (look < 0 || look >= LookCount || look > Unlocked(wins[chosen]) || look == looks[chosen] || leaving) return;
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
        heroStep?.Refresh();   // the portraits show the new look (step 1 renders the hall live)
    }

    internal static string LookName(int hero, int look)
    {
        var cat = SorcererCatalogue.Current;
        return hero == 1 ? (cat && cat.looks != null && look < cat.looks.Length ? cat.looks[look].name : "Sorcerer") : KnightLooks.NameOf(look);
    }

    // ------------------------------------------------------------------ C3: step 1 → step 2 → the start callback

    /// Step 1 picked a hero (Enter or a click): step 2 opens for him over the hall, in running mode when his march runs.
    /// MARCH begins a new march with the chosen Loadout, difficulty and look (fresh = false, as BEGIN did: the slot's runes
    /// are kept); CONTINUE is the old CONTINUE (the saved march and its Loadout); END IT AND START ANEW is the old START
    /// ANEW (fresh = true: runes lost, Deeds and looks kept) with the picked Loadout and difficulty. Back → step 1.
    internal void OpenLoadout(int hero)
    {
        if (leaving || GMLoadoutScreen.IsOpen || GMDeedsScreen.IsOpen) return;
        hero = Mathf.Clamp(hero, 0, 1);
        Choose(hero);
        heroStep?.Hide();
        var screen = GMLoadoutScreen.Open(hero, looks[hero], slots[hero],
            (id, tier, look) => Begin(hero, false, tier, look, id),
            () => Begin(hero, false, tiers[hero], looks[hero], null),
            (id, tier, look) => Begin(hero, true, tier, look, id),
            BackToHeroStep, tiers[hero]);
        Debug.Log($"[Hall] step 2 for {Heroes[hero].id} ({(screen ? screen.CurrentMode.ToString() : "not opened")})");
        if (!screen) heroStep?.Show();
    }

    /// Step 2's Back (and the HERO plate): step 1 again, on the same hero.
    void BackToHeroStep()
    {
        if (!this || leaving) return;
        heroStep?.Show();
    }

    void Begin(int hero, bool fresh, int tier, int look, string setupId)
    {
        if (look >= 0 && look < LookCount && look <= Unlocked(wins[hero])) looks[hero] = look;
        Select(hero, fresh, tier, setupId);
    }

    /// Capture only (-herostepmock): a hero's slot held in memory, never saved; step 1 redraws.
    internal void MockSlot(int hero, Campaign slot)
    {
        hero = Mathf.Clamp(hero, 0, 1);
        slots[hero] = slot;
        tiers[hero] = slot?.CanContinue == true ? Mathf.Clamp(slot.Tier, 1, 2) : 1;
        heroStep?.Refresh();
    }

    /// BEGIN / CONTINUE (fresh = false) or START ANEW (fresh = true) with the chosen look and difficulty (tests and bots).
    internal void Select(int hero, bool fresh) => Select(hero, fresh, tiers[hero]);

    void Select(int hero, bool fresh, int tier, string setupId = null)
    {
        if (leaving) return;
        leaving = true;
        start?.Invoke(Heroes[hero].id, fresh, looks[hero], Mathf.Clamp(tier, 1, 2), setupId);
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
        if (blade && cam) blade.Draw(cam);
        var cat = SorcererCatalogue.Current;
        if (bodies[1] && cat) bodies[1].SeatStaff(cat.looks[looks[1]]);
        if (handFire && bodies[1] && stage) stage.HoldHandFire(handFire.transform, bodies[1].animator.GetBoneTransform(HumanBodyBones.LeftHand));
    }

    /// C3: the hall draws no words of its own; this checks step 1's.
    internal void VerifyTextFit()
    {
        var root = heroStep ? heroStep.ScreenRoot : null;
        if (!root) return;
        Canvas.ForceUpdateCanvases();
        foreach (var label in root.GetComponentsInChildren<TMP_Text>())
        {
            if (string.IsNullOrEmpty(label.text)) continue;
            label.ForceMeshUpdate();
            var size = label.rectTransform.rect.size;
            var bounds = label.textBounds.size;
            if (bounds.x > size.x + 2 || bounds.y > size.y + 2 || label.isTextTruncated)
                throw new InvalidOperationException($"Hero step text exceeds its box at {Screen.width}x{Screen.height}: {label.text}");
        }
    }

    internal string Describe() =>
        $"chosen {Heroes[chosen].name}, looks {LookName(0, looks[0])} / {LookName(1, looks[1])}, Lord wins {wins[0]} / {wins[1]}, " +
        $"campaigns {(slots[0]?.CanContinue == true ? "yes" : "no")} / {(slots[1]?.CanContinue == true ? "yes" : "no")}, " +
        $"hand fire {(handFire ? "on" : "off")}, difficulty {(tiers[chosen] == 2 ? "Storm" : "Night")}";

    protected void OnDestroy()
    {
        // The steps stay up under the travel cover until the hall goes.
        if (GMLoadoutScreen.Current) Destroy(GMLoadoutScreen.Current.gameObject);
        if (heroStep) Destroy(heroStep.gameObject);
        for (int i = 0; i < 2; i++)
            if (bodies[i]) Destroy(bodies[i].transform.parent.gameObject);
    }
}
