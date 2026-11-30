using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    /// Round 20 (weapon types) in the editor: rebuild the gear looks (sword_G) and the library (the full-clip fix and
    /// the per-type clips), then check the type table: every move's clip exists, its hit frame, the item -> type map,
    /// the 42-item ledger. Output: docs/shots/round20/type_check.txt.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMR20.Prepare
    public static class GMR20
    {
        public static void Prepare()
        {
            GMGearLooksBuild.Generate();
            GMCoreBuild.Generate();
            TypeCheck();
        }

        /// Prepare, the type check, then the test player in Builds/Player_r20 (never Build/).
        public static void Build() { Prepare(); GMCoreBuild.PlayerR20Quick(); }

        public static void TypeCheck()
        {
            var lines = new List<string>();
            void Check(bool ok, string what) => lines.Add((ok ? "PASS " : "FAIL ") + what);
            var lib = Resources.Load<Library>("GMCoreLibrary");
            Library.ClipEntry Clip(string k) => lib ? lib.clips.Find(c => c.key == k) : null;
            foreach (var t in new[] { WeaponType.Sword, WeaponType.Axe, WeaponType.Mace, WeaponType.Greatsword })
            {
                var k = Weapons.Of(t);
                foreach (var m in k.combo.Append(k.heavy))
                {
                    var c = Clip(m.clip);
                    bool ok = c != null && c.clip;
                    float sp = ok ? (c.hit > 0 ? c.hit : c.clip.length * 0.35f) / m.hitAfter : 0f;
                    float start = sp > 1.8f ? (c.hit - m.hitAfter * 1.8f) : 0f;
                    Check(ok, $"{k.name} {m.name}: clip {m.clip}{(ok ? $" {(c.stab ? "STAB (drawn as a thrust)" : $"cut {(c.sideways < 0 ? "to the left" : "to the right")} {Mathf.Abs(c.sideways):0.00} m")}, {c.clip.length:0.00} s, hit frame {c.hit:0.00} s, plays from {start:0.00} s at x{Mathf.Min(sp, 1.8f):0.00}; hit {m.hitAfter:0.000} s after the press; {m.dmg:0.0}x, {m.reach:0.0} m, {(m.shape == HitShape.Line ? $"line {m.width:0.0} m wide" : $"{m.arc:0} degrees")}, {m.foes} foes{(m.ring > 0 ? $", ring {m.ring:0.0} m at {m.ringDmg:P0}" : "")}" : " MISSING")}");
                }
            }
            if (Gear.ItemsEnabled)
            {
                var weapons = GearTable.Items.Where(i => i.slot == GearSlot.Weapon).ToList();
                Check(GearTable.Items.Count == 42 && GearTable.Items.Count(i => i.relic) == 10, $"42 items, 10 relics (have {GearTable.Items.Count}, {GearTable.Items.Count(i => i.relic)})");
                foreach (var w in weapons) lines.Add($"  {w.name}: {w.weaponType}, look {w.look}, icon {w.icon}");
                Check(weapons.Count(w => w.weaponType == WeaponType.Mace) == 2 && weapons.Count(w => w.weaponType == WeaponType.Greatsword) == 2, "two maces and two greatswords");
                Check(GearTable.Get("oathbreaker").weaponType == WeaponType.Sword, "Oathbreaker stays one-handed (a sword)");
                Check(GearTable.Get("champions_greatblade").icon.EndsWith("sword"), "Champion's Greatblade's icon is the sword");
            }
            var looks = GearLooks.I;
            foreach (var lk in new[] { "sword_G", "mace_D", "axe_B", "mace_B" }) Check(looks && looks.Weapon(lk) != null && looks.Weapon(lk).prefab, $"look {lk} seated ({(looks && looks.Weapon(lk) != null ? looks.Weapon(lk).length.ToString("0.00") + " m" : "-")})");
            foreach (var k in new[] { "e_attack", "e_heavy", "e_slam", "e_stagger", "h_a2", "h_heavy" })
            {
                var c = Clip(k);
                lines.Add($"  {k}: {(c != null && c.clip ? $"{c.clip.length:0.00} s, hit {c.hit:0.00} s" : "MISSING")}");
            }
            Directory.CreateDirectory("docs/shots/round20");
            Directory.CreateDirectory("docs/shots/round21"); File.WriteAllLines("docs/shots/round21/type_check.txt", lines);
            Debug.Log("[GMR20] type check\n" + string.Join("\n", lines));
        }
    }
}
