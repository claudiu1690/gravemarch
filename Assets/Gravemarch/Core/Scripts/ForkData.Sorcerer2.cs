namespace Gravemarch.Core
{
    internal static partial class ForkData
    {
        internal static readonly ForkDef[] Sorcerer2 =
        {
            new()
            {
                skill = "hoarfrost",
                a = SorcererSide("Deep Frost", "The field Chills twice as hard: foes in it freeze within a second.", new[]
                {
                    SorcererCard("hoarfrost.a.long", "Long Freeze", "Foes frozen in the field stay frozen twice as long."),
                    SorcererCard("hoarfrost.a.bite", "Frostbite", "The field hits frozen foes twice as hard."),
                    SorcererCard("hoarfrost.a.break", "Breaking Ice", "When the field ends, frozen foes in it burst and hurt the foes around them.")
                }),
                b = SorcererSide("Creeping Frost", "The field is cast at your feet and follows you.", new[]
                {
                    SorcererCard("hoarfrost.b.stay", "Unbroken Winter", "The field lasts until the next one is cast."),
                    SorcererCard("hoarfrost.b.wake", "Frozen Wake", "The frost you leave behind stays for 2 seconds and Chills."),
                    SorcererCard("hoarfrost.b.ward", "Winter Coat", "You take less damage while a foe stands in the field.")
                })
            },
            new()
            {
                skill = "glacierheart",
                a = SorcererSide("Deep Winter", "When the Heart bursts, the foes it reaches freeze.", new[]
                {
                    SorcererCard("glacierheart.a.wide", "Wide Winter", "The burst is half again as wide."),
                    SorcererCard("glacierheart.a.hard", "Hard Ice", "Foes frozen by the burst stay frozen twice as long."),
                    SorcererCard("glacierheart.a.shards", "Heart Shards", "The burst throws the Heart's spikes outward. They hit and Chill.")
                }),
                b = SorcererSide("Still Heart", "The Heart stops in the thickest crowd and stays there, throwing ice until it ends.", new[]
                {
                    SorcererCard("glacierheart.b.vigil", "Long Vigil", "The Heart stays half again as long."),
                    SorcererCard("glacierheart.b.deep", "Deep Spears", "Its spears pass through every foe."),
                    SorcererCard("glacierheart.b.cold", "Cold Ground", "Foes near the Heart are slowed and Chilled every second.")
                })
            },
            new()
            {
                skill = "witchmark",
                a = SorcererSide("Second Mark", "Each cast also fires a bolt at a second foe.", new[]
                {
                    SorcererCard("witchmark.a.third", "Third Mark", "Each cast fires one more bolt."),
                    SorcererCard("witchmark.a.hunt", "Witch Hunt", "The first bolt seeks the strongest foe in reach."),
                    SorcererCard("witchmark.a.twice", "Twice Cursed", "A bolt that hits a foe already Cursed hits twice as hard.")
                }),
                b = SorcererSide("Plague Mark", "When a marked foe dies, the Curse jumps to every foe near it, not one.", new[]
                {
                    SorcererCard("witchmark.b.far", "Far Plague", "The Curse jumps half again as far."),
                    SorcererCard("witchmark.b.rot", "Rot", "Cursed foes lose life every second."),
                    SorcererCard("witchmark.b.grip", "Long Curse", "Your Curses last twice as long.")
                })
            },
            new()
            {
                skill = "witchfall",
                a = SorcererSide("Split Fall", "Two more bolts fall on other Cursed foes.", new[]
                {
                    SorcererCard("witchfall.a.four", "Four Falls", "Four more bolts fall, not two."),
                    SorcererCard("witchfall.a.any", "Open Sky", "The extra bolts also fall on foes that are not Cursed, and Curse them."),
                    SorcererCard("witchfall.a.wide", "Wide Fall", "Each bolt's blast is twice as wide.")
                }),
                b = SorcererSide("Black Sky", "One bolt, twice as heavy. If it kills, Witchfall is ready again at once.", new[]
                {
                    SorcererCard("witchfall.b.doom", "Doom", "Triple damage to a Cursed foe, not double."),
                    SorcererCard("witchfall.b.scar", "Black Scar", "The ground where it lands burns black for 3 seconds and Curses foes that cross it."),
                    SorcererCard("witchfall.b.quake", "Skyfall", "Foes near the landing are staggered.")
                })
            },
        };
    }
}
