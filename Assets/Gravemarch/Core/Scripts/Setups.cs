// Owner: stream A (Deeds + Setups, round A2, 18 Dec). The setups: how a march begins.
// Per hero: the plain start (Oathsworn / Unbound), four Domain setups and the two rule setups (both heroes).
// A Domain setup puts its skill in a free slot at march start: no Domain points, no card opened early, and its Domain
// enters the card deal the normal way (points or the attacked land; the owner cut "cards from the first battle").
// Which setups are open is worked out from the Deeds (nothing new is stored): a Domain setup opens with the first
// finished Path on its banner with that hero; a rule setup with the Feat that names it (DeedDef.OpensSetup).
// The march's setup rides MarchRun.Checkpoint.setup, so Continue restores it; saves from before setups read as plain.
// Test starts take -setup <id> (StartHeroForTest, every AutoPilot, Quick Play, the debug panel, the sandbox).
// Setups are off under -oldstart, -legacyanim and -oldknight, so old comparison clips still run.
// The main-attack effects (A3), bone plates (A4), colours and looks (B lane) hang off the seams at the end of this file,
// in SetupFx.cs and in SetupLooks.cs. The rule setups' rules (A8) are in Setups.Rules.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public enum SetupKind { Plain, Domain, Rule }

    public sealed class SetupDef
    {
        /// Stable id (saved in the march checkpoint and the Deeds file's last setup): never rename one once shipped.
        public string Id;
        public string Name;
        /// "knight" or "sorcerer"; "" = both heroes (the rule setups).
        public string Hero = "";
        public SetupKind Kind;
        /// Domain setups: the setup's Domain (its banner on the DEEDS page).
        public Domain Domain;
        /// Domain setups: the skill put in a free slot at march start. Null for the others.
        public string StarterId;

        public bool Plain => Kind == SetupKind.Plain;
        public bool Rule => Kind == SetupKind.Rule;
        public bool HasDomain => Kind == SetupKind.Domain;
        public bool For(string hero) => Hero == "" || Hero == hero;
        public override string ToString() => Id;
    }

    public static partial class Setups
    {
        public const string Oathsworn = "oathsworn", Unbound = "unbound";
        public const string Rimebound = "rimebound", Headsman = "headsman", RedMarshal = "redmarshal", Gravebreaker = "gravebreaker";
        public const string WinterSworn = "wintersworn", WitchMarked = "witchmarked", TideCaller = "tidecaller", BoneReader = "bonereader";
        public const string Penitent = DeedsCatalogue.PenitentSetup, LoneHand = DeedsCatalogue.LoneHandSetup;
        public const string Flag = "-setup";

        const string Knight = DeedsCatalogue.Knight, Sorcerer = DeedsCatalogue.Sorcerer;

        // Display order per hero: plain, Frost, Hex, Blood, Bone, then the rule setups.
        static readonly SetupDef[] all =
        {
            new() { Id = Oathsworn, Name = "Oathsworn", Hero = Knight, Kind = SetupKind.Plain },
            new() { Id = Rimebound, Name = "Rimebound", Hero = Knight, Kind = SetupKind.Domain, Domain = Domain.Frost, StarterId = "rimesweep" },
            new() { Id = Headsman, Name = "Headsman", Hero = Knight, Kind = SetupKind.Domain, Domain = Domain.Hex, StarterId = "markingthrust" },
            new() { Id = RedMarshal, Name = "Red Marshal", Hero = Knight, Kind = SetupKind.Domain, Domain = Domain.Blood, StarterId = "rendingflurry" },
            new() { Id = Gravebreaker, Name = "Gravebreaker", Hero = Knight, Kind = SetupKind.Domain, Domain = Domain.Bone, StarterId = "bonebreaker" },
            new() { Id = Unbound, Name = "Unbound", Hero = Sorcerer, Kind = SetupKind.Plain },
            new() { Id = WinterSworn, Name = "Winter-Sworn", Hero = Sorcerer, Kind = SetupKind.Domain, Domain = Domain.Frost, StarterId = "hoarfrost" },
            new() { Id = WitchMarked, Name = "Witch-Marked", Hero = Sorcerer, Kind = SetupKind.Domain, Domain = Domain.Hex, StarterId = "witchmark" },
            new() { Id = TideCaller, Name = "Tide-Caller", Hero = Sorcerer, Kind = SetupKind.Domain, Domain = Domain.Blood, StarterId = "redtide" },
            new() { Id = BoneReader, Name = "Bone-Reader", Hero = Sorcerer, Kind = SetupKind.Domain, Domain = Domain.Bone, StarterId = "charnelskull" },
            new() { Id = Penitent, Name = "The Penitent", Kind = SetupKind.Rule },
            new() { Id = LoneHand, Name = "The Lone Hand", Kind = SetupKind.Rule },
        };

        /// Every setup, both heroes (12 ids).
        public static IReadOnlyList<SetupDef> All => all;

        /// The hero's setups in picker order: plain, the four Domain setups, the two rule setups.
        public static IEnumerable<SetupDef> For(string hero) => all.Where(s => s.For(HeroKey(hero)));

        public static SetupDef Find(string id) =>
            string.IsNullOrEmpty(id) ? null : Array.Find(all, s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase));

        /// The hero's own setup with this id, or the hero's plain start (unknown id, another hero's setup, "", null).
        public static SetupDef Resolve(string hero, string id)
        {
            var setup = Find(id);
            return setup != null && setup.For(HeroKey(hero)) ? setup : PlainFor(hero);
        }

        public static SetupDef PlainFor(string hero) => HeroKey(hero) == Sorcerer ? all[5] : all[0];

        static string HeroKey(string hero) => string.Equals(hero, Sorcerer, StringComparison.OrdinalIgnoreCase) ? Sorcerer : Knight;

        // ---------------------------------------------------------------- open or locked (worked out from the Deeds)

        /// The Feat that opens a rule setup (read from the Deeds catalogue, never typed here).
        public static DeedDef OpenedBy(SetupDef setup) =>
            setup == null || !setup.Rule ? null : DeedsCatalogue.OfKind(DeedKind.Feat).FirstOrDefault(d => d.OpensSetup == setup.Id);

        /// Open for this hero: the plain start always; a Domain setup once any Path on its banner is finished with that
        /// hero; a rule setup once its Feat is done.
        public static bool Unlocked(string hero, SetupDef setup)
        {
            hero = HeroKey(hero);
            if (setup == null || !setup.For(hero)) return false;
            return setup.Kind switch
            {
                SetupKind.Plain => true,
                SetupKind.Domain => DeedsCatalogue.BannerStarted(hero, setup.Domain, DeedsStore.IsDone),
                _ => OpenedBy(setup) is DeedDef feat && DeedsStore.IsDone(feat.Id),
            };
        }

        public static bool Unlocked(string hero, string id) => Find(id) is SetupDef setup && Unlocked(hero, setup);

        /// The setup's banner is full with this hero (every Path on it finished): the setup then wears its own look (B3).
        public static bool BannerFull(string hero, SetupDef setup) =>
            setup != null && setup.HasDomain && setup.For(HeroKey(hero)) &&
            DeedsCatalogue.BannerFull(HeroKey(hero), setup.Domain, DeedsStore.IsDone);

        /// Why a setup is locked, in one sentence (the picker and the DEEDS page show it). Null when it is open to all.
        public static string LockSentence(string hero, SetupDef setup)
        {
            if (setup == null || setup.Plain) return null;
            if (setup.Rule) return OpenedBy(setup)?.Sentence;
            return $"Finish any {setup.Domain} Path with the {DeedsCatalogue.HeroName(HeroKey(hero))}.";
        }

        /// Open setups per hero, in picker order (the picker and the sandbox's "pick any" read this).
        public static IEnumerable<SetupDef> Open(string hero) => For(hero).Where(s => Unlocked(hero, s));

        // ---------------------------------------------------------------- the setup in play

        /// Setups are off in the old comparison modes (-oldstart, -legacyanim, -oldknight): every start is plain.
        public static bool Disabled => Stats.OldStart || Hero.LegacyAnim || legacyAnimFlag || HeroKit.OldKnight;
        static readonly bool legacyAnimFlag = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-legacyanim");

        /// -setup <id> on the command line (test starts), or "" when absent or unknown. Read once.
        public static string FlagId => flagId ??= ReadFlag();
        static string flagId;
        static string ReadFlag()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.FindIndex(args, a => string.Equals(a, Flag, StringComparison.OrdinalIgnoreCase));
            if (at < 0) return "";
            if (at + 1 >= args.Length || Find(args[at + 1]) == null)
            {
                Debug.LogWarning($"[Setups] {Flag} needs one of: {string.Join(", ", all.Select(s => s.Id))}. Ignored.");
                return "";
            }
            return Find(args[at + 1]).Id;
        }
        static string FlagOrNull => string.IsNullOrEmpty(FlagId) ? null : FlagId;

        /// The setup of the march (or quick battle) being played, for the current hero. Never null: plain when none.
        /// A campaign with no march (the sandbox) takes the -setup flag.
        public static SetupDef Current
        {
            get
            {
                string hero = HeroKit.Current.id;
                if (Disabled) return PlainFor(hero);
                var campaign = GM.I ? GM.I.campaign : null;
                string id = campaign?.SetupId;
                if (string.IsNullOrEmpty(id) && campaign?.march == null) id = FlagOrNull;
                return Resolve(hero, id);
            }
        }

        public static string CurrentId => Current.Id;

        /// The setup this battle began with (read once at battle start; the effect code reads this, not Current). Null
        /// before the first battle.
        public static SetupDef ThisBattle { get; private set; }

        /// One line for logs and the bots' march notes.
        public static string Describe(SetupDef setup) => setup == null ? "plain" :
            $"{setup.Id} ({setup.Name}{(setup.StarterId != null ? ", starts with " + BuildData.Skill(setup.StarterId)?.name : "")})" +
            (Disabled ? " [setups off in this mode]" : "");

        // ---------------------------------------------------------------- march start

        /// Puts a setup's skill in a free slot of a fresh build: level 1, no points, no card opened. No-op for the plain and
        /// rule setups, a skill already held, a full build or a skill this hero is not dealt. Returns true when added.
        public static bool GrantStarter(Build build, SetupDef setup)
        {
            if (build == null || setup?.StarterId == null) return false;
            var skill = BuildData.Skill(setup.StarterId);
            if (skill == null || !HeroKit.CanDeal(skill))
            {
                Debug.LogWarning($"[Setups] {setup.Id}: the {HeroKit.Current.name} is not dealt {setup.StarterId}; no skill given.");
                return false;
            }
            if (build.Owned(skill.id) != null || build.skills.Count >= Build.Slots) return false;
            build.skills.Add(new OwnedSkill { def = skill });
            return true;
        }

        /// A new march begins (BEGIN, START ANEW, March again, a test start). requested: the picker's choice (A6), the
        /// previous march's setup (March again), or null = the -setup flag, else plain. A normal player can only begin
        /// with an open setup; test starts (flag, bots, sandbox) may take any. The setup is stored in the march checkpoint.
        internal static SetupDef BeginMarch(Campaign campaign, string requested)
        {
            if (campaign == null) return null;
            string hero = campaign.HeroId, source = requested != null ? "chosen" : FlagOrNull != null ? Flag : "default";
            var setup = Disabled ? PlainFor(hero) : Resolve(hero, requested ?? FlagOrNull);
            if (!Disabled && (requested ?? FlagOrNull) is string asked && !setup.Id.Equals(asked, StringComparison.OrdinalIgnoreCase))
                Debug.LogWarning($"[Setups] {asked} is not a setup of the {DeedsCatalogue.HeroName(hero)}; plain start.");
            if (requested != null && !TestStart && !Unlocked(hero, setup))
            {
                Debug.LogWarning($"[Setups] {setup.Id} is not open for the {DeedsCatalogue.HeroName(hero)} yet; plain start.");
                setup = PlainFor(hero);
            }
            campaign.SetupId = setup.Id;
            bool given = GrantStarter(campaign.build, setup);
            if (DeedsTriggers.Live) DeedsStore.SetLastSetup(hero, setup.Id);
            Debug.Log($"[Setups] march start hero={hero} setup={Describe(setup)} starter={(given ? setup.StarterId : "none")} " +
                $"source={source} open={Unlocked(hero, setup)}");
            return setup;
        }

        /// Quick Play's scratch campaign: the requested setup (debug panel), else the -setup flag, else the setup of the
        /// march quick play was opened from. Its skill is put in a free slot as at march start.
        internal static SetupDef BeginQuick(Campaign scratch, string requested, Campaign from)
        {
            if (scratch == null) return null;
            string hero = scratch.HeroId;
            string inherited = from != null && from.HeroId == hero ? from.SetupId : null;
            string already = scratch.SetupId;
            string id = requested ?? FlagOrNull ?? (string.IsNullOrEmpty(already) ? inherited : already);
            var setup = Disabled ? PlainFor(hero) : Resolve(hero, id);
            bool changed = setup.Id != already;
            scratch.SetupId = setup.Id;
            // A copy of a march already holds its setup's skill; a fresh scratch build gets it now.
            bool given = GrantStarter(scratch.build, setup);
            Debug.Log($"[Setups] quick play hero={hero} setup={Describe(setup)} starter={(given ? setup.StarterId : "none")}{(changed ? "" : " (kept)")}");
            return setup;
        }

        /// Test starts may begin with any setup (the -setup flag, the bots, clip capture, the sandbox exe).
        static bool TestStart
        {
            get
            {
#if GM_SANDBOX
                return true;
#else
                return FlagOrNull != null || AutoPilot.Requested() || ClipCapture.Requested() || DeedsStore.Mock;
#endif
            }
        }

        // ---------------------------------------------------------------- seams (filled by A3, A4; B through SetupFx)

        static bool hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            if (hooked) return;
            hooked = true;
            Forks.BattleStarted += BattleStarted;
        }

        /// Every battle start (Abilities.Reset): the setup is read once, the counters it owns start over (A3/A4 add theirs
        /// here) and the B lane warms its effects.
        static void BattleStarted()
        {
            ThisBattle = Current;
            ResetLedger();   // A3/A4: the weapon effects' counters, the second stroke's state and the bones start over
            Debug.Log($"[Setups] battle setup={Describe(ThisBattle)}");
            SetupFx.Prewarm(ThisBattle);
        }

        /// The Knight's heavy swing landed: the shared swing count (Hero.WeaponSwings) reached a Marshal's Cleave swing
        /// (every 3rd, every 2nd with Relentless / Quick Verdict) and the swing hit at least one foe. Same swing as the
        /// cleave and the big slash. The RMB heavy is not counted. A4: grow a bone plate (Bone setups).
        internal static void HeavySwingHit(Hero hero, int foesHit)
        {
            if (foesHit > 0 && !SorcererSetup) GrowBone(hero);   // A4: one bone a heavy swing (Setups.Bones.cs)
        }

        /// The Sorcerer's heavy (third) Staff Bolt cast landed: called once per cast, on its first hit (bolt or burst).
        /// A4: grow a bone plate (Bone setups).
        internal static void HeavyCastHit(Hero hero, Enemy foe)
        {
            if (SorcererSetup) GrowBone(hero);   // A4: one bone a heavy cast (Setups.Bones.cs)
        }

        // ---------------------------------------------------------------- A3: Frost, Blood and Hex on the weapon

        // Start values (P). The A9 sweep tunes these numbers only; no new rules. Per hero where the brief tunes them apart.
        /// Frost: Chill stacks each weapon hit adds (Frost 3 adds its own on top).
        public const int KnightFrostChill = 1, SorcererFrostChill = 1;
        /// Frost (hidden, never on screen): once a Lord or the Regent thaws, it cannot freeze again for this many seconds
        /// while a Frost setup is in play. Plain and other setups keep today's freeze rules.
        public const float BossFreezeRest = 6f;
        /// Blood: the share of a weapon hit's damage it heals (the card shows this number).
        public const float KnightBloodShare = .05f, SorcererBloodShare = .05f;
        /// Blood (hidden, never on screen): the setup's own heal limit, a share of full life each second. Apart from the
        /// shared life steal limit (Hero.LifeSteal), which it neither uses nor raises.
        public const float BloodLimitPerSecond = .03f;
        /// Hex: the second stroke lands this many seconds after the critical hit.
        public const float SecondStrokeDelay = .35f;
        /// Hex: the second stroke's share of the blow's damage. Knight: the swing (same shape, same place, same foe count);
        /// Sorcerer: a burst of SorcererStrokeRadius metres where the bolt struck, one per cast.
        public const float KnightStrokeShare = .35f, SorcererStrokeShare = .5f, SorcererStrokeRadius = 2f;
        /// Hex: the second stroke's push (a light shove).
        public const float StrokeKnock = .3f;
        /// The damage source the second stroke reports (battle damage share, the Knight bot's weapon ledger).
        public const string StrokeSource = "Second stroke";
        /// The heal source the Blood setup reports (battle ledger line, bots).
        public const string WeaponStealSource = "Weapon life steal";

        static bool Active(Domain domain) =>
            !Disabled && ThisBattle != null && ThisBattle.HasDomain && ThisBattle.Domain == domain;
        public static bool FrostOn => Active(Domain.Frost);
        public static bool BloodOn => Active(Domain.Blood);
        public static bool HexOn => Active(Domain.Hex);
        static bool SorcererSetup => ThisBattle != null && ThisBattle.Hero == Sorcerer;

        /// Frost setups only: a Lord or the Regent rests from freezing after it thaws (Enemy.ApplyChill). Hidden.
        internal static bool BossFreezeGuard => FrostOn;

        // The battle's ledger (logged at battle end; the bots read it): weapon swings / bolt casts, second strokes called,
        // foes they hit, Lord and Regent tells cancelled by a freeze, life the Blood setup healed.
        public static int Swings { get; private set; }
        public static int Strokes { get; private set; }
        public static int StrokeFoes { get; private set; }
        public static int BossTellsFrozen { get; private set; }
        public static float WeaponHealed { get; private set; }
        /// A4 (sweep): seconds of freeze the Frost setup's own weapon Chill caused (foes frozen by a weapon hit's stacks).
        public static float WeaponFreeze { get; private set; }

        static bool critSeen;          // a weapon hit of the open blow was a critical hit (never a second stroke's)
        static int swingSerial, strokeSwing = -1;

        static void ResetLedger()
        {
            Swings = Strokes = StrokeFoes = BossTellsFrozen = 0;
            WeaponHealed = WeaponFreeze = 0f;
            critSeen = false;
            ResetBones();   // A4
            ResetRules();   // A8: the Penitent's kill heal
            strokeSwing = -1;
            Skills.SecondStroke = Skills.WeaponSetup = false;
        }

        /// A freeze cancelled a Lord's or the Regent's tell (Enemy.ApplyChill), any setup.
        internal static void NoteBossTellFrozen() => BossTellsFrozen++;

        /// One blow of "your sword" / "your Staff Bolt" landed and hurt a foe (Skills.HitOne): the Knight's swing and mace ring,
        /// Marshal's Cleave and its shockwaves (Skills.WeaponSetup, decision D2: they count as "your sword"), every Staff Bolt
        /// hit (splits and the heavy burst too). Frost Chills the foe, Blood heals under its own limit, Hex marks the blow
        /// as critical so its caller can call the second stroke. A second stroke's hits Chill and heal like any blow but
        /// never mark a crit, so a second stroke never calls another.
        internal static void WeaponHit(Hero hero, Enemy foe, float damage, bool crit)
        {
            var setup = ThisBattle;
            if (Disabled || setup == null || !setup.HasDomain || !hero || hero.Dead || !foe) return;
            bool sorcerer = setup.Hero == Sorcerer;
            switch (setup.Domain)
            {
                case Domain.Frost:
                    if (foe.Alive)
                    {
                        float was = foe.frozenUntil;
                        foe.ApplyChill(sorcerer ? SorcererFrostChill : KnightFrostChill);
                        if (foe.frozenUntil > was) WeaponFreeze += foe.frozenUntil - Mathf.Max(Time.time, was);   // A4 sweep
                    }
                    break;
                case Domain.Blood:
                    if (damage > 0f)
                        WeaponHealed += hero.WeaponLifeSteal(damage * (sorcerer ? SorcererBloodShare : KnightBloodShare), BloodLimitPerSecond);
                    break;
                case Domain.Hex:
                    if (crit && !Skills.SecondStroke) critSeen = true;
                    break;
                default: return;   // Bone: the heavy swing / cast grows a bone (A4)
            }
            Vector3 aim = foe.Pos - hero.transform.position; aim.y = 0f;
            SetupFx.WeaponHit(setup, foe.Pos + Vector3.up * 1.1f, aim.sqrMagnitude > .01f ? aim.normalized : hero.transform.forward, crit);
        }

        /// A Knight weapon swing starts resolving (Hero.Resolve / ResolveTyped, the RMB heavy too): a new blow. Returns the
        /// swing's number; its cleave and shockwaves pass the same number, so one swing calls at most one second stroke.
        internal static int BeginSwing()
        {
            Swings++;
            critSeen = false;
            return ++swingSerial;
        }

        /// The swing's number while it resolves (Abilities.OnSwing captures it for the cleave's delayed waves).
        internal static int CurrentSwing => swingSerial;

        /// A Staff Bolt cast left the staff (SorcererCombat.CastBolt): the Sorcerer's "swing" in the ledger.
        internal static void NoteCast() => Swings++;

        /// Opens a blow inside a swing (the cleave, one shockwave ring): forget earlier crits.
        internal static void BeginBlow() => critSeen = false;

        /// Closes the blow: true when a Hex setup's weapon hit in it was critical (a second stroke's hits never count).
        internal static bool EndBlow()
        {
            bool crit = critSeen;
            critSeen = false;
            return crit && HexOn;
        }

        /// The shape a Knight second stroke repeats: the swing (arc or thrust, skill null) or the cleave / shockwave
        /// (skill set: an arc, or a circle for the mace cleave and the waves). Origin and aim are frozen at the blow.
        public struct Stroke
        {
            public Vector3 origin, aim;
            public bool line, circle;
            public float reach, arc, width, damage, knock;
            public int maxHits;
            public OwnedSkill skill;
            public WeaponType? type;
            public string move;
            public float extraCrit;
        }

        /// One second stroke per swing: true the first time this swing asks (and never while a second stroke resolves).
        public static bool ClaimStroke(int swing)
        {
            if (Skills.SecondStroke || swing == strokeSwing) return false;
            strokeSwing = swing;
            return true;
        }

        /// Hex (Knight): a blow of this swing was critical. Calls the second stroke SecondStrokeDelay later, same place and
        /// shape, KnightStrokeShare of the blow's damage. Returns true when called.
        internal static bool CallStroke(Hero hero, int swing, Stroke stroke)
        {
            if (!HexOn || SorcererSetup || !hero || !ClaimStroke(swing)) return false;
            Strokes++;
            var battle = Battle.I;
            var setup = ThisBattle;
            stroke.damage *= KnightStrokeShare;
            Battle.After(SecondStrokeDelay, () =>
            {
                if (!StrokeLive(battle, hero, setup)) return;
                RunStroke(setup, stroke);
            });
            return true;
        }

        /// The battle the stroke was called in still runs, with the same hero standing and the same setup.
        internal static bool StrokeLive(Battle battle, Hero hero, SetupDef setup) =>
            battle && Battle.I == battle && !battle.over && hero && Hero.I == hero && !hero.Dead && Horde.I && ThisBattle == setup;

        // stroke-begin (GMSetupsAudit.StrokeGuards scans this block: it never re-enters the swing's resolve)
        /// The Knight's second stroke: a plain Skills.Arc / Line / Area with the Skills.SecondStroke guard. It never runs the
        /// swing's resolve, so the swing counters (cleave count, relic swings, bot swing tallies) stay as they were. The
        /// sword's own rules still apply: Domain 3 hits, life steal, First Blow, the same foe count, kills.
        static int RunStroke(SetupDef setup, Stroke stroke)
        {
            bool measure = stroke.skill == null && AutoPilotStep8Knight.MeasureWeapon;
            float before = measure ? AutoPilotStep8Knight.WeaponLedger : 0f;
            var saved = Skills.SaveSwingState();
            int foes;
            Skills.SecondStroke = true;
            try
            {
                Skills.ClearSwing();
                if (stroke.skill == null)
                {
                    Skills.WeaponBlow = true;
                    Skills.SwingType = stroke.type; Skills.SwingMove = stroke.move; Skills.ExtraCrit = stroke.extraCrit;
                    foes = stroke.line
                        ? Skills.Line(stroke.origin, stroke.aim, stroke.reach, stroke.width, stroke.damage, stroke.knock, 0f, stroke.maxHits)
                        : Skills.Arc(stroke.origin, stroke.aim, stroke.reach, stroke.arc, stroke.damage, null, false, stroke.knock, maxHits: stroke.maxHits);
                }
                else
                {
                    Skills.WeaponSetup = true;
                    foes = stroke.circle
                        ? Skills.Area(stroke.origin, stroke.reach, stroke.damage, stroke.origin, stroke.skill, false, stroke.knock)
                        : Skills.Arc(stroke.origin, stroke.aim, stroke.reach, stroke.arc, stroke.damage, stroke.skill, false, stroke.knock);
                }
            }
            finally
            {
                Skills.SecondStroke = false;
                Skills.WeaponSetup = false;
                Skills.RestoreSwingState(saved);
            }
            if (measure) AutoPilotStep8Knight.WeaponHit(before);
            StrokeLanded(setup, stroke.origin, stroke.aim, stroke.reach * Stats.Area,
                stroke.circle ? 360f : stroke.line ? 0f : stroke.arc, foes, sorcerer: false);
            return foes;
        }
        // stroke-end

        /// Hex (Sorcerer): a depth-0 Staff Bolt hit was critical. True when this cast may call its second burst (one per cast).
        internal static bool ClaimBoltStroke()
        {
            if (!HexOn || !SorcererSetup || Skills.SecondStroke) return false;
            Strokes++;
            return true;
        }

        /// A second stroke resolved: count the foes it hit and let the B lane draw it (its own look, not Witchfall's).
        internal static void StrokeLanded(SetupDef setup, Vector3 origin, Vector3 aim, float reach, float arc, int foes, bool sorcerer)
        {
            StrokeFoes += foes;
            SetupFx.SecondStroke(setup, origin, aim, reach, arc, sorcerer);
        }

        /// Battle end (Battle.End): one ledger line for the bots (Lord tells frozen a minute, weapon healing a minute, the
        /// second stroke's share of swings and of damage).
        internal static void BattleEnded(Battle battle, bool won)
        {
            var setup = ThisBattle;
            if (!battle || setup == null) return;
            float minutes = Mathf.Max(1f / 60f, battle.time / 60f);
            float total = 0f, stroke = 0f;
            foreach (var kv in battle.KnightProofDamage)
            {
                total += kv.Value;
                if (kv.Key == StrokeSource) stroke = kv.Value;
            }
            int blood = Stats.Pt(Domain.Blood);
            // A4: the main attack's share of all damage (the sword, the bolt and its second stroke), the bones' ledger
            float main = 0f;
            string attackName = Battle.Build?.attack != null ? Battle.Build.Name(Battle.Build.attack) : null;
            foreach (var kv in battle.KnightProofDamage)
                if (kv.Key is "Sword" or "Weapon Attack" || kv.Key == StrokeSource || kv.Key == attackName) main += kv.Value;
            var hero = Hero.I;
            float bonesAvg = BonesHeldAverage(Time.time);
            Debug.Log(FormattableString.Invariant($"[Setups] ledger setup={setup.Id} won={won} time={battle.time:F1} ") +
                FormattableString.Invariant($"bossTellsFrozen={BossTellsFrozen} perMin={BossTellsFrozen / minutes:F2} ") +
                FormattableString.Invariant($"weaponHeal={WeaponHealed:F0} perMin={WeaponHealed / minutes:F1} bloodPoints={blood} ") +
                FormattableString.Invariant($"swings={Swings} strokes={Strokes} strokeShare={(Swings > 0 ? (float)Strokes / Swings : 0f):F3} strokeFoes={StrokeFoes} ") +
                FormattableString.Invariant($"strokeDamage={stroke:F0} strokeDamageShare={(total > 0f ? stroke / total : 0f):F3} ") +
                FormattableString.Invariant($"mainShare={(total > 0f ? main / total : 0f):F3} weaponFreeze={WeaponFreeze:F1} ") +
                FormattableString.Invariant($"bonesGrown={BonesGrown} bonesBroken={BonesBroken} bonesAvg={bonesAvg:F2} blowsThinned={BlowsThinned} ") +
                FormattableString.Invariant($"bonesSaved={BonesSaved:F0} floorBlows={FloorBlows} ") +
                FormattableString.Invariant($"lifeLost={(hero ? hero.damageTaken : 0)} flasks={(hero ? hero.flasksUsed : 0)} ") +
                FormattableString.Invariant($"killHeal={KillHealed:F0} killHeals={KillHeals} skills={Battle.Build?.skills.Count ?? 0}/{Build.Slots}"));
            AutoPilotSetupSweep.BattleEnded(battle, won, setup, total > 0f ? main / total : 0f, bonesAvg, minutes);
            ClearBones(hero);   // A4: the bones go at battle end
        }

        // ---------------------------------------------------------------- A3: the words (card, picker, STATS)

        /// The setup's one sentence under "YOUR SWORD" / "YOUR STAFF BOLT" (picker, Hall, STATS "Weapon attack"). Plain:
        /// none. Rule setups: A8. Hidden rules (limits, boss rest, "never calls another") never appear here.
        public static string Sentence(SetupDef setup)
        {
            if (setup == null || !setup.HasDomain) return null;
            bool sorcerer = setup.Hero == Sorcerer;
            return setup.Domain switch
            {
                Domain.Frost => sorcerer ? "Your Staff Bolts Chill the foes they hit." : "Your sword hits Chill foes.",
                Domain.Blood => sorcerer
                    ? $"Your Staff Bolts heal you for {Percent(SorcererBloodShare)} of their damage."
                    : $"Your sword hits heal you for {Percent(KnightBloodShare)} of their damage.",
                Domain.Hex => sorcerer
                    ? "When a Staff Bolt lands a critical hit, it bursts again where it struck."
                    : "When your sword lands a critical hit, the swing strikes again.",
                // A4: the cards' "third swing" / "third cast"; the bones' share, their number and what breaks one stay off screen
                Domain.Bone => sorcerer
                    ? "When your third Staff Bolt cast hits, a bone circles you to cut damage taken."
                    : "When your third swing hits, a bone circles you, cutting the damage you take.",
                _ => null,
            };
        }

        /// The picker's heading over the sentence (A6: the approved mock's "YOUR GREATSWORD").
        public static string SentenceHeading(SetupDef setup) => setup != null && setup.Hero == Sorcerer ? "YOUR STAFF BOLT" : "YOUR GREATSWORD";

        /// Rule setups (A8 makes them work; start values P): the Lone Hand's skill slots and main-attack bonus.
        public const int LoneHandSlots = 3;
        public const float LoneHandAttackBonus = .5f;

        /// A rule setup's one rule, as the picker, the Hall and the DEEDS page show it. Null for the other setups.
        public static string RuleSentence(SetupDef setup)
        {
            if (setup == null || !setup.Rule) return null;
            if (setup.Id == Penitent) return "No flask. Each kill heals you a little.";
            if (setup.Id == LoneHand)
                return $"{Words(LoneHandSlots)} skill slots, not {Words(Build.MaxSlots).ToLowerInvariant()}. " +
                    $"Your main attack deals {Percent(LoneHandAttackBonus)} more damage.";
            return null;
        }

        static string Words(int n) => n switch
        {
            2 => "Two", 3 => "Three", 4 => "Four", 5 => "Five", 6 => "Six", 7 => "Seven", 8 => "Eight", 9 => "Nine",
            _ => n.ToString(),
        };

        /// Blood setups: the STATS row "Weapon life steal" (value, source). False for every other setup. The limit is never shown.
        public static bool WeaponStealRow(SetupDef setup, out string value, out string source)
        {
            value = source = null;
            if (setup == null || !setup.HasDomain || setup.Domain != Domain.Blood) return false;
            value = Percent(setup.Hero == Sorcerer ? SorcererBloodShare : KnightBloodShare);
            source = $"{setup.Name}: {value}";
            return true;
        }

        static string Percent(float share) => Mathf.RoundToInt(share * 100f) + "%";

#if GM_SANDBOX
        /// Sandbox showroom (stream B, SandboxArena.SetupShowroom.cs, key O): play this setup's live effects (Chill, heal,
        /// second stroke, bones) in the running battle, not only its looks. Starts the per-battle counters over as a battle
        /// start does (the bones held are cleared). Null = plain.
        internal static void SetBattleSetupForSandbox(SetupDef def)
        {
            ClearBones(Hero.I);
            ThisBattle = def;
            ResetLedger();
            Debug.Log($"[Setups] sandbox setup={Describe(ThisBattle)}");
        }
#endif

        // ---------------------------------------------------------------- A3 editor test hooks (public: the editor assembly)

        /// Editor test: play this setup as the battle's (null = none), without a battle.
        public static void SetBattleForTest(SetupDef setup)
        {
            ThisBattle = setup;
            ResetLedger();
        }

        /// Editor test: a Hex setup's hit, crit or not, inside or outside a second stroke; returns what EndBlow says.
        public static bool CritCallsStrokeForTest(bool crit, bool insideStroke)
        {
            BeginBlow();
            bool keep = Skills.SecondStroke;
            Skills.SecondStroke = insideStroke;
            try { if (crit && !Skills.SecondStroke && HexOn) critSeen = true; }
            finally { Skills.SecondStroke = keep; }
            return EndBlow();
        }

        /// Editor test: runs a Knight second stroke's body now (no battle needed; with no horde it hits nobody). The caller
        /// checks that no swing counter moved.
        public static int RunStrokeForTest(Stroke stroke) => RunStroke(ThisBattle, stroke);

        /// Editor test: the shared swing count (Hero.WeaponSwings: the cleave and the heavy swing read it).
        public static int SwingCountForTest { get => Hero.WeaponSwings; set => Hero.WeaponSwings = value; }

        // ---------------------------------------------------------------- editor tests (public: the editor assembly)

        /// Editor test: a fresh march checkpoint with this setup, written and read back as Continue does (and once with
        /// the setup field removed, as a save from before setups). Returns (setup after Continue, setup of the old save,
        /// starter still held after Continue).
        public static (string continued, string oldSave, bool starterKept) RoundTripForTest(string hero, string setupId)
        {
            string previousHero = HeroKit.Current.id;
            try
            {
                HeroKit.Set(hero);
                var campaign = new Campaign { march = new MarchRun.Checkpoint() };
                campaign.march.deal = MarchDeal.Deal(new System.Random(7), sorcerer: campaign.HeroId == Sorcerer);
                var setup = Resolve(hero, setupId);
                campaign.SetupId = setup.Id;
                GrantStarter(campaign.build, setup);
                string json = campaign.ToJson();
                var continued = Campaign.FromJson(json);
                string old = System.Text.RegularExpressions.Regex.Replace(json, "\"setup\":\\s*\"[^\"]*\",?", "");
                var oldSave = Campaign.FromJson(old);
                bool kept = setup.StarterId == null || continued?.build.Owned(setup.StarterId) != null;
                return (continued == null ? null : Resolve(hero, continued.SetupId).Id,
                    oldSave == null ? null : Resolve(hero, oldSave.SetupId).Id, kept);
            }
            finally { HeroKit.Set(previousHero); }
        }
    }

    public partial class Campaign
    {
        string looseSetup;   // a campaign with no march checkpoint (quick play's fresh scratch, the sandbox)

        /// The march's setup id ("" = plain: a save from before setups, or no setup chosen). Stored in the checkpoint.
        internal string SetupId
        {
            get => march != null ? march.setup ?? "" : looseSetup ?? "";
            set { if (march != null) march.setup = value ?? ""; else looseSetup = value ?? ""; }
        }
    }
}
