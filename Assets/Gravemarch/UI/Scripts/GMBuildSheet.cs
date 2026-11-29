using Gravemarch.Core;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Gravemarch UI (round 17c): the Build Sheet on the pause screen (docs/briefs/r17_build_sheet.md), layout B
/// "Marshal's Ledger" (the owner's pick): hero stats left, Domain points under them, skills right, passives as an icon
/// strip with hovers. Coordinates are from the sheet's top-left, y down.
public class GMBuildSheet : MonoBehaviour
{
    public static GMBuildSheet Instance;

    [Serializable] public class StatRow
    {
        public RectTransform rt; public Image icon; public TMP_Text label, value; public GMHoverTip tip; public CanvasGroup group;
    }
    [Serializable] public class Medal
    {
        public RectTransform rt; public Image back, icon, ring, badge; public TMP_Text number, name; public GMHoverTip tip; public CanvasGroup group;
    }

    [Header("Shared")]
    public GMBattleHud hud;
    public GMCloth ground, menuGround;
    public Image groundFrame, menuFrame;
    public TMP_Text placeLabel;
    public Image[] recessed = new Image[0];      // recessed panels and sockets: Edge of the ground
    public Sprite neutralIcon, pentagonBack, pentagonFrame;

    [Header("Layout B")]
    public GameObject rootB;
    public StatRow[] statsB = new StatRow[0];
    public Medal[] medalsB = new Medal[0];
    public GMSkillTile[] tilesB = new GMSkillTile[0];
    public RectTransform[] socketsB = new RectTransform[0];
    public Medal[] passivesB = new Medal[0];
    public Medal keystoneB;
    public GMItemTile[] gearSockets = new GMItemTile[0];   // round 19: the worn gear strip
    bool gearWired;
    TMP_Text heroHeading;
    GMSkillTile attackTile;
    GMDomainCounter[] domainCounters;
    public GameObject noPassivesB;

    static Domain[] Order => BuildData.Domains;
    static Color C(int rgb, float a = 1f) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a); }
    static Color A(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

    public static void TL(RectTransform r, float x, float y, float w, float h)
    {
        if (!r) return;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
    }

    void OnEnable() { Instance = this; }

    // ---- the War Belt link: a hovered tile lights its socket, a hovered socket lights its tile

    public static void LightSocket(string id, bool on)
    {
        var s = Instance; if (!s || !s.hud) return;
        foreach (var slot in s.hud.slots) if (slot && slot.Current != null && slot.Current.id == id) slot.SetHighlight(on);
    }

    public static void LightTile(string id, bool on)
    {
        var s = Instance; if (!s || !s.isActiveAndEnabled) return;
        foreach (var t in s.tilesB)
            if (t && t.gameObject.activeSelf && t.Skill != null && t.Skill.id == id) t.SetHover(on);
    }

    public void Refresh()
    {
        Instance = this;
        if (rootB) rootB.SetActive(true);
        // the owner's pick: dark oak (Lit #4A3014, Body #2A1A0C, Edge #0E0804) with bronze metal
        var lit = C(0x4A3014); var body = C(0x2A1A0C); var edge = C(0x0E0804);
        if (ground) ground.Set(lit, body, edge, C(0xB8905A), 0.85f);
        if (groundFrame) groundFrame.color = C(0xB8905A);
        if (menuGround) menuGround.Set(lit, body, edge, C(0xB8905A), 0.85f);
        if (menuFrame) menuFrame.color = C(0xB8905A);
        foreach (var r in recessed) if (r) r.color = A(edge, 0.8f);
        if (!heroHeading) heroHeading = transform.Find("Label_Header")?.GetComponent<TMP_Text>();
        if (heroHeading)
        {
            // The hero's name replaces "Your Build": one line, shrunk to fit its 1400 x 130 box (the player's text-fit
            // check found "Knight-Marshal" overflowing at the authored size 110).
            heroHeading.textWrappingMode = TextWrappingModes.NoWrap;
            heroHeading.enableAutoSizing = true;
            heroHeading.fontSizeMax = 110f; heroHeading.fontSizeMin = 64f;
            heroHeading.text = HeroKit.Current.name;
        }
        if (placeLabel) placeLabel.text = (GameState.ProvinceName ?? "") + "     " + GMUIStyle.Clock(GameState.RunTime) + "     Level " + GameState.Level;
        RefreshB();
    }

    // ------------------------------------------------------------------ B, Marshal's Ledger

    void RefreshB()
    {
        var stats = GMSkillStats.HeroStats();
        int n = Mathf.Min(stats.Count, statsB.Length);
        const float statsHeight = 540f; // Includes the 10-unit top inset inside StatsPanel.
        const float gearHeadingY = 260f + statsHeight + 20f;
        float rh = n > 0 ? Mathf.Min(60f, (statsHeight - 10f) / n) : 60f;
        for (int i = 0; i < statsB.Length; i++)
        {
            var r = statsB[i]; bool on = i < n;
            r.rt.gameObject.SetActive(on); if (!on) continue;
            var s = stats[i];
            TL(r.rt, 90, 270 + i * rh, 800, rh);
            if (r.icon) { r.icon.enabled = s.hasDomain; if (s.hasDomain) { r.icon.sprite = GMUIStyle.DomainIcon(s.domain); r.icon.color = GMUIStyle.DomainColor(s.domain); } }
            r.label.text = s.label; r.value.text = s.now;
            r.value.color = s.changed ? GMUIStyle.Green : C(0xFFF6E4);
            if (r.group) r.group.alpha = s.atBase ? 0.55f : 1f;
            if (r.tip) { r.tip.title = s.label + "  " + s.now; r.tip.body = s.source.Length > 0 ? s.source : "Your base value."; r.tip.accent = s.hasDomain ? GMUIStyle.DomainColor(s.domain) : C(0xD8C39A); }
        }

        // the worn gear: hover shows the piece as plain lines
        var worn = GMGear.Worn();
        for (int i = 0; i < gearSockets.Length; i++)
        {
            var sk = gearSockets[i]; if (!sk) continue;
            if (!gearWired)
            {
                var socket = (RectTransform)sk.transform;
                socket.anchoredPosition = new Vector2(socket.anchoredPosition.x, -(gearHeadingY + 82f));
                sk.onEnter = x => { if (x.Item != null && GMSkillTip.Instance) GMSkillTip.Instance.ShowText(GMGear.FullName(x.Item), Lines(x.Item), GMGear.RarityColor(x.Item.rarity), (RectTransform)x.transform); };
                sk.onExit = x => { if (GMSkillTip.Instance) GMSkillTip.Instance.Hide(); };
            }
            sk.Set(i < worn.Count ? worn[i] : null, false);
        }
        gearWired = true;

        if (domainCounters == null)
        {
            var layout = rootB.transform;
            ((RectTransform)layout.Find("StatsPanel")).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, statsHeight);
            TL((RectTransform)layout.Find("Bar_WORN GEAR"), 80, gearHeadingY + 3, 6, 40);
            TL((RectTransform)layout.Find("Title_WORNGEAR"), 100, gearHeadingY, 1200, 46);
            domainCounters = new GMDomainCounter[Mathf.Min(Order.Length, medalsB.Length)];
            for (int i = 0; i < medalsB.Length; i++)
            {
                var m = medalsB[i];
                m.rt.gameObject.SetActive(i < domainCounters.Length);
                if (i >= domainCounters.Length) continue;
                var d = Order[i];
                TL(m.rt, 144, 1089 + i * 103, 756, 87);
                TL((RectTransform)m.back.transform.parent, 4, 1, 44, 44);
                m.back.color = new Color32(58, 37, 20, 255);
                m.icon.sprite = GMUIStyle.DomainIcon(d); m.icon.color = GMDomainLedger.Accent(d);
                m.icon.rectTransform.offsetMin = Vector2.one * 8; m.icon.rectTransform.offsetMax = Vector2.one * -8;
                m.ring.color = new Color32(186, 146, 92, 255);
                m.badge.gameObject.SetActive(false);
                if (m.tip) m.tip.enabled = false;
                if (m.group) { m.group.alpha = 1f; m.group.interactable = false; m.group.blocksRaycasts = false; }
                var names = GMDomainLedger.Label(GMDomainLedger.Rect(m.rt, "Bonus names"), m.name.font, 42, Color.white, "");
                domainCounters[i] = new GMDomainCounter(m.rt, d, m.name, names, true);
            }
            var heading = layout.Find("Title_YOURDOMAINPOINTS").GetComponent<TMP_Text>();
            TL((RectTransform)layout.Find("Bar_YOUR DOMAIN POINTS"), 80, 1029, 6, 40);
            TL(heading.rectTransform, 100, 1026, 428, 46);
            heading.fontSize = 40; heading.characterSpacing = 0;
            GMDomainLedger.SectionButton(layout, heading.font, 560, 1023, 328, 50);
        }
        foreach (var counter in domainCounters) counter.Refresh();

        var skills = GameState.Skills ?? new List<SkillView>();
        int ns = Mathf.Min(6, skills.Count);
        RefreshAttack();
        // The attack has a full row, leaving all six War Belt sockets available below it.
        const float scale = .79f;
        for (int i = 0; i < tilesB.Length; i++)
        {
            float x = 960 + i % 2 * 895, y = 464 + i / 2 * 244;
            bool owned = i < ns;
            var tile = tilesB[i];
            tile.gameObject.SetActive(owned);
            if (owned)
            {
                var rt = (RectTransform)tile.transform;
                rt.localScale = Vector3.one * scale;
                TL(rt, x, y, 865 / scale, 290);
                tile.Set(skills[i], GMSkillTile.SmallB);
            }
            if (i >= socketsB.Length || !socketsB[i]) continue;
            socketsB[i].gameObject.SetActive(!owned);
            if (!owned) TL(socketsB[i], x, y, 865, 229);
        }

        var pas = GMSkillStats.PassiveItems();
        var keys = GMSkillStats.KeystoneItems();
        bool key = keys.Count > 0;
        int max = key ? passivesB.Length - 1 : passivesB.Length;
        if (noPassivesB) noPassivesB.SetActive(pas.Count == 0 && !key);
        for (int i = 0; i < passivesB.Length; i++)
        {
            var m = passivesB[i]; bool on = i < Mathf.Min(pas.Count, max);
            m.rt.gameObject.SetActive(on); if (!on) continue;
            var p = pas[i];
            TL(m.rt, 960 + i * 160, 1280, 150, 210);
            var acc = p.neutral ? GMUIStyle.NeutralAccent : GMUIStyle.DomainColor(p.domain);
            m.back.color = GMUIStyle.CardBody(p.domain, p.neutral); m.ring.color = GMUIStyle.CardMetal(p.domain, p.neutral);
            m.icon.sprite = p.icon != null ? p.icon : p.neutral ? neutralIcon : GMUIStyle.DomainIcon(p.domain); m.icon.color = p.icon != null ? Color.white : acc;
            m.number.text = ShortValue(p.line);
            if (m.tip) { m.tip.title = p.name.Length > 0 ? p.name : "Passive"; m.tip.body = p.line; m.tip.accent = acc; }
        }
        if (keystoneB != null && keystoneB.rt)
        {
            keystoneB.rt.gameObject.SetActive(key);
            if (key)
            {
                TL(keystoneB.rt, 2720 - 200, 1262, 200, 240);
                keystoneB.name.text = keys[0].name;
                if (keystoneB.tip) { keystoneB.tip.title = "Keystone: " + keys[0].name; keystoneB.tip.body = keys[0].line; keystoneB.tip.accent = GMUIStyle.EmberGold; }
            }
        }
    }

    void RefreshAttack()
    {
        if (tilesB.Length == 0 || !tilesB[0]) return;
        var attack = Battle.Build?.attack;
        if (!attackTile)
        {
            attackTile = Instantiate(tilesB[0], tilesB[0].transform.parent);
            attackTile.name = "Attack";
        }
        if (attack?.def == null) { attackTile.gameObject.SetActive(false); return; }
        var def = attack.def;
        var tracks = SkillTracks.Get(attack);
        var cards = new List<string>();
        if (tracks != null)
        {
            foreach (var track in tracks.tracks)
            {
                int count = attack.up != null && track.index < attack.up.Length ? attack.up[track.index] : 0;
                if (count > 0) cards.Add(track.sub + (count > 1 ? " \u00d7" + count : ""));
            }
            if (attack.mastery) cards.Add(tracks.mastery);
            if (attack.capstone) cards.Add(tracks.capstone);
        }
        if (attack.evolved && def.evolution != null) cards.Add(BuildData.Evolution(def.evolution).name);
        var view = new SkillView { id = def.id, name = def.name, icon = Library.Icon(def.icon), form = def.form,
            domain = def.domain, level = attack.level, evolved = attack.evolved, mastery = attack.mastery,
            masteryName = tracks?.mastery, effect = cards.Count == 0 ? def.line : string.Join("   \u00b7   ", cards) };
        var rt = (RectTransform)attackTile.transform;
        TL(rt, 960, 260, 1760, 182);
        attackTile.Set(view, GMSkillTile.WideB);
        attackTile.foot.gameObject.SetActive(false);
        attackTile.panel.gameObject.SetActive(false);
        attackTile.pipRow.gameObject.SetActive(false);
        attackTile.divider.gameObject.SetActive(false);
        attackTile.masteryLabel.gameObject.SetActive(false);
        TL(attackTile.plate, 35, 22, 138, 138);
        TL(attackTile.nameLabel.rectTransform, 211, 16, 1490, 65);
        TL(attackTile.sentence.rectTransform, 211, 85, 1490, 82);
    }

    static string Lines(GMGearItem g)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(GMGear.SlotName(g.slot)).Append(g.hasDomain ? ", " + GMUIStyle.DomainName(g.domain) : "");
        foreach (var l in g.lines) sb.Append("\n").Append(l.label).Append("  ").Append(l.now);
        if (g.signature.Length > 0) sb.Append("\n<color=#F2C25A>Relic:</color> ").Append(g.signature);
        return sb.ToString();
    }

    static readonly Regex Num = new Regex(@"[+\-−]?\d+(\.\d+)?%?");

    /// "All damage +20%" gives "+20%"; a line with no number gives its first word.
    public static string ShortValue(string line)
    {
        if (string.IsNullOrEmpty(line)) return "";
        var m = Num.Match(line);
        if (m.Success) return m.Value;
        int sp = line.IndexOf(' ');
        return sp > 0 ? line.Substring(0, sp) : line;
    }

    /// Harness: the Legendary tiles' glow at time t.
    public void Animate(float t)
    {
        foreach (var x in tilesB) if (x && x.gameObject.activeInHierarchy) x.Animate(t);
    }
}
