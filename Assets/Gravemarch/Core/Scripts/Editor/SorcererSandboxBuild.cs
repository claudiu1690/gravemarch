using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.CoreEditor
{
    // The Boot scene holds the same owned art references for the march and training arena.
    public sealed partial class SorcererSandboxBuild : IProcessSceneWithReport
    {
        static readonly (string key, string path, string cuts, float scale)[] Kits =
        {
            ("glyph.splinters", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Wood_01.prefab", "", 1f),
            ("shards.wakechips", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Trail_Debris_01.prefab", "", 1f),
            ("shards.splinters", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Metal_01.prefab", "", 0.8f),
            ("bolt.cast", "Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_cast_primary.prefab", "triangle", 1f),
            ("bolt.burst", "Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_burst_primary.prefab", "stamp", 1f),
            ("lance.spear", "Assets/Gravemarch/FX/Hewn/FX_Hewn_missile_frost.prefab", "", 1f),
            ("lance.cast", "Assets/Gravemarch/FX/Hewn/FX_Hewn_lance_cast.prefab", "", 1f),
            ("lance.hit", "Assets/Gravemarch/FX/Hewn/FX_Hewn_frozen_snap.prefab", "", 1.3f),
            ("lance.evolved", "Assets/Gravemarch/FX/Brushwork/FX_Brushwork_missile_frost.prefab", "", 1f),
            ("hoarfrost.crust", "Assets/Gravemarch/FX/Hewn/FX_Hewn_frozen_crust.prefab", "", 1f),
            ("hoarfrost.tick", "Assets/Gravemarch/FX/Brushwork/FX_Brushwork_frozen_crust.prefab", "", .5f),
            ("hoarfrost.end", "Assets/Gravemarch/FX/Brushwork/FX_Brushwork_frozen_snap.prefab", "star", .6f),
            ("glacierheart.orb", "Assets/Synty/PolygonDungeonRealms/Prefabs/Props/SM_Prop_Crystal_02.prefab", "", 1f),
            ("glacierheart.hit", "Assets/Gravemarch/FX/Sigil/FX_Sigil_frost_hit.prefab", "stamp", .5f),
            ("witchmark.cast", "Assets/Gravemarch/FX/Hewn/FX_Hewn_hex_cast.prefab", "", 1f),
            ("witchmark.hit", "Assets/Gravemarch/FX/Brushwork/FX_Brushwork_curse_hit.prefab", "", .35f),
            ("glyph.earth", "Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Smoke_Small_Dark_01.prefab", "", 1.5f),
            ("glyph.wither", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Smoke_Black_Small_01.prefab", "", 0.3f),
            ("glyph.ash", "Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Leaves_01.prefab", "", 1f),
            ("glacierheart.ice", "Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Spellcasting Animations/Prefabs/Spells/Human_Spell_Ice.prefab", "", 1f),
            ("redtide.skid", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Trail_Dust_01.prefab", "", 1f),
            ("glyph.briar1", "Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_01.prefab", "", 1f),
            ("glyph.briar2", "Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_02.prefab", "", 1f),
            ("glyph.briar3", "Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_03.prefab", "", 1f),
            ("glyph.briar4", "Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_04.prefab", "", 1f),
            ("glyph.briar5", "Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_05.prefab", "", 1f),
            ("glyph.briar6", "Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_06.prefab", "", 1f),
            ("glyph.briar7", "Assets/Synty/PolygonDarkFortress/Prefabs/Environment/SM_Env_Thorns_07.prefab", "", 1f),
            ("glyph.tree1", "Assets/Synty/PolygonDarkFantasy/Prefabs/Environment/SM_Env_Tree_Dead_01.prefab", "", 1f),
            ("glyph.tree2", "Assets/Synty/PolygonDarkFantasy/Prefabs/Environment/SM_Env_Tree_Dead_02.prefab", "", 1f),
            ("glyph.tree3", "Assets/Synty/PolygonDarkFantasy/Prefabs/Environment/SM_Env_Tree_Dead_03.prefab", "", 1f),
            ("glyph.tree4", "Assets/Synty/PolygonDarkFantasy/Prefabs/Environment/SM_Env_Tree_Dead_04.prefab", "", 1f),
            ("glyph.smoke", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Poison_Purple_01.prefab", "", 1f),
            ("glyph.thorns", "Assets/Gravemarch/FX/Hewn/FX_Hewn_zone_hex_tick.prefab", "", .8f),
            ("witchfall.mark", "Assets/Gravemarch/FX/Brushwork/FX_Brushwork_curse_mark.prefab", "", .7f),
            ("bloodray.beam", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Beam Blue.prefab", "ShootAura|Charging Distortion|ChargeSphere", 1f),
            ("bloodray.heal", "Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_EnergyPull_01.prefab", "", 1f),
            ("bloodray.burst", "Assets/Gravemarch/FX/Hewn/FX_Hewn_burst_blood.prefab", "", 1.2f),
            ("bloodstones.stone", "Assets/Gravemarch/FX/Hewn/FX_Hewn_ward_blood.prefab", "", .4f),
            ("spikes.row", "Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_burst.prefab", "main|sides", 1f),
            ("spikes.hit", "Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_hit.prefab", "stamp", .7f),
            ("shards.needle", "Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_bone.prefab", "ring", .8f),
            ("shards.hit", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Small_01.prefab", "", 1f),
            ("charnelskull.skull", "Assets/Synty/PolygonDarkFantasy/Prefabs/Props/SM_Prop_Skull_01.prefab", "", 1f),
            ("staff.glow", "Assets/Synty/PolygonParticleFX/Prefabs/FX_GlowSpot_02.prefab", "", 1f),
            ("staff.motes", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Magic_Lights_01.prefab", "", 1f),
        };

        public int callbackOrder => 10;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report != null && scene.path == KnightLooksBuild.Boot) Install(scene);
        }

        internal static GameObject Install(Scene scene)
        {
            var root = new GameObject("Sorcerer assets");
            root.SetActive(false);
            SceneManager.MoveGameObjectToScene(root, scene);
            var cat = root.AddComponent<SorcererCatalogue>();
            var knight = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<KnightFxSources>(true));
            var owners = knight.SelectMany(k => k.sources).GroupBy(s => s.guid)
                .ToDictionary(group => group.Key, group => "Knight " + string.Join(", ", group.Select(s => s.key).Distinct()));
            InstallArt(cat, owners);
            root.SetActive(true);
            return root;
        }

        static void InstallArt(SorcererCatalogue cat, Dictionary<string, string> owners)
        {
            var otherKits = owners.Keys.Select(AssetDatabase.GUIDToAssetPath).ToList();
            var pathSources = StaffPathSources(owners);
            cat.effects = Kits.Select(row =>
            {
                var prefab = Load<GameObject>(row.path);
                string guid = AssetDatabase.AssetPathToGUID(row.path);
                var layers = row.cuts.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
                if (prefab.GetComponentsInChildren<Renderer>(true).Length == 0)
                    throw new BuildFailedException("No source renderer in " + row.path);
                return new KnightFxSources.Source
                {
                    key = row.key,
                    prefab = prefab,
                    guid = guid,
                    path = row.path,
                    excludedLayers = layers,
                    scaleCap = row.scale
                };
            }).ToArray();
            cat.effects = cat.effects.Concat(pathSources).ToArray();
            PrepareParticleMeshes(cat);
            var crystal = Load<Shader>("Assets/Gravemarch/Core/Scripts/Sandbox/SorcererCrystal.shader");
            cat.bloodCrystal = Crystal("Bloodstone",0x8A2A40,0x4A1022,0xF0D9DE,.42f);
            cat.boltCrystal = Crystal("Staff bolt facet",0x28C7A5,0x0B3A32,0xD9FFF5,.55f);
            Material Crystal(string name,uint body,uint shadow,uint glint,float glow)
            {
                Color Colour(uint rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                var finish = new Material(crystal) { name = name };
                finish.SetVector("_Body",Colour(body).linear); finish.SetVector("_Shadow",Colour(shadow).linear);
                finish.SetVector("_Glint",Colour(glint).linear); finish.SetFloat("_Glow",glow);
                return finish;
            }
            // These layers use only project-generated masks and procedural carriers.
            var spriteShader=Load<Shader>("Assets/Gravemarch/FX/Shaders/GMFxSprite.shader");
            Material Mask(string label,string mask,uint shadow,uint body,uint edge)
            {
                Color Colour(uint value) => (Color)new Color32((byte)(value>>16),(byte)(value>>8),(byte)value,255);
                var mat=new Material(spriteShader) { name=label };
                mat.SetTexture("_MainTex",Load<Texture2D>("Assets/Gravemarch/FX/Textures/"+mask+".asset"));
                mat.SetColor("_ColorEdge",Colour(shadow));
                mat.SetColor("_ColorMid",Colour(body));
                mat.SetColor("_ColorCore",Colour(edge));
                if (body == 0x782237 || body == 0x672437)
                {
                    mat.SetVector("_ColorMid", Colour(body).linear);
                    mat.SetVector("_ColorCore", Colour(edge).linear);
                    mat.SetVector("_ColorEdge", Colour(shadow).linear);
                }
                mat.SetFloat("_Opaque",1);
                mat.SetFloat("_Cut",.04f);
                mat.SetFloat("_Soft",.22f);
                mat.SetFloat("_CoreAt",.83f);
                return mat;
            }
            cat.boltLight=Mask("Staff bolt light","T_Radial",0x0B3A32,0x28C7A5,0xD9FFF5);
            cat.frostSplinters=Mask("Lance fracture","T_Round3_FrostSpikes",0x1E4E7A,0x4A90C4,0xCFEFFF);
            cat.fieldIce=Mask("Hoarfrost rime","T_Round3_FrostSpikes",0x1E4E7A,0x5796BD,0xA9D7EC);
            cat.rootScars=Mask("Withering roots","T_BoneCrack",0x261834,0x69458E,0x9D75C7);
            cat.stoneTrail=Mask("Bloodstone cut","T_Streak",0x4A1022,0x782237,0x8A2A40);
            cat.raySpray=Mask("Blood Ray spray","T_Round3_Droplets",0x431321,0x672437,0x842B40);
            cat.tideSpray=Mask("Red Tide spray","T_Round3_Splatter",0x491323,0x782237,0x8A2A40);
            cat.boneFurrow=Mask("Grave Spikes broken earth","T_GraveGlint",0x493A29,0x917A59,0xC4B294);
            cat.marrowWake=Mask("Marrow slivers","T_Streak",0x1E4E7A,0x4A90C4,0xCFEFFF);
            cat.skullDebris=Mask("Charnel bone fragments","T_Round3_Splatter",0x635744,0xAC9A80,0xD8CDB4);
            cat.strikeBranch=Mask("Witchfall discharge","T_Streak",0x433069,0x9775D9,0xD9CCFF);
            cat.staffGemShader = Load<Shader>("Assets/Gravemarch/Core/Scripts/Sandbox/SorcererStaff.shader");
            cat.lookProbe = Load<Shader>("Assets/Gravemarch/Core/Scripts/Sandbox/SorcererLookProbe.shader");
            cat.veins = Load<Shader>("Assets/Gravemarch/Core/Scripts/Sandbox/SorcererSurface.shader");
            cat.crossQuad = Load<Mesh>("Assets/Gravemarch/FX/Meshes/M_CrossQuad.asset");
            cat.socketMesh = SocketMesh();
            cat.iceCore = cat.effects.First(x => x.key == "glacierheart.orb").prefab.GetComponentInChildren<MeshFilter>(true).sharedMesh;
            cat.spike = Load<Mesh>(Tusk);
            cat.spikeFinish = SpikeFinish();
            const string dungeon = "Assets/Synty/PolygonDungeonRealms/";
            cat.iceFinish = Load<Material>(dungeon + "Materials/Misc/PolygonDungeonRealms_Crystal_02.mat");
            cat.iceSpikes = new[] { "01", "03", "04" }.Select(n =>
                Load<GameObject>(dungeon + "Prefabs/Props/SM_Prop_Crystal_" + n + ".prefab")
                    .GetComponentInChildren<MeshFilter>(true).sharedMesh).ToArray();
            cat.iceFallback = Load<GameObject>(dungeon + "Prefabs/Props/SM_Prop_Crystal_05.prefab")
                .GetComponentInChildren<MeshFilter>(true).sharedMesh;
            cat.crustParticle = ReadableParticleMesh(cat.iceSpikes[0]);
            var gemMesh = cat.effects.Single(x => x.key == Lane3Gem).prefab.GetComponentInChildren<MeshFilter>(true).sharedMesh;
            cat.bloodstoneChips = ReadableParticleMesh(gemMesh);
            cat.rayBody = Load<Texture2D>("Assets/Gravemarch/FX/Textures/BloodRayBody.png");
            cat.rayCore = Load<Texture2D>("Assets/Gravemarch/FX/Textures/BloodRayCore.png");
            var extra = new (string key,UnityEngine.Object asset)[] {
                ("bloodray.body_mask",cat.rayBody), ("bloodray.core_mask",cat.rayCore),
                ("glacierheart.blue_crystal",cat.iceFinish), ("glacierheart.crust_mesh",cat.iceSpikes[0]),
                ("glacierheart.ice_texture",Load<Texture2D>(GlacierIceTexture)),
                ("glacierheart.ice_normal",Load<Texture2D>(GlacierIceNormal)),
                ("glacierheart.fallback_mesh",cat.iceFallback) };
            cat.geometry = extra.Select(item => {
                string path=AssetDatabase.GetAssetPath(item.asset), guid=AssetDatabase.AssetPathToGUID(path);
                if (string.IsNullOrEmpty(guid) || !owners.TryAdd(guid, item.key)) throw new BuildFailedException("Missing or repeated source "+item.key);
                return new KnightFxSources.Source {key=item.key,path=path,guid=guid};
            }).ToArray();
            otherKits.AddRange(cat.effects.Where(s => !s.key.StartsWith("glacierheart.")).Select(s => s.path));
            var sharedArt = new HashSet<string>(AssetDatabase.GetDependencies(otherKits.ToArray(), true));
            foreach (var source in cat.effects.Concat(cat.geometry).Where(s => s.key.StartsWith("glacierheart.")))
                if (sharedArt.Contains(source.path)) throw new BuildFailedException("Another skill uses Glacier Heart art: " + source.path);
            string skullPick=Environment.GetEnvironmentVariable("GM_SORC_SKULL_PICK") ?? "1";
            if (!int.TryParse(skullPick,out int skull) || skull<1 || skull>3) throw new BuildFailedException("Expected skull pick 1..3");
            PrepareBone(cat,skull);
            LogPathMeshPieces(cat);
            cat.coldVeins = new Material(cat.veins) { name = "Glacier Heart fissures" };
            cat.coldVeins.SetColor("_Tip", new Color32(98,185,235,255));
            cat.rayBand = new Material(Load<Shader>("Assets/Gravemarch/Core/Scripts/Sandbox/SorcererMask.shader"))
                { name = "Blood Ray wine band", mainTexture = cat.rayBody, renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent };
            cat.rayBand.SetTexture("_RayCoreTex", cat.rayCore);
            cat.rayBand.SetVector("_Body", ((Color)new Color32(90,20,38,255)).linear);
            cat.rayBand.SetVector("_Edge", ((Color)new Color32(138,34,54,255)).linear);
            cat.glacierFinish = GlacierSurface(cat.iceFinish);
            cat.iceCore = GlacierSurfaceUvs(cat.iceCore);
            cat.iceSpikes = cat.iceSpikes.Select(GlacierSurfaceUvs).ToArray();
            cat.iceFallback = GlacierSurfaceUvs(cat.iceFallback);
            cat.coreFragments = SplitIceCore(cat.iceCore);
            // Legacy ice particles still use the palette UVs and grey emission mask.
            // The converted Generic Basic graph gates the blue variant's own map
            // with a float even though the source material carries _EMISSION.
            cat.iceFinish = new Material(cat.iceFinish) { name = "Dungeon Realms Crystal 02 (frost)" };
            cat.iceFinish.SetColor("_BaseColor", new Color32(149,209,246,255));
            cat.iceFinish.SetFloat("_Enable_Emission",1);
            cat.iceFinish.SetColor("_Emission_Color",new Color32(183,225,249,255));
            MeasureIce(cat);
            InstallLooks(cat);
        }

        // Main's player build moves Sidekick Resources to ToolResources while it builds; follow the folder.
        internal static string Staged(string path) => AssetDatabase.IsValidFolder(SidekickBuildResources.Staged)
            ? path.Replace(SidekickBuildResources.Source + "/", SidekickBuildResources.Staged + "/") : path;

        static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(Staged(path)) ?? throw new BuildFailedException("Missing sandbox asset " + path);
    }
}
