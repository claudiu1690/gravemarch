using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GMMenuStyle;
using static GMMenuDressingArt;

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
        RectTransform resultCard, notice, screen, foundSummary;
        RectTransform fly;
        RuneTabArt art;
        GMMenuStyle rewardStyle;
        CanvasGroup noticeOpacity, resultOpacity;
        readonly List<DomainRune> chests = new();
        readonly List<Image> runeShimmers = new();
        readonly Queue<DomainRune> lords = new();
        bool inResult;
        int opened;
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
            if (!result && (inResult || GameState.Flow is FlowState.Title or FlowState.ConquestMap or FlowState.MarchRoute or FlowState.MarchResult) &&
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

        }

        void LateUpdate()
        {
            if (!current) return;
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
            if (foundSummary && foundSummary.gameObject.activeInHierarchy)
                foreach (var shimmer in runeShimmers)
                    shimmer.color = WithAlpha(Gold, NewRuneAlpha());
            if (resultCard && resultCard.gameObject.activeSelf && resultOpacity)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - revealAt) / .36f);
                resultOpacity.alpha = t;
            }
        }

        void Attach(GMUIRoot next)
        {
            current = next;
            screen = resultCard = notice = foundSummary = null;
            fly = null;
            inResult = false;
            ClearResult();
            if (!current || !current.canvas) return;
            art = RuneTabArt.Load();
            rewardStyle = new GMMenuStyle(current);
            sound = current.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            var bank = Resources.Load<GMSoundBank>("GMSoundBank");
            if (bank && bank.mixer) sound.outputAudioMixerGroup = bank.mixer.FindMatchingGroups("UI").FirstOrDefault();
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
            if (old)
            {
                old.gameObject.SetActive(RuneBook.HasUnseen);
                old.GetComponentInChildren<Image>(true).color = WithAlpha(Gold, .70f + .30f * NewRuneAlpha());
                return;
            }
            if (!RuneBook.HasUnseen) return;
            var mark = Node(button, "Unseen rune", 0, 0, 12, 12);
            mark.anchorMin = mark.anchorMax = new Vector2(1, 1);
            mark.anchoredPosition = new Vector2(-16, -8);
            rewardStyle.Dress(mark, Piece.Pip, 0, 0, 12, 12, Gold);
        }

        static float NewRuneAlpha() => .30f + .25f * (1 + Mathf.Sin(Time.unscaledTime * 4f));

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
                return;
            }
            chests.Add(rune);
            if (GameState.Flow != FlowState.Battle) return;
            EnsureResultLayer();
            if (notice) Destroy(notice.gameObject);
            if (fly) Destroy(fly.gameObject);
            notice = Node(screen, "Rune found notice", 1338, 142, 520, 78);
            rewardStyle.Bar(notice, IronTrim);
            foreach (var image in notice.GetComponentsInChildren<Image>()) rewardStyle.Neutralize(image);
            noticeOpacity = notice.gameObject.AddComponent<CanvasGroup>();
            Stone(notice, rune, 18, 6, 65);
            rewardStyle.Dress(notice, Piece.Pip, 94, 33, 12, 12, Gold);
            rewardStyle.Label(notice, "Found: " + rune.Name, 118, 0, 364, 78, CaptionSize);
            fly = Stone(screen, rune, 0, 0, 63);
            chestAt = at;
            noticeAt = Time.unscaledTime;
        }

        void AnimateChest()
        {
            float elapsed = Time.unscaledTime - noticeAt;
            if (elapsed >= 3 || GameState.Flow != FlowState.Battle || RegentEnding.Active)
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
            if (!current || GameState.Flow != FlowState.Result) return;
            NextReward();
            if (GM.ShowingEndingResult && current.result)
            {
                if (foundSummary) foundSummary.gameObject.SetActive(false);
                current.result.SetRegentRunes(chests);
                return;
            }
            if (chests.Count == 0) return;
            var row = current.result ? current.result.RuneFinds : null;
            if (!row) return;
            if (foundSummary) GMConquestUI.Discard(foundSummary);
            row.gameObject.SetActive(true);
            foundSummary = Node(row, "Found runes", 0, 0, 940, 108);
            runeShimmers.Clear();
            rewardStyle.CaptionPip(foundSummary, "RUNES FOUND", 20, 10, 900);
            var finds = chests.GroupBy(rune => rune.Name).ToArray();
            const int columns = 3;
            const float stride = 300, itemHeight = 62;
            row.sizeDelta = new Vector2(940, 58 + itemHeight * Mathf.CeilToInt(finds.Length / (float)columns));
            foundSummary.sizeDelta = row.sizeDelta;
            for (int i = 0; i < finds.Length; i++)
            {
                var rune = finds[i].First();
                float x = 20 + i % columns * stride, y = 48 + i / columns * itemHeight;
                rewardStyle.Dress(foundSummary, Piece.Glow, x - 16, y - 16, 88, 88,
                    WithAlpha(DomainInk(rune.Domain), .18f), finish: Finish.Additive);
                rewardStyle.Socket(foundSummary, x, y, 56, null, IronTrim);
                Stone(foundSummary, rune, x + 7, y + 7, 42);
                if (RuneBook.IsUnseen(rune))
                    runeShimmers.Add(rewardStyle.Dress(foundSummary, Piece.Pip, x + 44, y + 1, 12, 12, Gold));
                string count = finds[i].Count() > 1 ? $" ×{finds[i].Count()}" : "";
                rewardStyle.Label(foundSummary, rune.Name + count, x + 70, y, stride - 82, 56, CaptionSize);
            }
            current.result.LayoutIronResult();
            if (resultCard) resultCard.SetAsLastSibling();
        }

        void NextReward()
        {
            if (lords.Count == 0) return;
            EnsureResultLayer();
            screen.SetAsLastSibling();
            if (resultCard) GMConquestUI.Discard(resultCard);
            var rune = lords.Dequeue();
            resultCard = Node(screen, "Lord's rune reward", 0, 0, 1920, 1080);
            rewardStyle.Shade(resultCard);
            var plate = rewardStyle.DressedWindow(resultCard, "Reward window", new Vector2(1100, 566));
            resultOpacity = plate.gameObject.AddComponent<CanvasGroup>();
            rewardStyle.FrameOrnaments(plate, 72, 410, 257, 410, 257, crest: 96);
            rewardStyle.DressedTitle(plate, "LORD'S RUNE", 54, 25, 300, 76, Piece.Runes);
            rewardStyle.BrassRule(plate, 550, 108, 760, 20);
            var details = rewardStyle.Panel(plate, "Rune reward", 54, 133, 992, 320);
            var bay = rewardStyle.DisplayBay(details, "Lord's rune display", 346, 21, 300, 160,
                new Vector2(310, 190), new Vector2(150, 80)).Rect;
            rewardStyle.Socket(bay, 102, 32, 96, null, DomainInk(rune.Domain));
            Stone(bay, rune, 111, 41, 78);
            rewardStyle.Label(details, rune.Name.ToUpperInvariant(), 36, 193, 920, 52, 34, DomainInk(rune.Domain),
                center: true, heading: true);
            rewardStyle.Label(details, $"Gives {PointsText(rune)}. It is in your rune pouch.", 36, 252, 920, 47, BodySize, center: true);
            rewardStyle.Button(plate, "CONTINUE", 801, 471, 245, ContinueReward, height: 72, primary: true, icon: Piece.Flag);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            opened = Time.frameCount;
            revealAt = Time.unscaledTime;
            sound.pitch = .80f;
            var clip = art.DomainSound(System.Array.IndexOf(Domains, rune.Domain));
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
            if (foundSummary) foundSummary.parent.gameObject.SetActive(false);
            runeShimmers.Clear();
            chests.Clear();
            lords.Clear();
        }

        RectTransform Stone(Transform parent, DomainRune rune, float x, float y, float size)
        {
            var icon = Node(parent, rune.Name, x, y, size, size);
            Picture(icon, art.Stone(System.Array.IndexOf(Domains, rune.Domain)), 0, 0, size, size, StoneTint(rune))
                .material = art.StoneMaterial;
            Picture(icon, GMUIStyle.DomainIcon(rune.Domain), size * .28f, size * .28f, size * .44f, size * .44f,
                new Color(.13f, .08f, .07f, .79f));
            return icon;
        }

    }
}
