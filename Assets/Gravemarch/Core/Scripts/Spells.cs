using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public static class Spells
    {
        public static bool Owns(string id) => SorcererCombat.IsSorcerer && Array.IndexOf(SorcererCombat.SpellIds, id) >= 0;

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
            Add("Damage", damage.ToString("0.#"));
            if (skill.def.id != "bloodstones") Add("Ready in", $"{SkillTracks.Every(skill):0.#} s");
            int count = skill.up[SkillTracks.Count];
            switch (skill.def.id)
            {
                case "bolt": Add("Foes pierced", SorcererSkills.BoltHits(skill).ToString()); Add("Bolts", SorcererSkills.BoltCount(skill).ToString()); break;
                case "glacierheart": Add("Darts per volley", (2 + count).ToString()); Add("Drifts for", $"{3 + .5f * skill.up[SkillTracks.Extra]:0.#} s"); break;
                case "charnelskull": Add("Bounces", (4 + count).ToString()); break;
                case "glyph": Add("Glyphs", (1 + count).ToString()); break;
                case "bloodray": Add("Lasts", $"{1.5f + .4f * count:0.#} s"); break;
                case "bloodstones": Add("Stones", (3 + count).ToString()); Add("Orbit speed", $"{180 * (1 + .15f * skill.up[SkillTracks.Speed]):0} deg/s"); break;
            }
            if (SorcererSkills.Radius(skill) is float radius && (skill.def.id != "bolt" || skill.mastery))
                Add(skill.def.id == "bloodray" ? "Width" : "Radius", $"{radius * Stats.Area:0.#} m");
            return rows;
        }
    }
}
