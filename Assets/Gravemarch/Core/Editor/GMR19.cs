using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    /// Round 19 checks in the editor: the gear save round trip (to a scratch file, never the owner's), equip / salvage /
    /// temper / the full stash, the budgets of all 40 items, and the stat sums. Output: docs/shots/round19/gear_check.txt.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMR19.GearCheck
    public static class GMR19
    {
        public static void GearCheck()
        {
            var lines = new List<string>();
            void Check(bool ok, string what) => lines.Add((ok ? "PASS " : "FAIL ") + what);
            string tmp = Path.GetFullPath("Temp/gear_check.json");
            if (File.Exists(tmp)) File.Delete(tmp);
            Gear.SavePathOverride = tmp; Gear.ForcePersist = true; Gear.Unload(); Gear.EnsureLoaded();
            try
            {
                Check(Gear.LedgerEmpty, "a fresh save is empty");
                var helm = Gear.NewPiece("rimewatch_helm", 1, "test");
                Check(Gear.Add(helm, true) == "worn", "a piece goes onto an empty slot");
                Check(Mathf.Approximately(Gear.Sum("area"), 4f) && Gear.DomainPoints().TryGetValue(Domain.Frost, out var fp) && fp == 2, "Rimewatch Helm, Tempered: area +4%, Frost +2");
                var helm2 = Gear.NewPiece("ossuary_helm", 0, "test");
                Check(Gear.Add(helm2, true) == "stash", "a second helm goes to the stash");
                Check(Gear.Equip(helm2.uid) && Gear.Worn(GearSlot.Helm).uid == helm2.uid, "equip swaps, the old one to the stash");
                for (int i = 0; i < 12; i++) Gear.Add(Gear.NewPiece("fenwalker_boots", 0, "fill"), false);
                Check(Gear.StashFull && GameState.GearWaiting.Count >= 1, "a full stash sends new pieces to the waiting list");
                int gi = Gear.GraveIron; var w = GameState.GearWaiting[0].uid;
                var first = GameState.GearStash[0].uid;
                Check(Gear.Salvage(first) && Gear.GraveIron == gi + 3 && GameState.GearWaiting.All(v => v.uid != w), "salvage gives Grave-iron and moves a waiting piece up");
                Gear.AddGraveIron(100);
                Check(!Gear.Temper(helm.uid), "temper refused above tier 1's cap (Tempered)");
                var boots = GameState.GearStash.First(v => v.id == "fenwalker_boots").uid;
                Check(Gear.Temper(boots) && Gear.Find(boots).rarity == 1, "temper raises Worn to Tempered for 5");
                Gear.Equip(boots);
                Check(Mathf.Approximately(Gear.Sum("move"), 4f) && Mathf.Approximately(Gear.Sum("flaskfill"), 12f), "Fenwalker Boots, Tempered: move +4%, flasks 12% faster");
                Check(Stats.FoesPerSwing(false, false) == 2 && Stats.FoesPerSwing(true, false) == 3 && Stats.FoesPerSwing(false, true) == 4, "foes per swing 2 / 3 / 4 bare");
                Gear.Add(Gear.NewPiece("marshals_longsword", 3, "test"), true);
                Check(Stats.FoesPerSwing(false, false) == 4 && Mathf.Abs(Stats.SwingReach(false, false) - 2.5f) < 0.01f, "Marshal's Longsword, Ancient: foes +2, reach +0.2 m");
                int worn = Gear.WornPieces.Count(); string wornLine = Gear.WornLine(); int giNow = Gear.GraveIron;
                Gear.Unload(); Gear.EnsureLoaded();
                Check(Gear.WornPieces.Count() == worn && Gear.WornLine() == wornLine && Gear.GraveIron == giNow, "the save round-trips (worn, Grave-iron)");
                Check(GameState.Ledger.Count == 42 && GameState.Ledger.Count(l => l.relic) == 10, "the ledger lists 42 items, 10 relics (round 20: +2 weapons)");
                Check(GameState.GearWorn.Count == 6, "six worn views");
                lines.Add("");
                lines.Add("Budgets (Worn / Tempered / Lordly / Ancient; targets 2 / 4 / 6 / 9, relics +2 for the signature):");
                foreach (var d in GearTable.Items) lines.Add($"  {d.name,-28} {d.slot,-8} {(d.noDomain ? "-" : d.domain.ToString()),-6} " + string.Join(" / ", Enumerable.Range(0, 4).Select(r => GearTable.Budget(d, r).ToString("0.0"))) + (d.relic ? "  relic: " + d.source : ""));
            }
            finally { Gear.ForcePersist = false; Gear.SavePathOverride = null; Gear.Unload(); }
            Directory.CreateDirectory("docs/shots/round19");
            File.WriteAllLines("docs/shots/round19/gear_check.txt", lines);
            Debug.Log("[GMR19] " + lines.Count(l => l.StartsWith("PASS")) + " passed, " + lines.Count(l => l.StartsWith("FAIL")) + " failed");
        }
    }
}
