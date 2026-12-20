using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed class DomainRune
    {
        internal DomainRune(string id, Domain domain, string name, string line, string lord, string sorcererLine = null, string penitentLine = null)
        {
            Id = id;
            Domain = domain;
            Name = name;
            this.line = line;
            this.sorcererLine = sorcererLine;
            this.penitentLine = penitentLine;
            Lord = lord;
        }

        public string Id { get; }
        public Domain Domain { get; }
        public string Name { get; }
        readonly string line, sorcererLine, penitentLine;
        /// The text for the hero now; under The Penitent (no flask) a flask rune says what sets it off instead.
        public string Line => penitentLine != null && Setups.PenitentOn ? penitentLine
            : HeroKit.Current == HeroKit.Sorcerer ? sorcererLine ?? line : line;
        public string Lord { get; }
        public Sprite Icon => RuneCatalogue.Find(Id)?.icon;
        internal string ShortName => Name.Substring(Name.StartsWith("Rune of the ", StringComparison.Ordinal) ? 12 : 8);
    }

    public static class RuneBook
    {
        public const int SocketCount = 2;
        public static IReadOnlyList<DomainRune> All { get; } = Array.AsReadOnly(new DomainRune[]
        {
            new(RuneHooks.StillWinter, Domain.Frost, "Rune of the Still Winter",
                "Stand still for half a second: frost spreads from 2.5 m to 5 m over 2 seconds. Foes inside gain 1 Chill each second.", "Hrimgar the Pale Warden"),
            new(RuneHooks.BreakingIce, Domain.Frost, "Rune of Breaking Ice",
                "Your roll gives 2 Chill to foes within 1.4 m. Already Frozen foes shatter for 3x your damage instead.", "Isolde Rimeheart"),
            new(RuneHooks.FirstBlow, Domain.Hex, "Rune of the First Blow",
                "Your first hit on each foe Curses it for 6 seconds.", "Ysolde of the Black Verdict"),
            new(RuneHooks.BlackDraught, Domain.Hex, "Rune of the Black Draught",
                "For 6 seconds after drinking a flask, your hits Curse foes for 6 seconds.", "Malachar Gravecant",
                penitentLine: "For 6 seconds after you kill an elite, captain or Lord, your hits Curse foes for 6 seconds."),
            new(RuneHooks.RedPact, Domain.Blood, "Rune of the Red Pact",
                "Your Sigil has no cooldown. Each use costs 25% of your full life.", "Sanguis the Tithe-Taker",
                "Your Sigil has no cooldown. Each use costs 25% of your full life. Blood flame trails your Staff Bolts."),
            new(RuneHooks.OpenWound, Domain.Blood, "Rune of the Open Wound",
                "Below half life, your hits apply Bleed for 4 seconds, dealing 25% of your damage per second.", "Brand the Reeve",
                "Below half life, your hits apply Bleed for 4 seconds, dealing 25% of your damage per second. Blood flame trails your Staff Bolts."),
            new(RuneHooks.MarrowCrown, Domain.Bone, "Rune of the Marrow Crown",
                "When a foe hits you, spikes deal 1x your damage within 3 m and leave foes Brittle for 4 seconds. At most once every 1.5 seconds.", "Vael Marrowcrown"),
            new(RuneHooks.Ossuary, Domain.Bone, "Rune of the Ossuary",
                "Each XP shard you pick up throws a bone shard at the nearest foe within 10 m for 60% of your damage.", "Osric the Ossuary King"),
        });

        static Campaign Current => GM.I ? GM.I.campaign : null;
        public static event Action Changed;

        public static DomainRune Find(string id) =>
            All.FirstOrDefault(rune => string.Equals(rune.Id, id, StringComparison.OrdinalIgnoreCase));
        public static IEnumerable<DomainRune> OfDomain(Domain domain) => All.Where(rune => rune.Domain == domain);
        public static DomainRune ForLord(string name) =>
            All.FirstOrDefault(rune => string.Equals(rune.Lord, name, StringComparison.OrdinalIgnoreCase));

        public static bool Owns(string id) => Current?.Runes.Owns(Find(id)) == true;

        public static bool Grant(string id)
        {
            if (Current?.Runes.Grant(Find(id)) != true) return false;
            Changed?.Invoke();
            return true;
        }

        public static DomainRune Socketed(int index) => Current?.Runes.Socketed(index);
        public static bool Has(string id) => Current?.Runes.Has(id) == true;

        // The battle owns victory timing. If there is no rune to win, the sequence continues immediately.
        public static void FlySpoils(string id, Vector3 fallenAt, Action done)
        {
            var rune = Find(id);
            if (rune == null || Owns(id) || !Battle.I || !Hero.I) { done?.Invoke(); return; }
            Battle.I.StartCoroutine(RuneEffects.FlySpoils(rune, fallenAt, Hero.I, done));
        }

        // Also called by the reward screen, which may place a rune before the map is open.
        public static bool Place(string id, int socket)
        {
            if (Current?.Runes.Place(Find(id), socket) != true) return false;
            NotifySocketChange();
            return true;
        }

        internal static int Available(DomainRune rune) => Current?.Runes.Available(rune) == true ? 1 : 0;
        public static bool CanOpen => Current != null &&
            (CanEdit || GameState.Flow is FlowState.Paused or FlowState.Result or FlowState.MarchResult);
        internal static bool CanEdit => Current != null && (GameState.Flow is FlowState.ConquestMap or FlowState.MarchRoute
#if GM_SANDBOX
            || !MarchRun.Active && SandboxArena.Current && GameState.Flow == FlowState.Paused
#endif
        );

        internal static bool Socket(DomainRune rune, int index) => CanEdit && rune != null && Place(rune.Id, index);
        internal static bool Unsocket(int index) => CanEdit && Socketed(index) is DomainRune rune && Place(rune.Id, -1);

        static void NotifySocketChange()
        {
            GM.I.RefreshRunes();
            Changed?.Invoke();
        }
    }
}
