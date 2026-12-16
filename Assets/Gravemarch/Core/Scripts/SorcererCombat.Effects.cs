using System;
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
        IEnumerator Glide(GameObject fx, Vector3 start, Enemy target, float speed, float arc, float curve,
            bool spin = false, Func<Vector3, Enemy> retarget = null, Action<Enemy> arrived = null, GameObject trail = null)
        {
            if (!Valid(target)) yield break;
            int serial = target.serial;
            var leg = start;
            Vector3 Contact()
            {
                if (!spin) return target.Pos + Vector3.up;
                var incoming = Horizontal(leg - target.Pos).normalized;
                // Preserve the flight contact point when the visible skull is resized.
                return target.Pos + Vector3.up * 1.5f + incoming * (target.Radius + .5f);
            }
            var end = Contact();
            var point = leg;
            float phase = 0f;
            while (BloodBoneLive)
            {
                if (!Valid(target) || target.serial != serial)
                {
                    target = retarget?.Invoke(point);
                    if (!target) yield break;
                    serial = target.serial;
                    leg = point;
                    phase = 0f;
                }
                end = Contact();
                var chord = end - leg;
                var offset = Vector3.up * arc + Vector3.Cross(Vector3.up, Horizontal(chord).normalized) * curve;
                var tangent = chord + offset * (4f * (1f - 2f * phase));
                phase = Mathf.Min(1f, phase + speed * Time.deltaTime / Mathf.Max(.03f, tangent.magnitude));
                var next = BowPoint(leg, end, offset, phase);
                var heading = next - point;
                if (fx)
                {
                    if (spin)
                        fx.transform.Rotate(Vector3.forward, 720f * Time.deltaTime);
                    else if (heading.sqrMagnitude > .0001f)
                        fx.transform.rotation = Face(heading);
                    fx.transform.position = next;
                }
                if (trail) trail.transform.SetPositionAndRotation(next, Face(heading));
                point = next;
                if (phase >= 1f)
                {
                    arrived?.Invoke(target);
                    yield break;
                }
                yield return null;
            }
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
            const float last = 0;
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
                        Strike(s, e, p, curse: 6, directContact: snaps == 0);
                        e.ApplySlow(.4f,3f);
                    }
                    if (snaps == 0) SpellImpact(s, p);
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

        internal const float RayLength = 10f;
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
                            Strike(s, e, Head, .25f, bleed: .35f);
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

    }
}
