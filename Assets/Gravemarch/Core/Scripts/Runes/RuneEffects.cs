using System;
using System.Collections;
using System.Collections.Generic;
using Gravemarch.FX;
using UnityEngine;

namespace Gravemarch.Core
{
    public static class RuneEffects
    {
        public const string WinterPrefab = "still_winter", WinterBitePrefab = "still_winter_bite";
        public const int WinterFernCount = 26, WinterMoteCount = 40;
        public const float WinterBiteLife = .72f;
        internal const int WinterBiteLimit = 8;
        const float WinterDecalHeight = 1.6f;
        static readonly System.Random winterRandom = new();
        static readonly ParticleSystem.Particle[] winterBiteParticle = new ParticleSystem.Particle[1];
        static RuneCatalogue.Entry winterBiteStyle;
        static WinterPond winter;
        static FxPool.RuneLease drip;
        static readonly List<(Transform Bolt, FxPool.RuneLease Lease, RuneWeaponRig Rig, int Blood)> staffBolts = new();

        static FxPool.RuneLease Play(string id, Vector3 at, Quaternion facing, Vector3 shape, Transform follow = null)
        {
            var style = RuneCatalogue.Find(id);
            return style == null ? default : FxPool.PlayRune(style, at, facing, Vector3.Scale(style.scale, shape), follow);
        }

        static RuneCatalogue.Entry WinterStyle()
        {
            var style = RuneCatalogue.Find(RuneHooks.StillWinter);
            return style != null && style.effect && style.effect.name == WinterPrefab ? style : null;
        }

        static RuneCatalogue.Entry WinterBiteStyle() =>
            winterBiteStyle ??= new RuneCatalogue.Entry
            {
                id = WinterBitePrefab,
                effect = Resources.Load<GameObject>(FxPool.RedesignResources + WinterBitePrefab),
                life = WinterBiteLife
            };

#if GM_SANDBOX
        internal static void RequireStillWinterArt()
        {
            const string Bake = "Run Gravemarch/VFX/Bake Still Winter before making the sandbox player.";
            if (WinterStyle() == null)
                throw new InvalidOperationException($"Resources/RuneCatalogue must reference {FxPool.RedesignResources + WinterPrefab} for {RuneHooks.StillWinter}. {Bake}");
            if (!WinterBiteStyle().effect)
                throw new InvalidOperationException($"Missing Resources/{FxPool.RedesignResources + WinterBitePrefab}. {Bake}");
        }
#endif

        internal static void StillWinter(Vector3 at, float radius)
        {
            if (winter == null || !winter.Active)
            {
                var style = WinterStyle();
                if (style == null) return;
                at.y = Horde.GroundY(at, at.y);
                var lease = FxPool.PlayRune(style, at, Quaternion.Euler(0f, WinterRandom(0f, 360f), 0f), style.scale);
                if (!lease.Object) return;
                winter = new WinterPond(lease, radius);
            }
            winter.Tick(radius);
        }

        internal static void StopWinter()
        {
            winter?.Release();
            winter = null;
        }

        internal static void StillWinterSwell() => winter?.Swell();
        internal static int StillWinterBiteSeat(int eligibleCount) => winterRandom.Next(eligibleCount);

        internal static void StillWinterBite(Enemy foe)
        {
            var style = WinterBiteStyle();
            if (!style.effect) return;
            Vector3 at = foe.Pos;
            at.y = Horde.GroundY(at, foe.groundY);
            float scale = foe.scaleMul;
            if ((foe.kind.captain || foe.kind.elite || foe.kind.boss) && foe.model != null)
                scale *= Mathf.Max(1f, foe.model.height / 1.9f);
            float yaw = WinterRandom(0f, 360f);
            var lease = FxPool.PlayRune(style, at, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            if (!lease.Object) return;
            var system = lease.Object.GetComponentInChildren<ParticleSystem>();
            winterBiteParticle[0] = WinterDecal(at, .8f * scale, yaw, 1f, 1f, WinterBiteLife);
            system.Play(false);
            system.SetParticles(winterBiteParticle, 1);
        }

        static float WinterRandom(float min, float max) => Mathf.Lerp(min, max, (float)winterRandom.NextDouble());

        static ParticleSystem.Particle WinterDecal(Vector3 centre, float side, float yaw, float erosion, float alpha,
            float life = 1f) => new()
        {
            position = centre + Vector3.up * .04f,
            rotation3D = new Vector3(0f, yaw, 0f),
            startSize3D = new Vector3(side, WinterDecalHeight, side),
            startColor = new Color(erosion, 1f, 1f, alpha),
            startLifetime = life,
            remainingLifetime = life
        };

        sealed class WinterPond
        {
            const float Melt = .45f, FernFade = .30f, MoteDrop = .40f;
            // The owned masks extend past 5.3 m at the brief's starting multiplier of 2.4.
            const float SheetSidePerRadius = 2.23f;
            static readonly (string name, float scale, float yaw, float alpha, float delay)[] SheetLayers =
            {
                ("sheet_a", 1f, 0f, .50f, 0f),
                ("sheet_b", .92f, 130f, .45f, .05f),
                ("sheet_c", .85f, 245f, .40f, .10f)
            };

            struct Fern
            {
                public Vector3 position;
                public float distance, side, yaw, born;
                public int variant;
            }

            struct Mote
            {
                public Vector3 position;
                public float side, born, life;
            }

            readonly FxPool.RuneLease lease;
            readonly ParticleSystem[] sheets = new ParticleSystem[SheetLayers.Length];
            readonly ParticleSystem[] fernSystems = new ParticleSystem[3];
            readonly ParticleSystem motes;
            readonly ParticleSystem.Particle[] sheetParticle = new ParticleSystem.Particle[1];
            readonly ParticleSystem.Particle[][] fernParticles = new ParticleSystem.Particle[3][];
            readonly ParticleSystem.Particle[] moteParticles = new ParticleSystem.Particle[WinterMoteCount];
            readonly int[] fernCounts = new int[3];
            readonly Fern[] ferns = new Fern[WinterFernCount];
            readonly Mote[] motesAlive = new Mote[WinterMoteCount];
            readonly Vector3 centre;
            readonly float yaw, startedAt;
            float radius, lastTick, moteCredit, pulseAt = float.NegativeInfinity;
            int moteCount;

            public bool Active => lease.Object;

            public WinterPond(FxPool.RuneLease lease, float radius)
            {
                this.lease = lease;
                this.radius = radius;
                var root = lease.Object.transform;
                centre = root.position;
                yaw = root.eulerAngles.y;
                lastTick = startedAt = Time.time;
                for (int i = 0; i < sheets.Length; i++)
                    sheets[i] = ManualParticles(root, SheetLayers[i].name);
                for (int i = 0; i < fernSystems.Length; i++)
                {
                    fernSystems[i] = ManualParticles(root, "ferns/fern_" + (i + 1));
                    fernParticles[i] = new ParticleSystem.Particle[WinterFernCount];
                }
                motes = ManualParticles(root, "motes");
                for (int i = 0; i < ferns.Length; i++)
                {
                    // Six seeds in the first annulus; the rest are uniform by area outside it.
                    float inner = i < 6 ? 2.2f : 2.5f;
                    float outer = i < 6 ? 2.5f : 4.9f;
                    float distance = Mathf.Sqrt(WinterRandom(inner * inner, outer * outer));
                    ferns[i] = new Fern
                    {
                        position = Point(distance), distance = distance, side = WinterRandom(.7f, 1.2f),
                        yaw = WinterRandom(0f, 360f), born = float.PositiveInfinity, variant = winterRandom.Next(3)
                    };
                }
            }

            static ParticleSystem ManualParticles(Transform root, string path)
            {
                var system = root.Find(path).GetComponent<ParticleSystem>();
                system.Play(false);
                system.Pause(false);
                return system;
            }

            Vector3 Point(float distance) => centre + Quaternion.Euler(0f, yaw + WinterRandom(0f, 360f), 0f)
                * Vector3.forward * distance;

            public void Swell() => pulseAt = Time.time;

            public void Tick(float radius)
            {
                this.radius = radius;
                float now = Time.time;
                for (int i = 0; i < ferns.Length; i++)
                {
                    ref var fern = ref ferns[i];
                    if (fern.distance > radius || fern.born < float.PositiveInfinity) continue;
                    fern.born = now;
                    fern.position.y = Horde.GroundY(fern.position, centre.y);
                }
                for (int i = moteCount - 1; i >= 0; i--)
                    if (now - motesAlive[i].born >= motesAlive[i].life)
                        motesAlive[i] = motesAlive[--moteCount];
                float area = Mathf.InverseLerp(RuneHooks.StillStart * RuneHooks.StillStart,
                    RuneHooks.StillEnd * RuneHooks.StillEnd, radius * radius);
                moteCredit += (now - lastTick) * Mathf.Lerp(8f, 18f, area);
                lastTick = now;
                int births = Mathf.FloorToInt(moteCredit);
                moteCredit -= births;
                for (int i = 0; i < births && moteCount < motesAlive.Length; i++)
                {
                    Vector3 at = Point(radius * Mathf.Sqrt(WinterRandom(0f, 1f)));
                    at.y = Horde.GroundY(at, centre.y) + WinterRandom(.3f, 1.5f);
                    motesAlive[moteCount++] = new Mote
                    {
                        position = at, side = WinterRandom(.05f, .09f), born = now, life = WinterRandom(1.6f, 2.4f)
                    };
                }
                Draw(now, 0f);
            }

            void Draw(float lastActive, float releasedFor)
            {
                float pulse = lastActive - pulseAt;
                float swell = pulse < .15f ? pulse / .15f : 1f - Mathf.Clamp01((pulse - .15f) / .45f);
                float melt = 1f - Mathf.Clamp01(releasedFor / Melt);
                for (int i = 0; i < sheets.Length; i++)
                {
                    var layer = SheetLayers[i];
                    float intro = Mathf.Clamp01((lastActive - startedAt - layer.delay) / .25f);
                    float erosion = intro * melt;
                    float opacity = layer.alpha * intro * (1f + .25f * swell);
                    sheetParticle[0] = WinterDecal(centre, SheetSidePerRadius * radius * layer.scale,
                        yaw + layer.yaw, erosion, opacity * Mathf.Clamp01(melt * 10f));
                    sheets[i].SetParticles(sheetParticle, erosion > 0f ? 1 : 0);
                }

                Array.Clear(fernCounts, 0, fernCounts.Length);
                float fernFade = Mathf.Clamp01(releasedFor / FernFade);
                foreach (var fern in ferns)
                {
                    float grow = Mathf.Clamp01((lastActive - fern.born) / .35f);
                    if (grow <= 0f || fernFade >= 1f) continue;
                    float side = fern.side * Mathf.Lerp(.4f, 1f, grow) * Mathf.Lerp(1f, .6f, fernFade);
                    fernParticles[fern.variant][fernCounts[fern.variant]++] =
                        WinterDecal(fern.position, side, fern.yaw, 1f, .8f * grow * (1f - fernFade));
                }
                for (int i = 0; i < fernSystems.Length; i++)
                    fernSystems[i].SetParticles(fernParticles[i], fernCounts[i]);

                float drop = .5f * 1.5f * Physics.gravity.y * releasedFor * releasedFor;
                float dropFade = 1f - Mathf.Clamp01(releasedFor / MoteDrop);
                for (int i = 0; i < moteCount; i++)
                {
                    var mote = motesAlive[i];
                    float age = lastActive - mote.born;
                    float alpha = Mathf.Min(Mathf.Clamp01(age / .3f),
                        Mathf.Clamp01((mote.life - age - releasedFor) / .5f));
                    moteParticles[i] = new ParticleSystem.Particle
                    {
                        position = mote.position + Vector3.up * drop, startSize = mote.side,
                        startColor = new Color(1f, 1f, 1f, alpha * dropFade), remainingLifetime = 1f, startLifetime = 1f
                    };
                }
                motes.SetParticles(moteParticles, dropFade > 0f ? moteCount : 0);
            }

            public void Release()
            {
                if (!Active) return;
                if (Battle.I && Battle.I.isActiveAndEnabled) Battle.I.StartCoroutine(MeltAway());
                else lease.Stop();
            }

            IEnumerator MeltAway()
            {
                float releasedAt = Time.time;
                while (Active)
                {
                    float elapsed = Time.time - releasedAt;
                    if (elapsed >= Melt) break;
                    Draw(lastTick, elapsed);
                    yield return null;
                }
                lease.Stop();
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

        internal static void BloodStaffBolt(string key, GameObject bolt)
        {
            if (key is not ("bolt.dart" or "bolt.b.orb") || !bolt || !SorcererCombat.IsSorcerer ||
                !Battle.I || Battle.I.over) return;
            int blood = RuneWeaponRig.BloodCount(RuneBook.Socketed(0), RuneBook.Socketed(1));
            if (blood == 0) return;
            var lease = FxPool.HoldRedesignedWeapon();
            var rig = lease.Object ? lease.Object.GetComponent<RuneWeaponRig>() : null;
            if (rig) staffBolts.Add((bolt.transform, lease, rig, blood));
            else lease.Stop();
        }

        internal static void TickStaffBolts()
        {
            for (int i = staffBolts.Count - 1; i >= 0; i--)
            {
                var (bolt, lease, rig, blood) = staffBolts[i];
                if (!bolt || !lease.Object)
                {
                    lease.Stop();
                    staffBolts.RemoveAt(i);
                    continue;
                }
                Vector3 tip = bolt.position;
                Vector3 tail = tip - bolt.forward * .50f;
                var camera = CameraRig.I ? CameraRig.I.cam : null;
                Vector3 facing = camera ? (camera.transform.position - tip).normalized : Vector3.up;
                rig.Draw(tail, tip, .07f, facing, Vector3.up, bolt.gameObject.layer,
                    Domain.Blood, blood == 2 ? Domain.Blood : null, onStaff: true, inPreview: false, inPicture: false,
                    draught: 0f, progress: 1f, change: RuneBladeGlow.Change.Preview, flash: 0f, burst: false);
                // Projectiles reuse the Blood sheath without attaching a light or socket stones.
                rig.heat.enabled = false;
                foreach (var seat in rig.seats) seat.enabled = false;
            }
        }

        internal static void StopStaffBolts()
        {
            foreach (var bolt in staffBolts) bolt.Lease.Stop();
            staffBolts.Clear();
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
