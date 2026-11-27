using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using UnityEngine;

// Player fixture for the Map lane before the Plan merge. No saved or scene objects.
[DefaultExecutionOrder(-100)]
public sealed class GMMapFake : MonoBehaviour
{
#if GM_DEBUG || UNITY_EDITOR
    internal static readonly bool Requested = Array.Exists(Environment.GetCommandLineArgs(),
        arg => string.Equals(arg, "-mapfake", StringComparison.OrdinalIgnoreCase));
#else
    internal static bool Requested => false;
#endif
    static readonly (string name, string line)[] armies =
    {
        ("The Muster", "The usual dead: soldiers, runners, a captain."),
        ("The Flood", "A flood of Risen Soldiers. Nothing else."),
        ("The Rangers", "Few bodies. Many Grave Rangers."),
        ("The Guard", "Grave Behemoths under two Bone Captains.")
    };
    static readonly (string name, string line)[] events =
    {
        ("Second Surge", "The dead surge twice."),
        ("Runner Packs", "Packs of Grave Runners."),
        ("Captain's Guard", "The captain brings his guard."),
        ("Restless Shrine", "A third shrine wakes.")
    };
    const string pay = " Pays +50% Grave-iron from this battle.";
    readonly Dictionary<string, List<string>> choices = new();
    Campaign campaign;
    List<ProvinceView> published;
    int battleNumber;

    void Update()
    {
        if (!Requested || GameState.Flow != FlowState.ConquestMap || GM.I?.campaign == null) return;
        if (campaign != GM.I.campaign)
        {
            campaign = GM.I.campaign;
            choices.Clear();
            published = null;
        }
        GameRequests.ChooseRisks ??= Choose;
        var views = GameState.Provinces;
        int battle = campaign.taken + 1;
        if (views == null || (views == published && battleNumber == battle)) return;
        battleNumber = battle;
        int index = 0;
        foreach (var p in views.OrderBy(p => p.id, StringComparer.Ordinal))
        {
            bool shown = battle >= 3 && p.kind != "Home";
            int army = p.id == "cold_harrow" ? 3 : index % armies.Length;
            if (p.id == "blackfen" || p.kind == "Lord" || p.isStronghold || p.battle == "Arena") army = 0;
            (p.army, p.armyLine) = shown ? armies[army] : ("", "");
            (p.eventName, p.eventLine) = shown && p.id != "blackfen" ?
                events[p.id == "cold_harrow" ? 0 : index % events.Length] : ("", "");
            bool offers = battle >= 6 && p.attackable && !p.held && !p.isStronghold && p.battle == "Hold";
            p.risks = offers ? new() { "No Shrine", "Two Captains" } : new();
            p.riskLines = offers ? new() { "No shrine wakes here." + pay, "Two more captains rise." + pay } : new();
            if (GameRequests.ChooseRisks == Choose)
                p.risksTaken = offers && choices.TryGetValue(p.id, out var list) ? new(list) : new();
            index++;
        }
        // An already visible card must also see the first fixture publication.
        GameState.Provinces = published = new List<ProvinceView>(views);
    }

    void Choose(List<string> names)
    {
        if (GameRequests.ChooseRisks != Choose) return;
        var p = GameState.Provinces?.Find(view => view.id == GameState.SelectedProvinceId);
        if (p == null || !p.attackable || p.held) return;
        p.risksTaken = p.risks.Where(risk => names?.Contains(risk) == true).ToList();
        choices[p.id] = new(p.risksTaken);
    }

    void OnDestroy()
    {
        GameRequests.ChooseRisks -= Choose;
    }
}
