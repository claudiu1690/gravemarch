namespace Gravemarch.Core
{
    internal static partial class ForkData
    {
        internal static readonly ForkDef[] Sorcerer1 =
        {
            new()
            {
                skill = "bolt",
                a = SorcererSide("Split Bolt", "On its first kill a bolt splits into three.", new[]
                {
                    SorcererCard("bolt.a.keen", "Keen Splinters", "Split bolts pass through one more foe."),
                    SorcererCard("bolt.a.heavy", "Heavy Splinters", "Split bolts hit as hard as the bolt they came from."),
                    SorcererCard("bolt.a.second", "Second Split", "A split bolt that kills splits once more.")
                }, SorcererCard("bolt.a.storm", "Bolt Storm", "Every cast fires one more bolt.")),
                b = SorcererSide("Grave Bolt", "The heavy third cast flies slowly through the whole crowd and bursts at the end of its flight.", new[]
                {
                    SorcererCard("bolt.b.road", "Long Road", "The heavy bolt flies half again as far."),
                    SorcererCard("bolt.b.deep", "Deep Grave", "Its burst is half again as wide."),
                    SorcererCard("bolt.b.drag", "Grave Drag", "The heavy bolt drags the foes it passes along to the burst.")
                }, SorcererCard("bolt.b.march", "Grave March", "Your quick bolts hit much harder, and each Pierce card widens the heavy burst."))
            },
        };

        static ForkSideDef SorcererSide(string name, string line, ForkCard[] cards, ForkCard last = null) =>
            new() { name = name, line = line, cards = cards, last = last };

        static ForkCard SorcererCard(string id, string name, string line) =>
            new() { id = id, name = name, line = line };
    }
}
