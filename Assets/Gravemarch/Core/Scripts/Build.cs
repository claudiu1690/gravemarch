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
        public int[] up = new int[5]; public bool mastery, capstone;
        public OwnedSkill CopyForBattle()
        {
            var copy = (OwnedSkill)MemberwiseClone();
            copy.up = up == null ? new int[5] : (int[])up.Clone();
            copy.runes = new List<RuneDef>(runes);
            return copy;
        }

        public int Upgrades { get { int n = 0; foreach (var u in up) n += u; return n; } }
        /// HUD pips and effect tiers: 1 + upgrades, at most 5; the Mastery is at least tier 2.
        public void Relevel() { level = Mathf.Clamp(1 + Upgrades, 1, 5); if (mastery && level < 2) level = 2; }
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
        readonly Dictionary<(Domain, int), float> nextBonusLog = new();
        internal void LogBonus(Domain domain, int threshold, string effect, int count = -1)
        {
            var key = (domain, threshold);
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

        bool CanLearn(SkillDef skill) => HeroKit.CanDeal(skill) && skill.id != "cleave" && skill.id != "bolt" && skills.Count < MaxSlots && Owned(skill.id) == null &&
            (skill.noDomain ||   // r37: Domain-free Marshal kit (Bulwark) needs no points; Cleave is the attack (Owned)
             // r37 lead default: attacked province's Domains also open new skills; owner may change (GM.AllowedDomains adds them).
             (AllowedDomains == null ? Stats.Pt(skill.domain) > 0 : Array.IndexOf(AllowedDomains, skill.domain) >= 0));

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
            if (skills.Count < MaxSlots)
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

        /// Round 17 (brief D): per owned skill one upgrade on a random open track (1.6), its Mastery after 3 upgrades (4), its
        /// Capstone after 6 (3), its Evolution after the Mastery and 6 upgrades (6); new skills as before; the passives (1.0,
        /// a Domain passive needs a point in its Domain; at most one passive per hand until level 4). One card per skill per hand.
        List<Offer> RollOffers17(System.Random rng, int count, CardKind? only)
        {
            var pool = new List<(Offer o, float w)>();
            foreach (var s in AllAbilities)
            {
                if (!CanUpgrade(s)) continue;
                var d = SkillTracks.Get(s); if (d == null) continue;
                var ev = s.def.evolution != null ? BuildData.Evolution(s.def.evolution) : null;
                int small = s.Upgrades - d.tracks.Where(t => t.big).Sum(t => s.up[t.index]);
                if (ev != null && !s.evolved && s.mastery && small >= 6) pool.Add((new Offer { kind = CardKind.Evolution, skill = s.def, evo = ev }, 6f));
                if (!s.mastery && small >= 3) pool.Add((new Offer { kind = CardKind.Mastery, skill = s.def }, 4f));
                if (s.mastery && !s.capstone && d.capstone != null && small >= 6) pool.Add((new Offer { kind = CardKind.Mastery, skill = s.def, capstone = true }, 3f));
                var open = d.tracks.Where(t => !t.big && s.up[t.index] < t.cap && (!t.afterMastery || s.mastery)).ToList();
                foreach (var t in d.tracks)
                    if (t.big && s.up[t.index] < t.cap && (!t.afterMastery || s.mastery))
                        pool.Add((new Offer { kind = CardKind.Mastery, skill = s.def, track = t.index }, 4f));
                if (open.Count > 0) pool.Add((new Offer { kind = CardKind.SkillLevel, skill = s.def, track = open[rng.Next(open.Count)].index }, 1.6f));
            }
            if (skills.Count < MaxSlots)
                foreach (var d in BuildData.Skills)
                    if (CanLearn(d)) pool.Add((new Offer { kind = CardKind.NewSkill, skill = d }, skills.Count < 3 ? 1.5f : 0.8f));
            foreach (var pa in SkillTracks.Passives)
            {
                if (PassiveCount(pa.id) >= pa.times || !HeroKit.Current.AllowsPassive(pa.id)) continue;
                if (pa.id == "quickhands" && !skills.Any(s => SkillTracks.Every(s) > 0f && (s.def.id != "gravecircle" || s.mastery))) continue;
                if (pa.id == "bitingcold" && !skills.Any(s => s.def.domain == Domain.Frost)) continue;
                if (pa.id == "fragile" && !skills.Any(s => s.def.domain == Domain.Bone)) continue;
                if (pa.domain.HasValue && Stats.Pt(pa.domain.Value) < 1) continue;
                if (pa.domain.HasValue && AllowedDomains != null && Array.IndexOf(AllowedDomains, pa.domain.Value) < 0) continue;   // round 27: only the battle's three
                pool.Add((new Offer { kind = CardKind.Passive, passive = pa }, 1.0f));
            }
            if (only.HasValue) pool = pool.Where(p => p.o.kind == only.Value).ToList();
            if (pool.Count == 0 && Abilities.On) pool.Add((new Offer { kind = CardKind.Boon, filler = true }, 1f));
            var picked = new List<Offer>();
            while (picked.Count < count && pool.Count > 0)
            {
                float total = pool.Sum(p => p.w), roll = (float)rng.NextDouble() * total;
                int i = 0;
                for (; i < pool.Count - 1; i++) { roll -= pool[i].w; if (roll <= 0) break; }
                var o = pool[i].o;
                picked.Add(o);
                if (o.skill != null) pool.RemoveAll(p => p.o.skill == o.skill);
                else if (o.passive != null) pool.RemoveAll(p => p.o.passive != null && (p.o.passive == o.passive || level < 4));
                else pool.RemoveAll(p => p.o.kind == o.kind && p.o.filler == o.filler);
            }
            // round 19 (the start cut): the sword alone hits 2 foes, so until a crowd skill is owned (Grave Spikes, Hoarfrost
            // Field, Grave Circle, Red Harvest) every hand up to level 5 offers one, from the allowed Domains. Bare map-1 seed 1
            // drew none by level 7 and fell.
            if (!Stats.OldStart && !only.HasValue && level <= 5 && !skills.Any(sk => Crowd.Contains(sk.def.id)) && !picked.Any(o => o.kind == CardKind.NewSkill && o.skill != null && Crowd.Contains(o.skill.id)) && skills.Count < MaxSlots)
            {
                var c = BuildData.Skills.Where(d => Crowd.Contains(d.id) && CanLearn(d)).ToList();
                if (c.Count > 0)
                {
                    var o = new Offer { kind = CardKind.NewSkill, skill = c[rng.Next(c.Count)] };
                    if (picked.Count >= count) picked[picked.Count - 1] = o; else picked.Add(o);
                }
            }
            foreach (var o in picked) o.view = View(o);
            return picked;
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
                    v.title = o.skill.name; v.subtitle = $"Belt slot {skills.Count + 1} of {MaxSlots}";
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
                    v.effect = "Heal 35% of your life and fill half a flask charge."; v.icon = Library.Icon("vampiric");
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
            List<StatRow> Top(List<StatRow> rows) => rows.Take(3).ToList();
            switch (o.kind)
            {
                case CardKind.NewSkill:
                {
                    var fresh = new OwnedSkill { def = o.skill };
                    v.title = o.skill.name; v.subtitle = $"Belt slot {skills.Count + 1} of {MaxSlots}"; v.effect = o.skill.line; v.icon = Library.Icon(o.skill.icon);
                    if (Techniques.Owns(o.skill.id) || Spells.Owns(o.skill.id)) v.subtitle = "New skill";
                    v.stats = Top(SkillTracks.Rows(fresh, h)); v.rarity = 0;
                    break;
                }
                case CardKind.SkillLevel:
                {
                    var s = Owned(o.skill.id);
                    var t = SkillTracks.Get(s).tracks.First(x => x.index == o.track);
                    var after = SkillTracks.Clone(s); after.up[o.track]++; after.Relevel();
                    v.title = o.skill.name; v.subtitle = t.sub; v.effect = t.line; v.icon = Library.Icon(o.skill.icon);
                    if (string.IsNullOrEmpty(t.line))
                    {
                        v.stats = Top(SkillTracks.Changed(s, after, h));
                        if (Spells.Owns(s.def.id)) v.effect = SorcererSkills.UpgradeLine(s.def.id, t.index);
                    }
                    v.rarity = o.track == SkillTracks.Count ? 1 : 0;
                    break;
                }
                case CardKind.Mastery:
                {
                    var s = Owned(o.skill.id); var d = SkillTracks.Get(s);
                    if (o.track >= 0)
                    {
                        var t = d.tracks.First(x => x.index == o.track);
                        v.title = s.def.name; v.subtitle = t.sub; v.effect = t.line;
                        v.icon = Library.Icon(s.def.icon); v.rarity = 2;
                        break;
                    }
                    var after = SkillTracks.Clone(s); if (o.capstone) after.capstone = true; else after.mastery = true; after.Relevel();
                    v.title = o.skill.name; v.subtitle = o.capstone ? d.capstone : d.mastery; v.effect = o.capstone ? d.capstoneLine : d.masteryLine;
                    v.icon = Library.Icon(o.skill.icon); v.rarity = 2;
                    if (o.skill.id != "cleave" || HeroKit.OldKnight) v.stats = Top(SkillTracks.Changed(s, after, h));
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
                    v.title = o.passive.name; v.subtitle = HeroKit.OldKnight && o.passive.id == "fervour" ? "Faster swings" : o.passive.sub; v.effect = "";
                    v.icon = Library.Icon(SkillTracks.PassiveIcon(o.passive.id));
                    // round 22 (UI): a passive not yet taken shows only what it gives ("15% faster"), like a new skill's rows
                    v.stats = new List<StatRow> { new StatRow { label = label, now = n > 0 ? now : "", next = next } };
                    v.noDomain = !o.passive.domain.HasValue; v.rarity = o.passive.rarity;
                    break;
                }
                case CardKind.Boon:
                    v.title = "Field Dressing"; v.subtitle = "A breather";
                    v.effect = "Heal 35% of your life and fill half a flask charge."; v.icon = Library.Icon("vampiric"); v.noDomain = true;
                    break;
            }
            if (v.effect != null && v.effect.Length > 110) v.effect = v.effect.Substring(0, 107) + "...";
            if (o.skill?.id == "bolt") v.title = "Weapon Attack";
            return v;
        }

        public string Apply(Offer o)
        {
            switch (o.kind)
            {
                case CardKind.NewSkill:
                    if (CanLearn(o.skill)) skills.Add(new OwnedSkill { def = o.skill });
                    break;
                case CardKind.SkillLevel:
                {
                    var s = Owned(o.skill.id); if (s == null) break;
                    if (o.track >= 0) { s.up[o.track]++; s.Relevel(); }   // round 17: a named upgrade
                    else if (s.level < 5) s.level++;
                    break;
                }
                case CardKind.Mastery:
                {
                    var s = Owned(o.skill.id); if (s == null) break;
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
                case CardKind.Evolution: { var s = Owned(o.skill.id); if (s != null) s.evolved = true; break; }
                case CardKind.Boon:
                    if (Hero.I) { Hero.I.Heal(Hero.I.HpMax * 0.35f); Hero.I.flaskFill = Mathf.Min(Hero.FlaskKills, Hero.I.flaskFill + Hero.FlaskKills * 0.5f); }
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
                if (changed || !v.icon) v.icon = Library.Icon(s.def.icon);
                v.id = s.def.id; v.name = Name(s);
                // Skills beyond the belt still have a view but have no belt binding.
                v.key = i < Keys.Length ? (GameInput.UsingGamepad ? GameInput.Glyph(Act.Skill1 + i) : Keys[i]) : "";
                v.domain = s.def.domain; v.form = s.def.form; v.level = s.level; v.evolved = s.evolved;
                if (Abilities.On && (changed || refreshStats)) v.stats = SkillTracks.Rows(s, Hero.I);
                var td = SkillTracks.Get(s);
                v.mastery = s.mastery; v.masteryEffect = s.mastery && td != null ? td.masteryLine + (s.capstone && td.capstoneLine != null ? " " + td.capstoneLine : "") : "";
                v.masteryName = s.mastery && td != null ? td.mastery + (s.capstone && td.capstone != null ? " and " + td.capstone : "") : "";
                v.effect = s.def.line ?? ""; v.maxLevel = 5;   // round 16 (UI)
                v.cooldown01 = Abilities.On ? Abilities.Cooldown01(s) : s.cd <= 0 ? 0 : Mathf.Clamp01(s.cd / Mathf.Max(0.01f, s.lastCdTotal));   // round 15
                if (changed || v.runes.Count != s.runes.Count || (refreshStats && s.runes.Count > 0 && !v.runes.SequenceEqual(s.runes.Select(r => r.name))))
                { v.runes.Clear(); foreach (var r in s.runes) v.runes.Add(r.name); }
            }
        }
    }
}
