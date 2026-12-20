namespace Gravemarch.Core
{
    internal static partial class ForkData
    {
        internal static readonly ForkDef[] Lane4 =
        {
            new ForkDef
            {
                skill = "warcry",
                a = new ForkSideDef
                {
                    name = "Bloodlust",
                    line = "While the cry lasts, each kill makes it last a little longer.",
                    cards = new[]
                    {
                        Lane4Card("warcry.a.secondwind", "Second Wind", "When the cry ends you roar once more, and foes stagger again."),
                        Lane4Card("warcry.a.charge", "Charge", "You run faster while the cry lasts."),
                        Lane4Card("warcry.a.bloodup", "Blood Up", "While the cry lasts, your skills are ready sooner."),
                    },
                },
                b = new ForkSideDef
                {
                    name = "Commanding Roar",
                    line = "Your cry throws and staggers nearby foes and is ready sooner. It no longer boosts your attacks or life steal.",
                    deadTracks = new[] { SkillTracks.Area, SkillTracks.Extra },
                    cards = new[]
                    {
                        Lane4Card("warcry.b.laststand", "Last Stand", "When you fall below a third of your life, the cry sounds by itself."),
                        Lane4Card("warcry.b.brokenranks", "Broken Ranks", "Thrown foes Bleed."),
                        Lane4Card("warcry.b.shaken", "Shaken", "Staggered foes take more from your next hit."),
                    },
                },
            },
            new ForkDef
            {
                skill = "bonebreaker",
                a = new ForkSideDef
                {
                    name = "Scatter",
                    line = "A thrown foe makes foes Brittle where it lands.",
                    cards = new[]
                    {
                        Lane4Card("bonebreaker.a.bowling", "Bowling", "The thrown foe hurts and staggers every foe it hits on the way."),
                        Lane4Card("bonebreaker.a.cleanbreak", "Clean Break", "If the kick kills, the next kick is ready at once."),
                        Lane4Card("bonebreaker.a.threeatonce", "Three at Once", "The kick is wider and throws up to six foes."),
                    },
                },
                b = new ForkSideDef
                {
                    name = "Bone Spray",
                    line = "The kick staggers foes in place. Bone shards spray behind the first foe struck and make the foes they hit Brittle.",
                    deadTracks = new[] { SkillTracks.Extra },
                    cards = new[]
                    {
                        Lane4Card("bonebreaker.b.longspray", "Long Spray", "The shards fly twice as far and pass through foes."),
                        Lane4Card("bonebreaker.b.brittleburst", "Brittle Burst", "A foe already Brittle sends out twice as many shards."),
                        Lane4Card("bonebreaker.b.quickfoot", "Quick Foot", "Each foe the shards hit brings the next kick sooner."),
                    },
                },
            },
            new ForkDef
            {
                skill = "gravequake",
                a = new ForkSideDef
                {
                    name = "Aftershock",
                    line = "A second, wider quake follows.",
                    cards = new[]
                    {
                        Lane4Card("gravequake.a.thirdshock", "Third Shock", "A third, wider quake follows."),
                        Lane4Card("gravequake.a.gathering", "Gathering", "The last quake drags foes toward you."),
                        Lane4Card("gravequake.a.longstagger", "Long Stagger", "Foes stay staggered twice as long."),
                    },
                },
                b = new ForkSideDef
                {
                    name = "Bone Garden",
                    line = "The bone spikes stand for 4 s, hurting foes that come near and making them Brittle.",
                    cards = new[]
                    {
                        Lane4Card("gravequake.b.deeproots", "Deep Roots", "The spikes stand twice as long."),
                        Lane4Card("gravequake.b.impaled", "Impaled", "A foe thrown into the spikes takes heavy damage."),
                        Lane4Card("gravequake.b.collapse", "Collapse", "When the spikes fall they burst and stagger foes near them."),
                    },
                },
            },
            new ForkDef
            {
                skill = "bulwark",
                a = new ForkSideDef
                {
                    name = "Second Ward",
                    line = "The ward holds two charges.",
                    cards = new[]
                    {
                        Lane4Card("bulwark.a.fedbythefallen", "Fed by the Fallen", "Each kill brings the ward back sooner."),
                        Lane4Card("bulwark.a.lightstep", "Light Step", "While the ward holds, you run faster."),
                        Lane4Card("bulwark.a.thirdward", "Third Ward", "The ward holds three charges."),
                    },
                },
                b = new ForkSideDef
                {
                    name = "Breaking Ward",
                    line = "Rolling breaks your ward. The burst reaches twice as far and throws foes farther.",
                    cards = new[]
                    {
                        Lane4Card("bulwark.b.stunningbreak", "Stunning Break", "The burst staggers every foe it hits."),
                        Lane4Card("bulwark.b.openmoment", "Open Moment", "For a moment after the burst nothing can hurt you."),
                        Lane4Card("bulwark.b.quickmend", "Quick Mend", "If the burst kills three or more foes, the ward returns at once."),
                    },
                },
            },
            new ForkDef
            {
                skill = "aegis",
                a = new ForkSideDef
                {
                    name = "Seeping Shield",
                    line = "While the shield holds any blood, nearby foes Bleed each second.",
                    cards = new[]
                    {
                        Lane4Card("aegis.a.wideseep", "Wide Seep", "The shield makes foes Bleed twice as far."),
                        Lane4Card("aegis.a.thirsting", "Thirsting", "Foes that die Bleeding near you fill the shield."),
                        Lane4Card("aegis.a.fed", "Fed", "While the shield holds any blood, healing is stronger."),
                    },
                },
                b = new ForkSideDef
                {
                    name = "Blood Debt",
                    line = "Your shield holds twice as much blood. It bursts only when foes break it.",
                    cards = new[]
                    {
                        Lane4Card("aegis.b.paidinfull", "Paid in Full", "When the shield breaks, it bursts for everything it held."),
                        Lane4Card("aegis.b.sworn", "Sworn", "While the shield is full you attack faster."),
                        WithPenitentLine(Lane4Card("aegis.b.flaskofblood", "Flask of Blood", "Drinking a flask fills the shield."),
                            "Killing an elite, captain or Lord fills the shield."),
                    },
                },
            },
        };

        static ForkCard Lane4Card(string id, string name, string line) => new ForkCard { id = id, name = name, line = line };

        static ForkCard WithPenitentLine(ForkCard card, string line) { card.penitentLine = line; return card; }
    }
}
