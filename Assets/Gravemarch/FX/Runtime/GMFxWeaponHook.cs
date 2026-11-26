using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 20: subscribes the weapon-type effects (GMFxSwing) to Core's hooks (Core/Scripts/Weapons.cs, WeaponFx.Swing and
    /// WeaponFx.Hit) at start-up, so Core needs no call of its own. -oldweapons (Core's round-19 mode) and -noweaponfx leave
    /// the hooks empty, so Core plays its fallback.
    public static class GMFxWeaponHook
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-noweaponfx" || a == "-oldweapons") return;
            WeaponFx.Swing = OnSwing;
            WeaponFx.Hit = OnHit;
            GMFxBlade.Start();   // round 24: samples the hero's weapon from his first frame (greatsword path, mace ground contact)
        }

        static SwingType Type(WeaponType t) => t switch { WeaponType.Axe => SwingType.Axe, WeaponType.Mace => SwingType.Mace, WeaponType.Greatsword => SwingType.Greatsword, _ => SwingType.Sword };
        static SwingMove Move(string m) => m switch { "finisher" => SwingMove.Finisher, "heavy" => SwingMove.Heavy, "cleave" => SwingMove.Cleave, _ => SwingMove.Light };
        /// -1 (the plain start sword) draws as Tempered steel; 0 Worn, 1 Tempered, 2 Lordly, 3 Ancient.
        public static Finish FinishOf(int rarity) => rarity <= -1 ? Finish.Tempered : (Finish)Mathf.Clamp(rarity, 0, 3);
        /// The Ancient trail colours: the Domain cloth colours, muted (brief r19 section 5); Hex is violet-black, not the elites' violet.
        public static Color DomainTrail(Domain? d)
        {
            string h = d switch { Domain.Frost => "8FB8D8", Domain.Blood => "8A2228", Domain.Hex => "4A2A5E", Domain.Bone => "D8CBA4", Domain.Iron => "6F8FB0", Domain.Ash => "8A7466", _ => "9AA3AE" };
            ColorUtility.TryParseHtmlString("#" + h, out var c); return c;
        }

        static bool OnSwing(SwingCall c)
        {
            var t = Type(c.type); var m = Move(c.move); var f = FinishOf(c.rarity); var dc = DomainTrail(c.domain);
            // round 21 (Core A, owner: "a stab with a slash effect"): Core sends the measured direction of the blade (c.dir);
            // the old rule (light 1 cuts from the right) only when Core sends none
            int dir = c.dir != 0 ? c.dir : c.move == "light1" ? -1 : 1;
            if (t == SwingType.Mace)
            {
                if (m == SwingMove.Cleave) { GMFxSwing.Ring(f, dc, c.ringAt == Vector3.zero ? c.origin : c.ringAt, c.ring > 0 ? c.ring : c.reach); return true; }
                // round 24 (owner note 8): a ring blow draws its crack where and when the head reaches the ground (GMFxBlade);
                // light blows have no ground effect
                if (c.ring > 0 && c.hero) { GMFxBlade.WatchMaceImpact(c.hero, f, dc, c.ring, c.ringAt); return true; }
                GMFxSwing.Swing(t, m, f, dc, c.origin, c.aim, c.reach, c.arc, dir, c.roll, c.ring > 0 ? c.ringAt : (Vector3?)null, c.hero);
                if (c.ring > 0) GMFxSwing.Ring(f, dc, c.ringAt, c.ring);
                return true;
            }
            GMFxSwing.Swing(t, m, f, dc, c.origin, c.aim, c.reach, c.shape == HitShape.Line ? 0f : c.arc, dir, c.roll, null, c.hero);
            return true;
        }

        static int hitsThisFrame, frame = -1;

        static bool OnHit(HitCall h)
        {
            if (Time.frameCount != frame) { frame = Time.frameCount; hitsThisFrame = 0; }
            if (++hitsThisFrame > 6) return true;   // budget: at most 6 marks per swing (the nearest come first from Core)
            var t = Type(h.type);
            GMFxSwing.Hit(t, FinishOf(h.rarity), Color.gray, h.at - Vector3.up * 1.05f, h.dir, h.crit);
            return true;
        }
    }
}
