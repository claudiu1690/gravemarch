// Owner: Core A. Hero identity, the opening deal and the round 40 comparison.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public enum HeroId { Knight, Sorcerer }

    public sealed class HeroDef
    {
        public readonly string id, name, attackId, line;
        public readonly int life;
        public readonly bool ranged;
        readonly IReadOnlyList<string> crowd;
        public IReadOnlyList<string> Crowd => id == "knight" && HeroKit.OldKnight ? HeroKit.OldCrowd : crowd;
        internal HeroDef(string id, string name, string attackId, int life, bool ranged, string line, params string[] crowd)
        {
            this.id = id; this.name = name; this.attackId = attackId; this.life = life;
            this.ranged = ranged; this.line = line; this.crowd = Array.AsReadOnly(crowd);
        }

        public bool AllowsPassive(string id) => ranged || (id != "marrow" && id != "splinters");
    }

    public static class HeroKit
    {
        public static readonly HeroDef Knight = new("knight", "Knight-Marshal", "cleave", 320, false,
            "Fights in the thick of the crowd with sword, axe, mace or greatsword.",
            "harvest", "gravecircle", "rimesweep", "gravequake");
        public static readonly HeroDef Sorcerer = new("sorcerer", "Sorcerer", "bolt", 240, true,
            "Keeps his distance and kills with bolts and spells.", "spikes", "hoarfrost", "gravecircle", "redtide");
        internal static readonly string[] OldCrowd = { "spikes", "hoarfrost", "gravecircle", "harvest" };
        static bool legacyRequested;
        public static HeroDef Current { get; private set; }
        public static bool OldKnight => legacyRequested && Current == Knight;

        static HeroKit() => Configure(Environment.GetCommandLineArgs());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void AtStartup()
        {
            var args = Environment.GetCommandLineArgs();
            Configure(args);
            if (Array.IndexOf(args, "-autotest") >= 0)
                Debug.Log($"[Seam] startup hero={Current.id} oldknight={OldKnight} attack={Current.attackId}");
        }

        public static void Configure(string[] args)
        {
#if GM_DEBUG || UNITY_EDITOR
            int i = Array.IndexOf(args, "-hero");
            legacyRequested = Array.IndexOf(args, "-oldknight") >= 0;
            Set(i >= 0 && i + 1 < args.Length ? args[i + 1] : "knight");
#else
            legacyRequested = false;
            Set("knight");
#endif
        }

        public static void Set(string id)
        {
#if GM_DEBUG || UNITY_EDITOR
            Current = string.Equals(id, Sorcerer.id, StringComparison.OrdinalIgnoreCase) ? Sorcerer : Knight;
#else
            Current = Knight;
#endif
            GameState.HeroId = Current.id;
            SkillTracks.SelectKnightTracks(OldKnight);
        }

        public static bool CanDeal(SkillDef skill) => skill != null && (OldKnight
            ? skill.id is "lance" or "hoarfrost" or "witchmark" or "spikes" or "shards" or "harvest" or "gravecircle" or "bulwark" or "aegis"
            : skill.hero == "" || skill.hero == Current.id);
    }
}
