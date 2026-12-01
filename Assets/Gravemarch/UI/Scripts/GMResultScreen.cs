using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

/// Gravemarch UI: the province result, filled from GameEvents.RunEnded and played as a short reveal on unscaled time:
/// crest, stamp, province name, the reward, stat count-ups, the damage-share bar, and embers on a win.
/// A loss uses the same layout in a sombre tone: no embers, no reward, a dull stamp.
public partial class GMResultScreen : MonoBehaviour
{
    public RectTransform crest, stamp;
    public CanvasGroup crestGroup, stampGroup, nameGroup, rewardGroup, statsGroup, shareGroup, buttonsGroup;
    public Image stampPlate;
    public GameObject sombreVeil;
    public TMP_Text heading, provinceLabel, verdictLabel, rewardLabel;
    public Image rewardIcon;
    public TMP_Text[] statValues = new TMP_Text[4];
    public TMP_Text fieldLabel;                             // round 21: RunResult.fieldLines on one or two lines        // time, kills, elites, level
    public Image[] shareSegments = new Image[0];
    public TMP_Text[] shareLabels = new TMP_Text[0];
    public Image[] embers = new Image[0];
    public Button returnToMap, quitToTitle;
    public Image[] continuePlates = new Image[0];   // bright on a win, sombre wine on a defeat

    static readonly Color32[] ShareColors =
    {
        GMMenuStyle.Bronze, GMMenuStyle.DomainInk(Domain.Frost),
        GMMenuStyle.DomainInk(Domain.Hex), GMMenuStyle.Positive, GMMenuStyle.PlateTrim,
    };

    // Scoped to the receipt's result on the loaded conquest map (including Continue).
    bool endingMap, oldMapInteractable, oldMapRaycasts;
    float oldMapAlpha;
    CanvasGroup mapUnderlay, provinceTags;
    float tagRestAlpha;
    bool spoilsOpen;
    Transform resultPanel;
    RawImage spoilsShade;
    Texture2D shadeMask;
    readonly System.Collections.Generic.List<(Graphic graphic, Color original)> backdrops=new();

    void TintBackdrop(Transform parent, string path, float opacity)
    {
        var layer=parent ? parent.Find(path) : null;
        if (!layer || !layer.TryGetComponent(out Graphic graphic)) return;
        backdrops.Add((graphic,graphic.color));
        graphic.color=new Color(.025f,.040f,.076f,opacity);
    }

    void ShadeEndingSpoils(GMSpoils spoils)
    {
        // Feather just behind the lettering and the spaces between the three cards. Keep the table edges clear.
        const int w=128, h=80;
        shadeMask=new Texture2D(w,h,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear };
        var pixels=new Color32[w*h];
        for (int y=0;y<h;y++)
            for (int x=0;x<w;x++)
            {
                float u=Mathf.Abs((x+.5f)/w-.5f), v=(y+.5f)/h;
                float title=(1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.095f,.25f,u)))*
                    (1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.040f,.125f,Mathf.Abs(v-.89f))));
                float row=(1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.34f,u)))*
                    (1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.20f,.37f,Mathf.Abs(v-.49f))));
                pixels[y*w+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(255f*Mathf.Max(.61f*title,.32f*row)));
            }
        shadeMask.SetPixels32(pixels);
        shadeMask.Apply(false,true);
        var go=new GameObject("Ending spoils shade",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
        spoilsShade=go.GetComponent<RawImage>();
        var rt=spoilsShade.rectTransform;
        rt.SetParent(spoils.transform,false);
        rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one; rt.offsetMin=rt.offsetMax=Vector2.zero;
        var vignette=spoils.transform.Find("SPR_Vignette");
        rt.SetSiblingIndex(vignette ? vignette.GetSiblingIndex()+1 : 0);
        spoilsShade.texture=shadeMask; spoilsShade.color=new Color(.018f,.026f,.060f);
        spoilsShade.raycastTarget=false;
    }

    void ShowEndingMap()
    {
        var ui=GMUIRoot.Instance;
        if (endingMap || !ui || !ui.map) return;
        endingMap=true;
        ui.map.gameObject.SetActive(true);
        ui.map.Refresh();
        mapUnderlay=ui.map.GetComponent<CanvasGroup>() ?? ui.map.gameObject.AddComponent<CanvasGroup>();
        oldMapAlpha=mapUnderlay.alpha;
        oldMapInteractable=mapUnderlay.interactable; oldMapRaycasts=mapUnderlay.blocksRaycasts;
        mapUnderlay.interactable=false; mapUnderlay.blocksRaycasts=false;
        mapUnderlay.alpha=oldMapAlpha*.53f;
        // The same parent holds every province nameplate, crest icon and reward-chip label.
        if (ui.map.tagArea)
        {
            provinceTags=ui.map.tagArea.GetComponent<CanvasGroup>() ?? ui.map.tagArea.gameObject.AddComponent<CanvasGroup>();
            tagRestAlpha=provinceTags.alpha;
        }
        if (ui.dim)
        {
            TintBackdrop(ui.dim.transform,"Veil",.32f);
            TintBackdrop(ui.dim.transform,"SPR_Vignette",.13f);
        }
        if (Gravemarch.Core.Gear.ItemsEnabled && ui.spoils)
        {
            TintBackdrop(ui.spoils.transform,"Veil",.17f);
            TintBackdrop(ui.spoils.transform,"SPR_Vignette",.09f);
            ShadeEndingSpoils(ui.spoils);
        }
        resultPanel=ironWindow ? ironWindow : transform.Find("Panel_Result");
        // Keep the frame, reward and controls readable on Done. The live map supplies the panel's field.
        var cloth=resultPanel ? resultPanel.Find("Cloth") : null;
        if (cloth)
            foreach (var graphic in cloth.GetComponentsInChildren<Graphic>(true))
            {
                backdrops.Add((graphic,graphic.color));
                var color=graphic.color; color.a*=.075f; graphic.color=color;
            }
        EndingSpoilsVisible(ui.spoils && ui.spoils.isActiveAndEnabled);
    }

    internal void EndingSpoilsVisible(bool visible)
    {
        if (!endingMap) return;
        spoilsOpen=visible;
        if (resultPanel) resultPanel.gameObject.SetActive(!visible);
    }

    void OnDisable()
    {
        CloseQuit();
        CloseRegentResult();
        if (!endingMap) return;
        EndingSpoilsVisible(false);
        endingMap=false;
        if (provinceTags) provinceTags.alpha=tagRestAlpha;
        provinceTags=null;
        if (spoilsShade) { spoilsShade.gameObject.SetActive(false); Destroy(spoilsShade.gameObject); }
        if (shadeMask) Destroy(shadeMask);
        foreach (var b in backdrops) if (b.graphic) b.graphic.color=b.original;
        backdrops.Clear();
        if (mapUnderlay)
        {
            mapUnderlay.alpha=oldMapAlpha;
            mapUnderlay.interactable=oldMapInteractable; mapUnderlay.blocksRaycasts=oldMapRaycasts;
        }
    }

    RunResult result;
    int shownLevel;   // round 39: a loss shows the level the hero is back at, never a level below the entry
    readonly float[] shares = new float[5];
    bool wired, hasReward;
    float t = 99f;

    public void Wire()
    {
        if (wired) return;
        wired = true;
        if (returnToMap) returnToMap.onClick.AddListener(() => GameRequests.ReturnToMap?.Invoke());
        if (quitToTitle) quitToTitle.onClick.AddListener(() => GameRequests.QuitToTitle?.Invoke());
    }

    void OnEnable() { Wire(); }

    public void Show(RunResult r)
    {
        if (r == null) return;
        if (Application.isPlaying) BuildIronResult();
        bool ending = Gravemarch.Core.GM.ShowingEndingResult;
        bool showRegent = ending && Application.isPlaying && GMUIRoot.Instance;
        if (ironWindow)
        {
            resultShade.gameObject.SetActive(!showRegent);
            ironWindow.parent.gameObject.SetActive(!showRegent);
        }
        if (ending) ShowEndingMap();
        if (showRegent)
        {
            ShowRegentResult(r);
            return;
        }
        result = r;
        // round 39: on a real loss the carry rolls back, so the last tile reads the level the hero returns at
        bool rolledBack = !r.won && !Gravemarch.Core.GM.QuickPlayActive;
        shownLevel = rolledBack ? GameState.Level : r.level;
        if (statValues.Length > 3 && statValues[3])
        {
            var caption = statValues[3].transform.parent.Find("Caption")?.GetComponent<TMP_Text>();
            if (caption) caption.text = rolledBack ? "LEVEL BACK TO" : "LEVEL REACHED";
        }
        if (fieldLabel)
        {
            var lines = new System.Collections.Generic.List<string>();
            bool coreHasIt = r.fieldLines != null && r.fieldLines.Exists(x => x != null && x.StartsWith("Grounds "));   // round 32: Core sends it now
            if (!coreHasIt && r.battle != "March" && r.battle != "Arena" && GMGrounds.Total > 0) lines.Add("Grounds " + GMGrounds.Done + " / " + GMGrounds.Total);   // round 31: The Rounds
            if (r.fieldLines != null) lines.AddRange(r.fieldLines);
            bool any = lines.Count > 0;
            fieldLabel.gameObject.SetActive(any);
            if (any) fieldLabel.text = ironWindow ? string.Join("   ·   ", lines) :
                "<color=#D8C39A>THE FIELD</color>     " + string.Join("     ", lines);
        }
        // headline and line come from the contract: the battle format and, when Core knows it, the site's name ("the Hex Shrine")
        bool march = r.battle == "March";
        string site = string.IsNullOrWhiteSpace(r.siteName) ? null : r.siteName.Trim();
        string siteCaps = site != null ? (site.StartsWith("the ", System.StringComparison.OrdinalIgnoreCase) ? site : "the " + site).ToUpperInvariant() : null;
        if (heading)
        {
            if (ironWindow) DressIronResult(r.won);
            else if (r.won) heading.text = march ? (siteCaps != null ? siteCaps + " FALLS" : "THE ROAD IS OURS") : "PROVINCE TAKEN";
            else heading.text = march ? "THE MARCH IS BROKEN" : "THE FIELD IS LOST";
        }
        if (stampPlate) stampPlate.color = r.won ? new Color32(0xA8, 0x1A, 0x2C, 255) : new Color32(0x3A, 0x22, 0x16, 255);
        if (provinceLabel) { provinceLabel.text = r.provinceName ?? ""; provinceLabel.color = GMMenuStyle.Parchment; }
        if (verdictLabel)
        {
            if (r.won) verdictLabel.text = march ? (site != null ? "The road to " + site + " is ours." : "The road is ours. The banner is yours.") : "The field is held. The banner is yours.";
            else verdictLabel.text = march ? (site != null ? "The march broke on the road to " + site + "." : "The march broke on the road. The province stays with the enemy.") : "The field is lost. The province stays with the enemy.";
            if (!r.won && !Gravemarch.Core.GM.QuickPlayActive)
                verdictLabel.text = $"The province stays with the enemy. You return at level {GameState.Level}.";
            verdictLabel.color = GMMenuStyle.Muted;
        }
        if (sombreVeil) sombreVeil.SetActive(!r.won);
        if (resultShade) resultShade.color = GMMenuStyle.WithAlpha(GMMenuStyle.Iron,
            endingMap ? .31f : r.won ? .82f : .94f);
        foreach (var im in continuePlates) if (im) im.color = r.won ? new Color32(0xCC, 0x37, 0x14, 255) : new Color32(0x4A, 0x2A, 0x1A, 255);

        // the reward: the Domain this province grants while held (looked up from the map data by name)
        hasReward = false;
        if (r.won)
        {
            var dc = GMMenuStyle.DomainInk(r.domain);
            if (rewardIcon) { rewardIcon.sprite = GMUIStyle.DomainIcon(r.domain); rewardIcon.color = dc; }
            if (rewardLabel) rewardLabel.text = "+1 <color=" + GMUIStyle.Hex(dc) + ">" + GMUIStyle.DomainName(r.domain) + "</color> rank while held";
            hasReward = true;
        }
        if (rewardGroup) rewardGroup.gameObject.SetActive(hasReward);

        // damage share: the five biggest, as one segmented bar
        var order = new System.Collections.Generic.List<(string skill, float share)>();
        if (r.damageShare != null) order.AddRange(r.damageShare);
        order.Sort((a, b) => b.share.CompareTo(a.share));
        float total = 0f;
        for (int i = 0; i < shares.Length; i++) { shares[i] = i < order.Count ? Mathf.Max(0f, order[i].share) : 0f; total += shares[i]; }
        for (int i = 0; i < shares.Length; i++)
        {
            if (total > 0f) shares[i] /= total;
            Color c = ShareColors[i % ShareColors.Length];
            if (!r.won) c = Color.Lerp(c, new Color(0.45f, 0.42f, 0.5f), 0.55f);
            if (i < shareSegments.Length && shareSegments[i]) shareSegments[i].color = ironWindow ? GMMenuStyle.Bronze : c;
            if (i < shareLabels.Length && shareLabels[i])
            {
                bool on = i < order.Count && order[i].share > 0f;
                shareLabels[i].gameObject.SetActive(on);
                if (ironWindow)
                {
                    shareLabels[i].transform.parent.gameObject.SetActive(on);
                    if (on)
                    {
                        string skill = order[i].skill;
                        string name = skill == "sword" ? "Sword" : skill;
                        var definition = Gravemarch.Core.BuildData.Skills.Find(item => item.name == skill || item.id == skill);
                        damageIcons[i].sprite = (definition != null ? Gravemarch.Core.Library.Icon(definition.icon) : null)
                            ?? ironStyle.DressingSprite(GMMenuDressingArt.Piece.Attack);
                        shareLabels[i].text = $"{name}  {Mathf.RoundToInt(order[i].share * 100f)}%";
                    }
                }
                else if (on)
                    shareLabels[i].text = "<color=" + GMUIStyle.Hex(c) + ">" + order[i].skill + "</color>  " + Mathf.RoundToInt(order[i].share * 100f) + "%";
            }
        }
        if (shareGroup) shareGroup.gameObject.SetActive(total > 0f);
        foreach (var e in embers) if (e) e.gameObject.SetActive(r.won);
        LayoutIronResult();
        Evaluate(0f);
    }

    void Update()
    {
        if (UpdateRegentResult()) return;
        var root = GMUIRoot.Instance;
        if (ironWindow && root) ironWindow.parent.localScale = Vector3.one * GMMenuStyle.Scale(root.canvas);
        if (quitShade && (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
            Gamepad.current?.buttonEast.wasPressedThisFrame == true)) CloseQuit();
        float dt=endingMap ? Gravemarch.Core.RegentEnding.Dt : Time.unscaledDeltaTime;
        if (endingMap && provinceTags)
        {
            float target=tagRestAlpha*(spoilsOpen ? .10f : 1f);
            if (provinceTags.alpha!=target)
                provinceTags.alpha=Mathf.MoveTowards(provinceTags.alpha,target,5f*tagRestAlpha*dt);
        }
        if (result!=null) Evaluate(t+dt);
    }

    static float Seg(float time, float from, float to) { return Mathf.Clamp01((time - from) / (to - from)); }
    static float Ease(float k) { return 1f - (1f - k) * (1f - k) * (1f - k); }

    /// Sets the whole screen to time t of the reveal (the screenshot harness calls this directly).
    public void Evaluate(float time)
    {
        if (regentView && regentView.gameObject.activeSelf)
        {
            EvaluateRegentResult(time);
            return;
        }
        t = time;
        if (result == null) return;
        float a = Ease(Seg(time, 0f, 0.4f));
        if (crestGroup) crestGroup.alpha = a;
        if (crest) crest.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, a);

        float s = Seg(time, 0.3f, 0.55f);
        if (stampGroup) stampGroup.alpha = s;
        if (stamp) { stamp.localScale = Vector3.one * (Mathf.Lerp(2.4f, 1f, s * s) + 0.06f * Mathf.Sin(Seg(time, 0.55f, 0.75f) * Mathf.PI)); stamp.localRotation = Quaternion.Euler(0, 0, -4f); }

        float n = Ease(Seg(time, 0.55f, 0.95f));
        if (nameGroup) { nameGroup.alpha = n; ((RectTransform)nameGroup.transform).localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, n); }

        float rw = Ease(Seg(time, 0.9f, 1.25f));
        if (rewardGroup && hasReward) { rewardGroup.alpha = rw; if (!ironWindow) ((RectTransform)rewardGroup.transform).localScale = Vector3.one * (Mathf.Lerp(0.7f, 1f, rw) + 0.08f * Mathf.Sin(rw * Mathf.PI)); }

        float c = Ease(Seg(time, 1.1f, 2.1f));
        if (statsGroup) statsGroup.alpha = Seg(time, 1.0f, 1.25f);
        Stat(0, GMUIStyle.Clock(result.time * c));
        Stat(1, Mathf.RoundToInt(result.kills * c).ToString("N0"));
        Stat(2, Mathf.RoundToInt(result.elitesSlain * c).ToString());
        Stat(3, (result.won ? Mathf.RoundToInt(shownLevel * c) : shownLevel).ToString());   // a loss never counts up through levels below the one you return at

        float g = Ease(Seg(time, 1.5f, 2.2f));
        if (shareGroup) shareGroup.alpha = Seg(time, 1.4f, 1.7f);
        if (fieldLabel) { var fc = fieldLabel.color; fc.a = Seg(time, 1.6f, 1.9f); fieldLabel.color = fc; }
        float x = 0f;
        for (int i = 0; i < shareSegments.Length; i++)
        {
            if (!shareSegments[i]) continue;
            float w = i < shares.Length ? shares[i] : 0f;
            var rt = shareSegments[i].rectTransform;
            float left = ironWindow ? 0 : x;
            rt.anchorMin = new Vector2(left * g, 0f); rt.anchorMax = new Vector2((left + w) * g, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            x += w;
        }
        if (buttonsGroup) { buttonsGroup.alpha = Seg(time, 1.9f, 2.3f); buttonsGroup.interactable = time > 1.0f && !quitShade; }

        // embers: each one rises on its own loop, positioned from time alone
        for (int i = 0; i < embers.Length; i++)
        {
            if (!embers[i] || !embers[i].gameObject.activeSelf) continue;
            float phase = (i * 0.618034f) % 1f;
            float speed = 0.16f + 0.11f * ((i * 0.37f) % 1f);
            float k = (time * speed + phase) % 1f;
            float px = (((i * 0.754877f) % 1f) - 0.5f) * 2300f + Mathf.Sin(time * 1.3f + i) * 40f;
            var rt = embers[i].rectTransform;
            rt.anchoredPosition = new Vector2(px, -700f + k * 1500f);
            float size = 26f + 30f * ((i * 0.29f) % 1f);
            rt.sizeDelta = new Vector2(size, size);
            var col = embers[i].color; col.a = Mathf.Sin(k * Mathf.PI) * 0.9f * Seg(time, 0.3f, 0.9f); embers[i].color = col;
        }
    }

    void Stat(int i, string value)
    {
        if (i < statValues.Length && statValues[i]) statValues[i].text = value;
    }
}
