using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    /// Round 21 (Core B) checks in the editor. Never the owner's gear file: a scratch file under Temp/.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMR21.GearCheck  -> docs/shots/round21/gear_check_r21.txt
    ///      Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMR21.WallProbe  -> docs/shots/round21/coldharrow_walls.txt
    public static class GMR21
    {
        const string Out = "docs/shots/round21";

        /// The Armoury's own path: GameState.GearStash / GearWorn read as the UI reads them (GMGear.Items), the requests sent
        /// as the UI sends them (GMGear.Request with the UI item's id), the requests wired as GM wires them.
        public static void GearCheck()
        {
            var lines = new List<string>();
            int pass = 0, fail = 0;
            void Check(bool ok, string what) { lines.Add((ok ? "PASS " : "FAIL ") + what); if (ok) pass++; else fail++; }
            string tmp = Path.GetFullPath("Temp/gear_check_r21.json");
            if (File.Exists(tmp)) File.Delete(tmp);
            int changed = 0; Action onChanged = () => changed++;
            var keep = (GameRequests.Equip, GameRequests.TakeOff, GameRequests.Salvage, GameRequests.Temper, GameRequests.ToStash);
            GameEvents.GearChanged += onChanged;
            // as GM.Awake wires them (GearOpen is true on the map)
            GameRequests.Equip = uid => Gear.Equip(uid);
            GameRequests.TakeOff = slot => Gear.TakeOff(slot);
            GameRequests.Salvage = uid => Gear.Salvage(uid);
            GameRequests.Temper = uid => Gear.Temper(uid);
            GameRequests.ToStash = uid => Gear.ToStash(uid);
            Gear.SavePathOverride = tmp; Gear.ForcePersist = true; Gear.Unload(); Gear.EnsureLoaded(); Gear.Publish();
            List<GMGearItem> Stash() => GMGear.Stash();
            List<GMGearItem> Worn() => GMGear.Worn();
            try
            {
                // ---- the Soldier's Sword on a fresh save
                lines.Add("== A fresh save: the Soldier's Sword");
                Check(Gear.LedgerEmpty, "a fresh save counts as empty (the fixed first battle still triggers)");
                var w0 = Gear.Worn(GearSlot.Weapon);
                Check(w0 != null && w0.id == GearTable.StarterId, "the weapon slot holds the Soldier's Sword");
                Check(GameState.GearWorn[0].starter && GameState.GearWorn[0].name == "Soldier's Sword" && GameState.GearWorn[0].lines.Count == 0, "its view: starter, \"Soldier's Sword\", no stat lines");
                Check(GameState.Ledger.Count == 42 && GameState.Ledger.All(l => l.id != GearTable.StarterId), "the ledger still lists the 42 loot items, not the Soldier's Sword");
                Check(Gear.WornLine() == "none" && Mathf.Approximately(Gear.BudgetWorn(), 0f), "worn line 'none', budget 0 (autotest reports unchanged)");
                Check(!Gear.TakeOff(GearSlot.Weapon) && Gear.Worn(GearSlot.Weapon).id == GearTable.StarterId, "Take off on the Soldier's Sword is refused, it stays");
                Check(!Gear.Salvage(w0.uid) && Gear.Worn(GearSlot.Weapon) == w0, "salvaging the Soldier's Sword is refused");
                Check(!Gear.Temper(w0.uid), "tempering the Soldier's Sword is refused");
                Check(Weapons.Current == WeaponType.Sword, "the Soldier's Sword is a sword (the start moveset)");

                // ---- the bug as the owner met it: Gallowgate Maul found, then Equip from the Armoury
                lines.Add(""); lines.Add("== Gallowgate Maul through the Armoury's own path");
                var maul = Gear.NewPiece("gallowgate_maul", 0, "Vault, test");
                string where = Gear.Add(maul, true);
                Check(where == "worn", "a found weapon goes onto the hero over the Soldier's Sword (was: the empty slot rule)");
                Check(Stash().Count == 0, "the Soldier's Sword is put aside, not into the stash");
                // Take off through the UI path (TakeOff sends the socket index)
                GMGear.Request("TakeOff", 0);
                Check(Worn()[0] != null && Worn()[0].name == "Soldier's Sword" && Stash().Any(g => g.name == "Gallowgate Maul"), "Take off: the Maul to the stash, the Soldier's Sword back in the hand");
                var ui = Stash().First(g => g.name == "Gallowgate Maul");
                lines.Add($"  the round-20 UI sent Equip(\"{ui.itemId}\") (GearView.id, the item); Core looked it up as a uid: Gear.Find(\"{ui.itemId}\") = {(Gear.Find(ui.itemId) == null ? "null, so nothing happened (the owner's bug)" : "found")}");
                lines.Add($"  the round-21 UI sends Equip(\"{ui.id}\") (GearView.uid); Core also accepts the item id now (Gear.Resolve)");
                GameRequests.Equip(ui.itemId);
                Check(Gear.Worn(GearSlot.Weapon)?.uid == maul.uid && Weapons.Current == WeaponType.Mace, "Equip with the round-20 UI's item id: the Maul is worn, the type is Mace");
                GMGear.Request("TakeOff", 0);
                GMGear.Request("Equip", Stash().First(g => g.itemId == "gallowgate_maul").id);
                Check(Gear.Worn(GearSlot.Weapon)?.uid == maul.uid, "take it off and Equip again with the round-21 UI's uid: worn");

                // ---- every item, equip and take off twice, through the UI path
                lines.Add(""); lines.Add("== All 42 items: equip and take off, twice each, as the Armoury sends them");
                Gear.Salvage(maul.uid);
                int itemsOk = 0; var bad = new List<string>();
                foreach (var d in GearTable.Items)
                {
                    var p = Gear.NewPiece(d.id, 1, "check"); Gear.Add(p, false);
                    bool ok = true;
                    for (int round = 0; round < 2; round++)
                    {
                        var g = Stash().FirstOrDefault(x => x.itemId == d.id);
                        if (g == null) { ok = false; bad.Add($"{d.name}: not in the stash (round {round + 1})"); break; }
                        GMGear.Request("Equip", g.id);
                        if (Gear.Worn(d.slot)?.uid != p.uid) { ok = false; bad.Add($"{d.name}: Equip did not wear it (round {round + 1})"); break; }
                        if (Worn()[(int)d.slot]?.itemId != d.id) { ok = false; bad.Add($"{d.name}: the worn socket does not show it"); break; }
                        GMGear.Request("TakeOff", (int)d.slot);
                        if (Gear.Worn(d.slot)?.uid == p.uid || !Stash().Any(x => x.itemId == d.id)) { ok = false; bad.Add($"{d.name}: Take off did not return it to the stash (round {round + 1})"); break; }
                        if (d.slot == GearSlot.Weapon && Gear.Worn(GearSlot.Weapon)?.id != GearTable.StarterId) { ok = false; bad.Add($"{d.name}: no Soldier's Sword after taking it off"); break; }
                        if (d.slot != GearSlot.Weapon && Gear.Worn(d.slot) != null) { ok = false; bad.Add($"{d.name}: the slot is not empty after taking it off"); break; }
                    }
                    if (ok) itemsOk++;
                    Gear.Salvage(p.uid);   // keep the stash small
                }
                Check(itemsOk == GearTable.Items.Count && GearTable.Items.Count == 42, $"{itemsOk} of {GearTable.Items.Count} items equip and come off twice");
                foreach (var b in bad) lines.Add("  " + b);

                // ---- salvage: stash, worn, waiting; Grave-iron, save, the change event
                lines.Add(""); lines.Add("== Salvage through the Armoury's own path");
                var helm = Gear.NewPiece("rimewatch_helm", 1, "check"); Gear.Add(helm, true);
                var helm2 = Gear.NewPiece("ossuary_helm", 0, "check"); Gear.Add(helm2, true);
                int gi = Gear.GraveIron, ev = changed;
                var s2 = Stash().First(g => g.itemId == "ossuary_helm");
                GMGear.Request("Salvage", s2.id);
                string file = File.ReadAllText(tmp);
                Check(Gear.Find(helm2.uid) == null && !Stash().Any(g => g.itemId == "ossuary_helm") && Gear.GraveIron == gi + 1, "a stash piece: gone from the stash, +1 Grave-iron");
                Check(changed > ev, "GearChanged fired (the Armoury refreshes)");
                Check(!file.Contains("\"" + helm2.uid + "\"") && file.Contains("\"graveIron\": " + Gear.GraveIron), "saved: the piece is gone from the file, Grave-iron written");
                gi = Gear.GraveIron;
                GMGear.Request("Salvage", Worn()[(int)GearSlot.Helm].id);
                Check(Gear.Worn(GearSlot.Helm) == null && Gear.Find(helm.uid) == null && Gear.GraveIron == gi + 3, "a worn piece: off the hero and gone, +3 Grave-iron");
                var axe = Gear.NewPiece("headsmans_axe", 0, "check"); Gear.Add(axe, true);
                GMGear.Request("Salvage", Worn()[0].id);
                Check(Gear.Find(axe.uid) == null && Gear.Worn(GearSlot.Weapon)?.id == GearTable.StarterId, "a worn weapon: gone, the Soldier's Sword back in the hand");
                for (int i = 0; i < Gear.StashMax; i++) Gear.Add(Gear.NewPiece("fenwalker_boots", 0, "fill"), false);
                var late = Gear.NewPiece("hexwalkers", 0, "late"); Gear.Add(late, false);
                Check(GameState.GearWaiting.Any(v => v.uid == late.uid), "a full stash: the new piece waits");
                GMGear.Request("Salvage", GameState.GearWaiting.First(v => v.uid == late.uid).id);
                Check(Gear.Find(late.uid) == null && GameState.GearWaiting.All(v => v.uid != late.uid), "a waiting piece: gone from the waiting list");
                gi = Gear.GraveIron;
                GMGear.Request("Salvage", Stash()[0].id);
                Check(Gear.GraveIron == gi + 1 && Stash().Count == Gear.StashMax - 1, "salvage frees a stash space");
                // duplicates: the weakest spare goes first, never the worn one
                var bA = Gear.NewPiece("ironshod_sabatons", 1, "dup"); Gear.Add(bA, true);
                var bB = Gear.NewPiece("ironshod_sabatons", 0, "dup"); Gear.Add(bB, true);
                GMGear.Request("Salvage", "ironshod_sabatons");
                Check(Gear.Find(bB.uid) == null && Gear.Worn(GearSlot.Boots)?.uid == bA.uid, "two of one item, Salvage by item id: the spare goes, the worn one stays");

                // ---- temper and ToStash through the UI path
                lines.Add(""); lines.Add("== Temper and To the stash");
                Gear.AddGraveIron(50);
                var ring = Gear.NewPiece("iron_oath_ring", 0, "check"); Gear.Add(ring, true);
                GMGear.Request("Temper", Worn()[(int)GearSlot.Trinket].id);
                Check(Gear.Find(ring.uid).rarity == 1, "Temper with the UI's id: Worn -> Tempered");
                foreach (var v in Stash().Take(3).ToList()) Gear.Salvage(v.id);
                var gl = Gear.NewPiece("butchers_gloves", 0, "Spoils"); Gear.Add(gl, true);
                GMGear.Request("ToStash", gl.id);
                Check(Gear.Worn(GearSlot.Gloves) == null && Stash().Any(g => g.itemId == "butchers_gloves"), "Spoils \"To the stash\" with the UI's id: off the hero into the stash");

                // ---- save round trip and an old save without a weapon
                lines.Add(""); lines.Add("== Saves");
                string wl = Gear.WornLine(); int gNow = Gear.GraveIron; var sw = Gear.StarterPiece.uid;
                Gear.Unload(); Gear.EnsureLoaded();
                Check(Gear.WornLine() == wl && Gear.GraveIron == gNow && Gear.StarterPiece.uid == sw && Gear.Worn(GearSlot.Weapon)?.uid == sw, "round trip keeps the worn gear and the same Soldier's Sword");
                File.WriteAllText(tmp, "{\"version\":1,\"graveIron\":7,\"uidNext\":5,\"pieces\":[{\"uid\":\"g3\",\"id\":\"rimewatch_helm\",\"source\":\"old\",\"rarity\":0,\"isNew\":false}],\"worn\":[\"\",\"\",\"g3\",\"\",\"\",\"\"],\"stash\":[],\"waiting\":[],\"ledger\":[\"rimewatch_helm:0\"],\"relicsTaken\":[]}");
                Gear.Unload(); Gear.EnsureLoaded();
                Check(Gear.Worn(GearSlot.Weapon)?.id == GearTable.StarterId && Gear.Worn(GearSlot.Helm)?.uid == "g3" && Gear.GraveIron == 7, "a round-20 save with no weapon: the Soldier's Sword is added, the rest kept");
                File.Delete(tmp); Gear.Unload(); Gear.EnsureLoaded();
                Gear.Migrate(3);
                Check(Gear.WornPieces.Count(p => !Gear.IsStarter(p)) == 3 && Gear.Worn(GearSlot.Weapon)?.id != GearTable.StarterId, "the round-19 migration still runs on a save holding only the Soldier's Sword (3 old pieces -> 3 worn)");
            }
            catch (Exception e) { Check(false, "exception: " + e); }
            finally
            {
                GameEvents.GearChanged -= onChanged;
                (GameRequests.Equip, GameRequests.TakeOff, GameRequests.Salvage, GameRequests.Temper, GameRequests.ToStash) = keep;
                Gear.ForcePersist = false; Gear.SavePathOverride = null; Gear.Unload();
                if (File.Exists(tmp)) File.Delete(tmp);
            }
            lines.Insert(0, $"Round 21 gear check (Core B), {DateTime.Now:yyyy-MM-dd HH:mm}: {pass} passed, {fail} failed");
            Directory.CreateDirectory(Out);
            File.WriteAllLines(Out + "/gear_check_r21.txt", lines);
            Debug.Log($"[GMR21] gear check: {pass} passed, {fail} failed");
        }

        /// Cold Harrow's corners, third person (zoom 0), the hero's back to the corner: where the round-20 camera ends up
        /// (its sphere cast from the shoulder pivot, the scene's own colliders) and where the round-21 one does (camera boxes
        /// on the walls, the cast from the hero's centre, the 26-degree lift when walls press in). Renders both views.
        public static void CornerShots()
        {
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/Battle_ColdHarrow.unity", OpenSceneMode.Single);
            var m = UnityEngine.Object.FindAnyObjectByType<BattleMarkers>();
            Vector3 c = m ? m.centre : Vector3.zero; Vector2 he = m ? m.halfExtents : new Vector2(35, 35);
            var sb = new System.Text.StringBuilder();
            var camGo = new GameObject("ProbeCam"); var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600f;
            var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            var hero = GameObject.CreatePrimitive(PrimitiveType.Capsule); hero.layer = 8; UnityEngine.Object.DestroyImmediate(hero.GetComponent<Collider>());
            hero.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
            void Shot(string file, Vector3 pos, Quaternion rot)
            {
                cam.transform.SetPositionAndRotation(pos, rot); cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Out + "/" + file, tex.EncodeToPNG());
            }
            bool Inside(Vector3 p) => Physics.CheckSphere(p, 0.1f, CameraRig.CameraMask, QueryTriggerInteraction.Ignore);
            // the corners and the middle of each edge, 1.5 m in from the field's edge
            var spots = new List<(string name, Vector3 at)>();
            foreach (var (sx, sz) in new[] { (1, 1), (-1, 1), (1, -1), (-1, -1) }) spots.Add(($"corner_{(sz > 0 ? "N" : "S")}{(sx > 0 ? "E" : "W")}", c + new Vector3(sx * (he.x - 1.5f), 0, sz * (he.y - 1.5f))));
            spots.Add(("edge_N", c + new Vector3(0, 0, he.y - 1.5f)));
            Directory.CreateDirectory(Out);
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1) sb.AppendLine($"camera boxes added: {CameraOccluders.BuildCameraWalls(null)}");
                foreach (var (name, at0) in spots)
                {
                    Vector3 at = at0; if (Physics.Raycast(at + Vector3.up * 20f, Vector3.down, out var g, 40f, 1 << 0)) at = g.point;
                    hero.transform.position = at + Vector3.up * 0.9f;
                    Vector3 back = at - c; back.y = 0; back.Normalize();   // the camera behind the hero, toward the corner
                    float yaw = Mathf.Atan2(-back.x, -back.z) * Mathf.Rad2Deg;
                    var rot = Quaternion.Euler(14f, yaw, 0f);
                    Vector3 dir = rot * Vector3.back;
                    Vector3 pos; string how;
                    if (pass == 0)
                    {
                        Vector3 pivot = at + Vector3.up * 1.55f + Quaternion.Euler(0, yaw, 0) * Vector3.right * 0.35f;
                        float d = 5.2f;
                        if (Physics.SphereCast(pivot, 0.45f, dir, out var hit, 5.2f, CameraRig.CameraMask, QueryTriggerInteraction.Ignore)) d = Mathf.Max(1.2f, hit.distance - 0.3f);
                        pos = pivot + dir * d; how = $"round 20: {d:0.0} m from the pivot";
                    }
                    else
                    {
                        Vector3 pivot = at + Vector3.up * 1.55f + Quaternion.Euler(0, yaw, 0) * Vector3.right * 0.35f;
                        Vector3 safe = at + Vector3.up * 1.55f, want = pivot + dir * 5.2f, ray = want - safe; float full = ray.magnitude, frac = 1f;
                        if (CameraRig.CamCast(safe, ray / full, full, out var hd, out _)) frac = Mathf.Clamp01(Mathf.Max(1.2f, hd - 0.25f) / full);
                        if (full * frac < 3.2f) { rot = Quaternion.Euler(14f + 26f, yaw, 0f); dir = rot * Vector3.back; want = pivot + dir * 5.2f; ray = want - safe; full = ray.magnitude; frac = 1f; if (CameraRig.CamCast(safe, ray / full, full, out hd, out _)) frac = Mathf.Clamp01(Mathf.Max(1.2f, hd - 0.25f) / full); }
                        pos = safe + ray * frac; how = $"round 21: {full * frac:0.0} m from the hero, pitch {rot.eulerAngles.x:0}";
                    }
                    // behind a wall: a wall renderer's box between the hero and the camera
                    bool behind = false; string wall = "";
                    foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                    {
                        if (!r.name.Contains("Wall") && !r.name.Contains("Battlement")) continue;
                        var b = r.bounds; var ray2 = new Ray(at + Vector3.up * 1.55f, (pos - (at + Vector3.up * 1.55f)).normalized);
                        if (b.Contains(pos) || (b.IntersectRay(ray2, out var dd) && dd < (pos - ray2.origin).magnitude)) { behind = true; wall = r.name; break; }
                    }
                    string file = $"corner_{(pass == 0 ? "old" : "new")}_{name}.png";
                    Shot(file, pos, rot);
                    sb.AppendLine($"{(pass == 0 ? "OLD" : "NEW")} {name,-10} {how}; camera {(behind ? "INSIDE / BEHIND " + wall : "in the field")} -> {file}");
                }
            }
            UnityEngine.Object.DestroyImmediate(camGo); UnityEngine.Object.DestroyImmediate(hero);
            File.WriteAllText(Out + "/corner_check.txt", sb.ToString());
            Debug.Log("[GMR21] corners\n" + sb);
        }

        /// Cold Harrow's boundary: what the walls are made of, their layers, and which have colliders (camera collision).
        public static void WallProbe()
        {
            var sb = new System.Text.StringBuilder();
            var scene = EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/Battle_ColdHarrow.unity", OpenSceneMode.Single);
            var m = UnityEngine.Object.FindAnyObjectByType<BattleMarkers>();
            Vector3 c = m ? m.centre : Vector3.zero; Vector2 he = m ? m.halfExtents : new Vector2(35, 35);
            sb.AppendLine($"Battle_ColdHarrow: centre {c}, half extents {he}, radius {(m ? m.radius : 0)}");
            sb.AppendLine("Colliders by layer: " + string.Join(", ", UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).GroupBy(k => k.gameObject.layer).Select(g => $"{LayerMask.LayerToName(g.Key)}({g.Key}) {g.Count()}")));
            sb.AppendLine();
            sb.AppendLine("Renderers within 12 m of the field's edge, taller than 2 m (name, layer, size, collider):");
            int n = 0;
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).OrderBy(r => r.name))
            {
                var b = r.bounds; if (b.size.y < 2f) continue;
                Vector3 d = b.center - c;
                float edge = Mathf.Max(Mathf.Abs(d.x) - he.x, Mathf.Abs(d.z) - he.y);
                float corner = Mathf.Abs(d.x) + Mathf.Abs(d.z) - (he.x + he.y) * 0.8f;
                if (edge < -12f && corner < -8f) continue;
                var col = r.GetComponent<Collider>() ?? r.GetComponentInParent<Collider>() ?? r.GetComponentInChildren<Collider>();
                bool nearCorner = Mathf.Abs(d.x) > he.x - 14f && Mathf.Abs(d.z) > he.y - 14f;
                sb.AppendLine($"  {(nearCorner ? "CORNER " : "       ")}{r.name,-44} L{r.gameObject.layer} at ({b.center.x:0.0},{b.center.y:0.0},{b.center.z:0.0}) size ({b.size.x:0.0},{b.size.y:0.0},{b.size.z:0.0}) collider: {(col ? col.GetType().Name + (col.enabled ? "" : " (off)") + " on " + col.name + " L" + col.gameObject.layer + (col.isTrigger ? " trigger" : "") : "NONE")}");
                if (++n > 400) { sb.AppendLine("  ..."); break; }
            }
            sb.AppendLine();
            sb.AppendLine("Every collider (name, type, centre, size):");
            foreach (var col in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).OrderBy(k => k.name))
            {
                var b = col.bounds;
                sb.AppendLine($"  {col.name,-44} {col.GetType().Name,-16} L{col.gameObject.layer} ({b.center.x:0.0},{b.center.y:0.0},{b.center.z:0.0}) size ({b.size.x:0.0},{b.size.y:0.0},{b.size.z:0.0}){(col.isTrigger ? " trigger" : "")}");
            }
            Directory.CreateDirectory(Out);
            File.WriteAllText(Out + "/coldharrow_walls.txt", sb.ToString());
            Debug.Log("[GMR21] wall probe written");
        }
    }
}
