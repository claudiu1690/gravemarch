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
    public sealed partial class SandboxArena : SorcererCombat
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
                return directory?.FullName ?? throw new IOException("Sandbox proof requires the player inside the project.");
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
                    throw new IOException("The sandbox save directory must be inside the project.");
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
        internal const string SorcererPathsFlag = "-sandboxsorcpaths";
        bool sorcererPaths;
        internal bool SorcererPaths => sorcererPaths;
        bool touring;
        internal bool Touring => touring;
        internal bool PlaysLikeBattle => sorcererPaths && !touring;
        bool sorcTest;
        protected override bool Training => true;
        protected override bool ShakeEnabled => SkillShake != ShakeMode.None;
        protected override void OnSpellReleased(string id)
        {
            Record(id, null);
            NoteShotsRelease(id);   // -showroomshots: the bolt's release time
        }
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

        internal void Begin(Battle owner, bool sorcererPaths = false)
        {
            battle = owner;
            this.sorcererPaths = sorcererPaths;
            Auto = false;   // 12 Dec owner: "put the auto attack off" in the sandbox
            var args = Environment.GetCommandLineArgs();
            bool Requested(string flag) => Array.Exists(args, arg => string.Equals(arg, flag, StringComparison.OrdinalIgnoreCase));
            touring = sorcererPaths && Requested(SorcPathsTourFlag);
            runeTest = Requested(RuneTestFlag);
            chillTest = runeTest && Requested(ChillTestFlag);
            if (IsSorcerer)
            {
                var ids = sorcererPaths ? PathSpellIds : SpellIds;
                for (int i = 0; i < ids.Length; i++)
                {
                    var skill = Battle.Build.Owned(ids[i]);
                    if (skill != null) Add(ids[i], i == 0 ? "LMB" : sorcererPaths ? i.ToString() : "F" + i, skill.def.name, skill);
                }
            }
            else
            {
                for (int i = 0; i < Hotbar.Length; i++)
                {
                    var skill = Battle.Build.Owned(Hotbar[i]);
                    if (skill == null) continue;
                    Add(skill.def.id, "F" + (i + 1), skill.def.name, skill);
                }
                Add("weapon", "Mouse", Battle.Build.attack.def.name, Battle.Build.attack);
                Add("cleave", "", Battle.Build.attack.def.name, Battle.Build.attack);
            }
            Current = this;
            try
            {
                var folder = SaveFolder;
                Directory.CreateDirectory(folder);
                log = new StreamWriter(Path.Combine(folder, "sandbox_casts.log"), true);
                log.WriteLine("# " + HeroKit.Current.name + " sandbox " + DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
                log.WriteLine("# game_seconds\tweapon\tskill\tevent\treason");
                log.Flush();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { LogFailed(e); }
            GameEvents.SkillFired += OnAbilityFired;
            battle.PrepareSandbox();
            bool testFx = Requested("-sandboxfxtest");
            bool validFx = KnightFx.Begin(testFx);
            if (runeTest)
            {
                StartCoroutine(RunRuneTestSteps(RunRuneTest(args), "running the rune test", chillTest));
                return;
            }
            StartSetupShowroom(args);   // B1 (18 Dec): -sandboxsetups, the setups' colours and hit effects
            if (IsSorcerer)
            {
                Bind(owner);
                ShowSorcLook(Mathf.Max(GM.I.SandboxLook("sorcerer"), GM.I.campaign.KnightLookIndex));
                if (StartShowroomShots(args)) return;   // -showroomshots: headless stills of the setups' main attack
                if (touring)
                {
                    if (Caster)
                    {
                        Caster.autopilot = true;
                        Caster.intent.Clear();
                    }
                    StartSorcPathsTour(args);
                    return;
                }
                Respawn();
                if (!sorcererPaths && (Requested("-sandboxsorctest") || Requested("-sandboxsorclooktest")))
                {
                    sorcTest = true;
                    StartCoroutine(SorcererTest(Requested("-sandboxsorclooktest")));
                }
                return;
            }
            if (StartShowroomShots(args)) return;   // -showroomshots: headless stills of the setups' main attack
            if (Requested("-sandboxlooktest"))
            {
                StartLookTest();
                return;
            }
            if (Requested("-sandboxanimtest"))
            {
                StartAnimTest();
                return;
            }
            if (Requested("-sandboxmovetest"))
            {
                StartMoveTest();
                return;
            }
            bool testHorde = Requested("-sandboxhordetest");
            if (testFx) fxTest = new FxTest(this, validFx);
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
            else
            {
                Respawn();
                if (StartKnightLookMode()) ShowKnightLook(0);
            }
        }

        void Add(string id, string key, string name, OwnedSkill skill)
        {
            string shortName = id switch
            {
                KnightFx.Rime => "Rime Sweep", KnightFx.Shatter => "Shatterblow",
                KnightFx.Thrust => "Mark Thrust", KnightFx.Leap => "Leap",
                KnightFx.Flurry => "Flurry", KnightFx.Bone => "Bonebreaker",
                KnightFx.Quake => "Grave Quake", KnightFx.Harvest => "Harvest", _ => name
            };
            var row = new Row { id = id, key = key, name = name, shortName = shortName, skill = skill };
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
            if (reviewCast != null)
            {
                if (reason == null) reviewCast.Contact(id);
                else if (id == reviewCast.skill) reviewCast.skip = reason;
            }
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
                if (sq < validSq && Techniques.Targetable(foe))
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
                else if (sq > limit * limit) filter = "outside reach";
                else if (!queried.Contains(foe)) filter = "spatial grid";
                else if (foe.warded) filter = "warded";
                else if (foe.state == Enemy.State.Rising) filter = foe.state.ToString();
                else filter = "aim selection";
                return FormattableString.Invariant($"{foe.kind.id}#{foe.serial} centre_m={centre:F3} edge_m={edge:F3} triggerCentre_m={limit:F3} angle_deg={angle:F1} filter={filter}");
            }
        }

        void LogFailed(Exception e)
        {
            logError = "Cast log unavailable";
            if (runeTest) ReportRuneTestError("writing the sandbox cast log", e);
            else Debug.LogError(logError + ": " + e.Message);
            CloseLog();
        }

        void CloseLog()
        {
            var writer = log;
            log = null;
            try { writer?.Dispose(); } catch (IOException e) { Debug.LogError(e.Message); }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            GameEvents.SkillFired -= OnAbilityFired;
            GameEvents.SkillFired -= ForkPlayAbility;
            GameEvents.DamageNumber -= ForkPlayHit;
            if (Current == this) Current = null;
            if (knightLookMode) Weapons.Override = previousWeaponOverride;
            EndSetupShowroom();
            ReleaseShotsTargets();
            fxTest?.RestoreCaptureRate();
            animTest?.Dispose();
            CloseLog();
        }

        void Respawn() => status = battle.RespawnSandboxCrowd() + " foes spawned";
        void SpawnCaptain() => status = battle.SpawnSandboxCaptain();
        internal void RecordHordeKill() => hordeTest?.Kill();

        void Update()
        {
            if (forkArena) { TickForkArena(); return; }
            if (!battle || touring) return;
            if (log != null && Time.unscaledTime >= flushAt)
            {
                flushAt = Time.unscaledTime + .5f;
                try { log.Flush(); } catch (IOException e) { LogFailed(e); }
            }
            if (shotsRunning) { TickShowroomShots(Hero.I); return; }   // -showroomshots drives everything itself
            if (picker || sorcTest || runeTest || !sorcererPaths && UpdateRuneControls()) return;
            var hero = Hero.I;
            if (!hero || GameState.Flow != FlowState.Battle) return;
            if (fxTest != null) { fxTest.Tick(hero); return; }
            if (moveTest || animTest != null || lookTest) return;
            if (battle.SandboxCaptainArrived) battle.TickCaptainCalls();
            battle.TickSandboxHorde();
            if (hordeTest != null) return;
            if (selfTest != null) { selfTest.Tick(); return; }
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.tabKey.wasPressedThisFrame) overlayShown = !overlayShown;
            if (kb.escapeKey.wasPressedThisFrame) { Application.Quit(); return; }
            if (kb.vKey.wasPressedThisFrame) SkillShake = (ShakeMode)(((int)SkillShake + 1) % 3);
            if (kb.tKey.wasPressedThisFrame)
            {
                Auto = !Auto;
                if (!Auto) { hero.SandboxStopAuto(); if (IsSorcerer) stonesActive = false; }
            }
            if (IsSorcerer)
            {
                if (!sorcererPaths && kb.pKey.wasPressedThisFrame) { OpenHeroPicker(); return; }
                if (!sorcererPaths && kb.bKey.wasPressedThisFrame) hangingTree = !hangingTree;
                if (kb.kKey.wasPressedThisFrame) ShowSorcLook((sorcLook + 1) % 4);
                if (kb.nKey.wasPressedThisFrame) CycleSocket(0);
                if (kb.mKey.wasPressedThisFrame) CycleSocket(1);
            }
            else if (knightLooks && kb.kKey.wasPressedThisFrame)
                ShowKnightLook((lookIndex + 1) % knightLooks.sets.Length);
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
            ReadSetupShowroomKeys(kb, hero);
            if (IsSorcerer)
            {
                if (sorcererPaths)
                {
                    ReadSorcererPathsKeys(kb);
                    return;
                }
                for (int i = 1; i < SpellIds.Length; i++)
                    if (kb[Key.F1 + i - 1].wasPressedThisFrame && byId.TryGetValue(SpellIds[i], out var row))
                        CastSpell(row.skill);
                return;
            }
            for (int i = 0; i < Hotbar.Length; i++)
                if (kb[Key.F1 + i].wasPressedThisFrame && byId.TryGetValue(Hotbar[i], out var row))
                    hero.SandboxFire(row.skill);
        }

        void ReadSorcererPathsKeys(Keyboard keyboard)
        {
            bool cycle = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            for (int i = cycle ? 0 : 1; i < PathSpellIds.Length; i++)
            {
                if (!SorcererPathDigitPressed(keyboard, i) || !byId.TryGetValue(PathSpellIds[i], out var row))
                    continue;
                if (!cycle)
                {
                    CastSpell(row.skill);
                    continue;
                }
                var side = (ForkSide)(((int)Forks.Side(row.skill) + 1) % 3);
                Forks.TakeSide(row.skill, side);
                row.skill.Relevel();
                if (row.id == "bloodstones") stonesActive = false;
            }
        }

        static bool SorcererPathDigitPressed(Keyboard keyboard, int index) =>
            index == 0 ? keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame :
                keyboard[Key.Digit1 + index - 1].wasPressedThisFrame ||
                keyboard[Key.Numpad1 + index - 1].wasPressedThisFrame;

        protected override void LateUpdate()
        {
            if (IsSorcerer) base.LateUpdate();
            hordeTest?.Tick();
            if (!Hero.I) return;
            if (chillTest) TickChillTest(Hero.I);
            TickStillWinterAudition(Hero.I);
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

        void OnGUI()
        {
            if (forkArena) return;
            if (chillTest) { DrawChillTest(); return; }
            if (!sorcererPaths && IsSorcerer && overlayShown && !picker && !sorcTest && !runeTest && !sandboxRuneRoot && battle && GameState.Flow == FlowState.Battle)
                DrawModeControls();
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
                string notice = logError ?? (Hero.I.Dead ? "Knight down · Respawning" : status);
                float panelHeight = 43f + (rows.Count - 1) * rowHeight + (notice.Length > 0 ? rowHeight : 0f);
                var plate = new Color(.065f, .081f, .085f, .91f);
                Fill(x, top, width, panelHeight, plate);

                float y = top + 3f;
                int seconds = Mathf.FloorToInt(battle.SandboxElapsed);
                string horde = battle.SandboxHordeBroken ? "Horde clear" :
                    battle.SandboxHordeRunning ? $"Horde {seconds / 60}:{seconds % 60:00} · {battle.SandboxLiving} foes · ×{battle.SandboxScale:0.##}" : "Horde off";
                string look = IsSorcerer ? Hero.I.body.StaffName : lookIndex >= 0 && knightLooks ? knightLooks.sets[lookIndex].name : "Look unavailable";
                Cell(7, width - 14, horde + "   |   " + look, label);
                y += rowHeight;
                Cell(7, width - 14, $"Lv {Battle.Build.level} · HP {Hero.I.Hp:0}/{Hero.I.HpMax:0} · Auto {(Auto ? "on" : "off")}" +
                    (Hero.ClipInvulnerable ? " · Invincible" : ""), muted);
                y += rowHeight + 1f;
                foreach (var row in rows)
                {
                    if (row.id == "weapon") continue;
                    if (sorcererPaths)
                    {
                        // 12 Dec owner: "ADD NUMBER NEAR THE SKILLS": the digit that casts it (Ctrl + same digit switches its Path).
                        int slot = System.Array.IndexOf(PathSpellIds, row.id);
                        Cell(7, 30, slot == 0 ? "LMB" : slot > 0 ? slot.ToString() : "", label);
                        Cell(40, 120, row.shortName, label);
                        Cell(165, 165, Forks.PickedSide(row.skill)?.name ?? "Base", muted);
                        y += rowHeight;
                        continue;
                    }
                    Cell(7, 30, row.key, muted);
                    Cell(36, 115, row.shortName, label);
                    float remaining = Abilities.Cooldown01(row.skill);
                    Fill(x + 155f, y + 8f, 117f, 3f, new Color(.24f, .28f, .27f));
                    Fill(x + 155f, y + 8f, 117f * (1f - remaining), 3f, new Color(.72f, .76f, .60f));
                    Cell(274, 52, "×" + row.casts, count);
                    y += rowHeight;
                }
                if (notice.Length > 0) Cell(7, width - 14, notice, muted);
                if (sorcererPaths) return;

                string help = IsSorcerer ? "WASD Move  Space Roll  LMB Staff Bolt  F1-F12 Cast  Wheel Zoom  Tab HUD  H Horde  [ ] Size  R Respawn  C Captain  G Invincible  J Grant rune  U Runes  Esc Quit" : "Tab HUD  |  WASD Move  Space Dodge  L/RMB Attack  F1–F8 Cast  K Look  H Horde  [ ] Size  " +
                    "Backspace Clear  R Respawn  C Captain  T Auto  V Shake  G Invincible  J Grant rune  U Runes  +/− Level  Wheel Zoom  Esc Quit";
                if (setupShowroom) help += ShowroomHelp;
                float bottom = Screen.height / scale - 25f;
                float helpWidth = muted.CalcSize(new GUIContent(help)).x + 14f;
                Fill(x, bottom, helpWidth, 20f, plate);
                GUI.Label(new Rect(x + 5f, bottom, helpWidth - 10f, 20f), help, muted);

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
