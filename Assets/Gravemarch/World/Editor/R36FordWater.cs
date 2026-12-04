using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Gravemarch.WorldEditor;
using static WorldKit;
using static R35FieldKit;

public static partial class R35FieldFord
{
    const float WaterLevel = 0.06f;
    const uint WaterLightLayer = 1u << 2;
    const string FordAssets = GenDir + "R36_RedwaterFord_";
    const string FoamSource = "Assets/Synty/PolygonGeneric/Textures/Generic_Water_Texture_02.png";
    // Sample the actual gameplay-height review PNG. Compare both flanks separately
    // because the moon reflection crosses one side of the ford at this camera yaw.
    internal static void ReportWaterBands(string path, Camera cam, Bounds hero, Bounds foe)
    {
        using var image = new System.Drawing.Bitmap(path);
        var plane = new Plane(Vector3.up, Vector3.up * WaterLevel);
        var road = new RoadLine();
        var bands = new[] { new List<Color32>(), new List<Color32>(), new List<Color32>() };
        for (int y = 4; y < image.Height; y += 8)
            for (int x = 4; x < image.Width; x += 8)
            {
                var ray = cam.ViewportPointToRay(new Vector3((x + 0.5f) / image.Width, 1 - (y + 0.5f) / image.Height, 0));
                if (!plane.Raycast(ray, out float travel) || hero.IntersectRay(ray) || foe.IntersectRay(ray)) continue;
                var p = ray.GetPoint(travel);
                if (Bar(p.x,p.z) <= 16) continue;
                float offset = (p.x - road.CentreX(p.z,out float normal)) * normal;
                float d = Mathf.Abs(offset);
                if (d > 11.5f || (d > 4 && d < 7.5f)) continue;
                var c = image.GetPixel(x,y);
                bands[d <= 4 ? 0 : offset < 0 ? 1 : 2].Add(new Color32(c.R,c.G,c.B,255));
            }
        string[] labels = { "Ford tread", "West shelf", "East shelf" };
        var lines = new List<string> { "Mid-ford high camera. Post-processed PNG, every eighth pixel in each direction." };
        for (int i = 0; i < bands.Length; i++)
        {
            var band = bands[i];
            if (band.Count == 0) { lines.Add(labels[i] + " outside view."); continue; }
            byte Median(Func<Color32,byte> channel) => band.Select(channel).OrderBy(v => v).ElementAt(band.Count / 2);
            lines.Add($"{labels[i]} ({band.Count} samples), median RGB {Median(c => c.r)} {Median(c => c.g)} {Median(c => c.b)}, " +
                $"median luma {Median(c => (byte)Mathf.RoundToInt(0.2126f*c.r + 0.7152f*c.g + 0.0722f*c.b))}/255.");
        }
        File.WriteAllLines(Path.Combine(Path.GetDirectoryName(path),"ford_water_bands.txt"),lines);
    }

    static void FordWater(R35FieldKit f, RoadLine road, List<Vector3> piers, List<Vector3> wakes)
    {
        var water = GMSceneryPackRebind.SwampWater();
        var river = Group(f.ground,"East-flowing river");
        // Each renderer has its own local light list. Absolute metre-based UVs also keep
        // the moving crest texture continuous across renderer boundaries.
        for (int row = 0; row < 8; ++row)
            for (int column = 0; column < 12; ++column)
            {
                float left = -144 + column * 24;
                Vector3 Surface(float u,float v)
                {
                    float x = left + u * 24;
                    float z = Mathf.Lerp(SouthBank(x) - 6.6f,NorthBank(x) + 6.6f,(row + v) / 8f);
                    return At(x,z,WaterLevel);
                }
                var origin = Surface(0.5f,0.5f);
                var mesh = f.Grid($"RiverTile_{column:00}_{row:00}",8,1,(u,v) => Surface(u,v) - origin);
                mesh.uv = mesh.vertices.Select(v => new Vector2(v.x + origin.x,v.z + origin.z) / 24f).ToArray();
                mesh.RecalculateTangents();
                EditorUtility.SetDirty(mesh);
                var tile = f.MeshObject("Water " + column + "," + row,river,mesh,water);
                tile.transform.position = origin;
                tile.GetComponent<MeshRenderer>().renderingLayerMask |= WaterLightLayer;
                GMSceneryPackRebind.AddFordOverlay(tile.GetComponent<MeshFilter>());
            }

        var stones = Group(f.props,"Ford stones and drowned kerb");
        int shelfStones = 0, kerbStones = 0, rippleCount = 0;
        const string rocks = DR + "Environments/SM_Env_Rock_";
        GameObject Stone(string path, Vector3 p, float width, float length, float exposed, float sunk, float yaw)
        {
            p.y = WaterLevel - sunk;
            return f.Fit(path,stones,p,At(width,length,exposed + sunk),yaw,shadow:false);
        }
        void Ripple(Vector3 at,float scale)
        {
            at.y = WaterLevel + 0.018f;
            var go = f.Fx(SWF + "FX_Water_Ripples_01",at,scale,Hex("C9D6D2"),0.50f);
            if (!go) return;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                ps.useAutoRandomSeed = false;
                ps.randomSeed = (uint)(41 + rippleCount * 79);
                var main = ps.main;
                main.maxParticles = 3;
                main.cullingMode = ParticleSystemCullingMode.Pause;
                var emission = ps.emission;
                emission.rateOverDistance = 0;
                emission.rateOverTime = 0.68f + 0.09f * (rippleCount % 4);
                var shape = ps.shape;
                shape.enabled = false;
                var pr = ps.GetComponent<ParticleSystemRenderer>();
                pr.sortingFudge = 2;
                pr.shadowCastingMode = ShadowCastingMode.Off;
            }
            rippleCount++;
        }

        // 24 stations on each shelf, offset by half a station across the river.
        for (int i = 0; i < 24; ++i)
            foreach (int side in new[] {-1,1})
            {
                float metres = 7 + i * 7 + (side > 0 ? 2 : 0);
                var p = road.Sample(metres,side * R(9.8f,14.6f),out _);
                // On the island skirt shift out toward wet gravel rather than emitting on the dry crown.
                if (Bar(p.x,p.z) < 13.5f) p = road.Sample(metres,side * 15.3f,out _);
                int variant = (i + (side > 0 ? 3 : 0)) % 7;
                string path = rocks + (variant < 5 ? $"Round_{1+variant:00}" : $"Flat_{variant-4:00}");
                Stone(path,p,R(0.5f,0.9f),R(0.80f,1.19f),R(0.10f,0.30f),0.43f,R(0,180));
                shelfStones++;
                if (i % 4 == 0 || i % 4 == (side < 0 ? 1 : 3))
                    Ripple(p + At(0.25f,0),0.56f + 0.12f * (i % 3));
                if (i % 5 == 2) continue;
                for (int k = 0; k < (i % 3 == 0 ? 2 : 1); ++k)
                {
                    var edge = road.Sample(metres + 1.12f * k,side * R(6.10f,6.45f),out var forward);
                    int type = i + k + (side > 0 ? 1 : 0);
                    string kerb = type % 4 < 2 ? rocks + $"Flat_{1+type%2:00}"
                        : DFA + $"Environment/SM_Env_Rocks_Small_{1+type%2:00}";
                    Stone(kerb,edge,0.68f,1.26f,R(0.14f,0.23f),0.22f,Quaternion.LookRotation(forward).eulerAngles.y + R(-12,12));
                    kerbStones++;
                }
            }

        var rocksByArea = new List<(float area, GameObject rock)>();
        for (int i = 0; i < 15; ++i)
        {
            int side = i % 4 == 3 ? 1 : -1;
            var p = road.Sample(13 + 10.4f * i,side * R(21.8f,26.4f),out _);
            float width = R(1.5f,2.4f), length = R(2.35f,3);
            var rock = Stone(rocks + $"Medium_{1+i%7:00}",p,width,length,R(0.55f,1.16f),1.7f,77 + R(-20,20));
            rocksByArea.Add((width * length,rock));
        }
        foreach (var entry in rocksByArea.OrderByDescending(r => r.area).Take(5))
            if (DownstreamContact(entry.rock,out var contact)) wakes.Add(contact);
        foreach (var foot in piers) Ripple(foot,1.05f);
        int quads = WakeMesh(f,road,piers,wakes);
        f.notes.Add($"River: 96 locally lit tiles at y=0.06; {shelfStones} shelf stones, {kerbStones} kerb stones, 15 channel rocks. {quads} scrolling wake quads, {rippleCount} owned ripple emitters, max 3 particles each, paused offscreen.");
    }

    static Texture2D CurrentMask(R35FieldKit f)
    {
        // The owned image has a solid 143/255 background. Only its broken crests
        // should add light in the narrow wakes attached to obstacles.
        var source = new Texture2D(2,2,TextureFormat.RGBA32,false,true);
        try
        {
            if (!ImageConversion.LoadImage(source,File.ReadAllBytes(FoamSource))) throw new IOException(FoamSource);
            const int size = 256;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; ++y)
                for (int x = 0; x < size; ++x)
                {
                    float sample = source.GetPixelBilinear((x + 0.5f)/size,(y + 0.5f)/size).r;
                    byte crest = (byte)Mathf.RoundToInt(255 * SS(0.61f,0.75f,sample));
                    pixels[y*size+x] = new Color32(crest,crest,crest,255);
                }
            var mask = new Texture2D(size,size,TextureFormat.RGBA32,true,true)
            { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            mask.SetPixels32(pixels);
            mask.Apply(true);
            return f.Asset("FlowCrests",mask);
        }
        finally { UnityEngine.Object.DestroyImmediate(source); }
    }
}
