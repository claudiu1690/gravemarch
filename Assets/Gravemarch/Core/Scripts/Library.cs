using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Every asset Core needs at runtime, gathered by the editor step GMCoreBuild.Generate into
    /// Assets/Gravemarch/Core/Resources/GMCoreLibrary.asset (so nothing is looked up by path in the player).
    public class Library : ScriptableObject
    {
        [Serializable] public class ClipEntry
        {
            public string key; public AnimationClip clip; public float hit = -1f, strikeEnd = -1f, naturalSpeed;
            public float slashRoll;    // roll (degrees) of the swing at its hit frame, in the character's facing plane: orients the slash FX
            // round 21 (owner: "a stab with a slash effect"): the sword hand's travel round the hit frame, measured at build
            public float sideways;     // metres, + = toward the character's right (the blade sweeps right), - = left
            public bool stab;          // the hand travels forward far more than sideways or down: a thrust, drawn as a line
        }
        [Serializable] public class Named { public string key; public GameObject prefab; }
        [Serializable] public class IconRef { public string key; public Sprite sprite; }
        [Serializable] public class Part { public string key; public GameObject fbx; }

        /// A ready-to-spawn enemy model: our wrapper prefab (materials fixed, facing corrected, weapon attached).
        [Serializable] public class Model
        {
            public string key; public GameObject prefab; public float height = 1.8f; public float yawFix;
            // Geometry-derived grip in prop space for the player animation audit (the hand bone is the wrist).
            public bool hasGripSeat;
            public Vector3 weaponGripLocal, handGripLocal;
            public GripSurface[] previewFist;
            public Vector3 gripStart, gripEnd;
            public bool staffGrip;
            public Material normal, tell, flash, fade, frost;   // the first texture's set
            public List<Material> normals = new(), tells = new(), flashes = new(), fades = new(), frosts = new();   // one per texture
            public int[] smrSet = new int[0];                   // per SkinnedMeshRenderer (prefab order): which set
            // Keep the legacy normal lookup for tools and older libraries. Runtime cues use the renderer's slots.
            public static void RecordPackSlots(Model model, GameObject body)
            {
                var renderers = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                model.normals.Clear();
                model.smrSet = new int[renderers.Length];
                for (int i = 0; i < renderers.Length; i++)
                {
                    var renderer = renderers[i];
                    foreach (var material in renderer.sharedMaterials)
                        if (material && !model.normals.Contains(material)) model.normals.Add(material);
                    model.smrSet[i] = Mathf.Max(0, model.normals.IndexOf(renderer.sharedMaterial));
                }
                model.normal = model.normals.Count > 0 ? model.normals[0] : null;
            }

            public Material Pick(int which, int smr, int slotSet = -1)
            {
                var list = which == 0 ? normals : which == 1 ? tells : which == 2 ? flashes : which == 4 ? frosts : fades;
                int i = slotSet >= 0 ? slotSet : smr < smrSet.Length ? smrSet[smr] : 0;
                if (which == 4 && list.Count == 0) list = normals;   // libraries built before round 6
                return list.Count > i ? list[i] : (which == 0 ? normal : which == 1 ? tell : which == 2 ? flash : which == 4 ? (frost ? frost : normal) : fade);
            }
        }

        // Vertex topology only. The proof player skins these faces in the exact pose it captures.
        [Serializable] public class GripSurface
        {
            public string rendererPath;
            public Mesh mesh;
            public int[] triangles;
            public bool left;
            public Vector3[] vertices;
            public Matrix4x4[] bindposes;
            public int[] influences;
            public Vector4[] weights;
        }

        /// One gear piece for the hero (Fantasy Knights parts for one slot) and the colour map it needs.
        [Serializable] public class Gear { public string id, name; public HeroBody.Slot slot; public List<GameObject> parts = new(); public Texture2D colorMap; public Material material; }

        public List<ClipEntry> clips = new();
        public List<Model> models = new();
        public List<Named> fx = new();
        public Material frostSkin;                 // round 7: FX/Materials/FrostSkin_Sigil.mat, overlaid on frozen enemies
        public static Material FrostSkin => I ? I.frostSkin : null;
        public List<IconRef> icons = new();
        public List<Gear> gear = new();
        public List<string> sceneNames = new();
        [Header("March ward")]
        public Material wardCurtain, wardGlyph;    // legacy particle shaders (additive / alpha blended), as Synty FX use
        public List<Texture2D> wardGlyphs = new(); // rune glyphs from the Synty Dark Fantasy HUD icons     // World's scenes found at build time (Battle_*, Conquest_*)

        [Header("Hero (Sidekick)")]
        public GameObject heroSkeleton;           // a Sidekick preset whose bones every part is rebound onto
        public Material heroMaterial, clothMaterial, combatOverlay;
        public Texture2D humanColorMap;           // readable copy of a HumanSpecies colour map
        public List<Part> baseParts = new();      // key = part type code (TORS, HIPS, ...) for the fixed body parts
        public List<GameObject> heads = new(), hairs = new(), beards = new(), browsL = new(), browsR = new(), noses = new(), earsL = new(), earsR = new(), eyesL = new(), eyesR = new(), teeth = new();
        public List<Vector2Int> skinCells = new(), hairCells = new();
        [Header("Plain clothes (owner 2026-11-17: not naked; no armour until equipped)")]
        public List<Part> clothes = new();        // key = the base part code each piece replaces (TORS, HIPS, LEGL, FOTL...)
        public Texture2D clothColorMap;           // the pack's colour map with the clothes' cells recoloured to muted cloth
        public GameObject sword;                  // the plain starting sword
        public GameObject enemySword;
        public Vector3 swordGripPos; public Vector3 swordGripEuler;

        static Library _i;
        public static Library I
        {
            get
            {
                if (!_i) _i = Resources.Load<Library>("GMCoreLibrary");
                return _i;
            }
        }

        Dictionary<string, ClipEntry> clipMap; Dictionary<string, GameObject> fxMap; Dictionary<string, Sprite> iconMap; Dictionary<string, Model> modelMap;

        public static ClipEntry Clip(string key)
        {
            var l = I; if (!l) return null;
            if (l.clipMap == null) { l.clipMap = new(); foreach (var c in l.clips) l.clipMap[c.key] = c; }
            return l.clipMap.TryGetValue(key, out var e) ? e : null;
        }
        // The build processor includes these five FBX takes on Boot's transient registration component.
        // Merge into the same runtime lookup used by every enemy gesture, without editing the generated asset.
        public static void RegisterOpeningClips(AnimationClip[] takes)
        {
            var lib = I;
            if (!lib || takes == null) return;
            Clip("e_idle"); // initialise the library map before extending it
            foreach (var take in takes)
                if (take) lib.clipMap[take.name] = new ClipEntry { key = take.name, clip = take };
        }

        public static AnimationClip AnimClip(string key) => Clip(key)?.clip;

        public static GameObject Fx(string key)
        {
            var l = I; if (!l) return null;
            if (l.fxMap == null) { l.fxMap = new(); foreach (var c in l.fx) l.fxMap[c.key] = c.prefab; }
            return l.fxMap.TryGetValue(key, out var e) ? e : null;
        }

        #if UNITY_EDITOR
        public void InvalidateIconCache() => iconMap = null;
        #endif

        public static Sprite Icon(string key)
        {
            var l = I; if (!l) return null;
            if (l.iconMap == null) { l.iconMap = new(); foreach (var c in l.icons) l.iconMap[c.key] = c.sprite; }
            return l.iconMap.TryGetValue(key, out var e) ? e : null;
        }

        public static Model GetModel(string key)
        {
            var l = I; if (!l) return null;
            if (l.modelMap == null) { l.modelMap = new(); foreach (var c in l.models) l.modelMap[c.key] = c; }
            return l.modelMap.TryGetValue(key, out var e) ? e : null;
        }
    }
}
