using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Drawing = System.Drawing;
using Object = UnityEngine.Object;
using Staff = Gravemarch.CoreEditor.SorcererStaffSheet;

namespace Gravemarch.CoreEditor
{
    public static class SorcererPathFxSheet
    {
        const string Toolkit = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/";
        const string ParticleFx = "Assets/Synty/PolygonParticleFX/Prefabs/";
        const string Rivals = "Assets/Synty/PolygonFantasyRivals/Prefabs/FX/";
        const string Dungeon = "Assets/Synty/PolygonDungeonRealms/Prefabs/";
        const string Fantasy = "Assets/Synty/PolygonDarkFantasy/Prefabs/";
        const string Fortress = "Assets/Synty/PolygonDarkFortress/Prefabs/FX/";
        const string FoePath = "Assets/Gravemarch/Core/Generated/Prefabs/GM_FantasySkeletons_02.prefab";
        const string Teal = "#28C7A5", DarkTeal = "#0B3A32", Frost = "#4A90C4", PaleBlue = "#CFEFFF",
            Violet = "#7B4FD6", DarkViolet = "#2A1B52", Wine = "#6B1A2E", BrightWine = "#8A2A40",
            Ivory = "#D8CDB4", CorpseLight = "#DDF5DA", PaleTeal = "#D9FFF5", PaleWine = "#F0D9DE";
        const int BattleWidth = 1920, BattleHeight = 1080, CropWidth = 900, CropHeight = 600;
        const int LabelHeight = 34, RowHeight = CropHeight + LabelHeight, HeightLimit = 12000;
        const int PickHeightLimit = 9000;
        static readonly int ToolkitTime = Shader.PropertyToID("globalCustomTime");
        static readonly string[] Views = { "Battle early", "Battle peak", "Close early", "Close peak", "Close late" };
        static readonly string[] FileViews = { "early_battle", "peak_battle", "early_close", "peak_close", "late_close" };
        static readonly int[] ViewSamples = { 0, 1, 0, 1, 2 };
        static readonly string[] SampleLabels = { "early", "peak", "late" };

        enum Anchor { FoeGround, FoeChest, FoeHigh, Field, NearGround, Flight, Orbit, OffHand, StaffTip }
        enum Shape { Default, Grounded, Column, ClusterRing, Tumble, Upward }

        sealed class Piece
        {
            public readonly string Key, Spell, Side, Moment, Path, Guid, Tint, Accent;
            public readonly Anchor At;
            public readonly Shape Form;
            public readonly Vector3 Target; // X = horizontal width, Y = height, Z = length along the flight path.
            public readonly float Duration, Start, Scale, Brightness, LoopFraction;

            public Piece(string key, string spell, string side, string moment, string path, string guid,
                Anchor at, float duration, string tint, float width = 0, float height = 0, float length = 0,
                Shape form = Shape.Default, string accent = null, float start = 0,
                float scale = 0, float brightness = 1, float loopFraction = 1)
            {
                Key = key; Spell = spell; Side = side; Moment = moment; Path = path + ".prefab"; Guid = guid;
                At = at; Duration = duration; Tint = tint; Accent = accent;
                Target = new Vector3(width, height, length); Form = form; Start = start;
                Scale = scale; Brightness = brightness; LoopFraction = loopFraction;
            }

            public string TargetText => Form == Shape.ClusterRing ? "5 clusters at 2 m radius, 1.4 m tall each"
                : string.Join(", ", new[] { Scale > 0 ? FormattableString.Invariant($"scale ×{Scale:0.##}") : null,
                    Dimension(Target.x, "wide"), Dimension(Target.y, "tall"), Dimension(Target.z, "long") }
                    .Where(value => value != null));

            static string Dimension(float value, string axis) => value > 0 ? FormattableString.Invariant($"{value:0.##} m {axis}") : null;
        }

        // Version 3 audition. Samples use the owned source before the runtime counts are baked.
        static readonly Piece[] Pieces = {
            new("bolt.a.split", "Staff Bolt", "Split Bolt", "Kill", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Confetti_01", "4171bb92c5c591848b14be1db6f3efe2", Anchor.FoeGround, .6f, Teal, width: 1.8f, accent: "#FFFFFF"),
            new("bolt.b.spray", "Staff Bolt", "Grave Bolt", "Artillery spray", "Assets/Synty/PolygonParticleFX/Prefabs/FX_ArtilleryStrike_01", "d8628f56ce986894a9be0c0fc92627bd", Anchor.FoeGround, .55f, Teal, width: 3f, start: 2.9f),
            new("hoarfrost.a.whirl", "Hoarfrost Field", "Deep Frost", "Pulse", "Assets/Synty/PolygonParticleFX/Prefabs/FX_MagicBlast_02", "72a652ab7835362499c9686288610212", Anchor.Field, .6f, PaleBlue, width: 5f, height: 2.5f, form: Shape.Grounded),
            new("glacierheart.a.star", "Glacier Heart", "Deep Winter", "Firework", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Fireworks_Medium_Blue_01", "b7b829cd4d996b54ab15cbdc5de62a02", Anchor.FoeHigh, .6f, PaleBlue, width: 3f, start: 3f),
            new("glacierheart.a.glint", "Glacier Heart", "Deep Winter", "Frost glitter", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Confetti_Falling_01", "19c065b476ca9a24e839e181a781c36c", Anchor.FoeHigh, .8f, PaleBlue, width: 3f),
            new("glacierheart.b.pillar", "Glacier Heart", "Still Heart", "Frost pillar", "Assets/Synty/PolygonParticleFX/Prefabs/FX_SunBeam_Small_01", "b3a28f566bc928b4a8d3b9b5e84a3b79", Anchor.FoeGround, 4f, Frost, width: .8f, height: 3.5f, form: Shape.Column),
            new("glacierheart.b.flash", "Glacier Heart", "Still Heart", "Slam flash", "Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Gold_Sparkle_01", "fa93599052ce9a8479ff363d4f15cc92", Anchor.FoeGround, .2f, PaleBlue, width: 3f, start: 3.75f, brightness: 2f),
            new("witchmark.a.seal", "Witchmark", "Second Mark", "Seal", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Holy Aura", "586feea8620dbf144a7df821bbc81ae6", Anchor.FoeChest, .9f, Violet, width: 1.4f, start: 1f),
            new("witchfall.strike", "Witchfall", "Base", "Strike strand", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Electricity_01", "c445b201205907b4f90b242a07f4dbc9", Anchor.FoeGround, .35f, Violet, width: 1.8f),
            new("witchfall.cloud", "Witchfall", "Base", "Rising embers", "Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Dust_Embers_Small_01", "12cbaea427fa02d48bd63062e66a8a0a", Anchor.FoeGround, .8f, Violet, width: 2f),
            new("witchfall.arc", "Witchfall", "Split Fall", "Chain arcs", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Electricity_02", "a22bb852cf433044e8752ea7fe62f570", Anchor.FoeChest, .5f, Violet, width: 1.4f),
            new("redtide.b.crash", "Red Tide", "Riptide", "Landing", ParticleFx + "FX_Smoke_Trail_Large_01", "ab15732f9da12cf42a66e3034d472663", Anchor.FoeGround, .5f, BrightWine, width: 1.8f),
            new("redtide.b.shore", "Red Tide", "Riptide", "Red Shore", "Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Lava_Rocks_Still_Large_01", "d2f61431ccee79e45bbf1d8657199ff0", Anchor.FoeGround, 4f, Wine, width: 1.6f),
            new("bloodstones.b.star", "Bloodstones", "Hurled Stones", "Hit", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Digital Proj Impact", "357ca1f3c55d5aa46a0e1bea4f0109ba", Anchor.FoeChest, .3f, BrightWine, width: 1.8f),
            new("bloodstones.b.cloud", "Bloodstones", "Hurled Stones", "Wine curl", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Incinerate Spell", "47f46edf5b4392c48ad75011d064daed", Anchor.FoeChest, .5f, Wine, width: 1.5f),
            new("spikes.flash", "Grave Spikes", "Base", "Ground break", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Explosion_Large_Dark_01", "4cf45cdce36e66e4a93614abb5ae7821", Anchor.NearGround, .5f, CorpseLight, width: 2f),
            new("spikes.b.wave", "Grave Spikes", "Marching Graves", "Rank spray", "Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Hell_Rocks_Floating_01", "99024be2f78226941bc3bb115e1bf2b6", Anchor.NearGround, .6f, Ivory, width: 3.5f, loopFraction: .5f),
            new("charnelskull.a.cloud", "Charnel Skull", "Last Laugh", "Grave gas", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Poison_Green_01", "61400dcd69108c64b970eb523f3d1783", Anchor.FoeGround, .9f, CorpseLight, width: 1.7f, brightness: .5f),
            new("charnelskull.b.flame", "Charnel Skull", "Twin Skulls", "Corpse fire", "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Pixel Fire", "fc037f230093fb447a6e7f4504e453c8", Anchor.OffHand, .6f, CorpseLight, width: 1.2f),
            new("spare.01", "Charnel Skull", "Twin Skulls spare", "Corpse motes", "Assets/Synty/PolygonParticleFX/Prefabs/FX_Pickup_Health_01", "acc0fdf52f17a6140bd3484d66046ae9", Anchor.OffHand, .6f, CorpseLight, width: 1.2f),
            new("staff.flame", "Staff", "Equipped", "Flame", "Assets/Synty/PolygonGeneric/Prefabs/FX/FX_Fire_Card_Small_01", "27b0e7740b0e4ffc89b927d7694a2b55", Anchor.StaffTip, .5f, Teal, start: .2f, scale: .25f),
            new("bolt.b.orb", "Staff Bolt", "Grave Bolt", "Flight", Toolkit + "Plasma Ball", "d56b87557a2d32340bf36655f72d7ef8", Anchor.Flight, 1.7f, Teal, width: 1.4f, accent: DarkTeal),
            new("bolt.b.end", "Staff Bolt", "Grave Bolt", "End", ParticleFx + "FX_RainbowGlow_01", "bb6904452295d0d4ba1ce77f66662d0a", Anchor.FoeGround, .5f, Teal, width: 3f, accent: DarkTeal, scale: 2f),
            new("hoarfrost.b.creep", "Hoarfrost Field", "Creeping Frost", "Cast and walking", ParticleFx + "FX_Swirl_01", "3ccd54180d4b3e54eaf3027dcaf14742", Anchor.Field, .6f, Frost, width: 6f, form: Shape.Grounded, scale: 3f),
            new("glacierheart.a.bloom", "Glacier Heart", "Deep Winter", "Burst", Dungeon + "Environments/SM_Env_Crystals_Cluster_Large_02", "c20f45e06be0ebe43aa33b74913eba10", Anchor.FoeGround, 1.35f, Frost, height: 1.4f, form: Shape.ClusterRing),
            new("witchmark.b.pillar", "Witchmark", "Plague Mark", "Death", Toolkit + "Evil Aura", "4779b010dbd1403488ea49e9d17ffd85", Anchor.FoeGround, .6f, null, width: 1.5f, height: 1.4f, form: Shape.Grounded, start: 1f, scale: 1.5f),
            new("witchfall.b.column", "Witchfall", "Black Sky", "Strike", Toolkit + "Toon Beam Orange", "5fd51f8a759b0ee47a7514f35dceda52", Anchor.FoeGround, .5f, Violet, width: 1.6f, height: 9f, form: Shape.Column, accent: DarkViolet, start: 4f),
            new("witchfall.b.scorch", "Witchfall", "Black Sky", "Landing", Toolkit + "Purple Area", "eb8b1e24c1e847e468ff4293c7d56b7e", Anchor.FoeGround, 1f, null, width: 2f, form: Shape.Grounded),
            new("redtide.a.drip", "Red Tide", "Undertow", "Pull (+1 s)", Fortress + "FX_Dripping_Wall_01", "bdd9d74c124e7174087c2735639f54b6", Anchor.FoeChest, .6f, null, height: .9f, start: 20f),
            new("redtide.b.wall", "Red Tide", "Riptide", "Cast", Toolkit + "Red Area", "e3f2adf95423d494fb1bff5a380480f4", Anchor.Field, .4f, Wine, width: 2.6f, height: 1f, form: Shape.Grounded, scale: 2f),
            new("bloodstones.stone", "Bloodstones", "Base", "Orbit", Dungeon + "Props/SM_Prop_Gem_04", "89c4fbcfe06d34e4ab8e2d4c9b436c33", Anchor.Orbit, .6f, Wine, height: .45f, form: Shape.Tumble),
            new("bloodstones.a.whirl", "Bloodstones", "Blood Price", "Below the threshold", Toolkit + "Digital Muzzle Flash", "df2e711cc0744ce45819d3540feb0dc1", Anchor.Field, .5f, null, width: 5f, form: Shape.Grounded, brightness: 1.6f),
            new("spikes.a.kick", "Grave Spikes", "Split Grave", "Cast", Rivals + "FX_Fire_Circle_01", "d7974f8657de17b419d82f0d9530a5a0", Anchor.NearGround, .5f, Ivory, width: 1.8f, form: Shape.Grounded),
            new("charnelskull.a.laugh", "Charnel Skull", "Last Laugh", "Last bounce", ParticleFx + "FX_GlowSpot_01", "6066b7833d493734a9af353bbd046758", Anchor.FoeGround, .4f, Ivory, width: 2.5f, accent: CorpseLight, scale: 1.7f),
            new("charnelskull.b.skull", "Charnel Skull", "Twin Skulls", "Throw", Fantasy + "Props/SM_Prop_Skull_04", "818ed293b255e9d4daac6c06eee0a60e", Anchor.OffHand, .6f, null, width: .65f),
            new("spare.04", "Bloodstones", "Base spare", "Other stone cut", Dungeon + "Props/SM_Prop_Gem_01", "061cb3c332b609645944473ae3e5ca43", Anchor.Orbit, .6f, Wine, height: .45f, form: Shape.Tumble),
        };

        delegate void Dress(HeroBody hero, int look, DomainRune head, DomainRune shaft, GameObject staff, bool preview);

        public static void Run()
        {
            try
            {
                int count = Render();
                Debug.Log($"[PathFx] done {count}");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[PathFx] FAIL {exception.Message}");
                Debug.LogException(exception);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }

        static int Render()
        {
            var prefabs = Pieces.ToDictionary(piece => piece, piece =>
            {
                if (AssetDatabase.AssetPathToGUID(piece.Path) != piece.Guid)
                    throw new InvalidDataException($"{piece.Key}: GUID mismatch at {piece.Path}");
                return LoadPrefab(piece.Path);
            });
            string output = Path.GetFullPath("Logs/pathfx");
            string tiles = Path.Combine(output, "tiles");
            Directory.CreateDirectory(tiles);
            var table = new StringBuilder("key\tpath\tguid\ttarget_size\tmeasured_size_at_sample (width × height × depth, m)\tcolour_applied\tlayers_switched_off\tmax_visible_particles\tpeak_time\twarnings\tpreview_start_s\n");
            var scene = EditorSceneManager.OpenPreviewScene(Staff.FieldPath);
            bool asyncShaders = ShaderUtil.allowAsyncCompilation;
            Vector4 previousToolkitTime = Shader.GetGlobalVector(ToolkitTime);
            Mesh socketMesh = null;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                var stage = Staff.CreateStage(scene, "Path FX sheet stage", out var scenery);
                var catalogue = stage.gameObject.AddComponent<SorcererCatalogue>();
                socketMesh = SorcererSandboxBuild.PrepareStaffSheetCatalogue(catalogue);
                var hero = CreateHero(stage);
                var heroBounds = Staff.MeasureBody(hero);
                foreach (var renderer in hero.Held.GetComponentsInChildren<Renderer>())
                    if (renderer.enabled) heroBounds.Encapsulate(renderer.bounds);

                Vector3 foeGround = stage.TransformPoint(new Vector3(0, 0, 4f));
                if (scene.GetPhysicsScene().Raycast(foeGround + Vector3.up, Vector3.down, out var hit, 2f, 1, QueryTriggerInteraction.Ignore))
                    foeGround.y = hit.point.y;
                var foe = Object.Instantiate(LoadPrefab(FoePath), stage);
                foe.transform.SetPositionAndRotation(foeGround, stage.rotation * Quaternion.Euler(0, 180f, 0));
                var foeIdle = Library.AnimClip("k_idle");
                var foeAnimator = foe.GetComponentInChildren<Animator>();
                if (foeAnimator && foeAnimator.isHuman && foeIdle)
                    Staff.Pose(foeAnimator, foeIdle, foeIdle, foeIdle.length * .35f, false);
                var foeBounds = new Bounds(foeGround + Vector3.up, new Vector3(.9f, 2f, .9f));
                var camera = Staff.CreateCamera(stage, scene);
                var pages = Paginate(HeightLimit);
                bool warmup = true;
                for (int page = 0; page < pages.Count; page++)
                {
                    var rows = pages[page];
                    using var sheet = new Drawing.Bitmap(2 * CropWidth + 3 * Staff.Width, LabelHeight + rows.Count * RowHeight);
                    using var drawing = Drawing.Graphics.FromImage(sheet);
                    using var font = new Drawing.Font("Segoe UI", 22, Drawing.FontStyle.Regular, Drawing.GraphicsUnit.Pixel);
                    drawing.Clear(Drawing.Color.FromArgb(25, 23, 32));
                    for (int i = 0; i < Views.Length; i++)
                        drawing.DrawString(Views[i], font, Drawing.Brushes.WhiteSmoke, ColumnX(i) + 10, 4);
                    for (int row = 0; row < rows.Count; row++)
                    {
                        var piece = rows[row];
                        try
                        {
                            bool atFoe = piece.At is Anchor.FoeGround or Anchor.FoeChest or Anchor.FoeHigh;
                            foe.SetActive(atFoe);
                            var reference = heroBounds;
                            if (atFoe) reference.Encapsulate(foeBounds);
                            var anchor = piece.At == Anchor.StaffTip ? hero.RayHead : Position(piece.At, stage, foeGround);
                            RenderPiece(piece, prefabs[piece], catalogue, stage, camera, scenery, reference,
                                atFoe ? foe.transform : hero.transform, atFoe ? foeBounds : heroBounds, anchor, tiles, table,
                                drawing, font, LabelHeight + row * RowHeight, ref warmup);
                        }
                        catch (Exception exception) { throw new InvalidOperationException($"{piece.Key}: {exception.Message}", exception); }
                    }
                    string name = pages.Count == 1 ? "pathfx_sheet.png" : $"pathfx_sheet_{page + 1}.png";
                    sheet.Save(Path.Combine(output, name), Drawing.Imaging.ImageFormat.Png);
                }
                WritePickSheets(output, tiles);
                File.WriteAllText(Path.Combine(output, "pathfx.tsv"), table.ToString(), new UTF8Encoding(false));
                return Pieces.Length;
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncShaders;
                Shader.SetGlobalVector(ToolkitTime, previousToolkitTime);
                EditorSceneManager.ClosePreviewScene(scene);
                if (socketMesh) Object.DestroyImmediate(socketMesh);
            }
        }

        static List<List<Piece>> Paginate(int heightLimit, int spellHeaderHeight = 0)
        {
            var pages = new List<List<Piece>> { new() };
            int height = LabelHeight;
            foreach (var spell in Pieces.GroupBy(piece => piece.Spell))
            {
                int groupHeight = spellHeaderHeight + spell.Count() * RowHeight;
                if (height + groupHeight > heightLimit)
                {
                    pages.Add(new List<Piece>());
                    height = LabelHeight;
                }
                pages.Last().AddRange(spell);
                height += groupHeight;
            }
            return pages;
        }

        static void WritePickSheets(string output, string tiles)
        {
            var pages = Paginate(PickHeightLimit, LabelHeight);
            for (int page = 0; page < pages.Count; page++)
            {
                var rows = pages[page];
                var groups = rows.GroupBy(piece => piece.Spell).ToArray();
                using var sheet = new Drawing.Bitmap(CropWidth + Staff.Width,
                    LabelHeight * (1 + groups.Length) + rows.Count * RowHeight);
                using var drawing = Drawing.Graphics.FromImage(sheet);
                using var label = new Drawing.Font("Segoe UI", 22, Drawing.FontStyle.Regular, Drawing.GraphicsUnit.Pixel);
                using var heading = new Drawing.Font("Segoe UI", 22, Drawing.FontStyle.Bold, Drawing.GraphicsUnit.Pixel);
                using var bar = new Drawing.SolidBrush(Drawing.Color.FromArgb(63, 47, 42));
                drawing.Clear(Drawing.Color.FromArgb(25, 23, 32));
                drawing.DrawString(Views[1], heading, Drawing.Brushes.WhiteSmoke, 10, 4);
                drawing.DrawString(Views[3], heading, Drawing.Brushes.WhiteSmoke, CropWidth + 10, 4);
                int y = LabelHeight;
                foreach (var spell in groups)
                {
                    drawing.FillRectangle(bar, 0, y, sheet.Width, LabelHeight);
                    drawing.DrawString(spell.Key, heading, Drawing.Brushes.WhiteSmoke, 10, y + 4);
                    y += LabelHeight;
                    foreach (var piece in spell)
                    {
                        drawing.DrawString($"{piece.Spell} · {piece.Side} · {piece.Moment} — {Path.GetFileNameWithoutExtension(piece.Path)}",
                            label, Drawing.Brushes.Wheat, 10, y + 4);
                        var stem = TileStem(tiles, piece);
                        using var battle = Drawing.Image.FromFile($"{stem}_{FileViews[1]}.png");
                        using var close = Drawing.Image.FromFile($"{stem}_{FileViews[3]}.png");
                        int imageY = y + LabelHeight;
                        drawing.DrawImageUnscaled(battle, 0, imageY);
                        drawing.DrawImageUnscaled(close, CropWidth, imageY + (CropHeight - close.Height) / 2);
                        y += RowHeight;
                    }
                }
                string name = pages.Count == 1 ? "pathfx_pick.png" : $"pathfx_pick_{page + 1}.png";
                sheet.Save(Path.Combine(output, name), Drawing.Imaging.ImageFormat.Png);
            }
        }

        static string TileStem(string tiles, Piece piece) =>
            Path.Combine(tiles, $"{piece.Key}_{Path.GetFileNameWithoutExtension(piece.Path)}");

        static GameObject LoadPrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return prefab ? prefab : throw new FileNotFoundException($"Missing prefab {path}");
        }

        internal static HeroBody CreateHero(Transform stage)
        {
            var idle = Library.AnimClip("s_idle_cast");
            var legs = Library.AnimClip("k_idle");
            if (!idle || !legs) throw new InvalidDataException("Missing the Sorcerer idle clips in GMCoreLibrary.");
            var hero = HeroBody.Create(stage, new HeroLook { masculine01 = 1, hair = 1 }, withSword: false);
            var grip = hero.animator.GetComponent<HandGrip>();
            grip.Setup();
            Staff.Pose(hero.animator, legs, idle, idle.length * .35f, false);
            grip.ApplyNow();
            var method = typeof(HeroBody).GetMethod("DressSorcerer", BindingFlags.Instance | BindingFlags.NonPublic);
            var dress = (Dress)method.CreateDelegate(typeof(Dress));
            dress(hero, 0, null, null, null, true);
            return hero;
        }

        static Vector3 Position(Anchor anchor, Transform stage, Vector3 foeGround) => anchor switch
        {
            Anchor.FoeGround => foeGround + Vector3.up * .02f,
            Anchor.FoeChest => foeGround + Vector3.up * 1.05f,
            Anchor.FoeHigh => foeGround + Vector3.up * 1.75f,
            Anchor.Field => stage.position + Vector3.up * .025f,
            Anchor.NearGround => stage.TransformPoint(new Vector3(0, .03f, 1.55f)),
            Anchor.Flight => stage.TransformPoint(new Vector3(.70f, 1.35f, 2.55f)),
            Anchor.Orbit => stage.TransformPoint(new Vector3(1.35f, 1.15f, .85f)),
            Anchor.OffHand => stage.TransformPoint(new Vector3(-.85f, 1.45f, 1.25f)),
            _ => throw new ArgumentOutOfRangeException(nameof(anchor))
        };

        static void RenderPiece(Piece piece, GameObject prefab, SorcererCatalogue catalogue, Transform stage, Camera camera, Renderer[] scenery,
            Bounds reference, Transform scaleActor, Bounds actorBounds, Vector3 anchor, string tiles, StringBuilder table, Drawing.Graphics drawing,
            Drawing.Font font, int row, ref bool warmup)
        {
            using var effect = new PreviewEffect(piece, prefab, catalogue, stage, anchor);
            BattleView(camera, stage);
            float start = effect.Start;
            var peak = effect.FindPeak(camera, ref start);
            effect.Fit(camera, peak);
            peak = effect.FindPeak(camera, ref start, allowDelayedStart: false);
            float early = Mathf.Lerp(start, peak.Time, .60f);
            var earlyFrame = effect.Measure(camera, early);
            if (!earlyFrame.World.HasValue && peak.World.HasValue)
                early = Mathf.Max(early, peak.FirstVisibleTime);
            var times = new[] { early, peak.Time, Mathf.Max(peak.Time, start + .85f * piece.Duration) };
            var measurements = times.Select(time => effect.Measure(camera, time)).ToArray();
            if (peak.Particles < 5) effect.Warnings.Add("max visible particles < 5");
            if (peak.Span < .2f) effect.Warnings.Add("peak bounds < 0.2 m");

            var stem = TileStem(tiles, piece);
            var label = FormattableString.Invariant(
                $"{piece.Key}    {piece.Spell} · {piece.Side} · {piece.Moment}    {Path.GetFileNameWithoutExtension(piece.Path)}    {times[0]:0.000}s / {times[1]:0.000}s / {times[2]:0.000}s");
            drawing.DrawString(label, font, Drawing.Brushes.Wheat, 10, row + 4);
            for (int column = 0; column < Views.Length; column++)
            {
                int sample = ViewSamples[column];
                effect.Sample(times[sample]);
                var frame = measurements[sample].World ?? peak.World ?? new Bounds(anchor, Vector3.one * .25f);
                string path = $"{stem}_{FileViews[column]}.png";
                if (column < 2)
                {
                    BattleView(camera, stage);
                    frame.Encapsulate(reference);
                    Staff.CaptureClearView(camera, frame, scenery, path, ref warmup,
                        BattleWidth, BattleHeight, BattleCrop(camera, frame));
                }
                else
                {
                    effect.CheckShot(SampleLabels[sample], measurements[sample]);
                    ResetShot(camera, Staff.Width, Staff.Height);
                    CloseView(camera, stage, frame);
                    Vector3 originalPosition = scaleActor.position;
                    try
                    {
                        scaleActor.position += CloseActorOffset(camera, frame, actorBounds);
                        Staff.CaptureClearView(camera, frame, scenery, path, ref warmup);
                    }
                    finally { scaleActor.position = originalPosition; }
                }
                using var tile = Drawing.Image.FromFile(path);
                drawing.DrawImageUnscaled(tile, ColumnX(column), row + LabelHeight);
            }
            table.AppendLine(string.Join("\t", piece.Key, piece.Path, piece.Guid, piece.TargetText,
                string.Join(" / ", times.Select((time, index) => FormattableString.Invariant($"{time:0.000}s: {measurements[index].Text}"))),
                effect.ColourText, string.Join("; ", effect.LayersOff.OrderBy(value => value, StringComparer.Ordinal)),
                peak.Particles.ToString(System.Globalization.CultureInfo.InvariantCulture), FormattableString.Invariant($"{peak.Time:0.000}"),
                string.Join("; ", effect.Warnings.OrderBy(value => value, StringComparer.Ordinal)),
                FormattableString.Invariant($"{start:0.000}")));
        }

        static int ColumnX(int column) => Mathf.Min(column, 2) * CropWidth + Mathf.Max(0, column - 2) * Staff.Width;

        static void BattleView(Camera camera, Transform stage)
        {
            ResetShot(camera, BattleWidth, BattleHeight);
            // CameraRig HighPose at full battle zoom, default far .5 and level-field heading.
            Staff.BattleView(camera, stage, stage.position + Vector3.up + stage.forward * 2.5f);
        }

        internal static void ResetShot(Camera camera, int width, int height)
        {
            camera.targetTexture = null;
            camera.rect = new Rect(0, 0, 1, 1);
            camera.aspect = (float)width / height;
            camera.orthographic = false;
            camera.usePhysicalProperties = false;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 400f;
            camera.ResetWorldToCameraMatrix();
            camera.ResetProjectionMatrix();
            camera.ResetCullingMatrix();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.12f, .15f, .18f);
            camera.allowHDR = true;
            camera.allowMSAA = false;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.volumeLayerMask = 0;
            data.antialiasing = AntialiasingMode.None;
            data.requiresColorTexture = true;
            data.requiresDepthTexture = true;
        }

        static RectInt BattleCrop(Camera camera, Bounds frame)
        {
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (var corner in Corners(frame))
            {
                var projected = camera.WorldToViewportPoint(corner);
                if (projected.z <= camera.nearClipPlane) continue;
                min = Vector2.Min(min, projected);
                max = Vector2.Max(max, projected);
            }
            var centre = float.IsPositiveInfinity(min.x) ? Vector2.one * .5f : (min + max) * .5f;
            int x = Mathf.Clamp(Mathf.RoundToInt(centre.x * BattleWidth - CropWidth * .5f), 0, BattleWidth - CropWidth);
            int y = Mathf.Clamp(Mathf.RoundToInt(centre.y * BattleHeight - CropHeight * .5f), 0, BattleHeight - CropHeight);
            return new RectInt(x, y, CropWidth, CropHeight);
        }

        static void CloseView(Camera camera, Transform stage, Bounds effect)
        {
            camera.fieldOfView = 30f;
            var direction = stage.TransformDirection(new Vector3(.9f, .65f, -1f)).normalized;
            var rotation = Quaternion.LookRotation(-direction, Vector3.up);
            float slope = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f) * .50f;
            float distance = .20f;
            foreach (var point in Corners(effect))
            {
                var offset = Quaternion.Inverse(rotation) * (point - effect.center);
                float extent = Mathf.Max(Mathf.Abs(offset.x) / camera.aspect, Mathf.Abs(offset.y));
                distance = Mathf.Max(distance, -offset.z + Mathf.Max(camera.nearClipPlane, extent / slope));
            }
            camera.transform.SetPositionAndRotation(effect.center + direction * distance, rotation);
        }

        static Vector3 CloseActorOffset(Camera camera, Bounds effect, Bounds actor)
        {
            var forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            float nearest = Corners(actor).Min(point => camera.WorldToViewportPoint(point).z);
            float effectDepth = camera.WorldToViewportPoint(effect.center).z;
            var back = forward * Mathf.Max(0f, (effectDepth - nearest) / Vector3.Dot(forward, camera.transform.forward));
            var centre = camera.WorldToViewportPoint(actor.center + back);
            float sign = centre.x < .5f ? -1f : 1f;
            float edge = .5f + sign * .29f;
            float viewportWidthPerMetre = 2f * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f) * camera.aspect;
            float shift = Corners(actor).Max(corner =>
            {
                var point = camera.WorldToViewportPoint(corner + back);
                return (edge - point.x) * sign * point.z * viewportWidthPerMetre;
            });
            return back + camera.transform.right * (shift * sign);
        }

        internal static IEnumerable<Vector3> Corners(Bounds bounds)
        {
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
                yield return bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z));
        }

        struct Measurement
        {
            public Bounds? World, Local;
            public float ClusterHeight, Time, FirstVisibleTime;
            public int Particles;
            public float Span => Local is Bounds bounds ? Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) : 0f;
            public string Text => Local is Bounds bounds
                ? FormattableString.Invariant($"{bounds.size.x:0.00} × {bounds.size.y:0.00} × {bounds.size.z:0.00}") +
                    (ClusterHeight > 0 ? FormattableString.Invariant($" (cluster {ClusterHeight:0.00} m tall)") : "")
                : "no visible geometry";
        }

        sealed class PreviewEffect : IDisposable
        {
            const ParticleSystemBakeMeshOptions WorldBake =
                ParticleSystemBakeMeshOptions.BakePosition | ParticleSystemBakeMeshOptions.BakeRotationAndScale;
            readonly Piece piece;
            readonly Transform stage, root, scaleRoot, model;
            readonly Vector3 anchor;
            readonly List<Object> owned = new();
            readonly Dictionary<Texture, Texture2D> neutralMaps = new();
            readonly HashSet<string> colours = new();
            readonly List<Action> cuts = new();
            readonly Mesh baked = new();
            readonly List<Vector3> vertices = new();
            readonly ParticleSystem[] particles, emitters;
            readonly TrailRenderer[] trails;
            readonly (Animator Animator, AnimationClip Clip)[] animations;
            readonly List<(Transform Transform, Quaternion Base, Vector3 Axis, float Speed)> rotations = new();
            readonly Quaternion orientation;
            ParticleSystem.Particle[] live = Array.Empty<ParticleSystem.Particle>();
            float simulatedTime;

            public readonly HashSet<string> LayersOff = new(), Warnings = new();
            public readonly float Start;
            public string ColourText => colours.Count == 0 ? (piece.Tint == null ? "native" : "tint not applicable")
                : string.Join(" / ", colours.OrderBy(value => value, StringComparer.Ordinal));

            public PreviewEffect(Piece piece, GameObject prefab, SorcererCatalogue catalogue, Transform stage, Vector3 anchor)
            {
                this.piece = piece;
                this.stage = stage;
                this.anchor = anchor;
                root = new GameObject(piece.Key).transform;
                root.SetParent(stage, false);
                root.position = anchor;
                root.gameObject.SetActive(false);
                try
                {
                    scaleRoot = new GameObject("Effect scale").transform;
                    scaleRoot.SetParent(root, false);
                    if (piece.Scale > 0) scaleRoot.localScale = Vector3.one * piece.Scale;
                    model = Object.Instantiate(prefab, scaleRoot, false).transform;
                    model.localPosition = Vector3.zero;
                    orientation = piece.Form switch
                    {
                        Shape.Column => Quaternion.Euler(0, 0, 90f), // Parent in the Toon Beam already turns the mesh axis into X.
                        Shape.Upward => Quaternion.FromToRotation(Vector3.forward, Vector3.up) * model.localRotation,
                        _ => model.localRotation
                    };
                    model.localRotation = orientation;

                    // Demo behaviour includes camera shake and auto-destruction. Sample the art directly.
                    foreach (var script in model.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (!script) continue;
                        if (script.GetType().Name == "AllIn1AutoRotate")
                        {
                            using var source = new SerializedObject(script);
                            rotations.Add((script.transform, script.transform.localRotation,
                                source.FindProperty("rotationAxis").vector3Value, source.FindProperty("rotationSpeed").floatValue));
                        }
                        Object.DestroyImmediate(script);
                    }
                    foreach (var light in model.GetComponentsInChildren<Light>(true)) light.enabled = false;
                    foreach (var audio in model.GetComponentsInChildren<AudioSource>(true)) audio.enabled = false;

                    animations = model.GetComponentsInChildren<Animator>(true)
                        .Select(animator => (Animator: animator, Clip: animator.runtimeAnimatorController?.animationClips.FirstOrDefault()))
                        .Where(track => track.Clip).ToArray();
                    foreach (var track in animations) track.Animator.enabled = false;
                    if (piece.Key == "charnelskull.b.skull")
                    {
                        SorcererSandboxBuild.PreparePathSheetSkull(catalogue, prefab, owned);
                        model.localRotation = Quaternion.Euler(0, 155f, 0);
                        SorcererProps.Skull(model, catalogue);
                        colours.Add("charnelskull.skull bone / corpse-light eyes");
                    }
                    foreach (var renderer in model.GetComponentsInChildren<Renderer>(true)) Prepare(renderer);

                    particles = model.GetComponentsInChildren<ParticleSystem>(true);
                    var subEmitters = new HashSet<ParticleSystem>();
                    for (int i = 0; i < particles.Length; i++)
                    {
                        var system = particles[i];
                        var main = system.main;
                        main.playOnAwake = false;
                        main.prewarm = false;
                        main.stopAction = ParticleSystemStopAction.None;
                        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                        system.useAutoRandomSeed = false;
                        system.randomSeed = (uint)(137 + i * 31);
                        var subs = system.subEmitters;
                        for (int sub = 0; sub < subs.subEmittersCount; sub++)
                            subEmitters.Add(subs.GetSubEmitterSystem(sub));
                    }
                    emitters = particles.Where(system => !subEmitters.Contains(system) && !HasParticleParent(system)).ToArray();
                    Start = piece.Start > 0 ? piece.Start : particles
                        .Where(system => system.main.loop && system.gameObject.activeSelf && system.emission.enabled)
                        .Select(system => (MaxValue(system.main.startDelay) + system.main.duration * piece.LoopFraction)
                            / Mathf.Max(.01f, system.main.simulationSpeed))
                        .DefaultIfEmpty().Max();
                    trails = model.GetComponentsInChildren<TrailRenderer>(true);
                    foreach (var trail in trails)
                    {
                        trail.emitting = false;
                        trail.autodestruct = false;
                    }
                    root.gameObject.SetActive(true);
                    if (particles.Length == 0) Warnings.Add("no particles (mesh-only prefab)");
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            bool HasParticleParent(ParticleSystem system)
            {
                for (var parent = system.transform.parent; parent != scaleRoot; parent = parent.parent)
                    if (parent.TryGetComponent<ParticleSystem>(out _)) return true;
                return false;
            }

            void Prepare(Renderer renderer)
            {
                bool namedCut = piece.Key == "witchfall.b.column" &&
                    renderer.name is "ChargeSphere" or "Charging Distortion" or "ChargingParticles";
                if (namedCut)
                {
                    var materials = renderer.sharedMaterials;
                    string material = materials.FirstOrDefault(value => value)?.name;
                    // The beam clip still animates material channels on hidden layers.
                    if (animations.Length > 0)
                        renderer.sharedMaterials = materials.Select(value => value ? Duplicate(value) : null).ToArray();
                    Disable(renderer, material == null ? renderer.name : $"{renderer.name} / {material}");
                    return;
                }

                if (renderer is ParticleSystemRenderer particleRenderer)
                {
                    var system = particleRenderer.GetComponent<ParticleSystem>();
                    bool main = particleRenderer.renderMode != ParticleSystemRenderMode.None;
                    bool hasTrails = system.trails.enabled;
                    var sourceMaterial = renderer.sharedMaterial;
                    var sourceTrail = particleRenderer.trailMaterial;
                    if (main && !Textured(sourceMaterial))
                    {
                        LayersOff.Add($"{renderer.name} (particle layer, no texture)");
                        cuts.Add(() => particleRenderer.renderMode = ParticleSystemRenderMode.None);
                        main = false;
                    }
                    if (hasTrails && !Textured(sourceTrail))
                    {
                        LayersOff.Add($"{renderer.name} (particle trails, no texture)");
                        cuts.Add(() => { var module = system.trails; module.enabled = false; });
                        hasTrails = false;
                    }
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                        if (Textured(materials[i])) materials[i] = Copy(materials[i], renderer);
                    renderer.sharedMaterials = materials;
                    if (hasTrails) particleRenderer.trailMaterial = Copy(sourceTrail, renderer);
                    if (piece.Tint != null && (main || hasTrails))
                        TintParticles(system, LayerTint(renderer, main ? sourceMaterial : sourceTrail));
                    return;
                }

                var retained = new List<Material>();
                foreach (var material in renderer.sharedMaterials)
                {
                    if (Textured(material)) retained.Add(Copy(material, renderer));
                    else LayersOff.Add($"{renderer.name} / {(material ? material.name : "no material")} (no texture)");
                }
                if (retained.Count > 0) renderer.sharedMaterials = retained.ToArray();
                else Disable(renderer, renderer.name);
            }

            void Disable(Renderer renderer, string label)
            {
                LayersOff.Add(label);
                renderer.enabled = false;
                cuts.Add(() => renderer.enabled = false);
            }

            Material Copy(Material source, Renderer renderer)
            {
                if (!source.shader || !source.shader.isSupported)
                    Warnings.Add($"{renderer.name}: shader unavailable ({source.name})");

                var copy = Duplicate(source);
                bool toolkit = copy.shader && copy.shader.name.StartsWith("AllIn1Vfx/", StringComparison.Ordinal);
                if (toolkit)
                {
                    // Demo distance fade can hide an entire small effect from a close inspection camera.
                    copy.DisableKeyword("CAMDISTFADE_ON");
                    if (copy.shader.keywordSpace.FindKeyword("TIMEISCUSTOM_ON").isValid)
                        copy.EnableKeyword("TIMEISCUSTOM_ON");
                }
                if (piece.Tint == null && piece.Brightness == 1f) return copy;

                string tint = piece.Tint == null ? null : LayerTint(renderer, source);
                Color tone = Color.white;
                if (tint != null) ColorUtility.TryParseHtmlString(tint, out tone);
                bool tintApplied = false;
                var shader = copy.shader;
                for (int i = 0; shader && i < shader.GetPropertyCount(); i++)
                {
                    string property = shader.GetPropertyName(i);
                    var type = shader.GetPropertyType(i);
                    bool primary = property is "_BaseColor" or "_Color" or "_TintColor" or "_Color_Tint" or "_MainColor" or "_Tint";
                    bool known = primary || property is "_Emission_Color" or "_EmissionColor";
                    bool isColour = type == ShaderPropertyType.Color;
                    bool colourVector = known && type == ShaderPropertyType.Vector;
                    if (!(colourVector || (isColour && (known ||
                        property.IndexOf("Color", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        property.IndexOf("Tint", StringComparison.OrdinalIgnoreCase) >= 0)))) continue;

                    Color previous = isColour ? copy.GetColor(property) : (Color)copy.GetVector(property);
                    Color rgb = previous;
                    if (tint != null)
                    {
                        Color target = tone;
                        if (piece.Accent != null && property == "_ColorGradingDark")
                            ColorUtility.TryParseHtmlString(piece.Accent, out target);
                        // Preserve the authored energy of emission and secondary channels, including HDR.
                        float strength = primary ? Mathf.Max(1f, previous.maxColorComponent) : previous.maxColorComponent;
                        rgb = target * strength;
                        tintApplied = true;
                    }
                    if (primary && (!toolkit || property == "_Color")) rgb *= piece.Brightness;
                    rgb.a = previous.a;
                    if (isColour) copy.SetColor(property, rgb);
                    else copy.SetVector(property, rgb);
                }

                if (piece.Brightness != 1f)
                    colours.Add(FormattableString.Invariant($"native brightness ×{piece.Brightness:0.##}"));
                if (tint == null) return copy;
                if (!tintApplied)
                {
                    Warnings.Add($"{renderer.name} / {source.name}: tint not applicable");
                    return copy;
                }

                colours.Add(tint);
                if ((renderer is MeshRenderer && piece.Path.StartsWith(Dungeon, StringComparison.Ordinal)) ||
                    source.name == "FX_Rainbow_01")
                    NeutralizeAtlas(copy);
                // The authored ramp can put orange or pink back into the recoloured Toolkit copy.
                if (copy.IsKeywordEnabled("COLORRAMP_ON") && copy.HasFloat("_ColorRampBlend"))
                    copy.SetFloat("_ColorRampBlend", 0f);
                return copy;
            }

            string LayerTint(Renderer renderer, Material source)
            {
                string layer = renderer.name.Replace("(Clone)", string.Empty);
                string tint = piece.Key switch
                {
                    "bolt.a.split" when layer == "FX_RainbowSparkle_01" => piece.Accent,
                    "bolt.b.orb" when layer is "Sphere" or "Ray" => piece.Accent,
                    "bolt.b.end" when layer.Contains("Ring") => piece.Accent,
                    "bolt.b.end" when layer == "FX_RainbowGlow_01" => PaleTeal,
                    "witchfall.b.column" when layer == "OverlayBlackLines" => piece.Accent,
                    "redtide.b.crash" when layer is "GunMuzzlePlanes" or "Gun Muzzle Flash" => piece.Accent,
                    "bloodstones.b.stab" when layer is "FX_SwordStab_01" or "FX_SwordSlash_Hit_01" => piece.Accent,
                    "charnelskull.a.laugh" when source && source.name.Contains("Sparkle") => piece.Accent,
                    _ => piece.Tint
                };
                if (tint == Wine && source && (UsesAdditiveBlend(source) || source.IsKeywordEnabled("ADDITIVE_ON")))
                    return BrightWine;
                return tint;
            }

            static bool UsesAdditiveBlend(Material material)
            {
                if (!material) return false;
                foreach (string property in new[] { "_DstBlend", "_DstMode", "_DstBlendRGB", "_BUILTIN_DstBlend" })
                    if (material.HasFloat(property) && material.GetFloat(property) == (float)BlendMode.One) return true;
                return false;
            }

            static void TintParticles(ParticleSystem system, string tint)
            {
                if (!ColorUtility.TryParseHtmlString(tint, out var tone)) return;
                // The material supplies the full tint. Steer vertex colours toward the same hue
                // without applying the domain colour's brightness three times.
                var filter = Color.Lerp(Color.white, tone / Mathf.Max(.001f, tone.maxColorComponent), .3f);
                var main = system.main;
                main.startColor = Apply(main.startColor);
                var lifetime = system.colorOverLifetime;
                if (lifetime.enabled) lifetime.color = Apply(lifetime.color);

                Color Multiply(Color source)
                {
                    float value = source.maxColorComponent;
                    return new Color(value * filter.r, value * filter.g, value * filter.b, source.a);
                }

                Gradient ApplyGradient(Gradient source)
                {
                    var keys = source.colorKeys;
                    for (int i = 0; i < keys.Length; i++) keys[i].color = Multiply(keys[i].color);
                    var adjusted = new Gradient { mode = source.mode, colorSpace = source.colorSpace };
                    adjusted.SetKeys(keys, source.alphaKeys);
                    return adjusted;
                }

                ParticleSystem.MinMaxGradient Apply(ParticleSystem.MinMaxGradient value)
                {
                    switch (value.mode)
                    {
                        case ParticleSystemGradientMode.Color:
                            value.color = Multiply(value.color);
                            break;
                        case ParticleSystemGradientMode.TwoColors:
                            value.colorMin = Multiply(value.colorMin);
                            value.colorMax = Multiply(value.colorMax);
                            break;
                        case ParticleSystemGradientMode.Gradient:
                        case ParticleSystemGradientMode.RandomColor:
                            value.gradient = ApplyGradient(value.gradient);
                            break;
                        case ParticleSystemGradientMode.TwoGradients:
                            value.gradientMin = ApplyGradient(value.gradientMin);
                            value.gradientMax = ApplyGradient(value.gradientMax);
                            break;
                    }
                    return value;
                }
            }

            void NeutralizeAtlas(Material material)
            {
                // Saturated atlas swatches and rainbow textures need neutral RGB values for a hue multiplier.
                // Keep the UVs, channel value and alpha while the existing shader supplies the hue.
                var atlas = SorcererCatalogue.Atlas(material);
                if (!atlas) return;
                foreach (string property in material.GetTexturePropertyNames())
                {
                    var map = material.GetTexture(property);
                    if (map && (map == atlas || property is "_Emission_Map" or "_EmissionMap"))
                        material.SetTexture(property, NeutralMap(map));
                }
            }

            Texture2D NeutralMap(Texture source)
            {
                if (neutralMaps.TryGetValue(source, out var cached)) return cached;
                var map = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true)
                {
                    name = source.name + " (preview value)",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = source.filterMode,
                    wrapMode = source.wrapMode,
                    anisoLevel = source.anisoLevel
                };
                owned.Add(map);
                var previous = RenderTexture.active;
                var target = RenderTexture.GetTemporary(source.width, source.height, 0,
                    RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                try
                {
                    Graphics.Blit(source, target);
                    RenderTexture.active = target;
                    map.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0, false);
                    var pixels = map.GetPixels32();
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        byte value = Math.Max(pixels[i].r, Math.Max(pixels[i].g, pixels[i].b));
                        pixels[i].r = pixels[i].g = pixels[i].b = value;
                    }
                    map.SetPixels32(pixels);
                    map.Apply(true, true);
                    neutralMaps.Add(source, map);
                    return map;
                }
                finally
                {
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(target);
                }
            }

            Material Duplicate(Material source)
            {
                var copy = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
                owned.Add(copy);
                return copy;
            }

            static bool Textured(Material material)
            {
                if (!material || !material.shader) return false;
                bool Assigned(string property)
                {
                    if (!material.HasTexture(property)) return false;
                    var texture = material.GetTexture(property);
                    if (!texture) return false;
                    if (texture.hideFlags == HideFlags.HideAndDontSave) return true;
                    string path = AssetDatabase.GetAssetPath(texture) ?? string.Empty;
                    return path.StartsWith("Assets/", StringComparison.Ordinal) || path.StartsWith("Packages/", StringComparison.Ordinal);
                }
                if (material.HasTexture("_Shape2Tex")) // Toolkit utility maps are present even on solid-colour layers.
                    return Assigned("_MainTex") ||
                        (material.IsKeywordEnabled("SHAPE2_ON") && Assigned("_Shape2Tex")) ||
                        (material.IsKeywordEnabled("SHAPE3_ON") && Assigned("_Shape3Tex"));
                return material.GetTexturePropertyNames().Any(Assigned);
            }

            public void Sample(float time)
            {
                SetPose(time);
                foreach (var trail in trails) trail.Clear();
                Simulate(time, restart: true);
                simulatedTime = time;
            }

            void SetPose(float time)
            {
                Shader.SetGlobalVector(ToolkitTime, new Vector4(time / 20f, time, time * 2f, time * 3f));
                foreach (var track in animations)
                    track.Clip.SampleAnimation(track.Animator.gameObject, Mathf.Clamp(time, 0f, track.Clip.length));
                foreach (var rotation in rotations)
                    rotation.Transform.localRotation = rotation.Base * Quaternion.AngleAxis(rotation.Speed * time, rotation.Axis);
                foreach (var cut in cuts) cut();
                if (piece.Form == Shape.Tumble)
                    model.localRotation = orientation * Quaternion.AngleAxis(time * 120f, new Vector3(1f, .35f, .45f).normalized);
            }

            void Simulate(float seconds, bool restart)
            {
                foreach (var system in emitters)
                    if (system.gameObject.activeInHierarchy)
                        system.Simulate(seconds, withChildren: true, restart: restart, fixedTimeStep: true);
            }

            void AdvanceTo(float time)
            {
                while (time - simulatedTime > .00001f)
                {
                    float step = Mathf.Min(Time.fixedDeltaTime, time - simulatedTime);
                    simulatedTime += step;
                    SetPose(simulatedTime);
                    Simulate(step, restart: false);
                }
            }

            public Measurement FindPeak(Camera camera, ref float start, bool allowDelayedStart = true)
            {
                var peak = Scan(start);
                if (peak.World.HasValue || !allowDelayedStart || emitters.Length == 0) return peak;

                // Look through the authored emission window when a slow demo emitter starts after the design window.
                float end = Mathf.Max(start + piece.Duration, emitters.Max(EmissionWindow));
                for (float time = simulatedTime + Time.fixedDeltaTime; time <= end; time += Time.fixedDeltaTime)
                {
                    AdvanceTo(time);
                    if (!MeasureCurrent(camera).World.HasValue) continue;
                    start = Mathf.Max(start, time - Time.fixedDeltaTime);
                    Warnings.Add("preview window shifted for authored particle emission");
                    return Scan(start);
                }
                return peak;

                Measurement Scan(float from)
                {
                    float endTime = from + piece.Duration;
                    float preferred = from + .7f * piece.Duration;
                    var best = new Measurement { Time = preferred };
                    float firstVisible = float.PositiveInfinity;
                    Sample(from);
                    for (float time = from;; time = Mathf.Min(time + Time.fixedDeltaTime, endTime))
                    {
                        AdvanceTo(time);
                        var current = MeasureCurrent(camera);
                        if (current.World.HasValue)
                        {
                            firstVisible = Mathf.Min(firstVisible, time);
                            bool sameSpan = Mathf.Abs(current.Span - best.Span) < .001f;
                            if (!best.World.HasValue || current.Particles > best.Particles ||
                                (current.Particles == best.Particles && (sameSpan
                                    ? Mathf.Abs(time - preferred) < Mathf.Abs(best.Time - preferred)
                                    : current.Span > best.Span)))
                            {
                                current.Time = time;
                                best = current;
                            }
                        }
                        if (time >= endTime) break;
                    }
                    best.FirstVisibleTime = firstVisible;
                    return best;
                }
            }

            static float EmissionWindow(ParticleSystem system)
            {
                var main = system.main;
                float cycle = main.duration;
                float rate = MaxValue(system.emission.rateOverTime);
                if (main.loop && rate > 0f) cycle = Mathf.Max(cycle, 1f / rate);
                return (MaxValue(main.startDelay) + cycle + MaxValue(main.startLifetime)) / Mathf.Max(.01f, main.simulationSpeed);

            }

            static float MaxValue(ParticleSystem.MinMaxCurve value) => value.mode switch
            {
                ParticleSystemCurveMode.Constant => value.constant,
                ParticleSystemCurveMode.TwoConstants => Mathf.Max(value.constantMin, value.constantMax),
                ParticleSystemCurveMode.Curve => MaxKey(value.curve) * value.curveMultiplier,
                _ => Mathf.Max(MaxKey(value.curveMin), MaxKey(value.curveMax)) * value.curveMultiplier
            };

            static float MaxKey(AnimationCurve curve)
            {
                float maximum = 0f;
                for (int i = 0; i < curve.length; i++) maximum = Mathf.Max(maximum, curve[i].value);
                return maximum;
            }

            public void Fit(Camera camera, Measurement peak)
            {
                for (int iteration = 0; piece.Scale == 0 && iteration < 3; iteration++)
                {
                    var size = peak.Local?.size ?? Vector3.zero;
                    if (size.sqrMagnitude < .000001f) return;
                    float width = Mathf.Max(size.x, size.z);
                    var target = piece.Target;
                    float across = target.x > 0 ? Scale(target.x, width)
                        : target.z > 0 ? Scale(target.z, size.z) : Scale(target.y, size.y);
                    float up = target.y > 0 && size.y > .001f ? Scale(target.y, size.y) : across;
                    var adjustment = new Vector3(across, up, across);
                    if ((adjustment - Vector3.one).sqrMagnitude < .0004f) break;
                    scaleRoot.localScale = Vector3.Scale(scaleRoot.localScale, adjustment);
                    peak = Measure(camera, peak.Time);
                }

                if (peak.Local is Bounds foot && piece.Form is Shape.Grounded or Shape.Column or Shape.ClusterRing or Shape.Upward)
                {
                    var anchorLocal = stage.InverseTransformPoint(anchor);
                    var shift = new Vector3(0, anchorLocal.y - foot.min.y, 0);
                    if (piece.Form is Shape.Column or Shape.ClusterRing)
                    {
                        shift.x = anchorLocal.x - foot.center.x;
                        shift.z = anchorLocal.z - foot.center.z;
                    }
                    scaleRoot.localPosition = shift;
                }
                else if (peak.Local is Bounds groundEffect && piece.At is Anchor.FoeGround or Anchor.NearGround)
                {
                    float floor = stage.InverseTransformPoint(anchor).y;
                    if (groundEffect.max.y < floor + .04f)
                        scaleRoot.localPosition = Vector3.up * (floor - groundEffect.min.y);
                }
                if (piece.Form != Shape.ClusterRing) return;
                var offset = new Vector3(0, 0, 2f);
                var basePosition = scaleRoot.localPosition;
                scaleRoot.localPosition = basePosition + offset;
                for (int i = 1; i < 5; i++)
                {
                    var cluster = Object.Instantiate(scaleRoot, root, false);
                    cluster.localRotation = Quaternion.Euler(0, 72f * i, 0);
                    cluster.localPosition = cluster.localRotation * (basePosition + offset);
                }

                static float Scale(float target, float size) => target > 0 && size > .001f ? Mathf.Clamp(target / size, .05f, 20f) : 1f;
            }

            public Measurement Measure(Camera camera, float time)
            {
                Sample(time);
                var result = MeasureCurrent(camera);
                result.Time = time;
                return result;
            }

            Measurement MeasureCurrent(Camera camera)
            {
                var result = new Measurement();
                foreach (var renderer in root.GetComponentsInChildren<Renderer>())
                {
                    if (!renderer.enabled || renderer.forceRenderingOff) continue;
                    if (renderer is ParticleSystemRenderer systemRenderer)
                    {
                        var system = systemRenderer.GetComponent<ParticleSystem>();
                        int count = system.particleCount;
                        bool sprites = systemRenderer.renderMode != ParticleSystemRenderMode.None && systemRenderer.sharedMaterial;
                        bool hasTrailGeometry = false;
                        var particleTrails = system.trails;
                        if (particleTrails.enabled && systemRenderer.trailMaterial && (count > 0 || !particleTrails.dieWithParticles))
                        {
                            baked.Clear();
                            systemRenderer.BakeTrailsMesh(baked, camera, WorldBake);
                            baked.GetVertices(vertices);
                            foreach (var vertex in vertices) hasTrailGeometry |= Add(vertex);
                        }
                        if (count == 0 || (!sprites && !hasTrailGeometry)) continue;

                        // Baking billboard meshes in batch mode hit a native particle-array assertion.
                        // Use the live particles' sizes, simulation space and alpha directly.
                        if (live.Length < count) Array.Resize(ref live, Mathf.NextPowerOfTwo(count));
                        count = system.GetParticles(live);
                        var main = system.main;
                        var simulation = main.simulationSpace switch
                        {
                            ParticleSystemSimulationSpace.Local => system.transform,
                            ParticleSystemSimulationSpace.Custom => main.customSimulationSpace,
                            _ => null
                        };
                        Vector3 scale = system.transform.lossyScale;
                        scale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
                        for (int i = 0; i < count; i++)
                        {
                            var particle = live[i];
                            var size = Vector3.Scale(particle.GetCurrentSize3D(system), scale);
                            bool hasOpacity = particle.GetCurrentColor(system).a >= 3;
                            bool visibleSprite = sprites && hasOpacity && size.sqrMagnitude >= .00000001f;
                            bool visibleTrail = hasTrailGeometry && (hasOpacity || !particleTrails.inheritParticleColor);
                            if (!visibleSprite && !visibleTrail) continue;
                            result.Particles++;
                            if (!visibleSprite) continue;
                            var position = simulation ? simulation.TransformPoint(particle.position) : particle.position;
                            var radius = Vector3.one * Mathf.Max(size.x, size.y, size.z) * .5f;
                            Add(position - radius);
                            Add(position + radius);
                            if (systemRenderer.renderMode == ParticleSystemRenderMode.Stretch)
                            {
                                var velocity = particle.totalVelocity;
                                if (simulation) velocity = simulation.TransformVector(velocity);
                                var tail = position - velocity.normalized * (radius.x * systemRenderer.lengthScale +
                                    velocity.magnitude * systemRenderer.velocityScale);
                                Add(tail - radius);
                                Add(tail + radius);
                            }
                        }
                    }
                    else if (renderer is TrailRenderer trail)
                    {
                        if (trail.positionCount < 2) continue;
                        var bounds = new Bounds(trail.GetPosition(0), Vector3.zero);
                        for (int i = 1; i < trail.positionCount; i++) bounds.Encapsulate(trail.GetPosition(i));
                        bounds.Expand(trail.widthMultiplier * MaxKey(trail.widthCurve));
                        foreach (var point in Corners(bounds)) Add(point);
                    }
                    else if (renderer.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh)
                    {
                        float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
                        foreach (var point in Corners(filter.sharedMesh.bounds))
                        {
                            var world = filter.transform.TransformPoint(point);
                            Add(world);
                            float y = stage.InverseTransformPoint(world).y;
                            minY = Mathf.Min(minY, y);
                            maxY = Mathf.Max(maxY, y);
                        }
                        if (piece.Form == Shape.ClusterRing && renderer.transform.IsChildOf(scaleRoot))
                            result.ClusterHeight = Mathf.Max(result.ClusterHeight, maxY - minY);
                    }
                }
                return result;

                bool Add(Vector3 point)
                {
                    if (!float.IsFinite(point.x) || !float.IsFinite(point.y) || !float.IsFinite(point.z)) return false;
                    var world = result.World ?? new Bounds(point, Vector3.zero);
                    world.Encapsulate(point);
                    result.World = world;
                    var localPoint = stage.InverseTransformPoint(point);
                    var local = result.Local ?? new Bounds(localPoint, Vector3.zero);
                    local.Encapsulate(localPoint);
                    result.Local = local;
                    return true;
                }
            }

            public void CheckShot(string label, Measurement measurement)
            {
                if (particles.Length > 0 && measurement.Particles == 0) Warnings.Add($"{label}: no visible particles");
                if (!measurement.World.HasValue) Warnings.Add($"{label}: no visible geometry");
                foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                {
                    if (!renderer.enabled) continue;
                    bool untextured;
                    if (renderer is ParticleSystemRenderer particleRenderer)
                        untextured = (particleRenderer.renderMode != ParticleSystemRenderMode.None && !Textured(renderer.sharedMaterial)) ||
                            (renderer.GetComponent<ParticleSystem>().trails.enabled && !Textured(particleRenderer.trailMaterial));
                    else untextured = renderer.sharedMaterials.Length == 0 || renderer.sharedMaterials.Any(material => !Textured(material));
                    if (untextured) Warnings.Add($"{label}: untextured layer still on ({renderer.name})");
                }
            }

            public void Dispose()
            {
                if (root) Object.DestroyImmediate(root.gameObject);
                foreach (var item in owned) if (item) Object.DestroyImmediate(item);
                if (baked) Object.DestroyImmediate(baked);
            }
        }
    }

    public sealed partial class SorcererSandboxBuild
    {
        internal static void PreparePathSheetSkull(SorcererCatalogue catalogue, GameObject alternate, List<Object> owned)
        {
            var kit = Kits.Single(row => row.key == "charnelskull.skull");
            var sources = catalogue.effects;
            try
            {
                catalogue.effects = new[] { new KnightFxSources.Source { key = kit.key, prefab = Load<GameObject>(kit.path) } };
                // The brief identifies the Dark Fortress selection as the base skull.
                PrepareBone(catalogue, 2);
                OwnSkullParts();
                var finish = catalogue.boneFinish;

                // The catalogue's single-prop branch seats the eyes against the selected mesh.
                catalogue.effects[0].prefab = alternate;
                PrepareBone(catalogue, 1);
                OwnSkullParts();
                catalogue.boneFinish = finish;
                catalogue.boneSlots = Enumerable.Repeat(finish, catalogue.boneMesh.subMeshCount).ToArray();
            }
            finally { catalogue.effects = sources; }

            void OwnSkullParts()
            {
                foreach (var material in new[] { catalogue.socket, catalogue.eye })
                {
                    var texture = material.GetTexture(MapSlot(material));
                    texture.hideFlags = HideFlags.HideAndDontSave;
                    material.hideFlags = HideFlags.HideAndDontSave;
                    owned.Add(texture);
                    owned.Add(material);
                }
                catalogue.boneMesh.hideFlags = HideFlags.HideAndDontSave;
                owned.Add(catalogue.boneMesh);
            }
        }
    }
}
