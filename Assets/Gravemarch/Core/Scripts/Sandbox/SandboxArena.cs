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
            public float last;
        }
        readonly Dictionary<string, Row> byId = new();
        readonly List<Row> rows = new();
        Battle battle;
        SelfTest selfTest;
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
                Add(skill.def.id, "F" + (i + 1), skill.def.name, skill);
            }
            Add("weapon", "Mouse", Battle.Build.attack.def.name, Battle.Build.attack);
            Add("cleave", "", "Cleave", Battle.Build.attack);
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
            if (Array.Exists(Environment.GetCommandLineArgs(), arg =>
                string.Equals(arg, "-sandboxtest", StringComparison.OrdinalIgnoreCase)))
            {
                Auto = true;
                Hero.AutoAim = true;
                Hero.ClipInvulnerable = true;
                Application.runInBackground = true;
                selfTest = new SelfTest(this);
                selfTest.Tick();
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
            if (reason == null) { row.casts++; row.last = Time.time; }
            else row.lastSkip = reason;
            if (log == null) return;
            try
            {
                log.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:F3}\t{1}\t{2}\t{3}\t{4}",
                    Time.time, Gear.Worn(GearSlot.Weapon)?.id, id, reason == null ? "cast" : "skip", reason));
            }
            catch (IOException e) { LogFailed(e); }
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
            CloseLog();
        }

        void Respawn() => status = battle.RespawnSandboxCrowd() + " foes spawned";
        void SpawnCaptain() => status = battle.SpawnSandboxCaptain();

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
            if (GameState.CaptainCame) battle.TickCaptainCalls();
            if (selfTest != null) { selfTest.Tick(); return; }
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) { Application.Quit(); return; }
            if (kb.tKey.wasPressedThisFrame)
            {
                Auto = !Auto;
                if (!Auto) hero.SandboxStopAuto();
            }
            if (kb.digit1Key.wasPressedThisFrame) GM.I.EquipSandboxWeapon(weapons[0]);
            if (kb.digit2Key.wasPressedThisFrame) GM.I.EquipSandboxWeapon(weapons[1]);
            if (kb.digit3Key.wasPressedThisFrame) GM.I.EquipSandboxWeapon(weapons[2]);
            if (kb.gKey.wasPressedThisFrame) Hero.ClipInvulnerable = !Hero.ClipInvulnerable;
            if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) ChangeLevel(hero, 1);
            if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) ChangeLevel(hero, -1);
            if (kb.rKey.wasPressedThisFrame) Respawn();
            if (kb.cKey.wasPressedThisFrame) SpawnCaptain();
            if (kb.kKey.wasPressedThisFrame) { battle.ClearSandboxFoes(); status = "Field cleared"; }
            for (int i = 0; i < Hotbar.Length; i++)
                if (kb[Key.F1 + i].wasPressedThisFrame) hero.SandboxFire(rows[i].skill);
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
            if (!battle || !Hero.I || Event.current.type != EventType.Repaint) return;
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
                Plate(86 + rows.Count * 24);
                var worn = Gear.Worn(GearSlot.Weapon);
                y += 7;
                Cell(12, 615, GearTable.Get(worn.id).name + "   ·   Knight skills", heading);
                y += 31;
                Cell(12, 620, $"Level {Battle.Build.level}    Life {Hero.I.Hp:0} / {Hero.I.HpMax:0}    Auto {(Auto ? "on" : "off")}    Invincible {(Hero.ClipInvulnerable ? "on" : "off")}", label);
                y += 25;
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
                y = Screen.height / scale - 154;
                Plate(140);
                y += 6;
                Cell(12, 620, "1  Sword       2  Greatsword       3  Mace       F1–F8  Cast skill", label);
                y += 24;
            Cell(12, 688, "T  Toggle auto       R  Respawn crowd       C  Spawn captain       K  Kill all", label);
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
