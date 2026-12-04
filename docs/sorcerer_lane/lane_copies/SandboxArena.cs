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
        static readonly string[] weapons = { Weapons.KnightGreatswordItem };
        internal static bool Auto { get; private set; }
        internal enum ShakeMode { HeavyOnly, EverySkill, None }
        internal static ShakeMode SkillShake { get; private set; }
        internal static string DefaultSaveFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "save"));
        internal static string ProjectFolder
        {
            get
            {
                var directory = new DirectoryInfo(Application.dataPath);
                while (directory != null && !File.Exists(Path.Combine(directory.FullName,"ProjectSettings","ProjectVersion.txt")))
                    directory = directory.Parent;
                return directory?.FullName ?? throw new IOException("Sandbox proof requires the player inside the lane copy.");
            }
        }
        internal static string SaveFolder
        {
            get
            {
                if (AutoPilot.IsolatedSaveFolder != null) return AutoPilot.IsolatedSaveFolder;
                var args = Environment.GetCommandLineArgs();
                int index = Array.FindIndex(args,a => string.Equals(a,"-savedir",StringComparison.OrdinalIgnoreCase));
                if (index < 0) return DefaultSaveFolder;
                if (index+1 >= args.Length) throw new IOException("Missing -savedir directory.");
                string root=ProjectFolder;
                string path=Path.GetFullPath(Path.Combine(root,args[index+1]));
                if (!path.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                    throw new IOException("The sandbox save directory must be inside the lane copy.");
                return path;
            }
        }
        internal static void OpenSaveFolder()
        {
            Directory.CreateDirectory(SaveFolder);
            Campaign.SavePathOverride = Campaign.SavePath;
            Gear.SavePathOverride = Gear.SavePath;
        }

        sealed class Row
        {
            public string id, key, name, shortName;
            public OwnedSkill skill;
            public int casts;
            public float nextReachTrace;
        }
        readonly Dictionary<string, Row> byId = new();
        readonly List<Row> rows = new();
        Battle battle;
        SelfTest selfTest;
        HordeTest hordeTest;
        FxTest fxTest;
        internal bool RunningFxTest => fxTest != null;
        StreamWriter log;
        GUIStyle label, count, muted;
        bool overlayShown = true;
        string status = "", logError;
        float flushAt;
        internal static SandboxArena Current { get; private set; }

        internal void Begin(Battle owner)
        {
            battle = owner;
            Auto = false;
            for (int i = 0; i < SpellIds.Length; i++)
            {
                var skill = i == 0 ? Battle.Build.attack : Battle.Build.Owned(SpellIds[i]);
                Add(SpellIds[i], i == 0 ? "LMB" : "F" + i, i == 0 ? "Staff Bolt" : skill.def.name, skill);
            }
            Current = this;
            try
            {
                log = new StreamWriter(Path.Combine(SaveFolder, "sandbox_casts.log"), true);
                log.WriteLine("# " + HeroKit.Current.name + " sandbox " + DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
                log.WriteLine("# game_seconds\tweapon\tskill\tevent\treason");
                log.Flush();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { LogFailed(e); }
            battle.PrepareSandbox();
            var args = Environment.GetCommandLineArgs();
            bool Requested(string flag) => Array.Exists(args, arg => string.Equals(arg, flag, StringComparison.OrdinalIgnoreCase));
            SorcererFx.Reset();
            ShowSorcLook(Mathf.Max(GM.I.SandboxLook("sorcerer"), GM.I.campaign.KnightLookIndex));
            RuneBook.Changed += RefreshStaff;
            Respawn();
            if (Requested("-sandboxsorctest") || Requested("-sandboxsorclooktest"))
            {
                sorcTest = true;
                StartCoroutine(SorcererTest(Requested("-sandboxsorclooktest")));
            }
        }

        void Add(string id, string key, string name, OwnedSkill skill)
        {
            var row = new Row { id = id, key = key, name = name, shortName = name, skill = skill };
            byId.Add(id, row);
            rows.Add(row);
        }

        internal void Record(string id, string reason)
        {
            if (id == null || !byId.TryGetValue(id, out var row)) return;
            selfTest?.Record(id, reason);
            hordeTest?.Record(id, reason);
            if (reason == null)
            {
                fxTest?.GameplayContact(id);
                row.casts++;
            }
            LogEvent(id, reason == null ? "cast" : "skip", reason);
        }

        internal void LogEvent(string id, string eventName, string reason)
        {
            if (log == null) return;
            try
            {
                log.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:F3}\t{1}\t{2}\t{3}\t{4}",
                    Time.time, IsSorcerer ? "staff" : "greatsword", id, eventName, reason));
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
            RuneBook.Changed -= RefreshStaff;
            if (Current == this) Current = null;
            if (knightLookMode) Weapons.Override = previousWeaponOverride;
            fxTest?.RestoreCaptureRate();
            animTest?.Dispose();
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
            if (picker || sorcTest || runeTest || UpdateRuneControls()) return;
            var hero = Hero.I;
            if (!hero || GameState.Flow != FlowState.Battle) return;
            if (fxTest != null) { fxTest.Tick(hero); return; }
            if (moveTest || animTest != null || lookTest) return;
            if (GameState.CaptainCame) battle.TickCaptainCalls();
            battle.TickSandboxHorde();
            if (hordeTest != null) return;
            if (selfTest != null) { selfTest.Tick(); return; }
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.tabKey.wasPressedThisFrame) overlayShown = !overlayShown;
            if (kb.pKey.wasPressedThisFrame) { OpenHeroPicker(); return; }
            if (kb.escapeKey.wasPressedThisFrame) { Application.Quit(); return; }
            if (kb.tKey.wasPressedThisFrame)
            {
                Auto = !Auto;
                if (!Auto) { hero.SandboxStopAuto(); if (IsSorcerer) stonesActive=false; }
            }
            if (kb.bKey.wasPressedThisFrame) hangingTree = !hangingTree;
            if (kb.kKey.wasPressedThisFrame) ShowSorcLook((sorcLook + 1) % 4);
            if (kb.nKey.wasPressedThisFrame) CycleSocket(0);
            if (kb.mKey.wasPressedThisFrame) CycleSocket(1);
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
            if (kb.backspaceKey.wasPressedThisFrame) { battle.ClearSandboxFoes(); status = "Field cleared"; }
            for (int i = 1; i < SpellIds.Length; i++)
                if (kb[Key.F1 + i - 1].wasPressedThisFrame) CastSpell(byId[SpellIds[i]].skill);
        }

        void LateUpdate()
        {
            hordeTest?.Tick();
            if (!Hero.I) return;
            if (IsSorcerer && SorcererCatalogue.Current)
            {
                var art=SorcererCatalogue.Current;
                if (rayBeam)
                {
                    Hero.I.body.SeatRay(art.looks[sorcLook],art,rayAim,Time.time);
                    PositionRay(rayBeam, rayAim);
                }
                else if(rayLoadStart>=0 && !Caster.Dead && Caster.state!=Hero.State.Dodge)
                    Caster.body.SeatRay(art.looks[sorcLook],art,rayAim,Time.time,Mathf.SmoothStep(0,1,(Time.time-rayLoadStart)/.30f));
                else if(rayExitStart>=0 && Time.time-rayExitStart<.2f && !Caster.Dead && Caster.state!=Hero.State.Dodge)
                    Caster.body.SeatRay(art.looks[sorcLook],art,rayAim,Time.time,Mathf.SmoothStep(1,0,(Time.time-rayExitStart)/.2f));
                else Hero.I.body.SeatStaff(art.looks[sorcLook]);
            }
            if (knightLookMode) CloseKnightLeftHand(Hero.I);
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

        static readonly string[] HelpLines = {
            "WASD  Move     Space  Roll     Left mouse  Staff Bolt     F1-F12  Cast listed spell     Wheel  Zoom     Tab  Show or hide controls     Esc  Quit",
            "H  Start or stop horde     [  Fewer foes     ]  More foes     R  Respawn crowd     Backspace  Clear field     C  Spawn captain",
            "G  Toggle invincibility     +  Raise level     -  Lower level     J  Grant rune     U  Open or close runes"
        };

        void OnGUI()
        {
            if (overlayShown && !picker && !sorcTest && !runeTest && !sandboxRuneRoot && !RunningFxTest &&
                !lookTest && animTest == null && hordeTest == null && selfTest == null && !moveTest &&
                battle && GameState.Flow == FlowState.Battle) DrawModeControls();
            if (picker || sorcTest || !overlayShown || runeTest || sandboxRuneRoot || RunningFxTest || animTest != null || lookTest || !battle || !Hero.I ||
                Event.current.type != EventType.Repaint) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) {
                    fontSize = 14, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip,
                    normal = { textColor = new Color(.93f, .94f, .90f) }
                };
                count = new GUIStyle(label) { alignment = TextAnchor.MiddleRight };
                muted = new GUIStyle(label) { fontSize = 13, normal = { textColor = new Color(.76f, .81f, .80f) } };
            }

            var oldMatrix = GUI.matrix;
            var oldColor = GUI.color;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            try
            {
                const float x = 12f, top = 12f, width = 334f, rowHeight = 18f;
                string notice = logError ?? (Hero.I.Dead ? HeroKit.Current.name + " down - Respawning" : status);
                float panelHeight = 43f + rows.Count * rowHeight + (notice.Length > 0 ? rowHeight : 0f);
                var plate = new Color(.065f, .081f, .085f, .91f);
                Fill(x, top, width, panelHeight, plate);

                float y = top + 3f;
                int seconds = Mathf.FloorToInt(battle.SandboxElapsed);
                string horde = battle.SandboxHordeBroken ? "Horde clear" :
                    battle.SandboxHordeRunning ? $"Horde {seconds / 60}:{seconds % 60:00} · {battle.SandboxLiving} foes · ×{battle.SandboxScale:0.##}" : "Horde off";
                string look = Hero.I.body.StaffName;
                Cell(7, width - 14, horde + "   |   " + look, label);
                y += rowHeight;
                Cell(7, width - 14, $"Lv {Battle.Build.level} · HP {Hero.I.Hp:0}/{Hero.I.HpMax:0} · Auto {(Auto ? "on" : "off")}" +
                    (Hero.ClipInvulnerable ? " · Invincible" : ""), muted);
                y += rowHeight + 1f;
                foreach (var row in rows)
                {
                    Cell(7, 49, row.key, muted);
                    Cell(56, 140, row.shortName, label);
                    float remaining = Abilities.Cooldown01(row.skill);
                    Fill(x + 202f, y + 8f, 68f, 3f, new Color(.24f, .28f, .27f));
                    Fill(x + 202f, y + 8f, 68f * (1f - remaining), 3f, new Color(.72f, .76f, .60f));
                    Cell(274, 52, "×" + row.casts, count);
                    y += rowHeight;
                }
                if (notice.Length > 0) { Cell(7,width-14,notice,muted); y+=rowHeight; }

                float bottom = Screen.height / scale - (HelpLines.Length * rowHeight + 8);
                foreach (string line in HelpLines)
                {
                    float w = muted.CalcSize(new GUIContent(line)).x + 14;
                    Fill(x, bottom, w, rowHeight, plate);
                    GUI.Label(new Rect(x + 5, bottom, w - 10, rowHeight), line, muted);
                    bottom += rowHeight;
                }

                void Cell(float dx, float cellWidth, string value, GUIStyle style)
                    => GUI.Label(new Rect(x + dx, y, cellWidth, rowHeight), value, style);
                void Fill(float left, float topEdge, float w, float h, Color color)
                {
                    GUI.color = color;
                    GUI.DrawTexture(new Rect(left, topEdge, w, h), Texture2D.whiteTexture);
                    GUI.color = oldColor;
                }
            }
            finally { GUI.matrix = oldMatrix; GUI.color = oldColor; }
        }
    }
}
#endif
