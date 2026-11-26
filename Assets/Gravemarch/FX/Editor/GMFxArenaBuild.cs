using System.IO;
using Gravemarch.FX;
using UnityEditor;
using UnityEngine;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    /// Round 26 (the Arena): arena_wave_cue (Sigil prefab) and the five Wager curse marks (64 px sprites in FX/Textures/Wager,
    /// listed in FX/Resources/GMFxWagerMarks.asset). Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxArenaBuild.BuildOnly
    public static class GMFxArenaBuild
    {
        static Vector2 V(float a) => new(a, a);
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        public static void BuildOnly()
        {
            foreach (var f in new[] { "Textures", "Materials", "Sigil", "Resources", "Textures/Wager" }) Folder(f);
            BuildAll();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[GMFxArenaBuild] done");
        }

        public static void BuildAll() { Cue(); Marks(); }

        // ------------------------------------------------------------------ the wave cue at a stair top

        /// Origin on the top step, +Z into the terrace, 8 m wide (the stairs' width). Cold ivory and steel: a line of light runs
        /// across the stair top from the middle out (0.25 s), a low wall of pale dust rolls up the steps and over the edge, a
        /// short upright sheet of light rises along the line and thins out; gone by 1.6 s. Not red (red is the elites').
        static void Cue()
        {
            if (!noiseTex) noiseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_Noise.asset");
            var tRadial = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_Radial.asset");
            var tBeam = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_LootBeam.asset");
            var smoke = Tex(AI + "Shapes/Smoke17.png");
            // a horizontal bar along U: bright, sharp across, tapered at both ends
            var tBar = MakeTex("T_ArenaBar", 512, 64, (u, v) => (1f - Mathf.Abs(v - 0.5f) / 0.18f) * Mathf.Clamp01(Mathf.Min(u, 1f - u) * 12f));
            Color ivory = Hex("E8E2CC"), steel = Hex("9FB2C4"), dk = Hex("1A1E24");
            var mBar = Sprite("Arena_CueBar", tBar, dk, steel * 1.3f, ivory * 1.6f, 0f, 0.1f, 0.2f, 0.1f, 0.5f, 0.1f, 0.25f, 2f, false, 0, 1f, true);
            var mSheet = Sprite("Arena_CueSheet", tBeam, dk, steel * 1.1f, ivory * 1.3f, 0f, 0.02f, 0.4f, 0.15f, 0.55f, 0.25f, 0.3f, 2f, false, 0, 0.6f);
            var mDust = Sprite("Arena_CueDust", smoke, Hex("4A4E54"), Hex("8A9098"), Hex("B8BEC4"), 1f, 0.08f, 0.25f, 0.12f, 0.55f, 0.2f, 0.2f, 1.3f, false, 0, 0.6f);
            var mMote = Sprite("Arena_CueMote", tRadial, dk, steel * 1.3f, ivory * 1.6f, 0f, 0.35f, 0.25f, 0.1f, 0.45f, 0.1f);

            var g = NewRoot("arena_wave_cue");
            // the line across the stair top: grows from the middle out, holds, fades
            Add(g, new P { name = "line", mat = mBar, mode = Mode.Decal, burst = 1, life = V(1.3f), size = V(1f), size3 = new Vector3(8.4f, 1.2f, 1.1f), height = 1.2f,
                sizeX = C(0, 0.05f, 0.2f, 1f, 1, 1.02f), sizeZ = C(0, 1, 1, 1), sizeY = C(0, 1, 1, 1), col = GA(0, 1, 0.55f, 0.9f, 1, 0) });
            // the upright sheet of light along the line, rising and thinning
            Add(g, new P { name = "sheet", mat = mSheet, mode = Mode.Mesh, mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Meshes/M_Quad.asset"), burst = 1, delay = 0.1f, life = V(1.0f),
                size = V(1f), size3 = new Vector3(8f, 2.4f, 1f), at = new Vector3(0, 1.2f, 0), sizeY = C(0, 0.3f, 0.3f, 1f, 1, 1.25f), sizeX = C(0, 0.8f, 0.2f, 1f, 1, 1f),
                col = GA(0, 0, 0.12f, 0.8f, 1, 0) });
            // dust rolling up the steps and over the edge onto the terrace
            Add(g, new P { name = "dust", mat = mDust, burst = 10, spread = true, shape = Shape.Edge, radius = 4f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.3f, -0.6f),
                speed = new Vector2(1.6f, 2.6f), drag = 2.5f, vel = new Vector3(0, 0.25f, 0), life = new Vector2(1.0f, 1.4f), size = new Vector2(1.0f, 1.6f),
                rot = new Vector2(0, 360), sheet = new Vector2Int(2, 2), sizeCurve = C(0, 0.5f, 0.4f, 1, 1, 1.4f), col = GA(0, 0, 0.12f, 0.7f, 0.6f, 0.4f, 1, 0) });
            Add(g, new P { name = "motes", mat = mMote, burst = 10, delay = 0.08f, shape = Shape.Edge, radius = 4f, at = new Vector3(0, 0.2f, 0), speed = V(0f), vel = new Vector3(0, 1.6f, 0),
                life = new Vector2(0.7f, 1.1f), size = new Vector2(0.05f, 0.09f), col = GA(0, 1, 0.6f, 1, 1, 0) });
            SavePrefab(g, "Sigil", "arena_wave_cue");
        }

        // ------------------------------------------------------------------ the Wager marks

        static readonly string[] Glyphs =
        {
            "Icons_Status/ICON_DarkFantasy_Status_SpeedUp_01_Clean.png",       // enemies move faster
            "Icons_Status/ICON_DarkFantasy_Status_AttackUp_01_Clean.png",      // enemies hit harder
            "Icons_Status/ICON_DarkFantasy_Status_Health_02_Clean.png",        // you heal half as much
            "Icons_Map/ICON_DarkFantasy_Map_Skull_01_Clean.png",               // one more elite every wave
            "Icons_Inventory/ICON_DarkFantasy_Inventory_Spellbooks_01_Clean.png", // two cards, not three
        };

        /// One plain look for all five: a near-black disc, a thin cold-violet ring (the curse colour of the Hex cloth, never the
        /// elites' bright violet or red), the curse's glyph in ivory, 64 px. The glyph carries the meaning; the frame says "curse".
        static void Marks()
        {
            const int S = 64;
            Color disc = Hex("15121A"), ring = Hex("7A5E96"), glyph = Hex("E8E2CC");
            var lib = ScriptableObject.CreateInstance<GMFxWagerMarks>();
            lib.marks = new Sprite[Glyphs.Length];
            for (int k = 0; k < Glyphs.Length; k++)
            {
                var src = Tex(HUD + Glyphs[k]);
                var px = Read(src, 256, 256);
                var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
                var o = new Color[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (x + 0.5f) / S, v = (y + 0.5f) / S, r = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
                        float inDisc = Mathf.Clamp01((1f - r) * S * 0.5f);
                        Color c = disc; c.a = 0.92f * inDisc;
                        float rg = Mathf.Clamp01(1f - Mathf.Abs(r - 0.88f) / 0.06f);
                        c = Color.Lerp(c, ring, rg); c.a = Mathf.Max(c.a, rg * inDisc);
                        // the glyph in the middle 62%
                        float gu = (u - 0.5f) / 0.62f + 0.5f, gv = (v - 0.5f) / 0.62f + 0.5f;
                        if (gu >= 0 && gu < 1 && gv >= 0 && gv < 1)
                        {
                            float a = 0f; int n = 0;
                            for (int sy = 0; sy < 2; sy++) for (int sx = 0; sx < 2; sx++)
                            {
                                int ix = Mathf.Clamp((int)((gu + (sx - 0.5f) / (S * 0.62f) * 0.5f) * 256), 0, 255), iy = Mathf.Clamp((int)((gv + (sy - 0.5f) / (S * 0.62f) * 0.5f) * 256), 0, 255);
                                var p = px[iy * 256 + ix]; a += p.a * Mathf.Max(p.r, Mathf.Max(p.g, p.b)); n++;
                            }
                            a /= n;
                            c = Color.Lerp(c, glyph, a); c.a = Mathf.Max(c.a, a);
                        }
                        o[y * S + x] = c;
                    }
                t.SetPixels(o); t.Apply();
                string path = Root + "Textures/Wager/Wager_" + GMFxArena.Ids[k] + ".png";
                File.WriteAllBytes(Path.GetFullPath(path), t.EncodeToPNG()); Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType = TextureImporterType.Sprite; imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.filterMode = FilterMode.Bilinear;
                imp.SaveAndReimport();
                lib.marks[k] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            Save(lib, Root + "Resources/GMFxWagerMarks.asset");
        }
    }
}
