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
    internal static bool Requested => Has("-mapuistage") || Has("-mapuishots") || Has("-mapuisheets");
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
        return !Full(folder).StartsWith(Full(Application.persistentDataPath), StringComparison.OrdinalIgnoreCase);
    }
    internal static void Ensure(GMUIRoot root)
    {
        if (Requested && !root.GetComponent<GMMapShots>()) root.gameObject.AddComponent<GMMapShots>();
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
        shots = Folder("-mapuishots"); sheets = Folder("-mapuisheets"); dir = sheets ?? shots;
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
        else { GameRequests.StartNewGame(); GameRequests.ConfirmHero(new HeroLook { name = "Marshal" }); }
        yield return Until(() => GameState.Flow == FlowState.ConquestMap && !GM.I.LoadingScene, "conquest map");
        if (Has("-mapuistage")) { Stage(); yield return null; }
        var screen = GetComponent<GMUIRoot>().map;
        screen.Refresh(); ui = screen.conquest;
        if (!ui) throw new InvalidOperationException("Map art missing. Build with PlayerR38MapUi.");
        ui.ResetView();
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
        if (sheets != null) { dir = sheets; yield return ContactSheets(); }
        if (shots != null) { dir = shots; if (shots != sheets) Log(state); yield return Options(); }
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
            ui.controllerHints = true; EventSystem.current.SetSelectedGameObject(hit.gameObject); yield break;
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
        string x = GMMapUi.Option.ToString();
        if (x == "B" && Screen.width == 1280 && Screen.height == 720)
        {
            yield return ResetMap(); yield return Capture("B_12_1280x720_idle");
            yield return InputAt("tag/blackfen", true); ExitPointer(); yield return Capture("B_12_1280x720_selected"); yield break;
        }
        yield return ResetMap(); yield return Capture(x + "_1_idle");
        yield return InputAt("domain/Bone"); yield return Capture(x + "_2_hover_domain");
        yield return InputAt("seal/Bone/6"); yield return Capture(x + "_3_hover_seal");
        yield return InputAt("domain/Bone", true); yield return Capture(x + "_4_click_domain");
        if (x == "A") yield return Capture("overview_A");
        yield return ResetMap(); yield return InputAt("chip/blackfen/Hex"); yield return Capture(x + "_5_hover_chip");
        yield return InputAt("tag/blackfen"); yield return Capture(x + "_6_hover_tag");
        yield return InputAt("tag/blackfen", true); ExitPointer(); yield return Capture(x + "_7_selected_open");
        if (x == "B") { yield return InputAt("domain/Bone", true); ExitPointer(); yield return Capture("overview_B"); }
        var blood = GMMapWords.Provinces.Where(p => p.attackable && !p.held && GMMapWords.Unlocks(Domain.Blood, GMMapWords.Gain(p, Domain.Blood)).Any())
            .OrderBy(p => Math.Abs(GMMapWords.Points(Domain.Blood) + GMMapWords.Gain(p, Domain.Blood) - 3)).FirstOrDefault();
        if (blood == null) throw new InvalidOperationException("Missing target: open Blood threshold province.");
        Log("Blood threshold at " + blood.name + ": " + GMMapWords.Change(Domain.Blood, GMMapWords.Gain(blood, Domain.Blood)));
        yield return ResetMap(); yield return InputAt("tag/" + blood.id, true); ExitPointer(); yield return Capture(x + "_8_selected_switches_on");
        yield return ResetMap(); yield return InputAt("tag/graven_hollow", true); yield return InputAt("skull/graven_hollow/0");
        yield return Capture(x + "_9_lord_skull_danger"); yield return ResetMap();
        if (x == "A") { yield return InputAt("key/Open to attack"); yield return Capture("A_10_map_key_hover"); }
        if (x == "B")
        {
            yield return InputAt("domain/Bone", true); yield return InputAt("source/graven_hollow"); yield return Capture("B_10_drawer_row_hover");
            yield return ResetMap(); yield return InputAt("domain/Hex", controller: true); yield return Capture("B_11_controller_focus");
        }
        if (x == "C")
        {
            yield return InputAt("domain/Bone", true); yield return InputAt("tag/blackfen", right: true);
            yield return InputAt("tag/graven_hollow", right: true); ExitPointer();
            yield return Capture("C_10_plan"); yield return Capture("overview_C");
        }
    }
    static bool MissingText(TMP_Text label)
    {
        if (!label.isActiveAndEnabled || !label.isTextTruncated || label.canvasRenderer.GetInheritedAlpha() <= 0 || string.IsNullOrWhiteSpace(label.text)) return false;
        // Report discarded printable characters. TMP also marks a removed trailing newline, space
        // or end-of-text marker as truncated. Ignore rows entirely outside their scroll viewport.
        foreach (var mask in label.GetComponentsInParent<RectMask2D>())
        {
            if (!mask.isActiveAndEnabled) continue;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(mask.rectTransform, label.rectTransform);
            if (!mask.rectTransform.rect.Overlaps(Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y))) return false;
        }
        label.ForceMeshUpdate();
        if (!label.isTextTruncated) return false;
        int end = 0;
        var info = label.textInfo;
        for (int i = 0; i < info.characterCount; i++)
        {
            var glyph = info.characterInfo[i];
            if (glyph.character == '\u0003' || (glyph.character == '…' && glyph.index < label.text.Length && label.text[glyph.index] != '…')) break;
            end = Mathf.Max(end, glyph.index + glyph.stringLength);
        }
        string tail = label.text.Substring(Mathf.Min(end, label.text.Length));
        if (label.richText) tail = System.Text.RegularExpressions.Regex.Replace(tail, "<[^>]*>", "");
        return tail.Any(ch => !char.IsWhiteSpace(ch) && !char.IsControl(ch) && ch != '\u200B');
    }
    IEnumerator Capture(string name, RectTransform subject = null)
    {
        yield return new WaitForSecondsRealtime(.5f); Canvas.ForceUpdateCanvases();
        yield return new WaitForEndOfFrame();
        foreach (var label in (subject ? subject : ui.surface).GetComponentsInChildren<TMP_Text>())
            if (MissingText(label)) Log("TEXT FIT " + name + " | " + label.text);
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
