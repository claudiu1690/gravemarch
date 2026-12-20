using Gravemarch.Core;
using UnityEngine;
using UnityEngine.UI;

/// Deeds + Setups A4: the Bone setups' bones held, as small pips sitting on the life bar's right end. Owned HUD art only:
/// each pip is the flask pips' socket (Objective_Active underlay) holding the Bone Domain's broken-bones glyph, ivory.
/// Only the bones held are drawn: no empty sockets, no number, no key (how many can be held stays off screen).
public partial class GMBattleHud
{
    const float BonePipSize = 56f, BonePipGap = 6f;
    RectTransform boneRow;
    Image[] bonePips = new Image[0];
    int shownBones = -1;

    void RefreshBones()
    {
        int bones = Setups.BoneOn ? Mathf.Clamp(Setups.Bones, 0, Setups.BoneMax) : 0;
        if (bones == shownBones) return;
        if (bones > 0 && !boneRow && !BuildBoneRow()) return;
        shownBones = bones;
        if (!boneRow) return;
        if (boneRow.gameObject.activeSelf != bones > 0) boneRow.gameObject.SetActive(bones > 0);
        for (int i = 0; i < bonePips.Length; i++)
        {
            var socket = bonePips[i] ? bonePips[i].transform.parent.gameObject : null;
            if (socket && socket.activeSelf != i < bones) socket.SetActive(i < bones);
        }
    }

    /// The pip row over the life bar's right end (right-aligned, growing leftward). False when the HUD has no life bar.
    bool BuildBoneRow()
    {
        RectTransform bar = healthLabel && healthLabel.transform.parent is RectTransform labelParent ? labelParent
            : healthFill ? healthFill.rectTransform.parent as RectTransform
            : healthSlider ? (RectTransform)healthSlider.transform : null;
        if (!bar) return false;

        // The flask pips' socket sprite and colour (owned Dark Fantasy HUD art), else the glyph alone.
        Image flaskSocket = flaskPips.Length > 0 && flaskPips[0] ? flaskPips[0].transform.parent.GetComponent<Image>() : null;
        var glyph = GMUIStyle.DomainIcon(Domain.Bone);

        boneRow = (RectTransform)new GameObject("Bone pips", typeof(RectTransform)).transform;
        boneRow.gameObject.layer = bar.gameObject.layer;
        boneRow.SetParent(bar, false);
        boneRow.anchorMin = boneRow.anchorMax = new Vector2(1f, 1f);
        boneRow.pivot = new Vector2(1f, 0f);
        boneRow.anchoredPosition = new Vector2(-14f, 8f);
        boneRow.sizeDelta = new Vector2(Setups.BoneMax * (BonePipSize + BonePipGap), BonePipSize);
        var layout = boneRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleRight;
        layout.spacing = BonePipGap;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        bonePips = new Image[Setups.BoneMax];
        for (int i = 0; i < bonePips.Length; i++)
        {
            var socket = new GameObject("Bone_" + i, typeof(RectTransform)).AddComponent<Image>();
            socket.gameObject.layer = boneRow.gameObject.layer;
            socket.transform.SetParent(boneRow, false);
            socket.rectTransform.sizeDelta = new Vector2(BonePipSize, BonePipSize);
            socket.raycastTarget = false;
            socket.sprite = flaskSocket ? flaskSocket.sprite : null;
            socket.color = flaskSocket ? flaskSocket.color : new Color(0f, 0f, 0f, 0f);
            socket.preserveAspect = true;

            var pip = new GameObject("Bone", typeof(RectTransform)).AddComponent<Image>();
            pip.gameObject.layer = boneRow.gameObject.layer;
            pip.transform.SetParent(socket.transform, false);
            var rect = pip.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(7f, 7f);
            rect.offsetMax = new Vector2(-7f, -7f);
            pip.sprite = glyph;
            pip.color = GMUITheme.Bone;
            pip.preserveAspect = true;
            pip.raycastTarget = false;
            pip.enabled = glyph;
            bonePips[i] = pip;
            socket.gameObject.SetActive(false);
        }
        boneRow.gameObject.SetActive(false);
        return true;
    }
}
