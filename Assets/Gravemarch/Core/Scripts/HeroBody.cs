using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Gravemarch.Core
{
    /// The hero's modular Sidekick body, assembled by hand (Synty's Sidekick runtime tool is not installed): every part's
    /// SkinnedMeshRenderer is rebound by bone name onto one shared Sidekick skeleton. Starts plain (base body, no gear),
    /// shaped by HeroLook (blend shapes, head, hair, beard, skin tone, hair colour). Gear (helm, chest, arms, legs from the
    /// Fantasy Knights parts) replaces the base parts of its slot when equipped.
    /// Round 19: gear looks (ApplyGear / ClearGear / ApplyWeapon) from GearLooks families, finished per rarity and Domain.
    /// A base part is hidden when a worn piece brings a part of the same code, so a piece without hands or feet keeps
    /// the hero's own.
    public partial class HeroBody : MonoBehaviour
    {
        public enum Slot { Helm, Chest, Arms, Legs }   // round-15 Library.Gear sets (Equip); round 19 uses Look
        /// The model slots of round-19 gear (brief r19 section 5). Weapon: ApplyWeapon. Trinket: no model.
        public enum Look { Helm, Armour, Gloves, Boots }

        public static readonly Color[] SkinTones =
        {
            new Color(0.96f, 0.80f, 0.69f), new Color(0.89f, 0.69f, 0.55f), new Color(0.78f, 0.58f, 0.42f),
            new Color(0.63f, 0.44f, 0.30f), new Color(0.45f, 0.30f, 0.20f), new Color(0.30f, 0.20f, 0.14f),
        };
        public static readonly Color[] HairColours =
        {
            new Color(0.07f, 0.06f, 0.05f), new Color(0.22f, 0.13f, 0.07f), new Color(0.42f, 0.16f, 0.07f),
            new Color(0.50f, 0.32f, 0.16f), new Color(0.72f, 0.60f, 0.40f), new Color(0.55f, 0.53f, 0.50f),
        };

        public Anim anim;
        public Animator animator;
        public Transform rightHand, leftHand;
        public HeroLook look = new();
        public readonly Dictionary<Slot, Library.Gear> equipped = new();

        readonly Dictionary<string, Transform> bones = new();
        readonly Dictionary<string, SkinnedMeshRenderer> baseParts = new();     // part code -> renderer
        readonly Dictionary<Slot, List<SkinnedMeshRenderer>> gearParts = new();
        Transform partsRoot;
        Material bodyMat, clothMat; Texture2D bodyTex;
        readonly Dictionary<Library.Gear, Material> gearMats = new();
        MaterialPropertyBlock mpb; float flashUntil; bool flashing;
        readonly List<(SkinnedMeshRenderer renderer, MaterialPropertyBlock block)> beforeFlash = new();
        readonly List<CombatOverlay> flashOverlays = new();
        GameObject sword;

        static readonly Regex CodeRx = new(@"_\d\d([A-Z]{4})_", RegexOptions.Compiled);
        public static string Code(string partName) { var m = CodeRx.Match(partName); return m.Success ? m.Groups[1].Value : ""; }

        class LookState
        {
            public GearLooks.Family fam; public int rarity; public Domain? domain;
            public readonly List<SkinnedMeshRenderer> parts = new();
            public Material mat; public Texture2D finish;
        }
        readonly Dictionary<Look, LookState> looks = new();
        string weaponId;
        static readonly Dictionary<string, Material> trimMats = new();

        /// Build the plain hero from the library's skeleton. layer: 8 = Hero.
        static string MapProperty(Material m) => m.HasProperty("_ColorMap") ? "_ColorMap" : "_BaseMap";

        Material PartMaterial(Material source, string name)
        {
            var material = new Material(source ? source : Library.I.heroMaterial) { name = name };
            // Recolour writes only into a texture owned by this body.
            material.SetTexture(MapProperty(material), null);
            return material;
        }

        public static HeroBody Create(Transform parent, HeroLook look, int layer = 8, bool withSword = true)
        {
            var lib = Library.I;
            var rig = Instantiate(lib.heroSkeleton, parent);
            rig.name = "HeroBody";
            rig.transform.localPosition = Vector3.zero; rig.transform.localRotation = Quaternion.identity;
            var b = rig.AddComponent<HeroBody>();
            b.animator = rig.GetComponentInChildren<Animator>(true);
            b.anim = b.animator.GetComponent<Anim>(); if (!b.anim) b.anim = b.animator.gameObject.AddComponent<Anim>();
            b.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (!b.animator.GetComponent<HandGrip>()) b.animator.gameObject.AddComponent<HandGrip>();
            foreach (var t in rig.GetComponentsInChildren<Transform>(true)) b.bones[t.name] = t;
            b.partsRoot = new GameObject("Parts").transform;
            b.partsRoot.SetParent(rig.transform, false);
            b.rightHand = b.animator.GetBoneTransform(HumanBodyBones.RightHand);
            b.leftHand = b.animator.GetBoneTransform(HumanBodyBones.LeftHand);
            b.Apply(look);
            if (withSword) b.GiveSword(lib.sword);
            b.SetLayer(layer);
            return b;
        }

        public void SetLayer(int layer) { foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; }

        // ------------------------------------------------------------------ look

        /// Rebuilds the base parts and colours from a HeroLook. Equipped gear stays.
        public void Apply(HeroLook l)
        {
            look = Copy(l);
            var lib = Library.I;
            foreach (var r in baseParts.Values) if (r) Kill(r.gameObject);
            baseParts.Clear();
            BuildTexture();

            foreach (var p in lib.baseParts) AddBase(p.key, p.fbx);
            AddBase("HEAD", Pick(lib.heads, look.head));
            AddBase("NOSE", Pick(lib.noses, look.head * 3 + 1));
            AddBase("EARL", Pick(lib.earsL, look.head)); AddBase("EARR", Pick(lib.earsR, look.head));
            AddBase("EBRL", Pick(lib.browsL, look.hair + look.head)); AddBase("EBRR", Pick(lib.browsR, look.hair + look.head));
            AddBase("EYEL", Pick(lib.eyesL, 0)); AddBase("EYER", Pick(lib.eyesR, 0));
            AddBase("TETH", Pick(lib.teeth, 0));
            if (look.hair > 0) AddBase("HAIR", Pick(lib.hairs, look.hair - 1));
            if (look.beard > 0 && look.masculine01 > 0.3f) AddBase("FCHR", Pick(lib.beards, look.beard - 1));
            // plain clothes over the base body: each piece replaces the body part of its code
            if (lib.clothes.Count > 0 && lib.clothColorMap)
            {
                if (!clothMat) clothMat = PartMaterial(lib.clothMaterial, "hero_clothes");
                Recolour(clothMat, lib.clothColorMap);
                foreach (var c in lib.clothes)
                {
                    if (!c.fbx) continue;
                    if (baseParts.TryGetValue(c.key, out var old) && old) Kill(old.gameObject);
                    var r = Bind(c.fbx, clothMat);
                    if (r) baseParts[c.key] = r; else baseParts.Remove(c.key);
                }
            }
            RefreshVisibility();
            foreach (var g in equipped.Values) if (gearMats.TryGetValue(g, out var m)) Recolour(m, g.colorMap);
            foreach (var ls in looks.Values) if (ls.mat && ls.finish) Recolour(ls.mat, ls.finish);
            ApplyShape();
        }

        static HeroLook Copy(HeroLook l) => new() { masculine01 = l.masculine01, heavy01 = l.heavy01, muscular01 = l.muscular01, head = l.head, hair = l.hair, beard = l.beard, skinTone = l.skinTone, hairColour = l.hairColour, name = l.name };

        static GameObject Pick(List<GameObject> list, int i) => list == null || list.Count == 0 ? null : list[((i % list.Count) + list.Count) % list.Count];

        void AddBase(string code, GameObject fbx)
        {
            if (!fbx) return;
            var r = Bind(fbx, bodyMat);
            if (r) baseParts[code] = r;
        }

        /// Copies a part's skinned mesh onto our skeleton, bones matched by name.
        SkinnedMeshRenderer Bind(GameObject fbx, Material mat)
        {
            var src = fbx.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!src || !src.sharedMesh) return null;
            var go = new GameObject(fbx.name);
            go.transform.SetParent(partsRoot, false);
            go.layer = gameObject.layer;
            var r = go.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = src.sharedMesh;
            var sb = src.bones; var nb = new Transform[sb.Length];
            for (int i = 0; i < sb.Length; i++) nb[i] = sb[i] ? Ensure(sb[i]) : null;
            r.bones = nb;
            r.rootBone = src.rootBone && bones.TryGetValue(src.rootBone.name, out var rb) ? rb : (animator ? animator.GetBoneTransform(HumanBodyBones.Hips) : null);
            if (mat)
            {
                var mats = new Material[src.sharedMesh.subMeshCount];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }
            else r.sharedMaterials = src.sharedMaterials;
            r.updateWhenOffscreen = true;
            r.localBounds = new Bounds(new Vector3(0, 0.9f, 0), new Vector3(2f, 2.2f, 2f));
            return r;
        }

        /// Our skeleton's bone of that name; a bone only this part has (hair, cloth) is added under its parent
        /// with the part's own local transform, so the bind pose still matches.
        Transform Ensure(Transform src)
        {
            if (bones.TryGetValue(src.name, out var t) && t) return t;
            Transform parent = src.parent ? Ensure(src.parent) : transform;
            var go = new GameObject(src.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = src.localPosition; go.transform.localRotation = src.localRotation; go.transform.localScale = src.localScale;
            go.layer = gameObject.layer;
            bones[src.name] = go.transform;
            return go.transform;
        }

        void ApplyShape()
        {
            float fem = (1f - look.masculine01) * 100f;
            float heavy = Mathf.Max(0f, (look.heavy01 - 0.3f) / 0.7f) * 100f;
            float skinny = Mathf.Max(0f, (0.3f - look.heavy01) / 0.3f) * 100f;
            float buff = look.muscular01 * 100f;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = r.sharedMesh; if (!m) continue;
                for (int i = 0; i < m.blendShapeCount; i++)
                {
                    string n = m.GetBlendShapeName(i);
                    if (n.EndsWith("masculineFeminine")) r.SetBlendShapeWeight(i, fem);
                    else if (n.EndsWith("defaultHeavy")) r.SetBlendShapeWeight(i, heavy);
                    else if (n.EndsWith("defaultSkinny")) r.SetBlendShapeWeight(i, skinny);
                    else if (n.EndsWith("defaultBuff")) r.SetBlendShapeWeight(i, buff);
                }
            }
        }

        void BuildTexture()
        {
            var lib = Library.I;
            if (!bodyTex) { bodyTex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "hero_colours" }; }
            bodyTex.SetPixels(lib.humanColorMap.GetPixels());
            RecolourTex(bodyTex);
            bodyTex.Apply(false);
            if (!bodyMat) { bodyMat = PartMaterial(lib.heroMaterial, "hero_body"); }
            bodyMat.SetTexture(MapProperty(bodyMat), bodyTex);
        }

        void RecolourTex(Texture2D tex)
        {
            var lib = Library.I;
            var px = tex.GetPixels();
            Color skin = SkinTones[Mathf.Clamp(look.skinTone, 0, SkinTones.Length - 1)];
            Color hair = HairColours[Mathf.Clamp(look.hairColour, 0, HairColours.Length - 1)];
            Color skinRef = lib.skinCells.Count > 0 ? lib.humanColorMap.GetPixel(lib.skinCells[0].x, lib.skinCells[0].y) : Color.white;
            foreach (var c in lib.skinCells)
            {
                int i = c.y * 32 + c.x; var o = lib.humanColorMap.GetPixel(c.x, c.y);
                px[i] = new Color(skin.r * Ratio(o.r, skinRef.r), skin.g * Ratio(o.g, skinRef.g), skin.b * Ratio(o.b, skinRef.b), 1f);
            }
            foreach (var c in lib.hairCells)
            {
                int i = c.y * 32 + c.x; var o = lib.humanColorMap.GetPixel(c.x, c.y);
                float lum = Mathf.Clamp(o.grayscale / 0.35f, 0.6f, 1.4f);
                px[i] = new Color(hair.r * lum, hair.g * lum, hair.b * lum, 1f);
            }
            tex.SetPixels(px);
        }

        static float Ratio(float a, float b) => b > 0.01f ? Mathf.Clamp(a / b, 0.5f, 1.5f) : 1f;

        void Recolour(Material m, Texture2D src)
        {
            var t = m.GetTexture(MapProperty(m)) as Texture2D;
            if (!t || t == src) { t = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; }
            t.SetPixels(src.GetPixels());
            // gear can show skin (hands, chins): keep it the hero's skin
            var px = t.GetPixels(); var body = bodyTex.GetPixels();
            foreach (var c in Library.I.skinCells) { int i = c.y * 32 + c.x; px[i] = body[i]; }
            t.SetPixels(px); t.Apply(false);
            m.SetTexture(MapProperty(m), t);
        }

        // ------------------------------------------------------------------ gear

        public void Equip(Library.Gear g)
        {
            if (g == null) return;
            Unequip(g.slot);
            if (!gearMats.TryGetValue(g, out var m)) { m = PartMaterial(g.material, "gear_" + g.id); gearMats[g] = m; }
            Recolour(m, g.colorMap);
            var list = new List<SkinnedMeshRenderer>();
            foreach (var p in g.parts) { var r = Bind(p, m); if (r) list.Add(r); }
            gearParts[g.slot] = list;
            equipped[g.slot] = g;
            RefreshVisibility();
            ApplyShape();
            SetLayer(gameObject.layer);
        }

        public void Unequip(Slot s)
        {
            if (gearParts.TryGetValue(s, out var list)) foreach (var r in list) if (r) Kill(r.gameObject);
            gearParts.Remove(s); equipped.Remove(s);
            RefreshVisibility();
        }

        /// A base part shows unless a worn piece brings a part of its code; a helm hides the hair, a face piece or a
        /// closed helm the beard, a closed helm the nose.
        void RefreshVisibility()
        {
            var codes = new HashSet<string>(); bool closed = false;
            foreach (var g in equipped.Values) foreach (var p in g.parts) if (p) codes.Add(Code(p.name));
            foreach (var l in looks.Values) { foreach (var r in l.parts) if (r) codes.Add(Code(r.name)); if (l.fam.closedHelm) closed = true; }
            foreach (var part in knightParts) if (part) codes.Add(Code(part.name));
            closed |= knightClosedHelm;
            foreach (var kv in baseParts)
                if (kv.Value) kv.Value.enabled = !(codes.Contains(kv.Key) || (kv.Key == "HAIR" && codes.Contains("AHED")) || (kv.Key == "FCHR" && (codes.Contains("AFAC") || closed)) || (kv.Key == "NOSE" && closed));   // the nose pokes through visors
        }

        // ------------------------------------------------------------------ round 19: gear looks

        /// Wears a look family on a model slot with the finish of a rarity (0 Worn, 1 Tempered, 2 Lordly, 3 Ancient) and,
        /// from Lordly up, the Domain's cloth colour; Ancient adds a thin glowing trim in the Domain colour. Rebuilds the
        /// slot's parts (a few ms): meant for the map and the Armoury, between battles. False if the family is unknown.
        public bool ApplyGear(Look slot, string family, int rarity, Domain? domain = null)
        {
            var fam = GearLooks.I ? GearLooks.I.Find(family) : null;
            if (fam == null) { Debug.LogWarning("[HeroBody] unknown gear look " + family); return false; }
            if (fam.slot != slot) Debug.LogWarning($"[HeroBody] look {family} is a {fam.slot} look, worn as {slot}");
            ClearGear(slot);
            rarity = Mathf.Clamp(rarity, 0, 3);
            var st = new LookState { fam = fam, rarity = rarity, domain = domain };
            st.finish = GearLooks.Finish(fam.baseMap, rarity, domain);
            st.mat = PartMaterial(fam.material, "gear_" + family + "_" + rarity);
            Recolour(st.mat, st.finish);
            var trim = rarity >= GearLooks.Ancient ? Trim(domain, false) : null;
            foreach (var p in rarity >= GearLooks.Lordly ? fam.parts.Concat(fam.lordlyParts) : fam.parts)
            {
                var r = Bind(p, st.mat);
                if (!r) continue;
                if (trim) r.sharedMaterials = r.sharedMaterials.Append(trim).ToArray();
                st.parts.Add(r);
            }
            looks[slot] = st;
            RefreshVisibility();
            ApplyShape();
            SetLayer(gameObject.layer);
            return true;
        }

        public void ClearGear(Look slot)
        {
            if (!looks.TryGetValue(slot, out var st)) return;
            foreach (var r in st.parts) if (r) Kill(r.gameObject);
            if (st.mat) { var t = st.mat.GetTexture(MapProperty(st.mat)); if (t && t != st.finish) Kill(t); Kill(st.mat); }
            if (st.finish) Kill(st.finish);
            looks.Remove(slot);
            RefreshVisibility();
        }

        public void ClearAllGear() { foreach (var s in looks.Keys.ToList()) ClearGear(s); ResetWeapon(); }

        /// The family id worn on a slot, or null.
        public string LookOf(Look slot) => looks.TryGetValue(slot, out var st) ? st.fam.id : null;
        public string WeaponOf => weaponId;

        /// Puts a weapon look in the sword hand (its grip measured on the hero's rig); Ancient adds the edge trim in the
        /// Domain colour. False if unknown (the current weapon stays).
        public bool ApplyWeapon(string id, int rarity, Domain? domain = null)
        {
            var w = GearLooks.I ? GearLooks.I.Weapon(id) : null;
            if (w == null || !w.prefab) { Debug.LogWarning("[HeroBody] unknown weapon look " + id); return false; }
            if (sword) Kill(sword);
            sword = Instantiate(w.prefab, rightHand);
            sword.name = "Sword";
            sword.transform.localPosition = w.gripPos;
            sword.transform.localRotation = Quaternion.Euler(w.gripEuler);
            foreach (var c in sword.GetComponentsInChildren<Collider>(true)) Kill(c);
            if (rarity >= GearLooks.Ancient)
            {
                var trim = Trim(domain, true);
                if (trim) foreach (var r in sword.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterials = r.sharedMaterials.Append(trim).ToArray();
            }
            weaponId = id;
            SetLayer(gameObject.layer);
            OnWeapon?.Invoke(this, sword, rarity, domain);
            return true;
        }
        /// Round 20 (VFX ask 5): a weapon look was put in the hand (body, the weapon object, rarity, Domain). The FX lane
        /// can hang the Ancient blade trail on it here.
        public static System.Action<HeroBody, GameObject, int, Domain?> OnWeapon;

        /// Round 20 (weapon types): the held weapon's length and grip. 0 = as seated. The greatsword's blade is scaled
        /// to `length` metres about the right hand's grip, and the left hand is laid on the grip below it (TwoHandGrip).
        public void SetHeld(float length, bool twoHand)
        {
            if (!sword) return;
            if (sword == knightSword)
            {
                if (twoHand) ApplyKnightSeat();
                else if (TryGetComponent<TwoHandGrip>(out var grip)) grip.Set(null, rightHand, leftHand, animator);
                return;
            }
            if (!heldBase.HasValue || heldOf != sword) { heldOf = sword; heldBase = (sword.transform.localPosition, sword.transform.localScale); }
            var (bp, bs) = heldBase.Value;
            sword.transform.localPosition = bp; sword.transform.localScale = bs;
            if (length > 0.1f)
            {
                var b = HeldBounds(sword);
                float cur = Mathf.Max(b.size.x, b.size.y, b.size.z) * sword.transform.lossyScale.y;
                if (cur > 0.05f)
                {
                    // scale about the point of the blade's axis level with the hand, so the grip stays in the fist
                    float yh = sword.transform.InverseTransformPoint(rightHand.position).y;
                    Vector3 w = sword.transform.TransformPoint(new Vector3(0, yh, 0));
                    sword.transform.localScale = bs * (length / cur);
                    sword.transform.position += w - sword.transform.TransformPoint(new Vector3(0, yh, 0));
                }
            }
            var g = GetComponent<TwoHandGrip>();
            if (!g && twoHand) g = gameObject.AddComponent<TwoHandGrip>();
            if (g) g.Set(twoHand ? sword.transform : null, rightHand, leftHand, animator);
        }
        GameObject heldOf; (Vector3, Vector3)? heldBase;
        public GameObject Held => sword;
        static Bounds HeldBounds(GameObject g)
        {
            var b = new Bounds(); bool first = true;
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh)
                {
                    var m = g.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    var mb = mf.sharedMesh.bounds;
                    var c = m.MultiplyPoint3x4(mb.center);
                    if (first) { b = new Bounds(c, Vector3.zero); first = false; }
                    foreach (var sx in new[] { -1f, 1f }) foreach (var sy in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                        b.Encapsulate(m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3(sx, sy, sz))));
                }
            return b;
        }

        /// Back to the plain starting sword.
        public void ResetWeapon() { GiveSword(Library.I.sword); weaponId = null; SetLayer(gameObject.layer); }

        /// The VFX lane's edge trim (Gravemarch/FX/Trim) recoloured to the Domain: full on weapons, soft and tight on
        /// armour (the full trim on whole plates turns the hero into a glowing silhouette; survey, round 19).
        static Material Trim(Domain? d, bool weapon)
        {
            string key = (d?.ToString() ?? "none") + (weapon ? "_w" : "_a");
            if (trimMats.TryGetValue(key, out var m) && m) return m;
            var src = Gravemarch.FX.GMFxDrive.TrimMaterial("champion");
            if (!src) return null;
            m = new Material(src) { name = "gear_trim_" + key, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetColor("_Color", GearLooks.DomainGlow(d) * (weapon ? 1.2f : 1f));
            m.SetFloat("_Intensity", weapon ? 1f : 0.3f);
            m.SetFloat("_Power", weapon ? 3f : 6f);
            m.SetFloat("_Pulse", weapon ? 0.35f : 0.2f);
            trimMats[key] = m;
            return m;
        }

        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        public int PartCount => partsRoot ? partsRoot.childCount : 0;

        // ------------------------------------------------------------------ weapon and feedback

        public void GiveSword(GameObject prefab)
        {
            if (sword) Kill(sword);
            if (!prefab) return;
            Transform mount = rightHand;
            sword = Instantiate(prefab, mount);
            sword.name = "Sword";
            sword.transform.localPosition = Library.I.swordGripPos;
            sword.transform.localRotation = Quaternion.Euler(Library.I.swordGripEuler);
            foreach (var c in sword.GetComponentsInChildren<Collider>(true)) Kill(c);
        }

        public void Flash() { flashUntil = Time.time + 0.09f; }

        void LateUpdate()
        {
            bool want = Time.time < flashUntil;
            if (want == flashing) return;
            flashing = want;
            mpb ??= new MaterialPropertyBlock();
            if (want)
            {
                foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var slots = r.sharedMaterials;
                    if (r.enabled && slots.Length > 0 && slots[0] && slots[0].HasProperty("_ColorMap") && Library.I.combatOverlay)
                    {
                        var overlay = CombatOverlay.For(r);
                        overlay.Begin(r, slots);
                        var red = new Color(.9f, .08f, .04f);
                        if (QualitySettings.activeColorSpace == ColorSpace.Linear) red = red.linear;
                        for (int i = 0; i < r.sharedMesh.subMeshCount; ++i) overlay.Paint(i, null, red);
                        flashOverlays.Add(overlay);
                        continue;
                    }
                    r.GetPropertyBlock(mpb);
                    MaterialPropertyBlock previous = null;
                    if (!mpb.isEmpty)
                    {
                        previous = new MaterialPropertyBlock();
                        r.GetPropertyBlock(previous);
                    }
                    beforeFlash.Add((r, previous));
                    mpb.SetColor("_EmissionColor", new Color(0.9f, 0.08f, 0.04f));
                    r.SetPropertyBlock(mpb);
                }
            }
            else
            {
                foreach (var (renderer, previous) in beforeFlash)
                    if (renderer) renderer.SetPropertyBlock(previous);
                beforeFlash.Clear();
                foreach (var overlay in flashOverlays) if (overlay) overlay.Stop();
                flashOverlays.Clear();
            }
        }
    }
}
