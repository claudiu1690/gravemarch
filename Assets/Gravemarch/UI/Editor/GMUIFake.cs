#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

/// Gravemarch UI harness: fake GameState for screenshots. Every name and number here is placeholder test data
/// for the UI shots, not game design.
public static class GMUIFake
{
    static SkillView Skill(string id, string name, string key, Domain d, Form f, int level, float cd, bool evolved, params string[] runes)
    {
        return new SkillView { id = id, name = name, key = key, domain = d, form = f, level = level, cooldown01 = cd, evolved = evolved, runes = new List<string>(runes) };
    }

    public static void Fill()
    {
        GameState.Hp = 742; GameState.HpMax = 1100; GameState.Resource01 = 0.64f; GameState.Ultimate01 = 1f;
        GameState.Level = 14; GameState.Xp01 = 0.58f;
        GameState.Flasks = 2; GameState.FlasksMax = 3; GameState.DodgeCharges = 1; GameState.DodgeChargesMax = 2;
        GameState.Skills = new List<SkillView>
        {
            Skill("arc", "Riving Arc", "LMB", Domain.Blood, Form.Strike, 4, 0f, false, "Echo", "Hungering"),
            Skill("lance", "Grave Lance", "RMB", Domain.Bone, Form.Projectile, 3, 0.35f, false, "Volley"),
            Skill("rime", "Rime Circle", "Q", Domain.Frost, Form.Zone, 2, 0f, false),
            Skill("host", "Cinder Hounds", "E", Domain.Ash, Form.Summon, 5, 0.72f, true, "Kindled", "Lingering", "Detonate"),
            Skill("ward", "Iron Vigil", "R", Domain.Iron, Form.Ward, 1, 0f, false),
        };
        GameState.Ultimate = Skill("ult", "Skybreaker", "X", Domain.Hex, Form.Zone, 1, 0f, false);
        GameState.Ranks = new Dictionary<Domain, int> { { Domain.Bone, 2 }, { Domain.Frost, 1 }, { Domain.Hex, 1 }, { Domain.Ash, 3 }, { Domain.Blood, 4 }, { Domain.Iron, 0 } };
        GameState.ProvinceName = "Brandholt"; GameState.HasObjectivePoint = false; GameState.BattleKind = "Hold"; GameState.RunTime = 142; GameState.ObjectiveTimeLeft = 58;
        GameState.ObjectiveText = "HOLD THE FIELD"; GameState.Objective01 = 0.62f; GameState.Kills = 318;
        GameState.BossName = null; GameState.Boss01 = -1f;
        GameState.HeroDraft = new HeroLook { name = "Marshal", masculine01 = 0.8f, heavy01 = 0.4f, muscular01 = 0.6f, head = 2, hair = 4, beard = 1, skinTone = 2, hairColour = 5 };
        GameState.HeroLimits = new HeroLookLimits
        {
            skinToneSwatches = new[] { C(0xF3D2B8), C(0xE2B48E), C(0xC68F65), C(0xA0683F), C(0x7A4A2B), C(0x4E2E1C) },
            hairColourSwatches = new[] { C(0x17120F), C(0x3B2617), C(0x6B4423), C(0xA9742E), C(0xD9B36A), C(0x9C2F1B), C(0x8C8C8C), C(0xECE7DD) },
        };
        // conquest map: World's 20 provinces (ids, names, factions, kinds and Domain pairs from World/README.md 5a).
        // Amounts, lord names and which provinces are held are placeholder test data. Positions are the banners in
        // World's still wide_02 (the harness has no map camera, so mapPosition is canvas x,z here).
        GameState.Provinces = new List<ProvinceView>
        {
            P("gallowgate", "Gallowgate", "Marshal\u2019s Host", "Home", "", Domain.Iron, 0, Domain.Iron, 0, 1, 955, 960),
            P("cold_harrow", "Cold Harrow", "Pale Court", "Treasure", "", Domain.Bone, 2, Domain.Frost, 1, 1, 795, 765),
            P("blackfen", "Blackfen", "Pale Court", "Elite", "", Domain.Hex, 2, Domain.Bone, 1, 2, 500, 760),
            P("redwater", "Redwater Ford", "Cinder Host", "Treasure", "", Domain.Blood, 2, Domain.Iron, 1, 1, 1115, 765),
            P("cinderwick", "Cinderwick", "Cinder Host", "Elite", "", Domain.Iron, 2, Domain.Blood, 1, 2, 1415, 765),
            P("mirewake", "Mirewake", "Pale Court", "Treasure", "", Domain.Hex, 2, Domain.Frost, 1, 0, 360, 595),
            P("graven_hollow", "Graven Hollow", "Pale Court", "Lord", "The Hollow Warden", Domain.Bone, 2, Domain.Hex, 1, 1, 660, 595),
            P("emberford", "Emberford", "Cinder Host", "Treasure", "", Domain.Blood, 2, Domain.Iron, 1, 1, 955, 595),
            P("brandholt", "Brandholt", "Cinder Host", "Lord", "Brand the Reeve", Domain.Iron, 2, Domain.Blood, 1, 2, 1255, 595),
            P("scorchmoor", "Scorchmoor", "Cinder Host", "Treasure", "", Domain.Blood, 2, Domain.Iron, 1, 0, 1550, 595),
            P("rimewatch", "Rimewatch", "Pale Court", "Elite", "", Domain.Frost, 2, Domain.Bone, 1, 2, 530, 440),
            P("hollowfane", "Hollowfane", "Pale Court", "Elite", "", Domain.Hex, 2, Domain.Frost, 1, 2, 805, 435),
            P("vesper_abbey", "Vesper Abbey", "Cinder Host", "Elite", "", Domain.Iron, 2, Domain.Blood, 1, 2, 1105, 435),
            P("ironmaw", "Ironmaw", "Cinder Host", "Treasure", "", Domain.Iron, 2, Domain.Blood, 1, 0, 1385, 435),
            P("hoarfell", "Hoarfell", "Pale Court", "Treasure", "", Domain.Frost, 2, Domain.Hex, 1, 0, 400, 290),
            P("marrowgate", "Marrowgate", "Pale Court", "Lord", "The Marrow Baron", Domain.Bone, 2, Domain.Frost, 1, 0, 680, 290),
            P("pale_causeway", "The Pale Causeway", "Pale Court", "Lord", "The Causeway Abbot", Domain.Bone, 2, Domain.Hex, 1, 0, 955, 300),
            P("sanguine_stair", "The Sanguine Stair", "Cinder Host", "Lord", "Sister Maren", Domain.Blood, 2, Domain.Iron, 1, 0, 1235, 290),
            P("cinder_seat", "The Cinder Seat", "Cinder Host", "Elite", "", Domain.Iron, 2, Domain.Blood, 1, 0, 1510, 290),
            P("pale_keep", "The Pale Keep", "Pale Court", "Boss", "The Pale King", Domain.Bone, 3, Domain.Hex, 2, 0, 955, 150),
        };
        GameState.SelectedProvinceId = "brandholt";
        GameState.MapProvincesHeld = 5; GameState.MapProvincesTotal = 20;
        GameState.DomainPoints = new Dictionary<Domain, int> { { Domain.Bone, 2 }, { Domain.Frost, 0 }, { Domain.Hex, 2 }, { Domain.Ash, 0 }, { Domain.Blood, 0 }, { Domain.Iron, 3 } };
        GameState.Sigils = new List<SigilView>
        {
            new SigilView { id = "bone_tide", name = "Grave Tide", lordName = "The Lord of Cold Harrow", domain = Domain.Bone, effect = "A wave of bone sweeps out from you and knocks the horde back." },
            new SigilView { id = "frost_verdict", name = "Winter Verdict", lordName = "The Rime Baron", domain = Domain.Frost, effect = "Freezes every enemy near you for three seconds." },
        };
        GameState.CarriedSigilId = "bone_tide"; GameState.HasLordSigil = true; GameState.LordSigil01 = 1f;
        GameState.AutoAim = true; GameState.FlaskFill01 = 0.6f;
        // opening hand: six placeholder abilities, two may be picked (as after holding five provinces)
        GameState.HandOptions = new List<SkillView>
        {
            Skill("cleave", "Marshal\u2019s Cleave", "", Domain.Iron, Form.Strike, 1, 0f, false),
            Skill("bulwark", "Bulwark", "", Domain.Iron, Form.Ward, 1, 0f, false),
            Skill("spikes", "Grave Spikes", "", Domain.Bone, Form.Zone, 1, 0f, false),
            Skill("shards", "Marrow Shards", "", Domain.Bone, Form.Projectile, 1, 0f, false),
            Skill("witchmark", "Witchmark", "", Domain.Hex, Form.Zone, 1, 0f, false),
            Skill("aegis", "Crimson Aegis", "", Domain.Blood, Form.Ward, 1, 0f, false),
        };
        GameState.DomainStats = new Dictionary<Domain, string> { { Domain.Iron, "+8% damage, take 8% less damage" }, { Domain.Bone, "+1 projectile, pierce 1 more enemy" }, { Domain.Hex, "+6% critical chance" } };
        GameState.DomainStatEach = new Dictionary<Domain, string> { { Domain.Frost, "+5% area, slows 4% more" }, { Domain.Blood, "+2% life steal, +3% attack speed" }, { Domain.Ash, "+4% burn damage" } };
        GameState.HandOptions.RemoveRange(2, 4); GameState.HandSize = 1; GameState.HandPicks = new List<string> { "cleave" }; GameState.ProvinceDepth = 2;
    }

    /// state: 0 locked, 1 held, 2 open to attack. px, py: the banner's pixel position in World's 1920x1080 still.
    static ProvinceView P(string id, string name, string faction, string kind, string lord, Domain a, int na, Domain b, int nb, int state, int px, int py)
    {
        return new ProvinceView
        {
            id = id, name = name, kind = kind, lordName = lord, pointsA = a, amountA = na, pointsB = b, amountB = nb, domain = a, faction = faction, site = "",
            held = state == 1, attackable = state == 2, isStronghold = kind == "Boss", battle = "Hold",
            mapPosition = new Vector3((px - 960) * 2f, 0, (540 - py) * 2f + 56f),
        };
    }

    static Color C(int rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }



    public static List<CardView> Cards(int set)
    {
        if (set == 1)
            return new List<CardView>
            {
                new CardView { kind = CardKind.Evolution, title = "Crimson Wheel", subtitle = "Evolves Riving Arc", effect = "The arc becomes a full circle that spins three times and heals you for part of the damage.", domain = Domain.Blood, form = Form.Strike, footer = "Blood rank 4" },
                new CardView { kind = CardKind.Keystone, title = "Bloodprice", subtitle = "Keystone", effect = "Skills cost 3% of your health and heal 6% of the damage they deal.", domain = Domain.Blood, form = Form.Strike, footer = "Blood keystone" },
                new CardView { kind = CardKind.Boon, title = "Field Dressing", subtitle = "Every ability is at its peak", effect = "Heal 35% of your life and fill half a flask charge.", domain = Domain.Blood, form = Form.Ward, footer = "Offered when nothing is left to learn" },
            };
        return new List<CardView>
        {
            new CardView { kind = CardKind.SkillLevel, title = "Riving Arc", subtitle = "Level 5 of 5", effect = "The arc is 20% wider and deals 25% more damage.", domain = Domain.Blood, form = Form.Strike, footer = "Blood rank 4 \u2192 5 \u00B7 Red Thirst at 6" },
            new CardView { kind = CardKind.NewSkill, title = "Hexbrand", subtitle = "New skill", effect = "Marks the ground. Enemies inside take 30% more damage from every source for 6 seconds.", domain = Domain.Hex, form = Form.Zone, footer = "Hex rank 1 \u2192 2" },
            new CardView { kind = CardKind.Rune, title = "Echo", subtitle = "Rune for Rime Circle", effect = "The circle casts a second time, one second later, at half size.", domain = Domain.Frost, form = Form.Zone, footer = "Frost rune, socket 1 of 3" },
        };
    }

    public static RunResult Result(bool won, string province = "Brandholt", Domain domain = Domain.Iron, string battle = "Hold", string siteName = "")
    {
        return new RunResult
        {
            won = won, provinceName = province, domain = domain, battle = battle, siteName = siteName, time = won ? 214 : 167, level = won ? 17 : 13, kills = won ? 486 : 301, elitesSlain = won ? 3 : 1,
            damageTaken = won ? 1840 : 2630, flasksUsed = won ? 2 : 3,
            ranks = new Dictionary<Domain, int> { { Domain.Bone, 2 }, { Domain.Frost, 1 }, { Domain.Hex, 1 }, { Domain.Ash, 3 }, { Domain.Blood, 4 }, { Domain.Iron, 0 } },
            damageShare = new List<(string skill, float share)> { ("Riving Arc", 0.41f), ("Cinder Hounds", 0.27f), ("Grave Lance", 0.17f), ("Rime Circle", 0.09f), ("Skybreaker", 0.06f) },
        };
    }
}
#endif
