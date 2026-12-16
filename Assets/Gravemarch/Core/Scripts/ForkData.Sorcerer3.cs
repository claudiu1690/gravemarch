namespace Gravemarch.Core
{
    internal static partial class ForkData
    {
        internal static readonly ForkDef[] Sorcerer3 =
        {
            new()
            {
                skill = "redtide",
                a = SorcererSide("Undertow", "A second later the tide pulls back: it draws in the spoils on the ground and heals you for each Bleeding foe.", new[]
                {
                    SorcererCard("redtide.a.deep", "Deep Draw", "Each Bleeding foe heals you twice as much."),
                    SorcererCard("redtide.a.drag", "Drag Under", "The undertow drags the thrown foes back to you."),
                    SorcererCard("redtide.a.bite", "Second Wave", "The undertow hits foes for half the tide's damage.")
                }),
                b = SorcererSide("Riptide", "The tide throws foes twice as far. Foes thrown into other foes hurt them.", new[]
                {
                    SorcererCard("redtide.b.stun", "Breakwater", "Thrown foes are staggered for 1.5 seconds where they land."),
                    SorcererCard("redtide.b.slick", "Red Shore", "The tide leaves blood on the ground for 4 seconds. Foes that cross it Bleed."),
                    SorcererCard("redtide.b.haste", "Rising Tide", "When it throws five or more foes, the next tide is ready in half the time.")
                })
            },
            new()
            {
                skill = "bloodstones",
                a = SorcererSide("Blood Price", "While you are below half life, the stones turn twice as fast and cut twice as hard.", new[]
                {
                    SorcererCard("bloodstones.a.feed", "Feeding Stones", "Below half life, each cut heals twice as much."),
                    SorcererCard("bloodstones.a.early", "Early Price", "The stones speed up from three-quarters life."),
                    SorcererCard("bloodstones.a.answer", "Blood Answer", "When you are hit, the nearest stone cuts the attacker.")
                }),
                b = SorcererSide("Hurled Stones", "Every few seconds a stone leaves the circle, flies at the strongest foe and returns.", new[]
                {
                    SorcererCard("bloodstones.b.pair", "Paired Stones", "Two stones leave together, each at a different foe."),
                    SorcererCard("bloodstones.b.quick", "Quick Hands", "A stone leaves every 2 seconds."),
                    SorcererCard("bloodstones.b.hop", "Thirsting Stone", "A hurled stone that kills flies on to the next strongest foe before it returns.")
                })
            },
            new()
            {
                skill = "spikes",
                a = SorcererSide("Split Grave", "The row splits in two, one to each side.", new[]
                {
                    SorcererCard("spikes.a.third", "Third Grave", "A third row runs straight ahead."),
                    SorcererCard("spikes.a.stand", "Standing Graves", "The spikes stay up for 3 seconds and hurt foes that touch them."),
                    SorcererCard("spikes.a.rot", "Old Bone", "Brittle from the spikes lasts twice as long.")
                }),
                b = SorcererSide("Marching Graves", "The row erupts three times, each one further out.", new[]
                {
                    SorcererCard("spikes.b.fourth", "Fourth March", "The row erupts a fourth time."),
                    SorcererCard("spikes.b.swell", "Swelling Graves", "Each eruption hits harder than the one before."),
                    SorcererCard("spikes.b.shove", "Driven On", "Each eruption throws foes forward into the next.")
                })
            },
            new()
            {
                skill = "charnelskull",
                a = SorcererSide("Last Laugh", "On its last bounce the skull bursts and hurts every foe near it.", new[]
                {
                    SorcererCard("charnelskull.a.loud", "Loud Laugh", "The burst is half again as wide."),
                    SorcererCard("charnelskull.a.crack", "Cracked Bone", "The burst makes foes Brittle."),
                    SorcererCard("charnelskull.a.every", "Every Laugh", "The skull also bursts, smaller, on every bounce.")
                }),
                b = SorcererSide("Twin Skulls", "Two skulls are thrown, each at a different foe.", new[]
                {
                    SorcererCard("charnelskull.b.chase", "Long Chase", "The skulls reach foes further apart."),
                    SorcererCard("charnelskull.b.jaw", "Jaw Lock", "Each skull's first hit staggers the foe."),
                    SorcererCard("charnelskull.b.hungry", "Hungry Skulls", "A skull that kills bounces once more.")
                })
            },
        };
    }
}
