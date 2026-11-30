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
        // The pause tab bar hosts the read-only rune page.
        if (armoury) armoury.gameObject.SetActive(false);
    }

    void OnEnable() { Wire(); Refresh(); }

    public void Refresh()
    {
        if (sheet) { sheet.Refresh(); GMRuleMarkers.DrawSheet(sheet); }
    }
}
