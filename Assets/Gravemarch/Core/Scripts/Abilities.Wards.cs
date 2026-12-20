using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public static partial class Abilities
    {
        const float BreakingWardRadius = 2f, BreakingWardThrow = 3.5f, StunningBreakSeconds = 1f, OpenMomentSeconds = .6f;
        const float FallenRecharge = .25f, WardBurstPower = 1.2f;
        const int QuickMendKills = 3;
        const float SeepRadius = 3f, WideSeepRadius = 6f, ThirstingRadius = 6f, ThirstingShare = .02f;
        const float BloodDebtShare = 2f, AegisSoakPower = .8f, BloodDebtBreakScale = 1.3f;
        static readonly SecondWardPlateLane4[] secondWardPlates = new SecondWardPlateLane4[3];
        static float secondWardYaw, secondWardOrbitAt;
        static string aegisKey;
        static float aegisSoakedSinceBreak;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterForkWards()
        {
            Forks.BattleStarted -= ResetForkWards;
            Forks.Rolled -= RollBreakingWard;
            Forks.Killed -= ForkWardKill;
            Forks.FlaskDrunk -= FlaskOfBlood;
            Setups.PenitentBigKill -= FlaskOfBlood;
            Forks.BattleStarted += ResetForkWards;
            Forks.Rolled += RollBreakingWard;
            Forks.Killed += ForkWardKill;
            Forks.FlaskDrunk += FlaskOfBlood;
            Setups.PenitentBigKill += FlaskOfBlood;
        }

        static void ResetForkWards()
        {
            ClearSecondWardPlates();
            aegisKey = null;
            aegisSoakedSinceBreak = 0f;
        }

        static bool PathWards => !HeroKit.OldKnight;
        static bool SecondWard(OwnedSkill s) => PathWards && Forks.A(s);
        static bool BreakingWard(OwnedSkill s) => PathWards && Forks.B(s);
        static bool SeepingShield(OwnedSkill s) => PathWards && Forks.A(s);
        static bool BloodDebt(OwnedSkill s) => PathWards && Forks.B(s);

        internal static int WardChargeLimit(OwnedSkill s) => PathWards
            ? !Forks.A(s) ? 1 : s.side.Contains("bulwark.a.thirdward") ? 3 : 2
            : LegacyWardMastered(s) ? 2 : 1;

        static bool LegacyWardMastered(OwnedSkill ward) => ward.mastery;

        internal static float WardBurstRadius(OwnedSkill s) => SkillTracks.Radius(s) * (BreakingWard(s) ? BreakingWardRadius : 1f);
        internal static float ShieldShare(OwnedSkill s) => SkillTracks.AegisShare(s) * (BloodDebt(s) ? BloodDebtShare : 1f);
        internal static float ShieldSeepRadius(OwnedSkill s) => SeepingShield(s) && Forks.Has("aegis.a.wideseep") ? WideSeepRadius : SeepRadius;

        static void TickBulwark(Hero h, Vector3 p)
        {
            var bul = S("bulwark");
            if (bul != null)
            {
                int max = WardChargeLimit(bul);
                if (bulwarkCharges < max && Time.time >= bulwarkAt) { bulwarkCharges++; bulwarkAt = Time.time + SkillTracks.Every(bul); }
                if (SecondWard(bul))
                {
                    if (bulwarkFx) { FxPool.Stop(bulwarkFx, 0f); bulwarkFx = null; }
                    int count = Mathf.Min(bulwarkCharges, max);
                    for (int i = 0; i < secondWardPlates.Length; i++)
                    {
                        if (i >= count || !secondWardPlates[i] || !secondWardPlates[i].HeldBy(h))
                            StopSecondWardPlate(i);
                    }
                    if (count > 0 && !secondWardPlates[0])
                    {
                        Vector3 forward = CameraRig.I ? CameraRig.I.Forward : h.transform.forward;
                        secondWardYaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg + 104f;
                        secondWardOrbitAt = Time.time;
                    }
                    for (int i = 0; i < count; i++)
                    {
                        float yaw = secondWardYaw + (Time.time - secondWardOrbitAt) * 28f + i * (360f / count);
                        if (!secondWardPlates[i])
                        {
                            secondWardPlates[i] = KnightFxFork.SecondWardPlate4(h, yaw);
                            // A4: a held lease, so the FX budget never recycles a plate the hero still carries
                            if (secondWardPlates[i]) FxPool.Hold(secondWardPlates[i].gameObject);
                        }
                        else secondWardPlates[i].AimAt(yaw);
                    }
                    if (bulwarkCharges > 0 && Forks.Has("bulwark.a.lightstep"))
                        Forks.Haste("lightstep", 1.12f, .25f);
                    return;
                }
                // round 15 (VFX): the ward shows its charges: ward_iron_t2 holds two
                string wk = bulwarkCharges >= 2 && Library.Fx("ward_iron_t2") ? "ward_iron_t2" : "ward_iron";
                if (bulwarkFx && bulwarkCharges > 0 && wk != bulwarkKey) { FxPool.Stop(bulwarkFx, 0f); bulwarkFx = null; }
                if (bulwarkCharges > 0 && (!bulwarkFx || !bulwarkFx.activeInHierarchy)) { bulwarkFx = FxPool.Play(wk, p + Vector3.up * 0.1f, Quaternion.identity, 1f, 30f, default, h.transform); bulwarkKey = wk; }
                if (bulwarkCharges == 0 && bulwarkFx) { FxPool.Stop(bulwarkFx, 0f); bulwarkFx = null; }
            }
            ClearSecondWardPlates();
        }

        static void ClearSecondWardPlates()
        {
            for (int i = 0; i < secondWardPlates.Length; i++) StopSecondWardPlate(i);
        }

        static void StopSecondWardPlate(int slot)
        {
            if (secondWardPlates[slot]) FxPool.Stop(secondWardPlates[slot].gameObject, 0f);
            secondWardPlates[slot] = null;
        }

        static void BreakSecondWardPlate(Hero hero, Vector3 origin, Vector3? attackerAt)
        {
            Vector3 from = Flat(attackerAt.GetValueOrDefault(origin + hero.transform.forward) - origin);
            if (from.sqrMagnitude < .0001f) from = Flat(hero.transform.forward);
            int slot = -1;
            float best = float.NegativeInfinity;
            for (int i = 0; i < secondWardPlates.Length; i++)
            {
                var plate = secondWardPlates[i];
                if (!plate || !plate.HeldBy(hero)) continue;
                float towardHit = Vector3.Dot(from, Flat(plate.transform.position - origin));
                if (towardHit <= best) continue;
                best = towardHit;
                slot = i;
            }
            if (slot < 0)
            {
                KnightFxFork.SecondWardSparks4(origin + Vector3.up * 1.1f + from.normalized * .95f, .65f);
                return;
            }

            secondWardPlates[slot].Break(last: bulwarkCharges == 0);
            for (int i = slot; i < secondWardPlates.Length - 1; i++)
                secondWardPlates[i] = secondWardPlates[i + 1];
            secondWardPlates[secondWardPlates.Length - 1] = null;

            // Anchor the new formation on the first surviving plate.
            if (secondWardPlates[0])
            {
                secondWardYaw = secondWardPlates[0].Yaw;
                secondWardOrbitAt = Time.time;
            }
        }

        static void TickAegis(Hero h, Vector3 p)
        {
            var aeg = S("aegis");
            if (aeg != null)
            {
                float cap = AegisCap(h, aeg);
                bool debt = BloodDebt(aeg);
                bool seep = SeepingShield(aeg);
                bool path = debt || seep;
                bool show = aegisFill > (path ? 0f : cap * 0.1f);
                string key = path ? KnightFxFork.AegisShellKey4(seep, aegisFill >= cap * .5f) : "aegis.shell";
                if (aegisFx && (!show || key != aegisKey))
                {
                    FxPool.Stop(aegisFx, 0f);
                    aegisFx = null;
                }
                bool showNewShell = show && (!aegisFx || !aegisFx.activeInHierarchy);
                bool seepPulse = seep && aegisFill > 0f && Time.time >= seepAt;
                bool first = path && (showNewShell || seepPulse) &&
                    KnightFxFork.BeginCast4(h, aeg, p, playSideSound: false);
                if (first) Forks.SideSound(aeg, p);
                if (showNewShell)
                {
                    aegisKey = key;
                    aegisFx = path ? KnightFxFork.AegisShell4(key, h, p, first) : KnightFx.AegisShell(p, h.transform);
                }

                if (aegisFill <= 0f) return;
                if (seep && Forks.Has("aegis.a.fed")) Forks.Mend("fed", 1.25f, .25f);
                if (debt && aegisFill >= cap && Forks.Has("aegis.b.sworn")) Forks.Fury("sworn", 1.15f, .25f);
                // This Mastery is still dealt to the Sorcerer.
                if ((seep || !PathWards && LegacyWardMastered(aeg)) && Time.time >= seepAt)
                {
                    seepAt = Time.time + 1f;
                    if (seep) KnightFxFork.AegisDrip4(p, KnightFx.Flat(h.transform.forward).normalized, first);
                    // Area takes the total for a three-second Bleed. Seeping Shield specifies damage per second.
                    Skills.Area(p, ShieldSeepRadius(aeg), 0f, p, aeg, bleed: Power(aeg, h) * (seep ? .9f : .3f));
                }
            }
        }

        static float WardHit(Hero h, float dmg, Vector3? attackerAt)
        {
            var bul = S("bulwark");
            if (bul != null && bulwarkCharges > 0)
            {
                SpendWard(h, bul, h.transform.position, attackerAt);
                return 0f;
            }
            var aeg = S("aegis");
            if (aeg != null && aegisFill > 0)
            {
                float soak = Mathf.Min(aegisFill, dmg); aegisFill -= soak; dmg -= soak;
                if (BloodDebt(aeg))
                {
                    aegisSoakedSinceBreak += soak;
                    if (aegisFill <= 0f)
                    {
                        float borrowed = aegisSoakedSinceBreak;
                        aegisSoakedSinceBreak = 0f;
                        ResolveAegisBurst(h, aeg, borrowed);
                    }
                }
            }
            return dmg;
        }

        static void RollBreakingWard(Hero h, Vector3 dir)
        {
            var bul = S("bulwark");
            if (!On || !BreakingWard(bul) || bulwarkCharges <= 0) return;
            SpendWard(h, bul, h.transform.position);
        }

        static void SpendWard(Hero h, OwnedSkill bul, Vector3 origin, Vector3? attackerAt = null)
        {
            bulwarkCharges--;
            float power = Power(bul, h) * WardBurstPower;
            Fired("bulwark", power);
            if (bulwarkCharges < WardChargeLimit(bul) && bulwarkAt < Time.time)
                bulwarkAt = Time.time + SkillTracks.Every(bul);
            float r = WardBurstRadius(bul);
            if (BreakingWard(bul))
            {
                FxPool.Stop(bulwarkFx, 0f);
                bulwarkFx = null;
                bool first = KnightFxFork.BeginCast4(h, bul, origin);
                KnightFxFork.WardBreak4(origin, r * Stats.Area, first);
                BreakingWardHit(bul, origin, r, power);
                if (Forks.Has("bulwark.b.openmoment")) Forks.Untouchable("openmoment", OpenMomentSeconds);
            }
            else
            {
                if (SecondWard(bul))
                {
                    KnightFxFork.BeginCast4(h, bul, origin);
                    BreakSecondWardPlate(h, origin, attackerAt);
                }
                else
                {
                    FxPool.Play("ward_iron_end", origin + Vector3.up * 0.1f, Quaternion.identity, 1f, 2f);
                    if (PathWards) KnightFxFork.BaseWardBreak4(origin, r);
                    else FxPool.PlayKnightPart("burst_iron", origin + Vector3.up * 0.5f, Quaternion.identity, r / 1.5f, 1.5f);
                }
                Skills.Area(origin, r, power, origin, bul, stagger: true, knock: 2f);
            }
            Techniques.ShakeContact(bul, origin);
        }

        static void BreakingWardHit(OwnedSkill bul, Vector3 origin, float radius, float power)
        {
            bool stun = Forks.Has("bulwark.b.stunningbreak");
            int kills = 0;
            if (Horde.I)
            {
                var hits = new List<Enemy>();
                Horde.I.Query(origin, radius * Stats.Area, hits);
                foreach (var e in hits)
                {
                    var state = e.state;
                    float flinchAt = e.flinchFreeAt, staggerAt = e.staggerFreeAt;
                    if (Skills.HitOne(e, origin, power, bul, true, BreakingWardThrow, 0f, 0, 0f)) kills++;
                    if (stun) Techniques.SetAcceptedStaggerDuration(e, state, flinchAt, staggerAt, StunningBreakSeconds);
                }
            }
            if (kills < QuickMendKills || !Forks.Has("bulwark.b.quickmend")) return;
            bulwarkCharges = Mathf.Min(bulwarkCharges + 1, WardChargeLimit(bul));
            bulwarkAt = 0f;
        }

        static void ForkWardKill(Enemy e)
        {
            if (!PathWards) return;
            var bul = S("bulwark");
            if (SecondWard(bul) && bulwarkCharges < WardChargeLimit(bul) && bulwarkAt > Time.time && Forks.Has("bulwark.a.fedbythefallen"))
                bulwarkAt = Mathf.Max(Time.time, bulwarkAt - FallenRecharge);

            var aeg = S("aegis");
            var h = Hero.I;
            if (SeepingShield(aeg) && h && e.Bleeding && Forks.Has("aegis.a.thirsting") &&
                Flat(e.Pos - h.transform.position).sqrMagnitude <= ThirstingRadius * ThirstingRadius)
                OnOverheal(h, h.HpMax * ThirstingShare, shakeOnBurst: false);
        }

        static void FlaskOfBlood(Hero h)
        {
            var aeg = S("aegis");
            if (!On || !BloodDebt(aeg) || !Forks.Has("aegis.b.flaskofblood")) return;
            OnOverheal(h, AegisCap(h, aeg));
        }

        static float AegisCap(Hero h, OwnedSkill s) => h.HpMax * ShieldShare(s);

        /// Healing past full life fills the Crimson Aegis; full, it bursts.
        public static void OnOverheal(Hero h, float extra, bool shakeOnBurst = true)
        {
            var s = S("aegis");
            if (!On || s == null || extra <= 0) return;
            if (aegisBursting) return;   // round 15: the burst's own life steal must not refill and burst again (stack overflow)
            if (aegisFill <= 0f) GMAudio.Play("aegis.fill", h.transform.position);
            aegisFill += extra;
            float cap = AegisCap(h, s);
            if (BloodDebt(s))
            {
                aegisFill = Mathf.Min(cap, aegisFill);
                return;
            }
            if (aegisFill < cap) return;
            aegisFill = 0f;
            ResolveAegisBurst(h, s, cap, shakeOnBurst);
        }
        static bool aegisBursting;

        static void ResolveAegisBurst(Hero h, OwnedSkill s, float amount, bool shake = true)
        {
            if (aegisBursting) return;
            aegisBursting = true;
            try
            {
                Fired("aegis", AegisBurstDamage(h, s, amount));
                AegisBurst(h, s, amount, shake);
            }
            finally { aegisBursting = false; }
        }

        static float AegisBurstDamage(Hero h, OwnedSkill s, float amount) =>
            Power(s, h) + (!BloodDebt(s) || Forks.Has("aegis.b.paidinfull") ? amount * AegisSoakPower : 0f);

        static void AegisBurst(Hero h, OwnedSkill s, float amount, bool shake)
        {
            Vector3 p = h.transform.position;
            float r = SkillTracks.Radius(s);
            bool debt = BloodDebt(s);
            bool first = false;
            if (debt || SeepingShield(s))
            {
                FxPool.Stop(aegisFx, 0f);
                aegisFx = null;
                first = KnightFxFork.BeginCast4(h, s, p);
            }
            KnightFxFork.AegisBreak4(p + Vector3.up * .8f, r * (debt ? BloodDebtBreakScale : 1f), first, debt);
            Skills.Area(p, r, AegisBurstDamage(h, s, amount), p, s, knock: debt ? 0f : 1.2f,
                bleed: debt ? 0f : Power(s, h) * 0.6f);
            // Passive heals can still fill and burst the ward during a kill or damage tick.
            if (shake) Techniques.ShakeContact(s, p);
        }
    }
}
