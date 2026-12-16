namespace Gravemarch.Core
{
    internal static partial class ForkData
    {
        internal static readonly ForkDef[] Lane2 =
        {
            new()
            {
                skill = "cleave",
                a = Lane2Side("Marshal's Cleave", "Every third swing cleaves all around you and throws foes back.", new[]
                {
                    Lane2Card("cleave.a.relentless", "Relentless", "Every second swing cleaves."),
                    Lane2Card("cleave.a.drivenback", "Driven Back", "Foes thrown by the cleave hurt the foes they land on."),
                    Lane2Card("cleave.a.ironfooting", "Iron Footing", "For a moment after each cleave you take less damage.")
                }, Lane2Card("cleave.a.last", "Earthshaker", "After each cleave the ground breaks around you and hits everything in the circle again.")),
                b = Lane2Side("Sundering Blow", "Every third swing sends a shockwave rolling ahead through foes.", new[]
                {
                    Lane2Card("cleave.b.longreach", "Long Reach", "The shockwave rolls twice as far."),
                    Lane2Card("cleave.b.breakingwave", "Breaking Wave", "The shockwave staggers every foe it passes."),
                    Lane2Card("cleave.b.quickverdict", "Quick Verdict", "Every second swing sends a shockwave.")
                }, Lane2Card("cleave.b.last", "Sundering Verdict", "Each shockwave becomes three, rolling ahead in a fan."))
            },
            new()
            {
                skill = "harvest",
                a = Lane2Side("Blood Tide", "Before the spin lands, it drags nearby foes to you.", new[]
                {
                    Lane2Card("harvest.a.secondturn", "Second Turn", "The spin turns twice."),
                    Lane2Card("harvest.a.redwake", "Red Wake", "Dragged foes Bleed before the spin lands."),
                    Lane2Card("harvest.a.glut", "Glut", "Each foe killed by the spin brings the next Harvest sooner.")
                }),
                b = Lane2Side("Flying Blades", "The spin sends blades flying outward that cut foes and make them Bleed.", new[]
                {
                    Lane2Card("harvest.b.homecoming", "Homecoming", "The blades fly back to you and cut again."),
                    Lane2Card("harvest.b.bladefeast", "Blade Feast", "Each foe a blade cuts heals you."),
                    Lane2Card("harvest.b.widecast", "Wide Cast", "Twice as many blades.")
                })
            },
            new()
            {
                skill = "rimesweep",
                a = Lane2Side("Rime Wake", "The sweep leaves a strip of frost that hurts and Chills.", new[]
                {
                    Lane2Card("rimesweep.a.lastingfrost", "Lasting Frost", "The frost stays twice as long."),
                    Lane2Card("rimesweep.a.blackice", "Black Ice", "Foes that stand on the frost for two seconds freeze."),
                    Lane2Card("rimesweep.a.homeground", "Home Ground", "While you stand on your frost, the sweep is ready twice as fast.")
                }),
                b = Lane2Side("Winter Edge", "The sweep sends a crescent of ice flying ahead through foes, hurting and Chilling them.", new[]
                {
                    Lane2Card("rimesweep.b.splinter", "Splinter", "At the end of its flight the crescent breaks into three shards."),
                    Lane2Card("rimesweep.b.twinedge", "Twin Edge", "A second crescent flies behind you."),
                    Lane2Card("rimesweep.b.keenfrost", "Keen Frost", "A frozen foe hit by the crescent takes double.")
                })
            },
            new()
            {
                skill = "shatterblow",
                a = Lane2Side("Cold Snap", "If no frozen foe is hit, the first foe struck freezes.", new[]
                {
                    Lane2Card("shatterblow.a.hardfrost", "Hard Frost", "Foes frozen by the blow stay frozen twice as long."),
                    Lane2Card("shatterblow.a.twoatastroke", "Two at a Stroke", "The blow also freezes the second foe it strikes."),
                    Lane2Card("shatterblow.a.markedforbreaking", "Marked for Breaking", "A foe frozen by the blow takes double from your next Shatterblow.")
                }),
                b = Lane2Side("Avalanche", "Shattered foes throw ice shards. A frozen foe struck by a shard shatters too.", new[]
                {
                    Lane2Card("shatterblow.b.rollingice", "Rolling Ice", "The shards Chill every foe they hit."),
                    Lane2Card("shatterblow.b.breaker", "Breaker", "Each shatter brings the next Shatterblow sooner."),
                    Lane2Card("shatterblow.b.giantsbane", "Giant's Bane", "A Chilled captain or Lord is struck as if frozen.")
                })
            },
            new()
            {
                skill = "rimestomp",
                a = Lane2Side("Deep Freeze", "The stomp freezes two more foes, and they stay frozen longer.", new[]
                {
                    Lane2Card("rimestomp.a.icetomb", "Ice Tomb", "Foes frozen by the stomp take double from your next hit."),
                    Lane2Card("rimestomp.a.widecold", "Wide Cold", "The stomp Chills twice as far."),
                    Lane2Card("rimestomp.a.again", "Again", "If three or more foes freeze, the stomp is ready again at once.")
                }),
                b = Lane2Side("Frost Road", "The stomp sends a road of frost ahead. It hurts and staggers foes, freezing the first and Chilling those behind.", new[]
                {
                    Lane2Card("rimestomp.b.threeroads", "Three Roads", "Three roads of frost fan out."),
                    Lane2Card("rimestomp.b.holdfast", "Hold Fast", "Captains and Lords caught on the road are frozen for a moment."),
                    Lane2Card("rimestomp.b.coldtrail", "Cold Trail", "The road stays for 3 s and Chills foes that cross it.")
                })
            }
        };

        static ForkSideDef Lane2Side(string name, string line, ForkCard[] cards, ForkCard last = null) =>
            new() { name = name, line = line, cards = cards, last = last };

        static ForkCard Lane2Card(string id, string name, string line) => new() { id = id, name = name, line = line };
    }
}
