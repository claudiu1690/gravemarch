using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Gravemarch.Core;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Drawing = System.Drawing;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    public static class SorcererStaffSheet
    {
        internal const string FieldPath = "Assets/Gravemarch/World/Scenes/Battle_ColdHarrow.unity";
        const string TodayPath = "Assets/Gravemarch/Core/Generated/Prefabs/GM_NecromancerStaff.prefab";
        const string RayReleaseKey = "k_c_ray_cast";
        internal const int Width = 1024, Height = 576;
        const int LabelHeight = 32;
        const BindingFlags BodyMember = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly string[] Packs = { "PolygonDarkFantasy", "PolygonDarkFortress", "PolygonDungeonRealms" };
        static readonly string[] Views = { "battle", "close", "cast" };

        delegate void Dress(HeroBody hero, int look, DomainRune head, DomainRune shaft, GameObject staff, bool preview);
        delegate void Seat(HeroBody hero, KnightLooks.Set look);

        public static void Run()
        {
            try
            {
                int count = Render();
                Debug.Log($"[StaffSheet] done {count}");
                // Tools/RunUnity.ps1 passes -quit. Also support a batch executeMethod invocation without it.
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[StaffSheet] FAIL {exception.GetBaseException().Message}");
                Debug.LogException(exception);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }

        static int Render()
        {
            var candidates = FindStaves();
            var idle = Library.AnimClip("s_idle_cast");
            var legs = Library.AnimClip("k_idle");
            if (!idle || !legs) throw new InvalidDataException("Missing the Sorcerer or locomotion idle in GMCoreLibrary.");
            // SorcererCombat enters the polearm stance and hands off to a beam hold.
            // The release tile uses Blood Ray's authored two-hand cast and release marker.
            var release = Library.Clip(RayReleaseKey);
            var cast = release?.clip;
            float castTime = release?.hit ?? -1f;
            if (!cast || !(castTime >= 0 && castTime <= cast.length))
                throw new InvalidDataException($"Missing or invalid Blood Ray release in GMCoreLibrary ({RayReleaseKey}).");
            Debug.Log(FormattableString.Invariant($"[StaffSheet] {RayReleaseKey} {cast.name} at {castTime:F4}s"));

            var dress = (Dress)typeof(HeroBody).GetMethod("DressSorcerer", BodyMember).CreateDelegate(typeof(Dress));
            var seat = (Seat)typeof(HeroBody).GetMethod("SeatStaff", BodyMember).CreateDelegate(typeof(Seat));
            var seatField = typeof(HeroBody).GetField("staffSeat", BodyMember);
            var footField = typeof(HeroBody).GetField("staffFootLocal", BodyMember);
            string output = Path.GetFullPath("Logs/staffsheet");
            string tiles = Path.Combine(output, "tiles");
            Directory.CreateDirectory(tiles);
            var table = new StringBuilder("number\tpack\tprefab_path\tstaff_length_m\tstaff_length_over_hero_height\thead_offset_from_right_palm_hero_local_m (x,y,z)\twarning\n");
            var scene = EditorSceneManager.OpenPreviewScene(FieldPath);
            bool asyncShaders = ShaderUtil.allowAsyncCompilation;
            Mesh socketMesh = null;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                var stage = CreateStage(scene, "Staff sheet stage", out var fieldRenderers);

                var art = stage.gameObject.AddComponent<SorcererCatalogue>();
                socketMesh = SorcererSandboxBuild.PrepareStaffSheetCatalogue(art);
                var look = art.looks[0]; // Wizard Options outfit 7: long robe, beard and wide hat.
                var camera = CreateCamera(stage, scene);

                using var sheet = new Drawing.Bitmap(Width * Views.Length,
                    LabelHeight + candidates.Count * (Height + LabelHeight));
                using var drawing = Drawing.Graphics.FromImage(sheet);
                using var font = new Drawing.Font("Segoe UI", 20, Drawing.FontStyle.Regular, Drawing.GraphicsUnit.Pixel);
                drawing.Clear(Drawing.Color.FromArgb(25, 23, 32));
                string[] titles = { "Battle camera C", "Idle close-up", "Blood Ray release" };
                for (int i = 0; i < titles.Length; i++) drawing.DrawString(titles[i], font, Drawing.Brushes.WhiteSmoke, i * Width + 10, 4);

                bool warmup = true;
                for (int i = 0; i < candidates.Count; i++)
                {
                    var (pack, path, prefab) = candidates[i];
                    string name = Path.GetFileNameWithoutExtension(path);
                    int row = LabelHeight + i * (Height + LabelHeight);
                    drawing.DrawString($"{i + 1:00}  {pack}  {name}", font, Drawing.Brushes.Wheat, 10, row + 4);
                    string stem = Path.Combine(tiles, $"{i + 1:00}_{pack}_{name}");
                    var warnings = new List<string>();
                    var hero = HeroBody.Create(stage, new HeroLook { masculine01 = 1, hair = 1 }, withSword: false);
                    try
                    {
                        var grip = hero.animator.GetComponent<HandGrip>();
                        grip.Setup();
                        Pose(hero.animator, legs, idle, idle.length * .35f, casting: false);
                        grip.ApplyNow();
                        dress(hero, 0, null, null, prefab, true);
                        var staff = hero.Held.transform;
                        // Keep the shipped material visible under the flame. DressSorcerer adds
                        // separate teal gem overlays for gameplay, even for an audition staff.
                        foreach (var renderer in staff.GetComponentsInChildren<MeshRenderer>())
                            if (renderer.name == "Head gem facets") renderer.enabled = false;
                        Vector3 palm = hero.rightHand.TransformPoint(look.rightPalm);
                        var up = (Vector3.up + hero.transform.right * .20f).normalized;
                        staff.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(hero.transform.forward, up), up);
                        var shape = MeasureStaff(staff, palm.y - stage.position.y);
                        seatField.SetValue(hero, shape.grip);
                        footField.SetValue(hero, shape.foot);
                        staff.Find("Head socket").localPosition = shape.head;
                        staff.position += palm - staff.TransformPoint(shape.grip);
                        var body = MeasureBody(hero);
                        float heroHeight = body.size.y;
                        if (heroHeight < .01f) throw new InvalidDataException("The dressed Sorcerer has no visible skinned geometry.");
                        WarnPose("idle", hero, look, staff, shape, stage.position.y, Vector3.up, warnings);
                        var headOffset = hero.transform.InverseTransformDirection(staff.TransformPoint(shape.head) - palm);
                        float length = staff.TransformVector(Vector3.up * (shape.head.y - shape.foot.y)).magnitude;
                        var framing = FrameBounds(body, staff, staff.TransformPoint(shape.head));

                        BattleView(camera, stage, body.center);
                        WriteTile(0, framing);
                        CloseView(camera, hero.transform, framing);
                        WriteTile(1, framing);

                        Pose(hero.animator, legs, cast, castTime, casting: true);
                        seat(hero, look);
                        hero.SeatRay(look, art, stage.forward, .30f);
                        WarnPose("cast", hero, look, staff, shape, stage.position.y, stage.forward, warnings);
                        framing = FrameBounds(MeasureBody(hero), staff, staff.TransformPoint(shape.head));
                        CloseView(camera, hero.transform, framing);
                        WriteTile(2, framing);
                        table.AppendLine(FormattableString.Invariant(
                            $"{i + 1}\t{pack}\t{path}\t{length:F3}\t{length / heroHeight:F3}\t{headOffset.x:F3},{headOffset.y:F3},{headOffset.z:F3}\t{string.Join("; ", warnings)}"));

                        void WriteTile(int column, Bounds subject)
                        {
                            string pathToTile = $"{stem}_{Views[column]}.png";
                            CaptureClearView(camera, subject, fieldRenderers, pathToTile, ref warmup);
                            using var tile = Drawing.Image.FromFile(pathToTile);
                            drawing.DrawImageUnscaled(tile, column * Width, row + LabelHeight);
                        }
                    }
                    finally { Object.DestroyImmediate(hero.gameObject); }
                }
                sheet.Save(Path.Combine(output, "staffs_sheet.png"), Drawing.Imaging.ImageFormat.Png);
                File.WriteAllText(Path.Combine(output, "staffs.tsv"), table.ToString());
                return candidates.Count;
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncShaders;
                EditorSceneManager.ClosePreviewScene(scene);
                if (socketMesh) Object.DestroyImmediate(socketMesh);
            }
        }

        static List<(string pack, string path, GameObject prefab)> FindStaves()
        {
            var today = Load<GameObject>(TodayPath).GetComponentsInChildren<Transform>(true).Single(t => t.name == "GM_Weapon");
            var candidates = new List<(string pack, string path, GameObject prefab)> { ("today", TodayPath, today.gameObject) };
            foreach (string pack in Packs)
            {
                var paths = AssetDatabase.FindAssets("SM_Wep_Staff_ t:Prefab", new[] { $"Assets/Synty/{pack}" })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(path => path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) &&
                        Path.GetFileNameWithoutExtension(path).StartsWith("SM_Wep_Staff_", StringComparison.Ordinal))
                    .OrderBy(path => path, StringComparer.Ordinal);
                candidates.AddRange(paths.Select(path => (pack, path, Load<GameObject>(path))));
            }
            if (candidates.Count != 11) throw new InvalidDataException($"Expected 11 staff prefabs, found {candidates.Count}.");
            return candidates;
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new FileNotFoundException($"Missing {typeof(T).Name} at {path}.");
            return asset;
        }

        internal static Transform CreateStage(Scene scene, string name, out Renderer[] fieldRenderers)
        {
            var markers = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<BattleMarkers>(true)).Single();
            var start = markers.heroStart;
            fieldRenderers = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Renderer>())
                .Where(renderer => renderer.enabled && renderer.name != "GroundVisual").ToArray();
            var stage = new GameObject(name).transform;
            SceneManager.MoveGameObjectToScene(stage.gameObject, scene);
            // Use the playable field centre and keep the heading GM uses at HeroStart.
            stage.SetPositionAndRotation(markers.centre, Quaternion.Euler(0, start ? start.eulerAngles.y : 0, 0));
            Physics.SyncTransforms();
            if (scene.GetPhysicsScene().Raycast(stage.position + Vector3.up, Vector3.down, out var ground,
                2f, 1, QueryTriggerInteraction.Ignore) && ground.collider.gameObject.scene == scene)
                stage.position = ground.point;
            return stage;
        }

        internal static void Pose(Animator animator, AnimationClip legs, AnimationClip upper, float time, bool casting)
        {
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.Rebind();
            var graph = PlayableGraph.Create("Staff sheet pose");
            var mask = new AvatarMask();
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var mixer = AnimationLayerMixerPlayable.Create(graph, 2);
                var basePose = AnimationClipPlayable.Create(graph, legs);
                var upperPose = AnimationClipPlayable.Create(graph, upper);
                basePose.SetApplyFootIK(false);
                upperPose.SetApplyFootIK(false);
                basePose.SetTime(legs.length * .35f);
                upperPose.SetTime(time);
                for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                    mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
                foreach (var part in new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm,
                    AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers })
                    mask.SetHumanoidBodyPartActive(part, true);
                mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, casting);
                mixer.SetLayerMaskFromAvatarMask(1, mask);
                graph.Connect(basePose, 0, mixer, 0);
                graph.Connect(upperPose, 0, mixer, 1);
                mixer.SetInputWeight(0, 1);
                mixer.SetInputWeight(1, 1);
                AnimationPlayableOutput.Create(graph, "Sorcerer", animator).SetSourcePlayable(mixer);
                graph.Play();
                graph.Evaluate(0);
            }
            finally
            {
                graph.Destroy();
                Object.DestroyImmediate(mask);
            }
        }

        sealed class StaffShape
        {
            public Vector3 head, foot, grip;
            public Vector3[] vertices;
        }

        internal static SorcererCatalogue.StaffGrip MeasureGrip(Transform staff, float palmHeight)
        {
            var shape = MeasureStaff(staff, palmHeight);
            return new SorcererCatalogue.StaffGrip { grip = shape.grip, head = shape.head, foot = shape.foot };
        }

        static StaffShape MeasureStaff(Transform staff, float palmHeight)
        {
            // These Synty models are authored with +Y along the shaft toward the head.
            var vertices = new List<Vector3>();
            var edges = new List<(Vector3 a, Vector3 b)>();
            foreach (var filter in staff.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.sharedMesh || filter.name is "Head gem facets" or "Shaft rune stone") continue;
                using var data = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                var mesh = data[0];
                using var positions = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
                mesh.GetVertices(positions);
                var relative = staff.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var local = new Vector3[positions.Length];
                for (int i = 0; i < local.Length; i++) local[i] = relative.MultiplyPoint3x4(positions[i]);
                vertices.AddRange(local);
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    var section = mesh.GetSubMesh(sub);
                    if (section.topology != MeshTopology.Triangles) continue;
                    using var indices = new NativeArray<int>(section.indexCount, Allocator.Temp);
                    mesh.GetIndices(indices, sub, true);
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        var a = local[indices[i]];
                        var b = local[indices[i + 1]];
                        var c = local[indices[i + 2]];
                        edges.Add((a, b)); edges.Add((b, c)); edges.Add((c, a));
                    }
                }
            }
            if (vertices.Count == 0) throw new InvalidDataException($"No visible staff geometry on {staff.name}.");
            float bottom = vertices.Min(v => v.y), top = vertices.Max(v => v.y);
            if (top - bottom < .01f) throw new InvalidDataException($"Invalid staff length on {staff.name}.");
            var head = Section(.98f);
            var foot = Section(.02f);
            head.y = top;
            foot.y = bottom;
            // Use the catalogue's 40% grip unless a long shaft would reach through the floor.
            // In that case grip lower on the shaft while keeping the same upright carry.
            float rise = staff.TransformVector(Vector3.up * (top - bottom)).y;
            float gripFraction = Mathf.Clamp((palmHeight - .035f) / rise, 0, .40f);
            return new StaffShape { head = head, foot = foot, grip = Section(gripFraction), vertices = vertices.ToArray() };

            Vector3 Section(float fraction)
            {
                float y = Mathf.Lerp(bottom, top, fraction);
                var bounds = new Bounds();
                bool any = false;
                foreach (var (a, b) in edges)
                {
                    if (y < Mathf.Min(a.y, b.y) || y > Mathf.Max(a.y, b.y) || a.y == b.y) continue;
                    var point = Vector3.LerpUnclamped(a, b, (y - a.y) / (b.y - a.y));
                    if (any) bounds.Encapsulate(point);
                    else { bounds = new Bounds(point, Vector3.zero); any = true; }
                }
                if (any) return bounds.center;
                var nearest = vertices.OrderBy(v => Mathf.Abs(v.y - y)).First();
                return new Vector3(nearest.x, y, nearest.z);
            }
        }

        internal static Bounds MeasureBody(HeroBody hero)
        {
            var world = new Bounds(hero.transform.position, Vector3.zero);
            var mesh = new Mesh();
            var vertices = new List<Vector3>();
            try
            {
                foreach (var skin in hero.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!skin.enabled || !skin.sharedMesh) continue;
                    skin.BakeMesh(mesh);
                    mesh.GetVertices(vertices);
                    foreach (var v in vertices) world.Encapsulate(skin.transform.TransformPoint(v));
                }
            }
            finally { Object.DestroyImmediate(mesh); }
            return world;
        }

        static void WarnPose(string pose, HeroBody hero, KnightLooks.Set look, Transform staff, StaffShape shape,
            float floor, Vector3 expectedDirection, List<string> warnings)
        {
            var toWorld = staff.localToWorldMatrix;
            if (shape.vertices.Any(vertex => toWorld.MultiplyPoint3x4(vertex).y < floor - .015f))
                warnings.Add($"{pose}: staff below floor");
            float palmGap = Vector3.Distance(hero.rightHand.TransformPoint(look.rightPalm), staff.TransformPoint(shape.grip));
            if (staff.parent != hero.rightHand || palmGap > .02f) warnings.Add($"{pose}: staff off right palm");
            var axis = staff.TransformVector(shape.head - shape.foot);
            if (Vector3.Dot(axis, expectedDirection) <= 0) warnings.Add($"{pose}: wrong way round");
        }

        internal static Camera CreateCamera(Transform stage, Scene scene)
        {
            var view = new GameObject("Staff sheet camera");
            view.transform.SetParent(stage, false);
            var camera = view.AddComponent<Camera>();
            camera.enabled = false;
            camera.scene = scene;
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = .08f;
            camera.farClipPlane = 400f;
            camera.aspect = (float)Width / Height;
            camera.allowHDR = true;
            var data = view.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.requiresDepthTexture = true;
            return camera;
        }

        internal static void BattleView(Camera camera, Transform stage, Vector3 heroCentre)
        {
            // CameraRig C at full war-table zoom and default far setting (.5 between 14 and 18 m).
            // Centre the hero for comparison by omitting the 2.5 m gameplay look-ahead.
            var rotation = Quaternion.LookRotation(stage.forward) * Quaternion.Euler(37.5f, 0, 0);
            camera.transform.SetPositionAndRotation(heroCentre - rotation * Vector3.forward * 16f, rotation);
            camera.fieldOfView = 58f;
        }

        static Bounds FrameBounds(Bounds body, Transform staff, Vector3 staffTip)
        {
            foreach (var renderer in staff.GetComponentsInChildren<MeshRenderer>())
                if (renderer.enabled) body.Encapsulate(renderer.bounds);
            body.Encapsulate(new Bounds(staffTip + Vector3.up * .2f, new Vector3(.38f, .52f, .38f)));
            return body;
        }

        internal static void CloseView(Camera camera, Transform hero, Bounds subject)
        {
            camera.fieldOfView = 30f;
            var direction = hero.TransformDirection(new Vector3(.85f, .16f, 1f)).normalized;
            var rotation = Quaternion.LookRotation(-direction, Vector3.up);
            var right = rotation * Vector3.right;
            var up = rotation * Vector3.up;
            float slope = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f) * .90f;
            float distance = 0;
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var corner = Vector3.Scale(subject.extents, new Vector3(x, y, z));
                float height = Mathf.Max(Mathf.Abs(Vector3.Dot(corner, up)), Mathf.Abs(Vector3.Dot(corner, right)) / camera.aspect);
                distance = Mathf.Max(distance, Vector3.Dot(corner, direction) + height / slope);
            }
            camera.transform.SetPositionAndRotation(subject.center + direction * distance, rotation);
        }

        internal static void CaptureClearView(Camera camera, Bounds subject, Renderer[] fieldRenderers, string path, ref bool warmup,
            int width = Width, int height = Height, RectInt? crop = null)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);
            var forward = camera.transform.forward;
            var absForward = new Vector3(Mathf.Abs(forward.x), Mathf.Abs(forward.y), Mathf.Abs(forward.z));
            // Stop the occlusion frustum at the back of the subject so the field stays in the background.
            planes[5] = new Plane(-forward, subject.center + forward * Vector3.Dot(subject.extents, absForward));
            var hidden = new List<GameObject>();
            try
            {
                foreach (var renderer in fieldRenderers)
                {
                    if (!renderer.gameObject.activeInHierarchy || !GeometryUtility.TestPlanesAABB(planes, renderer.bounds)) continue;
                    hidden.Add(renderer.gameObject);
                    renderer.gameObject.SetActive(false);
                }
                Capture(camera, path, ref warmup, width, height, crop);
            }
            finally
            {
                foreach (var blocker in hidden) blocker.SetActive(true);
            }
        }

        static void Capture(Camera camera, string path, ref bool warmup, int width, int height, RectInt? crop)
        {
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var region = crop ?? new RectInt(0, 0, width, height);
            var pixels = new Texture2D(region.width, region.height, TextureFormat.RGB24, false);
            var rect = new Rect(region.x, region.y, region.width, region.height);
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request))
                    throw new InvalidOperationException("URP camera capture unavailable.");
                if (warmup)
                {
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    RenderTexture.active = target;
                    pixels.ReadPixels(rect, 0, 0);
                    warmup = false;
                }
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                pixels.ReadPixels(rect, 0, 0);
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels);
            }
        }
    }

    public sealed partial class SorcererSandboxBuild
    {
        internal static Mesh PrepareStaffSheetCatalogue(SorcererCatalogue catalogue)
        {
            // The player builds this catalogue into Boot during scene processing.
            // Reuse the same look and grip setup on a transient preview object.
            InstallLooks(catalogue);
            catalogue.staffGemShader = Load<Shader>("Assets/Gravemarch/Core/Scripts/Sandbox/SorcererStaff.shader");
            catalogue.PreviewSources();
            return catalogue.socketMesh = SocketMesh();
        }
    }
}
