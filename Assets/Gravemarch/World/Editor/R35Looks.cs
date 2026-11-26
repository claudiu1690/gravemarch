using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravemarch.Core;
using Gravemarch.CoreEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// World editor tools (including EnemyBuilder) live in the global namespace.
public static class R35Looks
{
    const string Out = EnemyBuilder.OutDir;
    const string Art = Out + "R35/";
    const string Shots = "docs/shots/round35/looks";
    const string LibraryPath = GMCoreBuild.Root + "Resources/GMCoreLibrary.asset";
    const string S = "Assets/Synty/";
    const string DF = S + "PolygonDarkFantasy/Prefabs/";
    const string DK = S + "PolygonDarkFortress/Prefabs/";
    const string DR = S + "PolygonDungeonRealms/Prefabs/";
    const string Att = DR + "Characters/Attachments/SM_Chr_Attach_";
    const string Arms = DR + "Weapons/SM_Wep_";
    const string Bow = S + "AnimationBowCombat/Prefabs/Bows/Recurve/Wep_RecurveBow_01.prefab";
    const string Human = S + "SidekickCharacters/Characters/HumanSpecies/HumanSpecies_01/HumanSpecies_01.prefab";
    const string HumanPalette = S + "SidekickCharacters/Characters/HumanSpecies/HumanSpecies_01/Textures/T_HumanSpecies_01ColorMap.png";
    const string Golem = S + "PolygonFantasyRivals/Prefabs/Characters/SM_Chr_BR_ElementalGolem_01.prefab";
    const string Cracks = S + "PolygonFantasyRivals/Textures/FantasyRivals_01_Elemental_Emissive.png";
    internal const string Socket = "R35_HandheldSocket";
    const float SlagHammerScale = 0.82f;
    static readonly string[] Keys = { "GraveGuard", "TombBearer", "CH_Golem", "CinderLegionary", "SkeletonArcherRanger", "CinderHurler" };
    static readonly StringBuilder log = new();

    static bool Flag(string name) => Environment.GetEnvironmentVariable(name) == "1";
    static void Note(string message) { log.AppendLine(message); Debug.Log("[R35Looks] " + message); }
    static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
    static bool Wearable(string path) => GMGearLooksBuild.Weapons.Any(w => w.path == path &&
        (GearTable.Starter.look == w.id || GearTable.Items.Any(it => it.look == w.id)));
    static string ChooseWeapon(string primary, string fallback) =>
        File.Exists(primary) && !Wearable(primary) ? primary : fallback;
    public static string LegionaryWeapon => ChooseWeapon(Arms + "Axe_Large_01.prefab", Arms + "Sword_Large_04.prefab");

    // Called by the dispatcher's Windows editor. Keep the project's review path and put the
    // images/report on the owner's output drive. Never replace an existing directory or link.
    static void PrepareShots()
    {
        if (Directory.Exists(Shots)) return;
        string link = Path.GetFullPath(Shots);
        string target = @"D:\Codex\outputs\2026-11-25\Gravemarch\round35\looks";
        Directory.CreateDirectory(Path.GetDirectoryName(link));
        Directory.CreateDirectory(target);
        var start = new System.Diagnostics.ProcessStartInfo("cmd.exe",
            $"/d /c mklink /J \"{link}\" \"{target}\"") { UseShellExecute = false, CreateNoWindow = true };
        using var process = System.Diagnostics.Process.Start(start);
        process.WaitForExit();
        if (process.ExitCode != 0 && !Directory.Exists(link)) throw new IOException("Could not create review junction " + link);
    }

    static GameObject Part(string path)
    {
        var src = Load<GameObject>(path);
        Note((src ? "  found " : "  MISSING ") + path);
        if (!src) throw new FileNotFoundException("Missing owned prefab", path);
        return src;
    }

    static Animator Rig(GameObject model)
    {
        var a = model.GetComponentInChildren<Animator>(true);
        if (!a) a = model.AddComponent<Animator>();
        if (!a.avatar || !a.avatar.isValid || !a.avatar.isHuman)
        {
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!r.sharedMesh) continue;
                var avatar = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(r.sharedMesh))
                    .OfType<Avatar>().FirstOrDefault(v => v.isValid && v.isHuman);
                if (avatar) { a.avatar = avatar; break; }
            }
        }
        if (!a.avatar || !a.avatar.isValid || !a.avatar.isHuman) throw new InvalidDataException(model.name + " humanoid: no");
        a.enabled = true;
        a.runtimeAnimatorController = null;
        a.applyRootMotion = false;
        a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return a;
    }

    static Transform Bone(Animator a, HumanBodyBones b)
    {
        var t = a.GetBoneTransform(b);
        if (!t && (b == HumanBodyBones.Chest || b == HumanBodyBones.Neck))
        {
            var fallback = b == HumanBodyBones.Chest ? HumanBodyBones.Spine : HumanBodyBones.Head;
            Note($"  fallback {b} -> {fallback}, unmapped on {a.avatar.name}");
            t = a.GetBoneTransform(fallback);
        }
        if (!t) throw new InvalidDataException($"{a.avatar.name} is missing {b}");
        return t;
    }

    static IEnumerable<Renderer> Visible(GameObject root) => root.GetComponentsInChildren<Renderer>()
        .Where(r => r.enabled && ((r is SkinnedMeshRenderer s && s.sharedMesh) ||
            (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh)));

    static void Clean(GameObject root)
    {
        foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
        {
            var lods = group.GetLODs();
            if (lods.Length > 0)
                foreach (var r in lods.Skip(1).SelectMany(l => l.renderers).Except(lods[0].renderers))
                    if (r) r.enabled = false;
            Object.DestroyImmediate(group);
        }
        foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r.enabled && r.gameObject.activeInHierarchy) continue;
            // Preserve every transform: merged Thralls use renderer-less transforms as bones.
            var f = r.GetComponent<MeshFilter>();
            Object.DestroyImmediate(r);
            if (f) Object.DestroyImmediate(f);
        }
    }

    static Bounds BoundsOf(IEnumerable<Renderer> renderers)
    {
        var b = new Bounds(); bool first = true;
        foreach (var r in renderers)
        {
            if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
        }
        if (first) throw new InvalidDataException("No visible mesh");
        return b;
    }

    // Position cross-pack props by their geometry, in metres in the body's forward (+Z)
    // frame. A pole/stone pivot can be metres from the visible centre.
    static void Fit(Animator a, string path, HumanBodyBones joint, Vector3 offset, Vector3 euler,
        float span, int axis = 1, bool chain = false, bool mirror = false, float fixedScale = 0f)
    {
        var at = Bone(a, joint);
        var go = Object.Instantiate(Part(path), a.transform);
        go.name = Path.GetFileNameWithoutExtension(path);
        Clean(go);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var b = BoundsOf(Visible(go));
        if (chain)
        {
            int longest = b.size.x > b.size.y ? 0 : 1;
            if (b.size.z > b.size[longest]) longest = 2;
            var from = longest == 0 ? Vector3.right : longest == 1 ? Vector3.up : Vector3.forward;
            go.transform.rotation = Quaternion.FromToRotation(from, Vector3.right);
            axis = longest;
        }
        float sc = fixedScale > 0 ? fixedScale : span / Mathf.Max(0.001f, b.size[axis]);
        go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(mirror ? -sc : sc, sc, sc));
        go.transform.rotation = a.transform.rotation * Quaternion.Euler(euler) * go.transform.rotation;
        go.transform.position += at.position + a.transform.rotation * offset - BoundsOf(Visible(go)).center;
        go.transform.SetParent(at, true);
        Note($"  {go.name} on {joint}, scale {sc:F3}");
    }

    static bool Wears(GameObject go, string name) =>
        Visible(go).Any(r => r.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0 ||
            (r is SkinnedMeshRenderer s && s.sharedMesh.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0));

    static void Handheld(GameObject root, Animator a, string path, string alias, float scale = 1, bool bow = false)
    {
        if (Wearable(path)) throw new InvalidDataException("Assigned to hero gear: " + path);
        var src = Part(path);
        // WarHammer does not match Core's "_Hammer" test. The alias is the same mesh
        // and pivot; its filename selects SeatHaftedLong instead of SeatEnemySword.
        if (alias != null)
        {
            var copy = Object.Instantiate(src);
            try { copy.name = alias; Save(copy, Out + alias + ".prefab"); }
            finally { Object.DestroyImmediate(copy); }
        }
        var slot = new GameObject(Socket).transform;
        var hand = Bone(a, bow ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        if (bow) hand = a.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.Equals("prop_l", StringComparison.OrdinalIgnoreCase)) ?? hand;
        slot.SetParent(hand, false);
        if (bow) slot.SetLocalPositionAndRotation(src.transform.localPosition, src.transform.localRotation);
        else
        {
            Vector3 p; Quaternion rot; string grip;
            if (path.Contains("Sword")) GMCoreBuild.SeatEnemySword(a, src, out p, out rot, out grip);
            else GMCoreBuild.SeatHaftedLong(a, src, 0.22f, out p, out rot, out grip);
            GMCoreBuild.EnemyGrip(a, out var fist, out _);
            slot.SetLocalPositionAndRotation(p + (1 - scale) * (fist - p), rot);
            Note("  source grip " + grip);
        }
        slot.localScale = src.transform.localScale * scale;
        var localGrip = slot.localPosition;
        var localTurn = slot.localEulerAngles;
        // The source prefab can animate on its own. Keep its weapon bone outside the
        // hand subtree so Core's hand-mesh centroid still measures only the fist.
        slot.SetParent(root.transform, true);
        var follow = slot.gameObject.AddComponent<ParentConstraint>();
        follow.AddSource(new ConstraintSource { sourceTransform = hand, weight = 1f });
        follow.SetTranslationOffset(0, localGrip); follow.SetRotationOffset(0, localTurn);
        follow.weight = 1; follow.locked = true; follow.constraintActive = true;
        var visual = Object.Instantiate(src, slot);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        // BuildModel applies the source prop's scale at the seat. Don't count it twice.
        visual.transform.localScale = Vector3.one;
        foreach (var animator in visual.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(animator);
        Clean(visual);
    }

    static void Save(GameObject go, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(go, path, out bool ok);
        if (!ok) throw new IOException("Could not save " + path);
    }

    static void Dress(string key, GameObject go, Animator a, bool alternate)
    {
        const HumanBodyBones chest = HumanBodyBones.Chest, head = HumanBodyBones.Head;
        switch (key)
        {
            case "GraveGuard":
                string helmet = alternate ? DK + "Characters/Chr_Attach/SM_Chr_Attach_Helmet_03.prefab"
                    : DF + "Characters/Attachments/SM_Chr_Attach_Skeleton_LightArmor_Helmet_01.prefab";
                Part(helmet);
                if (!Wears(go, Path.GetFileNameWithoutExtension(helmet)))
                    Fit(a, helmet, head, new Vector3(0, 0.10f, 0.015f), Vector3.zero, 0.33f);
                else Note("  retained manufacturer's seated helmet");
                string mace = Arms + "Mace_Medium_01.prefab";
                string guardWeapon = ChooseWeapon(mace, Arms + "WarHammer_Small_01.prefab");
                if (guardWeapon != mace) Note("  fallback small hammer: mace missing or assigned to wearable gear");
                Handheld(go, a, guardWeapon, "R35_Mace_Guard", 0.92f);
                break;
            case "TombBearer":
                float aboveChest = Bone(a, head).position.y - Bone(a, chest).position.y;
                Fit(a, DF + "Props/SM_Prop_Tomb_Stone_03.prefab", chest, new Vector3(0, aboveChest - 0.18f, -0.32f), new Vector3(-12, 180, 7), 1.25f);
                Fit(a, DF + "Props/SM_Prop_Chain_01.prefab", chest, new Vector3(0, 0.01f, 0.27f), new Vector3(0, 0, -21), 0.82f, chain: true);
                Fit(a, Att + "Bone_Shoulder_01.prefab", HumanBodyBones.LeftUpperArm, new Vector3(-0.02f, 0.05f, 0), Vector3.zero, 0.38f, 0);
                Handheld(go, a, Arms + "WarHammer_Large_02.prefab", "R35_Hammer_Tomb", 0.82f);
                break;
            case "CH_Golem":
                if (alternate)
                {
                    Fit(a, DK + "Props/SM_Prop_Chain_02.prefab", chest, new Vector3(0, 0.02f, 0.23f), new Vector3(0, 0, -22), 0.85f, chain: true);
                    Handheld(go, a, Arms + "WarHammer_Large_04.prefab", null, SlagHammerScale);
                }
                else Note("  Elemental body only, bare stone fists");
                break;
            case "CinderLegionary":
                Fit(a, Att + "Shoulder_01.prefab", HumanBodyBones.LeftUpperArm, new Vector3(-0.025f, 0.045f, 0), Vector3.zero, 0.34f, 0);
                Fit(a, Att + "Shoulder_01.prefab", HumanBodyBones.RightUpperArm, new Vector3(0.025f, 0.045f, 0), Vector3.zero, 0.34f, 0, mirror: true);
                Fit(a, Att + "Neckwrap_01.prefab", HumanBodyBones.Neck, new Vector3(0, -0.04f, 0), Vector3.zero, 0.43f, 0);
                Fit(a, DF + "Props/SM_Prop_Flag_Witch_Damaged_01.prefab", HumanBodyBones.Hips, new Vector3(-0.19f, -0.19f, 0.025f), new Vector3(0, 85, -8), 0, fixedScale: 0.12f);
                if (LegionaryWeapon != Arms + "Axe_Large_01.prefab") Note("  fallback large sword: axe missing or assigned to wearable gear");
                Handheld(go, a, LegionaryWeapon, null, 0.88f);
                break;
            case "SkeletonArcherRanger":
                string ranger = DF + "Characters/Attachments/SM_Chr_Attach_Skeleton_Ranger_";
                // Characters.fbx includes a separately exported, skinned hood with its
                // name reversed. Use its fitted position for the brief's standalone part.
                var stock = Visible(go).OfType<SkinnedMeshRenderer>().FirstOrDefault(r => r.name.Contains("Hood_Skeleton_Ranger"));
                var hoodOffset = new Vector3(0, 0.07f, 0); float hoodHeight = 0.34f;
                if (stock)
                {
                    var mesh = new Mesh();
                    try
                    {
                        stock.BakeMesh(mesh, true);
                        var from = Matrix4x4.TRS(stock.transform.position, stock.transform.rotation, Vector3.one);
                        var points = mesh.vertices;
                        var box = new Bounds(from.MultiplyPoint3x4(points[0]), Vector3.zero);
                        foreach (var point in points) box.Encapsulate(from.MultiplyPoint3x4(point));
                        hoodOffset = Quaternion.Inverse(a.transform.rotation) * (box.center - Bone(a, head).position);
                        hoodHeight = box.size.y;
                    }
                    finally { Object.DestroyImmediate(mesh); }
                    stock.enabled = false; Clean(go);
                }
                Fit(a, ranger + "Hood_01.prefab", head, hoodOffset, Vector3.zero, hoodHeight);
                if (Flag("GM_R35_NO_CAPE") || !Load<GameObject>(ranger + "Cape_01.prefab"))
                {
                    foreach (var r in Visible(go).Where(r => r.name.Contains("Cape")).ToArray()) r.enabled = false;
                    Clean(go);
                    Note("  fallback hood only: " + (Flag("GM_R35_NO_CAPE") ? "draw clipping flagged in review" : "cape asset missing"));
                }
                else if (!Wears(go, "Skeleton_Ranger_Cape"))
                    Fit(a, ranger + "Cape_01.prefab", chest, new Vector3(0, -0.18f, -0.15f), Vector3.zero, 0.98f);
                else Note("  found seated " + ranger + "Cape_01.prefab");
                Handheld(go, a, Bow, null, bow: true);
                break;
            case "CinderHurler":
                Fit(a, Att + "Hood_02.prefab", head, new Vector3(0, 0.08f, 0), Vector3.zero, 0.42f);
                Fit(a, Att + "Neckwrap_02.prefab", HumanBodyBones.Neck, new Vector3(0, -0.035f, 0), Vector3.zero, 0.40f, 0);
                break;
        }
    }

    static Texture2D Read(Texture source, int w, int h)
    {
        var previous = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        try
        {
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply(); return t;
        }
        finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(rt); }
    }

    static readonly Color Coal = new Color32(0x12, 0x0a, 0x0c, 255), Oxide = new Color32(0x5a, 0x14, 0x10, 255),
        Iron = new Color32(0xb8, 0x30, 0x1a, 255), Ember = new Color32(0xf0, 0x8a, 0x3a, 255);

    enum Finish { Pale, Guard, Rust, Stone, Chain, Thrall, HostIron, HostCloth, RangerCloth, Slag }

    static Finish Surface(string key, Renderer r, bool original, bool elemental)
    {
        bool Under(string fragment)
        {
            for (var t = r.transform; t; t = t.parent)
                if (t.name.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
        if (elemental) return Finish.Slag;
        if (key == "CinderLegionary" || key == "CinderHurler" || key == "CH_Golem")
        {
            if (original) return Finish.Thrall;
            return Under("Hood") || Under("Neckwrap") || Under("Flag") ? Finish.HostCloth : Finish.HostIron;
        }
        if (key == "GraveGuard" && !Under(Socket)) return Under("Helmet") ? Finish.Rust : Finish.Guard;
        if (key == "TombBearer" && Under("Tomb_Stone")) return Finish.Stone;
        if (key == "TombBearer" && Under("Prop_Chain")) return Finish.Chain;
        if (key == "SkeletonArcherRanger" && (Under("Skeleton_Ranger_Hood") || Under("Skeleton_Ranger_Cape")))
            return Finish.RangerCloth;
        return Finish.Pale;
    }

    static readonly (Color shadow, Color mid, Color light) RustRamp =
        (new Color32(33, 23, 19, 255), new Color32(100, 52, 28, 255), new Color32(159, 83, 38, 255)),
        StoneRamp = (new Color32(43, 34, 23, 255), new Color32(79, 67, 39, 255), new Color32(116, 98, 56, 255)),
        ChainRamp = (new Color32(22, 16, 16, 255), new Color32(56, 42, 33, 255), new Color32(94, 72, 50, 255)),
        HostIronRamp = (new Color32(26, 15, 17, 255), new Color32(65, 39, 33, 255), new Color32(106, 64, 44, 255)),
        HostClothRamp = (Coal, new Color32(65, 24, 22, 255), new Color32(103, 43, 30, 255)),
        RangerUmber = (new Color32(31, 19, 13, 255), new Color32(63, 38, 20, 255), new Color32(99, 65, 32, 255));

    static Color Patina((Color shadow, Color mid, Color light) ramp, float t) => t < 0.5f
        ? Color.Lerp(ramp.shadow, ramp.mid, 2f * t) : Color.Lerp(ramp.mid, ramp.light, 2f * t - 1f);

    // Decode palette bytes directly. This also keeps the review hero's tiny colour
    // map independent of importer compression, mip residency and first-frame streaming.
    static Texture2D Png(string path)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!t.LoadImage(File.ReadAllBytes(path))) throw new InvalidDataException("Invalid PNG: " + path);
            t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }
        catch { Object.DestroyImmediate(t); throw; }
    }

    static Texture2D Tile(Texture source, Finish finish, bool seams)
    {
        // Both CH_Thralls already have the Host ramp baked into their PNGs.
        if (finish == Finish.Thrall) return Png(AssetDatabase.GetAssetPath(source));
        int w = Mathf.Min(1024, source.width), h = Mathf.Min(1024, source.height);
        var tex = Read(source, w, h);
        Texture2D mask = null;
        try
        {
            if (seams)
            {
                var owned = Load<Texture2D>(Cracks);
                if (!owned) throw new FileNotFoundException("Missing elemental crack mask", Cracks);
                Note("  found " + Cracks + " (albedo mask)");
                mask = Read(owned, w, h);
            }
            var m = mask ? mask.GetPixels32() : null;
            var pixels = tex.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i];
                float luminance = 0.30f * c.r + 0.59f * c.g + 0.11f * c.b;
                if (finish == Finish.Slag)
                {
                    // Keep the ramp's dark end on rock. The owned elemental mask alone
                    // reaches the orange end, painted into base colour with zero emission.
                    float v = Mathf.InverseLerp(0.22f, 0.55f, luminance);
                    var rock = Color.Lerp(Coal, Oxide, 0.46f * v);
                    rock.g += 0.09f * v; rock.b += 0.055f * v;
                    float seam = seams ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.9f, m[i].r / 255f)) : 0;
                    pixels[i] = Color.Lerp(rock, Color.Lerp(Iron, Ember, 0.85f + 0.15f * v), seam);
                }
                else
                {
                    Color.RGBToHSV(c, out float hue, out float sat, out float val);
                    // Measured on the LightArmor mesh: iron swatches are 2–4%
                    // saturated, while bone starts above 21%. Keep the latter intact.
                    if (finish == Finish.Rust || (finish == Finish.Guard && sat < 0.16f))
                        pixels[i] = Patina(RustRamp, Mathf.InverseLerp(0.23f, 0.65f, luminance));
                    else if (finish == Finish.Stone) pixels[i] = Patina(StoneRamp, Mathf.InverseLerp(0.13f, 0.74f, luminance));
                    else if (finish == Finish.Chain) pixels[i] = Patina(ChainRamp, Mathf.InverseLerp(0.07f, 0.62f, luminance));
                    else if (finish == Finish.HostIron) pixels[i] = Patina(HostIronRamp, Mathf.InverseLerp(0.06f, 0.77f, luminance));
                    else if (finish == Finish.HostCloth) pixels[i] = Patina(HostClothRamp, Mathf.InverseLerp(0.06f, 0.66f, luminance));
                    // On the owned hood and cape the old moss cloth is green-dominant.
                    // The feather and leather stitching share these meshes and keep their colours.
                    else if (finish == Finish.RangerCloth && c.g >= c.r && c.g > c.b)
                        pixels[i] = Patina(RangerUmber, Mathf.InverseLerp(0.09f, 0.64f, luminance));
                    else if (sat > 0.17f && (hue < 0.07f || hue > 0.88f))
                        pixels[i] = Color.HSVToRGB(0.091f, Mathf.Clamp(sat, 0.45f, 0.77f), val * 0.89f);
                }
            }
            tex.SetPixels32(pixels); tex.Apply(); return tex;
        }
        catch { Object.DestroyImmediate(tex); throw; }
        finally { if (mask) Object.DestroyImmediate(mask); }
    }

    static Material Atlas(string key, List<(Texture map, Finish finish)> maps, bool slag, out Rect[] rects)
    {
        var tiles = new List<Texture2D>();
        var atlas = new Texture2D(2, 2, TextureFormat.RGB24, false);
        try
        {
            foreach (var tile in maps) tiles.Add(Tile(tile.map, tile.finish, false));
            if (slag) tiles.Add(Tile(maps.Single().map, Finish.Slag, true));
            rects = atlas.PackTextures(tiles.ToArray(), 8, 4096, false);
            if (rects == null || rects.Length != tiles.Count) throw new InvalidDataException("Could not pack " + key);
            string path = Art + key + "_albedo.png";
            File.WriteAllBytes(path, atlas.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = true; importer.maxTextureSize = 4096;
            importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            string mp = Art + key + ".mat";
            var mat = Load<Material>(mp);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP Lit missing");
            if (!mat) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, mp); }
            mat.shader = shader; mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseMap", Load<Texture2D>(path)); mat.SetFloat("_Smoothness", 0.18f);
            mat.SetColor("_EmissionColor", Color.black); mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(mat); return mat;
        }
        finally { foreach (var t in tiles) Object.DestroyImmediate(t); Object.DestroyImmediate(atlas); }
    }

    static Mesh MeshOf(Renderer r) => r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh;

    // The elemental mask also covers a broad rock swatch (about one fifth of the
    // source surface). Admit only its narrow facets, up to 3% of actual triangle area.
    static HashSet<int> CrackFaces(Renderer r)
    {
        var mesh = MeshOf(r);
        if (mesh.subMeshCount != 1) throw new InvalidDataException("Unexpected elemental mesh layout");
        var source = Load<Texture2D>(Cracks);
        if (!source) throw new FileNotFoundException("Missing elemental crack mask", Cracks);
        var mask = Read(source, 1024, 1024);
        var baked = new Mesh();
        try
        {
            ((SkinnedMeshRenderer)r).BakeMesh(baked, true);
            var toWorld = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
            var v = baked.vertices.Select(toWorld.MultiplyPoint3x4).ToArray(); var uv = mesh.uv;
            var tri = mesh.GetTriangles(0); var narrow = new List<(int face, float area, float width)>();
            float total = 0, painted = 0;
            for (int j = 0; j < tri.Length; j += 3)
            {
                int a = tri[j], b = tri[j + 1], c = tri[j + 2];
                float area = 0.5f * Vector3.Cross(v[b] - v[a], v[c] - v[a]).magnitude;
                total += area;
                var cell = (uv[a] + uv[b] + uv[c]) / 3;
                if (area < 1e-9f || mask.GetPixelBilinear(cell.x, cell.y).r < 0.5f) continue;
                float longest = Mathf.Max(Vector3.Distance(v[a], v[b]), Vector3.Distance(v[b], v[c]), Vector3.Distance(v[c], v[a]));
                float width = 2 * area / longest;
                if (width <= 0.045f) narrow.Add((j / 3, area, width));
            }
            var selected = new HashSet<int>();
            foreach (var f in narrow.OrderBy(x => x.width))
                if (painted + f.area <= 0.03f * total) { painted += f.area; selected.Add(f.face); }
            Note($"  orange albedo: {selected.Count} masked seam triangles, {painted / total:P2} of surface");
            if (selected.Count == 0) throw new InvalidDataException("Elemental mask did not overlap any narrow faces");
            return selected;
        }
        finally { Object.DestroyImmediate(baked); Object.DestroyImmediate(mask); }
    }

    // On the high camera the elemental's hanging forearms overlap its hips and the
    // hunched head sits inside the shoulder outline. Change its skin bindings on
    // the generated mesh. The original avatar and the game's locomotion/attacks
    // still drive every joint. Calibrate in the same humanoid idle as the game.
    static Matrix4x4[] GolemBinds(GameObject source, Mesh mesh, Transform[] renderBones)
    {
        var pose = Object.Instantiate(source);
        try
        {
            var a = Rig(pose);
            var lib = Load<Library>(LibraryPath);
            var idle = lib ? lib.clips.FirstOrDefault(c => c.key == "e_idle")?.clip : null;
            if (idle) Sample(a, idle, 0.32f);
            else Note("  fallback golem fitting pose: Library e_idle unavailable, using authored stance");
            var bones = Visible(pose).OfType<SkinnedMeshRenderer>().Single().bones;
            var binds = mesh.bindposes;
            var left = Bone(a, HumanBodyBones.LeftUpperArm);
            var right = Bone(a, HumanBodyBones.RightUpperArm);
            Vector3 across = Vector3.ProjectOnPlane(right.position - left.position, Vector3.up).normalized;
            void OpenArm(Transform shoulder, Transform forearm, Transform hand, Vector3 outwards)
            {
                var arm = hand.position - shoulder.position;
                var turn = Quaternion.FromToRotation(arm, arm + 0.32f * outwards);
                var pivot = shoulder.position;
                var adjust = Matrix4x4.TRS(pivot + 0.035f * outwards, turn, Vector3.one) * Matrix4x4.Translate(-pivot);
                int forearmIndex = Array.IndexOf(bones, forearm);
                if (forearmIndex < 0) throw new InvalidDataException("Missing elemental skin binding for " + forearm.name);
                for (int i = 0; i < bones.Length; i++)
                {
                    var b = bones[i];
                    if (!b || !b.IsChildOf(shoulder)) continue;
                    // A shared humanoid walk opens the fingers. Per-finger offsets
                    // then pull long slivers out of this widened, segmented rock hand.
                    // Keep its posed knuckles together as one fist on the moving forearm.
                    bool fist = b.IsChildOf(hand);
                    var driver = fist ? forearm : b;
                    binds[i] = driver.worldToLocalMatrix * adjust * b.localToWorldMatrix * binds[i];
                    if (fist) renderBones[i] = renderBones[forearmIndex];
                }
                Note($"  elemental {shoulder.name}: opened {Quaternion.Angle(Quaternion.identity, turn):F1} degrees around the shoulder");
            }
            OpenArm(left, Bone(a, HumanBodyBones.LeftLowerArm), Bone(a, HumanBodyBones.LeftHand), -across);
            OpenArm(right, Bone(a, HumanBodyBones.RightLowerArm), Bone(a, HumanBodyBones.RightHand), across);
            Note("  bare fists: wrist and finger skin follows each forearm in the fitted stone-fist pose");
            var head = Bone(a, HumanBodyBones.Head);
            var neck = a.GetBoneTransform(HumanBodyBones.Neck);
            Vector3 lift = Vector3.up * 0.14f - a.transform.forward * 0.055f;
            for (int i = 0; i < bones.Length; i++)
            {
                var b = bones[i];
                if (!b) continue;
                float strength = b == head || b.IsChildOf(head) ? 1f : b == neck ? 0.5f : 0f;
                if (strength > 0) binds[i] = Matrix4x4.Translate(b.worldToLocalMatrix.MultiplyVector(lift * strength)) * binds[i];
            }
            return binds;
        }
        finally { Object.DestroyImmediate(pose); }
    }

    // EnemyBuilder.MergeToOne writes to World/Generated. Keep this lane's products in
    // World/Enemies. Split shared vertices at submesh boundaries before remapping atlas UVs.
    static void Merge(GameObject go, Animator a, string key, bool slag, HashSet<Renderer> originals)
    {
        var parts = Visible(go).ToArray();
        if (slag && (parts.Length != 1 || parts[0].name != "Character_ElementalGolem_01" || !(parts[0] is SkinnedMeshRenderer)))
            throw new InvalidDataException("Elemental primary requires the sole owned body skin for bare fists");
        var maps = new List<(Texture map, Finish finish)>();
        var slots = new Dictionary<Renderer, int[]>();
        var swatches = new Dictionary<Color32, Texture2D>();
        Material mat; Rect[] rects;
        var cracks = slag ? CrackFaces(parts.Single()) : null;
        try
        {
            foreach (var r in parts)
            {
                var materials = r.sharedMaterials;
                var finish = Surface(key, r, originals.Contains(r), slag);
                if (finish == Finish.RangerCloth) Note("  deep umber cloth on " + r.name);
                slots[r] = new int[MeshOf(r).subMeshCount];
                for (int s = 0; s < slots[r].Length; s++)
                {
                    var material = materials.Length > 0 ? materials[Mathf.Min(s, materials.Length - 1)] : null;
                    if (!material) throw new InvalidDataException($"{key}/{r.name} submesh {s}: missing material");
                    var source = GMCoreBuild.SourceTexture(material);
                    if (!source)
                    {
                        string prop = material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
                        if (!material.HasProperty(prop)) throw new InvalidDataException("Missing albedo on " + material.name);
                        Color32 color = material.GetColor(prop);
                        if (!swatches.TryGetValue(color, out var swatch))
                        {
                            swatch = new Texture2D(8, 8, TextureFormat.RGB24, false) { name = material.name + "_colour" };
                            swatch.SetPixels32(Enumerable.Repeat(color, 64).ToArray()); swatch.Apply();
                            swatches.Add(color, swatch);
                        }
                        Note($"  fallback {r.name}/{material.name}: no colour map, using its authored {prop}");
                        source = swatch;
                    }
                    var tile = (source, finish);
                    int slot = maps.IndexOf(tile);
                    if (slot < 0) { slot = maps.Count; maps.Add(tile); }
                    slots[r][s] = slot;
                }
            }
            Note("  maps " + string.Join(", ", maps.Select(t => t.map.name + " [" + t.finish + "]")));
            mat = Atlas(key, maps, slag, out rects);
        }
        finally { foreach (var t in swatches.Values) Object.DestroyImmediate(t); }
        var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var uv = new List<Vector2>();
        var bones = new List<Transform>(); var binds = new List<Matrix4x4>();
        var weights = new List<BoneWeight>(); var triangles = new List<int>();
        bool wingless = key == "CH_Golem" && !slag;
        var hammerSocket = wingless ? go.transform.Find(Socket) : null;
        int omitted = 0;
        foreach (var r in parts)
        {
            var mesh = MeshOf(r); var smr = r as SkinnedMeshRenderer;
            int start = bones.Count;
            if (smr)
            {
                var sb = smr.bones; var bp = slag ? GolemBinds(go, mesh, sb) : mesh.bindposes;
                if (sb.Length == 0 || sb.Length != bp.Length) throw new InvalidDataException("Invalid skin on " + r.name);
                bones.AddRange(sb.Select(b => b ? b : (smr.rootBone ? smr.rootBone : smr.transform)));
                binds.AddRange(bp);
            }
            else { bones.Add(r.transform); binds.Add(Matrix4x4.identity); }
            var v = mesh.vertices; var n = mesh.normals; var srcUv = mesh.uv;
            var bw = smr ? mesh.boneWeights : null;
            // EnemyBuilder merged the two horns to one rigid bone and the wings
            // to their own bones. Drop only whole attachment faces in this copy.
            bool[] exclude = null;
            if (smr && originals.Contains(r))
            {
                if (wingless) exclude = smr.bones.Select(b => b && b.name.IndexOf("Wing", StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
                if (key == "CinderHurler") exclude = smr.bones.Select(b => b && b.name == "Horns").ToArray();
            }
            bool Excluded(int vertex) => exclude[bw[vertex].boneIndex0] && bw[vertex].weight0 >= 0.999f;
            bool flip = !smr && r.transform.localToWorldMatrix.determinant < 0f;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var remap = new Dictionary<(int vertex, int tile), int>();
                var indices = mesh.GetTriangles(s);
                for (int j = 0; j < indices.Length; j++)
                {
                    if (exclude != null && j % 3 == 0)
                    {
                        bool first = Excluded(indices[j]);
                        if (first != Excluded(indices[j + 1]) || first != Excluded(indices[j + 2]))
                            throw new InvalidDataException("Shared attachment/body triangle on " + r.name);
                        if (first) { omitted++; j += 2; continue; }
                    }
                    int k = indices[flip && j % 3 != 0 ? (j % 3 == 1 ? j + 1 : j - 1) : j];
                    int tile = cracks != null && cracks.Contains(j / 3) ? rects.Length - 1 : slots[r][s];
                    if (!remap.TryGetValue((k, tile), out int index))
                    {
                        Rect rect = rects[tile];
                        index = vertices.Count; remap.Add((k, tile), index); vertices.Add(v[k]); normals.Add(n[k]);
                        var p = srcUv.Length == v.Length ? srcUv[k] : new Vector2(0.5f, 0.5f);
                        float Wrap(float x) => x >= 0 && x <= 1 ? x : Mathf.Repeat(x, 1);
                        uv.Add(new Vector2(rect.x + rect.width * Wrap(p.x), rect.y + rect.height * Wrap(p.y)));
                        var weight = smr ? bw[k] : new BoneWeight { weight0 = 1 };
                        weight.boneIndex0 += start; weight.boneIndex1 += start;
                        weight.boneIndex2 += start; weight.boneIndex3 += start; weights.Add(weight);
                    }
                    triangles.Add(index);
                }
            }
        }
        if (wingless || key == "CinderHurler")
        {
            string part = wingless ? "CH_Gargoyle wings" : "CH_Thrall_A horns";
            if (omitted == 0) throw new InvalidDataException("Missing rigid attachment triangles for " + part);
            Note($"  omitted {omitted} triangles from {part} on the {key} copy");
        }
        var merged = new Mesh { name = key + "_skin", indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        merged.SetVertices(vertices); merged.SetNormals(normals); merged.SetUVs(0, uv);
        merged.boneWeights = weights.ToArray(); merged.bindposes = binds.ToArray(); merged.SetTriangles(triangles, 0);
        var path = Art + merged.name + ".asset";
        var saved = Load<Mesh>(path);
        if (saved) { EditorUtility.CopySerialized(merged, saved); EditorUtility.SetDirty(saved); Object.DestroyImmediate(merged); }
        else { AssetDatabase.CreateAsset(merged, path); saved = merged; }
        foreach (var r in parts)
        {
            var f = r.GetComponent<MeshFilter>();
            // Retain the fallback hammer's source mesh reference for Core's inert
            // weapon marker. Its visible triangles are already in the body skin.
            bool hammer = hammerSocket && r.transform.IsChildOf(hammerSocket);
            Object.DestroyImmediate(r); if (f && !hammer) Object.DestroyImmediate(f);
        }
        var skin = new GameObject("R35_Skin").AddComponent<SkinnedMeshRenderer>();
        skin.transform.SetParent(go.transform, false);
        skin.sharedMesh = saved; skin.bones = bones.ToArray(); skin.rootBone = Bone(a, HumanBodyBones.Hips);
        skin.sharedMaterial = mat;
        Note($"  {parts.Length} pieces -> one skin, one URP Lit material; {vertices.Count} vertices");
    }

    static void Make(string key, string path, bool alternate)
    {
        var go = Object.Instantiate(Part(path));
        try
        {
            go.name = key; go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Clean(go);
            var a = Rig(go);
            var originals = Visible(go).ToHashSet();
            Dress(key, go, a, alternate);
            Clean(go);
            Merge(go, a, key, key == "CH_Golem" && !alternate, originals);
            var skin = go.GetComponentInChildren<SkinnedMeshRenderer>(); var baked = new Mesh();
            try
            {
                skin.BakeMesh(baked, true);
                var toWorld = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
                var verts = baked.vertices.Select(toWorld.MultiplyPoint3x4).ToArray();
                // Allow the extremities to swing around the hips. Measure the visible mesh
                // so disabled alternate bodies and removed wings cannot inflate culling.
                float reach = verts.Max(v => skin.rootBone.InverseTransformPoint(v).magnitude);
                skin.localBounds = new Bounds(Vector3.zero, Vector3.one * (2.5f * reach + 0.15f));
                Note($"{key} | humanoid: yes ({a.avatar.name}) | source height {verts.Max(v => v.y) - verts.Min(v => v.y):F2} m | {path}");
            }
            finally { Object.DestroyImmediate(baked); }
            Save(go, Out + key + ".prefab");
        }
        finally { Object.DestroyImmediate(go); }
    }

    static void BuildOne(string key)
    {
        Note("\n" + key);
        if (key == "CH_Golem")
        {
            if (!Flag("GM_R35_WINGLESS"))
            {
                try
                {
                    Make(key, Golem, false);
                    return;
                }
                catch (Exception ex) when (ex is InvalidDataException || ex is FileNotFoundException)
                { Note("  fallback wingless Gargoyle: " + ex.Message); }
            }
            else Note("  fallback wingless Gargoyle: dispatcher flagged toy proportions in the hero comparison");
            Make(key, Out + "CH_Gargoyle.prefab", true);
            return;
        }
        if (key == "GraveGuard")
        {
            try { Make(key, DF + "Characters/SM_Chr_Skeleton_LightArmor_01.prefab", false); }
            catch (Exception ex) when (ex is FileNotFoundException || ex is InvalidDataException)
            {
                Note("  fallback Dungeon Realms skeleton and Fortress Helmet_03: " + ex.Message);
                Make(key, DR + "Characters/Chr_Skeleton_02.prefab", true);
            }
            return;
        }
        string path = key switch
        {
            "TombBearer" => DK + "Characters/SM_Chr_Behemoth_01.prefab",
            "CinderLegionary" => Out + "CH_Thrall_B.prefab",
            "SkeletonArcherRanger" => DF + "Characters/SM_Chr_Skeleton_Ranger_01.prefab",
            "CinderHurler" => Out + "CH_Thrall_A.prefab",
            _ => throw new ArgumentException(key)
        };
        Make(key, path, false);
    }

    public static void Build()
    {
        PrepareShots(); log.Clear();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (!AssetDatabase.IsValidFolder(Art.TrimEnd('/'))) AssetDatabase.CreateFolder(Out.TrimEnd('/'), "R35");
        int failures = 0;
        foreach (var key in Keys)
        {
            try { BuildOne(key); }
            catch (Exception ex) { failures++; Note(key + " FAILED: " + ex); }
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText(Shots + "/build_report.txt", log.ToString());
        if (failures != 0) throw new InvalidOperationException($"{failures} source builds failed. See {Shots}/build_report.txt");
    }

    public static void Apply()
    {
        Build();
        GMCoreBuild.Generate();
        var lib = Load<Library>(LibraryPath);
        var lines = new List<string> { "", "Generated Library" };
        var coreReport = File.Exists("docs/core_generate.txt") ? File.ReadAllLines("docs/core_generate.txt") : Array.Empty<string>();
        bool failed = false;
        foreach (var key in Keys)
        {
            var m = lib ? lib.models.FirstOrDefault(x => x.key == key) : null;
            if (m == null || !m.prefab) { lines.Add(key + " MISSING"); failed = true; continue; }
            var skins = Visible(m.prefab).OfType<SkinnedMeshRenderer>().ToArray();
            var nodes = m.prefab.GetComponentsInChildren<Transform>(true);
            var seat = nodes.FirstOrDefault(t => t.name == "GM_Weapon" || t.name == "GM_Bow");
            bool wingless = false, golemSourceOK = true;
            if (key == "CH_Golem")
            {
                var source = Load<GameObject>(Out + "CH_Golem.prefab");
                var gargoyle = Load<GameObject>(Out + "CH_Gargoyle.prefab");
                var sourceRig = source ? source.GetComponentInChildren<Animator>(true) : null;
                var fallbackRig = gargoyle ? gargoyle.GetComponentInChildren<Animator>(true) : null;
                wingless = sourceRig && fallbackRig && sourceRig.avatar == fallbackRig.avatar;
                golemSourceOK = sourceRig && (source.transform.Find(Socket) != null) == wingless;
                if (wingless)
                {
                    var marker = seat ? seat.Find("R35_SeatGeometry") : null;
                    var filter = marker ? marker.GetComponent<MeshFilter>() : null;
                    var owned = Load<GameObject>(Arms + "WarHammer_Large_04.prefab");
                    golemSourceOK &= filter && owned && filter.sharedMesh == owned.GetComponent<MeshFilter>().sharedMesh;
                }
                else golemSourceOK &= m.prefab.GetComponentsInChildren<MeshFilter>(true).Length == 0;
                lines.Add(wingless ? "CH_Golem loadout: wingless Gargoyle, merged WarHammer_Large_04"
                    : "CH_Golem loadout: Elemental, body skin only, bare fists");
            }
            bool armed = key == "GraveGuard" || key == "TombBearer" || key == "CinderLegionary" ||
                key == "SkeletonArcherRanger" || wingless;
            bool valid = golemSourceOK && skins.Length == 1 && Visible(m.prefab).Count() == 1 && m.smrSet.Length == 1 &&
                skins[0].sharedMaterials.Length == 1 && skins[0].sharedMesh.subMeshCount == 1 &&
                m.normal && m.flash && m.frost && m.fade && m.normal.GetColor("_EmissionColor").maxColorComponent == 0 &&
                !nodes.Any(t => t.name == Socket) && (armed ? seat && seat.Find("R35_SeatGeometry") : !seat);
            lines.Add($"{key} | {AssetDatabase.GetAssetPath(m.prefab)} | {m.height:F2} m | {skins.Length} visible skin(s) | " +
                $"seat {(seat ? seat.name : "unarmed")} | material/seat check {(valid ? "OK" : "FAILED")}");
            if (!valid) failed = true;
            lines.AddRange(coreReport.Where(line => line.StartsWith("model " + key + ":") || line.StartsWith("  " + key + " weapon ")));
            if (valid && key == "CinderLegionary" && LegionaryWeapon.EndsWith("Axe_Large_01.prefab"))
            {
                var attack = lib.clips.FirstOrDefault(c => c.key == Battle.ArenaArmouredLook(true).attackClip);
                if (attack?.clip && attack.hit > 0) lines.Add(AxeContact(m.prefab, attack));
                else lines.Add("  SKIPPED axe contact: Library attack clip or hit timing missing");
            }
        }
        File.AppendAllLines(Shots + "/build_report.txt", lines);
        if (failed) throw new InvalidDataException("Library validation failed. See " + Shots + "/build_report.txt");
    }

    // The 45% frame is already after contact. Measure the two-edged axe at the
    // actual hit, against the head's travel over the adjacent two animation frames.
    static string AxeContact(GameObject prefab, Library.ClipEntry clip)
    {
        var go = Object.Instantiate(prefab);
        try
        {
            var a = Rig(go);
            var seat = go.GetComponentsInChildren<Transform>(true).First(t => t.name == "GM_Weapon");
            var vertices = new List<Vector3>();
            foreach (var filter in seat.GetComponentsInChildren<MeshFilter>(true))
            {
                var local = seat.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                foreach (var p in filter.sharedMesh.vertices) vertices.Add(local.MultiplyPoint3x4(p));
            }
            // Owned Axe_Large_01 has its shaft along +Y and its head at the far end.
            float top = vertices.Max(p => p.y), bottom = vertices.Min(p => p.y);
            var head = vertices.Where(p => p.y > Mathf.Lerp(bottom, top, 0.75f)).ToArray();
            var bounds = new Bounds(head[0], Vector3.zero);
            foreach (var p in head) bounds.Encapsulate(p);
            var edge = bounds.size.x >= bounds.size.z ? Vector3.right : Vector3.forward;
            float step = 1f / clip.clip.frameRate;
            void At(float time) => Sample(a, clip.clip, Mathf.Clamp01(time / clip.clip.length));
            At(clip.hit - step); Vector3 prev = seat.TransformPoint(bounds.center);
            At(clip.hit + step); Vector3 next = seat.TransformPoint(bounds.center);
            At(clip.hit);
            Vector3 acrossShaft = Vector3.ProjectOnPlane(next - prev, seat.up);
            if (acrossShaft.sqrMagnitude < 0.000001f) return "  axe at contact: insufficient transverse travel to measure edge alignment";
            float angle = Mathf.Acos(Mathf.Clamp01(Mathf.Abs(Vector3.Dot(acrossShaft.normalized, seat.TransformDirection(edge).normalized)))) * Mathf.Rad2Deg;
            return $"  axe at contact {clip.hit:F3}s ({clip.hit / clip.clip.length:P1}): transverse travel is {angle:F1} degrees from cutting edge (0 edge-first, 90 flat-first)";
        }
        finally { Object.DestroyImmediate(go); }
    }

    // Run on the imported GM wrapper, after BuildModel has measured the unencumbered
    // fist and placed its weapon/bow. The visible handheld vertices already belong to
    // the body skin. Move only their bone. Keep Core's marker and its renderer lookup
    // for weapon FX, with the duplicate geometry on an inactive child.
    internal static void BindHandheld(GameObject root, bool golem)
    {
        var all = root.GetComponentsInChildren<Transform>(true);
        var socket = all.FirstOrDefault(t => t.name == Socket);
        if (!socket) return;
        var seat = all.FirstOrDefault(t => t.name == "GM_Weapon" || t.name == "GM_Bow");
        if (golem && !seat)
        {
            // Only the wingless source has this socket. Handheld already measured
            // its Round 33 seat. Keep an inactive renderer for Enemy.WeaponT.
            var mount = socket.GetComponent<ParentConstraint>();
            var hammer = socket.GetComponentInChildren<MeshFilter>(true);
            if (!hammer) // An older wingless source predates the retained mesh reference.
                hammer = Load<GameObject>(Arms + "WarHammer_Large_04.prefab")?.GetComponent<MeshFilter>();
            if (!mount || !hammer || !hammer.sharedMesh) throw new InvalidDataException("Incomplete wingless hammer socket");
            seat = new GameObject("GM_Weapon").transform;
            seat.SetParent(mount.GetSource(0).sourceTransform, false);
            seat.SetLocalPositionAndRotation(mount.GetTranslationOffset(0), Quaternion.Euler(mount.GetRotationOffset(0)));
            seat.localScale = Vector3.one * SlagHammerScale;
            seat.gameObject.AddComponent<MeshFilter>().sharedMesh = hammer.sharedMesh;
            seat.gameObject.AddComponent<MeshRenderer>().sharedMaterial = root.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
        }
        if (!seat) { Debug.LogError("[R35Looks] missing Core grip on " + root.name); return; }
        if (socket.TryGetComponent<ParentConstraint>(out var follow)) Object.DestroyImmediate(follow);
        socket.SetParent(seat.parent, false);
        socket.SetLocalPositionAndRotation(seat.localPosition, seat.localRotation);
        socket.localScale = seat.localScale;
        socket.name = seat.name;
        seat.name = "R35_SeatGeometry";
        seat.SetParent(socket, false);
        seat.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        seat.localScale = Vector3.one;
        seat.gameObject.SetActive(false);
    }

    sealed class Look
    {
        public string label, key, file, attack;
        public float scale;
        public Look(string label, string key, float scale, string file = null, string attack = "e_attack")
        { this.label = label; this.key = key; this.scale = scale; this.file = file; this.attack = attack; }
        public override string ToString() => $"{label} [{key} x{scale:0.####}]";
    }

    static List<Look> Roster(bool after, bool host)
    {
        if (after)
        {
            Look From(EnemyKind k, string file) => new Look(k.name, k.models[0], k.scale, file, k.attackClip);
            var guard = Battle.ArenaArmouredLook(host);
            var brute = Battle.ArenaBigBruteLook(host, host ? EnemyKind.CinderBrute : EnemyKind.PaleBrute);
            return host
                ? new List<Look> { From(brute, "slag_golem"), From(guard, "cinder_legionary"), From(EnemyKind.CinderHurler, "cinder_hurler") }
                : new List<Look> { From(guard, "grave_guard"), From(brute, "tomb_bearer"), From(EnemyKind.SkeletonArcher, "grave_ranger") };
        }
        if (!host) return new List<Look>
        {
            new("Armoured Soldier", "FantasySkeletons_02", 1.05f, "grave_guard"),
            new("Arena big Grave Behemoth", "Behemoth", 1.15f * 1.35f, "tomb_bearer", "e_heavy"),
            new("Skeleton Archer", "SkeletonArcher", 1f, "grave_ranger", "b_draw")
        };
        return new List<Look>
        {
            new("Arena big Gargoyle", "CH_Gargoyle", 1.12f * 1.35f, "slag_golem", "e_heavy"),
            new("Arena big Fiend", "CH_Fiend", 1.12f * 1.35f, "slag_golem_fiend", "e_heavy"),
            new("Arena armoured Fiend", "CH_Fiend", 1.12f, "cinder_legionary", "e_heavy"),
            new("Cinder Hurler", "CH_Witch", 0.85f, "cinder_hurler", "e_cast")
        };
    }

    static IEnumerable<Look> Comparisons(bool host)
    {
        if (!host) return new[] {
            new Look("Risen Soldier", "SkeletonSpecies_01", EnemyKind.Skeleton.scale),
            new Look("Armoured skeleton", "FantasySkeletons_03", EnemyKind.Skeleton.scale),
            new Look("Bone Captain", "BoneCaptain", EnemyKind.Captain.scale),
            new Look("Grave Behemoth", "Behemoth", EnemyKind.PaleBrute.scale) };
        return new[] {
            new Look("Thrall A", "CH_Thrall_A", EnemyKind.CinderThrall.scale), new Look("Thrall B", "CH_Thrall_B", EnemyKind.CinderThrall.scale),
            new Look("Cinder Brute Gargoyle", "CH_Gargoyle", EnemyKind.CinderBrute.scale), new Look("Cinder Brute Fiend", "CH_Fiend", EnemyKind.CinderBrute.scale),
            new Look("Ash Witch", "AshWitch", EnemyKind.CinderWitch.scale), new Look("Ember Captain", "EmberCaptain", EnemyKind.CinderCaptain.scale) };
    }

    static void Sample(Animator a, AnimationClip clip, float phase)
    {
        a.Rebind();
        var graph = PlayableGraph.Create("R35 pose");
        try
        {
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var node = AnimationClipPlayable.Create(graph, clip);
            AnimationPlayableOutput.Create(graph, "humanoid", a).SetSourcePlayable(node);
            graph.Play(); graph.Evaluate(0); graph.Evaluate(phase * clip.length);
        }
        finally { graph.Destroy(); }
    }

    sealed class Figure : IDisposable
    {
        public readonly GameObject root;
        public readonly Look look;
        readonly List<Object> transient = new();
        public Bounds focus;
        public Bounds Body => BoundsOf(Visible(root));
        public void Dispose()
        {
            Object.DestroyImmediate(root);
            foreach (var v in transient) Object.DestroyImmediate(v);
        }

        // A lineup has one baked hero pose and one set of materials. Instances
        // share those assets, including the first sheet of a fresh batch session.
        public Figure(Figure hero)
        {
            look = hero.look; root = Object.Instantiate(hero.root);
            focus = hero.focus; root.SetActive(true);
        }

        public Figure(Library lib, Look entry, string clipKey, float phase)
        {
            look = entry; root = new GameObject(entry.label);
            try
            {
                bool hero = entry.key == "Hero";
                var src = hero ? lib.heroSkeleton : lib.models.FirstOrDefault(m => m.key == entry.key)?.prefab;
                bool preset = hero && (!src || !Visible(src).Any());
                if (preset) src = Load<GameObject>(Human);
                if (!src) throw new FileNotFoundException("missing " + entry.key);
                var model = Object.Instantiate(src, root.transform);
                root.transform.rotation = Quaternion.Euler(0, 180, 0);
                var a = Rig(model);
                var clip = lib.clips.FirstOrDefault(c => c.key == clipKey)?.clip;
                if (!clip) throw new FileNotFoundException("missing Library clip " + clipKey);
                Sample(a, clip, phase);
                var grip = model.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "GM_Bow" || t.name == "GM_Weapon");
                var hand = Bone(a, grip && grip.name == "GM_Bow" ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                focus = new Bounds(hand.position, Vector3.one * 0.29f);
                if (!grip && (clipKey == "e_cast" || clipKey == "e_heavy"))
                    focus.Encapsulate(Bone(a, HumanBodyBones.LeftHand).position);
                var head = Bone(a, HumanBodyBones.Head);
                bool stoneFists = entry.key == "CH_Golem" && !grip && clipKey == entry.attack;
                if (stoneFists) focus = new Bounds(head.position, Vector3.zero);
                var palette = preset ? Png(HumanPalette) : null;
                if (palette) transient.Add(palette);
                foreach (var r in Visible(model).ToArray())
                {
                    var mats = r.sharedMaterials;
                    if (hero)
                    {
                        for (int i = 0; i < mats.Length; i++)
                        {
                            var lit = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                            transient.Add(lit);
                            lit.SetTexture("_BaseMap", palette ? palette : GMCoreBuild.SourceTexture(mats[i]));
                            lit.SetFloat("_Smoothness", 0.18f); mats[i] = lit;
                        }
                    }
                    if (r is SkinnedMeshRenderer smr)
                    {
                        var mesh = new Mesh(); transient.Add(mesh);
                        smr.BakeMesh(mesh, true); mesh.RecalculateBounds();
                        var flat = new GameObject("Baked " + smr.name);
                        flat.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                        flat.transform.SetParent(root.transform, true);
                        flat.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var mr = flat.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats;
                        if (stoneFists)
                        {
                            // The actual fists extend beyond the humanoid wrist pivots.
                            // Fit the posed head, torso and both whole arms. Actor scale
                            // and grounding are applied below, exactly as for the body.
                            var leftLeg = Bone(a, HumanBodyBones.LeftUpperLeg);
                            var rightLeg = Bone(a, HumanBodyBones.RightUpperLeg);
                            var upper = smr.bones.Select(b => b && !b.IsChildOf(leftLeg) && !b.IsChildOf(rightLeg)).ToArray();
                            var bw = smr.sharedMesh.boneWeights; var vs = mesh.vertices;
                            for (int j = 0; j < vs.Length; j++)
                                if (upper[bw[j].boneIndex0]) focus.Encapsulate(flat.transform.TransformPoint(vs[j]));
                        }
                        else if (grip && smr.transform.IsChildOf(grip)) focus.Encapsulate(mr.bounds);
                        else if (grip)
                        {
                            // In the merged looks the weapon lives in this skin. Frame its
                            // own posed vertices and fist, not the whole character's bounds.
                            var inGrip = smr.bones.Select(b => b && (b == grip || b.IsChildOf(grip))).ToArray();
                            var bw = smr.sharedMesh.boneWeights; var vs = mesh.vertices;
                            for (int j = 0; j < bw.Length; j++)
                                if (inGrip[bw[j].boneIndex0]) focus.Encapsulate(flat.transform.TransformPoint(vs[j]));
                        }
                        smr.enabled = false;
                    }
                    else
                    {
                        r.sharedMaterials = mats;
                        if (grip && (r.transform == grip || r.transform.IsChildOf(grip))) focus.Encapsulate(r.bounds);
                    }
                }
                float scale = entry.scale;
                if (hero)
                {
                    // The project's enemy_heights.txt uses head bone + 14 cm at human scale.
                    float h = head.position.y + 0.14f - Body.min.y;
                    if (h > 0.1f) scale = 1.64f / h;
                }
                // Bake at native size. Apply the game scale exactly once to the completed pose.
                root.transform.localScale = Vector3.one * scale;
                focus = new Bounds(focus.center * scale, focus.size * scale);
                Shift(Vector3.down * Body.min.y);
            }
            catch { Dispose(); throw; }
        }

        public void Shift(Vector3 delta) { root.transform.position += delta; focus.center += delta; }
        public void Black(Material ink)
        {
            foreach (var r in Visible(root))
            {
                var arr = r.sharedMaterials; for (int i = 0; i < arr.Length; i++) arr[i] = ink; r.sharedMaterials = arr;
            }
        }
    }

    const int Width = 1200, Height = 900;
    static readonly Vector3 Front = new Vector3(-0.08f, 0.09f, -1).normalized;
    static readonly Vector3 Side = new Vector3(-1, 0.09f, -0.04f).normalized;
    static readonly Look Hero = new("Hero", "Hero", 1);
    static readonly Color Backdrop = new Color(0.22f, 0.20f, 0.22f);

    static Vector3 ExtentsIn(Bounds b, Quaternion camera)
    {
        float Radius(Vector3 axis) => Vector3.Dot(new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z)), b.extents);
        return new Vector3(Radius(camera * Vector3.right), Radius(camera * Vector3.up), Radius(camera * Vector3.forward));
    }

    static void Arrange(List<Figure> row, Vector3 towardCamera)
    {
        var right = Quaternion.LookRotation(-towardCamera) * Vector3.right;
        float x = 0;
        foreach (var f in row)
        {
            var b = f.Body;
            float half = Vector3.Dot(b.extents, new Vector3(Mathf.Abs(right.x), Mathf.Abs(right.y), Mathf.Abs(right.z)));
            f.Shift(right * (x + half - Vector3.Dot(b.center, right)));
            x += 2 * half + 0.28f;
        }
        foreach (var f in row) f.Shift(-right * ((x - 0.28f) * 0.5f));
    }

    static Bounds RowBounds(List<Figure> row)
    {
        var b = row[0].Body; foreach (var f in row.Skip(1)) b.Encapsulate(f.Body); return b;
    }

    static void Frame(Camera cam, Bounds b, Vector3 offset, float aspect, float minSize = 0)
    {
        var rot = Quaternion.LookRotation(-offset);
        Vector3 e = ExtentsIn(b, rot);
        cam.orthographic = true;
        cam.aspect = aspect;
        cam.orthographicSize = Mathf.Max(minSize, Mathf.Max(e.y, e.x / aspect) * 1.15f, 0.26f);
        cam.transform.SetPositionAndRotation(b.center + offset.normalized * (e.z + 8f), rot);
    }

    // Fit the visible vertices, including the spread wings, to the same crop on
    // both factions. Perspective renderers near the edge cannot be fitted from
    // a single world-space AABB. Leave the game's pitch and view direction fixed.
    static float FitRow(Camera cam, List<Figure> row)
    {
        var points = new List<Vector3>();
        foreach (var f in row)
            foreach (var r in Visible(f.root))
            {
                var world = r.localToWorldMatrix;
                foreach (var v in MeshOf(r).vertices) points.Add(world.MultiplyPoint3x4(v));
            }
        float depth = cam.transform.InverseTransformPoint(RowBounds(row).center).z;
        for (int pass = 0; ; pass++)
        {
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            var view = cam.transform.worldToLocalMatrix;
            foreach (var v in points)
            {
                var p = view.MultiplyPoint3x4(v);
                var xy = new Vector2(p.x, p.y);
                if (!cam.orthographic) xy /= p.z;
                min = Vector2.Min(min, xy); max = Vector2.Max(max, xy);
            }
            if (pass == 2)
            {
                var span = max - min;
                float half = Mathf.Max(span.x / (2 * cam.aspect * 0.85f), span.y / (2 * 0.90f));
                if (cam.orthographic) cam.orthographicSize = half;
                else cam.fieldOfView = 2 * Mathf.Atan(half) * Mathf.Rad2Deg;
                return span.x / (2 * cam.aspect * half);
            }
            var mid = (min + max) * (cam.orthographic ? 0.5f : 0.5f * depth);
            cam.transform.position += cam.transform.right * mid.x + cam.transform.up * mid.y;
        }
    }

    static void Panel(Camera cam, Texture2D sheet, int x, int width)
    {
        var prev = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        try
        {
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            sheet.ReadPixels(new Rect(0, 0, width, Height), x, 0, false);
        }
        finally { cam.targetTexture = null; RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); }
    }

    static void Sheet(string dir, string name, Action<Texture2D> draw)
    {
        var sheet = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        try
        {
            draw(sheet); sheet.Apply(false);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), sheet.EncodeToPNG());
        }
        finally { Object.DestroyImmediate(sheet); }
    }

    static string Idle(Look l) => l.key == "Hero" ? "h_idle_plain" : l.key.StartsWith("SkeletonArcher") ? "b_idle" : "e_idle";

    static Figure TryFigure(Library lib, Look l, string clip, float t, List<string> order)
    {
        try { return new Figure(lib, l, clip, t); }
        catch (Exception ex)
        {
            string message = $"SKIPPED {l} {clip} at {t:P0}: {ex.Message}";
            order.Add(message); Debug.LogWarning("[R35Looks] " + message); return null;
        }
    }

    static void Individual(Library lib, Look l, Figure heroTemplate, Camera cam, string dir, List<string> order)
    {
        using (var enemy = TryFigure(lib, l, Idle(l), 0.32f, order))
        {
            if (enemy == null) return;
            using var hero = heroTemplate == null ? null : new Figure(heroTemplate);
            var pair = new List<Figure>();
            if (hero != null) pair.Add(hero);
            pair.Add(enemy);
            foreach (var (view, offset) in new[] { ("front", Front), ("side", Side) })
            {
                Arrange(pair, offset);
                Frame(cam, RowBounds(pair), offset, (float)Width / Height);
                string name = l.file + "_" + view;
                Sheet(dir, name, tex => Panel(cam, tex, 0, Width));
                order.Add(name + ".png   " + string.Join(" | ", pair.Select(f => f.look)));
                if (view == "front")
                    order.Add($"  Grounded idle heights: {string.Join(" | ", pair.Select(f => $"{f.look.label} {f.Body.size.y:F2} m"))}");
                foreach (var f in pair) f.Shift(new Vector3(-f.root.transform.position.x, 0, -f.root.transform.position.z));
            }
        }
        using var early = TryFigure(lib, l, l.attack, 0.45f, order);
        using var late = TryFigure(lib, l, l.attack, 0.70f, order);
        if (early == null || late == null) return;
        float handSide = l.key.StartsWith("SkeletonArcher") ? 1f : -1f;
        // The axe crosses the frontal sight line during follow-through. A shallow
        // three-quarter view shows more of both the blade and the hand in that panel.
        float frontSide = l.file == "cinder_legionary" ? 0.62f : 0.40f;
        foreach (var (view, offset) in new[] { ("front", new Vector3(handSide * frontSide, 0.20f, -1).normalized),
            ("side", new Vector3(handSide, 0.09f, -0.04f).normalized) })
        {
            string name = l.file + "_attack_" + view;
            const float aspect = (float)(Width / 2) / Height;
            float size = 0.46f * l.scale;
            foreach (var f in new[] { early, late })
            {
                var ext = ExtentsIn(f.focus, Quaternion.LookRotation(-offset));
                size = Mathf.Max(size, ext.y * 1.15f, ext.x * 1.15f / aspect);
            }
            Sheet(dir, name, tex =>
            {
                early.root.SetActive(true); late.root.SetActive(false);
                Frame(cam, early.focus, offset, aspect, size); Panel(cam, tex, 0, Width / 2);
                early.root.SetActive(false); late.root.SetActive(true);
                Frame(cam, late.focus, offset, aspect, size); Panel(cam, tex, Width / 2, Width / 2);
            });
            order.Add($"{name}.png   {l}: {l.attack} 45% | 70%");
        }
    }

    static void Faction(Library lib, List<Look> candidates, bool host, Figure hero, Camera cam, Material ink, string dir, List<string> order)
    {
        var row = new List<Figure>();
        try
        {
            var looks = new[] { Hero }.Concat(candidates);
            if (host) looks = looks.Append(new Look("Cinder Warden (existing)", EnemyKind.CinderWarden.models[0], EnemyKind.CinderWarden.scale));
            looks = looks.Concat(Comparisons(host));
            foreach (var l in looks)
            {
                var f = l == Hero ? (hero == null ? null : new Figure(hero)) : TryFigure(lib, l, Idle(l), 0.32f, order);
                if (f != null) row.Add(f);
            }
            if (row.Count == 0) return;
            Arrange(row, Vector3.back);
            var b = RowBounds(row);
            string label = "lineup_" + (host ? "cinder" : "pale") + "_";
            string names = string.Join(" | ", row.Select(f => f.look.ToString()));
            void Snap(string view)
            {
                Sheet(dir, label + view, tex => Panel(cam, tex, 0, Width));
                order.Add(label + view + ".png   " + names);
            }
            var low = new Vector3(0, 0.14f, -1).normalized;
            Frame(cam, b, low, (float)Width / Height);
            float lowWidth = FitRow(cam, row); Snap("low");
            cam.aspect = (float)Width / Height;
            float distance = host ? 55f : 19f;
            EnemyBuilder.HighCamera(cam, new Vector3(b.center.x, 0, b.center.z), 0f, distance);
            float highWidth = FitRow(cam, row);
            Snap("high");
            foreach (var f in row) f.Black(ink);
            cam.backgroundColor = new Color(0.90f, 0.87f, 0.80f); Snap("silhouette");
            order.Add($"  Projected row width: low {lowWidth:P1}, high/silhouette {highWidth:P1}. High: {distance:F0} m, pitch 50 degrees, vertical FOV {cam.fieldOfView:F1} degrees.");
        }
        finally { cam.backgroundColor = Backdrop; foreach (var f in row) f.Dispose(); }
    }

    static void GolemWalk(Library lib, Look golem, Figure reference, Camera cam, string dir, List<string> order)
    {
        using var idle = TryFigure(lib, golem, "e_idle", 0.32f, order);
        using var left = TryFigure(lib, golem, "e_walk", 0.25f, order);
        using var right = TryFigure(lib, golem, "e_walk", 0.75f, order);
        using var hero = reference == null ? null : new Figure(reference);
        var row = new[] { hero, left, idle, right }.Where(f => f != null).ToList();
        if (idle == null) return;
        Arrange(row, Vector3.back);
        cam.aspect = (float)Width / Height;
        EnemyBuilder.HighCamera(cam, new Vector3(idle.Body.center.x, 0, 0));
        Sheet(dir, "slag_golem_high_walk", tex => Panel(cam, tex, 0, Width));
        order.Add("slag_golem_high_walk.png   " + string.Join(" | ", row.Select(f =>
            f == hero ? "Hero" : f == idle ? "Golem idle 32%" : f == left ? "Golem walk 25%" : "Golem walk 75%")) +
            ". Gameplay camera at 19 m, pitch 50 degrees, vertical FOV 40 degrees, centred on the idle Golem.");
    }

    public static void LineupBefore() => Lineup(false);
    public static void LineupAfter() => Lineup(true);

    static void Lineup(bool after)
    {
        PrepareShots();
        string dir = Path.Combine(Shots, after ? "after" : "before");
        Directory.CreateDirectory(dir);
        var order = new List<string> { "Left to right; attack panels show two times in the same clip." };
        var lib = Load<Library>(LibraryPath);
        if (!lib) { order.Add("SKIPPED missing " + LibraryPath); File.WriteAllLines(dir + "/lineup_order.txt", order); Debug.LogWarning(order.Last()); return; }
        order.Add(lib.heroSkeleton && Visible(lib.heroSkeleton).Any() ? "Hero from " + AssetDatabase.GetAssetPath(lib.heroSkeleton)
            : "Hero fallback: Library rig has no visible mesh; using " + Human);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var stage = new GameObject("R35 review lights and camera");
        Material ink = null;
        bool asyncShaders = ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.53f, 0.52f); RenderSettings.fog = false;
            var sun = stage.AddComponent<Light>(); sun.type = LightType.Directional;
            sun.color = new Color(1, 0.92f, 0.80f); sun.intensity = 1.55f; sun.transform.rotation = Quaternion.Euler(35, 32, 0);
            var fill = new GameObject("Fill").AddComponent<Light>(); fill.transform.SetParent(stage.transform, false);
            fill.type = LightType.Directional; fill.intensity = 0.65f; fill.color = new Color(0.85f, 0.89f, 1f); fill.transform.rotation = Quaternion.Euler(25, -110, 0);
            var cam = new GameObject("Camera").AddComponent<Camera>(); cam.transform.SetParent(stage.transform, false);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Backdrop; cam.allowHDR = false;
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            ink = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            ink.SetColor("_BaseColor", Color.black);
            using var hero = TryFigure(lib, Hero, Idle(Hero), 0.32f, order);
            if (hero != null)
            {
                Frame(cam, hero.Body, Front, (float)Width / Height);
                var previous = RenderTexture.active;
                var warm = RenderTexture.GetTemporary(256, 192, 24);
                try { cam.targetTexture = warm; cam.Render(); cam.Render(); }
                finally { cam.targetTexture = null; RenderTexture.active = previous; RenderTexture.ReleaseTemporary(warm); }
                hero.root.SetActive(false);
            }
            foreach (bool host in new[] { false, true })
            {
                var roster = Roster(after, host);
                foreach (var l in roster)
                {
                    try { Individual(lib, l, hero, cam, dir, order); }
                    catch (Exception ex) { order.Add($"SKIPPED {l} proof: {ex}"); Debug.LogWarning(order.Last()); }
                }
                try { Faction(lib, roster, host, hero, cam, ink, dir, order); }
                catch (Exception ex) { order.Add($"SKIPPED {(host ? "Cinder" : "Pale")} row: {ex}"); Debug.LogWarning(order.Last()); }
                if (after && host)
                {
                    try { GolemWalk(lib, roster.First(l => l.key == "CH_Golem"), hero, cam, dir, order); }
                    catch (Exception ex) { order.Add("SKIPPED Golem walk proof: " + ex); Debug.LogWarning(order.Last()); }
                }
            }
        }
        finally
        {
            if (ink) Object.DestroyImmediate(ink);
            Object.DestroyImmediate(stage);
            ShaderUtil.allowAsyncCompilation = asyncShaders;
            File.WriteAllLines(Path.Combine(dir, "lineup_order.txt"), order);
        }
    }
}

// Executed on each Core regeneration, including release builds that call Generate directly.
// The source CH prefabs and every earlier GM wrapper are outside this allowlist.
internal sealed class R35SeatImporter : AssetPostprocessor
{
    void OnPostprocessPrefab(GameObject root)
    {
        const string prefix = GMCoreBuild.Root + "Generated/Prefabs/GM_";
        if (assetPath == prefix + "GraveGuard.prefab" || assetPath == prefix + "TombBearer.prefab" ||
            assetPath == prefix + "CinderLegionary.prefab" || assetPath == prefix + "SkeletonArcherRanger.prefab" ||
            assetPath == prefix + "CH_Golem.prefab") R35Looks.BindHandheld(root, assetPath == prefix + "CH_Golem.prefab");
    }
}
