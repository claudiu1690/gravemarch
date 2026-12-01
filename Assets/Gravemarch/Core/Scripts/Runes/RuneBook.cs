using System;
using UnityEngine;

namespace Gravemarch.Core
{
    public enum RuneGrade { Lesser, Greater, Grand }

    public sealed class DomainRune
    {
        internal DomainRune(Domain domain, RuneGrade grade)
        {
            Domain = domain;
            Grade = grade;
            Id = $"{domain}:{grade}".ToLowerInvariant();
        }

        public string Id { get; }
        public Domain Domain { get; }
        public RuneGrade Grade { get; }
        public int Points => RuneBook.GradePoints(Grade);
        public string Name => $"{Grade} {Domain} Rune";
    }

    /// Reward and stat seam for the active conquest. Each Campaign owns its own pouch and sockets.
    public static partial class RuneBook
    {
        public const int SocketCount = 2, PointCap = 8;
        static readonly int[] PointsByGrade = { 1, 2, 3 };
        static readonly Domain[] RuneDomains = { Domain.Frost, Domain.Hex, Domain.Blood, Domain.Bone };
        static readonly DomainRune[] Stones = MakeStones();
        static Campaign Current => GM.I ? GM.I.campaign : null;
        public static event Action Changed;
        internal static event Action<DomainRune, bool, Vector3> Found;

        internal static bool HasUnseen => Current?.Runes.HasUnseen ?? false;
        internal static bool IsUnseen(DomainRune rune) => Current?.Runes.IsUnseen(rune) ?? false;

        internal static void See(DomainRune rune)
        {
            if (Current?.Runes.See(rune) != true) return;
#if !GM_SANDBOX
            if (GM.I.CanSaveCampaign && (!MarchRun.Active || GameState.Flow == FlowState.MarchRoute))
                Current.SaveRuneSockets();
#endif
            Changed?.Invoke();
        }

        internal static bool Swap()
        {
            if (!CanEdit || !Current.Runes.Swap()) return false;
            NotifySocketChange();
            return true;
        }

        static DomainRune[] MakeStones()
        {
            var result = new DomainRune[RuneDomains.Length * PointsByGrade.Length];
            int i = 0;
            foreach (var domain in RuneDomains)
                for (int grade = 0; grade < PointsByGrade.Length; grade++)
                    result[i++] = new DomainRune(domain, (RuneGrade)grade);
            return result;
        }

        public static System.Collections.Generic.IReadOnlyList<DomainRune> Catalog { get; } = Array.AsReadOnly(Stones);
        internal static int GradePoints(RuneGrade grade) => PointsByGrade[(int)grade];
        internal static DomainRune Find(string id) => Array.Find(Stones, rune => rune.Id == id);
        public static int DomainPoints(Domain d) => Current?.Runes.Points(d) ?? 0;
        public static int Available(DomainRune rune) => Current?.Runes.Available(rune) ?? 0;
        public static DomainRune Socketed(int index) => Current?.Runes.Socketed(index);
        public static bool CanOpen => Current != null && (CanEdit || GameState.Flow is FlowState.Paused or FlowState.Result);
        static bool CanEdit => Current != null && (GameState.Flow is FlowState.ConquestMap or FlowState.MarchRoute
#if GM_SANDBOX
            || GameState.Flow == FlowState.Paused
#endif
        );

        public static bool Socket(DomainRune rune, int index)
        {
            if (!CanEdit || !Current.Runes.Socket(rune, index)) return false;
            NotifySocketChange();
            return true;
        }

        public static bool Unsocket(int index)
        {
            if (!CanEdit || !Current.Runes.Unsocket(index)) return false;
            NotifySocketChange();
            return true;
        }

        static void NotifySocketChange()
        {
            GM.I.RefreshRunes();
            Changed?.Invoke();
        }

        public static void GrantFromLord(string lordId, int tier) { GrantFromLordImpl(lordId, tier); }
        public static void GrantFromChest(int tier) => GrantFromChestImpl(tier, default);
        internal static void GrantFromChest(int tier, Vector3 at) => GrantFromChestImpl(tier, at);

        static partial void GrantFromLordImpl(string lordId, int tier);
        static partial void GrantFromChestImpl(int tier, Vector3 at);
    }
}
