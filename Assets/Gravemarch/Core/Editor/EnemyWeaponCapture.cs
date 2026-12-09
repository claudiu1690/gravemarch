using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using Gravemarch.FX;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    public static class EnemyWeaponCapture
    {
        [MenuItem("Gravemarch/March/Capture enemy weapon grips")]
        public static void Run()
        {
            var data = Resources.Load<EnemyWeaponLibrary>(EnemyWeaponLibrary.ResourceName);
            if (!data) throw new InvalidOperationException("Bake the enemy weapon library before capturing grips.");
            if (data.bodies.SelectMany(b => b.weapons).Any(seat => seat.headDirection == Vector3.zero))
                throw new InvalidOperationException("Re-bake the enemy weapon library to populate the measured grips.");
            string requested = R36AnimSet.Argument("-marchweaponproof");
            string output = Path.GetFullPath(requested ?? Path.Combine(@"D:\Codex\outputs",
                DateTime.Today.ToString("yyyy-MM-dd"), "Gravemarch", "march-lane-4", "enemy-weapons"));
            Directory.CreateDirectory(output);
            var rows = new List<string> { "body\tarm\tasset\tpose\tclip\tseconds\tfull_body\thand\tpalm_mm\tseat_drift_mm" };
            var preview = new PreviewRenderUtility();
            bool async = ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                Configure(preview);
                foreach (var recipe in EnemyWeaponBake.Recipes())
                    CaptureBody(preview, data, recipe, output, rows);
                File.WriteAllLines(Path.Combine(output, "grips.tsv"), rows);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                preview.Cleanup();
            }
            Debug.Log($"[March weapons] Captured {rows.Count - 1} posed pairs in {output}.");
        }

        static void Configure(PreviewRenderUtility preview)
        {
            preview.cameraFieldOfView = 30f;
            preview.camera.nearClipPlane = .015f;
            preview.camera.farClipPlane = 40f;
            preview.camera.clearFlags = CameraClearFlags.SolidColor;
            preview.camera.backgroundColor = new Color(.035f, .046f, .075f);
            preview.ambientColor = new Color(.33f, .38f, .49f);
            preview.lights[0].color = new Color(1f, .88f, .71f);
            preview.lights[0].intensity = 2f;
            preview.lights[0].transform.rotation = Quaternion.Euler(28f, 142f, 0f);
            preview.lights[1].color = new Color(.68f, .81f, 1f);
            preview.lights[1].intensity = 1.1f;
            preview.lights[1].transform.rotation = Quaternion.Euler(32f, -72f, 0f);
        }

        static void CaptureBody(PreviewRenderUtility preview, EnemyWeaponLibrary data, EnemyWeaponBake.Recipe recipe,
            string output, List<string> rows)
        {
            var model = Library.GetModel(recipe.key);
            if (model == null || !model.prefab) throw new InvalidOperationException($"Missing proof body {recipe.key}.");
            var body = Object.Instantiate(model.prefab);
            preview.AddSingleGO(body);
            var snapshots = new List<(SkinnedMeshRenderer skin, Mesh mesh)>();
            try
            {
                body.transform.localScale *= recipe.kind.scale * VariantRoster.BodyScale(recipe.key, 1);
                var animator = body.GetComponentInChildren<Animator>(true);
                animator.runtimeAnimatorController = null;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!skin.enabled || !skin.sharedMesh || skin.forceRenderingOff) continue;
                    var mesh = new Mesh { name = skin.name + " pose" };
                    snapshots.Add((skin, mesh));
                    var snapshot = new GameObject(mesh.name) { layer = skin.gameObject.layer };
                    snapshot.transform.SetParent(skin.transform, false);
                    snapshot.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var draw = snapshot.AddComponent<MeshRenderer>();
                    draw.sharedMaterials = skin.sharedMaterials;
                    draw.shadowCastingMode = skin.shadowCastingMode;
                    draw.receiveShadows = skin.receiveShadows;
                    draw.renderingLayerMask = skin.renderingLayerMask;
                    skin.forceRenderingOff = true;
                }
                if (recipe.key == "V_P7")
                {
                    var skin = body.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(r => r.sharedMaterials).Distinct();
                    foreach (var material in skin.Where(m => m))
                    {
                        var atlas = material.HasProperty("_Albedo_Map") ? material.GetTexture("_Albedo_Map") : material.mainTexture;
                        Debug.Log($"[March weapons] V_P7 body material: {AssetDatabase.GetAssetPath(material)}, atlas: {AssetDatabase.GetAssetPath(atlas)}.");
                    }
                }
                var entry = data.Find(recipe.key);
                var arms = EnemyWeapons.Install(body, animator, entry);
                var weapon = EnemyWeapons.FindWeapon(body);
                if (!arms || !weapon) throw new InvalidOperationException($"{recipe.key} has no proof weapon mount.");
                var right = animator.GetBoneTransform(HumanBodyBones.RightHand);
                var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                var torso = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.Spine);
                var sourceSocket = body.GetComponentsInChildren<ParentConstraint>().FirstOrDefault(c =>
                    c.name == "R35_HandheldSocket" && c.constraintActive && c.sourceCount == 1
                    && c.GetSource(0).sourceTransform == right);
                var grip = EnemyWeapons.TwoHanded(recipe.key) ? animator.gameObject.AddComponent<TwoHandGrip>() : null;
                var weaponRenderers = weapon.GetComponentsInChildren<MeshRenderer>();
                var set = EnemyWeapons.AnimationFor(recipe.kind, recipe.key);
                var idle = Library.Clip(set.idle ?? "e_idle");
                var attacks = set.attacks.Append(set.heavy).Where(key => key != null).Distinct().Select(Library.Clip)
                    .Where(clip => clip?.clip).ToArray();
                if (idle?.clip == null || attacks.Length == 0)
                    throw new InvalidOperationException($"Missing idle or attack clip for {recipe.key}.");

                bool named = recipe.key is "PaleChampion" or "V_P16" or "CinderTyrant" or "V_H20";
                bool special = named || recipe.kind.captain || recipe.kind.elite;
                bool demon = recipe.key.StartsWith("V_H", StringComparison.Ordinal) || recipe.key.StartsWith("CH_", StringComparison.Ordinal)
                    || recipe.key is "AshWitch" or "CinderLegionary" or "EmberCaptain" or "CinderTyrant";
                var effect = special ? data.fire : !demon && recipe.kind.id == "armoured" ?
                    (recipe.key.StartsWith("V_P1", StringComparison.Ordinal) ? data.frost : data.bone) : null;
                string rank = named ? "champion" : "captain";
                var choices = new List<(int weapon, int shield, string label, string asset)>();
                if (named || entry == null) choices.Add((-1, -1, "original", "game prefab"));
                for (int i = 0; i < (entry?.weapons.Length ?? 0); i++)
                {
                    string asset = entry.weapons[i].name;
                    choices.Add((i, -1, Path.GetFileNameWithoutExtension(asset), asset));
                }
                for (int i = 0; i < (entry?.shields.Length ?? 0); i++)
                {
                    string asset = entry.shields[i].name;
                    choices.Add((-1, i, Path.GetFileNameWithoutExtension(asset), asset));
                }
                foreach (var choice in choices)
                {
                    GMFxDrive.RemoveWeaponTrim(weaponRenderers);
                    arms.Equip(choice.weapon, choice.shield);
                    if (special) GMFxDrive.AddWeaponTrim(weaponRenderers, rank);
                    Vector3 gripInHand = Vector3.zero;
                    if (choice.weapon >= 0)
                    {
                        var draw = EnemyWeapons.RigidRenderer(weapon);
                        var seat = entry.weapons[choice.weapon];
                        if (!draw || draw.GetComponent<MeshFilter>().sharedMesh != seat.mesh || seat.headDirection == Vector3.zero)
                            throw new InvalidOperationException($"{recipe.key}/{choice.label} is missing the baked grip.");
                        gripInHand = right.InverseTransformPoint(draw.transform.TransformPoint(seat.grip));
                    }
                    CapturePose(idle, idle.clip.length * .3f, "rest", choice, gripInHand);
                    foreach (var attack in attacks)
                        CapturePose(attack, R36AnimSet.Contact(attack), "contact", choice, gripInHand);
                }

                void CapturePose(Library.ClipEntry clip, float seconds, string pose,
                    (int weapon, int shield, string label, string asset) choice, Vector3 gripInHand) =>
                    Pose(animator, clip.clip, seconds, () => RenderPose(clip, seconds, pose, choice, gripInHand));

                void RenderPose(Library.ClipEntry clip, float seconds, string pose,
                    (int weapon, int shield, string label, string asset) choice, Vector3 gripInHand)
                {
                    if (sourceSocket)
                        sourceSocket.transform.SetPositionAndRotation(right.TransformPoint(sourceSocket.GetTranslationOffset(0)),
                            right.rotation * Quaternion.Euler(sourceSocket.GetRotationOffset(0)));
                    arms.RefreshGrip(grip, animator, recipe.key);
                    if (grip)
                    {
                        grip.weight = 1f;
                        grip.SendMessage("LateUpdate"); // Sample the same left-arm solve used in the player.
                    }
                    // Batch previews may still display the previous GPU skinning pose. Draw the
                    // skin from the same evaluated bones as the rigid weapon and the grip solver.
                    foreach (var (skin, mesh) in snapshots) skin.BakeMesh(mesh, false);
                    arms.AttachEffect(effect, special ? .85f : .38f, effect == data.frost, effect == data.bone);
                    arms.ShowEffect(true);
                    foreach (var system in weapon.GetComponentsInChildren<ParticleSystem>()) system.Simulate(.8f, false, true);

                    bool shield = choice.shield >= 0;
                    Vector3 side = shield ? new Vector3(-.78f, .35f, .75f) : new Vector3(.82f, .28f, .66f);
                    var target = shield ? EnemyWeapons.FindShield(body) : weapon;
                    var view = FitBody(body);
                    var hand = shield ? left : right;
                    string palmDistance = "", seatDrift = "";
                    var palmPosition = hand.position;
                    if (!shield)
                    {
                        GMCoreBuild.EnemyGrip(animator, out var palm, out _);
                        palmPosition = right.TransformPoint(palm);
                    }
                    var detail = new Bounds(palmPosition, Vector3.one * .32f);
                    if (choice.weapon >= 0)
                    {
                        var draw = EnemyWeapons.RigidRenderer(weapon);
                        var seat = entry.weapons[choice.weapon];
                        var point = draw.transform.TransformPoint(seat.grip);
                        detail.Encapsulate(point);
                        palmDistance = (Vector3.Distance(point, palmPosition) * 1000f).ToString("F1", CultureInfo.InvariantCulture);
                        var drift = Vector3.Distance(point, right.TransformPoint(gripInHand)) * 1000f;
                        if (drift > 1f)
                            throw new InvalidOperationException($"{recipe.key}/{choice.label} moved {drift:F1} mm out of its seat on {clip.key}.");
                        seatDrift = drift.ToString("F2", CultureInfo.InvariantCulture);
                    }
                    if (grip) detail.Encapsulate(left.position);
                    foreach (var renderer in target.GetComponentsInChildren<MeshRenderer>())
                        if (renderer.enabled) detail.Encapsulate(renderer.bounds);
                    // Keep the palm large enough to see the grip even when the shaft spans the full body.
                    detail.size = Vector3.Min(detail.size, Vector3.one * (grip ? 1f : .75f));
                    detail.center = Vector3.Lerp(palmPosition, detail.center, shield ? .65f : .32f);
                    string stem = $"{recipe.key}_{choice.label}_{pose}_{clip.key}";
                    string full = stem + "_full.png", close = stem + "_hand.png";
                    Shot(preview, view, side + Vector3.up * .32f, Path.Combine(output, full));
                    arms.ShowEffect(false);
                    var handView = torso ? side + .65f * (palmPosition - torso.position).normalized : side;
                    Shot(preview, detail, handView, Path.Combine(output, close));
                    rows.Add($"{recipe.key}\t{choice.label}\t{choice.asset}\t{pose}\t{clip.key}\t{seconds:F3}\t{full}\t{close}\t{palmDistance}\t{seatDrift}");
                }
            }
            finally
            {
                Object.DestroyImmediate(body);
                foreach (var (_, mesh) in snapshots) Object.DestroyImmediate(mesh);
            }
        }

        internal static void Pose(Animator animator, AnimationClip clip, float seconds, Action onPose = null)
        {
            var graph = PlayableGraph.Create("March weapon grip pose");
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var output = AnimationPlayableOutput.Create(graph, "Enemy", animator);
                var playable = AnimationClipPlayable.Create(graph, clip);
                output.SetSourcePlayable(playable);
                playable.SetTime(seconds);
                graph.Evaluate(0f);
                onPose?.Invoke();
            }
            finally { graph.Destroy(); }
        }

        static Bounds FitBody(GameObject body)
        {
            var bounds = new Bounds(body.transform.position, Vector3.one * .1f);
            foreach (var renderer in body.GetComponentsInChildren<MeshRenderer>())
                if (renderer.enabled && !renderer.forceRenderingOff) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        static void Shot(PreviewRenderUtility preview, Bounds bounds, Vector3 direction, string path)
        {
            var camera = preview.camera;
            float radius = Mathf.Max(.12f, bounds.extents.magnitude);
            var from = bounds.center + direction.normalized * (radius / Mathf.Sin(preview.cameraFieldOfView * Mathf.Deg2Rad * .5f));
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(bounds.center - from));
            preview.BeginStaticPreview(new Rect(0f, 0f, 1280f, 1280f));
            preview.Render(true);
            var image = preview.EndStaticPreview();
            try { File.WriteAllBytes(path, image.EncodeToPNG()); }
            finally { Object.DestroyImmediate(image); }
        }
    }
}
