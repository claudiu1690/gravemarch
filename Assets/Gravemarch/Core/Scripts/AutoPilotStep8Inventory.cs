#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gravemarch.Core
{
    // The baseline's published boot list already calls this seam proof entry.
#if STEP8_INVENTORY_BEFORE
    public sealed class GMStep8SeamShots : MonoBehaviour
#else
    public sealed class AutoPilotStep8Inventory : MonoBehaviour
#endif
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
#if STEP8_INVENTORY_BEFORE
            string path = GMMapUi.Argument("-seamshots");
#else
            string path = GMMapUi.Argument("-inventoryshots");
#endif
            if (path == null) return;
            if (!AutoPilot.Requested() || !GMMapShots.Isolated(path) || !GMMapShots.Isolated(GMMapUi.Argument("-autotest")) ||
                !GMMapShots.Isolated(GMMapUi.Argument("-savedir")))
            {
                Debug.LogError("[InventoryProof] Expected isolated player output, bot and save folders.");
                Application.Quit(2); return;
            }
            var go = new GameObject("Inventory player proof"); DontDestroyOnLoad(go);
#if STEP8_INVENTORY_BEFORE
            var driver = go.AddComponent<GMStep8SeamShots>();
#else
            var driver = go.AddComponent<AutoPilotStep8Inventory>();
#endif
            driver.folder = Directory.CreateDirectory(path).FullName;
        }

        string folder;
        GMUIRoot root;
        GMArmoury arm;
        Mouse mouse;
        Keyboard keyboard;
        Gamepad pad;
        RectTransform cursor;
        Vector2 point;
        bool lockedFixture;
        int pictures;
        readonly float timeout = 600;
        float started;
        readonly WaitForEndOfFrame end = new();
        string Mode => GMMapUi.Argument("-inventorymode") ?? "full";

        void Awake() { Application.runInBackground = true; started = Time.realtimeSinceStartup; Application.logMessageReceived += OnLog; }
        void OnDestroy() => Application.logMessageReceived -= OnLog;
        void OnLog(string line, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Assert) Application.Quit(2);
        }
        void Update()
        {
            if (Time.realtimeSinceStartup - started > timeout)
            {
                enabled = false;
                Debug.LogError("[InventoryProof] Timeout " + GameState.Flow);
                Application.Quit(2);
            }
        }
        void LateUpdate()
        {
            // Play the real locked view in the same paused scene in both versions.
            // A normal pause deliberately unlocks gear. This fixture lasts only for its capture.
            if (lockedFixture) { GameState.GearLocked = true; arm.Refresh(); }
        }
        static void Check(bool ok, string what)
        {
            if (!ok) throw new InvalidOperationException("Inventory proof failed: " + what);
        }
        void Log(string line) => Debug.Log("[InventoryProof] " + line);
        void Finish() { Log($"PASS mode={Mode} size={Screen.width}x{Screen.height} shots={pictures}"); Application.Quit(0); }

        IEnumerator Start()
        {
            if (Mode == "gearswap")
            {
                string outDir = GMMapUi.Argument("-gearswap");
                Check(GMMapShots.Isolated(outDir), "isolated GearSwapTest output");
                string file = Path.Combine(outDir, "gearswap_report.txt");
                while (!File.Exists(file)) yield return null;
                string report = File.ReadAllText(file);
                var rows = report.Split('\n');
                bool WearsBoth(string prefix) => rows.Any(l => l.StartsWith(prefix, StringComparison.Ordinal) &&
                    l.Contains("executioners_greatsword") && l.Contains("gallowgate_greathelm"));
                Check(report.Contains("paused: flow Paused, GearLocked False") && report.Contains("resumed: flow Battle") &&
                    WearsBoth("PAUSED, AFTER EQUIP") && WearsBoth("AFTER"), "stock GearSwapTest");
                Check(System.Text.RegularExpressions.Regex.IsMatch(report, @"typed swings in those 6 s [1-9]\d*"), "resumed weapon moveset");
                Log("stock GearSwapTest passed"); Finish(); yield break;
            }
            while (!GM.I) yield return null;
            if (Mode == "night") GM.I.mapScene = "Conquest_Harrowmark_C";
            while (GameState.Flow != FlowState.ConquestMap || GM.I.LoadingScene || !GMUIRoot.Instance?.map?.conquest)
                yield return null;
            AutoPilot.I.StopAllCoroutines();
            root = GMUIRoot.Instance; arm = root.armoury;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            mouse = InputSystem.AddDevice<Mouse>(); keyboard = InputSystem.AddDevice<Keyboard>();
            pad = InputSystem.AddDevice<Gamepad>();
            var image = new GameObject("Proof pointer", typeof(RectTransform)).AddComponent<Image>();
            cursor = image.rectTransform; cursor.SetParent(root.canvas.transform, false);
            cursor.pivot = Vector2.up; cursor.sizeDelta = new Vector2(48, 54);
            image.sprite = GMMapArt.Current.Sprite(GMMapArt.Men + "Cursor_Pointer_01"); image.raycastTarget = false;
            yield return Move(new Vector2(Screen.width * .96f, Screen.height * .48f));
            while (!root.map.conquest.hits.ContainsKey("armoury")) yield return null;
#if !STEP8_INVENTORY_BEFORE
            if (Mode == "hero")
            {
                yield return OpenMap();
                Log("hero=" + GameState.HeroId + " worn=" + string.Join(", ", GameState.GearWorn.Select(v => v.name)));
                Check(HeroKit.Current.id == GMMapUi.Argument("-hero") && arm.preview.texture && arm.sockets.Count(s => s.Item != null) == GameState.GearWorn.Count(v => !string.IsNullOrEmpty(v.uid)), "current hero equipment");
                yield return Photo("hero"); Finish(); yield break;
            }
#endif
            Seed();
            // Gear changes can rebuild the map buttons after the next map update.
            yield return null;
            yield return null;
            if (Mode == "video")
            {
#if !STEP8_INVENTORY_BEFORE
                yield return Film();
#endif
                Finish(); yield break;
            }
            yield return OpenMap();
#if !STEP8_INVENTORY_BEFORE
            if (Mode == "night")
            {
                Check(SceneManager.GetActiveScene().name == "Conquest_Harrowmark_C", "authored night map loaded");
                yield return MapLight(false); Finish(); yield break;
            }
#endif
#if STEP8_INVENTORY_BEFORE
            Check(arm.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "The Armoury") && arm.selectedCard.view, "round 40 screen");
#else
            Check(arm.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "Inventory") && !root.dim.activeSelf &&
                !arm.GetComponentsInChildren<Transform>().Any(t => t.name == "Panel_Armoury"), "transparent Inventory");
#endif
            yield return Photo("map_full");
            yield return Move(Tile("rimecleaver")); yield return Photo("stash_hover");
            yield return Move(arm.sockets[(int)GearSlot.Boots]); yield return Photo("worn_hover");
            yield return Move(Tile("marrow_reliquary")); yield return Photo("relic");
            var chosen = Tile("rimecleaver");
            yield return Click(chosen);
#if !STEP8_INVENTORY_BEFORE
            Check(arm.temperLabel.text == "Temper: needs 45 Grave-iron", "unaffordable cost wording");
            arm.temperLabel.ForceMeshUpdate();
            Check(!arm.temperLabel.isTextOverflowing && !arm.temperLabel.isTextTruncated, "45 Grave-iron label fits");
            yield return Photo("needs_45");
#endif
            Gear.AddGraveIron(60);
            yield return Click(arm.temper);
            yield return Photo("temper");
#if !STEP8_INVENTORY_BEFORE
            Check(arm.itemTip.heading.text == "AFTER TEMPERING" && arm.compareTip.heading.text == "NOW", "temper pair");
            yield return Move(Tile("gravediggers_gauntlets"));
            Check(arm.itemTip.Item.id == chosen.Item.id && arm.itemTip.heading.text == "AFTER TEMPERING", "temper pin");
            yield return Click(chosen);
            yield return Inspect();
            yield return Inputs();
            yield return MapLight(true);
            var originalGear = Gear.Snapshot();
            yield return Actions();
            Gear.RestoreSnapshot(originalGear);
#endif
            yield return Click(arm.closeButton);
            Check(!GameState.ArmouryOpen, "Back closed inventory");
            GameRequests.SelectProvince("cold_harrow"); GameRequests.AttackProvince("cold_harrow");
            while (GameState.Flow != FlowState.Battle || GM.I.LoadingScene || !Battle.I) yield return null;
            GameRequests.Pause(); yield return null;
            yield return Click(root.pause.armoury); yield return Photo("pause");
            lockedFixture = true; yield return Click(Tile("rimecleaver"));
            yield return Photo("readonly");
#if !STEP8_INVENTORY_BEFORE
            arm.readOnlyLine.ForceMeshUpdate();
            Check(!arm.readOnlyLine.isTextOverflowing && !arm.readOnlyLine.isTextTruncated, "read-only line fits");
#endif
            Check(arm.readOnly && !arm.equip.interactable && !arm.salvage.interactable && !arm.temper.interactable, "read-only controls");
            lockedFixture = false;
            yield return Click(arm.closeButton); GameRequests.Resume();
            yield return RewardShots();
#if !STEP8_INVENTORY_BEFORE
            yield return BattleShots();
#endif
            Finish();
        }

        void Seed()
        {
            var ids = new[] { "rimewatch_helm", "rimecleaver", "headsmans_axe", "gallowgate_plate",
                "marrow_reliquary", "hexed_brigandine", "gravediggers_gauntlets", "iron_oath_ring",
                "tithe_circlet", "ossuary_mace", "witch_hunters_hood", "ironshod_sabatons" };
            int[] rarities = { 1, 2, 2, 0, 3, 2, 0, 1, 2, 3, 1, 0 };
            foreach (var v in ids.Select((id, i) => Gear.NewPiece(id, rarities[i], "Inventory proof")))
                Check(Gear.Add(v, false) == "stash", "seed " + v.id);
            Check(GameState.GearStash.Count == 12 && Gear.GraveIron < 45, "fresh mixed stash");
        }
        GMItemTile Tile(string id) => arm.tiles.Single(t => t.Item?.itemId == id);
        IEnumerator OpenMap()
        {
            yield return Click(root.map.conquest.hits["armoury"]);
            Check(GameState.ArmouryOpen && arm.gameObject.activeInHierarchy, "map entry");
            yield return Move(new Vector2(Screen.width * .96f, Screen.height * .48f));
            yield return new WaitForSecondsRealtime(.45f);
        }

        static Vector2 Centre(Component c)
        {
            var r = (RectTransform)c.transform;
            return RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(r.rect.center));
        }
        GameObject Hit(Vector2 pos)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = pos }, hits);
            return hits.FirstOrDefault().gameObject;
        }
        void MouseStateAt(Vector2 pos, bool down)
        {
            var state = new MouseState { position = pos, delta = pos - point };
            InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left, down));
            point = pos; cursor.position = pos; cursor.SetAsLastSibling();
        }
        IEnumerator Move(Vector2 pos)
        {
            MouseStateAt(pos, false); yield return null; yield return null;
        }
        IEnumerator Move(Component c) => Move(Centre(c));
        IEnumerator Click(Component c)
        {
            yield return Move(c);
            var hit = Hit(point);
            Check(hit && (hit.transform == c.transform || hit.transform.IsChildOf(c.transform)), "click target " + c.name);
            MouseStateAt(point, true); yield return null; yield return null;
            MouseStateAt(point, false); yield return null; yield return null;
        }

        IEnumerator Photo(string name)
        {
            yield return end;
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
                pictures++;
                if (GameState.ArmouryOpen && (name.StartsWith("rarity_") || name == "stash_hover"))
                {
                    var tile = arm.tiles.FirstOrDefault(t => RectTransformUtility.RectangleContainsScreenPoint((RectTransform)t.transform, point));
                    if (tile) Crop(image, tile, name + "_box");
                    if (arm.selectedCard.gameObject.activeInHierarchy) Crop(image, arm.selectedCard, name + "_tip");
                    if (name == "stash_hover") Crop(image, arm.equip, "equip_button");
                }
            }
            finally { Destroy(image); }
        }
        void Crop(Texture2D src, Component c, string name)
        {
            var corners = new Vector3[4]; ((RectTransform)c.transform).GetWorldCorners(corners);
            int x = Mathf.Max(0, Mathf.FloorToInt(corners[0].x)), y = Mathf.Max(0, Mathf.FloorToInt(corners[0].y));
            int w = Mathf.Min(src.width - x, Mathf.CeilToInt(corners[2].x) - x);
            int h = Mathf.Min(src.height - y, Mathf.CeilToInt(corners[2].y) - y);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            try { tex.SetPixels(src.GetPixels(x, y, w, h)); tex.Apply(); File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG()); }
            finally { Destroy(tex); }
        }
        IEnumerator RewardShots()
        {
            var found = Gear.View(Gear.Find(Tile("rimecleaver").Item.id));
            GameEvents.GearFound?.Invoke(found, true);
            yield return new WaitForSecondsRealtime(.5f);
#if !STEP8_INVENTORY_BEFORE
            Check(root.pickupNotice.nameLabel.color == GMGear.RarityColor((int)found.rarity), "pickup name");
#endif
            yield return Photo("pickup");
            var spoils = new[] { "gallowgate_plate", "rimewatch_helm", "rimecleaver" }.Select(id => GameState.GearStash.Single(v => v.id == id)).ToList();
            GameEvents.SpoilsOffered?.Invoke(spoils, false);
            yield return new WaitForSecondsRealtime(2);
#if !STEP8_INVENTORY_BEFORE
            Check(root.spoils.cards.Take(3).Select((c,i) => c.nameLabel.color == GMGear.RarityColor((int)spoils[i].rarity)).All(v => v), "Spoils names");
#endif
            yield return Photo("spoils"); root.spoils.gameObject.SetActive(false);
        }
#if !STEP8_INVENTORY_BEFORE
        void CheckTip(GMItemTile tile, bool pointer)
        {
            Check(arm.itemTip.gameObject.activeInHierarchy && arm.itemTip.Item?.id == tile.Item?.id, "focus tip " + tile.name);
            Check(arm.compareTip.gameObject.activeInHierarchy == (!tile.round && tile.Item != null), "comparison " + tile.name);
            foreach (var tip in new[] { arm.itemTip, arm.compareTip }.Where(t => t.gameObject.activeInHierarchy))
            {
                var cs = new Vector3[4]; tip.Rect.GetWorldCorners(cs);
                Check(cs[0].x >= 0 && cs[0].y >= 0 && cs[2].x <= Screen.width && cs[2].y <= Screen.height, "tip bounds " + tile.name);
                if (pointer) Check(!RectTransformUtility.RectangleContainsScreenPoint(tip.Rect, point), "pointer clear " + tile.name);
                foreach (var label in tip.GetComponentsInChildren<TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    Check(!label.isTextTruncated && !label.isTextOverflowing && label.fontSize >= 32, "text fit " + label.text);
                }
            }
        }

        IEnumerator Inspect()
        {
            for (int i = 1; i < arm.filters.Length; i++)
            {
                yield return Click(arm.filters[i]);
                var actual = arm.tiles.Where(t => t.Item != null).Select(t => t.Item).ToList();
                Check(actual.All(g => g.slot == i - 1) && actual.Count == GameState.GearStash.Count(v => (int)v.slot == i - 1),
                    "slot filter " + i);
            }
            yield return Click(arm.filters[0]);
            Log("Show filters 7/7");
            // Change only the published view of one real piece. Gear's roll tables and stat arrays end at Ancient.
            var sample = GameState.GearStash.Single(v => v.id == "iron_oath_ring");
            sample.rarity = (Rarity)4;
            arm.Refresh();
            var shown = arm.tiles.Select(t => t.Item).ToArray();
            var sorted = shown.OrderByDescending(v => v.rarity).ThenBy(v => v.slot)
                .ThenBy(v => v.name, StringComparer.OrdinalIgnoreCase).Select(v => v.id);
            Check(shown.Select(v => v.id).SequenceEqual(sorted) && shown[0].rarity == 4, "12 sorted");
            Check(arm.stashTitle.text == "STASH, 12 OF 12, BEST FIRST   (full: salvage one to take new pieces)", "full heading");
            Check(arm.tiles.All(t => t.newDot.gameObject.activeSelf == t.Item.isNew) && shown.Any(g => g.isNew), "sorted New stamps");
            Log("sorted 12: " + string.Join(" | ", shown.Select(v => $"{GMGear.RarityName(v.rarity)} / {GMGear.SlotName(v.slot)} / {v.name}")));
            foreach (var label in new[] { arm.stashTitle, arm.temperLabel, arm.readOnlyLine })
            {
                if (!label.gameObject.activeInHierarchy) continue;
                label.ForceMeshUpdate(); Check(!label.isTextOverflowing && !label.isTextTruncated, "plate fit " + label.text);
            }
            foreach (var tile in arm.tiles.Concat(arm.sockets))
            {
                yield return Move(tile); CheckTip(tile, true);
            }
            yield return Move(Tile("marrow_reliquary"));
            Check(arm.compareTip.heading.text == "NOTHING WORN AS TRINKET" && arm.itemTip.relicText.text.Length > 75, "long relic and empty slot");
            var longest = GearTable.Items.OrderByDescending(d => d.name.Length).First();
            yield return Move(Tile(longest.id)); yield return Photo("longest_name");
            Log("longest name=" + longest.name);
            string[] examples = { "gallowgate_plate", "rimewatch_helm", "headsmans_axe", "marrow_reliquary", "iron_oath_ring" };
            for (int i = 0; i < examples.Length; i++)
            {
                var tile = Tile(examples[i]); yield return Move(tile); CheckTip(tile, true);
                Check(tile.Item.rarity == i && tile.frame.color == GMGear.RarityColor(i) &&
                    arm.itemTip.nameLabel.color == GMGear.RarityColor(i) && tile.glow.enabled == (i >= 2) &&
                    tile.crown.enabled == (i == 3), "rarity " + i);
                if (i == 2)
                {
                    var tip = arm.itemTip;
                    int row = Array.FindIndex(tip.labels, t => t.gameObject.activeSelf && t.text == "Damage");
                    Check(row >= 0 && tip.arrows[row].gameObject.activeSelf, "Damage comparison arrow");
                    var value = tip.values[row];
                    value.ForceMeshUpdate();
                    var corners = new Vector3[4];
                    tip.arrows[row].rectTransform.GetWorldCorners(corners);
                    float gap = corners.Min(p => p.x) - value.transform.TransformPoint(value.textBounds.max).x;
                    Check(value.GetParsedText().Contains("+6%") && gap >= 2f, "Damage value clears arrow");
                    Log($"rarity_2 Damage gap={gap:F1}px value={value.GetParsedText()}");
                }
                yield return Photo("rarity_" + i);
            }
            yield return Move(Tile("rimecleaver"));
            Check(arm.itemTip.domainLabel.text.Contains("Frost") && arm.itemTip.betterMark.gameObject.activeSelf, "Frost and Better");
            yield return Photo("frost_better");
            yield return Move(Tile("headsmans_axe")); yield return Photo("hex");
            yield return Move(new Vector2(10, 10)); yield return Photo("sorted");
            // Both frames at 176, same item, same rarity, no rescaling of the capture.
            var first = arm.tiles[6]; var second = arm.tiles[7]; var comparison = Tile("rimewatch_helm").Item;
            first.Set(comparison, false); second.Set(comparison, false);
            second.frame.sprite = second.mediumFrame; second.frame.pixelsPerUnitMultiplier = 4.5f; second.smallBack.enabled = false;
            var glyph = Instantiate(arm.itemTip.frame, arm.tipLayer);
            glyph.sprite = arm.itemTip.hudCandidate; glyph.type = Image.Type.Simple; glyph.preserveAspect = true;
            glyph.color = GMUIStyle.Parchment;
            GMBuildSheet.TL(glyph.rectTransform, 2700, 500, 240, 240);
            arm.itemTip.Show("WORN NOW", comparison);
            arm.itemTip.Rect.anchoredPosition = new Vector2(2940, -470);
            yield return Photo("component_candidates");
            arm.itemTip.gameObject.SetActive(false);
            Destroy(glyph.gameObject); sample.rarity = Rarity.Tempered;
            arm.Refresh();
        }

        IEnumerator KeyPress(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return null;
        }
        IEnumerator Direction(int direction, bool controller)
        {
            if (!controller) { yield return KeyPress(new[] { Key.LeftArrow, Key.RightArrow, Key.UpArrow, Key.DownArrow }[direction]); yield break; }
            var key = new[] { GamepadButton.DpadLeft, GamepadButton.DpadRight, GamepadButton.DpadUp, GamepadButton.DpadDown }[direction];
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(key)); yield return null; yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState()); yield return null; yield return null;
        }
        IEnumerator Inputs()
        {
            string province = GameState.SelectedProvinceId;
            var tag = root.map.conquest.hits.Values.Where(h => h.province != null && h.province != province)
                .FirstOrDefault(h => {
                    Vector2 pos = Centre(h);
                    return pos.x > 0 && pos.x < Screen.width && pos.y > 0 && pos.y < Screen.height &&
                        Hit(pos)?.name == "Inventory_Pointer";
                });
            Check(tag, "find a covered province tag"); yield return Move(Centre(tag));
            var bg = Hit(point);
            Check(bg && bg.name == "Inventory_Pointer", "full-screen pointer shield");
            MouseStateAt(point, true); yield return null; MouseStateAt(point, false); yield return null;
            Check(GameState.SelectedProvinceId == province && (!root.map.conquest.TipPanel || !root.map.conquest.TipPanel.gameObject.activeInHierarchy), "map held selection and hid tooltip");
            yield return KeyPress(Key.G); Check(!GameState.ArmouryOpen, "G closed");
            yield return KeyPress(Key.G); Check(GameState.ArmouryOpen, "G reopened");
            foreach (bool controller in new[] { false, true })
            {
                arm.filters[0].Select();
                var reached = new HashSet<GMItemTile>();
                // Walk both stash rows, then both socket columns, through actual UI-module input.
                int[] route = { 3, 1,1,1,1,1, 3, 0,0,0,0,0, 0, 2, 0, 3,3, 1 };
                foreach (int step in route)
                {
                    yield return Direction(step, controller);
                    var go = EventSystem.current.currentSelectedGameObject;
                    var tile = go ? go.GetComponent<GMItemTile>() : null;
                    Check(tile, "direction reached a tile"); CheckTip(tile, false); reached.Add(tile);
                }
                Check(reached.Count == 18, "navigation reached " + reached.Count);
                Log((controller ? "pad" : "keyboard") + " 18/18; bounds and focus passed");
            }
            yield return Move(Tile("rimecleaver"));
            yield return null;
            Check(GameState.GearHover == Tile("rimecleaver").Item.id && GameState.HeroStatsIf.Any(r => r.changed) &&
                arm.statValues.Any(v => v.text.Contains("→")), "live hover stats");
            Log("pointer 18/18; G and map shield passed");
        }

        IEnumerator MapLight(bool brightest)
        {
            var positions = GameState.Provinces.ToArray();
            var best = positions[0]; float extreme = brightest ? -1 : 2;
            arm.gearRoot.transform.parent.gameObject.SetActive(false); arm.tipLayer.gameObject.SetActive(false);
            cursor.gameObject.SetActive(false);
            foreach (var province in positions)
            {
                MapPan.I.FrameProvinceForProof(province.mapPosition); yield return null; yield return end;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                float luma = 0;
                for (int y = 1; y <= 8; y++) for (int x = 1; x <= 12; x++)
                    luma += tex.GetPixel(tex.width * x / 13, tex.height * y / 9).grayscale / 96;
                Destroy(tex);
                if (brightest ? luma > extreme : luma < extreme) { best = province; extreme = luma; }
            }
            MapPan.I.FrameProvinceForProof(best.mapPosition);
            arm.gearRoot.transform.parent.gameObject.SetActive(true); arm.tipLayer.gameObject.SetActive(true);
            cursor.gameObject.SetActive(true);
            yield return Move(Tile("rimecleaver"));
            Log($"lighting scene={SceneManager.GetActiveScene().name} province={best.id} mean={extreme:F3} views={positions.Length}");
            yield return Photo(brightest ? "map_bright" : "map_night");
        }

        IEnumerator Actions()
        {
            var tile = Tile("rimecleaver"); string uid = tile.Item.id;
            yield return Click(tile); yield return Click(arm.equip);
            Check(Gear.Worn(GearSlot.Weapon)?.uid == uid, "Equip");
            // Free a space before taking off. The stash was full after swapping the two weapons.
            var scrap = Tile("ironshod_sabatons"); string scrapId = scrap.Item.id;
            int iron = Gear.GraveIron, value = scrap.Item.salvage;
            yield return Click(scrap); yield return Move(arm.salvage);
            MouseStateAt(point, true); yield return null;
            Check(Gear.Find(scrapId) != null, "short press retained piece");
            yield return new WaitForSecondsRealtime(arm.salvage.seconds + .15f);
            MouseStateAt(point, false); yield return null;
            Check(Gear.Find(scrapId) == null && Gear.GraveIron == iron + value, "hold salvage");
            yield return Click(arm.sockets[0]); yield return Click(arm.takeOff);
            Check(Gear.Worn(GearSlot.Weapon)?.uid != uid && GameState.GearStash.Exists(v => v.uid == uid), "Take off");
            yield return Click(Tile("rimecleaver")); iron = Gear.GraveIron;
            yield return Click(arm.temper); Check(Gear.GraveIron == iron, "preview free");
            yield return Click(arm.temper);
            Check(Gear.Find(uid).rarity == 3 && Gear.GraveIron == iron - 45, "confirm temper once");
            Log("gear requests 4/4; equip, take off, hold salvage, confirm temper");
        }

        IEnumerator BattleShots()
        {
            var fx = FxPool.Play("bone_burst", Hero.I.transform.position + Hero.I.transform.forward * 2, 1.4f, 2);
            Check(fx, "owned Bone effect"); yield return new WaitForSecondsRealtime(.2f); yield return Photo("bone_effect");
            // Accelerate the existing Purge roll. The battle raises its own captain, enters act III and fades its sky.
            while (GameState.ActIndex != 3 || !GameState.CaptainCame)
            {
                if (GameState.Flow == FlowState.LevelUp) GameRequests.ChooseCard(0);
                if (GameState.Flow == FlowState.Battle)
                {
                    AutoPilot.I.DrivePurge(Hero.I, Battle.I);
                    var enemy = Enemy.All.FirstOrDefault(e => e && e.Alive && !e.inTell && e.pack != null && !e.pack.captain);
                    if (enemy && Battle.I.shareAge < 0) { Battle.I.OpeningHit(enemy); enemy.Die(Hero.I.transform.position); }
                }
                yield return null;
            }
            float until = Battle.I.time + 6.5f;
            while (Battle.I.time < until) { if (GameState.Flow == FlowState.LevelUp) GameRequests.ChooseCard(0); yield return null; }
            GameRequests.Pause(); yield return null; yield return Click(root.pause.armoury);
            Check(GameState.Flow == FlowState.Paused && GameState.ActIndex == 3, "paused act III");
            yield return Move(Tile("rimecleaver")); yield return Photo("pause_act3");
        }

        IEnumerator Film()
        {
            string frames = Directory.CreateDirectory(Path.Combine(folder, "frames")).FullName;
            Gear.AddGraveIron(60);
            var record = StartCoroutine(Frames(frames));
            yield return OpenMap();
            foreach (var t in arm.tiles) { yield return Move(t); yield return new WaitForSecondsRealtime(.12f); }
            yield return Click(Tile("rimecleaver")); yield return Click(arm.equip);
            yield return Click(arm.sockets[0]); yield return Click(arm.temper);
            yield return new WaitForSecondsRealtime(1); yield return Click(arm.temper);
            Check(Gear.Worn(GearSlot.Weapon)?.rarity == 3, "video equip and temper");
            yield return Click(arm.closeButton); yield return new WaitForSecondsRealtime(.4f);
            StopCoroutine(record);
            Log("clip frames=" + Directory.GetFiles(frames, "*.jpg").Length);
        }
        IEnumerator Frames(string dir)
        {
            int i = 0;
            while (true)
            {
                yield return end;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                try { File.WriteAllBytes(Path.Combine(dir, $"f{i++:00000}.jpg"), tex.EncodeToJPG(88)); }
                finally { Destroy(tex); }
                yield return new WaitForSecondsRealtime(.05f);
            }
        }
#endif
    }
}
#endif
