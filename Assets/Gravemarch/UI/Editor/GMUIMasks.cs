#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// Gravemarch UI (round 17): masks cut from a frame sprite's inner opening, so a bar's fill can never draw past the
/// frame's bevelled or pointed edges. The mask is the transparent hole in the middle of the frame (flood-filled from the
/// centre), grown a few pixels under the frame's opaque bevel so no gap shows. It is saved as its own sprite with the
/// SAME size, slice borders and pixels-per-unit as the frame, so a sliced Image of it in the frame's rect lines up with
/// the frame exactly at any bar length. Output: Assets/Gravemarch/UI/Art/Masks/<frame>_Inner.png
public static class GMUIMasks
{
    const string Dir = "Assets/Gravemarch/UI/Art/Masks";

    public struct Info
    {
        public Sprite sprite;
        public float holeLeft, holeRight;     // canvas units from the frame's left / right edge to the opening's tip
    }

    static readonly Dictionary<string, Info> cache = new Dictionary<string, Info>();

    public static Info Inner(Sprite frame, int grow = 3)
    {
        if (frame == null) return default;
        if (cache.TryGetValue(frame.name, out var hit) && hit.sprite != null) return hit;

        string src = AssetDatabase.GetAssetPath(frame.texture);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(src));
        // the sprite rect in the source file's pixels (the import may have scaled the texture)
        float k = tex.width / (float)frame.texture.width;
        var r = frame.rect;
        int x0 = Mathf.RoundToInt(r.x * k), y0 = Mathf.RoundToInt(r.y * k), w = Mathf.RoundToInt(r.width * k), h = Mathf.RoundToInt(r.height * k);
        var px = tex.GetPixels32();
        int tw = tex.width;
        Object.DestroyImmediate(tex);

        // 1. the opening: transparent pixels connected to the centre
        var hole = new bool[w * h];
        var q = new Queue<int>();
        int cx = w / 2, cy = h / 2;
        if (Alpha(px, tw, x0 + cx, y0 + cy) >= 128) Debug.LogWarning("[GMUI] mask: the centre of " + frame.name + " is not transparent");
        q.Enqueue(cy * w + cx); hole[cy * w + cx] = true;
        while (q.Count > 0)
        {
            int i = q.Dequeue(), x = i % w, y = i / w;
            for (int d = 0; d < 4; d++)
            {
                int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                int j = ny * w + nx;
                if (hole[j] || Alpha(px, tw, x0 + nx, y0 + ny) >= 128) continue;
                hole[j] = true; q.Enqueue(j);
            }
        }
        // 2. grow it a little under the bevel, never onto pixels that are transparent outside the frame
        for (int g = 0; g < grow; g++)
        {
            var next = (bool[])hole.Clone();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (hole[i]) continue;
                    if (Alpha(px, tw, x0 + x, y0 + y) < 128) continue;   // outside the frame: stays closed
                    if ((x > 0 && hole[i - 1]) || (x < w - 1 && hole[i + 1]) || (y > 0 && hole[i - w]) || (y < h - 1 && hole[i + w])) next[i] = true;
                }
            hole = next;
        }
        int minX = w, maxX = 0;
        var outPx = new Color32[w * h];
        for (int i = 0; i < hole.Length; i++)
        {
            outPx[i] = hole[i] ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            if (hole[i]) { int x = i % w; if (x < minX) minX = x; if (x > maxX) maxX = x; }
        }

        Directory.CreateDirectory(Dir);
        string dst = Dir + "/" + frame.name + "_Inner.png";
        var o = new Texture2D(w, h, TextureFormat.RGBA32, false);
        o.SetPixels32(outPx); o.Apply();
        File.WriteAllBytes(dst, o.EncodeToPNG());
        Object.DestroyImmediate(o);
        AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(dst);
        imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false; imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp;
        imp.maxTextureSize = 4096; imp.textureCompression = TextureImporterCompression.Uncompressed;
        // same borders and scale as the frame (in the frame's own sprite pixels, scaled to this file)
        imp.spritePixelsPerUnit = frame.pixelsPerUnit * k;
        imp.spriteBorder = frame.border * k;
        imp.SaveAndReimport();

        // canvas units per frame pixel: the Image's pixelsPerUnit is sprite ppu / 100 (reference ppu)
        float unitsPerPx = 100f / (frame.pixelsPerUnit * k);
        var info = new Info
        {
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(dst),
            holeLeft = minX * unitsPerPx,
            holeRight = (w - 1 - maxX) * unitsPerPx,
        };
        cache[frame.name] = info;
        return info;
    }

    static int Alpha(Color32[] px, int tw, int x, int y) { return px[y * tw + x].a; }
}
#endif
