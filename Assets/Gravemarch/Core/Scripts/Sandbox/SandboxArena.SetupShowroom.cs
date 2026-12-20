#if GM_SANDBOX
// Owner: stream B (Deeds + Setups, round B1, 18 Dec). The setups' combat showroom in the sandbox exe: -sandboxsetups
// (with -setup <id> to open on one setup; else the hero's Frost setup). Plays as the normal sandbox for either hero,
// with the setup switched live: its looks (SetupFx.Showroom) and, since B2, its rules too (Setups.SetBattleSetupForSandbox:
// Chill, heal, second stroke, bones play as in a battle with that setup; kept in step after a respawn or a new battle):
//   O         next setup: plain start, Frost, Hex, Blood, Bone (trail, slash, hit flash, Staff Bolt, hit effects)
//   I         the main attack's Path: base, A, B (the setup's colours beside each Path's own look)
//   Y         Storm trim on every foe's weapon, on / off (Frost's pale ice blue next to the Storm's blue-white edge)
//   Z         cast the carried Lord Sigil now (cooldown cleared) in the current colours; Shift+Z: next Sigil
//   End       full-resolution still to <save folder>/setups/<hero>_<setup>_<path>_<n>.png (for side-by-side sheets)
// B2 (18 Dec), the circling bones on demand (any setup; with a Bone setup the rules count them too: HUD pips, damage cut):
//   L         one more bone joins the ring (up to 4)
//   ;         a blow breaks one (from the nearest foe; with no foe, from the camera's side)
//   '         the hero's other circling thing beside the bones: Knight: Second Ward (Bulwark Path A) on / off, its plates
//             come with Bulwark's charges; Sorcerer: cast Bloodstones
//   Alt+L     the bones' thin soot edge on / off (lead check)
// None of these keys is used by the game (L, ;, ' are free; Shift is the dodge, Ctrl is taken, so neither is a modifier
// here). With H (horde, 100 foes) this is the 22 m still: bones alone, with Second Ward, with Bloodstones.
// B3 (18 Dec), the setup looks (SandboxArena.SetupLooks.cs): -sandboxlooks opens here with the looks worn and the lineup
// out; . forces the shown setup's look on / off, , the lineup, \ the lineup swings, / Bone-Reader wings or shoulder.
// The owner's combat sandbox opens here after B3 (Sandbox 1).
// Lead check (18 Dec): -showroomshots (SandboxArena.ShowroomShots.cs) opens the showroom headless and saves main-attack
// stills per hero and setup to <savedir>/showroomshots/, then quits.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        internal const string SetupShowroomFlag = "-sandboxsetups";
        static readonly string[] ShowroomSigils = { "bone", "frost", "hex", "blood", "iron" };
        static readonly MethodInfo sigilPress =
            typeof(Hero).GetMethod("SigilPress", BindingFlags.Instance | BindingFlags.NonPublic);

        static bool showroomKnightLoaded;
        bool setupShowroom, showroomTrim, showroomAddedWard;
        ForkSide showroomWardWas;
        SetupDef[] showroomSetups;
        int showroomIndex, showroomStill;

        internal bool SetupShowroom => setupShowroom;

        /// Begin: opens the showroom when -sandboxsetups is on the command line.
        void StartSetupShowroom(string[] args)
        {
            bool looks = Array.Exists(args, a => string.Equals(a, SetupLooksFlag, StringComparison.OrdinalIgnoreCase));
            if (!looks && !ShotsRequested(args) &&
                !Array.Exists(args, a => string.Equals(a, SetupShowroomFlag, StringComparison.OrdinalIgnoreCase))) return;
            setupShowroom = true;
            // Lead (Sandbox 1): -showroomknight opens the hands-on showroom on the Knight (the exe boots on the Sorcerer).
            if (IsSorcerer && !showroomKnightLoaded && startKnightSandbox != null && GM.I &&
                Array.Exists(args, a => string.Equals(a, ShowroomKnightFlag, StringComparison.OrdinalIgnoreCase)) &&
                !Array.Exists(args, a => string.Equals(a, "-showroomshots", StringComparison.OrdinalIgnoreCase)))
            {
                showroomKnightLoaded = true;
                startKnightSandbox.Invoke(GM.I, null);
                return;
            }
            string hero = HeroKit.Current.id;
            // The plain start and the four Domain setups (the rule setups change rules, not looks).
            showroomSetups = Setups.For(hero).Where(s => !s.Rule).ToArray();
            var asked = Setups.Find(Setups.FlagId);
            int start = Array.FindIndex(showroomSetups, s => asked != null && s.Id == asked.Id);
            if (start < 0) start = Array.FindIndex(showroomSetups, s => s.HasDomain);
            Hero.LordSigilOwned = true;
            ShowSetup(Mathf.Max(0, start));
            if (looks) StartSetupLooks();   // B3: the looks worn and the lineup out
        }

        void ShowSetup(int index)
        {
            if (showroomSetups == null || showroomSetups.Length == 0) return;
            showroomIndex = (index % showroomSetups.Length + showroomSetups.Length) % showroomSetups.Length;
            SetupFx.Showroom = showroomSetups[showroomIndex];
            // B2: the battle plays this setup's rules too (A4's sandbox seam; it clears the bones and the ledger).
            Setups.SetBattleSetupForSandbox(SetupFx.Showroom);
            status = ShowroomLine;
            Debug.Log("[SetupShowroom] " + ShowroomLine);
        }

        string ShowroomLine
        {
            get
            {
                var setup = SetupFx.Showroom;
                var attack = Battle.Build?.attack;
                string path = Forks.PickedSide(attack)?.name ?? "Base";
                int bones = BonePlatesView.Held(Hero.I);
                return $"Setup: {setup?.Name ?? "none"}{(setup != null && setup.HasDomain ? " (" + setup.Domain + ")" : "")}" +
                    $" · {attack?.def.name ?? "Attack"}: {path} · Sigil: {Hero.CarriedSigil}{(showroomTrim ? " · Storm trim" : "")}" +
                    (bones > 0 ? $" · Bones {bones}" : "") + LookLine;
            }
        }

        /// Update: the showroom's keys (after the sandbox's own; none of these keys is taken by the game or the sandbox).
        void ReadSetupShowroomKeys(Keyboard kb, Hero hero)
        {
            if (!setupShowroom || kb == null) return;
            // A battle start (respawn, new battle) reads the march's setup again: keep the shown one in play.
            if (Setups.ThisBattle != SetupFx.Showroom) Setups.SetBattleSetupForSandbox(SetupFx.Showroom);
            if (kb.oKey.wasPressedThisFrame) ShowSetup(showroomIndex + 1);
            if (kb.iKey.wasPressedThisFrame) CycleAttackPath();
            if (kb.yKey.wasPressedThisFrame)
            {
                showroomTrim = !showroomTrim;
                TrimFoes();
                status = ShowroomLine;
            }
            // New foes (respawn, horde) get the trim while it is on.
            else if (showroomTrim && Time.frameCount % 15 == 0) TrimFoes();
            if (kb.zKey.wasPressedThisFrame)
            {
                if (kb.shiftKey.isPressed)
                {
                    int at = Array.IndexOf(ShowroomSigils, Hero.CarriedSigil);
                    Hero.CarriedSigil = ShowroomSigils[(at + 1) % ShowroomSigils.Length];
                    status = ShowroomLine;
                }
                else CastShowroomSigil(hero);
            }
            if (kb.endKey.wasPressedThisFrame) TakeShowroomStill();
            ReadBoneKeys(kb, hero);
            ReadSetupLookKeys(kb, hero);   // B3: the setup looks
        }

        /// The help line's showroom keys (SandboxArena.OnGUI).
        string ShowroomHelp => "  |  O Setup  I Path  Y Storm trim  Z Sigil  End Still  L Bone  ; Break bone  ' " +
            (IsSorcerer ? "Bloodstones" : "Second Ward") + "  . Look  , Lineup  \\ Lineup swing  / Bone-Reader";

        // ---------------------------------------------------------------- B2: the circling bones on demand

        void ReadBoneKeys(Keyboard kb, Hero hero)
        {
            if (!hero || hero.Dead) return;
            if (kb.lKey.wasPressedThisFrame)
            {
                if (kb.altKey.isPressed)
                {
                    BonePlatesView.SootEdge = !BonePlatesView.SootEdge;
                    status = "Bone soot edge " + (BonePlatesView.SootEdge ? "on" : "off");
                }
                else GrowShowroomBone(hero);
            }
            if (kb.semicolonKey.wasPressedThisFrame) BreakShowroomBone(hero);
            if (kb.quoteKey.wasPressedThisFrame) ToggleOtherOrbit(hero);
        }

        void GrowShowroomBone(Hero hero)
        {
            if (Setups.BoneOn)
            {
                // A Bone setup is in play: the rules count the bone (HUD pips, damage cut), then it is drawn.
                Setups.HeavyHitForTest(IsSorcerer);
                SetupFx.BoneGrown(hero, Setups.Bones);
            }
            else SetupFx.BoneGrown(hero, Mathf.Min(BonePlatesView.Max, BonePlatesView.Held(hero) + 1));
            status = ShowroomLine;
        }

        void BreakShowroomBone(Hero hero)
        {
            var from = ShowroomBlowFrom(hero);
            if (Setups.BoneOn)
            {
                // The rules' own break (a foe's blow, at most one every 0.25 s), then drawn.
                if (Setups.BlowForTest(Time.time, true)) SetupFx.BoneBroken(hero, Setups.Bones, from);
            }
            else
            {
                int held = BonePlatesView.Held(hero);
                if (held > 0) SetupFx.BoneBroken(hero, held - 1, from);
            }
            status = ShowroomLine;
        }

        /// Where the blow comes from: the nearest living foe, else from the camera's side (the bone darts toward the lens).
        static Vector3 ShowroomBlowFrom(Hero hero)
        {
            var at = hero.transform.position;
            Vector3 best = default;
            float nearest = float.MaxValue;
            foreach (var foe in Enemy.All)
            {
                if (!foe || !foe.Alive) continue;
                float d = (foe.Pos - at).sqrMagnitude;
                if (d < nearest) { nearest = d; best = foe.Pos; }
            }
            if (nearest < float.MaxValue) return best;
            var lens = CameraRig.I && CameraRig.I.cam ? CameraRig.I.cam : Camera.main;
            var back = lens ? Vector3.ProjectOnPlane(-lens.transform.forward, Vector3.up) : -hero.transform.forward;
            return at + (back.sqrMagnitude > .0001f ? back.normalized : Vector3.back) * 3f;
        }

        /// The bones beside the hero's other circling thing: the Knight's Second Ward plates, the Sorcerer's Bloodstones.
        void ToggleOtherOrbit(Hero hero)
        {
            if (IsSorcerer)
            {
                if (byId.TryGetValue("bloodstones", out var row)) CastSpell(row.skill);
                status = row != null ? "Bloodstones cast" : "Bloodstones not in this sandbox";
                return;
            }
            var build = Battle.Build;
            if (build == null) return;
            var ward = build.Owned("bulwark");
            if (ward != null && Forks.A(ward))
            {
                // Off: put Bulwark back as it was (or take it away if the showroom added it); its plates go with it.
                if (showroomAddedWard) build.skills.Remove(ward);
                else Forks.TakeSide(ward, showroomWardWas);
                showroomAddedWard = false;
                status = "Second Ward off";
                return;
            }
            showroomAddedWard = ward == null;
            showroomWardWas = Forks.Side(ward);
            Forks.DebugTake(build, "bulwark", ForkSide.A);
            status = build.Owned("bulwark") != null
                ? "Second Ward on: its plates come with Bulwark's charges"
                : "Second Ward unavailable in this build";
        }

        void CycleAttackPath()
        {
            var attack = Battle.Build?.attack;
            if (attack == null) return;
            Forks.TakeSide(attack, (ForkSide)(((int)Forks.Side(attack) + 1) % 3));
            attack.Relevel();
            if (IsSorcerer) stonesActive = false;
            status = ShowroomLine;
        }

        void TrimFoes()
        {
            foreach (var foe in Enemy.All)
            {
                if (!foe || !foe.Alive || foe.weapon == null || foe.weapon.Length == 0) continue;
                if (showroomTrim && !foe.trimmed) foe.trimmed = Gravemarch.FX.GMFxDrive.AddStormTrim(foe.weapon);
                else if (!showroomTrim && foe.trimmed)
                {
                    Gravemarch.FX.GMFxDrive.RemoveWeaponTrim(foe.weapon);
                    foe.trimmed = false;
                }
            }
        }

        void CastShowroomSigil(Hero hero)
        {
            if (!hero || hero.Dead) return;
            Hero.LordSigilOwned = true;
            hero.sigilCd = 0f;
            if (sigilPress == null) { status = "Sigil key unavailable in this build"; return; }
            sigilPress.Invoke(hero, null);
            status = ShowroomLine;
        }

        void TakeShowroomStill()
        {
            try
            {
                string folder = Path.Combine(SaveFolder, "setups");
                Directory.CreateDirectory(folder);
                string path = Forks.PickedSide(Battle.Build?.attack) == null ? "base" : Forks.Side(Battle.Build.attack).ToString();
                string file = Path.Combine(folder,
                    $"{HeroKit.Current.id}_{SetupFx.Showroom?.Id ?? "none"}_{path}_{++showroomStill:000}.png");
                ScreenCapture.CaptureScreenshot(file);
                status = "Still: " + Path.GetFileName(file);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                status = "Still failed: " + error.Message;
                Debug.LogException(error);
            }
        }

        void EndSetupShowroom()
        {
            if (!setupShowroom) return;
            SetupFx.Showroom = null;
            BonePlatesView.ClearAll();
            EndSetupLooks();
            if (showroomTrim)
            {
                showroomTrim = false;
                TrimFoes();
            }
        }
    }
}
#endif
