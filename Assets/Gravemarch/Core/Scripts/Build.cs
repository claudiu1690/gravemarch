using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public class OwnedSkill
    {
        public SkillDef def;
        public int level = 1;
        public List<RuneDef> runes = new();
        public bool evolved;
        // round 17: upgrades taken per track (SkillTracks: damage, area, speed, count, extra), the Mastery and the Capstone
        // Carry copies this array on save and restore. Older saves have only the track entries.
        const int PathReadyIndex = SkillTracks.Extra + 1;
        public int[] up = new int[PathReadyIndex + 1]; public bool mastery, capstone;
        public ForkSide fork;
        internal bool forkFlashPlayed, forkCuePlayed;
        internal int PathReadyOrder
        {
            get => up.Length > PathReadyIndex ? up[PathReadyIndex] : 0;
            set
            {
                if (up.Length <= PathReadyIndex) Array.Resize(ref up, PathReadyIndex + 1);
                up[PathReadyIndex] = value;
            }
        }
        public HashSet<string> side = new();
        public OwnedSkill CopyForBattle()
        {
            var copy = (OwnedSkill)MemberwiseClone();
            copy.up = up == null ? new int[PathReadyIndex + 1] : (int[])up.Clone();
            copy.runes = new List<RuneDef>(runes);
            copy.side = new HashSet<string>(side, side.Comparer);
            return copy;
        }

        public int Upgrades
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Math.Min(up.Length, PathReadyIndex); i++) n += up[i];
                return n;
            }
        }
        static bool UsesLegacyLevels => !Abilities.On || Battle.OldThreat;

        // A named Mastery track is counted in up[]. Only standalone Mastery and Capstone set these flags.
        public int UpgradeCount => (UsesLegacyLevels ? Math.Max(Upgrades, level - 1) : Upgrades)
            + (mastery ? 1 : 0) + (capstone ? 1 : 0) + (evolved ? 1 : 0)
            + (fork != ForkSide.None ? 1 : 0) + side.Count;

        public int UpgradeSlots(bool previewTrack = false)
        {
            bool canEvolve = !Forks.UsesForks(def.id) && def.evolution != null && BuildData.Evolution(def.evolution) != null;
            if (UsesLegacyLevels) return Math.Max(UpgradeCount, 4 + (canEvolve ? 1 : 0));

            var path = Forks.Get(def.id);
            if (path != null)
            {
                static int PathCards(ForkSideDef branch) => (branch?.cards?.Length ?? 0) + (branch?.last != null ? 1 : 0);
                int branchCards = fork == ForkSide.None ? Math.Max(PathCards(path.a), PathCards(path.b))
                    : PathCards(fork == ForkSide.A ? path.a : path.b);
                // Regular track offers can still appear after the gate. Keep room for the rest of the path.
                int trackCards = Math.Max(Forks.Gate, Upgrades + (previewTrack ? 1 : 0));
                return Math.Max(UpgradeCount, trackCards + 1 + branchCards);
            }

            var tracks = SkillTracks.Get(this);
            if (tracks == null) return UpgradeCount;
            int total = 0, small = 0;
            foreach (var track in tracks.tracks)
            {
                total += track.cap;
                if (!track.big && !track.afterMastery) small += track.cap;
            }
            // The dealer offers Mastery at three small picks and unlocks gated tracks with it.
            if (small >= 3) total++;
            if (tracks.capstone != null) total++;
            if (canEvolve) total++;
            return Math.Max(UpgradeCount, total);
        }

        /// Effect tiers: 1 + upgrades, at most 5; the Mastery is at least tier 2.
        public void Relevel() { level = Mathf.Clamp(1 + Upgrades, 1, 5); if (mastery && level < 2 && !Forks.UsesForks(def.id)) level = 2; }
        public float cd;            // seconds left
        public float lastCdTotal = 1f;
        public bool Has(string rune) => runes.Exists(r => r.id == rune);
    }

    /// One concrete card offer: what it is plus how to apply it.
    public class Offer
    {
        public CardKind kind;
        public SkillDef skill; public RuneDef rune; public EvolutionDef evo; public KeystoneDef keystone;
        public bool filler;   // round 11: Field Dressing
        public int track = -1; public bool capstone; public SkillTracks.Passive passive;   // round 17
        public ForkSide fork;
        public ForkCard sideCard;
        public CardView view;
    }

    /// The hero's build for one campaign march (kept in memory between province battles).
    public class Build
    {
        // The weapon combo fires Cleave through Abilities.OnSwing. Only the other abilities use slots.
        public OwnedSkill attack = new() { def = BuildData.Skill(HeroKit.Current.attackId) };
        public readonly List<OwnedSkill> skills = new();
        public readonly Dictionary<string, int> passives = new();
        public int PassiveCount(string id) => passives.TryGetValue(id, out int count) ? count : 0;
        public IEnumerable<OwnedSkill> AllAbilities => skills.Prepend(attack);
        public readonly List<KeystoneDef> keystones = new();
        readonly Dictionary<Domain, int> points = new();
        // r37 domains: saved in enum order so legacy numeric Domain IDs remain stable.
        internal bool bonusesChanged;
        internal readonly int[] earned = new int[(int)Domain.Iron + 1];
        public int level = 1, xp;
        public string lastSkillId;
        internal float lastSkillDamage; // r37 domains: one hit of the most recently fired skill, before enemy mitigation.
        public const int MaxSlots = 6, MaxRunes = 3, MaxKeystones = 2;
        /// The skill slots of the march's build: MaxSlots, or Setups.LoneHandSlots under the Lone Hand (A8). The deal, the
        /// spoils, the bots and the HUD read this; MaxSlots stays the most any build can hold (saves, the plain start's text).
        public static int Slots => Setups.SkillSlots;
        static readonly string[] Keys = { "Q", "E", "R", "F", "1", "2" };

        public void ResetForProvince()
        {
            lastSkillId = null;
            foreach (var skill in AllAbilities) { skill.cd = 0; skill.lastCdTotal = 1f; }
        }

        public static Build KnightMarshal() => new Build();

        internal void ObservePoints(Dictionary<Domain, int> totals)
        {
            foreach (var d in BuildData.Domains)
            {
                totals.TryGetValue(d, out int n);
                points[d] = n;
                int reached = Math.Min(9, n / 3 * 3);
                if (reached <= earned[(int)d]) continue;
                earned[(int)d] = reached;
                bonusesChanged = true;
            }
        }

        public int Rank(Domain d) => points.TryGetValue(d, out int n) ? n : 0;
        public bool Dominion(Domain d, int rank) => d is Domain.Frost or Domain.Hex or Domain.Blood or Domain.Bone
            && (rank == 3 || rank == 6 || rank == 9) && earned[(int)d] >= rank;
        readonly Dictionary<(Domain, int, bool), float> nextBonusLog = new();
        internal void LogBonus(Domain domain, int threshold, string effect, int count = -1)
        {
            var key = (domain, threshold, effect == "weapon hit");
            float now = Time.unscaledTime;
            if (nextBonusLog.TryGetValue(key, out float due) && now < due) return;
            nextBonusLog[key] = now + 5f;
            Debug.Log($"[Domain] {BuildData.Dominion(domain, threshold).name}: {effect}" + (count >= 0 ? $" {count}" : ""));
        }

        public bool HasKeystone(string id) => keystones.Exists(k => k.id == id);
        public OwnedSkill Owned(string id) => skills.Find(s => s.def.id == id) ?? (id == attack.def.id ? attack : null);

        public Dictionary<Domain, int> RankTable()
        {
            var d = new Dictionary<Domain, int>();
            foreach (var x in BuildData.Domains) { int r = Rank(x); if (r > 0) d[x] = r; }
            return d;
        }

        // ---------------------------------------------------------------- cards

        public static Domain[] AllowedDomains = { Domain.Bone };

        bool CanUpgrade(OwnedSkill skill) => skill == attack
            ? skill.def.id == HeroKit.Current.attackId : HeroKit.CanDeal(skill.def);

        internal bool CanLearn(SkillDef skill, bool fromSpoils = false, bool ignoreSlotLimit = false) =>
            HeroKit.CanDeal(skill) && skill.id != "cleave" && skill.id != "bolt" && (ignoreSlotLimit || skills.Count < Slots) &&
            Owned(skill.id) == null &&
            (fromSpoils || skill.noDomain ||   // r37: Domain-free Marshal kit (Bulwark) needs no points; Cleave is the attack (Owned)
             // r37 lead default: attacked province's Domains also open new skills; owner may change (GM.AllowedDomains adds them).
             (AllowedDomains == null ? Stats.Pt(skill.domain) > 0 : Array.IndexOf(AllowedDomains, skill.domain) >= 0));

        internal bool LearnSkill(SkillDef skill, bool fromSpoils = false)
        {
            if (!CanLearn(skill, fromSpoils)) return false;
            skills.Add(new OwnedSkill { def = skill });
            return true;
        }

        internal CardView NewSkillCard(SkillDef skill) => View(new Offer { kind = CardKind.NewSkill, skill = skill });

        public List<Offer> RollOffers(System.Random rng, int count = 3, CardKind? only = null)
        {
            if (Abilities.On && !Battle.OldThreat) return RollOffers17(rng, count, only);
            var pool = new List<(Offer o, float w)>();
            foreach (var s in AllAbilities)
            {
                if (!CanUpgrade(s)) continue;
                var ev = s.def.evolution != null ? BuildData.Evolution(s.def.evolution) : null;
                // round 11: an evolution is a gold card as soon as its ability reaches level 5 (no Relic, no Domain rank)
                if (ev != null && !s.evolved && s.level >= 5)
                    pool.Add((new Offer { kind = CardKind.Evolution, skill = s.def, evo = ev }, 6f));
                if (s.level < 5) pool.Add((new Offer { kind = CardKind.SkillLevel, skill = s.def }, 1.6f));
                if (!Abilities.On && s.runes.Count < MaxRunes)   // round 11: runes are cut
                {
                    var fits = BuildData.Runes.Where(r => r.form == s.def.form && !s.Has(r.id)).ToList();
                    if (fits.Count > 0) pool.Add((new Offer { kind = CardKind.Rune, skill = s.def, rune = fits[rng.Next(fits.Count)] }, 1.2f));
                }
            }
            if (skills.Count < Slots)
                foreach (var d in BuildData.Skills)
                    if (CanLearn(d)) pool.Add((new Offer { kind = CardKind.NewSkill, skill = d }, skills.Count < 3 ? 1.5f : 0.8f));
            if (!Abilities.On && keystones.Count < MaxKeystones && level >= 6)   // round 11: no keystones on level-up
                foreach (var k in BuildData.Keystones)
                    if (!HasKeystone(k.id)) pool.Add((new Offer { kind = CardKind.Keystone, keystone = k }, 0.35f));
            if (only.HasValue) pool = pool.Where(p => p.o.kind == only.Value).ToList();

            // round 11: when everything owned is maxed, a Field Dressing filler (heal and flask fill)
            if (pool.Count == 0 && Abilities.On) pool.Add((new Offer { kind = CardKind.Boon, filler = true }, 1f));
            var picked = new List<Offer>();
            while (picked.Count < count && pool.Count > 0)
            {
                float total = pool.Sum(p => p.w), roll = (float)rng.NextDouble() * total;
                int i = 0;
                for (; i < pool.Count - 1; i++) { roll -= pool[i].w; if (roll <= 0) break; }
                var o = pool[i].o;
                picked.Add(o);
                // one card per skill per kind, one card per new skill
                pool.RemoveAll(p => p.o.kind == o.kind && p.o.skill == o.skill && p.o.keystone == o.keystone && p.o.filler == o.filler);
            }
            foreach (var o in picked) o.view = View(o);
            return picked;
        }

        /// Per owned skill one upgrade on a random open track (1.6 + 0.8 per upgrade), its Mastery after 3 upgrades (4), its
        /// Capstone after 6 (3), its Evolution after the Mastery and 6 upgrades (6); new skills as before; the passives (1.0,
        /// a Domain passive needs a point in its Domain; at most one passive per hand until level 4). One card per skill per hand.
        // 15 Dec (owner): a new skill passed on in a level-up hand stays out of the next 3 hands.
        const int RestHands = 3;
        readonly Dictionary<string, int> restUntilHand = new();
        int handsDealt;
        bool Resting(string id) => restUntilHand.TryGetValue(id, out int until) && handsDealt <= until;
        internal void PassedOn(List<Offer> hand, Offer chosen)
        {
            if (hand == null) return;
            foreach (var o in hand)
                if (o != chosen && o.kind == CardKind.NewSkill && o.skill != null) restUntilHand[o.skill.id] = handsDealt + RestHands;
        }

        List<Offer> RollOffers17(System.Random rng, int count, CardKind? only)
        {
            if (!only.HasValue) handsDealt++;
            var pool = new List<(Offer o, float w)>();
            OwnedSkill ready = null;
            bool dealPaths = count >= 2 && (!only.HasValue || only == CardKind.Fork);
            foreach (var s in AllAbilities)
            {
                if (!CanUpgrade(s)) continue;
                var d = SkillTracks.Get(s); if (d == null) continue;
                bool forkedSkill = Forks.UsesForks(s.def.id);
                var side = Forks.PickedSide(s);
                if (forkedSkill)
                {
                    // A zero order marks readiness from an older save or a preview setup.
                    if (dealPaths && Forks.Ready(s) && (ready == null || s.PathReadyOrder < ready.PathReadyOrder))
                        ready = s;
                    if (side != null)
                    {
                        var untaken = side.cards.Where(c => !s.side.Contains(c.id)).ToList();
                        if (untaken.Count > 0)
                            pool.Add((new Offer { kind = CardKind.Side, skill = s.def, sideCard = untaken[rng.Next(untaken.Count)] }, 3f));
                        else if (side.last != null && !s.side.Contains(side.last.id))
                            pool.Add((new Offer { kind = CardKind.Side, skill = s.def, sideCard = side.last }, 6f));
                    }
                }
                else
                {
                    var ev = s.def.evolution != null ? BuildData.Evolution(s.def.evolution) : null;
                    int small = s.Upgrades - d.tracks.Where(t => t.big).Sum(t => s.up[t.index]);
                    if (ev != null && !s.evolved && s.mastery && small >= 6) pool.Add((new Offer { kind = CardKind.Evolution, skill = s.def, evo = ev }, 6f));
                    if (!s.mastery && small >= 3) pool.Add((new Offer { kind = CardKind.Mastery, skill = s.def }, 4f));
                    if (s.mastery && !s.capstone && d.capstone != null && small >= 6)
                        pool.Add((new Offer { kind = CardKind.Mastery, skill = s.def, capstone = true }, 3f));
                    foreach (var t in d.tracks)
                        if (t.big && s.up[t.index] < t.cap && (!t.afterMastery || s.mastery))
                            pool.Add((new Offer { kind = CardKind.Mastery, skill = s.def, track = t.index }, 4f));
                }
                var open = d.tracks.Where(t => !t.big && s.up[t.index] < t.cap &&
                    (!t.afterMastery || !forkedSkill && s.mastery) &&
                    side?.deadTracks?.Contains(t.index) != true).ToList();
                if (open.Count > 0)
                    pool.Add((new Offer { kind = CardKind.SkillLevel, skill = s.def, track = open[rng.Next(open.Count)].index },
                        1.6f + 0.8f * s.Upgrades));
            }
            if (skills.Count < Slots)
                foreach (var d in BuildData.Skills)
                    if (CanLearn(d) && !Resting(d.id)) pool.Add((new Offer { kind = CardKind.NewSkill, skill = d }, skills.Count < 3 ? 1.5f : 0.8f));
            foreach (var pa in SkillTracks.Passives)
            {
                if (PassiveCount(pa.id) >= pa.times || !HeroKit.Current.AllowsPassive(pa.id)) continue;
                if (pa.id == "secondwind" && Setups.PenitentOn) continue;   // A8: the Penitent has no flask, so no flask card
                if (pa.id == "quickhands" && !skills.Any(s => SkillTracks.Every(s) > 0f &&
                    (s.def.id != "gravecircle" || Abilities.CirclePulses(s)))) continue;
                if (pa.id == "bitingcold" && !skills.Any(s => s.def.domain == Domain.Frost)) continue;
                if (pa.id == "fragile" && !skills.Any(s => s.def.domain == Domain.Bone)) continue;
                if (pa.domain.HasValue && Stats.Pt(pa.domain.Value) < 1) continue;
                if (pa.domain.HasValue && AllowedDomains != null && Array.IndexOf(AllowedDomains, pa.domain.Value) < 0) continue;   // round 27: only the battle's three
                pool.Add((new Offer { kind = CardKind.Passive, passive = pa }, 1.0f));
            }
            if (only.HasValue) pool = pool.Where(p => p.o.kind == only.Value).ToList();
            var picked = new List<Offer>();
            bool forkHand = ready != null;
            var upgrades = !forkHand && !only.HasValue ? pool.Where(p => IsOwnedUpgrade(p.o)).ToList() : null;
            if (forkHand)
            {
                picked.Add(new Offer { kind = CardKind.Fork, skill = ready.def, fork = ForkSide.A });
                picked.Add(new Offer { kind = CardKind.Fork, skill = ready.def, fork = ForkSide.B });
                if (count > 2)
                {
                    pool.RemoveAll(p => p.o.skill == ready.def);
                    picked.Add(pool.Count > 0 ? Draw(pool, rng) : new Offer { kind = CardKind.Boon, filler = true });
                }
            }
            else
            {
                if (pool.Count == 0 && Abilities.On) pool.Add((new Offer { kind = CardKind.Boon, filler = true }, 1f));
                while (picked.Count < count && pool.Count > 0)
                {
                    var o = Draw(pool, rng);
                    picked.Add(o);
                    if (o.skill != null) pool.RemoveAll(p => p.o.skill == o.skill);
                    else if (o.passive != null) pool.RemoveAll(p => p.o.passive != null && (p.o.passive == o.passive || level < 4));
                    else pool.RemoveAll(p => p.o.kind == o.kind && p.o.filler == o.filler);
                }
            }
            // 15 Dec: the owner removed the round-19 rule that forced a crowd skill into every hand up to level 5
            // (it dealt Grave Spikes in hand after hand). Crowd skills now come at their normal random odds.
            // 15 Dec (owner): every hand carries one upgrade for an owned skill other than the weapon, favouring the
            // least-upgraded skill. The weapon keeps its random cards; it fills this slot only when no skill can be upgraded.
            bool IsSkillUpgrade(Offer o) => IsOwnedUpgrade(o) && o.skill != attack.def;
            var skillUpgrades = upgrades?.Where(p => IsSkillUpgrade(p.o))
                .Select(p => (p.o, 1f / (1f + (Owned(p.o.skill.id)?.Upgrades ?? 0)))).ToList();
            if (skillUpgrades?.Count > 0 && !picked.Any(IsSkillUpgrade))
            {
                int slot = picked.FindIndex(o => o.kind == CardKind.Passive);
                if (slot < 0) slot = picked.FindLastIndex(o => o.kind == CardKind.NewSkill);
                if (slot < 0) slot = picked.FindLastIndex(o => !IsOwnedUpgrade(o));
                if (slot < 0) slot = picked.Count - 1;
                if (slot >= 0)
                {
                    picked[slot] = Draw(skillUpgrades, rng);
                    Debug.Log($"[Cards] guaranteed skill upgrade skill={picked[slot].skill.id}");
                }
            }
            else if (upgrades?.Count > 0 && !picked.Any(IsOwnedUpgrade))
            {
                int slot = picked.FindIndex(o => o.kind == CardKind.Passive);
                if (slot < 0) slot = picked.FindLastIndex(o => o.kind == CardKind.NewSkill);
                if (slot < 0) slot = picked.Count - 1;
                if (slot >= 0)
                {
                    picked[slot] = Draw(upgrades, rng);
                    Debug.Log($"[Cards] guaranteed upgrade skill={picked[slot].skill.id}");
                }
            }
            foreach (var o in picked) o.view = View(o);
            if (forkHand) Debug.Log($"[Paths] offered skill={ready.def.id}");
            return picked;
        }

        bool IsOwnedUpgrade(Offer offer) => offer.skill != null && Owned(offer.skill.id) != null &&
            offer.kind is CardKind.SkillLevel or CardKind.Mastery or CardKind.Fork or CardKind.Side or CardKind.Evolution;

        static Offer Draw(List<(Offer o, float w)> pool, System.Random rng)
        {
            float roll = (float)rng.NextDouble() * pool.Sum(p => p.w);
            foreach (var entry in pool)
            {
                roll -= entry.w;
                if (roll <= 0f) return entry.o;
            }
            return pool[pool.Count - 1].o;
        }

        static IReadOnlyList<string> Crowd => HeroKit.Current.Crowd;

        CardView View(Offer o)
        {
            if (Abilities.On && !Battle.OldThreat && o.kind != CardKind.Rune && o.kind != CardKind.Keystone) return View17(o);
            var v = new CardView { kind = o.kind, skillId = o.skill?.id };
            Domain dom = o.skill != null ? o.skill.domain : Domain.Blood;
            v.noDomain = o.skill?.noDomain == true; // r37 domains: shared and Marshal cards use the neutral frame.
            v.domain = dom; v.form = o.skill != null ? o.skill.form : Form.Ward;
            switch (o.kind)
            {
                case CardKind.NewSkill:
                    v.title = o.skill.name; v.subtitle = "New skill";
                    v.effect = o.skill.line; v.icon = Library.Icon(o.skill.icon);
                    v.footer = ""; break;   // round 15 (owner): no rank numbers or "at 3" teasers on cards
                case CardKind.SkillLevel:
                {
                    var s = Owned(o.skill.id);
                    v.title = o.skill.name; v.subtitle = $"Level {s.level + 1} of 5";
                    v.effect = Abilities.On ? Abilities.LevelLine(o.skill.id, s.level + 1) : "+25% damage and 6% faster cooldown.";
                    v.icon = Library.Icon(o.skill.icon);
                    v.footer = ""; break;
                }
                case CardKind.Rune:
                    v.title = o.rune.name; v.subtitle = $"Modifier for {o.skill.name}";
                    v.effect = o.rune.line; v.icon = Library.Icon("rune");
                    v.footer = $"Modifier {Owned(o.skill.id).runes.Count + 1} of 3 on {o.skill.name}"; break;
                case CardKind.Evolution:
                    v.title = o.evo.name; v.subtitle = $"Evolves {o.skill.name}";
                    v.effect = o.evo.line; v.icon = Library.Icon("evolve");
                    v.footer = ""; break;
                case CardKind.Boon:
                    v.title = "Field Dressing"; v.subtitle = "Every ability is at its peak";
                    v.effect = Setups.FieldDressingEffect; v.icon = Library.Icon("vampiric");   // A8: no flask half under the Penitent
                    v.footer = ""; break;
                case CardKind.Keystone:
                    v.title = o.keystone.name; v.subtitle = $"Keystone ({keystones.Count + 1} of {MaxKeystones})";
                    v.effect = o.keystone.line; v.icon = Library.Icon("keystone");
                    v.footer = "Lasts for the rest of this conquest"; break;
            }
            if (v.effect.Length > 110) v.effect = v.effect.Substring(0, 107) + "...";
            return v;
        }

        /// Round 17 (brief C): title = the skill, subtitle = what the card is in two or three words, then the stat rows.
        CardView View17(Offer o)
        {
            var h = Hero.I;
            var v = new CardView { kind = o.kind, skillId = o.skill?.id, footer = "" };
            Domain dom = o.skill != null ? o.skill.domain : o.passive != null && o.passive.domain.HasValue ? o.passive.domain.Value : Domain.Iron;
            v.noDomain = o.skill?.noDomain == true; // r37 domains: shared and Marshal cards use the neutral frame.
            v.domain = dom; v.form = o.skill != null ? o.skill.form : Form.Ward;
            switch (o.kind)
            {
                case CardKind.NewSkill:
                {
                    var fresh = new OwnedSkill { def = o.skill };
                    v.title = o.skill.name; v.subtitle = "New skill"; v.effect = o.skill.line; v.icon = Library.Icon(o.skill.icon);
                    v.stats = SkillTracks.CardRows(null, fresh, h); v.rarity = 0;
                    break;
                }
                case CardKind.SkillLevel:
                {
                    var s = Owned(o.skill.id);
                    var t = SkillTracks.Get(s).tracks.First(x => x.index == o.track);
                    v.title = o.skill.name;
                    bool frostRoadLength = o.skill.id == "rimestomp" && o.track == SkillTracks.Area && Forks.B(s);
                    v.subtitle = frostRoadLength ? "Frost Road Length" : t.sub;
                    v.effect = frostRoadLength ? "The road reaches further." : t.line; v.icon = Library.Icon(o.skill.icon);
                    if (string.IsNullOrEmpty(v.effect) && Spells.Owns(s.def.id))
                        v.effect = SorcererSkills.UpgradeLine(s.def.id, t.index);
                    v.rarity = !Forks.UsesForks(o.skill.id) && o.track == SkillTracks.Count ? 1 : 0;
                    break;
                }
                case CardKind.Fork:
                {
                    var fork = Forks.Get(o.skill.id);
                    var side = o.fork == ForkSide.A ? fork.a : fork.b;
                    var other = o.fork == ForkSide.A ? fork.b : fork.a;
                    v.title = side.name; v.subtitle = o.skill.name; v.effect = side.line;
                    v.closes = $"Closes {other.name}."; v.forkPair = true;
                    v.cardId = o.skill.id + (o.fork == ForkSide.A ? ".a" : ".b");
                    v.icon = SkillIcon(o.skill); v.rarity = 1;
                    break;
                }
                case CardKind.Side:
                {
                    var side = Forks.PickedSide(Owned(o.skill.id));
                    v.title = o.skill.name; v.subtitle = side.name; v.effect = o.sideCard.Line;
                    v.cardId = o.sideCard.id; v.rarity = o.sideCard == side.last ? 2 : 1;
                    v.icon = SkillIcon(o.skill);
                    break;
                }
                case CardKind.Mastery:
                {
                    var s = Owned(o.skill.id); var d = SkillTracks.Get(s);
                    if (o.track >= 0)
                    {
                        var t = d.tracks.First(x => x.index == o.track);
                        v.title = s.def.name; v.subtitle = t.sub; v.effect = t.line;
                        v.icon = SkillIcon(s.def); v.rarity = 2;
                        break;
                    }
                    v.title = o.skill.name; v.subtitle = o.capstone ? d.capstone : d.mastery; v.effect = o.capstone ? d.capstoneLine : d.masteryLine;
                    v.icon = Library.Icon(o.skill.icon); v.rarity = 2;
                    break;
                }
                case CardKind.Evolution:
                    bool attackCard = !HeroKit.OldKnight && o.skill == attack.def;
                    v.title = attackCard ? o.skill.name : o.evo.name;
                    v.subtitle = attackCard ? o.evo.name : $"Evolves {o.skill.name}";
                    v.effect = o.evo.line; v.icon = Library.Icon(attackCard ? o.skill.icon : "evolve"); v.rarity = 2;
                    v.footer = "";
                    break;
                case CardKind.Passive:
                {
                    int n = PassiveCount(o.passive.id);
                    var (label, now) = SkillTracks.PassiveRow(o.passive.id, n);
                    var (_, next) = SkillTracks.PassiveRow(o.passive.id, n + 1);
                    v.title = o.passive.name; v.subtitle = HeroKit.OldKnight && o.passive.id == "fervour" ? "+6% Attack Speed" : o.passive.sub; v.effect = "";
                    v.icon = Library.Icon(SkillTracks.PassiveIcon(o.passive.id));
                    // round 22 (UI): a passive not yet taken shows only what it gives ("15% faster"), like a new skill's rows
                    v.stats = new List<StatRow> { new StatRow { label = label, now = n > 0 ? now : "", next = next } };
                    v.noDomain = !o.passive.domain.HasValue; v.rarity = o.passive.rarity;
                    break;
                }
                case CardKind.Boon:
                    v.title = "Field Dressing"; v.subtitle = "Heal";
                    v.effect = Setups.FieldDressingEffect; v.icon = Library.Icon("vampiric"); v.noDomain = true;   // A8: no flask half under the Penitent
                    break;
            }
            if (IsOwnedUpgrade(o))
            {
                var before = Owned(o.skill.id);
                var after = SkillTracks.Clone(before);
                switch (o.kind)
                {
                    case CardKind.Fork: Forks.TakeSide(after, o.fork); break;
                    case CardKind.Side: after.side.Add(o.sideCard.id); break;
                    case CardKind.Evolution: after.evolved = true; break;
                    default:
                        if (o.track >= 0) after.up[o.track]++;
                        else if (o.capstone) after.capstone = true;
                        else after.mastery = true;
                        after.Relevel();
                        break;
                }
                v.stats = SkillTracks.CardRows(before, after, h);
                if (string.IsNullOrWhiteSpace(v.effect))
                    v.effect = UpgradeDescription(o.skill.name, v.stats.FirstOrDefault(), v.subtitle);
            }
            if (o.skill != null) v.effect = CardDescription(o, v);
            return v;
        }

        internal static string SkillDescription(SkillDef skill) => skill.id switch
        {
            "bolt" => "Fire one, then two, then three bolts that pierce foes.",
            "bulwark" => "A ward blocks one hit, then bursts outward.",
            "lance" => "An ice lance pierces foes and Chills them.",
            "hoarfrost" => "A frost field hurts and Chills foes inside it.",
            "witchmark" => "A seeking bolt Curses a foe. When it dies, the Curse jumps.",
            "gravecircle" => "A ring at your feet hurts and Curses foes in it.",
            "harvest" => "After enough kills you spin. Foes Bleed and each hit heals you.",
            "aegis" => "Healing past full life builds a shield that bursts.",
            "spikes" => "Bone spikes erupt in a row. Foes hit turn Brittle.",
            "shards" => "A bone shard flies at the nearest foe and makes it Brittle.",
            "rimesweep" => "A low sweep that Chills every foe it hits.",
            "shatterblow" => "An overhead blow. Frozen foes it hits shatter and hurt others.",
            "markingthrust" => "A long thrust that Curses every foe in its path.",
            "headsmansleap" => "Leap into the thickest crowd and Curse the foes you land on.",
            "rendingflurry" => "Three quick cuts ahead of you. Every foe cut Bleeds.",
            "bonebreaker" => "A kick that throws foes back and makes them Brittle.",
            "gravequake" => "Strike the ground. Nearby foes stagger and turn Brittle.",
            "rimestomp" => "Stamp the ground. Nearby foes are Chilled, the closest freezes.",
            "doomingblow" => "Hits the strongest foe nearby. Always a critical hit. Curses it.",
            "warcry" => "Roar. For a while you attack faster and your hits heal you.",
            "glyph" => "A glyph on the ground Curses and slows foes who step on it.",
            "bloodray" => "A held beam. Foes in it Bleed and you heal a little.",
            "redtide" => "A blast around you throws foes back and makes them Bleed.",
            "glacierheart" => "An icy orb fires darts at foes, then bursts.",
            "witchfall" => "Smite the strongest foe. Double damage if it is Cursed.",
            "bloodstones" => "Stones circle you. Foes they hit Bleed and you heal.",
            "charnelskull" => "A skull bounces between foes and makes them Brittle.",
            _ => skill.line
        };

        static string UpgradeDescription(string skill, StatRow row, string subtitle)
        {
            string stat = (row?.label ?? subtitle ?? "").ToLowerInvariant();
            if (stat.Contains("duration")) return skill + " lasts longer.";
            if (stat.Contains("cooldown")) return skill + " is ready sooner.";
            if (stat.Contains("radius") || stat.Contains("reach") || stat.Contains("length")) return skill + " reaches further.";
            if (stat.Contains("damage")) return skill + " hits harder.";
            if (row != null) return $"{skill} changes {stat} by {row.next}.";
            return $"{skill} gains {subtitle}.";
        }

        static string CardDescription(Offer offer, CardView card)
        {
            if (offer.kind == CardKind.NewSkill)
                return SkillDescription(offer.skill);
            return card.cardId switch
            {
                "warcry.b" => "Trade your buffs for a faster roar that throws and staggers foes.",
                "bonebreaker.b" => "Stagger foes in place and spray Brittle shards behind the first.",
                "rimestomp.b" => "Send frost forward to stagger foes and freeze the first.",
                "rimestomp.b.holdfast" => "The frost briefly freezes captains and Lords.",
                "rimestomp.b.coldtrail" => "The trail lingers for 3 s and Chills foes.",
                "markingthrust.a" => "The first foe takes 50% more damage and twice the Curse duration.",
                "markingthrust.a.pinned" => "Stagger the first foe for longer.",
                "bolt.b" => "Your third cast pierces the crowd and bursts at the end.",
                "redtide.a" => "The returning tide gathers spoils and heals you per Bleeding foe.",
                "spikes.a" => "Two rows of spikes erupt to either side.",
                "spikes.a.third" => "A third row of spikes erupts straight ahead.",
                "spikes.b" => "Three eruptions strike farther and farther ahead.",
                "spikes.b.fourth" => "The spikes erupt a fourth time.",
                "rendingflurry.a.openartery" => "The flurry deals all remaining Bleed damage at once.",
                "cleave.a.last" => "Each cleave cracks the ground for a second hit.",
                "rimesweep.b" => "Launch an ice crescent that damages and Chills foes.",
                _ => card.effect
            };
        }

        internal static Sprite SkillIcon(SkillDef skill)
        {
            var icon = Library.Icon("skill." + skill.id);
            return icon ? icon : Library.Icon(skill.icon);
        }

        public string Apply(Offer o)
        {
            switch (o.kind)
            {
                case CardKind.NewSkill:
                    LearnSkill(o.skill);
                    break;
                case CardKind.SkillLevel:
                {
                    var s = Owned(o.skill.id); if (s == null) break;
                    if (o.track >= 0)
                    {
                        s.up[o.track]++;
                        s.Relevel();
                        if (s.Upgrades == Forks.Gate && Forks.Ready(s))
                        {
                            s.PathReadyOrder = AllAbilities.Max(skill => skill.PathReadyOrder) + 1;
                            Debug.Log($"[Paths] ready skill={s.def.id} upgrades={s.Upgrades}");
                        }
                    }
                    else if (s.level < 5) s.level++;
                    break;
                }
                case CardKind.Fork:
                {
                    var s = Owned(o.skill.id);
                    if (Forks.Ready(s) && o.fork is ForkSide.A or ForkSide.B)
                        Forks.TakeSide(s, o.fork);
                    break;
                }
                case CardKind.Side:
                {
                    var s = Owned(o.skill.id);
                    var side = Forks.PickedSide(s);
                    if (side != null && o.sideCard != null && (side.cards.Contains(o.sideCard) ||
                        side.last == o.sideCard && side.cards.All(c => s.side.Contains(c.id))))
                        s.side.Add(o.sideCard.id);
                    break;
                }
                case CardKind.Mastery:
                {
                    var s = Owned(o.skill.id); if (s == null || Forks.UsesForks(o.skill.id)) break;
                    if (o.track >= 0) s.up[o.track]++;
                    else if (o.capstone) s.capstone = true;
                    else s.mastery = true;
                    s.Relevel(); break;
                }
                case CardKind.Passive:
                    if (o.passive != null)
                    {
                        passives[o.passive.id] = PassiveCount(o.passive.id) + 1;
                        Stats.ApplyPassive(o.passive.id);
                    }
                    break;
                case CardKind.Rune: { var s = Owned(o.skill.id); if (s != null && s.runes.Count < MaxRunes && !s.Has(o.rune.id)) s.runes.Add(o.rune); break; }
                case CardKind.Evolution: { var s = Owned(o.skill.id); if (s != null && !Forks.UsesForks(o.skill.id)) s.evolved = true; break; }
                case CardKind.Boon:
                    if (Hero.I)
                    {
                        Hero.I.Heal(Hero.I.HpMax * 0.35f);
                        if (!Setups.PenitentOn) Hero.I.flaskFill = Mathf.Min(Hero.FlaskKills, Hero.I.flaskFill + Hero.FlaskKills * 0.5f);   // A8
                    }
                    break;
                case CardKind.Keystone: if (!HasKeystone(o.keystone.id) && keystones.Count < MaxKeystones) keystones.Add(o.keystone); break;
            }
            return o.view?.title;
        }

        // ---------------------------------------------------------------- numbers

        public float Cooldown(OwnedSkill s) => (HasKeystone("bloodprice") ? 0.35f : s.def.cooldown * Mathf.Pow(0.94f, s.level - 1));
        public float LevelMult(OwnedSkill s) => 1f + 0.25f * (s.level - 1);
        public string Name(OwnedSkill s) => s.evolved && s.def.evolution != null ? BuildData.Evolution(s.def.evolution).name : s.def.name;

        public void FillViews(List<SkillView> list, bool refreshStats = false)
        {
            while (list.Count > skills.Count) list.RemoveAt(list.Count - 1);
            refreshStats |= Time.frameCount % 15 == 0;
            if (refreshStats)
            {
                // round 17 (build sheet): the hero's stat rows and the keystones held
                if (Hero.I && Battle.I && !Battle.I.over) GameState.HeroStats = Stats.HeroRows(Hero.I);
                if (GameState.Keystones.Count != keystones.Count || (keystones.Count > 0 && !GameState.Keystones.Select(k => k.id).SequenceEqual(keystones.Select(k => k.id))))
                    GameState.Keystones = keystones.Select(k => new PassiveView { id = k.id, name = k.name, line = k.line, noDomain = true, icon = "keystone", count = 1 }).ToList();
            }
            for (int i = 0; i < skills.Count; i++)
            {
                if (list.Count <= i) list.Add(new SkillView());
                var s = skills[i]; var v = list[i];
                bool changed = v.id != s.def.id;
                if (changed || !v.icon) v.icon = SkillIcon(s.def);
                v.id = s.def.id; v.name = Name(s);
                // Skills beyond the belt still have a view but have no belt binding.
                v.key = i < Keys.Length ? (GameInput.UsingGamepad ? GameInput.Glyph(Act.Skill1 + i) : Keys[i]) : "";
                v.domain = s.def.domain; v.form = s.def.form; v.level = s.level; v.evolved = s.evolved;
                v.upgradeCount = s.UpgradeCount;
                v.upgradeSlots = s.UpgradeSlots();
                if (Abilities.On && (changed || refreshStats)) v.stats = SkillTracks.Rows(s, Hero.I);
                var td = SkillTracks.Get(s);
                v.mastery = !Forks.UsesForks(s.def.id) && s.mastery;
                v.masteryEffect = v.mastery && td != null ? td.masteryLine + (s.capstone && td.capstoneLine != null ? " " + td.capstoneLine : "") : "";
                v.masteryName = v.mastery && td != null ? td.mastery + (s.capstone && td.capstone != null ? " and " + td.capstone : "") : "";
                if (changed || refreshStats || v.forkSide != (int)Forks.Side(s)) FillForkView(s, v);
                v.effect = s.def.line ?? ""; v.maxLevel = 5;   // round 16 (UI)
                v.cooldown01 = Abilities.On ? Abilities.Cooldown01(s) : s.cd <= 0 ? 0 : Mathf.Clamp01(s.cd / Mathf.Max(0.01f, s.lastCdTotal));   // round 15
                if (changed || v.runes.Count != s.runes.Count || (refreshStats && s.runes.Count > 0 && !v.runes.SequenceEqual(s.runes.Select(r => r.name))))
                { v.runes.Clear(); foreach (var r in s.runes) v.runes.Add(r.name); }
            }
        }
        internal static void FillForkView(OwnedSkill skill, SkillView view)
        {
            var def = Forks.Get(skill.def.id);
            var side = Forks.PickedSide(skill);
            view.forkSide = (int)Forks.Side(skill);
            view.sideAName = def?.a?.name; view.sideALine = def?.a?.line;
            view.sideBName = def?.b?.name; view.sideBLine = def?.b?.line;
            view.sideCards.Clear();
            if (side == null) return;
            foreach (var card in side.cards) Add(card, false);
            if (side.last != null) Add(side.last, true);

            void Add(ForkCard card, bool last) => view.sideCards.Add(new SideCardView
                { name = card.name, line = card.Line, taken = skill.side.Contains(card.id), last = last });
        }
    }
}
