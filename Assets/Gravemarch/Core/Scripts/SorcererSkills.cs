using System.Collections.Generic;
using UnityEngine;
using static Gravemarch.Core.SkillTracks;
namespace Gravemarch.Core
{
    internal static class SorcererSkills
    {
        static Track Card(int i, string title, int cap, string line) =>
            new() { index = i, sub = title, cap = cap, line = line };
        static Track Damage() => Card(Dmg, "+25% Damage", 4, "The spell deals more damage.");
        static Track Sooner() => Card(Speed, "+10% Cooldown Reduction", 3, "The spell's cooldown is shorter.");
        public static readonly Dictionary<string, Def> Tracks = new()
        {
            ["bolt"] = new Def { tracks = new[] { Card(Dmg,"+25% Damage",4,"Your bolts deal more damage."),
                Card(Speed,"Faster Casting",3,"You cast bolts faster."), Card(Count,"+1 Pierce",3,"Each quick bolt pierces one more foe.") } },
            ["glyph"] = new Def { tracks = new[] { Damage(), Card(Area,"Radius",3,"The blast covers more ground."), Sooner(),
                Card(Count,"+1 Glyph",2,"One more glyph can lie in wait.") } },
            ["bloodray"] = new Def { tracks = new[] { Damage(), Card(Count,"+0.4 s Duration",3,"The ray holds longer."),
                Sooner(), Card(Area,"Width",2,"The ray is wider.") } },
            ["redtide"] = new Def { tracks = new[] { Damage(), Card(Area,"Radius",3,"The tide covers more ground."), Sooner() } },
            ["glacierheart"] = new Def { tracks = new[] { Damage(), Sooner(), Card(Count,"+1 Projectile",2,"Each volley throws one more dart."), Card(Extra,"+0.5 s Duration",2,"The orb drifts for longer.") } },
            ["witchfall"] = new Def { tracks = new[] { Damage(), Sooner(), Card(Area,"Radius",2,"The strike covers more ground.") } },
            ["bloodstones"] = new Def { tracks = new[] { Damage(), Card(Count,"+1 Stone",2,"One more stone circles you."), Card(Area,"Orbit Radius",2,"The stones circle further out."), Card(Speed,"+15% Orbit Speed",2,"The stones turn faster.") } },
            ["charnelskull"] = new Def { tracks = new[] { Damage(), Sooner(), Card(Count,"+1 Bounce",3,"The skull bounces to one more foe.") } }
        };

        internal static readonly SkillDef[] AdditionalSkills =
        {
            new SkillDef { id = "glacierheart", hero = "sorcerer", name = "Glacier Heart", domain = Domain.Frost, form = Form.Projectile, cooldown = 9f, power = 1f, icon = "ice",   // 16 Dec: "frost" had no icon
                line = "A slow orb of ice drifts through the crowd, throwing ice at foes near it, then bursts. Foes hit are Chilled." },
            new SkillDef { id = "witchfall", hero = "sorcerer", name = "Witchfall", domain = Domain.Hex, form = Form.Zone, cooldown = 8f, power = 4f, icon = "curse",
                line = "A bolt falls from the sky on your strongest foe. A Cursed foe takes double." },
            new SkillDef { id = "bloodstones", hero = "sorcerer", name = "Bloodstones", domain = Domain.Blood, form = Form.Ward, cooldown = 2f, power = 0.5f, icon = "vampiric",
                line = "Three stones of blood circle you. Foes they cut Bleed, and each cut heals you a little." },
            new SkillDef { id = "charnelskull", hero = "sorcerer", name = "Charnel Skull", domain = Domain.Bone, form = Form.Projectile, cooldown = 6f, power = 1.4f, icon = "dead",
                line = "A skull flies at a foe and bounces to four more. Each foe hit turns Brittle." },
        };

        internal static string UpgradeLine(string id, int track) => track switch
        {
            Dmg => "The spell hits harder.",
            Speed => "The spell is ready sooner.",
            Area => "The spell reaches further.",
            Count when id == "lance" => "Each lance pierces one more foe.",
            Count when id == "hoarfrost" => "The frost field lasts longer.",
            Count when id == "witchmark" => "The curse can jump to another foe.",
            Count when id == "spikes" => "One more spike erupts in each row.",
            Count when id == "shards" => "Throw one more bone shard.",
            _ => ""
        };

        static int Cards(OwnedSkill s, int i) => s.up[i];
        internal static bool Volley(OwnedSkill s) => s.side.Contains("bolt.a.storm");
        internal static float BoltPower(OwnedSkill s, int step)
        {
            if (step == 3) return Forks.B(s) ? 1f : 1.6f / 3f;
            return (s.side.Contains("bolt.b.march") ? 1.6f : 1f) / step;
        }
        internal static int BoltCount(OwnedSkill s, int step) =>
            step == 3 && Forks.B(s) ? 1 : step + Stats.ExtraProjectiles + (Volley(s) ? 1 : 0);
        internal static int BoltHits(OwnedSkill s) => 2 + Cards(s, Count);
        public static float? Every(OwnedSkill s)
        {
            if (!Tracks.ContainsKey(s.def.id)) return null;
            float interval = s.def.cooldown * (1f - .1f * Cards(s, Speed));
            return s.def.id == "bolt" ? interval / Stats.AttackSpeed :
                interval * (1f - .05f * Stats.Pass("quickhands"));
        }
        public static float? Radius(OwnedSkill s) => s.def.id switch
        {
            "glyph" => 3f + .3f * Cards(s, Area),
            "bloodray" => 1f + .15f * Cards(s, Area), "witchfall" => 1.5f + .3f * Cards(s, Area), "bloodstones" => 2.6f + .3f * Cards(s, Area), "redtide" => 4.5f + .45f * Cards(s, Area), _ => null
        };

    }
}
