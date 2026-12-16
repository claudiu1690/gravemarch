using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    public sealed partial class SorcererSandboxBuild
    {
        const string PathArtRoot = "Assets/Gravemarch/FX/Sorcerer/Paths";
        const string SyntyParticles = "Assets/Synty/PolygonParticleFX/";
        const string Plasma = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/";

        static readonly Color Teal = new Color32(40, 199, 165, 255);
        static readonly Color PaleTeal = new Color32(217, 255, 245, 255);
        const string Particles = SyntyParticles + "Prefabs/";
        const string ToolkitPaths = Plasma + "Demo & Assets/Demo/Prefabs/";
        const string DungeonFx = Lane2Dungeon + "FX/";
        const string DarkFantasyFx = "Assets/Synty/PolygonDarkFantasy/Prefabs/FX/";
        const string FortressFx = "Assets/Synty/PolygonDarkFortress/Prefabs/FX/";
        const string RivalsFx = "Assets/Synty/PolygonFantasyRivals/Prefabs/FX/";
        const string GenericFx = "Assets/Synty/PolygonGeneric/Prefabs/FX/";

        enum PathLayer { Flash, Spray, Cloud, Trail, Core, Pillar, Orbit, Mark, Rain }
        readonly struct PathPiece
        {
            internal readonly string Key, Source, Prefer, Mask;
            internal readonly PathLayer Layer;
            internal readonly int Count;
            internal readonly float Size, Life, Low, High, Gravity, Radius, Opacity;
            internal readonly uint Tint;
            internal readonly bool Debris;

            internal PathPiece(string key, string source, PathLayer layer, int count, float size, float life,
                float low = 0, float high = 0, float gravity = 0, float radius = 0,
                string prefer = "", uint tint = 0, bool debris = false, string mask = null, float opacity = 0f)
            {
                Key = key;
                Source = source + ".prefab";
                Layer = layer;
                Count = count;
                Size = size;
                Life = life;
                Low = low;
                High = high;
                Gravity = gravity;
                Radius = radius;
                Prefer = prefer;
                Tint = tint;
                Debris = debris;
                Mask = mask;
                Opacity = opacity;
            }
        }

        static readonly PathPiece[] PathPieces =
        {
            new("bolt.comet", Particles + "FX_Fireball_01", PathLayer.Core, 1, .35f, 1.2f, prefer: "FX_Fireball_01"),
            new("bolt.comet.trail", ToolkitPaths + "Digital Projectile", PathLayer.Trail, 44, .13f, .32f, 1f, 2f, prefer: "ProjGlowTrail"),
            new("bolt.hit", "Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bolt_hit_primary", PathLayer.Flash, 1, 1.2f, .09f),
            new("bolt.contact", Particles + "FX_Fireworks_Small_Orange_01", PathLayer.Spray, 24, .15f, .30f, 4f, 6f, 1.4f, prefer: "Spark"),
            new("bolt.cloud", Particles + "FX_Portal_Thin_01", PathLayer.Cloud, 8, .14f, .6f, .3f, 1.1f, radius: .55f, prefer: "Spark"),
            new("bolt.a.split", Particles + "FX_Embers_01", PathLayer.Flash, 1, 1.4f, .09f),
            new("bolt.a.spray", Particles + "FX_Embers_01", PathLayer.Spray, 15, .12f, .38f, 8, 11, 1.5f),
            new("bolt.a.cloud", Particles + "FX_Embers_01", PathLayer.Cloud, 8, .09f, .45f, .8f, 2f, .6f, .6f),
            new("bolt.a.dart", ToolkitPaths + "Gun Bullet", PathLayer.Trail, 42, .11f, .23f, 1, 2, prefer: "Trail"),
            new("bolt.b.orb", ToolkitPaths + "Plasma Ball", PathLayer.Core, 1, .5f, 4f, prefer: "Sphere"),
            new("bolt.b.halo", ToolkitPaths + "Plasma Ball", PathLayer.Core, 1, .82f, 4f, prefer: "Ray"),
            new("bolt.b.rain", Particles + "FX_PowerBeam_01", PathLayer.Trail, 70, .15f, .65f, 2, 4, .75f, prefer: "Embers"),
            new("bolt.b.end", Particles + "FX_RainbowGlow_01", PathLayer.Flash, 1, 3, .1f, prefer: "FX_RainbowGlow_01"),
            new("bolt.b.spray", Particles + "FX_ArtilleryStrike_01", PathLayer.Spray, 60, .25f, .55f, 9, 13, 2.5f, prefer: "Debris", debris: true),
            new("bolt.b.cloud", Particles + "FX_Portal_Sphere_01", PathLayer.Cloud, 40, .15f, .8f, .3f, 1f, .4f, 1.4f, "Spark"),

            new("hoarfrost.flash", Particles + "FX_Snow_01", PathLayer.Flash, 1, 1.5f, .12f, mask: "SnowFlake2"),
            new("hoarfrost.flurry", Particles + "FX_Snow_01", PathLayer.Cloud, 96, .29f, .8f, .45f, 1.2f,
                .25f, 4f, tint: 0xA9D7EC, mask: "SnowFlake"),
            new("hoarfrost.light", Particles + "FX_Snow_01", PathLayer.Trail, 22, .21f, .85f, .45f, .9f,
                .25f, 4f, tint: 0x8EC2E3, mask: "SnowFlake2"),
            new("hoarfrost.a.whirl", Particles + "FX_Snow_01", PathLayer.Cloud, 12, .48f, .45f, .3f, 1f,
                radius: 1.8f, tint: Lane2Pale, mask: "SnowFlake2"),
            new("hoarfrost.a.spray", Particles + "FX_Snow_01", PathLayer.Spray, 28, .32f, .5f, 4f, 7f, 1.3f,
                radius: 2f, tint: 0x9CCFE8, mask: "SnowFlake"),
            new("hoarfrost.a.ground", Particles + "FX_Snow_01", PathLayer.Mark, 1, 7.6f, 14f,
                tint: 0xB0D5E8, mask: "GroundCrack6", opacity: .8f),
            new("hoarfrost.b.creep", Particles + "FX_Snow_01", PathLayer.Trail, 42, .39f, .65f, .6f, 1.1f,
                radius: 2.8f, tint: 0x92C3E0, mask: "SnowFlake2"),
            new("hoarfrost.b.wake", Particles + "FX_Snow_01", PathLayer.Cloud, 16, .32f, 1.4f, .08f, .23f,
                radius: 1.4f, tint: Lane2Pale, mask: "SnowFlake"),

            new("glacierheart.burst", ToolkitPaths + "Ice Muzzle Flash", PathLayer.Flash, 1, 3f, .08f, prefer: "Flash"),
            new("glacierheart.snow", ToolkitPaths + "Ice Muzzle Flash", PathLayer.Spray, 60, .13f, .5f, 10, 14, 2, prefer: "SnowFlakes"),
            new("glacierheart.steam", Particles + "FX_Steam_02", PathLayer.Cloud, 30, .65f, .6f, .6f, 1.1f, radius: 1.15f),
            new("glacierheart.dart.flash", ToolkitPaths + "Ice Muzzle Flash", PathLayer.Flash, 1, .84f, .08f, prefer: "Flash"),
            new("glacierheart.dart", ToolkitPaths + "Ice Projectile", PathLayer.Core, 6, .75f, .20f, prefer: "Head"),
            new("glacierheart.dart.trail", ToolkitPaths + "Ice Projectile", PathLayer.Trail, 50, .13f, .5f, .6f, 1.4f, prefer: "SnowFlakes"),
            new("glacierheart.a.star", Particles + "FX_Fireworks_Medium_Blue_01", PathLayer.Flash, 1, 3f, .1f, prefer: "Explode"),
            new("glacierheart.a.spray", Particles + "FX_Fireworks_Medium_Blue_01", PathLayer.Spray, 60, .14f, .5f, 12, 15, 2, prefer: "Spark"),
            new("glacierheart.a.glint", Particles + "FX_Confetti_Falling_01", PathLayer.Cloud, 80, .11f, .8f, .4f, 1f, .55f, 2.8f, "Confetti"),
            new("glacierheart.b.flash", DungeonFx + "FX_Gold_Sparkle_01", PathLayer.Flash, 1, 3f, .1f),
            new("glacierheart.b.pillar", Particles + "FX_SunBeam_Small_01", PathLayer.Pillar, 60, 3.5f, .8f, radius: .8f),
            new("glacierheart.b.kick", DungeonFx + "FX_Gold_Sparkle_01", PathLayer.Spray, 20, .1f, .45f, 8, 11, 1.5f),

            new("witchmark.base.star", ToolkitPaths + "Purple Impact", PathLayer.Flash, 1, 1.6f, .08f, prefer: "Glow"),
            new("witchmark.chip", Particles + "FX_ShardMagic_Shooting_01", PathLayer.Spray, 40, .24f, .55f, 9, 13, 2, prefer: "Debris_End", debris: true),
            new("witchmark.base.glints", FortressFx + "FX_Portal_Sparkles", PathLayer.Trail, 60, .11f, .5f, .2f, .8f),
            new("witchmark.base.orbit", Particles + "FX_Sparkle_Orbit_02", PathLayer.Orbit, 20, .11f, 8f, radius: .6f),
            new("witchmark.a.flash", ToolkitPaths + "Holy Aura", PathLayer.Flash, 1, 1.4f, .1f, prefer: "HollySphere"),
            new("witchmark.a.spray", Particles + "FX_Fireworks_01", PathLayer.Spray, 20, .12f, .55f, 10, 14, 2, prefer: "Spark"),
            new("witchmark.b.flash", ToolkitPaths + "Evil Aura", PathLayer.Flash, 1, 2f, .1f, prefer: "AuraCore"),
            new("witchmark.b.spray", Particles + "FX_Portal_Round_01", PathLayer.Spray, 60, .12f, .5f, 8, 11, 1.5f, prefer: "Spark"),

            new("witchfall.strike", Particles + "FX_Electricity_01", PathLayer.Pillar, 1, 9, .23f, radius: 1.8f, tint: 0xE2D9FF),
            new("witchfall.spray", Particles + "FX_Fireworks_Group_01", PathLayer.Spray, 60, .12f, .55f, 12, 15, 2, prefer: "FX_Fireworks_Spark_01"),
            new("witchfall.base.crown", Particles + "FX_LevelUp_01", PathLayer.Spray, 60, .12f, .45f, 8, 11, 1.5f, prefer: "Sparkle"),
            new("witchfall.cloud", DungeonFx + "FX_Dust_Embers_Small_01", PathLayer.Cloud, 60, .14f, .8f, .8f, 2f, radius: 1f),
            new("witchfall.arc", Particles + "FX_Electricity_02", PathLayer.Cloud, 12, .48f, .5f, radius: .7f),
            new("witchfall.fork", DungeonFx + "FX_Electric_01", PathLayer.Cloud, 6, .62f, .3f, radius: .35f),
            new("witchfall.b.flash", ToolkitPaths + "Toon Beam Orange", PathLayer.Flash, 1, 1.6f, .08f, prefer: "Glow"),
            new("witchfall.b.spray", Particles + "FX_Fire_Explosion_01", PathLayer.Spray, 60, .22f, .55f, 10, 14, 2.5f, prefer: "Embers"),
            new("witchfall.a.sandbox.strike", Particles + "FX_Electricity_02", PathLayer.Pillar, 1, 7f, .28f,
                radius: 2.3f, tint: 0xC6A7FF, mask: "Trails/TrailElectric13#vertical"),
            new("witchfall.a.sandbox.sparks", Particles + "FX_Electricity_02", PathLayer.Spray, 30, .30f, .42f, 4f, 8f, 1.3f,
                tint: 0xE2CCFF, mask: "Sparks4#first"),
            new("witchfall.a.sandbox.crack", Particles + "FX_Electricity_02", PathLayer.Mark, 1, 2.8f, .9f,
                tint: 0xAB80DB, mask: "GroundCrack4"),
            new("witchfall.b.sandbox.cloud", Particles + "FX_Smoke_Black_01", PathLayer.Cloud, 13, 2.35f, 1.2f, .15f, .36f,
                radius: 1.25f, tint: 0x221631, mask: "Smoke10#first", opacity: .82f),
            new("witchfall.b.sandbox.rain", Particles + "FX_Electricity_02", PathLayer.Rain, 64, .48f, .54f, 6f, 9f, .3f,
                radius: 1.65f, tint: 0x67508B, mask: "LightingShape#first", opacity: .97f),
            new("witchfall.b.sandbox.burst", Particles + "FX_Smoke_Black_01", PathLayer.Cloud, 24, 1.65f, .78f, .9f, 2.6f,
                radius: 1.2f, tint: 0x392740, mask: "Smoke17#first", opacity: .78f),
            new("witchfall.b.sandbox.scar", Particles + "FX_Smoke_Black_01", PathLayer.Mark, 1, 4f, 3f,
                tint: 0x30213E, mask: "GroundCrack8", opacity: .86f),

            new("redtide.splat", Particles + "FX_BloodSplat_Small_01", PathLayer.Flash, 1, 1f, .06f),
            new("redtide.drops", GenericFx + "FX_Blood_Splatter_01", PathLayer.Spray, 14, .17f, .34f, 4.5f, 7.5f, 2f, prefer: "Drop"),
            new("redtide.crest", Particles + "FX_BloodSplat_Small_01", PathLayer.Cloud, 32, 1.4f, .85f,
                mask: "Splash27", opacity: .98f),
            new("redtide.foam", GenericFx + "FX_Blood_Splatter_01", PathLayer.Cloud, 24, .8f, .85f,
                prefer: "Drop", mask: "Splash17", opacity: .9f),
            new("redtide.a.pool", Particles + "FX_BloodSplat_Small_01", PathLayer.Mark, 3, 2f, .85f,
                mask: "Splash2", opacity: .95f),
            new("redtide.a.flash", Particles + "FX_PowerDraw_Shoot_01", PathLayer.Pillar, 1, 1.9f, .1f, radius: .75f, prefer: "Glow"),
            new("redtide.a.heal", Particles + "FX_PowerDraw_Shoot_01", PathLayer.Pillar, 1, 1.9f, .5f, radius: .75f, prefer: "Glow"),
            new("redtide.a.pull", Particles + "FX_PowerDraw_01", PathLayer.Spray, 60, .11f, .5f, 12, 15, prefer: "Electricity"),
            new("redtide.b.crash", Particles + "FX_Smoke_Trail_Large_01", PathLayer.Flash, 1, 1.8f, .08f),
            new("redtide.b.spray", Particles + "FX_ArtilleryShell_01", PathLayer.Spray, 18, .24f, .5f, 9, 13, 2.5f),
            new("redtide.b.cloud", Particles + "FX_Smoke_Trail_Large_01", PathLayer.Cloud, 10, .25f, .5f, .2f, .8f, .35f, .65f),
            new("redtide.b.shore", DungeonFx + "FX_Lava_Rocks_Still_Large_01", PathLayer.Mark, 3, 1.15f, 4f, radius: .8f),

            new("bloodstones.cut", Particles + "FX_BloodSplat_01", PathLayer.Flash, 1, 1.2f, .06f, prefer: "Splat"),
            new("bloodstones.cut.spray", Particles + "FX_BloodSplat_01", PathLayer.Spray, 25, .15f, .5f, 8, 12, 2.5f, prefer: "Drop"),
            new("bloodstones.trail", Particles + "FX_BloodSplat_01", PathLayer.Trail, 15, .12f, .5f, .3f, .8f, 1f, prefer: "Drop"),
            new("bloodstones.base.ribbon", Particles + "FX_BloodSplat_01", PathLayer.Trail, 1, .50f, .36f,
                prefer: "Splat", mask: "Trails/MagicTrail4", opacity: .99f),
            new("bloodstones.base.splash", Particles + "FX_BloodSplat_01", PathLayer.Flash, 1, 1.85f, .24f,
                prefer: "Splat", mask: "Splash12", opacity: .97f),
            new("bloodstones.hit.drops", Particles + "FX_BloodSplat_01", PathLayer.Spray, 16, .30f, .40f, 3f, 6.5f, 2f,
                prefer: "Drop", mask: "Drop", opacity: .94f),
            new("bloodstones.drip", "Assets/Gravemarch/FX/Sigil/FX_Sigil_bleed_drip", PathLayer.Cloud, 10, .14f, .6f, gravity: 1f, radius: .25f, prefer: "drops"),
            new("bloodstones.a.whirl", ToolkitPaths + "Digital Muzzle Flash", PathLayer.Orbit, 12, .75f, .5f, radius: 2.5f, prefer: "Trail"),
            new("bloodstones.a.answer", RivalsFx + "FX_BloodSplat_FX", PathLayer.Flash, 1, 1.5f, .08f),
            new("bloodstones.a.spray", RivalsFx + "FX_BloodSplat_FX", PathLayer.Spray, 30, .18f, .5f, 10, 10, 2.5f),
            new("bloodstones.b.star", ToolkitPaths + "Digital Proj Impact", PathLayer.Flash, 1, 1.8f, .08f, prefer: "Glow"),
            new("bloodstones.b.spray", ToolkitPaths + "Digital Proj Impact", PathLayer.Spray, 20, .12f, .5f, 10, 14, 2.5f),
            new("bloodstones.b.cloud", ToolkitPaths + "Incinerate Spell", PathLayer.Cloud, 20, .32f, .5f, .7f, 1f, radius: .6f),
            new("bloodstones.b.streak", Particles + "FX_SwordStab_01", PathLayer.Spray, 5, .12f, .5f, 8, 10, 2.5f, prefer: "FX_SwordStab_01"),

            new("spikes.flash", Particles + "FX_Explosion_Large_Dark_01", PathLayer.Cloud, 1, .8f, .22f, prefer: "FX_Explosion_Large_Dark_01", mask: "Smoke10#first", opacity: .46f),
            new("spikes.debris", Particles + "FX_ShardRock_Shooting_01", PathLayer.Spray, 15, .25f, .5f, 9, 13, 2, prefer: "Debris_End", debris: true),
            new("spikes.rocks", DarkFantasyFx + "FX_Rockslide_01", PathLayer.Spray, 10, .3f, .55f, 8, 10, 2.5f, prefer: "FX_Rockslide_01", debris: true),
            new("spikes.a.ring", RivalsFx + "FX_Fire_Circle_01", PathLayer.Spray, 50, .18f, .5f, 8, 11, 2, 1.25f, debris: true),
            new("spikes.b.wave", DarkFantasyFx + "FX_Rockslide_01", PathLayer.Spray, 40, .3f, .6f, 10, 14, 1.5f, 1.75f, prefer: "FX_Rockslide_01", debris: true),
            new("spikes.sandbox.dust", DungeonFx + "FX_Dust_Large_Soft_01", PathLayer.Cloud, 9, .92f, .46f, .5f, 1.5f,
                radius: .38f, tint: 0xB0A086, mask: "Smoke10#first", opacity: .72f),
            new("spikes.sandbox.fork", DungeonFx + "FX_Dust_Large_Soft_01", PathLayer.Spray, 16, .42f, .45f, 2f, 5f, 1.6f,
                radius: .7f, tint: 0xA39278, mask: "Smoke17#first", opacity: .78f),
            new("spikes.sandbox.wave", DungeonFx + "FX_Dust_Large_Soft_01", PathLayer.Cloud, 14, 1.03f, .58f, .65f, 1.8f,
                radius: 1.45f, tint: 0x9E8C73, mask: "Smoke17#first", opacity: .76f),

            new("charnelskull.trail", Particles + "FX_Wind_01", PathLayer.Trail, 30, .21f, .4f, .3f, .8f),
            new("charnelskull.break", "Assets/Gravemarch/FX/Sigil/FX_Sigil_urn_break", PathLayer.Flash, 1, 1.5f, .08f),
            new("charnelskull.fragments", "Assets/Synty/PolygonDarkFortress/Prefabs/Props/SM_Prop_Bone_03",
                PathLayer.Spray, 16, .22f, .42f, 7, 11, 2.5f),
            new("charnelskull.bounce", Particles + "FX_Dust_Blowing_Soft_01", PathLayer.Cloud, 5, .52f, .5f, .15f, .45f, .15f, .42f),
            new("charnelskull.impact.chips", "Assets/Synty/PolygonDarkFortress/Prefabs/Props/SM_Prop_Bone_03", PathLayer.Spray, 10, .24f, .42f, 4f, 7f, 2.2f),
            new("charnelskull.impact.dust", Particles + "FX_Dust_Blowing_Soft_01", PathLayer.Cloud, 2, 1.6f, .53f, .18f, .40f, radius: .12f, tint: 0xC6D0BC),
            new("charnelskull.a.laugh", Particles + "FX_GlowSpot_01", PathLayer.Flash, 1, 2f, .09f, tint: 0xB7C0AE),
            new("charnelskull.a.chips", "Assets/Synty/PolygonDarkFortress/Prefabs/Props/SM_Prop_Bone_03",
                PathLayer.Spray, 50, .28f, .55f, 12f, 15f, 2f),
            new("charnelskull.a.cloud", Particles + "FX_Poison_Green_01", PathLayer.Cloud, 7, .76f, .7f, .2f, .55f, radius: .68f, prefer: "Smoke"),
            new("charnelskull.b.flame", ToolkitPaths + "Thick Smoke", PathLayer.Flash, 1, 1.8f, .10f, tint: 0xB7C0AE),
            new("charnelskull.b.trail", ToolkitPaths + "Thick Smoke", PathLayer.Trail, 38, .20f, .38f, .4f, .9f, tint: 0xA6B4A0),
            new("charnelskull.b.spray", ToolkitPaths + "Thick Smoke", PathLayer.Spray, 12, .15f, .45f, 5, 8, 1.7f, tint: 0xB7C0AE),

            new("staff.flame", GenericFx + "FX_Fire_Card_Small_01", PathLayer.Core, 10, .38f, .72f, .12f, .28f, radius: .07f),
        };

        [MenuItem("Gravemarch/Sorcerer/Bake Staff and Bolt Path FX")]
        public static void BakePathEffects() => StaffPathSources(new Dictionary<string, string>());

        // Every variant is emitted from a private copy. Multiple layers of the same
        // source are allowed only within the owning spell.
        static void ValidatePathSources(Dictionary<string, string> owners)
        {
            var errors = new List<string>();
            foreach (var row in Kits) Register(row.key, row.path);
            foreach (var row in Lane3Art) Register(row.key, row.path, row.guid);
            foreach (var piece in Lane2Art) Register(piece.Key, piece.Path, piece.Guid);
            foreach (var piece in PathPieces) Register(piece.Key, piece.Source);
            if (errors.Count > 0)
                throw new BuildFailedException("Invalid Sorcerer effect sources:\n" + string.Join("\n", errors));

            void Register(string key, string path, string expectedGuid = null)
            {
                string guid = AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets);
                if (string.IsNullOrEmpty(guid))
                    errors.Add($"Missing Sorcerer effect {key} at {path}.");
                else if (expectedGuid != null && expectedGuid != guid)
                    errors.Add($"Sorcerer effect {key} at {path} has GUID {guid} (expected {expectedGuid}).");
                else if (!owners.TryAdd(guid, key) && owners[guid].Split('.')[0] != key.Split('.')[0])
                    errors.Add($"Sorcerer effect {key} at {path} ({guid}) already belongs to {owners[guid]}.");
            }
        }

        static KnightFxSources.Source[] StaffPathSources(Dictionary<string, string> owners)
        {
            ValidatePathSources(owners);
            const string fx = "Assets/Gravemarch/FX";
            if (!AssetDatabase.IsValidFolder(fx + "/Sorcerer")) AssetDatabase.CreateFolder(fx, "Sorcerer");
            if (!AssetDatabase.IsValidFolder(PathArtRoot)) AssetDatabase.CreateFolder(fx + "/Sorcerer", "Paths");
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var staging = new GameObject("Inactive effect copies");
                SceneManager.MoveGameObjectToScene(staging, scene);
                staging.SetActive(false);
                var sources = new List<KnightFxSources.Source>(Lane3PathSources(staging));
                AddLane2PathSources(sources, staging.transform);
                foreach (var piece in PathPieces)
                    sources.Add(BakePathPiece(piece, AssetDatabase.AssetPathToGUID(piece.Source), staging.transform));
                AuditPathMaterials(sources);
                // These kit prefabs also supply particles to the current Path casts.
                // Other kit entries serve legacy previews, other skills, or mesh-only props.
                var spellKits = Kits.Where(row => row.key is "bolt.cast" or "bolt.burst" or "glacierheart.hit")
                    .Select(row => new KnightFxSources.Source { key = row.key, prefab = Load<GameObject>(row.path) });
                ValidateParticleTextures(sources.Concat(spellKits));
                AssetDatabase.SaveAssets();
                return sources.ToArray();
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        static KnightFxSources.Source BakePathPiece(PathPiece piece, string guid, Transform staging)
        {
            var original = Load<GameObject>(piece.Source);
            var renderers = original.GetComponentsInChildren<Renderer>(true);
            var textured = renderers.Where(r => r.sharedMaterials.Any(TexturedPathMaterial)).ToArray();
            bool preferred(Renderer r) => piece.Prefer.Length > 0 &&
                r.name.Contains(piece.Prefer, StringComparison.OrdinalIgnoreCase);
            Renderer donor = piece.Debris ? renderers.OfType<ParticleSystemRenderer>().FirstOrDefault(r =>
                r.renderMode == ParticleSystemRenderMode.Mesh && r.mesh && preferred(r)) : null;
            donor ??= textured.FirstOrDefault(r => preferred(r) && r.name == piece.Prefer)
                ?? textured.FirstOrDefault(preferred) ?? textured.FirstOrDefault();
            var material = donor ? donor.sharedMaterials.FirstOrDefault(TexturedPathMaterial) : null;
            bool rock = piece.Key is "spikes.rocks" or "spikes.b.wave";
            if (rock && (donor is not ParticleSystemRenderer rockRenderer ||
                rockRenderer.renderMode != ParticleSystemRenderMode.Mesh || !rockRenderer.mesh || !material))
                throw new BuildFailedException($"{piece.Key}: missing rock mesh or textured material on {piece.Source}.");
            string mask = piece.Mask ?? PathMask(piece.Key);
            bool supplyMask = !material;
            if (supplyMask)
            {
                material = donor ? donor.sharedMaterial : renderers.Select(r => r.sharedMaterial).FirstOrDefault(m => m && m.shader);
                var slots = mask == null ? new[] { "_BaseMap", "_MainTex", "_MainTexture", "_Texture" } : PathTextureSlots;
                if (!material || !slots.Any(material.HasTexture) ||
                    mask != null && !AssetDatabase.GetAssetPath(material).StartsWith("Assets/", StringComparison.Ordinal))
                    material = Load<Material>(SyntyParticles + (mask != null ? "Materials/FX_Soft_Spot_01.mat" : "Materials/FX_Circle_01.mat"));
            }
            var root = new GameObject(piece.Key);
            root.transform.SetParent(staging, false);
            try
            {
                var node = new GameObject(piece.Layer.ToString());
                node.transform.SetParent(root.transform, false);
                var ps = node.AddComponent<ParticleSystem>();
                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var renderer = node.GetComponent<ParticleSystemRenderer>();
                var tone = PathTone(piece);
                renderer.sharedMaterial = SavePathMaterial(piece.Key, "v3", material, tone,
                    supplyMask: supplyMask, neutral: !rock && piece.Key != "bloodstones.drip", mask: mask,
                    alphaOpacity: piece.Opacity, useMainProperty: piece.Mask != null);
                ConfigurePathEmitter(piece, ps, renderer, donor, mask != null);
                if (piece.Key == "bolt.a.dart")
                {
                    BakeSplinterTrail(root, renderer.sharedMaterial);
                    LogPathPiece(piece.Key, "streak", piece.Source, "#28C7A5", "1.2 m at 22 m/s", "1 ribbon", "0.055 s + fading particles");
                }
                if (piece.Key == "bloodstones.base.ribbon")
                {
                    var trail = root.AddComponent<TrailRenderer>();
                    trail.sharedMaterial = renderer.sharedMaterial;
                    trail.emitting = true;
                    trail.time = piece.Life;
                    trail.minVertexDistance = .04f;
                    trail.widthCurve = AnimationCurve.Linear(0f, piece.Size, 1f, .025f);
                    trail.endColor = Color.clear;
                    trail.shadowCastingMode = ShadowCastingMode.Off;
                    Object.DestroyImmediate(node);
                }
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PathArtRoot}/{piece.Key}.prefab");
                if (!prefab) throw new BuildFailedException($"Could not bake Sorcerer effect {piece.Key}.");
                string count = piece.Layer is PathLayer.Trail or PathLayer.Core or PathLayer.Rain ||
                    piece.Key == "glacierheart.b.pillar" ? $"{piece.Count}/s" : piece.Count.ToString();
                string life = piece.Key == "bolt.cloud" ? "0.56?0.8 s" : $"{piece.Life:G} s";
                LogPathPiece(piece.Key, piece.Layer.ToString(), piece.Source, $"#{ColorUtility.ToHtmlStringRGB(tone)}",
                    $"{piece.Size:G} m, radius {piece.Radius:G} m", count, life);
                return new KnightFxSources.Source { key = piece.Key, path = piece.Source, guid = guid, prefab = prefab, scaleCap = 1f };
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void BakeSplinterTrail(GameObject root, Material material)
        {
            var trail = root.AddComponent<TrailRenderer>();
            trail.sharedMaterial = material;
            trail.time = .055f; // 1.2 m at 22 m/s.
            trail.minVertexDistance = .03f;
            trail.widthCurve = AnimationCurve.Linear(0f, .13f, 1f, .015f);
            trail.startColor = PaleTeal;
            trail.endColor = Color.clear;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Color PathTone(PathPiece piece)
        {
            string key = piece.Key;
            Color tone = piece.Tint != 0 ? Lane2Colour(piece.Tint) : key.Split('.')[0] switch
            {
                "hoarfrost" or "glacierheart" => Lane2Colour(Lane2Frost),
                "witchmark" or "witchfall" => Lane2Colour(Lane2Hex),
                "redtide" or "bloodstones" => Lane3Wine,
                "spikes" or "charnelskull" => Lane3Ivory,
                _ => Teal
            };
            if (key is "spikes.flash" or "spikes.rocks" or "spikes.b.wave" or "spikes.a.ring" or "spikes.debris")
                return new Color32(104, 85, 65, 255);
            if (key == "redtide.foam") return new Color32(169, 55, 62, 255);
            if (key == "redtide.a.pool") return new Color32(87, 16, 29, 255);
            if (key is "bloodstones.base.ribbon" or "bloodstones.base.splash" or "bloodstones.hit.drops")
                return new Color32(184, 37, 29, 255);
            if (IsPathBlood(key))
                return key is "bloodstones.trail" or "bloodstones.drip" or "redtide.b.shore"
                    ? new Color32(122, 15, 26, 255)
                    : piece.Layer is PathLayer.Flash or PathLayer.Pillar || key == "bloodstones.a.whirl"
                        ? new Color32(176, 24, 40, 255) : Lane3Wine;
            if (piece.Layer == PathLayer.Flash && !key.StartsWith("charnelskull.", StringComparison.Ordinal))
                tone = Color.Lerp(Color.white, tone, .27f);
            if (key == "glacierheart.b.flash") tone = Lane2Colour(Lane2Pale) * 2f;
            if (key is "bolt.comet" or "bolt.b.orb") tone = new Color(.40f, 1.18f, .94f);
            if (key == "bolt.b.halo") tone = new Color(.11f, .68f, .50f);
            if (key == "witchfall.base.crown") tone = Color.Lerp(tone, Color.white, .4f);
            if (key == "glacierheart.steam") tone = Lane2Colour(Lane2Pale);
            if (key is "charnelskull.trail" or "charnelskull.bounce" or "charnelskull.break")
                tone = new Color32(182, 180, 168, 255);
            if (key == "charnelskull.a.cloud") tone = new Color32(165, 175, 157, 255);
            return tone;
        }

        static void ConfigurePathEmitter(PathPiece piece, ParticleSystem ps, ParticleSystemRenderer renderer, Renderer donor, bool replaceMask)
        {
            bool trail = piece.Layer == PathLayer.Trail;
            bool rain = piece.Layer == PathLayer.Rain;
            bool stream = trail || rain || piece.Layer == PathLayer.Core || piece.Key == "glacierheart.b.pillar";
            bool upright = piece.Layer == PathLayer.Pillar;
            bool flat = piece.Layer == PathLayer.Mark;
            bool boltHead = piece.Key is "bolt.comet" or "bolt.b.orb" or "bolt.b.halo";
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = stream;
            main.duration = stream ? 1f : .2f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.startLifetime = piece.Key == "bolt.cloud" ? new ParticleSystem.MinMaxCurve(.56f, .8f) : piece.Life;
            main.startColor = Color.white;
            main.startSpeed = new ParticleSystem.MinMaxCurve(piece.Low, piece.High);
            main.gravityModifier = piece.Gravity;
            // Width and offsets are edited in hierarchy space. Dynamic sparks keep
            // their speed and size when the owning look gets first-cast emphasis.
            main.scalingMode = piece.Layer is PathLayer.Spray or PathLayer.Cloud ? ParticleSystemScalingMode.Shape :
                ParticleSystemScalingMode.Hierarchy;
            main.simulationSpace = trail || piece.Layer == PathLayer.Spray ? ParticleSystemSimulationSpace.World :
                ParticleSystemSimulationSpace.Local;
            main.maxParticles = boltHead ? 1 : stream ? Mathf.CeilToInt(piece.Count * piece.Life) + 2 : piece.Count;
            main.startSize = piece.Layer is PathLayer.Cloud or PathLayer.Spray or PathLayer.Trail
                ? new ParticleSystem.MinMaxCurve(piece.Size * .67f, piece.Size * 1.33f) : piece.Size;
            if (piece.Mask != null && piece.Layer is PathLayer.Cloud or PathLayer.Spray)
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
            if (piece.Key == "charnelskull.impact.dust")
                main.startSize = new ParticleSystem.MinMaxCurve(1.48f, 1.68f);
            renderer.renderMode = flat ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            if (upright)
            {
                renderer.alignment = ParticleSystemRenderSpace.Local;
                main.startSize3D = true;
                main.startSizeX = piece.Radius;
                main.startSizeY = piece.Size;
                main.startSizeZ = main.startSizeX;
                ps.transform.localPosition = Vector3.up * (piece.Size * .5f);
            }
            if (piece.Key is "bolt.comet.trail" or "bolt.a.spray" or "bolt.b.rain" or "redtide.b.spray" or "redtide.drops")
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 1.25f;
                renderer.velocityScale = .12f;
            }
            Mesh[] debrisMeshes = null;
            if (piece.Debris && donor is ParticleSystemRenderer particle && particle.mesh &&
                particle.renderMode == ParticleSystemRenderMode.Mesh)
            {
                debrisMeshes = new Mesh[particle.meshCount];
                particle.GetMeshes(debrisMeshes);
            }
            if (piece.Key is "charnelskull.fragments" or "charnelskull.impact.chips" or "charnelskull.a.chips")
            {
                var bone = donor ? donor.GetComponent<MeshFilter>() : null;
                if (!bone || !bone.sharedMesh)
                    throw new BuildFailedException($"Missing bone chip mesh on {piece.Source}.");
                debrisMeshes = new[] { bone.sharedMesh };
            }
            if (debrisMeshes != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.SetMeshes(debrisMeshes);
                var size = debrisMeshes[0].bounds.size;
                float normal = Mathf.Max(size.x, size.y, size.z);
                main.startSize = new ParticleSystem.MinMaxCurve(piece.Size * .67f / normal, piece.Size * 1.33f / normal);
                main.startRotation3D = true;
                main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationY = main.startRotationX;
                var rotation = ps.rotationOverLifetime;
                rotation.enabled = true;
                rotation.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
            }
            if (!replaceMask && donor is ParticleSystemRenderer source)
            {
                var original = source.GetComponent<ParticleSystem>().textureSheetAnimation;
                if (original.enabled && original.mode == ParticleSystemAnimationMode.Grid)
                {
                    var sheet = ps.textureSheetAnimation;
                    sheet.enabled = true;
                    sheet.numTilesX = original.numTilesX;
                    sheet.numTilesY = original.numTilesY;
                    sheet.animation = original.animation;
                    sheet.frameOverTime = original.frameOverTime;
                    sheet.startFrame = original.startFrame;
                }
            }

            var shape = ps.shape;
            shape.enabled = piece.Radius > 0f || piece.Layer is PathLayer.Spray or PathLayer.Trail;
            shape.radius = Mathf.Max(.025f, piece.Radius);
            shape.shapeType = piece.Layer switch
            {
                PathLayer.Spray => ParticleSystemShapeType.Cone,
                PathLayer.Orbit => ParticleSystemShapeType.Circle,
                PathLayer.Cloud => ParticleSystemShapeType.Sphere,
                _ => ParticleSystemShapeType.Sphere
            };
            if (piece.Layer == PathLayer.Spray)
            {
                shape.rotation = new Vector3(-90f, 0f, 0f);
                shape.angle = piece.Key switch
                {
                    "redtide.a.pull" => 6f,
                    "redtide.drops" or "bloodstones.cut.spray" or "bloodstones.hit.drops" or "spikes.debris" => 22f,
                    _ => 67f
                };
                if (piece.Key is "redtide.a.pull" or "redtide.drops" or "bloodstones.cut.spray" or "bloodstones.hit.drops" or "spikes.debris")
                    shape.rotation = new Vector3(piece.Key == "redtide.a.pull" ? 0f : -28f, 0f, 0f);
                if (piece.Key == "charnelskull.a.chips")
                {
                    shape.shapeType = ParticleSystemShapeType.Hemisphere;
                    shape.radius = .08f;
                }
                var drag = ps.limitVelocityOverLifetime;
                drag.enabled = piece.Key != "redtide.a.pull";
                drag.limit = 20f;
                drag.drag = piece.Key == "bolt.a.spray" ? 2.8f : .8f;
            }
            if (piece.Layer is PathLayer.Orbit or PathLayer.Mark)
            {
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.rotation = new Vector3(90f, 0f, 0f);
                shape.radiusThickness = piece.Layer == PathLayer.Orbit ? 0f : 1f;
                if (piece.Layer == PathLayer.Orbit)
                {
                    shape.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;
                    if (piece.Key == "bloodstones.a.whirl")
                    {
                        renderer.renderMode = ParticleSystemRenderMode.Stretch;
                        renderer.lengthScale = 2.6f;
                        renderer.velocityScale = .16f;
                        var velocity = ps.velocityOverLifetime;
                        velocity.enabled = true;
                        velocity.orbitalY = 3.2f;
                    }
                }
            }
            if (trail)
            {
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.rotation = new Vector3(0f, 180f, 0f);
                shape.angle = 20f;
            }
            if (piece.Key == "staff.flame")
            {
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.rotation = new Vector3(-90f, 0f, 0f);
                shape.angle = 8f;
            }
            if (piece.Key == "bolt.b.rain")
            {
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.rotation = new Vector3(90f, 0f, 0f);
                shape.angle = 7f;
                shape.radius = .32f;
            }
            if (rain)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 2.1f;
                renderer.velocityScale = .06f;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.rotation = new Vector3(90f, 0f, 0f);
                shape.angle = 7f;
                ps.transform.localPosition = Vector3.up * 3.8f;
            }
            if (piece.Key == "witchfall.a.sandbox.strike")
            {
                renderer.renderMode = ParticleSystemRenderMode.VerticalBillboard;
                renderer.alignment = ParticleSystemRenderSpace.View;
            }
            if (piece.Key == "witchfall.b.sandbox.cloud")
            {
                ps.transform.localPosition = Vector3.up * 3.8f;
                shape.scale = new Vector3(1f, .32f, 1f);
            }
            if (piece.Key is "spikes.sandbox.dust" or "spikes.sandbox.wave" or "witchfall.b.sandbox.burst")
                shape.scale = new Vector3(1f, .32f, 1f);
            if (piece.Key is "hoarfrost.b.creep" or "hoarfrost.b.wake")
            {
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.rotation = new Vector3(90f, 0f, 0f);
                shape.radiusThickness = 1f;
                ps.transform.localPosition = Vector3.up * .32f;
            }
            if (piece.Key.StartsWith("hoarfrost.", StringComparison.Ordinal) && piece.Radius == 4f)
            {
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.rotation = new Vector3(90, 0, 0);
                shape.radiusThickness = 1f;
                ps.transform.localPosition = Vector3.up * 1.6f;
            }
            if (upright && piece.Key != "glacierheart.b.pillar") shape.enabled = false;
            if (piece.Key == "glacierheart.b.pillar") shape.radius = .17f;
            if (piece.Key == "glacierheart.steam") shape.scale = new Vector3(1f, .35f, 1f);
            if (piece.Key == "witchfall.cloud")
            {
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 12f;
                shape.rotation = new Vector3(-90f, 0f, 0f);
            }

            var emission = ps.emission;
            emission.rateOverTime = stream && !boltHead ? piece.Count : 0f;
            if (!stream || piece.Layer == PathLayer.Core && !boltHead && piece.Key != "staff.flame")
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(stream ? 1 : piece.Count)) });
            var fade = ps.colorOverLifetime;
            var gradient = new Gradient();
            float endAlpha = boltHead ? 1f : piece.Layer is PathLayer.Orbit or PathLayer.Mark ? .7f : 0f;
            if (piece.Mask != null && flat) endAlpha = 0f;
            if (piece.Key == "glacierheart.steam") endAlpha = .05f;
            float peak = piece.Key switch
            {
                "staff.flame" => .34f,
                "glacierheart.steam" => .45f,
                "glacierheart.b.pillar" => .16f,
                _ => 1f
            };
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(piece.Key == "staff.flame" ? 0f : piece.Key == "glacierheart.steam" ? .2f : peak, 0f),
                    new GradientAlphaKey(peak, .52f), new GradientAlphaKey(endAlpha, 1f) });
            fade.enabled = true;
            fade.color = gradient;
        }

        static void LogPathMeshPieces(SorcererCatalogue cat)
        {
            string frost = AssetDatabase.GetAssetPath(cat.iceSpikes[0]);
            string heart = AssetDatabase.GetAssetPath(cat.iceCore);
            string skull = cat.effects.First(effect => effect.key == "charnelskull.skull").path;
            string gem = Lane3Art.Single(art => art.key == Lane3Gem).path;
            LogPathPiece("hoarfrost", "landing ice", frost, "#4A90C4", "0.15?0.4 m", "40", "0.55 s");
            LogPathPiece("hoarfrost", "tick ice", frost, "#4A90C4", "0.15?0.4 m", "8 per tick", "0.55 s");
            LogPathPiece("hoarfrost.a", "freeze and Breaking Ice", frost, "#CFEFFF", "0.15?0.4 m", "6 / 12 per foe", "0.55 s");
            LogPathPiece("hoarfrost.b", "rim ice", frost, "#4A90C4", "0.15?0.4 m", "20/s", "0.55 s");
            LogPathPiece("glacierheart", "Heart fragments", heart, "#4A90C4", "0.15?0.4 m", "30", "0.55 s");
            LogPathPiece("glacierheart", "dart ice", frost, "#4A90C4", "0.15?0.4 m", "10 per hit", "0.55 s");
            LogPathPiece("glacierheart.a", "wake needles and burst spears", frost, "#CFEFFF", "0.58–0.8 / 0.6 m", "1 per 0.5 m / 12",
                "2.58 s / spear flight");
            LogPathPiece("glacierheart.a", "cage ice", frost, "#CFEFFF", "0.15?0.4 m", "6 per cluster", "0.55 s");
            LogPathPiece("glacierheart.b", "crown", frost, "#4A90C4", "2.2 m", "4", "4?6 s + duration upgrades");
            LogPathPiece("glacierheart.b", "landing mesh spray", heart, "#4A90C4", "0.15?0.4 m", "40", "0.55 s");
            LogPathPiece("bloodstones.b", "gem chips", gem, "#6B1A2E", "0.15?0.4 m", "20", "0.55 s");
            LogPathPiece("spikes", "tusks", Tusk, "#D8CDB4", "1.9 m", "4?7", "1.015 s");
            LogPathPiece("spikes", "grit", Tusk, "#D8CDB4", "0.15?0.4 m", "10 per tusk", "0.5 s");
            LogPathPiece("spikes.a", "Standing Graves chips", Tusk, "#D8CDB4", "0.15?0.4 m", "4/s per tusk", "0.55 s");
            LogPathPiece("spikes.b", "rank and runner tusks", Tusk, "#D8CDB4", "1.6?2.8 m / 0.5 m", "3?4 ranks / 1 runner between ranks",
                "0.9 s / 1.015 s");
            LogPathPiece("charnelskull", "skull", skull, "#D8CDB4", $"{SorcererProps.SkullWidth:g} m", "1", "flight");
        }

        static void LogPathPiece(string key, string layer, string source, string tint, string scale, string count, string lifetime)
        {
            string[] parts = key.Split('.');
            string look = parts[0] == "staff" ? "staff" : parts.Length > 1 && parts[1] is "a" or "b"
                ? parts[0] + "." + parts[1] : parts[0] + ".base";
            Debug.Log($"[SorcFx Bake] look={look} piece={key} layer={layer} source={source} tint={tint} scale={scale} count={count} lifetime={lifetime}");
        }

        static void LogAuthoredPath(GameObject prefab, string source, string tint, string scale, string life)
        {
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled || prefab.name == Lane3Skull))
            {
                var system = renderer.GetComponent<ParticleSystem>();
                LogPathPiece(prefab.name, renderer.name, source, tint, scale,
                    system ? $"authored, cap {system.main.maxParticles}" : "1 mesh", life);
            }
        }

        static bool TexturedPathMaterial(Material material)
        {
            if (!material || !material.shader) return false;
            bool Assigned(string key) => material.HasTexture(key) && material.GetTexture(key) is Texture texture &&
                AssetDatabase.GetAssetPath(texture).StartsWith("Assets/", StringComparison.Ordinal);
            if (material.HasTexture("_Shape2Tex"))
                return Assigned("_MainTex") || material.IsKeywordEnabled("SHAPE2_ON") && Assigned("_Shape2Tex") ||
                    material.IsKeywordEnabled("SHAPE3_ON") && Assigned("_Shape3Tex");
            return new[] { "_BaseMap", "_MainTex", "_MainTexture", "_ColorMap", "_BaseColorMap", "_Albedo", "_Albedo_Map", "_Texture" }.Any(Assigned);
        }

        static readonly string[] PathTextureSlots =
        {
            "_BaseMap", "_MainTex", "_MainTexture", "_Texture", "_Albedo_Map", "_ColorMap", "_BaseColorMap", "_Albedo"
        };
        static readonly string[] PathTintSlots = { "_BaseColor", "_Color", "_TintColor", "_MainColor", "_Color_Tint" };

        static bool IsPathBlood(string key) => key.StartsWith("redtide.", StringComparison.Ordinal) ||
            key.StartsWith("bloodstones.", StringComparison.Ordinal);

        // These carriers need a single silhouette instead of a mesh, sprite sheet, or
        // an authored shader that depends on the donor's custom vertex streams.
        static string PathMask(string key) => key switch
        {
            "bolt.comet" => "Glow",
            "bolt.b.orb" => "Glow7",
            "bolt.b.halo" => "Glow10",
            "bolt.hit" => "Impact12",
            "bolt.a.split" => "Impact17",
            "bolt.comet.trail" or "bolt.contact" or "bolt.a.spray" or "bolt.a.cloud" or "bolt.a.dart" or "bolt.b.rain"
                => "sparkle",
            "redtide.a.flash" or "redtide.a.heal" => "Trails/FlameTrail4",
            "redtide.a.pull" => "Trails/SmokeTrail3",
            "redtide.drops" or "redtide.b.spray" => "Drop",
            "redtide.b.crash" or "redtide.splat" => "Splash17",
            "redtide.b.cloud" => "Splash24",
            "redtide.b.shore" => "Splash2",
            "bloodstones.cut" or "bloodstones.a.answer" => "Splash9#first",
            "bloodstones.cut.spray" or "bloodstones.trail" or "bloodstones.a.spray" => "Splash20",
            "bloodstones.b.star" => "Splash23",
            "bloodstones.b.spray" or "bloodstones.b.cloud" => "Splash26",
            "bloodstones.b.streak" or "bloodstones.a.whirl" => "Trails/MagicTrail4",
            "charnelskull.trail" or "charnelskull.bounce" or "charnelskull.impact.dust" => "Smoke10#first",
            "charnelskull.break" => "Impact28",
            "charnelskull.a.laugh" => "Impact35",
            "charnelskull.a.cloud" or "charnelskull.b.trail" => "Smoke17#first",
            "charnelskull.b.flame" => "Smoke10#first",
            "charnelskull.b.spray" => "Sparks4#first",
            _ => null
        };

        static Texture2D PathAlphaMask(string key, string name)
        {
            if (name == "sparkle")
                return Load<Texture2D>(SyntyParticles + "Textures/PolygonParticles_Sparkle_01.png");
            bool firstTile = name.EndsWith("#first", StringComparison.Ordinal);
            bool vertical = name.EndsWith("#vertical", StringComparison.Ordinal);
            if (firstTile) name = name.Substring(0, name.Length - "#first".Length);
            if (vertical) name = name.Substring(0, name.Length - "#vertical".Length);
            if (!name.Contains('/')) name = "Shapes/" + name;
            string source = Plasma + "Demo & Assets/Textures/" + name + ".png";
            string maskName = Path.GetFileNameWithoutExtension(source);
            // These layers replaced their old masks. Give the baked textures new
            // paths so the rebake cannot reuse either of the earlier silhouettes.
            string suffix = key is "redtide.crest" or "bloodstones.hit.drops" ? "_" + maskName : "";
            string path = $"{PathArtRoot}/{key}_alpha{suffix}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing) return existing;
            var readable = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(readable, File.ReadAllBytes(source)))
                    throw new BuildFailedException($"Could not decode the mask for {key} at {source}.");
                var input = readable.GetPixels32();
                int width = firstTile ? readable.width / 2 : readable.width;
                int height = firstTile ? readable.height / 2 : readable.height;
                int outputWidth = vertical ? height : width;
                int outputHeight = vertical ? width : height;
                var pixels = new Color32[outputWidth * outputHeight];
                for (int y = 0; y < outputHeight; y++)
                    for (int x = 0; x < outputWidth; x++)
                    {
                        int sourceX = vertical ? y : x;
                        int sourceY = vertical ? height - 1 - x : y + (firstTile ? height : 0);
                        var value = input[sourceX + sourceY * readable.width];
                        byte alpha = (byte)(Mathf.Max(value.r, Mathf.Max(value.g, value.b)) * value.a / 255);
                        pixels[x + y * outputWidth] = new Color32(255, 255, 255, alpha);
                    }
                var mask = new Texture2D(outputWidth, outputHeight, TextureFormat.RGBA32, true)
                {
                    name = key + " alpha from " + maskName,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                mask.SetPixels32(pixels);
                mask.Apply();
                AssetDatabase.CreateAsset(mask, path);
                return mask;
            }
            finally { Object.DestroyImmediate(readable); }
        }

        static Color32[] ReadPathSurface(string source, out int width, out int height)
        {
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(image, File.ReadAllBytes(source)))
                    throw new BuildFailedException($"Could not decode Sorcerer surface at {source}.");
                width = image.width;
                height = image.height;
                return image.GetPixels32();
            }
            finally { Object.DestroyImmediate(image); }
        }

        static Texture2D SavePathSurface(string path, int width, int height, Color32[] pixels)
        {
            var surface = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                name = Path.GetFileNameWithoutExtension(path),
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            surface.SetPixels32(pixels);
            surface.Apply();
            AssetDatabase.CreateAsset(surface, path);
            return surface;
        }

        static Material SavePathMaterial(string key, string layer, Material source, Color tone,
            bool supplyMask = false, bool neutral = true, string mask = null, float alphaOpacity = 0f, bool useMainProperty = false)
        {
            var copy = new Material(source);
            if (mask != null)
            {
                var texture = PathAlphaMask(key, mask);
                string slot = useMainProperty ? MainParticleTextureSlot(copy) : PathTextureSlots.FirstOrDefault(copy.HasTexture);
                if (slot == null) throw new BuildFailedException($"{key}: {copy.shader.name} has no main texture property.");
                copy.SetTexture(slot, texture);
                copy.SetTextureScale(slot, Vector2.one);
                copy.SetTextureOffset(slot, Vector2.zero);
                if (copy.HasFloat("_SrcMode"))
                {
                    copy.shaderKeywords = Array.Empty<string>();
                    foreach (string weight in new[] { "_ShapeAlphaWeight", "_ShapeColorWeight", "_Shape1Weight" })
                        if (copy.HasFloat(weight)) copy.SetFloat(weight, 1f);
                    if (copy.HasColor("_ShapeColor")) copy.SetColor("_ShapeColor", Color.white);
                }
                float opacity = key switch
                {
                    "charnelskull.trail" or "charnelskull.b.trail" => .18f,
                    "charnelskull.bounce" or "charnelskull.a.cloud" => .08f,
                    "charnelskull.impact.dust" => .24f,
                    "charnelskull.break" or "charnelskull.a.laugh" or "charnelskull.b.flame" => .42f,
                    "charnelskull.b.spray" => .38f,
                    "redtide.a.flash" or "redtide.a.heal" => .48f,
                    "bloodstones.a.whirl" => .68f,
                    _ => IsPathBlood(key) ? .78f : 1f
                };
                SetPathBlend(copy, alphaOpacity > 0f || IsPathBlood(key) || key.StartsWith("charnelskull.", StringComparison.Ordinal)
                    ? BlendMode.OneMinusSrcAlpha : BlendMode.One);
                SetPathPigment(copy, tone, alphaOpacity > 0f ? alphaOpacity : opacity);
            }
            else if (IsPathBlood(key))
            {
                SetPathBlend(copy, BlendMode.OneMinusSrcAlpha);
                SetPathPigment(copy, tone, .75f);
            }
            else
            {
                if (supplyMask || source.name == "FX_Rainbow_01")
                {
                    string maskName = key == "glacierheart.steam" ? "FX_Soft_Spot_01" : "FX_Circle_01";
                    var neutralMask = Load<Material>(SyntyParticles + $"Materials/{maskName}.mat");
                    var texture = SorcererCatalogue.Atlas(neutralMask);
                    foreach (string property in new[] { "_BaseMap", "_MainTex", "_MainTexture", "_Texture" })
                        if (copy.HasTexture(property) && texture) copy.SetTexture(property, texture);
                }
                TintPathMaterial(copy, tone, neutralMaps: neutral);
            }
            string path = $"{PathArtRoot}/{key}_{layer}.mat";
            var saved = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!saved) { AssetDatabase.CreateAsset(copy, path); return copy; }
            EditorUtility.CopySerialized(copy, saved);
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(copy);
            return saved;
        }

        static void SetPathBlend(Material material, BlendMode destination)
        {
            void Set(string key, float value)
            {
                if (material.HasFloat(key)) material.SetFloat(key, value);
            }
            Set("_Surface", 1f);
            Set("_BUILTIN_Surface", 1f);
            Set("_Blend", destination == BlendMode.One ? 2f : 0f);
            Set("_BUILTIN_Blend", destination == BlendMode.One ? 2f : 0f);
            Set("_SrcBlend", (int)BlendMode.SrcAlpha);
            Set("_DstBlend", (int)destination);
            Set("_SrcBlendAlpha", (int)BlendMode.One);
            Set("_DstBlendAlpha", (int)destination);
            Set("_BUILTIN_SrcBlend", (int)BlendMode.SrcAlpha);
            Set("_BUILTIN_DstBlend", (int)destination);
            Set("_SrcMode", (int)BlendMode.SrcAlpha);
            Set("_DstMode", (int)destination);
            Set("_ZWrite", 0f);
            Set("_BUILTIN_ZWrite", 0f);
            Set("_ZWriteControl", 0f);
            Set("_Opaque", destination == BlendMode.OneMinusSrcAlpha ? 1f : 0f);
            Set("_AlphaClip", 0f);
            Set("_ColorMode", 0f);
            if (material.HasVector("_BaseColorAddSubDiff")) material.SetVector("_BaseColorAddSubDiff", Vector4.zero);
            foreach (string keyword in new[] { "_ALPHATEST_ON", "_ALPHAPREMULTIPLY_ON", "_ALPHAMODULATE_ON",
                "_COLORADDSUBDIFF_ON", "_COLOROVERLAY_ON", "_COLORCOLOR_ON", "_EMISSION", "_EMISSION_ON",
                "ADDITIVECONFIG_ON", "PREMULTIPLYALPHA_ON", "PREMULTIPLYCOLOR_ON", "GLOW_ON", "HDRBOOST_ON",
                "COLORRAMP_ON", "COLORRAMPGRADIENT_ON", "COLORGRADING_ON", "BACKFACETINT_ON" })
                material.DisableKeyword(keyword);
            if (material.HasFloat("_Surface")) material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = Mathf.Max((int)RenderQueue.Transparent, material.renderQueue);
        }

        static void SetPathPigment(Material material, Color tone, float opacity)
        {
            bool toolkit = material.HasFloat("_SrcMode");
            tone.a = toolkit ? 1f : opacity;
            foreach (string property in PathTintSlots)
            {
                if (toolkit && property != "_Color") continue;
                if (material.HasColor(property)) material.SetColor(property, tone);
                else if (material.HasVector(property)) material.SetVector(property, tone);
            }
            if (material.HasFloat("_Alpha")) material.SetFloat("_Alpha", opacity);
            if (material.HasColor("_EmissionColor")) material.SetColor("_EmissionColor", Color.black);
            if (material.HasColor("_Emission_Color")) material.SetColor("_Emission_Color", Color.black);
            if (material.HasFloat("_Enable_Emission")) material.SetFloat("_Enable_Emission", 0f);
            if (!material.HasFloat("_Opaque") || !material.HasColor("_ColorCore")) return;
            material.SetFloat("_NoiseAmt", 0f);
            material.SetFloat("_Cut", .02f);
            material.SetFloat("_Soft", .22f);
            material.SetFloat("_Wipe", 0f);
            material.SetColor("_ColorEdge", tone * .70f);
            material.SetColor("_ColorMid", tone);
            material.SetColor("_ColorCore", tone);
        }

        static void AuditPathMaterials(IEnumerable<KnightFxSources.Source> sources)
        {
            var checkedMaterials = new HashSet<Material>();
            foreach (var source in sources)
                foreach (var renderer in source.prefab.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled))
                {
                    var materials = renderer.sharedMaterials.AsEnumerable();
                    if (renderer is ParticleSystemRenderer particle)
                    {
                        materials = particle.renderMode != ParticleSystemRenderMode.None
                            ? materials.Take(1) : Enumerable.Empty<Material>();
                        if (particle.GetComponent<ParticleSystem>().trails.enabled) materials = materials.Append(particle.trailMaterial);
                    }
                    foreach (var material in materials)
                    {
                        if (!material) continue;
                        bool mesh = renderer is MeshRenderer or SkinnedMeshRenderer ||
                            renderer is ParticleSystemRenderer pr && pr.renderMode == ParticleSystemRenderMode.Mesh;
                        if (mesh || PathPieces.Any(p => p.Key == source.key && p.Debris))
                            CheckNeutralDebris(source.key, material);
                        if (!checkedMaterials.Add(material)) continue;
                        bool transparent = material.HasFloat("_Surface") ? material.GetFloat("_Surface") > .5f :
                            material.GetTag("RenderType", false) == "Transparent" || material.renderQueue >= (int)RenderQueue.Transparent;
                        bool baked = AssetDatabase.GetAssetPath(material).StartsWith(PathArtRoot + "/", StringComparison.Ordinal);
                        if (transparent && baked)
                        {
                            if (material.HasFloat("_ZWrite") && material.GetFloat("_ZWrite") != 0f)
                            {
                                material.SetFloat("_ZWrite", 0f);
                                EditorUtility.SetDirty(material);
                            }
                            if (material.renderQueue < (int)RenderQueue.Transparent)
                            {
                                material.renderQueue = (int)RenderQueue.Transparent;
                                EditorUtility.SetDirty(material);
                            }
                        }
                        string Blend(string toolkitProperty, string urpProperty) =>
                            material.HasFloat(toolkitProperty) ? ((BlendMode)material.GetFloat(toolkitProperty)).ToString() :
                            material.HasFloat(urpProperty) ? ((BlendMode)material.GetFloat(urpProperty)).ToString() : "shader";
                        string texture = PathTextureSlots.Concat(new[] { "_Shape2Tex", "_Shape3Tex" })
                            .Where(material.HasTexture).Select(slot => AssetDatabase.GetAssetPath(material.GetTexture(slot)))
                            .FirstOrDefault(path => !string.IsNullOrEmpty(path)) ?? "(shader default)";
                        var colors = PathTintSlots.Concat(new[] { "_ColorEdge", "_ColorMid", "_ColorCore" })
                            .Where(p => material.HasColor(p) || material.HasVector(p))
                            .Select(p => p + "=" + (material.HasColor(p) ? material.GetColor(p) : (Color)material.GetVector(p)).ToString("F3"));
                        string zWrite = material.HasFloat("_ZWrite") ? material.GetFloat("_ZWrite").ToString("G") : "shader";
                        string alpha = material.HasFloat("_Alpha") ? material.GetFloat("_Alpha").ToString("G") : "colour";
                        Debug.Log($"[SorcFx Path Material] {source.key} {AssetDatabase.GetAssetPath(material)} shader={material.shader.name}" +
                            $" surface={(transparent ? "transparent" : "opaque")} blend={Blend("_SrcMode", "_SrcBlend")}/{Blend("_DstMode", "_DstBlend")}" +
                            $" zwrite={zWrite} queue={material.renderQueue} main={texture} colour={string.Join(",", colors)} alpha={alpha}");
                    }
                }
        }

        static void CheckNeutralDebris(string key, Material material)
        {
            // Authored luminous magic, ice crystals and ivory bone chips.
            if (key is "glacierheart.a.bloom" or "bolt.b.spray" or "witchmark.chip" or
                "witchmark.a.seal" or "witchmark.b.pillar" or "witchfall.b.column" or "witchfall.b.scorch" or
                "witchfall.base.mark" or "charnelskull.fragments" or "charnelskull.impact.chips" or "charnelskull.a.chips") return;
            bool neutral = PathTextureSlots.Concat(new[] { "_Shape2Tex", "_Shape3Tex" }).Where(material.HasTexture)
                .Select(slot => AssetDatabase.GetAssetPath(material.GetTexture(slot)))
                .Any(path => !string.IsNullOrEmpty(path) && path.StartsWith(PathArtRoot + "/lane2-neutral-", StringComparison.Ordinal));
            if (!neutral) return;
            var pigment = PathTintSlots.FirstOrDefault(material.HasColor);
            if (pigment == null || material.GetColor(pigment).maxColorComponent >= .6f)
                throw new BuildFailedException($"{key}: neutral mesh/debris material {material.name} requires base RGB value below 0.6.");
        }

        static void TintPathMaterial(Material material, Color tint, bool neutralMaps = false)
        {
            var shader = material.shader;
            if (material.HasFloat("_ColorRampBlend")) material.SetFloat("_ColorRampBlend", 0f);
            material.DisableKeyword("COLORRAMP_ON");
            material.DisableKeyword("COLORRAMPGRADIENT_ON");
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                string name = shader.GetPropertyName(i);
                var type = shader.GetPropertyType(i);
                bool vectorTint = type == UnityEngine.Rendering.ShaderPropertyType.Vector &&
                    (name.Contains("Color", StringComparison.OrdinalIgnoreCase) || name.Contains("Tint", StringComparison.OrdinalIgnoreCase));
                if (type != UnityEngine.Rendering.ShaderPropertyType.Color && !vectorTint) continue;
                Color source = vectorTint ? (Color)material.GetVector(name) : material.GetColor(name);
                Color color = tint * Mathf.Clamp(source.maxColorComponent, 1f, 3f);
                color.a = source.a;
                if (vectorTint) material.SetVector(name, color);
                else material.SetColor(name, color);
            }
            if (!neutralMaps) return;
            foreach (string slot in material.GetTexturePropertyNames())
            {
                if (slot is not ("_BaseMap" or "_MainTex" or "_MainTexture" or "_ColorMap" or "_Albedo_Map" or
                    "_Shape2Tex" or "_Shape3Tex" or "_Emission_Map" or "_EmissionMap" or "_Texture")) continue;
                if (material.GetTexture(slot) is Texture2D texture &&
                    AssetDatabase.GetAssetPath(texture).StartsWith("Assets/", StringComparison.Ordinal))
                    material.SetTexture(slot, Lane2NeutralMap(texture));
            }
        }

        static ParticleSystem.MinMaxGradient Desaturate(ParticleSystem.MinMaxGradient source)
        {
            static Color Neutral(Color value) => new(1f, 1f, 1f, value.a);
            static Gradient NeutralGradient(Gradient source)
            {
                var gradient = new Gradient { mode = source.mode, colorSpace = source.colorSpace };
                var keys = source.colorKeys;
                for (int i = 0; i < keys.Length; i++) keys[i].color = Neutral(keys[i].color);
                gradient.SetKeys(keys, source.alphaKeys);
                return gradient;
            }
            return source.mode switch
            {
                ParticleSystemGradientMode.TwoColors => new ParticleSystem.MinMaxGradient(Neutral(source.colorMin), Neutral(source.colorMax)),
                ParticleSystemGradientMode.TwoGradients => new ParticleSystem.MinMaxGradient(NeutralGradient(source.gradientMin), NeutralGradient(source.gradientMax)),
                ParticleSystemGradientMode.Gradient => new ParticleSystem.MinMaxGradient(NeutralGradient(source.gradient)),
                ParticleSystemGradientMode.RandomColor => new ParticleSystem.MinMaxGradient(NeutralGradient(source.gradient)) { mode = source.mode },
                _ => new ParticleSystem.MinMaxGradient(Neutral(source.color))
            };
        }
    }
}
