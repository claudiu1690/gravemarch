using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// H5 Pyre runner (brief B.3): on death its torch drops and lights a small fire patch (ember-orange flames and embers,
    /// a flame whoomph) for `seconds`. The patch burns the hero standing in it the way FloorZone's lit band does: a share
    /// of full health each `tick`, none while rolling (Hero.Invulnerable), Hero.HitTag "pyre fire". The first burn waits
    /// `ignite` seconds so a hero on top of the runner can step off.
    public sealed class PyreFire : EnemyVariant
    {
        public float radius = 1.4f, seconds = 2f, tick = 0.5f, ignite = 0.35f;
        [Tooltip("Share of the hero's full health per burn tick (FloorZone's ring: 0.04).")] public float heroShare = 0.025f;
        public AudioClip sound; public GameObject fireFx, embersFx;
        public float volume = 0.85f;

        sealed class Patch { public Vector3 at; public float r, end, next, tick, share; }
        static readonly List<Patch> patches = new();
        static bool hooked;

        /// Tests: replaces the hero's damage (amount as a share of full health).
        internal static Action<float> HeroBurnOverride;
        public static int Patches, BurnTicks; public static float BurnShareTotal, LastLifetime;   // tests

        protected override void OnDeath(float now)
        {
            Vector3 at = e.Pos;
            at.y = Horde.I ? Horde.GroundY(at, at.y) : at.y;
            Drop(at, now);
        }

        internal void Drop(Vector3 at, float now)
        {
            if (!hooked) { hooked = true; VariantTicker.Ensure(); VariantTicker.Ticks += TickPatches; }
            patches.Add(new Patch { at = at, r = radius, end = now + seconds, next = now + ignite, tick = tick, share = heroShare });
            Patches++; LastLifetime = seconds;
            var a = VariantAssets.I;
            VariantFx.Play(fireFx ? fireFx : a ? a.pyreFireFx : null, at + Vector3.up * 0.02f, Quaternion.identity, radius / 1.4f, seconds);
            VariantFx.Play(embersFx ? embersFx : a ? a.pyreEmbersFx : null, at + Vector3.up * 0.3f, Quaternion.identity, 0.6f, seconds + 0.5f);
            VariantFx.Sound(sound ? sound : a ? a.pyreIgniteSound : null, at, volume);
        }

        internal static void TickPatches(float dt, float now)
        {
            for (int i = patches.Count - 1; i >= 0; i--)
            {
                var p = patches[i];
                if (now >= p.end) { patches.RemoveAt(i); continue; }
                if (now < p.next) continue;
                p.next += p.tick;
                if (!TryHero(out var hp) || Flat(hp, p.at) > p.r) continue;
                if (HeroBurnOverride != null) { BurnTicks++; BurnShareTotal += p.share; HeroBurnOverride(p.share); continue; }
                var h = Hero.I;
                if (!h || h.Dead || h.Invulnerable) continue;
                BurnTicks++; BurnShareTotal += p.share;
                Hero.HitTag = "pyre fire";
                h.TakeHit(h.HpMax * p.share, null, hazard: true);   // A4: a hazard never breaks a bone
                Hero.HitTag = null;
            }
        }

        public static int Live => patches.Count;
        internal static void ResetForTests() { patches.Clear(); }
    }
}
