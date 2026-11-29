using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// A picture-free item card. Height follows the actual text, including wrapped relic signatures.
public sealed class GMItemTip : GMItemCard
{
    public TMP_Text heading, domainLabel, foot;
    public Image domainIcon;
    public Sprite hudCandidate;
    public const float Width = 590f;
    public RectTransform Rect => (RectTransform)transform;

    static float TextBlock(TMP_Text label, string words, float x, float y, float width, float minimum)
    {
        label.text = words;
        label.gameObject.SetActive(!string.IsNullOrEmpty(words));
        if (!label.gameObject.activeSelf) return y;
        float height = Mathf.Max(minimum, Mathf.Ceil(label.GetPreferredValues(words, width, Mathf.Infinity).y) + 6);
        TL(label.rectTransform, x, y, width, height);
        return y + height;
    }

    public void Show(string title, GMGearItem item, GMGearItem compare = null, bool after = false, bool choose = false)
    {
        gameObject.SetActive(true);
        Item = item;
        int rarity = item == null ? 0 : item.rarity + (after ? 1 : 0);
        float y = TextBlock(heading, title, 32, 24, 526, 46);
        nameLabel.color = GMGear.RarityColor(rarity);
        y = TextBlock(nameLabel, item?.name, 32, y, 526, 62);
        y = TextBlock(subLabel, item == null ? null : GMGear.RarityName(rarity) + " " +
            GMGear.SlotName(item.slot).ToLowerInvariant(), 32, y, 526, 46);
        y = TextBlock(typeLabel, item?.typeLine, 32, y, 526, 44);

        var lines = after ? item.temperLines ?? item.lines : item?.lines;
        bool domain = item != null && item.hasDomain;
        domainIcon.enabled = domain;
        string domainWords = null;
        if (domain)
        {
            string name = GMUIStyle.DomainName(item.domain);
            var points = lines.Find(row => row.label == item.domain + " points");
            domainWords = (points != null ? points.now + " " : "") + name;
            var ink = item.domain == Domain.Blood ? (Color)new Color32(0xBB, 0x68, 0x7E, 255) : GMUIStyle.DomainColor(item.domain);
            domainLabel.color = domainIcon.color = ink;
            domainIcon.sprite = GMUIStyle.DomainIcon(item.domain);
            TL(domainIcon.rectTransform, 32, y + 5, 36, 36);
        }
        y = TextBlock(domainLabel, domainWords, 82, y, 474, 46);
        divider.enabled = item != null;
        TL(divider.rectTransform, 32, y + 4, 526, 18);
        if (item != null) y += 30;
        Lines(lines ?? new List<GMStatLine>(), compare, y);
        y += RowsHeight;
        bool relic = item != null && item.relic && !string.IsNullOrEmpty(item.signature);
        relicBox.gameObject.SetActive(relic);
        if (relic)
        {
            string signature = item.signature;
            if (after && Gravemarch.Core.Gear.Find(item.id) is Gravemarch.Core.Gear.Piece piece)
                signature = Gravemarch.Core.Gear.View(new Gravemarch.Core.Gear.Piece
                    { id = piece.id, uid = piece.uid, rarity = rarity, source = piece.source }).signature;
            float h = TextBlock(relicText, signature, 18, 48, 488, 48) + 14;
            TL(relicBox.rectTransform, 32, y + 6, 526, h);
            y += h + 16;
        }
        bool better = item != null && item.better && choose && !after;
        betterMark.gameObject.SetActive(better);
        if (better) TL(betterMark.rectTransform, 32, y + 4, 156, 46);
        y = TextBlock(foot, choose && item != null ? "Click to choose" : null, 200, y, 358, 54);
        Rect.sizeDelta = new Vector2(Width, y + 24);
    }

    // The layer is full-screen. Work in its own canvas units for either resolution.
    public static void Place(RectTransform layer, RectTransform box, GMItemTip first, GMItemTip second, Vector2 pointer)
    {
        const float gap = 16;
        // Bounds of the hit rect only (its children can include a glow or a socket caption).
        var center = (Vector2)layer.InverseTransformPoint(box.TransformPoint(box.rect.center));
        float w = Width + (second ? Width + gap : 0);
        float h = Mathf.Max(first.Rect.rect.height, second ? second.Rect.rect.height : 0);
        Rect screen = layer.rect;
        Vector2 origin = Origin(screen, new Rect(center - box.rect.size * .5f, box.rect.size), new Vector2(w, h), pointer);
        first.Rect.anchoredPosition = origin - new Vector2(screen.xMin, screen.yMax);
        if (second) second.Rect.anchoredPosition = first.Rect.anchoredPosition + Vector2.right * (Width + gap);
    }

    internal static Vector2 Origin(Rect screen, Rect box, Vector2 size, Vector2 mouse)
    {
        const float gap = 16, margin = 12;
        float minX = screen.xMin + margin, maxX = screen.xMax - margin - size.x;
        float minY = screen.yMin + margin + size.y, maxY = screen.yMax - margin;
        float right = box.xMax + gap, left = box.xMin - gap - size.x;
        float x = right <= maxX ? right : left;
        float y = Mathf.Clamp(box.yMax, minY, maxY);
        var preferred = new Vector2(x, y);
        if (!new Rect(x, y - size.y, size.x, size.y).Contains(mouse)) return preferred;

        // While a preview is pinned the mouse can travel onto either card. Choose the
        // nearest position which clears both the anchor and the mouse, inside the canvas.
        Vector2 best = preferred;
        float distance = float.PositiveInfinity;
        void Consider(float xx, float yy)
        {
            var pos = new Vector2(Mathf.Clamp(xx, minX, maxX), Mathf.Clamp(yy, minY, maxY));
            var r = new Rect(pos.x, pos.y - size.y, size.x, size.y);
            float d = (pos - preferred).sqrMagnitude;
            if (!r.Overlaps(box) && !r.Contains(mouse) && d < distance) { best = pos; distance = d; }
        }
        Consider(left, y); Consider(right, y);
        Consider(x, box.yMin - gap); Consider(x, box.yMax + gap + size.y);
        Consider(mouse.x + gap, y); Consider(mouse.x - size.x - gap, y);
        Consider(x, mouse.y - gap); Consider(x, mouse.y + size.y + gap);
        return best;
    }
}
