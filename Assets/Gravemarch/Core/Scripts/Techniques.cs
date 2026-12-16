// Owner: Knight lane.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public static partial class Techniques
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
        // Authored contacts in source seconds on the greatswordâ€™s selected takes.
        public static readonly ClipRow[] Clips = {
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

        public static ClipRow[] SandboxClips => Clips; // Used by the sandbox buildâ€™s clip audit.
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
                int track, string small, int cap, string line = null)
            {
                this.trigger = trigger; this.reach = reach; this.grow = grow;
                this.angle = angle; this.limit = limit; this.knock = knock;
                tracks = new[] { Card(SkillTracks.Dmg, "+25% Damage", 4), Card(SkillTracks.Speed, "+10% Cooldown Reduction", 3), Card(track, small, cap, line) };
            }
            internal static SkillTracks.Track Card(int index, string sub, int cap, string line = null) => new() { index = index, sub = sub, cap = cap, line = line };
        }
        public static readonly Dictionary<string, SkillTracks.Def> Tracks = new()
        {
            ["rimesweep"] = new Rule(3.5f, 3.4f, .3f, 200, 0, .8f, SkillTracks.Area, "Reach", 3, "The sweep reaches further.")
                { chillStacks = 2, wake = (2, 3, .5f, .3f, 1) },
            ["shatterblow"] = new Rule(3, 2.8f, 0, 70, 3, 0, SkillTracks.Area, "Shatter Radius", 3, "The shatter hits foes further away.")
                { shatter = (3, .4f, 1.5f, 1, 2, 1.5f, 2) },
            ["markingthrust"] = new Rule(5, 4.5f, .6f, 0, 0, .6f, SkillTracks.Area, "Reach", 3, "The thrust reaches further.")
                { lineWidth = 1, curseSeconds = 6, deepMark = (1.5f, 2) },
            ["headsmansleap"] = new Rule(9, 3.2f, .35f, 360, 0, 1.2f, SkillTracks.Area, "Radius", 3, "The landing hits a wider area.")
                { curseSeconds = 6, staggerSeconds = .4f, leap = (3.5f, 60, .35f, 1.5f) },
            ["rendingflurry"] = new Rule(2.6f, 2.6f, 0, 90, 3, 0, SkillTracks.Count, "+1 Cut", 2, "One more cut.")
                { meleePadding = .3f, flurry = (3, .12f, .4f, 3, 6) },
            ["bonebreaker"] = new Rule(2.4f, 2.4f, 0, 60, 3, 2.6f, SkillTracks.Extra, "Knockback", 2, "Foes are thrown further back.")
                { meleePadding = .3f, brittleSeconds = 5, plant = .3f, kick = (.6f, 1.5f) },
            ["gravequake"] = new Rule(4f, 3.5f, .35f, 360, 0, 0, SkillTracks.Area, "Radius", 3, "The quake reaches further.")
                { brittleSeconds = 5, staggerSeconds = .5f, aftershock = (.4f, 1.5f, .6f) },
            // Wave 2 (brief 3.5). Onslaught is left out (no owned clip passed Gate 0; lead's ruling).
            ["rimestomp"] = new Rule(3, 3, .3f, 360, 0, 0, SkillTracks.Area, "Radius", 3, "The stomp reaches further.")
                { chillStacks = 2, staggerSeconds = .3f, plant = .3f, stomp = (3, 1.5f, 5, 2.2f, 3) },
            ["doomingblow"] = new Rule(2.4f, 2.4f, 0, 360, 1, 0, SkillTracks.Extra, "+2 s Curse Duration", 2, "The Curse lasts longer.")
                { curseSeconds = 8, staggerSeconds = .6f, doom = (2, 3, 6) },
            ["warcry"] = new Rule(6, 4, 0, 360, 0, 0, SkillTracks.Extra, "+5% Attack Speed", 2)
                {
                    staggerSeconds = .3f, cry = (5, 1, .25f, .05f, .02f, .3f, 4),
                    tracks = new[] { Rule.Card(SkillTracks.Area, "+1 s Duration", 3, "The roar lasts longer."), Rule.Card(SkillTracks.Speed, "+10% Cooldown Reduction", 3), Rule.Card(SkillTracks.Extra, "+5% Attack Speed", 2, "You attack even faster while it lasts.") }
                }
        };
        internal static Rule For(OwnedSkill s) => (Rule)Tracks[s.def.id];
        static int Up(OwnedSkill s, int track) => s.up != null && track < s.up.Length ? s.up[track] : 0;
        static float Reach(OwnedSkill s) => For(s).reach + For(s).grow * Up(s, SkillTracks.Area);
        static float Knock(OwnedSkill s) => For(s).knock + For(s).kick.knockStep * Up(s, SkillTracks.Extra);
        internal static int Cuts(OwnedSkill s) => For(s).flurry.cuts + Up(s, SkillTracks.Count);
        static float DoomCurse(OwnedSkill s) => For(s).curseSeconds + For(s).doom.curseStep * Up(s, SkillTracks.Extra);
        static float CrySeconds(OwnedSkill s) => For(s).cry.seconds + For(s).cry.step * Up(s, SkillTracks.Area);
        static float CryBoost(OwnedSkill s) => For(s).cry.speed + For(s).cry.stronger * Up(s, SkillTracks.Extra);
        public static float? Every(OwnedSkill s) => s.def.id == "warcry" && Forks.B(s) ? CommandingRoarEvery(s) :
            Tracks.ContainsKey(s.def.id) ? s.def.cooldown *
            (1f - .1f * Up(s, SkillTracks.Speed)) * (1f - .05f * Stats.Pass("quickhands")) : (float?)null;
        public static float? Radius(OwnedSkill s) => Tracks.ContainsKey(s.def.id) ? Reach(s) : (float?)null;
        public static List<StatRow> Rows(OwnedSkill s, Hero h)
        {
            if (!Tracks.ContainsKey(s.def.id)) return null;
            var rows = new List<StatRow>();
            void Add(string label, string value) => rows.Add(new StatRow { label = label, now = value, next = "" });
            if (s.def.id == "warcry")
            {
                Add("Cooldown", $"{Every(s):0.##} s");
                if (Forks.B(s))
                {
                    Add("Radius", $"{CommandingRoarReach(s) * Stats.Area:0.##} m");
                    Add("Stagger", $"{CommandingRoarStagger(s):0.##} s");
                    return rows;
                }
                Add("Range", $"{For(s).trigger:0.##} m");
                Add("Duration", $"{CrySeconds(s):0.##} s");
                Add("Attack Speed", $"+{CryBoost(s) * 100:0}%");
                Add("Life Steal", $"+{For(s).cry.steal * 100:0}%");
                return rows;
            }
            Add("Damage", SkillTracks.Power(s, h).ToString("0.##"));
            float cooldown = s.def.id == "headsmansleap" ? LeapCooldown(s) : Every(s) ?? 0f;
            Add("Cooldown", $"{cooldown:0.##} s");
            if (s.def.id == "rimestomp" && Forks.B(s))
            {
                Add("Frost Road Length", $"{FrostRoadLength(s):0.##} m");
                Add("Frost Road Width", $"{FrostRoadWidth:0.##} m");
                Add("Freeze", $"{RoadFreeze:0.##} s");
                return rows;
            }
            float reach = s.def.id == "markingthrust" ? ThrustReach(s) : Reach(s);
            Add(For(s).angle >= 360 ? "Radius" : "Reach", $"{reach * Stats.Area:0.##} m");
            float arc = For(s).angle;
            if (s.def.id == "rendingflurry" && Forks.B(s)) arc = ReapingArc;
            if (s.def.id == "bonebreaker") arc = BonebreakerArc(s);
            if (arc > 0 && arc < 360) Add("Arc", $"{arc:0}°");
            switch (s.def.id)
            {
                case "shatterblow": Add("Shatter Radius", $"{ShatterRadius(s) * Stats.Area:0.##} m"); break;
                case "rendingflurry":
                    Add("Cuts", Cuts(s).ToString());
                    Add("Bleed Duration", $"{(Forks.A(s) ? For(s).flurry.masteryDuration : For(s).flurry.duration):0.##} s");
                    if (Forks.B(s))
                    {
                        Add("Targets per Cut", ReapingTargets.ToString());
                        if (s.side.Contains("rendingflurry.b.killcount")) Add("Bonus Cuts", $"Up to {KillCountLimit}");
                    }
                    break;
                case "bonebreaker":
                    Add("Targets", BonebreakerTargets(s).ToString());
                    if (Forks.B(s)) Add("Shard Reach", $"{BoneSprayReach(s):0.##} m");
                    else Add("Knockback", $"{SkillTracks.ThrowMetres(Knock(s)):0.##} m");
                    break;
                case "headsmansleap": Add("Leap Reach", $"{LeapFar(s):0.##} m"); break;
                case "markingthrust":
                    if (Forks.B(s)) Add("Soot Duration", $"{BlackLaneSeconds:0.##} s");
                    break;
                case "rimesweep":
                    if (Forks.B(s)) Add("Crescent Reach", $"{WinterReach:0.##} m");
                    else if (Forks.A(s))
                    {
                        float duration = For(s).wake.seconds * (s.side.Contains("rimesweep.a.lastingfrost") ? LastingFrostMultiplier : 1f);
                        Add("Frost Duration", $"{duration:0.##} s");
                    }
                    break;
                case "gravequake":
                    if (Forks.B(s))
                    {
                        Add("Spikes", GardenSpikes.ToString());
                        Add("Garden Duration", $"{(s.side.Contains("gravequake.b.deeproots") ? DeepRootsSeconds : GardenSeconds):0.##} s");
                    }
                    break;
                case "rimestomp":
                    Add("Frozen Targets", FreezeCount(s).ToString());
                    Add("Freeze Duration", $"{FreezeSeconds(s):0.#} s");
                    break;
                case "doomingblow":
                    bool sentence = Forks.B(s);
                    Add("Curse Duration", sentence && s.side.Contains("doomingblow.b.noreprieve") ? "Until death" : $"{DoomCurse(s):0.##} s");
                    if (sentence) Add("Damage Taken", $"+{SentenceStep * 100f:0.##}% every {SentenceBeat:0.##} s, up to +{SentenceMax * 100f:0.##}%");
                    break;
            }
            return rows;
        }

        static Vector3 Flat(Vector3 d) { d.y = 0; return d; }
        static bool Special(Enemy e) => e.kind.elite || e.kind.captain || e.kind.warden || e.kind.boss;
        internal static bool Targetable(Enemy e) => e && e.Alive && !e.InTell && !e.warded && e.state != Enemy.State.Rising;
        static readonly Predicate<Enemy> thrustTarget = Targetable;
        static readonly List<Enemy> nearby = new();
        static Enemy aimedFoe;
        internal static bool Aim(Hero h, OwnedSkill s, out Vector3 aim, out Vector3 landing, bool casting = false, bool storeCast = false)
        {
            var p = h.transform.position;
            aim = h.transform.forward; landing = p;
            Rule rule = For(s);
            string id = s.def.id;
            Vector3? storeDirection = storeCast ? AutoPilot.StoreAimDirection : null;
            if (storeDirection is Vector3 direction)
            {
                aim = direction;
                if (id == "headsmansleap") return h.StoreLeapTarget(s, direction, out landing);
                if (id != "doomingblow") return true;
                // Dooming Blow still requires a victim for the pommel hit.
                aimedFoe = null;
            }
            float hitReach = rule.trigger, trigger = rule.trigger, swingReach = 0f;
            // Leap selects a legal destination in its travel band. Its damage
            // radius belongs to the landing, not to the departure point.
            if (id == "headsmansleap")
            {
                hitReach = trigger = LeapFar(s);
                Horde.I.Query(p, trigger, nearby);
            }
            else if (id == "rimestomp" && Forks.B(s))
            {
                hitReach = trigger = FrostRoadLength(s);
                Horde.I.Query(p, hitReach, nearby);
            }
            else
            {
                hitReach = (id switch
                {
                    "markingthrust" => ThrustReach(s),
                    "warcry" when Forks.B(s) => CommandingRoarReach(s),
                    _ => Reach(s)
                }) * Stats.Area;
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
                if (!Targetable(e) && !(storeCast && e && e.Alive && !e.warded && e.state != Enemy.State.Rising)) continue;
                var d = Flat(e.Pos - p);
                if (storeDirection.HasValue && Vector3.Dot(d, aim) < 0f) continue;
                int priority = id == "shatterblow" && e.Frozen || (id == "bonebreaker" || id == "doomingblow") && Special(e) ? 1 : 0;
                float score = id == "doomingblow" ? e.hp : -d.sqrMagnitude;
                if (priority < bestPriority || priority == bestPriority && score <= bestScore) continue;
                bestPriority = priority; bestScore = score; best = e;
                if (!storeDirection.HasValue && d.sqrMagnitude > .0001f) aim = d.normalized;
            }
            if (!best)
            {
                // A staged swing can play into empty space through the same contact path as a player cast.
                // Leaps still need a clear destination, and Dooming Blow needs a victim for its pommel hit.
                if (storeCast && id is not ("headsmansleap" or "doomingblow"))
                {
                    Debug.Log($"[StoreShots] {id} uses the hero's facing because no eligible target is in reach.");
                    return true;
                }
                SandboxCastTrace.Skip(id, "No target in reach", casting ? "TryCastTechnique/Aim" : null);
#if GM_SANDBOX
                SandboxArena.Current?.TraceNoTarget(h, s, casting, nearby, hitReach, swingReach, trigger);
#endif
                return false;
            }
            if (storeCast && !Targetable(best))
                Debug.Log($"[StoreShots] {id} is aimed at a foe in its spawn tell.");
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
            if (Hero.I) Hero.I.WindUpKnightFx(s.def.id);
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
        public static bool CryActive => cryUntil > 0f && Time.time < cryUntil &&
            Battle.Build?.Owned("warcry") is OwnedSkill cry && !Forks.B(cry);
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
            OnKillCry(e);
            OnKillDoom(e);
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
        internal static void ShakeContact(OwnedSkill skill, Vector3 at, Vector3 direction = default,
            int? level = null, float? amount = null, bool punch = true,
            [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
#if GM_SANDBOX
            if (SandboxArena.SkillShake == SandboxArena.ShakeMode.None) return;
#endif
            CameraRig.ShakeSkill(skill.def.id, skill.def.name, at, direction, level, amount, punch, caller);
        }

        sealed class Blow
        {
            internal Hero hero;
            internal OwnedSkill skill;
            internal Vector3 origin, aim;
            internal float power, reach;
            internal readonly HashSet<Enemy> foes;
            HashSet<Enemy> heldFoes;
            bool trackHold;
            internal bool DirectContact { get; set; } = true;
            internal bool DamagedFoes => heldFoes?.Count > 0;
            Enemy firstHeldFoe;
            internal Vector3 quakeAt;
            internal Quaternion quakeYaw;
            internal HashSet<Enemy> flurryVisualFoes;
#if GM_SANDBOX
            internal readonly Vector3? previewAt;
#endif
            internal void TrackHold()
            {
                if (CameraRig.ReduceMotion) return;
                heldFoes ??= new HashSet<Enemy>();
                heldFoes.Clear();
                firstHeldFoe = null;
                trackHold = true;
            }
            internal void RecordHold(Enemy foe)
            {
                if (!trackHold || !heldFoes.Add(foe)) return;
                if (!firstHeldFoe) firstHeldFoe = foe;
            }
            internal void Hold(int minFoes = 1, bool firstOnly = false)
            {
                if (!trackHold) return;
                trackHold = false;
                if (heldFoes.Count >= minFoes)
                    hero.HoldTechniqueContact(CameraRig.ImpactTuning.For(skill.def.id).Hold,
                        firstOnly ? new[] { firstHeldFoe } : heldFoes);
                heldFoes.Clear();
                firstHeldFoe = null;
            }
            internal Blow(Hero h, OwnedSkill s, Vector3 o, Vector3 a)
            {
                hero = h; skill = s; aim = a; origin = o;
                power = SkillTracks.Power(s, h); reach = Reach(s) * Stats.Area;
                if (AutoPilotStep8Knight.Logging) foes = new HashSet<Enemy>();
#if GM_SANDBOX
                if (SandboxArena.Current && SandboxArena.Current.TryForkPlayAim(s, out _, out var point))
                    previewAt = point;
#endif
            }
            internal void Count(Enemy e)
            {
                if (foes != null && foes.Add(e)) AutoPilotStep8Knight.Contact(skill.def.id);
            }
            internal bool Live => hero && !hero.Dead && Hero.I == hero && Battle.I && !Battle.I.over && Battle.Build?.Owned(skill.def.id) == skill;
            internal void Later(float delay, Action work) => Battle.After(delay, () =>
            {
                if (!Live) return;
                using var impact = FxPool.SuppressKnightImpact();
                hero.AutomaticTechnique(work);
            });
        }

        public static void Resolve(Hero h, OwnedSkill s, Vector3 o, Vector3 aim)
        {
            if (!IsEquipped(s)) { SandboxCastTrace.Skip(s?.def?.id, "Skill no longer held", "Resolve/contact"); return; }
            var b = new Blow(h, s, o, aim);
            if (s.def.id != "rendingflurry" && CameraRig.ImpactTuning.For(s.def.id).Hold > 0f) b.TrackHold();
            using var impact = FxPool.SuppressKnightImpact();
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
                case "gravequake": QuakeCast(b); break;
                case "rimestomp": FxPool.WithoutFrostImpact(() => Stomp(b)); break;
                case "doomingblow": Doom(b); break;
                case "warcry": Cry(b); break;
            }
            b.DirectContact = false;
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
            Skills.HitOne(e, from, power, b.skill, stagger, knock, 0, chill, curse, directContact: b.DirectContact);
            // Hurt owns poise and immunity. Set the length only for a newly accepted reaction.
            if (stop > 0 && was != Enemy.State.Flinch && e.state == Enemy.State.Flinch)
            {
                e.staggerUntil = Time.time + stop;
                e.StartCoroutine(EndStagger(e, e.staggerUntil));
            }
            b.Count(e);
            if (e.hp < hp) b.RecordHold(e);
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
