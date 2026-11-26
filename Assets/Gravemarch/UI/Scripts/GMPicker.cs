using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: a "previous / value / next" picker used on the Create Hero screen.
public class GMPicker : MonoBehaviour
{
    public Button prev, next;
    public TMP_Text valueLabel, nameLabel;
    public Image swatch;
    [NonSerialized] public int value, count = 1;
    [NonSerialized] public Color[] swatches;
    public Action<int> Changed;
    bool wired;

    public void Wire()
    {
        if (wired) return;
        wired = true;
        if (prev) prev.onClick.AddListener(() => Step(-1));
        if (next) next.onClick.AddListener(() => Step(1));
    }

    public void Step(int d)
    {
        int n = Mathf.Max(1, count);
        value = ((value + d) % n + n) % n;
        Show();
        Changed?.Invoke(value);
    }

    public void Show()
    {
        int n = Mathf.Max(1, count);
        value = Mathf.Clamp(value, 0, n - 1);
        if (valueLabel) valueLabel.text = (value + 1) + " of " + n;
        if (swatch)
        {
            bool has = swatches != null && value < swatches.Length;
            swatch.gameObject.SetActive(has);
            if (has) swatch.color = swatches[value];
        }
    }
}
