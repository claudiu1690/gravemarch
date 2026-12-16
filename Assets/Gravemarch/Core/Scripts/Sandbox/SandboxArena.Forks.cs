#if GM_SANDBOX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        static readonly string[] ForkSideLabels = { "Base", "Side A", "Side B" };
        static readonly string[] KnightPathLabels = { "Base", "Path A", "Path B" };
        enum ForkCrowd { Off, Standing, Attacking }

        sealed class ForkPlayCast
        {
            internal OwnedSkill skill;
            internal Vector3 aim, point;
            internal float requested, contact = float.NaN;
            internal int effects, hits;
        }

        readonly Dictionary<string, ForkSide> forkSides = new();
        readonly HashSet<string> forkCards = new();
        bool forkArena, forkSwing, forkPlaytesting;
        Vector3? pathsAuditionForward;
        ForkCrowd forkCrowd;
        ForkPlayCast forkPlayCast;
        int forkPendingCasts;
        int forkLine = 3; // Owner picked the heavy chain (2026-12-07).
        float forkRefillAt;
        string forkSkill = "cleave", forkReviewOutput;
        RectTransform forkSpace, forkPanel;
        GMMenuStyle forkStyle;
        GMMenuButton[] forkSkills, forkPicks, forkLines, forkCardToggles;
        GMMenuButton forkCrowdButton, forkClose;
        TMP_Text forkSideLabel, forkCastLabel;
        ForkReviewCast reviewCast;

        internal bool ForkReviewRunning => forkArena && forkReviewOutput != null;
        internal bool KnightPathsInteractive => forkArena && !ForkReviewRunning;
        internal static int? ForkLineSelection => Current && Current.forkArena ? Current.forkLine : null;
        GMUIRoot ForkUI => GMUIRoot.Instance;
        ForkSide SelectedForkSide => forkSides.TryGetValue(forkSkill, out var side) ? side : ForkSide.None;

        internal void BeginForkArena(Battle owner, string output, bool sunderingAudition, string playtestOutput, string pathsOutput)
        {
            battle = owner;
            forkArena = true;
            forkReviewOutput = output;
            Current = this;
            Auto = false;
            battle.PrepareSandbox();
            KnightFx.Begin();
            GameRequests.Pause = null;
            var args = Environment.GetCommandLineArgs();
            int line = Array.IndexOf(args, "-forkline");
            if (line >= 0 && line + 1 < args.Length && int.TryParse(args[line + 1], out int choice) && choice is >= 1 and <= 3)
                forkLine = choice;
            if (ForkReviewRunning)
            {
                StartCoroutine(RunForkReview(sunderingAudition));
                return;
            }
            CameraRig.I.SetZoom(1f, instant: true);
            CameraRig.I.SnapBehindTarget();

            var configured = Battle.Build.AllAbilities.Where(skill => skill.fork != ForkSide.None).ToArray();
            foreach (var skill in configured)
            {
                forkSides[skill.def.id] = skill.fork;
                forkCards.UnionWith(skill.side);
            }
            if (configured.Length > 0) forkSkill = configured[0].def.id;
            SetForkLoadout(forkSkill, SelectedForkSide, forkCards.ToArray());
            battle.ClearForkCrowd();
            BuildForkPanel();
            GameEvents.DamageNumber += ForkPlayHit;
            GameEvents.SkillFired += ForkPlayAbility;
            forkPlaytesting = playtestOutput != null || pathsOutput != null;
            if (pathsOutput != null)
            {
                pathsAuditionForward = Hero.I.transform.forward;
                StartCoroutine(RunForkCapture(pathsOutput, "audition.log", PathsAuditionSteps(pathsOutput)));
            }
            else if (playtestOutput != null)
                StartCoroutine(RunForkCapture(playtestOutput, "forkplaytest.log", ForkPlaytestSteps(playtestOutput)));
        }

        void SetForkLoadout(string id, ForkSide side, params string[] cards)
        {
            var build = Battle.Build;
            battle.ResetForkAudition();
            Hero.I.ResetForkAudition();
            // ResetForBattle also reads the launch fixture. Replace it with exactly the active selection.
            build.attack = new OwnedSkill { def = BuildData.Skill("cleave") };
            build.skills.Clear();
            if (id != "cleave") build.skills.Add(new OwnedSkill { def = BuildData.Skill(id) });
            Forks.DebugTake(build, id, side, cards);
            build.ResetForProvince();
            forkSwing = false;
            forkPendingCasts = 0;
            forkPlayCast = null;
        }

        void TickForkArena()
        {
            if (ForkReviewRunning) return;
            forkSpace.localScale = Vector3.one * GMMenuStyle.Scale(ForkUI.canvas);
            var keys = Keyboard.current;
            if (GameState.Flow == FlowState.LevelUp)
            {
                if (keys?.escapeKey.wasPressedThisFrame == true) GameRequests.ChooseCard?.Invoke(-1);
                return;
            }
            if (!Hero.I || GameState.Flow != FlowState.Battle) return;
            if (keys?.escapeKey.wasPressedThisFrame == true) { Application.Quit(); return; }
            if (!forkPlaytesting && keys?.pKey.wasPressedThisFrame == true) CycleForkCrowd();
            if (forkCrowd != ForkCrowd.Off && Time.time >= forkRefillAt)
            {
                bool standing = forkCrowd == ForkCrowd.Standing;
                forkRefillAt = Time.time + (standing ? .6f : .32f);
                battle.FillForkCrowd(standing);
            }
            if (forkPlayCast != null)
                Abilities.TickForkPlay(Hero.I, Time.deltaTime);
            if (!forkPlaytesting && keys?.fKey.wasPressedThisFrame == true) FireForkSkill(Hero.I, forkSkill);
            if (forkPendingCasts > 0 && Hero.I.ForkPlayReady)
            {
                forkPendingCasts--;
                StartForkPlayCast(Hero.I);
            }
            PaintForkCast();
        }

        void FireForkSkill(Hero hero, string id)
        {
            if (!ForkReviewRunning)
            {
                forkPendingCasts++;
                PaintForkCast();
                return;
            }
            var skill = Battle.Build.Owned(id);
            if (id == "cleave")
            {
                Abilities.PrimeFxTestCleave();
                forkSwing = true;
            }
            else if (Techniques.Owns(id)) hero.SandboxFire(skill);
            else if (Abilities.FireForkAudition(hero, skill)) reviewCast?.Contact(id);
        }

        void StartForkPlayCast(Hero hero)
        {
            var skill = Battle.Build.Owned(forkSkill);
            var forward = CameraRig.I.Forward;
            forkPlayCast = new ForkPlayCast
            {
                skill = skill, aim = forward, point = hero.ForkPlayAimPoint(forward),
                requested = Time.time
            };
            if (forkSkill == "cleave")
            {
                Abilities.PrimeFxTestCleave();
                forkSwing = true;
            }
            else if (Techniques.Owns(forkSkill)) hero.SandboxFire(skill);
            else if (forkPlaytesting && forkSkill == "bulwark" && Forks.A(skill))
            {
                Abilities.ChargeReviewWard(hero, skill);
                ForkPlayContact(skill);
            }
            else Abilities.FireForkPlay(hero, skill);
        }

        internal bool TryForkPlayAim(OwnedSkill skill, out Vector3 aim, out Vector3 point)
        {
            var cast = forkPlayCast;
            bool matches = cast != null && cast.skill == skill;
            aim = matches ? cast.aim : default;
            point = matches ? cast.point : default;
            return matches;
        }

        internal void ForkPlayContact(OwnedSkill skill)
        {
            var cast = forkPlayCast;
            if (cast != null && cast.skill == skill && float.IsNaN(cast.contact)) cast.contact = Time.time;
        }

        internal void ForkPlayEffect()
        {
            if (forkPlayCast != null) forkPlayCast.effects++;
        }

        void ForkPlayAbility(string id)
        {
            if (id == "harvest") ForkPlayContact(Battle.Build.Owned(id));
        }

        void ForkPlayHit(Vector3 point, float damage, bool critical)
        {
            if (forkPlayCast != null && damage > 0f) forkPlayCast.hits++;
        }

        void PaintForkCast()
        {
            if (!forkCastLabel) return;
            var cast = forkPlayCast;
            string result = forkPendingCasts > 0 ? "queued"
                : cast == null ? "Press F to cast"
                : cast.hits > 0 ? $"hit {cast.hits}"
                : cast.effects > 0 ? "cast"
                : Time.time - cast.requested < 2f ? "casting…" : "no effect";
            forkCastLabel.text = cast == null && forkPendingCasts == 0 ? result
                : $"{BuildData.Skill(forkSkill).name} · {ForkPathName()} · {result}";
        }

        // The fixed heading keeps the free cursor on the panel. Frame the forward cast lane
        // to the right of the panel and follow the hero through rolls and leaps.
        internal void FrameKnightPaths(CameraRig rig, out Vector3 position, out Quaternion rotation, out float fov)
        {
            rotation = Quaternion.Euler(49f, rig.highYaw, 0f);
            fov = 49f;
            float distance = Mathf.Max(14f, 20f / rig.cam.aspect);
            var forward = Quaternion.Euler(0f, rig.highYaw, 0f) * Vector3.forward;
            var focus = rig.target.position + forward * 3.4f + Vector3.up * .7f;
            focus -= rotation * Vector3.right * (distance * Mathf.Tan(fov * .5f * Mathf.Deg2Rad) * rig.cam.aspect * .28f);
            position = focus - rotation * Vector3.forward * distance;
        }

        bool DriveForkHero(Hero hero)
        {
            if (!forkArena) return false;
            hero.hasAimPoint = false;
            var intent = hero.intent;
            if (ForkReviewRunning)
            {
                intent.move = forkReviewMove;
                intent.aim = hero.transform.forward;
                intent.attack = reviewCast?.WantsWeapon == true && hero.CanChainForkReviewSwing;
            }
            else
            {
                var rig = CameraRig.I;
                var axis = forkPlaytesting ? Vector2.zero : GameInput.Move;
                hero.faceAim = true;
                intent.move = rig.Right * axis.x + rig.Forward * axis.y;
                intent.aim = pathsAuditionForward ?? (forkSwing && forkPlayCast != null ? forkPlayCast.aim : rig.Forward);
                intent.dodge = !forkPlaytesting && GameInput.Down(Act.Dodge);
                var mouse = Mouse.current;
                bool overPanel = mouse != null && RectTransformUtility.RectangleContainsScreenPoint(
                    forkPanel, mouse.position.ReadValue(), ForkUI.canvas.worldCamera);
                if (!forkPlaytesting && !overPanel)
                {
                    intent.attack = GameInput.Held(Act.Attack) && hero.state == Hero.State.Free;
                    intent.heavy = mouse?.rightButton.wasPressedThisFrame == true;
                }
            }
            if (forkSwing && hero.state == Hero.State.Free && !intent.dodge)
            {
                intent.attack = true;
                intent.heavy = false;
                forkSwing = false;
            }
            return true;
        }

        void CycleForkCrowd() => SetForkCrowd((ForkCrowd)(((int)forkCrowd + 1) % 3));

        void SetForkCrowd(ForkCrowd mode)
        {
            forkCrowd = mode;
            battle.ClearForkCrowd();
            forkRefillAt = Time.time;
            forkCrowdButton.Caption.text = "Skeletons: " + mode.ToString().ToLowerInvariant();
            forkCrowdButton.SetPicked(mode != ForkCrowd.Off);
        }

        IEnumerator RunForkCapture(string output, string logName, IEnumerator<object> steps)
        {
            using var ownedSteps = steps;
            while (true)
            {
                object step;
                try
                {
                    if (!steps.MoveNext()) yield break;
                    step = steps.Current;
                }
                catch (Exception error)
                {
                    ForkCaptureFailure(output, logName, error);
                    yield break;
                }
                yield return step;
            }
        }

        IEnumerator<object> ForkPlaytestSteps(string output)
        {
            var hero = Hero.I;
            Vector3 start = hero.transform.position;
            Quaternion facing = hero.transform.rotation;
            var endOfFrame = new WaitForEndOfFrame();
            int failed = 0;
            using var log = new StreamWriter(Path.Combine(output, "forkplaytest.log")) { AutoFlush = true };
            foreach (var mode in new[] { ForkCrowd.Off, ForkCrowd.Standing })
            {
                string folder = mode == ForkCrowd.Off ? output : Path.Combine(output, "standing");
                Directory.CreateDirectory(folder);
                log.WriteLine("Skeletons: " + mode.ToString().ToLowerInvariant());
                foreach (var def in KnightSandboxPaths)
                {
                    foreach (var side in new[] { ForkSide.None, ForkSide.A, ForkSide.B })
                    {
                        hero.ResetFxTestPosition(start, facing);
                        battle.PrepareSandbox();
                        forkSkill = def.skill;
                        forkSides[forkSkill] = side;
                        ApplyForkPanel();
                        SetForkCrowd(mode);
                        yield return null;
                        yield return endOfFrame;

                        FireForkSkill(hero, forkSkill);
                        float deadline = Time.time + 3f;
                        // Swing trails start during the wind-up. Time the still from contact.
                        // The base weapon art lives for .29 s.
                        float offset = (forkSkill, side) switch
                        {
                            ("cleave", ForkSide.None) => .24f,
                            ("markingthrust", ForkSide.None) => .115f,
                            _ => .30f
                        };
                        bool secondWard = forkSkill == "bulwark" && side == ForkSide.A;
                        var skill = Battle.Build.Owned(forkSkill);
                        while (true)
                        {
                            yield return endOfFrame;
                            if (Time.time >= deadline || forkPlayCast != null && Time.time >= forkPlayCast.contact + offset &&
                                (!secondWard || Abilities.SecondWardSeated(hero, skill))) break;
                            yield return null;
                        }

                        string sideName = side == ForkSide.None ? "base" : side.ToString();
                        int spawned = forkPlayCast?.effects ?? 0;
                        bool missingWard = secondWard && !Abilities.SecondWardSeated(hero, skill);
                        if (spawned == 0 || missingWard) failed++;
                        string result = $"{forkSkill} {sideName} fx_spawned={spawned}";
                        if (missingWard) result += " incomplete ward formation";
                        log.WriteLine(result);
                        Debug.Log(result);
                        ClipCapture.WriteStill(Path.Combine(folder, $"{forkSkill}_{sideName}.png"));
                    }
                }
            }
            string summary = $"Play test complete | failed={failed}";
            log.WriteLine(summary);
            Debug.Log(summary);
            Application.Quit(failed == 0 ? 0 : 1);
        }

        internal static void ForkCaptureFailure(string output, string logName, Exception error)
        {
            Debug.LogException(error);
            if (output != null)
            {
                try { File.AppendAllText(Path.Combine(output, logName), "\nFAILED " + error + "\n"); }
                catch (Exception writeError) when (writeError is IOException or UnauthorizedAccessException)
                { Debug.LogException(writeError); }
            }
            Application.Quit(2);
        }

        static readonly ForkDef[] KnightSandboxPaths = Forks.Defs.Where(def => !PathSpellIds.Contains(def.skill)).ToArray();

        void BuildForkPanel()
        {
            forkStyle = new GMMenuStyle(ForkUI);
            forkSpace = GMMenuStyle.Reference(ForkUI.canvas.transform, "Knight Paths controls");
            forkSpace.localScale = Vector3.one * GMMenuStyle.Scale(ForkUI.canvas);
            forkPanel = forkStyle.DressedWindow(forkSpace, "Knight Paths", new Vector2(586, 1000));
            GMBuildSheet.TL(forkPanel, 20, 40, 586, 1000);
            GMMenuStyle.Hit(forkPanel);
            forkStyle.Label(forkPanel, "Knight Paths", 24, 13, 538, 45, 34, center: true);
            FitForkLabel(forkStyle.Label(forkPanel, "1 Pick a skill   2 Pick Base, Path A or Path B   3 Press F",
                24, 57, 538, 33, 22, center: true));
            forkSkills = new GMMenuButton[KnightSandboxPaths.Length];
            for (int i = 0; i < forkSkills.Length; i++)
            {
                string id = KnightSandboxPaths[i].skill;
                forkSkills[i] = ForkButton(BuildData.Skill(id).name, 24 + i % 2 * 272, 92 + i / 2 * 47, 266, () =>
                {
                    forkSkill = id;
                    ApplyForkPanel();
                });
            }
            forkPicks = new GMMenuButton[KnightPathLabels.Length];
            for (int i = 0; i < forkPicks.Length; i++)
            {
                var side = (ForkSide)i;
                forkPicks[i] = ForkButton(KnightPathLabels[i], 24 + i * 182, 472, 174, () =>
                {
                    forkSides[forkSkill] = side;
                    ApplyForkPanel();
                });
            }
            forkSideLabel = forkStyle.Label(forkPanel, "", 24, 520, 538, 35, 25, center: true);
            FitForkLabel(forkSideLabel);
            forkCastLabel = forkStyle.Label(forkPanel, "", 24, 555, 538, 34, 20, center: true);
            FitForkLabel(forkCastLabel);
            forkCardToggles = new GMMenuButton[4];
            for (int i = 0; i < forkCardToggles.Length; i++)
            {
                int slot = i;
                forkCardToggles[i] = ForkButton("", 30, 590 + i * 45, 526, () =>
                {
                    var card = ForkPanelCard(slot);
                    if (card == null) return;
                    if (!forkCards.Add(card.id)) forkCards.Remove(card.id);
                    ApplyForkPanel();
                });
            }
            forkCrowdButton = ForkButton("Skeletons: off", 24, 778, 266, CycleForkCrowd);
            ForkButton("Show path choice", 296, 778, 266, () => ShowForkHand(forkSkill));
            forkLines = new GMMenuButton[3];
            for (int i = 0; i < forkLines.Length; i++)
            {
                int line = i + 1;
                forkLines[i] = ForkButton("Row " + line, 24 + i * 182, 832, 174, () =>
                {
                    forkLine = line;
                    PaintForkPanel();
                });
            }
            FitForkLabel(forkStyle.Label(forkPanel, "WASD  Move   |   Space  Roll   |   P  Skeletons", 24, 892, 538, 31, 23, center: true));
            FitForkLabel(forkStyle.Label(forkPanel, "Left click  Attack   |   Esc  Quit", 24, 927, 538, 31, 23, center: true));
            forkClose = forkStyle.Button(forkSpace, "Close (Esc)", 1730, 60, 170,
                () => GameRequests.ChooseCard?.Invoke(-1), height: 56, tab: true, compact: true);
            FitForkLabel(forkClose.Caption);
            forkClose.gameObject.SetActive(false);
            PaintForkPanel();
        }

        GMMenuButton ForkButton(string title, float x, float y, float width, Action action)
        {
            var button = forkStyle.Button(forkPanel, title, x, y, width, action, height: 44, tab: true, compact: true);
            FitForkLabel(button.Caption);
            return button;
        }

        static void FitForkLabel(TMP_Text label)
        {
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
        }

        ForkCard ForkPanelCard(int index)
        {
            var fork = Forks.Get(forkSkill);
            var side = SelectedForkSide == ForkSide.A ? fork.a : SelectedForkSide == ForkSide.B ? fork.b : null;
            return side == null ? null : index < side.cards.Length ? side.cards[index] : side.last;
        }

        void ApplyForkPanel()
        {
            SetForkLoadout(forkSkill, SelectedForkSide, forkCards.ToArray());
            PaintForkPanel();
        }

        void PaintForkPanel()
        {
            for (int i = 0; i < forkSkills.Length; i++) forkSkills[i].SetPicked(KnightSandboxPaths[i].skill == forkSkill);
            for (int i = 0; i < forkPicks.Length; i++) forkPicks[i].SetPicked(i == (int)SelectedForkSide);
            for (int i = 0; i < forkLines.Length; i++) forkLines[i].SetPicked(i + 1 == forkLine);
            forkSideLabel.text = ForkPathName();
            PaintForkCast();
            for (int i = 0; i < forkCardToggles.Length; i++)
            {
                var card = ForkPanelCard(i);
                var button = forkCardToggles[i];
                button.gameObject.SetActive(card != null);
                if (card == null) continue;
                bool picked = forkCards.Contains(card.id);
                button.Caption.text = card.name + (picked ? " (on)" : " (off)");
                button.SetPicked(picked);
            }
        }

        string ForkPathName()
        {
            var fork = Forks.Get(forkSkill);
            return SelectedForkSide switch
            {
                ForkSide.A => "Path A: " + fork.a.name,
                ForkSide.B => "Path B: " + fork.b.name,
                _ => "Base"
            };
        }

        void ShowForkHand(string id)
        {
            var preview = new Build();
            var skill = preview.attack;
            if (id != "cleave")
            {
                skill = new OwnedSkill { def = BuildData.Skill(id) };
                preview.skills.Add(skill);
            }
            skill.up[0] = Forks.Gate;
            // Use the ordinary deal so the preview gets the same independent third choice as a level-up.
            var random = new System.Random(1);
            List<Offer> hand = null;
            for (int attempt = 0; attempt < 128; attempt++)
            {
                var dealt = preview.RollOffers(random);
                if (dealt.Count != 3 || dealt[0].skill != skill.def || dealt[0].fork != ForkSide.A ||
                    dealt[1].skill != skill.def || dealt[1].fork != ForkSide.B ||
                    dealt[2].kind == CardKind.Fork || dealt[2].skill == skill.def) continue;
                hand = dealt;
                break;
            }
            if (hand == null) throw new InvalidOperationException("Could not deal a three-card Path hand for " + id + ".");

            if (forkPanel) forkPanel.gameObject.SetActive(false);
            if (forkClose) forkClose.gameObject.SetActive(true);
            ForkUI.levelUp.gameObject.SetActive(true);
            GameState.ChoiceKind = "";
            GameInput.UsingGamepad = false;
            var views = hand.Select(offer => offer.view).ToList();
            GM.I.OfferChoice(views, selected =>
            {
                ForkUI.levelUp.gameObject.SetActive(false);
                if (forkClose) forkClose.gameObject.SetActive(false);
                if (forkPanel) forkPanel.gameObject.SetActive(true);
                if (ForkReviewRunning || selected is < 0 or > 1) return;
                forkSides[id] = hand[selected].fork;
                ApplyForkPanel();
            });
            ForkUI.levelUp.Show(views);
        }
    }
}
#endif
