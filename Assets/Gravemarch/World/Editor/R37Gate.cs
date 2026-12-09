using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using Gravemarch.CoreEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static R35FieldKit;
using static WorldKit;

namespace Gravemarch.WorldEditor
{
    public static partial class R37Gate
    {
        const string SceneName = "Battle_RedwaterGate";
        const string ScenePath = SceneDir + SceneName + ".unity";
        const string ReportDir = "docs/shots/round37/quick/gate";
        const float RoadEnd = 230, GateZ = 151, DitchZ = 141, Gap = 24;
        const float EngineYard = 94, GateCourt = 164;
        static readonly int[] Sides = { -1, 1 };

        [MenuItem("Gravemarch/Round 37/Gate/Build")]
        public static void Build() => BuildForReport(ReportDir);

        internal static void BuildForReport(string reportDir)
        {
            throw new InvalidOperationException("Battle_RedwaterGate is an arena since 2026-12-05; rebuild it with ArenaGate.Build, not the round-37 siege field.");
#pragma warning disable CS0162
            CheckEditor();
            Directory.CreateDirectory(reportDir);
            string report = Path.Combine(reportDir, "gate_report.txt");
            File.WriteAllText(report, "Building Redwater Gate\n");
            try
            {
                var f = new R35FieldKit("RedwaterGate", "redwater", "Redwater Gate", "Arena", 3703, "R37");
                March(f);
                var dressing = new Dressing(f);
                dressing.Lines();
                dressing.Camp();
                dressing.Breach();
                dressing.Yard();
                dressing.Verge();
                var ground=Ground(f,dressing.ScorchSites());
                dressing.Approach(ground);
                dressing.NightWatch();
                var errors = Validate(f, dressing);
                f.Finish("gate", errors, reportDir);
                var scenes = EditorBuildSettings.scenes.ToList();
                if (scenes.Any(s => Path.GetFileName(s.path).StartsWith("Battle_", StringComparison.Ordinal)))
                {
                    var entry = scenes.Find(s => s.path == ScenePath);
                    if (entry == null) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                    else entry.enabled = true;
                    EditorBuildSettings.scenes = scenes.ToArray();
                }
                File.AppendAllText(report, "Build settings entry enabled: " +
                    EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath) + "\n");
                var library = AssetDatabase.LoadAssetAtPath<Library>(GMCoreBuild.Root + "Resources/GMCoreLibrary.asset");
                if (library && library.sceneNames != null && !library.sceneNames.Contains(SceneName))
                {
                    library.sceneNames.Add(SceneName);
                    EditorUtility.SetDirty(library);
                    AssetDatabase.SaveAssetIfDirty(library);
                }
            }
            catch (Exception ex)
            {
                File.AppendAllText(report, "FAILED\n" + ex + "\n");
                // The caller's scene was clean on entry. Discard this generated scene
                // on failure so the next build can start fresh in the same editor.
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                throw;
            }
#pragma warning restore CS0162
        }

        [MenuItem("Gravemarch/Round 37/Gate/Player")]
        public static void Player()
        {
            Build();
            Gravemarch.Core.Editor.GMAudioAudit.Check();
            GMCoreBuild.BuildExe(false, "Builds/Player_r37_quick/Gravemarch.exe");
        }

        static void CheckEditor()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use edit mode.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scene edits first.");
        }

        static void March(R35FieldKit f)
        {
            var bm = f.bm;
            var end = At(0, RoadEnd);
            bm.centre = end;
            bm.radius = 16;
            bm.halfExtents = new Vector2(18, 18);
            bm.heroStart = f.Mark("HeroStart", Vector3.zero, Vector3.forward);
            bm.route = new[] { 0f, 29, 58, EngineYard, 117, 139, GateCourt, 198, RoadEnd }
                .Select((z, i) => f.Mark($"Route_{i + 1:00}", At(0, z), Vector3.forward)).ToArray();
            bm.gate = bm.site = f.Mark("Site", end + At(0, 3.5f), Vector3.back);
            bm.captainSpot = f.Mark("CaptainSpot", end + Vector3.back, Vector3.back);
            bm.roadEndStart = f.Mark("RoadEnd_Start", end, Vector3.back);
            bm.roadEndSite = f.Mark("RoadEnd_Site", Vector3.zero, Vector3.forward);
            // The two displaced pickets emerge from the lip and inner rubble apron.
            bm.ambushSpawns = Enumerable.Range(0, 17).Select(i =>
            {
                int side = Sides[i % 2], z = 20 + 11 * i;
                if (z == 141) z = 133;
                if (z == 152) z = 156;
                return f.Mark($"Spawn_Ambush_{i + 1:00}", At(side * 12.5f, z), Vector3.left * side);
            }).ToArray();
            bm.edgeSpawns = new[] { At(-14, -7), At(14, -7), At(-15, 2), At(15, 2) }
                .Select((p, i) => f.Mark($"Spawn_Edge_{i + 1:00}", end + p, -p)).ToArray();
            bm.graveSpawns = new[] { At(-7.5f, -3), At(7.5f, -3), At(0, -10) }
                .Select((p, i) => f.Mark($"Spawn_Grave_{i + 1:00}", end + p, -p)).ToArray();

            f.GroundBox(At(0, 114), new Vector3(208, 2, 304));
            foreach (int side in Sides)
            {
                // Both pockets flare to the March corridor limit. Joined segments also
                // give the one-metre NavGrid its surveyed longitudinal bounds.
                var stations = new (float z, float width)[] { (-11.16f,18), (3,16), (73,16),
                    (84,18), (104,18), (113,16), (148,16), (158,18), (172,18),
                    (182,16), (204,16), (216,18), (248,18) };
                for (int i = 1; i < stations.Length; i++)
                    f.Wall("Rail", At(side * stations[i-1].width, stations[i-1].z),
                        At(side * stations[i].width, stations[i].z), 0.8f, 6);
                // A solid ditch wing prevents stepping off the planks onto the invisible ground box.
                f.Wall("Ditch", At(side * 11.75f, DitchZ - 3.5f), At(side * 11.75f, DitchZ + 3.5f), 12, 4);
                f.Wall("WallFoot", At(side * 12.4f, GateZ), At(side * 29, GateZ), 1.6f, 4);
            }
            f.Wall("Cap_South", At(-18,-11.16f), At(18,-11.16f), .8f, 6);
            f.Wall("Cap_North", At(-18,248), At(18,248), .8f, 6);
        }

        static List<string> Validate(R35FieldKit f, Dressing dress)
        {
            var errors = new List<string>();
            var bm = f.bm;
            var end = bm.route.Last().position;
            float length = 0;
            for (int i = 1; i < bm.route.Length; i++)
                length += Vector3.Distance(bm.route[i - 1].position, bm.route[i].position);
            if (bm.route.Length != 9 || bm.ambushSpawns.Length != 17 || bm.edgeSpawns.Length != 4 ||
                bm.graveSpawns.Length != 3 || bm.site != bm.gate || !bm.captainSpot ||
                bm.roadEndStart.position != end || bm.roadEndSite.position != bm.heroStart.position ||
                bm.route[0].position != bm.heroStart.position || Mathf.Abs(length-RoadEnd)>.01f)
                errors.Add("March markers or reverse endpoints incomplete");
            void CheckNames(Transform[] points, string prefix)
            {
                for (int i=0;i<points.Length;i++)
                    if (!points[i] || points[i].name != $"{prefix}_{i+1:00}")
                        errors.Add($"Missing or unordered {prefix} marker {i+1}");
            }
            CheckNames(bm.route, "Route");
            CheckNames(bm.ambushSpawns, "Spawn_Ambush");
            CheckNames(bm.edgeSpawns, "Spawn_Edge");
            CheckNames(bm.graveSpawns, "Spawn_Grave");
            Physics.SyncTransforms();
            var nav = NavGrid.Build(bm.heroStart.position, bm.radius);
            int ambush = 0;
            foreach (Transform t in f.markers)
            {
                bool clear = nav.IsWalk(t.position) && Physics.Raycast(t.position + Vector3.up, Vector3.down,
                    out var hit, 2, 1, QueryTriggerInteraction.Ignore) && hit.collider.name == "Ground" &&
                    !Physics.CheckCapsule(t.position + Vector3.up * .5f, t.position + Vector3.up * 1.65f,
                        .4f, 1, QueryTriggerInteraction.Ignore);
                f.notes.Add($"{t.name} walkable = {clear}");
                if (!clear) errors.Add("Unreachable or obstructed marker " + t.name);
                else if (bm.ambushSpawns.Contains(t)) ambush++;
            }
            if (nav.Sealed != 0 || !nav.Clear(bm.heroStart.position, end))
                errors.Add("Road centreline obstructed or March rail leak");
            foreach (float z in new[] { EngineYard, GateCourt })
                foreach (int side in Sides)
                    if (!nav.IsWalk(At(side * 16.5f,z))) errors.Add($"Pocket at {z} m lacks its open flank");
            f.notes.Add($"Road {length:F1} m, paved width 11 m. Pockets at {EngineYard} and {GateCourt} m. " +
                $"Walkable {nav.Walkable} m2, {nav.Sealed} seal posts, {ambush}/17 ambushes reachable, " +
                $"{f.root.GetComponentsInChildren<Collider>(true).Length} colliders.");
            dress.ReportDensity();
            dress.CheckBreach(errors);
            dress.CheckMaterials(errors);
            return errors;
        }
    }
}
