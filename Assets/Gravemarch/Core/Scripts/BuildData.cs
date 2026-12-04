using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Skill and Domain definitions. Conquest points unlock the four Domains' bonuses at 3, 6 and 9.
    public enum Status { Chill, Freeze, Curse, Bleed, Stagger, Brittle }

    public class SkillDef
    {
        public string id, name, icon, line;   // line: one plain sentence for cards (<= 110 chars)
        public string hero = "";
        internal SkillDef WithText(string title, string description)
        {
            var def = (SkillDef)MemberwiseClone();
            def.name = title; def.line = description;
            return def;
        }
        public bool noDomain; public Domain domain; public Form form;
        public float cooldown, power;          // power: damage as a multiple of the hero's base hit
        public string evolution;               // id of its EvolutionDef, or null
    }

    public class RuneDef { public string id, name, line; public Form form; }
    public class EvolutionDef { public string id, name, skill, line; }
    public class KeystoneDef { public string id, name, line; }
    public class DominionDef { public Domain domain; public int rank; public string name, line; }

    public static class BuildData
    {
        public static readonly Domain[] Domains = { Domain.Frost, Domain.Hex, Domain.Blood, Domain.Bone };

        public static readonly List<SkillDef> Skills = new()
        {
            // round 17 (brief C): cooldowns match the game (Bulwark 8, Hoarfrost 6, Shards 1, Grave Circle's pulse 5; kill- and
            // fill-driven skills 0); the sentences carry no numbers (the stat rows do)
            new SkillDef { id = "cleave", hero = "knight", name = "Weapon Attack", noDomain = true, domain = Domain.Iron, form = Form.Strike, cooldown = 4f, power = 2.6f, icon = "attack",
                line = "You swing your weapon at nearby foes.", evolution = "verdict" },
            new SkillDef { id = "bulwark", hero = "", name = "Bulwark", noDomain = true, domain = Domain.Iron, form = Form.Ward, cooldown = 8f, power = 1.4f, icon = "fortify",
                line = "A ward soaks one blow whole, then breaks in an iron burst." },
            new SkillDef { id = "lance", hero = "sorcerer", name = "Rime Lance", domain = Domain.Frost, form = Form.Projectile, cooldown = 2.5f, power = 1.6f, icon = "ice",
                line = "An ice lance flies at your target, piercing foes and Chilling them.", evolution = "winterspear" },
            new SkillDef { id = "hoarfrost", hero = "sorcerer", name = "Hoarfrost Field", domain = Domain.Frost, form = Form.Zone, cooldown = 6f, power = 0.55f, icon = "cold",
                line = "A field of frost damages and Chills enemies caught inside." },
            new SkillDef { id = "witchmark", hero = "sorcerer", name = "Witchmark", domain = Domain.Hex, form = Form.Projectile, cooldown = 3f, power = 1.5f, icon = "curse",
                line = "A seeking bolt Curses a foe; the Curse jumps on when it dies." },
            new SkillDef { id = "gravecircle", hero = "", name = "Grave Circle", domain = Domain.Hex, form = Form.Zone, cooldown = 5f, power = 0.5f, icon = "curse3",
                line = "A ring of grave-light stays at your feet, hurting and Cursing what stands in it." },
            new SkillDef { id = "harvest", hero = "knight", name = "Red Harvest", domain = Domain.Blood, form = Form.Strike, cooldown = 0f, power = 2.0f, icon = "bleed",
                line = "After enough kills you spin: all around you Bleed and each foe hit heals you." },
            new SkillDef { id = "aegis", hero = "", name = "Crimson Aegis", domain = Domain.Blood, form = Form.Ward, cooldown = 0f, power = 1.2f, icon = "vampiric",
                line = "Healing past full life fills a blood shield; when full it bursts and foes Bleed." },
            // Bone without the raised dead (the owner dropped the Host): Bone makes foes Brittle, so they take more damage
            new SkillDef { id = "spikes", hero = "sorcerer", name = "Grave Spikes", domain = Domain.Bone, form = Form.Strike, cooldown = 5f, power = 1.5f, icon = "bones",
                line = "Bone spikes erupt in a line at the thickest crowd, and on every roll. Foes hit turn Brittle." },
            new SkillDef { id = "shards", hero = "sorcerer", name = "Marrow Shards", domain = Domain.Bone, form = Form.Projectile, cooldown = 1f, power = 0.9f, icon = "dead",
                line = "A bone shard flies at the nearest foe on any side, making it Brittle." },
            new SkillDef { id = "bolt", hero = "sorcerer", name = "Staff Bolt", noDomain = true, domain = Domain.Iron, form = Form.Projectile, cooldown = 1f, power = 1.3f, icon = "curse",
                line = "A bolt flies from your staff at the nearest foe and passes through it.", evolution = "boltstorm" },
            new SkillDef { id = "rimesweep", hero = "knight", name = "Rime Sweep", domain = Domain.Frost, form = Form.Strike, cooldown = 4.5f, power = 1.9f, icon = "cold",
                line = "When a foe is close, you sweep low and Chill everything you hit." },
            new SkillDef { id = "shatterblow", hero = "knight", name = "Shatterblow", domain = Domain.Frost, form = Form.Strike, cooldown = 7f, power = 3.0f, icon = "ice",
                line = "An overhead blow. A frozen foe hit by it shatters and hurts those around it." },
            new SkillDef { id = "markingthrust", hero = "knight", name = "Marking Thrust", domain = Domain.Hex, form = Form.Strike, cooldown = 5f, power = 1.4f, icon = "curse",
                line = "A long thrust through a line of foes. All of them are Cursed." },
            new SkillDef { id = "headsmansleap", hero = "knight", name = "Headsman's Leap", domain = Domain.Hex, form = Form.Strike, cooldown = 10f, power = 1.6f, icon = "curse3",
                line = "You leap at a foe ahead, aiming for the thickest group. Foes hit are Cursed." },
            new SkillDef { id = "rendingflurry", hero = "knight", name = "Rending Flurry", domain = Domain.Blood, form = Form.Strike, cooldown = 4.5f, power = 0.8f, icon = "bleed",
                line = "Three fast cuts in front of you. Foes hit Bleed." },
            new SkillDef { id = "bonebreaker", hero = "knight", name = "Bonebreaker", domain = Domain.Bone, form = Form.Strike, cooldown = 6f, power = 1.7f, icon = "bones",
                line = "A kick that throws foes back and makes them Brittle." },
            new SkillDef { id = "gravequake", hero = "knight", name = "Grave Quake", domain = Domain.Bone, form = Form.Strike, cooldown = 7f, power = 1.5f, icon = "dead",
                line = "When a foe is in reach, you strike the ground. Foes around you stagger and turn Brittle." },
            // step 8A.2 (wave 2, offered again 2026-12-04 with their own effects)
            new SkillDef { id = "rimestomp", hero = "knight", name = "Rime Stomp", domain = Domain.Frost, form = Form.Strike, cooldown = 8f, power = 1.2f, icon = "cold",
                line = "When a foe is close, you stamp the ground. Foes around you are Chilled and the nearest freeze." },
            new SkillDef { id = "doomingblow", hero = "knight", name = "Dooming Blow", domain = Domain.Hex, form = Form.Strike, cooldown = 6f, power = 2.2f, icon = "curse",
                line = "A pommel blow to the strongest foe near you. It always crits and Curses." },
            new SkillDef { id = "warcry", hero = "knight", name = "War Cry", domain = Domain.Blood, form = Form.Ward, cooldown = 14f, power = 0f, icon = "vampiric",
                line = "When a foe is within 6 m, you roar. For a short time you attack faster and your hits heal you more." },
            // step 8: Onslaught (wave 2) left out: no owned clip passed Gate 0 (lead, 2026-11-28); parked for step 9
            new SkillDef { id = "glyph", hero = "sorcerer", name = "Withering Glyph", domain = Domain.Hex, form = Form.Zone, cooldown = 7f, power = 1.8f, icon = "curse3",
                line = "A glyph on the ground. It goes off when stepped on, Cursing and slowing foes." },
            new SkillDef { id = "bloodray", hero = "sorcerer", name = "Blood Ray", domain = Domain.Blood, form = Form.Projectile, cooldown = 6f, power = 0.35f, icon = "bleed",
                line = "A beam held on one line. Foes in it Bleed and you are healed a little." },
            new SkillDef { id = "redtide", hero = "sorcerer", name = "Red Tide", domain = Domain.Blood, form = Form.Zone, cooldown = 10f, power = 1.6f, icon = "vampiric",
                line = "A blast around you. Foes are thrown back and Bleed." },
        };

        /// Twelve runes, three per Form. They change how a skill behaves, not its numbers; one rune fits every skill of its Form.
        static BuildData() => Skills.AddRange(SorcererSkills.AdditionalSkills);

        public static readonly List<RuneDef> Runes = new()
        {
            new RuneDef { id = "echo", name = "Echo", form = Form.Strike, line = "The strike repeats 0.4 s later at 60%." },
            new RuneDef { id = "sundering", name = "Sundering", form = Form.Strike, line = "The strike leaves a fissure that burns the ground for 2.5 s." },
            new RuneDef { id = "onslaught", name = "Onslaught", form = Form.Strike, line = "You lunge 4 m before the strike, cutting through everything on the way." },
            new RuneDef { id = "fork", name = "Fork", form = Form.Projectile, line = "On its first kill the projectile splits into three." },
            new RuneDef { id = "volley", name = "Volley", form = Form.Projectile, line = "Fires three in a fan, each at 60%." },
            new RuneDef { id = "returning", name = "Returning", form = Form.Projectile, line = "At the end of its flight the projectile flies back to you, hitting again." },
            new RuneDef { id = "drifting", name = "Drifting", form = Form.Zone, line = "The zone is cast on you and follows you." },
            new RuneDef { id = "collapse", name = "Collapse", form = Form.Zone, line = "When the zone ends it drags foes to its centre and bursts." },
            new RuneDef { id = "spreading", name = "Spreading", form = Form.Zone, line = "A foe that dies inside leaves a small copy of the zone (3 per cast)." },
            new RuneDef { id = "thorned", name = "Thorned", form = Form.Ward, line = "While the ward holds, anything that hits you takes the blow back and more." },
            new RuneDef { id = "shattering", name = "Shattering", form = Form.Ward, line = "When the ward ends it bursts outward, hurting everything near you." },
            new RuneDef { id = "rallying", name = "Rallying", form = Form.Ward, line = "Raising the ward refills your dodges and quickens you for 3 s." },
        };

        public static readonly List<EvolutionDef> Evolutions = new()
        {
            new EvolutionDef { id = "verdict", name = "Sundering Verdict", skill = "cleave", line = "The cleave becomes three shockwaves rolling ahead." },
            new EvolutionDef { id = "boltstorm", name = "Bolt Storm", skill = "bolt", line = "Every bolt is a fan of three." },
            new EvolutionDef { id = "winterspear", name = "Winter's Spear", skill = "lance", line = "The lance ends in a freezing nova that locks every foe nearby in ice." },
        };

        public static readonly List<KeystoneDef> Keystones = new()
        {
            new KeystoneDef { id = "bloodprice", name = "Bloodprice", line = "No cooldowns. Each cast costs 3% of your life; 6% of skill damage heals you." },
            new KeystoneDef { id = "unmoved", name = "Unmoved", line = "You cannot dodge. You take 25% less damage and every attacker takes your Ward blow." },
        };

        public static readonly List<DominionDef> Dominions = new()
        {
            new DominionDef { domain = Domain.Frost, rank = 3, name = "Deep Chill", line = DomainRules.Effect(Domain.Frost, 3) },
            new DominionDef { domain = Domain.Frost, rank = 6, name = "Shatter", line = DomainRules.Effect(Domain.Frost, 6) },
            new DominionDef { domain = Domain.Frost, rank = 9, name = "Long Winter", line = DomainRules.Effect(Domain.Frost, 9) },
            new DominionDef { domain = Domain.Hex, rank = 3, name = "Marked Flesh", line = DomainRules.Effect(Domain.Hex, 3) },
            new DominionDef { domain = Domain.Hex, rank = 6, name = "Contagion", line = DomainRules.Effect(Domain.Hex, 6) },
            new DominionDef { domain = Domain.Hex, rank = 9, name = "Last Rite", line = DomainRules.Effect(Domain.Hex, 9) },
            new DominionDef { domain = Domain.Blood, rank = 3, name = "Red Thirst", line = DomainRules.Effect(Domain.Blood, 3) },
            new DominionDef { domain = Domain.Blood, rank = 6, name = "Open Veins", line = DomainRules.Effect(Domain.Blood, 6) },
            new DominionDef { domain = Domain.Blood, rank = 9, name = "Bloodburst", line = DomainRules.Effect(Domain.Blood, 9) },
            new DominionDef { domain = Domain.Bone, rank = 3, name = "Brittle Bones", line = DomainRules.Effect(Domain.Bone, 3) },
            new DominionDef { domain = Domain.Bone, rank = 6, name = "Ossuary", line = DomainRules.Effect(Domain.Bone, 6) },
            new DominionDef { domain = Domain.Bone, rank = 9, name = "Charnel Crown", line = DomainRules.Effect(Domain.Bone, 9) },
        };

        static readonly SkillDef oldCleave = Skills.Find(s => s.id == "cleave").WithText("Marshal's Cleave",
            "Some sword swings become a wide cleave that staggers and throws foes back.");
        public static SkillDef Skill(string id) => id == "cleave" && HeroKit.OldKnight ? oldCleave : Skills.Find(s => s.id == id);
        public static RuneDef Rune(string id) => Runes.Find(s => s.id == id);
        static readonly EvolutionDef oldVerdict = new() { id = "verdict", name = "Sundering Verdict", skill = "cleave",
            line = "The cleave becomes three shockwaves rolling 10 m ahead, each one staggering." };
        public static EvolutionDef Evolution(string id) => id == "verdict" && HeroKit.OldKnight ? oldVerdict : Evolutions.Find(s => s.id == id);
        public static KeystoneDef Keystone(string id) => Keystones.Find(s => s.id == id);
        public static DominionDef Dominion(Domain d, int rank) => Dominions?.Find(x => x != null && x.domain == d && x.rank == rank);

        public static Color DomainColour(Domain d) => d switch
        {
            Domain.Iron => new Color32(0x6F, 0xA8, 0xE8, 255),   // round 17 (owner chose Domain-coloured cards): GMUIStyle's steel blue (was orange)
            Domain.Frost => new Color(0.35f, 0.8f, 1f),
            Domain.Hex => new Color(0.72f, 0.35f, 1f),
            Domain.Blood => new Color(0.95f, 0.12f, 0.16f),
            Domain.Ash => new Color(1f, 0.4f, 0.1f),
            _ => new Color(0.85f, 0.9f, 0.75f),
        };

        // Bands end at the conquest's target levels. A normal Hold pays XP for kills throughout.
        static readonly (int end, int cost)[] Bands = { (21, 850), (28, 1200), (40, 1400), (55, 1680), (79, 2100) };
        const int LateCost = 2800;
        const int EarlySlope = 35, EarlyBase = 5;

        public static int XpToNext(int level)
        {
            level = System.Math.Max(1, level);
            if (Battle.OldThreat) return (int)System.Math.Min(int.MaxValue, 50L * level);
            if (level < 13) return EarlySlope * level + EarlyBase;
            foreach (var band in Bands) if (level < band.end) return band.cost;
            return LateCost;
        }

        public static long CumXp(int level)
        {
            level = System.Math.Max(1, level);
            if (Battle.OldThreat)
            {
                long steps = System.Math.Min(level - 1, int.MaxValue / 50);
                return 25L * steps * (steps + 1) + (level - 1 - steps) * int.MaxValue;
            }
            int start = System.Math.Min(level, 13);
            long total = (long)EarlySlope * start * (start - 1) / 2 + EarlyBase * (start - 1);
            foreach (var band in Bands)
            {
                int steps = System.Math.Min(level, band.end) - start;
                total += steps * band.cost;
                start += steps;
            }
            return total + (long)(level - start) * LateCost;
        }

        public static float CumXp(float level)
        {
            if (level >= int.MaxValue) return CumXp(int.MaxValue);
            int whole = Mathf.Max(1, Mathf.FloorToInt(level));
            return CumXp(whole) + Mathf.Max(0f, level - whole) * XpToNext(whole);
        }

        public static int BattlePicks(int won) => won switch {
            0 => 12, 1 => 8, 2 => 7, < 5 => 6, < 8 => 5, < 14 => 4, _ => 3
        };
    }
}
