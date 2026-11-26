using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 32 (Core A): THE ROUNDS on every Hold (spec docs/briefs/r31_rounds_spec.md, the owner's pick for note 10).
    /// A Hold always has one main lit ground away from the hero; finishing it lights the next 2 s later; the clock lights each
    /// by its latest time anyway; at 5:30 the far gate lights, it opens at 5:50 (5:45 without a Lord) and the Lord walks in
    /// through it at 6:00. The order and the slots are seeded (province + field); the captain, the Warden and the late elites
    /// stand at their ground until the hero comes within 9 m or hurts one, and walk to him when ignored (45 s; the elites at
    /// 5:15). Kills within 12 m of the main ground pay +25% XP. Round 33: off unless the game runs with -rounds (test only).
    /// Data for UI: GameState.Grounds / GroundsDone / GroundsTotal / NearLitGround and GameEvents.GroundLit (contract, round 31).
    /// Looks: VFX's GMFxGround (rings, the main column, the gate). Gates: Core C's HoldGate on BattleMarkers.
    public partial class Battle
    {
        public bool rounds;
        /// Round 32 (brief item 2, Gallows Heath Holds too hard): the heath is open ground with no cover, so the horde and
        /// every ranged shot reach the hero from all sides. On it the crowd target is x0.75, enemy damage x0.85, and archers, wraiths, necromancers
        /// and the Warden shoot 1.35x less often. -noopentune for the before.
        public bool openField; public const float OpenFieldCrowd = 0.75f, OpenFieldShotGap = 1.35f, OpenFieldDamage = 0.85f, OpenFieldCrowdDeep = 0.65f;   // lead (round 32): x0.65 and the Warden's guard at 6 at depth 3+ on the heath   // damage: 0.75 crowd alone still lost Hollowfane seeds 2 and 3 at 3:17 (level 6-7)   // tuned: 0.85 still lost Hollowfane at 3:03 (skeletons 920 of 1421)
        public static bool NoOpenTune => Environment.GetCommandLineArgs().Contains("-noopentune");
        public static float ShotGap => I && I.openField ? OpenFieldShotGap : 1f;
        /// Round 33 (owner: "it's like an arena.. but it's impossible. we need to revert back"): The Rounds is OFF by default;
        /// every Hold plays round 31's rules. `-rounds` turns it on for tests (`-norounds` still wins, as before).
        public static bool RoundsOptIn => Environment.GetCommandLineArgs().Contains("-rounds") && !Environment.GetCommandLineArgs().Contains("-norounds");
        public static bool NoRounds => !RoundsOptIn;
        public const float RoundsXpMul = 1.25f, RoundsXpRange = 12f, StandWake = 9f, IgnoredAfter = 45f, ElitesWalkAt = 315f, NeverLostUntil = 345f;
        public const float ReliquaryEarliest = 90f;
        public const float GateLightAt = 330f, GateOpenLordAt = 350f, GateOpenSurgeAt = 345f, NextAfter = 2f, ShrineTry = 45f, ShrineDark = 10f;

        public class RGround
        {
            public string kind; public Vector3 pos; public float radius = 6f, latest = 9999f;
            public float litAt = -1f, doneAt = -1f; public string state = "wait";   // wait, lit, done, dark (failed shrine / cut off)
            public Gravemarch.FX.GMFxGround.Ground fx; public bool main;
            public readonly List<Enemy> foes = new(); public bool standing, awake; public string wokeBy = "";
            public float darkUntil = -1f; public int tries; public bool tryOpen; public int slot = -1;
            public bool Shrine => kind.StartsWith("shrine");
            public bool Lit => state == "lit";
        }
        public readonly List<RGround> rgrounds = new();
        RGround rGate; HoldGate rGateObj; Vector3 rGateIn, rGateInto; bool rGateOpen, rGateLit; float rLastDone = -1f;
        Vector3[] rSlots = new Vector3[0]; int rMiddle = -1; int rSeed;
        public static readonly List<string> RoundsLog = new();
        public float roundsWalked; Vector3 rLastHp; bool rHpSet;
        public int roundsBonusXp, roundsBonusKills;
        bool rAltarWasOn; float rAltarStood, rBonusAcc;
        /// The main lit ground's centre (the autopilot's rounds bot follows it); false when none is lit.
        public bool RoundsMain(out Vector3 p, out string kind)
        {
            p = default; kind = ""; if (!rounds) return false;
            var m = rgrounds.FirstOrDefault(g => g.Lit) ?? (rGate != null && rGate.Lit ? rGate : null); if (m == null) return false;
            p = m.pos; kind = m.kind;
            // the bot goes for the ground's own foe once it is there: the captain, the Warden, the Reliquary's elite
            Enemy key = m.kind == "captain" && m.foes.Count > 0 ? m.foes[0] : m.kind == "warden" ? warden : null;
            if (m.kind == "reliquary") { float bd = 14f; foreach (var e in Enemy.All) if (e && e.Alive && e.kind.elite && e.state != Enemy.State.Rising) { float d = Flat2(e.Pos - m.pos).magnitude; if (d < bd) { bd = d; key = e; } } }
            if (key && key.Alive) p = key.Pos;
            return true;
        }

        // ------------------------------------------------------------------ before FieldPlaces: the slots and the order

        /// Battle.Begin, before BeginPlaces: work out the order and the slots, and give FieldPlaces the shrine, Reliquary and
        /// altar spots (FieldPlaces.PlanHook runs between its own plan and its props / the Reliquary's camp).
        void RoundsPrepare()
        {
            rgrounds.Clear(); RoundsLog.Clear(); rGate = null; rGateObj = null; rGateOpen = rGateLit = false; rLastDone = -1f;
            roundsWalked = 0f; rHpSet = false; roundsBonusXp = roundsBonusKills = 0; rAltarWasOn = false; rAltarStood = 0f; rBonusAcc = 0f;
            FieldPlaces.PlanHook = null; FieldPlaces.RoundsQuiet = false;
            rounds = ActsOn && !NoRounds && !arena && !regent && !march && !stronghold && !FieldPlaces.Off;
            GameState.Grounds = new List<GroundView>(); GameState.GroundsDone = 0; GameState.GroundsTotal = 0; GameState.NearLitGround = false;
            if (!rounds) return;
            var mk = FindAnyObjectByType<BattleMarkers>();
            var slots = mk ? mk.placeSlots.Where(t => t).ToArray() : new Transform[0];
            if (slots.Length < 6) { rounds = false; RoundsLog.Add($"no Rounds: {slots.Length} place slots on this field"); return; }
            rSlots = slots.Select(t => { var p = t.position; if (nav != null && nav.Snap(p, 3f, out var q)) p = q; return p; }).ToArray();
            rMiddle = mk.placeMiddle ? Array.IndexOf(slots, mk.placeMiddle) : -1;
            if (rMiddle < 0) { float bd = float.MaxValue; for (int i = 0; i < rSlots.Length; i++) { float d = Flat2(rSlots[i] - centre).magnitude; if (d < bd) { bd = d; rMiddle = i; } } }
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            unchecked { rSeed = 17; foreach (char c in provinceName + "|" + scene) rSeed = rSeed * 31 + c; rSeed &= 0x7fffffff; }
            var rng = new System.Random(rSeed);
            var free = new List<int>(); for (int i = 0; i < rSlots.Length; i++) if (i != rMiddle) free.Add(i);
            // spec section 2: ground 1 from the slots 25 m+ from the start, the two farthest, the seed picks; each next: the two
            // farthest free slots from the previous ground's slot (20 m+ if any), the seed picks; the Warden on `middle`; the
            // altar the farthest free slot from `middle`
            int PickFrom(Vector3 from, float minD)
            {
                var c = free.Where(i => Flat2(rSlots[i] - from).magnitude >= minD).OrderByDescending(i => Flat2(rSlots[i] - from).magnitude).Take(2).ToList();
                if (c.Count == 0) c = free.OrderByDescending(i => Flat2(rSlots[i] - from).magnitude).Take(1).ToList();
                int s = c[c.Count > 1 ? rng.Next(2) : 0]; free.Remove(s); return s;
            }
            RGround Add(string kind, int slot, float radius, float latest)
            {
                var g = new RGround { kind = kind, slot = slot, pos = rSlots[slot], radius = radius, latest = latest };
                rgrounds.Add(g); return g;
            }
            int s1 = PickFrom(heroStart, 25f); Add("shrine1", s1, ShrineRadius, 0f);
            int sc = PickFrom(rSlots[s1], 20f); Add("captain", sc, 9f, 60f);
            int sr = PickFrom(rSlots[sc], 20f); Add("reliquary", sr, 9f, 120f);
            Add("warden", rMiddle, 9f, 180f);
            int sa = free.OrderByDescending(i => Flat2(rSlots[i] - rSlots[rMiddle]).magnitude).First(); free.Remove(sa); Add("altar", sa, 6f, 9999f);
            int s2 = PickFrom(rSlots[sa], 20f); Add("shrine2", s2, ShrineRadius, 270f);
            // the extra shrine's slot is kept for later (only if shrine 2 is done before 5:00)
            int sx = free.Count > 0 ? PickFrom(rSlots[s2], 20f) : s1;
            extraSlot = sx;
            // the gates (Core C): the far one from the hero lights at 5:30
            gateA = mk.gateA; gateB = mk.gateB; holdA = mk.holdGateA; holdB = mk.holdGateB;
            RoundsLog.Add($"Rounds on {provinceName} ({scene}), seed {rSeed}, start corner {startCorner}: order " + string.Join(", ", rgrounds.Select(g => $"{g.kind} slot {g.slot} ({g.pos.x:0}, {g.pos.z:0})")) + $"; extra shrine slot {sx}; gates {(gateA ? "A" : "-")}/{(gateB ? "B" : "-")}");
            FieldPlaces.PlanHook = fp =>
            {
                if (fp.shrines.Count > 0) fp.shrines[0].view.pos = G("shrine1").pos;
                if (fp.shrines.Count > 1) fp.shrines[1].view.pos = G("shrine2").pos;
                if (fp.reliquary != null) fp.reliquary.view.pos = G("reliquary").pos;
                if (fp.altar != null) fp.altar.view.pos = G("altar").pos;
            };
        }
        /// Round 33 (owner: Vesper Abbey's Hold "is tiny and it too hard"): with The Rounds off, round 31's "Rounds" group on
        /// Battle_VesperAbbey (two barred fence lines across the road, barricades, fences on both rails and their colliders,
        /// World's WorldRounds31) is switched off before the walk grid is built, so the field is round 30's again. Cold Harrow's
        /// and Gallows Heath's gates stay: they stand on the field's edge line (shut scenery, the edge barrier behind them).
        public static string FieldR30Log = "";
        void HoldFieldR30()
        {
            FieldR30Log = "";
            if (!NoRounds) return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Battle_VesperAbbey") return;
            var mk = FindAnyObjectByType<BattleMarkers>(); var grp = mk ? mk.transform.Find("Rounds") : null;
            if (!grp || !grp.gameObject.activeSelf) return;
            int cols = grp.GetComponentsInChildren<Collider>(true).Length, rends = grp.GetComponentsInChildren<Renderer>(true).Length;
            grp.gameObject.SetActive(false); Physics.SyncTransforms();
            FieldR30Log = $"Vesper Abbey: round 31's Rounds group off ({rends} renderers, {cols} colliders): the round 30 field";
            Debug.Log("[Battle] " + FieldR30Log);
        }

        Vector3 roundsLordAt; bool roundsLordGate;
        int extraSlot = -1; Transform gateA, gateB; HoldGate holdA, holdB;
        RGround G(string kind) => rgrounds.FirstOrDefault(g => g.kind == kind);

        /// Battle.Begin, after BeginPlaces: the shrine spots stay hidden until they light; the opening line.
        void RoundsStart()
        {
            FieldPlaces.PlanHook = null;
            if (!rounds) return;
            if (places)
                foreach (var s in places.shrines)
                {
                    if (s.ring) s.ring.enabled = false;
                    if (s.fx) { FxPool.Stop(s.fx, 0f); s.fx = null; }
                    if (s.go) s.go.SetActive(false);
                }
            GameState.GroundsTotal = 6; FieldPlaces.RoundsQuiet = true;
            GameEvents.GroundLit?.Invoke("opening", "");
        }

        // ------------------------------------------------------------------ every frame (ActsDirector)

        void RoundsTick()
        {
            if (!rounds) return;
            var h = Hero.I; Vector3 hp = h ? h.transform.position : heroStart;
            if (h && !h.Dead) { if (rHpSet) roundsWalked += Flat2(hp - rLastHp).magnitude; rLastHp = hp; rHpSet = true; }

            // lighting: the first still-waiting ground in order lights 2 s after any ground is done, or at its latest time
            bool early = rLastDone >= 0f && time >= rLastDone + NextAfter;
            // a Reliquary skipped for its 1:30 floor lights at 1:30 if nothing else is lit then
            { var rq = G("reliquary"); if (rq != null && rq.state == "wait" && time >= ReliquaryEarliest && time < rq.latest && !rgrounds.Any(x => x.Lit)) Light(rq); }
            foreach (var g in rgrounds.ToArray())
            {
                if (g.state != "wait") continue;
                if (g.kind == "altar") { if (WardenFallen) Light(g); continue; }
                if (time >= g.latest) { Light(g); continue; }
            }
            if (early)
            {
                // tuned (round 32): the Reliquary's camp stands at late-Act-II strength from 0:00 (FieldPlaces), so it lights
                // no earlier than 1:30 (lit at 1:02 it killed a level-3 hero); lead: never leave a gap, so the next ground that
                // can light does (the Warden, then shrine 2...), and the Reliquary lights when allowed (below)
                var next = rgrounds.FirstOrDefault(g => g.state == "wait" && g.kind != "altar" && !(g.kind == "reliquary" && time < ReliquaryEarliest) && !(g.kind == "shrine_extra" && time >= 300f));
                if (next != null) Light(next);
                rLastDone = -1f;
            }

            foreach (var g in rgrounds.ToArray()) if (g.Lit || g.state == "dark") GroundTick(g, hp);   // (a copy: Done may add the extra shrine)

            // the gate: lights at 5:30 (the one farther from the hero), opens at 5:50 (5:45 with no Lord)
            // (lead: no unlit gap: after 5:00, once nothing else is lit, the gate lights 2 s after the last ground; it still opens at 5:50 / 5:45)
            bool gateEarly = time >= 300f && !rgrounds.Any(g => g.Lit) && (rLastDone < 0f || time >= rLastDone + NextAfter);
            if (!rGateLit && (time >= GateLightAt || gateEarly) && (gateA || gateB))
            {
                rGateLit = true;
                Transform pick = !gateB || gateA && Flat2(gateA.position - hp).magnitude >= Flat2(gateB.position - hp).magnitude ? gateA : gateB;
                rGateObj = pick == gateA ? holdA : holdB;
                rGateIn = pick.position; rGateInto = Flat2(pick.forward).normalized; if (rGateInto.sqrMagnitude < 0.01f) rGateInto = Flat2(centre - rGateIn).normalized;
                rGate = new RGround { kind = "gate", pos = rGateIn, radius = 4f, state = "lit", litAt = time };
                rGate.fx = Gravemarch.FX.GMFxGround.GateLit(rGateIn - rGateInto * 1.5f, rGateInto, 4f, true);
                GameEvents.GroundLit?.Invoke("gate", "");
                RoundsLog.Add($"{time,6:0.0} s  the gate lights ({(pick == gateA ? "A" : "B")}, {Flat2(rGateIn - hp).magnitude:0} m from the hero)");
            }
            if (rGateLit && !rGateOpen && time >= (lordDuel ? GateOpenLordAt : GateOpenSurgeAt))
            {
                rGateOpen = true;
                if (rGateObj) rGateObj.Open(2f);
                Gravemarch.FX.GMFxGround.GateOpen(rGateIn - rGateInto * 1.5f, rGateInto, 4f);
                GameEvents.GroundLit?.Invoke("gate_open", "");
                RoundsLog.Add($"{time,6:0.0} s  the gate opens{(rGateObj ? "" : " (no gate piece)")}");
            }

            // the main ground: the oldest unfinished lit one (the gate once nothing else is lit)
            RGround main = rgrounds.FirstOrDefault(g => g.Lit) ?? (rGate != null && rGate.Lit ? rGate : null);
            foreach (var g in rgrounds.Concat(rGate != null ? new[] { rGate } : new RGround[0]))
            {
                bool m = g == main;
                if (g.main != m && g.fx != null) Gravemarch.FX.GMFxGround.SetMain(g.fx, m);
                g.main = m;
            }
            GameState.NearLitGround = main != null && main != rGate && Flat2(hp - main.pos).magnitude <= RoundsXpRange;
            if (main != null) { GameState.HasObjectivePoint = true; GameState.ObjectivePoint = main.pos; }
            else if (!shrineActive) GameState.HasObjectivePoint = false;
            RoundsPublish(hp);
        }

        void Light(RGround g)
        {
            g.state = "lit"; g.litAt = time; g.tryOpen = false;
            g.fx = Gravemarch.FX.GMFxGround.Light(g.pos, g.radius, false);
            Vector3 toHero = Flat2((Hero.I ? Hero.I.transform.position : heroStart) - g.pos); toHero = toHero.sqrMagnitude > 0.01f ? toHero.normalized : Vector3.forward;
            switch (g.kind)
            {
                case "captain":
                {
                    Horde.NextTell = 0.8f;
                    var c = horde.Spawn(kCaptain, g.pos, Quaternion.LookRotation(toHero), true, HpMul(), DmgMul());
                    captainOut = captain1 = true;
                    if (c) g.foes.Add(c);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i / 6f * Mathf.PI * 2f; Vector3 p = g.pos + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 2.6f;
                        if (nav != null && !nav.Snap(p, 1.5f, out p)) continue;
                        var e = horde.Spawn(kHorde, p, Quaternion.LookRotation(toHero), true, HpMul(), DmgMul()); if (e) g.foes.Add(e);
                    }
                    g.standing = true; break;
                }
                case "warden":
                {
                    wardenDone = true; eliteOut = true;
                    Horde.NextEntrance = Host ? 2 : 1; Horde.NextTell = 0.8f;
                    warden = horde.Spawn(kWarden, g.pos, Quaternion.LookRotation(toHero), true, HpMul() * 2.0f, DmgMul());
                    if (warden) { warden.specialAt = float.MaxValue; g.foes.Add(warden); GameState.BossName = "The Warden"; GameState.Boss01 = 1f; }
                    int guards = DK < 0.5f || openField && depth >= 3 ? 6 : 8;   // round 18's tuned guard; lead (round 32): 6 at depth 3+ on the heath (the spec's 12 was not taken; see core_state_r32)
                    for (int i = 0; i < guards; i++)
                    {
                        float a = i / (float)guards * Mathf.PI * 2f; Vector3 p = g.pos + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 3.2f;
                        if (nav != null && !nav.Snap(p, 1.5f, out p)) continue;
                        var e = horde.Spawn(kHorde, p, Quaternion.LookRotation(toHero), true, HpMul(), DmgMul()); if (e) g.foes.Add(e);
                    }
                    g.standing = true; break;
                }
                case "shrine2":
                {
                    act3Done = true;   // the late elites stand on shrine 2 (they replace Act III's risen elites)
                    int n = depth >= 2 || DK >= 1f ? 2 : 1;
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 p = g.pos + new Vector3(i == 0 ? -2f : 2f, 0, 0); if (nav != null && nav.Snap(p, 2f, out var q)) p = q;
                        Horde.NextTell = 0.8f;
                        var e = horde.Spawn(kElite, p, Quaternion.LookRotation(toHero), true, HpMul(), DmgMul()); if (e) g.foes.Add(e);
                    }
                    g.standing = true; break;
                }
            }
            if (g.Shrine && places)
            {
                int si = g.kind == "shrine1" ? 0 : g.kind == "shrine2" ? 1 : -1;
                if (si >= 0 && si < places.shrines.Count && places.shrines[si].go) places.shrines[si].go.SetActive(true);
            }
            GameEvents.GroundLit?.Invoke(g.kind, "");
            float d = Hero.I ? Flat2(Hero.I.transform.position - g.pos).magnitude : 0f;
            RoundsLog.Add($"{time,6:0.0} s  {g.kind} lights{(time >= g.latest - 0.05f && g.kind != "altar" ? " (its latest time)" : "")}, {d:0} m from the hero, level {Build?.level ?? 1}");
        }

        void Done(RGround g, string how)
        {
            if (g.state == "done") return;
            g.state = "done"; g.doneAt = time; rLastDone = time;
            Gravemarch.FX.GMFxGround.Done(g.fx); g.fx = null;
            GameState.GroundsDone = rgrounds.Count(x => x.state == "done" && x.kind != "gate");
            RoundsLog.Add($"{time,6:0.0} s  {g.kind} done ({how}), {g.doneAt - g.litAt:0} s after it lit, level {Build?.level ?? 1}");
            // the extra shrine if shrine 2 is done before 5:00; lead (round 32, "never leave a gap"): another after each extra
            // done before 5:00, on the free slot farthest from the last, so nothing stands unlit until the gate at 5:30
            if ((g.kind == "shrine2" || g.kind == "shrine_extra") && time < 298f && extraSlot >= 0)
            {
                int slot = extraSlot;
                if (g.kind == "shrine_extra")
                {
                    var used = new HashSet<int>(rgrounds.Where(r => r.state == "wait" || r.Lit).Select(r => r.slot)) { g.slot };
                    slot = Enumerable.Range(0, rSlots.Length).Where(i => !used.Contains(i) && i != rMiddle).OrderByDescending(i => Flat2(rSlots[i] - g.pos).magnitude).DefaultIfEmpty(extraSlot).First();
                }
                var x = new RGround { kind = "shrine_extra", slot = slot, pos = rSlots[slot], radius = ShrineRadius, latest = 9999f };
                rgrounds.Add(x); GameState.GroundsTotal = 6 + rgrounds.Count(r => r.kind == "shrine_extra");
            }
        }

        void GroundTick(RGround g, Vector3 hp)
        {
            float dh = Flat2(hp - g.pos).magnitude;
            // standing foes: wake at 9 m or when one is hurt; ignored for 45 s (the elites: until 5:15) they walk to the hero
            if (g.standing && !g.awake)
            {
                bool hurt = g.foes.Any(e => e && e.Alive && e.hp < e.maxHp - 0.01f);
                bool ignored = g.kind == "shrine2" ? time >= ElitesWalkAt : time >= g.litAt + IgnoredAfter;
                if (dh <= StandWake || hurt || ignored)
                {
                    g.awake = true; g.wokeBy = dh <= StandWake ? "the hero came" : hurt ? "hit" : "ignored";
                    foreach (var e in g.foes) if (e && e.Alive) { e.cooldownUntil = Time.time + 0.6f; if (e == warden) e.walkUntil = Time.time + (ignored ? 3f : 0f); }
                    if (ignored) GameEvents.GroundLit?.Invoke(g.kind == "captain" ? "captain_ignored" : g.kind == "warden" ? "warden_ignored" : "elites_ignored", "");
                    RoundsLog.Add($"{time,6:0.0} s  {g.kind}'s guard wakes: {g.wokeBy}");
                }
            }
            switch (g.kind)
            {
                case "captain": if (g.Lit && g.foes.Count > 0 && (!g.foes[0] || !g.foes[0].Alive)) Done(g, "the captain fell"); break;
                case "warden": if (g.Lit && WardenFallen) Done(g, "the Warden fell"); break;
                case "reliquary":
                    if (g.Lit && places && places.reliquary != null && (places.reliquary.view.state == "open" || places.reliquary.view.state == "taken")) Done(g, "the chest opened");
                    break;
                case "altar":
                {
                    if (!g.Lit || !places || places.altar == null) break;
                    bool on = dh <= 1.9f;
                    if (on) rAltarStood += Time.deltaTime;
                    if (places.altar.view.state == "used") Done(g, "a pact taken");
                    else if (rAltarWasOn && !on && !FieldPlaces.choiceOpen) Done(g, "left it after the offer");
                    if (on && rAltarStood >= 2.2f) rAltarWasOn = true;   // left only counts once the pacts were offered (2 s on it)
                    break;
                }
                default:   // the shrines
                    ShrineGround(g, dh);
                    break;
            }
            // never lost: an unfinished shrine, the Reliquary and the altar stay lit until 5:45, then go dark
            if ((g.Lit || g.state == "dark") && time >= NeverLostUntil && (g.Shrine || g.kind == "reliquary" || g.kind == "altar"))
            {
                if (g.Lit) { Gravemarch.FX.GMFxGround.Fade(g.fx); g.fx = null; RoundsLog.Add($"{time,6:0.0} s  {g.kind} goes dark (5:45)"); }
                g.state = "cut";
                if (g.Shrine && shrineActive && Flat2(shrinePos - g.pos).magnitude < 0.5f) { shrineActive = false; if (shrineFx) { FxPool.Stop(shrineFx, 0.5f); shrineFx = null; } }
            }
        }

        /// A lit shrine: its 45 s start when the hero first steps in (Battle's shrine counter and HUD run it from there); failed,
        /// it goes dark for 10 s and lights again.
        void ShrineGround(RGround g, float dh)
        {
            if (g.state == "dark")
            {
                if (time >= g.darkUntil) { g.state = "wait"; Light(g); }
                return;
            }
            if (!g.tryOpen)
            {
                if (dh <= ShrineRadius && !shrineActive)
                {
                    g.tryOpen = true; g.tries++;
                    shrinePos = g.pos; shrineActive = true; shrineUntil = time + ShrineTry; shrineKills = 0; shrineNeed = depth >= 3 ? 30 : 25;
                    Vector3 camFwd = Camera.main ? Camera.main.transform.forward : Vector3.forward; camFwd.y = 0; if (camFwd.sqrMagnitude < 0.01f) camFwd = Vector3.forward;
                    shrineFx = Library.Fx("shrine_circle") ? FxPool.Play("shrine_circle", shrinePos + Vector3.up * 0.03f, Quaternion.LookRotation(camFwd.normalized), 1f, ShrineTry + 2f) : null;
                }
                return;
            }
            if (shrineActive && Flat2(shrinePos - g.pos).magnitude < 0.5f) return;   // Battle.ShrineTick runs it
            // it ended: taken (ShrineTick granted the pick) or faded
            g.tryOpen = false;
            if (shrineKills >= shrineNeed) Done(g, $"{shrineKills} kills, try {g.tries}");
            else
            {
                g.state = "dark"; g.darkUntil = time + ShrineDark;
                Gravemarch.FX.GMFxGround.Fade(g.fx); g.fx = null;
                GameEvents.GroundLit?.Invoke("shrine_failed", "");
                RoundsLog.Add($"{time,6:0.0} s  {g.kind} failed ({shrineKills} of {shrineNeed}): dark for {ShrineDark:0} s");
            }
        }

        // ------------------------------------------------------------------ hooks

        /// Horde.Think: a standing guard (the captain's, the Warden's, the late elites) stays put and faces the hero.
        public bool RoundsDormant(Enemy e)
        {
            if (!rounds) return false;
            foreach (var g in rgrounds)
            {
                if (!g.standing || g.awake || !g.foes.Contains(e)) continue;
                var h = Hero.I; if (h) { Vector3 d = Flat2(h.transform.position - e.Pos); if (d.sqrMagnitude > 0.01f) e.transform.rotation = Quaternion.Slerp(e.transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-3f * Time.deltaTime)); }
                return true;
            }
            return false;
        }
        /// ActsDirectorFrame: standing guards are reserved out of the crowd target (as the Reliquary's camp).
        int RoundsReserved { get { if (!rounds) return 0; int n = 0; foreach (var g in rgrounds) if (g.standing && !g.awake) foreach (var e in g.foes) if (e && e.Alive) n++; return n; } }
        /// TargetAlive: the Warden's x0.6 crowd rule starts when he wakes.
        bool WardenStanding => rounds && G("warden") is RGround wg && wg.standing && !wg.awake;
        /// OnEnemyKilled: +25% XP for a kill within 12 m of the main ground.
        int RoundsXp(Enemy e, int gain)
        {
            if (!rounds || gain <= 0) return gain;
            var main = rgrounds.FirstOrDefault(g => g.Lit);
            if (main == null || Flat2(e.Pos - main.pos).magnitude > RoundsXpRange) return gain;
            // round 32: carried as a fraction (kills pay 1-3 XP, so a rounded 25% was almost always 0)
            rBonusAcc += gain * (RoundsXpMul - 1f); int bonus = Mathf.FloorToInt(rBonusAcc); rBonusAcc -= bonus;
            roundsBonusXp += bonus; roundsBonusKills++;
            return gain + bonus;
        }
        /// SpawnOne: with no Lord, from 5:45 to 6:00 the horde comes through the open gate.
        bool RoundsGateSpawn(out Vector3 p)
        {
            p = default;
            if (!rounds || lordDuel || !rGateOpen || time < GateOpenSurgeAt || time >= duration) return false;
            p = rGateIn + rGateInto * UnityEngine.Random.Range(0.5f, 3.5f) + Vector3.Cross(Vector3.up, rGateInto) * UnityEngine.Random.Range(-1.8f, 1.8f);
            if (nav != null && nav.Snap(p, 2f, out var q)) p = q;
            p.y = Horde.GroundY(p, rGateIn.y);
            return true;
        }
        /// DuelDirector: the Lord's ring just inside the open gate; he walks in through it.
        bool RoundsLordGate(out Vector3 ringCentre, out Vector3 lordAt)
        {
            ringCentre = lordAt = default;
            if (!rounds || !rGateLit) return false;
            ringCentre = rGateIn + rGateInto * (Hero.RingRadius - 1.5f);
            if (nav != null && nav.Snap(ringCentre, 4f, out var q)) ringCentre = q;
            lordAt = rGateIn + rGateInto * 0.5f; lordAt.y = Horde.GroundY(lordAt, rGateIn.y);
            if (rGate != null) { Gravemarch.FX.GMFxGround.Done(rGate.fx); rGate.fx = null; rGate.state = "done"; }
            RoundsLog.Add($"{time,6:0.0} s  the Lord walks in through the gate");
            return true;
        }
        void RoundsResult(RunResult r)
        {
            if (!rounds) return;
            r.fieldLines.Add($"Grounds {GameState.GroundsDone} / {GameState.GroundsTotal}");
            RoundsLog.Add($"end {time:0} s: grounds {GameState.GroundsDone} / {GameState.GroundsTotal}, walked {roundsWalked:0} m, +25% XP paid {roundsBonusXp} on {roundsBonusKills} kills, level {Build?.level ?? 1}");
        }

        void RoundsPublish(Vector3 hp)
        {
            var list = GameState.Grounds; list.Clear();
            foreach (var g in rgrounds.Concat(rGate != null ? new[] { rGate } : new RGround[0]))
            {
                if (g.state == "wait") continue;
                list.Add(new GroundView { kind = g.kind == "shrine_extra" ? "shrine_extra" : g.kind, pos = g.pos, metres = Flat2(hp - g.pos).magnitude, main = g.main, state = g.state == "cut" ? "dark" : g.state });
            }
        }
    }
}
