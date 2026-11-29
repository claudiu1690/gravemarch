using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravemarch.Core
{
    // Read the complete ledger before the result screen trims it to six rows.
    public partial class Battle
    {
        internal IReadOnlyDictionary<string, float> KnightProofDamage => share;
    }

    [DefaultExecutionOrder(-200)]
    public sealed class AutoPilotStep8Knight : MonoBehaviour
    {
        internal static readonly string[] Args = Environment.GetCommandLineArgs();
        static string Arg(string flag)
        {
            int at = Array.IndexOf(Args, flag);
            return at >= 0 && at + 1 < Args.Length ? Args[at + 1] : null;
        }
        static readonly string requested = Arg("-technique");
        static readonly bool numbers = Args.Contains("-knightnumbers"), gate = Args.Contains("-knightgate0");
        static readonly bool shots = numbers && Args.Contains("-knightshots");
        static readonly HashSet<string> pictures = new();
        static readonly HashSet<string> takingPair = new();
        static readonly Dictionary<string, ContactPair> fallbackPairs = new();
        static AutoPilotStep8Knight runner;
        internal static bool Logging { get; private set; } = requested != null || numbers;
        static readonly CultureInfo ci = CultureInfo.InvariantCulture;
        static string F(float value) => value.ToString("0.0000", ci);
        static string weapon => Weapons.Current.ToString().ToLowerInvariant();
        static string proofRoot, gateRoot;
        // -knightmixed: the default companions; -knightwith a,b,c: chosen companions (no cards, no Mastery).
        static readonly string[] companions = Arg("-knightwith")?.Split(',') ?? new[] { "markingthrust", "gravequake", "rendingflurry" };
        static readonly bool mixed = Args.Contains("-knightmixed") || Arg("-knightwith") != null;
        static string previousId;
        static int crossSkillGaps, castNumber, canceledCast;
        static float rollEnded;
        static int fires, contacts, refunds, badTiming;
        static bool pendingRoll, refunded, refired, sawStart, finished;
        static float minGap, maxError, maxBeyondFrame, priorStart, damageBefore, weaponDamage;
        static readonly Dictionary<string, int> firesBy = new(), contactsBy = new();
        // Wave 2 receipts.
        static int stompFires, stompFrozen, stompShattered, doomFires, doomSpecial, doomSpreads, doomSpreadFoes, cryFires;
        static float cryUp, stealPeak;
        static string F2(float v) => v.ToString("0.00", ci);


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (!Logging && !gate) return;
            if (numbers || gate) Application.logMessageReceived += QuitOnException;
            bool Available(string id) => Techniques.Owns(id) && BuildData.Skill(id) != null;
            if (Logging && !Available(requested) || mixed && companions.Any(id => !Available(id)))
            {
                Logging = false;
                Debug.LogWarning("[KnightProof] unavailable technique or companion: " + requested + " / " + string.Join(",", companions));
                if (AutoPilot.Requested()) Application.Quit(2);
                return;
            }
            // Proof only: -knightdef id:power:cooldown,... tries SkillDef numbers that Core A owns in BuildData, so a
            // proposed change is measured before it is asked for. Normal play never reads this flag.
            foreach (var spec in (Arg("-knightdef") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = spec.Split(':');
                var def = BuildData.Skill(p[0]);
                if (def == null)
                {
                    Debug.LogWarning("[KnightProof] skipped unavailable -knightdef " + p[0]);
                    continue;
                }
                if (p.Length > 1 && p[1] != "") def.power = float.Parse(p[1], ci);
                if (p.Length > 2 && p[2] != "") def.cooldown = float.Parse(p[2], ci);
                Debug.Log($"[KnightDef] {def.id} power={F(def.power)} cooldown={F(def.cooldown)} (proof override)");
            }
            if (!numbers && !gate) return;
            string root = Directory.GetCurrentDirectory();
            if (!File.Exists(Path.Combine(root, "ProjectSettings", "ProjectVersion.txt")) ||
                !AutoPilot.Requested() || !Local(root, Arg("-savedir")) || !Local(root, Arg("-autotest")))
                throw new InvalidOperationException("Knight proof needs the copy as working directory and local -savedir / -autotest.");
            proofRoot = Path.Combine(root, "docs", "step8_proof", "knight");
            gateRoot = Path.Combine(root, "docs", "step8_proof", "gate0", "knight");
            if (!Local(root, gateRoot) || !Local(root, proofRoot)) throw new IOException("Linked output path");
            var go = new GameObject("Knight technique proof");
            DontDestroyOnLoad(go); runner = go.AddComponent<AutoPilotStep8Knight>();
            if (shots) Application.quitting += SaveFallbackPairs;
        }
        static void QuitOnException(string message, string stack, LogType type)
        {
            if (type == LogType.Exception) Application.Quit(2);
        }

        static bool Local(string root, string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            var full = Path.GetFullPath(path);
            if (!full.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return false;
            for (var d = new DirectoryInfo(full); d != null; d = d.Parent)
            {
                if (d.Exists && (d.Attributes & FileAttributes.ReparsePoint) != 0) return false;
                if (string.Equals(d.FullName, root, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
        internal static OwnedSkill HoldForTest(Build build, string id)
        {
            var skill = build.Owned(id);
            if (skill != null) return skill;
            var def = BuildData.Skill(id) ?? throw new InvalidOperationException("Unknown test skill " + id);
            skill = new OwnedSkill { def = def };
            build.skills.Add(skill);
            return skill;
        }

        internal static void BattleStart(Hero hero)
        {
            if (!Logging || HeroKit.Current != HeroKit.Knight || HeroKit.OldKnight) return;
            var build = Battle.Build;
            if (requested != null && build.Owned(requested) == null)
            {
                if (build.skills.Count >= Build.MaxSlots) throw new InvalidOperationException("No free test technique slot");
                HoldForTest(build, requested);
            }
            if (!numbers) return;
            fires = contacts = refunds = badTiming = crossSkillGaps = 0; previousId = null;
            castNumber = 0; canceledCast = -1; rollEnded = float.NegativeInfinity;
            firesBy.Clear(); contactsBy.Clear();
            stompFires = stompFrozen = stompShattered = doomFires = doomSpecial = doomSpreads = doomSpreadFoes = cryFires = 0;
            cryUp = stealPeak = 0;
            weaponDamage = maxError = maxBeyondFrame = 0; minGap = float.PositiveInfinity; priorStart = float.NegativeInfinity;
            sawStart = refunded = refired = finished = false;
            pendingRoll = Args.Contains("-knightrefund");
        }
        internal static bool RollRequested(OwnedSkill skill)
        {
            if (!numbers || !pendingRoll || skill.def.id != requested) return false;
            pendingRoll = false;
            return true;
        }
        internal static void RollEnded() { if (numbers) rollEnded = Time.time; }
        internal static void CastStarted(Hero h, OwnedSkill s)
        {
            if (!Logging) return;
            if (shots && s.def.id == "headsmansleap" && ClearBattleFrame(Battle.I) && pictures.Add("leap_departure"))
                ScreenCapture.CaptureScreenshot(Path.Combine(Arg("-autotest"), "leap_departure.png"));
            if (numbers && s.def.id == requested && refunded && !refired)
                Debug.Log($"[KnightRetry] {s.def.id} cooldown={F(s.cd)}");
            castNumber++;
            if (numbers && Time.time - rollEnded < .4999f) badTiming++;
            minGap = Mathf.Min(minGap, Time.time - priorStart);
            priorStart = Time.time; sawStart = true;
        }
        internal static void Refunded(Hero h, OwnedSkill s, string reason)
        {
            if (!Logging) return;
            // A refunded wind-up releases its reservation. BeforeHit still measures the gap between landed blows.
            priorStart = float.NegativeInfinity;
            if (s.def.id == requested && reason == "roll") { refunds++; canceledCast = castNumber; refunded |= s.cd == 0; }
            Debug.Log($"[KnightRefund] {s.def.id} t={F(Time.time)} clip={F(h.TechniqueClipTime)} cooldown={F(s.cd)} reason={reason}");
        }
        static float Dealt(string id)
        {
            return Battle.I.KnightProofDamage.TryGetValue(id, out var value) ? value : 0;
        }
        internal static bool MeasureWeapon => numbers && Battle.I;
        internal static float WeaponLedger => Dealt("Sword") + Dealt("Weapon Attack");
        internal static void WeaponHit(float before) => weaponDamage += WeaponLedger - before;

        internal static void BeforeHit(Hero h, OwnedSkill s)
        {
            if (!Logging) return;
            damageBefore = Dealt(s.def.name);
            float gap = Time.time - h.PreviousTechniqueHit;
            minGap = Mathf.Min(minGap, gap);
            if (!numbers) return;
            if (previousId != null && previousId != s.def.id) crossSkillGaps++;
            previousId = s.def.id;
            if (s.def.id == requested)
            {
                fires++;
                if (refunded) refired = true;
            }
            firesBy[s.def.id] = (firesBy.TryGetValue(s.def.id, out var fb) ? fb : 0) + 1;
            // The Gate 0 value is the shipped table's contact. The blow lands on the first frame at or past it, so a
            // frame's clip advance (deltaTime x clip speed) is the floor of the error at any game speed.
            bool great = Weapons.Current == WeaponType.Greatsword;
            float gateTime = Techniques.ById[s.def.id].Selected(great).Contact(great);
            float error = Mathf.Abs(h.TechniqueClipTime - gateTime), step = h.TechniqueFrameStep;
            maxError = Mathf.Max(maxError, error);
            maxBeyondFrame = Mathf.Max(maxBeyondFrame, error - step);
            if (error > Mathf.Max(.05f, step + .005f) || gap < 1.2f - .0001f || castNumber == canceledCast || Time.time-rollEnded < .4999f) badTiming++;
            Debug.Log($"[KnightTiming] {s.def.id} {h.TechniqueClipKey} observed={F(h.TechniqueClipTime)} gate={F(gateTime)} frameStep={F(step)} gap={F(gap)} sinceRollEnd={F(Time.time-rollEnded)} cast={castNumber}");
        }
        internal static void Contact(string id)
        {
            if (!numbers) return;
            if (id == requested) contacts++;
            contactsBy[id] = (contactsBy.TryGetValue(id, out var c) ? c : 0) + 1;
        }
        internal static void StompFroze(int n) { if (numbers) { stompFires++; stompFrozen += n; } }
        internal static void StompShattered() { if (numbers) stompShattered++; }
        internal static void DoomHit(bool special) { if (numbers) { doomFires++; if (special) doomSpecial++; } }
        internal static void DoomSpread(int n) { if (numbers) { doomSpreads++; doomSpreadFoes += n; } }
        internal static void CryFired() { if (numbers) cryFires++; }
        internal static void StealWindow(float share) { if (numbers && Battle.I && !Battle.I.over) stealPeak = Mathf.Max(stealPeak, share); }
        internal static void AfterHit(Hero h, OwnedSkill s, int foes)
        {
            if (Logging) Debug.Log($"[Technique] {s.def.id} t={F(Battle.I.time)} foes={foes} dmg={F(Dealt(s.def.name)-damageBefore)}");
            if (!shots || foes <= 0 || !ClearBattleFrame(Battle.I)) return;
            string id = s.def.id;
            if (pictures.Contains(id) || fallbackPairs.TryGetValue(id, out var pair) && foes <= pair.foes ||
                !takingPair.Add(id)) return;
            runner.StartCoroutine(Capture(id, foes, Battle.I));
        }

        static bool ClearBattleFrame(Battle battle)
        {
            if (!battle || battle != Battle.I || battle.over || GameState.Flow != FlowState.Battle ||
                Time.timeScale <= 0f || GameState.SigilChoiceOpen || GameState.ArmouryOpen) return false;
            var ui = GMUIRoot.Instance;
            var banner = ui ? ui.banner : null;
            if (!banner || !banner.group) return battle.time >= 12f;
            return !banner.group.gameObject.activeInHierarchy || banner.group.alpha <= 0f;
        }

        sealed class ContactPair
        {
            public int foes, frameA, frameB;
            public float contact, delayA, delayB, stepA, stepB;
            public byte[] a, b;
        }

        static IEnumerator Capture(string id, int foes, Battle battle)
        {
            double start = Time.timeAsDouble;
            var pair = new ContactPair { foes = foes, contact = battle.time };
            Texture2D first = null, second = null;
            try
            {
                // Sample rendered gameplay time, including on the default 3x numbers run.
                // Both deadlines are relative to the contact. Encode only after both readbacks.
                do { yield return endFrame; if (!ClearBattleFrame(battle)) yield break; }
                while (Time.timeAsDouble < start + .15);
                pair.delayA = (float)(Time.timeAsDouble - start);
                if (pair.delayA >= .35f) yield break;
                pair.frameA = Time.frameCount;
                pair.stepA = Time.deltaTime;
                first = ScreenCapture.CaptureScreenshotAsTexture();
                do { yield return endFrame; if (!ClearBattleFrame(battle)) yield break; }
                while (Time.timeAsDouble < start + .35);
                pair.delayB = (float)(Time.timeAsDouble - start);
                pair.frameB = Time.frameCount;
                pair.stepB = Time.deltaTime;
                second = ScreenCapture.CaptureScreenshotAsTexture();
                if (id == "rimesweep") LogWakeView(pair.contact);
                pair.a = first.EncodeToPNG();
                pair.b = second.EncodeToPNG();
                if (foes >= 3)
                {
                    SavePair(id, pair);
                    fallbackPairs.Remove(id);
                }
                else fallbackPairs[id] = pair;
            }
            finally
            {
                if (first) Destroy(first);
                if (second) Destroy(second);
                takingPair.Remove(id);
            }
        }

        static void SavePair(string id, ContactPair pair)
        {
            string path = Arg("-autotest");
            File.WriteAllBytes(Path.Combine(path, id + ".png"), pair.a);
            File.WriteAllBytes(Path.Combine(path, id + "_b.png"), pair.b);
            pictures.Add(id);
            Debug.Log($"[KnightShot] {id} t={F(pair.contact)} foes={pair.foes} delayA={F(pair.delayA)} delayB={F(pair.delayB)} stepA={F(pair.stepA)} stepB={F(pair.stepB)} frames={pair.frameA},{pair.frameB}");
        }

        static void SaveFallbackPairs()
        {
            foreach (var entry in fallbackPairs) SavePair(entry.Key, entry.Value);
            fallbackPairs.Clear();
        }

        // The old 046s shot also shows blue foreground geometry before the first sweep.
        // Report visible scenery bounds on the sightline without altering the captured view.
        static void LogWakeView(float contact)
        {
            var marks = FxPool.LiveFrom(0).Where(f => f.key == FxPool.RimeWake && f.go).ToList();
            var cam = Camera.main;
            if (!cam || !Hero.I) return;
            var eye = cam.transform.position;
            var toHero = Hero.I.transform.position + Vector3.up - eye;
            var ray = new Ray(eye, toHero.normalized);
            var foreground = new List<string>();
            foreach (var r in FindObjectsByType<MeshRenderer>())
            {
                if (!r.isVisible || r.forceRenderingOff || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly ||
                    !r.bounds.IntersectRay(ray, out var distance) || distance >= toHero.magnitude - 1f) continue;
                var material = r.sharedMaterial;
                if (material && material.renderQueue >= (int)RenderQueue.AlphaTest)
                    foreground.Add($"{TreePath(r.transform)} ({material.name})");
            }
            float width = marks.Count > 0 ? marks[0].go.transform.localScale.z : 0f;
            Debug.Log($"[KnightWakeView] t={F(contact)} marks={marks.Count} width={F(width)} foregroundBounds=[{string.Join(", ", foreground)}]");
        }

        Battle observed; int observedLevel = -1, peakLevel;
        void Update()
        {
            if (!numbers) return;
            if (!observed && Battle.I && Hero.I && GameState.Flow == FlowState.Battle)
            {
                observed = Battle.I;
                int expected = AutoPilot.ArgInt("-heldcount", 0);
                if (observed.taken != expected) throw new InvalidOperationException("Unexpected held count " + observed.taken);
            }
            if (!observed || finished) return;
            if (observed.over || GameState.Flow == FlowState.Result) { FinishNumbers(); return; }
            if (GameState.Flow != FlowState.Battle || Time.timeScale == 0 || GameState.SigilChoiceOpen) return;
            if (Techniques.CryActive) cryUp += Time.deltaTime;
            peakLevel = Mathf.Max(peakLevel, Battle.Build.level);   // a lost battle restores the entry level before the receipt
            Time.timeScale = Args.Contains("-knightnormal") ? 1 : 3;
            if (observedLevel != Battle.Build.level || Battle.Build.attack.mastery ||
                Battle.Build.skills.Any(s => s.def.id != requested && (!mixed || !companions.Contains(s.def.id) || s.Upgrades != 0 || s.mastery)))
            {
                SetLoadout();
                observedLevel = Battle.Build.level;
            }
        }
        // Control the offensive loadout across map seeds. The bot still earns levels
        // and plays the battle. Normal gameplay never enters this proof path.
        static void SetLoadout()
        {
            var build = Battle.Build;
            if (Args.Contains("-knightrefund")) build.keystones.RemoveAll(k => k.id == "unmoved");
            build.skills.RemoveAll(s => s.def.id != requested && !(mixed && companions.Contains(s.def.id)));
            if (mixed) foreach (var id in companions)
            {
                var companion = HoldForTest(build, id);
                Array.Clear(companion.up, 0, companion.up.Length);
                companion.mastery = companion.capstone = companion.evolved = false; companion.Relevel();
            }
            var target = HoldForTest(build, requested);
            Array.Clear(target.up, 0, target.up.Length);
            foreach (var track in Techniques.Tracks[requested].tracks) target.up[track.index] = 1;
            target.mastery = true; target.capstone = target.evolved = false; target.Relevel();
            var attack = build.attack;
            attack.up[SkillTracks.Extra] = 0;
            attack.mastery = attack.capstone = attack.evolved = false; attack.Relevel();
        }
        void FinishNumbers()
        {
            finished = true;
            float seconds = Mathf.Max(.001f, observed.time);
            var ledger = observed.KnightProofDamage;
            float total = ledger.Values.Sum();
            float attack = weaponDamage;
            float skill = Dealt(BuildData.Skill(requested).name);
            float attackShare = total > 0 ? attack/total : 0, techniqueShare = total > 0 ? skill/total : 0;
            bool refundPass = !Args.Contains("-knightrefund") || refunds > 0 && refunded && refired;
            bool allUnderCeiling = total > 0 && BuildData.Skills.Where(d => Techniques.Owns(d.id)).All(d => Dealt(d.name) / total <= .35f);
            bool pass = allUnderCeiling && (!mixed || crossSkillGaps > 0) && total > 0 && sawStart && fires >= 2 && minGap >= 1.1999f && badTiming == 0 &&
                attackShare >= .25f && techniqueShare <= .35f && refundPass;
            Debug.Log($"[KnightLedger] {string.Join(", ", ledger.Select(pair => pair.Key + "=" + F(pair.Value)))} incoming={F(Hero.DamageBy.Values.Sum())}");
            int levels = Mathf.Max(peakLevel, Battle.Build.level) - observed.entryLevel;
            Debug.Log($"[KnightNumbers] {requested} seed={Arg("-seed")} battle={observed.taken+1} weapon={weapon} seconds={F(seconds)} fires={fires} perMin={F(60*fires/seconds)} foesPerFire={F(fires > 0 ? (float)contacts/fires : 0)} attackShare={F(attackShare)} techniqueShare={F(techniqueShare)} minGap={F(minGap)} maxTimingError={F(maxError)} beyondFrame={F(maxBeyondFrame)} refunds={refunds} refired={refired} crossSkillGaps={crossSkillGaps} levels={levels} plannedLevels={BuildData.BattlePicks(observed.taken)} def={Arg("-knightdef") ?? "-"} result={(pass ? "PASS" : "REVIEW")}");
            if (mixed)
                foreach (var id in companions.Prepend(requested))
                {
                    int f = firesBy.TryGetValue(id, out var x) ? x : 0, c = contactsBy.TryGetValue(id, out var y) ? y : 0;
                    Debug.Log($"[KnightMix] {id} seed={Arg("-seed")} battle={observed.taken+1} weapon={weapon} fires={f} perMin={F2(60*f/seconds)} foesPerFire={F2(f > 0 ? (float)c/f : 0)} share={F(total > 0 ? Dealt(BuildData.Skill(id).name)/total : 0)} attackShare={F(attackShare)}");
                }
            var ids = mixed ? companions.Prepend(requested).ToArray() : new[] { requested };
            if (ids.Contains("rimestomp")) Debug.Log($"[KnightWave2] rimestomp fires={stompFires} frozenPerFire={F2(stompFires > 0 ? (float)stompFrozen/stompFires : 0)} frozen={stompFrozen} shatteredByShatterblow={stompShattered} shatterShare={F2(stompFrozen > 0 ? (float)stompShattered/stompFrozen : 0)}");
            if (ids.Contains("doomingblow")) Debug.Log($"[KnightWave2] doomingblow fires={doomFires} specialShare={F2(doomFires > 0 ? (float)doomSpecial/doomFires : 0)} spreads={doomSpreads} spreadFoes={doomSpreadFoes}");
            if (ids.Contains("warcry")) Debug.Log($"[KnightWave2] warcry fires={cryFires} upSecondsPerMin={F2(60*cryUp/seconds)} lifeHealedByCry={F2(Techniques.CryHealed)} lifeHealedByCryPerMin={F2(60*Techniques.CryHealed/seconds)} hpMax={F2(Hero.I ? Hero.I.HpMax : 0)} peakStealShareOfMaxPerSecond={F(stealPeak)} cap=0.0300 underCap={stealPeak <= .0301f}");
            Time.timeScale = 1;
        }

        // Battle frames are 1920x1080; the close camera renders its own 1280x720 frames (no inset).
        const int Frames = 90, W = 1920, H = 1080, CW = 1280, CH = 720, Prime = 4;
        static readonly WaitForEndOfFrame endFrame = new();
        sealed class Exposure
        {
            public byte[] jpg, closeJpg;
            public int frame;
            public float clip, foot;
            public bool firstClip;
        }
        float deadline;
        // -gatetakes id:clip,id,... renders only those takes (a quick check) into gate0\knight_quick.
        static readonly string[] gateTakes = (Arg("-gatetakes") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        static bool Wanted(string id, string key) => gateTakes.Length == 0 || gateTakes.Contains(id) || gateTakes.Contains(id + ":" + key);

        // The battle wears what the launcher's -gear names; make sure the Gate hero wears exactly that, as in battle.
        static void WearGateGear(Hero hero)
        {
            var b = hero.body;
            string blade = weapon == "greatsword" ? "executioners_greatsword" : GearTable.StarterId;
            Debug.Log($"[Gate0] worn at battle start: {Gear.WornLine()}; hand {b.WeaponOf ?? "-"}; armour {b.LookOf(HeroBody.Look.Armour) ?? "-"}; gloves {b.LookOf(HeroBody.Look.Gloves) ?? "-"}");
            foreach (var id in new[] { blade, "bonewardens_mail", "gravediggers_gauntlets" })
            {
                var d = GearTable.Get(id) ?? throw new InvalidOperationException("Unknown gear " + id);
                var on = Gear.Worn(d.slot);
                if (on != null && on.id == id) continue;
                Debug.Log($"[Gate0] {d.slot} slot held {(on == null ? "nothing" : on.id)}; wearing {id}");
                var p = id == GearTable.StarterId ? Gear.StarterPiece : Gear.NewPiece(id, 0, "Gate 0");
                if (p == null) throw new InvalidOperationException("No piece for " + id);
                if (id != GearTable.StarterId) Gear.Add(p, false);
                if (!Gear.Equip(p.uid)) throw new InvalidOperationException("Could not wear " + id);
            }
            GM.DressBody(b);
            hero.GateStance();
            var held = b.Held;
            float length = 0;
            if (held)
                foreach (var r in held.GetComponentsInChildren<Renderer>(true))
                    length = Mathf.Max(length, r.bounds.size.magnitude);
            Debug.Log($"[Gate0] wearing {Gear.WornLine()}; weapon type {Weapons.Current}; hand {b.WeaponOf ?? "-"} (about {length:0.00} m, renderers {(held ? held.GetComponentsInChildren<Renderer>(true).Count(r => r.enabled && r.gameObject.activeInHierarchy) : 0)}); armour {b.LookOf(HeroBody.Look.Armour) ?? "-"}; gloves {b.LookOf(HeroBody.Look.Gloves) ?? "-"}; two-hand grip {(b.GetComponent<TwoHandGrip>() ? "on" : "off")}");
            if (!held || b.LookOf(HeroBody.Look.Armour) == null || b.LookOf(HeroBody.Look.Gloves) == null)
                throw new InvalidOperationException("Gate 0 hero is not wearing the battle gear");
        }

        // Stops effects still running from the battle's opening (spawn flames and the like) so no stray glow crosses a take.
        static void QuietField(Hero hero, string when)
        {
            var live = FxPool.LiveFrom(0).Where(f => f.go && f.go.activeInHierarchy).Select(f => f.key).ToList();
            if (live.Count > 0) Debug.Log($"[Gate0] {when}: stopping {live.Count} pooled effects: {string.Join(", ", live.GroupBy(k => k).Select(g => g.Key + "x" + g.Count()))}");
            FxPool.StopAll();
            var stopped = new List<string>();
            foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            {
                if (!ps || !ps.gameObject.activeInHierarchy || ps.transform.IsChildOf(hero.transform)) continue;
                if (ps.particleCount == 0 && !ps.isPlaying) continue;
                if (!Cyanish(ps)) continue;
                stopped.Add($"{TreePath(ps.transform)} at {ps.transform.position}");
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.gameObject.SetActive(false);
            }
            if (stopped.Count > 0) Debug.Log($"[Gate0] {when}: hid {stopped.Count} ice-blue particle systems: {string.Join("; ", stopped)}");
        }
        static bool Cyanish(ParticleSystem ps)
        {
            static bool Blue(Color c) => c.b > .6f && c.g > .5f && c.r < .55f && c.b - c.r > .3f;
            if (Blue(ps.main.startColor.Evaluate(.5f))) return true;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            var m = r ? r.sharedMaterial : null;
            if (!m) return false;
            foreach (var p in new[] { "_BaseColor", "_Color", "_TintColor", "_EmissionColor" })
                if (m.HasProperty(p) && Blue(m.GetColor(p))) return true;
            return false;
        }
        static string TreePath(Transform t) => t.parent ? TreePath(t.parent) + "/" + t.name : t.name;
        // Saturated ice-blue pixels in the battle frame (sampled); the field's own blues sit well below this.
        static readonly List<Vector2> cyanAt = new();
        static string noneLogged;
        static int CyanPixels(Texture2D img)
        {
            var px = img.GetPixels32(); int n = 0; cyanAt.Clear();
            int w = img.width;
            for (int i = 0; i < px.Length; i += 5)
            {
                var c = px[i];
                if (c.r < 120 && c.g > 175 && c.b > 205 && c.b - c.r > 110)
                {
                    n++;
                    if (n % 7 == 1 && cyanAt.Count < 400) cyanAt.Add(new Vector2((i % w) / (float)w, (i / w) / (float)img.height));
                }
            }
            return n;
        }
        // The blobs are see-through scenery (glow cards, flame particles) between the high battle camera and the hero, which
        // the follow camera's occluder fade does not cover. Finds the transparent renderers in front of the hero that cover
        // the ice-blue pixels, logs them and stops drawing them for the rest of the Gate run.
        static int HideCyan(Camera cam, Hero hero, string name)
        {
            if (cyanAt.Count == 0) return 0;
            float heroDist = Vector3.Distance(cam.transform.position, hero.transform.position);
            var hidden = new List<string>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r || r.forceRenderingOff || !r.enabled || !r.gameObject.activeInHierarchy || r.transform.IsChildOf(hero.transform)) continue;
                bool seeThrough = r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer ||
                    r.sharedMaterials.Length > 0 && r.sharedMaterials.All(m => m && m.renderQueue >= 2450);
                if (!seeThrough) continue;
                var bb = r.bounds;
                if (Mathf.Sqrt(bb.SqrDistance(cam.transform.position)) > heroDist + 1f) continue;
                Vector2 lo = new(float.MaxValue, float.MaxValue), hi = new(float.MinValue, float.MinValue); bool front = false;
                for (int k = 0; k < 8; k++)
                {
                    var corner = bb.center + Vector3.Scale(bb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                    var v = cam.WorldToViewportPoint(corner);
                    if (v.z <= 0) { lo = new Vector2(-10, -10); hi = new Vector2(10, 10); front = true; break; }
                    front = true; lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v);
                }
                if (!front || !cyanAt.Any(p => p.x >= lo.x && p.x <= hi.x && p.y >= lo.y && p.y <= hi.y)) continue;
                r.forceRenderingOff = true;
                hidden.Add($"{TreePath(r.transform)} ({r.GetType().Name}, {(r.sharedMaterial ? r.sharedMaterial.name : "-")}) at {bb.center}");
            }
            if (hidden.Count > 0) Debug.Log($"[Gate0] {name}: hid {hidden.Count} see-through renderers over the ice-blue blobs: {string.Join("; ", hidden)}");
            else if (noneLogged != name.Split(' ')[0]) { noneLogged = name.Split(' ')[0]; Debug.Log($"[Gate0] {name}: ice-blue blobs, no see-through renderer in front of the hero covers them"); }
            return hidden.Count;
        }

        IEnumerator Start()
        {
            if (!gate) yield break;
            deadline = Time.realtimeSinceStartup + 180;
            while (GameState.Flow != FlowState.Battle || !Battle.I || !Hero.I || !CameraRig.I)
            {
                if (Time.realtimeSinceStartup >= deadline) { Debug.LogError("[Gate0] battle load timeout"); Application.Quit(2); yield break; }
                yield return null;
            }
            // The campaign has dressed the body and selected the actual follow camera.
            AutoPilot.I.StopAllCoroutines(); AutoPilot.I.enabled = false;
            bool field = Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount)
                .Any(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name == "Battle_ColdHarrow");
            if (!field) throw new InvalidOperationException("Gate 0 requires Battle_ColdHarrow");
            var hero = Hero.I;
            hero.enabled = false;
            Battle.I.StopAllCoroutines(); Battle.I.enabled = false; Horde.I.enabled = false;
            foreach (var e in Enemy.All) if (e) e.gameObject.SetActive(false);
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
            Time.timeScale = 1; Time.captureFramerate = 30;
            WearGateGear(hero);
            for (int i = 0; i < 20; i++) yield return null;
            QuietField(hero, "gate start");
            CameraRig.I.enabled = false;
            var cam = GM.I.cam;
            cam.aspect = W / (float)H;
            // Close camera: a low three-quarter view from the sword-arm side, 3.4 m out, the whole body and blade in frame.
            var close = new GameObject("Knight close camera").AddComponent<Camera>();
            close.CopyFrom(cam); close.enabled = false;
            close.orthographic = false; close.fieldOfView = 58f; close.nearClipPlane = .05f; close.farClipPlane = 120f;
            close.aspect = CW / (float)CH;
            var focus = hero.transform.position + Vector3.up * 1.05f;
            var side = Quaternion.Euler(0, 55, 0) * hero.transform.forward;
            close.transform.position = hero.transform.position + side * 3.4f + Vector3.up * 1.0f;
            close.transform.LookAt(focus);
            Debug.Log($"[Gate0] close camera {close.transform.position} looking at {focus}, {Vector3.Distance(close.transform.position, focus):0.00} m, fov 58; battle camera {cam.transform.position}");
            if (!hero.body.Held || !hero.body.rightHand || !hero.body.animator) throw new InvalidOperationException("Missing worn body or grip");
            if (weapon == "greatsword" && !hero.body.GetComponent<TwoHandGrip>()) throw new InvalidOperationException("Missing greatsword grip");
            var log = hero.GetComponent<MotionLog>();
            if (!log) hero.gameObject.AddComponent<MotionLog>();
            var arm = hero.body.GetComponentInChildren<Anim>();
            var foot = hero.body.animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var rt = new RenderTexture(W, H, 24);
            var crt = new RenderTexture(CW, CH, 24);
            var image = new Texture2D(W, H, TextureFormat.RGB24, false);
            var closeImage = new Texture2D(CW, CH, TextureFormat.RGB24, false);
            string outRoot = gateTakes.Length > 0 ? gateRoot + "_quick" : gateRoot;
            if (!Local(Directory.GetCurrentDirectory(), outRoot)) throw new IOException("Linked output " + outRoot);
            Directory.CreateDirectory(outRoot);
            using var table = new StreamWriter(System.IO.Path.Combine(outRoot, "contacts_" + weapon + ".tsv"), false);
            table.WriteLine("technique\tclip\thit\tlength\tmetric\tframe\tframes\tfollow");
            foreach (var row in Techniques.Clips.Where(row => BuildData.Skill(row.id) != null))
            foreach (var take in row.Auditions)
            {
                if (!Wanted(row.id, take.key)) continue;
                string name = row.id + "_" + take.key + "_" + weapon;
                string dest = System.IO.Path.Combine(outRoot, name);
                if (!Local(Directory.GetCurrentDirectory(), dest)) throw new IOException("Linked take folder " + dest);
                Directory.CreateDirectory(dest);
                QuietField(hero, name);
                var spin = take.key == "BodySpin";
                var sprint = row.id == "onslaught";
                var clip = spin ? null : Library.Clip(take.key);
                var follow = take.then == null ? null : Library.AnimClip(take.then);
                if (!spin && (clip == null || !clip.clip)) throw new InvalidOperationException("Missing " + take.key);
                float length = spin ? .35f : clip.clip.length;
                float contact = take.Contact(weapon == "greatsword");
                // Include the full first strike in a chained audition so its contact can be measured independently.
                float firstLength = follow && clip.strikeEnd > 0 ? clip.strikeEnd : length;
                float lead = sprint ? .4f : 0;
                float nextStart = follow ? Mathf.Max(0, take.thenHit - .12f) : 0;
                float span = lead + firstLength + (follow ? follow.length - nextStart : 0);
                // Warm from a clean stance between takes. The existing graph and the
                // two-hand LateUpdate solver evaluate before MotionLog (order 1000).
                arm.Stop(.01f); arm.MoveDir(Vector3.forward); arm.Move(hero.RunSpeed); arm.SetSplit(1, true);
                for (int i = 0; i < 8; i++) yield return null;
                // Settle on the take's first pose before recording, so the jump from the stance is not read as the blow.
                if (!spin)
                {
                    var first = sprint ? Library.AnimClip("k_sprint_F") : clip.clip;
                    arm.SetSplit(sprint ? 0 : 1, true);
                    arm.Play(first, .001f, 0f, 0f, true);
                    for (int i = 0; i < Prime; i++) { arm.SeekAction(0f); yield return null; }
                }
                string motion = System.IO.Path.Combine(dest, "motion.csv");
                MotionLog.Tag = row.id; MotionLog.Begin(motion);
                var photos = new Exposure[Frames];
                float previousSpin = 0;
                int cyanPeak = 0, cyanFrame = -1;
                if (spin) hero.BodySpin(.35f);
                for (int i = 0; i < Frames; i++)
                {
                    float elapsed = i * span / (Frames - 1);
                    bool inLead = elapsed < lead;
                    float ct = Mathf.Max(0, elapsed - lead);
                    bool next = follow && ct >= firstLength;
                    float source = inLead ? elapsed : next ? nextStart + ct - firstLength : Mathf.Min(ct, length - .0001f);
                    float plantContact = take.key == "t_stomp_hop" && clip.strikeEnd > 0 ? clip.strikeEnd + .12f : contact;
                    bool plant = (row.id == "bonebreaker" || row.id == "rimestomp") &&
                        ct >= Mathf.Max(0, plantContact - .24f) && ct <= plantContact + .06f;
                    arm.SetSplit(plant || inLead ? 0 : 1, true);
                    arm.Move(plant ? 0 : hero.RunSpeed);
                    if (spin) { hero.GateSpinTick(elapsed - previousSpin); previousSpin = elapsed; }
                    else
                    {
                        var pose = inLead ? Library.AnimClip("k_sprint_F") : next ? follow : clip.clip;
                        if (arm.Current != pose) arm.Play(pose, .06f, 0f, source, true);
                        else arm.SeekAction(source);
                    }
                    yield return endFrame;
                    var prev = RenderTexture.active;
                    try
                    {
                        Expose(cam, rt, image);
                        image.Apply(false);
                        int cyan = CyanPixels(image);
                        if (cyan > 40 && HideCyan(cam, hero, name + " frame " + i) > 0)
                        {
                            Expose(cam, rt, image);
                            image.Apply(false);
                            cyan = CyanPixels(image);
                        }
                        if (cyan > cyanPeak) { cyanPeak = cyan; cyanFrame = i; }
                        Expose(close, crt, closeImage);
                        closeImage.Apply(false);
                        photos[i] = new Exposure { frame = Time.frameCount, clip = spin ? elapsed : source,
                            firstClip = !inLead && !next, foot = foot.position.y, jpg = image.EncodeToJPG(92), closeJpg = closeImage.EncodeToJPG(92) };
                    }
                    finally { RenderTexture.active = prev; }
                    yield return null;
                }
                MotionLog.End();
                var samples = File.ReadLines(motion).Skip(1).Select(l => l.Split(',')).ToDictionary(c => int.Parse(c[1], ci));
                var tips = new Dictionary<int, Vector3>();
                foreach (var photo in photos)
                {
                    var c = samples[photo.frame];
                    tips[photo.frame] = hero.transform.TransformPoint(new Vector3(float.Parse(c[16], ci), float.Parse(c[17], ci), float.Parse(c[18], ci)));
                    if (spin) continue;
                    float observedSource = float.Parse(c[5], ci);
                    if (Mathf.Abs(observedSource - photo.clip) > .05f || photo.firstClip && c[4] != clip.clip.name)
                        throw new InvalidOperationException($"Gate 0 pose mismatch {name} frame {photo.frame} observed {c[4]} {c[5]} wanted {photo.clip}");
                    photo.clip = observedSource;
                }
                bool useFoot = take.key == "t_kick" || take.key == "t_stomp" || take.key == "t_stomp_hop";
                float best = float.NegativeInfinity;
                int hit = -1;
                // Frame 0 to 1 is never a blow: the first pose was settled before recording, so start at frame 2.
                for (int i = 2; i < Frames; i++)
                {
                    var p = photos[i]; var prior = photos[i - 1];
                    if (!p.firstClip || !prior.firstClip || p.clip <= prior.clip) continue;
                    if (!spin && !useFoot && clip.strikeEnd > 0 && p.clip > clip.strikeEnd) continue;
                    float footContact = take.key == "t_stomp_hop" && clip.strikeEnd > 0 ? clip.strikeEnd + .12f : contact;
                    if (useFoot && Mathf.Abs(p.clip - footContact) > .23f) continue;
                    float score = useFoot ? -p.foot : Vector3.Distance(tips[p.frame], tips[prior.frame]) / (p.clip - prior.clip);
                    if (score > best) { best = score; hit = i; }
                }
                if (hit < 0 || !useFoot && best < .001f) throw new InvalidOperationException("No measurable contact for " + name);
                string metric = useFoot ? "foot-low-near-contact" : "fastest-blade";
                for (int i = 0; i < Frames; i++)
                {
                    image.LoadImage(photos[i].jpg);
                    closeImage.LoadImage(photos[i].closeJpg);
                    for (int j = Mathf.Max(1, i - 8); j <= i; j++)
                    {
                        var a = tips[photos[j - 1].frame]; var bb = tips[photos[j].frame];
                        Stroke(image, cam, a, bb, 2);
                        Stroke(closeImage, close, a, bb, 3);
                    }
                    image.Apply(false); closeImage.Apply(false);
                    File.WriteAllBytes(System.IO.Path.Combine(dest, $"frame_{i:000}.jpg"), image.EncodeToJPG(90));
                    File.WriteAllBytes(System.IO.Path.Combine(dest, $"close_{i:000}.jpg"), closeImage.EncodeToJPG(90));
                }
                float hitTime = photos[hit].clip;
                table.WriteLine($"{row.id}\t{take.key}\t{F(hitTime)}\t{F(length)}\t{metric}\t{hit}\t{Frames}\t{take.then ?? "-"}");
                table.Flush();
                Debug.Log($"[Gate0] {row.id} {take.key} {weapon} hit={F(hitTime)} len={F(length)} metric={metric} frame={hit} follow={take.then ?? "-"} cyanPeak={cyanPeak}@{cyanFrame}");
            }
            Destroy(image); Destroy(closeImage); rt.Release(); crt.Release(); Destroy(rt); Destroy(crt);
            Debug.Log("[Gate0] complete " + weapon); Application.Quit();
        }
        static void Expose(Camera c, RenderTexture rt, Texture2D image)
        {
            RenderPipeline.SubmitRenderRequest(c, new RenderPipeline.StandardRequest { destination = rt });
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
        }
        static void Stroke(Texture2D image, Camera cam, Vector3 a, Vector3 b, int thick)
        {
            int w = image.width, h = image.height;
            a = cam.WorldToViewportPoint(a); b = cam.WorldToViewportPoint(b);
            if (a.z <= 0 || b.z <= 0) return;
            var start = new Vector2(a.x * w, a.y * h); var end = new Vector2(b.x * w, b.y * h);
            int steps = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(start, end)), 1, 2 * w);
            var gold = new Color32(248, 209, 138, 255);
            for (int i = 0; i <= steps; i++)
            {
                var pixel = Vector2.Lerp(start, end, i / (float)steps);
                int px = Mathf.RoundToInt(pixel.x), py = Mathf.RoundToInt(pixel.y);
                for (int dx = 0; dx < thick; dx++)
                    for (int dy = 0; dy < thick; dy++)
                        if (px + dx >= 0 && py + dy >= 0 && px + dx < w && py + dy < h) image.SetPixel(px + dx, py + dy, gold);
            }
        }
    }
}
