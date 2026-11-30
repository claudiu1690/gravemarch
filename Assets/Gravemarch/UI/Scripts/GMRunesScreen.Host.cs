using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed partial class GMRunesScreen
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void InstallHost()
    {
        var host = new GameObject("[Runes UI]");
        DontDestroyOnLoad(host);
        host.AddComponent<RuneHost>();
    }

    // Bridges the rune page to the existing generated UI without rebuilding the prefab.
    [DefaultExecutionOrder(-110)]
    sealed class RuneHost : MonoBehaviour
    {
        GMUIRoot current;
        GMRunesScreen pausePage;
        RectTransform tabs, resultCard, notice, screen, foundSummary;
        RectTransform fly;
        RuneTabArt art;
        TMP_FontAsset font;
        CanvasGroup noticeOpacity, resultOpacity;
        readonly List<Image> tabRims = new();
        readonly Dictionary<Transform, bool> hidden = new();
        readonly List<DomainRune> chests = new();
        readonly Queue<DomainRune> lords = new();
        bool paused, inResult;
        int tab, applied = -1, opened;
        float markerCheck, noticeAt = -99, revealAt;
        Vector3 chestAt;
        AudioSource sound;

        void OnEnable()
        {
            RuneBook.Found += Found;
            GameEvents.RunEnded += ShowResult;
        }

        void OnDisable()
        {
            RuneBook.Found -= Found;
            GameEvents.RunEnded -= ShowResult;
        }

        void Update()
        {
            if (GMUIRoot.Instance != current) Attach(GMUIRoot.Instance);
            if (!current) return;
            bool result = GameState.Flow == FlowState.Result;
            if (!result && (inResult || GameState.Flow is FlowState.Title or FlowState.ConquestMap) &&
                (chests.Count > 0 || lords.Count > 0 || (resultCard && resultCard.gameObject.activeSelf)))
                ClearResult();
            inResult = result;
            var key = Keyboard.current;
            var pad = Gamepad.current;
            if (resultCard && resultCard.gameObject.activeSelf && Time.frameCount != opened &&
                ((key != null && (key.enterKey.wasPressedThisFrame || key.spaceKey.wasPressedThisFrame)) ||
                (pad != null && pad.buttonSouth.wasPressedThisFrame)))
            {
                ContinueReward();
                return;
            }

            bool pauseActive = GameState.Flow == FlowState.Paused && current.pause && current.pause.isActiveAndEnabled;
            if (!pauseActive)
            {
                if (paused && pausePage) ResetPause();
                paused = false;
                return;
            }
            if (!paused) { paused = true; SelectTab(0); }
            if (GMDomainLedger.Current) return;

            int next = -1;
            if (key != null)
            {
                if (key.digit1Key.wasPressedThisFrame) next = 0;
                if (key.digit2Key.wasPressedThisFrame) next = 1;
                if (key.digit3Key.wasPressedThisFrame) next = 2;
                if (key.digit4Key.wasPressedThisFrame) next = 3;
            }
            int step = 0;
            if (key != null) step = key.qKey.wasPressedThisFrame ? -1 : key.eKey.wasPressedThisFrame ? 1 : 0;
            if (pad != null && step == 0)
                step = pad.leftShoulder.wasPressedThisFrame ? -1 : pad.rightShoulder.wasPressedThisFrame ? 1 : 0;
            if (step != 0) next = (tab + step + 4) % 4;
            if (next >= 0 && next != tab) SelectTab(next);
        }

        void LateUpdate()
        {
            if (!current) return;
            if (paused && tab != 3)
            {
                LayoutTabs();
                FilterSheet();
            }
            if (current.map && current.map.isActiveAndEnabled && Time.unscaledTime >= markerCheck)
            {
                markerCheck = Time.unscaledTime + .22f;
                MapMark();
            }
            if (screen)
            {
                float height = current.canvas.pixelRect.height;
                float width = current.canvas.pixelRect.width;
                screen.localScale = Vector3.one * (Mathf.Min(height / 1080f, width / 1920f) / current.canvas.scaleFactor);
            }
            if (notice && notice.gameObject.activeSelf) AnimateChest();
            if (resultCard && resultCard.gameObject.activeSelf && resultOpacity)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - revealAt) / .36f);
                resultOpacity.alpha = t;
                var stone = resultCard.Find("Reward stone");
                if (stone) stone.localPosition = new Vector3(0, -20 * (1 - t), 0);
            }
        }

        void Attach(GMUIRoot next)
        {
            if (current && current.pause) ResetPause();
            current = next;
            pausePage = null;
            tabs = screen = resultCard = notice = foundSummary = null;
            fly = null;
            paused = inResult = false;
            tabRims.Clear();
            hidden.Clear();
            ClearResult();
            if (!current || !current.canvas) return;
            art = RuneTabArt.Load();
            font = current.runeArt?.body;
            if (!font && current.pause && current.pause.resume)
                font = current.pause.resume.GetComponentInChildren<TMP_Text>(true)?.font;
            sound = current.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            var bank = Resources.Load<GMSoundBank>("GMSoundBank");
            if (bank && bank.mixer) sound.outputAudioMixerGroup = bank.mixer.FindMatchingGroups("UI").FirstOrDefault();
            if (!current.pause) return;
            if (current.pause.armoury) current.pause.armoury.gameObject.SetActive(false);
            pausePage = Create(current, current.pause.transform, true, QueueResume, SelectTab);
            tabs = Node(current.pause.transform, "Pause tabs", 0, 0, 925, 51);
            tabs.anchorMin = tabs.anchorMax = tabs.pivot = new Vector2(.5f, 1);
            for (int i = 0; i < PauseTabs.Length; i++)
            {
                int index = i;
                var item = pausePage.BuildButton(tabs, PauseTabs[i], 230 * i, 0, 215, 49, () => SelectTab(index));
                tabRims.Add(item.GetChild(2).GetComponent<Image>());
            }
        }

        void QueueResume()
        {
            SelectTab(0);
            GameRequests.Resume?.Invoke();
        }

        void SelectTab(int next)
        {
            if (!pausePage || !tabs) return;
            if (GMDomainLedger.Current) GMDomainLedger.Current.Close();
            if (current.skillTip) current.skillTip.Hide();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            tab = next;
            bool runes = next == 3;
            RestoreSheet();
            if (current.pause.sheet) current.pause.sheet.gameObject.SetActive(!runes);
            var menu = current.pause.transform.Find("Panel_Menu");
            if (menu) menu.gameObject.SetActive(!runes);
            tabs.gameObject.SetActive(!runes);
            pausePage.gameObject.SetActive(runes);
            GMBattleHud.OverlayOpen = runes;
            if (current.battle && runes)
                foreach (var socket in current.battle.slots) if (socket) socket.SetHighlight(false);
            for (int i = 0; i < tabRims.Count; i++) tabRims[i].color = i == tab ? GMUIStyle.Gold : Bronze;
        }

        void ResetPause()
        {
            if (pausePage) pausePage.gameObject.SetActive(false);
            RestoreSheet();
            if (!current.pause) return;
            var menu = current.pause.transform.Find("Panel_Menu");
            if (menu) menu.gameObject.SetActive(true);
            if (current.pause.sheet) current.pause.sheet.gameObject.SetActive(true);
            if (tabs) tabs.gameObject.SetActive(false);
            if (!current.RunesOpen) GMBattleHud.OverlayOpen = false;
        }

        void LayoutTabs()
        {
            if (!tabs || !current.canvas) return;
            float height = current.canvas.pixelRect.height;
            float width = current.canvas.pixelRect.width;
            float scale = Mathf.Min(height / 1080f, width / 1920f) / current.canvas.scaleFactor;
            tabs.localScale = Vector3.one * scale;
            tabs.anchoredPosition = new Vector2(200, -18) * scale;
        }

        void RestoreSheet()
        {
            foreach (var entry in hidden) if (entry.Key) entry.Key.gameObject.SetActive(entry.Value);
            hidden.Clear();
            applied = -1;
        }

        void FilterSheet()
        {
            var sheet = current.pause.sheet;
            if (!sheet || !sheet.rootB) return;
            // The old Build Sheet hosts all three groups. Keep the original stats, skill hovers
            // and live Domain bars in their own tabs.
            if (applied != tab)
            {
                RestoreSheet();
                applied = tab;
            }
            foreach (Transform child in sheet.rootB.transform)
            {
                var rect = child as RectTransform;
                if (!rect) continue;
                string name = child.name;
                int section = name.Contains("DOMAIN") || name.StartsWith("Medal_") || name == "Domain bonuses" ? 2 :
                    rect.anchoredPosition.x >= 950 ? 0 : 1;
                if (section == tab || !child.gameObject.activeSelf) continue;
                hidden[child] = true;
                child.gameObject.SetActive(false);
            }
        }

        void MapMark()
        {
            foreach (var hit in current.map.GetComponentsInChildren<GMMapHit>(true))
                if (hit.id == "runes") Mark((RectTransform)hit.transform);
            if (current.map.armouryButton) Mark((RectTransform)current.map.armouryButton.transform);
        }

        void Mark(RectTransform button)
        {
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label && label.text != "RUNES (G)") label.text = "RUNES (G)";
            var old = button.Find("Unseen rune");
            if (old) { old.gameObject.SetActive(RuneBook.HasUnseen); return; }
            if (!RuneBook.HasUnseen) return;
            var mark = Node(button, "Unseen rune", 0, 0, 22, 22);
            mark.anchorMin = mark.anchorMax = new Vector2(1, 1);
            mark.anchoredPosition = new Vector2(-34, -8);
            Layer(mark, art.pip, Bronze).preserveAspect = true;
        }

        void EnsureResultLayer()
        {
            if (screen) return;
            screen = Node(current.canvas.transform, "Rune finds", 0, 0, 1920, 1080);
            screen.anchorMin = screen.anchorMax = screen.pivot = new Vector2(.5f, .5f);
            screen.anchoredPosition = Vector2.zero;
        }

        void Found(DomainRune rune, bool lord, Vector3 at)
        {
            if (!current) Attach(GMUIRoot.Instance);
            if (!current) return;
            if (lord)
            {
                lords.Enqueue(rune);
                if (!resultCard || !resultCard.gameObject.activeSelf) NextReward();
                return;
            }
            chests.Add(rune);
            if (GameState.Flow != FlowState.Battle) return;
            EnsureResultLayer();
            if (notice) Destroy(notice.gameObject);
            if (fly) Destroy(fly.gameObject);
            notice = OwnedPlate(screen, "Rune found notice", 1338, 142, 520, 78);
            noticeOpacity = notice.gameObject.AddComponent<CanvasGroup>();
            Stone(notice, rune, 18, 6, 65);
            Text(notice, "Found: " + rune.Name, 96, 0, 400, 78, BodySize);
            fly = Stone(screen, rune, 0, 0, 63);
            chestAt = at;
            noticeAt = Time.unscaledTime;
        }

        void AnimateChest()
        {
            float elapsed = Time.unscaledTime - noticeAt;
            if (elapsed >= 3 || GameState.Flow != FlowState.Battle)
            {
                notice.gameObject.SetActive(false);
                if (fly) fly.gameObject.SetActive(false);
                return;
            }
            noticeOpacity.alpha = Mathf.Clamp01(elapsed / .15f) * Mathf.Clamp01((3 - elapsed) / .27f);
            if (!fly) return;
            float t = Mathf.Clamp01(elapsed / .65f);
            fly.gameObject.SetActive(t < 1);
            var camera = GM.I ? GM.I.cam : Camera.main;
            if (!camera || !Hero.I || t >= 1) return;
            var hero = Hero.I.transform.position + Vector3.up;
            var source = chestAt == Vector3.zero ? hero - Hero.I.transform.forward : chestAt;
            var world = Vector3.Lerp(source, hero, t) + Vector3.up * (1.4f * Mathf.Sin(t * Mathf.PI));
            var xy = camera.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(screen, xy, null, out var p);
            fly.anchoredPosition = p + new Vector2(960 - 31, -540 + 31);
            fly.localScale = Vector3.one * Mathf.Lerp(1, .5f, t);
        }

        void ShowResult(RunResult _)
        {
            if (!current || chests.Count == 0 || GameState.Flow != FlowState.Result) return;
            EnsureResultLayer();
            if (foundSummary) Destroy(foundSummary.gameObject);
            float h = 39 + 34 * chests.Count;
            foundSummary = OwnedPlate(screen, "Runes found this battle", 1323, 849 - h, 534, h);
            Text(foundSummary, string.Join("\n", chests.Select(rune => "Found: " + rune.Name)), 20, 10, 494, h - 16, BodySize);
            if (resultCard) resultCard.SetAsLastSibling();
        }

        void NextReward()
        {
            if (lords.Count == 0) return;
            EnsureResultLayer();
            screen.SetAsLastSibling();
            if (resultCard) Destroy(resultCard.gameObject);
            var rune = lords.Dequeue();
            resultCard = Node(screen, "Lord's rune reward", 0, 0, 1920, 1080);
            var shade = Layer(resultCard, art.vignette, new Color(.06f, .02f, .01f, .94f));
            shade.raycastTarget = true;
            var plate = OwnedPlate(resultCard, "Reward plate", 636, 291, 648, 491);
            resultOpacity = plate.gameObject.AddComponent<CanvasGroup>();
            var stone = Node(resultCard, "Reward stone", 0, 0, 0, 0);
            Stone(stone, rune, 877, 320, 166);
            Text(plate, rune.Name.ToUpperInvariant(), 24, 197, 600, 48, 39, true);
            Text(plate, $"Gives {PointsText(rune)}.\nIt is in your rune pouch.", 30, 250, 588, 80, BodySize, true);
            var button = OwnedPlate(plate, "Continue", 197, 360, 254, 62);
            Text(button, "CONTINUE", 0, 0, 254, 62, BodySize, true);
            var background = button.gameObject.AddComponent<Image>();
            background.color = Color.clear;
            var continueButton = button.gameObject.AddComponent<Button>();
            continueButton.targetGraphic = button.GetChild(2).GetComponent<Image>();
            continueButton.navigation = new Navigation { mode = Navigation.Mode.None };
            continueButton.onClick.AddListener(ContinueReward);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            opened = Time.frameCount;
            revealAt = Time.unscaledTime;
            sound.pitch = .80f;
            var clip = art.domains[System.Array.IndexOf(Domains, rune.Domain)];
            if (clip) sound.PlayOneShot(clip, .57f);
        }

        void ContinueReward()
        {
            if (!resultCard || !resultCard.gameObject.activeSelf) return;
            resultCard.gameObject.SetActive(false);
            if (lords.Count > 0) NextReward();
            else if (current.result && current.result.returnToMap && current.result.returnToMap.isActiveAndEnabled &&
                (!current.spoils || !current.spoils.isActiveAndEnabled))
                current.result.returnToMap.Select();
        }

        void ClearResult()
        {
            if (resultCard) resultCard.gameObject.SetActive(false);
            if (foundSummary) foundSummary.gameObject.SetActive(false);
            chests.Clear();
            lords.Clear();
        }

        RectTransform OwnedPlate(Transform parent, string name, float x, float y, float w, float h)
        {
            var node = Node(parent, name, x, y, w, h);
            Layer(node, art.plateBack, Oak, true);
            Layer(node, art.grain, new Color(.85f, .59f, .33f, .24f));
            Layer(node, art.plate, Bronze, true);
            return node;
        }

        RectTransform Stone(Transform parent, DomainRune rune, float x, float y, float size)
        {
            var icon = Node(parent, rune.Name, x, y, size, size);
            Picture(icon, art.stones[System.Array.IndexOf(Domains, rune.Domain)], 0, 0, size, size, StoneTint(rune))
                .material = art.StoneMaterial;
            Picture(icon, GMUIStyle.DomainIcon(rune.Domain), size * .28f, size * .28f, size * .44f, size * .44f,
                new Color(.13f, .08f, .07f, .79f));
            return icon;
        }

        void Text(Transform parent, string value, float x, float y, float w, float h, float size, bool centered = false)
        {
            var rect = Node(parent, "Label", x, y, w, h);
            var label = GMDomainLedger.Label(rect, font, size, GMUIStyle.Parchment, value);
            if (centered) label.alignment = TextAlignmentOptions.Center;
        }
    }
}
