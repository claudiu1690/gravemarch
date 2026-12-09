using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed class DomainRune
    {
        internal DomainRune(string id, Domain domain, string name, string line, string lord)
        {
            Id = id;
            Domain = domain;
            Name = name;
            Line = line;
            Lord = lord;
        }

        public string Id { get; }
        public Domain Domain { get; }
        public string Name { get; }
        public string Line { get; }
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
                "Stand still and frost spreads from your feet: foes near you are Chilled every second. It stops when you move.", "Hrimgar the Pale Warden"),
            new(RuneHooks.BreakingIce, Domain.Frost, "Rune of Breaking Ice",
                "Your roll Chills the foes you pass through, and shatters those already frozen.", "Isolde Rimeheart"),
            new(RuneHooks.FirstBlow, Domain.Hex, "Rune of the First Blow",
                "Your first hit on any foe Curses it.", "Ysolde of the Black Verdict"),
            // review R2 (2026-12-09): The flask empowers subsequent hits for six seconds.
            new(RuneHooks.BlackDraught, Domain.Hex, "Rune of the Black Draught",
                "After you drink a flask, your hits Curse foes for 6 seconds.", "Malachar Gravecant"),
            new(RuneHooks.RedPact, Domain.Blood, "Rune of the Red Pact",
                "Your Sigil has no cooldown. Each use costs a quarter of your life.", "Sanguis the Tithe-Taker"),
            new(RuneHooks.OpenWound, Domain.Blood, "Rune of the Open Wound",
                "While you are below half your life, every hit you land makes the foe Bleed.", "Brand the Reeve"),
            new(RuneHooks.MarrowCrown, Domain.Bone, "Rune of the Marrow Crown",
                "When a foe hits you, bone spikes burst around you and turn foes Brittle.", "Vael Marrowcrown"),
            new(RuneHooks.Ossuary, Domain.Bone, "Rune of the Ossuary",
                "Foes that die near you throw a bone shard at the nearest foe.", "Osric the Ossuary King"),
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
