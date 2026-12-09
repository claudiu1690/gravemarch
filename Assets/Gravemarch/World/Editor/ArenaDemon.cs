using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static R35FieldKit;
using static WorldKit;
using Object = UnityEngine.Object;

/// Demon fields 2026-12-05 (docs/briefs/demon_fields_and_roster.md A.0-A.4): the kit the three new demon arenas share,
/// copied from ArenaGate's recipe (radius 29 m, a bank round the floor, four mouths N/E/S/W 8 m wide with 10 m lanes, the
/// Cinder Seat's camera rule, the contract markers, the 960-ray containment check). The fields themselves:
/// ArenaIronmaw (Blood), ArenaThornwald (Hex), ArenaRing (Hex). One Unity session for all three: ArenaDemon.BuildAll.
public static class ArenaDemon
{
    internal const string WorkDir = "Logs/demon_fields/work";
    internal const float Rad = 29f, Lane = 10f;
    internal static readonly float Mouth = Rad * Mathf.Sin(8f * Mathf.Deg2Rad);
    internal static readonly Vector3[] Out = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
    internal static readonly string[] Compass = { "N", "E", "S", "W" };
    internal const string Props = DFA + "Props/", Env = DFA + "Environment/", Fx = DFA + "FX/";
    internal const string FBld = DFO + "Buildings/", FProps = DFO + "Props/", FEnv = DFO + "Environment/", FFx = DFO + "FX/";
    internal const string DRE = DR + "Environments/", DRP = DR + "Props/", DRF = DR + "FX/", DRR = DR + "Runes/", DRB = DR + "Buildings/";
    internal const string PFX = "Assets/Synty/PolygonParticleFX/Prefabs/";
    internal const string DD = "Assets/Synty/PolygonMapsDwarfDungeon/Prefabs/";
    internal const string SWM = "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Prefabs/";
    internal const string GENV = "Assets/Synty/PolygonGeneric/Prefabs/Environment/";

    // ------------------------------------------------------------------ one session

    /// All three fields in build order, their camera C pass, the editor renders and the 300-seed deal check.
    public static void BuildAll()
    {
        ArenaIronmaw.Build();
        ArenaThornwald.Build();
        ArenaRing.Build();
        CamCHorizon.ApplyOnly("Ironmaw,Thornwald,ChainedRing");
        Shots();
        DealCheck();
    }

    /// BuildAll, then the proof player (Builds/Player_demon_fields; never Build/ or Build_previous/).
    public static void BuildAllAndPlayer() { BuildAll(); Player(); }

    /// Final: rebuild the Ring look, its camera C pass, then the owner build (PlayerFinal mirrors Build/ to Build_previous/).
    public static void RingAndFinal() { ArenaRing.Build(); CamCHorizon.ApplyOnly("ChainedRing"); Gravemarch.CoreEditor.GMCoreBuildStep8A.PlayerFinal(); }

    public static void Player() => Gravemarch.CoreEditor.GMCoreBuild.BuildExe(false, "Builds/Player_demon_fields/Gravemarch.exe", true, false);

    /// The new fields each fight on their own arena; every other checked field still does; nothing dealt is a road.
    public static void DealCheck()
    {
        ArenaFord.Deal("DemonFields", MarchLand.Field.Ironmaw);
        ArenaFord.Deal("DemonFields", MarchLand.Field.Thornwald);
        ArenaFord.Deal("DemonFields", MarchLand.Field.Ring);
    }

    // ------------------------------------------------------------------ geometry

    internal static float Edge(float x, float z) => Mathf.Sqrt(x * x + z * z) - Rad;
    internal static float N(float x, float z, float f, float ox, float oz) => Mathf.PerlinNoise(x * f + ox, z * f + oz);
    internal static Vector3 Polar(float deg, float r, float y = 0) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, Mathf.Cos(deg * Mathf.Deg2Rad) * r);
    internal static float Bearing(float x, float z) => Mathf.Repeat(Mathf.Atan2(x, z) * Mathf.Rad2Deg, 360f);
    internal static float ToMouth(float deg) { float m = Mathf.Repeat(deg + 45f, 90f) - 45f; return Mathf.Abs(m); }
    internal static float ToCorner(float deg) { float m = Mathf.Repeat(deg, 90f) - 45f; return Mathf.Abs(m); }
    internal static float Hash01(int a, int b, int s) { float v = Mathf.Sin(a * 127.1f + b * 311.7f + s * 74.7f) * 43758.5453f; return v - Mathf.Floor(v); }
    internal static float CellEdge(float x, float z, float cell, int seed, out float tone)
    {
        float gx = x / cell, gz = z / cell; int ix = Mathf.FloorToInt(gx), iz = Mathf.FloorToInt(gz);
        float f1 = 9, f2 = 9; tone = 0;
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
            {
                int cx = ix + dx, cz = iz + dz;
                float px = cx + 0.1f + 0.8f * Hash01(cx, cz, seed), pz = cz + 0.1f + 0.8f * Hash01(cz, cx, seed + 7);
                float d = (px - gx) * (px - gx) + (pz - gz) * (pz - gz);
                if (d < f1) { f2 = f1; f1 = d; tone = Hash01(cx * 3 + 1, cz * 5 + 2, seed + 13); } else if (d < f2) f2 = d;
            }
        return (Mathf.Sqrt(f2) - Mathf.Sqrt(f1)) * cell * 0.5f;
    }
    internal static float Tile(float x, float z, float fr, float o)
    {
        const float S = 512;
        float a = Mathf.PerlinNoise(x * fr + o, z * fr + o), b = Mathf.PerlinNoise((x - S) * fr + o, z * fr + o);
        float c = Mathf.PerlinNoise(x * fr + o, (z - S) * fr + o), d = Mathf.PerlinNoise((x - S) * fr + o, (z - S) * fr + o);
        float tx = x / S, tz = z / S;
        return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
    }
    internal static void Matte(Material m)
    {
        m.SetFloat("_EnvironmentReflections", 0); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        m.SetFloat("_SpecularHighlights", 0); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(m);
    }

    /// How far into a lane mouth (0 outside, 1 on the lane floor).
    internal static float LaneF(float x, float z)
    {
        float lane = 0;
        foreach (var o in Out)
        {
            float along = x * o.x + z * o.z, across = Mathf.Abs(x * o.z - z * o.x);
            if (along < Rad - 4) continue;
            lane = Mathf.Max(lane, SS(Mouth + 2.6f, Mouth + 1.0f, across) * SS(Rad + Lane + 9, Rad + Lane + 5, along));
        }
        return lane;
    }

    // The bank round the floor, crest 0.8 to 1.5 m, gone at the mouths (ArenaGate's).
    internal static float BankTop(float deg) => 0.85f + 0.45f * Mathf.PerlinNoise(deg / 15f, 3.7f) + 0.25f * Mathf.PerlinNoise(deg / 5f, 9.1f);
    internal static float BankLip(float deg) => 0.2f + 1.1f * SS(0.3f, 0.8f, Mathf.PerlinNoise(deg / 12f, 5.5f));
    internal static float BankY(float x, float z)
    {
        float d = Edge(x, z), deg = Bearing(x, z);
        float dd = d - BankLip(deg), top = BankTop(deg);
        float prof = dd <= 0 ? 0 : top * SS(0, 2.8f, dd) - (top - 0.15f) * SS(4f, 9f, dd);
        prof = Mathf.Min(prof, d * 0.85f + 0.2f);
        float m = SS(9.5f, 15f, ToMouth(deg));
        return Mathf.Lerp(-0.06f, prof - 0.04f, m);
    }
    internal static float BankAt(Vector3 p) { float d = Edge(p.x, p.z); return d <= 0 || d > 12 ? 0 : Mathf.Max(0, BankY(p.x, p.z)); }

    // ------------------------------------------------------------------ the floor

    /// The 80 m floor (4096 px, bounce map) and the 300 m approach (2048 px), both painted; the ground box.
    internal static Material Ground(R35FieldKit f, string name, Func<float, float, (Color albedo, Color glow)> surface, Func<float, float, Color> grounds, float smooth = 0.18f)
    {
        const float S = 80f;
        var court = f.Grid("Floor", 80, 80, (u, v) => At((u - 0.5f) * S, (v - 0.5f) * S));
        var floor = f.PaintFloor(court, new Vector2(S, S), name, name + "Light", 4096, 4096, (u, v) => surface((u - 0.5f) * S, (v - 0.5f) * S), "Floor");
        const float A = 300f;
        var apron = f.Grid("Approach", 120, 120, (u, v) => At((u - 0.5f) * A, (v - 0.5f) * A, -0.03f));
        var land = f.PaintFloor(apron, new Vector2(A, A), "ApproachAlbedo", null, 2048, 2048, (u, v) => (grounds((u - 0.5f) * A, (v - 0.5f) * A), Color.black), "Approach");
        floor.SetFloat("_Smoothness", smooth);
        foreach (var m in new[] { floor, land })
        {
            m.SetFloat("_DetailAlbedoMapScale", 0.5f);
            m.SetFloat("_DetailNormalMapScale", 0.45f);
            EditorUtility.SetDirty(m);
        }
        var visuals = f.ground.Cast<Transform>().Where(t => t.name == "GroundVisual").ToArray();
        visuals[1].name = "Approach ground";
        f.GroundBox(Vector3.zero, At(100, 100, 2));
        f.notes.Add("Ground: 80 m floor at 4096 px, 300 m approach at 2048 px, ground box 100 m.");
        return floor;
    }

    // ------------------------------------------------------------------ the rim: blockers, the player's ward at the mouths, the bank

    internal static void RimWalls(R35FieldKit f)
    {
        for (int q = 0; q < 4; q++)
        {
            float from = q * 90 + 8, to = q * 90 + 82;
            for (int k = 0; k < 6; k++)
            {
                float a0 = Mathf.Lerp(from, to, k / 6f), a1 = Mathf.Lerp(from, to, (k + 1) / 6f);
                f.Wall($"Rim_{q}_{k}", Polar(a0, Rad + 0.35f), Polar(a1, Rad + 0.35f), 0.7f, 2.2f);
            }
            for (int k = 0; k <= 6; k++)
            {
                var post = Group(f.blockers, $"B_Post_{q}_{k}");
                post.position = Polar(Mathf.Lerp(from, to, k / 6f), Rad + 0.35f, 1.1f);
                post.gameObject.isStatic = true;
                post.gameObject.AddComponent<BoxCollider>().size = new Vector3(1.0f, 2.2f, 1.0f);
            }
            f.Wall("Ward_" + Compass[q], Polar(q * 90 - 8, Rad + 0.35f), Polar(q * 90 + 8, Rad + 0.35f), 0.7f, 2.2f, 2);
        }
    }

    internal static Material Bank(R35FieldKit f, Func<float, float, float, float, Color> paint)
    {
        var tex = f.Paint("BankRing", 2048, 256, (u, v) =>
        {
            float deg = u * 360f, dd = 0.2f + v * 11.8f;
            var p = Polar(deg, Rad + dd);
            return paint(p.x, p.z, deg, dd);
        });
        var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
        ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; ti.SaveAndReimport();
        var bankMat = Lit(f.key + "_Bank", Color.white, 0.2f, tex: tex);
        Matte(bankMat);
        var mesh = f.Grid("BankMesh", 360, 18, (u, v) =>
        {
            float deg = u * 360f, d = 0.2f + v * 11.8f;
            float r = Rad + d + (Mathf.PerlinNoise(u * 40f, 1.3f) - 0.5f) * 0.4f * SS(0.5f, 2f, d);
            var p = Polar(deg, r);
            p.y = BankY(p.x, p.z);
            return p;
        });
        var go = f.MeshObject("Rim bank", f.props, mesh, bankMat);
        go.isStatic = true;
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
        return bankMat;
    }

    /// Four contained lanes with scenery continuing up to collapsed stone approaches.
    internal static void Lanes(R35FieldKit f, Action<Transform, Vector3, float, float> dress, float stairHeight)
    {
        for (int i = 0; i < 4; i++)
        {
            var dir = Out[i];
            var side = Vector3.Cross(Vector3.up, dir);
            var t = Group(f.architecture, "Lane " + Compass[i]);
            float start = Rad * Mathf.Cos(8f * Mathf.Deg2Rad);
            foreach (int hand in new[] { -1, 1 })
                f.Wall($"Lane_{Compass[i]}_{(hand < 0 ? "L" : "R")}", dir * start + side * (hand * (Mouth + 0.4f)), dir * (Rad + Lane) + side * (hand * (Mouth + 0.4f)), 0.8f, 2.2f);
            f.Wall($"Lane_{Compass[i]}_End", dir * (Rad + Lane) - side * (Mouth + 0.8f), dir * (Rad + Lane) + side * (Mouth + 0.8f), 0.8f, 2.2f);
            float laneYaw = Quaternion.LookRotation(dir).eulerAngles.y;
            foreach (int hand in new[] { -1, 1 })
                for (float s = 1.2f; s < Lane + 3; s += R(1.8f, 2.8f))
                    dress(t, dir * (Rad + s) + side * (hand * (Mouth + R(1.2f, 2.0f))), s, laneYaw);
            float stairStart = Rad + Lane - 1f;
            const float stairDepth = 5.2f, landingDepth = 3.2f, baseY = -0.08f;
            float landingStart = stairStart + stairDepth;
            f.Fit(DRE + "SM_Env_Rock_Stairs_01", t, dir * (stairStart + stairDepth * 0.5f) + Vector3.up * baseY,
                new Vector3(2 * Mouth, stairHeight, stairDepth), laneYaw + 180);
            f.Fit(DRE + "SM_Env_Dwarf_Floor_02", t, dir * (landingStart + landingDepth * 0.5f) + Vector3.up * baseY,
                new Vector3(2 * Mouth + 0.4f, stairHeight, landingDepth + 0.15f), laneYaw);
            // The rockfall overlaps the raised landing and sinks into the apron.
            var fall = Group(t, "Collapsed approach");
            f.Fit(DRE + "SM_Env_Rock_Flat_01", fall, dir * (landingStart + landingDepth) - Vector3.up * 0.18f,
                new Vector3(2 * Mouth + 1.5f, stairHeight + 1.5f, 4.8f), laneYaw);
            foreach (int hand in new[] { -1, 1 })
                f.Prop(DRE + "SM_Env_Rock_Medium_01", fall,
                    dir * (landingStart + 2.4f) + side * (hand * (Mouth + 0.2f)) - Vector3.up * 0.14f,
                    laneYaw + hand * 29f, stairHeight * 0.65f);
        }
    }

    // ------------------------------------------------------------------ placement under the camera rule

    internal static GameObject P(R35FieldKit f, string path, Transform group, Vector3 at, float yaw, float height, bool shadow = true)
    {
        var go = f.Prop(path, group, at, yaw, height, shadow);
        if (!go) return null;
        Slope(go);
        return go;
    }

    internal static void Slope(GameObject go)
    {
        var bb = BoundsOf(go);
        if (!Ok(bb))
        {
            var c = bb.center;
            go.transform.RotateAround(c, Vector3.up, 90);
            var b2 = BoundsOf(go);
            if (Near(b2) < Near(bb)) go.transform.RotateAround(c, Vector3.up, -90);
        }
        float baseY = BoundsOf(go).min.y;
        var c0 = BoundsOf(go).center;
        go.transform.position += Vector3.up * (baseY + Lift(c0) - BoundsOf(go).min.y);
        Push(go);
    }

    internal static float Need(Bounds b) => Mathf.Max(0.35f, (b.max.y - 0.25f) / 1.1f);
    internal static bool Ok(Bounds b) { float n = Near(b); return b.max.y <= 0.5f || n > 0 && (n >= 15 || b.max.y <= Mathf.Max(0.6f, n * 1.1f) + 0.25f); }
    internal static float Near(Bounds b) => Edge(Mathf.Clamp(0, b.min.x, b.max.x), Mathf.Clamp(0, b.min.z, b.max.z));
    internal static float Lift(Vector3 c) { float bank = BankAt(c); return bank > 0.05f ? bank - 0.12f : 0; }

    internal static void Push(GameObject go)
    {
        for (int k = 0; k < 40; k++)
        {
            var b = BoundsOf(go);
            if (Ok(b)) return;
            float gap = Mathf.Max(0.1f, Need(b) - Near(b));
            var o = new Vector3(b.center.x, 0, b.center.z);
            var outward = o.sqrMagnitude > 0.01f ? o.normalized : Vector3.forward;
            float before = Lift(b.center);
            go.transform.position += outward * (gap + 0.1f);
            go.transform.position += Vector3.up * (Lift(BoundsOf(go).center) - before);
        }
    }

    internal static GameObject Flame(R35FieldKit f, string path, Vector3 p, float scale, Color tint, float alpha = 1f)
    {
        var go = f.Fx(path, p, scale, tint, alpha);
        if (go)
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
        return go;
    }

    /// A lamp on the bank or a lane side: the prop, a small flame, a point light leaning toward the floor.
    internal static GameObject Lamp(R35FieldKit f, Transform group, string path, Vector3 p, float height, Color fire, Color light, float range, float power, float flame = 0.4f, string fx = null)
    {
        var go = P(f, path, group, p, R(0, 360), height);
        if (!go) return null;
        var b = BoundsOf(go);
        var top = new Vector3(b.center.x, b.max.y - 0.12f, b.center.z);
        if (flame > 0) Flame(f, fx ?? PFX + "FX_Fire_Small_02", top, flame, fire);
        var o = new Vector3(top.x, 0, top.z);
        PointLight(f.lights, "Lamp", top + Vector3.up * 0.4f - (o.sqrMagnitude > 1 ? o.normalized : Vector3.zero) * 0.9f, light, range, power);
        return go;
    }

    // ------------------------------------------------------------------ contract markers

    internal static void Markers(R35FieldKit f, Vector3 heroStart, Vector3 captainSpot, Vector3[] graves, float[] archerBearings, float archerR)
    {
        Markers(f, heroStart, captainSpot, graves, archerBearings.Select(a => Polar(a, archerR)).ToArray());
    }

    internal static void Markers(R35FieldKit f, Vector3 heroStart, Vector3 captainSpot, Vector3[] graves, Vector3[] archers)
    {
        var bm = f.bm;
        bm.centre = Vector3.zero;
        bm.radius = Rad - 0.5f;
        bm.halfExtents = Vector2.one * Rad;
        bm.heroStart = f.Mark("HeroStart", heroStart, Vector3.forward);
        bm.captainSpot = f.Mark("CaptainSpot", captainSpot, Vector3.back);
        f.Mark("Banner", Vector3.zero, Vector3.forward);
        bm.stairSpawns = Out.Select((d, i) => f.Mark("Spawn_Stair_" + Compass[i], d * (Rad - 0.2f), -d)).ToArray();
        bm.stairFeet = Out.Select((d, i) => f.Mark("StairFoot_" + Compass[i], d * (Rad + 8.2f), -d)).ToArray();
        bm.edgeSpawns = bm.stairSpawns;
        bm.gate = bm.stairSpawns[0];
        bm.archerSpots = archers.Select((p, i) => f.Mark($"ArcherSpot_{i + 1:00}", p, -p.normalized)).ToArray();
        bm.graveSpawns = graves.Select((p, i) => f.Mark($"Spawn_Grave_{i + 1:00}", p, -p.normalized)).ToArray();
        bm.route = new Transform[0];
        bm.ambushSpawns = new Transform[0];
    }

    // ------------------------------------------------------------------ the checks and the save

    /// Check the camera clearance, marker layout, level ground and containment before saving.
    internal static void Finish(R35FieldKit f, string report, IEnumerable<Vector3> probes = null)
    {
        var errors = CameraRule(f);
        if (f.bm.stairSpawns.Length != 4 || f.bm.stairFeet.Length != 4 || f.bm.archerSpots.Length != 6 || f.bm.graveSpawns.Length != 6 || !f.bm.edgeSpawns.SequenceEqual(f.bm.stairSpawns))
            errors.Add("Arena marker contract incomplete");
        if (f.bm.IsRoad) errors.Add(f.scene + " has a road route");
        Physics.SyncTransforms();
        foreach (Transform m in f.markers)
            if (!Physics.Raycast(m.position + Vector3.up, Vector3.down, out var hit, 2, 1) || Mathf.Abs(hit.point.y) > 0.02f)
                errors.Add("No level floor under " + m.name);
        int leaks = 0;
        foreach (var from in probes ?? new[] { Vector3.zero, At(0, -18), At(18, 12), At(-20, -10) })
            for (int a = 0; a < 360; a += 3)
                foreach (float h in new[] { 0.5f, 1.4f })
                {
                    var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                    if (!Physics.Raycast(from + Vector3.up * h, dir, out var wall, 140f, (1 << 0) | (1 << 2)) || !wall.collider.name.StartsWith("B_"))
                    {
                        leaks++;
                        f.notes.Add($"Leak from {from:F0} at {a} deg, {h} m: {(wall.collider ? wall.collider.name + " " + wall.point.ToString("F1") : "nothing")}");
                    }
                }
        f.notes.Add($"Containment: {leaks} leaking rays of {4 * 120 * 2}.");
        if (leaks > 0) errors.Add($"Containment: {leaks} rays leave the floor");
        f.Finish(report, errors, WorkDir);
    }

    static List<string> CameraRule(R35FieldKit f)
    {
        var bad = new List<string>();
        int examined = 0;
        var skip = new HashSet<string> { "GroundVisual", "Approach ground", "Rim bank" };
        foreach (var r in f.root.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
            var b = r.bounds;
            if (b.max.y <= 0 || skip.Contains(r.name)) continue;
            float near = Edge(Mathf.Clamp(0, b.min.x, b.max.x), Mathf.Clamp(0, b.min.z, b.max.z));
            examined++;
            if (near <= 0 && b.max.y > 0.50f || near > 0 && near < 15 && b.max.y > Mathf.Max(0.6f, near * 1.1f) + 0.3f)
                bad.Add($"Camera rule: {r.name} at {b.center:F1}, nearest edge {near:F2} m, top {b.max.y:F2} m");
        }
        f.notes.Add($"Camera rule: {examined} renderers, {bad.Count} violations.");
        return bad;
    }

    // ------------------------------------------------------------------ night: key, rim, fill, a painted sky, fog, grade

    internal sealed class NightLook
    {
        public string key, rim, fill; public float keyPower, rimPower, fillPower;
        public Vector3 keyEuler = new Vector3(38, 150, 0), rimEuler = new Vector3(14, 190, 0), fillEuler = new Vector3(30, 20, 0);
        public string ambSky, ambEquator, ambGround, fog; public float fogStart = 55f, fogEnd = 240f, reflection = 0.2f;
        public string skyTop, skyHorizon, skyGlow; public float glowBearing, glowWidth = 0.5f;
        public Grade grade;
    }

    internal static void Night(R35FieldKit f, NightLook n)
    {
        Light Sun(string name, string colour, float intensity, Vector3 euler, bool shadows)
        {
            var t = Group(f.lights, name);
            t.rotation = Quaternion.Euler(euler);
            var l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = Hex(colour);
            l.intensity = intensity;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.72f;
            return l;
        }
        RenderSettings.sun = Sun("Moon", n.key, n.keyPower, n.keyEuler, true);
        Sun("Rim", n.rim, n.rimPower, n.rimEuler, false);
        Sun("Fill", n.fill, n.fillPower, n.fillEuler, false);
        RenderSettings.skybox = Sky(f.key + "_Sky", n);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex(n.ambSky);
        RenderSettings.ambientEquatorColor = Hex(n.ambEquator);
        RenderSettings.ambientGroundColor = Hex(n.ambGround);
        RenderSettings.reflectionIntensity = n.reflection;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex(n.fog);
        RenderSettings.fogStartDistance = n.fogStart;
        RenderSettings.fogEndDistance = n.fogEnd;
        PostVolume(f.lights, f.key + "_Post", n.grade);
    }

    static Material Sky(string name, NightLook n)
    {
        const int W = 2048, H = 1024;
        var px = new Color[W * H];
        Color top = Hex(n.skyTop), hor = Hex(n.skyHorizon), glow = Hex(n.skyGlow);
        var gdir = Polar(n.glowBearing, 1);
        for (int v = 0; v < H; v++)
        {
            float el = ((v + .5f) / H - .5f) * Mathf.PI, y = Mathf.Sin(el), rr = Mathf.Cos(el);
            for (int u = 0; u < W; u++)
            {
                float az = (.5f - (u + .5f) / W) * Mathf.PI * 2;
                var d = new Vector3(rr * Mathf.Cos(az), y, rr * Mathf.Sin(az));
                float t = Mathf.Clamp01(y);
                var flat = new Vector3(d.x, 0, d.z).normalized;
                float toward = Mathf.Clamp01(Vector3.Dot(flat, gdir) * 0.5f + 0.5f);
                var horizon = Color.Lerp(hor, glow, SS(1f - n.glowWidth, 1f, toward) * 0.8f);
                var c = Color.Lerp(horizon, top, SS(0.0f, 0.35f, t));
                float cloud = Mathf.PerlinNoise(d.x / (y + 0.15f) * 1.1f + 20, d.z / (y + 0.15f) * 1.1f + 50) * 0.7f + Mathf.PerlinNoise(d.x / (y + 0.15f) * 3.3f, d.z / (y + 0.15f) * 3.3f) * 0.3f;
                c = Color.Lerp(c, Color.Lerp(top, horizon, 0.5f) * 0.8f, SS(0.45f, 0.75f, cloud) * SS(0.0f, 0.06f, y) * 0.6f);
                if (y < 0) c = Color.Lerp(horizon, Hex(n.fog), SS(0, -0.15f, y));
                c.a = 1;
                px[v * W + u] = c;
            }
        }
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.SetPixels(px); tex.Apply();
        var saved = SaveTexture(name, tex, false, false, W);
        string path = AssetDatabase.GetAssetPath(saved);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; ti.mipmapEnabled = false; ti.SaveAndReimport();
        saved = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        return Mat(name, "Skybox/Panoramic", m =>
        {
            m.SetTexture("_MainTex", saved); m.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 0.5f)); m.SetFloat("_Exposure", 1.0f); m.SetFloat("_Rotation", 0f);
            m.SetFloat("_Mapping", 1f); m.SetFloat("_ImageType", 0f); m.SetFloat("_MirrorOnBack", 0f); m.SetFloat("_Layout", 0f);
        });
    }

    // ------------------------------------------------------------------ review renders (editor, game cameras)

    [MenuItem("Gravemarch/Arenas/Render the demon fields")]
    public static void Shots()
    {
        string pass = Environment.GetEnvironmentVariable("GM_ARENA_PASS");
        if (string.IsNullOrWhiteSpace(pass)) pass = "pass1";
        string scenes = Environment.GetEnvironmentVariable("GM_ARENA_SCENES");
        var list = string.IsNullOrWhiteSpace(scenes) ? new[] { "Battle_Ironmaw", "Battle_Thornwald", "Battle_ChainedRing" } : scenes.Split(',');
        bool old = ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            foreach (var s in list) Review(s.Trim(), Path.Combine(WorkDir, pass));
        }
        finally { ShaderUtil.allowAsyncCompilation = old; }
    }

    static void Review(string scene, string dir)
    {
        var sc = EditorSceneManager.OpenScene(SceneDir + scene + ".unity", OpenSceneMode.Single);
        var bm = sc.GetRootGameObjects().Select(g => g.GetComponent<BattleMarkers>()).FirstOrDefault(b => b);
        var temp = new GameObject("Review only") { hideFlags = HideFlags.DontSave };
        var owned = new List<Object>();
        try
        {
            var cam = Group(temp.transform, "Review camera").gameObject.AddComponent<Camera>();
            cam.tag = "MainCamera"; cam.allowHDR = true; cam.nearClipPlane = 0.1f; cam.farClipPlane = 620; cam.clearFlags = CameraClearFlags.Skybox;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            Vector3 c = bm ? bm.centre : Vector3.zero, start = bm && bm.heroStart ? bm.heroStart.position : c;
            float rad = bm ? bm.radius : 28f;
            var hero = Figure(temp.transform, Hex("BCA783"), 1.8f, owned);
            var foes = Enumerable.Range(0, 7).Select(i => Figure(temp.transform, Hex("5A3A30"), 1.9f, owned)).ToArray();
            SimulateParticles(6);
            WarmUp(cam, dir);
            string key = scene.Replace("Battle_", "");
            void Place(Vector3 p)
            {
                hero.position = p;
                for (int i = 0; i < foes.Length; i++)
                {
                    float a = i * 51f * Mathf.Deg2Rad;
                    foes[i].position = p + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (2.6f + (i % 3) * 1.4f);
                }
            }
            void High(string id, Vector3 p, Vector3 face)
            {
                Place(p);
                R35FieldShots.GamePose(cam, p, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, true);
                Shot(cam, dir, key + "_" + id);
            }
            void Look(string id, Vector3 eye, Vector3 at, float fov)
            {
                cam.fieldOfView = fov;
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
                Shot(cam, dir, key + "_" + id);
            }
            // camera C (pitch 37.5, FOV 58, 16 m) toward the landmark and across the field
            void CamC(string id, Vector3 p, float yaw)
            {
                Place(p);
                var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                cam.fieldOfView = 58;
                var rot = Quaternion.Euler(37.5f, yaw, 0);
                cam.transform.SetPositionAndRotation(p + Vector3.up * 1.2f - rot * Vector3.forward * 16f, rot);
                Shot(cam, dir, key + "_" + id);
            }
            High("high_start", start, (c - start).sqrMagnitude > 1 ? (c - start).normalized : Vector3.forward);
            High("high_mid", c + Vector3.right * 3, Vector3.forward);
            High("high_edge_n", c + Vector3.forward * (rad - 4), Vector3.forward);
            High("high_edge_e_out", c + Vector3.right * (rad - 3), Vector3.right);
            High("high_corner", c + new Vector3(-17, 0, 17), new Vector3(-1, 0, 1).normalized);
            CamC("camc_n", c + Vector3.back * 6, 0);
            CamC("camc_e", c, 90);
            CamC("camc_sw", c + new Vector3(4, 0, 4), 225);
            Place(c + Vector3.forward * 200);
            Look("wide", c + new Vector3(-38, 34, -46), c + Vector3.forward * 4, 50);
            Look("wide_b", c + new Vector3(44, 26, 30), c + new Vector3(-6, 0, -4), 50);
            Look("third_n", start + new Vector3(0.4f, 1.6f, -5), start + new Vector3(0, 2.2f, 30), 60);
            Look("landmark", c + new Vector3(0, 6f, 4f), c + new Vector3(0, 4f, 50f), 55);
            Look("close_floor", c + new Vector3(-10f, 3.2f, -10f), c + new Vector3(-2f, 0f, -1f), 55);
        }
        finally
        {
            Object.DestroyImmediate(temp);
            foreach (var o in owned) if (o) Object.DestroyImmediate(o);
        }
    }

    static Transform Figure(Transform parent, Color color, float height, List<Object> owned)
    {
        var t = Group(parent, "Figure");
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.transform.SetParent(t, false);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.transform.localScale = new Vector3(height * 0.38f, height / 2, height * 0.38f);
        body.transform.localPosition = Vector3.up * (height / 2);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        owned.Add(m);
        m.SetColor("_BaseColor", color);
        body.GetComponent<Renderer>().sharedMaterial = m;
        return t;
    }

}
