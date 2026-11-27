using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public static class ProgressionDebug
    {
        static bool Enabled => AutoPilot.Requested() || GM.QuickPlayActive;
        static int Arg(string name) => Enabled ? AutoPilot.ArgInt(name, -1) : -1;
        public static int StartLevel
        {
            get
            {
                int arg = Arg("-startlevel");
                if (arg > 0) return Mathf.Min(97, arg);
                return -1;   // r37 Core A: quick play's level comes from carry's GM.QuickStartLevel
            }
        }
        public static int Held(int actual) => Arg("-heldcount") >= 0 ? Mathf.Clamp(Arg("-heldcount"), 0, 19) : actual;
        public static bool Carried => Progression.CarriedLevels || StartLevel > 0 || Arg("-heldcount") >= 0;
        public static int Skulls(int actual) => Arg("-startskulls") < 0 ? actual : Mathf.Clamp(Arg("-startskulls"), 0, Progression.SkullCap);
        public static int LoseAt => Arg("-loseat");

        // Build the autotest's incoming map from its real, seeded province payouts.
        // Quick play keeps the user's actual equipment and province ownership.
        internal static void PrepareMap(Campaign map, string targetId)
        {
            int wanted = Arg("-heldcount");
            if (!AutoPilot.I || GM.QuickPlayActive || wanted < 0) return;
            var target = map.Find(targetId);
            var path = map.provinces.Where(p => p.held && !p.start).ToHashSet();
            foreach (var p in map.provinces) p.held = p.start;
            string[] args = System.Environment.GetCommandLineArgs();
            bool rollGear = !args.Any(a => a == "-gear" || a == "-gearset" || a == "-nogear");
            int count = 0;
            for (; count < Mathf.Min(19, wanted); count++)
            {
                var p = map.provinces.Where(q => q != target && !q.stronghold && map.Attackable(q))
                    .OrderByDescending(path.Contains).ThenBy(map.Depth).ThenBy(q => q.id, System.StringComparer.Ordinal).FirstOrDefault();
                if (p == null) break;
                if (rollGear)
                {
                    if (count == 0 && p.kind == "Treasure") map.FixFirstLoot(p);
                    if (!string.IsNullOrEmpty(p.chestKey)) Take(p.chestKey, p.name);
                    var relic = Campaign.RelicFor(p);
                    if (!string.IsNullOrEmpty(relic)) Take(relic + ":0", p.name);
                    else if (p.endKeys.Count > 0)
                    {
                        var best = p.endKeys.Select(key => Gear.Offer(key, p.name))
                            .Where(piece => piece != null).OrderByDescending(piece => GearTable.Budget(GearTable.Get(piece.id), piece.rarity)).FirstOrDefault();
                        if (best != null) Take(Gear.Key(best), p.name);
                    }
                }
                p.held = p.endClaimed = true;
                p.chestClaimed = p.chestSlot >= 0;
            }
            map.taken = count;
            if (target != null && !map.Attackable(target)) map.unlockAll = true;
            GM.I.AutoEquip();
            Debug.Log($"[Rules] simulated {count} held: {string.Join(", ", map.provinces.Where(p => p.held && !p.start).Select(p => p.id))}; worn {Gear.WornLine()}");

            void Take(string key, string province)
            {
                var piece = Gear.FromKey(key, "Debug conquest, " + province);
                if (piece == null) return;
                Gear.Add(piece, true, piece.source);
                GM.I.AutoEquip();
            }
        }

        internal static void Deal(Build build, int target, System.Random offers, Hero hero)
        {
            int n = 0;
            while (build.level < target)
            {
                build.level++;
                hero.HpMax += 12f;
                hero.Heal(12f);
                var cards = build.RollOffers(offers);
                if (cards.Count == 0) throw new System.InvalidOperationException("Empty debug starting hand at level " + build.level);
                int choice = AutoPilot.StartingPick(cards.Select(a => a.view).ToList(), build.level, offers);
                build.Apply(cards[choice]);
                n++;
            }
            Debug.Log($"[Rules] start level {build.level}, dealt {n} picks, held {Battle.I.taken}");
        }
    }
}
