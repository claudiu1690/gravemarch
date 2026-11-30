// Owner: Knight lane.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public static class Techniques
    {
        // Contact times are source seconds on the clip (before playback speed), from Gate 0 and its review
        // (2026-11-28). Choose an index per weapon in each row (-1 parks that weapon's move).
        // from: the clip starts there (t_pommel skips its parry guard). more: later contacts on the same clip.
        public sealed class Take
        {
            public readonly string key, then;
            public readonly float hit, greatHit, thenHit, from;
            public readonly float[] more;
            public Take(string key, float hit, string then = null, float greatHit = -1f, float thenHit = 0f, float from = 0f, float[] more = null)
            {
                this.key = key; this.hit = hit; this.then = then; this.thenHit = thenHit; this.from = from;
                this.greatHit = greatHit < 0 ? hit : greatHit; this.more = more ?? Array.Empty<float>();
            }
            public float Contact(bool great) => great ? greatHit : hit;
        }
        public sealed class ClipRow
        {
            public readonly string id;
            public readonly int oneHand, great;
            public readonly Take[] Candidates;
            public ClipRow(string id, int oneHand, int great, params Take[] options)
            { this.id = id; this.oneHand = oneHand; this.great = great; Candidates = options; }
            // A chained fallback also gets a standalone take for its second contact.
            public IEnumerable<Take> Auditions => Candidates.Concat(Candidates.Where(t => t.then != null)
                .Select(t => new Take(t.then, t.thenHit)));
            public Take Selected(bool twoHand)
            {
                int i = twoHand ? great : oneHand;
                return i >= 0 ? Candidates[i] : null;
            }
            public string MissingClip(WeaponType weapon, Func<string, AnimationClip> resolve, out Take take)
            {
                take = Selected(weapon == WeaponType.Greatsword);
                if (take == null) return "(no selected take)";
                if (string.IsNullOrEmpty(take.key)) return "(empty clip key)";
                if (!resolve(take.key)) return take.key;
                return take.then != null && !resolve(take.then) ? take.then : null;
            }
        }
        // Shipped picks (lead's ruling, docs/step8_agent_ops.md): the first index is 1H (sword, axe, mace), the second GS.
        //  Rime Sweep      w_gs_turn 0.894 (both)
        //  Shatterblow     t_shatter 0.771 (1H) / k_atk2h 0.557 (GS)
        //  Marking Thrust  k_atk1 0.297 (1H) / w_sword_thrust 0.915 (GS)
        //  Headsman's Leap t_leap 1.030 (1H) / w_mace_slam 0.488 (GS); travel by code
        //  Rending Flurry  h_thrust 0.564 (1H) / t_flurry_gs 0.40 and 0.849 (GS, two cuts)
        //  Bonebreaker     t_kick 0.40 (both), plants 0.3 s
        //  Grave Quake     k_atk5 0.262 (1H) / w_axe_hew 0.86 (GS)
        //  Rime Stomp      t_stomp_hop 0.599 (both), plants 0.3 s
        //  Dooming Blow    t_pommel from 0.30, jab 0.46 (1H) / w_mace_slam 0.488 (GS)
        //  War Cry         t_cry_c 0.45 (both), upper body, never plants
        public static readonly ClipRow[] Clips = {
            new("rimesweep", 0, 0, new Take("w_gs_turn", .894f), new Take("w_gs_b", .310f, greatHit: .293f)),
            new("shatterblow", 0, 1, new Take("t_shatter", .771f), new Take("k_atk2h", .557f), new Take("k_atk5", .262f)),
            new("markingthrust", 1, 0, new Take("w_sword_thrust", .949f, greatHit: .915f), new Take("k_atk1", .297f)),
            new("headsmansleap", 0, 1, new Take("t_leap", 1.030f), new Take("w_mace_slam", .488f)),
            new("rendingflurry", 0, 1, new Take("h_thrust", .564f, greatHit: .761f), new Take("t_flurry_gs", .40f, more: new[] { .849f })),
            new("bonebreaker", 0, 0, new Take("t_kick", .40f), new Take("t_barge", .172f), new Take("t_shove", .571f)),
            new("gravequake", 0, 1, new Take("k_atk5", .262f), new Take("w_axe_hew", .86f), new Take("w_mace_slam", .488f)),
            // Reference only. Red Harvest still fires and spins through Abilities.OnKill.
            new("harvest", 0, 0, new Take("BodySpin", .197f)),
            new("rimestomp", 0, 0, new Take("t_stomp_hop", .599f), new Take("t_stomp", .593f), new Take("w_mace_slam", .488f)),
            new("doomingblow", 0, 1, new Take("t_pommel", .46f, from: .30f), new Take("w_mace_slam", .488f), new Take("t_punch", .2225f)),
            new("warcry", 0, 0, new Take("t_cry_c", .45f), new Take("t_cry", .65f), new Take("t_cry_b", .65f))
        };
        internal static readonly Dictionary<string, ClipRow> ById = Clips.ToDictionary(r => r.id);
        public static bool Owns(string id) => id != null && id != "harvest" && ById.ContainsKey(id);
        internal static bool IsEquipped(OwnedSkill s) => HeroKit.Current == HeroKit.Knight && !HeroKit.OldKnight &&
            Owns(s?.def?.id) && BuildData.Skill(s.def.id) == s.def && Battle.Build?.Owned(s.def.id) == s;

        // The seam owns base power and cooldown in SkillDef. Keep the deal, trigger,
        // geometry and stat preview on the same row; distance is independent of grip.
        public sealed class Rule : SkillTracks.Def
        {
            public float trigger, reach, grow, angle, knock, plant;
            public float? meleePadding;
            public int limit, chillStacks;
            public float curseSeconds, brittleSeconds, staggerSeconds, lineWidth;
            public (float width, float seconds, float interval, float power, int chill) wake;
            public (float radius, float grow, float power, int chill, float frozenMultiplier, float freezeSeconds, int eliteChill) shatter;
            public (float damage, float curse) deepMark;
            public (float minimum, float halfAngle, float travel, float cursedMultiplier) leap;
            public (int cuts, float interval, float bleed, float duration, float masteryDuration) flurry;
            public (float knockStep, float scatterRadius) kick;
            public (float delay, float radius, float power) aftershock;
            public (int freeze, float seconds, int masteryFreeze, float masterySeconds, int eliteChill) stomp;
            public (float curseStep, float spreadRadius, float spreadCurse) doom;
            public (float seconds, float step, float speed, float stronger, float steal, float perKill, float maxExtra) cry;
            public Rule(float trigger, float reach, float grow, float angle, int limit, float knock,
                int track, string small, int cap, string mastery, string line)
            {
                this.trigger = trigger; this.reach = reach; this.grow = grow;
                this.angle = angle; this.limit = limit; this.knock = knock;
                tracks = new[] { Card(SkillTracks.Dmg, "More damage", 4), Card(SkillTracks.Speed, "Sooner", 3), Card(track, small, cap) };
                this.mastery = mastery; masteryLine = line;
            }
            internal static SkillTracks.Track Card(int index, string sub, int cap) => new() { index = index, sub = sub, cap = cap };
        }
        public static readonly Dictionary<string, SkillTracks.Def> Tracks = new()
        {
            ["rimesweep"] = new Rule(3.5f, 3.4f, .3f, 200, 0, .8f, SkillTracks.Area, "Longer reach", 3, "Rime Wake", "The sweep leaves a strip of frost that hurts and Chills.")
                { chillStacks = 2, wake = (2, 3, .5f, .3f, 1) },
            ["shatterblow"] = new Rule(3, 2.8f, 0, 70, 3, 0, SkillTracks.Area, "Wider shatter", 3, "Cold Snap", "If no frozen foe is hit, the first foe struck freezes.")
                { shatter = (3, .4f, 1.5f, 1, 2, 1.5f, 2) },
            ["markingthrust"] = new Rule(5, 4.5f, .6f, 0, 0, .6f, SkillTracks.Area, "Longer", 3, "Deep Mark", "The first foe in the line takes half again as much, and its Curse lasts twice as long.")
                { lineWidth = 1, curseSeconds = 6, deepMark = (1.5f, 2) },
            ["headsmansleap"] = new Rule(9, 3.2f, .35f, 360, 0, 1.2f, SkillTracks.Area, "Wider", 3, "Final Stroke", "Cursed foes take half again as much from the landing.")
                { curseSeconds = 6, staggerSeconds = .4f, leap = (3.5f, 60, .35f, 1.5f) },
            ["rendingflurry"] = new Rule(2.6f, 2.6f, 0, 90, 3, 0, SkillTracks.Count, "One more cut", 2, "Deep Cuts", "Its Bleed lasts twice as long.")
                { meleePadding = .3f, flurry = (3, .12f, .4f, 3, 6) },
            ["bonebreaker"] = new Rule(2.4f, 2.4f, 0, 60, 3, 2.6f, SkillTracks.Extra, "Throws further", 2, "Scatter", "A thrown foe makes foes Brittle where it lands.")
                { meleePadding = .3f, brittleSeconds = 5, plant = .3f, kick = (.6f, 1.5f) },
            ["gravequake"] = new Rule(4f, 3.5f, .35f, 360, 0, 0, SkillTracks.Area, "Wider", 3, "Aftershock", "A second, wider quake follows.")
                { brittleSeconds = 5, staggerSeconds = .5f, aftershock = (.4f, 1.5f, .6f) },
            // Wave 2 (brief 3.5). Onslaught is left out (no owned clip passed Gate 0; lead's ruling).
            ["rimestomp"] = new Rule(3, 3, .3f, 360, 0, 0, SkillTracks.Area, "Wider", 3, "Deep Freeze", "It freezes two more foes, and they stay frozen longer.")
                { chillStacks = 2, staggerSeconds = .3f, plant = .3f, stomp = (3, 1.5f, 5, 2.2f, 3) },
            ["doomingblow"] = new Rule(2.4f, 2.4f, 0, 360, 1, 0, SkillTracks.Extra, "Longer Curse", 2, "Spreading Doom", "If the foe dies while Cursed, the Curse passes to the foes around it.")
                { curseSeconds = 8, staggerSeconds = .6f, doom = (2, 3, 6) },
            ["warcry"] = new Rule(6, 4, 0, 360, 0, 0, SkillTracks.Extra, "Stronger", 2, "Bloodlust", "While the cry lasts, each kill makes it last a little longer.")
                {
                    staggerSeconds = .3f, cry = (5, 1, .25f, .05f, .02f, .3f, 4),
                    tracks = new[] { Rule.Card(SkillTracks.Area, "Lasts longer", 3), Rule.Card(SkillTracks.Speed, "Sooner", 3), Rule.Card(SkillTracks.Extra, "Stronger", 2) }
                }
        };
        internal static Rule For(OwnedSkill s) => (Rule)Tracks[s.def.id];
        static int Up(OwnedSkill s, int track) => s.up != null && track < s.up.Length ? s.up[track] : 0;
        static float Reach(OwnedSkill s) => For(s).reach + For(s).grow * Up(s, SkillTracks.Area);
        static float ShatterRadius(OwnedSkill s) => For(s).shatter.radius + For(s).shatter.grow * Up(s, SkillTracks.Area);
        static float Knock(OwnedSkill s) => For(s).knock + For(s).kick.knockStep * Up(s, SkillTracks.Extra);
        internal static int Cuts(OwnedSkill s) => For(s).flurry.cuts + Up(s, SkillTracks.Count);
        static float DoomCurse(OwnedSkill s) => For(s).curseSeconds + For(s).doom.curseStep * Up(s, SkillTracks.Extra);
        static float CrySeconds(OwnedSkill s) => For(s).cry.seconds + For(s).cry.step * Up(s, SkillTracks.Area);
        static float CryBoost(OwnedSkill s) => For(s).cry.speed + For(s).cry.stronger * Up(s, SkillTracks.Extra);
        static int FreezeCount(OwnedSkill s) => s.mastery ? For(s).stomp.masteryFreeze : For(s).stomp.freeze;
        static float FreezeSeconds(OwnedSkill s) => s.mastery ? For(s).stomp.masterySeconds : For(s).stomp.seconds;
        public static float? Every(OwnedSkill s) => Tracks.ContainsKey(s.def.id) ? s.def.cooldown *
            (1f - .1f * Up(s, SkillTracks.Speed)) * (1f - .05f * Stats.Pass("quickhands")) * ShrineGifts.Multiplier(Gift.Cooldowns, .75f) : (float?)null;
        public static float? Radius(OwnedSkill s) => Tracks.ContainsKey(s.def.id) ? Reach(s) : (float?)null;
        public static List<StatRow> Rows(OwnedSkill s, Hero h)
        {
            if (!Tracks.ContainsKey(s.def.id)) return null;
            var rows = new List<StatRow>();
            void Add(string label, string value) => rows.Add(new StatRow { label = label, now = value, next = "" });
            if (s.def.id == "warcry")
            {
                Add("How often", $"Every {Every(s):0.##} s");
                Add("Lasts", $"{CrySeconds(s):0.##} s");
                Add("Attack speed", $"+{CryBoost(s) * 100:0}%");
                Add("Life steal", $"+{For(s).cry.steal * 100:0}%");
                return rows;
            }
            Add("Damage", Mathf.RoundToInt(SkillTracks.Power(s, h)).ToString());
            Add("How often", $"Every {Every(s):0.##} s");
            Add("Reach", $"{Reach(s) * Stats.Area:0.##} m");
            if (For(s).angle > 0 && For(s).angle < 360) Add("Arc", $"{For(s).angle:0}°");
            switch (s.def.id)
            {
                case "shatterblow": Add("Shatter radius", $"{ShatterRadius(s) * Stats.Area:0.##} m"); break;
                case "rendingflurry": Add("Cuts", Cuts(s).ToString()); Add("Bleed lasts", $"{(s.mastery ? For(s).flurry.masteryDuration : For(s).flurry.duration):0.##} s"); break;
                case "bonebreaker": Add("Throws", $"{SkillTracks.ThrowMetres(Knock(s)):0.##} m"); break;
                case "rimestomp": Add("Freezes", $"{FreezeCount(s)} foes, {FreezeSeconds(s):0.#} s"); break;
                case "doomingblow": Add("Curse lasts", $"{DoomCurse(s):0.##} s"); break;
            }
            return rows;
        }

        static Vector3 Flat(Vector3 d) { d.y = 0; return d; }
        static bool Special(Enemy e) => e.kind.elite || e.kind.captain || e.kind.warden || e.kind.boss;
        internal static bool Targetable(Enemy e) => e && e.Alive && !e.InTell && !e.warded && e.state != Enemy.State.Wander && e.state != Enemy.State.Rising;
        static readonly Predicate<Enemy> thrustTarget = Targetable;
        static readonly List<Enemy> nearby = new();
        static Enemy aimedFoe;
        internal static bool Aim(Hero h, OwnedSkill s, out Vector3 aim, out Vector3 landing, bool casting = false)
        {
            var p = h.transform.position;
            aim = h.transform.forward; landing = p;
            Rule rule = For(s);
            string id = s.def.id;
            float hitReach = rule.trigger, trigger = rule.trigger, swingReach = 0f;
            // Leap selects a legal destination in its travel band. Its damage
            // radius belongs to the landing, not to the departure point.
            if (id == "headsmansleap") Horde.I.Query(p, rule.trigger, nearby);
            else
            {
                hitReach = Reach(s) * Stats.Area;
                if (id == "gravequake") trigger = hitReach + (rule.trigger - rule.reach);
                swingReach = h.SwingReachForTrigger;
                Horde.I.Query(p, hitReach, nearby, rule.meleePadding ?? 0f, swingReach, trigger);
            }
            if (id == "markingthrust")
            {
                if (Hero.DensestDirection(nearby, p, out aim, eligible: thrustTarget) > 0) return true;
                // A foe overlapping the hero has no sector. Use the regular target
                // check below and keep the hero's facing for a point-blank thrust.
                aim = h.transform.forward;
            }
            int bestPriority = -1;
            float bestScore = float.MinValue;
            Enemy best = null;
            foreach (var e in nearby)
            {
                if (!Targetable(e)) continue;
                var d = Flat(e.Pos - p);
                int priority = id == "shatterblow" && e.Frozen || (id == "bonebreaker" || id == "doomingblow") && Special(e) ? 1 : 0;
                float score = id == "doomingblow" ? e.hp : -d.sqrMagnitude;
                if (priority < bestPriority || priority == bestPriority && score <= bestScore) continue;
                bestPriority = priority; bestScore = score; best = e;
                if (d.sqrMagnitude > .0001f) aim = d.normalized;
            }
            if (!best)
            {
                SandboxCastTrace.Skip(id, "No target in reach", casting ? "TryCastTechnique/Aim" : null);
#if GM_SANDBOX
                SandboxArena.Current?.TraceNoTarget(h, s, casting, nearby, hitReach, swingReach, trigger);
#endif
                return false;
            }
            if (id == "warcry")
                aim = h.intent.move.sqrMagnitude > .04f ? Flat(h.intent.move).normalized : h.transform.forward;
            if (casting && id == "doomingblow") aimedFoe = best;
            if (id != "headsmansleap") return true;
            if (!h.LeapTarget(nearby, rule, out landing))
            {
                SandboxCastTrace.Skip(id, "No clear landing ahead");
                return false;
            }
            aim = Flat(landing - p).normalized;
            return true;
        }
        static readonly Func<string, AnimationClip> resolveClip = Library.AnimClip;
        static readonly HashSet<(string skill, WeaponType weapon)> warnedClips = new();
        internal static bool TryTake(OwnedSkill s, out Take take, bool casting = false)
        {
            var weapon = Weapons.Current;
            string missing = ById[s.def.id].MissingClip(weapon, resolveClip, out take);
            if (missing == null) return true;
            if (warnedClips.Add((s.def.id, weapon)))
                Debug.LogWarning($"[Techniques] {s.def.id} ({weapon}) missing clip {missing} in GMCoreLibrary.");
            SandboxCastTrace.Skip(s.def.id, "Weapon has no clip", casting ? "TryCastTechnique/TryTake " + missing : null);
            return false;
        }

        // FIFO from the first scan with a legal target this cooldown. Losing the
        // last nearby foe takes a skill out of contention without erasing its wait.
        static readonly List<OwnedSkill> waiting = new();
        static readonly HashSet<OwnedSkill> eligible = new();
        internal static void Scan(Hero h, OwnedSkill except = null)
        {
            eligible.Clear();
            waiting.RemoveAll(s => !IsEquipped(s) || s.cd > 0);
            foreach (var s in Battle.Build.skills)
            {
                if (s == except || !IsEquipped(s)) continue;
                if (s.cd > 0)
                {
                    SandboxCastTrace.Skip(s.def.id, "On cooldown");
                    continue;
                }
                if (!TryTake(s, out _) || !Aim(h, s, out _, out _)) continue;
                if (!waiting.Contains(s)) waiting.Add(s);
                eligible.Add(s);
            }
        }

        internal static OwnedSkill TakeOldestReady()
        {
            foreach (var s in waiting)
                if (eligible.Remove(s)) return s;
            return null;
        }

        internal static void CastStarted(OwnedSkill s)
        {
            waiting.Remove(s);
            eligible.Remove(s); // A manual sandbox request can start between automatic scans.
        }

        internal static void ClearQueue()
        {
            waiting.Clear();
            eligible.Clear();
        }

        public static void Tick(Hero h, float dt)
        {
            if (HeroKit.Current != HeroKit.Knight || HeroKit.OldKnight) return;
            if (h.ScanTechniqueDue)
            {
                h.ScannedTechniques();
                Scan(h, except: h.queuedTechnique);
            }
            if (h.queuedTechnique != null || eligible.Count == 0 || !h.CanQueueTechnique) return;
            h.queuedTechnique = TakeOldestReady();
#if GM_SANDBOX
            if (h.queuedTechnique != null)
                foreach (var other in eligible)
                    SandboxCastTrace.Skip(other.def.id, "Queued: " + h.queuedTechnique.def.name);
#endif
        }

        // War Cry's effect and the wave 2 state, reset at every battle start.
        static float cryUntil, cryBonus, cryBoost;
        static readonly Dictionary<Enemy, float> doomed = new(), stompFrozen = new();
        public static bool CryActive => cryUntil > 0f && Time.time < cryUntil && Battle.Build?.Owned("warcry") != null;
        /// War Cry: attack speed multiplier (Stats.AttackSpeed) and extra life steal (Stats.LifeSteal, so the cap holds).
        public static float CrySpeed => CryActive ? 1f + cryBoost : 1f;
        public static float CrySteal => CryActive ? ((Rule)Tracks["warcry"]).cry.steal : 0f;
        public static float CryHealed;
        internal static void BattleStart()
        {
            cryUntil = cryBonus = cryBoost = 0; CryHealed = 0;
            ClearQueue();
            doomed.Clear(); stompFrozen.Clear(); aimedFoe = null;
        }

        public static void OnKill(Enemy e)
        {
            if (HeroKit.Current != HeroKit.Knight || HeroKit.OldKnight || Battle.Build == null || !e) return;
            var cry = Battle.Build.Owned("warcry");
            if (cry != null && cry.mastery && CryActive)
            {
                var r = For(cry);
                float add = Mathf.Min(r.cry.perKill, r.cry.maxExtra - cryBonus);
                if (add > 0) { cryBonus += add; cryUntil += add; }
            }
            if (!doomed.Remove(e, out float until)) return;
            var doom = Battle.Build.Owned("doomingblow");
            if (doom == null || !doom.mastery || Time.time >= until || !e.Cursed) return;
            SpreadDoom(e, For(doom));
        }
        public static float OnHit(Hero hero, float damage) => damage;

        static HashSet<string> soundKeys;
        internal static void Sound(string id, Vector3 at, string fallback)
        {
            if (soundKeys == null)
            {
                var bank = Resources.Load<GMSoundBank>("GMSoundBank");
                soundKeys = new HashSet<string>();
                if (bank && bank.cues != null) foreach (var cue in bank.cues) if (cue != null) soundKeys.Add(cue.id);
            }
            GMAudio.Play(soundKeys.Contains(id) ? id : fallback, at);
        }
        const int MaxHitFlashes = 3;
        static void Fx(string key, string fallback, Vector3 at, Vector3 aim, float scale = 1f, float life = 1.2f)
        {
            FxPool.Play(fallback != null && !Library.Fx(key) ? fallback : key, at, Quaternion.LookRotation(aim),
                scale, life, default, null, scaleSigil: true);
        }

        sealed class Blow
        {
            internal Hero hero;
            internal OwnedSkill skill;
            internal Vector3 origin, aim;
            internal float power, reach;
            internal readonly HashSet<Enemy> foes;
            internal Blow(Hero h, OwnedSkill s, Vector3 o, Vector3 a)
            {
                hero = h; skill = s; aim = a; origin = o;
                power = SkillTracks.Power(s, h); reach = Reach(s) * Stats.Area;
                if (AutoPilotStep8Knight.Logging) foes = new HashSet<Enemy>();
            }
            internal void Count(Enemy e)
            {
                if (foes != null && foes.Add(e)) AutoPilotStep8Knight.Contact(skill.def.id);
            }
            internal bool Live => hero && !hero.Dead && Hero.I == hero && Battle.I && !Battle.I.over && Battle.Build?.Owned(skill.def.id) == skill;
            internal void Later(float delay, Action work) => Battle.After(delay, () => { if (Live) hero.AutomaticTechnique(work); });
        }

        public static void Resolve(Hero h, OwnedSkill s, Vector3 o, Vector3 aim)
        {
            if (!IsEquipped(s)) { SandboxCastTrace.Skip(s?.def?.id, "Skill no longer held", "Resolve/contact"); return; }
            var b = new Blow(h, s, o, aim);
            SandboxCastTrace.Cast(s.def.id);
            AutoPilotStep8Knight.BeforeHit(h, s);
            h.TechniqueLanded();
            Battle.Build.lastSkillId = s.def.id; Battle.Build.lastSkillDamage = b.power;
            // Play the spatial cue once. The existing SkillFired listener replays the same cue at the listener.
            switch (s.def.id)
            {
                case "rimesweep": Sweep(b); break;
                case "shatterblow": Shatter(b); break;
                case "markingthrust": Thrust(b); break;
                case "headsmansleap": Landing(b); break;
                case "rendingflurry": Flurry(b); break;
                case "bonebreaker": Kick(b); break;
                case "gravequake":
                    Sound(s.def.id, o, "shards");
                    Quake(b, false);
                    if (s.mastery) b.Later(For(s).aftershock.delay, () => Quake(b, true));
                    break;
                case "rimestomp": Stomp(b); break;
                case "doomingblow": Doom(b); break;
                case "warcry": Cry(b); break;
            }
            AutoPilotStep8Knight.AfterHit(h, s, b.foes?.Count ?? 0);
        }

        // Line and Ring in Skills hard-wire null as their source (a weapon swing).
        // Use the same Horde query and HitOne path for attributed or per-foe hits.
        static List<Enemy> Contacts(Vector3 p, float radius, Vector3 dir, float angle = 360, int limit = 0, float? meleePadding = null)
        {
            var list = new List<Enemy>();
            Horde.I.Query(p, radius, list, meleePadding);
            list.RemoveAll(e => !Targetable(e) || angle < 360 && Vector3.Angle(dir, Flat(e.Pos - p)) > angle * .5f);
            list.Sort((a,b) => (a.Pos-p).sqrMagnitude.CompareTo((b.Pos-p).sqrMagnitude));
            if (limit > 0 && list.Count > limit) list.RemoveRange(limit, list.Count - limit);
            return list;
        }
        static List<Enemy> PreferredCone(Blow b, Func<Enemy, bool> priority)
        {
            var rule = For(b.skill);
            var foes = Contacts(b.origin, b.reach, b.aim, rule.angle, meleePadding: rule.meleePadding);
            var preferred = foes.Find(e => priority(e));
            Skills.PreferContact(foes, preferred);
            if (foes.Count > rule.limit) foes.RemoveRange(rule.limit, foes.Count - rule.limit);
            return foes;
        }

        static bool Hit(Blow b, Enemy e, Vector3 from, float power, bool stagger = false, float knock = 0,
            int chill = 0, float curse = 0, float stop = 0)
        {
            if (!Targetable(e)) return false;
            var was = e.state;
            Skills.HitOne(e, from, power, b.skill, stagger, knock, 0, chill, curse);
            // Hurt owns poise and immunity. Set the length only for a newly accepted reaction.
            if (stop > 0 && was != Enemy.State.Flinch && e.state == Enemy.State.Flinch)
            {
                e.staggerUntil = Time.time + stop;
                e.StartCoroutine(EndStagger(e, e.staggerUntil));
            }
            b.Count(e);
            return true;
        }
        // A real stagger has already entered Flinch and applied its knock. Release
        // that reaction at the technique's duration without disturbing a new state.
        // Enemy-owned coroutines stop automatically when the horde recycles a body.
        static IEnumerator EndStagger(Enemy e, float until)
        {
            yield return new WaitForSeconds(Mathf.Max(0, until - Time.time));
            if (e.state != Enemy.State.Flinch || e.staggerUntil != until) yield break;
            e.state = Enemy.State.Chase;
            e.GetComponentInChildren<Anim>()?.Stop(.15f);
        }
        // Chill short of freezing (captains, elites, Wardens and Lords where a rule says "Chilled instead").
        static void ChillBelowFreeze(Enemy e, int add)
        {
            int freezeAt = Battle.Build.Dominion(Domain.Frost, 3) ? DomainRules.DeepChill : DomainRules.FreezeStacks;
            int stacks = Time.time <= e.chillUntil ? e.chill : 0;
            e.chill = Mathf.Min(freezeAt - 1, stacks + add);
            e.chillUntil = Time.time + 3f + Stats.ChillLonger;
        }

        static void Sweep(Blow b)
        {
            var rule = For(b.skill);
            Sound(b.skill.def.id, b.origin, "lance");
            Fx("t_rime_arc", "k_slash_fin", b.origin + Vector3.up, b.aim);
            Skills.Arc(b.origin, b.aim, Reach(b.skill), rule.angle, b.power, b.skill, false, rule.knock, chill: rule.chillStacks);
            for (int i = 0; i < Skills.Struck.Count; i++)
            {
                var e = Skills.Struck[i];
                b.Count(e);
                if (i < MaxHitFlashes) Fx("frost_hit", null, e.Pos + Vector3.up, b.aim, .65f);
            }
            if (!b.skill.mastery) return;
            float mid = b.reach, halfWidth = rule.wake.width * .5f;
            const int marks = 5;
            float sector = rule.angle / marks;
            // Local X follows the tangent. Allow the soft ends to overlap at each sector boundary.
            float length = 2.3f * mid * Mathf.Tan(sector * .5f * Mathf.Deg2Rad);
            for (int i = 0; i < marks; i++)
            {
                var d = Quaternion.AngleAxis((i + .5f) * sector - rule.angle * .5f, Vector3.up) * b.aim;
                var at = b.origin + d * mid;
                at.y = Horde.GroundY(at, b.origin.y);
                FxPool.PlayRimeWake(at, d, rule.wake.width, length, rule.wake.seconds);
            }
            for (int i = 1; i * rule.wake.interval <= rule.wake.seconds; i++) b.Later(i * rule.wake.interval, () => {
                foreach (var e in Contacts(b.origin, mid + halfWidth, b.aim, rule.angle))
                    if (Mathf.Abs(Flat(e.Pos - b.origin).magnitude - mid) <= halfWidth + e.Radius)
                        Hit(b, e, b.origin, b.power * rule.wake.power, chill: rule.wake.chill);
            });
        }
        static void Shatter(Blow b)
        {
            var s = b.skill; var rule = For(s);
            Sound(s.def.id, b.origin, "hit.heavy");
            Fx("t_shatter_chop", "k_slash", b.origin + Vector3.up, b.aim);
            var list = PreferredCone(b, e => e.Frozen);
            var shards = new List<(Enemy foe, Vector3 pos)>();
            Enemy first = null;
            foreach (var e in list)
            {
                bool frozen = e.Frozen;
                if (frozen && stompFrozen.Remove(e, out float until) && Time.time <= until) AutoPilotStep8Knight.StompShattered();
                if (!Hit(b, e, b.origin, b.power * (frozen ? rule.shatter.frozenMultiplier : 1f), stagger: true)) continue;
                if (!first) first = e;
                if (frozen) { shards.Add((e, e.Pos)); e.frozenUntil = 0; e.chill = 0; }
            }
            if (shards.Count == 0 && s.mastery && first && first.Alive)
            {
                if (Special(first))
                {
                    ChillBelowFreeze(first, rule.shatter.eliteChill);
                    Fx("frost_hit", null, first.Pos + Vector3.up, b.aim, .65f);
                }
                else { first.ApplyChill(DomainRules.FreezeStacks); first.frozenUntil = Time.time + rule.shatter.freezeSeconds; }
            }
            for (int i = 0; i < shards.Count; i++)
            {
                var shard = shards[i];
                Sound("shatterblow.shatter", shard.pos, "lance.hit");
                if (i == 0) Fx("t_shatter_ice", "burst_frost", shard.pos, b.aim, .8f);
                else Fx("burst_frost", null, shard.pos, b.aim, .45f);
                foreach (var other in Contacts(shard.pos, ShatterRadius(s) * Stats.Area, b.aim))
                    if (other != shard.foe) Hit(b, other, shard.pos, b.power * (rule.shatter.power / s.def.power), chill: rule.shatter.chill);
            }
        }
        static void Thrust(Blow b)
        {
            Sound(b.skill.def.id, b.origin, "witchmark");
            Fx("t_mark_prick", "sword_thrust", b.origin + Vector3.up, b.aim, b.reach / 4.5f);
            var list = Contacts(b.origin + b.aim * (.5f * b.reach), .5f * b.reach + 1f, b.aim);
            list.Sort((a,c) => Vector3.Dot(a.Pos - c.Pos, b.aim).CompareTo(0f));
            var right = Vector3.Cross(Vector3.up, b.aim);
            var rule = For(b.skill);
            int hits = 0;
            foreach (var e in list)
            {
                var d = Flat(e.Pos - b.origin); float along = Vector3.Dot(d, b.aim);
                if (along < 0 || along > b.reach + e.Radius || Mathf.Abs(Vector3.Dot(right, d)) > rule.lineWidth * .5f + e.Radius) continue;
                bool deep = hits == 0 && b.skill.mastery;
                if (!Hit(b, e, b.origin, b.power * (deep ? rule.deepMark.damage : 1f), knock: rule.knock, curse: rule.curseSeconds * (deep ? rule.deepMark.curse : 1f))) continue;
                if (hits++ < MaxHitFlashes) Fx("curse_hit", null, e.Pos + Vector3.up, b.aim, .65f);
            }
        }
        static void Landing(Blow b)
        {
            // Lead's ruling: the landing shows burst_hex and crack, no slash.
            Sound("headsmansleap.land", b.origin, "hit.heavy");
            Fx("burst_hex", null, b.origin, b.aim); Fx("crack", null, b.origin, b.aim);
            var rule = For(b.skill);
            foreach (var e in Contacts(b.origin, b.reach, b.aim))
                Hit(b, e, b.origin, b.power * (b.skill.mastery && e.Cursed ? rule.leap.cursedMultiplier : 1f),
                    true, rule.knock, curse: rule.curseSeconds, stop: rule.staggerSeconds);
        }

        // The first cut lands on the clip's first contact; a take with later contacts (t_flurry_gs) lands the next
        // cuts on them; any further cut follows the last one by the interval. The hero holds the pose until the last.
        static void Flurry(Blow b)
        {
            var s = b.skill; var rule = For(s);
            Sound(s.def.id, b.origin, "harvest");
            Cut(b, 0);
            var take = b.hero.CurrentTake;
            float first = take != null ? take.Contact(Weapons.Current == WeaponType.Greatsword) : 0f;
            float speed = Mathf.Max(.1f, b.hero.TechniqueSpeedAfter), delay = 0f;
            for (int i = 1; i < Cuts(s); i++)
            {
                int cut = i;
                delay = take != null && i - 1 < take.more.Length ? (take.more[i - 1] - first) / speed : delay + rule.flurry.interval;
                b.Later(delay, () => Cut(b, cut));
            }
            b.hero.HoldTechnique(delay);
        }
        static readonly float[] rolls = { -25, 200, 160 };
        static void Cut(Blow b, int index)
        {
            var p = b.hero.transform.position;
            FxPool.Play("k_slash_blood", p + Vector3.up, Quaternion.LookRotation(b.aim) * Quaternion.Euler(0,0,rolls[index % 3]), 1f, .5f);
            var rule = For(b.skill);
            int flashes = 0;
            foreach (var e in Contacts(p, b.reach, b.aim, rule.angle, rule.limit, rule.meleePadding))
            {
                float hp = e.hp;
                if (!Hit(b, e, p, b.power)) continue;
                if (flashes++ < MaxHitFlashes) Fx("hit_axe_blood", null, e.Pos + Vector3.up, b.aim, .6f);
                if (e.Alive && hp > e.hp)
                    e.StartCoroutine(CutBleed(b, e, (hp-e.hp) * rule.flurry.bleed / rule.flurry.duration,
                        b.skill.mastery ? rule.flurry.masteryDuration : rule.flurry.duration));
            }
        }
        // Native bleed uses the strongest source. Track each cut for its own duration
        // and attribute its actual ticks to the flurry while preserving the native status.
        static IEnumerator CutBleed(Blow b, Enemy e, float dps, float seconds)
        {
            while (seconds > 0 && b.Live && e.Alive)
            {
                if (!e.Bleeding || e.bleedDps == 0) e.ApplyBleed(0, seconds);
                yield return null;
                if (!b.Live || !e.Alive) yield break;
                float dt = Mathf.Min(Time.deltaTime, seconds);
                if (dt <= 0) continue;
                float damage = dt * dps;
                seconds -= dt; e.hp -= damage;
                Battle.ReportDamage(b.skill.def.name, damage);
                if (Battle.Build.Dominion(Domain.Blood, 3))
                {
                    b.hero.Heal(damage * DomainRules.BleedHeal);
                    Battle.Build.LogBonus(Domain.Blood, 3, "healing from Bleed");
                }
                if (e.hp <= 0) { Enemy.BleedKills++; e.Die(e.Pos - e.transform.forward); }
            }
        }

        static void Kick(Blow b)
        {
            Sound(b.skill.def.id, b.origin, "hit.heavy");
            Fx("t_bone_kick", "hit_puff", b.origin + b.aim + Vector3.up * .65f, b.aim);
            var rule = For(b.skill);
            foreach (var e in PreferredCone(b, Special))
            {
                if (!Hit(b, e, b.origin, b.power, true, Knock(b.skill))) continue;
                e.ApplyBrittle(rule.brittleSeconds);
                Fx("hit_gs_push", null, e.Pos, b.aim);
                if (b.skill.mastery && e.Alive && !e.Immovable && e.state == Enemy.State.Flinch)
                    e.StartCoroutine(ScatterAtRest(b, e));
            }
        }
        static IEnumerator ScatterAtRest(Blow b, Enemy e)
        {
            var start = e.Pos;
            var prev = start;
            do
            {
                yield return null;
                if (!b.Live || !e.Alive) yield break;
                if (Time.deltaTime <= 0) continue;
                if ((e.Pos - prev).sqrMagnitude < .00001f && (prev-start).sqrMagnitude > .01f) break;
                prev = e.Pos;
            } while (e.state == Enemy.State.Flinch);
            if ((e.Pos-start).sqrMagnitude < .01f) yield break;
            var at = e.Pos; var rule = For(b.skill);
            Fx("bone_hit", null, at, b.aim);
            b.hero.AutomaticTechnique(() => {
                foreach (var other in Contacts(at, rule.kick.scatterRadius, b.aim)) other.ApplyBrittle(rule.brittleSeconds);
            });
        }

        static void Quake(Blow b, bool after)
        {
            var rule = For(b.skill);
            float r = b.reach * (after ? rule.aftershock.radius : 1f);
            if (after) { Sound("gravequake.after", b.origin, "shards.hit"); Fx("crack", null, b.origin, b.aim, r / 3.5f); }
            else
            {
                Fx("t_quake_ring", "mace_ring", b.origin, b.aim, r / 3.5f);
                Fx("gs_dust_wave", null, b.origin, b.aim);
                for (int i = 0; i < 6; i++)
                {
                    var d = Quaternion.AngleAxis(60 * i, Vector3.up) * b.aim;
                    var eruption = b.origin + d * r;
                    eruption.y = Horde.GroundY(eruption, b.origin.y);
                    Fx("bone_burst", null, eruption, d, .6f);
                }
            }
            var affected = Contacts(b.origin, r, b.aim);
            var alreadyFlinching = new HashSet<Enemy>(affected.Where(e => e.state == Enemy.State.Flinch));
            Skills.Area(b.origin, r / Stats.Area, b.power * (after ? rule.aftershock.power : 1f), b.origin, b.skill, stagger: true);
            foreach (var e in affected)
            {
                b.Count(e); e.ApplyBrittle(rule.brittleSeconds);
                if (e.state != Enemy.State.Flinch || alreadyFlinching.Contains(e)) continue;
                e.staggerUntil = Time.time + rule.staggerSeconds;
                e.StartCoroutine(EndStagger(e, e.staggerUntil));
            }
        }

        // Rime Stomp: a ring round the hero; every foe is hit, the nearest few freeze (a captain, elite, Warden or
        // Lord among them is Chilled 3 stacks, short of freezing), the rest are Chilled 2 stacks.
        static void Stomp(Blow b)
        {
            var s = b.skill; var rule = For(s);
            Sound(s.def.id, b.origin, "hit.heavy");
            Fx("t_stomp_ring", "burst_frost", b.origin, b.aim, b.reach / 3f);
            var ring = Library.Fx("t_stomp_ring");
            if (!ring || !ring.transform.Find("gs_dust_wave")) Fx("gs_dust_wave", null, b.origin, b.aim);
            // The nearest foes that survive the blow freeze (in a dense crowd the nearest often die of it).
            var foes = Contacts(b.origin, b.reach, b.aim);
            var survivors = new List<Enemy>();
            foreach (var e in foes)
                if (Hit(b, e, b.origin, b.power, true, stop: rule.staggerSeconds) && e.Alive) survivors.Add(e);
            int freeze = FreezeCount(s), frozen = 0;
            int flashes = 0;
            for (int i = 0; i < survivors.Count; i++)
            {
                var e = survivors[i];
                if (i >= freeze || Special(e))
                {
                    if (i >= freeze) e.ApplyChill(rule.chillStacks);
                    else ChillBelowFreeze(e, rule.stomp.eliteChill);
                    if (flashes++ < MaxHitFlashes) Fx("frost_hit", null, e.Pos + Vector3.up, b.aim, .65f);
                    continue;
                }
                e.ApplyChill(DomainRules.FreezeStacks);
                e.frozenUntil = Mathf.Max(e.frozenUntil, Time.time + FreezeSeconds(s));
                stompFrozen[e] = e.frozenUntil;
                frozen++;
            }
            AutoPilotStep8Knight.StompFroze(frozen);
        }

        // Dooming Blow: one foe, the strongest in reach; always a critical hit, Cursed, staggered (not Lords or the
        // Regent). The crit is forced by peeking HitOne's own roll: no double crit, no new rule in Skills.
        static void Doom(Blow b)
        {
            var s = b.skill; var rule = For(s);
            var target = aimedFoe && Targetable(aimedFoe) && Flat(aimedFoe.Pos - b.origin).magnitude <= b.reach + 1f ? aimedFoe : null;
            if (!target)
                foreach (var e in Contacts(b.origin, b.reach, b.aim))
                    if (!target || Special(e) && !Special(target) || Special(e) == Special(target) && e.hp > target.hp) target = e;
            aimedFoe = null;
            Sound(s.def.id, b.origin, "hit.heavy");
            if (!target) return;
            var st = UnityEngine.Random.state;
            bool rolled = UnityEngine.Random.value < .1f + Stats.Crit;
            UnityEngine.Random.state = st;
            float power = rolled ? b.power : b.power * Stats.CritDamage;
            bool lord = target.kind.boss;
            Fx("t_doom_hit", "curse_hit", target.Pos + Vector3.up, b.aim, .7f);
            if (!Hit(b, target, b.origin, power, !lord, stop: lord ? 0 : rule.staggerSeconds, curse: DoomCurse(s))) return;
            AutoPilotStep8Knight.DoomHit(Special(target));
            if (!s.mastery) return;
            // The Curse lands before the blow (HitOne), so a foe the blow kills also dies Cursed.
            if (target.Alive) doomed[target] = Time.time + DoomCurse(s);
            else { doomed.Remove(target); SpreadDoom(target, rule); }
        }
        static void SpreadDoom(Enemy e, Rule rule)
        {
            Fx("burst_hex", null, e.Pos, Vector3.forward, .55f);
            int n = 0;
            foreach (var other in Contacts(e.Pos, rule.doom.spreadRadius, Vector3.forward))
                if (other != e) { other.ApplyCurse(rule.doom.spreadCurse); n++; }
            AutoPilotStep8Knight.DoomSpread(n);
        }

        // War Cry: no hit. Foes within reach stagger (not captains, elites, Wardens or Lords); for a few seconds the
        // hero attacks faster and steals a little more life (Stats.AttackSpeed and Stats.LifeSteal read CrySpeed/CrySteal).
        static void Cry(Blow b)
        {
            var s = b.skill; var rule = For(s);
            Sound(s.def.id, b.origin, "harvest");
            Fx("t_cry_ring", "blood_cast", b.origin + Vector3.up * .1f, b.hero.transform.forward, .8f, .8f);
            foreach (var e in Contacts(b.origin, b.reach, b.aim))
            {
                if (Special(e)) continue;
                e.Stagger(rule.staggerSeconds);
                b.Count(e);
            }
            cryUntil = Time.time + CrySeconds(s); cryBonus = 0; cryBoost = CryBoost(s);
            AutoPilotStep8Knight.CryFired();
        }
    }
}
