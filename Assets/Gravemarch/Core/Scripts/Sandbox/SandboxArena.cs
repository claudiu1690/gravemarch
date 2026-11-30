#if GM_SANDBOX
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gravemarch.Core
{
    [DefaultExecutionOrder(-200)]
    public sealed partial class SandboxArena : MonoBehaviour
    {
        internal static readonly string[] Hotbar = {
            "rimesweep", "shatterblow", "markingthrust", "headsmansleap",
            "rendingflurry", "bonebreaker", "gravequake", "harvest"
        };
        static readonly string[] weapons = { GearTable.StarterId, "executioners_greatsword", "ossuary_mace" };
        internal static bool Auto { get; private set; }
        internal enum ShakeMode { HeavyOnly, EverySkill, None }
        internal static ShakeMode SkillShake { get; private set; }
        internal static bool QuakeCrack { get; private set; }
        internal static string SaveFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "save"));
        internal static void OpenSaveFolder()
        {
            Directory.CreateDirectory(SaveFolder);
            Campaign.SavePathOverride = Campaign.SavePath;
            Gear.SavePathOverride = Gear.SavePath;
        }

        sealed class Row
        {
            public string id, key, name, lastSkip = "—";
            public OwnedSkill skill;
            public int casts;
            public float last, nextReachTrace;
        }
        readonly Dictionary<string, Row> byId = new();
        readonly List<Row> rows = new();
        Battle battle;
        SelfTest selfTest;
        HordeTest hordeTest;
        FxTest fxTest;
        internal bool RunningFxTest => fxTest != null;
        StreamWriter log;
        GUIStyle label, heading, muted;
        string status = "", logError;
        float flushAt;
        internal static SandboxArena Current { get; private set; }

        internal void Begin(Battle owner)
        {
            battle = owner;
            Auto = false;
            for (int i = 0; i < Hotbar.Length; i++)
            {
                var skill = Battle.Build.Owned(Hotbar[i]);
                if (skill == null) continue;
                Add(skill.def.id, "F" + (i + 1), skill.def.name, skill);
            }
            Add("weapon", "Mouse", Battle.Build.attack.def.name, Battle.Build.attack);
            if (Battle.Build.attack.mastery) Add("cleave", "", "Cleave", Battle.Build.attack);
            Current = this;
            try
            {
                log = new StreamWriter(Path.Combine(SaveFolder, "sandbox_casts.log"), true);
                log.WriteLine("# Knight sandbox " + DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
                log.WriteLine("# game_seconds\tweapon\tskill\tevent\treason");
                log.Flush();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { LogFailed(e); }
            GameEvents.SkillFired += OnAbilityFired;
            battle.PrepareSandbox();
            var args = Environment.GetCommandLineArgs();
            bool Requested(string flag) => Array.Exists(args, arg => string.Equals(arg, flag, StringComparison.OrdinalIgnoreCase));
            if (Requested("-sandboxshieldtest"))
            {
                StartShieldTest();
                return;
            }
            if (Requested("-sandboxmovetest"))
            {
                StartMoveTest();
                return;
            }
            bool testHorde = Requested("-sandboxhordetest");
            if (Requested("-sandboxfxtest")) fxTest = new FxTest(this);
            else if (testHorde || Requested("-sandboxtest"))
            {
                Auto = true;
                Hero.AutoAim = true;
                Hero.ClipInvulnerable = true;
                Application.runInBackground = true;
                if (testHorde)
                {
                    hordeTest = new HordeTest(this);
                    hordeTest.Begin();
                }
                else
                {
                    selfTest = new SelfTest(this);
                    selfTest.Tick();
                }
            }
            else Respawn();
        }

        void Add(string id, string key, string name, OwnedSkill skill)
        {
            var row = new Row { id = id, key = key, name = name, skill = skill };
            byId.Add(id, row);
            rows.Add(row);
        }

        void OnAbilityFired(string id)
        {
            // Techniques report at their animation contact. These two use the game's proc event.
            if (id == "harvest" || id == "cleave") Record(id, null);
        }

        internal void Record(string id, string reason)
        {
            if (id == null || !byId.TryGetValue(id, out var row)) return;
            selfTest?.Record(id, reason);
            hordeTest?.Record(id, reason);
            if (reason == null) fxTest?.GameplayContact(id);
            if (reason == null) { row.casts++; row.last = Time.time; }
            else row.lastSkip = reason;
            LogEvent(id, reason == null ? "cast" : "skip", reason);
        }

        internal void LogEvent(string id, string eventName, string reason)
        {
            if (log == null) return;
            try
            {
                log.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:F3}\t{1}\t{2}\t{3}\t{4}",
                    Time.time, Gear.Worn(GearSlot.Weapon)?.id, id, eventName, reason));
            }
            catch (IOException e) { LogFailed(e); }
        }

        internal void TraceNoTarget(Hero hero, OwnedSkill skill, bool casting, List<Enemy> queried,
            float hitReach, float swingReach, float centreTrigger)
        {
            string id = skill.def.id;
            if (log == null || (id != "rendingflurry" && id != "bonebreaker") ||
                !byId.TryGetValue(id, out var row) || Time.time < row.nextReachTrace) return;
            row.nextReachTrace = Time.time + .5f;

            var origin = hero.transform.position;
            Enemy nearestValid = null, nearestLiving = null;
            float validSq = float.PositiveInfinity, livingSq = float.PositiveInfinity;
            foreach (var foe in Enemy.All)
            {
                if (!foe || !foe.Alive) continue;
                var d = foe.Pos - origin;
                float sq = d.x * d.x + d.z * d.z;
                if (sq < livingSq) { livingSq = sq; nearestLiving = foe; }
                if (sq < validSq && Techniques.Targetable(foe) && !Horde.HiddenFromQuery(foe))
                { validSq = sq; nearestValid = foe; }
            }

            string stage = casting ? "recheck" : "scan";
            string detail = nearestValid ? "nearestValid=" + Describe(nearestValid, validSq) : "nearestValid=none";
            if (nearestLiving && nearestLiving != nearestValid)
                detail += " nearestLiving=" + Describe(nearestLiving, livingSq);
            if (!nearestLiving)
                detail += FormattableString.Invariant($" centre_m=n/a edge_m=n/a triggerCentre_m=n/a baseTrigger_m={centreTrigger:F3} angle_deg=n/a filter=no living foes");
            LogEvent(id, "reach", stage + " | " + detail);

            string Describe(Enemy foe, float sq)
            {
                var d = foe.Pos - origin;
                d.y = 0f;
                var forward = hero.transform.forward;
                forward.y = 0f;
                float angle = Vector3.Angle(forward, d), centre = Mathf.Sqrt(sq);
                float edge = Mathf.Max(0f, centre - foe.Radius);
                float limit = Horde.QueryCentreReach(foe, hitReach, Techniques.For(skill).meleePadding, swingReach, centreTrigger);
                string filter;
                if (foe.InTell) filter = "spawn tell";
                else if (Horde.HiddenFromQuery(foe)) filter = "waiting target";
                else if (sq > limit * limit) filter = "outside reach";
                else if (!queried.Contains(foe)) filter = "spatial grid";
                else if (foe.warded) filter = "warded";
                else if (foe.state == Enemy.State.Wander || foe.state == Enemy.State.Rising) filter = foe.state.ToString();
                else filter = "aim selection";
                return FormattableString.Invariant($"{foe.kind.id}#{foe.serial} centre_m={centre:F3} edge_m={edge:F3} triggerCentre_m={limit:F3} angle_deg={angle:F1} filter={filter}");
            }
        }

        void LogFailed(Exception e)
        {
            logError = "Cast log unavailable";
            Debug.LogError(logError + ": " + e.Message);
            CloseLog();
        }

        void CloseLog()
        {
            var writer = log;
            log = null;
            try { writer?.Dispose(); } catch (IOException e) { Debug.LogError(e.Message); }
        }

        void OnDestroy()
        {
            GameEvents.SkillFired -= OnAbilityFired;
            if (Current == this) Current = null;
            fxTest?.RestoreCaptureRate();
            if (shield) Destroy(shield.gameObject);
            CloseLog();
        }

        void Respawn() => status = battle.RespawnSandboxCrowd() + " foes spawned";
        void SpawnCaptain() => status = battle.SpawnSandboxCaptain();
        internal void RecordHordeKill() => hordeTest?.Kill();

        void Update()
        {
            if (!battle) return;
            if (log != null && Time.unscaledTime >= flushAt)
            {
                flushAt = Time.unscaledTime + .5f;
                try { log.Flush(); } catch (IOException e) { LogFailed(e); }
            }
            var hero = Hero.I;
            if (!hero || GameState.Flow != FlowState.Battle) return;
            if (fxTest != null) { fxTest.Tick(hero); return; }
            if (moveTest || shieldTest) return;
            if (GameState.CaptainCame) battle.TickCaptainCalls();
            battle.TickSandboxHorde();
            if (hordeTest != null) return;
            if (selfTest != null) { selfTest.Tick(); return; }
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) { Application.Quit(); return; }
            if (kb.vKey.wasPressedThisFrame) SkillShake = (ShakeMode)(((int)SkillShake + 1) % 3);
            if (kb.qKey.wasPressedThisFrame) QuakeCrack = !QuakeCrack;
            if (kb.tKey.wasPressedThisFrame)
            {
                Auto = !Auto;
                if (!Auto) hero.SandboxStopAuto();
            }
            if (kb.digit1Key.wasPressedThisFrame) GM.I.EquipSandboxWeapon(weapons[0]);
            if (kb.digit2Key.wasPressedThisFrame) GM.I.EquipSandboxWeapon(weapons[1]);
            if (kb.digit3Key.wasPressedThisFrame) GM.I.EquipSandboxWeapon(weapons[2]);
            HandleMoveKeys(kb);
            if (kb.digit5Key.wasPressedThisFrame) shieldRequested = !shieldRequested;
            if (kb.gKey.wasPressedThisFrame) Hero.ClipInvulnerable = !Hero.ClipInvulnerable;
            if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) ChangeLevel(hero, 1);
            if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) ChangeLevel(hero, -1);
            if (kb.hKey.wasPressedThisFrame)
            {
                if (battle.SandboxHordeRunning) { battle.ClearSandboxFoes(); status = "Horde stopped"; }
                else { battle.StartSandboxHorde(); status = ""; }
            }
            if (battle.SandboxHordeRunning)
            {
                if (kb.leftBracketKey.wasPressedThisFrame) battle.ChangeSandboxScale(-1);
                if (kb.rightBracketKey.wasPressedThisFrame) battle.ChangeSandboxScale(1);
            }
            if (kb.rKey.wasPressedThisFrame) Respawn();
            if (kb.cKey.wasPressedThisFrame)
            {
                if (battle.SandboxHordeRunning) status = "The Bone Captain arrives at 3:00";
                else SpawnCaptain();
            }
            if (kb.kKey.wasPressedThisFrame) { battle.ClearSandboxFoes(); status = "Field cleared"; }
            for (int i = 0; i < Hotbar.Length; i++)
                if (kb[Key.F1 + i].wasPressedThisFrame && byId.TryGetValue(Hotbar[i], out var row))
                    hero.SandboxFire(row.skill);
        }

        void LateUpdate()
        {
            hordeTest?.Tick();
            if (Hero.I) UpdateShield(Hero.I);
        }

        static void ChangeLevel(Hero hero, int delta)
        {
            var build = Battle.Build;
            if (delta > 0 && build.level == int.MaxValue || delta < 0 && build.level == 1) return;
            build.level += delta;
            float life = Stats.StartingLife(build.level);
            if (!hero.Dead) hero.Hp = Mathf.Clamp(hero.Hp + life - hero.HpMax, 1f, life);
            hero.HpMax = life;
            GameState.Level = build.level;
        }

        static string Timer(Row row)
        {
            if (row.id == "weapon") return "On swing";
            if (row.id == "cleave" || row.id == "harvest")
            {
                bool cleave = row.id == "cleave";
                int total = cleave ? SkillTracks.CleaveEvery(row.skill) : SkillTracks.HarvestNeed(row.skill);
                int left = Mathf.RoundToInt(Abilities.Cooldown01(row.skill) * total);
                return $"{left}/{total} {(cleave ? "swings" : "kills")}";
            }
            return $"{Mathf.Max(0, row.skill.cd):0.0} / {SkillTracks.Every(row.skill):0.#} s";
        }

        void OnGUI()
        {
            if (RunningFxTest || shieldTest || !battle || !Hero.I || Event.current.type != EventType.Repaint) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = new Color(.93f, .94f, .90f) } };
                heading = new GUIStyle(label) { fontStyle = FontStyle.Bold, fontSize = 21, normal = { textColor = new Color(.96f, .84f, .57f) } };
                muted = new GUIStyle(label) { normal = { textColor = new Color(.72f, .78f, .78f) } };
            }
            var oldMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            try
            {
                const int width = 706;
                float x = 14, y = 14;
                void Plate(float height)
                {
                    var tint = GUI.color;
                    GUI.color = new Color(.065f, .081f, .085f, .94f);
                    GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
                    GUI.color = tint;
                }
                void Cell(float dx, float w, string s, GUIStyle style) =>
                    GUI.Label(new Rect(x + dx, y, w, 29f), s, style);
                bool showHorde = battle.SandboxHordeRunning || battle.SandboxHordeBroken;
                Plate(86 + rows.Count * 24 + (showHorde ? 25 : 0));
                var worn = Gear.Worn(GearSlot.Weapon);
                y += 7;
                Cell(12, 615, GearTable.Get(worn.id).name + "   ·   Knight skills", heading);
                y += 31;
                Cell(12, 620, $"Level {Battle.Build.level}    Life {Hero.I.Hp:0} / {Hero.I.HpMax:0}    Auto {(Auto ? "on" : "off")}    Invincible {(Hero.ClipInvulnerable ? "on" : "off")}", label);
                Cell(564, 128, $"Shield: {(ShieldVisible ? "on" : "off")}", label);
                y += 25;
                if (showHorde)
                {
                    float elapsed = battle.SandboxElapsed;
                    int seconds = Mathf.FloorToInt(elapsed);
                    int rate = elapsed > 0 ? Mathf.RoundToInt(60 * battle.SandboxKills / elapsed) : 0;
                    string mode = battle.SandboxHordeBroken ? "Horde broken" : "Horde";
                    Cell(12, 688, $"{mode} {seconds / 60}:{seconds % 60:00} · Foes {battle.SandboxLiving} / {battle.SandboxMinimum} · ×{battle.SandboxScale:0.##} · Kills {battle.SandboxKills} ({rate} a minute)", label);
                    y += 25;
                }
                Cell(12, 199, "Key / Skill", muted);
                Cell(214, 106, "Cooldown", muted);
                Cell(322, 77, "Since cast", muted);
                Cell(406, 50, "Casts", muted);
                Cell(461, 178, "Last skip", muted);
                foreach (var row in rows)
                {
                    y += 24;
                    Cell(12, 52, row.key, muted);
                    Cell(67, 148, row.name, label);
                    Cell(214, 106, Timer(row), label);
                    Cell(322, 80, row.casts == 0 ? "—" : $"{Time.time - row.last:0.0} s", label);
                    Cell(406, 52, row.casts.ToString(), label);
                    Cell(461, 240, row.lastSkip, label);
                }
                y = Screen.height / scale - 202;
                Plate(188);
                y += 6;
                Cell(12, 688, "1  Sword      2  Greatsword      3  Mace      4  Axe      5  Shield      F1–F8  Cast skill", label);
                y += 24;
                Cell(12, 688, "T  Toggle auto       R  Respawn crowd       C  Spawn captain       K  Kill all", label);
                y += 24;
                Cell(12, 688, "H  Start / stop horde       [  Fewer foes       ]  More foes", label);
                y += 24;
                string shake = SkillShake == ShakeMode.HeavyOnly ? "Heavy only" : SkillShake == ShakeMode.EverySkill ? "Every skill" : "None";
                Cell(12, 688, $"V  Shake {shake}       Q  Quake {(QuakeCrack ? "Crack" : "Ring")}", label);
                y += 24;
                Cell(12, 620, "G  Toggle invincibility       + / −  Change level       Esc  Quit", label);
                y += 24;
                Cell(12, 688, "WASD / arrows  Move       Space  Dodge       Left / right click  Attack / heavy", label);
                y += 27;
                Cell(12, 620, logError ?? (Hero.I.Dead ? "Knight down · Returning to the arena" : status), muted);
            }
            finally { GUI.matrix = oldMatrix; }
        }
    }
}
#endif
