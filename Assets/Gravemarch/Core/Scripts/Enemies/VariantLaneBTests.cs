#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Lane B editor test (no play mode): the six behaviours on today's bodies (Grave Guard, Gargoyle, Tomb-bearer,
    /// Ember Runner, Risen Soldiers), driven by hand with Step(dt, now). Real prefabs from the Library when they load,
    /// else a bare body. Writes pass/fail and the measured numbers.
    public static class VariantLaneBTests
    {
        static readonly List<GameObject> made = new();
        static StringBuilder log;
        static int fails;

        static void Check(bool ok, string what) { log.AppendLine((ok ? "PASS " : "FAIL ") + what); if (!ok) fails++; }

        static Enemy Body(EnemyKind k, Vector3 at, float yaw = 0f)
        {
            GameObject go = null;
            var m = k.models != null && k.models.Length > 0 ? Library.GetModel(k.models[0]) : null;
            if (m != null && m.prefab) go = UnityEngine.Object.Instantiate(m.prefab);
            if (!go) go = new GameObject(k.name + " (bare)");
            go.name += " [laneB test]";
            made.Add(go);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var e = go.GetComponent<Enemy>() ?? go.AddComponent<Enemy>();
            e.Setup(k, m, 1f, 1f);
            return e;
        }

        public static string Run(out int failures)
        {
            log = new StringBuilder(); fails = 0;
            log.AppendLine($"Lane B variant behaviours, editor test {DateTime.Now:yyyy-MM-dd HH:mm}");
            Vector3? hero = new Vector3(0, 0, 20);
            EnemyVariant.HeroOverride = () => hero;
            float now = Time.time;   // Enemy stamps diedAt/landsAt with Time.time
            try
            {
                var guardK = EnemyKind.Skeleton.With("armoured", "Grave Guard", new[] { "GraveGuard" }, 1.05f);
                var gargK = EnemyKind.CinderBrute.With("gargoyle", "Gargoyle", new[] { "CH_Gargoyle" }, 1.12f);
                var tombK = EnemyKind.PaleBrute.With("brute", "Tomb-bearer", new[] { "TombBearer" }, 1.15f * 1.35f);
                var runK = EnemyKind.CinderRunner;
                var soldierK = EnemyKind.Skeleton;
                log.AppendLine($"assets: {(VariantAssets.I ? "Resources/EnemyVariantAssets loaded" : "MISSING")}");

                // 1. ShieldBlock: hero in front (+Z), the guard faces +Z
                {
                    var e = Body(guardK, Vector3.zero, 0f);
                    log.AppendLine($"ShieldBlock body: {e.name}, hp {e.maxHp}");
                    var sb = e.gameObject.AddComponent<ShieldBlock>();
                    ShieldBlock.BlockedHits = 0;
                    hero = new Vector3(0, 0, 3);
                    sb.Step(0.02f, now);
                    Check(e.warded, "ShieldBlock: warded while unused and hero in front");
                    float hp0 = e.hp;
                    e.Hurt(10f, hero.Value, false, 0f);
                    sb.Step(0.02f, now);
                    Check(Mathf.Approximately(e.hp, hp0) && ShieldBlock.BlockedHits == 1, $"ShieldBlock: first front hit blocked (hp {hp0} -> {e.hp}, blocked {ShieldBlock.BlockedHits})");
                    Check(!e.warded && sb.BlocksLeft == 0, "ShieldBlock: block spent, ward off");
                    e.Hurt(10f, hero.Value, false, 0f);
                    Check(e.hp < hp0, $"ShieldBlock: second front hit lands (hp {e.hp})");
                    // a fresh guard hit from behind first: no block, block kept
                    var e2 = Body(guardK, new Vector3(10, 0, 0), 0f);
                    var sb2 = e2.gameObject.AddComponent<ShieldBlock>();
                    hero = new Vector3(10, 0, -3);
                    sb2.Step(0.02f, now);
                    float h2 = e2.hp;
                    e2.Hurt(10f, hero.Value, false, 0f);
                    sb2.Step(0.02f, now);
                    Check(e2.hp < h2 && sb2.BlocksLeft == 1 && ShieldBlock.BlockedHits == 1, $"ShieldBlock: hit from behind not blocked (hp {h2} -> {e2.hp}), block kept ({sb2.BlocksLeft})");
                }

                // 2. HalberdReach
                {
                    var e = Body(guardK, new Vector3(20, 0, 0));
                    float before = e.kind.range * e.scaleMul, tellBefore = e.kind.tell;
                    var hr = e.gameObject.AddComponent<HalberdReach>();
                    hr.Step(0.02f, now);
                    float reach = e.MeleeAttackDistance - Hero.ContactRadius;
                    Check(Mathf.Abs(reach - 2.6f) < 0.01f, $"HalberdReach: reach {before:0.00} m -> {reach:0.00} m (swing starts at {e.MeleeAttackDistance:0.00} m centre distance)");
                    Check(e.kind.tell > tellBefore + 0.01f, $"HalberdReach: wind-up {tellBefore:0.00} s -> {e.kind.tell:0.00} s");
                    Check(guardK.range == EnemyKind.Skeleton.range, "HalberdReach: the shared roster kind is unchanged");
                    // reuse: a new life keeps the derived numbers
                    e.Setup(guardK, e.model, 1f, 1f); hr.Step(0.02f, now);
                    Check(Mathf.Abs(e.kind.range * e.scaleMul - 2.6f) < 0.01f, "HalberdReach: reapplied on a pooled body's next life");
                    float stopAt = e.kind.range * e.scaleMul * 0.85f + Hero.ContactRadius, guardSwingFrom = EnemyKind.Skeleton.range * guardK.scale + Hero.ContactRadius;
                    Check(stopAt > guardSwingFrom - 0.05f, $"HalberdReach: it closes to {stopAt:0.00} m and swings from there; a Guard must come to {guardSwingFrom:0.00} m (one rank behind)");
                }

                // 3. SentinelWake on a Gargoyle
                {
                    var e = Body(gargK, new Vector3(40, 0, 0));
                    var sw = e.gameObject.AddComponent<SentinelWake>();
                    SentinelWake.Wakes = 0;
                    var rot = e.transform.rotation;
                    hero = new Vector3(40, 0, 25);
                    for (int i = 0; i < 10; i++) sw.Step(0.1f, now + i * 0.1f);
                    Check(sw.Asleep && e.held, "SentinelWake: asleep and held with the hero 25 m off");
                    float woke = -1f;
                    for (float d = 25f; d >= 3f; d -= 0.25f)
                    {
                        hero = new Vector3(40, 0, d);
                        sw.Step(0.05f, now + 2f);
                        if (!sw.Asleep) { woke = d; break; }
                    }
                    Check(woke > 9.7f && woke <= 10.01f && !e.held, $"SentinelWake: woke with the hero at {woke:0.00} m (cause {SentinelWake.LastWakeCause})");
                    var e2 = Body(gargK, new Vector3(60, 0, 0));
                    var sw2 = e2.gameObject.AddComponent<SentinelWake>();
                    hero = new Vector3(60, 0, 30);
                    sw2.Step(0.05f, now);
                    e2.Hurt(5f, hero.Value, false, 0f);
                    sw2.Step(0.05f, now + 0.1f);
                    Check(!sw2.Asleep && SentinelWake.LastWakeCause == "hit", "SentinelWake: a hit from 30 m wakes it");
                }

                // 4. CoffinRise on a Tomb-bearer body
                {
                    var e = Body(tombK, new Vector3(80, 0, 0));
                    var cr = e.gameObject.AddComponent<CoffinRise>();
                    int asked = 0; Vector3 where = default;
                    CoffinRise.RaiseOverride = (p, n, r) => { asked += n; where = p; };
                    cr.Step(0.02f, now);
                    e.Die(new Vector3(80, 0, 5));
                    cr.Step(0.02f, now);
                    Check(asked == 0, "CoffinRise: nothing before the body lands");
                    float t = now; while (asked == 0 && t < now + 5f) { t += 0.05f; cr.Step(0.05f, t); }
                    Check(asked == 4 && Vector3.Distance(where, new Vector3(80, 0, 0)) < 0.01f, $"CoffinRise: {asked} Risen Soldiers raised {t - now:0.00} s after death (body lands at +{e.landsAt - e.diedAt:0.00} s)");
                    CoffinRise.RaiseOverride = null;
                }

                // 5. BellToll on a Tomb-bearer body
                {
                    BellToll.ResetForTests();
                    var bell = Body(tombK, new Vector3(100, 0, 0));
                    var bt = bell.gameObject.AddComponent<BellToll>();
                    var near = new List<Enemy>();
                    for (int i = 0; i < 3; i++) near.Add(Body(soldierK, new Vector3(100 + 3 * (i + 1), 0, 0)));
                    var far = Body(soldierK, new Vector3(100, 0, 12));
                    var other = Body(guardK, new Vector3(100, 0, -4));
                    bt.Step(0.02f, now);
                    float baseSpeed = soldierK.speed * Horde.SpeedMul;
                    bell.atkStruck++;
                    bt.Step(0.02f, now);
                    bool allNear = near.TrueForAll(o => Mathf.Abs(o.speedAbs - baseSpeed * 1.2f) < 0.01f);
                    Check(allNear && BellToll.LastHasted == 3, $"BellToll: {BellToll.LastHasted} soldiers within 10 m at {near[0].speedAbs:0.00} m/s (base {baseSpeed:0.00}, x{BellToll.LastMultiplier:0.00})");
                    Check(far.speedAbs < 0f && other.speedAbs < 0f, "BellToll: soldier at 12 m and a Guard at 4 m untouched");
                    BellToll.TickHaste(0.1f, now + 2.9f);
                    Check(near[0].speedAbs > 0f, "BellToll: still fast at 2.9 s");
                    BellToll.TickHaste(0.1f, now + 3.01f);
                    Check(near.TrueForAll(o => o.speedAbs < 0f) && BellToll.Active == 0, "BellToll: back to normal at 3.0 s");
                    // a second slam inside the window refreshes, never stacks
                    bell.atkStruck++; bt.Step(0.02f, now + 10f);
                    bell.atkStruck++; bt.Step(0.02f, now + 11f);
                    Check(Mathf.Abs(near[0].speedAbs - baseSpeed * 1.2f) < 0.01f, "BellToll: two tolls do not stack (still x1.2)");
                    BellToll.TickHaste(0.1f, now + 13.5f);
                    Check(near[0].speedAbs > 0f, "BellToll: the second toll refreshed the 3 s");
                    BellToll.TickHaste(0.1f, now + 14.05f);
                    Check(near[0].speedAbs < 0f, "BellToll: ends 3 s after the last toll");
                }

                // 6. PyreFire on an Ember Runner
                {
                    PyreFire.ResetForTests();
                    PyreFire.BurnTicks = 0; PyreFire.BurnShareTotal = 0f;
                    var e = Body(runK, new Vector3(120, 0, 0));
                    var pf = e.gameObject.AddComponent<PyreFire>();
                    float burnt = 0f;
                    PyreFire.HeroBurnOverride = s => burnt += s;
                    hero = new Vector3(120.5f, 0, 0);
                    pf.Step(0.02f, now);
                    e.Die(new Vector3(121, 0, 0));
                    pf.Step(0.02f, now);
                    Check(PyreFire.Live == 1, "PyreFire: a patch on death");
                    float gone = -1f;
                    for (int i = 1; i <= 60; i++) { float t = now + i * 0.05f; PyreFire.TickPatches(0.05f, t); if (gone < 0f && PyreFire.Live == 0) gone = t - now; }
                    Check(Mathf.Abs(gone - 2f) < 0.051f, $"PyreFire: patch gone after {gone:0.00} s");
                    Check(PyreFire.BurnTicks == 4 && Mathf.Abs(burnt - 0.1f) < 0.001f, $"PyreFire: hero standing in it burnt {PyreFire.BurnTicks} times, {burnt * 100f:0.0}% of full health");
                    // out of it: no burn
                    PyreFire.BurnTicks = 0;
                    var e2 = Body(runK, new Vector3(140, 0, 0));
                    var pf2 = e2.gameObject.AddComponent<PyreFire>();
                    hero = new Vector3(142f, 0, 0);
                    pf2.Step(0.02f, now); e2.Die(hero.Value); pf2.Step(0.02f, now);
                    for (int i = 1; i <= 60; i++) PyreFire.TickPatches(0.05f, now + i * 0.05f);
                    Check(PyreFire.BurnTicks == 0, "PyreFire: hero 2 m away is not burnt (radius 1.4 m)");
                    PyreFire.HeroBurnOverride = null;
                }
                log.AppendLine($"effects requested {VariantFx.Played}, sounds requested {VariantFx.Sounds}");
            }
            catch (Exception ex) { fails++; log.AppendLine("FAIL exception: " + ex); }
            finally
            {
                EnemyVariant.HeroOverride = null;
                foreach (var go in made) if (go) UnityEngine.Object.DestroyImmediate(go);
                made.Clear();
                for (int i = Enemy.All.Count - 1; i >= 0; i--) if (!Enemy.All[i]) Enemy.All.RemoveAt(i);
            }
            log.AppendLine(fails == 0 ? "RESULT: all passed" : $"RESULT: {fails} failed");
            failures = fails;
            return log.ToString();
        }
    }
}
#endif
