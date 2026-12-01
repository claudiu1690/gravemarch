using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Battle announcements queue and remain visible briefly.
public class GMBannerView : MonoBehaviour
{
    public CanvasGroup group;
    public TMP_Text title, subtitle;
    public RectTransform body;
    public Image background;
    public Image shade;
    public float hold = 2.6f, fade = 0.35f;

    readonly Queue<(string, string)> queue = new Queue<(string, string)>();
    (string title, string subtitle)? announcement;
    bool countdown;
    (int seconds, int wave, int waves) countdownValue;
    float t = -1f;

    /// Round 33 (Core A, owner note 3: "the info banners need to sit a bit more up, they are blocking my vision"): the band's
    /// centre was 680 of 2160 reference units down (its 190-unit band covered 27-36% of the screen height, over the fight round
    /// the hero). It now sits 400 down: the band covers 14-23%, under the timer and the boss bar (to about 310), inside the
    /// top quarter at 16:9 and 16:10 (the canvas matches height, so the band keeps its share of the height at any width).
    /// At this height the band sits beside the top-left objective plate, so it is drawn at 0.82 (1464 to 1200 units wide): at
    /// 16:9 and 16:10 it clears the plate (round 33 shots banner_169 / banner_1610).
    public const float BannerY = -400f, LineY = -580f, BannerScale = 0.82f;
    void Awake() { if (body) body.anchoredPosition = new Vector2(body.anchoredPosition.x, BannerY); }
    bool small, subAutoSize; float subSize = -1f; Vector2 subMin, subMax;
    bool iron;
    float normalHeight;

    void Skin()
    {
        var root = GetComponentInParent<GMUIRoot>();
        if (iron || !Application.isPlaying || !root || !body) return;
        var style = new GMMenuStyle(root);
        foreach (Transform child in body)
            if (child.name == "Background" || child.name.StartsWith("SPR_", System.StringComparison.Ordinal))
                child.gameObject.SetActive(false);
        var plate = GMMenuStyle.Node(body, "Iron banner", 0, 0, 0, 0);
        GMMenuStyle.Stretch(plate);
        style.Bar(plate, GMMenuStyle.IronTrim);
        foreach (var image in plate.GetComponentsInChildren<Image>(true)) style.Neutralize(image);
        plate.SetAsFirstSibling();
        style.Restyle(title, 62, GMMenuStyle.Parchment);
        style.Restyle(subtitle, 60, GMMenuStyle.Parchment);
        if (title) title.alignment = TextAlignmentOptions.Midline;
        if (subtitle) subtitle.alignment = TextAlignmentOptions.Midline;
        normalHeight = body.rect.height;
        iron = true;
    }

    void IronTextLayout()
    {
        if (!iron || !subtitle) return;
        var parent = (RectTransform)subtitle.transform.parent;
        float width = parent.rect.width - 96;
        float subtitleHeight = Mathf.Max(44, Mathf.Ceil(subtitle.GetPreferredValues(subtitle.text, width, 0).y));
        float titleHeight = !small && title ? Mathf.Max(50, Mathf.Ceil(title.GetPreferredValues(title.text, width, 0).y)) : 0;
        float height = Mathf.Max(normalHeight, 88 + titleHeight + (subtitle.gameObject.activeSelf ? subtitleHeight + 4 : 0));
        body.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        float y = (height - titleHeight - (subtitle.gameObject.activeSelf ? subtitleHeight + 4 : 0)) * .5f;
        if (title) GMBuildSheet.TL(title.rectTransform, 48, y, width, titleHeight);
        GMBuildSheet.TL(subtitle.rectTransform, 48, y + titleHeight + (small ? 0 : 4), width, subtitleHeight);
    }

    // The plan can announce a captain together with a shrine or the late elites.
    // Each row keeps its own three seconds on the same strip.
    readonly List<(string text, float until)> heralds = new();
    readonly Dictionary<string, float> warnedUntil = new();
    bool lastAnnounced, clearedAnnounced, purgeTiming;
    float SignalClock => purgeTiming ? Time.time :
        Gravemarch.Core.Battle.I ? Gravemarch.Core.Battle.I.time : float.MaxValue;
    const string LastLine = "The last of them come.", ClearedLine = "The field is yours.";
    void OnEnable()
    {
        GameEvents.Herald += Herald;
        GameEvents.CaptainCall += CaptainCall;
    }

    void OnDisable()
    {
        GameEvents.Herald -= Herald;
        GameEvents.CaptainCall -= CaptainCall;
    }

    void CaptainCall(Vector3 where, int count)
    {
        if (GMBattleHud.PurgeActive) Signal("The captain calls the dead.");
    }

    void LateUpdate()
    {
        if (GameState.Flow != FlowState.Battle || !GMBattleHud.PurgeActive || !GameState.CaptainCame) return;
        if (GameState.FieldLeft == 0 && GameState.HudBoss.role != "captain") AnnounceEnd(true);
        else if (GameState.FieldLeft > 0 && GameState.FieldLeft <= 8 && GameState.LastPacks?.Count > 0) AnnounceEnd(false);
    }

    void AnnounceEnd(bool cleared)
    {
        if (cleared ? clearedAnnounced : lastAnnounced) return;
        if (cleared) clearedAnnounced = true; else lastAnnounced = true;
        Signal(cleared ? ClearedLine : LastLine);
    }

    static bool Replaced(string heading, string line)
    {
        switch (heading)
        {
            case "THE CAPTAIN RISES": case "A SHRINE WAKES": case "THE WARDEN RISES":
            case "THE DEAD CHARGE": case "THE DEMONS CHARGE": case "AN ELITE RISES":
            case "TWO ELITES RISE": case "ACT II": case "ACT III": return true;
            case "THE DEAD FALL BACK": case "THE DEMONS FALL BACK": return line == "Their lord comes for you.";
            default: return line == "Face him alone.";
        }
    }

    static string Direction(Vector3 origin, Vector3 target)
    {
        Vector3 delta = target - origin;
        var cam = Camera.main;
        // Project a short step in the bearing, so even a place behind the camera gives a stable direction.
        Vector2 screen = cam ? (Vector2)(cam.WorldToScreenPoint(origin + delta.normalized) -
            cam.WorldToScreenPoint(origin)) : new Vector2(delta.x, delta.z);
        if (Mathf.Abs(screen.x) > Mathf.Abs(screen.y)) return screen.x > 0 ? "east" : "west";
        return screen.y < 0 ? "south" : "north";
    }

    void Herald(string kind, Vector3 where)
    {
        var battle = Gravemarch.Core.Battle.I;
        if (!battle || !Gravemarch.Core.Hero.I) return;
        var dir = Direction(Gravemarch.Core.Hero.I.transform.position, where);
        string captain = battle.kCaptain.name;
        string article = "AEIOUaeiou".IndexOf(captain[0]) >= 0 ? "An" : "A";
        bool purge = GMBattleHud.PurgeActive;
        if (purge && kind != "captain" && kind != "lord") return;
        string line = kind switch
        {
            "captain" when purge => $"A Bone Captain comes from the {dir}.",
            "captain" => $"{article} {captain} rises to the {dir}.",
            "shrine" => $"A shrine stirs to the {dir}.",
            "warden" => $"The Warden comes from the {dir}.",
            "surge" => (battle.Host ? "Demons surge from the " : "The dead surge from the ") + dir + ".",
            "elites" => "Elites rise.",
            "lord" => "The Lord comes.",
            _ => null
        };
        if (line == null) return;
        warnedUntil[kind] = battle.time + Gravemarch.Core.BattlePlan.HeraldLead + 1f;
        Signal(line);
    }

    void Signal(string line)
    {
        // An overlapping call refreshes its own line. Every other line retains its expiry.
        bool first = heralds.Count == 0;
        if (first) purgeTiming = GMBattleHud.PurgeActive;
        if (purgeTiming) heralds.RemoveAll(h => h.text == line);
        heralds.Add((line, SignalClock + 3f));
        if (first)
        {
            countdown = false;
            countdownValue = default;
            Begin("", line);
            t = fade;
            Paint();
        }
        SetHeraldText();
    }

    void SetHeraldText()
    {
        if (!subtitle) return;
        subtitle.text = heralds.Count == 1 ? heralds[0].text :
            string.Join("\n", heralds.ConvertAll(h => h.text));
        if (iron) { IronTextLayout(); return; }
        // Use the full quest strip. Fit long names and simultaneous warnings in the authored rect.
        subtitle.enableAutoSizing = false;
        float size = subSize * 2.05f;
        subtitle.fontSize = size;
        var rect = subtitle.rectTransform.rect;
        Vector2 preferred = subtitle.GetPreferredValues(subtitle.text);
        if (rect.width > 0 && rect.height > 0 && preferred.x > 0 && preferred.y > 0)
            subtitle.fontSize = size * Mathf.Min(1f, (rect.width - 16f) / preferred.x, rect.height / preferred.y);
    }

    public void Show(string titleText, string subtitleText)
    {
        if (GMBattleHud.PurgeActive)
        {
            if (titleText == "THE FIELD IS YOURS" || titleText == ClearedLine || subtitleText == ClearedLine)
            { AnnounceEnd(true); return; }
            if (titleText == LastLine || subtitleText == LastLine) { AnnounceEnd(false); return; }
        }
        var kind = titleText switch
        {
            "THE CAPTAIN RISES" => "captain",
            "A SHRINE WAKES" => "shrine",
            "THE WARDEN RISES" => "warden",
            "THE DEAD CHARGE" or "THE DEMONS CHARGE" => "surge",
            "AN ELITE RISES" or "TWO ELITES RISE" => "elites",
            _ => null
        };
        if (kind != null && warnedUntil.TryGetValue(kind, out float until) &&
            Gravemarch.Core.Battle.I && Gravemarch.Core.Battle.I.time <= until) return;
        if (Gravemarch.Core.BattleSky.IsHold && Replaced(titleText, subtitleText)) return;
        if (string.Equals(titleText, GameState.ProvinceName, System.StringComparison.OrdinalIgnoreCase))
        {
            if (subtitleText != null && subtitleText.Contains("banner-bearer")) subtitleText = "Break the three banners.";
            else if (GameState.BattleKind == "Arena")
                subtitleText = Gravemarch.Core.MarchRun.Active ? $"Clear {GMArena.Waves} waves." : "Clear twenty waves.";
            else if (GameState.BattleKind == "March") subtitleText = "Fight through the gates.";
            else if (GMBattleHud.PurgeActive) subtitleText = "Kill the captain and clear the field.";
            else if (subtitleText != null && subtitleText.StartsWith("Hold the field"))
                subtitleText = subtitleText.Contains("lit ground") ? "Fight at the lit ground." : "Hold the field.";
        }
        else if (titleText == "AMBUSH") subtitleText = "Defeat the ambushers.";
        else if (titleText != null && titleText.EndsWith(" IS GUARDED")) subtitleText = "Defeat the site guardians.";
        queue.Enqueue((titleText, subtitleText));
        if (t < 0f) Next();
    }

    void Next()
    {
        if (!announcement.HasValue)
        {
            if (queue.Count == 0) { t = -1f; if (group) group.alpha = 0f; return; }
            announcement = queue.Dequeue();
            if (Application.isPlaying) Gravemarch.Core.GMAudio.BannerShown(announcement.Value.title);
        }
        var (a, b) = announcement.Value;
        Begin(a, b);
    }

    // round 36 (owner note 6): the clock takes the band immediately. Keep the interrupted announcement
    // ahead of the queue so it gets a full reading afterwards without repeating its sound.
    public void ShowCountdown(int seconds, int wave, int waves)
    {
        if (heralds.Count > 0) return;
        var value = (seconds, wave, waves);
        if (countdown && countdownValue == value) return;
        bool start = !countdown || countdownValue.seconds == 0;
        countdown = true;
        countdownValue = value;
        string heading = "NEXT WAVE IN " + seconds + (seconds == 1 ? " SECOND" : " SECONDS");
        string line = "Wave " + wave + " of " + waves;
        if (start) Begin(heading, line);
        else
        {
            if (title) title.text = heading;
            if (subtitle) subtitle.text = line;
        }
    }

    public void EndCountdown()
    {
        if (!countdown || countdownValue.seconds == 0) return;
        countdownValue = default;
        t = hold + 2f * fade - Mathf.Min(t, fade);   // fade from the current opacity, even on a short break
    }

    void Begin(string a, string b)
    {
        Skin();
        // round 23: Core sends the 5:00 warning as an empty title with the line in the subtitle; that is the small banner.
        // The line is set in the readable body face, moved up to where the title sits; the blackletter title is for capitals.
        small = string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b);
        if (title) { title.text = a ?? ""; title.gameObject.SetActive(!small); }
        if (subtitle)
        {
            var r = subtitle.rectTransform;
            if (subSize < 0f)
            {
                subSize = subtitle.fontSize;
                subAutoSize = subtitle.enableAutoSizing;
                subMin = r.anchorMin; subMax = r.anchorMax;
            }
            subtitle.enableAutoSizing = subAutoSize;
            subtitle.fontSize = small && !iron ? subSize * 1.45f : subSize;
            r.anchorMin = small ? new Vector2(subMin.x, 0.04f) : subMin;     // alone, the line fills the band's full height, centred
            r.anchorMax = small ? new Vector2(subMax.x, 1f) : subMax;
        }
        // Tone is read from the words Core sends, because the Banner event carries only text.
        string up = (a ?? "").ToUpperInvariant();
        bool good = up.Contains("OPEN") || up.Contains("TAKEN") || up.Contains("YOURS") || up.Contains("FALLS");
        bool threat = !good && (up.Contains("CAPTAIN") || up.Contains("WARDEN") || up.Contains("REGENT") ||
            up.Contains("ELITE") || up.Contains("LORD") || up.Contains("CHAMPION") || up.Contains("TYRANT"));
        if (title) title.color = threat ? GMMapWords.Red : GMMenuStyle.Parchment;
        if (subtitle) subtitle.color = GMMenuStyle.Parchment;
        if (subtitle) { subtitle.text = b ?? ""; subtitle.gameObject.SetActive(!string.IsNullOrEmpty(b)); }
        IronTextLayout();
        t = 0f;
        Paint();
    }

    void Update() { Tick(Time.unscaledDeltaTime); }

    public void Tick(float dt)
    {
        if (t < 0f) return;
        if (heralds.Count > 0)
        {
            float clock = SignalClock;
            int expired = 0;
            while (expired < heralds.Count && heralds[expired].until <= clock) expired++;
            if (expired == 0) return;
            heralds.RemoveRange(0, expired);
            if (heralds.Count > 0) SetHeraldText();
            else Next();
            return;
        }
        if (countdown)
        {
            if (GameState.Flow != FlowState.Battle) { if (group) group.alpha = 0f; return; }
            if (countdownValue.seconds > 0) { t = Mathf.Min(t + dt, fade); Paint(); return; }
        }
        t += dt;
        if (t < hold + fade * 2f) { Paint(); return; }
        if (!countdown) announcement = null;
        countdown = false;
        Next();
    }

    void Paint()
    {
        float a = t < fade ? t / fade : t > fade + hold ? 1f - (t - fade - hold) / fade : 1f;
        if (group) group.alpha = Mathf.Clamp01(a);
        if (body) body.localScale = Vector3.one * BannerScale * Mathf.Lerp(1.08f, 1f, Mathf.Clamp01(t / fade)) * (small && heralds.Count == 0 && !iron ? 0.8f : 1f);
    }

    /// For the screenshot harness: jump to the fully shown state.
    public void ShowNow(string titleText, string subtitleText)
    {
        Hide();
        Show(titleText, subtitleText);
        t = fade + 0.01f;
        Paint();
    }

    public void Hide() { lastAnnounced = clearedAnnounced = false; warnedUntil.Clear(); heralds.Clear(); queue.Clear(); announcement = null; countdown = false; countdownValue = default; t = -1f; if (group) group.alpha = 0f; }
}
