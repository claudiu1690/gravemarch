using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 20 (brief r19_weapon_types, sections 1, 4, 5): the hero's swing effects per weapon type, in one place.
    /// Core calls Swing once per swing on the hit frame, Hit for each struck foe (the nearest 6), Ring for the mace's ground
    /// ring and BleedTick on each Bleed tick. Shapes are fixed per type; the finish (rarity) only recolours them, through a
    /// property block on the parts named "fin_*" (FxPool strips scripts and ignores tints for these prefabs).
    /// Every shape is drawn at the true hit numbers: reach = the arc's outer radius, arcDeg = its angle.
    public enum SwingType { Sword, Axe, Mace, Greatsword }
    public enum SwingMove { Light, Finisher, Heavy, Cleave }
    public enum Finish { Worn, Tempered, Lordly, Ancient }

    public static class GMFxSwing
    {
        /// Chest height of the arcs (the round-17 rule: arcs above the crowd, rings on the ground).
        public const float ArcHeight = 1.05f, AxeHeight = 0.9f;

        static MaterialPropertyBlock mpb;
        static readonly int IdEdge = Shader.PropertyToID("_ColorEdge"), IdMid = Shader.PropertyToID("_ColorMid"), IdCore = Shader.PropertyToID("_ColorCore"),
            IdAlpha = Shader.PropertyToID("_Alpha"), IdArc = Shader.PropertyToID("_ArcDeg"), IdDir = Shader.PropertyToID("_Dir");

        /// The finish palette: (dark edge, body, bright rim) in linear HDR, and an opacity.
        public static void Palette(Finish f, Color domain, out Color edge, out Color mid, out Color core, out float alpha)
        {
            Color E(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
            switch (f)
            {
                case Finish.Worn: edge = E("2A2826"); mid = E("8E897F"); core = E("C4BDB0"); alpha = 0.75f; break;   // round 22: 0.65 vanished in the player         // dull grey, thinner light (0.5 vanished in the shots)
                case Finish.Lordly: edge = E("33240E"); mid = E("9AA3AD"); core = E("F2B24A") * 1.35f; alpha = 0.9f; break;  // steel, ember-gold rim
                case Finish.Ancient:                                                                                    // the Domain colour darkened, pale rim
                    edge = domain * 0.22f; edge.a = 1; mid = domain * 0.62f; mid.a = 1; core = Color.Lerp(domain, Color.white, 0.62f) * 1.3f; core.a = 1; alpha = 0.95f; break;
                default: edge = E("2B3036"); mid = E("98A3AE"); core = E("EEF2F6") * 1.25f; alpha = 0.9f; break;          // Tempered: clean steel
            }
            edge = edge.linear; mid = mid.linear; core = core.linear;
        }

        static void Finishing(GameObject go, Finish f, Color domain, float arcDeg = -1f, float dir = 1f)
        {
            if (!go) return;
            mpb ??= new MaterialPropertyBlock();
            Palette(f, domain, out var edge, out var mid, out var core, out float alpha);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                bool fin = r.name.StartsWith("fin_"), arc = r.name.StartsWith("fin_arc");
                if (!fin) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(IdEdge, edge); mpb.SetColor(IdMid, mid); mpb.SetColor(IdCore, core); mpb.SetFloat(IdAlpha, alpha);
                if (arc) { mpb.SetFloat(IdArc, arcDeg > 0 ? arcDeg : 130f); mpb.SetFloat(IdDir, dir >= 0 ? 1f : -1f); }
                r.SetPropertyBlock(mpb);
            }
        }

        /// Editor previews only (GMFxR20Preview): spawn through the preview instead of FxPool. Null in the game.
        public static System.Func<string, Vector3, Quaternion, float, GameObject> PlayOverride;

        static GameObject Play(string key, Vector3 pos, Quaternion rot, float scale, float life)
        {
            var go = PlayOverride != null ? PlayOverride(key, pos, rot, life) : FxPool.Play(key, pos, rot, 1f, life);
            if (go) go.transform.localScale = Vector3.one * scale;   // FxPool plays Sigil prefabs at scale 1: the drive sets the reach
            return go;
        }

        /// The swing, once, on the hit frame. `aim` = the swing's facing; `reach` and `arcDeg` = the resolve numbers (with gear);
        /// `dir` = +1 when the blade travels toward the hero's right, -1 toward his left (the combo alternates);
        /// `roll` = tilt of the arc (degrees, clamped to +-30 so it still reads from above); `impact` = where a mace blow lands
        /// (default: reach x 0.75 in front). Returns the main effect (null if the library lacks it).
        public static GameObject Swing(SwingType t, SwingMove m, Finish f, Color domain, Vector3 heroPos, Vector3 aim, float reach, float arcDeg, int dir = 1, float roll = 0f, Vector3? impact = null, Transform hero = null)
        {
            aim.y = 0; if (aim.sqrMagnitude < 1e-4f) aim = Vector3.forward; aim.Normalize();
            var look = Quaternion.LookRotation(aim);
            // round 22 (owner, round-21 player: "what happened to the slash VFX??"): the arcs are flat bands, drawn for the
            // war-table camera (pitch 50). From the third-person camera (pitch 14) a flat band is seen edge-on and reads as a
            // thin line. The band's plane now leans toward the camera by as much as the view is low (none at pitch 50+,
            // 38 degrees at pitch 14), so it faces the player at every zoom.
            var facing = Facing(heroPos, out float lean, out Vector3 away);
            var tilt = facing * look * Quaternion.Euler(0, 0, Mathf.Clamp(roll, -30f, 30f));
            // round 23 (owner: "in close third person the slash effects sit too high"): the arc is seated at the blade's real height
            // on the hit frame (the held weapon's centre; the old fixed 1.05 m / 0.9 m when there is no hero), and the lean no
            // longer lifts it: the plane leans about the arc's front, so the part in front of the hero stays at the blade.
            float blade = BladeHeight(hero, t == SwingType.Axe ? AxeHeight : ArcHeight);
            float band = t == SwingType.Sword ? 0.93f : t == SwingType.Axe ? 0.78f : 0.75f;   // the band's middle radius (x reach)
            float front = Mathf.Max(0f, Vector3.Dot(aim, away));                             // 1 when the camera looks along the aim
            float arcY = blade - band * reach * Mathf.Sin(lean * Mathf.Deg2Rad) * front;
            GameObject go = null;
            switch (t)
            {
                case SwingType.Sword:
                    if (m == SwingMove.Heavy) { go = Play("swing_sword_thrust", heroPos + Vector3.up * blade, look, reach / 3.4f, 0.5f); Finishing(go, f, domain); }
                    else { go = Play("swing_sword", heroPos + Vector3.up * arcY, tilt, reach, 0.45f); Finishing(go, f, domain, arcDeg, dir); }
                    break;
                case SwingType.Axe:
                    if (m == SwingMove.Finisher || m == SwingMove.Heavy)
                    { go = Play("swing_axe_chop", heroPos, look, reach / 2.6f, 0.9f); Finishing(go, f, domain, arcDeg, -1f); }   // the wedge falls from overhead
                    else { go = Play("swing_axe", heroPos + Vector3.up * arcY, tilt, reach, 0.6f); Finishing(go, f, domain, arcDeg, dir); }
                    break;
                case SwingType.Mace:
                    {
                        if (m == SwingMove.Cleave) { go = Ring(f, domain, heroPos, reach); break; }
                        Vector3 at = impact ?? heroPos + aim * reach * 0.75f;
                        // round 24 (owner notes 7 and 8): no drop before the blow; the cross and backhand blows are not ground blows
                        // (a blunt burst at chest height); the smash and the slam wait for the head to reach the ground (GMFxBlade)
                        if (m == SwingMove.Light || !hero) { go = Play("mace_blunt", at + Vector3.up * blade, look, 1f, 0.6f); Finishing(go, f, domain); }
                        else GMFxBlade.WatchMaceImpact(hero, f, domain, 0f, at);
                    }
                    break;
                case SwingType.Greatsword:
                    // round 24 (owner note 2): the arc follows the blade's real path round the hit frame; the fixed arc only as a fallback
                    if (!GMFxBlade.GreatswordTrail(hero, f, domain)) { go = Play("swing_greatsword", heroPos + Vector3.up * arcY, tilt, reach, 1.0f); Finishing(go, f, domain, arcDeg, dir); }
                    if (m == SwingMove.Heavy) { var w = Play("gs_dust_wave", heroPos, look, reach, 1.4f); Finishing(w, f, domain); }
                    break;
            }
            return go;
        }

        /// The view the arcs lean toward: set by editor previews; in the game the battle camera (GM.cam, else Camera.main).
        public static Camera ViewOverride;
        static Camera View => ViewOverride ? ViewOverride : GM.I && GM.I.cam ? GM.I.cam : Camera.main;

        /// How far an arc leans toward the camera for a camera pitch (degrees): 0 from 50 up, 38 at 14 (third person), 48 at 0.
        public static float LeanFor(float pitchDeg) => Mathf.Clamp(52f - pitchDeg, 0f, 48f) * 0.8f;   // round 23: 30 at pitch 14 (was 38)

        /// The held weapon's centre above the feet on the hit frame (its renderers' bounds), clamped to 0.45..1.35 m.
        public static float BladeHeight(Transform hero, float fallback)
        {
            if (!hero) return fallback;
            var body = hero.GetComponentInChildren<HeroBody>();
            Transform hand = body ? body.rightHand : null;
            if (!hand) return fallback;
            Bounds b = default; bool any = false;
            foreach (var r in hand.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            float y = (any ? b.center.y : hand.position.y) - hero.position.y;
            return Mathf.Clamp(y, 0.45f, 1.35f);
        }

        /// A world rotation that turns "up" toward the camera by LeanFor(the camera's pitch), about the swing's own centre.
        static Quaternion Facing(Vector3 at, out float lean, out Vector3 away)
        {
            lean = 0f; away = Vector3.forward;
            var cam = View; if (!cam) return Quaternion.identity;
            Vector3 f = cam.transform.forward; float pitch = Mathf.Asin(Mathf.Clamp(-f.y, -1f, 1f)) * Mathf.Rad2Deg;
            lean = LeanFor(pitch);
            Vector3 toCam = cam.transform.position - at; toCam.y = 0;
            if (lean <= 0.5f || toCam.sqrMagnitude < 1e-4f) { lean = 0f; return Quaternion.identity; }
            away = -toCam.normalized;
            return Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, toCam.normalized));
        }

        /// One struck foe: the finish's mark plus the type's own (sword: a critical line; axe: a dark blood fan; mace: the
        /// stagger shock; greatsword: the knock-back burst). `fromHero` = direction hero to foe. Call for the nearest 6 only.
        public static void Hit(SwingType t, Finish f, Color domain, Vector3 foePos, Vector3 fromHero, bool crit = false)
        {
            fromHero.y = 0; if (fromHero.sqrMagnitude < 1e-4f) fromHero = Vector3.forward; fromHero.Normalize();
            var rot = Quaternion.LookRotation(fromHero);
            Vector3 chest = foePos + Vector3.up * 1.05f;
            if (t == SwingType.Greatsword)
            {
                FxPool.PlayKnightPart("hit_spark", chest, rot, 1f, 0f);
                FxPool.PlayKnightPart("hit_gs_push", foePos, rot, 1f, 0f);
                return;
            }
            string mark = f == Finish.Worn ? "hit_puff" : f == Finish.Lordly ? "hit_spark_lordly" : "hit_spark";
            Finishing(Play(mark, chest, rot, 1f, 0.6f), f, domain);
            if (f == Finish.Ancient) Finishing(Play("hit_puff", chest, rot, 1f, 0.8f), f, domain);   // a Domain-coloured mark
            switch (t)
            {
                case SwingType.Sword: if (crit) Finishing(Play("hit_sword_crit", chest, rot, 1f, 0.5f), f, domain); break;
                case SwingType.Axe: Play("hit_axe_blood", chest, rot, 1f, 1.2f); break;
                case SwingType.Mace: Finishing(Play("hit_mace_stagger", foePos, rot, 1f, 0.6f), f, domain); break;
            }
        }

        /// The mace's ground ring (finisher 1.6 m, heavy 2.2 m, Cleave's quake 3.2 m; the Area stat widens it): a shock line
        /// running out to `radius`, dust, a dark crack and stones. Centre on the ground where the mace lands.
        /// Round 24: the mace head on the ground (GMFxBlade): the blow (crater, burst, dust, chips) and, if radius > 0, the ring.
        public static void MaceGround(Finish f, Color domain, Vector3 at, float radius)
        {
            Finishing(Play("mace_blow", at, Quaternion.Euler(0, Random.value * 360f, 0), 1f, 0.9f), f, domain);
            if (radius > 0f) Ring(f, domain, at, radius);
        }

        /// Round 24: a ring blow whose head never reached the ground: the shock line only, no crack, crater or stones.
        public static GameObject MaceShock(Finish f, Color domain, Vector3 centre, float radius)
        {
            var go = Play("mace_shock", centre, Quaternion.identity, radius / 1.6f, 0.8f);
            Finishing(go, f, domain);
            return go;
        }

        public static GameObject Ring(Finish f, Color domain, Vector3 centre, float radius)
        {
            var go = Play("mace_ring", centre, Quaternion.Euler(0, Random.value * 360f, 0), radius / 1.6f, 1.6f);
            Finishing(go, f, domain);
            return go;
        }

        /// One Bleed tick on a foe (axe): a drop or two and a small dark mark at its feet.
        public static void BleedTick(Vector3 foePos) => Play("bleed_drip", foePos, Quaternion.Euler(0, Random.value * 360f, 0), 1f, 1.6f);
    }
}
