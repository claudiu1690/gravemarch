using System.Collections.Generic;
using System.Linq;

namespace Gravemarch.Core
{
    /// Round 19 (brief r19_gear, section 3): the 40 named items, each in four rarities (Worn / Tempered / Lordly / Ancient).
    /// The single source for what a piece gives: the hit reads it through Gear.Sum, the cards and the Armoury through Gear.Lines.
    /// Items 1-12 are the brief's, as written; the other 28 follow its budget table (Worn 2, Tempered 4, Lordly 6, Ancient 9;
    /// one point = +3% damage, 3% less damage taken, +3% attack speed, +2% critical chance, +8% critical damage, +4% area,
    /// +4% projectile damage, +16 life, +1% life steal, +2% move speed, +0.2 m reach, flasks fill 6% faster; +1 Domain
    /// point 1.5, +1 foe per swing 2, a skill line 2-3, +1 flask or roll 3, +1 projectile 4).
    public class GearLine
    {
        public string stat; public float[] v;
        public GearLine(string stat, float w, float t, float l, float a) { this.stat = stat; v = new[] { w, t, l, a }; }
    }

    public class ItemDef
    {
        public string id, name, icon, look = "", source = "";
        public GearSlot slot; public Domain domain; public bool noDomain, relic;
        public List<GearLine> lines = new();
        public string signature = ""; public float[] sig = new float[4];
        public string weaponModel = "";
        public WeaponType weaponType;   // round 20: the moveset a weapon gives (sword, axe, mace, greatsword)
        public bool starter;            // round 21: the Soldier's Sword (the start weapon): never loot, never in the ledger
        public float Value(string stat, int r) { float s = 0; foreach (var l in lines) if (l.stat == stat) s += l.v[r]; return s; }
    }

    public static class GearTable
    {
        public static readonly List<ItemDef> Items = new();
        public static ItemDef Get(string id) => Items.Find(i => i.id == id) ?? (id == StarterId ? Starter : null);

        /// Round 21 (Core A's ask, owner's review): the start weapon is a real item, worn in the weapon slot whenever no
        /// other weapon is: a plain sword with no lines, the start sword's look (sword_A, Core A's ask). It is not
        /// in Items (the 42 loot items, the ledger, the drop pools), so every list of loot stays as it was.
        public const string StarterId = "soldiers_sword";
        public static readonly ItemDef Starter = new ItemDef
        {
            id = StarterId, name = "Soldier's Sword", slot = GearSlot.Weapon, noDomain = true, domain = Domain.Iron, icon = "GearIcons/sword",
            look = "sword_A", weaponType = WeaponType.Sword, starter = true, source = "start",   // sword_A = the plain start sword (Library.sword), seated in GMGearLooks
        };

        static ItemDef I(string id, string name, GearSlot slot, Domain? d, string icon, params GearLine[] lines)
        {
            var it = new ItemDef { id = id, name = name, slot = slot, domain = d ?? Domain.Iron, noDomain = !d.HasValue, icon = "GearIcons/" + icon };
            it.lines.AddRange(lines);
            it.look = slot.ToString().ToLowerInvariant() + "_" + (d.HasValue ? d.Value.ToString() : "plain");
            Items.Add(it); return it;
        }
        static ItemDef R(string id, string name, GearSlot slot, Domain? d, string icon, string source, string signature, float[] sig, params GearLine[] lines)
        {
            var it = I(id, name, slot, d, icon, lines);
            it.relic = true; it.source = source; it.signature = signature; it.sig = sig; it.look = "relic_" + id;
            return it;
        }
        static GearLine L(string stat, float w, float t, float l, float a) => new GearLine(stat, w, t, l, a);

        static GearTable()
        {
            const GearSlot W = GearSlot.Weapon, A = GearSlot.Armour, H = GearSlot.Helm, G = GearSlot.Gloves, B = GearSlot.Boots, T = GearSlot.Trinket;
            // ---------------------------------------------------------------- weapons
            I("marshals_longsword", "Marshal's Longsword", W, Domain.Bone, "sword", L("damage", 6, 6, 9, 12), L("foes", 0, 1, 1, 2), L("reach", 0, 0, 0.2f, 0.2f));
            I("headsmans_axe", "Headsman's Axe", W, Domain.Hex, "axe", L("critdmg", 16, 24, 32, 40), L("damage", 0, 3, 0, 0), L("foes", 0, 0, 1, 1), L("crit", 0, 0, 0, 4));
            I("rimecleaver", "Rimecleaver", W, Domain.Frost, "axe", L("damage", 3, 6, 6, 9), L("area", 4, 0, 0, 0), L("foes", 0, 1, 1, 2), L("domain:Frost", 0, 0, 1, 1));
            I("sanguine_falchion", "Sanguine Falchion", W, Domain.Blood, "sword", L("aspeed", 6, 6, 6, 9), L("damage", 0, 3, 3, 6), L("steal", 0, 1, 1, 2), L("foes", 0, 0, 1, 1));
            I("ossuary_mace", "Ossuary Mace", W, Domain.Bone, "mace", L("proj", 8, 8, 12, 16), L("foes", 0, 1, 1, 2), L("domain:Bone", 0, 0, 1, 1));
            // round 20 (owner 2026-11-20, brief r19_weapon_types choice 4B): a second mace with the warhammer look and a
            // non-relic greatsword; the ledger becomes 42
            I("gallowgate_maul", "Gallowgate Maul", W, Domain.Bone, "mace", L("damage", 6, 6, 9, 9), L("taken", 0, 3, 3, 6), L("domain:Bone", 0, 1, 1, 1), L("foes", 0, 0, 0, 1));
            I("executioners_greatsword", "Executioner's Greatsword", W, Domain.Blood, "sword", L("damage", 6, 6, 6, 9), L("aspeed", 0, 3, 6, 6), L("steal", 0, 0, 1, 1), L("foes", 0, 0, 0, 1));
            // ---------------------------------------------------------------- armour
            I("gallowgate_plate", "Gallowgate Plate", A, Domain.Blood, "armour", L("taken", 6, 6, 6, 6), L("life", 0, 32, 0, 32), L("domain:Blood", 0, 0, 1, 2), L("skill:bulwark", 0, 0, 15, 15));
            I("leech_knights_cuirass", "Leech-Knight's Cuirass", A, Domain.Blood, "armour2", L("life", 32, 32, 32, 48), L("steal", 0, 2, 0, 0), L("domain:Blood", 0, 0, 1, 2), L("skill:aegis", 0, 0, 20, 30));
            I("hexed_brigandine", "Hexed Brigandine", A, Domain.Hex, "armour", L("taken", 6, 6, 6, 9), L("crit", 0, 2, 2, 4), L("life", 0, 16, 32, 16), L("domain:Hex", 0, 0, 1, 2));
            I("rimewatch_hauberk", "Rimewatch Hauberk", A, Domain.Frost, "armour2", L("life", 32, 32, 32, 48), L("area", 0, 8, 8, 12), L("domain:Frost", 0, 0, 1, 2));
            I("bonewardens_mail", "Bonewarden's Mail", A, Domain.Bone, "armour", L("life", 32, 32, 48, 48), L("proj", 0, 8, 8, 12), L("domain:Bone", 0, 0, 1, 2));
            // ---------------------------------------------------------------- helms
            I("rimewatch_helm", "Rimewatch Helm", H, Domain.Frost, "helm", L("area", 8, 4, 4, 8), L("domain:Frost", 0, 2, 2, 3), L("skill:hoarfrost", 0, 0, 1, 2));
            I("gallowgate_greathelm", "Gallowgate Greathelm", H, Domain.Frost, "helm", L("taken", 6, 6, 6, 9), L("domain:Frost", 0, 1, 1, 2), L("life", 0, 8, 32, 48));
            I("witch_hunters_hood", "Witch-Hunter's Hood", H, Domain.Hex, "helm", L("crit", 4, 5, 6, 8), L("domain:Hex", 0, 1, 1, 2), L("skill:witchmark", 0, 0, 1, 1));
            I("tithe_circlet", "Tithe-Collector's Circlet", H, Domain.Blood, "helm", L("steal", 2, 2, 2, 3), L("domain:Blood", 0, 1, 1, 2), L("skill:harvest", 0, 0, 25, 25), L("life", 0, 8, 0, 0));
            I("ossuary_helm", "Ossuary Helm", H, Domain.Bone, "helm", L("proj", 8, 10, 8, 16), L("domain:Bone", 0, 1, 1, 2), L("skill:shards", 0, 0, 1, 1));
            // ---------------------------------------------------------------- gloves
            I("gravediggers_gauntlets", "Gravedigger's Gauntlets", G, Domain.Bone, "gloves", L("proj", 8, 10, 10, 12), L("domain:Bone", 0, 1, 1, 2), L("skill:spikes", 0, 0, 1, 2));
            I("marshals_vambraces", "Marshal's Vambraces", G, Domain.Blood, "gloves", L("aspeed", 6, 6, 9, 12), L("damage", 0, 6, 3, 9), L("skill:cleave", 0, 0, 0.4f, 0.4f));
            I("frostbitten_grips", "Frostbitten Grips", G, Domain.Frost, "glove", L("area", 8, 8, 8, 12), L("skill:lance", 0, 1, 1, 2), L("domain:Frost", 0, 0, 1, 1));
            I("hexbinder_wraps", "Hexbinder Wraps", G, Domain.Hex, "glove", L("crit", 4, 4, 4, 6), L("critdmg", 0, 16, 16, 32), L("skill:gravecircle", 0, 0, 1, 1));
            I("butchers_gloves", "Butcher's Gloves", G, Domain.Blood, "gloves", L("aspeed", 6, 9, 9, 12), L("steal", 0, 1, 1, 2), L("skill:aegis", 0, 0, 20, 30));
            // ---------------------------------------------------------------- boots
            I("fenwalker_boots", "Fenwalker Boots", B, null, "boots", L("move", 4, 4, 6, 8), L("flaskfill", 0, 12, 0, 12), L("roll", 0, 0, 1, 1));
            I("ironshod_sabatons", "Ironshod Sabatons", B, Domain.Frost, "boots", L("taken", 6, 6, 6, 9), L("move", 0, 4, 4, 6), L("domain:Frost", 0, 0, 1, 2));
            I("rimestriders", "Rimestriders", B, Domain.Frost, "boot", L("move", 4, 4, 4, 6), L("area", 0, 8, 8, 12), L("domain:Frost", 0, 0, 1, 2));
            I("hexwalkers", "Hexwalkers", B, Domain.Hex, "boot", L("move", 4, 4, 4, 6), L("crit", 0, 4, 2, 6), L("roll", 0, 0, 1, 1));
            I("bonestep_greaves", "Bonestep Greaves", B, Domain.Bone, "boots", L("move", 4, 4, 4, 6), L("proj", 0, 8, 8, 12), L("domain:Bone", 0, 0, 1, 2));
            // ---------------------------------------------------------------- trinkets
            I("hexwrights_band", "Hexwright's Band", T, Domain.Hex, "ring", L("crit", 4, 4, 4, 4), L("critdmg", 0, 16, 16, 16), L("skill:witchmark", 0, 0, 1, 1), L("domain:Hex", 0, 0, 0, 2));
            I("iron_oath_ring", "Iron Oath Ring", T, Domain.Hex, "ring2", L("damage", 6, 7, 12, 18), L("domain:Hex", 0, 1, 1, 2));
            I("hoarfrost_locket", "Hoarfrost Locket", T, Domain.Frost, "amulet", L("area", 8, 10, 8, 12), L("domain:Frost", 0, 1, 1, 1), L("skill:hoarfrost", 0, 0, 1, 2));
            I("reeves_vial", "Reeve's Vial", T, Domain.Blood, "amulet2", L("flaskfill", 12, 12, 12, 18), L("life", 0, 32, 32, 48), L("flask", 0, 0, 1, 1));
            I("knucklebone_charm", "Knucklebone Charm", T, Domain.Bone, "amulet", L("proj", 8, 10, 18, 12), L("domain:Bone", 0, 1, 1, 1), L("projcount", 0, 0, 0, 1));
            // ---------------------------------------------------------------- relics (each has one named source)
            R("crown_pale_warden", "Crown of the Pale Warden", H, Domain.Bone, "helm", "lord:Bone",
                "When a captain, elite or Warden dies, you deal {0}% more damage for 10 s", new float[] { 20, 25, 30, 40 },
                L("life", 32, 32, 48, 64), L("taken", 0, 6, 9, 12));
            R("oathbreaker", "Oathbreaker", W, Domain.Hex, "sword", "lord:Hex",
                "After you cast your Sigil, your next {0} swings hit every foe in reach for double damage", new float[] { 5, 6, 8, 10 },
                L("damage", 6, 9, 12, 15), L("reach", 0, 0.2f, 0.2f, 0.4f));
            R("marrow_reliquary", "Marrow Reliquary", T, Domain.Bone, "relic", "boss",
                "Each foe you kill has a {0}% chance to burst into a bone shard that flies at the nearest foe for 60% of your damage", new float[] { 6, 8, 10, 14 },
                L("proj", 8, 8, 12, 12), L("domain:Bone", 0, 1, 1, 2));
            R("winters_last_breath", "Winter's Last Breath", B, Domain.Frost, "boots", "lord:Frost",
                "Your roll leaves frost for 3 s that Chills foes; frozen foes take {0}% more damage from everything", new float[] { 15, 20, 25, 35 },
                L("move", 4, 4, 4, 6), L("domain:Frost", 0, 1, 2, 2));
            R("ironoath_bulwark", "Ironoath Bulwark", A, Domain.Frost, "armour2", "lord:Frost",
                "When a blow takes a tenth of your life, your next swing deals {0}% more damage", new float[] { 50, 60, 75, 100 },
                L("life", 32, 32, 48, 64), L("taken", 0, 3, 6, 9));
            R("reeves_spurs", "The Reeve's Spurs", B, Domain.Blood, "boot", "lord:Blood",
                "Each roll heals {0}% of your life", new float[] { 3, 4, 5, 6 },
                L("move", 4, 4, 6, 6), L("roll", 0, 0, 1, 1));
            R("black_verdict_signet", "Black Verdict Signet", T, Domain.Hex, "ring", "champion:Hex",
                "Critical hits Curse the foe for {0} s", new float[] { 2, 3, 3, 4 },
                L("crit", 4, 4, 6, 8), L("domain:Hex", 0, 0, 1, 1));
            R("margraves_gauntlets", "Margrave's Gauntlets", G, Domain.Blood, "gloves", "champion:Cinder",
                "Your third swing makes the foes it strikes Bleed for {0}% of the hit over 3 s", new float[] { 20, 25, 30, 40 },
                L("aspeed", 6, 6, 9, 9), L("domain:Blood", 0, 0, 1, 1));
            R("champions_greatblade", "Champion's Greatblade", W, Domain.Hex, "sword", "champion:Pale",
                "Heavy attacks hit every foe in reach and deal {0}% more damage", new float[] { 10, 20, 30, 40 },
                L("damage", 6, 9, 9, 12), L("reach", 0, 0, 0.2f, 0.4f));
            R("colossus_heart", "The Regent's Heart", A, Domain.Bone, "armour", "boss",
                "Below a third of your life, you take {0}% less damage", new float[] { 15, 20, 25, 35 },
                L("life", 32, 48, 48, 64), L("taken", 0, 0, 3, 6));

            // the look family per item (docs/gear_parts_survey.md, Resources/GMGearLooks.asset); rarity changes only the finish.
            // Trinkets have no model. The brief's 12 use the survey's suggestions.
            var looks = new Dictionary<string, string>
            {
                ["marshals_longsword"] = "sword_B", ["headsmans_axe"] = "axe_B", ["rimecleaver"] = "cleaver_A", ["sanguine_falchion"] = "sword_C", ["ossuary_mace"] = "mace_B", ["gallowgate_maul"] = "mace_D", ["executioners_greatsword"] = "sword_G",
                ["oathbreaker"] = "sword_R", ["champions_greatblade"] = "sword_D",
                ["gallowgate_plate"] = "armour_C", ["leech_knights_cuirass"] = "armour_D", ["hexed_brigandine"] = "armour_A", ["rimewatch_hauberk"] = "armour_B",
                ["bonewardens_mail"] = "armour_C", ["ironoath_bulwark"] = "armour_C", ["colossus_heart"] = "armour_D",
                ["rimewatch_helm"] = "helm_B", ["gallowgate_greathelm"] = "helm_C", ["witch_hunters_hood"] = "helm_A", ["tithe_circlet"] = "helm_A", ["ossuary_helm"] = "helm_D",
                ["crown_pale_warden"] = "helm_R",
                ["gravediggers_gauntlets"] = "gloves_C", ["marshals_vambraces"] = "gloves_B", ["frostbitten_grips"] = "gloves_A", ["hexbinder_wraps"] = "gloves_A",
                ["butchers_gloves"] = "gloves_D", ["margraves_gauntlets"] = "gloves_D",
                ["fenwalker_boots"] = "boots_A", ["ironshod_sabatons"] = "boots_C", ["rimestriders"] = "boots_B", ["hexwalkers"] = "boots_A", ["bonestep_greaves"] = "boots_C",
                ["winters_last_breath"] = "boots_D", ["reeves_spurs"] = "boots_B",
            };
            foreach (var it in Items) it.look = looks.TryGetValue(it.id, out var lk) ? lk : "";
            // round 20: the weapon types (owner: Oathbreaker stays one-handed; the cleaver is an axe)
            var types = new Dictionary<string, WeaponType>
            {
                ["marshals_longsword"] = WeaponType.Sword, ["sanguine_falchion"] = WeaponType.Sword, ["oathbreaker"] = WeaponType.Sword,
                ["headsmans_axe"] = WeaponType.Axe, ["rimecleaver"] = WeaponType.Axe,
                ["ossuary_mace"] = WeaponType.Mace, ["gallowgate_maul"] = WeaponType.Mace,
                ["champions_greatblade"] = WeaponType.Greatsword, ["executioners_greatsword"] = WeaponType.Greatsword,
            };
            foreach (var it in Items) if (it.slot == GearSlot.Weapon) it.weaponType = types.TryGetValue(it.id, out var wt) ? wt : WeaponType.Sword;
        }

        // ---------------------------------------------------------------- budget (for the "better" arrow and the autotest line)

        public static float Cost(string stat) => stat switch
        {
            "damage" or "taken" or "aspeed" => 1f / 3f, "crit" => 0.5f, "critdmg" => 1f / 8f, "area" or "proj" => 0.25f, "life" => 1f / 16f,
            "steal" => 1f, "move" => 0.5f, "reach" => 5f, "flaskfill" => 1f / 6f, "foes" => 2f, "flask" or "roll" => 3f, "projcount" => 4f,
            _ when stat.StartsWith("domain:") => 1.5f,
            "skill:bulwark" or "skill:aegis" or "skill:harvest" => 2f / 20f,
            "skill:cleave" => 2f / 0.4f,
            _ when stat.StartsWith("skill:") => 2f,
            _ => 0f,
        };
        public static float Budget(ItemDef d, int r) => d == null ? 0 : d.lines.Sum(l => l.v[r] * Cost(l.stat)) + (d.relic ? 2f : 0f);
    }
}
