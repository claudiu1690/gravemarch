using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    // The roster ID belongs to the kind. In particular a model fallback never turns a Guard
    // into a Soldier, and the two lives of a pooled BoneCaptain may have different gaits.
    public sealed class R36AnimRow
    {
        public readonly string id, idle, walk, run, attacks, hits, deaths;
        public readonly string heavy, cast, shout, preparation, kneelDraw, release, stand, enrage, dodge;
        public readonly float walkRate, runRate, idleRate;
        public readonly bool noRun, glide, staggerOnly, parry, sides;

        R36AnimRow(string id, string idle, string walk, string run, string attacks, string hits, string deaths,
            float walkRate = 1, float runRate = 1, float idleRate = 1, bool noRun = false, bool glide = false,
            bool staggerOnly = false, bool parry = false, bool sides = false, string heavy = null, string cast = null,
            string shout = null, string preparation = null, string kneelDraw = null, string release = null,
            string stand = null, string enrage = null, string dodge = null)
        {
            this.id = id; this.idle = idle; this.walk = walk; this.run = run;
            this.attacks = attacks; this.hits = hits; this.deaths = deaths; this.heavy = heavy; this.cast = cast;
            this.walkRate = walkRate; this.runRate = runRate; this.idleRate = idleRate;
            this.noRun = noRun; this.glide = glide; this.staggerOnly = staggerOnly; this.parry = parry; this.sides = sides;
            this.shout = shout; this.preparation = preparation; this.kneelDraw = kneelDraw; this.release = release;
            this.stand = stand; this.enrage = enrage; this.dodge = dodge;
        }

        // Space separates variations, | separates a primary pick from its player-selectable fallback.
        // Bare names refer to r36_ keys. Existing library keys retain their prefixes.
        const string W = "k_walk", R = "k_run_F", MW = "e_walk", MR = "e_run", FW = "walk_femn", FR = "run_femn";
        const string Knock = "knockdown|combat_death04", CastIdle = "casting_idle", Stun = "stun_enter";
        static readonly R36AnimRow[] rows = {
            new("soldier", "e_idle", MW, MR, "e_attack combo_b", "e_hit hit_left hit_right",
                "e_death_b e_death_f death_left death_right", sides:true),
            new("guard", "k_idle", W, R, "cross overhead", "combat_damage01", "combat_death01 combat_death02"),
            new("grave_runner", "crouch_idle", MR, "sprint_masc", "leaping", "stagger_back", "e_death_f"),
            new("behemoth", "aggressive", MW, MW, "punch03_r punch02_l", Stun, Knock, .7f, 1.1f, noRun:true, staggerOnly:true, heavy:"e_slam"),
            new("tomb_bearer", "slumped", "burden_walk|e_walk", "burden_walk|e_walk", "overhead", Stun, "combat_death04|knockdown",
                runRate:1.2f, noRun:true, staggerOnly:true, heavy:"e_slam"),
            new("ranger", "b_idle", FW, FR, "b_draw", "bow_damage01 bow_damage02", "bow_death",
                preparation:"kneel_down", kneelDraw:"kneel_draw", release:"kneel_shoot", stand:"kneel_up"),
            // Wraith gait (2026-12-09): both hooded bodies travel on the same calibrated walk.
            new("wraith", CastIdle, MW, MW, "direct", "casting_dodge", "e_death_b e_death_f", noRun:true),
            new("bone_captain", "menacing", W, R, "e_heavy heavy_b", "e_stagger", "combat_death03", staggerOnly:true, shout:"angry01"),
            new("banner_bearer", "dramatic", W, W, "e_heavy heavy_b", "e_stagger", "combat_death05", .85f, .85f, noRun:true, staggerOnly:true),
            new("necromancer", CastIdle, MW, MW, "raise ground", "casting_damage02", "casting_death02", .8f, 1.2f),
            new("pale_warden", "l_idle", W, R, "thrust chop", "parry_2h", "combat_death06", runRate:.9f, parry:true),
            new("champion", "energetic", W, R, "e_slam flourish", Stun, "death_right", staggerOnly:true, heavy:"e_slam"),
            new("lord", "l_idle", W, R, "l_cleave pommel", "e_stagger", "combat_death01", staggerOnly:true),
            new("lord_hex", "l_idle", W, R, "l_cleave", "e_stagger", "casting_death01", staggerOnly:true, cast:"direct_2h"),
            new("lord_blood", "l_idle", W, R, "l_cleave", "e_stagger", "e_death_b", staggerOnly:true),
            new("regent", null, W, W, "l_sweep", "e_stagger", "e_death_b e_death_f", .8f, 1.3f, noRun:true, staggerOnly:true, cast:"rune_cast"),
            new("thrall", "aggressive", "prowl|k_walk", R, "punch01_r punch01_l", "damage01 damage02", "death01 death03"),
            new("ember_runner", "crouch_idle", R, "k_sprint_F", "kick02 punch03_l", "damage03", "death04", dodge:"dodge"),
            new("cinder_brute", "aggressive", W, R, "claws01", "combat_damage02", "combat_death05", .8f, .85f, staggerOnly:true, heavy:"claws02"),
            new("golem", "plain_idle", MW, MW, "pound|punch03_r punch03_r", "stun", Knock, .6f, .6f, .6f, noRun:true, staggerOnly:true),
            new("legionary", "military", W, R, "sweep chop_1h", "hit_right", "death_left"),
            new("hurler", "combat_idle", FW, FR, "throw", "damage04", "death05", preparation:"throw_hold"),
            new("ember_captain", "menacing", W, R, "shield heavy_b", "stagger_back", "combat_death02", .9f, .9f, shout:"angry02"),
            new("ash_witch", CastIdle, FW, FW, "omni call", "casting_damage01", "casting_death01", .8f, 1.2f),
            new("cinder_warden", "k_idle", W, R, "backhand chop_1h", "parry_1h", "combat_death06", .85f, .85f, parry:true),
            new("tyrant", "l_idle", W, R, "e_heavy", Stun, Knock, .75f, .8f, staggerOnly:true, heavy:"e_slam", enrage:"angry01"),
            // variants 2026-12-05 (owned Kevin Iglesias clips: polearm idle and attacks; Kevin has no polearm walk, so the walk
            // is the Kevin walk and TwoHandGrip keeps the left hand on the shaft)
            new("halberd", "polearm_idle", W, R, "polearm01 polearm03", "combat_damage01", "combat_death01 combat_death02", .9f, .9f),
            new("banner_pole", "polearm_idle", W, W, "polearm02 polearm03", "e_stagger", "combat_death05", .85f, .85f, noRun:true, staggerOnly:true),
            new("hexer", CastIdle, FW, FR, "direct", "casting_damage01", "casting_death01"),
            new("thrall_armed", "aggressive", "prowl|k_walk", R, "sweep chop_1h", "damage01 damage02", "death01 death03")
        };

        public static R36AnimRow Find(EnemyKind kind, string body = null)
        {
            var own = VariantRoster.Row(body ?? (kind.models != null && kind.models.Length > 0 ? kind.models[0] : null));   // variants 2026-12-05
            if (own != null) foreach (var r in rows) if (r.id == own) return r;
            string id = kind.id == "oathbearer" ? "banner_bearer" : kind.id == "regent" ? "regent" : kind.models[0] switch {
                "GraveGuard" => "guard", "PaleRunner" => "grave_runner", "Behemoth" => "behemoth", "TombBearer" => "tomb_bearer",
                "SkeletonArcherRanger" or "SkeletonArcher" => "ranger", "Wraith" => "wraith", "BoneCaptain" => "bone_captain",
                "NecromancerStaff" or "Necromancer" => "necromancer", "PaleWarden" => "pale_warden", "PaleChampion" => "champion",
                "Lord" => "lord", "LordHex" => "lord_hex", "LordBlood" => "lord_blood", "PaleRegent" => "regent",
                "CH_Thrall_A" or "CH_Thrall_B" => "thrall", "CH_Runner" => "ember_runner", "CH_Gargoyle" or "CH_Fiend" => "cinder_brute",
                "CH_Golem" => "golem", "CinderLegionary" => "legionary", "CinderHurler" => "hurler", "EmberCaptain" => "ember_captain",
                "AshWitch" => "ash_witch", "CinderWarden" => "cinder_warden", "CinderTyrant" => "tyrant",
                _ => kind.id == "skeleton" ? "soldier" : null
            };
            foreach (var row in rows) if (row.id == id) return row;
            return null;
        }

        public static bool Canonical(string id)
        {
            foreach (var row in rows) if (row.id == id) return true;
            return false;
        }

        public static IEnumerable<EnemyKind> Roster()
        {
            yield return EnemyKind.Skeleton; yield return Battle.ArenaArmouredLook(false); yield return EnemyKind.PaleRunner;
            yield return EnemyKind.PaleBrute; yield return Big(false); yield return EnemyKind.SkeletonArcher; yield return EnemyKind.GraveWraith;
            yield return EnemyKind.Captain;
            yield return EnemyKind.Captain.With("oathbearer", "Banner-bearer", EnemyKind.Captain.models, EnemyKind.Captain.scale * 1.2f);
            yield return EnemyKind.Necromancer; yield return EnemyKind.PaleWarden; yield return EnemyKind.Champion;
            yield return EnemyKind.Lord; yield return EnemyKind.LordFor(Domain.Hex, "Hex Lord"); yield return EnemyKind.LordFor(Domain.Blood, "Blood Lord");
            var regent = EnemyKind.Colossus.With("regent", "The Pale Regent", new[] { "PaleRegent" }, EnemyKind.Colossus.scale * 1.6f, new[] { "Colossus" });
            regent.behaviour = "regent"; regent.attackClip = "l_sweep"; yield return regent;
            yield return EnemyKind.CinderThrall; yield return EnemyKind.CinderRunner; yield return EnemyKind.CinderBrute;
            yield return Big(true); yield return Battle.ArenaArmouredLook(true); yield return EnemyKind.CinderHurler;
            yield return EnemyKind.CinderCaptain; yield return EnemyKind.CinderWitch; yield return EnemyKind.CinderWarden; yield return EnemyKind.CinderTyrant;
        }

        static EnemyKind Big(bool host)
        {
            var kind = Battle.ArenaBigBruteLook(host, host ? EnemyKind.CinderBrute : EnemyKind.PaleBrute);
            kind.captain = true; // ArenaKinds promotes these two looks; gives them the existing elite slam.
            return kind;
        }
    }

    public sealed class R36AnimSet
    {
        public const float PreparationPart = .32f;
        public struct Slot
        {
            public string state, primary, fallback, key, old, note;
            public float tell;
        }
        static readonly string[] args = Environment.GetCommandLineArgs();
        public static string Argument(string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
        public static readonly bool Old = Array.IndexOf(args, "-animold") >= 0 ||
            (Argument("-animpreview") != null && Array.IndexOf(args, "-animpreviewold") >= 0);
        static readonly HashSet<string> fallbacks = new((Argument("-animfb") ?? "").Split(','), StringComparer.OrdinalIgnoreCase);
        public static bool Selected(HashSet<string> set, EnemyKind k, string id) =>
            set.Contains(id) || (!R36AnimRow.Canonical(k.id) && set.Contains(k.id)) ||
            (id != "banner_bearer" && set.Contains(k.models[0]));

        public readonly List<Slot> slots = new();
        public readonly List<AnimationClip> actions = new();
        public readonly string id, idle, walk, run, heavy, cast, leap, sweep, spawn, enrage, prep, kneel, release, stand, dodge;
        public readonly string[] attacks, hits, deaths;
        public readonly bool legacy, noRun, glide, staggerOnly, parry, sides;
        public readonly float walkRate, runRate, idleRate;
        public readonly float walkNatural, runNatural;
        // gait fix 2 (2026-12-09): these source-clip speeds keep roster selection and legacy cadence.
        // The grounded path measures the selected in-place clips on each actual body.
        internal readonly float gaitReferenceScale;
        internal bool HasRun => !noRun && run != walk;
        readonly Func<string, Library.ClipEntry> lookup;
        readonly bool useFallback;

        public R36AnimSet(EnemyKind k, string model, bool before, Func<string, Library.ClipEntry> lookup, bool? fallbackOverride = null)
        {
            this.lookup = lookup;
            var row = R36AnimRow.Find(k, model);
            id = row?.id ?? k.id;
            useFallback = fallbackOverride ?? Selected(fallbacks, k, id);
            legacy = before || row == null;
            if (legacy) row = null;
            bool lord = (model.StartsWith("Lord") || model == "PaleRegent") && Has("l_idle");
            bool bow = model.StartsWith("SkeletonArcher") && Has("b_idle");
            string oldIdle = lord ? "l_idle" : bow ? "b_idle" : "e_idle";
            glide = row?.id == "wraith" && ReviewFlags.OldGait || row?.glide == true;
            noRun = row?.noRun == true; parry = row?.parry == true;
            staggerOnly = row?.staggerOnly == true; sides = row?.sides == true;
            idle = Pick("idle", row?.idle, oldIdle);
            string oldWalk = lord ? "k_walk" : "e_walk", oldRun = lord ? "k_run_F" : "e_run";
            // Test a prowl at its walking pace. The Tomb-bearer has one gait for its entire
            // approach, so the same clip must also cover its full ground speed.
            float walkingPace = noRun ? k.speed : Mathf.Min(k.speed, Natural(oldWalk, 1.5f) * k.scale);
            walk = Pick("walk", glide ? row.idle : row?.walk, oldWalk, groundPace:walkingPace, bodyScale:k.scale);
            run = Pick("run", glide ? row.idle : row?.run, oldRun, groundPace:k.speed, bodyScale:k.scale);
            bool lightBurden = row?.id == "tomb_bearer" && walk == "e_walk";
            walkRate = lightBurden ? .65f : row?.walkRate ?? 1;
            runRate = lightBurden ? .95f : row?.runRate ?? 1;
            idleRate = row?.idleRate ?? 1;
            gaitReferenceScale = legacy ? 1f : k.scale;
            walkNatural = Natural(walk, 1.5f) * gaitReferenceScale; runNatural = Natural(run, 3.8f) * gaitReferenceScale;

            bool necro = k.behaviour == "necro", archer = k.behaviour == "archer", isLord = k.behaviour == "lord", regent = k.behaviour == "regent";
            string oldAttack = archer ? (bow ? "b_draw" : "e_cast") : necro ? "e_cast" : k.attackClip;
            attacks = Group("attack", row?.attacks, oldAttack, archer ? .8f : necro ? (id == "ash_witch" ? .85f : 1f) : isLord ? .85f : k.tell, necro ? (id == "ash_witch" ? 1f : .85f) : 0);
            if (necro && attacks.Length == 1) Pick("bolt", attacks[0], oldAttack, .85f);
            bool eliteSlam = (k.elite || k.captain) && !isLord && !regent && k.behaviour != "boss";
            if (row?.heavy != null || eliteSlam || k.behaviour == "boss")
            {
                string oldHeavy = eliteSlam || k.behaviour == "boss" ? "e_slam" : k.attackClip;
                heavy = Pick("heavy", row?.heavy ?? (row?.id == "golem" ? "pound|punch03_r" : null), oldHeavy,
                    eliteSlam ? 1.2f : k.behaviour == "boss" ? 1.25f : k.tell);
            }
            if (row?.id == "tomb_bearer" && eliteSlam) Pick("heavy_swing", heavy, k.attackClip, k.tell);
            if (isLord || regent)
            {
                cast = Pick("cast", row?.cast, lord || regent && Has("l_cast") ? "l_cast" : "e_cast", regent ? 1.2f : .65f);
                leap = Pick("leap", null, "l_leap", regent ? .7f : .8f);
                if (regent && Has("l_cast")) Pick("dais_cast", null, "l_cast");
                if (isLord) sweep = Pick("sweep", null, "l_sweep", .95f);
                if (row?.id == "lord_blood") bloodLeap = Pick("leap_alt", "leaping", "l_leap", .8f);
            }
            hits = Group("hit", row?.hits, "e_hit");
            deaths = Group("death", row?.deaths ?? "e_death_b e_death_f", "e_death_b");
            if (legacy) Pick("stagger", null, "e_stagger");
            Pick("rise", null, "e_rise");
            if (bow) Pick("release", null, "b_shoot");
            spawn = Optional("spawn_shout", row?.shout); enrage = Optional("enrage", row?.enrage);
            if (row?.kneelDraw != null)
            {
                // Enter, draw, loose and stand form one posture. A missing transition must
                // switch the whole sequence to the original standing bow shot.
                string missing = null;
                foreach (var part in new[] { row.preparation, row.kneelDraw, row.release, row.stand })
                    if (!Has(Key(part))) { missing = Key(part); break; }
                string standing = missing != null ? "MISSING " + missing + " -> standing bow"
                    : useFallback ? "selected fallback -> standing bow" : null;
                prep = Pick("prepare", row.preparation, null, omit:standing);
                stand = Pick("stand", row.stand, null, omit:standing);
                kneel = Pick("kneel_draw", row.kneelDraw + "|b_draw", "b_draw", .8f, omit:standing);
                release = Pick("kneel_release", row.release + "|b_shoot", "b_shoot", omit:standing);
            }
            else prep = Optional("prepare", row?.preparation);
            if (row?.dodge != null) dodge = Pick("dodge", row.dodge, null, omit:useFallback ? "selected fallback -> ordinary recovery" : null);
        }

        public readonly string bloodLeap;
        bool Has(string key) => key != null && lookup(key)?.clip;
        float Natural(string key, float def) => lookup(key)?.naturalSpeed > .1f ? lookup(key).naturalSpeed : def;
        static string Key(string s) => s == null || s.StartsWith("e_") || s.StartsWith("l_") || s.StartsWith("k_") ||
            s.StartsWith("b_") || s.StartsWith("r36_") ? s : "r36_" + s;
        string Optional(string state, string spec) => spec == null ? null : Pick(state, spec, null);
        string[] Group(string state, string specs, string old, float tell = 0, float alternateTell = 0)
        {
            var names = (specs ?? old).Split(' ');
            for (int i = 0; i < names.Length; i++)
            {
                string baseline = state == "death" && (names[i] == "e_death_f" || names.Length == 4 && i == 3) ? "e_death_f" : old;
                names[i] = Pick(state, names[i], baseline, i > 0 && alternateTell > 0 ? alternateTell : tell);
            }
            return names;
        }
        string Pick(string state, string spec, string old, float tell = 0, float groundPace = 0, float bodyScale = 1, string omit = null)
        {
            var pair = spec?.Split('|');
            string primary = spec == null ? old : Key(pair[0]);
            string fallback = pair?.Length == 2 ? Key(pair[1]) : null;
            string key = useFallback && fallback != null ? fallback : primary;
            string note = key != primary ? "selected fallback" : "primary";
            if (!useFallback && groundPace > 0 && fallback != null && Has(primary) && Has(fallback))
            {
                float cadence = groundPace / (Natural(primary, 1.5f) * bodyScale);
                if (cadence < .6f || cadence > 1.6f)
                {
                    key = fallback;
                    note = $"cadence fallback ({cadence:0.00}x at {groundPace:0.00} m/s, scale {bodyScale:0.00})";
                }
            }
            if (omit != null) { key = old; note = omit; }
            else if (!Has(key))
            {
                note = "MISSING " + key;
                key = Has(fallback) ? fallback : Has(old) ? old : null;
                note += " -> " + (key ?? "omit optional slot");
            }
            slots.Add(new Slot { state = state, primary = primary, fallback = fallback, key = key, old = old, note = note, tell = tell });
            if (key != null && state != "idle" && state != "walk" && state != "run")
            {
                var clip = lookup(key).clip;
                if (!actions.Contains(clip)) actions.Add(clip);
            }
            return key;
        }

        public static float Contact(Library.ClipEntry clip) => clip.hit > 0 ? clip.hit : clip.clip.length * .4f;
        public static void Windup(float hit, float tell, out float start, out float rate)
        {
            rate = Mathf.Min(1.5f, hit / tell);
            start = Mathf.Max(0, hit - rate * tell);
        }
    }
}

