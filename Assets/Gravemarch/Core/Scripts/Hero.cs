using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// What the hero wants to do this frame: filled from GameInput, or by the autopilot.
    public class HeroIntent
    {
        public Vector3 move;            // world, flat, magnitude 0..1
        public Vector3 aim;             // world, flat, unit (camera forward for the player)
        public bool attack, heavy, dodge, flask, ult, lockOn, sigil;
        public readonly bool[] skill = new bool[6];
        public void Clear() { move = Vector3.zero; attack = heavy = dodge = flask = ult = lockOn = sigil = false; for (int i = 0; i < 6; i++) skill[i] = false; }
    }

    /// The Knight-Marshal in battle: third-person movement on Synty locomotion, a three-hit sword chain, a heavy
    /// attack, dodges with charges, flasks, skills, wards. The hero is never staggered by hits (owner, 2026-11-16).
    /// Attacks are continuous: each is one combined clip (strike + return to idle, built by GMCoreBuild), played
    /// slower before the hit frame and faster after it; inputs cancel into the next strike from the hit onwards.
    [RequireComponent(typeof(CharacterController))]
    public partial class Hero : MonoBehaviour
    {
        public static Hero I;
        public enum State { Free, Attack, Heavy, Cast, Dodge, Dead }

        public State state;
        public float Hp, HpMax = HeroKit.Current.life;
        public int Flasks = 3, FlasksMax = 3, Dodges = 2, DodgesMax = 2;
        public float dodgeRecharge, ultimate01;
        public float RunSpeed => moveSpeed * Stats.MoveSpeed;   // round 23: the Pursuit's pace is a share of this
        public float moveSpeed = 4.8f;   // round 5: Kevin's run is authored at 3.8 m/s; 5.6 played it 1.47x fast (the "funny" look). 4.8 = 1.26x
        public static bool LegacyAnim;   // -legacyanim: the round-4 Synty set, for before/after clips
        /// Round 6 run variants (owner: the run "still feels too cartoonish"), chosen with -runvariant:
        /// r5 = round 5 (Run01 alone, 4.8 m/s); a = Run01 + arms/chest from the 1H combat idle at 0.7 (4.8 m/s);
        /// b = a at 4.3 m/s (Run01 nearer 1x); c = Sprint01 (forward arc) + the same guard layer, 4.8 m/s (0.84x).
        public static string RunVariant = "c";   // owner 2026-11-18: "walk C" (Sprint01 forward arc + guard layer)
        static AvatarMask upperMask;
        internal static AvatarMask UpperMask()
        {
            if (upperMask) return upperMask;
            upperMask = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) upperMask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            foreach (var p in new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers })
                upperMask.SetHumanoidBodyPartActive(p, true);
            return upperMask;
        }
        HandGrip grip; bool castOpenHand;
        // round 9 (owner: "exactly like Halls of Torment or Vampire Survivors"): the sword and the skills fire on their own
        // toward the cursor; the player moves, aims, rolls and casts the Lord's Sigil. -manual restores round-8 combat.
        public static bool Manual;
        /// Round 15: auto-attack never roots the hero (the round-8 manual combat keeps its committed swings).
        bool MoveWhileActing => !Manual && !LegacyAnim;
        public bool hasAimPoint; public Vector3 aimPoint;          // the cursor's ground point (or the autopilot's target)
        int autoIdx;
        // round 10 (owner: "having wsad and aiming with the mouse doesn't feel good"): auto-aim by default; F switches it
        // (saved as gm_autoaim). The sword, the spells and the facing follow the nearest enemy, the densest cluster or the lord.
        public static bool AutoAim = true;
        public bool AutoAimOn => AutoAim && !Manual && !LegacyAnim;
        public Enemy autoTarget;
        internal const float SwordAimReach = 3.3f, ProjectileAimReach = 18f, ZoneAimReach = 12f;
        internal const float ContactRadius = .45f;
        internal Enemy RegentForAutoAim => AutoAimOn && Battle.I ? Battle.I.Regent : null;

        internal Enemy RegentInRange(Vector3 origin, float reach)
        {
            var regent = AutoAimOn && Battle.I ? Battle.I.ExposedRegent : null;
            return regent && FlatDist(origin, regent.Pos) <= reach ? regent : null;
        }

        public static bool LordSigilOwned;
        public static string CarriedSigil = "bone";   // round 12: the carried Lord's Sigil (by Domain id)
        // round 11: flasks refill from kills (owner's idea): every FlaskKills points one charge; elites, captains and the
        // necromancer give EliteFlask points
        // tuned from the hold's kill rate (650-850 kills in 3:30): 250 points is about 3 charges back per hold, one every ~70 s
        public float flaskFill; public const float FlaskKills = 250f, EliteFlask = 50f;
        public static int FlasksRefilled;
        // Retain the inventory totals through the Regent's ending-scene handoff.
        internal static int LastFlaskSpend, ChargesGained;
        float flickAt = -10f, spinT = -1f, spinDur; Quaternion spinBase;
        /// Round 11: the off-hand flick for Lance / Hoarfrost / Witchmark: upper body only, at most one every 1.5 s;
        /// casts in between fire from the hand flash alone.
        public void Flick(string castFx)
        {
            if (!body || !body.animator) return;
            var lh = body.animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (lh) FxPool.Play(castFx, lh.position, Quaternion.LookRotation(transform.forward), 1f, 1.2f);
            if (Time.time - flickAt < 1.5f || state != State.Free) return;
            flickAt = Time.time;
            anim.Flick(0.15f, 0.62f, 1.7f);
        }
        /// Round 11: Red Harvest's spin on the move: the body turns once round while the legs keep running.
        public void BodySpin(float dur)
        {
            if (!body || spinT >= 0f) return;
            spinT = 0f; spinDur = dur; spinBase = body.transform.localRotation;
        }
        internal const float KnightHarvestDuration = .52f;
        const float HarvestPoseTime = 1.467f; // The greatsword flourish's extended contact frame.
        bool harvesting;

        internal void KnightHarvestSpin()
        {
            if (!body || spinT >= 0f) return;
            BodySpin(KnightHarvestDuration);
            harvesting = true;
            anim.SetKnightPose(Library.AnimClip("w_gs_turn"), HarvestPoseTime, 1f, evaluate: true);
            GuideGreatsword();
        }
        void TickBodySpin(float dt)
        {
            if (spinT >= 0f && body)
            {
                if (harvesting)
                {
                    if (anim.ContactPoseHeld && state != State.Dodge) return;
                    if (spinT < spinDur)
                    {
                        spinT = Mathf.Min(spinT + dt, spinDur);
                        body.transform.localRotation = spinBase * Quaternion.Euler(0, 360f * spinT / spinDur, 0);
                    }
                    else
                    {
                        body.transform.localRotation = spinBase;
                        spinT = -1f;
                        harvesting = false;
                        anim.ClearKnightPose();
                    }
                    return;
                }
                spinT += dt; float k = Mathf.Clamp01(spinT / spinDur);
                body.transform.localRotation = spinBase * Quaternion.Euler(0, 360f * k * k * (3f - 2f * k), 0);
                if (k >= 1f) { body.transform.localRotation = spinBase; spinT = -1f; }
            }
        }

        public void KillCredit(Enemy e)
        {
            if (Dead) return;
            // A8: the Penitent has no flask to fill; each kill heals a little instead (Setups.Rules.cs)
            if (Setups.PenitentBattle) { Setups.PenitentKill(this, e); GameState.FlaskFill01 = 0f; return; }
            flaskFill += (e.kind.elite || e.kind.captain || e.kind.boss ? EliteFlask : 1f);
            while (flaskFill >= FlaskKills)
            {
                if (Flasks >= FlasksMax) { flaskFill = FlaskKills; break; }
                flaskFill -= FlaskKills; RefillFlask(1); FlasksRefilled++;
                GameEvents.Banner?.Invoke("+1 FLASK", $"{Flasks} of {FlasksMax}");
                FxPool.Play("heal", transform.position, Quaternion.identity, 0.6f, 1f, new Color(1f, 0.55f, 0.25f, 1f), transform);
            }
            GameState.FlaskFill01 = Flasks >= FlasksMax ? 1f : flaskFill / FlaskKills;
        }                          // granted by killing a lord (or -lordsigil)
        public const float SigilCooldown = 28f;
        // round 19: relic state (Oathbreaker's swings left, Ironoath Bulwark's charged swing) and the autotest's swing tally
        public int oathSwings; public bool ironoathReady;
        public static int SwingsN, SwingFoes, SwingCount3; public static float FirstTriple = -1f;
        public static void ResetSwingStats() { SwingsN = SwingFoes = SwingCount3 = 0; FirstTriple = -1f; }

        /// Deeds + Setups (A2, decision D1): resolved combo swings this battle. Only State.Attack swings count (the RMB
        /// heavy and the Sigil do not). Marshal's Cleave / Sundering Blow (Abilities.OnSwing) and the setups' heavy swing
        /// read this one count, so the cleave, the big slash and a Bone setup's bone land on the same swing: every
        /// SkillTracks.CleaveEvery swings (3rd; 2nd with Relentless / Quick Verdict). Reset at battle start (Abilities.Reset).
        internal static int WeaponSwings;

        /// Counts one resolved combo swing; true when it is a heavy swing (the cleave's swing).
        static bool CountWeaponSwing() => ++WeaponSwings % SkillTracks.CleaveEvery(Battle.Build?.attack) == 0;
        bool swingWhooshPlayed;
        bool HeavySwingSound => state == State.Heavy || (curMove != null ? curMove.name == "finisher" : combo == 3);
        void SwingStats(int hit, int killed)
        {
            if (hit > 0)
            {
                var first = Skills.Struck.Count > 0 ? Skills.Struck[0] : null;
                bool eliteKill = killed > 0 && first && !first.Alive && first.Rank > 0;
                string cue = HeavySwingSound || eliteKill ? "hit.heavy" : Battle.IsHostBody(first) ? "hit.flesh" : "hit.bone";
                GMAudio.Play(cue, transform.position, hit > 1 ? 1.5f : 0f);
            }
            SwingsN++; SwingFoes += hit;
            if (killed >= 3) { SwingCount3++; if (FirstTriple < 0f && Battle.I) FirstTriple = Battle.I.time; }
        }
        public float sigilCd; bool sigilPending;
        public bool SigilReady => LordSigilOwned &&
            (RuneHooks.PactSlotted ? RuneHooks.CanAffordPact(this) : sigilCd <= 0f);
        // round 9c: the Sigil step carries the hero to the duel ring (1 s, eased); the ring's soft wall keeps him inside
        float stepStart = -1f, stepDur; Vector3 stepFrom, stepTo;
        public static bool RingActive; public static Vector3 RingCentre; public static float RingRadius = 13.2f;
        public bool Stepping => stepStart >= 0f;
        public void SigilStep(Vector3 to, float dur)
        {
            if (AutoPilot.StoreHeroWaiting) return;
            stepFrom = transform.position; stepTo = to; stepDur = Mathf.Max(0.2f, dur); stepStart = Time.time;
            RefundTechnique("sigil-step");
            state = State.Free; anim.Stop(0.1f); intent.Clear();
            FxPool.Play("dash", transform.position + Vector3.up, Quaternion.LookRotation(Flat(to - transform.position, transform.forward)), 1f, 0.8f);
        }
        void StepTick()
        {
            float k = Mathf.Clamp01((Time.time - stepStart) / stepDur), e = k * k * (3f - 2f * k);
            Vector3 p = Vector3.Lerp(stepFrom, stepTo, e);
            p.y = Horde.GroundY(p, Mathf.Lerp(stepFrom.y, stepTo.y, e));
            Vector3 d = Flat(stepTo - stepFrom, transform.forward);
            cc.enabled = false; transform.SetPositionAndRotation(p, Quaternion.LookRotation(d)); cc.enabled = true;
            anim.MoveDir(Vector3.forward); anim.Move(k < 1f ? 6f : 0f);
            if (k >= 1f) stepStart = -1f;
        }
        // round 8: exposure while committed to a strike (sword chain, heavy, Strike skills) or a spell, per battle
        public static float StrikeTime, SpellTime, Dmg, StrikeDmg, SpellDmg; public static int Hits, StrikeHits, SpellHits, DodgesUsed;
        // round 15: time spent with move input but held in place by a strike (owner: "it will just keep slashing but not moving")
        public static float RootedInStrike, MoveInputInStrike; Vector3 lastPos;
        public bool StrikeSkillActive => state == State.Cast && castSkill != null && castSkill.def.form == Form.Strike;
        bool InStrike => state == State.Attack || state == State.Heavy || state == State.Cast && castSkill != null && castSkill.def.form == Form.Strike;
        public bool faceAim;             // clip capture: hold the aim facing while moving (shows strafe and back-pedal)
        float combatFaceUntil; Vector3 smoothLocal = Vector3.forward;
        // the combo: Kevin Attack1H04 (diagonal down-cut), 01 (flat sweep), 02 (big overhead diagonal: the finisher); heavy = 05 (turning overhead)
        // round 15 (owner: "2nd sword swing the animation is a stab but the effect is a slash"): Attack1H01 measured as a stab
        // (hand 1.86 m forward, 0.36 m sideways); Attack1H03 is a diagonal slash (0.66 m sideways, 0.64 m down)
        static readonly string[] ComboKeys = { "k_atk4", "k_atk3", "k_atk2" };
        const string HeavyKey = "k_atk5";
        string AtkKey(int n) => LegacyAnim ? "h_a" + n : ComboKeys[n - 1];
        string HeavyClip => LegacyAnim ? "h_heavy" : HeavyKey;
        public bool Dead => state == State.Dead;
        public bool Invulnerable => ClipInvulnerable || Forks.IsUntouchable || state == State.Dodge && stateT > 0.04f && stateT < dodgeDur * 0.76f;
        public static bool ClipInvulnerable;   // clip capture only
        float dodgeDur = 0.55f, dodgeDist = 5.2f;
        // round 36 (owner note 3): steer at the existing attack cancel, after the 76% protection window.
        const float RollRecovery = 0.8f, RollFade = 0.18f;
        float dodgeExitSpeed, dodgeAgainAt;
        float chilledUntil;
        float FreeSpeed => RunSpeed * (Time.time < chilledUntil ? .65f : 1f) * (Time.time < speedBuffUntil ? 1.3f : 1f) * FloorZone.HeroSpeed(transform.position);   // 2026-12-05: Thornwald's briar
        // round 17: +10% per hero level (was 6%): the new cards give damage only through the Damage track
        public float BaseDamage => 20f * (1f + Stats.DamagePerLevel * ((Battle.Build?.level ?? 1) - 1)) * Stats.Damage;   // round 12: Iron points; round 19: +7% a level (the start cut)
        public Enemy LockTarget => lockOn && lockOn.Alive ? lockOn : null;
        public readonly HeroIntent intent = new();
        public bool autopilot;
        public int damageTaken, flasksUsed;

        CharacterController cc;
        public HeroBody body;
        Anim anim;
        float stateT, yVel, healLeft, healRate, speedBuffUntil;
        int combo; bool buffered, fired; string bufferedKind;
        Library.ClipEntry curClip; float curHitAt, preSpeed, postSpeed;
        // round 20 (weapon types): the move being swung, and the stance / held weapon applied for the current type
        WeaponMove curMove, even; float firedAt; WeaponType? stanceOf; GameObject stanceHeld;
        public static bool UseTypes => !HeroKit.Current.ranged || !LegacyAnim && !Weapons.Old;
        public static readonly Dictionary<WeaponType, float> TypeDamage = new();   // autotest: hero swing damage per type this battle
        public static float WardenSwingDmg; public static int TypeSwings, TypeFoes, TypeKills;
        public static string TypeName => UseTypes ? Weapons.Kind.name : "Sword (round 19)";
        OwnedSkill castSkill; Vector3 castAim;
        Vector3 aim = Vector3.forward, dodgeDir;
        Enemy lockOn;
        float lungeLeft, lungeSpeed, lungeDmg; Vector3 lungeDir; string lungeSrc; readonly System.Collections.Generic.HashSet<Enemy> lunged = new();
        // wards
        OwnedSkill ward; float wardUntil, wardPower, aegisLeft, aegisSoaked; float wallAt, novaAt;

        void Awake() { I = this; cc = GetComponent<CharacterController>(); }
        void OnDestroy()
        {
            techniqueBladeFx?.Dispose();
            harvestBladeFx?.Dispose();
            if (I == this) I = null;
        }

        void OnDisable() => ClearBladeEffects();

        public void Init(HeroBody b)
        {
            body = b;
            anim = b.anim;
            var actions = new[] { Library.AnimClip("h_a1"), Library.AnimClip("h_a2"), Library.AnimClip("h_a3"), Library.AnimClip("h_heavy"), Library.AnimClip("h_dodge"), Library.AnimClip("h_cleave"), Library.AnimClip("h_spin"), Library.AnimClip("h_thrust"), Library.AnimClip("h_stab"), Library.AnimClip("h_ward"), Library.AnimClip("h_death"),
                Library.AnimClip("k_atk1"), Library.AnimClip("k_atk2"), Library.AnimClip("k_atk4"), Library.AnimClip("k_atk5"), Library.AnimClip("k_roll"),
                Library.AnimClip("k_st_cleave"), Library.AnimClip("k_st_harvest"), Library.AnimClip("k_st_spikes"),
                Library.AnimClip("k_c_direct"), Library.AnimClip("k_c_call"), Library.AnimClip("k_c_ground"), Library.AnimClip("k_c_ward"),
                // round 20: the weapon types' moves
                Library.AnimClip("k_atk3"), Library.AnimClip("w_sword_thrust"), Library.AnimClip("w_axe_hew"),
                Library.AnimClip("w_mace_slam"),
                Library.AnimClip("w_gs_a"), Library.AnimClip("w_gs_b"), Library.AnimClip("w_gs_turn"), Library.AnimClip("w_gs_heavy") };
            var kRun = Library.Clip("k_run_F");
            if (LegacyAnim || kRun == null)
            {
                moveSpeed = 5.6f;
                var run = Library.Clip("h_run"); var walk = Library.Clip("h_walk");
                anim.Init(Library.AnimClip("h_idle"), walk?.clip, run?.clip, walk != null ? walk.naturalSpeed : 1.5f, run != null ? run.naturalSpeed : 3.8f, actions);
            }
            else
            {
                string[] dirs = { "F", "FR", "R", "BR", "B", "BL", "L", "FL" };
                var walk = Library.Clip("k_walk");
                moveSpeed = RunVariant == "b" ? 4.3f : 4.8f;
                bool sprint = RunVariant == "c";
                Library.ClipEntry Run(string d) => (sprint && (d == "F" || d == "FR" || d == "FL") ? Library.Clip("k_sprint_" + d) : null) ?? Library.Clip("k_run_" + d);
                anim.InitDirectional(Library.AnimClip("k_idle"), walk?.clip, walk != null ? walk.naturalSpeed : 1.9f,
                    dirs.Select(d => Run(d)?.clip).ToArray(), dirs.Select(d => Run(d)?.naturalSpeed ?? 3.8f).ToArray(), actions);
                // Keep the sprint legs and use the full two-hand guard above them.
                if (HeroKit.Current == HeroKit.Knight) anim.SetUpperLayer(Library.AnimClip("l_idle"), UpperMask(), 1f);
                else if (SorcererCombat.IsSorcerer) anim.SetUpperLayer(Library.AnimClip("s_idle_cast"), UpperMask(), 1f);
                else if (RunVariant != "r5") anim.SetUpperLayer(Library.AnimClip("k_idle"), UpperMask(), .7f);
                var lm = new AvatarMask();
                for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) lm.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
                lm.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true); lm.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
                anim.SetFlickLayer(Library.AnimClip("k_c_direct"), lm);
                // round 15: swings and casts play on the upper body while the hero moves (never rooted by auto-attack)
                var am = new AvatarMask();
                for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) am.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
                foreach (var bp in new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers })
                    am.SetHumanoidBodyPartActive(bp, true);
                anim.SetActionUpperLayer(am);
            }
            if (HeroKit.Current == HeroKit.Knight) ApplyStance();
            Hp = HpMax; state = State.Free;
        }

        /// Round 17 (pacing brief): life steal heals at most 3% of maximum health per second (the Blood route kept the
        /// Crimson Aegis full through it and made holds trivial).
        float lsWindow, lsUsed;

        /// Deeds + Setups A3: a Blood setup's weapon heal, under its own limit (limit = share of full life a second), apart
        /// from the shared life steal limit below. Hidden: the limit is never on screen. Returns the life restored.
        float weaponStealWindow, weaponStealUsed;
        internal float WeaponLifeSteal(float amount, float limit)
        {
            if (Dead || amount <= 0f) return 0f;
            if (Time.time >= weaponStealWindow + 1f) { weaponStealWindow = Time.time; weaponStealUsed = 0f; }
            float a = Mathf.Min(HpMax * limit - weaponStealUsed, amount);
            if (a <= 0f) return 0f;
            weaponStealUsed += a;
            float before = Hp;
            Heal(a);
            return Mathf.Max(0f, Hp - before);
        }

        public void LifeSteal(float amount, bool directContact = false)
        {
            if (Battle.OldThreat) { Heal(amount, directContact); return; }
            if (Time.time >= lsWindow + 1f) { lsWindow = Time.time; lsUsed = 0f; }
            float room = HpMax * 0.03f - lsUsed; if (room <= 0f) return;
            float a = Mathf.Min(room, amount); lsUsed += a; Heal(a, directContact);
            if (Techniques.CrySteal > 0f && Stats.LifeSteal > 0f) Techniques.CryHealed += a * Techniques.CrySteal / Stats.LifeSteal;   // step 8: War Cry's share
            AutoPilotStep8Knight.StealWindow(lsUsed / Mathf.Max(1f, HpMax));
        }

        public static readonly Dictionary<string, float> DamageBy = new();
        public static string HitTag;
        /// Round 30: the Pale Regent's Witchmark. While Hexed the hero takes 20% more damage (GameState.Hexed / HexedLeft).
        public static float HexedUntil; static GameObject hexMark;
        public const float HexedTaken = 1.2f;
        public void Hex(float seconds)
        {
            HexedUntil = Mathf.Max(HexedUntil, Time.time + seconds);
            if (hexMark) Gravemarch.FX.GMFxRegent.Unhex(hexMark);
            hexMark = Gravemarch.FX.GMFxRegent.Hexed(transform, HexedUntil - Time.time);
        }
        public static void TickHexed()
        {
            float left = Mathf.Max(0f, HexedUntil - Time.time);
            GameState.Hexed = left > 0f; GameState.HexedLeft = left;
            if (left <= 0f && hexMark) { Gravemarch.FX.GMFxRegent.Unhex(hexMark); hexMark = null; }
        }   // round 17: what an enemy missile was (arrow, bolt) for the damage tally
        public void ResetForBattle(int level)
        {
#if GM_SANDBOX
            if (queuedTechnique != null) SandboxCastTrace.Skip(queuedTechnique.def.id, "Battle reset", "ResetForBattle/queued");
            if (TechniqueCast && !fired) SandboxCastTrace.Skip(castSkill.def.id, "Battle reset", "ResetForBattle/before contact");
            sandboxRequest = reportedWait = null;
#endif
            queuedTechnique = null; techniqueTake = null;
            ClearBladeEffects();
            nextTechnique = scanTechnique = afterRoll = 0; PreviousTechniqueHit = float.NegativeInfinity;
            Techniques.BattleStart();
            AutoPilotStep8Knight.BattleStart(this);
            DamageBy.Clear(); LastHits.Clear(); DeathLog = "";
            HpMax = Stats.StartingLife(level);
            FlasksMax = Stats.StartingFlasks; DodgesMax = 2;
            oathSwings = 0; ironoathReady = false;
            TypeSwings = TypeFoes = TypeKills = 0; WardenSwingDmg = 0f; stanceOf = null;   // round 20
            ResetMotion();   // round 21
            Flasks = FlasksMax; Dodges = DodgesMax; state = State.Free; ultimate01 = 0;
            PactPaid = 0f; sigilPending = false;
            RefillLife();
            damageTaken = 0; flasksUsed = LastFlaskSpend = ChargesGained = 0; ward = null; aegisLeft = 0;
            StrikeTime = SpellTime = Dmg = StrikeDmg = SpellDmg = 0; Hits = StrikeHits = SpellHits = DodgesUsed = 0; RootedInStrike = MoveInputInStrike = 0;
            flaskFill = 0f; FlasksRefilled = 0; GameState.FlaskFill01 = 0f; Abilities.Reset();
        }

        internal void RefillLife()
        {
            Hp = HpMax;
            GameState.Hp = Hp;
            GameState.HpMax = HpMax;
        }

        // ------------------------------------------------------------------ frame

        void Update()
        {
            // XP from kills (2026-12-09)
            if (Battle.I) Battle.I.TickMarchXp(this);
            if (Time.deltaTime <= 0 || anim == null) return;
            float dt = Time.deltaTime;
            if (AutoPilot.StoreHeroWaiting)
            {
                ReleaseStoreIdle();
                anim.Move(0f);
                Publish();
                return;
            }
            // round 31 (owner note 7: "i need to click / press r a few times"): the press is read every frame, before the
            // Sigil step's early return, and queued for 1.5 s so a press made mid-swing, mid-dodge or mid-step still fires
            if ((!autopilot || SigilInputTest) && (Manual ? GameInput.SigilManualDown : GameInput.Down(Act.Sigil))) SigilPress();
            if (Stepping) { StepTick(); RuneHooks.Motion(this, true); Publish(); return; }
            if (!autopilot) ReadPlayer();
#if GM_SANDBOX
            bool allowAutomatic = SandboxArena.Current?.Touring != true && (MarchRun.Active || SandboxArena.Auto);
#elif GM_DEBUG
            bool allowAutomatic = !autopilot || !AutoPilot.I || !AutoPilot.I.PassiveForLoss;
            if (!allowAutomatic) intent.Clear();
#else
            const bool allowAutomatic = true;
#endif
            bool captureFx = AutoPilot.I && (AutoPilot.I.CapturingFx || AutoPilot.I.StagingStoreShot);
            bool pressedAttack = intent.attack, pressedHeavy = intent.heavy;
            if (!SorcererCombat.IsSorcerer && allowAutomatic && !captureFx && !Manual && !LegacyAnim) { AutoFire(); faceAim = !AutoAimOn; }
            intent.attack |= pressedAttack;
            intent.heavy |= pressedHeavy;
            GameState.AutoAim = AutoAimOn;
            if (sigilCd > 0) sigilCd -= dt;
            if (allowAutomatic && !captureFx && !LegacyAnim)
            {
                bool restoreAim = hasAimPoint;
                AutomaticSkillTick = true; // secondary targets acquired by always-on abilities
                try { Abilities.Tick(this, dt); }
                finally { AutomaticSkillTick = false; hasAimPoint = restoreAim; }
            }
            TickBodySpin(dt);
            // Keep the Knight’s left fist closed on the greatsword.
            if (InStrike) StrikeTime += dt; else if (state == State.Cast) SpellTime += dt;
            if (!grip && body && body.animator) grip = body.animator.GetComponent<HandGrip>();
            if (grip)
                grip.left = HeroKit.Current == HeroKit.Knight
                    ? Mathf.MoveTowards(grip.left, 1f, dt * 8f)
                    : Mathf.MoveTowards(grip.left, state == State.Cast && castOpenHand ? 0f : .35f, dt * 5f);
            if (SorcererCombat.IsSorcerer)
            {
                if (grip) { grip.right = 1; grip.left = 0; }
            }
            else if (UseTypes) ApplyStance();
            var b = Battle.Build;

            // regen of dodge charges
            if (Dodges < DodgesMax) { dodgeRecharge += dt / (2.2f * Stats.RollRecharge); if (dodgeRecharge >= 1) { dodgeRecharge = 0; Dodges++; } }
            if (healLeft > 0) { float h = Mathf.Min(healLeft, healRate * dt); healLeft -= h; Heal(h, shakeOnWardBurst: true); }
            float cooldownDt = dt * Forks.CooldownRate;
            if (SorcererCombat.IsSorcerer && b != null) b.attack.cd = Mathf.Max(0, b.attack.cd - cooldownDt);
            if (b != null) foreach (var s in b.skills) if (s.cd > 0) s.cd -= cooldownDt;
            if (ward != null && Time.time >= wardUntil) EndWard();
            if (b != null && b.Dominion(Domain.Frost, 9) && Time.time >= novaAt && !Dead && !AutoPilot.StoreHeroPassive)
            {
                novaAt = Time.time + DomainRules.NovaSeconds;
                FxPool.Play("nova_frost", transform.position + Vector3.up * 0.3f, Quaternion.identity, 1.6f, 1.6f, BuildData.DomainColour(Domain.Frost));
                int n = Skills.Area(transform.position, DomainRules.NovaRadius, BaseDamage * DomainRules.NovaDamage, transform.position, null, chill: DomainRules.NovaChill);
                b.LogBonus(Domain.Frost, 9, "nova hit", n);
            }

            if (intent.lockOn) ToggleLock();
            if (lockOn && !lockOn.Alive) { lockOn = null; if (CameraRig.I) CameraRig.I.lockTarget = null; }
            if (!autopilot && lockOn && GameInput.SwitchTarget != 0) SwitchLock();

            aim = Flat(intent.aim, transform.forward);
            if (AutoPilot.StoreAimDirection is Vector3 storeDirection) aim = storeDirection;
            else if (LockTarget && !(autoTarget && autoTarget == RegentForAutoAim)) aim = Flat(LockTarget.Pos - transform.position, aim);

            if (state == State.Dead) { Gravity(dt, Vector3.zero); RuneHooks.Motion(this, true); Publish(); return; }   // round 21: the HUD shows 0, not the last life
            if (intent.flask) DrinkFlask();
            // round 12: the old ultimate (V) is removed
            // round 31: the old gate (Free, or past the swing's hit frame) dropped every press made in a wind-up, a dodge or a
            // cast: with auto-fire the hero is winding up most of the time. Now the press waits (up to 1.5 s) and the Sigil
            // cuts any sword swing at once; a skill cast and a roll finish first (under 0.5 s).
            if (intent.sigil && SigilReady && sigilQueuedUntil < Time.time) { sigilQueuedUntil = Time.time + SigilQueue; sigilPressAt = Time.time; }   // the autopilot
            if (!sigilPending && sigilQueuedUntil >= Time.time && SigilReady && (state == State.Free || state == State.Attack || state == State.Heavy || state == State.Cast && fired)) { sigilQueuedUntil = -1f; CastSigil(); }

            stateT += dt;
            switch (state)
            {
                case State.Free: Free(dt); break;
                case State.Attack: case State.Heavy: case State.Cast: Acting(dt); break;
                case State.Dodge:
                    Dodging(dt);
                    if (state != State.Dodge)
                    {
                        afterRoll = Time.time + .5f;
                        AutoPilotStep8Knight.RollEnded();
                    }
                    break;
            }
            if (lungeLeft > 0) LungeTick(dt);
            if (InStrike && intent.move.sqrMagnitude > 0.04f && !Stepping)
            {
                MoveInputInStrike += dt;
                Vector3 d = transform.position - lastPos; d.y = 0;
                if (d.magnitude / dt < moveSpeed * 0.4f) RootedInStrike += dt;
            }
            Vector3 runeMotion = transform.position - lastPos;
            runeMotion.y = 0f;
            RuneHooks.Motion(this, runeMotion.sqrMagnitude >= .04f * dt * dt);
            lastPos = transform.position;
            Publish();
        }

        void ReadPlayer()
        {
            intent.Clear();
#if GM_SANDBOX
            if (SandboxArena.Current?.DriveAnimTest(this) == true) return;
            if (SandboxArena.Current?.RunningFxTest == true)
            {
                hasAimPoint = false;
                intent.aim = transform.forward;
                intent.attack = SandboxArena.Current.TakeFxTestSwing();
                return;
            }
#endif
            var cam = CameraRig.I;
            Vector2 m = GameInput.Move;
            Vector3 f = cam ? cam.Forward : Vector3.forward, r = cam ? cam.Right : Vector3.right;
            intent.move = Vector3.ClampMagnitude(r * m.x + f * m.y, 1f);
            intent.aim = f;
            hasAimPoint = false;
            if (!Manual && GameInput.AutoAimToggleDown)
            {
                AutoAim = !AutoAim; PlayerPrefs.SetInt("gm_autoaim", AutoAim ? 1 : 0);
                GameEvents.Banner?.Invoke(AutoAim ? "AUTO-AIM ON" : "AUTO-AIM OFF", KeyBinds.Name(Bind.AutoAim) + (AutoAim ? ": aim with the mouse" : ": aim for me"));
            }
            if (!AutoAimOn && cam && cam.CursorAims && cam.CursorGround(out var gp))   // round 23 (Core B): aim as in third person at every zoom
            {
                aimPoint = gp; hasAimPoint = true;
                Vector3 d = gp - transform.position; d.y = 0;
                if (d.sqrMagnitude > 0.04f) intent.aim = d.normalized;
            }
            intent.sigil = false;   // round 31: read in Update (SigilPress)
            intent.attack = GameInput.Down(Act.Attack) || GameInput.Held(Act.Attack) && state == State.Free;
            intent.heavy = GameInput.Down(Act.Heavy);
            intent.dodge = GameInput.Down(Act.Dodge);
            intent.flask = GameInput.Down(Act.Flask);
            intent.ult = false;
            intent.lockOn = GameInput.Down(Act.LockOn);
            for (int i = 0; i < 6; i++)
            {
                var action = Act.Skill1 + i;
#if GM_SANDBOX
                if (SandboxArena.Current?.SorcererPaths == true && action is Act.Skill5 or Act.Skill6)
                {
                    intent.skill[i] = !Abilities.On && GameInput.Down(action, readKeyboard: false);
                    continue;
                }
#endif
                intent.skill[i] = !Abilities.On && GameInput.Down(action);
            }
        }

        /// Auto-fire: the sword swings at whatever stands in reach toward the aim; the skills cast in turn, each when its
        /// cooldown is over and it has something to hit. The decisions the autopilot used to make, moved into the hero.
        internal static bool AutomaticSkillTick { get; private set; }

        void AutoFire()
        {
            intent.attack = false; intent.heavy = false;
            for (int i = 0; i < 6; i++) intent.skill[i] = false;
            var h = Horde.I; if (!h || Dead) return;
            if (AutoAimOn) { AutoAimFire(h); return; }
            Vector3 p = transform.position, a = Flat(intent.aim, transform.forward);
            if (h.Nearest(p + a * 1.5f, 1.9f)) intent.attack = true;
            var b = Battle.Build; if (b == null || b.skills.Count == 0 || Abilities.On) return;   // round 11: the abilities fire themselves
            int n = b.skills.Count;
            for (int k = 0; k < n; k++)
            {
                int i = (autoIdx + k) % n; var s = b.skills[i];
                if (i >= 6 || Abilities.LaneOwns(s.def.id) || s.cd > 0 || !AutoUseful(s, h, p, a)) continue;
                intent.skill[i] = true; autoIdx = i + 1; break;
            }
        }

        /// Auto-aim: each frame at most one skill (in turn, off cooldown, with something to hit), else the sword at the
        /// nearest enemy in reach. Projectiles take an elite or the lord when one is in range; zones go to the densest
        /// cluster; strikes to the densest direction. In the duel everything takes the lord.
        void AutoAimFire(Horde h)
        {
            Vector3 p = transform.position;
            intent.aim = Flat(intent.move, transform.forward); hasAimPoint = false;
            var bt = Battle.I;
            Enemy lord = bt && bt.duelPhase == 2 && bt.lord && bt.lord.Alive ? bt.lord : null;
            var regent = RegentForAutoAim;
            Enemy near = lord ? lord : h.Nearest(p, ProjectileAimReach, regent);
            autoTarget = near;
            var b = Battle.Build;
            if (b != null && b.skills.Count > 0 && !Abilities.On)
            {
                int n = b.skills.Count;
                for (int k = 0; k < n; k++)
                {
                    int i = (autoIdx + k) % n; var s = b.skills[i];
                    if (i >= 6 || Abilities.LaneOwns(s.def.id) || s.cd > 0) continue;
                    bool selfZone = s.def.id == "gravecircle" || s.Has("drifting");
                    float reach = s.def.form switch
                    {
                        Form.Projectile => ProjectileAimReach,
                        Form.Zone => selfZone ? 4.5f : ZoneAimReach,
                        Form.Strike when s.def.id == "spikes" => 8.1f + 1.7f * Stats.Area, // four cast spikes, 2.1 m apart
                        _ => 4.5f
                    };
                    Enemy selected = s.def.form == Form.Ward ? null : RegentInRange(p, reach);
                    Vector3 aimTo = p + transform.forward;
                    bool useful;
                    if (selected)
                    {
                        useful = true;
                        aimTo = selected.Pos;
                    }
                    else switch (s.def.form)
                    {
                        case Form.Ward:
                            useful = h.CountNear(p, 4f, engagedOnly: true) > 0 || Hp < HpMax * 0.6f || lord && FlatDist(lord.Pos, p) < 5f;
                            break;
                        case Form.Projectile:
                            selected = lord ? lord : PriorityTarget(p, reach, regent) ?? near;
                            useful = selected && FlatDist(selected.Pos, p) <= reach;
                            if (useful) aimTo = selected.Pos;
                            break;
                        case Form.Zone:
                            if (selfZone) useful = h.CountNear(p, 4.5f, engagedOnly: true) > 0 || lord && FlatDist(lord.Pos, p) < 4.5f;
                            else if (lord) { useful = FlatDist(lord.Pos, p) < reach; aimTo = lord.Pos; selected = lord; }
                            else useful = DensestCluster(p, reach, out aimTo, regent) > 0;
                            break;
                        default:
                            if (lord) { useful = FlatDist(lord.Pos, p) < 4.5f; aimTo = lord.Pos; selected = lord; }
                            else { useful = DensestDirection(p, 4f, out var d, regent) >= 1; aimTo = p + d; }
                            break;
                    }
                    if (!useful) continue;
                    if (s.def.form == Form.Zone) { hasAimPoint = true; aimPoint = aimTo; }
                    autoTarget = selected;
                    if (s.def.form != Form.Ward && AutoPilot.I) AutoPilot.I.AimChoice(autoTarget, reach, s.def.id);
                    intent.skill[i] = true; autoIdx = i + 1;
                    intent.aim = Flat(aimTo - p, intent.aim);
                    return;
                }
            }
            float swingReach = SwordAimReach;
            var swing = RegentInRange(p, swingReach);
            if (!swing && lord && FlatDist(lord.Pos, p) <= swingReach) swing = lord;
            if (!swing && !lord) swing = h.Nearest(p, 2.8f, regent);
            if (AutoPilot.I) AutoPilot.I.AimChoice(swing, swingReach, "sword");
            if (swing) { intent.attack = true; intent.aim = Flat(swing.Pos - p, intent.aim); autoTarget = swing; }
        }

        static float FlatDist(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        internal static Enemy PriorityTarget(Vector3 p, float r, Enemy except = null)
        {
            Enemy best = null; float bd = r * r;
            foreach (var e in Enemy.All)
            {
                if (e == except || !e.Alive || !(e.kind.elite || e.kind.captain || e.kind.boss)) continue;
                float d = (e.Pos - p).sqrMagnitude; if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        // the densest cluster: enemies within r bucketed on a 3 m grid; the fullest cell's centroid
        static readonly Dictionary<long, (int n, Vector3 sum)> cells = new();
        internal static int DensestCluster(Vector3 p, float r, out Vector3 centre, Enemy except = null)
        {
            cells.Clear(); float r2 = r * r; centre = p;
            foreach (var e in Enemy.All)
            {
                if (e == except || !e.Alive || e.state == Enemy.State.Rising) continue;
                Vector3 q = e.Pos; if ((q - p).sqrMagnitude > r2) continue;
                long key = ((long)Mathf.FloorToInt(q.x / 3f) << 32) ^ (uint)Mathf.FloorToInt(q.z / 3f);
                cells.TryGetValue(key, out var c); cells[key] = (c.n + 1, c.sum + q);
            }
            int best = 0;
            foreach (var kv in cells) if (kv.Value.n > best) { best = kv.Value.n; centre = kv.Value.sum / kv.Value.n; }
            return best;
        }

        // the densest direction: enemies within r in 8 sectors round the hero; the fullest sector's mean direction
        static readonly int[] secN = new int[8]; static readonly Vector3[] secSum = new Vector3[8];
        internal static int DensestDirection(Vector3 p, float r, out Vector3 dir, Enemy except = null, System.Predicate<Enemy> eligible = null) =>
            DensestDirection(Enemy.All, p, out dir, except, eligible, r * r);

        internal static int DensestDirection(List<Enemy> candidates, Vector3 p, out Vector3 dir, Enemy except = null,
            System.Predicate<Enemy> eligible = null, float maxDistanceSq = float.PositiveInfinity)
        {
            for (int i = 0; i < 8; i++) { secN[i] = 0; secSum[i] = Vector3.zero; }
            foreach (var e in candidates)
            {
                if (e == except || !e.Alive || eligible != null && !eligible(e)) continue;
                Vector3 d = e.Pos - p; d.y = 0;
                if (d.sqrMagnitude > maxDistanceSq || d.sqrMagnitude < 0.01f) continue;
                float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; if (a < 0) a += 360f;
                int s = Mathf.FloorToInt(a / 45f) % 8; secN[s]++; secSum[s] += d.normalized;
            }
            int bi = 0; for (int i = 1; i < 8; i++) if (secN[i] > secN[bi]) bi = i;
            dir = secN[bi] > 0 ? secSum[bi].normalized : Vector3.forward;
            return secN[bi];
        }

        bool AutoUseful(OwnedSkill s, Horde h, Vector3 p, Vector3 a)
        {
            switch (s.def.form)
            {
                case Form.Ward: return h.CountNear(p, 4f, engagedOnly: true) > 0 || Hp < HpMax * 0.6f;
                case Form.Projectile: return h.Nearest(p + a * 8f, 9f);
                case Form.Zone:
                {
                    if (s.def.id == "gravecircle" || s.Has("drifting")) return h.CountNear(p, 4.5f, engagedOnly: true) > 0;
                    Vector3 c = hasAimPoint ? aimPoint : p + a * 7f;
                    return h.CountNear(c, 4.5f, engagedOnly: true) > 0;
                }
                default: return h.Nearest(p + a * 2.2f, 2.6f);
            }
        }

        /// Round 9: the Lord's Sigil (Bone): a 9 m bone storm round the hero, four pulses as it spreads.
        void CastSigil()
        {
            if (Gear.Relic("oathbreaker") >= 0) oathSwings = Mathf.RoundToInt(Gear.Sig("oathbreaker"));   // round 19: Oathbreaker
            castSkill = null;
            string was = state.ToString() + (fired ? " (past its hit)" : "");
            if (!StartAttack(State.Heavy, Library.Clip("k_c_omni") != null ? "k_c_omni" : HeavyClip, 0.3f)) return;
            sigilCd = SigilCdTotal;
            RuneHooks.SigilCast(this);
            sigilPending = true;   // round 31: after StartAttack, which refunds a Sigil cut before its blow
            GMAudio.Play("sigil.charge");
            SigilCasts++;
            if (sigilPressAt >= 0f) { float lat = Time.time - sigilPressAt; SigilLatencyMax = Mathf.Max(SigilLatencyMax, lat); SigilPressLog.Add($"{Battle.I?.time ?? 0f,7:0.00}s   cast {lat:0.000} s after the press (hero was {was})"); sigilPressAt = -1f; }
        }

        // ------------------------------------------------------------------ round 31: the Sigil key (owner note 7)
        public const float SigilQueue = 1.5f;
        public static bool SigilInputTest;                 // autotest -sigilpress: the hero reads the real R / right mouse while the autopilot plays
        public static float SigilCooldownOverride = -1f;   // autotest -sigilcd N
        public static int SigilPresses, SigilPressesReady, SigilCasts, SigilRefunds; public static float SigilLatencyMax;
        public static readonly List<string> SigilPressLog = new();
        float sigilQueuedUntil = -1f, sigilPressAt = -1f;
        void SigilPress()
        {
            SigilPresses++;
            bool ready = SigilReady;
            if (ready)
            {
                SigilPressesReady++;
                if (sigilQueuedUntil < Time.time) sigilPressAt = Time.time;
                sigilQueuedUntil = Time.time + SigilQueue;
            }
            else GameState.SigilDeniedAt = Time.time;   // UI: flash the cooldown ring
            SigilPressLog.Add($"{Battle.I?.time ?? 0f,7:0.00}s press {SigilPresses}: {(ready ? "ready" : LordSigilOwned ? $"not ready, {sigilCd:0.0} s left (ring flashed)" : "no Sigil carried")}, hero {state}{(fired ? " past its hit" : "")}{(Stepping ? ", stepping" : "")}");
        }
        /// A Sigil cut before its blow (a roll, a new action) goes off at once: one press is always one Sigil.
        void SigilCut()
        {
            if (!sigilPending || fired) return;
            sigilPending = false;
            SigilRefunds++;
            if (RuneHooks.SigilCut(this))
            {
                SigilPressLog.Add($"{Battle.I?.time ?? 0f,7:0.00}s   the Red Pact cast was cut and its life cost was refunded");
                return;
            }
            SigilPressLog.Add($"{Battle.I?.time ?? 0f,7:0.00}s   the Sigil's cast was cut by a roll or a new action before its blow: it went off at once");
            SigilResolve();
        }

        // VFX redesign (2026-12-09)
        readonly List<Enemy> sigilFoes = new();
        internal float LastSigilRelease { get; private set; } = -1f;

        void SigilResolve()
        {
            LastSigilRelease = Time.time;
            RuneHooks.SigilRelease(this, aim);
            string sigil = CarriedSigil;
            float boneDamage = BaseDamage * 4f;
            PlaySigil(sigil, transform, body ? body.rightHand : null, aim, (centre, radius, _, _) =>
            {
                switch (sigil)
                {
                    case "frost":
                        FxPool.WithoutFrostImpact(() => Skills.Area(centre, radius, BaseDamage * 3f, centre, null, chill: 4));
                        break;
                    case "hex":
                        VerdictHit(centre);
                        break;
                    case "blood":
                        SigilHitEffects(centre, radius, "bleed_drip", int.MaxValue);
                        Skills.Area(centre, radius, BaseDamage * 3f, centre, null, knock: 1.5f, bleed: BaseDamage * 2f);
                        float before = Hp;
                        Heal(HpMax * .20f, shakeOnWardBurst: true);
                        if (Hp > before) FxPool.PlayRedesignedSigil("blood_return", centre, transform);
                        break;
                    case "iron":
                        Skills.Area(centre, radius, BaseDamage * 5f, centre, null, stagger: true, knock: 3f);
                        break;
                    default:
                        SigilHitEffects(centre, radius, "bone_chips", 10);
                        int hit = Skills.Area(centre, radius, boneDamage, centre, null, stagger: true, knock: 2f);
                        Battle.ReportDamage("Lord's Sigil", boneDamage * hit);
                        break;
                }
            });
        }

        // Hero and Lord share the authored release, sounds, radii and pulse times.
        internal static void PlaySigil(string sigil, Transform caster, Transform hand, Vector3 aim,
            System.Action<Vector3, float, float, bool> onPulse, bool spatialSound = false)
        {
            Vector3 origin = caster.position;
            if (sigil is not ("frost" or "hex" or "blood" or "iron")) sigil = "bone";
            GMAudio.Play("sigil." + sigil, spatialSound ? origin : default);
            if (sigil == "iron")
            {
                FxPool.Play("iron_cast", origin + Vector3.up * 1.3f, Quaternion.LookRotation(aim), 1f, 1.5f);
                FxPool.Play("burst_iron", origin + Vector3.up * .5f, Quaternion.identity, 3f, 1.8f);
                FxPool.Play("crack", origin, Quaternion.LookRotation(aim), 2.2f, 2f);
            }
            else FxPool.PlayRedesignedSigil("lord_" + sigil, origin, caster, sigil == "hex" ? hand : null);

            int count = sigil == "bone" ? 4 : sigil == "frost" ? 3 : 1;
            int remaining = count;
            for (int i = 0; i < count; i++)
            {
                float radius = sigil switch { "bone" => 3f + 2f * i, "frost" => 4f + 2f * i, "hex" => 8f, _ => 7f };
                float inner = i == 0 ? 0f : radius - 2f;
                bool last = i == count - 1;
                float delay = count == 1 ? .15f : .10f + i * (sigil == "bone" ? .35f : .30f);
                Battle.After(delay, () =>
                {
                    Vector3 centre = caster ? caster.position : origin;
                    GMAudio.Play(sigil == "bone" ? "sigil.bone.pulse" : sigil == "frost" ? "sigil.frost.nova" : "sigil.area", centre);
                    onPulse(centre, radius, inner, --remaining == 0);
                    if (sigil == "bone") CameraRig.Shake(last ? 2 : 1, centre, 40f);
                });
            }
            if (sigil != "bone") CameraRig.Shake(sigil == "iron" ? 3 : 2, origin, 40f);
        }

        void VerdictHit(Vector3 centre)
        {
            const float radius = 8f;
            if (!Horde.I) return;
            Horde.I.Query(centre, radius * Stats.Area, sigilFoes);
            sigilFoes.Sort((a, b) => (a.Pos - centre).sqrMagnitude.CompareTo((b.Pos - centre).sqrMagnitude));
            Skills.Area(centre, radius, BaseDamage * 3.5f, centre, null, stagger: true, knock: 1.5f, curse: 10f);
            for (int i = 0; i < sigilFoes.Count; i++)
            {
                var foe = sigilFoes[i];
                if (i < 14)
                    FxPool.PlayRedesignedSigil("verdict_gravelight", foe.Pos, foe.transform,
                        scale: (foe.model?.height ?? 1.9f) * foe.kind.scale / 1.9f);
                if (foe.Alive && foe.Cursed) FxPool.HandOffVerdictMark(foe);
            }
            sigilFoes.Clear();
        }

        void SigilHitEffects(Vector3 centre, float radius, string effect, int limit)
        {
            if (!Horde.I) return;
            Horde.I.Query(centre, radius * Stats.Area, sigilFoes);
            if (limit != int.MaxValue)
                sigilFoes.Sort((a, b) => (a.Pos - centre).sqrMagnitude.CompareTo((b.Pos - centre).sqrMagnitude));
            for (int i = 0; i < Mathf.Min(limit, sigilFoes.Count); i++)
            {
                var foe = sigilFoes[i];
                FxPool.Play(effect, effect == "bone_chips" ? foe.Pos + Vector3.up : foe.Pos,
                    effect == "bone_chips" ? .65f : 1f, .55f);
            }
            sigilFoes.Clear();
        }

        static Vector3 Flat(Vector3 v, Vector3 fallback) { v.y = 0; return v.sqrMagnitude > 1e-4f ? v.normalized : fallback; }

        void Free(float dt)
        {
            FreeMovement(dt);
            // round 36 (owner note 3): movement recovers early; a held dodge alone still waits for the full roll.
            if (intent.dodge && Time.time < dodgeAgainAt && !(intent.attack || intent.heavy || AnySkill())) return;
            TryStartAction();
        }

        void FreeMovement(float dt)
        {
            Vector3 mv = intent.move;
            Vector3 vel = mv * FreeSpeed;
            if (dt > 0f) Move(dt, vel);
            // just after an attack or a cast (or locked on) the hero keeps facing its aim and strafes / back-pedals
            bool holdAim = faceAim || LockTarget || Time.time < combatFaceUntil && !AutoAimOn;   // auto-aim: face the way you run
            if (holdAim) Turn(aim, 12f, dt);
            else if (mv.sqrMagnitude > 0.01f) Turn(mv, 14f, dt);
            Vector3 local = mv.sqrMagnitude > 0.01f ? transform.InverseTransformDirection(mv) : Vector3.forward;
            smoothLocal = Vector3.Slerp(smoothLocal, local.sqrMagnitude > 0.01f ? local.normalized : Vector3.forward, 1 - Mathf.Exp(-10f * dt));
            anim.MoveDir(smoothLocal);
            anim.Move(vel.magnitude);
        }

        /// From Free (or a cancel window) start whatever the intent asks for. Dodge beats everything.
        bool TryStartAction()
        {
            if (intent.dodge && Dodges > 0 && !(Battle.Build?.HasKeystone("unmoved") ?? false)) { StartDodge(); return true; }
            if (TryStartTechnique())
            {
                if (intent.attack || intent.heavy) SandboxCastTrace.Skip("weapon", "Casting " + castSkill.def.name);
                return true;
            }
            if (HeroKit.Current.ranged) return TryStartBolt();
            for (int i = 0; i < 6; i++)
                if (intent.skill[i] && Battle.Build != null && i < Battle.Build.skills.Count)
                {
                    var s = Battle.Build.skills[i];
                    if (s.cd <= 0 && !Abilities.LaneOwns(s.def.id)) { StartCast(s); return true; }
                }
            if (UseTypes)
            {
                var k = Weapons.Kind;
                if (intent.heavy) { StartMove(State.Heavy, k.heavy); return true; }
                if (intent.attack) { combo = state == State.Attack ? combo % 3 + 1 : 1; StartMove(State.Attack, k.combo[combo - 1]); return true; }
                return false;
            }
            curMove = null;
            if (intent.heavy) { StartAttack(State.Heavy, HeavyClip, LegacyAnim ? 0.40f : 0.36f); return true; }
            if (intent.attack) { combo = state == State.Attack ? combo % 3 + 1 : 1; StartAttack(State.Attack, AtkKey(combo), LegacyAnim ? (combo == 3 ? 0.26f : 0.2f) : (combo == 3 ? 0.32f : 0.26f)); return true; }
            return false;
        }

        /// Round 20: a weapon type's move. Its clip (or the sword's if missing) with the type's swing time; long full
        /// takes start part-way into the wind-up so the hit still lands on time without playing faster than 1.8x.
        void StartMove(State st, WeaponMove m)
        {
            curMove = m;
            string key = Library.Clip(m.clip) != null ? m.clip : st == State.Heavy ? HeavyKey : ComboKeys[Mathf.Clamp(combo - 1, 0, 2)];
            float baseT = st == State.Heavy ? 0.36f : m.name == "finisher" ? 0.32f : 0.26f;
            StartAttack(st, key, m.hitAfter, m.hitAfter / baseT);
#if GM_DEBUG
            if (state == st && AutoPilot.I) AutoPilot.I.ObserveSwingStart(m.name, key);
#endif
        }

        /// Plays a combined clip so the hit frame lands `hitAfter` seconds from now; afterwards plays a little faster.
        /// slow (round 20): the weapon type's swing time (1 = round 19); the recovery is slowed by the same share.
        bool pressingOn;   // 17 Dec: the last weapon swing killed (Pressing On)
        bool StartAttack(State st, string key, float hitAfter, float slow = 0f, float contact = -1f, float from = 0f)
        {
            SigilCut();   // round 31: a new action before the Sigil's blow
            var c = Library.Clip(key);
            if (c == null || !c.clip)
            {
                SandboxCastTrace.Skip(st == State.Cast ? castSkill?.def.id : "weapon", "Weapon has no clip",
                    contact >= 0f ? "StartAttack " + key : null);
                state = State.Free; return false;
            }
            if (slow <= 0f) curMove = null;   // casts, the Sigil and round-19 swings resolve the old way
            state = st; stateT = 0; fired = false; buffered = false; curClip = c;
            swingWhooshPlayed = false;
            float hit = c.hit > 0 ? c.hit : c.clip.length * 0.35f;
            if (slow > 0f && curMove != null && curMove.hitAt > 0f) hit = Mathf.Min(curMove.hitAt, c.clip.length - 0.05f);   // round 24
            if (contact >= 0f) hit = Mathf.Clamp(contact, .01f, c.clip.length - .01f);
            float sp = hit / hitAfter, start = 0f;
            if ((slow > 0f || contact >= 0f) && sp > 1.8f) { start = hit - hitAfter * 1.8f; sp = 1.8f; }   // trim the long wind-up of a full take
            if (contact >= 0f && from > start) { start = Mathf.Min(from, hit - .05f); sp = (hit - start) / hitAfter; }   // step 8: skip a guard pose (t_pommel)
            float aspd = st == State.Attack || st == State.Heavy ? Stats.AttackSpeed : 1f;   // Blood points (and War Cry, through Stats)
            // 17 Dec, Pressing On: the swing after a kill runs faster (one swing, then it is spent)
            if (st == State.Attack || st == State.Heavy) { if (pressingOn) aspd *= Stats.PressingOnSpeed; pressingOn = false; }
            preSpeed = Mathf.Clamp(sp, 0.5f, 1.8f) * aspd;
            combatFaceUntil = Time.time + 1.2f;
            postSpeed = (st == State.Heavy ? 1.0f : 1.15f) * aspd / (slow > 0f ? Mathf.Max(0.8f, slow) : 1f);
            // round 24 (owner: "2h sword animations are very jerky"): the even swing (WeaponMove.pre > 0). Measured before:
            // the greatsword's full takes started part-way into a fast wind-up at 1.8x and dropped to 0.7x on the hit frame
            // (a 2.5x step), and the next swing cut in 0.06 s after the hit with a 0.07 s fade. Now: a set start and speed,
            // an eased change after the hit, and the follow-through plays out before the next swing.
            even = slow > 0f && curMove != null && curMove.pre > 0f ? curMove : null;
            if (even != null)
            {
                start = Mathf.Clamp(even.start, 0f, Mathf.Max(0f, hit - 0.05f));
                preSpeed = even.pre * aspd; postSpeed = even.post * aspd;
            }
            curHitAt = hit;
            bool wasActing = anim.InAction;
            atkStart = Time.time; atkChained = wasActing && (st == State.Attack || st == State.Heavy);
            float fadeIn = even != null && wasActing ? even.chainFade : st == State.Attack && combo > 1 ? ChainFade : 0.1f;
            if (contact >= 0f && techniqueTake?.more.Length > 0) postSpeed = preSpeed;
            if (st == State.Cast && techniqueTake != null) fadeIn = .12f;
            anim.Play(c.clip, fadeIn, preSpeed, start);
#if GM_SANDBOX
            if (st == State.Attack || st == State.Heavy)
                SandboxCastTrace.FxTiming(MoveTraceId, "cast_start", c.key, start, hit, preSpeed);
#endif
            bool plants = contact >= 0f && PlantingCast;   // step 8: Bonebreaker and Rime Stomp plant the feet
            bool mv = MoveWhileActing && intent.move.sqrMagnitude > 0.04f && !plants;
            anim.SetSplit(mv ? 1f : 0f, now: !wasActing || plants);   // from locomotion: no full-body frames that slide the feet
            if (!mv) anim.Move(0);
            // round 21 (owner: "while moving are extremely jerky"): the instant turn to the aim at the start of every swing
            // snapped the whole body round; with AimTurn > 0 the body turns fast instead (Acting, before the hit frame)
            if (AimTurn <= 0f || st == State.Cast) SnapAim();
            if (st == State.Attack)
            {
                techniqueBladeFx ??= new TechniqueBladeFx();
                techniqueBladeFx.Begin(this);
#if GM_SANDBOX
                SandboxArena.Current?.RecordCleaveWindup(c.key, start, hit, preSpeed);
#endif
            }
            return true;
        }

        void StartCast(OwnedSkill s)
        {
            var b = Battle.Build;
            float cd = b.Cooldown(s);
            s.cd = cd; s.lastCdTotal = Mathf.Max(0.01f, cd);
            if (b.HasKeystone("bloodprice")) { float cost = HpMax * 0.03f; Hp = Mathf.Max(1f, Hp - cost); }
            castSkill = s; castAim = aim;
            string legacy = s.def.form switch
            {
                Form.Strike => s.def.id == "harvest" ? "h_spin" : s.def.id == "spikes" ? "h_stab" : "h_cleave",
                Form.Projectile => "h_thrust",
                Form.Zone => "h_stab",
                _ => "h_ward",
            };
            // round 6: Kevin spellcasting with the LEFT hand (the _L clips), so the sword stays in the right hand; Strike
            // skills are Kevin two-handed sword attacks. Each effect still spawns on the clip's cast/hit frame.
            string key = LegacyAnim ? legacy : s.def.form switch
            {
                Form.Strike => s.def.id == "harvest" ? "k_st_harvest" : s.def.id == "spikes" ? "k_st_spikes" : "k_st_cleave",
                Form.Projectile => "k_c_direct",
                Form.Zone => s.def.id == "hoarfrost" ? "k_c_ground" : "k_c_call",
                _ => "k_c_ward",
            };
            if (Library.Clip(key) == null) key = legacy;
            castOpenHand = !LegacyAnim && s.def.form != Form.Strike;
            float hitAfter = LegacyAnim ? (s.def.form == Form.Strike ? 0.32f : s.def.form == Form.Ward ? 0.15f : 0.2f)
                : s.def.form switch { Form.Strike => 0.34f, Form.Projectile => 0.22f, Form.Zone => 0.3f, _ => 0.12f };
            StartAttack(State.Cast, key, hitAfter);
        }

        static readonly Color SlashSteel = new(0.85f, 0.82f, 0.72f, 1f), SlashGold = new(1f, 0.72f, 0.3f, 1f);

        void SnapAim() { if (aim.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(aim); }

        void Acting(float dt)
        {
            float t = anim.InAction ? anim.Time : 999f;
            if (TechniqueCast && !fired && t < curHitAt && AutoPilotStep8Knight.RollRequested(castSkill)) intent.dodge = true;
            // Follow the blade shortly before contact, including on a miss. The Sigil has its own charge.
            if (!fired && !swingWhooshPlayed && !sigilPending && (state == State.Attack || state == State.Heavy)
                && t >= curHitAt - 0.09f * preSpeed)
            {
                swingWhooshPlayed = true;
                GMAudio.Play(HeavySwingSound ? "swing.heavy" : "swing");
            }
            bool past = t >= curHitAt;
            bool leaping = TechniqueCast && castSkill.def.id == "headsmansleap" && !fired;
            if (leaping && !AdvanceLeap(past)) return;
            if (TechniqueCast) aim = castAim;
            if (!fired && past && !FlurryCast)
                ResolveActionContact(t);
            // round 15 (owner: "if i try to move while attacking i'm blocked"): with auto-attack, move input always moves.
            // The legs run (directional locomotion) and the swing plays on the upper body; the blow still lands.
            if (MoveWhileActing && intent.move.sqrMagnitude > 0.04f && !TechniquePlanted)
            {
                Vector3 mv = intent.move;
                float share = UseTypes && state != State.Cast ? Weapons.Kind.moveWhileSwinging : 0.92f;   // round 20: sword full speed, greatsword 80%
                Vector3 vel = mv * moveSpeed * Stats.MoveSpeed * share * (Time.time < speedBuffUntil ? 1.3f : 1f) * FloorZone.HeroSpeed(transform.position);
                if (!leaping) Move(dt, vel);
                Vector3 local = transform.InverseTransformDirection(mv);
                smoothLocal = Vector3.Slerp(smoothLocal, local.sqrMagnitude > 0.01f ? local.normalized : Vector3.forward, 1 - Mathf.Exp(-10f * dt));
                anim.MoveDir(smoothLocal); anim.Move(vel.magnitude);
                anim.SetSplit(1f);
            }
            // small forward drive into the swing unless someone is already in reach
            else if (!fired && state != State.Cast)
            {
                anim.SetSplit(0f); anim.Move(0f);
                bool close = Horde.I && Horde.I.Nearest(transform.position + transform.forward * 0.9f, 1.1f);
                Move(dt, close || AutoPilot.StoreFormationActive ? Vector3.zero : transform.forward * (state == State.Heavy ? 2.2f : 1.6f));
            }
            else { anim.SetSplit(0f); anim.Move(0f); if (!leaping) Move(dt, Vector3.zero); }
            if (!fired) Turn(aim, AimTurn > 0f && state != State.Cast ? AimTurn : 10f, dt);
            else if (MoveWhileActing) Turn(aim, 8f, dt);

            // buffer inputs during the swing; dodge cancels at any time
            if (intent.attack || intent.heavy || AnySkill()) buffered = true;
            // owner (round 8b): free abort. Dodge cancels any action at any moment; a Strike skill dodged before its hit
            // frame loses the blow and keeps its cooldown spent
            if (intent.dodge && Dodges > 0 && !(Battle.Build?.HasKeystone("unmoved") ?? false)) { StartDodge(); return; }

            float contactEase = ContactEase;
            if (fired && contactEase > 0f)
                anim.SetSpeed(Mathf.Lerp(preSpeed, postSpeed, Mathf.Clamp01((Time.time - firedAt) / contactEase)));
            float cancelAt = curHitAt + (even != null && even.follow >= 0f ? even.follow : state == State.Heavy ? 0.16f : ChainCancel);
            FollowFlurry();
            if (FlurryCast) cancelAt = Mathf.Max(cancelAt, techniqueTake.more[techniqueTake.more.Length - 1] + .095f);
#if GM_SANDBOX
            if (queuedTechnique != null && (HoldTechniquePose || t < cancelAt)) TraceQueueWait();
#endif
            if (HoldTechniquePose) return;
            if (t >= cancelAt)
            {
                if (queuedTechnique != null || buffered || intent.attack || intent.heavy || AnySkill())
                {
                    if (TryStartAction()) return;
                }
            }
            // Moving out of the swing follows the same timing even during a visual contact hold.
            if (intent.move.sqrMagnitude > 0.04f && ContactMovementTime(t) >= Mathf.Max(cancelAt, curHitAt + 0.18f))
            { ToFree(0.18f); return; }
            if (!anim.InAction || t >= curClip.clip.length - 0.02f) ToFree(0.15f);
        }

        float ContactEase
        {
            get
            {
                if (TechniqueCast && (!FlurryCast || nextFlurryTrace > techniqueTake.more.Length)) return .14f;
                return even?.ease ?? 0f;
            }
        }

        void ResolveActionContact(float sourceTime)
        {
            fired = true;
            firedAt = Time.time;
            anim.SetSpeed(ContactEase > 0f ? preSpeed : postSpeed);
            bool weapon = !sigilPending && (state == State.Attack || state == State.Heavy);
            bool countWeapon = AutoPilotStep8Knight.MeasureWeapon && weapon;
            float before = countWeapon ? AutoPilotStep8Knight.WeaponLedger : 0;
#if GM_SANDBOX
            if (SandboxArena.Current && SandboxArena.Current.KnightPathsInteractive)
                SandboxArena.Current.ForkPlayContact(weapon ? Battle.Build.attack : castSkill);
            if (weapon)
                SandboxCastTrace.FxTiming(MoveTraceId, "contact", curClip.key, sourceTime, curHitAt, anim.Speed);
#endif
            Resolve();
            if (countWeapon) AutoPilotStep8Knight.WeaponHit(before);
        }

        bool AnySkill() { for (int i = 0; i < 6; i++) if (intent.skill[i]) return true; return false; }

        void ToFree(float fade)
        {
#if GM_SANDBOX
            SandboxArena.Current?.RecordAnimEnd(this);
#endif
            state = State.Free; stateT = 0; anim.Stop(fade);
        }

        void Resolve()
        {
            if (sigilPending) { sigilPending = false; SigilResolve(); return; }
            Vector3 o = transform.position;
            if (state == State.Cast)
            {
                // Lane casts set castSkill and castAim when starting their clip.
                if (castSkill != null && Techniques.Owns(castSkill.def.id))
                {
                    AutomaticSkillTick = true;
                    try { Techniques.Resolve(this, castSkill, o, castAim); }
                    finally { AutomaticSkillTick = false; }
                    return;
                }
                // round 7: a Sigil cast flash at the off (left) hand on the cast frame
                if (!LegacyAnim && castSkill != null && castSkill.def.form != Form.Strike && body && body.animator)
                {
                    string ck = castSkill.def.id switch { "lance" => "lance_cast", "witchmark" => "hex_cast", "gravecircle" => "hex_cast", "hoarfrost" => "frost_cast",
                        "shards" => "bone_cast", "bulwark" => "iron_cast", "aegis" => "blood_cast", _ => null };
                    var lh = body.animator.GetBoneTransform(HumanBodyBones.LeftHand);
                    if (ck != null && lh) FxPool.Play(ck, lh.position, Quaternion.LookRotation(castAim.sqrMagnitude > 0.01f ? castAim : transform.forward), 1f, 1.5f);
                }
                Skills.Cast(this, castSkill, o, castAim); return;
            }
            SandboxCastTrace.Cast("weapon");
            if (UseTypes && curMove != null) { ResolveTyped(o); return; }
            bool heavy = state == State.Heavy, finisher = combo == 3;
            float dmg = BaseDamage * Stats.SwingDamage * (heavy ? 2.4f : finisher ? 1.6f * Stats.FinisherDamage : 1f);
            // round 19 (the start cut): reach 2.3 / 2.6 / 2.9 m and 2 / 3 / 4 foes, plus gear; -oldstart keeps round 18's sword
            float range = Stats.SwingReach(finisher, heavy), arc = heavy ? 170f : finisher ? 180f : 130f;
            int maxHits = Stats.FoesPerSwing(finisher, heavy);
            float bleed = 0f;
            if (oathSwings > 0) { oathSwings--; maxHits = 0; dmg *= 2f; }                                                   // Oathbreaker
            if (heavy && Gear.Relic("champions_greatblade") >= 0) { maxHits = 0; dmg *= 1f + Gear.Sig("champions_greatblade") * 0.01f; }   // Champion's Greatblade
            if (ironoathReady) { ironoathReady = false; dmg *= 1f + Gear.Sig("ironoath_bulwark") * 0.01f; }                // Ironoath Bulwark
            if (finisher && Gear.Relic("margraves_gauntlets") >= 0) bleed = dmg * Gear.Sig("margraves_gauntlets") * 0.01f;  // Margrave's Gauntlets
            int setupSwing = Setups.BeginSwing();   // A3: the blow a Hex setup's second stroke repeats
            Skills.WeaponBlow = true;   // round 29: the weapon's blow is an ordinary hit for the flinch rules
            int n = Skills.Arc(o, aim, range, arc, dmg, null, heavy, heavy ? 1.8f : finisher ? 1.2f : 0.5f, bleed, maxHits: maxHits);
            Skills.WeaponBlow = false;
            if (Setups.EndBlow())   // A3 (Hex): a critical hit calls the second stroke, same place and shape, 0.35 s later
                Setups.CallStroke(this, setupSwing, new Setups.Stroke { origin = o, aim = aim, reach = range, arc = arc, damage = dmg, knock = Setups.StrokeKnock, maxHits = maxHits });
            SwingStats(n, Skills.LastArcKills);
            pressingOn = Skills.LastArcKills > 0;
            bool heavySwing = state == State.Attack && CountWeaponSwing();   // A2 (D1): before OnSwing reads the count
            Vector3 fxAt = o + Vector3.up * 1.1f + aim * 1.1f;
            if (LegacyAnim)
            {
                float roll = heavy ? 100f : combo == 1 ? -25f : combo == 2 ? 200f : 160f;
                FxPool.Play(heavy || finisher ? "slash_big" : "slash", fxAt, Quaternion.LookRotation(aim) * Quaternion.Euler(0, 0, roll), heavy ? 1.1f : 0.9f, 0.8f);
            }
            else
            {
                // Hovl slash arcs, rolled to the swing measured on the clip's hit frame; the finisher and heavy get the big arc
                float roll = curClip != null ? curClip.slashRoll : 0f;
                bool big = heavy || finisher;
                // one steel arc family (Sword Slash 10); the finisher and heavy are the same arc, larger and longer.
                // (Sword Slash 7 was tried for the finisher: its magenta gradient ignores tint and read candy.)
                // round 5b (owner: "a bit over the top"): about 10% down. Scale 0.85 to 0.765, big 1.3 to 1.17 and 0.9 s to 0.8 s;
                // brightness and opacity -10% come from FxPool.Dim
                bool cleave = state == State.Attack && Abilities.OnSwing(this, o, aim);
                if (!cleave || !Abilities.On)
                    FxPool.Play("k_slash", o + Vector3.up * 1.05f + aim * 0.5f, Quaternion.LookRotation(aim) * Quaternion.Euler(0, 0, roll), big ? 1.17f : 0.765f, big ? 0.8f : 0.7f, big ? SlashGold : SlashSteel);
            }
            if (n > 0)
            {
                if (!CameraRig.ReduceMotion) anim.HitStop(heavy ? 0.06f : 0.035f);
                ultimate01 = Mathf.Min(1f, ultimate01 + 0.006f * n);
                if (heavy) CameraRig.ShakeAttack(1, o + aim * 2f, LegacyAnim ? 1f : 0.9f, aim);
            }
            if (heavySwing && n > 0) Setups.HeavySwingHit(this, n);   // A2 seam: A4 grows a bone here
        }

        static float TypedSwingReach(WeaponMove move, Library.ClipEntry clip) => Weapons.Reach(move) +
            (move.shape == HitShape.Arc && clip != null && clip.stab ? .4f : 0f);

        /// Round 20 (brief r19_weapon_types): one swing of the worn weapon's type. The shape drawn equals the shape
        /// resolved (WeaponFx.Swing gets the true reach, arc, line and ring).
        void ResolveTyped(Vector3 o)
        {
            var k = Weapons.Kind; var m = curMove;
            bool heavy = state == State.Heavy, finisher = m.name == "finisher";
            float dmg = BaseDamage * Stats.SwingDamage * m.dmg * (finisher ? Stats.FinisherDamage : 1f);
            int maxHits = Weapons.Foes(m);
            float reach = TypedSwingReach(m, curClip), arc = Weapons.ArcOf(m);
            float bleed = 0f;
            if (oathSwings > 0) { oathSwings--; maxHits = 0; dmg *= 2f; }                                                   // Oathbreaker
            if (heavy && Gear.Relic("champions_greatblade") >= 0) { maxHits = 0; dmg *= 1f + Gear.Sig("champions_greatblade") * 0.01f; }   // Champion's Greatblade
            if (ironoathReady) { ironoathReady = false; dmg *= 1f + Gear.Sig("ironoath_bulwark") * 0.01f; }                // Ironoath Bulwark
            if (finisher && Gear.Relic("margraves_gauntlets") >= 0) bleed = dmg * Gear.Sig("margraves_gauntlets") * 0.01f;  // Margrave's Gauntlets

            Skills.SwingType = k.type; Skills.SwingMove = m.name;
            Skills.ExtraCrit = k.crit; Skills.WeaponBleed = k.bleed; Skills.StaggerSec = k.stagger; Skills.StaggerTaken = k.staggerTaken; Skills.FirstFoe = m.firstFoe;
            Skills.FoeFreeze = 0f;   // the mace's foe freeze is applied with the delayed impact below
            float before = WardenHp();
            // round 21 (owner: "a stab with a slash effect"): the shape follows the clip. A clip measured as a stab on its hit
            // frame resolves and draws as a thrust (a line), whatever the move's table shape; the arc's direction is the
            // way the blade really travels
            var shape = m.shape; float width = m.width;
            if (curClip != null && curClip.stab && shape == HitShape.Arc) { shape = HitShape.Line; width = 1.2f; }
            int dir = shape == HitShape.Arc && curClip != null && Mathf.Abs(curClip.sideways) > 0.15f ? (curClip.sideways > 0 ? 1 : -1) : 0;
            LastSwing = $"{k.name} {m.name}: clip {curClip?.key}, {(shape == HitShape.Line ? $"thrust {reach:0.0} m" : $"arc {arc:0} deg {(dir < 0 ? "to the left" : dir > 0 ? "to the right" : "")}")}";
            int setupSwing = Setups.BeginSwing();   // A3: the blow a Hex setup's second stroke repeats
            Skills.WeaponBlow = true;   // round 29: the weapon's blow (and the mace's ring below) is an ordinary hit
            int n = shape == HitShape.Line
                ? Skills.Line(o, aim, reach, width, dmg, m.knock, bleed, maxHits)
                : Skills.Arc(o, aim, reach, arc, dmg, null, heavy, m.knock, bleed, maxHits: maxHits);
            int kills = Skills.LastArcKills; bool crit = Skills.LastArcCrit;
            Vector3 ringAt = Vector3.zero; float ringR = 0f;
            if (m.ring > 0f)
            {
                // the mace lands about a pace ahead; the ring runs out from there to every foe in it, no limit
                ringAt = o + aim * Mathf.Min(1.3f, reach * 0.55f); ringAt.y = Horde.GroundY(ringAt, o.y);
                ringR = m.ring * Stats.Area;
                var struck = new List<Enemy>(Skills.Struck);
                n += Skills.Ring(ringAt, m.ring, dmg * m.ringDmg, ringAt, struck, heavy ? 0.8f : k.stagger, heavy ? 1.8f : 1.2f);   // the ring shoves outward
            }
            Skills.WeaponBlow = false;
            // A3 (Hex): a critical hit of the swing (or its ring) calls the second stroke: the swing's own shape, frozen
            // origin and aim, the same foe count, 0.35 s later. It never re-enters this resolve.
            if (Setups.EndBlow())
                Setups.CallStroke(this, setupSwing, new Setups.Stroke
                {
                    origin = o, aim = aim, line = shape == HitShape.Line, reach = reach, arc = arc, width = width, damage = dmg,
                    knock = Setups.StrokeKnock, maxHits = maxHits, type = k.type, move = m.name, extraCrit = k.crit,
                });
            Skills.ClearSwing();
            SwingStats(n, kills);
            pressingOn = kills > 0;
            bool heavySwing = state == State.Attack && CountWeaponSwing();   // A2 (D1): before OnSwing reads the count
            TypeSwings++; TypeFoes += n; TypeKills += kills;
            WardenSwingDmg += Mathf.Max(0f, before - WardenHp());

            // the effect: the VFX lane draws the true shape; Core's round-19 arc is the fallback
            var call = new SwingCall
            {
                type = k.type, move = m.name, origin = o, aim = aim, shape = shape, reach = reach * Stats.Area, arc = shape == HitShape.Line ? 0f : arc,
                width = width, dir = dir, ringAt = ringAt, ring = ringR, roll = curClip != null ? curClip.slashRoll : 0f,
                rarity = Weapons.Rarity, domain = Weapons.Domain, hits = n, hero = transform,
            };
            // Cleave enlarges this swing's trail. Preserve the weapon's own victims for its delayed hit-stop.
            Vector3 impactAim = aim;
            var maceVictims = k.type == WeaponType.Mace && n > 0 && m.hitStop > 0f ? new List<Enemy>(Skills.Struck) : null;
            bool cleave = state == State.Attack && Abilities.OnSwing(this, o, aim);   // Cleave rides the combo
            if (heavySwing && n > 0) Setups.HeavySwingHit(this, n);   // A2 seam: A4 grows a bone here (after the cleave)
            bool drewSwing = cleave && (Abilities.On || HeroKit.Current == HeroKit.Knight && KnightFx.IsOwned("cleave.primary")) || (WeaponFx.Swing?.Invoke(call) ?? false);
            if (!drewSwing) SwingFallback(call, heavy || finisher);
#if GM_SANDBOX
            if (!cleave)
                SandboxCastTrace.FxTiming(MoveTraceId, "weapon_fx", curClip.key, anim.Time, curHitAt, anim.Speed);
#endif
#if GM_DEBUG
            if (AutoPilot.I) AutoPilot.I.ObserveSwingHit(call, drewSwing, cleave);
#endif

            if (n > 0)
            {
                ultimate01 = Mathf.Min(1f, ultimate01 + 0.006f * n);
                if (k.foeFreeze)
                {
                    // the mace (VFX, "Mace polish"): the drawn blow reaches the ground 0.07 s after the hit frame, so the
                    // freeze (hero and struck foes) and the shake land on the ground blow, not on the swing
                    Battle.After(0.07f, () =>
                    {
                        if (!CameraRig.ReduceMotion)
                        {
                            if (anim != null) anim.HitStop(m.hitStop);
                            if (maceVictims != null)
                                foreach (var e in maceVictims) if (e && e.Alive && e.anim) e.anim.HitStop(m.hitStop + 0.03f);
                        }
                        if (!cleave && m.shake > 0) CameraRig.ShakeAttack(m.shake, o + impactAim * 2f, m.shakeAmt * 0.9f, impactAim, slam: m.shake == 3);
                    });
                }
                else
                {
                    if (!CameraRig.ReduceMotion) anim.HitStop(m.hitStop + (crit && k.type == WeaponType.Sword ? 0.02f : 0f));
                    if (!cleave && m.shake > 0) CameraRig.ShakeAttack(m.shake, o + aim * 2f, m.shakeAmt * 0.9f, aim);
                    else if (!cleave && k.shakeOnThree > 0f && n >= 3) CameraRig.ShakeAttack(1, o + aim * 2f, k.shakeOnThree, aim);
                }
            }
        }

        public static string LastSwing = "";   // round 21: what the last swing played and drew (clips, autotest)

        // round 21 (owner: "the attack animation are very jerky ... while moving are extremely jerky"): the sword hand's
        // path in the hero's own space while a swing plays, sampled after the animator every frame. Jerk shows as
        // acceleration spikes (m/s2) and as jumps of more than 0.2 m in one frame. Autotests and clip runs only.
        public static readonly List<float> HandAccStand = new(), HandAccMove = new();
        public static int HandJumps, HandJumpsBlend, BlendFrames, SwingFrames;
        float atkStart; bool atkChained;
        // round 21 tuning hooks (A/B in autotests): the cross-fade from one combo swing into the next, and how long after
        // the hit frame (clip seconds) the next swing may start
        public static float ChainFade = ArgF("-chainfade", 0.07f), ChainCancel = ArgF("-chaincancel", 0.06f), AimTurn = ArgF("-aimturn", 18f);   // round 21: 18 rad/s turn before the hit (0 = the old instant snap)
        public static readonly List<float> HandAccWorld = new();
        Vector3 wPrev, wPrevV;
        static float ArgF(string n, float d)
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, n);
            return i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : d;
        }
        Vector3 mPrev, mPrevV; int mHave;
        static readonly bool measureMotion = AutoPilot.Requested() || ClipCapture.Requested();
        void LateUpdate()
        {
            TickBladeEffects();
            // review R2 (2026-12-09): Follow the combat timer on the staff's temporary glow.
            if (body) body.UpdateDraughtStaffGlow(this);
            if (!measureMotion || !body || !body.rightHand) return;
            float dt = Time.deltaTime;
            if (dt <= 0f || !(state == State.Attack || state == State.Heavy)) { mHave = 0; return; }
            var p = transform.InverseTransformPoint(body.rightHand.position);
            var wp = body.rightHand.position - transform.position;   // world orientation: the body's own turn counts (what the eye sees)
            if (mHave >= 1)
            {
                var wv = (wp - wPrev) / dt;
                if (mHave >= 2) HandAccWorld.Add((wv - wPrevV).magnitude / dt);
                wPrevV = wv;
            }
            wPrev = wp;
            if (mHave >= 1)
            {
                var v = (p - mPrev) / dt;
                bool blend = atkChained && Time.time - atkStart < ChainFade + 0.05f;
                SwingFrames++; if (blend) BlendFrames++;
                if ((p - mPrev).magnitude > 0.2f) { HandJumps++; if (blend) HandJumpsBlend++; }
                if (mHave >= 2) (intent.move.sqrMagnitude > 0.04f ? HandAccMove : HandAccStand).Add((v - mPrevV).magnitude / dt);
                mPrevV = v;
            }
            mPrev = p; mHave = Mathf.Min(mHave + 1, 2);
        }
        public static string MotionLine()
        {
            string Q(List<float> l)
            {
                if (l.Count < 10) return "no samples";
                var a = new List<float>(l); a.Sort();
                return $"accel p50 {a[a.Count / 2]:0} / p95 {a[(int)(a.Count * 0.95f)]:0} / p99 {a[(int)(a.Count * 0.99f)]:0} m/s2 over {a.Count} frames";
            }
            return $"sword hand while swinging, in the body's space standing: {Q(HandAccStand)}; moving: {Q(HandAccMove)}; as the eye sees it (the body's turns included): {Q(HandAccWorld)}; jumps over 0.2 m in a frame: {HandJumps} of {SwingFrames} frames ({(SwingFrames > 0 ? 100f * HandJumps / SwingFrames : 0):0}%), of them in the cross-fade into the next swing {HandJumpsBlend} (cross-fade frames {BlendFrames}); chain fade {ChainFade:0.00} s, cancel {ChainCancel:0.00} s, aim turn {(AimTurn > 0 ? AimTurn.ToString("0") : "snap")}";
        }
        public static void ResetMotion() { HandAccStand.Clear(); HandAccMove.Clear(); HandAccWorld.Clear(); HandJumps = HandJumpsBlend = BlendFrames = SwingFrames = 0; }

        static float WardenHp()
        {
            float hp = 0f;
            foreach (var e in Enemy.All) if (e && e.Alive && e.kind != null && e.kind.warden) hp += e.hp;
            return hp;
        }

        /// Round-19 effects drawn to the new shapes until the VFX lane's per-type effects land. Gold is the Lordly and
        /// Ancient finish only (brief: rarity changes the colour, never the shape).
        void SwingFallback(SwingCall c, bool big)
        {
            Color tint = c.rarity >= 2 ? SlashGold : SlashSteel;
            var rot = Quaternion.LookRotation(c.aim);
            Vector3 at = c.origin + Vector3.up * 1.05f + c.aim * 0.5f;
            switch (c.type)
            {
                case WeaponType.Sword:
                    if (c.shape == HitShape.Line) FxPool.Play(Library.Fx("sword_thrust") ? "sword_thrust" : "k_slash", at, rot, 0.765f, 0.7f, tint);
                    else FxPool.Play("k_slash", at, rot * Quaternion.Euler(0, 0, c.roll), big ? 0.95f : 0.7f, 0.5f, tint);
                    break;
                case WeaponType.Axe:
                    FxPool.Play("k_slash", at + Vector3.down * 0.25f, rot * Quaternion.Euler(0, 0, c.move == "light1" || c.move == "light2" ? 0f : c.roll), big ? 1.15f : 0.95f, 0.7f, tint);
                    break;
                case WeaponType.Mace:
                    if (c.ring > 0f) FxPool.Play("crack", c.ringAt + Vector3.up * 0.05f, rot, c.ring * 0.75f, 1.2f);
                    break;
                case WeaponType.Greatsword:
                    if (c.arc >= 359f) FxPool.Play("k_wave", c.origin + Vector3.up * 0.6f, rot, c.reach * 0.4f, 0.9f);
                    else FxPool.Play("k_slash", at, rot * Quaternion.Euler(0, 0, c.roll), big ? 1.45f : 1.25f, 0.8f, tint);
                    break;
            }
        }

        /// The Knight stands and runs in the two-hand guard with the left hand on the grip.
        void ApplyStance()
        {
            if (!body) return;
            var t = Weapons.Current; var k = Weapons.Of(t);
            if (stanceOf == t && stanceHeld == body.Held) return;
            stanceOf = t; stanceHeld = body.Held;
            var idle = Library.AnimClip(k.twoHand ? "l_idle" : "k_idle");
            anim.SetStance(idle, idle);
            body.SetHeld(k.twoHand ? k.heldLength : 0f, k.twoHand);
        }

        // ------------------------------------------------------------------ dodge

        void StartDodge()
        {
            if (!fired && (state == State.Attack || state == State.Heavy)) SandboxCastTrace.Skip("weapon", "Interrupted by roll");
            RefundTechnique("roll");
            DodgesUsed++;
            var rollDir = intent.move.sqrMagnitude > 0.04f ? intent.move.normalized : transform.forward;
            Relics.OnRoll(this, rollDir);   // round 19: The Reeve's Spurs, Winter's Last Breath
            Abilities.OnRoll(this, rollDir);
            SigilCut();   // round 31
            Dodges--; dodgeRecharge = Mathf.Min(dodgeRecharge, 0.99f);
            state = State.Dodge; stateT = 0;
            dodgeDir = intent.move.sqrMagnitude > 0.04f ? intent.move.normalized : (!Manual && !LegacyAnim ? transform.forward : -transform.forward);
            transform.rotation = Quaternion.LookRotation(dodgeDir);
            var c = Library.Clip(LegacyAnim ? "h_dodge" : "k_roll");
            if (c == null || !c.clip) c = Library.Clip("h_dodge");
            bool kevinRoll = !LegacyAnim && c?.key == "k_roll" && c.clip;
            dodgeDur = kevinRoll ? 0.8f : 0.55f;
            dodgeDist = kevinRoll ? 4.4f : 5.2f;   // Kevin's roll covers 4.27 m in its root motion
            dodgeDist *= FloorZone.RollShare(transform.position);   // 2026-12-05: half as far in Thornwald's briar
            dodgeExitSpeed = FreeSpeed * intent.move.magnitude;
            combatFaceUntil = 0f;
            // round 17 (owner: "the roll animation doesn't work anymore"): the round-15 upper-body split stayed at 1 after a
            // swing on the move, so the roll played on the chest and arms only while the legs kept running. Full body, now.
            anim.SetSplit(0f, now: true);
            if (c != null && c.clip)
            {
                anim.Play(c.clip, .08f, c.clip.length / dodgeDur);
            }
        }

        void Dodging(float dt)
        {
            Vector3 rollFrom = transform.position;
            float recovery = RollRecovery * dodgeDur;
            float from = Mathf.Max(0f, stateT - dt);
            float rollStep = Mathf.Clamp(recovery - from, 0f, dt);
            if (rollStep > 0f)
            {
                // round 36 (owner note 3): the linear ramp's mean covers the old 0.8 x distance by recovery.
                // Sample the middle of just the roll portion so a frame crossing recovery gets the full distance.
                float peak = Mathf.Max(dodgeExitSpeed, 2f * (0.8f * dodgeDist) / recovery - dodgeExitSpeed);
                // round 36 (owner note 3): keep the original launch speed when rolling out of a run.
                peak = Mathf.Max(peak, dodgeDist / dodgeDur * 1.6f);
                float speed = Mathf.Lerp(peak, dodgeExitSpeed, (from + 0.5f * rollStep) / recovery);
                // A stick pushed farther during the roll can already be asking for a faster run.
                speed = Mathf.Max(speed, FreeSpeed * intent.move.magnitude);
                Move(rollStep, dodgeDir * speed);
            }
            if (stateT < recovery) { RuneHooks.RollMotion(this, rollFrom); return; }

            bool moving = intent.move.sqrMagnitude > 0.0001f;
            float tailStep = dt - rollStep;
            if (moving)
            {
                RuneHooks.RollMotion(this, rollFrom);
                // round 36 (owner note 3): seed the legs in the held direction before the full-body roll fades.
                smoothLocal = transform.InverseTransformDirection(intent.move.normalized);
                FreeMovement(tailStep);
            }
            else
            {
                float coastFrom = Mathf.Max(from, recovery);
                float coastStep = Mathf.Max(0f, Mathf.Min(stateT, dodgeDur) - coastFrom);
                if (coastStep > 0f)
                {
                    float coast = (dodgeDur - coastFrom - coastStep * 0.5f) / (dodgeDur - recovery);
                    Move(coastStep, dodgeDir * (dodgeExitSpeed * coast));
                }
                RuneHooks.RollMotion(this, rollFrom);
                anim.Move(0f);
                if (from < recovery) anim.Stop(RollFade);
            }
            if ((intent.attack || intent.heavy || AnySkill()) && TryStartAction()) return;
            if (moving) dodgeAgainAt = Time.time + Mathf.Max(0f, dodgeDur - stateT);
            if (moving || stateT >= dodgeDur) ToFree(RollFade);
        }

        // ------------------------------------------------------------------ movement helpers

        /// floorY: the hero-start height. If the battlefield has no collider under the hero (World's ground may be
        /// render-only), the hero walks on that plane instead of falling.
        public float floorY;
        float stepDistance;
        void Move(float dt, Vector3 vel)
        {
            Vector3 p = transform.position;
            bool groundBelow = Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, 30f, Horde.GroundMask, QueryTriggerInteraction.Ignore);
            if (cc.isGrounded && yVel < 0) yVel = -2f; else yVel -= 20f * dt;
            if (!groundBelow && p.y <= floorY + 0.02f) yVel = Mathf.Max(yVel, (floorY - p.y) / Mathf.Max(dt, 1e-4f));
            if (RingActive)
            {
                // the duel ring's soft wall: no outward motion past its edge
                Vector3 off = p - RingCentre; off.y = 0; float r = off.magnitude;
                if (r > RingRadius - 0.6f && r > 0.01f)
                {
                    Vector3 n = off / r; float outward = Vector3.Dot(vel, n);
                    if (outward > 0f) vel -= n * outward * Mathf.Clamp01((r - (RingRadius - 0.6f)) / 0.6f);
                    if (r > RingRadius) vel -= n * (r - RingRadius) * 8f;
                }
            }
            cc.Move((vel + Vector3.up * yVel) * dt);
            if (state != State.Dodge && intent.move.sqrMagnitude > 0.01f && (cc.isGrounded || !groundBelow))
            {
                Vector3 stride = transform.position - p;
                stride.y = 0f;
                stepDistance += stride.magnitude;
                if (stepDistance >= 1.65f) { stepDistance %= 1.65f; GMAudio.HeroStep(); }
            }
            KeepOutOfBosses();
            if (transform.position.y < floorY - 4f) { cc.enabled = false; var q = transform.position; q.y = floorY; transform.position = q; cc.enabled = true; yVel = 0; }
        }
        void Gravity(float dt, Vector3 v) { Move(dt, v); }

        /// Round 31 (owner note 5): the bosses are not pushed by the hero any more (Horde skips their separation), so the hero
        /// is kept out of them instead: walking or swinging into the Regent stops at his body.
        void KeepOutOfBosses()
        {
            Vector3 p = transform.position;
            foreach (var e in Enemy.All)
            {
                if (!e || !e.Alive || !e.Immovable || e.state == Enemy.State.Rising || e.hidden) continue;
                Vector3 d = p - e.Pos; d.y = 0; float m = d.magnitude, min = e.Radius + ContactRadius;
                if (m >= min) continue;
                Vector3 n = m > 0.001f ? d / m : -transform.forward;
                cc.Move(n * (min - m)); p = transform.position;
            }
        }

        internal bool TakeLordSigil(string sigil, float damage, Enemy lord, Vector3 centre)
        {
            if (Dead || Invulnerable || Hp <= 0f || AutoPilot.I && AutoPilot.I.StagingStoreShot) return false;
            TakeHit(damage, lord);
            if (sigil == "frost") chilledUntil = Time.time + 2f;
            if (sigil == "iron" && !Dead && cc.enabled)
                cc.Move(Flat(transform.position - centre, lord.transform.forward) * 2f);
            return true;
        }

        internal void PushFromRise(Vector3 spot, float radius, float dt)
        {
            if (AutoPilot.StoreHeroWaiting) return;
            Vector3 away = transform.position - spot;
            if (Mathf.Abs(away.y) > 1.3f || !cc || !cc.enabled) return;
            away.y = 0f;
            float distance = away.magnitude;
            float overlap = radius + ContactRadius - distance;
            if (overlap <= 0f) return;
            Vector3 direction = distance > .001f ? away / distance : -transform.forward;
            cc.Move(direction * Mathf.Min(overlap, 2f * dt));
        }

        void Turn(Vector3 dir, float rate, float dt)
        {
            dir.y = 0; if (dir.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-rate * dt));
        }

        /// Onslaught rune: a fast lunge that cuts through what it passes.
        public void Lunge(Vector3 dir, float dist, float time, float dmg, string src)
        {
            lungeDir = Flat(dir, transform.forward); lungeLeft = time; lungeSpeed = dist / time; lungeDmg = dmg; lungeSrc = src; lunged.Clear();
            FxPool.Play("dash", transform.position + Vector3.up, Quaternion.LookRotation(lungeDir), 1f, 0.8f);
        }

        void LungeTick(float dt)
        {
            lungeLeft -= dt;
            cc.Move(lungeDir * lungeSpeed * dt);
            var list = new System.Collections.Generic.List<Enemy>();
            if (Horde.I) Horde.I.Query(transform.position, 1.4f, list);
            foreach (var e in list) if (lunged.Add(e)) e.Hurt(lungeDmg, transform.position, false, 1.2f, false, lungeSrc);
        }

        // ------------------------------------------------------------------ health

        /// hazard (A4): a ground hazard's tick (burning floor, pyre fire, the Regent's circle, Storm strikes, Lord lanes): it hurts
        /// but never breaks a Bone setup's bone.
        public void TakeHit(float dmg, Enemy src, int projectileRank = -1, Vector3? attackerAt = null, bool hazard = false)
        {
            if (AutoPilot.I && AutoPilot.I.StagingStoreShot) return;
            if (src && !Dead && (ClipInvulnerable || !Invulnerable)) src.atkLanded++;   // round 29: the duel test's count (also under ClipInvulnerable)
            if (ClipInvulnerable && !Dead)
            {
#if GM_SANDBOX
                if (SandboxArena.Current && SandboxArena.Current.DemonstratingSecondWard) return;
#endif
                if (!Forks.IsUntouchable) Abilities.OnHit(this, dmg, src ? src.Pos : attackerAt);
                return;
            }
            if (Dead || Invulnerable || Hp <= 0) return;
            // A shield still takes the physical contact. Debug cutoffs have neither an attacker nor a projectile.
            if (src || projectileRank >= 0) GMAudio.EnemyHit(transform.position, src ? src.SoundRank : projectileRank);
            var b = Battle.Build;
            float mult = Stats.DamageTaken;   // round 12: Iron points are armour too
            float takenWithBones = mult, takenBare = Stats.DamageTakenBare;   // A4: the Bone setup's bones (inside the floor)
            if (Hp < HpMax / 3f && Gear.Relic("colossus_heart") >= 0) mult *= 1f - Gear.Sig("colossus_heart") * 0.01f;   // round 19: Colossus Heart
            if (b != null && b.Dominion(Domain.Iron, 3)) mult *= 0.85f;
            if (b != null && b.HasKeystone("unmoved")) mult *= 0.75f;
            if (ward != null && ward.def.id == "bulwark") mult *= 0.6f;
            if (Time.time < HexedUntil) mult *= HexedTaken;   // round 30: Hexed
            dmg *= mult;
            dmg = MarchWaves.CapSpecialDamage(dmg, HpMax, src, projectileRank);
            if (dmg >= HpMax * 0.1f && Gear.Relic("ironoath_bulwark") >= 0) ironoathReady = true;   // round 19: Ironoath Bulwark
            // round 17: damage taken by source, for the autotest (which part of the horde kills)
            string key = src == null ? (HitTag ?? "lord lane") : src.curAttack == "e_slam_elite" ? "elite slam" : src.kind.id + (src.curAttack == "e_slam" ? " slam" : "");
            DamageBy[key] = (DamageBy.TryGetValue(key, out var dv) ? dv : 0f) + dmg;
            if (aegisLeft > 0) { float soak = Mathf.Min(aegisLeft, dmg); aegisLeft -= soak; aegisSoaked += soak; dmg -= soak; if (aegisLeft <= 0) EndWard(); }
            // anything that hits a warded / Unmoved hero is struck back
            if (src && src.Alive)
            {
                float back = 0;
                if (ward != null) back += wardPower * 0.5f + (ward.Has("thorned") ? dmg * 1.5f + wardPower * 0.5f : 0);
                if (b != null && b.HasKeystone("unmoved")) back += BaseDamage * 1.4f;
                if (back > 0) { src.Hurt(back, transform.position, false, 0.8f, false, ward != null ? b.Name(ward) : "Unmoved"); FxPool.Play("spark", src.Pos + Vector3.up * 1.2f, 0.7f, 0.8f); }
            }
            if (b != null && b.Dominion(Domain.Iron, 9) && Time.time >= wallAt)
            {
                wallAt = Time.time + 1f;
                FxPool.Play(LegacyAnim ? "burst" : "burst_iron", transform.position + Vector3.up * 0.4f, Quaternion.identity, 1.2f, 1.2f, BuildData.DomainColour(Domain.Iron));
                Skills.Area(transform.position, 3.5f, BaseDamage * 1.2f, transform.position, null, stagger: true, knock: 1.5f);
            }
            if (src || projectileRank >= 0) RuneHooks.HeroHit(this, src);
            dmg = Abilities.OnHit(this, dmg, src ? src.Pos : attackerAt);
            if (dmg <= 0) return;
            // A4: past the shields. The bones held thinned the blow; a foe's blow or a projectile breaks one (hazards never).
            Setups.HeroHurt(this, dmg, takenWithBones, takenBare, !hazard && (src || projectileRank >= 0),
                src ? src.Pos : attackerAt ?? transform.position + transform.forward);
            Hits++; Dmg += dmg;
            if (InStrike) { StrikeHits++; StrikeDmg += dmg; } else if (state == State.Cast) { SpellHits++; SpellDmg += dmg; }
            float before = Hp;
            Hp -= dmg;
            Techniques.WarCryLifeLost(this, before);
            SorcererCombat.OnBloodstoneDamage(src);   // Blood Answer (Bloodstones side card), lane 3
            damageTaken += Mathf.RoundToInt(dmg);
            GMAudio.Play("hurt");
            LogHit(key, dmg, before);
            GameState.Hp = Mathf.Max(0f, Hp);   // round 21: the HUD reads the blow at once (enemies strike after Hero.Update published)
            body?.Flash();
            CameraRig.ShakeHurt(src ? src.Pos : attackerAt ?? transform.position - transform.forward);
            if (Hp <= 0) Die();
        }

        public static float HealMul = 1f;   // round 26: the Arena's "You heal half as much" wager
        public void Heal(float amount, bool shakeOnWardBurst = false)
        {
            if (Dead) return;
            amount *= HealMul * Forks.Healing;
            float over = Hp + amount - HpMax;
            Hp = Mathf.Min(HpMax, Hp + amount);
            if (over > 0) Abilities.OnOverheal(this, over, shakeOnWardBurst);
        }

        void DrinkFlask()
        {
            if (Flasks <= 0 || Hp >= HpMax - 1f || Setups.PenitentBattle) return;   // A8: the Penitent has no flask
            Flasks--; flasksUsed++;
            LastFlaskSpend = flasksUsed;
            GMAudio.FlaskDrunk();
            healLeft += HpMax * 0.4f; healRate = HpMax * 0.4f / 0.8f;
            FxPool.Play("heal", transform.position, Quaternion.identity, 1f, 1.5f, new Color(1f, 0.55f, 0.25f, 1f), transform);
            Forks.RaiseFlaskDrunk(this);
        }

        public void RefillFlask(int n)
        {
            int before = Flasks;
            Flasks = Mathf.Min(FlasksMax, Flasks + n);
            int gained = Flasks - before;
            if (gained <= 0) return;
            ChargesGained += gained;
            GMAudio.FlaskRestored(gained);
        }

        // round 21 (owner: "i die at 27 hp or 35 or something, not at 0"): the last hits, for the log and the autotest.
        // Cause found: Hero.Update returned before Publish() once dead, and enemy blows land after the hero's Update
        // has published, so the killing blow never reached the HUD: it kept showing the life before that blow.
        public static readonly System.Collections.Generic.List<string> LastHits = new();
        public static string DeathLog = "";
        void LogHit(string src, float dmg, float before)
        {
            LastHits.Add($"{(Battle.I ? Battle.I.time : Time.time):0.00}s {src}: {dmg:0.0} damage, life {before:0.0} -> {Hp:0.0} of {HpMax:0} (HUD showed {GameState.Hp:0.0} before the blow)");
            if (LastHits.Count > 8) LastHits.RemoveAt(0);
        }

        void Die()
        {
            RefundTechnique("death");
            DeathLog = "hero died; the last hits:\n  " + string.Join("\n  ", LastHits);
            Debug.Log("[Hero] " + DeathLog);
            state = State.Dead; Hp = 0;
            Setups.HeroFell(this);   // A4: the bones go
            Publish();
            DeathLog += $"\n  HUD life after the killing blow: {GameState.Hp:0.0}";
            var c = Library.Clip("h_death");
            anim.SetSplit(0f, now: true);   // round 17: the death is full body too
            if (c != null) anim.Play(c.clip, 0.08f, 1f, 0f, true);
            if (CameraRig.I) CameraRig.I.lockTarget = null;
            Battle.OnHeroDied();
        }

        // ------------------------------------------------------------------ wards, rally, ultimate

        public void RaiseWard(OwnedSkill s, float dur, float power)
        {
            if (ward != null) EndWard();
            ward = s; wardUntil = Time.time + dur; wardPower = power;
            if (s.def.id == "aegis") { aegisLeft = HpMax * 0.25f; aegisSoaked = 0; }
            wardFx = s.def.id == "aegis" && HeroKit.Current == HeroKit.Knight && KnightFx.IsOwned("aegis.shell")
                ? KnightFx.AegisShell(transform.position + Vector3.up * .1f, transform)
                : FxPool.Play(s.def.id == "aegis" ? "ward_blood" : "ward_iron", transform.position + Vector3.up * 0.1f, Quaternion.identity, 1.1f, dur + 1f, BuildData.DomainColour(s.def.domain), transform);
        }
        GameObject wardFx;

        void EndWard()
        {
            if (ward == null) return;
            var s = ward; ward = null;
            if (LegacyAnim) FxPool.Stop(wardFx, 0.5f);
            else
            {
                // round 7: Sigil wards are held; their end effect replaces them at once
                FxPool.Stop(wardFx, 0f);
                if (s.def.id != "aegis") FxPool.Play("ward_iron_end", transform.position + Vector3.up * 0.1f, Quaternion.identity, 1f, 2f);
            }
            Vector3 o = transform.position;
            if (s.def.id == "aegis")
            {
                if (HeroKit.Current == HeroKit.Knight && KnightFx.IsOwned("aegis.break")) KnightFx.AegisBreak(o + Vector3.up * .8f,4f);
                else FxPool.Play("burst_blood", o + Vector3.up * 0.8f, Quaternion.identity, 1.3f, 1.5f);
                Skills.Area(o, 4f, aegisSoaked * 0.6f + wardPower, o, s, knock: 1.2f, bleed: wardPower * 0.6f);
                aegisLeft = 0;
            }
            if (s.Has("shattering"))
            {
                FxPool.Play(LegacyAnim ? "burst" : Skills.BurstKey(s.def.domain), o + Vector3.up * 0.5f, Quaternion.identity, 1.6f, 1.5f, BuildData.DomainColour(s.def.domain));
                Skills.Area(o, 5f, wardPower * 2f, o, s, stagger: true, knock: 2f);
            }
        }

        /// Clip capture: drop any ward now.
        public void ClearWard() { if (ward != null) { ward = null; aegisLeft = 0; FxPool.Stop(wardFx, 0f); } }

        public void Rally() { Dodges = DodgesMax; speedBuffUntil = Time.time + 3f; }
        public bool Warded => ward != null;

        void Ultimate()
        {
            ultimate01 = 0;
            state = State.Cast; castSkill = null;
            string uk = !LegacyAnim && Library.Clip("k_st_cleave") != null ? "k_st_cleave" : "h_cleave";
            StartAttack(State.Heavy, uk, 0.3f);
            Battle.After(0.3f, () =>
            {
                Vector3 o = transform.position;
                FxPool.Play("crack", o, Quaternion.identity, 2.2f, 2f);
                FxPool.Play(LegacyAnim ? "burst" : "burst_iron", o + Vector3.up * 0.5f, Quaternion.identity, 2.4f, 2f, BuildData.DomainColour(Domain.Iron));
                CameraRig.ShakeAttack(3, o, 1f, Vector3.zero, slam: true, skill: "Marshal's Muster", range: 40f);
                Skills.Area(o, 7f, BaseDamage * 6f, o, null, stagger: true, knock: 3f);
                Battle.ReportDamage("Marshal's Muster", 0);
            });
        }

        // ------------------------------------------------------------------ lock-on

        void ToggleLock()
        {
            if (lockOn) { lockOn = null; if (CameraRig.I) CameraRig.I.lockTarget = null; return; }
            var cam = CameraRig.I; Vector3 f = cam ? cam.Forward : transform.forward;
            Enemy best = null; float bs = float.MaxValue;
            foreach (var e in Enemy.All)
            {
                if (!e.Alive) continue;
                Vector3 d = e.Pos - transform.position; d.y = 0;
                float dist = d.magnitude; if (dist > 18f) continue;
                float score = dist + Vector3.Angle(f, d) * 0.15f - (e.kind.elite || e.kind.boss || e.kind.captain ? 6f : 0f);
                if (score < bs) { bs = score; best = e; }
            }
            lockOn = best;
            if (cam) cam.lockTarget = best ? best.transform : null;
        }

        void SwitchLock()
        {
            Enemy cur = lockOn; lockOn = null; ToggleLock();
            if (lockOn == cur && Horde.I) { lockOn = Horde.I.Nearest(transform.position, 18f, cur) ?? cur; if (CameraRig.I) CameraRig.I.lockTarget = lockOn ? lockOn.transform : null; }
        }

        // ------------------------------------------------------------------ contract

        void PublishSigil()
        {
            bool pact = RuneHooks.PactSlotted;
            GameState.HasLordSigil = LordSigilOwned;
            GameState.SigilCooldownLeft = LordSigilOwned && !pact ? Mathf.Max(0f, sigilCd) : 0f;
            GameState.LordSigil01 = !LordSigilOwned ? 0f : pact ? (RuneHooks.CanAffordPact(this) ? 1f : 0f) :
                1f - Mathf.Clamp01(sigilCd / SigilCdTotal);
        }
        static float SigilCdTotal => SigilCooldownOverride > 0f ? SigilCooldownOverride : SigilCooldown;

        void Publish()
        {
            PublishSigil();
            GameState.Hp = Hp; GameState.HpMax = HpMax;
            GameState.Flasks = Flasks; GameState.FlasksMax = FlasksMax;
            GameState.DodgeCharges = Dodges; GameState.DodgeChargesMax = (Battle.Build?.HasKeystone("unmoved") ?? false) ? 0 : DodgesMax;
            GameState.Resource01 = Dodges >= DodgesMax ? 1f : dodgeRecharge;   // POC: progress of the next dodge charge
            GameState.Ultimate01 = ultimate01;
        }
    }
}
