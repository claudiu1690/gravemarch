using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravemarch.Core
{
    /// Round 30 (owner: "go with 1"; brief r30_round section 1): no timed wards and no standing still. The banner-bearers
    /// are not in the yard at the start: bearer 1 comes up a stair at 0:30 with his four armoured guards, walks to the hero
    /// and fights; when he dies the Regent comes down for his duel; 10 s after the Regent is back on the dais the next bearer
    /// comes. After the third, the final fight. The Regent casts Bone and Hex spells at the hero from the dais and in the
    /// fights (section 3), and carries Dark Fortress's greatsword with VFX's violet flame (section 2).
    /// Round 27 (spec r27_round3_spec section 3, the owner's pick A): the Pale Regent and his court, the map's boss, on
    /// Keep Terrace's boss dressing (Battle_PaleKeep). He sits warded on the dais. Three Oath-bearers stand in the yard
    /// (left, right, near), warded until 0:45, 2:30 and 4:15 (a bell each time), each with four armoured guards. When a
    /// banner falls he steps down 3 s later and fights for 30 s, losing at most 20% of his health, then returns to the
    /// dais. After the third banner his ward breaks for good. The court comes from the graves and the three stairs every
    /// 20 s (12 bodies growing to 24) on the entry build's fixed XP budget through CourtXpUntil; after that the court
    /// gives no XP and carries the pursuit wisp. Victory pays as today (the boss ending).
    public partial class Battle
    {
        public bool regent;
        /// World's boss dressing (read by name from BattleMarkers): the dais seat, the throne, the Oath-bearer spots
        /// (left, right, near). Stand-ins from the terrace's far stair until Battle_PaleKeep exists.
        public Vector3 bossSeat, throne; public Vector3[] oathSpots = new Vector3[0];
        public static readonly float[] OathAt = { 45f, 150f, 255f };   // round 27's bells (unused since round 30)
        public const float FirstBearerAt = 30f, NextBearerAfter = 10f;
        float FirstBearerDelay => MarchRun.Active ? 0f : FirstBearerAt;
        float NextBearerDelay => MarchRun.Active ? 0f : NextBearerAfter;
        float BannerDuelTime => MarchRun.Active ? 16f : DuelTime;
        float nextBearerAt = -1f; int bearersSent;
        Gravemarch.FX.GMFxRegentBlade regentBlade; Transform regentHand;
        public const float CourtEvery = 20f, DuelTime = 30f, DuelCap = 0.20f, CourtXpUntil = 190f;   // round 30: level 13 by about the third banner (was 5:15)
        internal Enemy Regent => regent ? regentE : null; // r37 quick: the hero targets the encounter's actual knight.
        // r37 quick: match Enemy.Hurt's spawn protection and the encounter's ward and death states.
        internal Enemy ExposedRegent => Regent && regentE.Alive && regentE.hp > 0f && !regentE.warded && !regentE.held &&
            !regentE.inTell && !(regentE.state == Enemy.State.Rising && regentE.timer < 0.25f) ? regentE : null;
         public const float RegentNightHp = 72000f;
        public const float RegentNightHpCarried = 1_900_000f;   // dispatcher r37: Fable: 100 x D (D = 25,227 DPS over a 25.2 s final fight of a level-79 / 14-held bot) gave 2,520,000 and a 66.3 s final fight; x 50 / 66.3 once -> 1,900,000
        public static float RegentHealth(int tier, bool carried) =>
            (carried ? RegentNightHpCarried : RegentNightHp) * Progression.TierHp(tier);
        public static float RegentBlows(int tier) => 1.6f * Progression.TierDamage(tier);
        float finalStartingHp, regentDeathAt = -1f;
        readonly float[] duelShares = { -1f, -1f }; 
        Enemy regentE; readonly Enemy[] bearers = new Enemy[3]; readonly bool[] bearerOpen = new bool[3], bearerDown = new bool[3];
        public int bannersBroken; int duelsOwed; float duelStartAt = -1f, duelEndAt = -1f, duelFloorHp, nextCourt; int courtWave;
        bool regentAlone, regentWon;
        public static readonly List<string> RegentLog = new();   // autotest: banner times, duel damage, level at each banner
        float duelDmgStart;
        /// VFX hooks: the ward ring on a bearer (and its end, the bell), the rune ring's tell and strike, the lunge.
        public static Action<Enemy, bool> OathWard;            // (bearer, warded)
        public static Action<Vector3> OathBell;
        public static Action<Enemy, Vector3> RegentRuneTell, RegentRuneStrike, RegentLunge;

        EnemyKind kRegent, kBearer;
        GameObject regentWard; readonly GameObject[] bearerWard = new GameObject[3];
        // round 36 (owner note 10): Horde multiplies hit radius and attack reach by the root scale.
        // The calibrated knight rig has its own scale below that root. Generate's old body has no marker.
        public const string RegentKnightMarker = "GM_R36Knight";
        public static float RegentCombatScale => EnemyKind.Colossus.scale * 1.6f;
        public static readonly Color32 RegentViolet = new(124,92,255,255);
        public static Color RegentEdgeLight => ((Color)RegentViolet).linear*2.2f;
        public static readonly Color RegentMagenta = new(1f,0.045f,0.65f);
        Renderer knightVisor; SkinnedMeshRenderer[] knightSkins; Renderer[] knightEdge; ParticleSystem hemDust;
        MaterialPropertyBlock knightTint, knightIce;
        readonly List<Material> frostSlots=new(2);
        R36RegentShots proof;

        void BeginRegent()
        {
            RegentEnding.Prewarm();
            endingImpactMarked=false;
            if (GM.I && GM.I.CanPlayRegentEnding)
            {
                endingSound=new RegentEndingSound(transform);
                endingSound.PrimeBell();
            }
            ArenaKinds();   // the armoured guards
            RegentLog.Clear(); bannersBroken = 0; duelsOwed = 0; duelStartAt = duelEndAt = -1f; regentAlone = regentWon = false;
            regentDeathAt = -1f;
            duelShares[0] = duelShares[1] = -1f;
            courtWave = 0; nextCourt = 4f;
            trickleAt = courtLogAt = 0f; trickleSpawned = 0; trickleAcc = 0f; CourtNearMin = 999; CourtNearMinAt = 0f; CourtTrickleTotal = 0; CourtLog.Clear();
            if (stairs.Length == 0) StandInStairs();
            if (bossSeat == Vector3.zero) StandInDais();
            kRegent = EnemyKind.Colossus.With("regent", "The Pale Regent", EnemyKind.Colossus.models, RegentCombatScale);
            kRegent.behaviour = "regent"; kRegent.boss = true; kRegent.xp = 0;
            // round 30: the dressed body with the greatsword, on Kevin Iglesias' two-handed clips (the Lord's set)
            kRegent.models = new[] { "PaleRegent" }; kRegent.fallback = new[] { "PaleRegentColossus", "Colossus" }; kRegent.attackClip = "l_sweep";
            kBearer = EnemyKind.Captain.With("oathbearer", "Banner-bearer", EnemyKind.Captain.models, EnemyKind.Captain.scale * 1.2f, EnemyKind.Captain.fallback);
            kBearer.hp = EnemyKind.Captain.hp * 1.5f * (MarchRun.Active ? .7f : 1f); kBearer.xp = 0;
            float hp = MarchRun.Active ? 1800f * entryLevel * TierHp : RegentHealth(Gear.EnemyTier, ProgressionDebug.Carried);
            float blows = RegentBlows(Gear.EnemyTier);
            regentE = horde.Spawn(kRegent, bossSeat, Look(bossSeat), true, hp / kRegent.hp, blows);
            if (regentE) Debug.Log($"[Rules] Regent tier {Gear.EnemyTier}, held {taken}, hero {Build.level}, hp {regentE.maxHp:F0}, blow {kRegent.damage * blows:F2} (x{blows:F2})");
            if (regentE) { regentE.held = true; regentE.warded = true; regentE.xpWorth = 0; boss = regentE; regentWard = Gravemarch.FX.GMFxRegent.Ward(regentE, true); }
            // round 30: no bearers at the start; the first comes up a stair at 0:30 (SendBearer)
            for (int i = 0; i < 3; i++) { bearers[i] = null; bearerOpen[i] = bearerDown[i] = false; bearerWard[i] = null; }
            nextBearerAt = FirstBearerDelay; bearersSent = 0;
            SpellsReset();
            // the greatsword's violet flame (VFX), dim while he sits warded
            regentBlade = null; regentHand = null;
            if (regentE)
            {
                var an = regentE.GetComponentInChildren<Animator>(true);
                regentHand = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.RightHand) : null;
                var sw = regentE.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GM_Weapon");
                if (sw) regentBlade = Gravemarch.FX.GMFxRegent.SwordFlame(sw, regentHand, false);
                var rig = regentE.transform.Find(RegentKnightMarker);
                if (rig)
                {
                    knightSkins = rig.GetComponentsInChildren<SkinnedMeshRenderer>();
                    knightVisor = knightSkins.FirstOrDefault(r => r.name == "RegentVisor");
                    knightEdge = sw ? sw.GetComponentsInChildren<MeshRenderer>() : Array.Empty<MeshRenderer>();
                    knightTint = new MaterialPropertyBlock();
                    TintRegent(false);
                    var hem = rig.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "RegentHem");
                    var dust = regentBlade ? regentBlade.GetComponentsInChildren<ParticleSystem>().FirstOrDefault(p => p.name == "bone_dust") : null;
                    if (dust && hem)
                    {
                        hemDust = hem.GetComponentInChildren<ParticleSystem>() ?? Instantiate(dust, hem, false);
                        hemDust.transform.localPosition = Vector3.zero;
                        var shape = hemDust.shape; shape.radius = 0.09f;
                        var emit = hemDust.emission; emit.rateOverTime = 2f;
                        hemDust.Play();
                    }
                }
                RegentLog.Add($"body {(rig ? "crowned knight" : "Colossus")}, encounter scale {regentE.transform.lossyScale.y:F3}, visual scale {(rig ? rig.lossyScale.y : regentE.transform.lossyScale.y):F3}");
                string dir = RegentEnding.Arg("-regentshots");
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    proof = gameObject.AddComponent<R36RegentShots>();
                    proof.Init(regentE, dir);
                }
                RegentLog.Add($"the Regent's sword: {(sw ? "fitted" : "MISSING")}, flame {(regentBlade ? "on" : "missing (VFX prefab not in the build)")}");
            }
            GameState.RegentBanners = 3; GameState.RegentBannersBroken = 0;
            GameState.ObjectiveText = "KILL THE BANNER-BEARER";
            GameState.BossName = "The Pale Regent"; GameState.Boss01 = 1f;
            GameEvents.Banner?.Invoke(provinceName.ToUpperInvariant(), "The Pale Regent holds the Keep. Kill his three banner-bearers, then kill him.");
            if (MarchRun.Active)
                RegentLog.Add("Each court wave guards a banner-bearer. The third banner opens the final duel.");
            else RegentLog.Add($"Regent {(regentE ? $"{regentE.maxHp:0} health" : "MISSING")}; bearer 1 at {FirstBearerDelay:0} s, the next {NextBearerDelay:0} s after each duel");
        }

        float HpMulR(float t) => 2.2f * (1f + 0.6f * Mathf.Clamp01(t / 360f)) * TierHp;
        float DmgMulR(float t) => 2.7f * (1f + 0.4f * Mathf.Clamp01(t / 360f)) * TierDmg;

        /// Until World's Battle_PaleKeep: the dais at the far stair's mouth, the Oath-bearers left, right and near.
        void StandInDais()
        {
            Vector3 c = centre; Vector3 far = stairs.Length > 0 ? stairs[0] : c + Vector3.forward * fieldRadius;
            Vector3 dir = far - c; dir.y = 0; dir.Normalize(); Vector3 right = Vector3.Cross(Vector3.up, dir);
            bossSeat = c + dir * (fieldRadius * 0.85f); throne = bossSeat + dir * 3f;
            Vector3 P(Vector3 q) { if (nav != null && nav.Snap(q, 4f, out var sp)) q = sp; q.y = Horde.GroundY(q, c.y); return q; }
            bossSeat = P(bossSeat);
            oathSpots = new[] { P(c - right * 11f + dir * 2f), P(c + right * 11f + dir * 2f), P(c - dir * 9f) };
            if (stairs.Length == 4) stairs = new[] { stairs[1], stairs[2], stairs[3] };   // the far stair is the dais
        }

        void RegentDirector(float dt)
        {
            if (regentWon) return;
            // The knight carries two fitted visor lights. Retire the generic floating rank-eye effect once it spawns.
            if (knightVisor && regentE && regentE.eyesFx) { FxPool.Stop(regentE.eyesFx, 0f); regentE.eyesFx = null; }
            if (proof && regentE && regentE.Alive)
            {
                if (regentE.warded && bannersBroken == 0 && time >= 3f && regentE.state != Enemy.State.Rising)
                    proof.Queue(0, time);
                if (duelEndAt >= 0f && regentE.curAttack == "l_sweep")
                {
                    var sweep = Library.Clip("l_sweep");
                    if (sweep?.clip && regentE.anim.Current == sweep.clip &&
                        Mathf.Abs(regentE.anim.Time - sweep.hit) <= Mathf.Max(0.035f, dt * regentE.anim.Speed))
                        proof.Queue(1, time);
                }
                if (regentAlone && time >= finalStart + 1f) proof.Queue(2, time);
                if (regentAlone && time >= finalStart+5f &&
                    ((!regentE.Frozen && !regentE.matTell && !regentE.matFlash) || time>=finalStart+8f))
                    proof.Queue(4,time);
            }
            // round 30: one bearer at a time: the first at 0:30, the next 10 s after the Regent is back on the dais
#if GM_SANDBOX
            if (MarchRun.Active && !regentAlone && (MarchCourtInProgress || nextBearerAt >= 0f))
            {
                TickMarchCourt(dt);
                return;
            }
#endif
            bool bearerUp = bearers.Any(x => x && x.Alive);
            if (!regentAlone && bearersSent < 3 && !bearerUp && duelStartAt < 0f && duelEndAt < 0f && nextBearerAt >= 0f && time >= nextBearerAt) SendBearer();
            GameState.NextBearerIn = !regentAlone && bearersSent < 3 && nextBearerAt >= 0f && time < nextBearerAt ? nextBearerAt - time : 0f;
            var live = bearers.FirstOrDefault(x => x && x.Alive);
            GameState.BearerAlive = live; GameState.BearerPos = live ? live.Pos : Vector3.zero;
            // a banner falls
            for (int i = 0; i < 3; i++)
                if (bearerOpen[i] && !bearerDown[i] && (!bearers[i] || !bearers[i].Alive))   // (bearerOpen: sent)
                {
                    RecordBrokenBanner(i);
                    BeginBannerDuel();
                }
            // the duels: 3 s after a banner he steps down, 30 s, at most 20% of his health, then back to the dais
            if (!regentAlone && regentE && regentE.Alive)
            {
                if (duelStartAt >= 0f && time >= duelStartAt)
                {
                    duelStartAt = -1f; duelsOwed = Mathf.Max(0, duelsOwed - 1);
                    regentE.held = false; regentE.warded = false; Gravemarch.FX.GMFxRegent.Unward(regentWard, regentE.Pos); regentWard = null;
                    duelEndAt = time + BannerDuelTime; duelFloorHp = regentE.hp - DuelCap * regentE.maxHp; duelDmgStart = regentE.hp;
                    GameState.ObjectiveText = "SLAY THE PALE REGENT";
                    Gravemarch.FX.GMFxRegent.SwordBright(regentBlade, true);
                    SpellsDuel();
                }
                if (duelEndAt >= 0f)
                {
                    if (regentE.hp < duelFloorHp) regentE.hp = duelFloorHp;
                    if (time >= duelEndAt || regentE.hp <= duelFloorHp + 0.5f)
                    {
                        duelShares[bannersBroken - 1] = CurrentDuelShare();
                        RegentLog.Add($"duel ended at {time:0} s: the Regent lost {(duelDmgStart - regentE.hp) / regentE.maxHp:P0} of his health");
                        duelEndAt = -1f; regentE.warded = true; regentE.held = true;
                        FxPool.Play("spawn_grave", regentE.Pos, Quaternion.identity, 1.2f, 1.5f);
                        var cc = regentE.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
                        regentE.transform.SetPositionAndRotation(bossSeat, Look(bossSeat)); if (cc) cc.enabled = true;
                        FxPool.Play("spawn_grave", bossSeat, Quaternion.identity, 1.2f, 1.5f);
                        regentWard = Gravemarch.FX.GMFxRegent.Ward(regentE, true);
                        Gravemarch.FX.GMFxRegent.SwordBright(regentBlade, false);
                        GameState.ObjectiveText = "KILL THE BANNER-BEARER";
                        if (duelsOwed > 0) duelStartAt = time + 3f;
                        else
                        {
                            nextBearerAt = time + NextBearerDelay;
                            RegentLog.Add(MarchRun.Active ? "The next court wave forms." : $"the next bearer comes at {nextBearerAt:0} s");
                        }
                        SpellsDais();
                    }
                }
            }
            // the court
            if (!MarchRun.Active)
            {
                if (time >= nextCourt && horde.Alive < crowdCap) { nextCourt = time + CourtEvery; CourtWave(); }
                CourtTrickle();
            }
            // round 30: his Bone and Hex spells
            if (regentE && regentE.Alive) TickSpells();
            Hero.TickHexed();
            // the boss bar: an unwarded Oath-bearer while one stands, else the Regent
            var open = bearers.FirstOrDefault(b => b && b.Alive && !b.warded);
            if (open && duelEndAt < 0f && !regentAlone) { GameState.BossName = "Banner-bearer"; GameState.Boss01 = Mathf.Clamp01(open.hp / open.maxHp); }
            else if (regentE) { GameState.BossName = "The Pale Regent"; GameState.Boss01 = regentE.Alive ? Mathf.Clamp01(regentE.hp / regentE.maxHp) : 0f; }
            if (regentAlone && regentE && !regentE.Alive && !regentWon)
            {
                regentDeathAt = time;
                regentWon = true; GameState.BearerAlive = false; GameState.NextBearerIn = 0f;
                TintRegent(false);
                if (hemDust) hemDust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (proof) proof.Queue(3, time, 0.35f);
                RegentLog.Add($"the Regent fell at {time:0} s (level {Build?.level ?? 1})");
                if (finalStart >= 0f && time > finalStart && Hero.I)
                {
                    float secs = time - finalStart, sd = SpellDamage() - finalSpellDmg0;
                    RegentLog.Add($"final fight {secs:0} s: spell damage taken {sd:0} ({sd * 60f / secs:0} a minute, {sd * 60f / secs / Hero.I.HpMax:P0} of his {Hero.I.HpMax:0} health a minute, with the autopilot's dodges)");
                }
                RegentLog.Add("spells cast " + string.Join(", ", SpellCasts.Select(kv => kv.Key + " " + kv.Value)) + "; hits " + string.Join(", ", SpellHits.Select(kv => kv.Key + " " + kv.Value)));
                if (!GM.QuickPlayActive && !AutoPilot.I && !ClipCapture.Active)
                {
                    SoundRegentImpact(regentE);
                    // round 35 (Ending): a campaign victory settles on the blow, before the camera moves.
                    // over suppresses XP, gear, skill procs and kill credit for the court's collective fall.
                    over = true;
                    if (regentBlade) regentBlade.gameObject.SetActive(false);
                    horde.KillAll(false);
                    // round 35 (Ending): retire the queued spike, ward, missile and follow-up visuals on impact.
                    timers.Clear();
                    Missile.Clear();
                    ZoneFx.Clear();
                    FxPool.Clear();
                    enabled = false;
                    EndingHadPicks = pendingLevels > 0;
                    End(true);
                    return;
                }
                if (knightVisor) ClearRegentDeathBurst(); // D also keeps the knight's clean fall.
                GameEvents.Banner?.Invoke("THE PALE REGENT HAS FALLEN", provinceName);
                horde.KillAll(false);
                After2(2.5f, Win);
            }
        }

        void RecordBrokenBanner(int index)
        {
            bearerDown[index] = true;
            GameState.RegentBannersBroken = ++bannersBroken;
            RegentLog.Add($"banner {bannersBroken} fell at {time:0} s (level {Build?.level ?? 1})");
        }

        void BeginBannerDuel()
        {
            if (bannersBroken >= 3) { StandAlone(); return; }
            duelsOwed++;
            nextBearerAt = -1f;
            GameEvents.Banner?.Invoke("THE REGENT COMES DOWN", "");
            if (duelStartAt < 0f && duelEndAt < 0f) duelStartAt = time + 3f;
        }

        float CurrentDuelShare() => Mathf.Max(0f, (duelDmgStart - regentE.hp) / regentE.maxHp);

        internal void LogRegentResult(string outcome)
        {
            if (duelEndAt >= 0f && regentE && bannersBroken >= 1 && bannersBroken <= 2)
                duelShares[bannersBroken - 1] = CurrentDuelShare();
            string Share(float fraction) => fraction < 0f ? "unstarted" : $"{100f * fraction:F2}%";
            float end = regentDeathAt >= 0f ? regentDeathAt : time;
            float seconds = finalStart >= 0f ? Mathf.Max(0f, end - finalStart) : 0f;
            float remaining = regentDeathAt >= 0f ? 0f : regentE ? Mathf.Max(0f, regentE.hp) : finalStartingHp;
            float damage = finalStart >= 0f ? Mathf.Max(0f, finalStartingHp - remaining) : 0f;
            Debug.Log($"[Rules] Regent result {outcome}, total {time:F3}s, banners {bannersBroken}/3, " +
                $"duel 1 {Share(duelShares[0])}, duel 2 {Share(duelShares[1])}, last banner {finalStart:F3}s, " +
                $"final seconds {seconds:F3}, final entry HP {finalStartingHp:F2}, damage {damage:F2}, DPS {(seconds > 0f ? damage / seconds : 0f):F3}, remaining HP {remaining:F2}");
        }

        void StandAlone()
        {
            regentAlone = true; duelStartAt = -1f; duelEndAt = -1f;
            TintRegent(true);
            if (regentE) { regentE.held = false; regentE.warded = false; if (regentWard) Gravemarch.FX.GMFxRegent.Unward(regentWard, regentE.Pos); regentWard = null; }
            GameState.ObjectiveText = "SLAY THE PALE REGENT"; GameState.NextBearerIn = 0f; GameState.BearerAlive = false;
            finalStartingHp = regentE ? regentE.hp : 0f; finalStart = time; finalSpellDmg0 = SpellDamage();
            Gravemarch.FX.GMFxRegent.SwordBright(regentBlade, true);
            SpellsFinal();
            GameEvents.Banner?.Invoke("THE PALE REGENT STANDS ALONE", "");
        }

        // round 36 (owner note 10): the last broken ward is the visual enrage. The court's stats and spell timers stay with the director.
        void TintRegent(bool final)
        {
            if (!knightVisor) return;
            // An indexed block leaves the fade and frost overlay's property blocks to Enemy.
            var magenta = RegentMagenta;
            knightTint.SetColor("_BaseColor", magenta);
            knightTint.SetColor("_EmissionColor", magenta * 2f);
            // Replace the violet texture samples for the final fight's two magenta pins.
            knightTint.SetTexture("_BaseMap", Texture2D.whiteTexture);
            knightTint.SetTexture("_EmissionMap", Texture2D.whiteTexture);
            knightVisor.SetPropertyBlock(final ? knightTint : null, 0);
            knightTint.Clear(); knightTint.SetColor("_EmissionColor", magenta * 2.2f);
            foreach (var edge in knightEdge) if (edge) edge.SetPropertyBlock(final ? knightTint : null, 0);
            knightTint.Clear();
        }

        // round 36 (owner note 10): OnEnemyKilled plays FX_MagicBlast_02 at the waist. Its cyan
        // particles cross both the normal-state cloth and the floor. Retire just this king's burst
        // before the court falls. The campaign ending already clears transient combat FX on impact.
        void ClearRegentDeathBurst()
        {
            var at=regentE.Pos+Vector3.up;
            GameObject burst=null;
            foreach (var (key,go) in FxPool.LiveFrom(0))
                if (key=="elite_death" && go && (go.transform.position-at).sqrMagnitude<0.0001f) burst=go;
            if (!burst) return;
            FxPool.Stop(burst,0f);
            foreach (var ps in burst.GetComponentsInChildren<ParticleSystem>(true)) ps.Clear(false);
            RegentLog.Add("Retired the cyan elite_death burst on the crowned Regent's fall.");
        }

        // round 36 (owner note 10): keep Horde's ice buildup visible as violet rime on the black armour.
        public static void RegentFrost(MaterialPropertyBlock block,bool cloth)
        {
            block.SetColor("_WashColor",new Color32(30,20,48,22));
            block.SetColor("_CrustShade",new Color32(58,36,86,255));
            block.SetColor("_CrustColor",cloth ? new Color32(72,47,99,86) : new Color32(88,80,125,130));
            block.SetColor("_RimColor",cloth ? new Color32(89,65,117,82) : new Color32(116,104,158,128));
        }
        void LateUpdate()
        {
            if (!knightVisor || !regentE || !regentE.Alive) return;
            if (!regentAlone && regentE.state==Enemy.State.Tell)
            {
                // The shared tell writes the legacy edge hue to a renderer-wide block.
                // Preserve its brightness curve. The indexed enrage block still takes precedence.
                foreach (var edge in knightEdge)
                {
                    if (!edge) continue;
                    edge.GetPropertyBlock(knightTint);
                    if (!knightTint.HasColor("_EmissionColor")) continue;
                    float strength=knightTint.GetColor("_EmissionColor").b;
                    knightTint.SetColor("_EmissionColor",((Color)RegentViolet).linear*strength);
                    edge.SetPropertyBlock(knightTint);
                }
                knightTint.Clear();
            }
            if (!regentE.Frozen) return;
            knightIce??=new MaterialPropertyBlock();
            foreach (var skin in knightSkins)
            {
                skin.GetSharedMaterials(frostSlots);
                if (frostSlots.Count!=2 || frostSlots[1]!=Library.FrostSkin) continue;
                skin.GetPropertyBlock(knightIce,1); RegentFrost(knightIce,skin.name=="RegentCape");
                skin.SetPropertyBlock(knightIce,1);
            }
        }

        /// Round 30: a banner-bearer comes up a stair (in turn) with his four armoured guards, and walks to the hero.
        void SendBearer()
        {
            int i = bearersSent++;
            var st = stairs.Length > 0 ? stairs[i % stairs.Length] : centre + Vector3.back * 10f;
            Vector3 into = centre - st; into.y = 0; into = into.sqrMagnitude > 0.01f ? into.normalized : Vector3.forward;
            var spot = st + into * 2f; if (nav != null && nav.Snap(spot, 4f, out var sp0)) spot = sp0; spot.y = Horde.GroundY(spot, st.y);
            var b = horde.Spawn(kBearer, spot, Quaternion.LookRotation(into), true, HpMulR(time) * 1.0f, DmgMulR(time));
            if (b) { b.xpWorth = 0; bearers[i] = b; GMAudio.Play("bell"); }
            bearerOpen[i] = true;
            int escort = MarchRun.Active ? 0 : 4; // March court waves already supply the guards.
            for (int g = 0; g < escort; g++)
            {
                float a = g * Mathf.PI / 2f + 0.4f; var gp = spot + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 2.2f;
                if (nav != null && nav.Snap(gp, 3f, out var sp)) gp = sp; gp.y = Horde.GroundY(gp, spot.y);
                var ge = horde.Spawn(aArmoured, gp, Quaternion.LookRotation(into), true, HpMulR(time) * 1.2f, DmgMulR(time));
                if (ge) ge.xpWorth = 20;
            }
            nextBearerAt = -1f;
            GameState.ObjectiveText = "KILL THE BANNER-BEARER";
            GameEvents.Banner?.Invoke("A BANNER-BEARER COMES", "");
            RegentLog.Add($"bearer {i + 1} came at {time:0} s (level {Build?.level ?? 1})");
        }

        // ------------------------------------------------------------------ round 30: his Bone and Hex spells (section 3)
        // Starting values (brief): Grave Spikes line every 9 s (dais, duels, final), Marrow volley every 7 s (duels, final),
        // Witchmark every 12 s from the dais and 10 s in the final fight, Grave Circle every 12 s (duels, final). Damage set so a
        // level-13 hero who dodges nothing loses about a third of his health a minute to the spells in the final fight.
        public const float SpikesDmg = 7f, ShardDmg = 2.5f, WitchDmg = 3f, CircleTickDmg = 0.8f, CircleTick = 0.5f;
        public const int MarrowShards = 7; public const float MarrowFan = 50f, MarrowRange = 10f;
        float spikesAt, marrowAt, witchAt, circleAt, finalStart = -1f, finalSpellDmg0;
        static float SpellDamage() => Hero.DamageBy.Where(kv => kv.Key.StartsWith("regent ")).Sum(kv => kv.Value);
        public static readonly Dictionary<string, int> SpellCasts = new(), SpellHits = new();   // autotest
        readonly List<(Vector3 o, Vector3 d, float at)> spikeLines = new();
        readonly List<(Vector3 c, float from, float until, float nextTick)> circles = new();
        float SpellDmg(float d) => d * TierDmg;
        void SpellsReset() { finalStart = -1f; SpellCasts.Clear(); SpellHits.Clear(); spikeLines.Clear(); circles.Clear(); SpellsDais(); }
        void SpellsDais() { spikesAt = time + 4f; witchAt = time + 7f; marrowAt = circleAt = -1f; }
        void SpellsDuel() { spikesAt = time + 3f; marrowAt = time + 5f; circleAt = time + 8f; witchAt = -1f; }
        void SpellsFinal() { spikesAt = time + 3f; marrowAt = time + 5f; circleAt = time + 8f; witchAt = time + 6f; }
        void Cast(string id) { SpellCasts[id] = (SpellCasts.TryGetValue(id, out var n) ? n : 0) + 1; }
        void SpellHit(string id) { SpellHits[id] = (SpellHits.TryGetValue(id, out var n) ? n : 0) + 1; }
        bool Free(Enemy e) => e.held || e.state == Enemy.State.Chase;   // not mid-swing, not rising

        void TickSpells()
        {
            var h = Hero.I; if (!h || h.Dead || !regentE) return;
            Vector3 hp = h.transform.position, rp = regentE.Pos;
            Vector3 toHero = hp - rp; toHero.y = 0; float dist = toHero.magnitude; Vector3 dir = dist > 0.01f ? toHero / dist : regentE.transform.forward;
            bool onDais = regentE.held;
            // Bone: the Grave Spikes line (from him when the hero is in reach, else from 9 m short of the hero toward him)
            if (spikesAt >= 0f && time >= spikesAt && Free(regentE))
            {
                spikesAt = time + 9f; Cast("spikes");
                Vector3 from = dist <= Gravemarch.FX.GMFxRegent.SpikesLength - 1f ? rp + dir * 0.8f : hp - dir * 9f;
                from.y = Horde.GroundY(from, hp.y);
                Gravemarch.FX.GMFxRegent.SpikeLine(from, hp);
                spikeLines.Add((from, dir, time + Gravemarch.FX.GMFxRegent.SpikesStrikeAt));
                if (onDais) CastPose(0.9f);
            }
            for (int i = spikeLines.Count - 1; i >= 0; i--)
            {
                var l = spikeLines[i]; if (time < l.at) continue; spikeLines.RemoveAt(i);
                Vector3 v = h.transform.position - l.o; v.y = 0; float along = Vector3.Dot(v, l.d);
                if (along >= -0.4f && along <= Gravemarch.FX.GMFxRegent.SpikesLength + 0.4f && (v - l.d * along).magnitude <= Gravemarch.FX.GMFxRegent.SpikesWidth * 0.5f + 0.3f)
                { Hero.HitTag = "regent spikes"; h.TakeHit(SpellDmg(SpikesDmg), null, projectileRank: 5); Hero.HitTag = null; SpellHit("spikes"); }
            }
            // Bone: the Marrow volley (a fan of 7 shards after a 0.6 s wind-up with his casting hand)
            if (marrowAt >= 0f && time >= marrowAt && Free(regentE) && dist < 16f)
            {
                marrowAt = time + 7f; Cast("marrow");
                var lh = regentE.GetComponentInChildren<Animator>(true); var hand = lh && lh.isHuman ? lh.GetBoneTransform(HumanBodyBones.LeftHand) : null;
                Gravemarch.FX.GMFxRegent.MarrowTell(regentE, dir, hand);
                CastPose(Gravemarch.FX.GMFxRegent.MarrowWindup + 0.3f);
                var aim = dir; var src = regentE;
                After2(Gravemarch.FX.GMFxRegent.MarrowWindup, () =>
                {
                    if (!src || !src.Alive || !Hero.I) return;
                    Vector3 at = src.Pos + Vector3.up * 1.6f + aim * 0.8f;
                    for (int k = 0; k < MarrowShards; k++)
                    {
                        float ang = -MarrowFan * 0.5f + MarrowFan * k / (MarrowShards - 1);
                        Missile.EnemyShot(at, Quaternion.Euler(0, ang, 0) * aim, SpellDmg(ShardDmg), 16f, MarrowRange + 2f, null, Gravemarch.FX.GMFxRegent.MarrowShardKey, Gravemarch.FX.GMFxRegent.MarrowHitKey, 0f, "regent marrow", _ => SpellHit("marrow"));
                    }
                });
            }
            // Hex: Witchmark (a slow violet bolt that homes weakly; a hit Hexes the hero for 5 s)
            if (witchAt >= 0f && time >= witchAt && Free(regentE))
            {
                witchAt = time + (regentAlone ? 10f : 12f); Cast("witchmark");
                Vector3 from = rp + Vector3.up * 1.8f + dir * 1.2f;
                var bolt = Gravemarch.FX.GMFxRegent.Witchbolt(from, dir);
                Missile.EnemyShot(from, dir, SpellDmg(WitchDmg), 7f, 34f, bolt, "missile_enemy", null, 0.9f, "regent witchmark", at =>
                {
                    if (bolt) FxPool.Stop(bolt, 0f);
                    Gravemarch.FX.GMFxRegent.WitchboltHit(at);
                    SpellHit("witchmark");
                    if (Hero.I && !Hero.I.Dead) Hero.I.Hex(5f);
                });
                if (onDais) CastPose(0.9f);
            }
            // Hex: Grave Circle (5 m under the hero, 1.2 s tell, then 4 s of damage inside)
            if (circleAt >= 0f && time >= circleAt && Free(regentE))
            {
                circleAt = time + 12f; Cast("circle");
                Vector3 c = hp; c.y = Horde.GroundY(c, hp.y);
                Gravemarch.FX.GMFxRegent.GraveCircle(c);
                circles.Add((c, time + Gravemarch.FX.GMFxRegent.CircleStrikeAt, time + Gravemarch.FX.GMFxRegent.CircleStrikeAt + Gravemarch.FX.GMFxRegent.CircleLasts, time + Gravemarch.FX.GMFxRegent.CircleStrikeAt));
            }
            for (int i = circles.Count - 1; i >= 0; i--)
            {
                var c = circles[i];
                if (time > c.until) { circles.RemoveAt(i); continue; }
                if (time < c.nextTick) continue;
                circles[i] = (c.c, c.from, c.until, c.nextTick + CircleTick);
                Vector3 d = h.transform.position - c.c; d.y = 0;
                if (d.magnitude <= Gravemarch.FX.GMFxRegent.CircleRadius) { Hero.HitTag = "regent circle"; h.TakeHit(SpellDmg(CircleTickDmg), null, projectileRank: 5); Hero.HitTag = null; SpellHit("circle tick"); }
            }
        }

        /// The casting gesture (his two-handed cast clip) while he is free to move: on the dais, or between blows.
        void CastPose(float sec)
        {
            if (!regentE || regentE.anim == null) return;
            var c = Library.Clip("l_cast"); if (c == null || !c.clip) return;
            GMAudio.EnemyVoice(regentE);
            regentE.anim.Play(c.clip, 0.1f, Mathf.Max(1f, c.clip.length / Mathf.Max(0.3f, sec)));
            regentE.castUntil = Time.time + sec;   // the left hand leaves the grip to cast
        }

        /// The court: every 20 s from the graves and the three stairs, 12 bodies growing to 24. Skeletons; Runners from
        /// 1:30, Archers from 2:30, armoured from 4:15. XP on a fixed budget through CourtXpUntil, then the wisp.
        /// Round 31: the XP still owed on the entry budget `ahead` seconds from now,
        /// less what the living court already carries, so the trickle and the waves together keep the round-30 curve.
        float CourtBudget(float ahead)
        {
            float progress = Mathf.Clamp01((time + ahead) / CourtXpUntil);
            long carried = 0; foreach (var e in Enemy.All) if (e && e.Alive && !e.noXp && e.xpWorth > 0) carried += e.xpWorth;
            return (float)Math.Max(0d, RemainingBudget(progress * (12.5 / 12)) - carried);
        }

        // ------------------------------------------------------------------ round 31 (owner notes 3/4: "after the first wave
        // of enemies.. i was sitting.. waiting"; "the enemies need to come at all times"): between the 20 s waves the court
        // keeps a steady trickle up from the graves and stairs near the hero, so at least CourtNearWant bodies are always within
        // CourtNearR of him: with a bearer on his way, in the duels and in the final fight too.
        public const int CourtNearWant = 12, CourtTrickleMax = 8;   // tuned: 14/3 dipped to 7 (slow refill); 15/8 killed a level-4 hero at bearer 1 (seed 2)
        public const float CourtNearR = 20f, CourtTrickleEvery = 0.5f;
        float trickleAt, courtLogAt; int trickleSpawned; float trickleAcc;
        public static readonly List<string> CourtLog = new();   // autotest: the living court every 5 s
        public static int CourtNearMin = 999, CourtTrickleTotal; public static float CourtNearMinAt;
        int CourtNear(Vector3 hp, out int all)
        {
            int n = 0; all = 0; float r2 = CourtNearR * CourtNearR;
            foreach (var e in Enemy.All)
            {
                if (!e || !e.Alive || e == regentE) continue;
                all++;
                Vector3 d = e.Pos - hp; d.y = 0; if (d.sqrMagnitude < r2) n++;
            }
            return n;
        }

        void CourtTrickle()
        {
            var h = Hero.I; if (!h || h.Dead || regentWon) return;
            Vector3 hp = h.transform.position;
            int near = CourtNear(hp, out int all);
            if (time >= courtLogAt)
            {
                courtLogAt = time + 5f;
                CourtLog.Add($"{time,5:0} s: {all} court alive, {near} within {CourtNearR:0} m of the hero ({(GameState.BearerAlive ? "bearer up" : GameState.NextBearerIn > 0f ? "bearer on his way" : regentAlone ? "final fight" : duelEndAt >= 0f ? "duel" : "-")}), level {Build?.level ?? 1}");
                if (time >= 10f && near < CourtNearMin) { CourtNearMin = near; CourtNearMinAt = time; }
            }
            if (time < trickleAt || time < 6f) return;
            trickleAt = time + CourtTrickleEvery;
            if (near >= CourtNearWant || horde.Alive >= crowdCap - 4) return;
            int n = Mathf.Min(CourtTrickleMax, CourtNearWant - near);
            bool paying = time < CourtXpUntil;
            float share = paying ? CourtBudget(5f) / Mathf.Max(6, n) : 0f;
            // the graves and stair mouths 8-18 m from the hero (in sight, a short walk), else any reachable ground 10-16 m away
            var src = graves.Concat(stairs).Where(q => { float d = Flat2(q - hp).magnitude; return d >= 8f && d <= 18f; }).ToList();
            for (int i = 0; i < n; i++)
            {
                Vector3 p;
                if (src.Count > 0) p = src[UnityEngine.Random.Range(0, src.Count)] + new Vector3(UnityEngine.Random.Range(-2f, 2f), 0, UnityEngine.Random.Range(-2f, 2f));
                else if (nav == null || !nav.RandomReached(hp, 10f, 16f, out p)) { float a = UnityEngine.Random.value * Mathf.PI * 2f; p = hp + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 13f; }
                if (nav != null && nav.Snap(p, 3f, out var sp)) p = sp; p.y = Horde.GroundY(p, hp.y);
                float r = UnityEngine.Random.value;
                var k = kHorde;
                // the trickle is melee only (first run: archers in it made arrows 864 of 1871 damage and the hero died in the
                // final fight); the 20 s waves keep their archers
                if (time >= 90f && r < 0.25f) k = Runner;
                else if (time >= 255f && r < 0.40f) k = aArmoured;
                var e = horde.Spawn(k, p, Look(p), false, HpMulR(time), DmgMulR(time));
                if (!e) continue;
                trickleSpawned++; CourtTrickleTotal++;
                if (paying) { trickleAcc += share; int w = Mathf.FloorToInt(trickleAcc); trickleAcc -= w; e.xpWorth = w; }
                else { e.noXp = true; e.xpWorth = 0; Gravemarch.FX.GMFxPursuit.Mark(e); }
            }
        }
        static Vector3 Flat2(Vector3 v) { v.y = 0; return v; }

        void CourtWave()
        {
            courtWave++;
            int n = Mathf.RoundToInt(Mathf.Lerp(12f, 24f, Mathf.Clamp01(time / 300f)));
            var kinds = new List<EnemyKind>();
            for (int i = 0; i < n; i++)
            {
                float r = UnityEngine.Random.value;
                var k = kHorde;
                if (time >= 90f && r < 0.25f) k = Runner;
                else if (time >= 150f && r < 0.40f) k = regentAlone ? kHorde : Archer;   // round 31 (lead): no archers once the third banner falls (they ran seed 3's final fight to 333 s)
                else if (time >= 255f && r < 0.55f) k = aArmoured;
                kinds.Add(k);
            }
            bool paying = time < CourtXpUntil;
            float budget = paying ? CourtBudget(CourtEvery) : 0f;
            float share = budget / Mathf.Max(1, n), acc = 0f;
            var points = graves.Concat(stairs).ToArray();
            for (int i = 0; i < n; i++)
            {
                Vector3 p = points.Length > 0 ? points[(courtWave * 3 + i) % points.Length] : centre;
                p += new Vector3(UnityEngine.Random.Range(-2f, 2f), 0, UnityEngine.Random.Range(-2f, 2f));
                if (nav != null && nav.Snap(p, 3f, out var sp)) p = sp; p.y = Horde.GroundY(p, centre.y);
                var e = horde.Spawn(kinds[i], p, Look(p), false, HpMulR(time), DmgMulR(time));
                if (!e) continue;
                if (paying) { acc += share; int w = Mathf.FloorToInt(acc); acc -= w; e.xpWorth = w; }
                else { e.noXp = true; e.xpWorth = 0; Gravemarch.FX.GMFxPursuit.Mark(e); }
            }
        }
    }

    // round 36 (owner note 10): the autopilot often faces away from the dais. Frame the live subject for
    // just the captured frame, after the follow camera and hand IK, then give the exact camera pose back.
    [DefaultExecutionOrder(30000)]
    internal sealed class R36RegentShots : MonoBehaviour
    {
        static readonly string[] Names = { "01_warded", "02_duel_sweep", "03_final", "04_fall", "05_enraged" };
        readonly bool[] saved = new bool[Names.Length];
        readonly int[] attempts = new int[Names.Length];
        Enemy subject; Transform crown, leftShoulder, rightShoulder; Renderer cloth; string dir; int pending = -1; float clock, due;
        Camera activeCam; Vector3 pos; Quaternion rot; float fov;
        Texture2D cameraFrame; Coroutine endOfFrame; string pose; int framedAt;
        float fallClock=-1f, fallDue;
        internal void Init(Enemy e, string folder)
        {
            subject = e; dir = Path.GetFullPath(folder); Directory.CreateDirectory(dir);
            // The dais can be offscreen until the proof camera turns. Keep its actual pose evaluated.
            var a = e.anim.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            crown = e.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "RegentCrownTip");
            cloth = e.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r=>r.name=="RegentCape");
            leftShoulder = a.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightShoulder = a.GetBoneTransform(HumanBodyBones.RightUpperArm);
            foreach (var r in e.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;
        }
        internal void Queue(int shot, float t, float delay = 0f)
        {
            if (saved[shot] || attempts[shot]>=3) return;
            if (pending>=0)
            {
                if (shot==3 && pending!=3) { fallClock=t; fallDue=Time.time+delay; }
                return;
            }
            pending = shot; clock = t; due = Time.time + delay;
        }
        void LateUpdate()
        {
            if (pending < 0 || Time.time < due || activeCam || !subject || !GM.I || !GM.I.cam) return;
            activeCam = GM.I.cam; var ct = activeCam.transform;
            pos = ct.position; rot = ct.rotation; fov = activeCam.fieldOfView;
            var focus = subject.Pos + Vector3.up * (pending == 3 ? 1.0f : 1.55f);
            var offset = Vector3.zero;
            foreach (float yaw in new[]{-22f, 25f, -60f, 60f})
            {
                var wanted = Quaternion.AngleAxis(yaw, Vector3.up) * subject.transform.forward * 6.5f + Vector3.up * 3.3f;
                if (!Physics.SphereCast(focus, 0.16f, wanted.normalized, out var hit, wanted.magnitude, CameraRig.CameraMask, QueryTriggerInteraction.Ignore))
                { offset = wanted; break; }
                var available = wanted.normalized * Mathf.Max(0.25f, hit.distance - 0.12f);
                if (available.sqrMagnitude > offset.sqrMagnitude) offset = available;
            }
            ct.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset, Vector3.up));
            activeCam.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(2.85f / offset.magnitude) * Mathf.Rad2Deg, 43f, 80f);
            framedAt=Time.frameCount; attempts[pending]++;
            string height = crown && leftShoulder && rightShoulder
                ? $" crown={crown.position.y-subject.Pos.y:F3}m shoulder={(leftShoulder.position.y+rightShoulder.position.y)*0.5f-subject.Pos.y:F3}m" : "";
            string clothState=cloth ? string.Join("+",cloth.sharedMaterials.Select(m=>m ? m.name : "empty")) : "absent";
            pose=$"battle={clock:F2} state={subject.state} clip={subject.anim.CurrentName} clipTime={subject.anim.Time:F3}{height} cape={clothState} {subject.MatProbe}";
            // round 36 (owner note 10): render this exact post-IK pose before the swap chain presents it.
            // A hidden window may present black pixels or skip the end-of-frame callback altogether.
            try { cameraFrame=RenderCamera(activeCam); }
            catch (Exception ex) { Debug.LogWarning($"[R36RegentShots] {Names[pending]} camera readback: {ex.Message}"); }
            endOfFrame=StartCoroutine(Capture());
        }
        static Texture2D RenderCamera(Camera cam)
        {
            int width=Screen.width>=64 ? Screen.width : 1600, height=Screen.height>=64 ? Screen.height : 900;
            var previous=RenderTexture.active; var target=cam.targetTexture;
            var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Texture2D frame=null;
            try
            {
                RenderTexture.active=rt; GL.Clear(true,true,Color.black); RenderTexture.active=previous;
                RenderPipeline.SubmitRenderRequest(cam,new RenderPipeline.StandardRequest { destination=rt });
                RenderTexture.active=rt;
                frame=new Texture2D(width,height,TextureFormat.RGB24,false);
                frame.ReadPixels(new Rect(0,0,width,height),0,0,false); frame.Apply(false);
                return frame;
            }
            catch { if (frame) Destroy(frame); throw; }
            finally { cam.targetTexture=target; RenderTexture.active=previous; RenderTexture.ReleaseTemporary(rt); }
        }
        // Measure the saved RGB image in sRGB luma. Check variation and lit area in the middle too,
        // since a cursor or a HUD label on a black scene can give a nonzero full-frame average.
        static bool HasPicture(Texture2D frame,out float mean)
        {
            mean=0f;
            if (!frame || frame.width<64 || frame.height<64) return false;
            int width=frame.width, height=frame.height;
            var pixels=frame.GetPixels32(); long total=0, centre=0, square=0; int lit=0, count=0;
            for(int y=0,i=0;y<height;y++)
                for(int x=0;x<width;x++,i++)
                {
                    var p=pixels[i]; int luma=(54*p.r+183*p.g+19*p.b+128)>>8;
                    total+=luma;
                    if (x<width/4 || x>=width*3/4 || y<height/4 || y>=height*3/4) continue;
                    count++; centre+=luma; square+=luma*luma; if (luma>8) lit++;
                }
            mean=(float)(total/(255.0*pixels.Length));
            double average=centre/(double)count;
            return mean>0.003f && lit>count/100 && square/(double)count-average*average>4;
        }
        System.Collections.IEnumerator Capture()
        {
            yield return new WaitForEndOfFrame();
            endOfFrame=null; Finish(true);
        }
        void Update()
        {
            if (!activeCam || framedAt==Time.frameCount) return;
            if (endOfFrame!=null) StopCoroutine(endOfFrame);
            endOfFrame=null; Finish(false);
        }
        void Finish(bool presented)
        {
            Texture2D screen=null;
            try
            {
                if (presented)
                {
                    try { screen=ScreenCapture.CaptureScreenshotAsTexture(); }
                    catch (Exception ex) { Debug.LogWarning($"[R36RegentShots] {Names[pending]} screen readback: {ex.Message}"); }
                }
                bool fromScreen=HasPicture(screen,out float mean);
                if (!fromScreen && !HasPicture(cameraFrame,out mean))
                {
                    Debug.LogWarning($"[R36RegentShots] {Names[pending]} rejected blank frame, attempt={attempts[pending]} cameraMean={mean:F5}");
                    return;
                }
                string path = Path.Combine(dir, Names[pending] + ".png");
                File.WriteAllBytes(path,(fromScreen ? screen : cameraFrame).EncodeToPNG()); saved[pending]=true;
                Debug.Log($"[R36RegentShots] {path} meanBrightness={mean:F5} source={(fromScreen ? "screen" : "cameraRT")} {pose}");
            }
            catch (Exception ex) { Debug.LogWarning($"[R36RegentShots] {Names[pending]} capture failed: {ex.Message}"); }
            finally
            {
                if (screen) Destroy(screen);
                Restore();
                // Keep the one-shot fall queued on failure. A missed sweep can try again at the next contact.
                if (pending!=3 || saved[pending] || attempts[pending]>=3) pending=-1;
                if (fallClock>=0) { pending=3; clock=fallClock; due=fallDue; fallClock=-1; }
            }
        }
        void Restore()
        {
            if (cameraFrame) Destroy(cameraFrame); cameraFrame=null;
            if (!activeCam) return;
            activeCam.transform.SetPositionAndRotation(pos, rot); activeCam.fieldOfView = fov; activeCam = null;
        }
        void OnDisable()
        {
            if (endOfFrame!=null) StopCoroutine(endOfFrame);
            endOfFrame=null;
            Restore();
            if (dir != null && saved.Any(s => !s))
                Debug.LogWarning("[R36RegentShots] Uncaptured events: " + string.Join(", ", Names.Where((name,i) => !saved[i])));
        }
    }
}
