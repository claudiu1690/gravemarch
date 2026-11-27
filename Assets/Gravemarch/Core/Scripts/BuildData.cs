using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// The POC build content (2026-11-17), from concepts v3 §2.2: skills tagged Form x Domain, runes written per Form,
    /// Dominions at Domain rank 3/6/9, two evolutions, two keystones. Four Domains are used: Iron (the Knight-Marshal's),
    /// Frost and Hex (Pale Court land, so held provinces feed them) and Blood. Numbers are first-pass and untested.
    public enum Status { Chill, Freeze, Curse, Bleed, Stagger, Brittle }

    public class SkillDef
    {
        public string id, name, icon, line;   // line: one plain sentence for cards (<= 110 chars)
        public Domain domain; public Form form;
        public float cooldown, power;          // power: damage as a multiple of the hero's base hit
        public string evolution;               // id of its EvolutionDef, or null
    }

    public class RuneDef { public string id, name, line; public Form form; }
    public class EvolutionDef { public string id, name, skill, line; }
    public class KeystoneDef { public string id, name, line; }
    public class DominionDef { public Domain domain; public int rank; public string name, line; }

    public static class BuildData
    {
        public static readonly Domain[] Domains = { Domain.Iron, Domain.Frost, Domain.Hex, Domain.Blood, Domain.Bone };

        public static readonly List<SkillDef> Skills = new()
        {
            // round 17 (brief C): cooldowns match the game (Bulwark 8, Hoarfrost 6, Shards 1, Grave Circle's pulse 5; kill- and
            // fill-driven skills 0); the sentences carry no numbers (the stat rows do)
            new SkillDef { id = "cleave", name = "Marshal's Cleave", domain = Domain.Iron, form = Form.Strike, cooldown = 4f, power = 2.6f, icon = "attack",
                line = "Some sword swings become a wide cleave that staggers and throws foes back.", evolution = "verdict" },
            new SkillDef { id = "bulwark", name = "Bulwark", domain = Domain.Iron, form = Form.Ward, cooldown = 8f, power = 1.4f, icon = "fortify",
                line = "A ward soaks one blow whole, then breaks in an iron burst." },
            new SkillDef { id = "lance", name = "Rime Lance", domain = Domain.Frost, form = Form.Projectile, cooldown = 2.5f, power = 1.6f, icon = "ice",
                line = "An ice lance flies at your target, piercing foes and Chilling them.", evolution = "winterspear" },
            new SkillDef { id = "hoarfrost", name = "Hoarfrost Field", domain = Domain.Frost, form = Form.Zone, cooldown = 6f, power = 0.55f, icon = "cold",
                line = "A field of frost damages and Chills enemies caught inside." },
            new SkillDef { id = "witchmark", name = "Witchmark", domain = Domain.Hex, form = Form.Projectile, cooldown = 3f, power = 1.5f, icon = "curse",
                line = "A seeking bolt Curses a foe; the Curse jumps on when it dies." },
            new SkillDef { id = "gravecircle", name = "Grave Circle", domain = Domain.Hex, form = Form.Zone, cooldown = 5f, power = 0.5f, icon = "curse3",
                line = "A ring of grave-light stays at your feet, hurting and Cursing what stands in it." },
            new SkillDef { id = "harvest", name = "Red Harvest", domain = Domain.Blood, form = Form.Strike, cooldown = 0f, power = 2.0f, icon = "bleed",
                line = "After enough kills you spin: all around you Bleed and each foe hit heals you." },
            new SkillDef { id = "aegis", name = "Crimson Aegis", domain = Domain.Blood, form = Form.Ward, cooldown = 0f, power = 1.2f, icon = "vampiric",
                line = "Healing past full life fills a blood shield; when full it bursts and foes Bleed." },
            // Bone without the raised dead (the owner dropped the Host): Bone makes foes Brittle, so they take more damage
            new SkillDef { id = "spikes", name = "Grave Spikes", domain = Domain.Bone, form = Form.Strike, cooldown = 5f, power = 1.5f, icon = "bones",
                line = "Bone spikes erupt in a line at the thickest crowd, and on every roll. Foes hit turn Brittle." },
            new SkillDef { id = "shards", name = "Marrow Shards", domain = Domain.Bone, form = Form.Projectile, cooldown = 1f, power = 0.9f, icon = "dead",
                line = "A bone shard flies at the nearest foe on any side, making it Brittle." },
        };

        /// Twelve runes, three per Form. They change how a skill behaves, not its numbers; one rune fits every skill of its Form.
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
            new EvolutionDef { id = "verdict", name = "Sundering Verdict", skill = "cleave", line = "The cleave becomes three shockwaves rolling 10 m ahead, each one staggering." },
            new EvolutionDef { id = "winterspear", name = "Winter's Spear", skill = "lance", line = "The lance ends in a freezing nova that locks every foe nearby in ice." },
        };

        public static readonly List<KeystoneDef> Keystones = new()
        {
            new KeystoneDef { id = "bloodprice", name = "Bloodprice", line = "No cooldowns. Each cast costs 3% of your life; 6% of skill damage heals you." },
            new KeystoneDef { id = "unmoved", name = "Unmoved", line = "You cannot dodge. You take 25% less damage and every attacker takes your Ward blow." },
        };

        public static readonly List<DominionDef> Dominions = new()
        {
            new DominionDef { domain = Domain.Iron, rank = 3, name = "Iron Skin", line = "Take 15% less damage." },
            new DominionDef { domain = Domain.Iron, rank = 6, name = "Unbroken Line", line = "Your strikes also stagger elites and break their attacks." },
            new DominionDef { domain = Domain.Iron, rank = 9, name = "The Wall", line = "Each blow you take releases an iron burst around you (once a second)." },
            new DominionDef { domain = Domain.Frost, rank = 3, name = "Deep Chill", line = "Foes freeze at three Chill stacks instead of four." },
            new DominionDef { domain = Domain.Frost, rank = 6, name = "Shatter", line = "Frozen foes shatter when they die, Chilling those around them." },
            new DominionDef { domain = Domain.Frost, rank = 9, name = "Long Winter", line = "Every 8 s a freezing nova breaks out around you." },
            new DominionDef { domain = Domain.Hex, rank = 3, name = "Marked Flesh", line = "Cursed foes take 15% more damage." },
            new DominionDef { domain = Domain.Hex, rank = 6, name = "Contagion", line = "A Curse passes to two foes on death instead of one." },
            new DominionDef { domain = Domain.Hex, rank = 9, name = "Last Rite", line = "A Cursed foe that dies casts your last skill from where it fell (once a second)." },
            new DominionDef { domain = Domain.Blood, rank = 3, name = "Red Thirst", line = "Bleeding heals you for 2% of its damage." },
            new DominionDef { domain = Domain.Blood, rank = 6, name = "Open Veins", line = "Killing a Bleeding foe takes 0.4 s off every cooldown." },
            new DominionDef { domain = Domain.Blood, rank = 9, name = "Bloodburst", line = "Bleeding foes burst when they die, making those near them Bleed." },
            new DominionDef { domain = Domain.Bone, rank = 3, name = "Brittle Bones", line = "Brittle lasts twice as long and adds a further 10% damage." },
            new DominionDef { domain = Domain.Bone, rank = 6, name = "Ossuary", line = "A Brittle foe that dies flings a bone shard at the nearest foe." },
            new DominionDef { domain = Domain.Bone, rank = 9, name = "Charnel Crown", line = "Every 15th kill, grave spikes burst all around you." },
        };

        public static SkillDef Skill(string id) => Skills.Find(s => s.id == id);
        public static RuneDef Rune(string id) => Runes.Find(s => s.id == id);
        public static EvolutionDef Evolution(string id) => Evolutions.Find(s => s.id == id);
        public static KeystoneDef Keystone(string id) => Keystones.Find(s => s.id == id);
        public static DominionDef Dominion(Domain d, int rank) => Dominions.Find(x => x.domain == d && x.rank == rank);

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
