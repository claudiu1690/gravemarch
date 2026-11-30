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
            readonly Take sword, axe, mace, great;
            public readonly Take[] Candidates;
            public ClipRow(string id, int sword, int axe, int mace, int great, params Take[] options)
            {
                this.id = id; Candidates = options;
                this.sword = Bind(sword); this.axe = Bind(axe); this.mace = Bind(mace); this.great = Bind(great, true);

                // Auditions retain both contact measurements. A selected take keeps the weapon's
                // measurement even if the hero swaps gear during the cast.
                Take Bind(int i, bool twoHand = false)
                {
                    if (i < 0) return null;
                    var take = options[i];
                    return take.greatHit == take.hit ? take :
                        new Take(take.key, take.Contact(twoHand), take.then, thenHit: take.thenHit, from: take.from, more: take.more);
                }
            }
            public ClipRow(string id, Take greatsword)
            {
                this.id = id;
                great = greatsword;
                Candidates = new[] { greatsword };
            }

            // A chained fallback also gets a standalone take for its second contact.
            public IEnumerable<Take> Auditions => Candidates.Concat(Candidates.Where(t => t.then != null)
                .Select(t => new Take(t.then, t.thenHit)));
            public Take Selected(WeaponType weapon) => weapon switch
            {
                WeaponType.Sword => sword,
                WeaponType.Axe => axe,
                WeaponType.Mace => mace,
                WeaponType.Greatsword => great,
                _ => null
            };
            // The existing timing proof calls this at contact, after the take is locked.
            public Take Selected(bool twoHand) => Hero.I && Hero.I.state == Hero.State.Cast &&
                Hero.I.CurrentTake is { } active ? active : Selected(twoHand ? WeaponType.Greatsword : Weapons.Current);

            public string MissingClip(WeaponType weapon, Func<string, AnimationClip> resolve, out Take take)
            {
                take = Selected(weapon);
                if (take == null) return "(no selected take)";
                if (string.IsNullOrEmpty(take.key)) return "(empty clip key)";
                if (!resolve(take.key)) return take.key;
                return take.then != null && !resolve(take.then) ? take.then : null;
            }
        }
        // All sandbox contacts are in source seconds on the greatsword's selected take.
        // This table is also available to the Editor, which checks it before defining GM_SANDBOX.
        public static readonly ClipRow[] SandboxClips = {
            new("rimesweep", new Take("w_gs_turn", 1.467f, from: .900f)),
            new("shatterblow", new Take("k_st_cleave", .750f, from: .245f)),
            new("markingthrust", new Take("k_atk2h", .567f, from: .340f)),
            new("headsmansleap", new Take("w_gs_heavy", .500f)),
            new("rendingflurry", new Take("t_flurry_gs", .400f, more: new[] { .849f })),
            new("bonebreaker", new Take("t_kick", .400f)),
            new("gravequake", new Take("w_axe_hew", .860f, from: .280f)),
            new("harvest", new Take("BodySpin", .197f)),
            new("rimestomp", new Take("t_stomp_hop", .599f)),
            new("doomingblow", new Take("w_gs_heavy", .488f)),
            new("warcry", new Take("t_cry_c", .450f))
        };

#if GM_SANDBOX
        public static readonly ClipRow[] Clips = SandboxClips;
#else
        // Column order: sword, axe, mace (including maul), greatsword.
        // New k_atk2/3/4 takes use GMCoreBuild.Attack's measured hand-speed peaks.
        // k_atk5, t_pommel, w_mace_slam and w_axe_hew use the reviewed technique contacts.
        public static readonly ClipRow[] Clips = {
            new("rimesweep", 0, 2, 3, 0, new Take("w_gs_turn", .894f), new Take("w_gs_b", .310f, greatHit: .293f),
                new Take("k_atk4", .450f), new Take("k_atk3", .367f)),
            new("shatterblow", 0, 2, 2, 1, new Take("t_shatter", .771f), new Take("k_atk2h", .557f), new Take("k_atk5", .262f)),
            new("markingthrust", 1, 1, 2, 0, new Take("w_sword_thrust", .949f, greatHit: .915f),
                new Take("k_atk1", .297f), new Take("t_pommel", .46f, from: .30f)),
            new("headsmansleap", 0, 0, 1, 1, new Take("t_leap", 1.030f), new Take("w_mace_slam", .488f)),
            new("rendingflurry", 2, 3, 4, 1, new Take("h_thrust", .564f, greatHit: .761f),
                new Take("t_flurry_gs", .40f, more: new[] { .849f }),
                new Take("k_atk4", .450f), new Take("k_atk2", .433f), new Take("k_atk3", .367f)),
            new("bonebreaker", 0, 0, 0, 0, new Take("t_kick", .40f), new Take("t_barge", .172f), new Take("t_shove", .571f)),
            new("gravequake", 0, 1, 0, 1, new Take("k_atk5", .262f), new Take("w_axe_hew", .86f), new Take("w_mace_slam", .488f)),
            // Reference only. Red Harvest still fires and spins through Abilities.OnKill.
            new("harvest", 0, 0, 0, 0, new Take("BodySpin", .197f)),
            new("rimestomp", 0, 0, 0, 0, new Take("t_stomp_hop", .599f), new Take("t_stomp", .593f), new Take("w_mace_slam", .488f)),
            new("doomingblow", 0, 0, 0, 1, new Take("t_pommel", .46f, from: .30f), new Take("w_mace_slam", .488f), new Take("t_punch", .2225f)),
            new("warcry", 0, 0, 0, 0, new Take("t_cry_c", .45f), new Take("t_cry", .65f), new Take("t_cry_b", .65f))
        };
#endif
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
            if (For(s).angle > 0 && For(s).angle < 360) Add("Arc", $"{For(s).angle:0}Ã‚Â°");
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
#if GM_SANDBOX
            if (Hero.I) Hero.I.WindUpKnightFx(s.def.id);
#endif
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
        internal static void ShakeContact(Vector3 at, int heavy = 0)
        {
#if GM_SANDBOX
            if (SandboxArena.SkillShake == SandboxArena.ShakeMode.None) return;
            if (heavy == 0 && SandboxArena.SkillShake == SandboxArena.ShakeMode.EverySkill)
                CameraRig.Shake(1, at, 25f, .45f);
#endif
            if (heavy > 0) CameraRig.Shake(heavy, at, 25f, .85f);
        }

        sealed class Blow
        {
            internal Hero hero;
            internal OwnedSkill skill;
            internal Vector3 origin, aim;
            internal float power, reach;
            internal readonly HashSet<Enemy> foes;
            internal HashSet<Enemy> heldFoes;
#if GM_SANDBOX
            internal Vector3 quakeAt;
            internal Quaternion quakeYaw;
            internal HashSet<Enemy> flurryVisualFoes;
#endif
            internal void Hold(float seconds)
            {
                if (heldFoes == null || heldFoes.Count == 0) return;
                hero.HoldTechniqueContact(seconds, heldFoes);
            }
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
            internal void Later(float delay, Action work) => Battle.After(delay, () =>
            {
                if (!Live) return;
#if GM_SANDBOX
                using var impact = FxPool.SuppressKnightImpact();
#endif
                hero.AutomaticTechnique(work);
            });
        }

        public static void Resolve(Hero h, OwnedSkill s, Vector3 o, Vector3 aim)
        {
            if (!IsEquipped(s)) { SandboxCastTrace.Skip(s?.def?.id, "Skill no longer held", "Resolve/contact"); return; }
            var b = new Blow(h, s, o, aim);
#if GM_SANDBOX
            using var impact = FxPool.SuppressKnightImpact();
#endif
            SandboxCastTrace.FxTiming(s.def.id, "contact", h.TechniqueClipKey, h.TechniqueClipTime, h.TechniqueContactTime, h.TechniqueSpeedAfter);
            SandboxCastTrace.Cast(s.def.id);
            AutoPilotStep8Knight.BeforeHit(h, s);
            h.TechniqueLanded();
            Battle.Build.lastSkillId = s.def.id; Battle.Build.lastSkillDamage = b.power;
            // Play the spatial cue once. The existing SkillFired listener replays the same cue at the listener.
            switch (s.def.id)
            {
                case "rimesweep": FxPool.WithoutFrostImpact(() => Sweep(b)); break;
                case "shatterblow": FxPool.WithoutFrostImpact(() => Shatter(b)); break;
                case "markingthrust": Thrust(b); break;
                case "headsmansleap": Landing(b); break;
                case "rendingflurry": Flurry(b); break;
                case "bonebreaker": Kick(b); break;
                case "gravequake":
                    Sound(s.def.id, o, "shards");
                    Quake(b, false);
                    if (s.mastery) b.Later(For(s).aftershock.delay, () => Quake(b, true));
                    break;
                case "rimestomp": FxPool.WithoutFrostImpact(() => Stomp(b)); break;
                case "doomingblow": Doom(b); break;
                case "warcry": Cry(b); break;
            }
#if GM_SANDBOX
            float sourceContact = h.TechniqueContactTime, speed = h.TechniqueSpeedAfter;
            string clip = h.TechniqueClipKey;
            if (s.def.id != "rendingflurry")
                h.AtWeaponContact(_ => SandboxCastTrace.FxTiming(s.def.id, "effect_spawn", clip, h.TechniqueClipTime, sourceContact, speed));
#endif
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
            float hp = e.hp;
            Skills.HitOne(e, from, power, b.skill, stagger, knock, 0, chill, curse);
            // Hurt owns poise and immunity. Set the length only for a newly accepted reaction.
            if (stop > 0 && was != Enemy.State.Flinch && e.state == Enemy.State.Flinch)
            {
                e.staggerUntil = Time.time + stop;
                e.StartCoroutine(EndStagger(e, e.staggerUntil));
            }
            b.Count(e);
            if (e.hp < hp) b.heldFoes?.Add(e);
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
#if !GM_SANDBOX
            b.hero.ShowRimeSweep(b.origin, b.aim, b.reach, rule.angle);
#endif
            Sound(b.skill.def.id, b.origin, "lance");
            Skills.Arc(b.origin, b.aim, Reach(b.skill), rule.angle, b.power, b.skill, false, rule.knock, chill: rule.chillStacks);
#if GM_SANDBOX
            foreach (var e in Skills.Struck) b.Count(e);
            var visualHits = Skills.Struck.ToArray();
            b.hero.AtWeaponContact(_ => KnightFx.Hits(KnightFx.Rime, visualHits, b.origin, b.aim, sweep: b.hero.KnightSweepDirection));
#else
            for (int i = 0; i < Skills.Struck.Count; i++)
            {
                var e = Skills.Struck[i];
                b.Count(e);
                if (i < MaxHitFlashes) KnightEffects.IceChips(e.Pos + Vector3.up * .85f, b.aim);
            }
            ShakeContact(b.origin);
#endif
            float mid = b.reach, halfWidth = rule.wake.width * .5f;
            bool mastery = b.skill.mastery;
            if (!mastery) return;
#if GM_SANDBOX
            b.hero.AtWeaponContact(_ => KnightFx.RimeWake(b.origin, b.aim, mid, rule.angle, rule.wake.seconds));
#endif
            for (int i = 1; i * rule.wake.interval <= rule.wake.seconds; i++) b.Later(i * rule.wake.interval, () => FxPool.WithoutFrostImpact(() => {
                foreach (var e in Contacts(b.origin, mid + halfWidth, b.aim, rule.angle))
                    if (Mathf.Abs(Flat(e.Pos - b.origin).magnitude - mid) <= halfWidth + e.Radius)
                        Hit(b, e, b.origin, b.power * rule.wake.power, chill: rule.wake.chill);
            }));
        }
        static void Shatter(Blow b)
        {
            var s = b.skill; var rule = For(s);
#if GM_SANDBOX
            b.hero.AtWeaponContact(pose => KnightFx.ShatterGround(Hero.KnightPlant(pose, b.origin, b.aim), b.aim));
            var visualHits = new List<Enemy>();
#else
            b.hero.ShowFrostTrail(b.reach);
#endif
            Sound(s.def.id, b.origin, "hit.heavy");
            var list = PreferredCone(b, e => e.Frozen);
            // Include the direct hits and any foes struck by the frozen burst in the same hold.
#if !GM_SANDBOX
            if (list.Exists(e => e.Frozen)) b.heldFoes = new HashSet<Enemy>();
#endif
            var shards = new List<(Enemy foe, Vector3 pos)>();
            Enemy first = null;
            foreach (var e in list)
            {
                bool frozen = e.Frozen;
                if (frozen && stompFrozen.Remove(e, out float until) && Time.time <= until) AutoPilotStep8Knight.StompShattered();
                if (!Hit(b, e, b.origin, b.power * (frozen ? rule.shatter.frozenMultiplier : 1f), stagger: true)) continue;
                if (!first) first = e;
#if GM_SANDBOX
                visualHits.Add(e);
#endif
                if (frozen) { shards.Add((e, e.Pos)); e.frozenUntil = 0; e.chill = 0; }
            }
#if GM_SANDBOX
            KnightFx.Hits(KnightFx.Shatter, visualHits, b.origin, b.aim);
            foreach (var shard in shards.OrderBy(shard => Flat(shard.pos - b.origin).sqrMagnitude).Take(10))
                KnightFx.ShatterBurst(shard.pos, b.aim);
#else
            if (first) KnightEffects.Flash("frost_hit", "core", first.Pos + Vector3.up * .8f, .45f);
#endif
            if (shards.Count == 0 && s.mastery && first && first.Alive)
            {
                if (Special(first))
                {
                    ChillBelowFreeze(first, rule.shatter.eliteChill);
                }
                else { first.ApplyChill(DomainRules.FreezeStacks); first.frozenUntil = Time.time + rule.shatter.freezeSeconds; }
            }
            for (int i = 0; i < shards.Count; i++)
            {
                var shard = shards[i];
                Sound("shatterblow.shatter", shard.pos, "lance.hit");
#if !GM_SANDBOX
                if (i == 0) KnightEffects.Shards(shard.pos, b.aim, ShatterRadius(s) * Stats.Area);
#endif
                foreach (var other in Contacts(shard.pos, ShatterRadius(s) * Stats.Area, b.aim))
                    if (other != shard.foe) Hit(b, other, shard.pos, b.power * (rule.shatter.power / s.def.power), chill: rule.shatter.chill);
            }
#if !GM_SANDBOX
            b.Hold(.045f);
            ShakeContact(b.origin, shards.Count > 0 ? 1 : 0);
#endif
        }
        static void Thrust(Blow b)
        {
            Sound(b.skill.def.id, b.origin, "witchmark");
            var rule = For(b.skill);
#if GM_SANDBOX
            b.hero.AtWeaponContact(pose =>
            {
                if (b.hero.TryKnightBlade(out _, out var tip)) KnightFx.MarkingTip(tip, b.aim);
                else if (pose.valid) KnightFx.MarkingTip(pose.head, b.aim);
            });
#else
            b.hero.ShowThrustTrail(b.origin, b.aim, b.reach, rule.lineWidth);
#endif
            var list = Contacts(b.origin + b.aim * (.5f * b.reach), .5f * b.reach + 1f, b.aim);
            list.Sort((a,c) => Vector3.Dot(a.Pos - c.Pos, b.aim).CompareTo(0f));
            var right = Vector3.Cross(Vector3.up, b.aim);
            int hits = 0;
#if GM_SANDBOX
            var visualHits = new List<Enemy>();
#endif
            foreach (var e in list)
            {
                var d = Flat(e.Pos - b.origin); float along = Vector3.Dot(d, b.aim);
                if (along < 0 || along > b.reach + e.Radius || Mathf.Abs(Vector3.Dot(right, d)) > rule.lineWidth * .5f + e.Radius) continue;
                bool deep = hits == 0 && b.skill.mastery;
                if (!Hit(b, e, b.origin, b.power * (deep ? rule.deepMark.damage : 1f), knock: rule.knock, curse: rule.curseSeconds * (deep ? rule.deepMark.curse : 1f))) continue;
#if GM_SANDBOX
                visualHits.Add(e);
#else
                if (hits < MaxHitFlashes) KnightEffects.CurseHit(e.Pos + Vector3.up * .8f, hits == 0 ? .45f : .30f);
#endif
                hits++;
            }
#if GM_SANDBOX
            KnightFx.Hits(KnightFx.Thrust, visualHits, b.origin, b.aim);
#else
            ShakeContact(b.origin);
#endif
        }
        static void Landing(Blow b)
        {
            Sound("headsmansleap.land", b.origin, "hit.heavy");
#if GM_SANDBOX
            b.hero.AtWeaponContact(pose =>
                KnightFx.LeapLanding(Hero.KnightPlant(pose, b.origin, b.aim), b.aim));
#else
            KnightEffects.Flash("burst_hex", "core", b.origin + Vector3.up * .25f, .55f);
            KnightEffects.GroundCracks(b.origin, b.reach, KnightEffects.Hex);
#endif
            var rule = For(b.skill);
#if GM_SANDBOX
            var visualHits = new List<Enemy>();
#else
            b.heldFoes = new HashSet<Enemy>();
#endif
            foreach (var e in Contacts(b.origin, b.reach, b.aim))
            {
                bool hit = Hit(b, e, b.origin, b.power * (b.skill.mastery && e.Cursed ? rule.leap.cursedMultiplier : 1f),
                    true, rule.knock, curse: rule.curseSeconds, stop: rule.staggerSeconds);
#if GM_SANDBOX
                if (hit) visualHits.Add(e);
#endif
            }
#if GM_SANDBOX
            b.hero.AtWeaponContact(pose => KnightFx.Hits(KnightFx.Leap, visualHits,
                Hero.KnightPlant(pose, b.origin, b.aim), b.aim));
#else
            b.Hold(.04f);
            ShakeContact(b.origin, 2);
#endif
        }

        // The first cut lands on the clip's first contact; a take with later contacts (t_flurry_gs) lands the next
        // cuts on them; any further cut follows the last one by the interval. The hero holds the pose until the last.
        static void Flurry(Blow b)
        {
            var s = b.skill; var rule = For(s);
            Sound(s.def.id, b.origin, "harvest");
#if GM_SANDBOX
            b.hero.ShowFlurryTrail(b.reach, index =>
            {
                if (!b.Live) return;
                using var impact = FxPool.SuppressKnightImpact();
                b.hero.ShowKnightFlurryFx(b.hero.KnightCastStart, index);
                if (index == 1) b.hero.EndKnightFirstCut();
                b.hero.AutomaticTechnique(() => Cut(b, index, visualContact: true));
                if (index != b.hero.CurrentTake.more.Length) return;
                // Keep the existing damage/bleed count. Bonus hits have no authored cut or cast effect.
                int cuts = Cuts(s);
                for (int i = index + 1; i < cuts; i++)
                {
                    int bonus = i;
                    b.Later((i - index) * rule.flurry.interval, () => Cut(b, bonus, visualContact: false));
                }
                b.hero.HoldTechnique((cuts - index - 1) * rule.flurry.interval);
            });
#else
            b.hero.ShowFlurryTrail(b.aim, b.reach, rule.angle);
            var take = b.hero.CurrentTake;
            Cut(b, 0, visualContact: true);
            float first = take != null ? take.Contact(Weapons.Current == WeaponType.Greatsword) : 0f;
            float speed = Mathf.Max(.1f, b.hero.TechniqueSpeedAfter), delay = 0f;
            for (int i = 1; i < Cuts(s); i++)
            {
                int cut = i;
                bool visualContact = take != null && i - 1 < take.more.Length;
                delay = visualContact ? (take.more[i - 1] - first) / speed : delay + rule.flurry.interval;
                b.Later(delay, () => Cut(b, cut, visualContact));
            }
            b.hero.HoldTechnique(delay);
#endif
        }
        static void Cut(Blow b, int index, bool visualContact)
        {
            var p = b.hero.transform.position;
            bool last = index == Cuts(b.skill) - 1;
#if GM_SANDBOX
            var visualHits = new List<Enemy>();
#else
            bool mace = Weapons.Current == WeaponType.Mace;
            if (last) b.heldFoes = new HashSet<Enemy>();
            int flashes = 0;
#endif
            var rule = For(b.skill);
            foreach (var e in Contacts(p, b.reach, b.aim, rule.angle, rule.limit, rule.meleePadding))
            {
                float hp = e.hp;
                if (!Hit(b, e, p, b.power)) continue;
#if GM_SANDBOX
                if (visualContact) visualHits.Add(e);
#else
                if (visualContact && flashes++ < MaxHitFlashes)
                {
                    var at = e.Pos + Vector3.up * .85f;
                    if (mace) KnightEffects.Flash("mace_blunt", "fin_flash", at, .35f);
                    else KnightEffects.BloodHit(at, b.aim);
                }
#endif
                if (e.Alive && hp > e.hp)
                    e.StartCoroutine(CutBleed(b, e, (hp-e.hp) * rule.flurry.bleed / rule.flurry.duration,
                        b.skill.mastery ? rule.flurry.masteryDuration : rule.flurry.duration));
            }
#if GM_SANDBOX
            if (visualContact)
                KnightFx.Hits(KnightFx.Flurry, visualHits, p, b.aim, index,
                    alreadyShown: b.flurryVisualFoes ??= new HashSet<Enemy>(), repeat: true);
#else
            if (last) b.Hold(.025f);
            if (index == 0) ShakeContact(p);
#endif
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
            var rule = For(b.skill);
            float knock = Knock(b.skill);
#if GM_SANDBOX
            b.hero.AtWeaponContact(_ => KnightFx.Boot(b.hero.KnightBoot(b.origin, b.aim), b.aim));
            var visualHits = new List<Enemy>();
#else
            b.hero.AtWeaponContact(_ => KnightEffects.Boot(b.hero, b.origin, b.aim, b.reach));
            b.heldFoes = new HashSet<Enemy>();
#endif
            foreach (var e in PreferredCone(b, Special))
            {
                var p = e.Pos;
                if (!Hit(b, e, b.origin, b.power, true, knock)) continue;
                e.ApplyBrittle(rule.brittleSeconds);
#if GM_SANDBOX
                visualHits.Add(e);
#else
                KnightEffects.Throw(p, b.origin, b.aim, e.knock.sqrMagnitude / 80f);
#endif
                if (b.skill.mastery && e.Alive && !e.Immovable && e.state == Enemy.State.Flinch)
                    e.StartCoroutine(ScatterAtRest(b, e));
            }
#if GM_SANDBOX
            KnightFx.Hits(KnightFx.Bone, visualHits, b.origin, b.aim);
#else
            b.Hold(.035f);
            ShakeContact(b.origin);
#endif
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
#if !GM_SANDBOX
            KnightEffects.Scatter(at, rule.kick.scatterRadius);
#endif
            b.hero.AutomaticTechnique(() => {
                foreach (var other in Contacts(at, rule.kick.scatterRadius, b.aim)) other.ApplyBrittle(rule.brittleSeconds);
            });
        }

        static void Quake(Blow b, bool after)
        {
            var rule = For(b.skill);
            float r = b.reach * (after ? rule.aftershock.radius : 1f);
            if (after) Sound("gravequake.after", b.origin, "shards.hit");
#if !GM_SANDBOX
            KnightEffects.Quake(b.origin, r, after);
#endif
            var affected = Contacts(b.origin, r, b.aim);
#if !GM_SANDBOX
            var healthBefore = after ? null : affected.Select(e => e.hp).ToArray();
#endif
            var alreadyFlinching = new HashSet<Enemy>(affected.Where(e => e.state == Enemy.State.Flinch));
            Skills.Area(b.origin, r / Stats.Area, b.power * (after ? rule.aftershock.power : 1f), b.origin, b.skill, stagger: true);
#if GM_SANDBOX
            if (after)
                KnightFx.QuakeSpikes(b.quakeAt, b.hero.transform.position,
                    b.quakeYaw * Quaternion.Euler(0f, 36f, 0f), affected, true);
            else
            {
                KnightFx.Hits(KnightFx.Quake, affected, b.origin, b.aim);
                b.hero.AtWeaponContact(pose =>
                {
                    b.quakeAt = Hero.KnightPlant(pose, b.origin, b.aim);
                    b.quakeYaw = Quaternion.Euler(0f, KnightFx.RandomRange(0f, 360f), 0f);
                    KnightFx.QuakePlant(b.quakeAt, b.quakeYaw);
                    KnightFx.QuakeSpikes(b.quakeAt, b.hero.transform.position, b.quakeYaw, affected, false);
                });
            }
#endif
            foreach (var e in affected)
            {
                b.Count(e); e.ApplyBrittle(rule.brittleSeconds);
                if (e.state != Enemy.State.Flinch || alreadyFlinching.Contains(e)) continue;
                e.staggerUntil = Time.time + rule.staggerSeconds;
                e.StartCoroutine(EndStagger(e, e.staggerUntil));
            }
#if !GM_SANDBOX
            if (!after)
            {
                var hit = new List<Enemy>();
                for (int i = 0; i < affected.Count; i++)
                    if (affected[i].hp < healthBefore[i]) hit.Add(affected[i]);
                if (hit.Count > 0) b.hero.HoldTechniqueContact(.055f, hit);
                ShakeContact(b.origin, 2);
            }
#endif
        }

        // Rime Stomp: a ring round the hero; every foe is hit, the nearest few freeze (a captain, elite, Warden or
        // Lord among them is Chilled 3 stacks, short of freezing), the rest are Chilled 2 stacks.
        static void Stomp(Blow b)
        {
            var s = b.skill; var rule = For(s);
            Sound(s.def.id, b.origin, "hit.heavy");
            KnightEffects.FrostDust(b.origin, b.reach);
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
                if (flashes++ < MaxHitFlashes) KnightEffects.IceChips(e.Pos + Vector3.up, b.aim);
                if (i >= freeze || Special(e))
                {
                    if (i >= freeze) e.ApplyChill(rule.chillStacks);
                    else ChillBelowFreeze(e, rule.stomp.eliteChill);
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
            KnightEffects.CurseHit(target.Pos + Vector3.up, .46f);
            if (!Hit(b, target, b.origin, power, !lord, stop: lord ? 0 : rule.staggerSeconds, curse: DoomCurse(s))) return;
            AutoPilotStep8Knight.DoomHit(Special(target));
            if (!s.mastery) return;
            // The Curse lands before the blow (HitOne), so a foe the blow kills also dies Cursed.
            if (target.Alive) doomed[target] = Time.time + DoomCurse(s);
            else { doomed.Remove(target); SpreadDoom(target, rule); }
        }
        static void SpreadDoom(Enemy e, Rule rule)
        {
            KnightEffects.Flash("burst_hex", "core", e.Pos + Vector3.up * .7f, .45f);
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
            KnightEffects.Flash("burst_hex", "core", b.origin + Vector3.up * 1.2f, .48f, blood: true);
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

    // These profiles reuse the owned particles, leaving the original shared prefabs and materials intact.
    internal static class KnightEffects
    {
        internal static readonly Color Frost = new(.40f, .78f, 1.04f);
        internal static readonly Color Hex = new(.46f, .32f, .91f);
        internal static readonly Color Bone = new(.87f, .84f, .70f);

        static Vector3 Ground(Vector3 p) => new(p.x, Horde.GroundY(p, p.y), p.z);
        static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
        static Vector3 Unit(Vector3 v, Vector3 fallback) => v.sqrMagnitude > .0001f ? v.normalized : fallback;
        static void Ink(ParticleSystem p, Color color)
            => FxPool.KnightInk(p.GetComponent<ParticleSystemRenderer>(), color, color * .56f, color * .15f);

        static Material rimeWake;
        internal static void RimeSweep(Vector3 origin, Vector3 aim, float radius, float angle, float height, float direction)
        {
#if !GM_SANDBOX
            var rotation = Quaternion.LookRotation(aim);
            FxPool.PlayKnightArc("rime-sweep", origin + Vector3.up * height, rotation, radius, angle, direction,
                .32f, new Color(1.05f, 2.05f, 3.1f), new Color(.14f, .58f, 1.12f), new Color(.025f, .10f, .22f));
            if (!rimeWake) rimeWake = Resources.Load<Material>("KnightRimeWake");
            FxPool.PlayKnightArc(FxPool.RimeWake, Ground(origin) + Vector3.up * .10f, rotation, radius, angle, direction,
                .65f, new Color(.30f, .90f, 1.28f), new Color(.10f, .56f, .84f), new Color(.035f, .16f, .28f), rimeWake);
#endif
        }

        internal static void ImpactLine(string profile, Vector3 origin, Vector3 aim, float reach, float width, Color color)
        {
            // The Sigil thrust mesh runs from -0.5 to +0.5 along its long axis.
            FxPool.PlayKnight("swing_sword_thrust", profile, origin + aim * (reach * .5f), Quaternion.LookRotation(aim),
                new Vector3(width, width, reach), .23f, p =>
                {
                    bool keep = p.name == "fin_streak";
                    FxPool.KeepKnightLayers(p, keep);
                    if (!keep) return;
                    p.transform.localPosition = Vector3.zero;
                    FxPool.KnightParticle(p, .23f, 1f);
                    FxPool.KnightBurst(p);
                    FxPool.KnightFade(p, 1f, .25f);
                    Ink(p, color * 1.6f);
                });
        }

        internal static void Flash(string key, string layer, Vector3 at, float diameter, bool blood = false)
            => FxPool.PlayKnight(key, (blood ? "wine-flash-" : "flash-") + layer,
                at, Quaternion.identity, Vector3.one * diameter, .078f, p =>
            {
                FxPool.KeepKnightLayers(p, p.name == layer);
                if (p.name != layer) return;
                p.transform.localPosition = Vector3.zero;
                FxPool.KnightParticle(p, .078f, 1f);
                var shape = p.shape; shape.enabled = false;
                var main = p.main; main.startSpeed = 0f;
                FxPool.KnightBurst(p);
                FxPool.KnightGround(p);
            }, blood);

        internal static void CurseHit(Vector3 at, float width)
        {
            Flash("curse_hit", "core", at, width);
            FxPool.PlayKnight("curse_hit", "mark", at, Quaternion.identity, Vector3.one * width, .4f, p =>
            {
                FxPool.KeepKnightLayers(p, p.name == "eye");
                if (p.name != "eye") return;
                FxPool.KnightParticle(p, .4f, 1f);
                Ink(p, Hex);
            });
        }

        internal static void GroundCracks(Vector3 at, float radius, Color color, bool quake = false)
        {
            // The mace's branching earth crack uses T_GraveCrack. The Sigil lane
            // and axe gash both use T_Crack, which has three chevrons over it.
            FxPool.PlayKnight("mace_ring", quake ? "quake-fracture" : color == Hex ? "hex-cracks" : "impact-cracks",
                Ground(at), Quaternion.identity, new Vector3(radius / 1.6f, .28f, radius / 1.6f), .52f, p =>
                {
                    bool keep = p.name == "crack";
                    FxPool.KeepKnightLayers(p, keep);
                    if (!keep) return;
                    FxPool.KnightParticle(p, .52f);
                    FxPool.KnightBurst(p);
                    FxPool.KnightGround(p);
                    Ink(p, color * .55f);
                });
        }

        internal static void IceChips(Vector3 at, Vector3 aim)
        {
            string key = Library.Fx("t_shatter_ice_primary") ? "t_shatter_ice_primary" : "t_shatter_ice";
            FxPool.PlayKnight(key, "frost-contact-chips", at, Quaternion.LookRotation(aim), Vector3.one * .34f,
                .24f, p =>
                {
                    bool keep = p.name == "FX_ShardIce_Debris_End_01";
                    FxPool.KeepKnightLayers(p, keep);
                    if (!keep) return;
                    FxPool.KnightParticle(p, .24f);
                    FxPool.KnightBurst(p, 4);
                    var main = p.main;
                    main.startSpeed = 2f;
                });
        }

        internal static void Shards(Vector3 at, Vector3 aim, float radius)
        {
            var rot = Quaternion.LookRotation(aim);
            string key = Library.Fx("t_shatter_ice_primary") ? "t_shatter_ice_primary" : "t_shatter_ice";
            float spread = radius / 1.24f; // 4.5 m ice mesh particle in the 0.55-scale wrapper
            FxPool.PlayKnight(key, "shards", Ground(at), rot, new Vector3(spread, .24f, spread), .45f, p =>
            {
                bool ice = p.name is "FX_ShardIce_Explosion_01" or "FX_ShardIce_Smaller_01";
                bool keep = ice || p.name.Contains("Debris");
                FxPool.KeepKnightLayers(p, keep);
                if (!keep) return;
                FxPool.KnightParticle(p, .45f);
                FxPool.KnightBurst(p, ice ? (short)1 : (short)5);
                var speed = p.limitVelocityOverLifetime;
                speed.enabled = true;
                speed.separateAxes = true;
                speed.space = ParticleSystemSimulationSpace.Local;
                speed.limitX = 3f; speed.limitY = .65f; speed.limitZ = 3f;
                speed.dampen = 1f;
                if (ice)
                {
                    var main = p.main;
                    main.startSizeY = 2.6f;
                }
            });
        }

        internal static void LeapTrail(Vector3 from, Vector3 to, Vector3 aim)
        {
#if !GM_SANDBOX
            // The Sigil dash streak is roughly 4 m long. Leave it over the actual path behind the landing.
            FxPool.PlayKnight("t_leap_dash", "travel", from + Vector3.up * .28f, Quaternion.LookRotation(aim),
                new Vector3(.7f, .7f, Flat(to - from).magnitude / 4f), .15f, p =>
                {
                    FxPool.KeepKnightLayers(p, p.name == "streak");
                    if (p.name == "streak") { FxPool.KnightParticle(p, .15f); Ink(p, Hex); }
                });
#endif
        }

        internal static void BloodHit(Vector3 at, Vector3 aim)
        {
            FxPool.PlayKnight("hit_axe_blood", "blood-hit", at, Quaternion.LookRotation(aim), Vector3.one * .45f,
                .20f, p =>
                {
                    FxPool.KeepKnightLayers(p, p.name == "drops");
                    if (p.name == "drops") FxPool.KnightParticle(p, .20f);
                }, blood: true);
        }

        internal static void Boot(Hero hero, Vector3 origin, Vector3 aim, float reach)
        {
            if (!hero.body || !hero.body.animator || !hero.body.animator.isHuman) return;
            var left = hero.body.animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = hero.body.animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (!left || !right) return;
            var tip = Vector3.Dot(left.position - right.position, aim) > 0f ? left.position : right.position;
            Flash("t_bone_kick", "fin_flash", tip, .75f);
            ImpactLine("bonebreaker", origin + Vector3.up * .66f, aim, reach, 1.2f, Bone);
        }

        internal static void Throw(Vector3 at, Vector3 origin, Vector3 aim, float length)
        {
            var dir = Unit(Flat(at - origin), aim);
            if (length > .01f) FxPool.PlayKnight("hit_gs_push", "throw", Ground(at), Quaternion.LookRotation(dir),
                new Vector3(.55f, .23f, length / .8f), .20f, p =>
                {
                    FxPool.KeepKnightLayers(p, p.name == "streaks");
                    if (p.name == "streaks")
                    {
                        FxPool.KnightParticle(p, .20f);
                        p.transform.localPosition = Vector3.up * .25f;
                    }
                });
            FxPool.PlayKnight("bone_chips", "chips", Ground(at), Quaternion.LookRotation(dir), new Vector3(.85f, .38f, .85f),
                .50f, p => FxPool.KnightParticle(p, .50f));
        }

        internal static void Scatter(Vector3 at, float radius)
            => GroundDust(at, radius, Bone);

        internal static void FrostDust(Vector3 at, float radius)
            => GroundDust(at, radius, Frost);

        static void GroundDust(Vector3 at, float radius, Color color)
        {
            FxPool.PlayKnight("gs_dust_wave", color == Frost ? "frost-dust" : "impact-dust",
                Ground(at), Quaternion.identity, new Vector3(radius, .35f, radius), .38f, p =>
                {
                    FxPool.KnightParticle(p, .32f, .22f);
                    FxPool.KnightBurst(p, 12);
                    var main = p.main;
                    main.startSpeed = .45f;
                    var size = p.sizeOverLifetime;
                    size.enabled = false;
                    Ink(p, color * .6f);
                });
        }

        internal static void Quake(Vector3 at, float radius, bool after)
        {
            if (after)
            {
                GroundDust(at, radius, Bone);
                return;
            }

            for (int i = 0; i < 8; i++)
            {
                var outward = Quaternion.Euler(0f, i * 45f, 0f);
                var edge = Ground(at + outward * Vector3.forward * radius);
                FxPool.PlayKnight("bone_burst", "quake-edge", edge, outward, Vector3.one * .54f, 1.08f, p =>
                    FxPool.KeepKnightLayers(p, p.name is "main" or "sides"));
            }
        }
    }
}
