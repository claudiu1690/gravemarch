using System;
using System.Linq;

namespace Gravemarch.Core
{
    /// 2026-12-05 owner review (combat lane): test-only switches that bring back the reviewed behaviour, so one proof player
    /// shows before and after side by side. Nobody passes them in play; they are read once from the command line.
    ///   -oldrift    the march's demon rift is cut at the reveal (no follow-through) and has no rising fire licks
    ///   -oldaura    ground effects paint onto bodies again (the body stencil test is switched off)
    ///   -oldgait    archers walk on the kind's stride, keep sliding through gestures and kite at a creep
    ///   -wavepick   the march deals its free card at every wave break again
    ///   -fourwaves  field battles end after four waves again (before 2026-12-23)
    internal static class ReviewFlags
    {
        static readonly string[] args = Environment.GetCommandLineArgs();
        internal static readonly bool OldRift = args.Contains("-oldrift");
        internal static readonly bool OldAura = args.Contains("-oldaura");
        internal static readonly bool OldGait = args.Contains("-oldgait");
        internal static readonly bool WavePick = args.Contains("-wavepick");
        internal static readonly bool FourWaves = args.Contains("-fourwaves");

        internal static readonly string[] Runes = Argument("-runes")?.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(id => id.Trim()).Where(id => id.Length > 0).ToArray() ?? Array.Empty<string>();
        internal static readonly string Elite = Argument("-elite")?.ToLowerInvariant() switch
        {
            "2" => "2",
            "4" => "4",
            "5" => "5",
            "7" => "7",
            "all" => "all",
            _ => null
        };
        internal static readonly bool LordDuel = args.Contains("-lordduel", StringComparer.OrdinalIgnoreCase);
        internal static readonly int? EnemyTier = ReadInt("-enemytier");
        internal static readonly int? LordWins = ReadInt("-lordwins") is int wins && wins >= 0 ? wins : null;
        internal static readonly bool ColdStart = args.Contains("-coldstart", StringComparer.OrdinalIgnoreCase);
        internal static readonly int? DealSeed = ReadInt("-seed");
        internal static readonly bool MarchRetune = args.Contains("-marchretune", StringComparer.OrdinalIgnoreCase);
        internal static readonly string PaceField = Argument("-pacefield");
        internal static readonly int? PaceLine = ReadInt("-paceline");
        internal static readonly bool LordProof = args.Contains("-lordproof", StringComparer.OrdinalIgnoreCase);

        static int? ReadInt(string flag) => int.TryParse(Argument(flag), out int value) ? value : null;

        static string Argument(string flag)
        {
            int index = Array.FindIndex(args, arg => string.Equals(arg, flag, StringComparison.OrdinalIgnoreCase));
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
