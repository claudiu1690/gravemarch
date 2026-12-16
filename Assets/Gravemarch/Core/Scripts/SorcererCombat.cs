using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Gravemarch.Core.SorcererFx;

namespace Gravemarch.Core
{
    public partial class SorcererCombat : MonoBehaviour
    {
        internal static readonly string[] SpellIds = { "bolt", "lance", "hoarfrost", "glacierheart", "witchmark", "glyph", "witchfall", "bloodray", "redtide", "bloodstones", "spikes", "shards", "charnelskull" };
        internal static readonly string[] PathSpellIds = { "bolt", "hoarfrost", "glacierheart", "witchmark", "witchfall", "redtide", "bloodstones", "spikes", "charnelskull" };
        protected static readonly string[] castKeys = { "k_c_bolt", "k_c_direct", "s_c_spread", "s_c_push", "k_c_call", "k_c_ground", "s_c_call_down", "s_c_ray_in", "k_c_omni", null, "s_c_staff_strike", null, "s_c_throw" };
        internal static bool IsSorcerer => HeroKit.Current == HeroKit.Sorcerer;
        protected bool casting;
        internal static SorcererCombat Active { get; private set; }
        protected Battle battle;
        protected virtual bool ShakeEnabled => true;
        protected virtual bool Training => false;
        bool SandboxPathLooks
        {
            get
            {
#if GM_SANDBOX
                return this is SandboxArena { SorcererPaths: true };
#else
                return false;
#endif
            }
        }

        internal void Bind(Battle owner)
        {
            Active = this;
            battle = owner;
            SorcererFx.Reset();
            RuneBook.Changed += RefreshEquippedRunes;
        }

        void RefreshEquippedRunes()
        {
            if (Caster && Caster.body) Caster.body.SetStaffRunes(RuneBook.Socketed(0), RuneBook.Socketed(1));
        }

        protected virtual void OnDestroy()
        {
            RuneBook.Changed -= RefreshEquippedRunes;
            if (Active == this) Active = null;
        }

        protected bool hangingTree = true;
        int glyphSeed;
        Vector3 rayAim;
        LineRenderer rayBeam;
        int nextAuto;
        float holdRayUntil, rayLoadStart=-1, rayExitStart=-1;
        protected readonly string[] castAudit = new string[13];
        protected Hero Caster => Hero.I;
        protected Vector3 Origin => Caster.transform.position;
        protected Vector3 Head => Caster.body.StaffTip;
        Vector3 Palm => Caster.body.leftHand ? Caster.body.leftHand.position : Head;
        protected Vector3 Forward => Caster.transform.forward;
        protected static Vector3 Yaw(Vector3 aim, float angle) => Quaternion.Euler(0, angle, 0) * aim;
        protected static Vector3 GroundAt(Vector3 p) => new(p.x, Horde.GroundY(p, p.y) + .025f, p.z);
        protected static Vector3 Horizontal(Vector3 p) => new(p.x, 0, p.z);
        protected static bool Valid(Enemy e) => e && e.Alive && !e.InTell;
        protected static List<Enemy> Nearby(Vector3 p, float range)
        {
            var list = new List<Enemy>();
            Horde.I.Query(p, range + 2, list);
            return list.Where(e => Valid(e) && Horizontal(e.Pos - p).sqrMagnitude <= range * range)
                .OrderBy(e => Horizontal(e.Pos - p).sqrMagnitude).ToList();
        }
        protected static int Up(OwnedSkill s, int track) => s.up?[track] ?? 0;
        protected static float Reach(OwnedSkill s) => (SorcererSkills.Radius(s) ?? SkillTracks.Radius(s)) * Stats.Area;
        float Damage(OwnedSkill s) => SkillTracks.Power(s, Caster) * (s.def.form == Form.Projectile ? Stats.ProjectileDamage : 1f);
        bool Strike(OwnedSkill s, Enemy e, Vector3 from, float fraction = 1, int chill = 0, float curse = 0,
            float bleed = 0, float knock = 0, List<Enemy> held = null, bool directContact = false)
        {
            float power = Damage(s) * fraction;
            if (!Valid(e)) return false;
            float hp = e.hp;
            bool killed = Skills.HitOne(e, from, power, s, false, knock, power * bleed, chill, curse,
                directContact: directContact || held != null);
            if (e.hp < hp) held?.Add(e);
            return killed;
        }

        void SpellImpact(OwnedSkill skill, Vector3 source, int? level = null, bool punch = true,
            [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            if (ShakeEnabled) CameraRig.ShakeSkill(skill.def.id, skill.def.name, source, level: level, punch: punch, caller: caller);
        }

        void HoldSpellContact(OwnedSkill skill, IEnumerable<Enemy> foes, bool holdCaster = false)
        {
            if (Caster) Caster.HoldTechniqueContact(CameraRig.ImpactTuning.For(skill.def.id).Hold, foes, holdCaster);
        }

        internal void TickSpells(float dt)
        {
            if (!IsSorcerer || !Caster || Caster.Dead || GameState.Flow != FlowState.Battle) return;
            var build = Battle.Build;
            if (build == null || !Horde.I || !battle || battle.over) return;
            var orbit = build.Owned("bloodstones");
            if (orbit != null && !stonesActive) CastSpell(orbit);
            if (Caster.state != Hero.State.Free || Enemy.All.Count == 0) return;
            for (int i = 0; i < SpellIds.Length; i++)
            {
                int n = nextAuto;
                nextAuto = (nextAuto + 1) % SpellIds.Length;
                var skill = build.Owned(SpellIds[n]);
                if (skill == null) continue;
                if (skill.cd > 0 || skill.def.id == "bloodstones" && stonesActive ||
                    skill.def.id == "redtide" && Nearby(Origin, Reach(skill)).Count < 3) continue;
                if (CastSpell(skill)) break;
            }
        }

        protected virtual void OnSpellReleased(string id) { }

        protected virtual void LateUpdate()
        {
            if (!Caster || !battle) return;
            if (IsSorcerer && SorcererCatalogue.Current)
            {
                var art=SorcererCatalogue.Current;
                if (rayBeam)
                {
                    Hero.I.body.SeatRay(art.looks[Caster.body.StaffLook],art,rayAim,Time.time);
                    PositionRay(rayBeam, rayAim);
                }
                else if(rayLoadStart>=0 && !Caster.Dead && Caster.state!=Hero.State.Dodge)
                    Caster.body.SeatRay(art.looks[Caster.body.StaffLook],art,rayAim,Time.time,Mathf.SmoothStep(0,1,(Time.time-rayLoadStart)/.30f));
                else if(rayExitStart>=0 && Time.time-rayExitStart<.2f && !Caster.Dead && Caster.state!=Hero.State.Dodge)
                    Caster.body.SeatRay(art.looks[Caster.body.StaffLook],art,rayAim,Time.time,Mathf.SmoothStep(1,0,(Time.time-rayExitStart)/.2f));
                else Hero.I.body.SeatStaff(art.looks[Caster.body.StaffLook]);
            }
        }

        internal bool CastSpell(OwnedSkill skill, bool roll = false)
        {
            if (!IsSorcerer || skill == null || !Caster || Caster.Dead || GameState.Flow != FlowState.Battle) return false;
            int index = Array.IndexOf(SpellIds, skill.def.id);
            if (index < 0 || !roll && (Caster.state != Hero.State.Free || casting && castKeys[index] != null)) return false;
            float seekRange = Spells.SeekRange(skill.def.id);
            var near = skill.def.id == "bolt" ? BoltCandidates(seekRange) : Nearby(Origin, seekRange);
            Enemy target = near.FirstOrDefault();
            if (skill.def.id is "bolt" or "witchfall")
                target = near.FirstOrDefault(e => e == battle.lord || e == Caster.RegentForAutoAim) ??
                    (skill.def.id == "witchfall" ? near.OrderByDescending(e => e.hp).FirstOrDefault() : target);
            if (!Training && skill.def.id == "bolt" && !target) return false;
            if (!target && skill.def.id is "witchfall" or "witchmark" or "charnelskull") return false;
            string key = roll ? null : castKeys[index];
            if (key != null && Time.time < holdRayUntil) return false;
            Vector3 aim = target ? Horizontal(target.Pos - Origin).normalized : Forward;
            if (skill.def.id == "spikes" && !roll) Hero.DensestDirection(Origin, 9, out aim);
            SorcererFx.BeginCast(skill.def.id);
            StartCoroutine(CastFrames(skill, index, key, target, roll ? Forward : aim));
            return true;
        }

        // A look trial uses the actual release decision, including self-centred
        // wards and the cluster chosen for a ground cast.
        protected event Action<string,Vector3> SorcererTarget;

        IEnumerator CastFrames(OwnedSkill s, int index, string key, Enemy target, Vector3 aim)
        {
            var clip = key != null ? Library.Clip(key) : null;
            if (key != null && (clip == null || !clip.clip)) { Debug.LogError("[SorcFx] Missing cast " + key); yield break; }
            if (clip != null)
            {
                casting = true;
                Caster.transform.rotation = Face(aim);
                float rate = s.def.id == "charnelskull" ? 1.6f : 1f;
                bool ray = s.def.id == "bloodray";
                if (s.def.id == "bolt") rate = BoltAnimationRate;
                float release = clip.hit;
                if(ray) { rate = release/.3f; rayAim=aim; rayLoadStart=Time.time; }
                Caster.body.anim.Play(clip.clip, .06f, rate,0,ray);
                Caster.body.anim.SetSplit(1, true);
                GameObject charge = null;
                if (s.def.id == "bloodray")
                {
                    charge = Play("bloodray.beam", Head, aim, 0, Caster.body.StaffAnchor);
                    if (charge) foreach (var r in charge.GetComponentsInChildren<Renderer>()) r.enabled &= r.name == "ChargingParticles";
                }
                float readyAt=Time.time+.30f;
                while (Caster.body.anim.Current == clip.clip && (ray ? Time.time<readyAt : Caster.body.anim.Time<release) && !Caster.Dead)
                    yield return null;
                if(ray) rayLoadStart=-1;
                if (charge) Destroy(charge);
                casting = false;
                if (Caster.Dead || Caster.body.anim.Current != clip.clip) yield break;
                castAudit[index] = FormattableString.Invariant($"{s.def.name}\t{key}\t{release:F3}\t{Caster.body.anim.Time:F3}");
            }
            else castAudit[index] = s.def.name + "\tnone\t-\t-";
            if (key != null) Caster.body.PulseStaff();
            // Path casts play once through the SkillFired audio subscription below.
            if (Array.IndexOf(PathSpellIds, s.def.id) < 0) GMAudio.Play(s.def.id);
            int boltStep = 0;
            if (s.def.id == "bolt") boltStep = ReleaseBoltClock(s);
            else s.cd = s.lastCdTotal = SorcererSkills.Every(s) ?? SkillTracks.Every(s);
            OnSpellReleased(s.def.id);
            Battle.Build.lastSkillId = s.def.id;
            Battle.Build.lastSkillDamage = Damage(s);
            GameEvents.SkillFired?.Invoke(s.def.id);
            if (s.def.id is not ("glyph" or "hoarfrost" or "glacierheart"))
            {
                Vector3 point = s.def.id switch
                {
                    "redtide" or "bloodstones" => Origin + Vector3.up,
                    "spikes" => GroundAt(Caster.body.StaffFoot + aim * (1 + (SkillTracks.Spikes(s)-1))),
                    _ => target ? target.Pos + Vector3.up : Origin + aim * 4 + Vector3.up
                };
                SorcererTarget?.Invoke(s.def.id,point);
            }
            switch (s.def.id)
            {
                case "bolt": CastBolt(s, aim, boltStep, target); break;
                case "lance":
                    Play("lance.cast", Palm, aim, .15f);
                    for (int i = 0; i < 1 + Stats.ExtraProjectiles; i++)
                    {
                        if (i > 0) yield return new WaitForSeconds(.06f);
                        StartCoroutine(ParkedProjectile(s, Palm + Vector3.Cross(Vector3.up, aim) * (.5f * i), aim, SkillTracks.LancePierce(s)));
                    }
                    break;
                case "shards":
                    int count = SkillTracks.ShardCount(s);
                    var shoulder = Origin + Vector3.up * 1.45f - Caster.transform.right * .24f;
                    for (int i = 0; i < count; i++) StartCoroutine(ParkedProjectile(s, shoulder, Yaw(aim, 12 * (i - (count - 1) * .5f)), 1));
                    break;
                case "glacierheart": CastGlacier(s, target, aim, key != null); break;
                case "charnelskull": StartCoroutine(Skull(s, Palm, target)); break;
                case "witchmark": CastMark(s, aim); break;
                case "witchfall": CastFall(s, target); break;
                case "bloodstones":
                    if (!stonesActive) StartCoroutine(Stones(s));
                    break;
                case "spikes": StartCoroutine(Spikes(s, aim)); break;
                case "redtide": StartCoroutine(Tide(s)); break;
                case "bloodray": StartCoroutine(Ray(s, aim)); break;
                case "hoarfrost": CastField(s, aim); break;
                case "glyph":
                    if (Hero.DensestCluster(Origin, 12, out var centre) == 0) centre = Origin + aim * 4;
                    SorcererTarget?.Invoke(s.def.id,GroundAt(centre));
                    for (int i = 0; i <= Up(s, SkillTracks.Count); i++)
                        StartCoroutine(Glyph(s, GroundAt(centre + Vector3.Cross(aim, Vector3.up) * i * 2)));
                    break;
            }
        }

        IEnumerator ParkedProjectile(OwnedSkill s, Vector3 pos, Vector3 aim, int pierce)
        {
            string id = s.def.id;
            string key = id == "shards" ? "shards.needle" : "lance.spear";
            var go = Play(key, pos, aim);
            if (!go) yield break;
            var hit = new HashSet<int>();
            const float range = 18;
            float travelled = 0;
            Vector3 start = pos;
            int shown = 0;
            while (travelled < range && hit.Count < pierce)
            {
                yield return null;
                float step = Mathf.Min(22 * Time.deltaTime, range - travelled);
                var end = pos + aim * step;
                foreach (var e in Nearby((pos + end) * .5f, step * .5f + 2))
                {
                    var offset = Horizontal(e.Pos - pos);
                    var closest = aim * Mathf.Clamp(Vector3.Dot(offset, aim), 0, step);
                    if ((offset - closest).magnitude > e.Radius + .18f || !hit.Add(e.serial)) continue;
                    var point = e.Pos + Vector3.up;
                    SorcererTarget?.Invoke(id,point);
                    Strike(s, e, start, chill: id == "lance" ? 1 : 0);
                    if (shown++ < (id == "lance" ? 10 : 8))
                        Play(id + ".hit", point, aim, id == "lance" ? .4f : .2f);
                    if (hit.Count >= pierce) { end = point; break; }
                }
                travelled += step; pos = end; go.transform.position = pos;
            }
            if (id=="shards")
            {
                var slivers=go.GetComponentInChildren<TrailRenderer>();
                if (slivers)
                {
                    slivers.transform.SetParent(null,true);
                    slivers.emitting=false;
                    SorcererFx.Signal("shards.wake",slivers.gameObject);
                    Destroy(slivers.gameObject,slivers.time);
                }
            }
            Destroy(go);
        }
    }
}
