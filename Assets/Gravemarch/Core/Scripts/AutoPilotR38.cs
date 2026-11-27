#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        string combatProof, lossCard;
        int swingFps, lossEntry;
        bool waitForLossCard, proofComplete;
        internal bool PersistLossProof => combatProof == "-letdie";
        internal bool PassiveForLoss { get; private set; }

        bool PrepareCombatProof()
        {
            var args = Environment.GetCommandLineArgs();
            var modes = args.Where(a => a == "-finishershots" || a == "-edgeshots" || a == "-letdie").ToArray();
            if (modes.Length == 0) return true;
            combatProof = modes[0];
            var save = Arg("-savedir");
            if (modes.Length != 1 || string.IsNullOrWhiteSpace(save) || string.IsNullOrWhiteSpace(Arg("-autotest")) ||
                string.IsNullOrEmpty(Campaign.SavePathOverride) || string.IsNullOrEmpty(Gear.SavePathOverride))
                return RejectProof("Use one proof mode with an explicit -savedir and -autotest directory.");
            if (combatProof == "-finishershots" && (!int.TryParse(Arg(combatProof), out swingFps) || swingFps < 15 || swingFps > 60))
                return RejectProof("-finishershots takes a capture rate of 15 to 60 frames per game second.");
            if (PersistLossProof)
            {
                if (args.Any(a => a == "-loseat" || a == "-startlevel" || a == "-heldcount" || a == "-startskulls") ||
                    File.Exists(Campaign.SavePath) || File.Exists(Gear.SavePath))
                    return RejectProof("-letdie needs a fresh save and ordinary conquest progression.");
                Gear.ForcePersist = true;
                Gear.Unload();
                Gear.EnsureLoaded();
            }
            return true;
        }

        bool RejectProof(string reason)
        {
            Debug.LogError("[R38] " + reason);
            Application.Quit(1);
            return false;
        }

        // Called at end of frame so the screenshot and its ledger describe the same rendered frame.
        void WriteProofFrame(string name, string jpeg = null)
        {
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                if (name != null) File.WriteAllBytes(Path.Combine(dir, name + ".png"), image.EncodeToPNG());
                if (jpeg != null) File.WriteAllBytes(Path.Combine(dir, jpeg), image.EncodeToJPG(85));
            }
            finally { Destroy(image); }
        }

        IEnumerator RunCombatProof()
        {
            if (GameState.Flow != FlowState.ConquestMap || Screen.width < 1280 || Screen.height < 720)   // r38 Core A: 1280x720 and up (was 1600x900 only)
            { RejectProof($"Expected the conquest map at 1280x720 or larger, got {GameState.Flow} at {Screen.width}x{Screen.height}."); yield break; }
            var map = GM.I.campaign;
            if (map.taken != 0 || map.build.level != 1 || map.provinces.Any(p => p.held && !p.start))
            { RejectProof("Expected a new conquest."); yield break; }
            string first = wantProvince ?? (combatProof == "-finishershots" ? "cold_harrow" : "redwater");
            if (!map.Attackable(map.Find(first)))
            { RejectProof("First province is outside the Home frontier: " + first); yield break; }
            if (combatProof == "-edgeshots") Battle.Quiet = true; // retain the navigation grid and colliders for the survey
            if (PersistLossProof) { yield return PlayRealLoss(first); yield break; }
            yield return EnterProofBattle(first);
            if (GameState.Flow != FlowState.Battle || !Hero.I || !Battle.I || !CameraRig.I)
            { RejectProof("First battle did not open."); yield break; }
            if (Seed >= 0) UnityEngine.Random.InitState(Seed);
            if (combatProof == "-finishershots") yield return CaptureSwings();
            else if (combatProof == "-edgeshots") yield return CaptureGateEdges();

        }

        IEnumerator EnterProofBattle(string id)
        {
            GameRequests.SelectProvince(id);
            GameRequests.AttackProvince(id);
            yield return WaitFlow(FlowState.Battle, 120);
        }

        bool StayForLoss(Hero hero)
        {
            if (StepPassive(hero)) return true;   // round 39: the whole-step proof (AutoPilotR39Step.cs)
            if (!waitForLossCard) return false;
            if (!PassiveForLoss && lossCard != null && GameState.Flow == FlowState.Battle)
            {
                PassiveForLoss = true;
                Note($"R38 standing for enemy damage after picking {lossCard} at level {Battle.Build.level}, HP {hero.Hp:F1}, " +
                    $"swings {Hero.TypeSwings}, flasks used {hero.flasksUsed}, carry {Fingerprint(Battle.Build)}");
            }
            return PassiveForLoss;
        }

        IEnumerator PlayRealLoss(string first)
        {
            var map = GM.I.campaign;
            string requested = Arg("-letdie");
            bool wantEmpty = requested == "none";
            bool wantGain = requested == "gain" || string.IsNullOrEmpty(requested) || requested.StartsWith("-");
            var target = map.Find(first);
            bool Qualifies(Campaign.Province p) => map.provinces.Any(q => q != p && !q.held &&
                q.domain == p.domain && q.skulls < Progression.SkullCap &&
                (q.neighbours.Contains(p.id) || p.neighbours.Contains(q.id)));

            // Snapshot before the first attack as well. An ordinary opening defeat is already evidence.
            for (int battle = 1; battle <= 4; battle++)
            {
                lossEntry = map.build.level;
                string entry = Fingerprint(map.build);
                var skullsBefore = map.provinces.ToDictionary(p => p.id, p => p.skulls);
                bool eligible = Qualifies(target);
                waitForLossCard = battle > 1;
                PassiveForLoss = false;
                lossCard = null;
                Note($"R38 battle {battle} entry {target.id} eligible={eligible} carry={entry}");
                yield return EnterProofBattle(target.id);
                if (GameState.Flow != FlowState.Battle || !Hero.I) { RejectProof("Battle did not open."); yield break; }
                yield return Fight();
                var result = GM.I.LastResult;
                if (GameState.Flow != FlowState.Result || result == null) { RejectProof("Missing verdict."); yield break; }
                if (result.won)
                {
                    if (!target.held) { RejectProof("Victory failed to settle."); yield break; }
                    Note($"R38 battle {battle} WON {target.id}");
                    if (GameState.SpoilsChoice.Count > 0) GM.I.TakeBestSpoil();
                    GameRequests.ReturnToMap();
                    yield return WaitFlow(FlowState.ConquestMap, 120);
                    GM.I.AutoEquip();
                }
                else
                {
                    if (!Hero.I || !Hero.I.Dead || Hero.I.Hp != 0 || Hero.LastHits.Count == 0 || Hero.DamageBy.Count == 0)
                    { RejectProof("Missing enemy killing hit."); yield break; }
                    Note($"R38 battle {battle} LOST {target.id}, killing hit {Hero.LastHits.Last()}, passive={PassiveForLoss}");
                    waitForLossCard = PassiveForLoss = false;
                    string run = dir;
                    dir = Path.Combine(run, $"loss_{battle:00}_{target.id}");
                    Directory.CreateDirectory(dir);
                    try { yield return CaptureDefeat(target, entry, skullsBefore, result.level, eligible); }
                    finally { dir = run; }
                    if (GameState.Flow != FlowState.ConquestMap) yield break;
                    if ((!wantEmpty && !wantGain) || eligible == wantGain) { proofComplete = true; yield break; }
                }
                if (GameState.Flow != FlowState.ConquestMap) { RejectProof("Missing conquest map."); yield break; }
                var open = map.provinces.Where(p => map.Attackable(p) && !p.stronghold).ToList();
                var next = wantEmpty || wantGain
                    ? open.FirstOrDefault(p => Qualifies(p) == wantGain)
                    : open.FirstOrDefault(p => p.id == requested);
                // If even the opening Hold was lost, repeat that legal attack. Its neighbours reach
                // the normal two-skull cap, providing an actual zero-gain settlement on this same save.
                target = next ?? (wantEmpty && open.Contains(target) ? target : null);
                if (target == null) { RejectProof("No legal province for " + requested); yield break; }
            }
            RejectProof("Requested border outcome was not reached in four real battles.");
        }

        IEnumerator CaptureDefeat(Campaign.Province target, string entry, Dictionary<string, int> skullsBefore, int peak, bool eligible)
        {
            var map = GM.I.campaign;
            yield return new WaitForSecondsRealtime(1f);
            yield return new WaitForEndOfFrame();
            WriteProofFrame("loss_result");
            int previousRate = Time.captureFramerate;
            Time.captureFramerate = 15;
            GameRequests.ReturnToMap();
            yield return WaitFlow(FlowState.ConquestMap, 120);
            if (GameState.Flow != FlowState.ConquestMap) { RejectProof("Defeat did not return to the map."); yield break; }
            var endFrame = new WaitForEndOfFrame();
            var gains = map.provinces.Where(p => p.skulls > skullsBefore[p.id]).Select(p => p.id).ToArray();
            foreach (var p in map.provinces)
            {
                bool border = target.neighbours.Contains(p.id) || p.neighbours.Contains(target.id);
                int expected = skullsBefore[p.id];
                if (p.id != target.id && border && !p.held && p.domain == target.domain)
                    expected = Mathf.Min(expected + 1, Progression.SkullCap);
                if (p.skulls != expected) { RejectProof("Unexpected skull count at " + p.id); yield break; }
            }
            if (!map.skullGains.OrderBy(id => id).SequenceEqual(gains.OrderBy(id => id)))
            { RejectProof("Defeat notice disagrees with changed provinces."); yield break; }
            // First rendered map frames at a fixed cadence for the short clip. Save the untouched
            // map before any selection, hover or camera framing used by the later tag detail shots.
            float opened = Time.unscaledTime;
            Directory.CreateDirectory(Path.Combine(dir, "loss_return"));
            for (int f = 0; f < 45; f++)
            {
                yield return endFrame;
                string name = f == 0 ? "open" : f == 4 ? "flash" : f == 18 ? "drop" : null;
                WriteProofFrame(name == null ? null : "loss_map_" + name, $"loss_return/frame_{f:000}.jpg");
                if (name != null) LogMapTime(name);
            }
            Time.captureFramerate = previousRate;
            foreach (var (name, seconds) in new[] { ("5s",5f), ("15s",15f) })
            {
                while (Time.unscaledTime - opened < seconds) yield return null;
                yield return endFrame;
                WriteProofFrame("loss_map_" + name);
                LogMapTime(name);
            }
            var screen = FindAnyObjectByType<GMMapScreen>();
            if (!screen || !screen.DefeatClose || !screen.DefeatClose.isActiveAndEnabled || !screen.DefeatMessage)
            { RejectProof("Missing persistent defeat report at 15 seconds."); yield break; }
            if (!screen.DefeatClearOfHud()) { RejectProof("Defeat panel intersects the map HUD."); yield break; }
            Note("R38 defeat panel clear of map HUD " + target.id);
            string title = screen.DefeatTitle.text;
            string[] lines = screen.DefeatMessage.text.Split(new[]{'\n'}, StringSplitOptions.RemoveEmptyEntries);
            if (title != $"Defeat at {target.name}." || lines.Length != 1 + Mathf.Max(1, gains.Length) ||
                lines[0] != $"Level back to {lossEntry}." || GameState.SelectedProvinceId != target.id ||
                gains.Any(id => !lines.Any(line => line.StartsWith($"{map.Find(id).name} gained a skull (now {map.Find(id).skulls}/2): ", StringComparison.Ordinal))) ||
                gains.Length == 0 && !lines[1].Contains(target.domain.ToString()))
            { RejectProof("Visible report disagrees with the lost province, restored level or skull recipients."); yield break; }
            File.WriteAllText(Path.Combine(dir, "defeat_panel.txt"), title + "\n" + screen.DefeatMessage.text);
            File.Copy(Campaign.SavePath, Path.Combine(dir, "settled_save.json"));
            File.WriteAllLines(Path.Combine(dir, "map_skulls.txt"), map.provinces.Where(p => p.skulls > 0)
                .Select(p => $"{p.id}|{p.skulls}"));
            screen.DefeatClose.onClick.Invoke();
            yield return endFrame;
            if (screen.DefeatClose || !string.IsNullOrEmpty(map.pendingDefeat))
            { RejectProof("Close did not dismiss the result."); yield break; }
            WriteProofFrame("loss_map_badges_15s");
            LogMapBadges(map);
            void LogMapTime(string name)
            {
                float flashStart = GMRuleMarkers.LossShownSince(map, target.id);
                var ui = FindAnyObjectByType<GMMapScreen>();
                bool panel = ui && ui.DefeatClose && ui.DefeatClose.isActiveAndEnabled;
                Note($"R38 map {name} elapsed={Time.unscaledTime - opened:F3} flashAge={(flashStart < 0 ? -1f : Time.unscaledTime - flashStart):F3} panel={panel}");
                if (!panel) RejectProof("Defeat report missing at " + name);
                else if (!ui.DefeatClearOfHud()) RejectProof("Defeat report overlaps the map HUD at " + name);
            }
            Note($"R38 loss {target.id} entry={lossEntry} peak={peak} after={map.build.level} mapHUD={GameState.Level} " +
                $"carryMatches={entry == Fingerprint(map.build)} gains={string.Join(",", gains)}");
            File.WriteAllText(Path.Combine(dir, "entry_carry.json"), entry);
            File.WriteAllText(Path.Combine(dir, "map_carry.json"), Fingerprint(map.build));
            foreach (var id in new[] { target.id }.Concat(map.provinces.Where(p => p.skulls > 0).Select(p => p.id)).Distinct())
                yield return CaptureProvinceTag(id);
            File.WriteAllText(Path.Combine(dir, "loss_summary.txt"),
                $"{target.id} entry={lossEntry} peak={peak} after={map.build.level} mapHUD={GameState.Level} eligible={eligible} gains={string.Join(",", gains)}");
        }

        void LogMapBadges(Campaign map)
        {
            var screen = FindAnyObjectByType<GMMapScreen>();
            if (!screen) return;
            if (screen.conquest)   // r38 Core A: the B2 map draws its own skull tokens ("skull/<province>/<n>" hits)
            {
                foreach (var p in map.provinces.Where(q => q.skulls > 0))
                {
                    var tokens = screen.conquest.hits.Where(h => h.Key.StartsWith("skull/" + p.id + "/") && h.Value && h.Value.gameObject.activeInHierarchy)
                        .Select(h => (RectTransform)h.Value.transform).ToList();
                    foreach (var t in tokens)
                    {
                        var c = new Vector3[4]; t.GetWorldCorners(c);
                        var cv = t.GetComponentInParent<Canvas>().rootCanvas;
                        var cm = cv.renderMode == RenderMode.ScreenSpaceOverlay ? null : cv.worldCamera;
                        Vector2 lo = RectTransformUtility.WorldToScreenPoint(cm, c[0]), hi = RectTransformUtility.WorldToScreenPoint(cm, c[2]);
                        if (Mathf.Min(hi.x - lo.x, hi.y - lo.y) < 16f) { RejectProof("Unreadable skull token at " + p.id); return; }
                        if (map.skullGains.Contains(p.id) && !new Rect(0, 0, Screen.width, Screen.height).Contains((lo + hi) * .5f))
                        { RejectProof("New skull outside the returned map view at " + p.id); return; }
                        Note($"R38 B2 skull token at 15s {p.id} pixels={lo:F1}..{hi:F1}");
                    }
                    if (tokens.Count != p.skulls) { RejectProof("Badge count disagrees with skulls at " + p.id); return; }
                }
                return;
            }
            var corners = new Vector3[4];
            for (int i = 0; i < Mathf.Min(screen.tags.Length, GameState.Provinces.Count); i++)
            {
                var p = map.Find(GameState.Provinces[i].id);
                var tag = screen.tags[i];
                if (!tag || p == null || p.skulls == 0) continue;
                var canvas = tag.GetComponentInParent<Canvas>().rootCanvas;
                var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                int visible = 0;
                foreach (RectTransform badge in tag.transform.OfType<RectTransform>().Where(t => t.name == "Skull badge"))
                {
                    if (!badge.gameObject.activeInHierarchy) continue;
                    badge.GetWorldCorners(corners);
                    var lo = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
                    var hi = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
                    var glyph = badge.Find("Socket/Glyph")?.GetComponent<UnityEngine.UI.Image>();
                    if (!glyph || !glyph.isActiveAndEnabled || !glyph.sprite || Mathf.Min(hi.x-lo.x, hi.y-lo.y) < 16f)
                    { RejectProof("Unreadable skull badge at " + p.id); return; }
                    if (map.skullGains.Contains(p.id) && !new Rect(0, 0, Screen.width, Screen.height).Contains((lo+hi)*.5f))
                    { RejectProof("New skull outside the returned map view at " + p.id); return; }
                    visible++;
                    Note($"R38 badge at 15s {p.id} active={badge.gameObject.activeInHierarchy} " +
                        $"pixels={lo:F1}..{hi:F1}");
                }
                if (visible != p.skulls) { RejectProof("Badge count disagrees with skulls at " + p.id); return; }
            }
        }

        // r38 Core A: on the B2 map, hover the province's skull token through the real raycaster and read B2's own tip.
        IEnumerator CaptureB2Skull(GMConquestUI ui, Campaign.Province province)
        {
            string id = province.id;
            GMMapHit token = null;
            foreach (var h in ui.hits) if (h.Key.StartsWith("skull/" + id + "/") && h.Value && h.Value.gameObject.activeInHierarchy) { token = h.Value; break; }
            if (province.skulls == 0 || !token)
            {
                yield return new WaitForEndOfFrame();
                WriteProofFrame("loss_tag_" + id);
                if (province.skulls > 0) RejectProof("Missing B2 skull token for " + id);
                yield break;
            }
            var aim = (RectTransform)token.transform;
            var canvas = aim.GetComponentInParent<Canvas>().rootCanvas;
            var uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var data = new PointerEventData(EventSystem.current) {
                position = RectTransformUtility.WorldToScreenPoint(uiCam, aim.TransformPoint(aim.rect.center))
            };
            var raycasts = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, raycasts);
            var hit = raycasts.Count != 0 ? raycasts[0].gameObject : null;
            if (hit) for (var t = hit.transform; t; t = t.parent)
                ExecuteEvents.Execute(t.gameObject, data, ExecuteEvents.pointerEnterHandler);
            for (int f = 0; f < 30 && !(ui.TipPanel && ui.TipPanel.gameObject.activeInHierarchy); f++) yield return null;
            yield return new WaitForEndOfFrame();
            WriteProofFrame("loss_tag_" + id);
            string text = ui.TipPanel ? string.Join(" ", ui.TipPanel.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(x => x.text)) : "";
            Note($"R38 B2 skull tip {id} raycast={(hit ? hit.name : "-")} onToken={(hit && hit.transform.IsChildOf(aim))} tipOpen={(ui.TipPanel && ui.TipPanel.gameObject.activeInHierarchy)} text={text}");
            if (!hit || !hit.transform.IsChildOf(aim) || !ui.TipPanel || !ui.TipPanel.gameObject.activeInHierarchy ||
                text.IndexOf("captain", System.StringComparison.OrdinalIgnoreCase) < 0)
            { RejectProof("Missing B2 skull explanation for " + id); yield break; }
            if (ui.hits.TryGetValue("tag/" + id, out var tagHit) && tagHit && tagHit.gameObject.activeInHierarchy)
            {
                Rect ScreenRect(RectTransform r)
                {
                    var c = new Vector3[4]; r.GetWorldCorners(c);
                    var cv = r.GetComponentInParent<Canvas>().rootCanvas;
                    var cm = cv.renderMode == RenderMode.ScreenSpaceOverlay ? null : cv.worldCamera;
                    Vector2 a = RectTransformUtility.WorldToScreenPoint(cm, c[0]), b = RectTransformUtility.WorldToScreenPoint(cm, c[2]);
                    return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
                }
                if (ScreenRect(ui.TipPanel).Overlaps(ScreenRect((RectTransform)tagHit.transform)))
                { RejectProof("Skull tip covers the province name at " + id); yield break; }
                Note("R38 skull tip clear of province name " + id);
            }
            if (hit) for (var t = hit.transform; t; t = t.parent)
                ExecuteEvents.Execute(t.gameObject, data, ExecuteEvents.pointerExitHandler);
        }

        IEnumerator CaptureProvinceTag(string id)
        {
            var province = GM.I.campaign.Find(id);
            if (!MapPan.I) { RejectProof("Missing map camera for " + id); yield break; }
            MapPan.I.FrameProvinceForProof(province.mapPos);
            yield return null;
            var screen = FindAnyObjectByType<GMMapScreen>();
            if (screen && screen.conquest) { yield return CaptureB2Skull(screen.conquest, province); yield break; }
            int index = GameState.Provinces.FindIndex(p => p.id == id);
            if (!screen || index < 0 || index >= screen.tags.Length || !screen.tags[index] || !screen.tags[index].button || !EventSystem.current)
            { RejectProof("Missing map tag or event system for " + id); yield break; }
            var tag = screen.tags[index];
            tag.button.onClick.Invoke();
            yield return null;
            var badge = tag.transform.Find("Skull badge");
            var aim = (RectTransform)(badge ? badge : tag.button.transform);
            var canvas = tag.GetComponentInParent<Canvas>().rootCanvas;
            var uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var data = new PointerEventData(EventSystem.current) {
                position = RectTransformUtility.WorldToScreenPoint(uiCam, aim.TransformPoint(aim.rect.center))
            };
            var raycasts = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, raycasts);
            var hit = raycasts.Count != 0 ? raycasts[0].gameObject : null;
            // Native uGUI enters every parent of the graphic under the pointer. No OS pointer movement.
            if (hit) for (var t = hit.transform; t; t = t.parent)
                ExecuteEvents.Execute(t.gameObject, data, ExecuteEvents.pointerEnterHandler);
            yield return new WaitForEndOfFrame();
            WriteProofFrame("loss_tag_" + id);
            var tip = GMSkillTip.Instance;
            Note($"R38 tag {id} skulls={province.skulls} selected={GameState.SelectedProvinceId} " +
                $"visible={tag.isActiveAndEnabled} pointer={data.position} raycast={(hit ? hit.name : "-")} " +
                $"dedicatedTip={aim.GetComponentInChildren<GMHoverTip>() != null} " +
                $"tipOpen={(tip && tip.panel && tip.panel.gameObject.activeInHierarchy)}");
            if (province.skulls > 0 && tip && tip.panel && tip.panel.gameObject.activeInHierarchy)
            {
                var corners = new Vector3[4];
                tag.nameLabel.rectTransform.GetWorldCorners(corners);
                Vector2 lo = tip.panel.InverseTransformPoint(corners[0]), hi = tip.panel.InverseTransformPoint(corners[2]);
                if (tip.panel.rect.Overlaps(Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y)))
                { RejectProof("Skull tip covers the province name at " + id); yield break; }
                Note("R38 skull tip clear of province name " + id);
            }
            if (GameState.SelectedProvinceId != id || !tag.isActiveAndEnabled ||
                province.skulls > 0 && (!hit || !hit.transform.IsChildOf(aim) || !tip || !tip.panel ||
                !tip.panel.gameObject.activeInHierarchy || !tip.body.text.Contains("captain")))
            { RejectProof("Missing visible province or skull explanation for " + id); yield break; }
            if (hit) for (var t = hit.transform; t; t = t.parent)
                ExecuteEvents.Execute(t.gameObject, data, ExecuteEvents.pointerExitHandler);
        }
    }
}
#endif
