using System;
using System.Collections;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class GMMapShots
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("R39 " + message);
    }

    void CheckCaption(string id, string text)
    {
        Require(ui.hits.TryGetValue(id, out var hit) && hit.isActiveAndEnabled &&
            hit.GetComponentsInChildren<TMP_Text>().Any(t => t.text == text), "missing visible " + text);
    }

    IEnumerator ShowRow(string id)
    {
        Require(ui.hits.TryGetValue(id, out var hit), "missing " + id);
        while (!hit.isActiveAndEnabled)
        {
            Require(ui.hits.TryGetValue("battle/Next", out var next) && next.IsInteractable(), "cannot page to " + id);
            yield return InputAt(next.id, click: true);
            ExitPointer(); ui.Sync();
            hit = ui.hits[id];
        }
    }

}
