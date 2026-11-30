using System;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 20 (brief r19_weapon_types, owner decisions 2026-11-20): four weapon types, each with its own moveset,
    /// hit shape, foe limit and on-hit rule. The spear comes later. -oldweapons keeps round 19's single sword moveset
    /// for every weapon; -weapon sword|axe|mace|greatsword forces a type (autotests and clips).
    public enum WeaponType { Sword, Axe, Mace, Greatsword, Staff }
    public enum HitShape { Arc, Line }

    public class WeaponMove
    {
        public string name;          // light1, light2, finisher, heavy (autotest and VFX)
        public string clip;          // Library clip key
        public float hitAfter;       // seconds from the press to the hit frame (round 19 base 0.26 / 0.32 / 0.36 x the type's time)
        public float dmg;            // x BaseDamage
        public float reach;          // metres (gear "reach" adds)
        public float arc;            // degrees (Arc), each gear "foes" +1 widens it 12 degrees
        public HitShape shape = HitShape.Arc;
        public float width;          // Line: metres wide
        public int foes;             // the nearest first (gear "foes" adds); 0 = no limit
        public float knock;          // Enemy.Hurt knock-back (1.8 is about 1.2 m on a horde foe)
        public float firstFoe = 1f;  // the sword's thrust: x1.5 on the first foe in the line
        // round 24 (owner: "2h sword animations are very jerky"): an even swing. When pre > 0 the clip plays from `start`
        // (clip seconds) at `pre` to the hit frame (hitAfter is then (hit - start) / pre), and after the hit the speed eases
        // to `post` over `ease` seconds instead of stepping; the next swing may start `follow` clip seconds after the hit
        // (the follow-through plays out) and cross-fades over `chainFade` seconds.
        public float start, pre, post, ease, follow = -1f, chainFade = -1f;
        // round 24 (owner: "the mace vfx with ground cracking happens on a swing or upswing"): the blow's clip time when it
        // is not the clip's measured fastest-hand frame; the mace's smash and slam land when the head reaches the ground
        // (measured in the player at 120 fps: docs/core_state_r24.md). 0 = the library's hit frame.
        public float hitAt;
        public float ring, ringDmg;  // mace: a ground ring round the landing point (radius m, share of the blow), no limit
        public float hitStop;        // seconds (sword critical hit +0.02)
        public int shake;            // CameraRig.Shake level (0 = none)
        public float shakeAmt = 1f;
    }

    public class WeaponKind
    {
        public WeaponType type;
        public string name, line;    // "Sword", the one-line description on cards and the pickup notice
        public WeaponMove[] combo;   // 3: light, light, finisher
        public WeaponMove heavy;
        public float moveWhileSwinging = 0.92f;   // run speed share while a swing plays on the upper body
        public float crit;           // own critical hit chance (sword +10%)
        public float bleed;          // share of each hit dealt again as Bleed over 3 s (axe 15%)
        public float stagger;        // seconds a directly struck horde foe stops (mace 0.4); specials take +staggerTaken instead
        public float staggerTaken;   // mace: captains, elites, Wardens and lords take 15% more from the blow
        public bool twoHand;         // greatsword: two-hand seat, left-hand IK, 2H stance
        public float heldLength;     // metres: the greatsword's blade scaled to about 1.6 m
        public float shakeOnThree;   // greatsword: a small shake on any swing that hits 3 or more
        public bool foeFreeze;       // mace: the foes a blow strikes hold still for the hero's hit-stop (they feel the weight)
    }

    public static class Weapons
    {
        // round 19 base timings (Hero.TryStartAction): light 0.26 s, finisher 0.32 s, heavy 0.36 s to the hit frame
        const float L = 0.26f, F = 0.32f, H = 0.36f;

        static WeaponMove M(string name, string clip, float time, float baseT, float dmg, float reach, float arc, int foes, float knock, float hitStop, int shake = 0)
            => new WeaponMove { name = name, clip = clip, hitAfter = baseT * time, dmg = dmg, reach = reach, arc = arc, foes = foes, knock = knock, hitStop = hitStop, shake = shake };

        public static readonly WeaponKind Sword = new()
        {
            type = WeaponType.Sword, name = "Sword", line = "Sword. Fast cuts. Strikes 2 foes. More critical hits.",
            // round 21 (owner: "a stab with a slash effect ... very jerky"): Synty's LightCombo01A and C measure as stabs on
            // the hit frame and their full takes ran jerky at 1.5x; back to round 19's Kevin cuts (1H04 down-cut to the
            // right, 1H03 diagonal to the right, 1H02 the big diagonal to the left); the heavy is Kevin 1H01, the real stab
            combo = new[]
            {
                M("light1", "k_atk4", 0.9f, L, 1.0f, 2.3f, 100f, 2, 0.5f, 0.03f),
                M("light2", "k_atk3", 0.9f, L, 1.0f, 2.3f, 100f, 2, 0.5f, 0.03f),
                M("finisher", "k_atk2", 0.9f, F, 1.6f, 2.6f, 150f, 3, 1.2f, 0.05f),
            },
            heavy = new WeaponMove { name = "heavy", clip = "k_atk1", hitAfter = H, dmg = 2.4f, reach = 3.4f, shape = HitShape.Line, width = 0.9f, foes = 4, knock = 1.4f, firstFoe = 1.5f, hitStop = 0.05f, shake = 1, shakeAmt = 0.9f },
            moveWhileSwinging = 1f, crit = 0.10f,
        };

        public static readonly WeaponKind Axe = new()
        {
            type = WeaponType.Axe, name = "Axe", line = "Axe. Wide cuts. Strikes 4 foes. They Bleed.",
            // Kevin 1H01 sweep, 1H02 backhand, 1H05 overhead chop; the hew is Kevin 2H02 (overhead to the ground)
            combo = new[]
            {
                // round 21: Kevin 1H01 is a stab (hand 1.86 m forward), so the axe's sweep is Kevin 1H04, a cut to the right
                M("light1", "k_atk4", 1.15f, L, 1.15f, 2.4f, 150f, 4, 0.6f, 0.045f),
                M("light2", "k_atk2", 1.15f, L, 1.15f, 2.4f, 150f, 4, 0.6f, 0.045f),
                M("finisher", "k_atk5", 1.15f, F, 1.9f, 2.6f, 90f, 3, 1.2f, 0.07f, 1),
            },
            heavy = M("heavy", "w_axe_hew", 1.3f, H, 3.0f, 2.8f, 70f, 3, 1.6f, 0.07f, 2),
            bleed = 0.15f,
        };

        public static readonly WeaponKind Mace = new()
        {
            type = WeaponType.Mace, name = "Mace", line = "Mace. Heavy blows. Foes stop when struck. The third blow hits all around.",
            // Kevin 1H03 cross blow, 1H02 backhand, 1H05 overhead smash; the slam is Kevin 2H04 (the leap slam)
            combo = new[]
            {
                // owner 2026-11-20 ("maybe with extra polishing on the mace"): heavier hit-stop on every blow, the
                // struck foes freeze with the hero, a harder shake on the smash and the slam, the ring shoves outward
                M("light1", "k_atk3", 1.25f, L, 1.3f, 2.2f, 80f, 2, 0.8f, 0.065f),
                M("light2", "k_atk2", 1.25f, L, 1.3f, 2.2f, 80f, 2, 0.8f, 0.065f),
                new WeaponMove { name = "finisher", clip = "k_atk5", hitAfter = F * 1.25f, dmg = 2.0f, reach = 2.4f, arc = 80f, foes = 2, knock = 1.2f, ring = 1.6f, ringDmg = 0.4f, hitStop = 0.12f, shake = 2, shakeAmt = 1.25f, hitAt = 0.25f },
            },
            heavy = new WeaponMove { name = "heavy", clip = "w_mace_slam", hitAt = 0.515f, hitAfter = H * 1.4f, dmg = 2.6f, reach = 2.6f, arc = 80f, foes = 3, knock = 1.6f, ring = 2.2f, ringDmg = 0.4f, hitStop = 0.15f, shake = 3, shakeAmt = 1.1f },
            moveWhileSwinging = 0.9f, stagger = 0.4f, staggerTaken = 0.15f, foeFreeze = true,
        };

        public const string KnightGreatswordItem = "executioners_greatsword";
        public static readonly WeaponKind Greatsword = new()
        {
            type = WeaponType.Greatsword, name = "Greatsword", line = "Greatsword. Two hands. Slow, wide swings. Strikes 5 foes and throws them back.",
            // Synty HeavyCombo01A / B (full takes), Synty's heavy flourish for the full turn, Kevin 2H04 (leap and cut)
            combo = new[]
            {
                Even(M("light1", "w_gs_a", 1.5f, L, 1.7f, 3.1f, 200f, 5, 1.8f, 0.05f), new[] { 0.62f, 1.25f, 1.0f, 0.18f, 0.22f, 0.16f, 1.3f }),
                Even(M("light2", "w_gs_b", 1.5f, L, 1.7f, 3.1f, 200f, 5, 1.8f, 0.05f), new[] { 0.0f, 0.62f, 0.62f, 0f, 0.16f, 0.16f, 1.3f },
                    sandboxHit: .333f),
                Even(M("finisher", "w_gs_turn", 1.6f, F, 2.4f, 3.3f, 360f, 7, 1.8f, 0.07f), new[] { 0.9f, 1.3f, 1.0f, 0.18f, 0.22f, 0.16f, 1.3f }),
            },
            heavy = Even(M("heavy", "w_gs_heavy", 1.8f, H, 3.6f, 3.6f, 220f, 8, 2.0f, 0.10f, 3), new[] { 0.0f, 0.75f, 0.9f, 0.18f, 0.20f, 0.16f, 1.0f },
                sandboxHit: .500f),
            moveWhileSwinging = 0.8f, twoHand = true, heldLength = 1.6f, shakeOnThree = 0.6f,
        };

        // round 24: the greatsword's even timing (start, pre, post, ease, follow, chain fade, damage factor), from the motion log
        // (docs/core_state_r24.md). -gsold plays round 23's timing (A/B).
        // (an inline array per move: a static field declared below the kinds would still be null when they are built)
        static bool GsOld =>
#if GM_SANDBOX
            false;
#else
            System.Environment.GetCommandLineArgs().Contains("-gsold");
#endif
        static WeaponMove Even(WeaponMove m, float[] v, float sandboxHit = 0f)
        {
#if GM_SANDBOX
            m.hitAt = sandboxHit;
#endif
            if (GsOld) return m;
            m.start = v[0]; m.pre = v[1]; m.post = v[2]; m.ease = v[3]; m.follow = v[4]; m.chainFade = v[5];
            m.dmg *= v[6];   // the even combo cycles about 1.3x slower (motion log): damage x1.3 keeps its damage per second
            return m;
        }

        public static readonly WeaponKind Staff = new() { type = WeaponType.Staff, name = "Staff", combo = Array.Empty<WeaponMove>() };

        public static WeaponKind Of(WeaponType t) => t switch { WeaponType.Staff => Staff, WeaponType.Axe => Axe, WeaponType.Mace => Mace, WeaponType.Greatsword => Greatsword, _ => R20Moves ? SwordR20 : Sword };

        /// Round 21 test hook (-r20moves): round 20's sword (Synty LightCombo01 A / B / C full takes and HeavyStab01), the
        /// moves the owner called jerky, for before / after clips and the motion measure.
        public static readonly bool R20Moves = Environment.GetCommandLineArgs().Contains("-r20moves");
        static readonly WeaponKind SwordR20 = new()
        {
            type = WeaponType.Sword, name = "Sword", line = Sword.line,
            combo = new[]
            {
                M("light1", "h_a1", 0.9f, L, 1.0f, 2.3f, 100f, 2, 0.5f, 0.03f),
                M("light2", "h_a2", 0.9f, L, 1.0f, 2.3f, 100f, 2, 0.5f, 0.03f),
                M("finisher", "h_a3", 0.9f, F, 1.6f, 2.6f, 150f, 3, 1.2f, 0.05f),
            },
            heavy = new WeaponMove { name = "heavy", clip = "w_sword_thrust", hitAfter = H, dmg = 2.4f, reach = 3.4f, shape = HitShape.Line, width = 0.9f, foes = 4, knock = 1.4f, firstFoe = 1.5f, hitStop = 0.05f, shake = 1, shakeAmt = 0.9f },
            moveWhileSwinging = 1f, crit = 0.10f,
        };

        static string Arg(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        static bool? oldWeapons;
        /// -oldweapons: round 19 exactly (one sword moveset for every weapon, arcs 130 / 180 / 170, no type rules).
        public static bool Old => oldWeapons ??= Environment.GetCommandLineArgs().Contains("-oldweapons");
        /// -weapon <type>: forced type for autotests and clips; Override (code) wins, e.g. the clip's mid-battle swap.
        public static WeaponType? Override;
        static WeaponType? forced; static bool forcedRead;
        public static WeaponType? Forced
        {
            get
            {
                if (Override.HasValue) return Override;
                if (!forcedRead) { forcedRead = true; if (Enum.TryParse<WeaponType>(Arg("-weapon") ?? "", true, out var t)) forced = t; }
                return forced;
            }
        }

        /// The type of an item (null if not a weapon).
        public static WeaponType? TypeOf(string itemId) { var d = GearTable.Get(itemId); return d != null && d.slot == GearSlot.Weapon ? d.weaponType : null; }

        /// The hero's weapon type now: forced, else the worn weapon's, else the sword.
        public static WeaponType Current
        {
            get
            {
#if GM_SANDBOX
                return WeaponType.Greatsword;
#else
                if (HeroKit.Current.ranged) return WeaponType.Staff;
                if (Forced.HasValue && Forced != WeaponType.Staff) return Forced.Value;
                var p = Gear.Worn(GearSlot.Weapon);
                return p != null && GearTable.Get(p.id) is { } d ? d.weaponType : WeaponType.Sword;
#endif
            }
        }
        public static WeaponKind Kind => Of(Current);
        /// The worn weapon's rarity (0 Worn .. 3 Ancient; -1 = the plain start sword), for the VFX colour.
        /// Round 22 (owner: "what happened to the slash VFX??"): round 21 made the start sword a real item (Core B's Soldier's
        /// Sword) at rarity Worn, so its slash drew in VFX's Worn finish (dull grey at 65%), which nearly vanishes on dark
        /// ground. The Soldier's Sword draws as the plain start sword did (-1, clean steel).
        public static int Rarity { get { var p = Gear.Worn(GearSlot.Weapon); return p != null && !Gear.IsStarter(p) ? p.rarity : -1; } }

        /// The worn weapon's Domain (null for the start sword or a weapon without one).
        public static Domain? Domain { get { var p = Gear.Worn(GearSlot.Weapon); var d = p != null ? GearTable.Get(p.id) : null; return d == null || d.noDomain ? (Domain?)null : d.domain; } }
        /// Foes a move strikes, with gear and the start-cut flag (-oldstart: no limit).
        public static int Foes(WeaponMove m) => Stats.OldStart || m.foes <= 0 ? 0 : m.foes + Gear.SumI("foes") + Stats.ExtraSwingFoes;
        public static float Reach(WeaponMove m) => m.reach + Gear.Sum("reach") + Stats.ExtraSwingReach;
        public static float ArcOf(WeaponMove m) => Mathf.Min(360f, m.arc + 12f * Mathf.Max(0, Gear.SumI("foes")) + Stats.ExtraSwingArc);
    }

    /// Round 20: the call the VFX lane draws a swing from (docs/core_state_r20.md, "Effects"). Core fills it with the
    /// TRUE resolve numbers; a subscriber returns true if it drew the swing, else Core plays its round-19 fallback.
    public struct SwingCall
    {
        public WeaponType type;
        public string move;          // light1, light2, finisher, heavy, cleave
        public Vector3 origin, aim;  // the hero's feet and the flat aim direction
        public HitShape shape;
        public float reach, arc, width;
        public Vector3 ringAt; public float ring;   // mace: ground ring (radius after Area), 0 = none
        public float roll;           // the clip's measured swing roll at the hit frame (degrees)
        public int dir;              // round 21: the way the blade really travels on the hit frame: -1 to the hero's left, +1 right, 0 none / a thrust
        public int rarity;           // -1 plain start sword, 0 Worn, 1 Tempered, 2 Lordly, 3 Ancient
        public Domain? domain;
        public int hits;             // foes struck
        public Transform hero;
    }

    public struct HitCall
    {
        public WeaponType type;
        public string move;
        public Vector3 at, dir;      // the foe's chest, the blow's direction (flat)
        public bool crit, killed, first;
        public int rarity;
        public Domain? domain;       // the worn weapon's Domain (Ancient hit marks), null = none
    }

    public static class WeaponFx
    {
        public static Func<SwingCall, bool> Swing;   // the VFX lane subscribes (GMFxDrive); null = Core fallback
        public static Func<HitCall, bool> Hit;
    }
}
