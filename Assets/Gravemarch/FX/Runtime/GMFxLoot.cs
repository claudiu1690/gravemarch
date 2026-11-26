using System;
using System.Collections.Generic;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 21 (owner: "the chest needs to open with an effect, the item drops down and it will automatically be picked up
    /// by the player so the player knows he looted something. after that, the chest needs to fade out.").
    /// The Warden's chest as one call: Loot(...) plays the whole sequence and calls back when the item reaches the hero.
    /// The pieces (Open, Drop, Pickup, Fade) are public too. Pooled prefabs (FxPool, keys below) for every effect; the item
    /// itself and the timing are run by one small driver object this class creates (FxPool strips scripts from effects).
    ///
    /// Timeline of Loot() (seconds from the call):
    ///   0.00 chest_open: the chest (part of the effect: do not also play Core's "chest" prop) stands closed
    ///   0.12 the lid bursts open: flash, dust, light spills up in the rarity colour (Ancient adds crimson fire)
    ///   0.35 the item rises out of the chest, arcs toward the hero, lands at 1.10 (loot_land: a small impact)
    ///   1.10 loot_beam: a vertical rarity beam with a glint over the item, until the pickup
    ///   1.75 the item streaks to the hero (homing, 0.28 s), loot_pickup bursts at his chest: onPickedUp() is called then
    ///   2.30 chest_fade: the chest dissolves from the top down with a burning edge in the rarity colour, gone at 3.75
    public static class GMFxLoot
    {
        public const float LidAt = 0.12f, RiseAt = 0.35f, LandAt = 1.10f, PickupAt = 1.75f, StreakTime = 0.28f, FadeAt = 2.30f, FadeTime = 1.45f;

        /// Editor previews (GMFxR21Preview): spawn / stop through the preview instead of FxPool. Null in the game.
        public static Func<string, Vector3, Quaternion, float, GameObject> PlayOverride;
        public static Action<GameObject> StopOverride;
        /// The clock the timeline runs on; the driver advances it with Time.deltaTime (the preview with its own step).
        public static float Now { get; private set; }

        // ------------------------------------------------------------------ colours

        /// The rarity colours (0 Worn, 1 Tempered, 2 Lordly, 3 Ancient), from the swing finishes, a little brighter for light.
        public static void Colours(int rarity, Domain? domain, out Color edge, out Color mid, out Color core)
        {
            var f = (Gravemarch.FX.Finish)Mathf.Clamp(rarity, 0, 3);
            GMFxSwing.Palette(f, GMFxWeaponHook.DomainTrail(domain), out edge, out mid, out core, out _);
            if (f == Gravemarch.FX.Finish.Ancient) { var g = GearLooks.DomainGlow(domain).linear; core = Color.Lerp(core, g, 0.35f) * 1.2f; core.a = 1; }
            mid *= 1.35f; core *= 1.5f; mid.a = core.a = edge.a = 1;
        }

        static MaterialPropertyBlock mpb;
        static readonly int IdEdge = Shader.PropertyToID("_ColorEdge"), IdMid = Shader.PropertyToID("_ColorMid"), IdCore = Shader.PropertyToID("_ColorCore");

        /// Colours every "fin_*" part; shows "ancient_*" parts only at Ancient (the crimson fire).
        static void Tint(GameObject go, int rarity, Domain? domain)
        {
            if (!go) return;
            mpb ??= new MaterialPropertyBlock();
            Colours(rarity, domain, out var edge, out var mid, out var core);
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("ancient_")) t.gameObject.SetActive(rarity >= 3);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith("fin_")) continue;
                mpb.Clear(); mpb.SetColor(IdEdge, edge); mpb.SetColor(IdMid, mid); mpb.SetColor(IdCore, core);
                r.SetPropertyBlock(mpb);
            }
            // re-play: a child just re-activated must restart with its siblings
            foreach (var p in go.GetComponentsInChildren<ParticleSystem>(false)) if (!p.isPlaying) { p.Clear(true); p.Play(true); }
        }

        static void Kill(GameObject g) { if (!g) return; if (Application.isPlaying) UnityEngine.Object.Destroy(g); else UnityEngine.Object.DestroyImmediate(g); }

        static GameObject Play(string key, Vector3 pos, Quaternion rot, float life, float scale = 1f)
        {
            var go = PlayOverride != null ? PlayOverride(key, pos, rot, life) : FxPool.Play(key, pos, rot, 1f, life);
            if (go) go.transform.localScale = Vector3.one * scale;   // FxPool plays Sigil prefabs at scale 1: the size is set here
            return go;
        }

        /// The size the chest and its effects are drawn at for a camera zoom (CameraRig.Zoom01): 1 close in, 1.4 from the
        /// war-table zoom (above 0.6), ramping between 0.5 and 0.7, so the chest still reads in a crowd from far out.
        public static float ScaleForZoom(float zoom01) => Mathf.Lerp(1f, 1.4f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.7f, zoom01)));
        static float AutoScale(float scale) => scale > 0f ? scale : CameraRig.I ? ScaleForZoom(CameraRig.I.Zoom01) : 1f;
        static void Stop(GameObject go) { if (!go) return; if (StopOverride != null) StopOverride(go); else FxPool.Stop(go, 0f); }

        // ------------------------------------------------------------------ the pieces

        /// The chest, closed, at `pos` (ground), front (+Z) along `rot`; the lid bursts open at 0.12 s. Held until Fade.
        /// `scale` <= 0: from the camera's zoom (ScaleForZoom).
        public static GameObject Open(Vector3 pos, Quaternion rot, int rarity, Domain? domain, float scale = -1f)
        {
            var go = Play("chest_open", pos, rot, 120f, AutoScale(scale)); Tint(go, rarity, domain); return go;
        }

        /// The chest dissolves (stop the held chest_open and play chest_fade in its place, same pose).
        public static void Fade(GameObject openFx, int rarity, Domain? domain)
        {
            if (!openFx) return;
            var t = openFx.transform; Vector3 p = t.position; Quaternion r = t.rotation; float sc = t.localScale.x;
            Stop(openFx);
            Tint(Play("chest_fade", p, r, FadeTime + 0.4f, sc), rarity, domain);
        }

        class Drop
        {
            public GameObject item, beam; public Transform hero; public Vector3 from, land, landEuler; public float t0, tLand, tPick = -1f;
            public int rarity; public Domain? domain; public Action onPickedUp; public bool landed, picked; public GameObject chest; public float tFade = -1f;
            public Vector3 pickFrom; public float scale = 1f, fx = 1f; public bool granted;
        }
        static readonly List<Drop> drops = new();

        /// The whole sequence (see the class comment). `itemModel`: a prefab to show (a weapon look's prefab, or any prop);
        /// null shows the default loot bundle (library key loot_item_default). `land`: where the item lands (default: 1.6 m
        /// from the chest toward the hero). `onPickedUp` runs when the item reaches the hero (grant it there).
        /// `scale`: the size of the chest, beam and bursts (the item keeps its own size x the same factor); <= 0 (the default)
        /// takes it from the camera's zoom: 1.4 from the war-table zoom (round 21, Core B's clips: the chest read small and dark).
        public static void Loot(Vector3 chestPos, Quaternion chestRot, Transform hero, int rarity, Domain? domain, GameObject itemModel = null, Vector3? land = null, Action onPickedUp = null, float scale = -1f)
        {
            EnsureDriver();
            scale = AutoScale(scale);
            var chest = Open(chestPos, chestRot, rarity, domain, scale);
            Vector3 toHero = hero ? hero.position - chestPos : chestRot * Vector3.forward; toHero.y = 0;
            if (toHero.sqrMagnitude < 0.01f) toHero = chestRot * Vector3.forward;
            var d = StartDrop(chestPos, land ?? chestPos + toHero.normalized * (1.6f * scale), hero, rarity, domain, itemModel, onPickedUp, RiseAt, scale);
            d.chest = chest; d.tPick = d.t0 + (PickupAt - RiseAt); d.tFade = d.t0 + (FadeAt - RiseAt);
        }

        /// Only the item: rises from `chestPos` after `delay`, lands at `land` with a beam. Call Pickup to send it to the hero
        /// (or pass pickupAfter >= 0 to pick it up automatically that many seconds after landing).
        public static void DropItem(Vector3 chestPos, Vector3 land, Transform hero, int rarity, Domain? domain, GameObject itemModel = null, Action onPickedUp = null, float delay = 0f, float pickupAfter = 0.65f)
        {
            EnsureDriver();
            var d = StartDrop(chestPos, land, hero, rarity, domain, itemModel, onPickedUp, delay, AutoScale(-1f));
            if (pickupAfter >= 0f) d.tPick = d.tLand + pickupAfter;
        }

        /// Sends every landed item to its hero now.
        public static void Pickup() { foreach (var d in drops) if (!d.picked) d.tPick = Mathf.Min(d.tPick < 0 ? 1e9f : d.tPick, Mathf.Max(Now, d.tLand)); }

        static Drop StartDrop(Vector3 chestPos, Vector3 land, Transform hero, int rarity, Domain? domain, GameObject itemModel, Action onPickedUp, float delay, float fx)
        {
            var d = new Drop { from = chestPos + Vector3.up * (0.55f * fx), land = land, hero = hero, rarity = rarity, domain = domain, onPickedUp = onPickedUp, fx = fx };
            d.t0 = Now + delay; d.tLand = d.t0 + (LandAt - RiseAt);
            var model = itemModel ? itemModel : Library.Fx("loot_item_default");
            if (model)
            {
                // a holder at the item's centre, so it turns about its middle (Sidekick gear parts sit at body height in the file)
                d.item = new GameObject("[LootItem]");
                var inner = UnityEngine.Object.Instantiate(model, d.item.transform);
                foreach (var mb in inner.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(mb);
                foreach (var c in inner.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
                foreach (var ps in inner.GetComponentsInChildren<ParticleSystem>(true)) UnityEngine.Object.DestroyImmediate(ps.gameObject);
                foreach (var r in inner.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // fit the longest side to 0.75 m (a sword lies as long as a forearm; a helm stays helm-sized)
                var rs = inner.GetComponentsInChildren<Renderer>(true);
                if (rs.Length > 0)
                {
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    inner.transform.position -= b.center;
                    float m = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    if (m > 0.01f) d.scale = Mathf.Clamp(0.75f / m, 0.2f, 3f) * fx;
                }
                d.item.transform.localScale = Vector3.one * d.scale;
                d.item.SetActive(false);
            }
            Vector3 fl = land - chestPos; fl.y = 0;
            d.landEuler = new Vector3(90f, Quaternion.LookRotation(fl.sqrMagnitude > 0.01f ? fl : Vector3.forward).eulerAngles.y + 70f, 0f);
            drops.Add(d);
            return d;
        }

        // ------------------------------------------------------------------ the driver

        static GameObject driver;
        static void EnsureDriver()
        {
            if (PlayOverride != null || driver) return;
            driver = new GameObject("[GMFxLoot]"); driver.AddComponent<GMFxLootDriver>();
        }

        /// Advances the timeline (the driver calls it every frame; the preview calls it per step).
        public static void Tick(float dt)
        {
            Now += dt;
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                if (d.item && Now >= d.t0 && !d.picked)
                {
                    d.item.SetActive(true);
                    float k = Mathf.Clamp01((Now - d.t0) / (d.tLand - d.t0));
                    // rise straight up out of the chest for the first third, then arc down onto the ground
                    float up = 1.25f * d.fx, rise = 0.3f;
                    Vector3 p;
                    if (k < rise) { float a = k / rise; p = d.from + Vector3.up * up * (1f - (1f - a) * (1f - a)); }
                    else
                    {
                        float a = (k - rise) / (1f - rise);
                        Vector3 top = d.from + Vector3.up * up, end = d.land + Vector3.up * 0.06f;
                        p = Vector3.Lerp(top, end, a) + Vector3.up * (0.35f * Mathf.Sin(a * Mathf.PI) * (1f - a));
                        p.y = Mathf.Lerp(top.y, end.y, a * a) + 0.35f * Mathf.Sin(a * Mathf.PI) * (1f - a);
                    }
                    d.item.transform.position = p;
                    var spin = Quaternion.Euler(0f, k * 300f, 0f) * Quaternion.Euler(Mathf.Lerp(0f, 90f, Mathf.SmoothStep(0, 1, k)), 0f, 0f);
                    d.item.transform.rotation = k >= 1f ? Quaternion.Euler(d.landEuler) : spin;
                }
                if (!d.landed && Now >= d.tLand)
                {
                    d.landed = true;
                    Tint(Play("loot_land", d.land, Quaternion.identity, 1.2f, d.fx), d.rarity, d.domain);
                    d.beam = Play("loot_beam", d.land, Quaternion.identity, 120f, d.fx); Tint(d.beam, d.rarity, d.domain);
                }
                if (!d.picked && d.tPick >= 0f && Now >= d.tPick && d.landed)
                {
                    d.picked = true; d.pickFrom = d.item ? d.item.transform.position : d.land;
                    Stop(d.beam); d.beam = null;
                    var st = Play("loot_streak", d.pickFrom, Quaternion.identity, StreakTime + 0.6f, d.fx); Tint(st, d.rarity, d.domain);
                    d.beam = st;   // reused as the streak handle
                }
                if (d.picked)
                {
                    float k = Mathf.Clamp01((Now - d.tPick) / StreakTime);
                    Vector3 target = d.hero ? d.hero.position + Vector3.up * 1.2f : d.land + Vector3.up * 1.2f;
                    Vector3 p = Vector3.Lerp(d.pickFrom, target, k * k) + Vector3.up * (0.6f * Mathf.Sin(k * Mathf.PI));
                    if (d.item) { d.item.transform.position = p; d.item.transform.localScale = Vector3.one * d.scale * Mathf.Lerp(1f, 0.35f, k); }
                    if (d.beam) d.beam.transform.position = p;
                    // (Core B: the grant must not depend on an item model existing)
                    if (k >= 1f && !d.granted)
                    {
                        d.granted = true;
                        Kill(d.item); d.item = null;
                        Tint(Play("loot_pickup", target, Quaternion.identity, 1.6f, d.fx), d.rarity, d.domain);
                        d.onPickedUp?.Invoke();
                    }
                }
                if (d.chest && d.tFade >= 0f && Now >= d.tFade) { Fade(d.chest, d.rarity, d.domain); d.chest = null; }
                if (d.granted && !d.chest) drops.RemoveAt(i);
            }
        }

        /// Drops everything (scene change).
        public static void Clear()
        {
            foreach (var d in drops) if (d.item) Kill(d.item);
            drops.Clear();
        }
    }

    /// Runs GMFxLoot's timeline; one per scene, created on the first Loot / DropItem call.
    public class GMFxLootDriver : MonoBehaviour
    {
        void Update() => GMFxLoot.Tick(Time.deltaTime);
        void OnDestroy() => GMFxLoot.Clear();
    }
}
