using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Owns every enemy in a battle: pooling, one central tick (no per-enemy Update), a spatial grid for
    /// separation and area queries, and attack tokens so a surrounding crowd takes turns instead of all swinging.
    public partial class Horde : MonoBehaviour
    {
        public static Horde I;
        public static int tokens;
        public int maxTokens = 10;
        public Vector3 centre; public float radius = 34f;
        /// Round 18: the disc clamp is only for the lord's duel ring (or a scene with no walk grid); otherwise the horde
        /// is bounded by the walk grid, the same ground and walls that bound the hero.
        public bool clampToDisc;
        public NavGrid nav;
        Vector3 way;                         // this enemy's way to the hero (straight if it sees him, else the flow field)
        public int Alive { get; private set; }
        public int PeakAlive { get; private set; }
        public static int GroundMask = 1 << 0;

        readonly Dictionary<string, Stack<Enemy>> pool = new();
        const int MarchIdleLimit = 256;
        int idleCount;
        readonly List<Enemy> scratch = new();
        readonly Dictionary<long, List<Enemy>> grid = new();
        readonly Stack<List<Enemy>> listPool = new();
        const float Cell = 2f;
        float maxMeleeAttackDistance;

        void Awake()
        {
            I = this; tokens = 0;
            CameraRig.CountEnemiesNear = (p, r) => CountNear(p, r);
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            Enemy.All.Clear();
            GameState.RankMarkers.Clear();
        }

        // ------------------------------------------------------------------ spawning

        static Library.Model SpawnModel(EnemyKind kind, ref string key)
        {
            var m = Library.GetModel(key);
            if ((m == null || !m.prefab) && kind.fallback != null)
                foreach (var fk in kind.fallback) { var fm = Library.GetModel(fk); if (fm != null && fm.prefab) { key = fk; m = fm; break; } }
            return m;
        }

        internal static bool CanSpawn(EnemyKind kind)
        {
            foreach (string model in kind.models)
            {
                string key = model;
                var resolved = SpawnModel(kind, ref key);
                if (resolved == null || !resolved.prefab) return false;
            }
            return kind.models.Length > 0;
        }

        public Enemy Spawn(EnemyKind kind, Vector3 pos, Quaternion rot, bool rise, float hpMul, float dmgMul, bool prewarned = false)
        {
            string key = VariantRoster.Pick(kind) ?? kind.models[Random.Range(0, kind.models.Length)];   // variants 2026-12-05
            if (!prewarned) VariantRoster.LineSlot(key, ref pos, rot);   // shield kinds: a line of 4
            var m = SpawnModel(kind, ref key);
            if (m == null || !m.prefab) { Debug.LogWarning("[Horde] no model " + key); return null; }
            Enemy e = null;
            if (pool.TryGetValue(key, out var st))
                while (st.Count > 0 && !e) { e = st.Pop(); idleCount--; }
            if (!e) e = Make(key, m, kind);
            var set = EnemyWeapons.AnimationFor(kind, key);
            if (e.moves != set && !(e.moves.legacy && set.legacy))
            {
                if (e.moves.glide) e.GlidePose(0);
                e.anim.ChangeEnemySet(set);
                e.anim.EnemyRates(set, kind.speed);
            }
            e.moves = set;
            e.gameObject.SetActive(true);
            if (!prewarned) pos.y = GroundY(pos, pos.y);
            e.transform.SetPositionAndRotation(pos, rot);
            e.Setup(kind, m, hpMul, dmgMul);
            e.kneeling = set.kneel != null && set.kneel != "b_draw" && set.prep != null && (++rangerLives & 1) == 0;
            e.SetHidden(false); e.inTell = false; e.riseStyle = 0; e.prewarnedRise = rise && prewarned;
            Battle.I?.CountSpawn(e);
            var battle = Battle.I;
            if (e.TryGetComponent<EnemyWeapons>(out var arms))
            {
                Domain? field = MarchRun.Active && MarchRun.Stage >= 0 ? MarchRun.Current.Domain : battle ? battle.domain : null;
                bool demon = Battle.IsHostBody(e) || key.StartsWith("V_H", System.StringComparison.Ordinal) || key == "V_Warden";
                arms.Spawn(e, EnemyWeaponLibrary.Shared, Gear.EnemyTier >= 2, field, demon);
            }
            if (kind.behaviour == "lord" && e.WeaponT && !Gravemarch.FX.GMFxBossBlade.Following(e.WeaponT))   // round 30b: sample his blade for the arcs
                Gravemarch.FX.GMFxBossBlade.Follow(e.WeaponT, e.strikeHand);
            int entrance = NextEntrance; NextEntrance = 0;
            if (rise && entrance != 0 && !Hero.LegacyAnim && Library.Fx(entrance == 1 ? "warden_enter_pale" : "warden_enter_cinder"))
            {
                // VFX's Warden entrances (docs/vfx_state_r18.md): Pale: hidden, lifted from 2.7 m down between 0.9 and 1.7 s;
                // Cinder: shows at 1.18 s 0.4 m behind the great tear and walks 1.5 m out over 1 s (+Z = the way out)
                e.state = Enemy.State.Rising; e.inTell = true; e.riseT = 0f; e.groundY = pos.y; e.SetHidden(true); e.anim.Stop(0.01f);
                if (entrance == 1)
                {
                    e.riseStyle = 3; e.riseDur = 0.9f; e.timer = 1.9f;
                    e.transform.position = pos - Vector3.up * 2.7f;
                    FxPool.Play("warden_enter_pale", pos + Vector3.up * 0.03f, Quaternion.Euler(0, Random.value * 360f, 0), 1f, 3.6f);
                }
                else
                {
                    e.riseStyle = 4; e.riseDur = 1.18f; e.timer = 2.25f;
                    FxPool.Play("warden_enter_cinder", pos + Vector3.up * 0.03f, rot, 1f, 3.6f);
                }
                return e;
            }
            if (rise && RiseStyle != 0 && !Hero.LegacyAnim)
            {
                // round 18 (brief A): a 0.8 s tell at the spot before the body can fight or be hit
                e.state = Enemy.State.Rising; e.inTell = true; e.riseStyle = RiseStyle; e.riseT = 0f; e.riseDur = NextTell; e.groundY = pos.y;
                float sz = Mathf.Max(0.8f, kind.scale);
                if (RiseStyle == 1)
                {
                    // Pale Court: out of the ground. No owned claw-out clip: hidden under the crack until T - 0.1, then lifted from
                    // 1.8 m down to the surface by T + 0.5 (ease-out cubic) on the stand-up clip, so the head breaks through in
                    // the burst (VFX's timing, docs/vfx_state_r18.md); untargetable until T + 0.3
                    // Round 18b (owner: "they raise completely still"): the owned get-up (Synty Sword Combat KnockDown exit, Sidekick:
                    // sits up, hand on the ground, pushes up, stands) from its sitting-up frame, the body sunk 0.45 m in the crack
                    // and lifted as it pushes up; a small random delay, speed and turn so a group never rises in step; the end
                    // blends into the walk. Hidden until T - 0.1 (+ delay): VFX's burst at T covers the reveal.
                    e.riseDelay = prewarned ? 0f : Random.Range(0f, 0.15f);
                    e.riseSpeed = Random.Range(1.1f, 1.35f);
                    e.transform.rotation = rot * Quaternion.Euler(0, (Random.value < 0.5f ? -1f : 1f) * Random.Range(10f, 35f), 0);
                    e.transform.position = pos - Vector3.up * 0.45f;
                    e.SetHidden(true); e.anim.Stop(0.01f);
                    var rc0 = Library.Clip("e_rise");
                    float play = rc0 != null ? rc0.clip.length * (1f - RiseFrom) / e.riseSpeed : 1.2f;
                    e.timer = e.riseDelay + e.riseDur - 0.1f + play - 0.25f;
                    // VFX's effect (FX/Sigil; Synty dirt impact until it exists): random yaw; the _fast one in a surge (0.6 s tell)
                    if (!prewarned) FxPool.Play(e.riseDur < 0.7f && Library.Fx("spawn_grave_fast") ? "spawn_grave_fast" : "spawn_grave", pos + Vector3.up * 0.05f, Quaternion.Euler(0, Random.value * 360f, 0), sz, e.riseDur + 1.6f);
                }
                else
                {
                    // Cinder Host: a fire rift tears open (+Z = the step-out way); at T - 0.02 the demon shows 0.3 m behind the tear
                    // and walks 1 m forward over 0.8 s (VFX's timing)
                    e.SetHidden(true); e.anim.Stop(0.01f);
                    e.timer = e.riseDur + 0.8f;
                    // VFX's rift: +Z = the way the demon steps out (toward the hero); the _fast one in a surge
                    if (!prewarned) FxPool.Play(e.riseDur < 0.7f && Library.Fx("spawn_rift_fast") ? "spawn_rift_fast" : "spawn_rift", pos + Vector3.up * 0.05f, rot, sz, e.riseDur + 1.6f);
                }
                return e;
            }
            if (rise)
            {
                e.state = Enemy.State.Rising;
                e.inTell = prewarned;
                var rc = Library.Clip("e_rise");
                e.timer = rc != null ? Mathf.Min(rc.clip.length / 1.25f, 1.6f) : 0.8f;
                if (rc != null) e.anim.Play(rc.clip, 0.02f, 1.25f);
                if (!prewarned) FxPool.Play("rise", pos + Vector3.up * 0.05f, Quaternion.identity, 0.8f * kind.scale, 1.6f);
            }
            else e.anim.Stop(0.01f);
            return e;
        }

        public static int Instantiated;
        /// Round 15: the horde's chase speed by province depth (set by Battle); lords and bosses keep their own pace.
        public static float SpeedMul = 1f;     // perf counter: new enemy objects created (pool misses)
        /// Round 18 (brief A): how a body enters. 0 = the old rise clip at full height, 1 = out of the ground (Pale Court),
        /// 2 = out of a fire rift (Cinder Host). NextTell = the tell's length for the next spawn (0.8 s, 0.6 s in a surge).
        public static int RiseStyle;
        public static float NextTell = 0.8f;
        /// Round 18 (VFX, second request): the next spawn is the Warden's grand entrance (1 = Pale bone eruption, 2 = Cinder
        /// great rift); reset by Spawn.
        public static int NextEntrance;
        const float RiseFrom = 0.2f;   // the get-up clip starts sitting up (its first fifth is lying flat)
        // Wraith gait (2026-12-09): leave time for a step before the next cast.
        const float WraithStepTime = .5f;
        static readonly string[] RankRing = { null, "rank_ring_captain", "rank_ring_elite", "rank_ring_warden", "rank_ring_champion" };
        static readonly string[] RankName = { null, "captain", "elite", "warden", "champion" };
        /// Round 22: bodies whose eye glints are left off (checked in player close-ups; captains removed by the owner).
        static readonly HashSet<string> EyesOff = new() { "BoneCaptain", "FantasySkeletons_02", "PaleWarden", "PaleChampion", "Lord", "LordHex", "LordBlood" };   // round 22: only the necromancer's glints sit on its eyes (player close-ups)
        // review R3 (2026-12-09): named Lord bodies bypassed the original Lord model exclusions.
        static bool EyesOn(Enemy e) => e.kind.behaviour != "lord" && !(e.model != null && EyesOff.Contains(e.model.key));
        /// VFX's eye point from the head bone per body (metres at scale 1; docs/vfx_state_r18.md), else the Eyes defaults.
        static Vector2 EyeOffset(string key) => key switch
        {
            "BoneCaptain" => new Vector2(0.06f, 0.17f), "NecromancerStaff" or "Necromancer" => new Vector2(0.09f, 0.16f),
            "PaleWarden" => new Vector2(0.14f, 0.19f), "PaleChampion" => new Vector2(0.14f, 0.17f), "EmberCaptain" => new Vector2(0.03f, 0.18f),
            "AshWitch" => new Vector2(0.07f, 0.20f), "CinderWarden" => new Vector2(0.09f, 0.11f), "CinderTyrant" => new Vector2(0.02f, 0.24f),
            _ => new Vector2(0.09f, 0.14f),
        };

        /// Round 18 (VFX): the specials' eyes follow the head bone after the animation has posed it.
        void LateUpdate()
        {
            BeginChillFrame();
            float now = Time.time;
            int freezeAt = Enemy.FreezeThreshold;
            foreach (var e in Enemy.All)
            {
                if (!e || !e.Alive) continue;
                if (e.UsesGroundedGait) e.anim.ResolveGroundedFeet();
                e.DrawChill(this, now, freezeAt);
                if (!e.eyesFx) continue;
                var off = EyeOffset(e.model != null ? e.model.key : "");
                Gravemarch.FX.GMFxDrive.Eyes(e.eyesFx, e.headBone, e.transform.forward, e.scaleMul, off.x, off.y);
            }
            SubmitChillFrame();
        }
        public static readonly Color RiftColour = new Color(1f, 0.42f, 0.12f);
        public int LiveTells { get { int n = 0; foreach (var e in Enemy.All) if (e.inTell && e.Alive) n++; return n; } }
        public int PeakTells;

        int rangerLives;
        Enemy Make(string key, Library.Model m, EnemyKind kind)
        {
            Instantiated++;
            var go = Instantiate(m.prefab, transform);
            go.name = key;
            var e = go.GetComponent<Enemy>(); if (!e) e = go.AddComponent<Enemy>();
            var a = go.GetComponentInChildren<Animator>(true);
            a.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var an = a.GetComponent<Anim>(); if (!an) an = a.gameObject.AddComponent<Anim>();
            var walk = Library.Clip("e_walk"); var run = Library.Clip("e_run");
            e.moves = EnemyWeapons.AnimationFor(kind, key);
            e.visualRest = an.transform.localPosition;
            if (!e.moves.legacy)
            {
                var set = e.moves;
                an.Init(Library.AnimClip(set.idle), Library.AnimClip(set.walk), Library.AnimClip(set.run),
                    set.walkNatural, set.runNatural, set.actions);
                an.EnemyRates(set, kind.speed);
            }
            else if (key.StartsWith("SkeletonArcher") && Library.Clip("b_idle") != null)
            {
                // round 17: the archer stands and walks with its bow; draws, looses and reloads on Synty's bow clips
                an.Init(Library.AnimClip("b_idle"), walk?.clip, run?.clip, walk != null ? walk.naturalSpeed : 1.4f, run != null ? run.naturalSpeed : 3.5f,
                    new[] { Library.AnimClip("b_draw"), Library.AnimClip("b_shoot"), Library.AnimClip("e_hit"), Library.AnimClip("e_death_b"), Library.AnimClip("e_death_f"), Library.AnimClip("e_rise") });
            }
            else if ((key.StartsWith("Lord") || key == "PaleRegent") && Library.Clip("l_idle") != null)
            {
                // round 9: the lord moves on Kevin Iglesias Human clips (the hero's walk and run, a two-handed guard)
                var kw = Library.Clip("k_walk"); var kr = Library.Clip("k_run_F");
                an.Init(Library.AnimClip("l_idle"), kw?.clip, kr?.clip, kw != null ? kw.naturalSpeed : 1.9f, kr != null ? kr.naturalSpeed : 3.8f,
                    new[] { Library.AnimClip("l_cleave"), Library.AnimClip("l_sweep"), Library.AnimClip("l_leap"), Library.AnimClip("l_cast"), Library.AnimClip("e_hit"), Library.AnimClip("e_death_b"), Library.AnimClip("e_death_f"), Library.AnimClip("e_rise") });
            }
            else an.Init(Library.AnimClip("e_idle"), walk?.clip, run?.clip, walk != null ? walk.naturalSpeed : 1.4f, run != null ? run.naturalSpeed : 3.5f,
                new[] { Library.AnimClip("e_attack"), Library.AnimClip("e_heavy"), Library.AnimClip("e_hit"), Library.AnimClip("e_death_b"), Library.AnimClip("e_death_f"), Library.AnimClip("e_rise"), Library.AnimClip("e_cast"), Library.AnimClip("e_slam"), Library.AnimClip("e_stagger") });
            e.anim = an;
            EnemyWeapons.Install(go, a, EnemyWeaponLibrary.Shared?.Find(key));
            if (key == "PaleRegent")
            {
                // round 30: the greatsword in both hands (the left laid on the grip below the right fist, as the hero's)
                var wpn = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GM_Weapon");
                var g2 = a.gameObject.GetComponent<TwoHandGrip>() ?? a.gameObject.AddComponent<TwoHandGrip>();
                if (wpn && a.isHuman) { g2.gap = 0.22f; g2.Set(wpn, a.GetBoneTransform(HumanBodyBones.RightHand), a.GetBoneTransform(HumanBodyBones.LeftHand), a); e.grip2 = g2; }
            }
            if (EnemyWeapons.TwoHanded(key))
            {
                // variants 2026-12-05: halberds and the banner pole in both hands (the left hand laid on the shaft)
                var wpn = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GM_Weapon");
                var g2 = a.gameObject.GetComponent<TwoHandGrip>() ?? a.gameObject.AddComponent<TwoHandGrip>();
                if (wpn && a.isHuman) e.grip2 = g2;  // EnemyWeapons refreshes the grip after selection at spawn.
            }
            if (key == "V_Banner" && a.isHuman)
            {
                // the standard stands upright in the right fist (P-fix 2)
                var wpn = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GM_Weapon");
                if (wpn) { var su = go.GetComponent<StandardUpright>() ?? go.AddComponent<StandardUpright>(); su.pole = wpn; su.fist = a.GetBoneTransform(HumanBodyBones.RightHand); }
            }
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 9;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = false;
            e.model = m;
            return e;
        }

        /// Builds idle enemies up front (pool pre-warm) so a fight never pays for Instantiate + animation graphs.
        public void Prewarm(EnemyKind kind, int total)
        {
            var keys = (VariantRoster.Keys(kind) ?? kind.models).Where(k => Library.GetModel(k) != null).ToArray();   // variants 2026-12-05
            if (keys.Length == 0 && kind.fallback != null) keys = kind.fallback.Where(k => Library.GetModel(k) != null).Take(1).ToArray();
            if (keys.Length == 0) return;
            int per = Mathf.CeilToInt(total / (float)keys.Length);
            foreach (var key in keys)
            {
                var m = Library.GetModel(key); if (m == null || !m.prefab) continue;
                if (!pool.TryGetValue(key, out var st)) pool[key] = st = new Stack<Enemy>();
                while (st.Count < per && (!MarchRun.Active || idleCount < MarchIdleLimit))
                {
                    var e = Make(key, m, kind);
                    e.gameObject.SetActive(false);
                    st.Push(e);
                    idleCount++;
                }
            }
        }

        void Return(Enemy e)
        {
            if (e.TryGetComponent<EnemyWeapons>(out var arms)) arms.HideEffect();
            e.ClearTrims();
            e.ResetBodyMaterials();
            e.gameObject.SetActive(false);
            if (MarchRun.Active && idleCount >= MarchIdleLimit) { Destroy(e.gameObject); return; }
            string key = e.model != null ? e.model.key : e.name;
            if (!pool.TryGetValue(key, out var st)) pool[key] = st = new Stack<Enemy>();
            st.Push(e);
            idleCount++;
        }

        /// Removes a living enemy without a death (no kill, no XP): used to drop the dead left far behind on a march.
        public void Despawn(Enemy e)
        {
            if (!e || !e.Alive || AutoPilot.StoreKeepsEnemy(e)) return;
            e.ReleaseToken();
            if (e.aimFx) { FxPool.Stop(e.aimFx, 0f); e.aimFx = null; }
            if (e.rankFx) { FxPool.Stop(e.rankFx, 0f); e.rankFx = null; }
            e.ClearTrims();
            e.TellGlow(-1f);
            e.DropHeld();
            e.state = Enemy.State.Dead;
            Enemy.All.Remove(e);
            Return(e);
        }

        internal void ClearStoreCorpses()
        {
            for (int i = Enemy.All.Count - 1; i >= 0; i--)
            {
                var enemy = Enemy.All[i];
                if (!enemy || enemy.Alive) continue;
                Enemy.All.RemoveAt(i);
                Return(enemy); // Death falls and dissolves use the same pooled body.
            }
        }

        public void KillAll(bool instant)
        {
            scratch.Clear(); scratch.AddRange(Enemy.All);
            foreach (var e in scratch) if (e.Alive) { if (instant) { e.Die(e.Pos + e.transform.forward); } else e.Die(e.Pos + e.transform.forward); }
        }

        // ------------------------------------------------------------------ queries

        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        internal void RebuildGrid()
        {
            foreach (var l in grid.Values) { l.Clear(); listPool.Push(l); }
            grid.Clear();
            maxMeleeAttackDistance = 0f;
            foreach (var e in Enemy.All)
            {
                if (!e.Alive) continue;
                maxMeleeAttackDistance = Mathf.Max(maxMeleeAttackDistance, e.MeleeAttackDistance);
                var p = e.Pos;
                long k = Key(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
                if (!grid.TryGetValue(k, out var l)) { l = listPool.Count > 0 ? listPool.Pop() : new List<Enemy>(8); grid[k] = l; }
                l.Add(e);
            }
        }

        /// Fills `into` with living enemies whose body is within r of p (horizontal).
        public void Query(Vector3 p, float r, List<Enemy> into) => Query(p, r, into, null);

        internal static float QueryCentreReach(Enemy e, float r, float? meleePadding, float swingReach, float centreTrigger)
        {
            float radius = e.Radius, reach = r + radius;
            if (meleePadding.HasValue && reach < e.MeleeAttackDistance)
                reach = e.MeleeAttackDistance + meleePadding.Value;
            if (swingReach > r) reach = Mathf.Max(reach, swingReach + radius);
            return Mathf.Max(reach, centreTrigger);
        }

        // For a primary technique, cover the foe's melee standoff. Only a short
        // hit that falls short of that foe gets padding. A wider trigger can
        // admit an approaching foe without extending the animation's hit.
        internal void Query(Vector3 p, float r, List<Enemy> into, float? meleePadding, float swingReach = 0f, float centreTrigger = 0f)
        {
            into.Clear();
            float extent = Mathf.Max(Mathf.Max(r, swingReach) + 1.5f, centreTrigger);
            if (meleePadding.HasValue) extent = Mathf.Max(extent, maxMeleeAttackDistance + meleePadding.Value);
            int x0 = Mathf.FloorToInt((p.x - extent) / Cell), x1 = Mathf.FloorToInt((p.x + extent) / Cell);
            int z0 = Mathf.FloorToInt((p.z - extent) / Cell), z1 = Mathf.FloorToInt((p.z + extent) / Cell);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                    if (grid.TryGetValue(Key(x, z), out var l))
                        foreach (var e in l)
                        {
                            if (!e.Alive || e.inTell) continue;
                            float dx = e.Pos.x - p.x, dz = e.Pos.z - p.z;
                            float rr = QueryCentreReach(e, r, meleePadding, swingReach, centreTrigger);
                            if (dx * dx + dz * dz <= rr * rr) into.Add(e);
                        }
        }

        public int CountNear(Vector3 p, float r, bool engagedOnly = false)
        {
            int n = 0; float r2 = r * r;
            foreach (var e in Enemy.All) if (e.Alive && e.state != Enemy.State.Rising && (e.Pos - p).sqrMagnitude < r2) n++;
            return n;
        }

        public Enemy Nearest(Vector3 p, float maxDist, Enemy except = null)
        {
            Enemy best = null; float bd = maxDist * maxDist;
            foreach (var e in Enemy.All)
            {
                if (!e.Alive || e == except || e.inTell) continue;
                float d = (e.Pos - p).sqrMagnitude;
                if (d >= bd) continue;
                bd = d; best = e;
            }
            return best;
        }

        public static float GroundY(Vector3 p, float fallback)
        {
            if (Physics.Raycast(new Vector3(p.x, p.y + 4f, p.z), Vector3.down, out var hit, 12f, GroundMask, QueryTriggerInteraction.Ignore)) return hit.point.y;
            return fallback;
        }

        // ------------------------------------------------------------------ tick

        readonly List<Enemy> near = new();

        void Update()
        {
            if (Time.deltaTime <= 0) return;
            float dt = Time.deltaTime;
            if (lanes.Count > 0) TickLanes();
            AutoPilot.SyncStoreFormation(this);
            RebuildGrid();
            var hero = Hero.I;
            Vector3 hp = hero ? hero.transform.position : centre;
            nav?.TickFlow(hp);
            int alive = 0;
            for (int i = Enemy.All.Count - 1; i >= 0; i--)
            {
                if (i >= Enemy.All.Count) continue;
                var e = Enemy.All[i];
                if (!e) { Enemy.All.RemoveAt(i); continue; }
                if (e.state == Enemy.State.Dead)
                {
                    if (e.TryGetComponent<EnemyWeapons>(out var fallenArms)) fallenArms.HideEffect();
                    if (!e.TickDead(dt)) Return(e);
                    continue;
                }
                alive++;
                TickStatus(e, dt);
                if (!e.Alive) continue;
                if (!AutoPilot.StoreFormationActive)
                {
                    bool groundedGait = e.UsesGroundedGait;
                    Vector3 before = groundedGait || AutoPilot.StoreHoldingCrowd ? e.Pos : default;
                    Vector3 forward = groundedGait ? e.transform.forward : default;
                    if (AutoPilot.StoreHoldingCrowd)
                    {
                        Think(e, dt, hero, hp);
                        AutoPilot.KeepStoreEnemyInRadius(e, before);
                    }
                    else Think(e, dt, hero, hp);
                    // gait fix 2 (2026-12-09): drive the pose in the movement tick, after the final position and facing.
                    if (e.Alive && groundedGait && e.anim.isActiveAndEnabled)
                    {
                        bool chase = e.state == Enemy.State.Chase && !e.held && !e.Frozen && e.tideRecovery <= 0f;
                        bool riftWalk = e.state == Enemy.State.Rising && !e.hidden && (e.riseStyle == 2 || e.riseStyle == 4);
                        bool wraithWalk = e.UsesWraithWalk;
                        if (wraithWalk) chase &= e.anim.CanStride;
                        float ground = chase || riftWalk ? Flat(e.Pos - before).magnitude / dt : 0f;
                        if (wraithWalk)
                            e.wraithWalkSeconds = chase && ground > .05f ? e.wraithWalkSeconds + dt : 0f;
                        float turn = chase && !wraithWalk && !e.HoldingRangedPose ?
                            Vector3.Angle(forward, e.transform.forward) * Mathf.Deg2Rad * e.Radius / dt : 0f;
                        e.anim.DriveGroundedGait(ground, turn, dt);
                    }
                }
                if (e.TryGetComponent<EnemyWeapons>(out var arms)) arms.ShowEffect(e.Alive && !e.hidden);
            }
            Alive = alive;
            PeakAlive = Mathf.Max(PeakAlive, alive);
            PeakTells = Mathf.Max(PeakTells, LiveTells);
            // round 18 (brief C): the specials the UI marks
            GameState.RankMarkers.Clear();
            foreach (var e in Enemy.All)
            {
                if (!e || !e.Alive || e.inTell) continue;
                int rk = e.Rank; if (rk == 0) continue;
                if (!e.rankFx && !e.rankTried)
                {
                    // Rank ring, eye glints, and the red weapon trim on the burning captains and elites.
                    e.rankTried = true;
                    if (Library.Fx(RankRing[rk])) e.rankFx = FxPool.Play(RankRing[rk], e.Pos, Quaternion.identity, 1f, 3600f, default, e.transform);
                    // owner (2026-11-20): "the eyes are misplaced on the demon. drop the eyes on the demons": Pale Court only
                    // round 22 (owner: "remove glowing eyes of captains because they are not aligning well")
                    if (rk != 1 && EyesOn(e) && !Battle.IsHostBody(e) && e.headBone && Library.Fx("trim_eyes_pale")) e.eyesFx = FxPool.Play("trim_eyes_pale", e.Pos, Quaternion.identity, 1f, 3600f);
                    if (e.kind.behaviour != "regent" && e.kind.id != "oathbearer" && e.weapon != null && e.weapon.Length > 0) { Gravemarch.FX.GMFxDrive.AddWeaponTrim(e.weapon, RankName[rk]); e.trimmed = true; }
                }
                GameState.RankMarkers.Add(new GameState.RankMarker { id = e.serial, rank = rk, head = e.MarkerPoint });
            }
        }

        void TickStatus(Enemy e, float dt)
        {
            float t = Time.time;
            if (e.Bleeding)
            {
                float d = e.bleedDps * dt;
                bool blocked = e.StoreBlocksDamage(d);
                if (!blocked) e.SubtractHealth(d);
                if (t >= e.nextDrip) { e.nextDrip = t + 0.5f; Gravemarch.FX.GMFxSwing.BleedTick(e.Pos); }   // round 20: the axe's drip (VFX)
                if (!blocked)
                {
                    RuneHooks.ReportBleedDamage(e, d);
                    if (Battle.Build != null && Battle.Build.Dominion(Domain.Blood, 3) && hero)
                    {
                        hero.Heal(d * DomainRules.BleedHeal);
                        Battle.Build.LogBonus(Domain.Blood, 3, "healing from Bleed");
                    }
                    if (e.hp <= 0) { Enemy.BleedKills++; e.Die(e.Pos - e.transform.forward); return; }
                }
            }
            // The body cue follows the actual wind-up. A hit takes priority and ice retains its own slot.
            int want = t < e.flashUntil ? 2 : e.HasSidekickBody && e.state == Enemy.State.Tell ? 1 : 0;
            e.SetCombatMaterial(want);
            e.TickHeld();
            e.TellGlow(e.state == Enemy.State.Tell ? Mathf.Clamp01(e.timer / Mathf.Max(0.1f, e.hitTime)) : -1f);
            // round 31 (owner note 1: "the Regent doesn't have an arm when he walks"): in his walk the clip carries the sword low
            // at the right hip, and the left-hand grip pulled the left arm across and inside his torso, so it vanished. The
            // left hand now takes the grip only while he stands or swings (wind-up and follow-through); walking, staggering
            // and casting it is the clip's own arm.
            if (e.grip2)
            {
                bool swing = (e.state == Enemy.State.Tell || e.state == Enemy.State.Recover) && e.curAttack != "rune_ring";
                bool standing = e.state == Enemy.State.Chase && (e.held || e.lastMove < 0.3f);
                e.grip2.Hold((swing || standing) && Time.time >= e.castUntil);
            }
            if (e.Frozen) e.anim.HitStop(0.12f);
        }

        Hero hero => Hero.I;

        void Think(Enemy e, float dt, Hero h, Vector3 hp)
        {
#if GM_SANDBOX
            // Only the staged screenshot witnesses hold their marked places while waiting for the real hit.
            if (e.sorcProofStation && e.held && e.state == Enemy.State.Chase && e.tideRecovery<=0) return;
#endif
            if (e.tideRecovery > 0 && e.Alive)
            {
                // Integrate differences of the displacement curve so the landing is independent of frame rate.
                float Ease(float age) => 1 - Mathf.Pow(1 - Mathf.Clamp01(age / .30f),3);
                var delta = e.tideOffset * (Ease(e.tideAge + dt) - Ease(e.tideAge));
                var at = e.Pos;
                // Sweep even on a long frame. Stop along the throw direction at the first blocker.
                int steps = Mathf.CeilToInt(delta.magnitude / .12f);
                for (int step=0; step<steps; step++)
                {
                    var next = at + delta / steps;
                    if ((nav != null && !nav.IsWalk(next)) || ((clampToDisc || nav == null) && Flat(next-centre).sqrMagnitude > radius*radius))
                    { e.tideOffset = Vector3.zero; break; }
                    at = next;
                }
                at.y = e.groundY = nav != null ? nav.Height(at,at.y) : GroundY(at,at.y);
                e.transform.position = at;
                e.tideAge += dt; e.tideRecovery -= dt;
                e.timer = Mathf.Max(0,e.tideRecovery);
                if (e.tideRecovery <= 0) { e.state = Enemy.State.Chase; e.anim.Stop(.15f); }
                return;
            }

            var k = e.kind;
            Vector3 p = e.Pos;
            Vector3 to = hp - p; to.y = 0;
            float dist = to.magnitude;
            Vector3 dir = dist > 0.01f ? to / dist : e.transform.forward;
            const float heroR = Hero.ContactRadius;
            bool frozen = e.Frozen;
            bool wraithWalk = e.UsesWraithWalk;
            way = dir;
            if (e.aimFx && (e.state != Enemy.State.Tell || e.Frozen)) { FxPool.Stop(e.aimFx, 0f); e.aimFx = null; }   // a broken draw (stagger, frost)
            if (nav != null && dist > 1.5f)
            {
                // round 18: straight at the hero while the ground between is clear, else down the flow field round walls
                if (Time.time >= e.losAt) { e.losAt = Time.time + 0.2f + Random.value * 0.1f; e.los = dist < 30f && nav.Clear(p, hp); }
                if (!e.los && nav.Flow(p, out var fw)) way = fw;
            }
            float slow = frozen ? 0f : Mathf.Max(0.4f, 1f - 0.13f * Stats.Slow * (Time.time < e.chillUntil ? e.chill : 0));   // Frost points
            if (!frozen && FloorZone.I) slow = FloorZone.Combine(slow, FloorZone.EnemySpeed(e, p));   // 2026-12-05: Thornwald's briar
            Vector3 move = Vector3.zero;

            if (h && !e.voicedApproach && e.state == Enemy.State.Chase && !e.held && !frozen && dist <= 9f)
            {
                e.voicedApproach = true;
                GMAudio.EnemyVoice(e);
            }
            e.AmbientAnimation();
#if GM_SANDBOX
            bool summoning = k.captain && Battle.I && Battle.I.HoldingCaptainSummon(e);
#else
            const bool summoning = false;
#endif
            switch (e.state)
            {
                case Enemy.State.Rising:
                    e.timer -= dt; e.riseT += dt;
                    if (e.riseStyle == 3)
                    {
                        if (e.hidden && e.riseT >= e.riseDur) { e.SetHidden(false); var rc = Library.Clip("e_rise"); if (rc != null) e.anim.Play(rc.clip, 0.02f, Mathf.Max(1f, rc.clip.length / 1.0f)); }
                        float rk = Mathf.Clamp01((e.riseT - e.riseDur) / 0.8f), rs = 1f - (1f - rk) * (1f - rk) * (1f - rk);
                        var q = e.transform.position; q.y = e.groundY - 2.7f * (1f - rs); e.transform.position = q;
                        if (e.riseT >= 1.7f) e.inTell = false;
                    }
                    else if (e.riseStyle == 4 && e.riseT >= e.riseDur)
                    {
                        if (e.hidden) { e.SetHidden(false); e.transform.position = new Vector3(p.x, p.y, p.z) - e.transform.forward * 0.4f; }
                        e.inTell = false;
                        move = e.transform.forward * 1.5f;   // 1.5 m over 1 s
                    }
                    else if (e.riseStyle == 1)
                    {
                        float t0 = e.riseDur - 0.1f + e.riseDelay;
                        if (e.hidden && e.riseT >= t0)
                        {
                            e.SetHidden(false);
                            var rc = Library.Clip("e_rise");
                            if (rc != null) e.anim.Play(rc.clip, 0.02f, e.riseSpeed, rc.clip.length * RiseFrom);
                        }
                        float rk = Mathf.Clamp01((e.riseT - t0) / 0.75f), rs = 1f - (1f - rk) * (1f - rk) * (1f - rk);
                        var q = e.transform.position; q.y = e.groundY - 0.45f * (1f - rs); e.transform.position = q;
                        if (!e.prewarnedRise && e.riseT >= t0 + 0.45f) e.inTell = false;
                    }
                    else if (e.riseStyle == 2 && e.riseT >= e.riseDur - 0.02f)
                    {
                        if (e.hidden)
                        {
                            e.SetHidden(false);
                            if (!e.prewarnedRise)
                            {
                                e.transform.position = p - e.transform.forward * 0.3f;
                                if (!Library.Fx("spawn_rift")) FxPool.Play("fissure", p + Vector3.up * 0.05f, Quaternion.identity, 0.6f, 0.6f);
                            }
                        }
                        if (!e.prewarnedRise && e.riseT >= e.riseDur) e.inTell = false;
                        move = e.transform.forward * 1.25f;   // 1 m over 0.8 s
                    }
                    if (e.prewarnedRise && !e.hidden && h && !h.Dead)
                        h.PushFromRise(e.Pos, e.Radius, dt);
                    if (e.timer <= 0)
                    {
                e.state = Enemy.State.Chase; e.inTell = false;
                        if (e.moves.spawn == null || e.anim.Current != Library.AnimClip(e.moves.spawn))
                            e.anim.Stop(e.riseStyle == 1 ? .3f : .15f);
                        if (e.riseStyle == 1) { var q = e.transform.position; q.y = e.groundY; e.transform.position = q; }
                    }
                    break;

                case Enemy.State.Flinch:
                    e.timer -= dt;
                    move = e.knock; e.knock = Vector3.MoveTowards(e.knock, Vector3.zero, dt * 40f);
                    if (e.Immovable && move.sqrMagnitude > 0f) { Enemy.ImmovablePushed += move.magnitude * dt; move = Vector3.zero; }   // round 31
                    if (e.timer <= 0)
                    {
                        e.state = Enemy.State.Chase;
                        if (e.moves.dodge != null && (e.serial & 1) == 0) e.PlayGesture(e.moves.dodge);
                        else e.anim.Stop(0.15f);
                    }
                    break;

                case Enemy.State.Chase:
                {
                    if (frozen || summoning || e.NamedEnrageShouting) break;
                    if (e.held) { Face(e, dir, 3f, dt); break; }   // round 27: the Regent on his dais, a warded Oath-bearer
                    // review R3 (2026-12-09): keep the feet planted through full-body casts and bow recovery.
                    if (e.HoldingRangedPose) { Face(e, dir, 5f, dt); break; }
                    if (k.behaviour == "regent" && Regent(e, dist, dir)) break;
#if GM_SANDBOX
                    if (k.captain && Battle.I && Battle.I.RallyMove(e, slow, out move)) break;
#endif
                    if ((k.captain || k.elite) && k.behaviour != "boss" && k.behaviour != "lord" && EliteSlam(e, dist)) break;
                    if (k.behaviour == "archer" && Archer(e, dt, h, dist, dir, ref move)) break;
                    if (k.behaviour == "necro" && Necro(e, dt, h, dist, dir, ref move)) break;
                    if (k.behaviour == "boss" && Boss(e, dist, dir)) break;
                    if (k.behaviour == "lord" && LordAct(e, dist)) break;
                    bool canSwing = Time.time >= e.cooldownUntil && dist <= e.MeleeAttackDistance && h && !h.Dead;
                    if (canSwing && (k.elite || k.boss || k.captain || tokens < maxTokens))
                    {
                        StartAttack(e, k.attackClip, k.tell);
                        if (e.state != Enemy.State.Tell) break;
                        if (Battle.I) Battle.I.RecordMarchTell(e);
                        if (k.behaviour == "regent") GMAudio.Play("regent.sweepTell");
                        else if (k.elite || k.captain || k.warden) GMAudio.Play("elite.tell", e.Pos);
                        break;
                    }
#if GM_SANDBOX
                    if (e.captainGuardSlot != 0 && Battle.I && Battle.I.FormGuardRank(e, slow, out move)) break;
#endif
                    // approach a personal slot round the hero so the crowd surrounds instead of stacking
                    Vector3 target = hp;
                    float want = k.range * e.scaleMul * 0.85f + heroR;
                    if (dist < 7f && e.los)
                    {
                        float ang = (e.slotAngleSeed + Time.time * 4f) * Mathf.Deg2Rad;
                        Vector3 slot = new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang));
                        bool waiting = !(k.elite || k.boss || k.captain) && tokens >= maxTokens && Time.time >= e.cooldownUntil;
                        target = hp + slot * (waiting ? want + 1.4f : want) * 0.6f - dir * want * 0.4f;
                    }
                    Vector3 d = target - p; d.y = 0;
                    float dl = d.magnitude;
                    if (!(dist < 7f && e.los) && nav != null) d = way * dl;   // round 18: the way round obstacles
                    if (dl > 0.15f && dist > want * 0.92f) move = d / dl * (e.speedAbs > 0f ? e.speedAbs : k.speed * (k.boss ? 1f : SpeedMul)) * slow * Mathf.Clamp01(dl / 0.8f) * (Time.time < e.walkUntil ? 0.5f : 1f);
                    break;
                }

                case Enemy.State.Tell:
                {
                    e.timer += dt;
                    if (e.pendingWindup != null && e.timer >= e.prepSeconds)
                    {
                        var next = Library.Clip(e.pendingWindup);
                        R36AnimSet.Windup(R36AnimSet.Contact(next), e.hitTime - e.prepSeconds, out var offset, out var rate);
                        e.anim.Play(next.clip, .035f, rate, offset + (e.timer - e.prepSeconds) * rate);
                        e.pendingWindup = null;
                    }
                    // the lord commits 0.3 s before the blow: his aim locks, so a roll at the last moment works
                    bool committed = k.behaviour == "lord" && e.timer > e.hitTime - 0.3f;
                    if (!frozen && !committed) Face(e, dir, 5f, dt);
                    if (e.curAttack == "l_leap" && !frozen && e.timer > e.hitTime * 0.2f)
                    {
                        Vector3 toSpot = e.slamAt - p; toSpot.y = 0;
                        float left = Mathf.Max(0.05f, e.hitTime - e.timer);
                        move = Vector3.ClampMagnitude(toSpot / left, 18f);
                    }
                    if (e.aimFx) Gravemarch.FX.GMFxDrive.Aim(e.aimFx, e.AimFrom, hp + Vector3.up * 1.1f, Mathf.Clamp01(e.timer / Mathf.Max(0.05f, e.hitTime)));
                    if (e.timer >= e.hitTime)
                    {
                        if (e.aimFx) { FxPool.Stop(e.aimFx, 0f); e.aimFx = null; }
                        e.atkStruck++;
                        Strike(e, h, hp, dist, dir);
                        // A ward or Bulwark can kill the attacker inside TakeHit.
                        if (!e.Alive) return;
                        e.state = Enemy.State.Recover; e.timer = 0;
                        e.anim.SetSpeed(1.05f / e.NamedAttackTime);
                    }
                    break;
                }

                case Enemy.State.Recover:
                    e.timer += dt;
                    if (e.timer >= e.recoverTime || !e.lockedRecovery && !e.anim.InAction)
                    {
                        e.ReleaseToken();
                        e.state = Enemy.State.Chase;
                        e.cooldownUntil = Time.time + k.cooldown * Random.Range(0.8f, 1.25f) * e.NamedAttackTime;
                        if (e.anim.InAction && e.afterShot == null) e.anim.Stop(0.2f);
                    }
                    break;
            }

            if (e.state == Enemy.State.Chase)
            {
                move *= e.MoveSpeedShare;
                if (wraithWalk && !e.anim.CanStride) move = Vector3.zero;
            }
            bool groundedGait = e.UsesGroundedGait;
            bool striding = e.state == Enemy.State.Chase && !frozen && e.moves?.glide != true && move.sqrMagnitude > 0.2f;
            // separation from neighbours (round 31: a boss is never shoved; the bodies round him step aside)
            if (summoning) move = Vector3.zero;
            // review R1 (2026-12-09): captain/elite separation uses chase steps. Attacks and flinches own their displacement.
            else if (!e.HoldingRangedPose && e.state != Enemy.State.Rising && !e.Immovable &&
                (!groundedGait || e.state == Enemy.State.Chase && !frozen && !e.held) &&
                (!wraithWalk || move.sqrMagnitude > .0001f))
            {
                Query(p, e.Radius + 0.9f, near);
                Vector3 push = Vector3.zero;
                foreach (var o in near)
                {
                    if (o == e) continue;
                    Vector3 d = p - o.Pos; d.y = 0;
                    float min = e.Radius + o.Radius, m = d.magnitude;
                    if (m < min && m > 0.0001f) push += d / m * (min - m);
                    else if (m <= 0.0001f) push += new Vector3(Random.value - 0.5f, 0, Random.value - 0.5f) * 0.1f;
                }
                // never inside the hero
                if (dist < e.Radius + heroR && dist > 0.001f) push -= dir * (e.Radius + heroR - dist);
                if (wraithWalk)
                {
                    // Wraith gait (2026-12-09): crowd separation steers an existing step at its original pace.
                    float pace = move.magnitude;
                    Vector3 steer = Vector3.ProjectOnPlane(push * 8f, move / pace);
                    move = (move + Vector3.ClampMagnitude(steer, pace * .25f)).normalized * pace;
                }
                else move += push * 8f;
            }

            bool wraithChase = wraithWalk && e.state == Enemy.State.Chase;
            bool wraithTravel = wraithChase || wraithWalk && e.state == Enemy.State.Rising;
            float wraithMaxSpeed = wraithTravel ? e.anim.GroundedNatural(1) * Anim.WraithWalkMaxRate : 0f;
            if (wraithTravel) move = Vector3.ClampMagnitude(move, wraithMaxSpeed);
            bool facedStep = false;
            if (move.sqrMagnitude > 0.0001f)
            {
                Vector3 np = p + move * dt;
                if (clampToDisc || nav == null)
                {
                    Vector3 off = np - centre; off.y = 0;
                    if (off.magnitude > radius)
                    {
                        np = centre + off.normalized * radius + Vector3.up * np.y;
                        if (wraithTravel) np = p + Vector3.ClampMagnitude(Flat(np - p), wraithMaxSpeed * dt);
                    }
                }
                if (FloorZone.I && e.state == Enemy.State.Chase && FloorZone.Blocks(p, np))
                {
                    // 2026-12-05 (the Chained Ring): a warning or lit band is a wall to the horde until it goes dark
                    var sx = new Vector3(np.x, np.y, p.z); var sz = new Vector3(p.x, np.y, np.z);
                    np = !FloorZone.Blocks(p, sx) ? sx : !FloorZone.Blocks(p, sz) ? sz : new Vector3(p.x, np.y, p.z);
                }
                if (nav != null && !nav.IsWalk(np) && nav.IsWalk(p))
                {
                    // round 18: slide along walls, rails and blockers instead of walking through them
                    var sx = new Vector3(np.x, np.y, p.z); var sz = new Vector3(p.x, np.y, np.z);
                    np = nav.IsWalk(sx) ? sx : nav.IsWalk(sz) ? sz : new Vector3(p.x, np.y, p.z);
                }
                if (wraithChase)
                {
                    // Wraith gait (2026-12-09): turn toward the resolved step with the feet at rest.
                    Vector3 stepHeading = Flat(np - p).normalized;
                    if (stepHeading.sqrMagnitude > 0f)
                    {
                        Face(e, stepHeading, 8f, dt);
                        facedStep = true;
                        if (Vector3.Dot(e.transform.forward, stepHeading) < .94f) np = p;
                    }
                }
                if (nav != null && nav.IsWalk(np)) e.groundY = nav.Height(np, np.y);
                else if (Time.time >= e.nextGround) { e.nextGround = Time.time + 0.25f + Random.value * 0.1f; e.groundY = GroundY(np, np.y); }
                np.y = Mathf.MoveTowards(np.y, e.groundY, dt * 6f);
                e.transform.position = np;
                if (striding && dist < (e.Rank > 0 ? 14f : 9f))
                {
                    e.footTravel += Flat(np - p).magnitude;
                    if (e.footTravel >= 1.65f)
                    {
                        e.footTravel %= 1.65f;
                        GMAudio.EnemyStep(e);
                    }
                }
            }
            // review R1 (2026-12-09): match cadence and heading to the displacement after navigation and separation.
            Vector3 flat = groundedGait ? Flat(e.Pos - p) / dt : Flat(move);
            if (e.state == Enemy.State.Chase && !frozen && !summoning && !facedStep)
            {
                Vector3 fd = groundedGait && flat.sqrMagnitude > .0001f ? flat.normalized :
                    move.sqrMagnitude > .2f && dist > 4f ? move.normalized : dir;
                Face(e, fd, 8f, dt);
            }
            e.lastMove = Mathf.Lerp(e.lastMove, flat.magnitude, 1f - Mathf.Exp(-8f * dt));   // round 31: the grip rule
            if (e.moves.glide) e.GlidePose(Time.time * 3f + e.slotAngleSeed);
            if (!groundedGait)
                e.anim.Move(!e.moves.glide && (e.state == Enemy.State.Chase || e.state == Enemy.State.Rising && (e.riseStyle == 2 || e.riseStyle == 4)) ? flat.magnitude : 0f);
        }

        static void Face(Enemy e, Vector3 dir, float rate, float dt)
        {
            dir.y = 0; if (dir.sqrMagnitude < 0.0001f) return;
            var want = Quaternion.LookRotation(dir);
            e.transform.rotation = Quaternion.Slerp(e.transform.rotation, want, 1 - Mathf.Exp(-rate * dt));
        }

        /// The tell: the attack clip is slowed so its hit frame lands exactly `tell` seconds after the wind-up starts,
        /// while the body glows (tell material). Then the clip runs at normal speed through the follow-through.
        public void StartAttack(Enemy e, string clipKey, float tell) => StartAttack(e, clipKey, tell, null);

        void StartAttack(Enemy e, string clipKey, float tell, string role)
        {
            var old = Library.Clip(clipKey) ?? Library.Clip("e_attack");
            if (old == null) return;
            if (role != "l_sigil") tell *= e.NamedAttackTime;
            var set = e.moves;
            string key = clipKey;
            if (!set.legacy)
            {
                if (clipKey == "e_slam") key = set.heavy ?? clipKey;
                else if (clipKey == "l_cast") key = set.cast ?? clipKey;
                else if (clipKey == "l_leap" && set.bloodLeap != null && (++e.lordLeaps & 1) == 0) key = set.bloodLeap;
                else if (clipKey == e.kind.attackClip || clipKey == "e_cast" || role == "arrow")
                {
                    int variation = e.Variation(set.attacks.Length);
                    if (set.id == "necromancer" || set.id == "ash_witch")
                    {
                        int raising = set.id == "ash_witch" ? 1 : 0;
                        if (role == "summon") variation = raising;
                        if (role == "bolt") variation = 1 - raising;
                    }
                    key = set.attacks[variation];
                    if (e.kneeling && role == "arrow") key = set.kneel;
                    // Brutes have no separate heavy damage action. A third ordinary swing wears
                    // the heavy animation, using the same target, damage, tell and cooldown.
                    if (set.heavy != null && (set.id == "behemoth" || set.id == "tomb_bearer" || set.id == "cinder_brute")
                        && ++e.swings % 3 == 0) key = set.heavy;
                }
            }
            var c = Library.Clip(key) ?? old;
            if (!(e.kind.elite || e.kind.boss || e.kind.captain)) { e.hasToken = true; tokens++; }
            e.state = Enemy.State.Tell; e.timer = 0; e.atkStarted++;
            GMAudio.EnemyVoice(e);
            if (role == null && clipKey != "e_cast" && clipKey != "l_cast") GMAudio.EnemySwing(e);
            e.curAttack = clipKey; // damage dispatch always sees the original combat action
            float hit = R36AnimSet.Contact(c);
            e.hitTime = tell;
            e.recoverTime = Mathf.Min((old.clip.length - R36AnimSet.Contact(old)) / 1.05f, .9f) * e.NamedAttackTime;
            e.lockedRecovery = !set.legacy && (c != old || e.kneeling);
            e.pendingWindup = e.afterShot = null;
            if (set.prep != null && (set.id == "hurler" || e.kneeling && role == "arrow"))
            {
                e.prepSeconds = tell * R36AnimSet.PreparationPart;
                e.pendingWindup = key;
                var prep = Library.AnimClip(set.prep);
                e.anim.Play(prep, .06f, prep.length / e.prepSeconds, 0, true);
            }
            else
            {
                R36AnimSet.Windup(hit, tell, out var start, out var rate);
                e.anim.Play(c.clip, .1f, set.legacy ? Mathf.Max(.25f, rate) : rate, start);
            }
        }

        void Strike(Enemy e, Hero h, Vector3 hp, float dist, Vector3 dir)
        {
            var k = e.kind;
            if (e.curAttack == "summon" || e.curAttack == "bolt") { ResolveSpecial(e); return; }
            if (e.curAttack == "arrow")
            {
                // round 17: the archer looses at where the hero stands now (a hero who moves is not hit); then reloads
                var shoot = Library.AnimClip(e.kneeling ? e.moves.release ?? "b_shoot" : "b_shoot");
                if (e.kneeling) e.afterShot = e.moves.stand; if (shoot) e.anim.Play(shoot, 0.05f, 1.2f);
                Missile.EnemyArrow(e.Pos + Vector3.up * 1.45f + e.transform.forward * 0.5f, Hero.I ? Hero.I.transform.position + Vector3.up * 1f : e.Pos + e.transform.forward * 10f,
                    e.kind.damage * e.dmgMult, e.SoundRank, Battle.I ? Battle.I.CaptureMarchTell(e) : null);
                return;
            }
            if (!h || h.Dead) return;
            if (k.behaviour == "lord") { LordStrike(e, h, hp, dist, dir); return; }
            if (e.curAttack == "e_slam_elite")
            {
                // round 17: the elite slam: 3.5 m round the spot the hero stood on, 30% of the hero's health
                Vector3 c = e.slamAt;
                FxPool.Play("slam", c, Quaternion.identity, 1.35f, 2f);
                CameraRig.Shake(2, c, 25f);
                Vector3 d = hp - c; d.y = 0;
                if (d.magnitude <= 3.5f) h.TakeHit(h.HpMax * 0.20f * e.NamedEnrageDamage, e);   // tuned (brief 30%)
                return;
            }
            if (e.curAttack == "rune_ring")
            {
                // round 27: the Regent's 6 m ring of grave runes round himself
                Vector3 c = e.slamAt;
                CameraRig.Shake(2, c, 25f);
                Gravemarch.Core.Battle.RegentRuneStrike?.Invoke(e, c);
                Vector3 d = hp - c; d.y = 0;
                if (d.magnitude <= 6f) h.TakeHit(k.damage * 1.2f * e.dmgMult, e);
                return;
            }
            if (e.curAttack == "e_slam")
            {
                // boss slam: area round the marked spot
                Vector3 c = e.slamAt;
                FxPool.Play("slam", c, Quaternion.identity, 1.6f, 2f);
                CameraRig.Shake(3, c, 30f);
                Vector3 d = hp - c; d.y = 0;
                if (d.magnitude <= 4.2f) h.TakeHit(k.damage * 1.4f * e.dmgMult, e);
                return;
            }
            float reach = k.range * e.scaleMul + 0.6f;
            if (k.behaviour == "regent") GMAudio.Play(e.curAttack == "l_leap" ? "regent.slam" : "regent.sweep");
            if (k.behaviour == "regent" && e.curAttack != "l_leap") Gravemarch.FX.GMFxRegent.Sweep(e, e.WeaponT);   // round 27: his wide sweep's hit frame
            if (dist <= reach && Vector3.Angle(e.transform.forward, dir) <= (k.boss ? 75f : 65f))
                h.TakeHit(k.damage * e.dmgMult, e);
            if (k.boss) CameraRig.Shake(2, e.Pos, 25f);
        }

        /// Round 17 (pacing brief): captains and elites mark the hero's spot (3.5 m, 1.2 s warning) every 6 s during the hold.
        bool EliteSlam(Enemy e, float dist)
        {
            var h = Hero.I;
            if (!h || h.Dead || !Battle.I || Battle.I.duelPhase != 0 || Battle.OldThreat) return false;
            if (Time.time < e.slamNextAt || dist > 14f || Time.time < e.cooldownUntil) return false;
            e.slamNextAt = Time.time + 8f;   // tuned (brief 6 s)
            StartAttack(e, "e_slam", 1.2f);
            e.curAttack = "e_slam_elite";
            if (e.state == Enemy.State.Tell) GMAudio.Play("elite.tell", e.Pos);
            e.slamAt = h.transform.position;
            FxPool.Play("slam_tell", e.slamAt + Vector3.up * 0.05f, Quaternion.identity, 1.75f, 1.3f, new Color(1f, 0.25f, 0.1f, 1f));
            if (e.state == Enemy.State.Tell) Battle.I.RecordMarchTell(e, e.slamAt);
            return true;
        }

        /// Round 17 (pacing brief): archers hold 11-14 m off and throw a bolt (0.8 s tell) every 3-3.5 s.
        bool Archer(Enemy e, float dt, Hero h, float dist, Vector3 dir, ref Vector3 move)
        {
            var k = e.kind;
            bool wraithWalk = e.UsesWraithWalk;
            bool canShoot = dist < 16f && h && !h.Dead;
            float untilShot = e.special2At - Time.time;
            bool finishingStep = wraithWalk && e.wraithWalkSeconds > 0f && e.wraithWalkSeconds < WraithStepTime;
            if (untilShot <= 0f && canShoot && !finishingStep)
            {
                if (wraithWalk) e.wraithRangeMove = 0;
                e.special2At = Time.time + (4f + Random.value * 0.5f);   // tuned: every 4-4.5 s (brief 3); round 32: x1.35 on open ground
                bool bow = Library.Clip("b_draw") != null && e.model != null && e.model.key.StartsWith("SkeletonArcher");
                StartAttack(e, bow ? "b_draw" : "e_cast", 0.8f, bow ? "arrow" : "bolt");
                e.curAttack = bow ? "arrow" : "bolt";
                if (!bow) FxPool.Play("bolt_tell", e.Pos + Vector3.up * 1.6f + e.transform.forward * 0.4f, Quaternion.identity, 0.8f, 1.0f, default, e.transform);
                // round 18: VFX's aim line along the 0.8 s draw (driven every frame in Tell, stopped at the release)
                string ak = e.model != null && e.model.key.StartsWith("CH_") && Library.Fx("archer_aim_cinder") ? "archer_aim_cinder" : "archer_aim";
                if (Library.Fx(ak)) { if (e.aimFx) FxPool.Stop(e.aimFx, 0f); e.aimFx = FxPool.Play(ak, e.Pos + Vector3.up * 1.3f, Quaternion.LookRotation(dir), 1f, 0.95f); }
                if (Battle.I && e.state == Enemy.State.Tell) Battle.I.RecordMarchTell(e);
                return true;
            }
            // round 31 (owner note 8: "the archers are fleeing outside the zone"): the kiting stays on the ground the hero can
            // walk (the walk grid, the hero's own bound); off it, the archer comes back in; cornered, he stands and shoots
            if (ReviewFlags.OldGait)
            {
                if (dist > 14f) move = way * k.speed * SpeedMul;
                else move = Kite(e, dir, way, k.speed, dist < 11f, 0.4f);
                return true;
            }
            // 2026-12-05 owner review ("the archer skeletons move very odd... gliding sometimes... walking slow"):
            // Kiting and circling use the calibrated walking pace.
            // Closing in from afar keeps the kind's own speed (measured in the proof runs: the walk/run blend at 2.6 m/s kept
            // the feet closer to the ground speed than the run clip at its full 3.8 m/s, and the balance stays as tuned).
            float walkPace = e.anim.GroundedNatural(1);
            if (wraithWalk)
            {
                if (!canShoot || e.wraithWalkSeconds > 0f || untilShot >= WraithStepTime + dt)
                    move = WraithReposition(e, dist, dir, walkPace);
            }
            else if (dist > 14f) move = way * k.speed * SpeedMul;
            else
            {
                move = Kite(e, dir, way, k.speed, dist < 11f, 0.4f);
                if (move.sqrMagnitude > 1e-4f) move = move.normalized * walkPace;
            }
            return true;
        }

        Vector3 WraithReposition(Enemy e, float dist, Vector3 dir, float pace)
        {
            // Wraith gait (2026-12-09): the one-metre margins give an approach or retreat room for a step.
            if (dist > (e.wraithRangeMove > 0 ? 13f : 14f)) e.wraithRangeMove = 1;
            else if (dist < (e.wraithRangeMove < 0 ? 12f : 11f)) e.wraithRangeMove = -1;
            else e.wraithRangeMove = 0;

            if (e.wraithRangeMove > 0) return way * pace;
            if (e.wraithRangeMove < 0) return Kite(e, dir, way, pace, true, 0f).normalized * pace;
            if (nav != null && !nav.IsWalk(e.Pos)) return way * pace;
            if (nav == null && Flat(e.Pos - centre).sqrMagnitude > radius * radius)
                return Flat(centre - e.Pos).normalized * pace;
            return Vector3.zero;
        }

        /// Round 31: a kiting body's step (archers, necromancers). Back away (retreat) or circle, only onto walkable ground
        /// with 1.5 m to spare; a body off the walk grid walks back in along its way to the hero; with no room, it stands.
        public static int KiteCornered, KiteBackIn;   // autotest
        Vector3 Kite(Enemy e, Vector3 dir, Vector3 inWay, float speed, bool retreat, float circle)
        {
            Vector3 p = e.Pos;
            if (nav != null ? !nav.IsWalk(p) : Flat(p - centre).magnitude > radius - 1f) { KiteBackIn++; return (nav != null ? inWay : Flat(centre - p).normalized) * speed; }
            Vector3 side = Vector3.Cross(Vector3.up, dir) * (e.slotAngleSeed % 2 == 0 ? 1 : -1);
            if (retreat)
            {
                if (KiteRoom(p, -dir)) return -dir * speed;
                Vector3 s1 = (side - dir).normalized, s2 = (-side - dir).normalized;
                if (KiteRoom(p, s1)) return s1 * speed * 0.8f;
                if (KiteRoom(p, s2)) return s2 * speed * 0.8f;
            }
            if (KiteRoom(p, side)) return side * speed * circle;
            if (KiteRoom(p, -side)) { e.slotAngleSeed++; return -side * speed * circle; }
            // cornered: stand and shoot (the next shot comes sooner)
            KiteCornered++;
            if (e.kind.behaviour == "archer" && e.special2At > Time.time + 1.2f) e.special2At = Time.time + 1.2f;   // round 32: archers only (a cornered Warden / necromancer kept firing bolts faster)
            return Vector3.zero;
        }
        bool KiteRoom(Vector3 p, Vector3 d)
        {
            if (nav == null) return Flat(p + d * 2.5f - centre).magnitude <= radius - 1.5f;
            return nav.IsWalk(p + d * 1.2f) && nav.IsWalk(p + d * 2.5f);
        }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        // necromancer: keeps its distance, raises the dead, throws grave-bolts with a tell
        bool Necro(Enemy e, float dt, Hero h, float dist, Vector3 dir, ref Vector3 move)
        {
            var k = e.kind;
            if (Time.time >= e.specialAt && Battle.I
#if GM_SANDBOX
                && (!Battle.Quiet || Battle.I.SandboxCanSummon(e))
#endif
                )
            {
                e.specialAt = Time.time + 8f;
                StartAttack(e, "e_cast", 1.0f, "summon");
                e.curAttack = "summon";
                // round 6: the Dark Fortress spirit fire filled the screen near the camera; the wind-up is now the red glint at
                // the casting hand (Enemy.TellGlow). Legacy keeps it for comparison.
                if (Hero.LegacyAnim) FxPool.Play("summon_tell", e.Pos + Vector3.up * 0.05f, Quaternion.identity, 1.4f, 1.6f);
                return true;
            }
            if (Time.time >= e.special2At && dist < 22f)
            {
                e.special2At = Time.time + 3.6f;   // round 32: x1.35 on open ground
                StartAttack(e, "e_cast", 0.85f, "bolt");
                e.curAttack = "bolt";
                FxPool.Play("bolt_tell", e.Pos + Vector3.up * 1.6f + e.transform.forward * 0.4f, Quaternion.identity, 0.8f, 1.0f, default, e.transform);
                if (Battle.I && e.state == Enemy.State.Tell) Battle.I.RecordMarchTell(e);
                return true;
            }
            float want = 9f;
            if (dist > want + 3f) move = way * k.speed;
            else move = Kite(e, dir, way, k.speed, dist < want - 2f, 0.5f);   // round 31: inside the field, as the archers
            return true;
        }

        // ------------------------------------------------------------------ the lord (round 9)

        /// Bone-spike lanes in flight: origin, direction, the moment they strike, damage.
        readonly List<(Vector3 o, Vector3 d, float at, float dmg, Battle.MarchTell? tell)> lanes = new();
        public const float LaneLength = 12f, LaneHalfWidth = 0.7f;

        /// True if p stands in a lane that strikes within `within` seconds (the autopilot reads this, as a player reads the tell).
        public bool LaneThreat(Vector3 p, float within, out Vector3 laneDir)
        {
            laneDir = Vector3.zero;
            foreach (var l in lanes)
            {
                if (l.at - Time.time > within) continue;
                Vector3 v = p - l.o; v.y = 0; float along = Vector3.Dot(v, l.d);
                if (along < -0.5f || along > LaneLength + 0.5f) continue;
                if ((v - l.d * along).magnitude <= LaneHalfWidth + 0.6f) { laneDir = l.d; return true; }
            }
            return false;
        }

        void TickLanes()
        {
            var h = Hero.I;
            for (int i = lanes.Count - 1; i >= 0; i--)
            {
                var l = lanes[i];
                if (Time.time < l.at) continue;
                lanes.RemoveAt(i);
                if (!h || h.Dead) continue;
                Vector3 v = h.transform.position - l.o; v.y = 0; float along = Vector3.Dot(v, l.d);
                if (along >= -0.4f && along <= LaneLength + 0.4f && (v - l.d * along).magnitude <= LaneHalfWidth + 0.4f)
                {
                    // A4: a Lord lane is a hazard for the Bone setup's bones (it never breaks one)
                    if (Battle.I) Battle.I.ApplyMarchProjectileHit(h, l.dmg, 4, l.tell, hazard: true);
                    else h.TakeHit(l.dmg, null, projectileRank: 4, hazard: true);
                }
            }
        }

        /// Picks the next attack: two-handed cleave and spinning sweep up close, a leap slam or bone-spike lanes from range,
        /// lanes also every fourth action. Returns false to keep closing in.
        bool LordAct(Enemy e, float dist)
        {
            var h = Hero.I;
            if (!h || h.Dead) return false;
            const float sigilTell = 1.2f;
            if (e.lordSigilDue < 0f) e.lordSigilDue = Time.time + 8f - sigilTell;
            if (Time.time < e.cooldownUntil) return false;
            if (Time.time >= e.lordSigilDue && Time.time >= e.lordSigilAllowed)
            {
                StartAttack(e, "l_cast", sigilTell, "l_sigil");
                if (e.state != Enemy.State.Tell) return false;
                e.curAttack = "l_sigil";
                var hand = e.strikeHand ? e.strikeHand : e.transform;
                FxPool.Play(Battle.SigilId(e.kind.lordDomain) + "_cast", hand.position, e.transform.rotation,
                    1f, sigilTell, default, hand);
                GMAudio.Play("sigil.charge", hand.position);
                if (LordSigilTest.Requested) Battle.I.SigilTestTell();
                if (Battle.I) Battle.I.RecordMarchTell(e);
                return true;
            }
            string pick = null; float tell;
            int step = e.lordStep;
            bool nearSpecial = e.kind.lordSpecial == "nova" || e.kind.lordSpecial == "blood" || e.kind.lordSpecial == "iron";   // specials round him
            if (dist > 6.5f && dist < 15f) pick = step % 2 == 0 || nearSpecial ? "l_leap" : "l_spikes";
            else if (dist <= 4f) pick = step % 4 == 3 ? "l_spikes" : step % 2 == 0 ? "l_cleave" : "l_sweep";
            if (pick == null) return false;
            if ((pick is "l_leap" or "l_spikes") &&
                (Time.time < e.lordSpecialAllowed || Time.time >= e.lordSigilDue)) return false;
            e.lordStep++;
            tell = pick == "l_leap" ? 0.8f : pick == "l_spikes" ? 0.65f : pick == "l_sweep" ? 0.95f : 0.85f;
            StartAttack(e, pick == "l_spikes" ? "l_cast" : pick, tell);
            e.curAttack = pick;
            if (pick == "l_spikes" && nearSpecial) FxPool.Play("slam_tell", e.Pos + Vector3.up * 0.05f, Quaternion.identity, 2.6f, 1.2f, new Color(1f, 0.25f, 0.1f, 1f));
            if (pick == "l_leap")
            {
                e.slamAt = h.transform.position;
                FxPool.Play("slam_tell", e.slamAt + Vector3.up * 0.05f, Quaternion.identity, 1.6f, 1.2f, new Color(1f, 0.25f, 0.1f, 1f));
            }
            if (Battle.I && e.state == Enemy.State.Tell) Battle.I.RecordMarchTell(e, pick == "l_leap" ? e.slamAt : null);
            return true;
        }

        /// Round 30b (owner: "the sword slashes vfx from the boss are too high in 3rd person"): the Lord's swing drawn on the
        /// path his blade really took (VFX's GMFxBossBlade, sampled since he was fitted), in steel and ivory; nothing when the
        /// blade has no path yet.
        static readonly Color LordEdge = new(0.22f, 0.24f, 0.28f), LordMid = new(0.85f, 0.82f, 0.72f), LordCore = new(1f, 0.97f, 0.9f);
        public static int LordSlashes, LordSlashesDrawn;   // autotest
        static void BladeSlash(Enemy e)
        {
            var sw = e.WeaponT; LordSlashes++;
            if (sw && Gravemarch.FX.GMFxBossBlade.Slash(sw, LordEdge, LordMid, LordCore)) LordSlashesDrawn++;
        }

        void LordStrike(Enemy e, Hero h, Vector3 hp, float dist, Vector3 dir)
        {
            var k = e.kind; float m = k.damage * e.dmgMult;
            Vector3 fwd = e.transform.forward; fwd.y = 0; fwd.Normalize();
            if (e.curAttack is "l_spikes" or "l_leap")
            {
                // Bone lanes land after their animation contact.
                float laneDelay = e.curAttack == "l_spikes" && k.lordSpecial == "spikes" ? .7f : 0f;
                e.lordSigilAllowed = Time.time + laneDelay + 3f;
                if (LordSigilTest.Requested) Battle.I.SigilTestSpecial();
            }
            switch (e.curAttack)
            {
                case "l_sigil":
                    CastLordSigil(e, h, m * 1.3f);
                    if (LordSigilTest.Requested) Battle.I.SigilTestRelease();
                    break;
                case "l_cleave":
                    BladeSlash(e);   // round 30b: the arc along his real blade (VFX), not Hovl's raised slash
                    if (h && !h.Dead && dist <= 4.3f && Vector3.Angle(fwd, dir) <= 70f) h.TakeHit(m * 1.1f, e);
                    CameraRig.Shake(2, e.Pos, 25f);
                    break;
                case "l_sweep":
                    BladeSlash(e);   // round 30b (was two k_slash at 1.1 m, floating off his swing)
                    if (h && !h.Dead && dist <= 3.9f) h.TakeHit(m, e);
                    CameraRig.Shake(1, e.Pos, 25f);
                    break;
                case "l_leap":
                {
                    Vector3 c = e.slamAt;
                    FxPool.Play("bone_burst", c, Quaternion.identity, 1.4f, 1.6f);
                    FxPool.Play("slam", c, Quaternion.identity, 1.4f, 2f);
                    CameraRig.Shake(3, c, 30f);
                    Vector3 d = hp - c; d.y = 0;
                    if (h && !h.Dead && d.magnitude <= 3.4f) h.TakeHit(m * 1.3f, e);
                    break;
                }
                case "l_spikes" when k.lordSpecial == "nova" || k.lordSpecial == "blood" || k.lordSpecial == "iron":
                {
                    // the Frost, Blood and Iron lords: a burst round him after the red ring (6 m)
                    GMAudio.Play(k.lordSpecial == "nova" ? "lord.frost" : k.lordSpecial == "blood" ? "lord.blood" : "lord.iron", e.Pos);
                    string fx = k.lordSpecial == "nova" ? "nova_frost" : k.lordSpecial == "blood" ? "burst_blood" : "burst_iron";
                    FxPool.Play(fx, e.Pos + Vector3.up * 0.4f, Quaternion.identity, k.lordSpecial == "nova" ? 1.3f : 3f, 1.8f);
                    CameraRig.Shake(2, e.Pos, 30f);
                    Vector3 d = hp - e.Pos; d.y = 0;
                    if (h && !h.Dead && d.magnitude <= 6f) h.TakeHit(m * 1.2f, e);
                    if (k.lordSpecial == "blood") e.hp = Mathf.Min(e.maxHp, e.hp + e.maxHp * 0.02f);
                    break;
                }
                case "l_spikes" when k.lordSpecial == "bolts":
                {
                    GMAudio.Play("lord.hex", e.Pos);
                    // the Hex lord: a fan of five grave-bolts
                    Vector3 toHero = hp - e.Pos; toHero.y = 0; toHero = toHero.sqrMagnitude > 0.01f ? toHero.normalized : fwd;
                    var tell = Battle.I ? Battle.I.CaptureMarchTell(e) : null;
                    for (int i = -2; i <= 2; i++)
                    {
                        Vector3 d = Quaternion.Euler(0, i * 14f, 0) * toHero;
                        Missile.EnemyBolt(e.Pos + Vector3.up * 1.5f + d * 0.6f, e.Pos + Vector3.up * 1f + d * 20f, m * 0.8f, e.SoundRank, tell);
                    }
                    break;
                }
                case "l_spikes":
                {
                    GMAudio.Play("lord.bone", e.Pos);
                    Vector3 toHero = hp - e.Pos; toHero.y = 0; toHero = toHero.sqrMagnitude > 0.01f ? toHero.normalized : fwd;
                    var tell = Battle.I ? Battle.I.CaptureMarchTell(e) : null;
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector3 d = Quaternion.Euler(0, i * 28f, 0) * toHero;
                        FxPool.Play("lord_spikes", e.Pos, Quaternion.LookRotation(d), 1f, 2.4f);
                        lanes.Add((e.Pos, d, Time.time + 0.7f, m * 1.2f, tell));   // the prefab's strike is baked at 0.7 s
                    }
                    break;
                }
            }
        }

        static void CastLordSigil(Enemy lord, Hero hero, float damage)
        {
            string sigil = Battle.SigilId(lord.kind.lordDomain);
            string name = lord.kind.name;
            int life = lord.serial;
            float castTime = Battle.I.time;
            bool hit = false;
            lord.lordSigilDue = Time.time + 20f - 1.2f;
            lord.lordSpecialAllowed = Time.time + 3f;
            Hero.PlaySigil(sigil, lord.transform, lord.strikeHand, lord.transform.forward, (centre, radius, inner, last) =>
            {
                bool active = lord && lord.serial == life && lord.Alive;
                if (active) lord.lordSpecialAllowed = Time.time + 3f;
                if (active && !hit && hero && !hero.Dead)
                {
                    Vector3 pos = hero.transform.position;
                    float distance = Flat(pos - centre).magnitude;
                    if (distance <= radius && (inner == 0f || distance > inner))
                    {
                        hit = hero.TakeLordSigil(sigil, damage, lord, centre);
                        if (hit && sigil == "bone") FxPool.Play("bone_chips", pos + Vector3.up, .65f, .55f);
                        if (hit && sigil == "hex") FxPool.PlayRedesignedSigil("verdict_gravelight", pos, hero.transform);
                        if (hit && sigil == "blood")
                        {
                            FxPool.Play("bleed_drip", pos, 1f, .55f);
                            if (lord.Alive && lord.hp < lord.maxHp)
                            {
                                lord.hp = Mathf.Min(lord.maxHp, lord.hp + lord.maxHp * .03f);
                                FxPool.PlayRedesignedSigil("blood_return", centre, lord.transform);
                            }
                        }
                    }
                }
                if (last) Debug.Log($"[LordSigil] {name} {sigil} t={castTime:F2} hit={(hit ? "true" : "false")}");
            }, spatialSound: true);
        }

        /// Round 27: the Pale Regent's specials (spec section 3): an 8 m lunge and a 6 m ring of grave runes round himself
        /// with a 1.2 s tell; his ordinary swing is the wide sweep (boss arc).
        /// Round 30: the Pale Regent with the greatsword moves on Kevin Iglesias' two-handed clips (the Lord's set).
        static bool RegentKI(Enemy e) => e.kind.models != null && e.kind.models.Length > 0 && e.kind.models[0] == "PaleRegent" && Library.Clip("l_cast") != null;
        bool Regent(Enemy e, float dist, Vector3 dir)
        {
            var h = Hero.I; if (!h || h.Dead || Time.time < e.cooldownUntil) return false;
            if (Time.time >= e.specialAt && dist < 6.5f)
            {
                e.specialAt = Time.time + 9f;
                StartAttack(e, RegentKI(e) ? "l_cast" : "e_cast", 1.2f); e.curAttack = "rune_ring"; e.slamAt = e.Pos;   // round 30: his two-handed cast
                Gravemarch.FX.GMFxRegent.Runes(e.Pos);   // VFX: the 6 m ring's 1.2 s tell and strike (the damage lands with it)
                Gravemarch.Core.Battle.RegentRuneTell?.Invoke(e, e.Pos);
                return true;
            }
            if (Time.time >= e.special2At && dist > 4f && dist < 9f)
            {
                e.special2At = Time.time + 7f;
                StartAttack(e, RegentKI(e) ? "l_leap" : "e_heavy", 0.7f); e.curAttack = "l_leap";   // round 30: the two-handed leap
                Vector3 to = h.transform.position - e.Pos; to.y = 0; e.slamAt = e.Pos + Vector3.ClampMagnitude(to, 8f) - to.normalized * 1.2f;
                Gravemarch.FX.GMFxRegent.Lunge(e, e.slamAt - e.Pos, e.WeaponT);
                Gravemarch.Core.Battle.RegentLunge?.Invoke(e, e.slamAt);
                return true;
            }
            return false;
        }

        bool Boss(Enemy e, float dist, Vector3 dir)
        {
            if (Time.time >= e.specialAt && dist < 14f && Time.time >= e.cooldownUntil)
            {
                e.specialAt = Time.time + 7f;
                StartAttack(e, "e_slam", 1.25f);
                e.curAttack = "e_slam";
                var h = Hero.I;
                e.slamAt = h ? h.transform.position : e.Pos + dir * 4f;
                FxPool.Play("slam_tell", e.slamAt + Vector3.up * 0.05f, Quaternion.identity, 2.1f, 1.4f, new Color(1f, 0.25f, 0.1f, 1f));
                return true;
            }
            return false;
        }

        /// Called when a necromancer's cast lands (after its tell).
        public void ResolveSpecial(Enemy e)
        {
#if GM_SANDBOX
            if (e.curAttack == "summon" && Battle.I && Battle.I.SandboxHordeRunning)
            {
                Battle.I.SandboxRaise(e);
                return;
            }
#endif
            if (e.curAttack == "summon" && Battle.I) Battle.I.Raise(e.Pos, 4, 3.5f);
            if (e.curAttack == "bolt") Missile.EnemyBolt(e.Pos + Vector3.up * 1.5f + e.transform.forward * 0.5f, Hero.I ? Hero.I.transform.position + Vector3.up * 1f : e.Pos + e.transform.forward * 10f,
                e.kind.damage * e.dmgMult, e.SoundRank, Battle.I ? Battle.I.CaptureMarchTell(e) : null);
        }
    }
}
