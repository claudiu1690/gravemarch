using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuDressingArt;
using static GMMenuStyle;

/// Gravemarch UI (round 31, owner note 17): "Choose your Sigil". Killing a Lord while carrying a different Sigil opens
/// this panel: both Sigils side by side (icon, name, what each does now) and two buttons, "Take <new>" and
/// "Keep <yours>". Nothing changes until a button is pressed; Core pauses the battle while it is open.
/// Core A's data is read by name, so the UI builds before and after it lands:
///   GameState.SigilChoiceOpen (bool), GameState.SigilOfferId (string), GameState.SigilCurrentId (string),
///   GameRequests.ResolveSigilChoice (Action&lt;bool&gt;: true = take the new one; an Action&lt;string&gt; with the id to carry also works).
/// Optional, read if present: GameState.SigilOfferName / SigilCurrentName / SigilOfferLine / SigilCurrentLine.
public class GMSigilChoice : MonoBehaviour
{
    public GameObject panel;
    public Image offerIcon, currentIcon, offerRing, currentRing;
    public TMP_Text offerName, currentName, offerLine, currentLine, offerTag, currentTag;
    public Button take, keep;
    public TMP_Text takeLabel, keepLabel;

    /// Test only (-uisigil): shows the panel with these ids when Core's fields are missing. Never set in play.
    public static bool TestOpen; public static string TestOffer = "frost", TestCurrent = "bone";
    public static string LastResolve = "";
    public static bool IsOpen => Open;
    bool wired;
    int opened;
    Image currentGlow, offerGlow;

    static bool Open => Field(typeof(GameState), "SigilChoiceOpen") != null ? Get(typeof(GameState), "SigilChoiceOpen", false) : TestOpen;
    static string OfferId => Field(typeof(GameState), "SigilOfferId") != null ? Get(typeof(GameState), "SigilOfferId", "") : TestOffer;
    static string CurrentId => Field(typeof(GameState), "SigilCurrentId") != null ? Get(typeof(GameState), "SigilCurrentId", "") : TestCurrent;
    /// True once Core A's fields are in the contract.
    public static bool CoreDataPresent => Field(typeof(GameState), "SigilChoiceOpen") != null && Field(typeof(GameRequests), "ResolveSigilChoice") != null;

    void Awake() { Wire(); }

    void BuildIronDialog(GMUIRoot root)
    {
        if (panel) panel.SetActive(false);
        var style = new GMMenuStyle(root);
        var window = style.DressedMedium(transform, root.canvas, "CHOOSE YOUR SIGIL", 365, 568, Piece.Sigil,
            foot: false, width: 1020, corners: 56);
        panel = window.parent.gameObject;
        var current = style.Panel(window, "Current sigil", 54, 128, 446, 314);
        var offered = style.Panel(window, "Offered sigil", 520, 128, 446, 314);
        BuildSigil(current, "CURRENT SIGIL", out currentIcon, out currentRing, out currentName, out currentLine, out currentGlow);
        BuildSigil(offered, "LORD'S SIGIL", out offerIcon, out offerRing, out offerName, out offerLine, out offerGlow);
        offerTag = currentTag = null;
        keep = style.DressedAction(window, "KEEP", 112, 487, 330, () => { }, Piece.Lock, primary: true);
        take = style.DressedAction(window, "TAKE", 578, 487, 330, () => { }, Piece.Hand);
        keepLabel = keep.GetComponentInChildren<TMP_Text>();
        takeLabel = take.GetComponentInChildren<TMP_Text>();
        Navigate(keep, null, take, null, null);
        Navigate(take, keep, null, null, null);
        panel.SetActive(false);
        Gravemarch.Core.GMAudioButton.Bind(panel.transform);

        void BuildSigil(RectTransform card, string title, out Image icon, out Image ring, out TMP_Text name, out TMP_Text line,
            out Image glow)
        {
            style.PanelCap(card);
            style.Title(card, title, 28, 16, 233, 69, PanelTitleSize);
            Picture(card, style.Art.recess, 36, 96, 72, 72, Recess);
            glow = style.Dress(card, Piece.Glow, 22, 82, 100, 100, Color.clear, finish: Finish.Additive);
            icon = style.NeutralPicture(card, null, 50, 110, 44, Parchment);
            icon.preserveAspect = true;
            ring = Picture(card, style.Art.socket, 36, 96, 72, 72, IronTrim);
            name = style.Label(card, "", 124, 96, 286, 72, name: "Sigil name");
            line = style.Label(card, "", 36, 177, 374, 122, name: "Sigil effect");
        }
    }

    void Wire()
    {
        if (wired) return; wired = true;
        var root = GetComponentInParent<GMUIRoot>();
        if (Application.isPlaying && root) BuildIronDialog(root);
        if (take) take.onClick.AddListener(() => Resolve(true));
        if (keep) keep.onClick.AddListener(() => Resolve(false));
    }

    void Update()
    {
        bool open = Open && !string.IsNullOrEmpty(OfferId);
        if (panel && panel.activeSelf != open)
        {
            panel.SetActive(open);
            if (open) { opened = Time.frameCount; keep.Select(); }
        }
        if (!open) return;
        string o = OfferId, c = CurrentId;
        Fill(o, offerIcon, offerRing, offerName, offerLine, offerGlow, "SigilOffer");
        Fill(c, currentIcon, currentRing, currentName, currentLine, currentGlow, "SigilCurrent");
        if (offerTag) offerTag.text = "THE FALLEN LORD'S SIGIL";
        if (currentTag) currentTag.text = "THE SIGIL YOU CARRY";
        PutCaption(take, takeLabel, ("Take " + Name(o, "SigilOffer")).ToUpperInvariant());
        PutCaption(keep, keepLabel, ("Keep " + Name(c, "SigilCurrent")).ToUpperInvariant());
    }

    static void PutCaption(Button button, TMP_Text label, string caption)
    {
        if (!label || label.text == caption) return;
        if (button is GMMenuButton dressed) dressed.SetCaption(caption);
        else label.text = caption;
    }

    internal void KeepFromCancel()
    {
        if (panel && panel.activeSelf && Time.frameCount > opened) Resolve(false);
    }

    // the panel takes the mouse while it is open, whatever Core's cursor rule says this frame
    void LateUpdate()
    {
        if (!panel || !panel.activeSelf) return;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }

    static void Fill(string id, Image icon, Image ring, TMP_Text name, TMP_Text line, Image glow, string prefix)
    {
        var d = DomainOf(id); var col = DomainInk(d);
        if (icon) { icon.sprite = GMUIStyle.DomainIcon(d); icon.color = SpriteInk(icon.sprite, col); }
        if (ring) ring.color = Color.white;
        if (glow) glow.color = WithAlpha(col, .18f);
        if (name) { name.text = Name(id, prefix); name.color = col; }
        if (line) line.text = Line(id, prefix);
    }

    public static string Name(string id, string prefix)
    {
        var s = Field(typeof(GameState), prefix + "Name") != null ? Get(typeof(GameState), prefix + "Name", "") : "";
        return !string.IsNullOrEmpty(s) ? s : Gravemarch.Core.Battle.SigilName(id ?? "");
    }
    public static string Line(string id, string prefix)
    {
        var s = Field(typeof(GameState), prefix + "Line") != null ? Get(typeof(GameState), prefix + "Line", "") : "";
        return !string.IsNullOrEmpty(s) ? s : Gravemarch.Core.Battle.SigilLine(id ?? "");
    }
    /// The Sigil ids are Core's (Battle.SigilId): frost, hex, blood, iron, bone.
    public static Domain DomainOf(string id) => id switch { "frost" => Domain.Frost, "hex" => Domain.Hex, "blood" => Domain.Blood, "iron" => Domain.Frost, _ => Domain.Bone };

    void Resolve(bool takeNew)
    {
        string o = OfferId, c = CurrentId;
        LastResolve = (takeNew ? "take " + o : "keep " + c);
        var f = Field(typeof(GameRequests), "ResolveSigilChoice");
        var del = f?.GetValue(null) as Delegate;
        if (del != null)
        {
            var ps = del.Method.GetParameters();
            try
            {
                if (ps.Length == 1 && ps[0].ParameterType == typeof(bool)) del.DynamicInvoke(takeNew);
                else if (ps.Length == 1 && ps[0].ParameterType == typeof(string)) del.DynamicInvoke(takeNew ? o : c);
                else if (ps.Length == 0) del.DynamicInvoke();
            }
            catch (Exception e) { Debug.LogException(e); }
        }
        else if (TestOpen) TestOpen = false;   // test only: no Core yet, close the panel
        Debug.Log("[GMUI] Sigil choice: " + LastResolve + (del == null ? " (no GameRequests.ResolveSigilChoice yet)" : ""));
    }

    static readonly Dictionary<string, FieldInfo> cache = new();
    static FieldInfo Field(Type t, string name)
    {
        string k = t.Name + "." + name;
        if (!cache.TryGetValue(k, out var f)) cache[k] = f = t.GetField(name, BindingFlags.Public | BindingFlags.Static);
        return f;
    }
    static T Get<T>(Type t, string name, T fallback)
    {
        var v = Field(t, name)?.GetValue(null);
        if (v == null) return fallback;
        try { return (T)Convert.ChangeType(v, typeof(T)); } catch { return fallback; }
    }
}
