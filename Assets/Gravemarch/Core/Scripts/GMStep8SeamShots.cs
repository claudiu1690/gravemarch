// Owner: Core A. Opt-in player proof, also compiles against the unmodified round 40 API.
#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed class GMStep8SeamShots : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            string output = GMMapUi.Argument("-seamshots");
            if (output == null) return;
            if (!AutoPilot.Requested() || !GMMapShots.Isolated(output) || !GMMapShots.Isolated(GMMapUi.Argument("-savedir")))
            {
                Debug.LogError("[SeamShots] Supply -autotest, -seamshots and a copy-local -savedir.");
                Application.Quit(2);
                return;
            }
            var go = new GameObject("Step eight player shots");
            DontDestroyOnLoad(go);
            go.AddComponent<GMStep8SeamShots>().output = Directory.CreateDirectory(output).FullName;
        }

        string output;
        float deadline;
        void Awake() => deadline = Time.realtimeSinceStartup + 180f;
        void Update()
        {
            if (Time.realtimeSinceStartup < deadline) return;
            enabled = false;
            Debug.LogError("[SeamShots] Timed out in " + GameState.Flow);
            Application.Quit(2);
        }

        IEnumerator Start()
        {
            // Let the stock bot create the same seeded conquest in both players.
            while (GameState.Flow != FlowState.ConquestMap || GM.I.LoadingScene || !GMUIRoot.Instance.map.conquest) yield return null;
            AutoPilot.I.StopAllCoroutines();
            var screen = GMUIRoot.Instance.map;
            var fallback = screen.armouryButton.GetComponentsInChildren<TMPro.TMP_Text>(true)
                .First(t => t.name == "Label_Button");
            Debug.Log("[SeamShots] fallback map button=" + fallback.text);
            var map = screen.conquest;
            while (!map.hits.ContainsKey("armoury")) yield return null;
            yield return new WaitForSecondsRealtime(.6f);
            yield return Photo("map");
            map.Enter(map.hits["armoury"], true);
            map.ShowTip(map.hits["armoury"]);
            yield return Photo("tooltip");
            map.RemoveTip();
            if (GMMapUi.Option != MapUiOption.B)
            {
                Complete();
                yield break;
            }
            string province = GameState.Provinces.First(p => p.attackable && p.id == "cold_harrow").id;
            GameRequests.SelectProvince.Invoke(province);
            GameRequests.AttackProvince.Invoke(province);
            while (GameState.Flow != FlowState.Battle || GM.I.LoadingScene) yield return null;
            GameRequests.Pause.Invoke();
            yield return new WaitForSecondsRealtime(.5f);
            yield return Photo("pause");

            // Exhibit production card views. Only the detached build receives the demonstration picks.
            var b = new Build();
            var rng = new System.Random(8037);
            var cards = new List<CardView>();
            var labels = new HashSet<string>();
            void Keep(Offer o)
            {
                if (labels.Add(o.view.cardId ?? o.view.title + "/" + o.view.subtitle)) cards.Add(o.view);
            }
            var domains = Build.AllowedDomains;
            var points = Stats.Points;
            Build.AllowedDomains = BuildData.Domains;
            Stats.Points = BuildData.Domains.ToDictionary(d => d, _ => 1);
            try
            {
                // Show the attack fork as a full hand, then the side cards as they unlock.
                for (int i = 0; i < 24; i++)
                {
                    var fork = b.RollOffers(rng, only: CardKind.Fork);
                    if (fork[0].kind == CardKind.Fork)
                    {
                        yield return Pages("attack_fork", fork.Select(x => x.view).ToList());
                        b.Apply(fork[0]);
                        continue;
                    }
                    var o = b.RollOffers(rng, only: CardKind.Side).FirstOrDefault(x => x.skill == b.attack.def)
                        ?? b.RollOffers(rng, only: CardKind.Mastery).FirstOrDefault(x => x.skill == b.attack.def)
                        ?? b.RollOffers(rng, only: CardKind.Evolution).FirstOrDefault(x => x.skill == b.attack.def)
                        ?? b.RollOffers(rng, only: CardKind.SkillLevel).FirstOrDefault(x => x.skill == b.attack.def);
                    if (o == null) break;
                    Keep(o); b.Apply(o);
                }
                if (cards.Count > 0) yield return Pages("attack", cards);
                cards.Clear();
                foreach (var o in b.RollOffers(rng, count: BuildData.Skills.Count, only: CardKind.NewSkill)) Keep(o);
                yield return Pages("skills", cards.OrderBy(c => c.title, StringComparer.Ordinal).ToList());
                b.level = 5; // Show all eligible passives in the detached deal, including Fervour.
                var fervour = b.RollOffers(rng, count: SkillTracks.Passives.Count, only: CardKind.Passive)
                    .Single(o => o.passive.id == "fervour");
                yield return Pages("fervour", new List<CardView> { fervour.view });
            }
            finally { Build.AllowedDomains = domains; Stats.Points = points; }
            Complete();
        }

        void Complete()
        {
            Debug.Log("[SeamShots] PASS " + Screen.width + "x" + Screen.height);
            Application.Quit(0);
        }

        IEnumerator Pages(string group, List<CardView> cards)
        {
            for (int i = 0; i < cards.Count; i += 3)
            {
                GM.I.OfferChoice(cards.GetRange(i, Mathf.Min(3, cards.Count - i)), _ => { });
                yield return new WaitForSecondsRealtime(.8f);
                yield return Photo($"{group}_{i / 3 + 1:00}");
                GameRequests.ChooseCard.Invoke(0);
            }
        }

        IEnumerator Photo(string name)
        {
            yield return new WaitForEndOfFrame();
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(output, name + ".png"), frame.EncodeToPNG()); }
            finally { Destroy(frame); }
        }
    }
}
#endif
