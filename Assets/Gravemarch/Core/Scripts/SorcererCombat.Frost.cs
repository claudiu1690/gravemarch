using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Gravemarch.Core.SorcererFx;

namespace Gravemarch.Core
{
    public partial class SorcererCombat
    {
        void CastGlacier(OwnedSkill s, Enemy target, Vector3 aim, bool hasClip)
        {
            bool first = BeginFrostHexPath(s);
            if (Forks.B(s))
            {
                var parking = StillHeartTarget(Origin, aim);
                StartCoroutine(StillHeart(s, GroundAt(parking), first));
                return;
            }
            var glacierPoint = Valid(target) && hasClip ? target.Pos : Origin + aim * 4;
            var direction = Horizontal(glacierPoint - Origin);
            var drift = direction.sqrMagnitude > .001f ? direction.normalized : Forward;
            if (direction.magnitude < SorcererProps.GlacierDiameter)
                glacierPoint = Origin + drift * SorcererProps.GlacierDiameter;
            if (hasClip && Hero.DensestCluster(Origin,12,out var crowd) > 0)
            {
                var through = Horizontal(crowd - glacierPoint);
                if (through.sqrMagnitude > .25f && Vector3.Dot(through,drift) > 0) drift = through.normalized;
            }
            StartCoroutine(Glacier(s, glacierPoint, drift, Forks.A(s), first));
        }

        int movingFieldCast;

        bool BeginFrostHexPath(OwnedSkill skill)
        {
            bool first = Forks.FirstCast(skill);
            if (first) Forks.FirstCastLight(Caster, skill);
            Forks.SideSound(skill, Head);
            return first;
        }

        void CastField(OwnedSkill s, Vector3 aim)
        {
            bool first = BeginFrostHexPath(s);
            var follow = Forks.B(s) ? Caster.transform : null;
            var centre = Origin;
            if (!follow && Hero.DensestCluster(Origin, 12, out centre) == 0) centre = Origin + aim * 4;
            var ground = GroundAt(centre);
            SorcererTarget?.Invoke(s.def.id, ground);
            StartCoroutine(Field(s, ground, follow, ++movingFieldCast, first));
        }

        IEnumerator Glacier(OwnedSkill s, Vector3 targetPoint, Vector3 aim, bool winter, bool first)
        {
            const float radius = SorcererProps.GlacierDiameter * .5f;
            var start = GroundAt(targetPoint) + Vector3.up * radius;
            float duration = 3 + .5f * Up(s, SkillTracks.Extra), next = .4f;
            var orb = Play("glacierheart.orb", start, aim, duration + 2f);
            ParticleSystem crust = null;
            try
            {
                var roll = orb ? orb.transform.Find("Rolling ice") : null;
                float visualScale = winter ? 1.25f * (first ? 1.25f : 1f) : 1f;
                if (orb && winter) RimeGlacier(orb, visualScale, first);
                crust = FrostWake(start, duration);
                if (crust) Signal("glacierheart.wake", crust.gameObject);
                var crustMesh = crust ? SorcererCatalogue.Current.crustParticle.bounds : default;
                Vector3 longAxis = crustMesh.size.y >= Mathf.Max(crustMesh.size.x,crustMesh.size.z) ? Vector3.up :
                    crustMesh.size.z >= crustMesh.size.x ? Vector3.forward : Vector3.right;
                float nextCrust = 0, nextSpike = .5f;
                int piece = 0, wakeIndex = 0;
                var wakeSide = Vector3.Cross(Vector3.up, aim);
                var spikeSizes = roll ? Enumerable.Range(1,12).Select(i=>roll.GetChild(i).localScale).ToArray() : null;
                int volley = 0;
                Vector3 p = start;
                for (float t = 0; t < duration; t += Time.deltaTime)
                {
                    p = GroundAt(start + aim * t * 3) + Vector3.up * radius;
                    if (orb) orb.transform.position = p;
                    SorcererTarget?.Invoke(s.def.id,p);
                    if (roll) roll.localRotation = Quaternion.Euler(0,0,15) * Quaternion.AngleAxis(t * 3 / radius * Mathf.Rad2Deg,Vector3.right);
                    while (winter && t * 3f >= nextSpike)
                    {
                        var outward = wakeSide * ((wakeIndex & 1) == 0 ? 1f : -1f);
                        var seat = GroundAt(start + aim * (nextSpike - 1.3f) + outward * .7f);
                        float height = wakeIndex % 3 == 0 ? .8f : .58f;
                        var needle = MakeGlacierPillar(seat, outward, wakeIndex++, height, 17f, false, first);
                        if (needle) StartCoroutine(SeatGlacierPillar(needle, seat, height, .08f, 2.2f, .30f));
                        nextSpike += .5f;
                    }
                    if (crust && t >= nextCrust)
                    {
                        nextCrust += .13f;
                        var side = Vector3.Cross(Vector3.up,aim);
                        var spot = GroundAt(p - aim*.60f + side*(.40f*Mathf.Sin(piece*2.4f)));
                        var pose = Quaternion.AngleAxis(piece*137.5f,Vector3.up) * Quaternion.FromToRotation(longAxis,Vector3.forward);
                        float scale = (.54f + .18f*Mathf.Cos(piece*2f)) / Vector3.Dot(longAxis,crustMesh.size);
                        crust.Emit(new ParticleSystem.EmitParams {
                            position = crust.transform.InverseTransformPoint(spot + Vector3.up*.05f) - pose*(crustMesh.center*scale),
                            rotation3D = pose.eulerAngles, startSize = scale
                        }, 1);
                        piece++;
                    }
                    if (t >= next)
                    {
                        next += .4f;
                        foreach (var e in Nearby(p, 3.5f).Take(2 + Up(s, SkillTracks.Count)))
                        {
                            int index=volley++%12;
                            var launch = p;
                            if (roll)
                            {
                                var spike = roll.GetChild(1 + index);
                                launch = p + (spike.GetComponent<Renderer>().bounds.center - p) / visualScale;
                                StartCoroutine(Regrow(spike,spikeSizes[index]));
                            }
                            StartCoroutine(Dart(s, launch, e, (volley & 1) == 0 ? 1f : -1f));
                        }
                    }
                    yield return null;
                }
                p = GroundAt(start+aim*(3*duration))+Vector3.up*radius;
                if (orb) orb.transform.position = p;
                yield return GlacierBurst(s, p, aim, roll, winter, first);
            }
            finally
            {
                if (crust) Destroy(crust.gameObject);
                if (orb) Destroy(orb);
            }
        }

        static ParticleSystem FrostWake(Vector3 origin, float duration)
        {
            const float lifetime = 1.5f;
            var cat = SorcererCatalogue.Current;
            if (!cat || !cat.crustParticle) return null;
            var ground = new GameObject("Glacier frost crust");
            ground.transform.position = origin;
            ground.transform.localScale = new Vector3(1,.24f,1);
            var ps = ground.AddComponent<ParticleSystem>();
            ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startSpeed = 0;
            main.startLifetime = lifetime;
            main.startRotation3D = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 16;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var fade = ps.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
                new[] { new GradientAlphaKey(.85f,0), new GradientAlphaKey(.8f,.3f), new GradientAlphaKey(0,1) });
            fade.color = gradient; fade.enabled = true;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.alignment = ParticleSystemRenderSpace.Local;
            renderer.mesh = cat.crustParticle;
            renderer.sharedMaterial = cat.iceFinish;
            ps.Play(false);
            TrackPathParticles(ps);
            Destroy(ground, duration + lifetime + .1f);
            return ps;
        }

        IEnumerator Dart(OwnedSkill s, Vector3 p, Enemy e, float side)
        {
            var heading = e.Pos + Vector3.up - p;
            var fx = PlayPath("glacierheart.dart", p, heading);
            var trail = PlayPath("glacierheart.dart.trail", p, heading);
            Enemy landed = null;
            try
            {
                yield return Glide(fx, p, e, 18f, .2f, side * Random.Range(.3f, .6f),
                    arrived: foe => landed = foe, trail: trail);
                if (landed)
                {
                    var point = landed.Pos + Vector3.up;
                    GlacierDartHit(point, heading);
                    Strike(s, landed, p, .5f, 1);
                }
            }
            finally
            {
                LeavePathTrail(trail, .5f);
                if (fx) Destroy(fx);
            }
        }

        static void GlacierDartHit(Vector3 point, Vector3 heading)
        {
            GMAudio.Play("glacierheart.hit", point);
            PlayPath("glacierheart.dart.flash", point, heading, life: .08f);
            IceSpray("glacierheart.dart.chips", point, 10, 8f, 12f, heading * .25f);
            PlayPath("glacierheart.steam", point, heading, life: .6f, multiplier: .35f, density: .12f);
        }

        static void IceSpray(string key, Vector3 at, int count, float low, float high,
            Vector3 direction = default, bool heart = false)
        {
            var cat = SorcererCatalogue.Current;
            if (!cat) return;
            MeshSpray(key, at, heart ? cat.coreFragments : new[] { cat.crustParticle },
                heart ? cat.GlacierFinish : cat.iceFinish, count, low, high, direction: direction);
        }

        Vector3 StillHeartTarget(Vector3 origin, Vector3 aim)
        {
            var candidates = Nearby(origin, 12);
            Vector3 best = origin + aim * 4f;
            int bestCount = 0;
            foreach (var candidate in candidates)
            {
                Vector3 centre = candidate.Pos;
                int count = 0;
                foreach (var foe in candidates)
                    if (Horizontal(foe.Pos - centre).sqrMagnitude <= 3.5f * 3.5f) count++;
                if (count <= bestCount) continue;
                bestCount = count;
                best = centre;
            }
            return best;
        }

        IEnumerator StillHeart(OwnedSkill s, Vector3 ground, bool first)
        {
            float radius = SorcererProps.GlacierDiameter * .5f;
            Vector3 start = Origin + Vector3.up * radius;
            Vector3 land = ground + Vector3.up * .65f;
            Vector3 drift = Horizontal(land - start).normalized;
            if (drift == Vector3.zero) drift = Forward;
            float travelTime = Horizontal(land - start).magnitude / 9f;
            float stay = (s.side.Contains("glacierheart.b.vigil") ? 6f : 4f) + .5f * Up(s, SkillTracks.Extra);
            bool deep = s.side.Contains("glacierheart.b.deep");
            bool cold = s.side.Contains("glacierheart.b.cold");
            var orb = Play("glacierheart.orb", start, drift, travelTime + stay + 2f);
            var roll = orb ? orb.transform.Find("Rolling ice") : null;
            var spikeSizes = roll ? Enumerable.Range(1, 12).Select(i => roll.GetChild(i).localScale).ToArray() : null;
            var crown = new GameObject[4];
            var crownSeats = new Vector3[4];
            var crownDirections = new Vector3[4];
            GameObject pillar = null;
            var kickAt = new float[4];
            for (int i = 0; i < kickAt.Length; i++) kickAt[i] = -1f;
            try
            {
                for (float t = 0; t < travelTime; t += Time.deltaTime)
                {
                    float phase = t / travelTime;
                    if (orb)
                    {
                        var baseline = Vector3.Lerp(start, land, phase);
                        float clearance = baseline.y - GroundAt(baseline).y;
                        orb.transform.position = baseline +
                            Vector3.up * LobHeight(phase, Mathf.Max(0f, 2.5f - clearance), .55f);
                    }
                    yield return null;
                }
                if (orb) orb.transform.position = land;
                SorcererTarget?.Invoke(s.def.id, land);
                PlayPath("glacierheart.b.flash", ground + Vector3.up * .1f, drift, first, .1f);
                IceSpray("glacierheart.b.chips", ground + Vector3.up * .14f, 40, 10f, 13f, heart: true);
                PlayPath("glacierheart.steam", ground + Vector3.up * .2f, drift, first, .6f);
                pillar = PlayPath("glacierheart.b.pillar", ground, Vector3.forward, first, stay);
                for (int i = 0; i < crown.Length; i++)
                {
                    crownDirections[i] = Yaw(drift, i * 90f);
                    crownSeats[i] = GroundAt(ground + crownDirections[i] * 1.2f);
                    crown[i] = MakeGlacierPillar(crownSeats[i], crownDirections[i], i, 2.2f, 15f, true, first);
                }
                float elapsed = 0, nextSpear = .5f, nextChill = 1f, nextSlow = 0f;
                var nearHeart = new List<Enemy>();
                int volley = 0;
                while (true)
                {
                    float through = Mathf.Min(elapsed, stay);
                    for (int i = 0; i < crown.Length; i++)
                    {
                        if (!crown[i]) continue;
                        float kick = elapsed - kickAt[i];
                        float displacement = kick < .13f ? Mathf.Sin(kick / .13f * Mathf.PI) : 0f;
                        float rise = Mathf.SmoothStep(0f, 1f, through / .12f);
                        if (kick >= .08f && kick < .28f)
                            rise *= Mathf.SmoothStep(.35f, 1f, (kick - .08f) / .20f);
                        crown[i].transform.position = crownSeats[i] + crownDirections[i] * (.45f * displacement) -
                            Vector3.up * (2.2f * (1f - rise));
                        crown[i].transform.rotation = Quaternion.AngleAxis(12f * displacement,
                            Vector3.Cross(Vector3.up, crownDirections[i]));
                    }
                    if (cold && (nextSlow <= through || nextChill <= through))
                    {
                        nextSlow = elapsed + .1f;
                        nearHeart.Clear();
                        Horde.I.Query(ground, 4.5f, nearHeart);
                        bool chill = nextChill <= through;
                        if (chill) nextChill += 1f;
                        foreach (var foe in nearHeart)
                        {
                            if (!Valid(foe) || Horizontal(foe.Pos - ground).sqrMagnitude > 3.5f * 3.5f) continue;
                            foe.ApplySlow(.3f, .16f);
                            if (chill) foe.ApplyChill(1);
                        }
                    }
                    while (nextSpear <= through)
                    {
                        nextSpear += .5f;
                        foreach (var foe in Nearby(ground, 5f).Take(2 + Up(s, SkillTracks.Count)))
                        {
                            var direction = Horizontal(foe.Pos - land).normalized;
                            if (direction == Vector3.zero) direction = drift;
                            int index = volley++ % 12;
                            Vector3 launch = land;
                            if (roll)
                            {
                                var spike = roll.GetChild(index + 1);
                                // The decorative rotation must not move the existing spear's launch.
                                launch = orb.transform.TransformPoint(roll.InverseTransformPoint(spike.GetComponent<Renderer>().bounds.center));
                                StartCoroutine(Regrow(spike, spikeSizes[index]));
                            }
                            int side = Mathf.RoundToInt(Vector3.SignedAngle(drift, direction, Vector3.up) / 90f);
                            int seat = (side + 4) % 4;
                            kickAt[seat] = elapsed;
                            PlayPath("glacierheart.b.kick", crownSeats[seat] + Vector3.up * .3f, direction, life: .45f);
                            StartCoroutine(GlacierSpear(s, launch, direction, index, .9f,
                                deep ? 8f : 6f, deep ? int.MaxValue : 2, null, withTrail: true, first: first));
                        }
                    }
                    if (roll) roll.localRotation = Quaternion.Euler(0, through * 35f, 0);
                    if (elapsed >= stay) break;
                    yield return null;
                    elapsed += Time.deltaTime;
                }
                for (int i = 0; i < crown.Length; i++)
                {
                    if (crown[i]) StartCoroutine(SeatGlacierPillar(crown[i], crownSeats[i], 2.2f, 0f, 0f, .25f));
                    crown[i] = null;
                }
                yield return GlacierBurst(s, land, drift, roll, false, false);
            }
            finally
            {
                foreach (var blade in crown) if (blade) Destroy(blade);
                if (pillar) Destroy(pillar);
                if (orb) Destroy(orb);
            }
        }

        IEnumerator GlacierBurst(OwnedSkill s, Vector3 p, Vector3 aim, Transform roll, bool winter, bool first)
        {
            GMAudio.Play("glacierheart.hit", p);
            float radius = winter && s.side.Contains("glacierheart.a.wide") ? 4.5f : 3f;
            float freeze = winter && s.side.Contains("glacierheart.a.hard") ? 2f : 1f;
            var held = new List<Enemy>();
            float cageHold = 1.2f;
            foreach (var foe in Nearby(p, radius))
            {
                Strike(s, foe, p, 1.6f, winter ? 0 : 1, held: held);
                if (winter && foe.Alive)
                {
                    ApplyPathChill(foe, 6, freeze, guaranteed: true);
                    cageHold = Mathf.Max(cageHold, foe.frozenUntil - Time.time);
                }
            }
            HoldSpellContact(s, held);
            var ground = GroundAt(p);
            IceSpray("glacierheart.fragments", p, 30, 10f, 14f, heart: true);
            PlayPath("glacierheart.steam", ground + Vector3.up * .35f, aim, first, .6f);
            if (winter)
            {
                for (int i = 0; i < 8; i++)
                {
                    var seat = GroundAt(ground + Yaw(Vector3.forward, i * 45f) * radius);
                    float scale = i % 2 == 0 ? 1.22f : 1f;
                    var bloom = PlayPath("glacierheart.a.bloom", seat, Yaw(aim, i * 45f),
                        first, .12f + cageHold + .25f, multiplier: scale);
                    if (bloom) StartCoroutine(SeatGlacierPillar(bloom, seat, 1.8f * scale * (first ? 1.25f : 1f),
                        .12f, cageHold, .25f));
                    IceSpray("glacierheart.a.cagechips", seat, 6, 8f, 12f);
                }
                PlayPath("glacierheart.a.star", p, aim, first, .1f);
                PlayPath("glacierheart.a.spray", p, aim, first, .5f);
                PlayPath("glacierheart.a.glint", p + Vector3.up * .65f, Vector3.forward, first, .8f);
                if (!s.side.Contains("glacierheart.a.shards"))
                {
                    var cat = SorcererCatalogue.Current;
                    if (cat) MeshSpray("glacierheart.a.spikes", p, new[] { cat.crustParticle }, cat.iceFinish, 12, 12f, 15f);
                }
            }
            else
            {
                PlayPath("glacierheart.burst", p, aim, first, .08f);
                PlayPath("glacierheart.snow", p, aim, first, .5f);
            }
            SpellImpact(s, p);
            bool shards = winter && s.side.Contains("glacierheart.a.shards");
            if (shards)
            {
                for (int i = 0; i < 12; i++)
                {
                    var direction = Yaw(Vector3.forward, i * 30f);
                    var spike = roll && roll.childCount > 1 ? roll.GetChild(1) : null;
                    if (spike) spike.SetParent(null, true);
                    StartCoroutine(GlacierSpear(s, p, direction, i, .6f, 6f, 2, spike, withTrail: false, first: first));
                }
            }
            if (roll && shards) yield return BreakBoulder(roll, p, true);
            else if (roll) roll.gameObject.SetActive(false);
        }

        IEnumerator GlacierSpear(OwnedSkill s, Vector3 start, Vector3 direction, int index, float length,
            float range, int pierce, Transform mesh, bool withTrail, bool first = false)
        {
            var spear = MakeGlacierSpear(start, direction, index, length, mesh, withTrail, first);
            var hits = new HashSet<int>();
            float travelled = 0;
            float height = start.y - GroundAt(start).y;
            try
            {
                while (travelled < range && hits.Count < pierce)
                {
                    yield return null;
                    float step = Mathf.Min(18f * Time.deltaTime, range - travelled);
                    var from = start + direction * travelled;
                    var end = from + direction * step;
                    foreach (var foe in Nearby((from + end) * .5f, step * .5f + 2f))
                    {
                        var offset = Horizontal(foe.Pos - from);
                        var nearest = direction * Mathf.Clamp(Vector3.Dot(offset, direction), 0f, step);
                        if ((offset - nearest).sqrMagnitude > Mathf.Pow(foe.Radius + .18f, 2f) || !hits.Add(foe.serial)) continue;
                        Strike(s, foe, start, .6f, 1);
                        GlacierDartHit(foe.Pos + Vector3.up, direction);
                        if (hits.Count >= pierce) break;
                    }
                    travelled += step;
                    if (spear) spear.transform.position = GroundAt(end) + Vector3.up * height;
                }
            }
            finally
            {
                if (spear)
                {
                    var trail = spear.transform.Find("glacierheart.dart.trail");
                    if (trail) LeavePathTrail(trail.gameObject, .5f);
                    Destroy(spear);
                }
            }
        }

        static void ApplyPathChill(Enemy foe, int stacks, float duration, bool guaranteed = false)
        {
            float now = Time.time;
            float prior = foe.frozenUntil;
            float normal = foe.kind.boss ? .6f : foe.kind.elite || foe.kind.captain ? 1f : 1.8f;
            foe.ApplyChill(stacks);
            if (guaranteed && foe.frozenUntil != now + normal)
            {
                if (!foe.Frozen) foe.frozeAt = now;
                foe.chill = 0;
                foe.chillUntil = now + 3f + Stats.ChillLonger;
                if (foe.state == Enemy.State.Tell)
                {
                    foe.ReleaseToken();
                    foe.state = Enemy.State.Chase;
                }
            }
            if (guaranteed || foe.frozenUntil == now + normal)
                foe.frozenUntil = Mathf.Max(prior, now + normal * duration);
        }

        IEnumerator Field(OwnedSkill s, Vector3 p, Transform follow, int cast, bool first)
        {
            bool moving = follow;
            bool deep = Forks.A(s);
            bool stay = moving && s.side.Contains("hoarfrost.b.stay");
            bool wake = moving && s.side.Contains("hoarfrost.b.wake");
            bool ward = moving && s.side.Contains("hoarfrost.b.ward");
            bool bite = deep && s.side.Contains("hoarfrost.a.bite");
            bool breaking = deep && s.side.Contains("hoarfrost.a.break");
            float freeze = deep && s.side.Contains("hoarfrost.a.long") ? 2f : 1f;
            float radius = Reach(s) * (moving ? .75f : 1f);
            float life = stay ? s.lastCdTotal : SkillTracks.FrostLasts(s);
            var tiles = FieldCrystals(p, radius, 18 + 4 * Up(s, SkillTracks.Area), moving);
            PlayPath("hoarfrost.flash", p + Vector3.up * .22f, Vector3.forward, first, .12f);
            PlayPath("hoarfrost.flurry", p, Vector3.forward, first, .8f, multiplier: radius / 4f);
            IceSpray("hoarfrost.landing", p + Vector3.up * .12f, 40, 8f, 12f);
            var flurry = PlayPath("hoarfrost.light", p, Vector3.forward, multiplier: radius / 4f);
            var creep = moving ? PlayPath("hoarfrost.b.creep", p, Vector3.forward, first, multiplier: radius / 2.8f) : null;
            var groundFrost = deep ? PlayPath("hoarfrost.a.ground", p + Vector3.up * .08f, Vector3.forward,
                life: life, multiplier: radius / 4f) : null;
            var trail = p;
            var occupants = new List<Enemy>();
            float elapsed = 0, nextTick = .5f, nextPulse = 0, nextRim = 0;
            int shellShards = 0, rimIndex = 0;
            try
            {
                while ((!moving || follow && cast == movingFieldCast && Forks.B(s)) && Caster && !Caster.Dead)
                {
                    if (moving) p = GroundAt(follow.position);
                    if (flurry) flurry.transform.position = p;
                    if (creep) creep.transform.position = p;
                    while (moving && elapsed >= nextRim)
                    {
                        var radial = Yaw(Vector3.forward, rimIndex++ * 35f);
                        IceSpray("hoarfrost.b.rim", GroundAt(p + radial * 2.5f) + Vector3.up * .13f, 2, 8f, 8f,
                            Vector3.Cross(Vector3.up, radial) * 2.5f);
                        nextRim += .1f;
                    }
                    UpdateFieldCrystals(tiles, p, radius, elapsed, moving, stay ? 1f : (life - elapsed) / .4f);
                    while (wake && Horizontal(p - trail).sqrMagnitude >= 1.5f * 1.5f)
                    {
                        trail = GroundAt(trail + Horizontal(p - trail).normalized * 1.5f);
                        StartCoroutine(FrozenWake(s, trail));
                    }

                    float through = stay ? elapsed : Mathf.Min(elapsed, life);
                    if (ward)
                    {
                        occupants.Clear();
                        Horde.I.Query(p, radius + 1f, occupants);
                        bool occupied = occupants.Any(foe => foe && foe.Alive && Horizontal(foe.Pos - p).sqrMagnitude <= radius * radius);
                        Forks.Guard("hoarfrost.b.ward", .85f, occupied ? .15f : 0f);
                    }
                    if (deep && nextPulse <= through && nextPulse < life)
                    {
                        PlayPath("hoarfrost.a.whirl", p + Vector3.up * .25f, Vector3.forward, first && nextPulse == 0, .45f);
                        PlayPath("hoarfrost.a.spray", p, Vector3.forward, first && nextPulse == 0, .5f);
                        shellShards = 0;
                        nextPulse += 1f;
                    }
                    while (nextTick <= through)
                    {
                        nextTick += .5f;
                        if (!deep) shellShards = 0;
                        for (int i = 0; i < 4; i++)
                        {
                            var at = GroundAt(p + Yaw(Vector3.forward, elapsed * 89f + i * 90f) * (radius * .7f));
                            IceSpray("hoarfrost.tick.chips", at + Vector3.up * .15f, 2, 8f, 8f);
                        }
                        foreach (var foe in Nearby(p, radius))
                        {
                            bool frozen = foe.Frozen;
                            Strike(s, foe, p, bite && foe.Frozen ? 2f : 1f);
                            if (!foe.Alive) continue;
                            GMAudio.Play("hoarfrost.hit", foe.Pos);
                            ApplyPathChill(foe, deep ? 2 : 1, freeze);
                            var at = foe.Pos + Vector3.up * .65f;
                            if (moving && (frozen || !foe.Frozen))
                                PlayPath("hoarfrost.flash", at, Vector3.forward, life: .06f, multiplier: .4f);
                            if (!frozen && foe.Frozen && shellShards++ < 10)
                            {
                                PlayPath("hoarfrost.flash", at, Vector3.forward, life: .06f, multiplier: .4f);
                                IceSpray("hoarfrost.freeze.chips", at, 6, 8f, 12f);
                            }
                        }
                    }
                    if (!stay && elapsed >= life)
                    {
                        if (breaking) BreakField(s, p, radius, first);
                        break;
                    }
                    yield return null;
                    elapsed += Time.deltaTime;
                }
            }
            finally
            {
                if (ward && cast == movingFieldCast) Forks.Guard("hoarfrost.b.ward", .85f, 0f);
                EndFieldCrystals(tiles, moving);
                if (flurry) Destroy(flurry);
                if (creep) Destroy(creep);
                if (groundFrost) Destroy(groundFrost);
            }
        }

        IEnumerator FrozenWake(OwnedSkill s, Vector3 p)
        {
            const float radius = 2f;
            var tiles = FieldCrystals(p, radius, 6, false);
            PlayPath("hoarfrost.b.wake", p, Vector3.forward, life: 1.4f);
            try
            {
                float elapsed = 0, next = .5f;
                while (true)
                {
                    UpdateFieldCrystals(tiles, p, radius, elapsed, false, (2f - elapsed) / .35f);
                    while (next <= Mathf.Min(elapsed, 2f))
                    {
                        next += .5f;
                        foreach (var foe in Nearby(p, radius))
                        {
                            Strike(s, foe, p, .30f / .55f, 1);
                            if (foe.Alive) GMAudio.Play("hoarfrost.hit", foe.Pos);
                        }
                    }
                    if (elapsed >= 2f) break;
                    yield return null;
                    elapsed += Time.deltaTime;
                }
            }
            finally { EndFieldCrystals(tiles, moving: true); }
        }

        void BreakField(OwnedSkill s, Vector3 p, float radius, bool first)
        {
            var frozen = Nearby(p, radius).Where(foe => foe.Frozen).ToArray();
            foreach (var foe in frozen) foe.frozenUntil = Time.time;
            foreach (var foe in frozen)
            {
                var point = foe.Pos;
                IceSpray("hoarfrost.a.break", point + Vector3.up * .65f, 12, 10f, 10f);
                foreach (var other in Nearby(point, 2.5f))
                    if (other != foe) Strike(s, other, point, 1.2f / .55f);
            }
        }

        static FrostTile[] FieldCrystals(Vector3 p, float radius, int count, bool moving) =>
            CreateFieldTiles(p, radius, count, moving ? new List<Enemy>() : Nearby(p, radius + 1f));

        void UpdateFieldCrystals(FrostTile[] tiles, Vector3 centre, float radius, float elapsed, bool moving, float finish)
        {
            foreach (var tile in tiles)
            {
                if (elapsed < tile.born) continue;
                var desired = centre + tile.offset;
                if (moving && tile.crystal && Horizontal(desired - tile.seat).sqrMagnitude >= .9f * .9f)
                {
                    if (Vector3.Dot(tile.offset, Horizontal(desired - tile.seat)) < 0 &&
                        Horizontal(tile.seat - centre).sqrMagnitude < radius * radius) continue;
                    StartCoroutine(SinkIce(tile.crystal));
                    tile.crystal = null;
                    tile.born = elapsed;
                }
                if (!tile.crystal)
                {
                    tile.seat = GroundAt(desired);
                    tile.crystal = MakeFieldCrystal(tile.seat, tile.yaw);
                    if (!tile.crystal) continue;
                }
                tile.crystal.transform.localScale = Vector3.one * Mathf.Clamp01((elapsed - tile.born) / .12f);
                tile.crystal.transform.position = tile.seat - Vector3.up * (.5f * (1f - Mathf.Clamp01(finish)));
            }
        }

        static void EndFieldCrystals(FrostTile[] tiles, bool moving)
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                var tile = tiles[i];
                if (!tile.crystal) continue;
                if (!moving && i < 6) FrostChips(tile.seat, .6f, .18f, 3, "hoarfrost.end");
                Destroy(tile.crystal);
            }
        }

        static IEnumerator SinkIce(GameObject crystal)
        {
            Destroy(crystal, .31f);
            var origin = crystal.transform.position;
            for (float t = 0; t < .3f && crystal; t += Time.deltaTime)
            {
                crystal.transform.position = origin - Vector3.up * (.55f * t / .3f);
                yield return null;
            }
            if (crystal) Destroy(crystal);
        }

        static IEnumerator SeatGlacierPillar(GameObject pillar, Vector3 ground, float height, float rise, float hold, float sink)
        {
            float life = rise + hold + sink;
            Destroy(pillar, life);
            for (float t = 0; t < life && pillar; t += Time.deltaTime)
            {
                float seated = rise > 0f ? Mathf.SmoothStep(0f, 1f, t / rise) : 1f;
                float descent = Mathf.SmoothStep(0f, 1f, (t - rise - hold) / sink);
                pillar.transform.position = ground - Vector3.up * (height * (1f - seated + descent));
                yield return null;
            }
        }

        static IEnumerator Regrow(Transform spike,Vector3 size)
        {
            var parent = spike.parent;
            for(float t=0;t<.3f && spike && spike.parent == parent;t+=Time.deltaTime)
            { spike.localScale=size*(t/.3f); yield return null; }
            if(spike && spike.parent == parent) spike.localScale=size;
        }

        static IEnumerator BreakBoulder(Transform roll, Vector3 center, bool launched)
        {
            var core=roll.GetChild(0);
            var spikes = launched ? System.Array.Empty<Transform>() : Enumerable.Range(1, 12).Select(i => roll.GetChild(i)).ToArray();
            var skins=spikes.Select(t=>t.GetChild(0).GetComponent<MeshRenderer>()).ToArray();
            var glow=new MaterialPropertyBlock();
            var from=spikes.Select(t=>t.position).ToArray();
            var land=from.Select((p,i)=> GroundAt(center+Yaw(Vector3.forward,i*137.5f)*(2.5f+(i%4)/6f))).ToArray();
            var chunks=new Transform[4];
            var offsets=new Vector3[4];
            var start=core.position;
            for(int i=0;i<4;i++)
            {
                var chunk=chunks[i]=i==0 ? core : Instantiate(core,roll);
                int x=(i&1)==0?-1:1, z=(i&2)==0?-1:1;
                offsets[i]=roll.TransformDirection(new Vector3(x,0,z))*.38f;
                chunk.GetComponent<MeshFilter>().sharedMesh=SorcererCatalogue.Current.coreFragments[i];
            }
            for(float t=0;t<.30f;t+=Time.deltaTime)
            {
                float k=Mathf.Clamp01(t/.25f);
                for (int i = 0; i < spikes.Length; i++)
                {
                    spikes[i].position=Vector3.Lerp(from[i],land[i],k)+Vector3.up*(1.6f*k*(1-k));
                    skins[i].GetPropertyBlock(glow);
                    glow.SetFloat("_Glow",t<.08f ? 1f : .65f);
                    skins[i].SetPropertyBlock(glow);
                    if(k>=1 && spikes[i].gameObject.activeSelf)
                    { Play("glacierheart.hit",land[i],Vector3.up,.15f); spikes[i].gameObject.SetActive(false); }
                }
                float fall=t/.30f;
                for(int i=0;i<4;i++) chunks[i].position=start+offsets[i]*fall-Vector3.up*(1.5f*fall*fall);
                yield return null;
            }
        }
    }
}
