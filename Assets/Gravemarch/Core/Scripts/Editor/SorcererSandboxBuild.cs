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
            ("bolt.contact", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Sparks_01.prefab", "FX_Sparks_Glow_01", 0.8f),
            ("lance.streak", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Gun Bullet.prefab", "", 1f),
            ("lance.fracture", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Ice Impact.prefab", "", 1f),
            ("hoarfrost.flurry", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Snow_01.prefab", "", 1f),
            ("witchmark.wake", "Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Magic_Missile_01.prefab", "", 1f),
            ("witchmark.chip", "Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardMagic_Explosion_01.prefab", "", 1f),
            ("glyph.splinters", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Wood_01.prefab", "", 1f),
            ("witchfall.fork", "Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Electric_01.prefab", "", 1f),
            ("redtide.drops", "Assets/Synty/PolygonGeneric/Prefabs/FX/FX_Blood_Splatter_01.prefab", "", 0.7f),
            ("spikes.debris", "Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardRock_Shooting_01.prefab", "", 0.8f),
            ("shards.wakechips", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Trail_Debris_01.prefab", "", 1f),
            ("shards.splinters", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Metal_01.prefab", "", 0.8f),
            ("charnelskull.fragments", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Large_01.prefab", "", 0.8f),
            ("bolt.dart", "Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_primary.prefab", "halo", 1f),
            ("bolt.tail", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Digital Projectile.prefab", "Digital Projectile|ProjectileHead|Glow|ProjSmallTrail|ProjTrail", 1f),
            ("bolt.cast", "Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_cast_primary.prefab", "triangle", 1f),
            ("bolt.hit", "Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_hit_primary.prefab", "", 1f),
            ("bolt.burst", "Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_burst_primary.prefab", "stamp", 1f),
            ("lance.spear", "Assets/Gravemarch/FX/Hewn/FX_Hewn_missile_frost.prefab", "", 1f),
            ("lance.cast", "Assets/Gravemarch/FX/Hewn/FX_Hewn_lance_cast.prefab", "", 1f),
            ("lance.hit", "Assets/Gravemarch/FX/Hewn/FX_Hewn_frozen_snap.prefab", "", 1.3f),
            ("lance.evolved", "Assets/Gravemarch/FX/Brushwork/FX_Brushwork_missile_frost.prefab", "", 1f),
            ("hoarfrost.crust", "Assets/Gravemarch/FX/Hewn/FX_Hewn_frozen_crust.prefab", "", 1f),
            ("hoarfrost.tick", "Assets/Gravemarch/FX/Brushwork/FX_Brushwork_frozen_crust.prefab", "", .5f),
            ("hoarfrost.end", "Assets/Gravemarch/FX/Brushwork/FX_Brushwork_frozen_snap.prefab", "star", .6f),
            ("glacierheart.orb", "Assets/Synty/PolygonDungeonRealms/Prefabs/Props/SM_Prop_Crystal_02.prefab", "", 1f),
            ("glacierheart.dart", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Ice Projectile.prefab", "SnowFlakes|Head", 1f),
            ("glacierheart.hit", "Assets/Gravemarch/FX/Sigil/FX_Sigil_frost_hit.prefab", "stamp", .5f),
            ("glacierheart.burst", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Ice Muzzle Flash.prefab", "SnowFlakes", 1f),
            ("witchmark.dart", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Digital Proj Impact.prefab", "", 1f),
            ("witchmark.cast", "Assets/Gravemarch/FX/Hewn/FX_Hewn_hex_cast.prefab", "", 1f),
            ("witchmark.hit", "Assets/Gravemarch/FX/Brushwork/FX_Brushwork_curse_hit.prefab", "", .35f),
            ("glyph.earth", "Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Smoke_Small_Dark_01.prefab", "", 1.5f),
            ("glyph.wither", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Smoke_Black_Small_01.prefab", "", 0.3f),
            ("glyph.ash", "Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Leaves_01.prefab", "", 1f),
            ("glacierheart.steam", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Thick Smoke.prefab", "", 0.5f),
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
            ("witchfall.strike", "Assets/Synty/PolygonParticleFX/Prefabs/FX_LightningStrike_01.prefab", "", 1f),
            ("witchfall.arc", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Electricity_02.prefab", "", 1f),
            ("bloodray.beam", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Beam Blue.prefab", "ShootAura|Charging Distortion|ChargeSphere", 1f),
            ("bloodray.splat", "Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_BloodSplat_FX.prefab", "", 1f),
            ("bloodray.heal", "Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_EnergyPull_01.prefab", "", 1f),
            ("bloodray.burst", "Assets/Gravemarch/FX/Hewn/FX_Hewn_burst_blood.prefab", "", 1.2f),
            ("redtide.splash", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Water Splash.prefab", "Rings|Shockwave|Glow", 1f),
            ("redtide.splat", "Assets/Synty/PolygonParticleFX/Prefabs/FX_BloodSplat_01.prefab", "", .8f),
            ("redtide.pull", "Assets/Synty/PolygonParticleFX/Prefabs/FX_PowerDraw_01.prefab", "", 1f),
            ("bloodstones.stone", "Assets/Gravemarch/FX/Hewn/FX_Hewn_ward_blood.prefab", "", .4f),
            ("bloodstones.cut", "Assets/Synty/PolygonParticleFX/Prefabs/FX_BloodSplat_Small_01.prefab", "", .6f),
            ("bloodstones.drip", "Assets/Gravemarch/FX/Sigil/FX_Sigil_bleed_drip.prefab", "mark", 1f),
            ("spikes.row", "Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_burst.prefab", "main|sides", 1f),
            ("spikes.hit", "Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_hit.prefab", "stamp", .7f),
            ("shards.needle", "Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_bone.prefab", "ring", .8f),
            ("shards.hit", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Small_01.prefab", "", 1f),
            ("charnelskull.skull", "Assets/Synty/PolygonDarkFantasy/Prefabs/Props/SM_Prop_Skull_01.prefab", "", 1f),
            ("charnelskull.trail", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Missile_01.prefab", "FX_Missile_01|FX_Missile_Explosion_01|FX_Missile_Explosion_Blast_01|FX_Missile_Explosion_Debris_01|FX_Missile_Explosion_Flash_01|FX_Missile_Explosion_Smoke_01|FX_Missile_Explosion_Smoke_02", .4f),
            ("charnelskull.bounce", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Impact_Dirt_01.prefab", "", 1f),
            ("charnelskull.break", "Assets/Gravemarch/FX/Sigil/FX_Sigil_urn_break.prefab", "", 1f),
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
            var guids = new HashSet<string>(knight.SelectMany(k => k.sources).Select(s => s.guid));
            InstallArt(cat, guids);
            root.SetActive(true);
            return root;
        }

        static void InstallArt(SorcererCatalogue cat, HashSet<string> guids)
        {
            Debug.Log("[SorcLayerCut] glacierheart.steam/FX_Steam_01 (opaque default-material spheres replaced by owned soft smoke)");
            var otherKits = guids.Select(AssetDatabase.GUIDToAssetPath).ToList();
            cat.effects = Kits.Select(row =>
            {
                var prefab = Load<GameObject>(row.path);
                string emitter = row.key switch
                {
                    "spikes.debris" => "FX_ShardRock_Debris_End_01",
                    "lance.streak" => "Trail",
                    "witchmark.dart" => "ImpactGlow",
                    "witchmark.chip" => "FX_ShardIce_Debris_End_01",
                    "lance.fracture" => "ImpactSparks",
                    _ => null
                };
                if (emitter != null)
                    prefab = prefab.GetComponentsInChildren<Renderer>(true).Single(r => r.name == emitter).gameObject;
                string guid = AssetDatabase.AssetPathToGUID(row.path);
                if (!guids.Add(guid)) throw new BuildFailedException("Duplicate sandbox effect " + row.path);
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
            PrepareParticleMeshes(cat);
            var crystal = Load<Shader>("Assets/Gravemarch/Core/Scripts/Sandbox/SorcererCrystal.shader");
            cat.bloodCrystal = Crystal("Bloodstone",0x8A2A40,0x4A1022,0xF0D9DE,.42f);
            cat.boltCrystal = Crystal("Staff bolt facet",0x7B4FD6,0x2E1A5C,0xD9CCFF,.55f);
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
            cat.boltLight=Mask("Staff bolt light","T_Radial",0x36235F,0x7B4FD6,0xD9CCFF);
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
            cat.coreFragments = SplitIceCore(cat.iceCore);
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
            cat.rayBody = Load<Texture2D>("Assets/Gravemarch/FX/Textures/BloodRayBody.png");
            cat.rayCore = Load<Texture2D>("Assets/Gravemarch/FX/Textures/BloodRayCore.png");
            var extra = new (string key,UnityEngine.Object asset)[] {
                ("bloodray.body_mask",cat.rayBody), ("bloodray.core_mask",cat.rayCore),
                ("glacierheart.blue_crystal",cat.iceFinish), ("glacierheart.crust_mesh",cat.iceSpikes[0]),
                ("glacierheart.fallback_mesh",cat.iceFallback) };
            cat.geometry = extra.Select(item => {
                string path=AssetDatabase.GetAssetPath(item.asset), guid=AssetDatabase.AssetPathToGUID(path);
                if (string.IsNullOrEmpty(guid) || !guids.Add(guid)) throw new BuildFailedException("Missing or repeated source "+item.key);
                return new KnightFxSources.Source {key=item.key,path=path,guid=guid};
            }).ToArray();
            otherKits.AddRange(cat.effects.Where(s => !s.key.StartsWith("glacierheart.")).Select(s => s.path));
            var sharedArt = new HashSet<string>(AssetDatabase.GetDependencies(otherKits.ToArray(), true));
            foreach (var source in cat.effects.Concat(cat.geometry).Where(s => s.key.StartsWith("glacierheart.")))
                if (sharedArt.Contains(source.path)) throw new BuildFailedException("Another skill uses Glacier Heart art: " + source.path);
            string skullPick=Environment.GetEnvironmentVariable("GM_SORC_SKULL_PICK") ?? "1";
            if (!int.TryParse(skullPick,out int skull) || skull<1 || skull>3) throw new BuildFailedException("Expected skull pick 1..3");
            PrepareBone(cat,skull);
            cat.coldVeins = new Material(cat.veins) { name = "Glacier Heart fissures" };
            cat.coldVeins.SetColor("_Tip", new Color32(98,185,235,255));
            cat.rayBand = new Material(Load<Shader>("Assets/Gravemarch/Core/Scripts/Sandbox/SorcererMask.shader"))
                { name = "Blood Ray wine band", mainTexture = cat.rayBody, renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent };
            cat.rayBand.SetTexture("_RayCoreTex", cat.rayCore);
            cat.rayBand.SetVector("_Body", ((Color)new Color32(90,20,38,255)).linear);
            cat.rayBand.SetVector("_Edge", ((Color)new Color32(138,34,54,255)).linear);
            // These meshes sample the purple atlas swatch and a grey emission mask.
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
