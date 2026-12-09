using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    /// Enemy variants (docs/briefs/demon_fields_and_roster.md section B, owner 2026-12-05: "good variation"). Variants are
    /// LOOKS inside their kind's share: Horde.Spawn draws the body from this table by the battle field (scene) and the march
    /// line, so a variant never adds to the count on screen. Bodies are built by Core/Editor/GMVariants.cs (Library keys
    /// V_*, Lord_*). A body missing from the Library is skipped (the kind's own body is used).
    public static class VariantRoster
    {
        struct E
        {
            public string key; public float w; public int from; public string where;
            public E(string key, float w, string where = "*", int from = 0) { this.key = key; this.w = w; this.where = where; this.from = from; }
        }
        static E X(string key, float w, string where = "*", int from = 0) => new E(key, w, where, from);

        // where: "*" any field, a Domain tag (Bone, Frost, Hex, Blood, Keep) or a field (scene name without Battle_).
        // from: the first march line the body appears on (its debut by the ladder; campaign and arena battles count as line 9).
        static readonly Dictionary<string, E[]> pools = new()
        {
            // ---------------- Pale Court
            // P-fix 1 / B.2 grunt weights. Bone: bare 25, P1 20, P3 20, P6 15, P2 10, the rest 10. Frost: P2 20, P4 20, P5 15,
            // FantasySkeletons_03-05 30, bare 15. The Keep draws the Frost garrison.
            ["SkeletonSpecies_01"] = new[]
            {
                X("SkeletonSpecies_01", 25, "Bone"), X("V_P1", 20, "Bone"), X("V_P3", 20, "Bone"), X("V_P6", 15, "Bone"), X("V_P2", 10, "Bone"),
                X("V_P4", 2, "Bone"), X("V_P5", 2, "Bone"), X("FantasySkeletons_03", 2, "Bone"), X("V_FS04", 2, "Bone"), X("V_FS05", 2, "Bone"),
                X("V_P2", 20, "Frost"), X("V_P4", 20, "Frost"), X("V_P5", 15, "Frost"), X("FantasySkeletons_03", 10, "Frost"),
                X("V_FS04", 10, "Frost"), X("V_FS05", 10, "Frost"), X("SkeletonSpecies_01", 15, "Frost"),
                X("V_P2", 20, "Keep"), X("V_P4", 20, "Keep"), X("V_P5", 15, "Keep"), X("FantasySkeletons_03", 10, "Keep"),
                X("V_FS04", 10, "Keep"), X("V_FS05", 10, "Keep"), X("SkeletonSpecies_01", 15, "Keep"),
            },
            ["PaleRunner"] = new[] { X("PaleRunner", 60, "Bone"), X("V_P7", 40, "Bone"), X("PaleRunner", 60, "Frost"), X("V_P8", 40, "Frost", 6), X("PaleRunner", 100, "Keep") },
            ["SkeletonArcherRanger"] = new[] { X("SkeletonArcherRanger", 60), X("SkeletonArcherP9", 40, "Frost", 5) },
            ["GraveGuard"] = new[]
            {
                X("GraveGuard", 50), X("V_P10a", 15, "Frost", 5), X("V_P10b", 15, "Frost", 5), X("V_P11a", 12, "Frost", 6), X("V_P11b", 12, "Frost", 6),
                X("V_P10a", 15, "Keep"), X("V_P11a", 15, "Keep"),
            },
            ["Wraith"] = new[] { X("Wraith", 60), X("V_P12", 40, "Frost", 5) },
            ["Behemoth"] = new[] { X("V_Behemoth", 65), X("V_P13", 35, "Frost", 6) },
            ["TombBearer"] = new[] { X("V_TombBearer", 50), X("V_P14", 25, "Bone"), X("V_P14", 50, "VesperAbbey"), X("V_P15", 25, "Bone", 4) },
            ["BoneCaptain"] = new[] { X("V_BoneCaptain", 60) },
            ["NecromancerStaff"] = new[] { X("V_Necro", 65), X("V_P17", 35, "Frost", 7) },
            // ---------------- Cinder Host: the Coven on Hex, the Tithe on Blood (B.3, owner yes)
            ["CH_Thrall_A"] = new[]
            {
                X("CH_Thrall_A", 50, "Hex"), X("V_H2a", 17, "Hex"), X("V_H2b", 17, "Hex"), X("V_H2c", 16, "Hex"),
                X("CH_Thrall_A", 45, "Blood"), X("V_H3a", 18, "Blood"), X("V_H3b", 19, "Blood"), X("V_H3c", 18, "Blood"),
                X("V_H3a", 35, "Ironmaw"), X("V_H3b", 15, "Ironmaw"), X("V_H3c", 15, "Ironmaw"), X("CH_Thrall_A", 35, "Ironmaw"),
                X("V_H2a", 20, "Thornwald"), X("V_H2b", 20, "Thornwald"), X("V_H2c", 20, "Thornwald"), X("CH_Thrall_A", 40, "Thornwald"),
            },
            ["CH_Runner"] = new[] { X("V_H4", 100, "Hex"), X("V_H5", 20, "Hex", 4), X("V_H5", 30, "Thornwald"), X("V_H4", 70, "Thornwald"), X("V_H4", 70, "Blood"), X("V_H5", 30, "Blood") },
            ["CinderHurler"] = new[] { X("V_H6a", 50), X("V_H6b", 50), X("V_H7", 35, "Hex", 3), X("V_H7", 50, "Thornwald") },
            ["CinderLegionary"] = new[]
            {
                X("V_H8", 100), X("V_H9", 30, "Blood", 6), X("V_H10", 30, "Blood", 7), X("V_H11", 10, "Blood", 6),
                X("V_H9", 30, "Ironmaw"), X("V_H10", 35, "Ironmaw"),
            },
            ["CH_Gargoyle"] = new[] { X("V_H12", 100, "Hex"), X("V_H13", 100, "Blood") },
            ["CH_Fiend"] = new[] { X("V_H14", 100, "Hex"), X("V_H14", 100, "Blood"), X("V_H15", 35, "Blood", 6), X("V_H15", 40, "Ironmaw"), X("V_H14", 60, "Ironmaw"), X("V_H14", 100, "Thornwald") },   // V_H16 (Forest Guardian) out: lilac skin, no purple rule (2026-12-05),
            ["CH_Golem"] = new[] { X("V_H17", 100, "Blood"), X("V_H17", 100, "Hex"), X("V_H18", 150, "Ironmaw") },
            ["EmberCaptain"] = new[] { X("V_H19", 100, "Hex", 3), X("EmberCaptain", 100, "Blood") },
            ["AshWitch"] = new[] { X("V_H21", 100), X("V_H22", 25, "Hex", 4), X("V_H22", 1000, "Thornwald") },
            ["CinderWarden"] = new[] { X("V_Warden", 100) },
        };

        /// The Banner-bearer (kind id "oathbearer") is the Bone Captain kind with its own body (P-fix 2).
        const string BannerKey = "V_Banner";

        /// B.2/B.3 Lords: each name its own head, weapon and colourway; 2.4 m.
        static readonly Dictionary<string, string> lords = new()
        {
            ["Vael Marrowcrown"] = "Lord_Vael", ["Osric the Ossuary King"] = "Lord_Osric", ["Hrimgar the Pale Warden"] = "Lord_Hrimgar",
            ["Isolde Rimeheart"] = "Lord_Isolde", ["Ysolde of the Black Verdict"] = "Lord_Ysolde", ["Malachar Gravecant"] = "Lord_Malachar",
            ["Brand the Reeve"] = "Lord_Brand", ["Sanguis the Tithe-Taker"] = "Lord_Sanguis",
        };
        public static string LordModel(string name) => name != null && lords.TryGetValue(name, out var k) && Has(k) ? k : null;

        // Body height factors on top of the kind's scale (measured in the line-ups, Logs/variants).
        static readonly Dictionary<string, float> heights = new()
        {
            ["V_FS04"] = 0.92f,   // FantasySkeletons_04 2.01 m -> 1.85 m (P-fix 1)
            ["V_Banner"] = 0.80f, // banner-bearer body about 2.3 m, the standard's top about 3.0 m (P-fix 2)
            // Lords ~2.4 m each (owner yes); factors measured from the 2026-12-05 line-up (heads differ)
            ["Lord_Vael"] = 1.31f, ["Lord_Osric"] = 1.46f, ["Lord_Hrimgar"] = 1.20f, ["Lord_Isolde"] = 1.42f,
            ["Lord_Ysolde"] = 1.36f, ["Lord_Malachar"] = 1.19f, ["Lord_Brand"] = 1.20f, ["Lord_Sanguis"] = 1.18f,
            // measured line-up corrections (2026-12-05): armoured ~2.1 m, captains ~2.95 m, elites ~2.55 m
            ["SkeletonArcherP9"] = 0.80f, ["V_P11a"] = 0.93f, ["V_P11b"] = 0.93f, ["V_P16"] = 0.93f,
            ["V_H8"] = 0.83f, ["V_H9"] = 0.83f, ["V_H10"] = 0.84f, ["V_H19"] = 0.80f, ["V_H20"] = 0.875f, ["V_H21"] = 0.85f,
        };
        static readonly HashSet<string> risen = new() { "SkeletonSpecies_01", "V_P1", "V_P2", "V_P3", "V_P4", "V_P5", "V_P6", "FantasySkeletons_03", "V_FS04", "V_FS05" };

        /// Per-body scale factor; the Risen Soldier bodies get 0.94-1.06 at random (P-fix 1).
        public static float BodyScale(string key, int serial)
        {
            if (key == null) return 1f;
            float f = heights.TryGetValue(key, out var h) ? h : 1f;
            if (risen.Contains(key)) f *= 0.94f + 0.12f * Hash01(serial);
            return f;
        }
        static float Hash01(int n) { unchecked { uint x = (uint)n * 2654435761u; x ^= x >> 13; x *= 0x5bd1e995; x ^= x >> 15; return (x & 0xFFFF) / 65535f; } }

        /// Animation row for a body whose clips differ from its kind's (R36AnimRow ids).
        public static string Row(string key) => key switch
        {
            "V_P11a" or "V_P11b" or "V_H10" or "V_P16" or "V_H19" => "halberd",
            "V_Banner" => "banner_pole",
            "V_H7" => "hexer",
            "V_H2a" or "V_H2b" or "V_H2c" or "V_H3a" or "V_H3b" => "thrall_armed",
            "Lord_Vael" or "Lord_Osric" or "Lord_Hrimgar" or "Lord_Isolde" => "lord",
            "Lord_Ysolde" or "Lord_Malachar" => "lord_hex",
            "Lord_Brand" or "Lord_Sanguis" => "lord_blood",
            _ => null
        };
        /// Bodies that hold a pole in both hands (TwoHandGrip on the left hand).
        public static bool TwoHanded(string key) => key is "V_P11a" or "V_P11b" or "V_H10" or "V_P16" or "V_H19";
        /// Metres along the shaft from the right fist to the left (+ toward the butt, - toward the head).
        public static float GripGap(string key) => gripGap.TryGetValue(key ?? "", out var g) ? g : 0.42f;
        static readonly Dictionary<string, float> gripGap = new()
        {
            // measured 2026-12-05 in the polearm idle (Kevin CombatIdlePolearm01): the left hand leads, toward the head
            ["V_P11a"] = -0.45f, ["V_P11b"] = -0.45f, ["V_P16"] = -0.52f, ["V_H10"] = -0.39f, ["V_H19"] = -0.51f,
        };

        // ------------------------------------------------------------------ the field and the line

        static string sceneName; static string tag;
        static string Field(out string domain)
        {
            var s = SceneManager.GetActiveScene().name ?? "";
            if (s != sceneName)
            {
                sceneName = s;
                string f = s.StartsWith("Battle_") ? s.Substring(7) : s;
                tag = f switch
                {
                    "ColdHarrow" or "GallowsHeath" or "Blackfen" or "VesperAbbey" => "Bone",
                    "KeepTerrace" or "Rimewatch" or "RedwaterFord" or "RedwaterGate" => "Frost",
                    "PaleKeep" => "Keep",
                    "Cinderwick" or "ChainedRing" or "Thornwald" => "Hex",
                    "Scorchmoor" or "CinderSeat" or "Ironmaw" => "Blood",
                    _ => null
                };
            }
            domain = tag;
            return sceneName.StartsWith("Battle_") ? sceneName.Substring(7) : sceneName;
        }
        /// Force a field for editor previews (null = the active scene).
        public static string FieldOverride, DomainOverride; public static int LineOverride;
        static int Line() => LineOverride > 0 ? LineOverride : MarchRun.Active ? Mathf.Clamp(MarchRun.Stage + 1, 1, 9) : 9;

        static bool Has(string key) { var m = Library.GetModel(key); return m != null && m.prefab; }

        static readonly List<E> scratch = new();
        static string Base(EnemyKind kind) => kind == null || kind.models == null || kind.models.Length == 0 ? null : kind.models[0];

        /// Eligible bodies for this kind on this field and line (empty when the kind has no variant table).
        static List<E> Eligible(EnemyKind kind)
        {
            scratch.Clear();
            if (kind == null) return scratch;
            if (kind.id == "oathbearer") { if (Has(BannerKey)) scratch.Add(X(BannerKey, 1)); return scratch; }
            var b = Base(kind);
            if (b == null || !pools.TryGetValue(b, out var list)) return scratch;
            string field = Field(out var domain); if (FieldOverride != null) { field = FieldOverride; domain = DomainOverride; }
            int line = Line();
            // A field-specific entry set replaces its domain's set when it has one.
            bool own = false; foreach (var e in list) if (e.where == field) { own = true; break; }
            foreach (var e in list)
            {
                bool here = e.where == "*" || (own ? e.where == field : e.where == domain);
                if (!here || line < e.from || !Has(e.key)) continue;
                scratch.Add(e);
            }
            return scratch;
        }

        /// A body for one spawn, or null to keep the kind's own draw.
        public static string Pick(EnemyKind kind)
        {
            var list = Eligible(kind);
            if (list.Count == 0) return null;
            // Shield kinds come as a line of 4 (P10, H9): after one is drawn, the kind's next 3 draws are the same shield body,
            // and a shield body is drawn at a quarter of its weight so its share of the kind is unchanged.
            string b = Base(kind);
            if (b != null && line4.TryGetValue(b, out var pend) && pend.left > 0)
            {
                line4[b] = (pend.key, pend.left - 1);
                foreach (var e in list) if (e.key == pend.key) return pend.key;
            }
            float total = 0; foreach (var e in list) total += Shield(e.key) ? e.w / 4f : e.w;
            float r = Random.value * total;
            foreach (var e in list)
            {
                r -= Shield(e.key) ? e.w / 4f : e.w;
                if (r >= 0) continue;
                if (Shield(e.key) && b != null) line4[b] = (e.key, 3);
                return e.key;
            }
            return list[list.Count - 1].key;
        }
        static readonly Dictionary<string, (string key, int left)> line4 = new();
        static string lineKey; static Vector3 lineAt; static int lineIndex; static float lineTime;
        /// Horde.Spawn: places the 2nd-4th shield body of a line beside the first (1.1 m apart, square to its facing),
        /// when they spawn within 6 s of it; otherwise where the caller asked.
        public static void LineSlot(string key, ref Vector3 pos, Quaternion rot)
        {
            if (!Shield(key)) return;
            if (key == lineKey && lineIndex < 3 && Time.time - lineTime < 6f)
            {
                lineIndex++;
                int side = (lineIndex & 1) == 1 ? 1 : -1, step = (lineIndex + 1) / 2;
                var p = lineAt + rot * Vector3.right * (1.1f * side * step);
                pos = new Vector3(p.x, pos.y, p.z);
                return;
            }
            lineKey = key; lineAt = pos; lineIndex = 0; lineTime = Time.time;
        }
        public static bool Shield(string key) => key is "V_P10a" or "V_P10b" or "V_H9";

        /// The bodies Prewarm should build for this kind here (null: the kind's own list).
        public static string[] Keys(EnemyKind kind)
        {
            var list = Eligible(kind);
            if (list.Count == 0) return null;
            var keys = new List<string>(); foreach (var e in list) if (!keys.Contains(e.key)) keys.Add(e.key);
            return keys.ToArray();
        }

        /// Every variant body key (editor tools and proof renders).
        public static IEnumerable<string> AllKeys()
        {
            var seen = new HashSet<string>();
            foreach (var kv in pools) foreach (var e in kv.Value) if (seen.Add(e.key)) yield return e.key;
            if (seen.Add(BannerKey)) yield return BannerKey;
            foreach (var kv in lords) if (seen.Add(kv.Value)) yield return kv.Value;
        }
    }
}
