using UnityEngine;

/// Gravemarch UI: the words, colours and icons every screen shares (Domains, Forms, card kinds).
/// Colours are saturated on purpose: the owner's rule is "never grey".
public static class GMUIStyle
{
    /// One icon per Domain, in enum order. Set by GMUIRoot from its serialized list.
    public static Sprite[] DomainIcons;
    /// Province kind icons in the order Home, Lord, Treasure, Elite, Boss. Set by GMUIRoot.
    public static Sprite[] KindIcons;
    static readonly string[] Kinds = { "Home", "Lord", "Treasure", "Elite", "Boss" };

    public static Sprite KindIcon(string kind)
    {
        int i = System.Array.IndexOf(Kinds, kind);
        if (i < 0) i = 2;
        return KindIcons != null && i < KindIcons.Length ? KindIcons[i] : null;
    }

    public static string KindWords(string kind)
    {
        switch (kind)
        {
            case "Home": return "Home";
            case "Lord": return "Lord";
            case "Elite": return "Elite";
            case "Boss": return "Boss";
            default: return "Treasure";
        }
    }

    /// One plain line on what waits in a province of this kind (UI wording; the rules are Core's).
    public static string KindHint(ProvinceView p)
    {
        string lord = string.IsNullOrEmpty(p.lordName) ? "its lord" : p.lordName;
        switch (p.kind)
        {
            case "Home": return "Your home province.";
            case "Lord": return "Clear the field, then duel " + lord + ". Win and you take a Lord\u2019s Sigil.";
            case "Elite": return "A champion leads the horde here.";
            case "Boss": return "The boss of this map: " + lord + ".";
            default: return "Clear the field. The captain comes at 3 in 4 dead.";   // round 40: every Hold is a Purge
        }
    }

    /// What a point in a Domain gives, from docs/design/GAME_LOOP.md (a proposal there; Ash is not listed yet).
    public static string PointsGive(Domain d)
    {
        switch (d)
        {
            case Domain.Iron: return "Damage and armour";
            case Domain.Frost: return "Area and slows";
            case Domain.Hex: return "Critical hits and curse damage";
            case Domain.Blood: return "Life steal and attack speed";
            case Domain.Bone: return "Projectiles and pierce";
            default: return "Not set yet";
        }
    }

    /// "+2 Frost   +1 Hex" in the Domain colours.
    public static string PaysText(ProvinceView p)
    {
        string s = "";
        if (p.amountA > 0) s += "<color=" + Hex(DomainColor(p.pointsA)) + ">+" + p.amountA + " " + DomainName(p.pointsA) + "</color>";
        if (p.amountB > 0) s += (s.Length > 0 ? "   " : "") + "<color=" + Hex(DomainColor(p.pointsB)) + ">+" + p.amountB + " " + DomainName(p.pointsB) + "</color>";
        return s.Length > 0 ? s : "Nothing";
    }

    /// A filler card such as Field Dressing (CardKind.Boon).
    /// Drops any sentence that talks about Domain ranks ("Bone rank 0 to 1", "Brittle Bones at 3"), in case one reaches a card.
    public static string NoRanks(string s)
    {
        if (string.IsNullOrEmpty(s) || s.IndexOf("rank", System.StringComparison.OrdinalIgnoreCase) < 0) return s ?? "";
        var parts = s.Split(new[] { ". ", ", " }, System.StringSplitOptions.RemoveEmptyEntries);
        var keep = new System.Collections.Generic.List<string>();
        foreach (var p in parts) if (p.IndexOf("rank", System.StringComparison.OrdinalIgnoreCase) < 0) keep.Add(p.Trim());
        return string.Join(". ", keep);
    }

    public static bool IsBoon(CardView c) { return c != null && c.kind == CardKind.Boon; }


    public static readonly Color Gold = new Color32(0xF2, 0xC2, 0x5A, 255);
    public static readonly Color Parchment = new Color32(0xF1, 0xE3, 0xC2, 255);
    public static readonly Color Dim = new Color32(0xB9, 0xA8, 0x8C, 255);
    public static readonly Color Green = new Color32(0x58, 0xE0, 0xA0, 255);
    public static readonly Color Red = new Color32(0xE8, 0x3A, 0x3A, 255);

    public static Color DomainColor(Domain d)
    {
        switch (d)
        {
            case Domain.Bone: return new Color32(0xEC, 0xDD, 0xA8, 255);   // ivory
            case Domain.Frost: return new Color32(0x58, 0xC8, 0xFF, 255);  // ice blue
            case Domain.Hex: return new Color32(0xB4, 0x6C, 0xFF, 255);    // violet
            case Domain.Ash: return new Color32(0xFF, 0x8A, 0x2E, 255);    // ember orange
            case Domain.Blood: return new Color32(0xD9, 0x77, 0x8B, 255);  // wine rose
            default: return new Color32(0x6F, 0xA8, 0xE8, 255);            // Iron: steel blue
        }
    }

    public static Sprite DomainIcon(Domain d)
    {
        // The old Bone glyph is a death skull. Use the owned Brittle glyph so a skull always denotes a loss on the map.
        if (d == Domain.Bone && GMMapArt.Current) return GMMapArt.Current.Sprite("ICON_DarkFantasy_Status_BrokenBones_01_Clean");
        int i = (int)d;
        return DomainIcons != null && i < DomainIcons.Length ? DomainIcons[i] : null;
    }

    public static string DomainName(Domain d) { return d.ToString(); }
    public static string FormName(Form f) { return f.ToString(); }

    /// A short plain gloss for the legend.
    public static string FormGloss(Form f)
    {
        switch (f)
        {
            case Form.Strike: return "a close hit";
            case Form.Projectile: return "a shot that flies";
            case Form.Zone: return "an area on the ground";
            case Form.Summon: return "an ally that fights";
            default: return "a defence";
        }
    }

    public static string KindName(CardKind k)
    {
        switch (k)
        {
            case CardKind.NewSkill: return "NEW SKILL";
            case CardKind.SkillLevel: return "SKILL LEVEL";
            case CardKind.Rune: return "RUNE";
            case CardKind.Evolution: return "EVOLUTION";
            case CardKind.Boon: return "BOON";
            default: return "KEYSTONE";
        }
    }

    public static string KindGloss(CardKind k)
    {
        switch (k)
        {
            case CardKind.NewSkill: return "adds a skill to your bar";
            case CardKind.SkillLevel: return "makes a skill you own stronger";
            case CardKind.Rune: return "changes how one skill behaves";
            case CardKind.Evolution: return "turns a skill into its final form";
            case CardKind.Boon: return "a one-off gift when nothing is left to learn";
            default: return "a rule that changes your whole build";
        }
    }

    public static Color KindColor(CardKind k)
    {
        switch (k)
        {
            case CardKind.NewSkill: return Green;
            case CardKind.SkillLevel: return Parchment;
            case CardKind.Rune: return new Color32(0x6C, 0xD8, 0xFF, 255);
            case CardKind.Evolution: return Gold;
            case CardKind.Boon: return Green;
            default: return new Color32(0xFF, 0x6A, 0x3C, 255);
        }
    }

    // ---- round 17: card tags and the card background palettes (docs/briefs/r17_cards_and_skills.md, section A)

    public static Color TagColor(string tag)
    {
        switch (tag)
        {
            case "NEW SKILL": return Green;
            case "UPGRADE": return Parchment;
            case "MASTERY": return Gold;
            case "RUNE": return new Color32(0x6C, 0xD8, 0xFF, 255);
            case "PASSIVE": return new Color32(0xC9, 0xA0, 0xFF, 255);
            case "EVOLUTION": return Gold;
            case "BOON": return Green;
            case "GIFT": return new Color32(0x90, 0xD9, 0xC9, 255);
            case "PACT": return new Color32(0xFF, 0x6A, 0x5A, 255);
            case "CHOICE": return Parchment;
            case "CURSE": return new Color32(0xB8, 0xA0, 0xF0, 255);   // cold violet, as VFX's curse ring (not red)
            case "REFUSE": return Parchment;
            default: return new Color32(0xFF, 0x6A, 0x3C, 255);   // KEYSTONE
        }
    }

    public static string TagGloss(string tag)
    {
        switch (tag)
        {
            case "NEW SKILL": return "adds a skill to your belt";
            case "UPGRADE": return "makes a skill you own stronger";
            case "MASTERY": return "changes what a skill does";
            case "RUNE": return "changes how one skill behaves";
            case "PASSIVE": return "boosts a stat you keep on victory";
            case "EVOLUTION": return "turns a skill into its final form";
            case "BOON": return "a one-off gift when nothing is left to learn";
            case "GIFT": return "lasts until this battle ends";
            case "PACT": return "costs something now and gives something now";
            case "CHOICE": return "how the last minute will go";
            case "CURSE": return "lasts until the Arena ends; the Champion pays for it; dying loses the wagered gear";
            case "REFUSE": return "fight on as you are";
            default: return "a rule that changes your whole build";
        }
    }

    /// The rare cards get a gold frame.
    public static bool GoldFrame(string tag) { return tag == "MASTERY" || tag == "EVOLUTION" || tag == "KEYSTONE"; }

    static Color H(int rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }

    // ---- cards v2 (docs/briefs/r17_cards_v2.md): Domain colours by depth. Lit = behind the icon, Body = the cloth,
    // Edge = corners, stat panel and foot. Index 6 = no Domain (a passive that belongs to none).
    static readonly int[] lit = { 0xA07C22, 0x1489AA, 0x6A2CC0, 0xB4521A, 0xA65569, 0x2E62B8, 0x6E4A1E };
    static readonly int[] body = { 0x6E5416, 0x0A566E, 0x42188A, 0x7A340C, 0x6E1F33, 0x173A7A, 0x4A3014 };
    static readonly int[] edge = { 0x241A06, 0x031E2A, 0x160632, 0x2A1004, 0x2A0408, 0x081430, 0x1A1006 };
    static readonly int[] metal = { 0xE8D9AC, 0xBFE4F2, 0xA884C4, 0xD08A4A, 0xD9778B, 0x8FA6C8, 0xB8905A };
    static int Di(Domain d, bool neutral) { return neutral ? 6 : Mathf.Clamp((int)d, 0, 5); }
    public static Color CardLit(Domain d, bool neutral) { return H(lit[Di(d, neutral)]); }
    public static Color CardBody(Domain d, bool neutral) { return H(body[Di(d, neutral)]); }
    public static Color CardEdge(Domain d, bool neutral) { return H(edge[Di(d, neutral)]); }
    /// The frame's metal per Domain (a tint on Synty's neutral iron).
    public static Color CardMetal(Domain d, bool neutral) { return H(metal[Di(d, neutral)]); }
    public static readonly Color EmberGold = H(0xF2B040);
    public static readonly Color NeutralAccent = H(0xF2C25A);

    /// Centres a text by its DRAWN glyphs (not its line box) on its layout position plus 'basePos'.
    /// Digits and capitals in our fonts sit above the line box's centre, so plain Center alignment looks high.
    public static void CentreInk(TMPro.TMP_Text t, Vector2 basePos)
    {
        if (t == null) return;
        var rt = t.rectTransform;
        rt.anchoredPosition = basePos;
        t.ForceMeshUpdate(true, true);
        if (t.textInfo == null || t.textInfo.characterCount == 0) return;
        var b = t.textBounds;
        Vector2 off = (Vector2)b.center - rt.rect.center;
        rt.anchoredPosition = basePos - off;
    }

    public static bool IsMarch(ProvinceView p) { return p != null && p.battle == "March"; }

    /// "Hex Shrine": the province's site with its Domain, as the objective text names it.
    public static string SiteName(ProvinceView p) { return DomainName(p.domain) + " " + p.site; }

    public static string BattleHint(ProvinceView p)
    {
        return IsMarch(p) ? "Fight down the road to the " + (p.site ?? "site").ToLowerInvariant() + "." : "Clear the field. The captain comes at 3 in 4 dead.";
    }

    public static ProvinceView FindProvince(string name)
    {
        if (GameState.Provinces != null && !string.IsNullOrEmpty(name))
            foreach (var p in GameState.Provinces) if (p != null && p.name == name) return p;
        return null;
    }

    public static string Hex(Color c) { return "#" + ColorUtility.ToHtmlStringRGB(c); }

    public static string Clock(float seconds)
    {
        int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return (s / 60) + ":" + (s % 60).ToString("00");
    }

    /// Core's footers may carry "->" or "·"; the owner found those signs unclear, so they become words.
    public static string Plain(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace(" \u2192 ", " to ").Replace("\u2192", " to ").Replace(" -> ", " to ").Replace("->", " to ").Replace(" · ", ", ").Replace("·", ", ");
    }
}
