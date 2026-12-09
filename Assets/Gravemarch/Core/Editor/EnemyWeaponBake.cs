using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    /// Bakes rigid mesh and material slots for the actual game rigs without rewriting their prefabs.
    public sealed class EnemyWeaponBake : IPreprocessBuildWithReport
    {
        const string ResourcePath = GMCoreBuild.Root + "Resources/" + EnemyWeaponLibrary.ResourceName + ".asset";
        const string Synty = "Assets/Synty/";
        const string Realms = "PolygonDungeonRealms", Fantasy = "PolygonDarkFantasy", Fortress = "PolygonDarkFortress";

        internal sealed class Recipe
        {
            public string key, shield;
            public EnemyKind kind;
            public float scale;
            public string[] weapons;
        }

        internal static IEnumerable<Recipe> Recipes()
        {
            string DR(string name) => Weapon(Realms, name);
            string DF(string name) => Weapon(Fantasy, name);
            string DK(string name) => Weapon(Fortress, name);
            IEnumerable<Recipe> Group(EnemyKind kind, float scale, string keys, params string[] weapons) =>
                keys.Split(' ').Select(key => new Recipe { key = key, kind = kind, scale = scale, weapons = weapons });

            var guard = Battle.ArenaArmouredLook(false);
            var legionary = Battle.ArenaArmouredLook(true);
            var fiend = EnemyKind.CinderBrute.With("fiend", "Cinder Fiend", new[] { "CH_Fiend" }, 1.2f);

            foreach (var r in Group(EnemyKind.Skeleton, 1f,
                "SkeletonSpecies_01 SkeletonSpecies_02 SkeletonSpecies_03 SkeletonSpecies_04 SkeletonSpecies_05 FantasySkeletons_03 FantasySkeletons_04 FantasySkeletons_05 V_P1 V_P2 V_P4 V_P5 V_FS04 V_FS05",
                DR("Mace_Medium_01"), DR("Sword_Small_03"))) yield return r;
            foreach (var r in Group(EnemyKind.Skeleton, .9f, "V_P3 V_P6", DF("Axe_01"), DR("Sword_Small_03"))) yield return r;
            foreach (var r in Group(EnemyKind.PaleRunner, 1f, "PaleRunner V_P7", DR("Knife_Small_01"), DR("Knife_Large_02"))) yield return r;
            foreach (var r in Group(EnemyKind.PaleRunner, 1f, "V_P8", DR("Knife_Small_01"), DF("Sickle_01"))) yield return r;
            // These rigs carry an R35 weapon inside the skinned body mesh. Retain the prefab
            // equipment until the body and its weapon can be rendered independently.
            foreach (var r in Group(guard, 1f, "GraveGuard V_P10a V_P10b"))
            {
                if (r.key != "GraveGuard") r.shield = DR("Shield_03");
                yield return r;
            }
            foreach (var r in Group(guard, 1f, "V_P11a", DF("Halberd_02"), DR("Spear_03"))) yield return r;
            foreach (var r in Group(guard, 1f, "V_P11b", DR("Spear_05"), DF("Halberd_01"))) yield return r;
            foreach (var r in Group(EnemyKind.PaleBrute, 1.1f, "Behemoth V_Behemoth", DK("Hammer_01"), DK("Mace_02"))) yield return r;
            foreach (var r in Group(EnemyKind.PaleBrute, 1.1f, "V_P13", DR("WarHammer_Large_01"), DK("Hammer_01"))) yield return r;
            foreach (var r in Group(EnemyKind.Necromancer, .55f, "NecromancerStaff Necromancer V_Necro V_P17", DK("Staff_02"), DR("Staff_03"))) yield return r;
            foreach (var r in Group(EnemyKind.Captain, .86f, "BoneCaptain V_BoneCaptain", DR("Axe_Large_02"), DR("Mace_Large_02"))) yield return r;
            foreach (var r in Group(EnemyKind.Champion, 1f, "V_P16", DF("Halberd_02"))) yield return r;

            foreach (var r in Group(EnemyKind.CinderThrall, 1f, "CH_Thrall_A CH_Thrall_B V_H2a V_H2c V_H3a",
                DR("Knife_Small_02"), DF("Cleaver_01"))) yield return r;
            foreach (var r in Group(EnemyKind.CinderThrall, 1f, "V_H2b V_H3b V_H3c",
                DR("Axe_Small_06"), DF("Cleaver_01"))) yield return r;
            foreach (var r in Group(legionary, .9f, "CinderLegionary V_H8 V_H9"))
            {
                if (r.key == "V_H9") r.shield = DR("Shield_07");
                yield return r;
            }
            foreach (var r in Group(legionary, 1f, "V_H10")) yield return r;
            foreach (var r in Group(fiend, 1.1f, "CH_Fiend V_H14", DK("Saw_01"), DK("Axe_01"))) yield return r;
            foreach (var r in Group(fiend, 1.1f, "V_H15", DR("Axe_Large_05"), DK("Axe_01"))) yield return r;
            foreach (var r in Group(EnemyKind.CinderWitch, .62f, "AshWitch CH_Witch V_H21 V_H22", DR("Staff_01"), DR("Staff_02"))) yield return r;
            foreach (var r in Group(EnemyKind.CinderCaptain, .93f, "EmberCaptain CH_Captain", DR("WarHammer_Large_02"), DR("Axe_Large_06"))) yield return r;
            foreach (var r in Group(EnemyKind.CinderCaptain, 1f, "V_H19", DR("Spear_06"), DF("Halberd_02"))) yield return r;

            // These fixed Captain arms, plus the two-handed Legionary, go into the proof alongside the swaps.
            foreach (var r in Group(EnemyKind.Champion, 1f, "PaleChampion")) yield return r;
            foreach (var r in Group(EnemyKind.CinderTyrant, 1f, "CinderTyrant V_H20")) yield return r;
            foreach (var r in Group(legionary, 1f, "V_H11")) yield return r;
        }

        static string Weapon(string pack, string name) => Synty + pack + "/Prefabs/Weapons/SM_Wep_" + name + ".prefab";

        public int callbackOrder => -20;
        public void OnPreprocessBuild(BuildReport report) => Bake();

        [MenuItem("Gravemarch/March/Bake enemy weapons and Storm assets")]
        public static void Bake() => BakeLibrary();

        internal static EnemyWeaponLibrary BakeLibrary()
        {
            var core = AssetDatabase.LoadAssetAtPath<Library>(GMCoreBuild.Root + "Resources/GMCoreLibrary.asset");
            if (!core) throw new InvalidOperationException("Generate the Gravemarch core library first.");

            var recipes = Recipes().ToArray();
            var candidates = recipes.SelectMany(r => r.weapons.Append(r.shield)).Where(path => path != null).Distinct()
                .ToDictionary(path => path, Load);
            var data = new List<EnemyWeaponLibrary.Body>();
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (var recipe in recipes)
                {
                    var model = core.models.Find(m => m.key == recipe.key);
                    if (model == null || !model.prefab)
                        throw new InvalidOperationException($"Missing game enemy model {recipe.key}. Generate the core models before baking weapons.");
                    if (recipe.weapons.Length == 0 && recipe.shield == null) continue;
                    var body = BakeBody(recipe, model, candidates, scene);
                    if (body.weapons.Length != 0 || body.shields.Length != 0) data.Add(body);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }

            var fire = Load(Synty + "PolygonParticleFX/Prefabs/FX_Fire_Small_03.prefab");
            var bone = Load(Synty + Realms + "/Prefabs/FX/FX_FallingDust_Small_01.prefab");
            var frost = Load(Synty + Fortress + "/Prefabs/FX/FX_Fire_Blue_Small_01.prefab");
            var rain = Load(Synty + Fantasy + "/Prefabs/FX/FX_Rain_01.prefab");
            var splash = Load(Synty + "PNB_Core/Prefabs/FX_Rain_Splash_01.prefab");
            var lightning = Load(Synty + Fantasy + "/Prefabs/FX/FX_Lightning_Background_01.prefab");

            var library = AssetDatabase.LoadAssetAtPath<EnemyWeaponLibrary>(ResourcePath);
            string previous = library ? EditorJsonUtility.ToJson(library) : null;
            if (!library) library = ScriptableObject.CreateInstance<EnemyWeaponLibrary>();
            library.fire = fire;
            library.bone = bone;
            library.frost = frost;
            library.rain = rain;
            library.splash = splash;
            library.lightning = lightning;
            library.SetBodies(data.ToArray());
            if (previous == null) AssetDatabase.CreateAsset(library, ResourcePath);
            else if (previous != EditorJsonUtility.ToJson(library))
            {
                EditorUtility.SetDirty(library);
                AssetDatabase.SaveAssetIfDirty(library);
            }
            Debug.Log($"[March weapons] Baked {data.Sum(r => r.weapons.Length)} weapon seats and {data.Sum(r => r.shields.Length)} shield seats across {data.Count} bodies.");
            return library;
        }

        static EnemyWeaponLibrary.Body BakeBody(Recipe recipe, Library.Model model, Dictionary<string, GameObject> sources, Scene scene)
        {
            var body = (GameObject)PrefabUtility.InstantiatePrefab(model.prefab, scene);
            try
            {
                var animator = body.GetComponentInChildren<Animator>(true);
                if (!animator || !animator.isHuman) throw new InvalidOperationException($"{recipe.key} has no humanoid animator.");
                animator.Rebind();
                var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                var mount = EnemyWeapons.FindWeapon(body);
                var original = EnemyWeapons.RigidRenderer(mount);
                if (!hand || (mount && !original)) throw new InvalidOperationException($"{recipe.key} has no usable rigid weapon seat.");
                var weaponParent = original ? original.transform.parent : hand;
                var idleKey = EnemyWeapons.AnimationFor(recipe.kind, recipe.key).idle ?? "e_idle";
                var idle = Library.AnimClip(idleKey);
                if (!idle) throw new InvalidOperationException($"{recipe.key} is missing the weapon grip reference pose {idleKey}.");
                EnemyWeaponCapture.Pose(animator, idle, idle.length * .3f);

                // The fallback projects the blade off the forearm, so measure it in the combat pose.
                // When a body has an authored weapon, use its handle and direction as the reference.
                GMCoreBuild.EnemyGrip(animator, out var palm, out var gripRotation);
                var reference = OriginalGrip(model, mount, hand, palm, gripRotation);
                var weapons = new List<EnemyWeaponLibrary.Seat>();
                foreach (string path in recipe.weapons)
                {
                    var source = sources[path];
                    var prop = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
                    try
                    {
                        prop.transform.SetParent(hand, false);
                        var renderer = EnemyWeapons.RigidRenderer(prop.transform);
                        if (!renderer)
                        {
                            Debug.LogWarning($"[March weapons] {recipe.key}: {path} is not one rigid mesh; skipped.");
                            continue;
                        }

                        GMCoreBuild.SeatEnemyWeapon(animator, source, prop.transform, recipe.scale);
                        var meshGrip = renderer.transform.InverseTransformPoint(hand.TransformPoint(palm));
                        var meshHead = renderer.transform.InverseTransformVector(hand.TransformVector(gripRotation * Vector3.up)).normalized;
                        var correction = reference.rotation * Quaternion.Inverse(gripRotation);
                        prop.transform.localRotation = correction * prop.transform.localRotation;
                        prop.transform.localPosition = reference.position + correction * (prop.transform.localPosition - palm);
                        var seat = ReadSeat(prop, weaponParent, path);
                        seat.grip = meshGrip;
                        seat.headDirection = meshHead;
                        weapons.Add(seat);
                    }
                    finally { Object.DestroyImmediate(prop); }
                }
                var shields = Array.Empty<EnemyWeaponLibrary.Seat>();
                var originalShield = recipe.shield != null ? EnemyWeapons.RigidRenderer(EnemyWeapons.FindShield(body)) : null;
                if (recipe.shield != null && !originalShield)
                    Debug.LogWarning($"[March weapons] {recipe.key} carries no rigid shield; keeping it shieldless.");
                if (originalShield)
                {
                    string shieldIdle = recipe.key == "V_H9" ? "r36_military" : "k_idle";
                    GMVariants.Pose(animator, shieldIdle);
                    var prop = (GameObject)PrefabUtility.InstantiatePrefab(sources[recipe.shield], scene);
                    try
                    {
                        GMVariants.SeatShield(animator, body.transform, prop, originalShield.transform.lossyScale.x);
                        shields = new[] { ReadSeat(prop, originalShield.transform.parent, recipe.shield) };
                    }
                    finally { Object.DestroyImmediate(prop); }
                }
                return new EnemyWeaponLibrary.Body { key = recipe.key, weapons = weapons.ToArray(), shields = shields };
            }
            finally { Object.DestroyImmediate(body); }
        }

        static (Vector3 position, Quaternion rotation) OriginalGrip(Library.Model model,
            Transform mount, Transform hand, Vector3 palm, Quaternion rotation)
        {
            if (!mount || !model.hasGripSeat || !mount.IsChildOf(hand))
                return (palm, rotation);

            var span = model.gripEnd - model.gripStart;
            if (span.sqrMagnitude < 1e-8f) return (palm, rotation);
            var position = hand.InverseTransformPoint(mount.TransformPoint(model.weaponGripLocal));
            // Some older metadata used the sword axis even on X/Z props. The visible palm is the fallback
            // when that measured grip is outside the hand.
            if (hand.TransformVector(position - palm).magnitude > .09f) return (palm, rotation);
            var toHead = hand.InverseTransformDirection(mount.TransformDirection(span)).normalized;
            var edge = hand.InverseTransformDirection(mount.forward);
            if (Mathf.Abs(Vector3.Dot(edge, toHead)) > .95f) edge = hand.InverseTransformDirection(mount.right);
            return (position, Quaternion.LookRotation(Vector3.ProjectOnPlane(edge, toHead), toHead));
        }

        static EnemyWeaponLibrary.Seat ReadSeat(GameObject prop, Transform parent, string path)
        {
            var renderer = EnemyWeapons.RigidRenderer(prop.transform);
            if (!renderer) throw new InvalidOperationException($"Expected one rigid mesh at {path}.");
            var local = parent.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
            return new EnemyWeaponLibrary.Seat
            {
                name = path, mesh = renderer.GetComponent<MeshFilter>().sharedMesh, materials = renderer.sharedMaterials,
                position = local.GetColumn(3), rotation = local.rotation, scale = local.lossyScale
            };
        }

        static GameObject Load(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) throw new InvalidOperationException($"Missing owned prefab {path}.");
            return prefab;
        }
    }
}
