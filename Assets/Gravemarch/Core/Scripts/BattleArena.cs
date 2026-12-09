using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 26 (step 5, round 2; spec r23_step5_spec section 3): the Arena, "The Gauntlet". No clock. 20 waves from the
    /// spec's table (both factions; stand-ins listed in docs/core_state_r26.md). A wave ends when everything on the field is
    /// dead; the next comes 5 s after the break (Wager after waves 5, 10, 15, then the banked cards one picker after
    /// another, then 5 s), or 45 s after the last wave started if the field is not clear by then. Waves 16-18 start 2 s
    /// apart with no break. Wave 20: the faction's Champion + 30 mixed. The entry build and conquest pick schedule set
    /// the XP budget. Banked picks open in the breaks and at victory.
    public partial class Battle
    {
        public bool arena;
        float nextFledCheck; int fled; readonly Dictionary<Enemy, float> offSince = new();
        /// World's stair mouths (where waves come up), far-side archer spots, graves/rifts. Stand-ins from the field's edge
        /// until Keep Terrace's markers exist.
        public Vector3[] stairs = new Vector3[0], archerSpots = new Vector3[0];
        public const int ArenaWaveCount = 20;
        internal int WaveCount =>
            MarchRun.Active ? MarchWaves.Current.waves.Length :
            ArenaWaveCount;
        public int wave;                     // the wave fighting now (or just cleared)
        float waveStart; bool waveCleared, breakOn, cardsPhase; float breakLeft = -1f; int multiUntil;
        readonly List<(float at, EnemyKind k, Vector3 p, int worth, float hpX, bool big, int portal, int wave)> spawnQueue = new();
        /// Round 29 (owner: "too little enemies per wave"): the wave table's horde counts are multiplied by this (elites,
        /// captains, the Warden, the Champion and the Tyrant stay as they are). -arenamul X overrides it for tests.
        public const float ArenaHordeMul = 1.6f;
        static readonly float HordeMul = ArenaMulArg();
        static float ArenaMulArg() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-arenamul"); return i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var m) ? m : ArenaHordeMul; }
        /// Round 29 (owner: "if a big pack of demons is coming, ... some kind of a portal"): a side that gets this many demons
        /// in one wave brings them through a portal at its stair top: open 1 s, the bodies stream out over 2 s, then it closes.
        public const int PortalAt = 15; public const float PortalOpen = Gravemarch.FX.GMFxPortal.OpenTime, PortalStream = 2f;
        /// VFX hook: a demon portal at a stair top (position, the way into the field, seconds it stays open after opening:
        /// the stream plus the last body's step out; VFX closes it in 0.5 s after that).
        public static Action<Vector3, Vector3, float> ArenaPortal;
        public static readonly List<string> PortalLog = new();   // test: one line per portal
        static bool IsBig(EnemyKind k) => k.boss || k.behaviour == "boss" || k.elite || k.captain || k.warden;
        public readonly List<int> wagers = new();   // indices into CurseText, in the order taken
        public static int TwoCardPicks;              // curse 4: the next three card picks show two cards
        public static readonly List<string> ArenaLog = new();   // autotest: one line per wave
        /// VFX hook: a wave starts (its number, the stair mouths it comes up).
        public static Action<int, Vector3[]> ArenaWaveStarted;
        static readonly int DieAtWave = DieArg();
        static int DieArg() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-arenadie"); return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out var n) ? n : -1; }
        public static readonly string[] CurseName = { "Swift Foes", "Heavy Blows", "Bitter Wounds", "Another Elite", "Thin Hands" };
        public static readonly string[] CurseText =
        {
            "Enemies move faster until the Arena ends. The Champion drops one more gear piece.",
            "Enemies hit harder until the Arena ends. The Champion's gear is one rarity better.",
            "You heal half as much until the Arena ends. The Champion's gear is one rarity better.",
            "Every wave brings one more elite. The Champion drops one more gear piece.",
            "Your next three card picks show two cards, not three. The Champion drops one more gear piece.",
        };
        /// What the Champion pays for the wagers taken: extra pieces and rarity steps (capped at Ancient by Gear).
        public int WagerExtraPieces => wagers.Count(i => i == 0 || i == 3 || i == 4);
        public int WagerRarity => wagers.Count(i => i == 1 || i == 2);
        bool Curse(int i) => wagers.Contains(i);

        // the faction's Arena kinds (stand-ins where the spec's kind has no body; see the state note)
        EnemyKind aArmoured, aBigBrute, aBehemoth, aWraith;
        // The proof sheets use these same visual variants and scales as the Arena.
        public static EnemyKind ArenaArmouredLook(bool host) => host
            ? EnemyKind.CinderBrute.With("fiend", "Cinder Legionary", new[] { "CinderLegionary" }, 1f, new[] { "CH_Fiend", "CH_Gargoyle" })
            : EnemyKind.Skeleton.With("armoured", "Grave Guard", new[] { "GraveGuard" }, 1.05f, new[] { "FantasySkeletons_02" }.Concat(EnemyKind.Skeleton.models).ToArray());

        public static EnemyKind ArenaBigBruteLook(bool host, EnemyKind heavy) => host
            ? heavy.With("brute", "Slag Golem", new[] { "CH_Golem" }, heavy.scale * 1.35f, heavy.models)
            : heavy.With("brute", "Tomb-bearer", new[] { "TombBearer" }, heavy.scale * 1.35f, heavy.models);

        void ArenaKinds()
        {
            aArmoured = ArenaArmouredLook(Host);
            if (Host)
            {
                aWraith = EnemyKind.CinderBrute.With("gargoyle", "Gargoyle", new[] { "CH_Gargoyle", "CH_Fiend" }, 1.12f);
                aWraith.hp = EnemyKind.CinderBrute.hp * 3f; aWraith.poise = 120f;   // round 27: Gargoyles come in fours (wave 3): a tough single target
                aBehemoth = EnemyKind.CinderBrute.With("fiend", "Cinder Fiend", new[] { "CH_Fiend", "CH_Gargoyle" }, 1.2f);
            }
            else
            {
                aArmoured.hp = EnemyKind.Skeleton.hp * 3f; aArmoured.poise = 40f; aArmoured.damage = EnemyKind.Skeleton.damage * 1.2f;
                aWraith = EnemyKind.GraveWraith;
                aBehemoth = EnemyKind.PaleBrute.With("behemoth", "Grave Behemoth", new[] { "Behemoth" }, 1.6f);
                aBehemoth.hp = EnemyKind.PaleBrute.hp * 8f; aBehemoth.poise = 200f; aBehemoth.captain = true; aBehemoth.xp = 20;
            }
            aBigBrute = ArenaBigBruteLook(Host, kHeavy);
            aBigBrute.hp = kHeavy.hp * 7f; aBigBrute.poise = 200f; aBigBrute.captain = true; aBigBrute.xp = 20;
            if (Host) { aBehemoth.hp = kHeavy.hp * 1.5f; }
        }
        EnemyKind Runner => kRunner ?? kHorde;
        EnemyKind Archer => kArcher ?? EnemyKind.GraveWraith;

        void BeginArena()
        {
            ArenaKinds();
            PortalLog.Clear();
            arenaPortalReservations = 0;
            wagers.Clear(); wagerOffered.Clear(); TwoCardPicks = 0; Hero.HealMul = 1f; ArenaLog.Clear();
            wave = 0; breakOn = false; cardsPhase = false; breakLeft = MarchRun.Active ? 0f : 3f; waveCleared = true; multiUntil = 0;
            GameState.BattleKind = "Arena"; GameState.ArenaWave = 0; GameState.ArenaWaves = WaveCount;
            GameState.ArenaBreak = !MarchRun.Active; GameState.ArenaBreakLeft = breakLeft; GameState.ArenaQueuedPicks = 0;
            GameState.ArenaWagers = new List<string>();
            GameState.ObjectiveText = MarchRun.Active ? "BREAK THE GUARD" : "THE GAUNTLET";
            if (MarchRun.Active)
            {
                GameEvents.Banner?.Invoke(provinceName.ToUpperInvariant(), lordDuel
                    ? $"Clear {WaveCount} waves of guards, then defeat the Lord."
                    : MarchRun.Current.Elite ? "Four waves. The Captain leads the last."
                    : MarchRun.Current.Lord != null ? "Three waves. The Lord joins the last."
                    : $"Clear {WaveCount} waves. Choose cards between waves.");
                return;
            }
            // Legacy conquest audit.
            GameEvents.Banner?.Invoke("THE GAUNTLET", "Clear the waves and defeat the Champion.");
            if (stairs.Length == 0) StandInStairs();
            Debug.Log($"[Arena] {stairs.Length} stairs, {archerSpots.Length} archer spots, {graves.Length} graves; faction {faction}");
        }

        /// Until Keep Terrace's markers exist: the four field-edge points nearest to the four sides round the centre (the
        /// hero start's side counted as south), and the far-side archer spots opposite the hero.
        void StandInStairs()
        {
            Vector3 c = centre; Vector3 fwd = heroStart - c; fwd.y = 0; if (fwd.sqrMagnitude < 1f) fwd = Vector3.back; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            var dirs = new[] { -fwd, right, fwd, -right };   // north (far), east, south (hero side), west
            var list = new List<Vector3>();
            foreach (var d in dirs)
            {
                Vector3 want = c + d * fieldRadius * 0.85f;
                Vector3 best = want; float bd = float.MaxValue;
                foreach (var e in edge) { float dd = (e - want).sqrMagnitude; if (dd < bd) { bd = dd; best = e; } }
                if (edge.Length == 0 || bd > 15f * 15f) { best = want; if (nav != null && nav.Snap(best, 8f, out var sp)) best = sp; best.y = Horde.GroundY(best, c.y); }
                list.Add(best);
            }
            stairs = list.ToArray();
            var far = c - fwd * fieldRadius * 0.8f; var sideR = right * 6f;
            archerSpots = new[] { far - sideR, far, far + sideR }.Select(p => { if (nav != null && nav.Snap(p, 8f, out var sp)) p = sp; p.y = Horde.GroundY(p, c.y); return p; }).ToArray();
        }

        // ------------------------------------------------------------------ the waves

        /// Spec section 3's table. (kind, count, where): where = "s0".."s3" a stair, "far" the archer spots, "all" every
        /// stair, "line:N" a line across stair N, "pincer" two opposite stairs.
        IEnumerable<(EnemyKind k, int n, string at)> WaveDef(int w) => Host ? DemonWave(w) : PaleWave(w);

        /// Round 27: the approved table (r27_round3_options.md section 1), Pale Court. Stairs: s0 far, s1 right, s2 the
        /// hero's side, s3 left; "far" the archer spots; "all" every stair; "line:N" a line across stair N.
        IEnumerable<(EnemyKind k, int n, string at)> PaleWave(int w)
        {
            switch (w)
            {
                case 1: yield return (kHorde, 8, "s0"); break;
                case 2: yield return (Runner, 8, "s1"); yield return (Runner, 8, "s3"); break;
                case 3: yield return (Archer, 12, "far"); yield return (kHorde, 10, "s0"); break;
                case 4: yield return (aArmoured, 20, "line:0"); break;
                case 5: yield return (kCaptain, 1, "s0"); yield return (kHorde, 20, "s1"); yield return (kHorde, 20, "s3"); break;
                case 6: yield return (Archer, 16, "all"); break;
                case 7: yield return (Runner, 12, "s1"); yield return (Archer, 8, "far"); break;
                case 8: yield return (aArmoured, 12, "line:1"); yield return (kHorde, 20, "s3"); break;
                case 9: yield return (kHorde, 35, "s1"); yield return (kHorde, 35, "s3"); break;
                case 10: yield return (kCaptain, 1, "s0"); yield return (aArmoured, 10, "line:0"); yield return (Archer, 6, "s1"); yield return (Archer, 6, "s3"); break;
                case 11: yield return (kElite, 1, "s0"); yield return (kHorde, 30, "s2"); break;
                case 12: yield return (kHorde, 25, "s1"); yield return (kHorde, 25, "s3"); yield return (Runner, 6, "s0"); break;
                case 13: yield return (Runner, 14, "s0"); yield return (aArmoured, 10, "line:2"); break;
                case 14: yield return (kElite, 1, "s1"); yield return (kElite, 1, "s3"); yield return (aArmoured, 24, "line:0"); break;
                case 15: yield return (kWarden, 1, "s0"); yield return (aArmoured, 8, "line:0"); break;
                case 16: yield return (kHorde, 25, "s1"); break;
                case 17: yield return (kHorde, 15, "s3"); yield return (Runner, 10, "s3"); break;
                case 18: yield return (aArmoured, 15, "line:0"); yield return (Archer, 10, "far"); break;
                case 19: yield return (kCaptain, 1, "s0"); break;
                case 20: yield return (kChampion, 1, "s0"); yield return (kHorde, 14, "s1"); yield return (Runner, 8, "s3"); yield return (aArmoured, 4, "line:2"); yield return (Archer, 4, "far"); break;
            }
        }

        /// Demon Arena roster. The Hurler uses the faction archer slot.
        IEnumerable<(EnemyKind k, int n, string at)> DemonWave(int w)
        {
            var garg = aWraith; var fiend = aArmoured;
            switch (w)
            {
                case 1: yield return (kHorde, 8, "s0"); break;
                case 2: yield return (kHorde, 24, "all"); break;
                case 3: yield return (garg, 4, "s0"); yield return (Archer, 4, "far"); break;
                case 4: yield return (fiend, 12, "line:0"); break;
                case 5: yield return (kCaptain, 1, "s0"); yield return (kHorde, 20, "s1"); yield return (kHorde, 20, "s3"); break;
                case 6: yield return (kElite, 1, "s0"); yield return (kHorde, 16, "s2"); break;
                case 7: yield return (garg, 3, "s1"); yield return (garg, 3, "s3"); yield return (kHorde, 16, "s0"); break;
                case 8: yield return (fiend, 5, "line:1"); yield return (kHorde, 15, "s3"); break;
                case 9: yield return (kHorde, 35, "s1"); yield return (kHorde, 35, "s3"); break;
                case 10: yield return (kCaptain, 1, "s0"); yield return (fiend, 10, "line:0"); yield return (kElite, 1, "s0"); break;
                case 11: yield return (kElite, 1, "s1"); yield return (kElite, 1, "s3"); yield return (kHorde, 30, "s0"); break;
                case 12: yield return (kHorde, 25, "s1"); yield return (kHorde, 25, "s3"); yield return (garg, 4, "s0"); break;
                case 13: yield return (garg, 8, "s1"); yield return (fiend, 8, "line:3"); break;
                case 14: yield return (kCaptain, 1, "s1"); yield return (kElite, 1, "s3"); yield return (kHorde, 20, "s0"); break;
                case 15: yield return (kCaptain, 1, "s1"); yield return (kCaptain, 1, "s3"); yield return (fiend, 8, "line:0"); break;
                case 16: yield return (kHorde, 25, "s0"); break;
                case 17: yield return (kHorde, 25, "all"); break;
                case 18: yield return (fiend, 15, "line:2"); yield return (garg, 10, "s0"); break;
                case 19: yield return (kCaptain, 1, "s0"); break;
                case 20: yield return (kChampion, 1, "s0"); yield return (kHorde, 14, "s1"); yield return (fiend, 8, "line:3"); yield return (garg, 8, "s2"); break;
            }
        }

        /// Fixed XP budget: the level reached at the end of wave w (fractional), and the XP between two levels.
        static float LevelAt(int w) => w <= 0 ? 1f : w <= 5 ? 1f + w : 6f + (w - 5) * (10f / 15f);
        // Retained for the Regent's existing court budget.
        static float CumXp(float lv) => 20f * lv * (lv - 1f);   // BuildData.XpToNext(l) = 40 l
        static float Weight(EnemyKind k) => k.boss || k.behaviour == "boss" ? 10f : k.elite || k.captain || k.warden ? 6f : k.id == "brute" || k.id == "fiend" || k.id == "gargoyle" || k.id == "armoured" ? 1.6f : 1f;

        void StartWave(int w)
        {
            wave = w; waveStart = time; waveCleared = false; breakOn = false; cardsPhase = false; breakLeft = -1f;
            GameState.ArenaWave = w; GameState.ArenaBreak = false; GameState.ArenaBreakLeft = 0f;
            GameState.ObjectiveText = w == ArenaWaveCount ? "SLAY THE CHAMPION" : "CLEAR THE WAVE";
            if (MarchRun.Active) { BeginMarchWave(w); return; }
            if (Curse(0)) Horde.SpeedMul = (1.15f + 0.04f * DK) * 1.2f;
            var groups = WaveDef(w).Select(g => (k: g.k, n: w == 1 || IsBig(g.k) ? g.n : Mathf.Max(1, Mathf.RoundToInt(g.n * HordeMul * Progression.ArenaBodies(taken))), at: g.at)).ToList();
            if (w == 12 || w == 16)
            {
                // These waves had no brute entries. Replace two scaled rank-and-file slots with one large brute.
                var donor = groups[0];
                groups[0] = (donor.k, Mathf.Max(0, donor.n - 2), donor.at);
                groups.Add((aBigBrute, 1, donor.at));
            }
            if (skulls > 0 && w == Progression.CaptainWave) AddSkullGroup(kCaptain, 1);
            if (skulls > 1 && w == Progression.EliteWave) AddSkullGroup(kElite, Progression.SkullEliteCount);
            void AddSkullGroup(EnemyKind kind, int n)
            {
                groups.Add((kind, n, "s1"));
                Debug.Log($"[Rules] {provinceName} skulls {skulls}, wave {w}, added {n} {kind.name}");
            }
            if (Curse(3) && w < ArenaWaveCount) groups.Add((kCaptain, 1, "s2"));   // curse: one more elite every wave
            // the wave's XP budget, shared by weight (the dead a necromancer raises again give none)
            // self-correcting: what is still owed to reach the table's level after this wave (a body lost to the crowd cap, a
            // raised corpse or rounding never leaves the hero a level short; first test: level 5 after wave 5, 15 at wave 20)
            // Overlapping waves can still have paying bodies on the field and waiting on the stairs.
            long outstanding = spawnQueue.Sum(q => (long)q.worth);
            foreach (var e in Enemy.All)
                if (e && e.Alive && !e.noXp && e.xpWorth > 0) outstanding += e.xpWorth;
            double fraction = (LevelAt(w) - 1f) / (LevelAt(ArenaWaveCount) - 1f);
            double budget = Math.Max(0d, RemainingBudget(fraction) - outstanding);
            float wsum = groups.Sum(g => Weight(g.k) * g.n);
            long paid = 0; double acc = 0d;
            float tt = (w - 1) / (float)(WaveCount - 1);
            float hpX = Progression.ArenaHealth(taken, tt) * TierHp;
            // round 29 (owner: "the enemies should come from 4 directions"): every wave splits its bodies across all four
            // stairs, specials included, one side after another so each side gets its share; a single elite, captain, Warden or
            // Champion picks a side by the seed. The table's "far" / "line:N" become the same placement at each side.
            int S = Mathf.Max(1, stairs.Length);
            var rng = new System.Random((AutoPilot.Seed >= 0 ? AutoPilot.Seed : 0) * 31 + provinceName.Length * 977 + w * 7919);
            int cursor = rng.Next(S);
            var plan = new List<(EnemyKind k, int side, string at, bool big)>();
            foreach (var (k, n, at) in groups)
                for (int i = 0; i < n; i++)
                {
                    bool big = IsBig(k);
                    int side = OldArena ? Mathf.Clamp(StairOf(at), 0, S - 1) : big && n == 1 ? rng.Next(S) : cursor++ % S;
                    plan.Add((k, side, at, big));
                }
            var sideCount = new int[S]; var sideSmall = new int[S];
            foreach (var x in plan) { sideCount[x.side]++; if (!x.big) sideSmall[x.side]++; }
            var portalSide = new bool[S];
            int room = crowdCap - LiveBodies() - arenaPortalReservations;
            for (int si = 0; si < S; si++)
            {
                if (!Host || OldArena || sideSmall[si] < PortalAt || room < sideSmall[si] ||
                    plan.Any(body => body.side == si && !body.big && !Horde.CanSpawn(body.k))) continue;
                portalSide[si] = true;
                room -= sideSmall[si];
                arenaPortalReservations += sideSmall[si];
            }
            var streamIdx = new int[S]; var smallIdx = new int[S];
            var groupSideIdx = new Dictionary<(int, string, EnemyKind), int>();
            var groupSideN = new Dictionary<(int, string, EnemyKind), int>();
            foreach (var x in plan) { var gk = (OldArena ? 0 : x.side, x.at, x.k); groupSideN.TryGetValue(gk, out int c0); groupSideN[gk] = c0 + 1; }
            int idx = 0;
            foreach (var (k, side, at, big) in plan)
            {
                acc += budget * Weight(k) / Mathf.Max(1f, wsum);
                int worth = (int)acc; acc -= worth;
                if (idx == plan.Count - 1) worth = (int)Math.Max(0L, (long)Math.Round(budget) - paid);
                var key = (OldArena ? 0 : side, at, k); groupSideIdx.TryGetValue(key, out int j); groupSideIdx[key] = j + 1;
                int nInGroupSide = groupSideN[key];
                Vector3 p; float delay; int portal = -1;
                if (OldArena) { p = WavePoint(at, j, nInGroupSide); delay = big ? 0.6f : 0.14f * j + (at == "far" ? 0.3f : 0f); }
                else if (portalSide[side] && !big)
                {
                    // through the portal: they step out of the ring at the stair top, streamed over 2 s once it is open
                    int q = smallIdx[side]++;
                    p = PortalPoint(side, q);
                    delay = PortalOpen + PortalStream * q / Mathf.Max(1f, sideSmall[side] - 1f);
                    portal = side;
                }
                else
                {
                    string at2 = at.StartsWith("line:") ? "line:" + side : "s" + side;
                    p = WavePoint(at2, j, nInGroupSide);
                    int q = streamIdx[side]++;
                    delay = big ? 0.6f : 0.14f * q;
                }
                spawnQueue.Add((time + delay + 0.005f * idx, k, p, worth, hpX, big, portal, w));
                paid += worth; idx++;
            }
            for (int si = 0; si < S; si++)
                if (portalSide[si])
                {
                    Vector3 into = centre - stairs[si]; into.y = 0; into = into.sqrMagnitude > 0.01f ? into.normalized : Vector3.forward;
                    float hold = PortalStream + 0.9f;   // the stream, then the last body's step out (the rift reveal, 0.8 s)
                    float shut = Gravemarch.FX.GMFxPortal.Open(stairs[si], into, hold);   // VFX's demon portal (opens in 1 s, closes in 0.5 s)
                    ArenaPortal?.Invoke(stairs[si], into, hold);
                    PortalLog.Add($"wave {w}: portal at stair {si} ({stairs[si].x:0.0}, {stairs[si].z:0.0}) for {sideSmall[si]} demons, at {time:0.0} s, shut {shut:0.0} s later");
                }
            // VFX: the wave-start cue on the top of every stair this wave comes up (not the far-side archer spots)
            var waveSides = OldArena ? groups.Select(g => g.at).Distinct().SelectMany(a => a == "all" ? Enumerable.Range(0, stairs.Length) : new[] { StairOf(a) }).Where(x => x >= 0 && x < stairs.Length).Distinct().ToList()
                : plan.Select(x => x.side).Distinct().ToList();
            foreach (var si in waveSides)
            {
                Vector3 into = centre - stairs[si]; into.y = 0;
                Gravemarch.FX.GMFxArena.WaveCue(stairs[si], into.sqrMagnitude > 0.01f ? into.normalized : Vector3.forward);
            }
            ArenaWaveStarted?.Invoke(w, waveSides.Select(x => stairs[x]).ToArray());
            ArenaLog.Add($"wave {w} started at {time:0.0} s, level {Build?.level ?? 1}, {groups.Sum(g => g.n)} bodies; by stair {string.Join("/", sideCount)}{(portalSide.Any(x => x) ? "; portal at stair " + string.Join(",", Enumerable.Range(0, S).Where(x => portalSide[x])) : "")}");
            // test only (-arenadie W): the hero falls 4 s into wave W (to prove that dying loses the wagered loot)
            if (w == DieAtWave) foreach (var dt in new[] { 4f, 5.5f, 7f }) After2(dt, () => { if (Hero.I && !Hero.I.Dead) { ArenaLog.Add($"-arenadie: the hero is struck down in wave {w}"); for (int k = 0; k < 40 && !Hero.I.Dead; k++) Hero.I.TakeHit(99999f, null); } });
        }
        /// -oldarena: round 28's Arena (the table's stairs, pop-in spawns, no portals) for comparison.
        static readonly bool OldArena = Array.IndexOf(Environment.GetCommandLineArgs(), "-oldarena") >= 0;
        int arenaPortalReservations;
        Vector3 PortalPoint(int side, int q)
        {
            Vector3 s = stairs[side], into = centre - s; into.y = 0; into = into.sqrMagnitude > 0.01f ? into.normalized : Vector3.forward;
            Vector3 lat = Vector3.Cross(Vector3.up, into);
            var p = s + into * 0.6f + lat * ((q % 3) - 1) * 0.8f;
            if (nav != null && nav.Snap(p, 3f, out var sp)) p = sp; p.y = Horde.GroundY(p, s.y); return p;
        }
        static int StairOf(string at) => at.StartsWith("s") && at.Length == 2 ? at[1] - '0' : at.StartsWith("line:") ? at[5] - '0' : -1;

        Vector3 WavePoint(string at, int i, int n)
        {
            Vector3 c = centre;
            Vector3 Jit(Vector3 p, float r) { var q = p + new Vector3(UnityEngine.Random.Range(-r, r), 0, UnityEngine.Random.Range(-r, r)); if (nav != null && nav.Snap(q, 4f, out var sp)) q = sp; q.y = Horde.GroundY(q, p.y); return q; }
            if (at == "far" && archerSpots.Length > 0) return Jit(archerSpots[i % archerSpots.Length], 2.5f);
            if (at == "all") return Jit(stairs[i % stairs.Length], 2.5f);
            if (at.StartsWith("line:"))
            {
                var s = stairs[Mathf.Clamp(at[5] - '0', 0, stairs.Length - 1)];
                Vector3 inward = c - s; inward.y = 0; inward.Normalize(); Vector3 side = Vector3.Cross(Vector3.up, inward);
                int perRow = 8; int row = i / perRow, col = i % perRow;
                var p = s + inward * (2f + row * 1.4f) + side * ((col - (perRow - 1) * 0.5f) * 1.0f);
                if (nav != null && nav.Snap(p, 3f, out var sp)) p = sp; p.y = Horde.GroundY(p, s.y); return p;
            }
            int st = StairOf(at); if (st < 0 || st >= stairs.Length) st = 0;
            return Jit(stairs[st], 2.8f);
        }

        void ArenaDirector(float dt)
        {
            if (duelPhase > 0) { DuelDirector(); return; }
            if (MarchRun.Active)
            {
                if (wave == 0) StartWave(1);
                else if (breakOn) TickMarchBreak(dt);
                else TickMarchWave();
                return;
            }
            if (wave == 0)
            {
                breakLeft = Mathf.Max(0f, 3f - time);
                GameState.ArenaBreakLeft = breakLeft;
                if (breakLeft > 0f) return;
                StartWave(1);
            }
            // spawn what is due
            for (int i = spawnQueue.Count - 1; i >= 0; i--)
            {
                var q = spawnQueue[i];
                if (time < q.at) continue;
                bool viaPortal = q.portal >= 0;
                if (!viaPortal && LiveBodies() + arenaPortalReservations >= crowdCap) continue;
                spawnQueue.RemoveAt(i);
                if (viaPortal) arenaPortalReservations--;
                Enemy e;
                if (q.k == kChampion)
                {
                    e = horde.Spawn(q.k, q.p, Look(q.p), true, LordHp() * 0.45f / q.k.hp, DuelDmg() * (Curse(1) ? 1.25f : 1f));
                    if (e) { champion = e; GameState.BossName = q.k.name + " of " + provinceName; GameState.Boss01 = 1f; }
                }
                else
                {
                    float hp = q.hpX * (q.k.warden ? 2.2f : 1f);
                    float dmg = Progression.ArenaBlows(taken, (wave - 1f) / (WaveCount - 1f)) * TierDmg * (Curse(1) ? 1.25f : 1f);
                    // round 29 (owner: "they should spawn like the others"): every body rises with its faction's spawn (the
                    // grave for the dead, the flame rift for demons), or through a portal while it is open
                    // the demon steps out of the ring with no rift of its own
                    if (!OldArena) Horde.NextTell = viaPortal ? 0.3f : 0.8f;
                    e = horde.Spawn(q.k, q.p, Look(q.p), !OldArena || q.big, hp, dmg, prewarned: viaPortal);
                    Horde.NextTell = 0.8f;
                    if (e && q.k.warden) { warden = e; GameState.BossName = q.k.name; GameState.Boss01 = 1f; }
                }
                if (e)
                {
                    e.xpWorth = q.worth;
                    AutoPilot.I?.PlanArenaSpawn(this, q.wave, e);
                }
            }
            // (test: a Cinder Arena let waves 3-6 run on the timer; hurlers backing away from the hero went down a stair and
            // off the terrace, where nobody fights) a body that stays off the terrace for 6 s has fled: it leaves the field
            if (time >= nextFledCheck)
            {
                nextFledCheck = time + 1f;
                foreach (var e in Enemy.All.ToArray())
                {
                    if (!e || !e.Alive || e == champion) continue;
                    Vector3 d = e.Pos - centre; d.y = 0;
                    bool off = d.magnitude > fieldRadius + 3f || e.Pos.y < centre.y - 2f;
                    if (!off) { offSince.Remove(e); continue; }
                    if (!offSince.TryGetValue(e, out var since)) { offSince[e] = time; continue; }
                    if (time - since >= 6f && !e.inTell) { offSince.Remove(e); horde.Despawn(e); fled++; }
                }
            }
            if (champion) GameState.Boss01 = champion.Alive ? Mathf.Clamp01(champion.hp / champion.maxHp) : 0f;
            else if (warden) GameState.Boss01 = warden.Alive ? Mathf.Clamp01(warden.hp / warden.maxHp) : 0f;

            // the next wave: 16 -> 17 -> 18 two seconds apart; any wave not cleared by 45 s is followed anyway (no break)
            bool fieldClear = spawnQueue.Count == 0 && horde.Alive == 0;
            if (!breakOn)
            {
                if ((wave == 16 || wave == 17) && time - waveStart >= 2f) { StartWave(wave + 1); return; }
                if (fieldClear)
                {
                    ArenaLog.Add($"wave {wave} cleared at {time:0.0} s ({time - waveStart:0.0} s), level {Build?.level ?? 1}, {pendingLevels} cards banked{(fled > 0 ? $", {fled} fled off the terrace" : "")}"); fled = 0;
                    if (warden && !warden.Alive) { warden = null; GameState.Boss01 = -1f; GameState.BossName = null; }
                    OpenBreak();
                    return;
                }
                if (wave < WaveCount && time - waveStart >= 45f)
                {
                    ArenaLog.Add($"wave {wave} not cleared after 45 s: wave {wave + 1} comes (cards stay banked)");
                    // (UI lane's test: a Cinder Arena never saw the Wagers after waves 10 and 15, both followed on the timer)
                    // the Wager is still offered after waves 5, 10 and 15; then the next wave comes at once
                    if (WagerDue()) { int next = wave + 1; OfferWager(() => StartWave(next)); waveStart = float.MaxValue / 4f; return; }
                    StartWave(wave + 1);
                }
                return;
            }
            // the break: the Wager (after 5, 10, 15), then the banked cards one after another, then 5 s
            GameState.ArenaQueuedPicks = Mathf.Max(0, pendingLevels);   // pickers still to come after the one on screen
            if (cardsPhase && pendingLevels <= 0 && levelUpAt < 0 && GameState.Flow == FlowState.Battle && breakLeft < 0f)
                breakLeft = 5f;
            if (float.IsPositiveInfinity(breakLeft)) return;
            if (breakLeft >= 0f)
            {
                breakLeft -= dt; GameState.ArenaBreakLeft = Mathf.Max(0f, breakLeft);
                if (breakLeft <= 0f)
                {
                    if (wave == WaveCount)
                    {
                        breakLeft = float.PositiveInfinity;
                        ArenaWon();
                    }
                    else StartWave(wave + 1);
                }
            }
        }

        int ArenaXpDue(int waveNumber)
        {
            int picksDue = Progression.ArenaPicksDue(taken, waveNumber, ArenaWaveCount);
            int target = entryLevel + picksDue;
            if (Build.level > target) return 0;
            return Mathf.Max(0, Progression.XpFor(Build.level, target - Build.level) - Build.xp);
        }

        void OpenBreak()
        {
            breakOn = true; cardsPhase = false; breakLeft = -1f;
            GameState.ArenaBreak = true; GameState.ArenaBreakLeft = MarchRun.Active ? 2f : 5f;
            if (MarchRun.Active) GameState.ArenaQueuedPicks = pendingLevels;
            GameState.ObjectiveText = regent ? "THE COURT FALLS BACK" : MarchRun.Active && wave == WaveCount ? "WAVE CLEARED" : "NEXT WAVE";
            if (MarchRun.Active)
            {
                // 2026-12-05 (owner review: "I get to choose cards twice per level; we need just one per level"): the march
                // dealt a free "WAVE PICK" at every wave break on top of the level-up picks, under the same level header.
                // The break now only pays the levels the hero has earned: one card choice per level (the Regent's too).
                if (ReviewFlags.WavePick)
                {
                    MarchRun.BreakCard = true;
                    GM.I.OfferCards(null, () => { MarchRun.BreakCard = false; StartCards(); });
                    return;
                }
                MarchRun.BreakCard = false;
                StartCards();
                return;
            }
            if (WagerDue()) { OfferWager(StartCards); return; }
            StartCards();
        }
        void StartCards() { cardsPhase = true; if (pendingLevels > 0 && levelUpAt < 0) levelUpAt = Time.time + 0.3f; }

        readonly HashSet<int> wagerOffered = new();
        bool WagerDue() => !MarchRun.Active && Gear.ItemsEnabled && (wave == 5 || wave == 10 || wave == 15) && wagers.Count < 3 && !wagerOffered.Contains(wave);
#if (GM_DEBUG || DEBUG) && !UNITY_EDITOR && !GM_SANDBOX
        internal void AuditOfferWager() => OfferWager(null);
#endif

        void OfferWager(Action then)
        {
            wagerOffered.Add(wave);
            var free = Enumerable.Range(0, CurseText.Length).Where(i => !wagers.Contains(i)).ToList();
            var rng = new System.Random(provinceName.GetHashCode() ^ wave * 7919);
            var two = free.OrderBy(_ => rng.Next()).Take(2).ToList();
            var views = two.Select(i => new CardView
            {
                kind = CardKind.Keystone, title = CurseName[i], subtitle = "Wager",
                effect = CurseText[i], footer = "Dying in the Arena loses the wagered gear.", noDomain = true,
            }).ToList();
            views.Add(new CardView { kind = CardKind.Keystone, title = "No wager", subtitle = "Wager", effect = "Fight on as you are.", noDomain = true });
            GameState.ChoiceKind = "wager";
            ArenaLog.Add($"wager offered after wave {wave}: {string.Join(" | ", two.Select(i => CurseName[i]))} | No wager");
            GM.I.OfferChoice(views, pick =>
            {
                GameState.ChoiceKind = "";
                if (pick >= 0 && pick < two.Count) TakeWager(two[pick]);
                else ArenaLog.Add("wager refused");
                then?.Invoke();
            });
        }

        void TakeWager(int i)
        {
            if (wagers.Contains(i) || wagers.Count >= 3) return;
            wagers.Add(i);
            GameState.ArenaWagers = wagers.Select(c => CurseText[c]).ToList();
            if (i == 0) Horde.SpeedMul = (1.15f + 0.04f * DK) * 1.2f;
            if (i == 2) Hero.HealMul = 0.5f;
            if (i == 4) TwoCardPicks = 3;
            ArenaLog.Add($"wager taken after wave {wave}: {CurseName[i]}");
            GameEvents.Banner?.Invoke("WAGER: " + CurseName[i].ToUpperInvariant(), "");
        }

        void ArenaWon()
        {
            if (lordDuel)
            {
                GameState.ArenaBreak = false;
                DuelDirector();
                return;
            }
            GameEvents.Banner?.Invoke(Host ? "THE TYRANT FALLS" : "THE CHAMPION FALLS", provinceName);
            Crumble();
            After2(2.5f, Win);
        }

        /// Clean up the Arena's statics when the battle ends (the curses last only "until the Arena ends").
        public static int LastWagerRarity, LastWagerPieces;   // Legacy Arena wager proof.
        void EndArena()
        {
            LastWagerRarity = WagerRarity; LastWagerPieces = WagerExtraPieces;
            Hero.HealMul = 1f; TwoCardPicks = 0; if (arena) Horde.SpeedMul = 1f; GameState.ArenaBreak = false;
            if (!Gear.ItemsEnabled) { ArenaLog.Add($"Arena ended at wave {wave}"); return; }
            ArenaLog.Add($"Arena ended at wave {wave}: wagers {(wagers.Count == 0 ? "none" : string.Join(", ", wagers.Select(i => CurseName[i])))}; owed {WagerExtraPieces} extra piece(s), +{WagerRarity} rarity");
        }
    }
}
