using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: the pause screen: the Paused menu (Resume, Options, Quit to Title) and the Build Sheet
/// (round 17c: GMBuildSheet, layout B "Marshal's Ledger").
public class GMPauseScreen : MonoBehaviour
{
    public Button resume, options, quitToTitle, armoury;
    public GMUIRoot root;
    public GMBuildSheet sheet;
    /// The contract has no keystone list yet. Core can set this to supply the names (GameState.Keystones is read first).
    public static Func<List<string>> Keystones;
    bool wired;

    public void Wire()
    {
        if (wired) return;
        wired = true;
        if (resume) resume.onClick.AddListener(() => GameRequests.Resume?.Invoke());
        if (options) options.onClick.AddListener(() => root.OpenOptions());
        if (quitToTitle) quitToTitle.onClick.AddListener(() => GameRequests.QuitToTitle?.Invoke());
        if (armoury) armoury.onClick.AddListener(() => root.OpenArmoury(GameState.GearLocked));   // round 22: usable whenever Core allows it
    }

    // round 22: gear can change in the battle pause; the Build Sheet follows at once (the event, and a check on the worn list)
    void OnEnable() { Wire(); GameEvents.GearChanged += Refresh; Refresh(); }
    void OnDisable() { GameEvents.GearChanged -= Refresh; }
    string wornSig = "";
    void Update()
    {
        var sig = "";
        if (GameState.GearWorn != null) foreach (var v in GameState.GearWorn) sig += (v != null ? v.uid + v.rarity : "-") + ",";
        if (GameState.HeroStats != null) sig += GameState.HeroStats.Count > 1 ? GameState.HeroStats[1].now : "";
        if (sig != wornSig) { wornSig = sig; if (GMSkillTip.Instance) GMSkillTip.Instance.Hide(); Refresh(); }   // an open hover shows old numbers
    }

    public void Refresh()
    {
        if (sheet) { sheet.Refresh(); GMRuleMarkers.DrawSheet(sheet); }
    }
}
