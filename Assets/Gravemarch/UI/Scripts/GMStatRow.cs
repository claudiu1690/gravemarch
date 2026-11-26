using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: a "label ... value" row, with an optional bar (used on the result screen).
public class GMStatRow : MonoBehaviour
{
    public TMP_Text label, value;
    public Image bar;

    public void Set(string l, string v, float bar01 = -1f)
    {
        gameObject.SetActive(true);
        if (label) label.text = l;
        if (value) value.text = v;
        if (bar) { bar.gameObject.SetActive(bar01 >= 0f); bar.fillAmount = Mathf.Clamp01(bar01); }
    }
}
