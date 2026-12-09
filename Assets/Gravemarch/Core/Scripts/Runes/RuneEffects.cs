using System;
using System.Collections;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static class RuneEffects
    {
        static readonly float[] frostAngles = { 12f, 78f, 157f, 239f, 308f };
        static readonly float[] frostLengths = { 1f, .76f, .92f, .81f, .97f };
        static readonly FxPool.RuneLease[] frost = new FxPool.RuneLease[frostAngles.Length];
        static FxPool.RuneLease drip;

        static FxPool.RuneLease Play(string id, Vector3 at, Quaternion facing, Vector3 shape, Transform follow = null)
        {
            var style = RuneCatalogue.Find(id);
            return style == null ? default : FxPool.PlayRune(style, at, facing, Vector3.Scale(style.scale, shape), follow);
        }

        internal static void StillWinter(Vector3 at, float radius)
        {
            var style = RuneCatalogue.Find(RuneHooks.StillWinter);
            if (style == null || !style.effect) return;
            at.y = Horde.GroundY(at, at.y);
            for (int i = 0; i < frost.Length; i++)
            {
                Quaternion yaw = Quaternion.Euler(0f, frostAngles[i], 0f);
                float length = radius * frostLengths[i];
                Vector3 centre = at + yaw * Vector3.forward * (length * .5f);
                Vector3 stretch = new(1f, 1f, length);
                if (!frost[i].Object) frost[i] = Play(RuneHooks.StillWinter, centre, yaw, stretch);
                if (frost[i].Object)
                {
                    var model = frost[i].Object.transform;
                    model.SetPositionAndRotation(centre, yaw);
                    model.localScale = Vector3.Scale(style.effect.transform.localScale, Vector3.Scale(style.scale, stretch));
                }
            }
        }

        internal static void StopWinter()
        {
            for (int i = 0; i < frost.Length; i++)
            {
                frost[i].Stop();
                frost[i] = default;
            }
        }

        internal static void BreakingIce(Vector3 at) =>
            Play(RuneHooks.BreakingIce, at + Vector3.up * .75f, Quaternion.identity, Vector3.one);

        internal static void FirstBlow(Enemy foe) =>
            Play(RuneHooks.FirstBlow, Vector3.Lerp(foe.Pos, foe.MarkerPoint, .56f), foe.transform.rotation, Vector3.one);

        internal static void BlackDraught(Hero hero)
        {
            // review R2 (2026-12-09): Play one compact flash at the staff head or weapon hand.
            if (!hero.body) return;
            hero.body.StartDraughtStaffGlow();
            var anchor = hero.body.StaffAnchor ? hero.body.StaffAnchor : hero.body.rightHand;
            if (anchor) Play(RuneHooks.BlackDraught, anchor.position, Quaternion.identity, Vector3.one, anchor);
        }

        internal static void RedPact(Vector3 at, Vector3 aim) =>
            Play(RuneHooks.RedPact, at + Vector3.up * 1.3f, SorcererFx.Face(aim + Vector3.down * .3f), Vector3.one);

        internal static void OpenWound(Hero hero)
        {
            if (!hero.body) return;
            Vector3 at;
            if (SorcererCombat.IsSorcerer && hero.body.StaffAnchor)
                at = hero.body.StaffTip;
            else if (hero.TryKnightBlade(out var grip, out var tip))
                at = Vector3.Lerp(grip, tip, .85f);
            else return;
            if (!drip.Object) drip = Play(RuneHooks.OpenWound, at, Quaternion.identity, Vector3.one);
            if (drip.Object) drip.Object.transform.position = at;
        }

        internal static void StopDrip()
        {
            drip.Stop();
            drip = default;
        }

        internal static void MarrowCrown(Vector3 at)
        {
            for (int i = 0; i < 6; i++)
            {
                Quaternion yaw = Quaternion.Euler(0f, i * 60f + (i % 2 == 0 ? 9f : -8f), 0f);
                Vector3 seat = at + yaw * Vector3.forward * 1.6f;
                seat.y = Horde.GroundY(seat, at.y);
                Play(RuneHooks.MarrowCrown, seat, yaw, new Vector3(1f, .65f + i % 3 * .2f, 1f));
            }
        }

        internal static FxPool.RuneLease Ossuary(Vector3 from, Vector3 aim) =>
            Play(RuneHooks.Ossuary, from, SorcererFx.Face(aim), Vector3.one);

        internal static IEnumerator FlySpoils(DomainRune rune, Vector3 fallenAt, Hero hero, Action done)
        {
            // The pouch art already has a legible silhouette for each domain and can take the approved rune ink.
            var sprite = RuneTabArt.Load().RuneStone(rune.Domain);
            if (!sprite) { done?.Invoke(); yield break; }

            var stone = new GameObject("Rune spoils");
            var image = stone.AddComponent<SpriteRenderer>();
            image.sprite = sprite;
            image.color = RuneCatalogue.StoneInk(rune.Domain);
            stone.transform.localScale = Vector3.one * (.45f / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            var camera = GM.I && GM.I.cam ? GM.I.cam : Camera.main;
            stone.transform.SetParent(Battle.I.transform, true);
            const float rise = .32f, flight = .55f;
            Vector3 start = fallenAt + Vector3.up * .3f, top = fallenAt + Vector3.up * 2.4f;
            try
            {
                for (float t = 0f; hero && !hero.Dead && t < rise + flight; t += Time.deltaTime)
                {
                    Vector3 chest = hero.transform.position + Vector3.up * 1.3f;
                    Vector3 at = t < rise ? Vector3.Lerp(start, top, Mathf.SmoothStep(0f, 1f, t / rise)) :
                        Vector3.Lerp(top, chest, Mathf.SmoothStep(0f, 1f, (t - rise) / flight));
                    stone.transform.SetPositionAndRotation(at, camera ? camera.transform.rotation : Quaternion.identity);
                    yield return null;
                }
            }
            finally { UnityEngine.Object.Destroy(stone); }
            if (hero && !hero.Dead) GMAudio.Play("pickup");
            done?.Invoke();
        }
    }
}
