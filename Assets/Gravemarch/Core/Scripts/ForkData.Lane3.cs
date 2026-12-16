namespace Gravemarch.Core
{
    internal static partial class ForkData
    {
        internal static readonly ForkDef[] Lane3 =
        {
            new ForkDef
            {
                skill = "markingthrust",
                a = Side3("Deep Mark", "The first foe the thrust hits takes half again as much damage and stays Cursed twice as long.",
                    Card3("markingthrust.a.pinned", "Pinned", "The first foe the thrust hits is staggered for longer."),
                    Card3("markingthrust.a.surekill", "Sure Kill", "If the first foe dies while Cursed, the thrust is ready again at once."),
                    Card3("markingthrust.a.openguard", "Open Guard", "Your Weapon Attack always crits the foe you marked.")),
                b = Side3("Black Lane", "The thrust leaves a lane of soot for 4 s that Curses foes standing in it.",
                    Card3("markingthrust.b.longlane", "Long Lane", "The thrust and its lane reach half again as far."),
                    Card3("markingthrust.b.chokingsoot", "Choking Soot", "Foes in the lane are slowed."),
                    Card3("markingthrust.b.smoulder", "Smoulder", "The lane hurts foes standing in it."))
            },
            new ForkDef
            {
                skill = "headsmansleap",
                a = Side3("Final Stroke", "Cursed foes take half again as much damage from the landing.",
                    Card3("headsmansleap.a.chosenhead", "Chosen Head", "You leap at the strongest Cursed foe in reach instead of the thickest group."),
                    Card3("headsmansleap.a.cleancut", "Clean Cut", "If the landing kills, the leap is ready again in half the time."),
                    Card3("headsmansleap.a.dread", "Dread", "When the landing kills, the foes around it are staggered.")),
                b = Side3("Long Leap", "You can leap twice as far and the leap is ready again sooner.",
                    Card3("headsmansleap.b.untouchable", "Untouchable", "From take-off until a moment after landing, nothing can hurt you."),
                    Card3("headsmansleap.b.leapagain", "Leap Again", "If the landing hits five or more foes, you can leap again at once."),
                    Card3("headsmansleap.b.crater", "Crater", "The landing throws every foe it hits outward."))
            },
            new ForkDef
            {
                skill = "doomingblow",
                a = Side3("Spreading Doom", "If the foe dies while Cursed, the Curse passes to foes around it.",
                    Card3("doomingblow.a.widedoom", "Wide Doom", "The Curse passes twice as far."),
                    Card3("doomingblow.a.doomsweight", "Doom's Weight", "Foes that catch the Curse are staggered."),
                    Card3("doomingblow.a.unending", "Unending", "A Curse passed on this way can pass on again.")),
                b = Side3("Death Sentence", "The longer the struck foe lives while Cursed, the more damage it takes from you.",
                    Card3("doomingblow.b.noreprieve", "No Reprieve", "The Curse on a doomed foe does not end until it dies."),
                    Card3("doomingblow.b.next", "Next", "When the doomed foe dies, the blow is ready again at once."),
                    Card3("doomingblow.b.headsmansdue", "Headsman's Due", "When the doomed foe dies, you are healed."))
            },
            new ForkDef
            {
                skill = "rendingflurry",
                a = Side3("Deep Cuts", "Its Bleed lasts twice as long.",
                    Card3("rendingflurry.a.openartery", "Open Artery", "A foe already Bleeding takes all the Bleed it has left at once when the flurry hits it."),
                    Card3("rendingflurry.a.hamstring", "Hamstring", "Bleeding foes are slowed."),
                    Card3("rendingflurry.a.bloodtrail", "Blood Trail", "When a Bleeding foe dies, its Bleed passes to the nearest foe.")),
                b = Side3("Reaping Flurry", "Your cuts swing in different directions around you, reaching more foes with each cut.",
                    Card3("rendingflurry.b.lastcut", "Last Cut", "The last cut throws foes back."),
                    Card3("rendingflurry.b.killcount", "Kill Count", "Each kill during the flurry adds one more cut."),
                    Card3("rendingflurry.b.quickened", "Quickened", "After the flurry your Weapon Attack is faster for a few seconds."))
            },
            new ForkDef
            {
                skill = "gravecircle",
                a = Side3("Grave Pulse", "Every 5 s the circle bursts outward and staggers everything it reaches.",
                    Card3("gravecircle.a.quickpulse", "Quick Pulse", "The circle bursts more often."),
                    Card3("gravecircle.a.throwingpulse", "Throwing Pulse", "The burst throws foes back."),
                    Card3("gravecircle.a.longmark", "Long Mark", "Foes hit by the burst stay Cursed twice as long.")),
                b = Side3("Planted Circle", "The circle stays where you stand and deals double damage. Roll to call it to you.",
                    Card3("gravecircle.b.hallowed", "Hallowed Ground", "Inside your circle you take less damage."),
                    Card3("gravecircle.b.twocircles", "Two Circles", "When you call the circle, the old one stays for a few seconds."),
                    Card3("gravecircle.b.hungryground", "Hungry Ground", "Each foe that dies inside the circle heals you a little."))
            }
        };

        static ForkSideDef Side3(string name, string line, params ForkCard[] cards) =>
            new ForkSideDef { name = name, line = line, cards = cards };

        static ForkCard Card3(string id, string name, string line) =>
            new ForkCard { id = id, name = name, line = line };
    }
}
