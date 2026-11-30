using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// A bare IMGUI stand-in used only when the Boot scene has no UI root (the UI agent's GMUIRoot.prefab):
    /// it drives the same GameRequests so the game stays playable and testable. Not a design.
    public class FallbackUI : MonoBehaviour
    {
        List<CardView> cards;
        RunResult result;
        string banner; float bannerUntil;

        void OnEnable()
        {
            GameEvents.LevelUpOffered += c => cards = c;
            GameEvents.RunEnded += r => result = r;
            GameEvents.Banner += (t, s) => { banner = t + "  —  " + s; bannerUntil = Time.unscaledTime + 3f; };
        }

        void OnGUI()
        {
            if (GM.I && GM.I.HasUI) return;
            GUI.color = Color.white;
            var f = GameState.Flow;
            GUILayout.BeginArea(new Rect(20, 20, 520, Screen.height - 40));
            switch (f)
            {
                case FlowState.Title:
                    GUILayout.Label("GRAVEMARCH (Core fallback UI)");
                    if (GUILayout.Button("Begin the march", GUILayout.Height(40))) GameRequests.StartNewGame?.Invoke();
                    break;
                case FlowState.CreateHero:
                {
                    var l = GameState.HeroDraft;
                    bool ch = false;
                    ch |= Slider("Masculine", ref l.masculine01); ch |= Slider("Heavy", ref l.heavy01); ch |= Slider("Muscular", ref l.muscular01);
                    ch |= Step("Head", ref l.head, 12); ch |= Step("Hair", ref l.hair, 11); ch |= Step("Beard", ref l.beard, 11);
                    ch |= Step("Skin", ref l.skinTone, HeroBody.SkinTones.Length); ch |= Step("Hair colour", ref l.hairColour, HeroBody.HairColours.Length);
                    if (ch) GameState.HeroDraftChanged?.Invoke();
                    if (GameState.HeroPreviewRT) GUILayout.Box(GameState.HeroPreviewRT, GUILayout.Width(240), GUILayout.Height(320));
                    if (GUILayout.Button("Confirm", GUILayout.Height(36))) GameRequests.ConfirmHero?.Invoke(l);
                    break;
                }
                case FlowState.ConquestMap:
                    GUILayout.Label("THE REGION");
                    foreach (var p in GameState.Provinces)
                    {
                        GUI.enabled = p.attackable;
                        if (GUILayout.Button($"{p.name}  [{p.domain}, {p.site}]{(p.held ? "  HELD" : "")}{(p.isStronghold ? "  STRONGHOLD" : "")}")) GameRequests.AttackProvince?.Invoke(p.id);
                        GUI.enabled = true;
                    }
                    GUILayout.Label("Ranks: " + string.Join("  ", GameState.Ranks.Select(k => k.Key + " " + k.Value)));
                    break;
                case FlowState.Battle:
                    GUILayout.Label($"HP {GameState.Hp:0}/{GameState.HpMax:0}   Flasks {GameState.Flasks}   Dodges {GameState.DodgeCharges}   Lv {GameState.Level} ({GameState.Xp01:P0})   Kills {GameState.Kills}");
                    GUILayout.Label($"{GameState.ObjectiveText}  {GameState.ObjectiveTimeLeft:0}s   {(GameState.Boss01 >= 0 ? GameState.BossName + " " + GameState.Boss01.ToString("P0") : "")}   fps {GM.I?.fps:0}");
                    GUILayout.Label(string.Join("   ", GameState.Skills.Select(s => $"[{s.key}] {s.name} L{s.level}{(s.cooldown01 > 0 ? " (" + s.cooldown01.ToString("P0") + ")" : "")}")));
                    break;
                case FlowState.LevelUp:
                    GUILayout.Label("CHOOSE");
                    if (cards != null)
                        for (int i = 0; i < cards.Count; i++)
                            if (GUILayout.Button($"{cards[i].title}\n{cards[i].subtitle}\n{cards[i].effect}\n{cards[i].footer}", GUILayout.Height(84))) GameRequests.ChooseCard?.Invoke(i);
                    break;
                case FlowState.Paused:
                    if (GUILayout.Button("Resume")) GameRequests.Resume?.Invoke();
                    if (GUILayout.Button("Quit to title")) GameRequests.QuitToTitle?.Invoke();
                    break;
                case FlowState.Result:
                    if (result != null) GUILayout.Label($"{(result.won ? "VICTORY" : "DEFEAT")}  {result.provinceName}\nLevel {result.level}  Kills {result.kills}  Elites {result.elitesSlain}  Time {result.time:0}s");
                    if (result?.fieldLines != null)
                        foreach (string line in result.fieldLines) GUILayout.Label(line);
                    if (GUILayout.Button("Return to the map", GUILayout.Height(36))) GameRequests.ReturnToMap?.Invoke();
                    break;
            }
            if (Time.unscaledTime < bannerUntil) GUILayout.Label(banner);
            GUILayout.EndArea();
        }

        static bool Slider(string label, ref float v)
        {
            GUILayout.Label(label);
            float n = GUILayout.HorizontalSlider(v, 0f, 1f);
            bool c = !Mathf.Approximately(n, v); v = n; return c;
        }

        static bool Step(string label, ref int v, int count)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}: {v}", GUILayout.Width(140));
            bool c = false;
            if (GUILayout.Button("<", GUILayout.Width(30))) { v = (v - 1 + count) % count; c = true; }
            if (GUILayout.Button(">", GUILayout.Width(30))) { v = (v + 1) % count; c = true; }
            GUILayout.EndHorizontal();
            return c;
        }
    }
}
