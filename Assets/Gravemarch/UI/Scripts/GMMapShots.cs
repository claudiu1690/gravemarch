using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Player-only render driver. It delivers uGUI events directly and never creates an OS input event.
public sealed partial class GMMapShots : MonoBehaviour
{
    static readonly string[] args = Environment.GetCommandLineArgs();
    static bool Has(string flag) => Array.Exists(args, s => string.Equals(s, flag, StringComparison.OrdinalIgnoreCase));
    internal static bool Driving { get; private set; }
    static bool CaptureRequested => Has("-mapuistage") || Has("-mapuishots") || Has("-mapuisheets") || Has("-mapr39shots") || Has("-mapr40shots");
    internal static bool Requested => CaptureRequested || GMMapFake.Requested;
    // All destinations are supplied by the dispatcher. Locate the lane from argv[0] only to validate those paths.
    static bool InPlayerProject(string path)
    {
        var player = new FileInfo(Path.GetFullPath(args[0]));
        var project = player.Directory;
        while (project != null && !File.Exists(Path.Combine(project.FullName, "ProjectSettings", "ProjectVersion.txt")))
            project = project.Parent;
        if (project == null) return false;
        string dest = Path.GetFullPath(path);
        if (!dest.StartsWith(project.FullName + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return false;
        for (var folder = new DirectoryInfo(dest); folder != null; folder = folder.Parent)
        {
            if (folder.Exists && (folder.Attributes & FileAttributes.ReparsePoint) != 0) return false;
            if (string.Equals(folder.FullName, project.FullName, StringComparison.OrdinalIgnoreCase)) break;
        }
        return true;
    }
    internal static bool Isolated(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder) || !InPlayerProject(folder)) return false;
        string Full(string s) => Path.GetFullPath(s).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string playerData = Application.persistentDataPath;
        return string.IsNullOrEmpty(playerData) || !Full(folder).StartsWith(Full(playerData), StringComparison.OrdinalIgnoreCase);
    }
    internal static void Ensure(GMUIRoot root)
    {
        if (GMMapFake.Requested && !root.GetComponent<GMMapFake>()) root.gameObject.AddComponent<GMMapFake>();
        if (CaptureRequested && !root.GetComponent<GMMapShots>()) root.gameObject.AddComponent<GMMapShots>();
    }
    GMConquestUI ui;
    RectTransform cursor;
    GMMapHit pointer;
    string dir, shots, sheets;
    void Log(string message)
    {
        Debug.Log("[Map UI] " + message);
        if (dir != null) File.AppendAllText(Path.Combine(dir, "mapui_log.txt"), message + Environment.NewLine);
    }
    IEnumerator Start()
    {
        // Propagate nested coroutine failures to the dispatcher with a non-zero player exit.
        var stack = new Stack<IEnumerator>(); stack.Push(Run());
        while (stack.Count > 0)
        {
            object instruction = null;
            try
            {
                var task = stack.Peek();
                if (!task.MoveNext()) { stack.Pop(); continue; }
                instruction = task.Current;
                if (instruction is IEnumerator nested) { stack.Push(nested); continue; }
            }
            catch (Exception e) { Log("FAILED: " + e); Application.Quit(2); yield break; }
            yield return instruction;
        }
    }
    IEnumerator Run()
    {
        string Folder(string flag)
        {
            if (!Has(flag)) return null;
            string value = GMMapUi.Argument(flag);
            if (value == null || !InPlayerProject(value)) throw new ArgumentException(flag + " needs an output directory inside the lane.");
            return Directory.CreateDirectory(Path.GetFullPath(value)).FullName;
        }
        bool round39 = Has("-mapr39shots");
        bool round40 = Has("-mapr40shots");
        shots = Folder(round40 ? "-mapr40shots" : round39 ? "-mapr39shots" : "-mapuishots"); sheets = Folder("-mapuisheets"); dir = sheets ?? shots;
        string save = GMMapUi.Argument("-savedir");
        if (!Isolated(save)) throw new ArgumentException("Map review needs an isolated -savedir in the lane.");
        yield return null;
        yield return Until(() => GM.I && !GM.I.LoadingScene && GameState.Flow == FlowState.Title, "title");
        if (!string.Equals(Path.GetFullPath(Campaign.SavePath), Path.Combine(Path.GetFullPath(save), "gravemarch_save.json"), StringComparison.OrdinalIgnoreCase)
            || !string.Equals(Path.GetFullPath(Gear.SavePath), Path.Combine(Path.GetFullPath(save), "gravemarch_gear.json"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Campaign or gear save override differs from -savedir.");
        bool capturing = shots != null || sheets != null;
        int Width(string flag, int fallback) => int.TryParse(GMMapUi.Argument(flag), out int v) ? v : fallback;
        int width = Width("-screen-width", 1920), height = Width("-screen-height", 1080);
        if (capturing && (Screen.width != width || Screen.height != height))
        {
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            yield return Until(() => Screen.width == width && Screen.height == height, "capture resolution");
        }
        if (Has("-mapuistage"))
        {
            GameRequests.StartNewGame();
            GameRequests.ConfirmHero(new HeroLook { name = "Marshal" });
            GM.I.campaign.mapSeed = 10; // LoadConquestMap yields on scene load before rolling the anchors.
        }
        else if (Campaign.HasSave) GameRequests.ContinueGame();
        else if (round39 || round40) throw new InvalidOperationException("The map proof requires its staged Continue save.");
        else { GameRequests.StartNewGame(); GameRequests.ConfirmHero(new HeroLook { name = "Marshal" }); }
        yield return Until(() => GameState.Flow == FlowState.ConquestMap && !GM.I.LoadingScene, "conquest map");
        if (Has("-mapuistage")) { Stage(); yield return null; }
        var screen = GetComponent<GMUIRoot>().map;
        screen.Refresh(); ui = screen.conquest;
        // r38 Core A: the staged conquest includes a loss at Cold Harrow, so the defeat report opens first; close it as a player would.
        if (screen.DefeatClose) { screen.DefeatClose.onClick.Invoke(); yield return null; screen.Refresh(); }
        if (!ui) throw new InvalidOperationException("Map art missing. Build with PlayerR38MapUi.");
        if (!round39) ui.ResetView();
        string state = $"Option {GMMapUi.Option}, {Screen.width}x{Screen.height}, level {GameState.Level}, held {GameState.MapProvincesHeld}, " +
            string.Join(", ", BuildData.Domains.Select(d => $"{d} {GMMapWords.Points(d)}"));
        Log(state);
        if (Has("-mapuistage"))
        {
            foreach (var id in new[] { "blackfen", "graven_hollow", "vesper_abbey", "redwater" })
            {
                var province = GMMapWords.Provinces.First(p => p.id == id);
                Log($"{province.name}: {GMProvinceTag.StateWords(province)}, {province.kind}/{province.battle}, danger {province.danger}, " +
                    $"{GMMapWords.Skulls(province)} skulls, " + string.Join(", ", GMMapWords.Pays(province).Select(d => $"+{GMMapWords.Gain(province, d)} {d}")));
            }
            if (GameState.Level != 21 || GameState.MapProvincesHeld != 3 ||
                !BuildData.Domains.Select(GMMapWords.Points).SequenceEqual(new[] { 1, 0, 2, 4 }))
                Log("STAGE VARIANCE: see actual totals and worn gear above.");
        }
        if (!capturing) yield break;
        Driving = true;
        var es = EventSystem.current;
        if (!es) throw new InvalidOperationException("No map EventSystem.");
        foreach (var module in es.GetComponents<BaseInputModule>()) module.enabled = false;
        if (MapPan.I) MapPan.I.enabled = false;
        if (round40)
        {
            yield return Round40();
            Log("Complete"); Application.Quit(0); yield break;
        }
        if (round39)
        {
            yield return Round39();
            Log("Complete"); Application.Quit(0); yield break;
        }
        if (sheets != null) { dir = sheets; yield return ContactSheets(); }
        if (shots != null)
        {
            dir = shots; if (shots != sheets) Log(state);
            yield return Options();
            if (GMMapUi.Option == MapUiOption.B && Has("-mapuiname")) yield return CheckAllBText();
        }
        Log("Complete"); Application.Quit(0);
    }
    void Stage()
    {
        var gm = GM.I; var campaign = gm.campaign;
        var cold = campaign.Find("cold_harrow");
        if (cold == null || !campaign.Attackable(cold)) throw new InvalidOperationException("Cold Harrow must border Home.");
        Log(campaign.LoseProvince(cold));
        var rng = new System.Random(campaign.mapSeed);
        foreach (var id in new[] { "cold_harrow", "emberford" })
        {
            var p = campaign.Find(id);
            if (!campaign.Attackable(p)) throw new InvalidOperationException("Staging route closed at " + id);
            var before = campaign.DomainPoints();
            Build.AllowedDomains = BuildData.Domains.Where(d => (before.TryGetValue(d, out int n) && n > 0) ||
                (p.pointsA == d && p.amountA > 0) || (p.pointsB == d && p.amountB > 0)).ToArray();
            int picks = Progression.Picks(campaign.taken);
            for (int i = 0; i < picks; i++)
            {
                campaign.build.level++;
                var offers = campaign.build.RollOffers(rng);
                if (offers.Count > 0) campaign.build.Apply(offers[0]);
            }
            campaign.TakeProvince(p); p.endClaimed = true;
        }
        // Home pays nothing. Two tier-one rolled pieces supply the two missing Bone points.
        Wear("ossuary_helm"); Wear("knucklebone_charm");
        campaign.SyncFromMap(FindAnyObjectByType<ConquestMap>());
        GameState.Provinces = campaign.Views(); gm.PublishMap(); campaign.Save();
        Log("Seed " + campaign.mapSeed + "; held " + string.Join(", ", campaign.provinces.Where(p => p.held).Select(p => p.name)) +
            "; gear " + Gear.WornLine() + "; loss at " + cold.name);
        void Wear(string id)
        {
            if (Gear.WornPieces.Any(p => p.id == id && p.rarity == 1)) return;
            var piece = Gear.NewPiece(id, 1, "Conquest spoils"); Gear.Add(piece, true); Gear.Equip(piece.uid);
        }
    }
    IEnumerator Until(Func<bool> condition, string waiting)
    {
        float end = Time.realtimeSinceStartup + 100;
        while (!condition()) { if (Time.realtimeSinceStartup > end) throw new TimeoutException(waiting); yield return null; }
    }
    void ExitPointer()
    {
        if (pointer) ExecuteEvents.Execute(pointer.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
        pointer = null; if (cursor) cursor.gameObject.SetActive(false);
    }
    IEnumerator ResetMap()
    {
        ExitPointer(); ui.ResetView(); yield return new WaitForSecondsRealtime(.4f);
    }
    IEnumerator InputAt(string id, bool click = false, bool right = false, bool controller = false)
    {
        ExitPointer(); ui.Sync(); Canvas.ForceUpdateCanvases();
        if (!ui.hits.TryGetValue(id, out var hit) || !hit || !hit.isActiveAndEnabled)
            throw new InvalidOperationException("Missing target: " + id);
        ui.RevealTarget(hit); yield return new WaitForSecondsRealtime(.32f);
        var rt = (RectTransform)hit.transform;
        var rect = rt.rect;
        var local = rect.center;
        if (id.StartsWith("tag/")) local = new Vector2(rect.width * .56f, -13);
        if (id.StartsWith("domain/") && GMMapUi.Option == MapUiOption.A) local = new Vector2(rect.width * .34f, -25);
        var canvas = ui.surface.GetComponentInParent<Canvas>().rootCanvas;
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var world = rt.TransformPoint(local);
        Vector2 pos = RectTransformUtility.WorldToScreenPoint(camera, world);
        // Check the real GraphicRaycaster too. Dispatching to a covered GameObject would manufacture a false proof.
        var results = new List<RaycastResult>();
        bool VisibleAt(Vector2 point)
        {
            results.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, results);
            return results.Count > 0 && results[0].gameObject.GetComponentInParent<GMMapHit>() == hit;
        }
        bool visible = VisibleAt(pos);
        for (int row = 1; row <= 4 && !visible; row++)
            for (int col = 1; col <= 6 && !visible; col++)
            {
                local = Rect.NormalizedToPoint(rect, new Vector2(col / 7f, row / 5f));
                world = rt.TransformPoint(local); pos = RectTransformUtility.WorldToScreenPoint(camera, world);
                visible = VisibleAt(pos);
            }
        if (!visible || pos.x < 0 || pos.y < 0 || pos.x >= Screen.width || pos.y >= Screen.height)
            throw new InvalidOperationException("Missing visible hit target: " + id + " at " + pos);
        Log("Raycast verified " + id + " at " + pos);
        if (controller)
        {
            ui.controllerHints = true;
            EventSystem.current.SetSelectedGameObject(hit.gameObject);
            if (GMMapUi.Option == MapUiOption.B && id.StartsWith("domain/") && (!hit.focusRing || !hit.focusRing.activeInHierarchy))
                throw new InvalidOperationException("Missing medallion focus ring: " + id);
            yield break;
        }
        var e = new PointerEventData(EventSystem.current)
        {
            position = pos,
            button = right ? PointerEventData.InputButton.Right : PointerEventData.InputButton.Left,
            pointerCurrentRaycast = new RaycastResult { gameObject = hit.gameObject, screenPosition = pos }
        };
        ExecuteEvents.Execute(hit.gameObject, e, ExecuteEvents.pointerEnterHandler); pointer = hit;
        if (click || right) ExecuteEvents.Execute(hit.gameObject, e, ExecuteEvents.pointerClickHandler);
        if (!cursor)
        {
            cursor = ui.w.Art(ui.surface, GMMapArt.Men + "Cursor_Pointer_01", 0, 0, 28, 32, Color.white).rectTransform;
            ui.Overlay(cursor, 2);
        }
        cursor.SetAsLastSibling(); cursor.gameObject.SetActive(true);
        var here = ui.surface.InverseTransformPoint(world);
        cursor.anchoredPosition = new Vector2(here.x + 960, here.y - 540);
    }
    IEnumerator Options()
    {
        var option = GMMapUi.Option;
        string x = GMMapUi.Argument("-mapuiname") ?? option.ToString();
        if (x.Length == 0 || x.Length > 24 || x.Any(c => !(c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9')))
            throw new ArgumentException("-mapuiname must be a short alphanumeric filename prefix.");
        if (option == MapUiOption.B && Screen.width == 1280 && Screen.height == 720)
        {
            yield return ResetMap(); yield return Capture(x + "_12_1280x720_idle");
            yield return InputAt("tag/blackfen", true); ExitPointer(); yield return Capture(x + "_12_1280x720_selected"); yield break;
        }
        yield return ResetMap(); yield return Capture(x + "_1_idle");
        yield return InputAt("domain/Bone"); yield return Capture(x + "_2_hover_domain");
        yield return InputAt("seal/Bone/6"); yield return Capture(x + "_3_hover_seal");
        yield return InputAt("domain/Bone", true); yield return Capture(x + "_4_click_domain");
        if (option == MapUiOption.A) yield return Capture("overview_" + x);
        yield return ResetMap(); yield return InputAt("chip/blackfen/Hex"); yield return Capture(x + "_5_hover_chip");
        yield return InputAt("tag/blackfen"); yield return Capture(x + "_6_hover_tag");
        yield return InputAt("tag/blackfen", true); ExitPointer(); yield return Capture(x + "_7_selected_open");
        if (option == MapUiOption.B) { yield return InputAt("domain/Bone", true); ExitPointer(); yield return Capture("overview_" + x); }
        var blood = GMMapWords.Provinces.Where(p => p.attackable && !p.held && GMMapWords.Unlocks(Domain.Blood, GMMapWords.Gain(p, Domain.Blood)).Any())
            .OrderBy(p => Math.Abs(GMMapWords.Points(Domain.Blood) + GMMapWords.Gain(p, Domain.Blood) - 3)).FirstOrDefault();
        if (blood == null) throw new InvalidOperationException("Missing target: open Blood threshold province.");
        Log("Blood threshold at " + blood.name + ": " + GMMapWords.Change(Domain.Blood, GMMapWords.Gain(blood, Domain.Blood)));
        yield return ResetMap(); yield return InputAt("tag/" + blood.id, true); ExitPointer(); yield return Capture(x + "_8_selected_switches_on");
        yield return ResetMap(); yield return InputAt("tag/graven_hollow", true); yield return InputAt("skull/graven_hollow/0");
        yield return Capture(x + "_9_lord_skull_danger"); yield return ResetMap();
        if (option == MapUiOption.A) { yield return InputAt("key/Open to attack"); yield return Capture(x + "_10_map_key_hover"); }
        if (option == MapUiOption.B)
        {
            yield return InputAt("domain/Bone", true); yield return InputAt("source/graven_hollow"); yield return Capture(x + "_10_drawer_row_hover");
            yield return ResetMap(); yield return InputAt("domain/Hex", controller: true); yield return Capture(x + "_11_controller_focus");
        }
        if (option == MapUiOption.C)
        {
            yield return InputAt("domain/Bone", true); yield return InputAt("tag/blackfen", right: true);
            yield return InputAt("tag/graven_hollow", right: true); ExitPointer();
            yield return Capture(x + "_10_plan"); yield return Capture("overview_" + x);
        }
    }
    static bool MissingText(TMP_Text label)
    {
        if (!label.isActiveAndEnabled || string.IsNullOrWhiteSpace(label.text)) return false;
        label.ForceMeshUpdate();
        if (label.isTextTruncated || label.isTextOverflowing) return true;
        var rect = label.rectTransform.rect;
        var m = label.margin;
        float width = rect.width - m.x - m.z;
        // Unconstrained preferredWidth would incorrectly flag every wrapped paragraph.
        var preferred = label.GetPreferredValues(label.text, Mathf.Max(.01f, width), Mathf.Infinity);
        return preferred.x > rect.width + .05f || preferred.y > rect.height + .05f;
    }

    // Inspect the real selected cards, drawer pages and distinct tooltip copy at
    // this resolution. The screenshot sequence above remains the review set.
    IEnumerator CheckAllBText()
    {
        string prefix = GMMapUi.Argument("-mapuiname") + "_fit_" + Screen.width + "x" + Screen.height;
        var seen = new HashSet<(string title, string body)>();
        yield return ResetMap();
        yield return Inspect("idle");
        foreach (var p in GMMapWords.Provinces)
        {
            GameRequests.SelectProvince?.Invoke(p.id);
            ui.Sync();
            yield return Pages(p.id, "battle/Next");
        }
        yield return ResetMap();
        foreach (var d in BuildData.Domains)
        {
            ui.Activate(ui.hits["domain/" + d]); ui.Sync();
            yield return Pages(d.ToString(), "sources/Next");
        }
        GameRequests.SelectProvince?.Invoke("blackfen");
        ui.Activate(ui.hits["domain/Bone"]); ui.Sync();
        yield return Inspect("blackfen_with_bone_drawer");
        yield return ResetMap();
        ui.Activate(ui.hits["key"]); ui.Sync();
        yield return Inspect("key");
        Log($"Fit sweep checked {GMMapWords.Provinces.Count()} province cards, {BuildData.Dominions.Count} bonus plaques and {seen.Count} distinct tips.");
        ui.ResetView();

        IEnumerator Pages(string state, string next)
        {
            int n = 1;
            while (true)
            {
                yield return Inspect(state + "_" + n++);
                if (!ui.hits.TryGetValue(next, out var hit) || !hit.isActiveAndEnabled || !hit.IsInteractable()) break;
                ui.Activate(hit); ui.Sync();
            }
        }
        IEnumerator Inspect(string state)
        {
            // Sync rebuilds the tags at the origin. Measure after LateUpdate projects them.
            yield return new WaitForEndOfFrame();
            Canvas.ForceUpdateCanvases();
            string shot = prefix + "_" + state;
            CheckLayout(shot, ui.surface);
            foreach (var hit in ui.hits.Values.ToArray())
            {
                if (!hit.isActiveAndEnabled) continue;
                var copy = hit.tip();
                if (!seen.Add((copy.title, copy.body))) continue;
                var panel = ui.ShowTip(hit);
                Canvas.ForceUpdateCanvases();
                CheckLayout(shot + "/" + hit.id, panel);
                ui.RemoveTip(); // The next sample must see tags hidden only by this tip.
                if (seen.Count % 12 == 0) yield return null;
            }
            yield return null;
        }
    }

    static bool CutRow(RectTransform viewport, RectTransform row)
    {
        var corners = new Vector3[4];
        row.GetWorldCorners(corners);
        Vector2 lo = viewport.InverseTransformPoint(corners[0]), hi = viewport.InverseTransformPoint(corners[2]);
        var bounds = viewport.rect;
        const float epsilon = .05f;
        if (hi.y <= bounds.yMin + epsilon || lo.y >= bounds.yMax - epsilon ||
            hi.x <= bounds.xMin + epsilon || lo.x >= bounds.xMax - epsilon) return false;
        return lo.y < bounds.yMin - epsilon || hi.y > bounds.yMax + epsilon ||
            lo.x < bounds.xMin - epsilon || hi.x > bounds.xMax + epsilon;
    }

    void CheckLayout(string name, RectTransform root)
    {
        if (GMMapUi.Option == MapUiOption.B)
        {
            if (root == ui.surface)
            {
                CheckBacking(ui.PanelLayer.Find("Domain drawer") as RectTransform);
                CheckBacking(ui.PanelLayer.Find("Province card") as RectTransform);
            }
            if (root == ui.surface || root == ui.TipPanel)
            {
                CheckTagOverlap(name);
                CheckBacking(ui.TipPanel);
            }
        }
        foreach (var label in root.GetComponentsInChildren<TMP_Text>())
            if (MissingText(label)) Log("TEXT FIT " + name + " | " + label.text);
        foreach (var scroll in root.GetComponentsInChildren<ScrollRect>())
        {
            if (!scroll.content || !scroll.viewport) continue;
            foreach (RectTransform row in scroll.content) CheckRow(row, scroll.viewport);
        }
        foreach (var entry in ui.pageRows)
            if (entry.row && entry.row.IsChildOf(root)) CheckRow(entry.row, entry.viewport);

        void CheckRow(RectTransform row, RectTransform viewport)
        {
            if (!row.gameObject.activeInHierarchy || !CutRow(viewport, row)) return;
            var label = row.GetComponentsInChildren<TMP_Text>().FirstOrDefault(t => t.enabled && !string.IsNullOrWhiteSpace(t.text));
            Log("CUT ROW " + name + " | " + (label ? label.text : row.name));
        }
        void CheckBacking(RectTransform panel)
        {
            if (!panel || !panel.gameObject.activeInHierarchy) return;
            // A sprite-free default UI Image on the panel itself covers its entire rect,
            // including transparent pixels in any of the ornamental layers above it.
            var backing = panel.GetComponent<Image>();
            if (!backing || !backing.isActiveAndEnabled || backing.overrideSprite ||
                backing.material != backing.defaultMaterial || backing.canvasRenderer.cull ||
                backing.color.a < 1 || backing.canvasRenderer.GetAlpha() < 1 || backing.canvasRenderer.GetInheritedAlpha() < 1)
                Log($"OVERLAP {name} | {panel.name} / map beneath");
        }
    }

    void CheckTagOverlap(string shot)
    {
        var tags = ui.TagLayer.GetComponentsInChildren<GMProvinceTag>();
        var plates = tags.Select(t => ui.MapRect(t.plate.rectTransform)).ToArray();
        var panels = new List<(string name, Rect rect)>();
        foreach (string name in GMConquestUI.ClassicPanelNames)
            AddPanel(ui.PanelLayer.Find(name) as RectTransform);
        AddPanel(ui.TipPanel);
        var parts = new List<Rect>();
        for (int i = 0; i < tags.Length; ++i)
        {
            string province = tags[i].nameLabel.text;
            for (int j = i + 1; j < tags.Length; ++j)
                if (plates[i].Overlaps(plates[j])) Report(province, tags[j].nameLabel.text);

            var root = tags[i].transform.parent;
            parts.Clear();
            parts.Add(plates[i]);
            if (root.Find("Danger") is RectTransform danger && danger.gameObject.activeInHierarchy)
                parts.Add(ui.MapRect(danger));
            if (root.Find("Loss tokens") is Transform tokens)
                foreach (RectTransform token in tokens)
                    if (token.gameObject.activeInHierarchy) parts.Add(ui.MapRect(token));
            if (root.Find("Paying amount") is RectTransform badge && badge.gameObject.activeInHierarchy)
            {
                var amount = ui.MapRect(badge);
                parts.Add(amount);
                for (int j = 0; j < tags.Length; ++j)
                    if (amount.Overlaps(plates[j])) Report(province + " amount", tags[j].nameLabel.text);
            }
            foreach (var panel in panels)
            {
                bool overlaps = false, fullyCovered = true;
                foreach (var part in parts)
                {
                    overlaps |= panel.rect.Overlaps(part);
                    fullyCovered &= panel.rect.xMin <= part.xMin && panel.rect.xMax >= part.xMax &&
                        panel.rect.yMin <= part.yMin && panel.rect.yMax >= part.yMax;
                }
                if (overlaps && !fullyCovered) Report(province, panel.name);
            }
        }
        void AddPanel(RectTransform panel)
        {
            if (panel && panel.gameObject.activeInHierarchy) panels.Add((panel.name, ui.MapRect(panel)));
        }
        void Report(string a, string b) => Log($"OVERLAP {shot} | {a} / {b}");
    }
    IEnumerator Capture(string name, RectTransform subject = null)
    {
        yield return new WaitForSecondsRealtime(.5f); Canvas.ForceUpdateCanvases();
        yield return new WaitForEndOfFrame();
        CheckLayout(name, subject ? subject : ui.surface);
        if (Has("-mapr39shots")) CheckRiskArtClearance(name);
        string target = Path.Combine(dir, name + ".png");
        string tmp = Path.Combine(dir, name + "." + Guid.NewGuid().ToString("N") + ".png");
        ScreenCapture.CaptureScreenshot(tmp);
        // An old PNG must never satisfy the wait for a new frame. Require a complete IEND and verify its IHDR.
        yield return Until(() => CompletePng(tmp), name + " PNG write");
        if (File.Exists(target)) File.Replace(tmp, target, null); else File.Move(tmp, target);
        Log($"Saved {name}.png ({Screen.width}x{Screen.height})");
    }
    static bool CompletePng(string path)
    {
        if (!File.Exists(path)) return false;
        try
        {
            using var input = File.OpenRead(path); if (input.Length < 45) return false;
            using var reader = new BinaryReader(input); input.Position = 16;
            int Dimension() => (reader.ReadByte() << 24) | (reader.ReadByte() << 16) | (reader.ReadByte() << 8) | reader.ReadByte();
            int width = Dimension(), height = Dimension(); input.Position = input.Length - 8;
            if (reader.ReadByte() != 'I' || reader.ReadByte() != 'E' || reader.ReadByte() != 'N' || reader.ReadByte() != 'D') return false;
            if (width != Screen.width || height != Screen.height) throw new InvalidDataException("Unexpected PNG dimensions.");
            return true;
        }
        catch (IOException) { return false; }
    }
}
