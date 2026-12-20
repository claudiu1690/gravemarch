using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// What an enemy type is: numbers, models, clips and behaviour flags (Pale Court, POC set 2026-11-17).
    public class EnemyKind
    {
        public string id, name;
        public string[] models;
        public float hp = 40, damage = 15, speed = 2.6f, range = 1.7f, tell = 0.55f, cooldown = 1.6f, radius = 0.45f, scale = 1f;
        public int xp = 1;
        public bool elite, boss, captain;
        public float poise;                 // elites/boss: damage needed to flinch them (0 = every hit)
        public string attackClip = "e_attack", heavyClip;
        Dictionary<string, R36AnimSet> bodyAnimations;
        internal R36AnimSet AnimationFor(string body)
        {
            bodyAnimations ??= new Dictionary<string, R36AnimSet>();
            if (!bodyAnimations.TryGetValue(body, out var set))
                bodyAnimations[body] = set = new R36AnimSet(this, body, R36AnimSet.Old, Library.Clip);
            return set;
        }
        public R36AnimSet Animations => AnimationFor(models[0]);
        public string idleClip => Animations.idle;
        public string walkClip => Animations.walk;
        public string runClip => Animations.run;
        public string[] hitClips => Animations.hits;
        public string[] deathClips => Animations.deaths;
        public float walkAnimScale => Animations.walkRate;
        public float runAnimScale => Animations.runRate;
        public bool noRun => Animations.noRun;
        public bool glide => Animations.glide;
        public bool reactOnlyOnStagger => Animations.staggerOnly;
        public bool parryAsHit => Animations.parry;
        public string behaviour = "melee";  // melee, necro, boss
        /// Round 18: models tried when none of `models` was generated (a new body not built yet), and the Warden flag
        /// (rank marker). Faction: "Cinder Host" for the CH_ bodies, else the Pale Court.
        public string[] fallback;
        public bool warden;
        public EnemyKind With(string id, string name, string[] models, float scale, string[] fallback = null)
        {
            var k = (EnemyKind)MemberwiseClone(); k.bodyAnimations = null; k.id = id; k.name = name; k.models = models; k.scale = scale; k.fallback = fallback; return k;
        }

        // Difficulty polish (2026-12-09): apply to the battle's own kind instances.
        internal void ApplyStormAttackPace()
        {
            tell *= MarchWaves.StormAttackTime;
            cooldown *= MarchWaves.StormAttackTime;
        }

        public static readonly EnemyKind Skeleton = new()
        {
            id = "skeleton", name = "Risen Soldier",
            // Enemy variety polish (2026-12-09)
            models = new[] { "SkeletonSpecies_01", "SkeletonSpecies_02", "SkeletonSpecies_03", "SkeletonSpecies_04", "SkeletonSpecies_05" },
        };
        public static readonly EnemyKind Captain = new()
        {
            id = "captain", name = "Bone Captain", models = new[] { "BoneCaptain" }, fallback = new[] { "FantasySkeletons_02" }, captain = true,   // round 18 (brief D): helmet, halberd, banner; 1.3 (was 1.22)
            hp = 520, damage = 30, speed = 3.0f, range = 2.3f, tell = 0.8f, cooldown = 2.2f, radius = 0.6f, scale = 1.3f, xp = 30, poise = 60f,
            attackClip = "e_heavy",
        };
        public static readonly EnemyKind Necromancer = new()
        {
            id = "necromancer", name = "Necromancer of the Pale Court", models = new[] { "NecromancerStaff" }, fallback = new[] { "Necromancer" }, elite = true,   // round 18: staff, 1.3 (was 1.05)
            hp = 760, damage = 18, speed = 2.4f, range = 2.0f, tell = 0.9f, cooldown = 3.2f, radius = 0.55f, scale = 1.3f, xp = 45, poise = 80f,
            attackClip = "e_cast", behaviour = "necro",
        };
        /// Round 9: the Lord of Cold Harrow, a 1v1 duel at the end of the hold. Bone. Kevin two-handed attacks; red-glow tells.
        public static readonly EnemyKind Lord = new()
        {
            id = "lord", name = "The Lord of Cold Harrow", models = new[] { "Lord" }, boss = true,
            hp = 6000, damage = 50, speed = 3.4f, range = 3.4f, tell = 0.9f, cooldown = 1.3f, radius = 0.75f, scale = 1.1f, xp = 0, poise = 900f,
            attackClip = "l_cleave", behaviour = "lord",
        };
        public Domain lordDomain = Domain.Bone;
        public string lordSpecial = "spikes";   // round 12: the lord's Domain special (spikes, nova, bolts, blood, iron)

        /// Round 12: a lord for a Domain. Three Synty humanoids share the Cold Harrow lord's kit: the undead knight (Bone,
        /// Frost), the dark lord (Hex, Iron), the ancient warrior (Blood, Ash). The special changes with the Domain.
        public static EnemyKind LordFor(Domain d, string name)
        {
            var k = new EnemyKind
            {
                id = "lord", name = string.IsNullOrEmpty(name) ? Lord.name : name, boss = true,
                hp = Lord.hp, damage = Lord.damage, speed = Lord.speed, range = Lord.range, tell = Lord.tell, cooldown = Lord.cooldown, radius = Lord.radius,
                scale = Lord.scale, xp = 0, poise = Lord.poise, attackClip = Lord.attackClip, behaviour = "lord",
                models = new[] { VariantRoster.LordModel(name) ?? (d == Domain.Hex || d == Domain.Iron ? "LordHex" : d == Domain.Blood || d == Domain.Ash ? "LordBlood" : "Lord") },   // variants 2026-12-05: each Lord his own body
                fallback = new[] { d == Domain.Hex || d == Domain.Iron ? "LordHex" : d == Domain.Blood || d == Domain.Ash ? "LordBlood" : "Lord" },
                lordDomain = d,
                lordSpecial = d switch { Domain.Frost => "nova", Domain.Hex => "bolts", Domain.Blood => "blood", Domain.Ash => "blood", Domain.Iron => "iron", _ => "spikes" },
            };
            return k;
        }

        /// Round 12: an Elite province's champion: the Bone Captain grown large, with the Colossus' slam; the horde stays.
        public static readonly EnemyKind Champion = new()
        {
            id = "champion", name = "The Champion", models = new[] { "PaleChampion" }, fallback = new[] { "FantasySkeletons_02" }, elite = true, captain = true,   // round 18: heavy-armoured skeleton, crown, great axe
            hp = 3200, damage = 38, speed = 3.0f, range = 2.6f, tell = 0.9f, cooldown = 1.8f, radius = 0.75f, scale = 1.55f, xp = 40, poise = 300f,
            attackClip = "e_heavy", heavyClip = "e_slam", behaviour = "boss",
        };

        // ------------------------------------------------------------------ round 15: the Cinder Host (World's demon prefabs)

        public static readonly EnemyKind CinderThrall = new()
        {
            id = "thrall", name = "Cinder Thrall", models = new[] { "CH_Thrall_A", "CH_Thrall_B" }, scale = 0.95f,
        };
        /// The Host's heavies (gargoyle, winged fiend): slower, tougher, a heavier blow; about one spawn in eight.
        // round 17 (Fable's pacing brief, note 7): brutes for both factions: 4x horde health, 1.5x damage, slow, not staggered by
        // ordinary hits (poise 60)
        public static readonly EnemyKind CinderBrute = new()
        {
            id = "brute", name = "Cinder Brute", models = new[] { "CH_Gargoyle", "CH_Fiend" },
            hp = 160, damage = 22.5f, speed = 2.2f, range = 2.0f, tell = 0.7f, cooldown = 2.0f, radius = 0.6f, scale = 1.12f, xp = 4, poise = 60f,
            attackClip = "e_heavy",
        };
        public static readonly EnemyKind PaleBrute = new()
        {
            id = "brute", name = "Grave Behemoth", models = new[] { "Behemoth" },
            hp = 160, damage = 22.5f, speed = 2.2f, range = 2.0f, tell = 0.7f, cooldown = 2.0f, radius = 0.65f, scale = 1.15f, xp = 4, poise = 60f,
            attackClip = "e_heavy",
        };
        // archers (stand-ins: no bow models are owned): keep 11-14 m away and throw a bolt at 12 m/s after a 0.8 s tell;
        // 0.6x horde health, so walking up to them kills them. A hero who stands still is hit by every shot.
        /// Round 17 (owner: skeleton archers from the 2nd battle): a Sidekick skeleton with a Synty recurve bow on its left
        /// hand, on Synty's bow animations (draw 0.8 s, release, reload). Falls back to the Grave Wraith if the model is missing.
        public static readonly EnemyKind SkeletonArcher = new()
        {
            id = "archer", name = "Grave Ranger", models = new[] { "SkeletonArcherRanger" }, fallback = new[] { "SkeletonArcher" },
            hp = 24, damage = 9,   // tuned: 0.6x horde per arrow (the brief's 1.0x killed the battle-2 hero: 593 from missiles)
            speed = 2.4f, range = 2.0f, tell = 0.8f, cooldown = 3.0f, radius = 0.45f, scale = 1.0f, xp = 2,   // round 18: these sat inside the comment above
            attackClip = "b_draw", behaviour = "archer",
        };
        public static readonly EnemyKind GraveWraith = new()
        {
            id = "archer", name = "Grave Wraith", models = new[] { "Wraith" },
            hp = 24, damage = 15, speed = 2.4f, range = 2.0f, tell = 0.8f, cooldown = 3.0f, radius = 0.45f, scale = 1.0f, xp = 2,
            attackClip = "e_cast", behaviour = "archer",
        };
        public static readonly EnemyKind CinderHurler = new()
        {
            id = "archer", name = "Cinder Hurler", models = new[] { "CinderHurler" }, fallback = new[] { "CH_Witch" },
            hp = 24, damage = 15, speed = 2.4f, range = 2.0f, tell = 0.8f, cooldown = 3.0f, radius = 0.45f, scale = 0.9f, xp = 2,
            attackClip = "e_cast", behaviour = "archer",
        };
        public static readonly EnemyKind CinderCaptain = new()
        {
            id = "captain", name = "Ember Captain", models = new[] { "EmberCaptain" }, fallback = new[] { "CH_Captain" }, captain = true,
            hp = Captain.hp, damage = Captain.damage, speed = Captain.speed, range = Captain.range, tell = Captain.tell, cooldown = Captain.cooldown,
            radius = Captain.radius, scale = 1.3f, xp = Captain.xp, poise = Captain.poise, attackClip = "e_heavy",
        };
        public static readonly EnemyKind CinderWitch = new()
        {
            id = "necromancer", name = "Ash Witch", models = new[] { "AshWitch" }, fallback = new[] { "CH_Witch" }, elite = true,
            hp = Necromancer.hp, damage = Necromancer.damage, speed = Necromancer.speed, range = Necromancer.range, tell = Necromancer.tell,
            cooldown = Necromancer.cooldown, radius = Necromancer.radius, scale = 1.3f, xp = Necromancer.xp, poise = Necromancer.poise,
            attackClip = "e_cast", behaviour = "necro",
        };
        public static readonly EnemyKind CinderTyrant = new()
        {
            id = "champion", name = "The Tyrant", models = new[] { "CinderTyrant" }, fallback = new[] { "CH_Tyrant" }, elite = true, captain = true,
            hp = 3200, damage = 38, speed = 3.0f, range = 2.6f, tell = 0.9f, cooldown = 1.8f, radius = 0.8f, scale = 1.6f, xp = 40, poise = 300f,
            attackClip = "e_heavy", heavyClip = "e_slam", behaviour = "boss",
        };

        // round 18 (brief B, D): fast runners from 1:50 (0.6x horde health, 1.5x speed), a Warden body per faction (the
        // elite's attacks and stats; only the body changes), 1.5 scale
        public static readonly EnemyKind PaleRunner = new()
        {
            id = "runner", name = "Grave Runner", models = new[] { "PaleRunner" },
            hp = 24, damage = 12, speed = 3.9f, range = 1.7f, tell = 0.5f, cooldown = 1.6f, radius = 0.42f, scale = 1.0f, xp = 1,
        };
        public static readonly EnemyKind CinderRunner = new()
        {
            id = "runner", name = "Ember Runner", models = new[] { "CH_Runner" },
            hp = 24, damage = 12, speed = 3.9f, range = 1.7f, tell = 0.5f, cooldown = 1.6f, radius = 0.42f, scale = 0.85f, xp = 1,
        };
        public static readonly EnemyKind PaleWarden = Necromancer.With("warden", "The Warden", new[] { "PaleWarden" }, 1.5f, new[] { "NecromancerStaff", "Necromancer" });
        public static readonly EnemyKind CinderWarden = CinderWitch.With("warden", "The Warden", new[] { "CinderWarden" }, 1.5f, new[] { "AshWitch", "CH_Witch" });
        static EnemyKind() { PaleWarden.warden = true; PaleWarden.radius = 0.7f; CinderWarden.warden = true; CinderWarden.radius = 0.7f; }

        public static readonly EnemyKind Colossus = new()
        {
            id = "colossus", name = "The Pale Regent", models = new[] { "Colossus" }, boss = true,
            hp = 5200, damage = 42, speed = 2.1f, range = 3.6f, tell = 1.05f, cooldown = 2.6f, radius = 1.4f, scale = 1f, xp = 120, poise = 400f,
            attackClip = "e_heavy", heavyClip = "e_slam", behaviour = "boss",
        };
    }

    /// One enemy. Ticked by Horde (no per-enemy Update). Chase, tell, strike, flinch, die, fall, fade.
    public partial class Enemy : MonoBehaviour
    {
        public enum State { Rising, Chase, Tell, Recover, Flinch, Dead }
#if GM_SANDBOX
        internal int captainGuardSlot;
#endif

        public static readonly List<Enemy> All = new();     // alive and dying
        public EnemyKind kind;
        public State state;
        public float hp, maxHp;
        public float Radius => kind.radius * scaleMul;
        // Horizontal centre distance at which Horde can start a normal melee swing.
        internal float MeleeAttackDistance => kind.range * scaleMul + Hero.ContactRadius;
        public bool Dead => state == State.Dead;
        public bool Alive => state != State.Dead;
        public bool Spawned = true;
        public Vector3 Pos => transform.position;
        public float diedAt, landsAt;       // landsAt: when the death fall reaches the ground

        // statuses
        public int chill; public float chillUntil, frozenUntil, curseUntil, bleedUntil, bleedDps, staggerUntil;
        public bool Cursed => Time.time < curseUntil;
        public float brittleUntil;
        public bool Brittle => Time.time < brittleUntil;
        public void ApplyBrittle(float seconds)
        {
            if (!Alive) return;
            if (Battle.Build?.Dominion(Domain.Bone, 3) == true)
            {
                seconds *= DomainRules.BrittleDuration;
                Battle.Build.LogBonus(Domain.Bone, 3, "extended Brittle");
            }
            brittleUntil = Mathf.Max(brittleUntil, Time.time + seconds);
        }
        public bool Bleeding => Time.time < bleedUntil;
        public bool Frozen => Time.time < frozenUntil;

        internal Anim anim;
        internal R36AnimSet moves;
        // review R3 (2026-12-09): ranged variants inherit the gait from their behaviour, regardless of body or rank.
        internal bool Ranged => kind.behaviour is "archer" or "necro";
        internal bool UsesGroundedGait => (kind.captain || kind.elite || Ranged && !ReviewFlags.OldGait) && moves?.glide != true;
        internal bool HoldingRangedPose => Ranged && !ReviewFlags.OldGait && (anim.InAction || afterShot != null);
        // Wraith gait (2026-12-09): Hoar Wraith (V_P12) shares the Wraith animation row.
        internal bool UsesWraithWalk => moves?.id == "wraith" && UsesGroundedGait;
        internal int wraithRangeMove; // -1 retreat, 0 hold, 1 approach
        internal float wraithWalkSeconds;
        internal bool kneeling, shoutPending, shoutedEnrage, duelOpen, lockedRecovery;
        internal string pendingWindup, afterShot;
        internal float prepSeconds;
        internal int swings, lordLeaps;
        internal Vector3 visualRest;
        Vector3 visualBob;
        uint animationSeed;
        internal int Variation(int count)
        {
            if (count <= 1) return 0;
            // Cosmetic randomness must not change the combat director's random stream.
            animationSeed = unchecked(animationSeed * 1664525u + 1013904223u);
            return (int)((animationSeed >> 8) % (uint)count);
        }
        internal void GlidePose(float phase)
        {
            if (anim.transform != transform)
                anim.transform.localPosition = visualRest + visualBob * Mathf.Sin(phase);
        }

        internal void PlayGesture(string key)
        {
            if (key != null) anim.Play(Library.AnimClip(key), .07f);
        }

        string Reaction(Vector3 toSource, bool stagger)
        {
            if (moves == null || moves.legacy) return stagger ? "e_stagger" : "e_hit";
            if (!moves.sides) return moves.hits[Variation(moves.hits.Length)];
            float side = Vector3.Dot(transform.right, toSource);
            return moves.hits[Mathf.Abs(side) > Mathf.Abs(Vector3.Dot(transform.forward, toSource)) ? (side < 0 ? 1 : 2) : 0];
        }
        Vector3 lastHitFrom;
        internal void AmbientAnimation()
        {
            if (moves.legacy) return;
            if (moves.id == "regent")
            {
                if (!warded && !held) duelOpen = true;
                else if (duelOpen && warded && held)
                {
                    duelOpen = false;
                    PlayGesture(moves.hits[0]);
                }
            }
            // Start the rally as the entrance finishes; its recovery is interruptible by normal AI.
            // review R1 (2026-12-09): a rift walk-out finishes its steps before the full-body rally starts.
            if (state == State.Rising && !hidden && timer <= .35f && shoutPending &&
                !(UsesGroundedGait && (riseStyle == 2 || riseStyle == 4)))
            { shoutPending = false; PlayGesture(moves.spawn); }
            if (state != State.Chase) return;
            if (shoutPending) { shoutPending = false; PlayGesture(moves.spawn); }
            // The Tyrant has no combat enrage phase. The half-health shout is purely visual.
            if (!MarchNamed && moves.enrage != null && !shoutedEnrage && (enraged || hp <= maxHp * .5f))
            { shoutedEnrage = true; PlayGesture(moves.enrage); }
            if (afterShot != null && !anim.InAction)
            { var key = afterShot; afterShot = null; PlayGesture(key); }
        }
        internal Library.Model model;
        internal SkinnedMeshRenderer[] rends;
        internal Renderer[] props;           // weapons and attachments: never re-tinted (round 18: skinned ones too, e.g. the archer's bow)
        // round 6 (owner: "red weapon glow only"): the wind-up glows on the weapon (a property block on the shared
        // enemy_weapon material) plus a small red glint at the striking hand for weaponless and big enemies
        internal Renderer[] weapon; internal Transform strikeHand; GameObject glint; bool glowing;
        // Held curse mark and the separate FrostSkin overlay while Frozen.
        internal int lordStep;
        internal float lordSigilDue, lordSigilAllowed, lordSpecialAllowed;
        // RuneThaw still accepts a legacy pooled crust. The new status path uses the horde's shared footing batch.
        internal GameObject mark, crust; internal float frozeAt; bool curFrost;
        Renderer[] visualRenderers;
        Renderer[] frostDraws, weaponDraws;
        Renderer[] dissolveDraws;
        readonly List<Renderer> hiddenByDissolve = new();
        CombatOverlay[] bodyOverlays;
        // Horde uses this legacy-named gate to decide whether to request a body tell.
        internal bool HasSidekickBody => rends != null && rends.Length > 0;
        static Material dustMaterial;
        static MaterialPropertyBlock overlayBlock;
        static readonly string[] ColourMaps = { "_ColorMap", "_Albedo_Map", "_BaseMap", "_MainTex" };
        /// Sigil marks are authored for a 1.9 m body: captains, elites and bosses scale up by model height.
        float BodyScale => kind != null && (kind.captain || kind.elite || kind.boss) && model != null ? Mathf.Max(1f, model.height / 1.9f) : 1f;
        static readonly Color TellRed = new(2.6f, 0.1f, 0.05f);
        int curMat = -1;
        /// Round 18 probe: the body material in use (0 normal, 1 tell, 2 hit flash, 3 fade) and the frost overlay.
        public string MatProbe => $"{state},mat{curMat},{(curFrost ? "frost" : "-")},chill{chill},{(Frozen ? "frozen" : "-")},{(hidden ? "hidden" : "-")},{(inTell ? "tell" : "-")},slots{(rends != null && rends.Length > 0 && rends[0] ? rends[0].sharedMaterials.Length : 0)}";
#if GM_SANDBOX
        internal bool sorcProofStation;
#endif
        internal float tideAge, tideRecovery;
        internal Vector3 tideOffset;
        internal Vector3 vel, knock;
        internal float timer, cooldownUntil, nextGround, poiseDmg, flashUntil;
        float specialReady, secondSpecialReady, slamReady, attackTimeScale = 1f;
        const float EnrageDamageStep = 1.30f, EnrageMoveStep = 1.15f, EnrageTimeStep = .85f;
        internal bool MarchNamed { get; set; }
        internal int NamedEnrageSteps { get; private set; }
        internal float NamedEnrageDamage { get; private set; } = 1f;
        internal float NamedAttackTime { get; private set; } = 1f;
        internal bool NamedEnrageShouting => Time.time < namedShoutUntil;
        float namedShoutUntil;
        internal float specialAt { get => specialReady; set => specialReady = AttackDeadline(value); }
        internal float special2At { get => secondSpecialReady; set => secondSpecialReady = AttackDeadline(value); }
        internal float slamNextAt { get => slamReady; set => slamReady = AttackDeadline(value); }

        // The deadlines use Storm and named enrage pace. Attack timings already include Storm where authored.
        float AttackDeadline(float deadline) => ScaleRemaining(deadline, attackTimeScale * NamedAttackTime);

        static float ScaleRemaining(float deadline, float scale)
        {
            if (scale == 1f || deadline == float.MaxValue) return deadline;
            float now = Time.time;
            return deadline > now ? now + (deadline - now) * scale : deadline;
        }

        internal void StepNamedEnrage()
        {
            NamedEnrageSteps++;
            enraged = true;
            NamedEnrageDamage *= EnrageDamageStep;
            dmgMult *= EnrageDamageStep;
            chaseRate *= EnrageMoveStep;
            NamedAttackTime *= EnrageTimeStep;
            cooldownUntil = ScaleRemaining(cooldownUntil, EnrageTimeStep);
            specialReady = ScaleRemaining(specialReady, EnrageTimeStep);
            secondSpecialReady = ScaleRemaining(secondSpecialReady, EnrageTimeStep);
            slamReady = ScaleRemaining(slamReady, EnrageTimeStep);

            if (NamedEnrageSteps != 1) return;
            if (state == State.Flinch)
            {
                state = State.Chase;
                tideRecovery = staggerUntil = 0f;
                knock = Vector3.zero;
                anim.Stop(.07f);
            }
            var shout = moves?.enrage is string key ? Library.AnimClip(key) : null;
            if (!shout) return;
            ReleaseToken();
            TellGlow(-1f);
            pendingWindup = afterShot = null;
            state = State.Chase;
            namedShoutUntil = Time.time + shout.length;
            anim.Play(shout, .07f);
        }
        internal int slotAngleSeed;
        internal bool hasToken, matTell, matFlash, los = true;
        internal int serial; static int serials;
        internal Transform headBone;         // round 18: rank markers sit over it
        /// Round 18 (brief C): 1 captain, 2 elite, 3 the Warden, 4 champion / lord / boss, 0 none (brutes, horde).
        public int Rank => kind == null ? 0 : kind.warden ? 3 : kind.boss || kind.behaviour == "boss" || kind.behaviour == "lord" ? 4 : kind.elite ? 2 : kind.captain ? 1 : 0;
        internal int SoundRank => kind.behaviour == "regent" ? 5 : Rank;
        internal float footTravel;
        internal bool voicedApproach;
        public Vector3 MarkerPoint => (headBone ? headBone.position : Pos + Vector3.up * (model != null ? model.height * scaleMul * 0.9f : 1.8f)) + Vector3.up * (0.35f * scaleMul);
        internal float walkUntil;
        internal GameObject aimFx, rankFx, eyesFx;   // round 18: VFX's archer aim line while drawing; the rank ring and eyes on a special
        internal bool rankTried, trimmed;
        internal float riseDelay, riseSpeed = 1f;   // round 18b: per-body rise offsets
        internal void ClearTrims()
        {
            if (eyesFx) { FxPool.Stop(eyesFx, 0f); eyesFx = null; }
            if (trimmed) { Gravemarch.FX.GMFxDrive.RemoveWeaponTrim(weapon); trimmed = false; }
        }           // round 18: VFX's archer aim line while drawing
        /// Where an archer's shot leaves: the bow (left hand) or the casting hand, else chest height.
        internal Vector3 AimFrom { get { var an = anim ? anim.GetComponent<Animator>() : null; var lh = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.LeftHand) : null; return lh ? lh.position : Pos + Vector3.up * 1.3f; } }            // round 18: the Warden walks in (half speed) for his first seconds
        internal float losAt;                // round 18: when the straight-line check to the hero is next refreshed
        internal bool inTell, hidden; internal int riseStyle; internal float riseT, riseDur = 0.8f;   // round 18: spawn tell (untargetable)
        internal bool prewarnedRise;
        public bool InTell => inTell;
        internal void SetHidden(bool h)
        {
            if (hidden == h && !h) return;
            hidden = h;
            if (rends != null) foreach (var r in rends) if (r) r.enabled = !h;
            if (bodyOverlays != null) foreach (var overlay in bodyOverlays) if (overlay) overlay.SetVisible(!h);
            if (props != null) foreach (var r in props) if (r) r.enabled = !h;
            ShowDraws(frostDraws, !h && curFrost);
            ShowDraws(weaponDraws, !h && glowing);
        }
        internal float scaleMul = 1f, hitTime = 0.5f, recoverTime = 0.5f, groundY;
        internal Vector3 slamAt;
        internal string curAttack;
        float fadeT;

        // round 23 (March, the Pursuit): a pursuer follows the hero from behind and gives nothing; xpWorth >= 0 overrides the
        // kind's XP in legacy encounters; speedAbs > 0 is an absolute chase speed (m/s) that ignores the horde's pace
        public bool pursuer, enraged, noXp; public int xpWorth = -1; public float speedAbs = -1f;
        public bool held, warded; float wardedTextAt;   // round 27 (the Pale Regent): held = stands and does nothing; warded = takes no damage
        public void Setup(EnemyKind k, Library.Model m, float hpMul, float dmgMul)
        {
            atkStarted = atkStruck = atkLanded = atkBroken = 0; staggerFreeAt = flinchFreeAt = 0f;
            pursuer = enraged = noXp = false; xpWorth = -1; speedAbs = -1f; held = warded = false;
            MarchNamed = false; NamedEnrageSteps = 0;
            NamedEnrageDamage = NamedAttackTime = 1f; namedShoutUntil = 0f;
            if (trimmed) ClearTrims();
            kind = k; model = m; serial = ++serials; rankTried = false; rankFx = null; aimFx = null; eyesFx = null;   // round 18: a stable id per life (rank markers)
            footTravel = 0f; voicedApproach = false;
            animationSeed = (uint)serial;
            swings = lordLeaps = 0; shoutPending = moves?.spawn != null; shoutedEnrage = duelOpen = lockedRecovery = false;
            pendingWindup = afterShot = null; lastHitFrom = Vector3.zero;
            wraithRangeMove = 0; wraithWalkSeconds = 0f;
            maxHp = hp = k.hp * hpMul;
            dmgMult = dmgMul;
            state = State.Chase;
#if GM_SANDBOX
            captainGuardSlot = 0;
#endif
            walkUntil = 0f;
            slowShare = slowUntil = 0f;
            chill = 0; chillUntil = frozenUntil = curseUntil = bleedUntil = staggerUntil = brittleUntil = 0; poiseDmg = 0;
            bossFreezeRestUntil = 0f;   // A3: a reused body starts with no freeze rest
            RuneFirstHit = false;
#if GM_SANDBOX
            sorcProofStation = false;
#endif
            tideAge = tideRecovery = 0;
            tideOffset = Vector3.zero;
            vel = knock = Vector3.zero; hasToken = false; fadeT = 0;
            slotAngleSeed = Random.Range(0, 360);
            // Difficulty polish (2026-12-09)
            bool storm = MarchRun.Active && MarchWaves.Storm;
            chaseRate = storm ? MarchWaves.StormMoveRate : 1f;
            attackTimeScale = storm ? MarchWaves.StormAttackTime : 1f;
            cooldownUntil = Time.time + Random.Range(0.5f, 1.5f) * attackTimeScale;
            specialAt = Time.time + 4f; special2At = Time.time + 7f; slamNextAt = Time.time + 3f + Random.value * 2f;
            scaleMul = k.scale * VariantRoster.BodyScale(m != null ? m.key : null, serial);   // variants 2026-12-05: per-body height
            groundY = transform.position.y; nextGround = 0f; flashUntil = 0f; matFlash = false;
            transform.localScale = Vector3.one * scaleMul;
            // gait fix 2 (2026-12-09): fit cadence on this avatar after the pooled life has its new scale.
            if (anim)
            {
                if (UsesGroundedGait)
                {
                    anim.stride = scaleMul / Mathf.Max(.01f, moves?.gaitReferenceScale ?? 1f);
                    lastMove = 0f;
                }
                // 2026-12-05 review (archers gliding): the gait follows a body's scale relative to its kind.
                else anim.stride = ReviewFlags.OldGait ? 1f : scaleMul / Mathf.Max(.01f, k.scale);
                anim.ConfigureGroundedGait(transform, m != null ? m.key : gameObject.name, UsesGroundedGait, moves?.HasRun == true,
                    UsesWraithWalk);
            }
            if (moves != null && moves.glide && anim.transform != transform)
                visualBob = anim.transform.parent.InverseTransformVector(Vector3.up * .06f);
            if (rends == null)
            {
                // round 18 (round-17 open item, "the archer bow reads bright red"): Synty's bow is a SKINNED mesh, so it sat
                // in the body list and SetMat put the skeleton's body material (a red atlas region at the bow's UVs) on it.
                // Skinned meshes under the generator's GM_Bow / GM_Weapon / GM_Extra_ props now count as props.
                var allS = GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var body = new List<SkinnedMeshRenderer>(); var extra = new List<Renderer>(GetComponentsInChildren<MeshRenderer>(true));
                foreach (var r in allS)
                {
                    bool prop = false;
                    for (var t = r.transform; t && t != transform; t = t.parent) if (t.name.StartsWith("GM_Bow") || t.name.StartsWith("GM_Weapon") || t.name.StartsWith("GM_Extra")) { prop = true; break; }
                    if (prop) extra.Add(r); else body.Add(r);
                }
                rends = body.ToArray(); props = extra.ToArray();
                var visuals = new List<Renderer>(allS);
                visuals.AddRange(GetComponentsInChildren<MeshRenderer>(true));
                visualRenderers = visuals.ToArray();
                bodyOverlays = new CombatOverlay[rends.Length];
            }
            mark = crust = null; lordStep = 0;
            lordSigilDue = -1f; lordSigilAllowed = lordSpecialAllowed = 0f;
            ResetChillVisual();
            if (weapon == null)
            {
                var list = new List<Renderer>();
                foreach (var r in props) if (r && r.name != "RegentBladeGlow") for (var t = r.transform; t && t != transform; t = t.parent) if (t.name == "GM_Weapon") { list.Add(r); break; }
                weapon = list.ToArray();
                var an = GetComponentInChildren<Animator>(true);
                strikeHand = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.RightHand) : null;
                headBone = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
            }
            TellGlow(-1f);
            curMat = -1;
            if (!anim) anim = GetComponentInChildren<Anim>(true);
            SetMat(0);
            foreach (var r in rends) r.SetPropertyBlock(null);
            foreach (var r in props) if (r) r.enabled = true;
            ResetDissolve();
            if (!All.Contains(this)) All.Add(this);
            AutoTestEnemyFootSlide.TrackGait(this);
        }

        public float dmgMult = 1f;

        /// 0 normal, 1 tell glow, 2 hit flash, 3 dissolve. The prefab owns all base slots.
        internal void SetMat(int which, bool frost = false)
        {
            frost = frost && Library.FrostSkin;
            if ((which == curMat && frost == curFrost) || rends == null) return;
            if (which != curMat)
            {
                curMat = which;
                for (int i = 0; i < rends.Length; i++)
                {
                    if (bodyOverlays[i]) bodyOverlays[i].Stop();
                    var r = rends[i];
                    if ((which != 1 && which != 2) || !r || !r.sharedMesh || !Library.I.combatOverlay ||
                        r.name == "RegentVisor") continue;
                    var slots = r.sharedMaterials;
                    if (slots.Length == 0) continue;
                    var overlay = bodyOverlays[i] ? bodyOverlays[i] : (bodyOverlays[i] = CombatOverlay.For(r));
                    overlay.Begin(r, slots);
                    bool tell = which == 1;
                    Color hue = tell ? new Color(.55f, .18f, .035f) : new Color(.62f, .72f, .95f);
                    for (int k = 0; k < r.sharedMesh.subMeshCount; k++)
                        overlay.Paint(k, tell ? null : ColourMap(slots[Mathf.Min(k, slots.Length - 1)]), hue, tell ? 1f : 0f);
                }
            }
            if (curFrost == frost) return;
            curFrost = frost;
            if (frost) frostDraws ??= CreateDraws(visualRenderers, Library.FrostSkin, "Frost overlay");
            ShowDraws(frostDraws, frost && !hidden);
            if (frost) FrostAmount(0f);
        }

        static Texture ColourMap(Material material)
        {
            if (material)
                foreach (var property in ColourMaps)
                    if (material.HasProperty(property) && material.GetTexture(property) is Texture map && map)
                        return map;
            return null;
        }

        static Renderer[] CreateDraws(Renderer[] sources, Material material, string label)
        {
            var draws = new Renderer[sources.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                var source = sources[i];
                if (!source || !source.enabled || !source.gameObject.activeInHierarchy ||
                    source.name == "RegentVisor" || source.name == "RegentBladeGlow") continue;
                draws[i] = EnemyOverlayDraw.Create(source, material, label);
            }
            return draws;
        }

        static void ShowDraws(Renderer[] draws, bool visible)
        {
            if (draws == null) return;
            foreach (var draw in draws) if (draw) draw.enabled = visible;
        }

        internal void ResetBodyMaterials()
        {
            SetMat(0);
            ResetDissolve();
            if (visualRenderers == null) return;
            foreach (var r in visualRenderers)
            {
                if (!r) continue;
                r.SetPropertyBlock(null);
                for (int k = 0; k < r.sharedMaterials.Length; k++) r.SetPropertyBlock(null, k);
            }
            if (props != null)
                foreach (var r in props) if (r) r.enabled = true;
        }

        // Opaque pack shaders have no opacity input. Cut away an independent ash silhouette
        // after the fall, keeping the original skinned, rigid and accessory bindings untouched.
        internal void Dissolve(float fraction, Shader shader = null)
        {
            if (visualRenderers == null) return;
            SetMat(3);
            TellGlow(-1f);
            if (!dustMaterial)
            {
                if (!shader) shader = Resources.Load<Shader>("RegentEndingDustSkin");
                if (shader) dustMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (!dustMaterial) return;
            if (dissolveDraws == null)
                dissolveDraws = CreateDraws(visualRenderers, dustMaterial, "Ash dissolve");
            if (hiddenByDissolve.Count == 0)
                foreach (var part in visualRenderers)
                {
                    if (!part || !part.enabled || !part.gameObject.activeInHierarchy || part.forceRenderingOff) continue;
                    part.forceRenderingOff = true;
                    hiddenByDissolve.Add(part);
                }
            ShowDraws(dissolveDraws, fraction < 1f);
            overlayBlock ??= new MaterialPropertyBlock();
            overlayBlock.Clear();
            overlayBlock.SetFloat("_Dissolve", fraction);
            overlayBlock.SetColor("_BaseColor", new Color(.14f, .13f, .16f));
            foreach (var draw in dissolveDraws) if (draw) draw.SetPropertyBlock(overlayBlock);
        }

        void ResetDissolve()
        {
            ShowDraws(dissolveDraws, false);
            foreach (var source in hiddenByDissolve) if (source) source.forceRenderingOff = false;
            hiddenByDissolve.Clear();
        }

        /// Ends the held curse mark when its status runs out.
        internal void TickHeld()
        {
            if (mark && !Cursed) { FxPool.Stop(mark, 0f); mark = null; }
        }
        internal void DropHeld()
        {
            if (mark) { FxPool.Stop(mark, 0f); mark = null; }
            if (crust) { FxPool.Stop(crust, 0f); crust = null; }
            ResetChillVisual();
        }

        internal bool StoreBlocksDamage(float amount) =>
            AutoPilot.StoreEnemiesUnkillable || (amount >= hp && AutoPilot.StoreKeepsEnemy(this));

        internal void SubtractHealth(float amount)
        {
            hp -= amount;
            if (LordSigilTest.Requested && MarchNamed && kind.behaviour == "lord")
                hp = Mathf.Max(hp, maxHp * .11f);
        }

        /// Damage from the hero. Returns true if it killed.
        public bool Hurt(float amount, Vector3 from, bool stagger, float knockback, bool crit = false, string source = null, float tideTravel = 0, bool weaponHit = false)
        {
            if (!Alive || inTell || state == State.Rising && timer < 0.25f) return false;
            if (warded)
            {
                if (Time.time >= wardedTextAt) { wardedTextAt = Time.time + 0.6f; GameEvents.PlaceEvent?.Invoke("warded", Pos + Vector3.up * (1.9f * scaleMul), "Warded"); }
                return false;
            }
#if GM_SANDBOX
            if (kind.captain && amount > 0f && Battle.I)
            {
                var guard = Battle.I.InterceptingGuard(this, from);
                if (guard)
                {
                    guard.Hurt(amount, from, stagger, knockback, crit, source, weaponHit: weaponHit);
                    return !Alive;
                }
            }
#endif
            bool brittle = Brittle, cursed = Cursed;
            bool boneBonus = brittle && Battle.Build?.Dominion(Domain.Bone, 3) == true;
            bool marked = cursed && Battle.Build?.Dominion(Domain.Hex, 3) == true;
            float mult = DomainRules.DamageMultiplier(brittle, cursed, boneBonus, marked,
                brittle ? Stats.BrittleBonus : 0f, cursed ? Stats.CurseDamage : 0f);
            if (marked) Battle.Build.LogBonus(Domain.Hex, 3, "amplified a hit");
            amount *= mult * Relics.FrozenTaken(this);   // round 19: Winter's Last Breath
            if (!StoreBlocksDamage(amount))
            {
                SubtractHealth(amount);
                if (weaponHit && hp > 0f) DomainRules.WeaponHit(this, amount);
                RuneHooks.FoeHit(this, amount, source);
                Battle.ReportDamage(source, amount);
                GameEvents.DamageNumber?.Invoke(Pos + Vector3.up * (1.9f * scaleMul), amount, crit);
            }
            flashUntil = Time.time + 0.06f;   // round 6: shorter, and the flash material is now a low cold white
            if (hp <= 0) { Die(from); return true; }

            Vector3 away = Pos - from; away.y = 0; away = away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward;
            lastHitFrom = -away;
            if (tideTravel > 0 && stagger)
            {
                if (Immovable || enraged || (Unflinching && Time.time < staggerFreeAt)) return false;
                float recover = Unflinching ? .45f : .9f;
                Flinch(away, 0, recover);
                if (state != State.Flinch) return false;
                tideAge = 0;
                tideOffset = away * tideTravel * (Unflinching ? .35f : 1f);
                tideRecovery = recover;
                if (Unflinching) { StaggersTaken++; staggerFreeAt = Time.time + recover + StaggerImmune; }
                flinchFreeAt = Time.time + HordeFlinchGap;
                cooldownUntil = Mathf.Max(cooldownUntil,Time.time + recover);
                return false;
            }
            if (tideRecovery > 0) return false;
            if (!OldFlinch)
            {
                bool canShowHit = state == State.Chase && !NamedEnrageShouting && moves != null && !moves.legacy && !moves.staggerOnly;
                React(away, stagger, knockback);
                // The poise/cancel rules still own gameplay. A cosmetic flinch or parry never interrupts a tell.
                // review R1 (2026-12-09): keep ordinary hit gestures from interrupting strides or chaining under sustained hits.
                if (canShowHit && state == State.Chase && (!UsesGroundedGait ||
                    lastMove < .3f && anim.CanStride && Time.time >= flinchFreeAt))
                {
                    PlayGesture(Reaction(lastHitFrom, false));
                    if (UsesGroundedGait) flinchFreeAt = Time.time + HordeFlinchGap;
                }
                return false;
            }
            bool heavyKind = kind.elite || kind.boss || kind.captain;
            if (heavyKind)
            {
                poiseDmg += amount;
                bool ironBreak = stagger && !kind.boss && Battle.Build != null && Battle.Build.Dominion(Domain.Iron, 6);
                if (poiseDmg >= kind.poise || ironBreak)
                {
                    poiseDmg = 0;
                    Flinch(away, knockback * 0.35f, 0.45f);
                }
            }
            // round 23: an enraged pursuer is not knocked out of its swing (a stalled hero killed thousands and was never hit:
            // every wind-up was broken by the next blow)
            else if (!enraged && (stagger || state != State.Tell || timer < hitTime * 0.5f))
            {
                // a committed swing (past half its tell) is only broken by staggering blows
                Flinch(away, knockback, stagger ? 0.55f : 0.32f);
            }
            return false;
        }

        // ------------------------------------------------------------------ round 29 (owner: "they can't hit me at all if
        // they constantly take damage"): hits no longer cancel every attack. -oldflinch keeps round 28's rules (the duel test).
        public static readonly bool OldFlinch = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-oldflinch") >= 0;
        /// Bosses, lords, the Champion/Tyrant, elites, captains (Oath-bearers are captains), the Warden and brutes: no flinch
        /// from ordinary hits at all.
        public bool Unflinching => kind != null && (Rank > 0 || kind.id == "brute" || kind.id == "fiend" || kind.id == "gargoyle" || kind.id == "behemoth");
        public const float StaggerImmune = 4f, HordeFlinchGap = 1.5f;
        /// Round 31 (owner note 5: "when i hit the regent looks like i'm pushing him"): the Pale Regent, every boss and Lord,
        /// the Warden and the Champion / Tyrant are never moved by hits, knockback or the hero walking into them; their
        /// staggers play in place, the horde steps round them and the hero is kept out of them instead.
        public bool Immovable => kind != null && (Rank >= 3 || kind.id == "champion" || kind.behaviour == "regent");
        public static float ImmovablePushed;   // autotest: metres a boss was moved by hits or bodies (must stay 0)
        internal float staggerFreeAt, flinchFreeAt;
        /// Duel test counters (per body): attacks started, attacks that reached their blow, blows that hit the hero, wind-ups
        /// broken by a hit.
        public int atkStarted, atkStruck, atkLanded, atkBroken;
        internal TwoHandGrip grip2; internal float castUntil, lastMove;
        /// Round 30b: the fitted weapon's transform (GM_Weapon), for VFX's blade arcs.
        public Transform WeaponT => weapon != null && weapon.Length > 0 && weapon[0] ? FindWeaponRoot(weapon[0].transform) : null;
        static Transform FindWeaponRoot(Transform t) { for (var x = t; x; x = x.parent) if (x.name == "GM_Weapon") return x; return t; }   // round 30: the Regent's two-hand grip, off while he casts
        public static int StaggersTaken;   // explicit staggers on the unflinching (test)

        void React(Vector3 away, bool stagger, float knockback)
        {
            if (enraged) return;   // round 23: an enraged pursuer is never knocked out of its swing
            // an explicit stagger: a skill or effect flagged as staggering (Cleave, Iron's shockwave, a ward burst...), not the
            // hero's own weapon blow (a heavy swing is still a weapon blow)
            bool explicitStagger = stagger && !Skills.WeaponBlow;
            if (Unflinching)
            {
                // Iron's Dominion "Unbroken Line": "Your strikes also stagger elites and break their attacks" (not bosses)
                bool ironBreak = !kind.boss && (stagger || Skills.WeaponBlow) && Battle.Build != null && Battle.Build.Dominion(Domain.Iron, 6);
                if ((explicitStagger || ironBreak) && Time.time >= staggerFreeAt)
                {
                    StaggersTaken++;
                    Flinch(away, knockback * 0.35f, 0.45f);
                    staggerFreeAt = Time.time + 0.45f + StaggerImmune;   // then immune for 4 s
                }
                return;
            }
            // horde bodies: a wind-up, once started, is only broken by an explicit stagger; a flinch at most once per 1.5 s
            if (Time.time < flinchFreeAt) return;
            if (state == State.Tell && !explicitStagger) return;
            Flinch(away, knockback, explicitStagger ? 0.55f : 0.32f);
            flinchFreeAt = Time.time + HordeFlinchGap;
        }

        /// Round 20 (the mace): a struck horde foe stops for `sec` (cannot move or attack), even mid-swing, and plays
        /// Synty's stagger. Captains, elites, Wardens and lords never get here (Skills.HitOne gives them +15% instead).
        public static int Staggers, BleedKills;   // autotest (round 20)
        internal float nextDrip;                   // round 20: the Bleed drip effect, twice a second at most
        public void Stagger(float sec)
        {
            if (!Alive || NamedEnrageSteps > 0 || state == State.Rising || state == State.Dead) return;
            // round 29: the mace's blow is an ordinary hit: it never breaks a wind-up, and stops a body at most once per 1.5 s
            if (!OldFlinch && (Unflinching || state == State.Tell || Time.time < flinchFreeAt)) return;
            if (!OldFlinch) flinchFreeAt = Time.time + Mathf.Max(HordeFlinchGap, sec);
            Staggers++;
            ReleaseToken();
            bool already = state == State.Flinch;
            state = State.Flinch; timer = Mathf.Max(already ? timer : 0f, sec);
            staggerUntil = Time.time + sec;
            var c = Library.Clip(Reaction(lastHitFrom, true));
            if (anim && c != null && c.clip) anim.Play(c.clip, 0.03f, Mathf.Clamp(0.75f / sec, 1f, 2.2f));   // the recoil (first ~0.75 s of the take) inside the stop
            cooldownUntil = Mathf.Max(cooldownUntil, Time.time + sec + 0.25f);
        }

        void Flinch(Vector3 away, float knockback, float dur)
        {
            if (state == State.Rising || NamedEnrageSteps > 0) return;
            if (state == State.Tell) atkBroken++;
            ReleaseToken();
            state = State.Flinch; timer = dur;
            knock = Immovable ? Vector3.zero : away * knockback / 0.18f;   // round 31: the stagger plays in place on bosses
            if (anim) anim.Play(Library.AnimClip(Reaction(-away, false)), 0.05f, 1.15f);
            cooldownUntil = Mathf.Max(cooldownUntil, Time.time + 0.4f);
        }

        public void Die(Vector3 from)
        {
            if (AutoPilot.StoreEnemiesUnkillable || AutoPilot.StoreKeepsEnemy(this)) return;
            if (aimFx) { FxPool.Stop(aimFx, 0f); aimFx = null; }
            if (rankFx) { FxPool.Stop(rankFx, 0f); rankFx = null; }
            ClearTrims();
            if (state == State.Dead) return;
            ReleaseToken();
            TellGlow(-1f);
            DropHeld();
            state = State.Dead;
            diedAt = Time.time;
            SetMat(0);   // the body falls in its own colours, not stuck on the white hit flash
            Vector3 toSource = from - Pos; toSource.y = 0;
            bool fromFront = Vector3.Dot(transform.forward, toSource) >= 0;
            // hit from the front falls backwards
            string death = fromFront ? "e_death_b" : "e_death_f";
            if (moves != null && !moves.legacy && moves.id != "regent")
            {
                if (moves.sides)
                {
                    float side = Vector3.Dot(transform.right, toSource);
                    death = moves.deaths[Mathf.Abs(side) > Mathf.Abs(Vector3.Dot(transform.forward, toSource))
                        ? (side < 0 ? 3 : 2) : (fromFront ? 0 : 1)];
                }
                else if (moves.id != "wraith") death = moves.deaths[Variation(moves.deaths.Length)];
            }
            var clip = Library.Clip(death) ?? Library.Clip("e_death_b");
            float len = clip != null && clip.clip ? clip.clip.length : 1.3f;
            float land = clip != null && clip.hit > 0 ? clip.hit : len * 0.85f;
            landsAt = diedAt + land;
            timer = len + 0.9f;   // lie on the ground, then fade
            if (anim && clip != null) anim.Play(clip.clip, 0.06f, 1f, 0f, true);
            Battle.OnEnemyKilled(this);
        }

        float slowShare, slowUntil, chaseRate = 1f;
        internal float MoveSpeedShare => chaseRate * (Time.time < slowUntil ? 1f - slowShare : 1f);

        // Reapplying a slow refreshes the one movement modifier. Chill is independent.
        public void ApplySlow(float share, float seconds)
        {
            if (!Alive || share <= 0f || seconds <= 0f) return;
            slowShare = Mathf.Clamp01(share);
            slowUntil = Time.time + seconds;
        }

        public void ApplyChill(int stacks)
        {
            if (!Alive || kind.boss && Random.value < 0.5f) return;
            chill = Time.time > chillUntil ? stacks : chill + stacks;
            chillUntil = Time.time + 3f + Stats.ChillLonger;   // round 17: Biting Cold
            int need = FreezeThreshold;
            if (chill >= need)
            {
                // Deeds + Setups A3 (hidden, never on screen): with a Frost setup in play a Lord or the Regent rests from
                // freezing for Setups.BossFreezeRest seconds after it thaws; the stacks wait one short of the freeze.
                if (kind.boss && Setups.BossFreezeGuard && Time.time < bossFreezeRestUntil) { chill = need - 1; return; }
                if (need == 3 && !Frozen && chill == 3) Battle.Build.LogBonus(Domain.Frost, 3, "froze a foe at three stacks");
                chill = 0;
                if (!Frozen) frozeAt = Time.time;
                frozenUntil = Time.time + (kind.boss ? 0.6f : kind.elite || kind.captain ? 1.0f : 1.8f);
                if (kind.boss) bossFreezeRestUntil = frozenUntil + Setups.BossFreezeRest;
                if (state == State.Tell)
                {
                    if (kind.boss) Setups.NoteBossTellFrozen();   // A3 ledger: Lord / Regent tells cancelled by a freeze
                    ReleaseToken(); state = State.Chase;
                }
            }
        }
        float bossFreezeRestUntil;

        /// The wind-up warning, k = 0..1 through the tell (-1 = off). Only the weapon glows (deep red, rising), plus a
        /// red glint at the striking hand for enemies without a weapon prop and, larger, for captains, elites and bosses.
        internal void TellGlow(float k)
        {
            // owner (after playtest): "keep the glow only on elites captains and bosses": plain soldiers wind up unlit
            bool big = kind != null && (kind.captain || kind.elite || kind.boss);
            bool on = k >= 0f && big;
            if (kind != null && kind.behaviour == "regent")
            {
                if (visualRenderers != null)
                    foreach (var r in visualRenderers)
                    {
                        if (!r || r.name != "RegentBladeGlow") continue;
                        overlayBlock ??= new MaterialPropertyBlock();
                        r.GetPropertyBlock(overlayBlock, 0);
                        // BattleRegent's phase tint is authored on the edge renderer.
                        bool final = overlayBlock.HasColor("_EmissionColor");
                        var tint = final ? overlayBlock.GetColor("_EmissionColor") : Battle.RegentEdgeLight;
                        overlayBlock.SetVector("_CombatColor", on ? tint * Mathf.Lerp(1f, 2.2f, k) : tint);
                        r.SetPropertyBlock(overlayBlock, 0);
                    }
            }
            else if (weapon != null && weapon.Length > 0 && (on || glowing))
            {
                if (on && Library.I.combatOverlay)
                    weaponDraws ??= CreateDraws(weapon, Library.I.combatOverlay, "Weapon tell overlay");
                ShowDraws(weaponDraws, on && !hidden);
                if (on && weaponDraws != null)
                {
                    overlayBlock ??= new MaterialPropertyBlock();
                    overlayBlock.Clear();
                    overlayBlock.SetVector("_CombatColor", TellRed * Mathf.Lerp(.3f, 1f, k));
                    foreach (var draw in weaponDraws) if (draw) draw.SetPropertyBlock(overlayBlock);
                }
            }
            glowing = on;
            bool wantGlint = on && strikeHand && kind.behaviour != "regent";   // round 30: no red glint on the Regent
            if (wantGlint)
            {
                if (!glint) glint = FxPool.Play("e_tell_glint", strikeHand.position, Quaternion.identity, kind.boss ? 1.8f : big ? 1.25f : 1f, 3f);
                if (glint) glint.transform.position = strikeHand.position;
            }
            else if (glint) { FxPool.Stop(glint, 0.15f); glint = null; }
        }

        public void ApplyCurse(float seconds)
        {
            if (!Alive) return;
            curseUntil = Mathf.Max(curseUntil, Time.time + seconds);
            if (!mark) mark = FxPool.Play("curse_mark", Pos, Quaternion.identity, BodyScale, 30f, default, transform);
        }
        public void ApplyBleed(float dps, float seconds) { if (!Alive) return; bleedDps = Mathf.Max(Bleeding ? bleedDps : 0, dps); bleedUntil = Mathf.Max(bleedUntil, Time.time + seconds); }

        internal void ReleaseToken() { if (hasToken) { hasToken = false; Horde.tokens--; } }

        /// The death fall and fade; returns false when the body is gone.
        internal bool TickDead(float dt)
        {
            float fadeStep = moves != null && moves.glide ? 2f : 1f;
            float beforeFade = Mathf.Max(0f, timer - 1f);
            timer -= dt + Mathf.Max(0f, dt - beforeFade) * (fadeStep - 1f);
            if (timer < 1.0f)
            {
                fadeT = 1f - Mathf.Clamp01(timer / 1.0f);
                if (fadeT > 0f)
                {
                    matFlash = true;
                    Dissolve(fadeT);
                }
                transform.position += Vector3.down * dt * 0.35f;
            }
            if (timer <= 0)
            {
                All.Remove(this);
                matFlash = false;
                return false;
            }
            return true;
        }
    }

    /// A separate draw of every submesh, including rigid props and multi-slot skins.
    public static class EnemyOverlayDraw
    {
        public static Renderer Create(Renderer source, Material material, string label)
        {
            var skin = source as SkinnedMeshRenderer;
            var mesh = skin ? skin.sharedMesh : source.GetComponent<MeshFilter>()?.sharedMesh;
            if (!mesh || mesh.subMeshCount == 0) return null;
            var node = new GameObject(label) { layer = source.gameObject.layer };
            node.transform.SetParent(source.transform, false);
            Renderer draw;
            if (skin)
            {
                var copy = node.AddComponent<SkinnedMeshRenderer>();
                copy.sharedMesh = mesh;
                copy.bones = skin.bones;
                copy.rootBone = skin.rootBone;
                copy.localBounds = skin.localBounds;
                copy.quality = skin.quality;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                    copy.SetBlendShapeWeight(i, skin.GetBlendShapeWeight(i));
                draw = copy;
            }
            else
            {
                node.AddComponent<MeshFilter>().sharedMesh = mesh;
                draw = node.AddComponent<MeshRenderer>();
            }
            var layers = new Material[mesh.subMeshCount];
            System.Array.Fill(layers, material);
            draw.sharedMaterials = layers;
            draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            draw.receiveShadows = false;
            return draw;
        }
    }

}
