using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: the tag over one province on the conquest map (about 20 on screen).
/// Plate colour is the state: steel blue = yours, bright gold = open to attack, dark = locked.
/// A kind icon (Home, Lord, Treasure, Elite, Boss), the name, and the Domain points it pays as coloured chips.
public class GMProvinceTag : MonoBehaviour
{
    public Button button;
    public Image plate, kindIcon, selectedRing;
    public TMP_Text nameLabel;
    public GameObject chips, chipA, chipB;
    public GameObject lootChip;                 // a chest mark for a province with a rune reward
    public Image chipAIcon, chipBIcon;
    public TMP_Text chipALabel, chipBLabel;
    string id;

    public static string StateWords(ProvinceView p)
    {
        if (p.held) return "Yours";
        return p.attackable ? "Open to attack" : "Locked";
    }

    public static Color PlateColor(ProvinceView p)
    {
        if (p.held) return new Color32(0x2E, 0x5E, 0xB8, 0xF4);        // steel blue, like our banners
        if (p.attackable) return new Color32(0xF2, 0xB8, 0x3A, 0xF8);  // bright gold: you can go here
        return new Color32(0x3A, 0x2A, 0x1C, 0xE6);                    // dark umber (round 17d: menus are oak)
    }

    public static Color InkColor(ProvinceView p)
    {
        if (p.held) return GMUIStyle.Parchment;
        if (p.attackable) return new Color32(0x1C, 0x10, 0x08, 255);
        return GMUIStyle.Dim;
    }

    public void Set(ProvinceView p, bool selected) => Set(p, selected, true);

    internal void Set(ProvinceView p, bool selected, bool inlineSkulls)
    {
        id = p.id;
        var ink = InkColor(p);
        if (plate) plate.color = PlateColor(p);
        if (inlineSkulls) GMRuleMarkers.DrawSkulls(this, p);
        if (nameLabel) { nameLabel.text = GMMapWords.TagName(p); nameLabel.color = ink; }
        if (kindIcon) { kindIcon.sprite = GMUIStyle.KindIcon(p.kind); kindIcon.color = ink; }
        // the reward is what the player is choosing between, so it shows until the province is theirs
        bool pays = !p.held && (p.amountA > 0 || p.amountB > 0);
        if (chips && chips.activeSelf != pays) chips.SetActive(pays);
        if (pays)
        {
            Chip(chipA, chipAIcon, chipALabel, p.pointsA, p.amountA, p.attackable);
            Chip(chipB, chipBIcon, chipBLabel, p.pointsB, p.amountB, p.attackable);
        }
        if (lootChip) { bool loot = pays && (p.lootChest || !string.IsNullOrEmpty(p.lootEnd)); if (lootChip.activeSelf != loot) lootChip.SetActive(loot); }
        if (selectedRing) selectedRing.enabled = selected;
        transform.localScale = Vector3.one * (selected ? 1.12f : 1f);
        if (button)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(Click);
        }
    }

    static void Chip(GameObject chip, Image icon, TMP_Text label, Domain d, int amount, bool bright)
    {
        if (!chip) return;
        bool on = amount > 0;
        if (chip.activeSelf != on) chip.SetActive(on);
        if (!on) return;
        var c = GMDomainLedger.Accent(d);
        if (!bright) c = Color.Lerp(c, new Color32(140, 105, 72, 255), 0.35f);
        if (icon) { icon.sprite = GMUIStyle.DomainIcon(d); icon.color = c; }
        if (label) { label.text = "+" + amount; label.color = c; }
    }

    public void Click() { GameRequests.SelectProvince?.Invoke(id); }
}
