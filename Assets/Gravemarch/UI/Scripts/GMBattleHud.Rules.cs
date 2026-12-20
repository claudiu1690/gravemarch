using Gravemarch.Core;
using UnityEngine;

/// Deeds + Setups A8: the rule setups on the battle HUD. The Penitent has no flask, so the War Belt's flask (its glass,
/// charge pips and key) is hidden for the whole march; nothing is drawn in its place (no text, no key). The Lone Hand's
/// three skill sockets are handled in Refresh (sockets past Build.Slots are hidden).
public partial class GMBattleHud
{
    /// Every frame (cheap: activeSelf checks only), so a HUD rebuilt or re-skinned mid-march stays right.
    void RefreshFlaskShown()
    {
        bool flask = !Setups.PenitentOn;
        // The flask's node holds the glass, the fill, the charge pips and the key plate (GMUIBuilderBattle "Flask").
        // A HUD whose fill sits elsewhere hides only the fill (never a bigger parent such as the belt's frame).
        var root = flaskFill ? flaskFill.transform.parent : null;
        if (root && !root.name.Contains("Flask")) root = flaskFill.transform;
        if (root && root.gameObject.activeSelf != flask) root.gameObject.SetActive(flask);
        // Older HUDs: anything of the flask that sits outside that node.
        foreach (var pip in flaskPips)
            if (pip && (!root || !pip.transform.IsChildOf(root)) && pip.gameObject.activeSelf != flask) pip.gameObject.SetActive(flask);
        if (flaskKey && (!root || !flaskKey.transform.IsChildOf(root)) && flaskKey.gameObject.activeSelf != flask)
            flaskKey.gameObject.SetActive(flask);
        if (flaskLabel && (!root || !flaskLabel.transform.IsChildOf(root)) && flaskLabel.gameObject.activeSelf != flask)
            flaskLabel.gameObject.SetActive(flask);
    }
}
