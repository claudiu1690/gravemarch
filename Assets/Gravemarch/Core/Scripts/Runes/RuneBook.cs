namespace Gravemarch.Core
{
    /// Fixed gear (owner, 2026-11-30): the seam between the game (rewards, stats) and the rune system.
    /// The runes lane fills this in; the gear-removal lane only calls it.
    public static partial class RuneBook
    {
        /// A Lord's first win on a tier grants a rune; chests grant runes by tier.
        public static void GrantFromLord(string lordId, int tier) { GrantFromLordImpl(lordId, tier); }
        public static void GrantFromChest(int tier) { GrantFromChestImpl(tier); }
        /// Domain points from the two socketed runes (replaces gear Domain points).
        public static int DomainPoints(Domain d) => DomainPointsImpl(d);

        static partial void GrantFromLordImpl(string lordId, int tier);
        static partial void GrantFromChestImpl(int tier);
        static int DomainPointsImpl(Domain d) => 0;
    }
}
