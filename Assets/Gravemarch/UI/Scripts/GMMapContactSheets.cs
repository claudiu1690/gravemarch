using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMapWidgets;

public sealed partial class GMMapShots
{
    IEnumerator ContactSheets()
    {
        var w = ui.w;
        var page = w.Panel(ui.surface, "Art contact sheet", 0, 0, 1920, 1080);
        w.Text(page, "Conquest map · panel and mark study", 22, 10, 1770, 45, 32, Paper, true);
        var art = GMMapArt.Current;
        var collection = art.sprites.Cast<UnityEngine.Object>().Append(art.pointerTexture).Concat(art.prefabs)
            .OrderBy(a => a.name, StringComparer.Ordinal).ToArray();
        const int cols = 10;
        int rows = (collection.Length + cols - 1) / cols;
        float width = 188, height = 1004f / rows;
        for (int i = 0; i < collection.Length; i++)
        {
            var item = collection[i];
            var cell = w.Box(page, item.name, 20 + (i % cols) * width, 58 + (i / cols) * height, width - 4, height - 4);
            w.Image(cell, null, new Color32(32, 22, 16, 255));
            cell.gameObject.AddComponent<RectMask2D>();
            float preview = height * .51f;
            var well = w.Box(cell, "Art preview", 4, 2, width - 12, preview);
            well.gameObject.AddComponent<RectMask2D>();
            if (item is Sprite || item == art.pointerTexture)
            {
                var s = item as Sprite ?? art.Sprite(item.name);
                var im = w.Image(GMDomainLedger.Rect(well, "Sample"), s, Color.white);
                im.preserveAspect = true;
            }
            else w.Prefab(well, item.name, 3, 2, width - 18, preview - 4, true);
            string label = item.name + (item is GameObject ? ".prefab" : ".png");
            var t = w.Text(cell, label.Replace("_", "_\u200B"), 3, preview + 2, width - 10, height - preview - 5, 15, Paper, false, TextAlignmentOptions.Center);
            t.fontSizeMin = 11;
        }
        yield return Capture("00_art_panels", page); GMConquestUI.Discard(page);
        page = w.Panel(ui.surface, "Blood colour proof", 0, 0, 1920, 1080);
        w.Text(page, "Blood · colour study", 46, 24, 1700, 65, 42, Paper, true);
        Color[] inks = { GMUIStyle.DomainColor(Domain.Blood), Paper, new Color32(200, 121, 79, 255) };
        string[] names = { "Wine rose   #D9778B", "Parchment on wine   #6E1F33", "Rust copper   #C8794F" };
        for (int i = 0; i < 3; i++)
        {
            var band = w.Panel(page, names[i], 42, 116 + 310 * i, 1836, 279, true);
            w.Text(band, names[i], 24, 13, 1780, 43, 29, Bronze, true);
            var sample = w.Panel(band, "Blood sample", 23, 69, 358, 162, true);
            if (i == 1)
            {
                w.Image(GMDomainLedger.Rect(sample, "Wine"), null, new Color32(110, 31, 51, 255));
                w.Image(GMDomainLedger.Rect(sample, "Bronze edge"), art.Sprite(GMMapArt.Plaque), Bronze, true);
            }
            w.Icon(sample, GMUIStyle.DomainIcon(Domain.Blood), 15, 32, 66, inks[i]);
            w.Text(sample, "Blood", 90, 22, 225, 65, 45, inks[i], true);
            var chip = w.Panel(sample, "Reward", 88, 91, 93, 47, true);
            w.Icon(chip, GMUIStyle.DomainIcon(Domain.Blood), 7, 8, 30, inks[i]);
            w.Text(chip, "+2", 43, 3, 44, 39, 28, inks[i], true);
            w.Art(sample, GMMapArt.Seal + "_Background", 224, 71, 61, 61, Oak);
            w.Art(sample, GMMapArt.Seal, 224, 71, 61, 61, inks[i]);
            w.Text(sample, "3", 226, 72, 57, 58, 27, inks[i], true, TextAlignmentOptions.Center);
            int k = 0;
            void Swatch(string label, Sprite icon, Color tint)
            {
                float x = 404 + (k++) * 199;
                if (icon) w.Icon(band, icon, x + 48, 79, 74, tint);
                else w.Image(w.Box(band, label, x + 40, 97, 86, 38), null, tint);
                w.Text(band, label, x, 173, 175, 45, 25, Paper, true, TextAlignmentOptions.Center);
            }
            Swatch("Lord", art.Sprite(GMMapArt.Helm), GMMapWords.Red);
            Swatch("Loss skull", art.Sprite(GMMapArt.Skull), GMMapWords.Red);
            Swatch("Enrage", null, Gravemarch.Core.Battle.RegentMagenta);
            Swatch("Lit ground", null, new Color32(247, 219, 155, 255));
            foreach (var d in new[] { Domain.Frost, Domain.Hex, Domain.Bone }) Swatch(d.ToString(), GMUIStyle.DomainIcon(d), GMUIStyle.DomainColor(d));
        }
        yield return Capture("00_blood_colours", page); GMConquestUI.Discard(page);
    }
}
