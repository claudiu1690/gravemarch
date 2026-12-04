using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using static Gravemarch.Core.SorcererFx;

namespace Gravemarch.Core
{
    public partial class SorcererCombat
    {
        IEnumerator Glide(GameObject fx, Vector3 start, Enemy target, float speed, float arc = 0, float curve = 0, bool spin = false, Transform dust = null)
        {
            if (!fx || !Valid(target)) yield break;
            int serial = target.serial;
            Vector3 Contact()
            {
                if (!spin) return target.Pos + Vector3.up;
                var incoming = Horizontal(start - target.Pos).normalized;
                return target.Pos + Vector3.up * 1.5f + incoming * (target.Radius + SorcererProps.SkullWidth * .5f);
            }
            var end = Contact();
            float duration = Mathf.Max(.05f, Vector3.Distance(start, end) / speed);
            var side = Vector3.Cross(Vector3.up, (end - start).normalized);
            var orbit=fx.transform.Find("Seeker orbit");
            for (float t = 0; t < 1; t += Time.deltaTime / duration)
            {
                if (!fx) yield break;
                if (Valid(target) && target.serial == serial) end = Contact();
                var next = Vector3.Lerp(start, end, t) + (Vector3.up * arc + side * curve) * (4 * t * (1 - t));
                if (spin)
                {
                    fx.transform.Rotate(Vector3.forward, 720 * Time.deltaTime);
                    if (dust) dust.position = next - (next - fx.transform.position).normalized * (SorcererProps.SkullWidth * .56f);
                }
                else if ((next - fx.transform.position).sqrMagnitude > .0001f) fx.transform.rotation = Face(next - fx.transform.position);
                if (orbit) orbit.Rotate(Vector3.forward,400f*Time.deltaTime,Space.Self);
                fx.transform.position = next;
                yield return null;
            }
            if (fx) fx.transform.position = end;
        }

        IEnumerator Glacier(OwnedSkill s, Vector3 targetPoint, Vector3 aim)
        {
            const float radius = SorcererProps.GlacierDiameter * .5f;
            var start = GroundAt(targetPoint) + Vector3.up * radius;
            float duration = 3 + .5f * Up(s, SkillTracks.Extra), next = .4f;
            var orb = Play("glacierheart.orb", start, aim, duration + 2f);
            if (!orb) yield break;
            ParticleSystem crust = null;
            try
            {
                var roll = orb.transform.Find("Rolling ice");
                var steam = Play("glacierheart.steam", start-Vector3.up*(radius-.32f)-aim*.55f,aim,0,orb.transform);
                crust = FrostWake(start, duration);
                SorcererFx.Signal("glacierheart.wake", crust.gameObject);
                var crustMesh = SorcererCatalogue.Current.crustParticle.bounds;
                Vector3 longAxis = crustMesh.size.y >= Mathf.Max(crustMesh.size.x,crustMesh.size.z) ? Vector3.up :
                    crustMesh.size.z >= crustMesh.size.x ? Vector3.forward : Vector3.right;
                float nextCrust = 0;
                int piece = 0;
                var spikeSizes=Enumerable.Range(1,12).Select(i=>roll.GetChild(i).localScale).ToArray();
                int volley = 0;
                Vector3 p = start;
                for (float t = 0; t < duration; t += Time.deltaTime)
                {
                    p = GroundAt(start + aim * t * 3) + Vector3.up * radius;
                    orb.transform.position = p;
                    SorcererTarget?.Invoke(s.def.id,p);
                    roll.localRotation = Quaternion.Euler(0,0,15) * Quaternion.AngleAxis(t * 3 / radius * Mathf.Rad2Deg,Vector3.right);
                    if (t >= nextCrust)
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
                            var spike = roll.GetChild(1 + index);
                            var launch = spike.GetComponent<Renderer>().bounds.center;
                            StartCoroutine(Regrow(spike,spikeSizes[index]));
                            StartCoroutine(Dart(s,launch,e));
                        }
                    }
                    yield return null;
                }
                p = GroundAt(start+aim*(3*duration))+Vector3.up*radius;
                orb.transform.position=p;
                foreach (var e in Nearby(p, 3)) Strike(s, e, p, 1.6f, s.mastery ? 6 : 1);
                // The authored muzzle already contains a cone and several flares.
                // One burst at the break leaves the sevenfold overlap off the front rank.
                Play("glacierheart.burst", p, aim, .3f);
                var ice=Play("glacierheart.ice",GroundAt(p),aim,.5f);
                if (ice)
                {
                    foreach (var renderer in ice.GetComponentsInChildren<ParticleSystemRenderer>())
                    {
                        if (renderer.enabled || !renderer.name.StartsWith("Ice (",System.StringComparison.Ordinal)) continue;
                        // Reuse the authored ground seats that lie in the three-metre break.
                        var local=ice.transform.InverseTransformPoint(renderer.transform.position);
                        if (local.sqrMagnitude>9) continue;
                        var chip=SorcererProps.Icicle(ice.transform,SorcererCatalogue.Current,0,Vector3.up,.34f);
                        chip.localPosition+=local;
                        SorcererFx.RecordDetail("glacierheart.ice/Dungeon Realms ground crystal",chip.GetComponent<MeshRenderer>());
                    }
                }
                if (ShakeEnabled) CameraRig.Shake(1,p,30f);
                if (steam)
                {
                    steam.transform.SetParent(null, true);
                    foreach (var ps in steam.GetComponentsInChildren<ParticleSystem>())
                        ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                    Destroy(steam, .6f);
                }
                yield return BreakBoulder(roll,p);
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
            Destroy(ground, duration + lifetime + .1f);
            return ps;
        }

        IEnumerator Dart(OwnedSkill s, Vector3 p, Enemy e)
        {
            int serial = e.serial;
            var fx = Play("glacierheart.dart", p, e.Pos + Vector3.up - p);
            yield return Glide(fx, p, e, 18);
            if (Valid(e) && e.serial == serial)
            {
                Play("glacierheart.hit", e.Pos + Vector3.up, Forward, .15f);
                Strike(s, e, p, .5f, 1);
            }
            if (fx) Destroy(fx);
        }

        IEnumerator Field(OwnedSkill s, Vector3 p)
        {
            float radius = Reach(s), life = SkillTracks.FrostLasts(s);
            int count = 18 + 4 * Up(s, SkillTracks.Area);
            var crystals = new GameObject[count]; var offsets = new Vector3[count]; var scales = new Vector3[count];
            var bodies = Nearby(p,radius + 1);
            float Clearance(Vector3 offset)
            {
                float closest = float.PositiveInfinity;
                foreach (var foe in bodies)
                    closest = Mathf.Min(closest,Horizontal(foe.Pos-p-offset).magnitude-foe.Radius);
                return closest;
            }
            for (int i = 0; i < count; i++)
            {
                float distance = i < 6 ? radius : radius * Mathf.Pow(Random.value, 1.4f);
                var direction = Yaw(Vector3.forward,i < 6 ? 60*i : Random.Range(0,360));
                var seat = direction * distance;
                offsets[i] = seat;
                float clearance = Clearance(seat);
                // Open a small gap around the feet before raising a persistent
                // crystal. The six perimeter crystals stay on the original radius.
                for (int side=-1;side<=1 && clearance<.32f;side+=2)
                {
                    var candidate = seat + Vector3.Cross(Vector3.up,direction) * (.48f*side);
                    candidate = i < 6 ? candidate.normalized*radius : Vector3.ClampMagnitude(candidate,radius);
                    float gap = Clearance(candidate);
                    if (gap > clearance) { offsets[i] = candidate; clearance = gap; }
                }
            }
            Play("hoarfrost.flurry",GroundAt(p)+Vector3.up*.22f,Vector3.forward,life,multiplier:radius);
            float next = .5f;
            for (float t = 0; t < life; t += Time.deltaTime)
            {
                for (int i = 0; i < count; i++)
                {
                    float age = t - .22f * offsets[i].magnitude / radius;
                    if (age <= 0) continue;
                    var seat = GroundAt(p + offsets[i]);
                    if (!crystals[i])
                    {
                        crystals[i] = Play("hoarfrost.crust",seat,Yaw(Forward,Random.Range(0,360)),
                            multiplier: Random.Range(.8f,1.1f));
                        if (!crystals[i]) continue;
                        scales[i] = crystals[i].transform.localScale;
                    }
                    crystals[i].transform.localScale = scales[i] * Mathf.Clamp01(age / .08f);
                    crystals[i].transform.position = seat - Vector3.up * (1 - Mathf.Clamp01((life - t) / .4f));
                }
                if (t >= next)
                {
                    next += .5f; int shown = 0;
                    foreach (var e in Nearby(p, radius))
                    {
                        if (shown++ < 8) Play("hoarfrost.tick", GroundAt(e.Pos), Forward, .2f);
                        Strike(s, e, p, 1, SkillTracks.FrostChill(s));
                    }
                }
                yield return null;
            }
            for (int i = 0; i < count; i++)
            { if (i < 6) Play("hoarfrost.end", GroundAt(p + offsets[i]), Forward, .15f); if (crystals[i]) Destroy(crystals[i]); }
        }

        IEnumerator Mark(OwnedSkill s, Vector3 p, Enemy e)
        {
            if (!Valid(e)) yield break;
            int serial = e.serial;
            var fx = Play("witchmark.dart", p, e.Pos - p);
            yield return Glide(fx, p, e, 14, curve: 1);
            if (fx) Destroy(fx);
            if (!Valid(e) || e.serial != serial) yield break;
            SorcererTarget?.Invoke(s.def.id,e.Pos+Vector3.up);
            Strike(s, e, p, curse: 6);
            if (e.Alive && e.Cursed && markedSeekers.Add(serial)) yield return SeekerBrand(e, serial);
        }

        readonly HashSet<int> markedSeekers = new();
        IEnumerator SeekerBrand(Enemy foe, int serial)
        {
            float height = foe.model != null ? foe.model.height * foe.scaleMul : 1.9f;
            var brand = Play("witchmark.hit", foe.Pos + Vector3.up * (height + .14f), Forward);
            if (brand) brand.transform.SetParent(foe.transform, true);
            try
            {
                while (foe && foe.serial == serial && foe.Alive && foe.Cursed) yield return null;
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
            foreach (var other in Nearby(e.Pos, DomainRules.ContagionRadius).Where(o => o != e && !o.Cursed).Take(SkillTracks.CurseJumps(mark)))
                StartCoroutine(Mark(mark, e.Pos + Vector3.up, other));
        }

        IEnumerator Glyph(OwnedSkill s, Vector3 p)
        {
            bool tree = hangingTree;
            var thicket = SorcererProps.Bramble(p,Forward,Reach(s),tree,571 + glyphSeed++);
            var stems = thicket.transform.Cast<Transform>().ToArray();
            var bases = stems.Select(t => t.localPosition).ToArray();
            var rotations = stems.Select(t => t.localRotation).ToArray();
            var bark=stems.Select(t=>t.GetComponentsInChildren<MeshRenderer>()).ToArray();
            foreach (var stem in bark)
                foreach (var wood in stem)
                    if (wood.name != "Violet veins") RecordDetail("glyph.sprung/wood",wood);
            var tipBlock=new MaterialPropertyBlock();
            var heights = stems.Select(t => SorcererProps.BoundsOf(t.gameObject).size.y).ToArray();
            float stub = tree ? .5f : .35f;
            var smoke = Play("glyph.smoke",GroundAt(p-Forward*Reach(s)*.8f),Forward,0,thicket.transform);
            for (float t=0;t<.4f;t+=Time.deltaTime)
            {
                for (int i=0;i<stems.Length;i++)
                    stems[i].localPosition = bases[i] - Vector3.up * (heights[i]-stub*Mathf.Clamp01((t-i*.025f)/(.4f-i*.025f)));
                yield return null;
            }
            for (int i=0;i<stems.Length;i++) stems[i].localPosition = bases[i] - Vector3.up*(heights[i]-stub);
            SorcererFx.Signal("glyph.armed",thicket);
            float timeout = Time.time + 5.6f;
            while (Nearby(p,1.1f).Count==0 && Time.time < timeout) yield return null;
            if (smoke) Destroy(smoke);
            if (Nearby(p,1.1f).Count==0) { Destroy(thicket); yield break; }
            // The roots break the earth inside the sprung trap. Seat each branch
            // separately on the terrain, leaving open ground between branches.
            for (int i=0;i<6;i++)
            {
                float radius=Reach(s);
                var dir=Yaw(Forward,i*60+17);
                var local=thicket.transform.InverseTransformPoint(GroundAt(p+dir*(radius*.48f))+Vector3.up*.035f);
                Detail(thicket.transform,SorcererCatalogue.Current.rootScars,local,
                    new Vector2(radius*.54f,radius*.92f),.60f,true,60*i+17);
            }
            for (int i=0;i<6;i++)
            {
                var branch = Yaw(Forward,i*60+17);
                Play("glyph.splinters",GroundAt(p+branch*(Reach(s)*.48f)),branch+Vector3.up,.36f);
            }
            Play("glyph.wither", p, Forward, 0, thicket.transform);
            Play("glyph.ash", p + Vector3.up * (tree ? 3.5f : 2), Forward, 0, thicket.transform);
            float last = s.mastery ? 2 : 0;
            int snaps = 0;
            for (float t=0;t<last+3;t+=Time.deltaTime)
            {
                if (snaps <= last && t>=snaps)
                {
                    Play("glyph.earth",tree ? p+Forward*.4f : thicket.transform.TransformPoint(bases[0]),Forward,.4f);
                    int shown=0;
                    foreach(var e in Nearby(p,Reach(s)))
                    {
                        if (shown++ < 10) Play("glyph.thorns",GroundAt(e.Pos),Horizontal(p-e.Pos),.6f);
                        Strike(s,e,p,curse:6);
                        e.ApplySlow(.4f,3f);
                    }
                    snaps++;
                    SorcererFx.Signal("glyph.sprung",thicket);
                }
                for(int i=0;i<stems.Length;i++)
                {
                    float age = t-i*.025f;
                    float k = Mathf.Clamp01(age/(tree?.22f:.18f));
                    float rise = k<.7f ? 1.08f*(1-Mathf.Pow(1-k/.7f,3)) : Mathf.Lerp(1.08f,1,(k-.7f)/.3f);
                    stems[i].localPosition = bases[i]-Vector3.up*(heights[i]-stub)*(1-rise);
                    stems[i].localRotation = rotations[i]*Quaternion.Euler(2*Mathf.Sin(t*Mathf.PI*2/1.6f+i)*k,tree?10*k:0,0);
                    float flashAge = age - (snaps-1);
                    SorcererProps.Tips(bark[i],tipBlock,1.2f,flashAge>=0 && flashAge<.08f ? 1 : 0);
                }
                yield return null;
            }
            // End the sustained particles before the stems sink.
            foreach (var ps in thicket.GetComponentsInChildren<ParticleSystem>())
                ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            foreach(var renderers in bark) SorcererProps.Tips(renderers,tipBlock,0,0);
            for(float t=0;t<.4f;t+=Time.deltaTime)
            {
                thicket.transform.position = p-Vector3.up*(.5f*t/.4f);
                thicket.transform.localScale = Vector3.one*(1-t/.4f);
                yield return null;
            }
            Destroy(thicket);
        }

        static IEnumerator Regrow(Transform spike,Vector3 size)
        {
            for(float t=0;t<.3f && spike;t+=Time.deltaTime)
            { spike.localScale=size*(t/.3f); yield return null; }
            if(spike) spike.localScale=size;
        }

        static IEnumerator BreakBoulder(Transform roll,Vector3 center)
        {
            var core=roll.GetChild(0);
            var spikes=Enumerable.Range(1,12).Select(i=>roll.GetChild(i)).ToArray();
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
                for(int i=0;i<12;i++)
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

        IEnumerator Fall(OwnedSkill s, Enemy target)
        {
            if (!Valid(target)) yield break;
            int serial = target.serial;
            var mark = Play("witchfall.mark", target.Pos + Vector3.up * 2.4f, Forward, 0, target.transform);
            if (mark)
            {
                var scale = mark.transform.localScale;
                for (float t = 0; t < .35f; t += Time.deltaTime)
                {
                    if (!mark) break;
                    mark.transform.Rotate(Vector3.up, 180 * Time.deltaTime, Space.World);
                    mark.transform.localScale = scale * (1 - Mathf.SmoothStep(0, 1, t / .35f));
                    yield return null;
                }
                if (mark) Destroy(mark);
            }
            else yield return new WaitForSeconds(.35f);
            if (!Valid(target) || target.serial != serial) yield break;
            var p = target.Pos;
            SorcererTarget?.Invoke(s.def.id,p + Vector3.up);
            var bolt = Play("witchfall.strike", p, Vector3.forward, .12f);
            if (bolt) bolt.transform.localScale = Vector3.Scale(bolt.transform.localScale, new Vector3(1, .8f, 1));

            Play("witchfall.fork",p + Vector3.up*.25f,Vector3.up,.32f);
            Play("witchfall.arc", p + Vector3.up, Forward, .4f, target.transform);
            Strike(s, target, p, target.Cursed ? 2 : 1);
            int n = 0;
            foreach (var e in Nearby(p, Reach(s)).Where(e => e != target))
            {
                if (++n <= 6)
                {
                    var fork=Play("witchfall.arc",e.Pos+Vector3.up,Forward,.4f,e.transform,.6f);
                    if (fork)
                    {
                        var arc=fork.AddComponent<LineRenderer>();
                        arc.sharedMaterial=SorcererCatalogue.Current.strikeBranch;
                        arc.useWorldSpace=true; arc.positionCount=4;
                        arc.startWidth=.16f; arc.endWidth=.055f;
                        SorcererFx.RecordDetail("witchfall.arc/discharge",arc);
                        Play("witchfall.fork",e.Pos+Vector3.up*.4f,Horizontal(p-e.Pos),.30f);
                        var from=p+Vector3.up*.16f; var to=e.Pos+Vector3.up;
                        arc.SetPositions(new[]{from,Vector3.Lerp(from,to,.38f)+Vector3.up*.38f,
                            Vector3.Lerp(from,to,.68f)-Vector3.up*.12f,to});
                    }
                }
                Strike(s, e, p, e.Cursed ? .8f : .4f);
            }
        }

        const float RayLength = 10f;
        protected const float RayRibbonWidth = 1.16f;

        void PositionRay(LineRenderer ribbon, Vector3 aim)
        {
            var head = Head;
            ribbon.transform.SetPositionAndRotation(head, Face(aim));
            // Aim across the top of the front rank. A chest-height ribbon hides the
            // same torsos throughout the hold even as its surface texture scrolls.
            float pitch = Mathf.Clamp((Origin.y + 2.35f - head.y) / (RayLength*.5f),0,.18f);
            ribbon.SetPosition(1, (Vector3.forward + Vector3.up*pitch).normalized * RayLength);
        }

        // A ray audition may supply eight directional clips. Keep the hero's
        // original playable handles valid so normal locomotion resumes on release.
        static System.Action RayGait(Animator animator,AnimationClip[] clips)
        {
            if (!animator || clips==null || clips.Length!=8 || clips.Any(c=>!c)) return null;
            var graph=animator.playableGraph;
            if (!graph.IsValid() || graph.GetRootPlayableCount()==0) return null;
            Playable FindMixer(Playable input)
            {
                if (!input.IsValid()) return Playable.Null;
                if (input.GetPlayableType()==typeof(AnimationMixerPlayable) && input.GetInputCount()==10 &&
                    Enumerable.Range(2,8).All(i=>input.GetInput(i).IsValid() &&
                        input.GetInput(i).GetPlayableType()==typeof(AnimationClipPlayable))) return input;
                for (int i=0;i<input.GetInputCount();i++)
                {
                    var found=FindMixer(input.GetInput(i));
                    if (found.IsValid()) return found;
                }
                return Playable.Null;
            }
            var mixer=FindMixer(graph.GetRootPlayable(0));
            if (!mixer.IsValid()) return null;
            var originals=new AnimationClipPlayable[8];
            var temporary=new AnimationClipPlayable[8];
            for (int i=0;i<8;i++)
            {
                int slot=i+2;
                var original=originals[i]=(AnimationClipPlayable)mixer.GetInput(slot);
                var next=temporary[i]=AnimationClipPlayable.Create(graph,clips[i]);
                next.SetApplyFootIK(true);
                next.SetTime(original.GetTime()/Mathf.Max(.001f,original.GetAnimationClip().length)%1*clips[i].length);
                next.SetSpeed(original.GetSpeed());
                float weight=mixer.GetInputWeight(slot);
                graph.Disconnect(mixer,slot); graph.Connect(next,0,mixer,slot);
                mixer.SetInputWeight(slot,weight);
            }
            return () =>
            {
                if (!graph.IsValid() || !mixer.IsValid()) return;
                for (int i=0;i<8;i++)
                {
                    int slot=i+2;
                    float weight=mixer.GetInputWeight(slot);
                    graph.Disconnect(mixer,slot); graph.Connect(originals[i],0,mixer,slot);
                    mixer.SetInputWeight(slot,weight);
                    temporary[i].Destroy();
                }
            };
        }

        IEnumerator Ray(OwnedSkill s, Vector3 aim)
        {
            var beam = Play("bloodray.beam", Head, aim);
            if (!beam) yield break;
            float width = Reach(s), life = 1.5f + .4f * Up(s, SkillTracks.Count), next = 0;
            var ribbon = beam.AddComponent<LineRenderer>();
            ribbon.useWorldSpace = false;
            ribbon.alignment = LineAlignment.View;
            ribbon.textureMode = LineTextureMode.Stretch;
            ribbon.positionCount = 2;
            ribbon.SetPosition(0, Vector3.zero);
            ribbon.startWidth = ribbon.endWidth = RayRibbonWidth;
            ribbon.sharedMaterial = SorcererCatalogue.Current.rayBand;
            SorcererFx.RecordDetail("bloodray.beam/fix11 ribbon",ribbon);
            ribbon.sortingOrder = 20;
            ribbon.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float nextSpray = .05f;
            int spray = 0;
            bool midHold = false;
            holdRayUntil = Time.time + life;
            var hold = Library.AnimClip(SorcererCatalogue.Current.rayHold);
            bool staticPose = SorcererCatalogue.Current.rayHold == "s_c_ray_c";
            Caster.body.anim.Play(hold,.06f,staticPose ? 0 : 1,staticPose ? hold.length-.001f : 0,true);
            Caster.body.anim.SetSplit(1,true);
            var restoreGait=RayGait(Caster.body.animator,SorcererCatalogue.Current.rayStrafe);
            var carryGrip = Caster.body.animator.GetComponent<HandGrip>();
            bool restoreGrip=carryGrip && carryGrip.enabled;
            if(restoreGrip) carryGrip.enabled=false;
            rayBeam=ribbon; rayAim=aim;
            try
            {
                for (float t = 0; t < life && !Caster.Dead && Caster.state != Hero.State.Dodge; t += Time.deltaTime)
                {
                    aim = Vector3.RotateTowards(aim, Forward, Time.deltaTime * 1.5f, 0);
                    rayAim=aim;
                    PositionRay(ribbon, aim);
                    if (t >= nextSpray)
                    {
                        nextSpray += .12f;
                        var side = Vector3.Cross(Vector3.up,aim) * ((spray & 1) == 0 ? 1 : -1);
                        float along = .08f + .84f * Mathf.Repeat(spray * .618034f,1);
                        var stream = ribbon.transform.TransformPoint(ribbon.GetPosition(1) * along);
                        Play("bloodray.splat", stream + side*(RayRibbonWidth*.48f),
                            (aim*.4f + side + Vector3.up*.35f).normalized, .34f);
                        spray++;
                    }
                    if (t >= next)
                    {
                        next += .25f; int shown = 0;
                        foreach (var e in Nearby(Head, RayLength + 1))
                        {
                            var off = Horizontal(e.Pos - Head); float d = Vector3.Dot(off, aim);
                            if (d < 0 || d > RayLength || (off - aim * d).magnitude > width * .5f + e.Radius) continue;
                            if (shown++ < 6)
                            {
                                var side = Vector3.Cross(Vector3.up,aim);
                                var edge = e.Pos + side * (Vector3.Dot(off,side) >= 0 ? e.Radius : -e.Radius);
                                Play("bloodray.splat",edge + Vector3.up*.45f,aim,.18f);
                            }
                            var point = e.Pos;
                            if (Strike(s, e, Head, .25f, bleed: .35f) && s.mastery)
                            {
                                Play("bloodray.burst", point + Vector3.up, aim, .3f);
                                foreach (var other in Nearby(point, 2)) Strike(s, other, point, .5f, bleed: .35f);
                            }
                            Caster.LifeSteal(Damage(s) * .25f * .03f);
                        }
                        if (shown > 0) Play("bloodray.heal", Head, aim, .25f, Caster.body.StaffAnchor);
                    }
                    if (!midHold && t >= life * .5f + .06f)
                    {
                        midHold = true;
                        SorcererFx.Signal("bloodray.midHold", beam);
                    }
                    yield return null;
                }
            }
            finally
            {
                restoreGait?.Invoke();
                if(restoreGrip && carryGrip) carryGrip.enabled=true;
                rayBeam=null;
                if(beam) Destroy(beam);
                holdRayUntil=Time.time;
            }
            if (!Caster.Dead && Caster.state != Hero.State.Dodge)
            {
                var exit = Library.AnimClip("s_c_ray_out");
                Caster.body.anim.Play(exit,.04f,exit.length/.2f);
                rayExitStart=Time.time;
                holdRayUntil=Time.time+.2f;
                Caster.body.anim.SetSplit(1, true);
            }
        }

        readonly List<int> undertowXp = new();
        float undertowUntil;
        internal bool BankUndertowXp(Vector3 position, int award)
        {
            if (Time.time >= undertowUntil || !Caster || Caster.Dead ||
                (position - Origin).sqrMagnitude > 64 || award <= 0) return false;
            undertowXp.Add(award);
            return true;
        }

        IEnumerator Tide(OwnedSkill s)
        {
            Vector3 p = Origin;
            SorcererFx.Signal("redtide.before",Caster.gameObject);
            if (s.mastery) undertowUntil = Time.time + 1;
            for (int i = 0; i < 9; i++)
            {
                var d = Yaw(Forward, i * 40);
                const float inner = 1.5f;
                float outer = Reach(s) + 2.5f;
                var pos = GroundAt(p + d * inner) + Vector3.up * .16f;
                var plume = Play("redtide.splash", pos, d, .32f);
                if (plume)
                {
                    Play("redtide.drops",pos,d+Vector3.up*.20f,.30f,plume.transform);
                    StartCoroutine(TidePlume(plume,pos,GroundAt(p+d*outer)+Vector3.up*.16f,inner,outer));
                }
            }
            var thrown = new List<Enemy>();
            int skids=0;
            foreach (var e in Nearby(p, Reach(s)))
            {
                float distance = Horizontal(e.Pos-p).magnitude;
                float travel = Mathf.Clamp(Reach(s)+2.5f-distance,2.5f,5.5f);
                float power = Damage(s);
                Skills.HitOne(e,p,power,s,stagger:true,knock:0,bleed:power*.5f,chill:0,curse:0,tideTravel:travel);
                if (e.Alive && e.tideRecovery>0 && e.tideAge==0)
                {
                    if (thrown.Count<16) Play("redtide.splat",e.Pos+Vector3.up,e.Pos-p,.35f);
                    if (!e.Unflinching && skids++==0) Play("redtide.skid",GroundAt(e.Pos),e.Pos-p,.30f,e.transform);
                    thrown.Add(e);
                }
                else if (e.Alive && e.Unflinching)
                {
                    var front = Horizontal(p-e.Pos).normalized;
                    for(int i=-1;i<=1;i+=2)
                    {
                        Play("redtide.splat",e.Pos+front*e.Radius+Vector3.up+Vector3.Cross(front,Vector3.up)*i*.18f,front,.35f);
                    }
                }
            }
            if (thrown.Count>=3)
            {
                Caster.body.anim.HitStop(.07f);
                foreach(var e in thrown) if(e.anim) e.anim.HitStop(.07f);
            }
            if (ShakeEnabled) CameraRig.Shake(2,p,40f);
            GMAudio.Play("sigil.area",p);
            if (!s.mastery) yield break;
            yield return new WaitForSeconds(1);
            foreach (int award in undertowXp) battle.GiveXp(award);
            undertowXp.Clear();
            foreach (var e in Nearby(Origin, Reach(s)).Where(e => e.Bleeding).Take(5))
            {
                var start = e.Pos + Vector3.up;
                var pull = Play("redtide.pull", start, Origin - start, .5f);
                if (pull) StartCoroutine(Slide(pull, start, Head, .45f));
                Caster.Heal(Caster.HpMax * .03f);
            }
        }
        static IEnumerator TidePlume(GameObject plume, Vector3 start, Vector3 end, float inner, float outer)
        {
            var sheets = plume.GetComponentsInChildren<ParticleSystem>()
                .Where(ps => ps.name is "MainSplash" or "Splash" or "DarkBackWater").ToArray();
            for(float t=0;t<=.30f && plume;t+=Time.deltaTime)
            {
                float phase = t / .30f;
                float travel = 1 - Mathf.Pow(1-phase,3);
                float lift = Mathf.Sin(phase*Mathf.PI);
                plume.transform.position = Vector3.Lerp(start,end,travel) + Vector3.up*(.30f*lift);
                // Each pack sheet spans its 40-degree sector as the wave expands.
                float width = 2 * Mathf.Lerp(inner,outer,travel) * Mathf.Tan(20*Mathf.Deg2Rad);
                foreach (var sheet in sheets)
                {
                    sheet.transform.localScale = new Vector3(width,1,1);
                    sheet.transform.localRotation = Quaternion.Euler(Mathf.Lerp(-32,50,phase),0,0);
                }
                yield return null;
            }
            if (plume) Destroy(plume);
        }
        static IEnumerator Slide(GameObject go, Vector3 start, Vector3 end, float time)
        {
            for (float t = 0; t < time && go; t += Time.deltaTime)
            { go.transform.position = Vector3.Lerp(start, end, t / time); yield return null; }
            if (go) go.transform.position = end;
        }

        IEnumerator Stones(OwnedSkill s)
        {
            stonesActive = true;
            int count = 3 + Up(s, SkillTracks.Count);
            var stones = new GameObject[count];
            var cuts = new Dictionary<(int stone, int foe), float>();
            float angle = 0, window = 0; int shown = 0;
            for (int i = 0; i < count; i++)
            {
                var radial=Yaw(Vector3.forward,360f*i/count);
                stones[i] = Play("bloodstones.stone",Origin+Vector3.up+radial*Reach(s),Vector3.Cross(Vector3.up,radial));
            }
            try
            {
                while (stonesActive && Caster && !Caster.Dead && count == 3 + Up(s, SkillTracks.Count))
                {
                    float degreesPerSecond = 180 * (1 + .15f * Up(s, SkillTracks.Speed)) * (s.mastery && Caster.Hp < Caster.HpMax * .5f ? 2 : 1);
                    angle += degreesPerSecond * Time.deltaTime;
                    if (Time.time >= window) { window = Time.time + 1; shown = 0; foreach (var key in cuts.Where(pair => pair.Value <= Time.time).Select(pair => pair.Key).ToArray()) cuts.Remove(key); }
                    for (int i = 0; i < count; i++)
                    {
                        var radial = Yaw(Vector3.forward, angle + 360f * i / count);
                        var at = Origin + Vector3.up + radial * Reach(s); var tangent = Vector3.Cross(Vector3.up, radial);
                        if (stones[i])
                        {
                            stones[i].transform.SetPositionAndRotation(at, Face(tangent));
                        }
                        foreach (var e in Nearby(at, .75f))
                        {
                            var key = (i, e.serial);
                            if (cuts.TryGetValue(key, out float due) && Time.time < due) continue;
                            cuts[key] = Time.time + .5f;
                            if (shown++ < 6)
                            {
                                Play("bloodstones.cut", at, tangent, .20f);
                                Play("bloodstones.drip", GroundAt(e.Pos), tangent, .35f);
                            }
                            Strike(s, e, at, bleed: .5f); Caster.LifeSteal(Damage(s) * .05f);
                        }
                    }
                    yield return null;
                }
            }
            finally { foreach (var go in stones) if (go) Destroy(go); stonesActive = false; }
        }

        IEnumerator Spikes(OwnedSkill s, Vector3 aim)
        {
            Vector3 p = GroundAt(Caster.body.StaffFoot);
            var dirs = s.mastery ? new[] { Yaw(aim, -18), Yaw(aim, 18) } : new[] { aim };
            int n = SkillTracks.Spikes(s), shown = 0;
            float radius = Reach(s);
            foreach (var d in dirs) StartCoroutine(SpikeFront(p, d, 1 + (n - 1) * 2));
            for (int i = 0; i < n; i++)
            {
                foreach (var d in dirs)
                {
                    var at = p + d * (1 + i * 2);
                    foreach (var e in Nearby(at, radius))
                    { if (shown++ < 10) Play("spikes.hit", e.Pos + Vector3.up, d, .15f); Strike(s, e, p, .7f, knock: 1.2f); }
                }
                yield return new WaitForSeconds(.15f / (n - 1));
            }
        }

        IEnumerator SpikeFront(Vector3 start, Vector3 aim, float reach)
        {
            const int count = 7;
            var row = Play("spikes.row", GroundAt(start+aim*.55f), aim, .82f);
            if (!row) yield break;
            var cat = SorcererCatalogue.Current;
            var teeth = new Transform[count];
            var bases = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                bases[i] = GroundAt(start + aim * Mathf.Lerp(.55f, reach, i / (count - 1f)));
                teeth[i] = SorcererCatalogue.AddSpike(row.transform, cat.spike, cat.spikeFinish, 1.35f + .12f * (i % 3));
                RecordDetail("spikes.row/ivory tusks",teeth[i].GetComponent<MeshRenderer>());
                teeth[i].gameObject.SetActive(false);
            }
            SorcererFx.Signal("spikes.front",row);
            for (float t = 0; t < .78f && row; t += Time.deltaTime)
            {
                for (int i = 0; i < count; i++)
                {
                    float age = t - i * .15f / (count - 1);
                    if (age < 0) continue;
                    var tooth = teeth[i];
                    if (!tooth.gameObject.activeSelf)
                    {
                        tooth.gameObject.SetActive(true);
                        if (i > 0) Play("spikes.row",bases[i],aim,.64f);
                        Play("spikes.debris",bases[i],(aim+Vector3.up).normalized,.40f);
                        var seat=row.transform.InverseTransformPoint(bases[i]+Vector3.up*.025f);
                        var furrow=Detail(row.transform,cat.boneFurrow,seat,new Vector2(.82f,1.05f),.64f,true,i*37);
                        SorcererFx.RecordDetail("spikes.row/broken ground",furrow);
                    }
                    float exposed = Mathf.Min(Mathf.Clamp01(age / .075f), 1 - Mathf.SmoothStep(0, 1, (age - .32f) / .24f));
                    tooth.position = bases[i] - Vector3.up * (1 - exposed) * 1.7f;
                }
                yield return null;
            }
        }

        IEnumerator Skull(OwnedSkill s, Vector3 start, Enemy e)
        {
            // Roll in the plane of the face so the sockets and jaw remain in silhouette on each hop.
            var view = CameraRig.I ? CameraRig.I.cam : null;
            var go = Play("charnelskull.skull", start, view ? view.transform.position - start : -Forward);
            if (!go) yield break;
            // The thread follows the flight path in world metres, independently of the prop scale and spin.
            var dust = Play("charnelskull.trail", start, Forward);
            var struck = new HashSet<int>();
            int hops = 5 + Up(s, SkillTracks.Count);
            for (int i = 0; i < hops && Valid(e); i++)
            {
                int serial = e.serial; struck.Add(serial);
                yield return Glide(go, start, e, 14, 1.2f, spin: true, dust: dust ? dust.transform : null);
                start = go.transform.position;
                if (Valid(e) && e.serial == serial)
                { SorcererTarget?.Invoke(s.def.id,e.Pos+Vector3.up); Play("charnelskull.bounce", start, Forward, .25f); Strike(s, e, start); }
                e = Nearby(start, 5).FirstOrDefault(next => !struck.Contains(next.serial));
            }
            Destroy(go);
            if (dust) Destroy(dust, .3f);
            Play("charnelskull.break", start, Forward, .4f);
            if (!s.mastery) yield break;
            for (int i = 0; i < 2; i++) Play("charnelskull.break", start + Yaw(Forward, i * 180) * 1.25f, Forward, .4f);
            foreach (var victim in Nearby(start, 2.5f)) Strike(s, victim, start, 1 / 1.4f);
        }
    }
}
