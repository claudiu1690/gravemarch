using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// The march territory map (docs/briefs/march_territory_map.md, approved round-5 look). Built by
/// World/Editor/MarchLandBuilder.cs into Scenes/March_Harrowmark.unity. The land is baked once; each run only
/// chooses which field every territory shows: the hide is composed on the GPU from the baked field layers, and the
/// territory's landmark, props and lamps for that field are switched on.
public sealed class MarchLand : MonoBehaviour
{
    public enum Field { None, Harrow, Terrace, Gallows, Scorch, Cinder, Camp, Keep, Fen, Rime, Vesper, Cinderwick, Ford, Gate, Ring, Thornwald, Ironmaw }
    public enum Region { Camp, Bone, Frost, Hex, Blood, Keep }

    /// Keep the compose shader's field textures and mask in Field order, including None.
    public const int Lines = 9, Spots = 21, FieldCount = (int)Field.Ironmaw + 1;
    public static Field MapLook(Field f) => f;
    /// Territories per line; line 0 is the camp, line 9 the Keep.
    public static readonly int[] Count = { 1, 1, 3, 2, 3, 3, 2, 3, 2, 1 };
    /// Region of every territory, line by line, inland (slot 0) to the sea.
    public static readonly Region[][] Layout =
    {
        new[] { Region.Camp },
        new[] { Region.Bone },
        new[] { Region.Bone, Region.Bone, Region.Hex },
        new[] { Region.Bone, Region.Hex },
        new[] { Region.Frost, Region.Bone, Region.Hex },
        new[] { Region.Frost, Region.Bone, Region.Blood },
        new[] { Region.Frost, Region.Blood },
        new[] { Region.Frost, Region.Frost, Region.Blood },
        new[] { Region.Frost, Region.Blood },
        new[] { Region.Keep },
    };
    public static readonly Field[] BonePool = { Field.Harrow, Field.Gallows, Field.Fen, Field.Vesper },
        FrostPool = { Field.Terrace, Field.Rime, Field.Ford, Field.Gate },
        HexPool = { Field.Cinderwick, Field.Ring, Field.Thornwald },   // 2026-12-05: three Hex fields
        BloodPool = { Field.Scorch, Field.Cinder, Field.Ironmaw };    // 2026-12-05: three Blood fields

    public static Field[] Pool(Region r) => r switch
    {
        Region.Bone => BonePool, Region.Frost => FrostPool, Region.Hex => HexPool, Region.Blood => BloodPool,
        Region.Camp => new[] { Field.Camp }, _ => new[] { Field.Keep }
    };

    public static int Index(int line, int slot)
    {
        int i = 0;
        for (int l = 0; l < line; l++) i += Count[l];
        return i + slot;
    }

    [Serializable]
    public sealed class Dressing
    {
        public Field field;
        public GameObject root;
        public Light[] lamps;
        public float[] power;
    }

    [Serializable]
    public sealed class Spot
    {
        public int line, slot;
        public Region region;
        public Vector3 pos, socket;
        public Dressing[] dressings;
        public GameObject heroFlag, lordFlag;
    }

    public Spot[] spots;
    public MeshRenderer hide;
    public MeshFilter hideRelief;
    public Material compose;
    public int textureWidth = 3072, textureHeight = 2156;
    public Camera mapCamera;

    [Header("Words on the map (approved round-5 plates)")]
    public Sprite plateBack, plateFrame, diamondBack, diamond;
    public TMP_FontAsset bodyFont, displayFont;
    public string[] words;
    public Vector3[] wordPos;

    RenderTexture baseRT, emisRT;
    Mesh ringRelief;
    Vector3[] baseVertices;
    int ringSpots;
    public RenderTexture ComposedBase => baseRT;
    MaterialPropertyBlock block;
    int hovered = -1;
    readonly float[] state = new float[Spots];

    static readonly int MaskId = Shader.PropertyToID("_M"), BrId = Shader.PropertyToID("_BR"), HzId = Shader.PropertyToID("_HZ"),
        TopId = Shader.PropertyToID("_Top");

    public Spot At(int line, int slot) => spots[Index(line, slot)];

    public const float CampFireRange = 1.4f, CampFirePower = 1.5f, CampEmberRadius = .045f;

    void Awake()
    {
        if (spots == null || spots.Length == 0) return;
        // The serialized map also needs the smaller fire when loaded without a rebuild.
        foreach (var dressing in At(0, 0).dressings)
        {
            if (dressing.field != Field.Camp) continue;
            for (int i = 0; i < dressing.lamps.Length; i++)
            {
                var lamp = dressing.lamps[i];
                if (!lamp) continue;
                lamp.range = Mathf.Min(lamp.range, CampFireRange);
                dressing.power[i] = Mathf.Min(dressing.power[i], CampFirePower);
                lamp.intensity = dressing.power[i];
            }
            var ember = dressing.root.transform.Find("Ember");
            if (ember)
                ember.localScale = Vector3.Min(ember.localScale, new Vector3(1.5f, 2.4f, 1.5f) * CampEmberRadius);
        }
    }

    // The builder's stills specify one slot per row.
    public void Apply(IList<Field> fields, IList<int> path, int next, int cleared, ISet<int> choiceBrightness = null, int current = -1)
    {
        var fought = new HashSet<int>();
        for (int l = 0; l < cleared && l < path.Count; l++) fought.Add(Index(l + 1, path[l]));
        Apply(fields, fought, next, cleared, choiceBrightness, current);
    }

    // The existing map view passes a battle number. Convert it to a row for the baked land.
    internal void Apply(IList<Field> fields, Gravemarch.Core.MarchRun.SlotPath path, int next, int cleared,
        ISet<int> choiceBrightness = null, int current = -1)
    {
        int nextRow = next == 0 ? 0 : Gravemarch.Core.MarchRun.RowAt(next - 1);
        if (current >= 0 && path.Count > 0)
        {
            var last = path.Visits[path.Count - 1];
            current = Index(last.row, last.slot);
        }
        if (choiceBrightness != null && path.Count < Gravemarch.Core.MarchRun.Steps)
        {
            int row = Gravemarch.Core.MarchRun.RowAt(path.Count);
            int offset = Index(row, 0) - Index(path.Count + 1, 0);
            var choices = new HashSet<int>();
            foreach (int choice in choiceBrightness) choices.Add(choice + offset);
            choiceBrightness = choices;
        }
        Apply(fields, path.Visits, nextRow, cleared, choiceBrightness, current);
    }

    internal void Apply(IList<Field> fields, IReadOnlyList<Gravemarch.Core.MarchRun.Visit> path, int nextRow,
        int cleared, ISet<int> choiceBrightness = null, int current = -1)
    {
        var fought = new HashSet<int>();
        for (int step = 0; step < cleared; step++) fought.Add(Index(path[step].row, path[step].slot));
        int clearedRows = cleared == 0 ? 0 : path[cleared - 1].row;
        if (clearedRows != 0 && cleared < Gravemarch.Core.MarchRun.Steps &&
            Gravemarch.Core.MarchRun.RowAt(cleared) == clearedRows) clearedRows--;
        Apply(fields, fought, nextRow, clearedRows, choiceBrightness, current);
    }

    // The border follows completed rows and standards follow individual wins.
    void Apply(IList<Field> fields, HashSet<int> fought, int next, int cleared, ISet<int> choiceBrightness, int current)
    {
        var mask = new Vector4[FieldCount * 6];
        var br = new Vector4[6];
        var hz = new Vector4[6];
        int rings = 0;
        for (int i = 0; i < spots.Length; i++)
        {
            var s = spots[i];
            var f = MapLook(fields[i]);
            if (f == Field.Ring) rings |= 1 << i;
            mask[(int)f * 6 + i / 4][i % 4] = 1f;
            bool won = fought.Contains(i);
            bool choice = !won && ((next > 0 && s.line == next) || (choiceBrightness?.Contains(i) ?? false));
            bool ahead = !won && !choice && s.line > Mathf.Max(next, cleared) && s.line < Lines;
            br[i / 4][i % 4] = choice ? 1.3f : ahead ? 0.72f : s.region == Region.Camp ? 1f : 0.86f;
            hz[i / 4][i % 4] = ahead ? 1f : 0f;
            state[i] = s.region is Region.Camp or Region.Keep ? -1f : choice ? 1.7f : ahead ? 0.18f : won ? 0.75f : 0.5f;
            if (current >= 0 && !choice)
            {
                br[i / 4][i % 4] = i == current ? 1f : 0.68f;
                if (i != current && state[i] < 0) state[i] = 0.5f;
            }
            foreach (var d in s.dressings)
            {
                bool on = d.field == f;
                if (d.root.activeSelf != on) d.root.SetActive(on);
            }
            if (s.heroFlag) s.heroFlag.SetActive(won);
            if (s.lordFlag) s.lordFlag.SetActive(!won && s.line > cleared);
        }
        ApplyRingRelief(rings);
        hovered = -1;
        Lamps();
        Compose(mask, br, hz, cleared + 0.5f);
    }

    // The paint bake and the hide mesh share the lip of the bowl.
    public static float RingRadius(float dx, float dz) =>
        Mathf.Sqrt(dx * dx + dz * dz * 1.21f) + (Mathf.PerlinNoise(dx * 1.6f + 32f, dz * 1.6f + 73f) - 0.5f) * 0.32f;

    public static float RingRelief(float radius) =>
        -0.64f * (1f - Mathf.SmoothStep(0f, 1f, (radius - 0.83f) / 0.98f));

    void ApplyRingRelief(int rings)
    {
        if (!hideRelief || rings == ringSpots) return;
        if (!ringRelief)
        {
            ringRelief = Instantiate(hideRelief.sharedMesh);
            ringRelief.name = "MarchLand_RingRelief";
            baseVertices = ringRelief.vertices;
            hideRelief.sharedMesh = ringRelief;
        }

        var vertices = (Vector3[])baseVertices.Clone();
        for (int i = 0; i < spots.Length; i++)
        {
            if ((rings & (1 << i)) == 0) continue;
            var centre = hideRelief.transform.InverseTransformPoint(spots[i].pos);
            for (int v = 0; v < vertices.Length; v++)
            {
                float dx = vertices[v].x - centre.x, dz = vertices[v].z - centre.z;
                if (dx * dx + dz * dz < 4f)
                    vertices[v].y += RingRelief(RingRadius(dx, dz));
            }
        }
        ringRelief.vertices = vertices;
        ringRelief.RecalculateNormals();
        ringRelief.RecalculateBounds();
        ringSpots = rings;
    }

    /// Pointing at a choice brightens its landmark (the plate lifts in the UI).
    public void Hover(int index)
    {
        if (hovered == index) return;
        hovered = index;
        Lamps();
    }

    void Lamps()
    {
        for (int i = 0; i < spots.Length; i++)
        {
            float lk = state[i];
            if (i == hovered && lk > 0) lk *= 1.35f;
            foreach (var d in spots[i].dressings)
            {
                if (!d.root.activeSelf || d.lamps == null) continue;
                float k = lk < 0 ? 1f : d.field == Field.Rime ? Mathf.Min(lk, 0.9f) : lk;
                for (int j = 0; j < d.lamps.Length; j++)
                    if (d.lamps[j]) d.lamps[j].intensity = d.power[j] * k;
            }
        }
    }

    void Compose(Vector4[] mask, Vector4[] br, Vector4[] hz, float top)
    {
        if (!compose || !hide) return;
        if (!baseRT) baseRT = Target("MarchLand_Base");
        if (!emisRT) emisRT = Target("MarchLand_Emission");
        compose.SetVectorArray(MaskId, mask);
        compose.SetVectorArray(BrId, br);
        compose.SetVectorArray(HzId, hz);
        compose.SetFloat(TopId, top);
        Graphics.Blit(null, baseRT, compose, 0);
        Graphics.Blit(null, emisRT, compose, 1);
        block ??= new MaterialPropertyBlock();
        hide.GetPropertyBlock(block);
        block.SetTexture("_BaseMap", baseRT);
        block.SetTexture("_EmissionMap", emisRT);
        hide.SetPropertyBlock(block);
    }

    RenderTexture Target(string name)
    {
        var rt = new RenderTexture(textureWidth, textureHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
        { name = name, useMipMap = true, autoGenerateMips = true, anisoLevel = 8, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        rt.Create();
        return rt;
    }

    void OnDestroy()
    {
        if (ringRelief) DestroyImmediate(ringRelief);
        if (baseRT) { baseRT.Release(); DestroyImmediate(baseRT); }
        if (emisRT) { emisRT.Release(); DestroyImmediate(emisRT); }
    }

    /// The territory nearest a point on the board (territories are compact, so nearest centre is good enough to point).
    public int Nearest(Vector3 world, float maxDistance = 3.4f)
    {
        int best = -1; float bd = maxDistance * maxDistance;
        for (int i = 0; i < spots.Length; i++)
        {
            var d = spots[i].pos - world; d.y = 0;
            if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; best = i; }
        }
        return best;
    }
}
