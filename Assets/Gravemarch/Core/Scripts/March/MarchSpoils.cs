namespace Gravemarch.Core
{
    internal sealed class MarchSpoils
    {
        internal enum Kind { Ordinary, Elite, Lord, Keep }

        internal Kind kind;
        internal int points;
        internal Domain domain;
        internal string runeId, captain, sigil;

        internal static MarchSpoils For(MarchRun.Node node) => new()
        {
            kind = node.Keep ? Kind.Keep : node.Lord != null ? Kind.Lord : node.Elite ? Kind.Elite : Kind.Ordinary,
            points = node.Points,
            domain = node.Domain,
            runeId = node.RuneId,
            captain = node.Captain,
            sigil = node.Lord != null ? Battle.SigilId(node.Domain) : null,
        };

        internal static string Tag(MarchRun.Node node) => node.Elite ? "ELITE BATTLE" : "";
        internal static string BattleLine(MarchRun.Node node)
        {
            if (node.Keep) return "The last battle";
            if (node.Lord != null) return ReviewFlags.LordDuel ? "2 waves, then a duel" : "3 waves. He joins the last.";
            if (node.Elite) return "4 waves. Ends when the Captain falls.";
            return Gear.EnemyTier >= 2 ? "4 waves. A captain leads the last." : "4 waves";
        }

        internal static string[] SpoilsLines(MarchRun.Node node)
        {
            if (node.Keep)
                return new[] { GM.I && GM.I.campaign?.StormOpen == true ? "The march is won" : "The Storm opens" };
            var spoils = For(node);
            var rune = RuneBook.Owns(spoils.runeId) ? null : RuneBook.Find(spoils.runeId);
            string points = $"+{spoils.points} {spoils.domain}";
            if (spoils.kind == Kind.Lord)
            {
                string first = points + " · " + Battle.SigilName(spoils.sigil);
                return rune == null ? new[] { first } : new[] { first, rune.Name };
            }
            if (spoils.kind == Kind.Elite && spoils.runeId != null)
                return new[] { rune?.Name ?? RuneBook.Find(spoils.runeId)?.Name ?? "" };
            return new[] { points };
        }

        internal static string DetailLine(MarchRun.Node node)
        {
            if (node.Elite && string.IsNullOrEmpty(node.RuneId)) return $"You carry both {node.Domain} runes.";
            if (RuneBook.Owns(node.RuneId))
                return node.Lord != null ? "You already carry his rune." : "You already carry this rune.";
            return RuneBook.Find(node.RuneId)?.Line ?? "";
        }
    }
}
