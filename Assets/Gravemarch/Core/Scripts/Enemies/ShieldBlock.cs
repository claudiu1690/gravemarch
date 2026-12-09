using UnityEngine;

namespace Gravemarch.Core
{
    /// P10 Shield guard, H9 Shield legionary (brief B.2, B.3): the first hit from the front lands on the shield and does
    /// nothing (Kevin's BlockShield01 - Hit, metal sparks, a heavy metal thud); after that it fights as a plain Guard.
    /// A hit from the side or behind is never blocked and does not use the block up.
    /// How: while the block is unused and the hero stands in front, the body is `warded` (Enemy.Hurt then takes no damage
    /// and raises GameEvents.PlaceEvent "warded" at the body); that event spends the block. Bodies something else wards
    /// (the Regent, Oath-bearers) are left alone.
    public sealed class ShieldBlock : EnemyVariant
    {
        [Tooltip("Hits blocked per life.")] public int blocks = 1;
        [Tooltip("Half-angle of the front, degrees: the hero must stand within it for the shield to take the hit.")] public float frontAngle = 70f;
        [Tooltip("Speed of the block clip.")] public float clipSpeed = 1.2f;
        [Tooltip("Optional overrides; empty = Resources/EnemyVariantAssets.")] public AudioClip sound; public GameObject sparks; public AnimationClip blockClip;
        public float volume = 0.9f;

        int left;
        bool wardedByUs;
        public static int BlockedHits;   // tests

        public int BlocksLeft => left;

        bool listening;
        void Listen() { if (!listening) { listening = true; GameEvents.PlaceEvent += OnPlace; } }
        void OnEnable() => Listen();
        void OnDisable() { if (listening) { listening = false; GameEvents.PlaceEvent -= OnPlace; } Unward(); }
        void OnDestroy() { if (listening) { listening = false; GameEvents.PlaceEvent -= OnPlace; } }

        protected override void OnLife(float now) { left = blocks; wardedByUs = false; Listen(); }

        protected override void OnTick(float dt, float now)
        {
            bool want = left > 0 && e.state != Enemy.State.Rising && HeroInFront();
            if (want && !e.warded) { e.warded = true; wardedByUs = true; }
            else if (!want) Unward();
        }

        protected override void OnDeath(float now) => Unward();

        void Unward() { if (wardedByUs && e) e.warded = false; wardedByUs = false; }

        bool HeroInFront()
        {
            if (!TryHero(out var h)) return false;
            Vector3 to = h - e.Pos; to.y = 0;
            if (to.sqrMagnitude < 0.0001f) return true;
            var f = e.transform.forward; f.y = 0;
            return Vector3.Angle(f, to) <= frontAngle;
        }

        void OnPlace(string key, Vector3 at, string text)
        {
            if (key != "warded" || !wardedByUs || !Body || Flat(at, e.Pos) > 0.6f) return;
            Blocked();
        }

        /// The shield took a hit: spend the block, show it.
        internal void Blocked()
        {
            BlockedHits++;
            left--;
            if (left <= 0) Unward();
            var a = VariantAssets.I;
            var clip = blockClip ? blockClip : a ? a.shieldBlockClip : null;
            if (clip && e.anim && e.state == Enemy.State.Chase) e.anim.Play(clip, 0.05f, clipSpeed);   // never over a wind-up
            var an = e.anim ? e.anim.GetComponent<Animator>() : null;
            var hand = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.LeftHand) : null;
            Vector3 at = hand ? hand.position : e.Pos + Vector3.up * (1.2f * e.scaleMul) + e.transform.forward * 0.45f;
            VariantFx.Play(sparks ? sparks : a ? a.shieldBlockFx : null, at, Quaternion.LookRotation(e.transform.forward), 0.8f, 1.2f);
            VariantFx.Sound(sound ? sound : a ? a.shieldBlockSound : null, at, volume, 0.95f);
        }
    }
}
