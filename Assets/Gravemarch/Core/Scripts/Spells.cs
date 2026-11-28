// Owner: Sorcerer lane.
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public static class Spells
    {
        public static readonly Dictionary<string, SkillTracks.Def> Tracks = new();
        public static bool Owns(string id) => id is "bolt" or "glyph" or "bloodray" or "redtide";
        public static void Tick(Hero hero, float dt) { }
        public static void OnKill(Enemy enemy) { }
        public static float OnHit(Hero hero, float damage) => damage;
        public static void Resolve(Hero hero, OwnedSkill skill, Vector3 origin, Vector3 aim) { }
        public static float? Every(OwnedSkill skill) => null;
        public static float? Radius(OwnedSkill skill) => null;
        public static List<StatRow> Rows(OwnedSkill skill, Hero hero) => null;
    }
}
