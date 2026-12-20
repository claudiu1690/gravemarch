using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 19 (gear, brief r19_gear.md section 5): the look families gear items point at, and the four rarity
    /// finishes. Built by GMGearLooksBuild into Resources/GMGearLooks.asset (parts, a readable base colour map per
    /// family, weapon prefabs with their measured grips). HeroBody.ApplyGear / ApplyWeapon read it.
    /// Items name a family id ("helm_C", "sword_B"); rarity (0 Worn .. 3 Ancient) and Domain change only the finish.
    public class GearLooks : ScriptableObject
    {
        [Serializable]
        public class Family
        {
            public string id, name;
            public HeroBody.Look slot;
            public List<GameObject> parts = new();        // always worn
            public List<GameObject> lordlyParts = new();  // added at Lordly and Ancient (shoulders, elbows)
            public Material material;
            public Texture2D baseMap;                     // readable copy of the Sidekick preset colour map the finish starts from
            public bool closedHelm;                       // hides the beard (it pokes through visors)
        }

        [Serializable]
        public class WeaponLook
        {
            public string id, name, kind;                 // kind: sword, axe, mace, cleaver
            public GameObject prefab;
            public Vector3 gripPos, gripEuler;            // local pose in the hero's right-hand bone
            public float length;
        }

        public List<Family> families = new();
        public List<WeaponLook> weapons = new();

        static GearLooks _i;
        public static GearLooks I { get { if (!_i) _i = Resources.Load<GearLooks>("GMGearLooks"); return _i; } }

        public Family Find(string id) => families.Find(f => f.id == id);
        public WeaponLook Weapon(string id) => weapons.Find(w => w.id == id);

        // ------------------------------------------------------------------ finishes

        public const int Worn = 0, Tempered = 1, Lordly = 2, Ancient = 3;

        /// The cloth colour of a Domain from Lordly up (brief: muted, never candy).
        public static Color DomainCloth(Domain? d) => d switch
        {
            Domain.Frost => new Color(0.44f, 0.64f, 0.80f),   // icy blue (round 19: the pale blue-grey read as steel)
            Domain.Blood => new Color(0.42f, 0.07f, 0.09f),   // dark madder
            Domain.Hex => new Color(0.25f, 0.13f, 0.31f),     // violet-black
            Domain.Bone => new Color(0.78f, 0.72f, 0.58f),    // ivory
            Domain.Iron => new Color(0.26f, 0.36f, 0.50f),    // steel blue
            Domain.Ash => new Color(0.30f, 0.23f, 0.19f),     // charcoal (its glow is the ember)
            _ => new Color(0.36f, 0.08f, 0.08f),              // no Domain: the crest's crimson, dark
        };

        /// The thin glowing trim of Ancient pieces, in the Domain colour (HDR-ish; the trim shader is additive).
        public static Color DomainGlow(Domain? d) => d switch
        {
            Domain.Frost => new Color(0.55f, 0.85f, 1.0f),
            Domain.Blood => new Color(1.0f, 0.12f, 0.10f),
            Domain.Hex => new Color(0.70f, 0.30f, 1.0f),
            Domain.Bone => new Color(1.0f, 0.92f, 0.70f),
            Domain.Iron => new Color(0.45f, 0.70f, 1.0f),
            Domain.Ash => new Color(1.0f, 0.45f, 0.15f),
            _ => new Color(1.0f, 0.22f, 0.10f),
        };

        enum Mat { Metal, Leather, Cloth, Gilt }

        /// Sorts a colour-map cell by what it paints (Sidekick maps are a shared 32 x 32 grid of flat colours).
        static Mat Classify(Color c, out float shade)
        {
            Color.RGBToHSV(c, out var h, out var s, out var v);
            shade = Mathf.Clamp(v / 0.55f, 0.45f, 1.45f);
            if (s < 0.22f || (h > 0.5f && h < 0.72f && s < 0.35f)) return Mat.Metal;        // greys and blue-grey steel
            if (h >= 0.10f && h <= 0.17f && s > 0.45f && v > 0.6f) return Mat.Gilt;          // gold trims (Knights_01); orange-browns stay leather
            if (h <= 0.12f && s > 0.2f && v <= 0.55f) return Mat.Leather;                     // browns
            if (h >= 0.92f && s > 0.2f && v <= 0.35f) return Mat.Leather;
            return Mat.Cloth;                                                                 // saturated reds, blues, purples, greens
        }

        /// A new readable 32 x 32 map: the family's base map with every cell re-finished for the rarity (and Domain from
        /// Lordly up). Worn: rusted iron, faded cloth. Tempered: clean steel, oiled leather. Lordly: Domain cloth, gilt
        /// trims (the base map's gold cells; below Lordly they are iron or steel).
        /// Ancient: blackened steel, Domain cloth, gilt (the glowing trim is a material overlay, see HeroBody).
        public static Texture2D Finish(Texture2D baseMap, int rarity, Domain? d)
        {
            var t = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = $"gear_finish_{rarity}" };
            if (!baseMap) return t;
            var px = baseMap.GetPixels();
            Color cloth = DomainCloth(d);
            for (int i = 0; i < px.Length; i++)
            {
                var o = px[i];
                var kind = Classify(o, out float k);
                float grey = o.grayscale;
                Color n;
                switch (rarity)
                {
                    case Worn:
                        n = kind switch
                        {
                            Mat.Metal => new Color(0.40f, 0.35f, 0.30f) * k,
                            Mat.Leather => new Color(0.32f, 0.24f, 0.18f) * k,
                            Mat.Gilt => new Color(0.34f, 0.30f, 0.27f) * k,          // trims: dark iron
                            _ => Color.Lerp(o, new Color(grey, grey * 0.94f, grey * 0.86f), 0.7f) * 0.8f,
                        };
                        break;
                    case Tempered:
                        n = kind switch
                        {
                            Mat.Metal => new Color(0.60f, 0.64f, 0.69f) * k,
                            Mat.Leather => new Color(0.25f, 0.15f, 0.09f) * k,
                            Mat.Gilt => new Color(0.44f, 0.46f, 0.50f) * k,          // trims: darker steel edge
                            _ => Color.Lerp(o, new Color(grey, grey, grey), 0.35f) * 0.9f,
                        };
                        break;
                    case Lordly:
                        n = kind switch
                        {
                            Mat.Metal => new Color(0.62f, 0.63f, 0.66f) * k,
                            Mat.Leather => new Color(0.20f, 0.12f, 0.08f) * k,
                            Mat.Gilt => new Color(0.62f, 0.47f, 0.22f) * Mathf.Clamp(k, 0.7f, 1.1f),   // antique gilt, not candy gold
                            _ => cloth * k,
                        };
                        break;
                    default:
                        n = kind switch
                        {
                            Mat.Metal => new Color(0.13f, 0.13f, 0.15f) * k,
                            Mat.Leather => new Color(0.12f, 0.08f, 0.06f) * k,
                            Mat.Gilt => new Color(0.55f, 0.40f, 0.17f) * Mathf.Clamp(k, 0.7f, 1.1f),
                            _ => cloth * (0.8f * k),
                        };
                        break;
                }
                n.a = 1f;
                px[i] = n;
            }
            t.SetPixels(px); t.Apply(false);
            return t;
        }

        /// B3 (setup looks, 18 Dec): a 32 x 32 copy of a shipped Sidekick colour map with every cell re-painted by what it
        /// paints (the Classify sorting above): metal, leather, cloth and gilt trims each take one colour, kept shaded by
        /// the cell's own brightness. Skin cells keep their colour. The Synty shader and material stay as shipped: the copy
        /// goes in through KnightLooks.Part.colourMapOverride (a property block). Built by SetupLooksBuild in the editor.
        /// shadeFloor lifts the darkest cells (Skeleton pieces are near-black in their own map) so a light finish stays light.
        public static Texture2D Recolour(Texture2D baseMap, Color metal, Color leather, Color cloth, Color gilt, string name, float shadeFloor = 0f)
        {
            int w = baseMap ? baseMap.width : 32, h = baseMap ? baseMap.height : 32;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
            if (!baseMap) return t;
            var px = baseMap.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                var o = px[i];
                if (IsSkin(o)) { o.a = 1f; px[i] = o; continue; }
                var kind = Classify(o, out float k);
                k = Mathf.Max(k, shadeFloor);
                Color n = kind switch
                {
                    Mat.Metal => metal * k,
                    Mat.Leather => leather * k,
                    Mat.Gilt => gilt * Mathf.Clamp(k, 0.7f, 1.1f),
                    _ => cloth * k,
                };
                px[i] = new Color(Mathf.Clamp01(n.r), Mathf.Clamp01(n.g), Mathf.Clamp01(n.b), 1f);
            }
            t.SetPixels(px); t.Apply(false);
            return t;
        }

        /// Warm mid-light tones (skin, lips) stay as shipped when a map is recoloured.
        static bool IsSkin(Color c)
        {
            Color.RGBToHSV(c, out var h, out var s, out var v);
            return h <= 0.09f && s >= 0.18f && s <= 0.65f && v >= 0.55f;
        }
    }
}
