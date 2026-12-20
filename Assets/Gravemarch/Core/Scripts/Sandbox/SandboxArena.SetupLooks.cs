#if GM_SANDBOX
// Owner: stream B (Deeds + Setups, round B3, 18 Dec). The setups' own looks in the combat showroom (Sandbox 1).
// -sandboxlooks opens the setup showroom (as -sandboxsetups) with the setup looks worn and the lineup out.
//   .   (period)     the shown setup's own look on the hero, on / off, whatever the Deeds say (sandbox only). Off: the
//                    hero wears what the game would (its own armour until the setup's banner is full).
//   ,   (comma)      the lineup: all the setup looks (4 Knight, the Sorcerer's 4 with both Bone-Reader versions) with
//                    their weapons, in a row behind the hero, facing the game camera; again to put it away
//   \   (backslash)  the lineup swings: the Knights' 360-degree finisher, the Sorcerers' throw
//   /   (slash)      Bone-Reader: bone wings / the great bone shoulder (the owner picks one)
//   Home             turns the bone shoulder 45 degrees about its bone, for the lead's fit check (logged)
// O still cycles the setups (the hero's look follows), End still takes a full-resolution still.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        internal const string SetupLooksFlag = "-sandboxlooks";
        GameObject lookLineup;
        readonly List<HeroBody> lineupBodies = new();
        (HeroBody body, string look) lookTry;
        bool lineupPending;

        /// StartSetupShowroom: -sandboxlooks wears the setup looks and puts the lineup out (once the hero stands).
        void StartSetupLooks()
        {
            SetupLooks.ForceWorn = true;
            lineupPending = true;
        }

        void ReadSetupLookKeys(Keyboard kb, Hero hero)
        {
            if (lineupPending && hero && hero.body && !hero.Dead)
            {
                lineupPending = false;
                ShowLineup(true);
            }
            if (kb.periodKey.wasPressedThisFrame)
            {
                SetupLooks.ForceWorn = !SetupLooks.ForceWorn;
                status = ShowroomLine;
            }
            if (kb.commaKey.wasPressedThisFrame) ShowLineup(!lookLineup);
            if (kb.backslashKey.wasPressedThisFrame) SwingLineup();
            if (kb.slashKey.wasPressedThisFrame)
            {
                SetupLooks.BoneReaderVariant = SetupLooks.BoneReaderVariant == SetupLooks.BoneWings ? SetupLooks.BoneShoulder : SetupLooks.BoneWings;
                status = "Bone-Reader: " + (SetupLooks.BoneReaderVariant == SetupLooks.BoneWings ? "bone wings" : "great bone shoulder");
                Debug.Log("[SetupLooks] " + status);
            }
            if (kb.homeKey.wasPressedThisFrame)
            {
                HeroBody.PropYawTune = (HeroBody.PropYawTune + 45f) % 360f;
                status = $"Bone shoulder turned {HeroBody.PropYawTune:0} degrees";
                Debug.Log("[SetupLooks] " + status + " (SetupLooksBuild propEuler.y)");
                if (hero && hero.body) hero.body.MarkSetupLook(null);
                lookTry = default;
                if (lookLineup) ShowLineup(true);
            }
            KeepSetupLook(hero);
        }

        /// The hero wears the shown setup's look when it is worn (forced here, or its banner full); else its own armour.
        /// Kept in step after a setup change, a respawn or a Lord-look change (one try per body and look).
        void KeepSetupLook(Hero hero)
        {
            if (!hero || !hero.body) return;
            var setup = SetupFx.Showroom;
            string heroId = HeroKit.Current.id;
            string want = setup != null && SetupLooks.Worn(heroId, setup.Id) ? LookKey(setup) : null;
            if (hero.body.WornSetupLook == want) return;
            if (lookTry.body == hero.body && lookTry.look == want) return;
            lookTry = (hero.body, want);
            if (want != null)
            {
                int lord = IsSorcerer ? sorcLook : knightLooks && lookIndex >= 0 ? lookIndex : -1;
                if (!SetupLooks.Resolve(hero.body, heroId, setup.Id, false, lord))
                    Debug.LogWarning("[SetupLooks] could not dress " + want + " (setup looks missing from this build?)");
            }
            else WearOwnArmour(hero);
            // Done: forget the try, so a later change (K look, respawn) is followed again. Failed: no retry each frame.
            if (hero.body.WornSetupLook == want) lookTry = default;
            status = ShowroomLine;
        }

        void WearOwnArmour(Hero hero)
        {
            if (IsSorcerer) hero.body.DressSorcerer(Mathf.Clamp(sorcLook, 0, 3), RuneBook.Socketed(0), RuneBook.Socketed(1));
            else if (knightLooks && lookIndex >= 0) ShowKnightLook(lookIndex);
            else GM.DressBody(hero.body);
        }

        static string LookKey(SetupDef setup) =>
            setup.Id + (setup.Id == Setups.BoneReader ? "/" + SetupLooks.BoneReaderVariant : "");

        /// The showroom line's look part: the look worn now, or the hero's own armour.
        string LookLine
        {
            get
            {
                var body = Hero.I ? Hero.I.body : null;
                string worn = body ? body.WornSetupLook : null;
                string name = worn != null && SetupFx.Showroom != null ? SetupLooks.Name(SetupFx.Showroom.Id) : null;
                return " · Look: " + (name != null
                    ? name + (SetupFx.Showroom.Id == Setups.BoneReader ? $" ({SetupLooks.BoneReaderVariant})" : "")
                    : "own armour") + (SetupLooks.ForceWorn ? " [forced]" : "");
            }
        }

        // ---------------------------------------------------------------- the lineup

        void ShowLineup(bool on)
        {
            ClearLineup();
            if (!on) { status = "Lineup put away"; return; }
            var catalogue = SetupLooksCatalogue.Current;
            var hero = Hero.I;
            if (!hero) { status = "No hero yet"; return; }
            if (!catalogue || catalogue.entries == null || catalogue.entries.Length == 0)
            {
                status = "Setup looks missing from this build";
                return;
            }
            var lens = CameraRig.I && CameraRig.I.cam ? CameraRig.I.cam : Camera.main;
            var forward = lens ? Vector3.ProjectOnPlane(lens.transform.forward, Vector3.up) : hero.transform.forward;
            forward = forward.sqrMagnitude > .0001f ? forward.normalized : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, forward);
            var centre = hero.transform.position + forward * 3.5f;
            lookLineup = new GameObject("Setup looks lineup");
            int count = catalogue.entries.Length;
            string keepVariant = SetupLooks.BoneReaderVariant;
            var names = new List<string>();
            try
            {
                for (int i = 0; i < count; i++)
                {
                    var entry = catalogue.entries[i];
                    if (entry == null || entry.set == null) continue;
                    var at = centre + right * ((i - (count - 1) * .5f) * 1.45f);
                    if (Physics.Raycast(at + Vector3.up * 4f, Vector3.down, out var hit, 12f, Horde.GroundMask, QueryTriggerInteraction.Ignore))
                        at.y = hit.point.y;
                    var stand = new GameObject(entry.setupId + (string.IsNullOrEmpty(entry.variant) ? "" : " " + entry.variant));
                    stand.transform.SetParent(lookLineup.transform, false);
                    stand.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-forward, Vector3.up));
                    bool sameHero = entry.sorcerer == IsSorcerer;
                    var look = sameHero && GM.I?.campaign?.look != null ? GM.I.campaign.look
                        : entry.sorcerer ? new HeroLook { masculine01 = 1, hair = 1 } : new HeroLook();
                    var body = HeroBody.Create(stand.transform, look, hero.gameObject.layer, true);
                    if (!string.IsNullOrEmpty(entry.variant)) SetupLooks.BoneReaderVariant = entry.variant;
                    int lord = sameHero ? (IsSorcerer ? sorcLook : knightLooks && lookIndex >= 0 ? lookIndex : -1) : 1;
                    string heroKey = entry.sorcerer ? DeedsCatalogue.Sorcerer : DeedsCatalogue.Knight;
                    if (!SetupLooks.DressPreview(body, heroKey, entry.setupId, lord))
                    {
                        Destroy(stand);
                        continue;
                    }
                    StandIdle(body, entry.sorcerer);
                    var keeper = stand.AddComponent<SetupLookStand>();
                    keeper.body = body;
                    keeper.staff = entry.sorcerer && SorcererCatalogue.Current && SorcererCatalogue.Current.looks != null
                        ? SorcererCatalogue.Current.looks[Mathf.Clamp(body.StaffLook, 0, SorcererCatalogue.Current.looks.Length - 1)] : null;
                    body.SetLayer(hero.gameObject.layer);
                    lineupBodies.Add(body);
                    names.Add(entry.set.name + (string.IsNullOrEmpty(entry.variant) ? "" : " (" + entry.variant + ")"));
                }
            }
            finally { SetupLooks.BoneReaderVariant = keepVariant; }
            status = "Lineup, left to right: " + string.Join(", ", names);
            Debug.Log("[SetupLooks] " + status);
        }

        /// The battle idle as the Muster Hall stands its heroes: k_idle legs and the hero's upper-body idle on top.
        static void StandIdle(HeroBody body, bool sorcerer)
        {
            var anim = body.anim;
            if (anim == null) return;
            anim.InitDirectional(Library.AnimClip("k_idle"), null, 1.9f, null, null, null);
            anim.SetUpperLayer(Library.AnimClip(sorcerer ? "s_idle_cast" : "l_idle"), Hero.UpperMask(), 1f);
            anim.UpperWhenStanding = true;
            var grip = body.animator.GetComponent<HandGrip>();
            if (grip) { grip.right = 1f; grip.left = sorcerer ? 0f : 1f; }
            if (!sorcerer && body.TryGetComponent<TwoHandGrip>(out var two) && two.enabled) two.weight = 1f;
        }

        void SwingLineup()
        {
            if (!lookLineup) { status = "Lineup is put away (comma)"; return; }
            var turn = Library.AnimClip("w_gs_turn");
            var cast = Library.AnimClip("s_c_throw");
            foreach (var body in lineupBodies)
            {
                if (!body || body.anim == null) continue;
                var clip = body.WeaponOf == "staff" ? cast : turn;
                if (clip) body.anim.Play(clip, .1f);
            }
            status = "Lineup: finisher and throw";
        }

        void ClearLineup()
        {
            lineupBodies.Clear();
            if (lookLineup) Destroy(lookLineup);
            lookLineup = null;
        }

        void EndSetupLooks()
        {
            ClearLineup();
            lineupPending = false;
            SetupLooks.ForceWorn = false;
            SetupLooks.BoneReaderVariant = SetupLooks.BoneWings;
            HeroBody.PropYawTune = 0f;
            lookTry = default;
        }
    }

    /// A lineup stand: seats the Sorcerer's staff in his hand after the animation, as the Hall and the battle do.
    [DefaultExecutionOrder(995)]
    internal sealed class SetupLookStand : MonoBehaviour
    {
        internal HeroBody body;
        internal KnightLooks.Set staff;

        void LateUpdate()
        {
            if (body && staff != null) body.SeatStaff(staff);
        }
    }
}
#endif
