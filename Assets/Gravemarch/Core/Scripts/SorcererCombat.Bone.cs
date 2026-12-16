using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Gravemarch.Core.SorcererFx;

namespace Gravemarch.Core
{
    public partial class SorcererCombat
    {
        IEnumerator Spikes(OwnedSkill s, Vector3 aim)
        {
            Vector3 p = GroundAt(Caster.body.StaffFoot);
            bool first = BeginBloodBonePath(s, p);
            if (Forks.B(s))
            {
                yield return MarchingGraves(s, p, aim, first);
                yield break;
            }

            bool split = Forks.A(s);
            bool standing = split && Forks.Has("spikes.a.stand");
            bool oldBone = split && Forks.Has("spikes.a.rot");
            var dirs = !split ? new[] { aim } : Forks.Has("spikes.a.third")
                ? new[] { Yaw(aim, -18), Yaw(aim, 18), aim } : new[] { Yaw(aim, -18), Yaw(aim, 18) };
            int count = SkillTracks.Spikes(s);
            float radius = Reach(s);
            var lines = dirs.Select(d => Enumerable.Range(0, count)
                .Select(i => GroundAt(p + d * (1f + i * 2f))).ToArray()).ToArray();
            var contacts = dirs.Select(_ => new HashSet<int>()).ToArray();
            float interval = .15f / Mathf.Max(1, count - 1);
            float density = split || count > 8 ? .7f : 1f;
            if (split)
                PlayPath(SandboxPathLooks ? "spikes.sandbox.fork" : "spikes.a.ring", p + aim, aim, first, .5f);
            for (int line = 0; line < lines.Length; line++)
                StartCoroutine(SpikeFront(lines[line], dirs[line], interval, standing, density: density, first: first));

            for (int i = 0; i < count && BloodBoneLive; i++)
            {
                for (int line = 0; line < lines.Length; line++)
                {
                    foreach (var e in Nearby(lines[line][i], radius))
                    {
                        if (split && !contacts[line].Add(e.serial)) continue;
                        SpikeHit(s, e, p, .7f, oldBone);
                    }
                }
                if (i + 1 < count) yield return new WaitForSeconds(interval);
            }
            if (standing && BloodBoneLive) yield return StandingGraves(s, lines, radius, oldBone);
        }

        IEnumerator StandingGraves(OwnedSkill s, Vector3[][] lines, float radius, bool oldBone)
        {
            var touched = new HashSet<int>();
            for (int pulse = 0; pulse < 6; pulse++)
            {
                yield return new WaitForSeconds(.5f);
                if (!BloodBoneLive) yield break;
                touched.Clear();
                foreach (var line in lines)
                    foreach (var at in line)
                        foreach (var foe in Nearby(at, radius))
                            if (touched.Add(foe.serial)) SpikeHit(s, foe, at, .3f, oldBone, knock: 0f);
            }
        }

        IEnumerator MarchingGraves(OwnedSkill s, Vector3 start, Vector3 aim, bool first)
        {
            int rows = Forks.Has("spikes.b.fourth") ? 4 : 3;
            int count = 3 + Up(s, SkillTracks.Count);
            bool swell = Forks.Has("spikes.b.swell"), shove = Forks.Has("spikes.b.shove");
            var across = Vector3.Cross(Vector3.up, aim);
            var hit = new HashSet<int>();
            float radius = Reach(s);
            for (int row = 0; row < rows && BloodBoneLive; row++)
            {
                Vector3 centre = start + aim * (3f + 4f * row);
                var line = new Vector3[count];
                for (int i = 0; i < count; i++)
                    line[i] = GroundAt(centre + across * ((i - (count - 1) * .5f) * 1.5f));
                StartCoroutine(SpikeFront(line, aim, 0f, false, 1.6f + .4f * row, 20f, .5f, first, .9f));
                PlayPath(SandboxPathLooks ? "spikes.sandbox.wave" : "spikes.b.wave",
                    GroundAt(centre), aim, first && row == 0, .6f);
                hit.Clear();
                foreach (var at in line)
                    foreach (var foe in Nearby(at, radius))
                    {
                        if (!hit.Add(foe.serial)) continue;
                        float fraction = .60f + (swell ? .18f * row : 0f);
                        if (shove && !foe.kind.boss && !foe.Immovable && foe != battle.lord)
                        {
                            float power = Damage(s) * fraction;
                            GMAudio.Play("spikes.hit", foe.Pos);
                            Skills.HitOne(foe, foe.Pos - aim, power, s, stagger: true,
                                knock: 0f, bleed: 0f, chill: 0, curse: 0f, tideTravel: 4f);
                        }
                        else SpikeHit(s, foe, centre, fraction, false, shove ? 0f : 1.2f);
                    }
                if (row + 1 >= rows) yield break;
                yield return new WaitForSeconds(.175f);
                if (!BloodBoneLive) yield break;
                var runner = GroundAt(centre + aim * 2f);
                StartCoroutine(SpikeFront(new[] { runner }, aim, 0f, false, .5f, 20f, .27f, runner: true));
                yield return new WaitForSeconds(.175f);
            }
        }

        void SpikeHit(OwnedSkill s, Enemy foe, Vector3 from, float fraction, bool oldBone, float knock = 1.2f)
        {
            GMAudio.Play("spikes.hit", foe.Pos);
            if (oldBone) foe.ApplyBrittle(8f);
            Strike(s, foe, from, fraction, knock: knock);
        }

        IEnumerator SpikeFront(Vector3[] points, Vector3 aim, float interval, bool standing, float height = 1.9f,
            float lean = 0f, float density = 1f, bool first = false, float total = 1.015f, bool runner = false)
        {
            var cat = SorcererCatalogue.Current;
            if (!cat || !cat.spike) yield break;
            float hold = standing ? 3f : total - .24f;
            float span = (points.Length - 1) * interval + hold + .24f;
            var row = new GameObject("Grave Spikes");
            row.transform.position = points[0];
            Destroy(row, span + .1f);
            var teeth = new Transform[points.Length];
            var nextChip = new float[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                teeth[i] = SorcererCatalogue.AddSpike(row.transform, cat.spike, cat.spikeFinish, height);
                teeth[i].rotation = Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, aim));
                nextChip[i] = .25f;
                RecordDetail("spikes.row/ivory tusks", teeth[i].GetComponent<MeshRenderer>());
                teeth[i].gameObject.SetActive(false);
            }
            Signal("spikes.front", row);
            for (float t = 0; t < span && row; t += Time.deltaTime)
            {
                for (int i = 0; i < teeth.Length; i++)
                {
                    float age = t - i * interval;
                    if (age < 0f) continue;
                    var tooth = teeth[i];
                    if (!tooth.gameObject.activeSelf)
                    {
                        tooth.gameObject.SetActive(true);
                        if (runner)
                            MeshSpray("spikes.b.runner", points[i] + Vector3.up * .15f, new[] { cat.spike },
                                cat.spikeFinish, 4, 8f, 10f, direction: aim);
                        else
                        {
                            if (SandboxPathLooks)
                                PlayPath("spikes.sandbox.dust", points[i] + Vector3.up * .25f, aim, first, .46f, density: density);
                            else
                            {
                                PlayPath("spikes.flash", points[i] + Vector3.up * .25f, aim, first, .22f);
                                PlayPath("spikes.debris", points[i], aim, life: .5f, density: density);
                                PlayPath("spikes.rocks", points[i], aim, life: .55f, density: density);
                            }
                            MeshSpray("spikes.grit", points[i] + Vector3.up * .25f, new[] { cat.spike },
                                cat.spikeFinish, Mathf.RoundToInt(10f * density), .5f, 2f, life: .5f);
                        }
                    }
                    float exposed = Mathf.Min(Mathf.Clamp01(age / .075f),
                        1f - Mathf.SmoothStep(0f, 1f, (age - hold) / .24f));
                    tooth.position = points[i] - Vector3.up * (1f - exposed) * height;
                    if (standing && age >= nextChip[i] && age < hold)
                    {
                        nextChip[i] += .25f;
                        MeshSpray("spikes.a.chips", tooth.position + Vector3.up * (height * .8f), new[] { cat.spike },
                            cat.spikeFinish, 1, .2f, .7f);
                    }
                }
                yield return null;
            }
        }

        IEnumerator Skull(OwnedSkill s, Vector3 start, Enemy target)
        {
            bool first = BeginBloodBonePath(s, start);
            bool twin = Forks.B(s);
            var reserved = new HashSet<int>();
            if (!Valid(target)) target = Nearby(Origin, 10f).FirstOrDefault();
            if (!target) yield break;
            reserved.Add(target.serial);
            var right = Vector3.Cross(Vector3.up, Horizontal(target.Pos - Origin).normalized);
            if (right.sqrMagnitude < .01f) right = Caster.transform.right;
            var other = twin ? Nearby(Origin, 10f).Where(foe => foe != target)
                .OrderBy(foe => Vector3.Dot(foe.Pos - Origin, right)).FirstOrDefault() : null;
            if (!other)
            {
                yield return SkullChain(s, start, target, reserved, first, twin);
                yield break;
            }
            // Reserve both targets before either chain can land or retarget.
            reserved.Add(other.serial);
            StartCoroutine(SkullChain(s, start + right * .48f, target, reserved, first, twin, openingBow: 2.2f));
            yield return StartCoroutine(SkullChain(s, start - right * .62f, other, reserved, first, twin,
                offhand: true, openingBow: -2.2f));
        }

        IEnumerator SkullChain(OwnedSkill s, Vector3 start, Enemy target, HashSet<int> reserved, bool first, bool twin,
            bool offhand = false, float openingBow = 0f)
        {
            var view = CameraRig.I ? CameraRig.I.cam : null;
            Vector3 facing = view ? view.transform.position - start : -Forward;
            var go = offhand ? PlayTwinSkull(start, facing, first) : Play("charnelskull.skull", start, facing);
            if (!go)
            {
                go = new GameObject("Charnel Skull flight");
                Signal("charnelskull.flight", go);
            }
            go.transform.position = start;
            // Both trail prefabs were sized to the original one-metre skull.
            var flame = twin ? PlayPath("charnelskull.b.trail", start, Forward, multiplier: SorcererProps.SkullWidth) : null;
            if (flame) flame.transform.SetParent(go.transform, true);
            var dust = PlayPath("charnelskull.trail", start, Forward, multiplier: SorcererProps.SkullWidth);
            float bend = (offhand ? -1f : 1f) * (twin || Random.value < .5f ? 1f : -1f);
            bool laugh = Forks.A(s);
            bool crack = laugh && Forks.Has("charnelskull.a.crack");
            bool every = laugh && Forks.Has("charnelskull.a.every");
            bool jaw = twin && Forks.Has("charnelskull.b.jaw");
            bool hungry = twin && Forks.Has("charnelskull.b.hungry");
            float range = twin && Forks.Has("charnelskull.b.chase") ? 8f : 5f;
            int hops = 5 + Up(s, SkillTracks.Count), extra = 0;
            Vector3 lastBounce = start;
            bool bounced = false;
            float power = Damage(s);
            // The common hit path attaches Brittle to Bone by default. Keep the
            // burst's attribution while making its status depend on Cracked Bone.
            OwnedSkill burstSkill = !laugh || crack ? s : new OwnedSkill
            {
                def = s.def.WithText(s.def.name, s.def.line)
            };
            if (burstSkill != s) burstSkill.def.domain = Domain.Iron;

            try
            {
                for (int i = 0; i < hops && BloodBoneLive && Valid(target); i++)
                {
                    Enemy landed = null;
                    bool split = i == 0 && openingBow != 0f;
                    yield return Glide(go, start, target, split ? 11f : 14f, Random.Range(1f, 1.6f),
                        split ? openingBow : bend * Random.Range(.4f, 1f),
                        spin: true, retarget: at => Nearby(at, range).FirstOrDefault(next => reserved.Add(next.serial)),
                        arrived: foe => landed = foe, trail: dust);
                    bend = -bend;
                    if (!go || !BloodBoneLive) yield break;
                    start = go.transform.position;
                    if (landed)
                    {
                        target = landed;
                        lastBounce = target.Pos;
                        bounced = true;
                        SorcererTarget?.Invoke(s.def.id, target.Pos + Vector3.up);
                        StartCoroutine(SkullBiteLight(go));
                        float scale = every ? 1.3f : 1f;
                        if (twin)
                        {
                            PlayPath("charnelskull.b.flame", start, Forward, first && i == 0, .10f);
                            PlayPath("charnelskull.b.spray", start, Forward, life: .45f);
                        }
                        else PlayPath("charnelskull.break", start, Forward, first && i == 0, .08f);
                        var ground = GroundAt(target.Pos);
                        if (laugh)
                        {
                            PlayPath("charnelskull.fragments", start, Forward, life: .5f, multiplier: scale);
                            PlayPath("charnelskull.bounce", ground + Vector3.up * .3f, Forward, life: .5f);
                        }
                        else
                        {
                            PlayPath("charnelskull.impact.chips", start, Forward, life: .42f);
                            PlayPath("charnelskull.impact.dust", ground + Vector3.up * .58f, Forward, life: .53f);
                        }
                        GMAudio.Play("charnelskull.hit", start);
                        float hp = target.hp;
                        if (jaw && i == 0) StrikeWithStagger(s, target, start, power * .8f, 1f);
                        else Strike(s, target, start, twin ? .8f : 1f);
                        if (target.hp < hp) HoldSpellContact(s, new[] { target });
                        if (hungry && !target.Alive && extra < 4) { hops++; extra++; }
                        if (every) SkullBurst(burstSkill, lastBounce, 1.5f, power * (.4f / 1.4f));
                    }
                    if (i + 1 < hops) target = Nearby(landed ? lastBounce : start, range).FirstOrDefault(next => reserved.Add(next.serial));
                }
                if (!BloodBoneLive || !bounced) yield break;
                if (!laugh) yield break;
                float radius = Forks.Has("charnelskull.a.loud") ? 3.75f : 2.5f;
                PlayPath("charnelskull.a.laugh", lastBounce + Vector3.up * .7f, Forward, first, .09f);
                PlayPath("charnelskull.a.chips", start, Forward, life: .55f);
                PlayPath("charnelskull.a.cloud", lastBounce + Vector3.up * .35f, Vector3.forward, life: .7f);
                SkullBurst(burstSkill, lastBounce, radius, power / 1.4f);
                yield return new WaitForSeconds(.10f);
            }
            finally
            {
                LeavePathTrail(flame, .5f);
                LeavePathTrail(dust, .55f);
                if (go) Destroy(go);
            }
        }

        static IEnumerator SkullBiteLight(GameObject skull)
        {
            for (float t = 0f; t < .08f && skull; t += Time.deltaTime)
            {
                SetSkullBiteLight(skull, Mathf.Lerp(3f, 1f, t / .08f));
                yield return null;
            }
            if (skull) SetSkullBiteLight(skull, 1f);
        }

        static void SkullBurst(OwnedSkill s, Vector3 at, float radius, float power)
        {
            foreach (var foe in Nearby(at, radius))
                Skills.HitOne(foe, at, power, s, stagger: false, knock: 0f, bleed: 0f, chill: 0, curse: 0f);
        }
    }
}
