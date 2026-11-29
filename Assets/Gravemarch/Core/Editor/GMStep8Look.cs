using System;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using Gravemarch.Core.Editor;
using Gravemarch.FXEditor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class GMStep8Look
    {
        public static void RenderGate0()
        {
            GMStep8Fx.Generate();
            GMStep8GateSheets.Render();
        }

        // Core.Generate clears both tables. Rebind after that step and just before player dependency collection.
        // Referencing the original sprites in GMCoreLibrary also includes the art in the player.
        public static void Prepare()
        {
            GMStep8Fx.Generate();
            Bind();
        }

        [InitializeOnLoadMethod]
        static void InstallPlayModeBinding()
        {
            EditorApplication.playModeStateChanged += state => {
                if (state!=PlayModeStateChange.ExitingEditMode) return;
                if (File.Exists(GMStep8Fx.PathFor("bolt","primary"))) Bind();
                else Prepare();
            };
        }

        internal static void Bind()
        {
            GMStep8Fx.Bind();
            var lib=Library.I;
            var icons=new (string id,string category,string glyph)[] {
                ("bolt","Stats","Magic_03"), ("rimesweep","Inventory","Swords_01"), ("shatterblow","Status","DefenseBroken_01"),
                ("markingthrust","Status","Targeted_01"), ("headsmansleap","Status","Critical_01"),
                ("rendingflurry","Status","Wounded_01"), ("bonebreaker","Inventory","Boots_01"),
                ("gravequake","Elements","Earth_01"), ("rimestomp","Status","Down_01"), ("doomingblow","Status","Cursed_02"),
                ("warcry","Status","FortifiedAttack_01"), ("glyph","Stats","Magic_04"),
                ("bloodray","Status","Thirst_01"), ("redtide","Status","Wet_01") };
            foreach (var (id,category,glyph) in icons) {
                if (BuildData.Skill(id) == null) continue;
                string prefix=category switch { "Elements"=>"Element", "Stats"=>"Stat", _=>category };
                string path=$"Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_{category}/ICON_DarkFantasy_{prefix}_{glyph}_Stroke.png";
                var sprite=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().SingleOrDefault()
                    ?? throw new FileNotFoundException(path);
                string key="skill."+id;
                lib.icons.RemoveAll(i=>i.key==key);
                lib.icons.Add(new Library.IconRef{key=key,sprite=sprite});
                Debug.Log($"[LookIcon] {key} {path}");
            }
            lib.InvalidateIconCache();
            GMCard.BindSkillIcons();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssetIfDirty(lib);
            GMStep8Sound.Bind();
            Debug.Log("[Look] prepared");
        }
        public static void Player()
        {
            Prepare();
            GMCoreBuild.BuildExe(false,"Builds/Player_step8_look/Gravemarch.exe");
        }
    }

    internal sealed class GMStep8LookPrebuild : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report)
        {
            if (File.Exists(GMStep8Fx.PathFor("bolt","primary"))) GMStep8Look.Bind();
            else GMStep8Look.Prepare();
        }
    }
}
