using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Gravemarch.Core.SorcererFx;

namespace Gravemarch.Core
{
    public partial class SorcererCombat
    {
        const float WitchmarkCurse = 8f;
        const float PlagueParticleDensity = .4f;
        const float ForkedFallParticleDensity = .48f;
        const string PlagueDartSource = "witchmark.b.dart";
        const string PlagueRotSource = "witchmark.b.rot";
        readonly Queue<float> plagueLaunches = new();
        readonly HashSet<int> plagueInFlight = new();
        bool plagueFirstCast;
        OwnedSkill rotOwner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BindRot()
        {
            Forks.Ticked -= TickRot;
            Forks.Ticked += TickRot;
        }

        static void TickRot(Hero hero, float dt)
        {
            var combat = Active;
            if (!IsSorcerer || !combat || !hero || hero.Dead || GameState.Flow != FlowState.Battle ||
                !combat.battle || combat.battle.over || combat.rotOwner != null) return;
            combat.EnsureRot(Battle.Build?.Owned("witchmark"));
        }

        void CastMark(OwnedSkill s, Vector3 aim)
        {
            // The common track still provides the Speed and Quick Hands multipliers.
            s.cd = s.lastCdTotal = SkillTracks.Every(s);   // base 2.5 s now lives in SkillTracks
            bool first = BeginFrostHexPath(s);
            bool second = Forks.A(s);
            if (Forks.B(s))
            {
                plagueFirstCast |= first;
                EnsureRot(s);
            }
            else plagueFirstCast = false;

            var victims = Nearby(Origin, 14f);
            if (victims.Count == 0) return;
            bool hunt = second && s.side.Contains("witchmark.a.hunt");
            if (hunt)
            {
                var strongest = victims.OrderByDescending(foe => foe.kind.boss ? 2 : foe.kind.elite || foe.kind.captain ? 1 : 0)
                    .ThenByDescending(foe => foe.maxHp).First();
                victims.Remove(strongest);
                victims.Insert(0, strongest);
            }
            int count = 1 + Stats.ExtraProjectiles + (second ? s.side.Contains("witchmark.a.third") ? 2 : 1 : 0);
            if (!second) count = Mathf.Min(count, victims.Count);
            bool twice = second && s.side.Contains("witchmark.a.twice");
            var palm = Palm;
            float arrival = second ? Enumerable.Range(0, count)
                .Max(i => Vector3.Distance(palm, victims[i % victims.Count].Pos + Vector3.up)) / 14f : 0f;
            float side = Random.value < .5f ? -1f : 1f;
            for (int i = 0; i < count; i++)
            {
                float bow = second ? (i == 0 ? -2f : i == 1 ? 2f : 0f) : side * Random.Range(.5f, 1f);
                StartCoroutine(Mark(s, palm, victims[i % victims.Count], first: first, twice: twice,
                    bow: bow, large: hunt && i == 0, second: second, arrival: arrival, show: !second || i < 3));
                side = -side;
            }
        }

        void CastFall(OwnedSkill s, Enemy target)
        {
            var cast = new WitchfallCast
            {
                First = BeginFrostHexPath(s),
                Black = Forks.B(s),
                Forked = Forks.A(s),
                SandboxLook = SandboxPathLooks,
                Density = Forks.A(s) ? ForkedFallParticleDensity : 1f,
                Radius = Reach(s) * (Forks.A(s) && s.side.Contains("witchfall.a.wide") ? 2f : 1f)
            };
            var extra = new List<Enemy>();
            if (Forks.A(s))
            {
                int count = s.side.Contains("witchfall.a.four") ? 4 : 2;
                var near = Nearby(Origin, 12f);
                extra.AddRange(near.Where(foe => foe != target && foe.Cursed).Take(count));
                if (s.side.Contains("witchfall.a.any"))
                    extra.AddRange(near.Where(foe => foe != target && !foe.Cursed &&
                        Horizontal(foe.Pos - Origin).sqrMagnitude <= 100f).Take(count - extra.Count));
            }
            if (Valid(target)) StartCoroutine(Fall(s, target, cast, 0f, false));
            for (int i = 0; i < extra.Count; i++)
            {
                var foe = extra[i];
                StartCoroutine(Fall(s, foe, cast, (i + 1) * .15f, !foe.Cursed));
            }
        }

        IEnumerator Mark(OwnedSkill s, Vector3 start, Enemy target, bool first = false,
            bool twice = false, bool plague = false, float bow = 0f, bool large = false, bool second = false,
            float arrival = 0f, Vector3 launch = default, bool show = true)
        {
            if (!Valid(target)) yield break;
            int serial = target.serial;
            GameObject wisp = null, glints = null;
            float density = Forks.B(s) ? PlagueParticleDensity : 1f;
            var end = target.Pos + Vector3.up;
            var chord = end - start;
            if (bow == 0f && !second) bow = Random.Range(.5f, 1f) * (Random.value < .5f ? -1f : 1f);
            var side = Vector3.Cross(Vector3.up, Horizontal(chord).normalized);
            float lift = Random.Range(.2f, .4f);
            var leg = start;
            float seconds = Mathf.Max(.05f, arrival > 0f ? arrival : chord.magnitude / 14f);
            var initial = launch != Vector3.zero ? launch : second && bow != 0f ?
                Yaw(chord.normalized, Mathf.Sign(bow) * 35f) : chord.normalized;
            var last = start;
            try
            {
                if (show)
                {
                    wisp = PlayPath("witchmark.base.wisp", start, initial, first, multiplier: plague ? .6f : large ? 1f + 1f / 3f : 1f);
                    glints = PlayPath("witchmark.base.glints", start, initial, parent: wisp ? wisp.transform : null,
                        density: density);
                }
                for (float elapsed = 0f; ;)
                {
                    if (!BloodBoneLive || plague && !Forks.B(s)) yield break;
                    if (!Valid(target) || target.serial != serial)
                    {
                        if (plague) plagueInFlight.Remove(serial);
                        target = Nearby(last, 6f).FirstOrDefault(e => !e.Cursed &&
                            (!plague || !plagueInFlight.Contains(e.serial)));
                        if (!target) yield break;
                        serial = target.serial;
                        if (plague) plagueInFlight.Add(serial);
                        end = target.Pos + Vector3.up;
                        leg = last;
                        chord = end - leg;
                        side = Vector3.Cross(Vector3.up, Horizontal(chord).normalized);
                        initial = chord.normalized;
                        seconds = Mathf.Max(.05f, chord.magnitude / 14f);
                        elapsed = 0f;
                    }
                    end = target.Pos + Vector3.up;
                    float t = Mathf.Clamp01(elapsed / seconds);
                    float sweep = second ? Mathf.Min(Mathf.Abs(bow),
                        chord.magnitude * Mathf.Tan(35f * Mathf.Deg2Rad) * t * (1f - t)) * Mathf.Sign(bow)
                        : bow * 4f * t * (1f - t);
                    var point = Vector3.Lerp(leg, end, t) + side * sweep + Vector3.up * (lift * 4f * t * (1f - t));
                    if (launch != Vector3.zero)
                        point += (initial - chord.normalized) * Mathf.Min(1.6f, chord.magnitude * .5f) * (t * (1f - t) * (1f - t) * 4f);
                    var heading = point - last;
                    if (wisp) wisp.transform.SetPositionAndRotation(point, Face(heading.sqrMagnitude > .0001f ? heading : initial));
                    if (!wisp && glints) glints.transform.SetPositionAndRotation(point, Face(heading));
                    last = point;
                    if (t >= 1f) break;
                    yield return null;
                    elapsed += Time.deltaTime;
                }
                var aim = (end - start).normalized;
                SorcererTarget?.Invoke(s.def.id, end);
                GMAudio.Play("witchmark.hit", end);
                bool doubleStar = twice && target.Cursed;
                if (show)
                {
                    float scale = plague ? .6f : 1f;
                    PlayPath("witchmark.base.star", end, aim, first, .08f, multiplier: scale);
                    PlayPath("witchmark.chip", end, aim, first, .55f, multiplier: scale, density: density);
                    if (second)
                    {
                        float seal = doubleStar ? 2.4f / 1.4f : 1f;
                        PlayPath("witchmark.a.flash", end, aim, first, .1f, multiplier: seal);
                        PlayPath("witchmark.a.spray", end, aim, first, .55f, multiplier: seal);
                        var mark = PlayFrostHexPath("witchmark.a.seal", end, Vector3.forward, first, .9f,
                            parent: target.transform, warmup: 1f, multiplier: seal);
                        if (mark) StartCoroutine(TurnWitchfallScorch(mark));
                    }
                }
                float curse = WitchmarkCurse * (Forks.B(s) && s.side.Contains("witchmark.b.grip") ? 2f : 1f);
                if (plague)
                {
                    target.ApplyCurse(curse);
                    PlagueDamage(s, target, start, .4f / 1.5f, PlagueDartSource);
                }
                else Strike(s, target, start, doubleStar ? 2f : 1f, curse: curse);
            }
            finally
            {
                LeavePathTrail(glints, .5f);
                if (wisp) Destroy(wisp);
                if (plague) plagueInFlight.Remove(serial);
            }
            if (target && target.serial == serial && target.Alive && target.Cursed && markedSeekers.Add(serial))
                yield return SeekerBrand(target, serial, plague ? .6f : 1f, first);
        }

        readonly HashSet<int> markedSeekers = new();
        IEnumerator SeekerBrand(Enemy foe, int serial, float scale = 1f, bool first = false)
        {
            float height = foe.model != null ? foe.model.height * foe.scaleMul : 1.9f;
            float density = markedSeekers.Count <= 12 ? 1f : .4f;
            if (Forks.B(Battle.Build?.Owned("witchmark"))) density *= PlagueParticleDensity;
            var brand = PlayWitchmarkBrand(foe.Pos + Vector3.up * (height * .64f), foe.transform, scale, first, density);
            float angle = 0f;
            try
            {
                while (foe && foe.serial == serial && foe.Alive && foe.Cursed)
                {
                    angle += Time.deltaTime * (rotOwner != null && Forks.B(rotOwner) &&
                        rotOwner.side.Contains("witchmark.b.rot") ? 240f : 120f);
                    if (brand) brand.transform.rotation = Quaternion.Euler(0, angle, 0);
                    yield return null;
                }
            }
            finally
            {
                if (brand) Destroy(brand);
                markedSeekers.Remove(serial);
            }
        }

        internal void MarkDeath(Enemy e)
        {
            var mark = Battle.Build?.Owned("witchmark");
            if (!IsSorcerer || !e || !e.Cursed || mark == null) return;
            Vector3 corpse = e.Pos;
            Vector3 start = corpse + Vector3.up;
            if (!Forks.B(mark))
            {
                foreach (var other in Nearby(corpse, DomainRules.ContagionRadius).Where(foe => foe != e && !foe.Cursed)
                    .Take(SkillTracks.CurseJumps(mark)))
                    StartCoroutine(Mark(mark, start, other, twice: Forks.A(mark) && mark.side.Contains("witchmark.a.twice")));
                return;
            }

            float now = Time.time;
            while (plagueLaunches.Count > 0 && plagueLaunches.Peek() <= now - 1f) plagueLaunches.Dequeue();
            int cap = Mathf.Min(6 + 2 * Up(mark, SkillTracks.Count), 12 - plagueLaunches.Count);
            if (cap <= 0) return;
            float radius = mark.side.Contains("witchmark.b.far") ? 6f : 4f;
            var targets = Nearby(corpse, radius).Where(foe => foe != e && !foe.Cursed && !plagueInFlight.Contains(foe.serial))
                .Take(cap).ToArray();
            if (targets.Length == 0) return;
            var at = GroundAt(corpse);
            PlayPath("witchmark.b.flash", at + Vector3.up * .25f, Vector3.forward, plagueFirstCast, .1f);
            PlayPath("witchmark.b.spray", at + Vector3.up * .25f, Vector3.forward, plagueFirstCast, .5f,
                density: PlagueParticleDensity);
            PlayFrostHexPath("witchmark.b.pillar", at, Vector3.forward, plagueFirstCast, .8f, warmup: 1f);
            plagueFirstCast = false;
            for (int i = 0; i < targets.Length; i++)
            {
                var target = targets[i];
                plagueLaunches.Enqueue(now);
                plagueInFlight.Add(target.serial);
                AutoPilot.I?.RecordSorcererPlagueDart();
                var heading = Yaw(Forward, 360f * i / targets.Length);
                StartCoroutine(Mark(mark, start, target, plague: true, launch: heading, show: i < 6));
            }
        }

        void EnsureRot(OwnedSkill skill)
        {
            if (!Forks.B(skill) || !skill.side.Contains("witchmark.b.rot") || rotOwner == skill) return;
            rotOwner = skill;
            StartCoroutine(Rot(skill));
        }

        IEnumerator Rot(OwnedSkill skill)
        {
            var due = new Dictionary<int, float>();
            var marked = new List<Enemy>();
            var active = new HashSet<int>();
            var expired = new List<int>();
            var sampleInterval = new WaitForSeconds(.1f);
            try
            {
                while (rotOwner == skill && Forks.B(skill) && skill.side.Contains("witchmark.b.rot") &&
                    Caster && !Caster.Dead && battle && !battle.over)
                {
                    marked.Clear();
                    active.Clear();
                    float now = Time.time;
                    foreach (var foe in Enemy.All)
                    {
                        if (!foe || !foe.Alive || !foe.Cursed) continue;
                        active.Add(foe.serial);
                        if (markedSeekers.Add(foe.serial)) StartCoroutine(SeekerBrand(foe, foe.serial));
                        if (!due.TryGetValue(foe.serial, out float tick)) due.Add(foe.serial, now + 1f);
                        else if (now >= tick && Valid(foe))
                        {
                            marked.Add(foe);
                            due[foe.serial] = Mathf.Max(tick, now - .1f) + 1f;
                        }
                    }
                    expired.Clear();
                    foreach (int serial in due.Keys)
                        if (!active.Contains(serial)) expired.Add(serial);
                    foreach (int serial in expired) due.Remove(serial);
                    foreach (var foe in marked)
                        if (Valid(foe) && foe.Cursed) PlagueDamage(skill, foe, foe.Pos, .15f / 1.5f, PlagueRotSource);
                    yield return sampleInterval;
                }
            }
            finally { if (rotOwner == skill) rotOwner = null; }
        }

        void PlagueDamage(OwnedSkill s, Enemy foe, Vector3 p, float fraction, string source)
        {
            float hp = foe.hp;
            foe.Hurt(Damage(s) * fraction * Forks.HitMultiplier(foe, s.def.id), p, false, 0f, source: source);
            // The March recorder currently groups the two named sources as indirect Witchmark damage.
            string telemetrySource = source == PlagueDartSource ? AutoPilot.WitchmarkDart : AutoPilot.WitchmarkRot;
            AutoPilot.I?.RecordSorcererDamage(foe, telemetrySource, hp - foe.hp);
        }

        sealed class WitchfallCast
        {
            internal Vector3 LastStrike;
            internal bool HasStrike;
            internal bool Struck, First, Black;
            internal bool Forked, SandboxLook;
            internal float Radius, Density;
        }

        IEnumerator Fall(OwnedSkill s, Enemy target, WitchfallCast cast, float delay, bool openSky)
        {
            int serial = target.serial;
            Vector3 p = target.Pos;
            if (delay > 0) yield return new WaitForSeconds(delay);
            bool extra = delay > 0;
            bool TargetAlive() => Valid(target) && target.serial == serial;
            if (TargetAlive()) p = target.Pos;
            else if (!extra) yield break;
            float tellTime = cast.Black ? .3f : .35f;
            GameObject tell;
            if (cast.SandboxLook && cast.Black)
                tell = PlayPath("witchfall.b.sandbox.cloud", GroundAt(p), Vector3.forward, life: 1.2f);
            else
                tell = cast.Forked || cast.Black ? null : PlayWitchfallTell(GroundAt(p), tellTime);
            var dim = cast.Black && CameraRig.I
                ? new AtmosphereVolume("Black Sky", transform, CameraRig.I.cam, new Vector4(.89f, .85f, 1f, -.16f))
                : null;
            try
            {
                for (float t = 0; t < tellTime; t += Time.deltaTime)
                {
                    if (TargetAlive()) p = target.Pos;
                    else if (!extra) yield break;
                    dim?.SetWeight(Mathf.SmoothStep(0f, 1f, t / .15f));
                    if (tell)
                        tell.transform.SetPositionAndRotation(GroundAt(p), Quaternion.Euler(0, t * 180f, 0));
                    yield return null;
                }
            }
            finally
            {
                dim?.Release();
                if (tell)
                {
                    if (!TargetAlive() && !extra) Destroy(tell);
                    else if (!cast.Black) StartCoroutine(PersistWitchfallRune(tell, GroundAt(p)));
                }
            }
            bool mainAlive = TargetAlive();
            if (mainAlive) p = target.Pos;
            else if (!extra) yield break;
            SorcererTarget?.Invoke(s.def.id, p + Vector3.up);
            var ground = GroundAt(p);
            bool scar = cast.Black && s.side.Contains("witchfall.b.scar");
            if (cast.SandboxLook && cast.Black)
            {
                PlayPath("witchfall.b.sandbox.rain", ground, Vector3.forward, life: .95f);
                PlayPath("witchfall.b.sandbox.burst", ground + Vector3.up * .32f, Vector3.forward, cast.First, .78f);
                if (scar)
                    PlayPath("witchfall.b.sandbox.scar", ground + Vector3.up * .08f, Vector3.forward, life: 3f);
            }
            else if (cast.SandboxLook && cast.Forked)
            {
                var strike = PlayPath("witchfall.a.sandbox.strike", ground, Vector3.forward, cast.First && !extra, .28f);
                PlayPath("witchfall.a.sandbox.sparks", ground + Vector3.up * .16f, Vector3.forward, life: .42f);
                PlayPath("witchfall.a.sandbox.crack", ground + Vector3.up * .08f, Vector3.forward, life: .9f);
                var contact = p + Vector3.up;
                if (strike && cast.HasStrike) WitchfallBranch(strike, cast.LastStrike, contact);
                cast.LastStrike = contact;
                cast.HasStrike = true;
            }
            else if (cast.Black)
            {
                PlayPath("witchfall.b.flash", ground + Vector3.up * .25f, Vector3.forward, cast.First, .08f);
                PlayPath("witchfall.b.spray", ground, Vector3.forward, cast.First, .55f, density: .55f);
                PlayFrostHexPath("witchfall.b.column", ground, Vector3.forward, cast.First, .5f, warmup: 4.36f);
                var scorch = PlayFrostHexPath("witchfall.b.scorch", ground, Vector3.forward, cast.First, scar ? 3f : 1f);
                if (scorch) StartCoroutine(TurnWitchfallScorch(scorch));
            }
            else
            {
                if (cast.SandboxLook) PlayWitchfallBolt(ground, extra, .27f);
                else StartCoroutine(FlickerWitchfall(ground, extra));
                float scale = extra ? .75f : 1f;
                PlayPath("witchfall.spray", ground, Vector3.forward, cast.First, .55f, density: scale * cast.Density);
                PlayPath("witchfall.base.crown", ground, Vector3.forward, cast.First, .45f,
                    multiplier: scale, density: (extra ? .25f : 1f) * cast.Density);
                if (!extra) PlayPath("witchfall.cloud", ground, Vector3.forward, cast.First, .8f, density: cast.Density);
                if (extra)
                {
                    var from = cast.HasStrike ? cast.LastStrike : Origin + Vector3.up;
                    var to = p + Vector3.up;
                    PlayPath("witchfall.fork", (from + to) * .5f, to - from, life: .3f, density: cast.Density);
                    var arcs = PlayPath("witchfall.arc", to, Vector3.forward, life: .5f,
                        parent: mainAlive ? target.transform : null, density: 2f * cast.Density);
                    if (arcs) WitchfallBranch(arcs, from, to);
                }
                cast.LastStrike = p + Vector3.up;
                cast.HasStrike = true;
            }
            bool first = !cast.Struck;
            GMAudio.Play("witchfall.hit", p);
            cast.Struck = true;
            SpellImpact(s, p, level: first ? null : 2, punch: first);
            bool quake = cast.Black && s.side.Contains("witchfall.b.quake");
            float weight = cast.Black ? 2f : 1f;
            if (mainAlive)
            {
                float hp = target.hp;
                if (quake) target.Stagger(1f);
                float curseDamage = target.Cursed ? (cast.Black && s.side.Contains("witchfall.b.doom") ? 3f : 2f) : 1f;
                bool killed = Strike(s, target, p, weight * curseDamage, curse: openSky ? WitchmarkCurse : 0,
                    directContact: true);
                if (cast.Black && killed) s.cd = 0f;
                if (target.hp < hp) HoldSpellContact(s, new[] { target });
            }
            foreach (var e in Nearby(p, cast.Radius).Where(e => !mainAlive || e != target))
            {
                if (quake) e.Stagger(1f);
                Strike(s, e, p, weight * (e.Cursed ? .8f : .4f));
            }
            if (scar) StartCoroutine(BlackScar(s, GroundAt(p)));
        }

        static void WitchfallBranch(GameObject arcs, Vector3 from, Vector3 to)
        {
            var line = arcs.AddComponent<LineRenderer>();
            line.sharedMaterial = SorcererCatalogue.Current.strikeBranch;
            line.useWorldSpace = true;
            line.positionCount = 4;
            line.startWidth = .16f;
            line.endWidth = .055f;
            line.SetPositions(new[] { from, Vector3.Lerp(from, to, .38f) + Vector3.up * .38f,
                Vector3.Lerp(from, to, .68f) - Vector3.up * .12f, to });
            RecordDetail("witchfall.arc/discharge", line);
            Destroy(line, .3f);
        }

        IEnumerator FlickerWitchfall(Vector3 position, bool extra)
        {
            PlayWitchfallBolt(position, extra, .18f);
            yield return new WaitForSeconds(.12f);
            PlayWitchfallBolt(position, extra, .23f);
        }

        IEnumerator BlackScar(OwnedSkill s, Vector3 centre)
        {
            const float radius = 2f;
            var bodies = new List<Enemy>();
            var inside = new HashSet<int>();
            var previous = new HashSet<int>();
            float elapsed = 0, next = .5f;
            while (true)
            {
                bodies.Clear();
                Horde.I.Query(centre, radius + 1f, bodies);
                inside.Clear();
                bool tick = next <= Mathf.Min(elapsed, 3f);
                foreach (var foe in bodies)
                {
                    if (!Valid(foe) || Horizontal(foe.Pos - centre).sqrMagnitude > radius * radius) continue;
                    inside.Add(foe.serial);
                    if (!previous.Contains(foe.serial)) foe.ApplyCurse(WitchmarkCurse);
                    if (tick) Strike(s, foe, centre, .2f / 4f);
                }
                (inside, previous) = (previous, inside);
                if (tick) next += .5f;
                if (elapsed >= 3f) break;
                yield return null;
                elapsed += Time.deltaTime;
            }
        }
    }
}
