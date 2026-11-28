#if UNITY_EDITOR
using System;
using Gravemarch.CoreEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static GMUIKit;

public static partial class GMUIBuilder
{
    // Boot instantiates this prefab. Update only the two owned children, keeping the
    // authored belt, overlays and conquest map (including other lanes' changes).
    internal static void ReplaceTopHud(GMBattleHud hud)
    {
        LoadFonts();
        var layer = (RectTransform)hud.transform;
        var oldGoal = layer.Find("Province");
        var oldBoss = layer.Find("BossBar");
        if (!oldGoal || !oldBoss) throw new InvalidOperationException("Missing Battle/Province or Battle/BossBar");
        int goalIndex = oldGoal.GetSiblingIndex(), bossIndex = oldBoss.GetSiblingIndex();
        UnityEngine.Object.DestroyImmediate(oldGoal.gameObject);
        BuildProvinceBlock(hud, layer);
        hud.goalPlate.SetSiblingIndex(goalIndex);
        UnityEngine.Object.DestroyImmediate(oldBoss.gameObject);
        BuildBossBar(hud, layer);
        hud.bossBar.transform.SetSiblingIndex(bossIndex);
        foreach (var group in new[] { hud.goalPlate.gameObject, hud.bossBar })
        {
            foreach (var graphic in group.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            foreach (var control in group.GetComponentsInChildren<Selectable>(true)) control.interactable = false;
            foreach (var child in group.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer.gameObject.layer;
        }
    }
}

public static class GMR40Hud
{
    public static void Prepare()
    {
        var contents = PrefabUtility.LoadPrefabContents(GMUIBuilder.PrefabPath);
        try
        {
            GMUIBuilder.ReplaceTopHud(contents.GetComponent<GMUIRoot>().battle);
            PrefabUtility.SaveAsPrefabAsset(contents, GMUIBuilder.PrefabPath, out bool saved);
            if (!saved) throw new InvalidOperationException("Unable to save GMUIRoot");
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GMUIBuilder.PrefabPath);
        var hud = prefab.GetComponent<GMUIRoot>().battle;
        if (!hud.goalPlate || hud.goalPlate.sizeDelta != new Vector2(760, 150) ||
            !hud.provinceLabel || !hud.objectiveLabel || !hud.objectiveFill || !hud.bossFill || !hud.bossName ||
            hud.objectiveLabel.rectTransform.sizeDelta != new Vector2(712, 70) || hud.objectiveLabel.fontSize != 44 ||
            !hud.goalCountLabel || hud.goalCountLabel.gameObject.activeSelf ||
            !hud.goalPlate.Find("Goal_Seal") || hud.goalPlate.Find("Province_Plate") || hud.bossBar.activeSelf)
            throw new InvalidOperationException("Saved HUD shape or bindings failed");
        var face = Find<Image>(hud.goalPlate.gameObject, "SPR_Background");
        var cloth = Find<Image>(hud.goalPlate.gameObject, "Cloth");
        if (!face || !face.sprite || face.color != Color.white || !cloth || !cloth.sprite ||
            !cloth.material || cloth.material.name != "GM_CardGrain_Multiply")
            throw new InvalidOperationException("Missing natural plate face or cloth texture");
        Debug.Log("[R40 HUD] prepared GMUIRoot: QuestCurrent_01, 760x150, live boss binding");
    }

    public static void Player()
    {
        Prepare();
        GMCoreBuild.BuildExe(false, "Builds/Player_r40_hud/Gravemarch.exe");
    }
}
#endif
