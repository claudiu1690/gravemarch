using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public static class Spells
    {
        public static bool Owns(string id) => SorcererCombat.IsSorcerer && Array.IndexOf(SorcererCombat.SpellIds, id) >= 0;

        // CastSpell seeks the initial target. Ground casts and the ray have their own placement limits.
        internal static float SeekRange(string id) => id == "charnelskull" ? 10f : id == "witchfall" ? 12f : 14f;
        internal static float? CastRange(OwnedSkill skill) => skill.def.id switch
        {
            "bloodstones" when Forks.B(skill) => 12f,
            "redtide" or "bloodstones" => null,
            "hoarfrost" when Forks.B(skill) => null,
            "glyph" or "hoarfrost" => 12f,
            "glacierheart" when Forks.B(skill) => 12f,
            "bloodray" => SorcererCombat.RayLength,
            "spikes" => 9f,
            _ => SeekRange(skill.def.id)
        };

        public static void Tick(Hero hero, float dt)
        {
            if (SorcererCombat.Active) SorcererCombat.Active.TickSpells(dt);
        }

        public static List<StatRow> Rows(OwnedSkill skill, Hero hero)
        {
            if (!SorcererSkills.Tracks.ContainsKey(skill.def.id)) return null;
            var rows = new List<StatRow>();
            void Add(string label, string value) => rows.Add(new StatRow { label = label, now = value });
            float damage = SkillTracks.Power(skill, hero);
            if (skill.def.form == Form.Projectile) damage *= Stats.ProjectileDamage;
            if (skill.def.id == "bolt")
            {
                string PerBolt(int step) => (damage * SorcererSkills.BoltPower(skill, step)).ToString("0.###");
                Add("Damage per Bolt", $"{PerBolt(1)} / {PerBolt(2)} / {PerBolt(3)}");
            }
            else if (skill.def.id == "witchfall" && Forks.B(skill)) Add("Damage", (2f * damage).ToString("0.###"));
            else Add("Damage", damage.ToString("0.###"));
            if (skill.def.id == "bolt") Add("Casting Speed", $"{skill.def.cooldown / SkillTracks.Every(skill) * 100f:0}%");
            else if (skill.def.id != "bloodstones") Add("Cooldown", $"{SkillTracks.Every(skill):0.###} s");
            else if (Forks.B(skill)) Add("Cooldown", skill.side.Contains("bloodstones.b.quick") ? "2 s" : "3 s");
            int count = skill.up[SkillTracks.Count];
            switch (skill.def.id)
            {
                case "bolt":
                    Add("Quick Bolt Pierce", SorcererSkills.BoltHits(skill).ToString());
                    Add("Projectiles", $"{SorcererSkills.BoltCount(skill, 1)} / {SorcererSkills.BoltCount(skill, 2)} / {SorcererSkills.BoltCount(skill, 3)}");
                    if (Forks.A(skill)) Add("Split Bolt Pierce", skill.side.Contains("bolt.a.keen") ? "2" : "1");
                    if (Forks.B(skill)) Add("Heavy Bolt Reach", skill.side.Contains("bolt.b.road") ? "18 m" : "12 m");
                    Add("Heavy Bolt Burst", $"{SorcererCombat.BoltBurstRadius(skill, Forks.B(skill)):0.###} m");
                    break;
                case "glacierheart":
                    float baseDuration = Forks.B(skill) ? 4f : 3f;
                    if (skill.side.Contains("glacierheart.b.vigil")) baseDuration = 6f;
                    Add("Projectiles", (2 + count).ToString());
                    Add("Duration", $"{baseDuration + .5f * skill.up[SkillTracks.Extra]:0.##} s");
                    if (Forks.A(skill)) Add("Burst Radius", skill.side.Contains("glacierheart.a.wide") ? "4.5 m" : "3 m");
                    break;
                case "charnelskull":
                    Add("Bounces", (4 + count).ToString());
                    if (Forks.B(skill))
                    {
                        Add("Projectiles", "2");
                        Add("Bounce Reach", skill.side.Contains("charnelskull.b.chase") ? "8 m" : "5 m");
                    }
                    break;
                case "witchfall":
                    if (Forks.A(skill)) Add("Projectiles", skill.side.Contains("witchfall.a.four") ? "5" : "3");
                    break;
                case "glyph": Add("Glyphs", (1 + count).ToString()); break;
                case "bloodray": Add("Duration", $"{1.5f + .4f * count:0.###} s"); break;
                case "bloodstones": Add("Stones", (3 + count).ToString()); Add("Orbit Speed", $"{180 * (1 + .15f * skill.up[SkillTracks.Speed]):0}°/s"); break;
            }
            if (skill.def.id != "bolt" && SorcererSkills.Radius(skill) is float radius)
                Add(skill.def.id == "bloodray" ? "Width" : "Radius", $"{radius * Stats.Area * (skill.side.Contains("witchfall.a.wide") ? 2 : 1):0.###} m");
            return rows;
        }
    }
}
