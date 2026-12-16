using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        internal static readonly bool SorcererProof = string.Equals(Arg("-autopilothero"), "sorcerer", StringComparison.OrdinalIgnoreCase);
        readonly Dictionary<string, int> spellCasts = new();
        readonly HashSet<SkillDef> heldSpells = new();
        readonly List<(string skill, Renderer renderer)> spellRenderers = new();
        int sorcererPicks, sorcererBattles;
        bool sorcererBattleShot, sorcererCardShot;

        IEnumerator PlaySorcererProof()
        {
            if (SorcererMarchRequested)
            {
                yield return PlaySorcererMarch();
                yield break;
            }
            GM.I.HeroPicker.Choose(1);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return PickerShot(1280, 720);
            yield return PickerShot(1920, 1080);
            GM.I.HeroPicker.Select(1, true);
            yield return WaitFlow(FlowState.MarchRoute, 90);
            RequireFlow(FlowState.MarchRoute);
            if (!SorcererCombat.IsSorcerer || Battle.Build.attack.def.id != "bolt")
                throw new InvalidOperationException("The selected hero did not enter the march with Staff Bolt.");
            if (RuneWeaponProof)
            {
                yield return PlayPlayerMarch();
                yield break;
            }

            var ui = GMUIRoot.Instance;
            GM.I.MarchMapView.OpenRunes();
            yield return new WaitForSecondsRealtime(.6f);
            var runes = ui.pause.GetComponentInChildren<GMRunesScreen>();
            if (!ui.pause.RoadOpen || !runes || !runes.ShowsStaff)
                throw new InvalidOperationException("The march RUNES tab did not display the equipped staff.");
            yield return new WaitForEndOfFrame();
            SaveProofFrame("runes_staff", 1920, 1080);
            ui.pause.Resume();
            float closeDeadline = Time.realtimeSinceStartup + 10f;
            while (ui.pause.RoadOpen && Time.realtimeSinceStartup < closeDeadline) yield return null;
            if (ui.pause.RoadOpen) throw new InvalidOperationException("The RUNES tab did not return to the march.");
            // Resume the checkpoint through the same Continue command as the title button.
            GameRequests.QuitToTitle();
            yield return WaitFlow(FlowState.Title, 90);
            RequireFlow(FlowState.Title);
            HeroKit.Set("knight");
            // Exercise the current checkpoint schema as serialized before it had a hero field.
            var knightJson = new Campaign { march = new MarchRun.Checkpoint() }.ToJson();
            string legacy = Regex.Replace(knightJson, @"""hero""\s*:\s*""knight""\s*,", "");
            HeroKit.Set("sorcerer");
            var restored = Campaign.FromJson(legacy);
            if (legacy == knightJson || restored?.HeroId != "knight" || !restored.CanContinue || restored.build.attack.def.id != "cleave" || !SorcererCombat.IsSorcerer)
                throw new InvalidOperationException("The legacy checkpoint did not restore its Knight independently of the selected hero.");
            HeroKit.Set("knight");
            GameRequests.ContinueGame();
            yield return WaitFlow(FlowState.MarchRoute, 90);
            RequireFlow(FlowState.MarchRoute);
            if (!SorcererCombat.IsSorcerer || Battle.Build.attack.def.id != "bolt")
                throw new InvalidOperationException("Continue did not restore the Sorcerer and his staff.");

            RecordHeldSpells();
            GameEvents.SkillFired += CountCast;
            SorcererFx.SourceLayer += ObserveLayer;
            try { yield return PlayPlayerMarch(); }
            finally
            {
                GameEvents.SkillFired -= CountCast;
                SorcererFx.SourceLayer -= ObserveLayer;
                spellRenderers.Clear();
            }
            foreach (var skill in heldSpells.OrderBy(skill => skill.id, StringComparer.Ordinal))
            {
                spellCasts.TryGetValue(skill.id, out int count);
                Debug.Log($"[SorcGame] {skill.name} casts={count}");
            }
            int castSkills = spellCasts.Count(pair => pair.Value > 0 && Spells.Owns(pair.Key));
            Debug.Log($"[SorcGame] battles={sorcererBattles} cards={sorcererPicks} distinct spells cast={castSkills}");
            if (!spellCasts.ContainsKey("bolt") || castSkills < 3 || sorcererPicks < 6 || !sorcererCardShot || !sorcererBattleShot || sorcererBattles < 2)
                throw new InvalidOperationException($"Sorcerer march proof incomplete. Battles={sorcererBattles}, cards={sorcererPicks}, card capture={sorcererCardShot}, three-spell capture={sorcererBattleShot}.");
        }

        IEnumerator PickerShot(int width, int height)
        {
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            float deadline = Time.realtimeSinceStartup + 10;
            while ((Screen.width != width || Screen.height != height) && Time.realtimeSinceStartup < deadline) yield return null;
            yield return new WaitForSecondsRealtime(.5f);
            GM.I.HeroPicker.VerifyTextFit();
            yield return new WaitForEndOfFrame();
            SaveProofFrame($"hero_pick_{width}x{height}", width, height);
        }

        void SaveProofFrame(string name, int width, int height)
        {
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                if (!frame || frame.width != width || frame.height != height)
                    throw new InvalidOperationException($"Expected {width}x{height} for {name}.");
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), frame.EncodeToPNG());
            }
            finally { if (frame) Destroy(frame); }
        }

        void RecordHeldSpells()
        {
            foreach (var skill in Battle.Build.AllAbilities) heldSpells.Add(skill.def);
        }

        void CountCast(string id)
        {
            spellCasts.TryGetValue(id, out int count);
            spellCasts[id] = count + 1;
        }

        void ObserveLayer(string skill, string layer, Renderer renderer)
        {
            if (!sorcererBattleShot && renderer && Spells.Owns(skill)) spellRenderers.Add((skill, renderer));
        }

        void CaptureOverlappingSpells()
        {
            var view = CameraRig.I ? CameraRig.I.cam : null;
            if (!view || GameState.Flow != FlowState.Battle) return;
            spellRenderers.RemoveAll(x => !x.renderer);
            var planes = GeometryUtility.CalculateFrustumPlanes(view);
            var visible = new HashSet<string>();
            foreach (var (skill, renderer) in spellRenderers)
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                    !GeometryUtility.TestPlanesAABB(planes, renderer.bounds)) continue;
                if (renderer is ParticleSystemRenderer && renderer.GetComponent<ParticleSystem>().particleCount == 0) continue;
                if (renderer is TrailRenderer trail && trail.positionCount < 2) continue;
                visible.Add(skill);
            }
            if (visible.Count < 3) return;
            SaveProofFrame("battle_three_spells", 1920, 1080);
            sorcererBattleShot = true;
            Note("Spells in capture: " + string.Join(", ", visible));
        }
    }
}
