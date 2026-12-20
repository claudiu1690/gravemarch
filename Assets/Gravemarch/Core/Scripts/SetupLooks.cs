// Owner: stream B (Deeds + Setups). Seam made by stream A in round A2; filled in B3 (18 Dec).
// A setup's own look is worn once its whole Domain banner is full with that hero (Setups.BannerFull); before that the
// hero wears its own armour (the Lord look picked in the Hall) with the setup's colours. Setup looks live in their own
// per-hero list keyed by setup id (SetupLooksCatalogue; never appended to KnightLooks.sets or SorcererCatalogue.looks,
// never saved: the look follows the march's setup and the Deeds). Called from the three dressing points: GM.DressBody
// (battle), HeroPreview.DressForMenu (pause, runes, reward portraits) and GMMusterHall.Dress (the Hall; A6 passes the
// picked setup). A setup look keeps the hero's own weapon: the sword or staff, its grips and seats are copied from the
// Lord look the hero wears (Compose), so the two-hand seat, the staff seat and the ray seat (SorcererCombat) are unchanged.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public static class SetupLooks
    {
        public const string BoneWings = "wings", BoneShoulder = "shoulder";

        /// Which of the two Bone-Reader looks is worn (the owner picks in the sandbox: bone wings or the bone shoulder).
        public static string BoneReaderVariant = BoneWings;

#if GM_SANDBOX
        /// Sandbox only (the looks showroom): wear a setup's look whatever the Deeds say.
        internal static bool ForceWorn;
#endif

        /// True when this setup's own look is worn by the hero now (its banner full, the look built, and the player has not
        /// chosen his own look for it: DeedsStore.WearsOwnLook). DressPreview ignores all of this.
        public static bool Worn(string hero, string setupId)
        {
            var setup = Setups.Find(setupId);
            if (setup == null || !setup.HasDomain || !setup.For(HeroKey(hero)) || !Built(hero, setup)) return false;
#if GM_SANDBOX
            if (ForceWorn) return true;
#endif
            // C4: the player chose his own Lord look for this Loadout (the one choke point: battle, menus and the Hall).
            if (DeedsStore.WearsOwnLook(HeroKey(hero), setup.Id)) return false;
            return Setups.BannerFull(hero, setup);
        }

        /// Dresses the body in the setup's own look and returns true when Worn; returns false (body untouched) when the
        /// caller should dress the Lord look as before. menu: a menu or Hall portrait (no battle stance).
        public static bool Resolve(HeroBody body, string hero, string setupId, bool menu) =>
            Resolve(body, hero, setupId, menu, -1);

        /// As Resolve; lordIndex = the Lord look whose weapon the setup look keeps (-1: the campaign's, as GM.DressBody).
        internal static bool Resolve(HeroBody body, string hero, string setupId, bool menu, int lordIndex)
        {
            if (!body || !Worn(hero, setupId)) return false;
            return Dress(body, hero, setupId, menu, lordIndex);
        }

        /// Dresses the setup's look whatever the Deeds say (a screen that shows a locked look beside its lock, the
        /// sandbox lineup). False when the setup has no look or the art is missing (body untouched).
        public static bool DressPreview(HeroBody body, string hero, string setupId, int lordIndex = -1) =>
            body && Dress(body, hero, setupId, true, lordIndex);

        /// The Sorcerer's staff seat of a worn setup look (menu portraits seat the staff from it); null = the Lord look's.
        public static KnightLooks.Set Staff(string hero, string setupId)
        {
            if (HeroKey(hero) != DeedsCatalogue.Sorcerer || !Worn(hero, setupId)) return null;
            var entry = Entry(setupId);
            var lord = LordSet(true, -1, out _);
            return entry != null && lord != null ? Compose(entry, lord) : null;
        }

        /// The look's name for screens ("Rimebound armour"), or null when the setup has no look.
        public static string Name(string setupId) => Entry(setupId)?.set?.name;

        /// The look's colours in a few words (like the Lord looks' finish line), or null.
        public static string Finish(string setupId) => Entry(setupId)?.set?.finish;

        /// True once the setup's look exists in the per-hero list (built into the scene by SetupLooksBuild).
        static bool Built(string hero, SetupDef setup) =>
            setup != null && setup.HasDomain && Entry(setup.Id) is SetupLooksCatalogue.Entry entry &&
            entry.sorcerer == (HeroKey(hero) == DeedsCatalogue.Sorcerer);

        static SetupLooksCatalogue.Entry Entry(string setupId)
        {
            var catalogue = SetupLooksCatalogue.Current;
            if (!catalogue) return null;
            var setup = Setups.Find(setupId);
            if (setup == null) return null;
            return catalogue.Find(setup.Id, setup.Id == Setups.BoneReader ? BoneReaderVariant : "");
        }

        static string HeroKey(string hero) =>
            string.Equals(hero, DeedsCatalogue.Sorcerer, StringComparison.OrdinalIgnoreCase) ? DeedsCatalogue.Sorcerer : DeedsCatalogue.Knight;

        // ---------------------------------------------------------------- dressing

        static bool Dress(HeroBody body, string hero, string setupId, bool menu, int lordIndex)
        {
            bool sorcerer = HeroKey(hero) == DeedsCatalogue.Sorcerer;
            var setup = Setups.Find(setupId);
            if (setup == null || !setup.HasDomain || !setup.For(HeroKey(hero))) return false;
            var entry = Entry(setup.Id);
            if (entry == null || entry.sorcerer != sorcerer) return false;
            var lord = LordSet(sorcerer, lordIndex, out int index);
            if (lord == null) return false;
            var set = Compose(entry, lord);
            bool dressed;
            if (sorcerer)
            {
                dressed = body.DressSorcererSetup(set, index, RuneBook.Socketed(0), RuneBook.Socketed(1), menu, entry);
                if (dressed && menu) HeroBody.AnimateStaffPreview(body.Held);
            }
            else
            {
                var looks = KnightCatalogue;
                dressed = looks && body.ApplyKnightLook(looks, set);
                if (dressed)
                {
                    body.WearSetupProps(entry);
                    body.SetHeld(KnightLooks.HeldLength, true);
                    // As GM.DressBody: a body that is not the battle hero stands in the greatsword idle.
                    if (!menu && body.anim != null && !(Hero.I && Hero.I.body == body))
                    {
                        var idle = Library.AnimClip("l_idle");
                        if (idle) body.anim.SetStance(idle, null);
                    }
                }
            }
            if (dressed) body.MarkSetupLook(setup.Id + (string.IsNullOrEmpty(entry.variant) ? "" : "/" + entry.variant));
            return dressed;
        }

        static KnightLooks knightCatalogue;
        static KnightLooks KnightCatalogue
        {
            get
            {
                if (!knightCatalogue) knightCatalogue = UnityEngine.Object.FindAnyObjectByType<KnightLooks>();
                return knightCatalogue;
            }
        }

        /// The Lord look whose weapon and grips the setup look keeps: the one the campaign wears (as GM.DressBody reads it).
        static KnightLooks.Set LordSet(bool sorcerer, int lordIndex, out int index)
        {
            index = lordIndex >= 0 ? lordIndex : GM.I?.campaign?.KnightLookIndex ?? AutoPilot.I?.StartKnightLookIndex ?? 0;
            KnightLooks.Set[] sets = null;
            if (sorcerer) { if (SorcererCatalogue.Current) sets = SorcererCatalogue.Current.looks; }
            else if (KnightCatalogue) sets = KnightCatalogue.sets;
            if (sets == null || sets.Length == 0) return null;
            index = Mathf.Clamp(index, 0, sets.Length - 1);
            return sets[index];
        }

        // One composed set per (setup look, Lord look): ApplyKnightLook skips the rebuild when the same set is worn again.
        static readonly Dictionary<(SetupLooksCatalogue.Entry, KnightLooks.Set), KnightLooks.Set> composed = new();

        /// The setup look's parts and colours with the Lord look's weapon, grips and seats (and, for the Sorcerer, his
        /// beard and its hair material, unless the look covers his face).
        static KnightLooks.Set Compose(SetupLooksCatalogue.Entry entry, KnightLooks.Set lord)
        {
            if (composed.TryGetValue((entry, lord), out var done) && done != null) return done;
            var look = entry.set;
            var parts = new List<KnightLooks.Part>(look.parts ?? Array.Empty<KnightLooks.Part>());
            if (entry.sorcerer && lord.parts != null)
            {
                bool faceCovered = parts.Exists(p => p != null && p.prefab && HeroBody.Code(p.prefab.name) == "AFAC");
                if (!faceCovered)
                    foreach (var part in lord.parts)
                        if (part != null && part.prefab && HeroBody.Code(part.prefab.name) == "FCHR") parts.Add(part);
            }
            var set = new KnightLooks.Set
            {
                name = look.name, finish = look.finish, parts = parts.ToArray(), closedHelm = look.closedHelm,
                colourSet = look.colourSet, knightMap = look.knightMap, sorcererMap = look.sorcererMap,
                preset = look.preset, hairPreset = entry.sorcerer ? lord.hairPreset : look.hairPreset,
                swordPath = lord.swordPath, sword = lord.sword, rightPalm = lord.rightPalm, leftPalm = lord.leftPalm,
                swordRotation = lord.swordRotation, rightGripY = lord.rightGripY, leftGripY = lord.leftGripY,
                bladeStartY = lord.bladeStartY,
            };
            if (composed.Count > 64) composed.Clear();
            composed[(entry, lord)] = set;
            return set;
        }
    }
}
