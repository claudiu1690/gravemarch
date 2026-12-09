using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravemarch.Core;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class R36AnimCheck
    {
        public static void Run() => GMCoreBuild.CheckR36Sources();
    }

    public static partial class GMCoreBuild
    {
        enum Take { Single, Loop, Death, Walk, Run, Sprint, Attack, Left, Foot, Join, Draw }
        const string Male = "Assets/Kevin Iglesias/Human Animations/Animations/Male/";
        const string Bow = "Assets/Synty/AnimationBowCombat/Animations/Sidekick/Neutral/";
        const string AuditPath = "docs/anim_r36_clips.txt";
        static readonly Dictionary<string, string> r36Paths = new();

        internal static void CheckR36Sources()
        {
            // Resolve today's baseline from the shipped library, then measure the new FBXs on a
            // transient Humanoid. This check can run BEFORE Generate, without touching its assets.
            var saved = AssetDatabase.LoadAssetAtPath<Library>(Root + "Resources/GMCoreLibrary.asset");
            var probe = Load(SK + "HumanSpecies/HumanSpecies_01/HumanSpecies_01.prefab");
            if (!saved || !probe)
            {
                File.WriteAllText(AuditPath, "MISSING baseline library or Humanoid measurement prefab\n");
                return;
            }
            var temp = ScriptableObject.CreateInstance<Library>();
            temp.clips.AddRange(saved.clips.Where(c => !c.key.StartsWith("r36_")));
            var body = Object.Instantiate(probe);
            try
            {
                var a = body.GetComponentInChildren<Animator>(); a.runtimeAnimatorController = null; a.applyRootMotion = false;
                RegisterR36(temp, a, false);
            }
            finally
            {
                foreach (var c in temp.clips)
                    if (c.clip && !AssetDatabase.Contains(c.clip)) Object.DestroyImmediate(c.clip);
                Object.DestroyImmediate(body); Object.DestroyImmediate(temp);
            }
        }

        static void RegisterR36(Library lib, Animator a, bool persist)
        {
            const string KI = Male, BOW = Bow;
            const string IDL = "Assets/Synty/AnimationIdles/Animations/Sidekick/Masculine/";
            const string BF = "Assets/Synty/AnimationBaseLocomotion/Animations/Sidekick/Feminine/";
            r36Paths.Clear();
            var audit = new StringBuilder("Round 36 enemy clip measurements (seconds, metres, playback multipliers)\n");
            void Add(string shortKey, string path, Take take)
            {
                string key = "r36_" + shortKey;
                r36Paths[key] = path;
                if (!File.Exists(path) || !FbxClip(path)) { audit.AppendLine($"MISSING {key} {path}"); return; }
                switch (take)
                {
                    case Take.Join:
                        string back = path.Replace("_Neut.fbx", "_ReturnToIdle_Neut.fbx");
                        if (!File.Exists(back)) { audit.AppendLine($"MISSING {key} return {back}"); return; }
                        Joined(lib, a, key, path, back, persist); break;
                    case Take.Attack: case Take.Left: case Take.Foot:
                        Attack(lib, a, key, path, take == Take.Left ? HumanBodyBones.LeftHand :
                            take == Take.Foot ? HumanBodyBones.RightFoot : HumanBodyBones.RightHand); break;
                    case Take.Draw:
                        var c = FbxClip(path);
                        lib.clips.Add(new Library.ClipEntry { key = key, clip = c, hit = .95f * c.length }); break;
                    case Take.Walk: case Take.Run: case Take.Sprint:
                        string rm = path.StartsWith(KI)
                            ? path.Substring(0, path.LastIndexOf('/') + 1) + "RootMotion/" + Path.GetFileNameWithoutExtension(path) + " [RM].fbx"
                            : path.Replace("_Femn.fbx", "_RM_Femn.fbx").Replace("_Masc.fbx", "_RM_Masc.fbx");
                        if (!File.Exists(rm)) audit.AppendLine($"MISSING root motion {key} {rm}");
                        Loco(lib, key, path, rm, take == Take.Walk ? 1.5f : take == Take.Run ? 3.8f : 5.6f, persist); break;
                    default:
                        Single(lib, a, key, path, take == Take.Loop, take == Take.Death, persist); break;
                }
            }

            Add("aggressive", IDL + "Posture/Stances/A_MOD_IDL_Posture_Aggressive_Loop_Masc.fbx", Take.Loop);
            Add("slumped", IDL + "Posture/Stances/A_MOD_IDL_Posture_Slumped_Loop_Masc.fbx", Take.Loop);
            Add("dramatic", IDL + "Posture/Stances/A_MOD_IDL_Posture_Dramatic_Loop_Masc.fbx", Take.Loop);
            Add("burden_walk", BL + "Locomotion/Crouch/A_MOD_BL_Crouch_FwdStrafeF_Masc.fbx", Take.Walk);
            Add("sprint_masc", BL + "Locomotion/Sprint/A_MOD_BL_Sprint_F_Masc.fbx", Take.Sprint);
            Add("walk_femn", BF + "Locomotion/Walk/A_MOD_BL_Walk_F_Femn.fbx", Take.Walk);
            Add("run_femn", BF + "Locomotion/Run/A_MOD_BL_Run_F_Femn.fbx", Take.Run);
            Add("prowl", KI + "Movement/Crouch/CrouchWalk/HumanM@Crouch01_Walk_Forward.fbx", Take.Walk);
            Add("leaping", SWD + "Attack/LightLeaping01/A_MOD_SWD_Attack_LightLeaping01_Neut.fbx", Take.Join);
            Add("combo_b", SWD + "Attack/LightCombo01/A_MOD_SWD_Attack_LightCombo01B_Neut.fbx", Take.Join);
            Add("heavy_b", SWD + "Attack/HeavyCombo01/A_MOD_SWD_Attack_HeavyCombo01B_Neut.fbx", Take.Join);
            Add("flourish", SWD + "Attack/HeavyFlourish01/A_MOD_SWD_Attack_HeavyFlourish01_Neut.fbx", Take.Join);
            Add("pommel", SWD + "Block/A_MOD_SWD_Parry_F_PommelStrike_Neut.fbx", Take.Attack);
            Add("menacing", SWD + "Idle/Menacing/A_MOD_SWD_Idle_Menacing01_Loop_Neut.fbx", Take.Loop);
            Add("energetic", SWD + "Idle/Fidgets/A_MOD_SWD_Idle_EnergeticStance01_Neut.fbx", Take.Loop);
            Add("hit_left", SWD + "Hit/HitReact/A_MOD_SWD_Hit_L_React_Neut.fbx", Take.Single);
            Add("hit_right", SWD + "Hit/HitReact/A_MOD_SWD_Hit_R_React_Neut.fbx", Take.Single);
            Add("stagger_back", SWD + "Hit/HitStagger/A_MOD_SWD_Hit_B_Stagger_Neut.fbx", Take.Single);
            Add("death_left", SWD + "Death/A_MOD_SWD_Death_L_Neut.fbx", Take.Death);
            Add("death_right", SWD + "Death/A_MOD_SWD_Death_R_Neut.fbx", Take.Death);
            Add("stun_enter", SWD + "Hit/Stun/A_MOD_SWD_Stun_Enter_Neut.fbx", Take.Single);
            Add("kneel_down", BOW + "Kneeling/Aim/A_MOD_BOW_BowDown_ToKneeling_Neut.fbx", Take.Single);
            Add("kneel_draw", BOW + "Kneeling/Aim/A_MOD_BOW_Kneeling_Aiming_ToDrawn_Neut.fbx", Take.Draw);
            Add("kneel_up", BOW + "Kneeling/Aim/A_MOD_BOW_Kneeling_ToBowDown_Neut.fbx", Take.Single);
            Add("kneel_shoot", BOW + "Kneeling/Shoot/A_MOD_BOW_Kneeling_Shoot_Reload_Neut.fbx", Take.Single);
            Add("cross", KI + "Combat/1H/HumanM@Attack1H03_R.fbx", Take.Attack);
            Add("overhead", KI + "Combat/1H/HumanM@Attack1H05_R.fbx", Take.Attack);
            Add("thrust", KI + "Combat/2H/HumanM@Attack2H01.fbx", Take.Attack);
            Add("chop", KI + "Combat/2H/HumanM@Attack2H02.fbx", Take.Attack);
            Add("sweep", KI + "Combat/1H/HumanM@Attack1H01_R.fbx", Take.Attack);
            Add("chop_1h", KI + "Combat/1H/HumanM@Attack1H04_R.fbx", Take.Attack);
            Add("backhand", KI + "Combat/1H/HumanM@Attack1H02_R.fbx", Take.Attack);
            Add("punch01_r", KI + "Combat/Unarmed/HumanM@AttackPunch01_R.fbx", Take.Attack);
            Add("punch01_l", KI + "Combat/Unarmed/HumanM@AttackPunch01_L.fbx", Take.Left);
            Add("punch03_r", KI + "Combat/Unarmed/HumanM@AttackPunch03_R.fbx", Take.Attack);
            Add("punch03_l", KI + "Combat/Unarmed/HumanM@AttackPunch03_L.fbx", Take.Left);
            Add("punch02_l", KI + "Combat/Unarmed/HumanM@AttackPunch02_L.fbx", Take.Left);
            Add("kick02", KI + "Combat/Unarmed/HumanM@AttackKick02_R.fbx", Take.Foot);
            Add("claws01", KI + "Combat/1H/HumanM@AttackDW01.fbx", Take.Attack);
            Add("claws02", KI + "Combat/1H/HumanM@AttackDW02.fbx", Take.Attack);
            Add("shield", KI + "Combat/Shield/HumanM@AttackShield01.fbx", Take.Left);
            Add("pound", KI + "Combat/Thrown/Rock/HumanM@ThrowBigRock01.fbx", Take.Attack);
            Add("throw", KI + "Combat/Thrown/Ball/HumanM@ThrowBall01_R.fbx", Take.Attack);
            Add("throw_hold", KI + "Combat/Thrown/Ball/HumanM@ThrowBall01_R - Hold.fbx", Take.Single);
            Add("direct", KI + "Combat/Spellcasting/MagicAttacks/Directional/HumanM@MagicAttackDirect1H01_R.fbx", Take.Attack);
            Add("direct_2h", KI + "Combat/Spellcasting/MagicAttacks/Directional/HumanM@MagicAttackDirect2H01.fbx", Take.Attack);
            Add("raise", KI + "Combat/Spellcasting/MagicAttacks/Call/HumanM@MagicAttackCall1H02_R.fbx", Take.Attack);
            Add("ground", KI + "Combat/Spellcasting/MagicAttacks/Ground/HumanM@MagicAttackGround01_R.fbx", Take.Attack);
            Add("call", KI + "Combat/Spellcasting/MagicAttacks/Call/HumanM@MagicAttackCall1H01_R.fbx", Take.Attack);
            Add("omni", KI + "Combat/Spellcasting/MagicAttacks/Omnidirectional/HumanM@MagicAttackOmni02.fbx", Take.Attack);
            Add("rune_cast", KI + "Combat/Spellcasting/MagicAttacks/Special/HumanM@SpecialMagicAttack01.fbx", Take.Attack);
            Add("crouch_idle", KI + "Movement/Crouch/HumanM@Crouch01_Idle.fbx", Take.Loop);
            Add("casting_idle", KI + "Combat/Spellcasting/HumanM@CastingIdle01.fbx", Take.Loop);
            Add("combat_idle", KI + "Combat/HumanM@CombatIdle01.fbx", Take.Loop);
            Add("plain_idle", KI + "Idles/HumanM@Idle01.fbx", Take.Loop);
            Add("military", KI + "Idles/HumanM@MilitaryIdle01.fbx", Take.Loop);
            Add("combat_damage01", KI + "Combat/HumanM@CombatDamage01.fbx", Take.Single);
            Add("combat_damage02", KI + "Combat/HumanM@CombatDamage02.fbx", Take.Single);
            Add("combat_death01", KI + "Combat/HumanM@CombatDeath01.fbx", Take.Death);
            Add("combat_death02", KI + "Combat/HumanM@CombatDeath02.fbx", Take.Death);
            Add("combat_death03", KI + "Combat/HumanM@CombatDeath03.fbx", Take.Death);
            Add("combat_death04", KI + "Combat/HumanM@CombatDeath04.fbx", Take.Death);
            Add("combat_death05", KI + "Combat/HumanM@CombatDeath05.fbx", Take.Death);
            Add("combat_death06", KI + "Combat/HumanM@CombatDeath06.fbx", Take.Death);
            Add("bow_damage01", KI + "Combat/Bow/HumanM@BowDamage01.fbx", Take.Single);
            Add("bow_damage02", KI + "Combat/Bow/HumanM@BowDamage02.fbx", Take.Single);
            Add("bow_death", KI + "Combat/Bow/HumanM@BowDeath01.fbx", Take.Death);
            Add("casting_dodge", KI + "Combat/Spellcasting/HumanM@CastingDodge01.fbx", Take.Single);
            Add("casting_damage01", KI + "Combat/Spellcasting/HumanM@CastingDamage01.fbx", Take.Single);
            Add("casting_damage02", KI + "Combat/Spellcasting/HumanM@CastingDamage02.fbx", Take.Single);
            Add("casting_death01", KI + "Combat/Spellcasting/HumanM@CastingDeath01.fbx", Take.Death);
            Add("casting_death02", KI + "Combat/Spellcasting/HumanM@CastingDeath02.fbx", Take.Death);
            Add("knockdown", KI + "Combat/HumanM@Knockdown01 - Fall.fbx", Take.Death);
            Add("damage01", KI + "Combat/HumanM@Damage01.fbx", Take.Single);
            Add("damage02", KI + "Combat/HumanM@Damage02.fbx", Take.Single);
            Add("damage03", KI + "Combat/HumanM@Damage03.fbx", Take.Single);
            Add("damage04", KI + "Combat/HumanM@Damage04.fbx", Take.Single);
            Add("death01", KI + "Combat/HumanM@Death01.fbx", Take.Death);
            Add("death03", KI + "Combat/HumanM@Death03.fbx", Take.Death);
            Add("death04", KI + "Combat/HumanM@Death04.fbx", Take.Death);
            Add("death05", KI + "Combat/HumanM@Death05.fbx", Take.Death);
            Add("parry_1h", KI + "Combat/1H/HumanM@Parry1H01_R - Hit.fbx", Take.Single);
            Add("parry_2h", KI + "Combat/2H/HumanM@Parry2H01 - Hit.fbx", Take.Single);
            Add("stun", KI + "Combat/HumanM@Stun01.fbx", Take.Single);
            Add("dodge", KI + "Combat/HumanM@Dodge01.fbx", Take.Single);
            Add("angry01", KI + "Social/Emotions/HumanM@Angry01.fbx", Take.Single);
            Add("angry02", KI + "Social/Emotions/HumanM@Angry02.fbx", Take.Single);
            // variants 2026-12-05: halberd guards / legionaries and the banner-bearer's pole (Kevin polearm set)
            Add("polearm_idle", KI + "Combat/Polearm/HumanM@CombatIdlePolearm01.fbx", Take.Loop);
            Add("polearm01", KI + "Combat/Polearm/HumanM@AttackPolearm01.fbx", Take.Attack);
            Add("polearm02", KI + "Combat/Polearm/HumanM@AttackPolearm02.fbx", Take.Attack);
            Add("polearm03", KI + "Combat/Polearm/HumanM@AttackPolearm03.fbx", Take.Attack);
            var clips = lib.clips.ToDictionary(c => c.key);
            Library.ClipEntry Lookup(string key) => key != null && clips.TryGetValue(key, out var c) ? c : null;
            string PathOf(string key)
            {
                if (key == null) return "-";
                if (r36Paths.TryGetValue(key, out var path)) return path;
                // Joined baseline keys point to generated .anims. Report the source FBX.
                string name = key switch {
                    "e_attack" => "LightCombo01/LightCombo01A", "e_heavy" => "HeavyCombo01/HeavyCombo01A",
                    "e_slam" => "HeavyCombo01/HeavyCombo01C", "e_cast" => "LightFencing01/LightFencing01", _ => null
                };
                if (name != null) return SWD + "Attack/" + name.Replace("/", "/A_MOD_SWD_Attack_") + "_Neut.fbx";
                var entry = Lookup(key);
                string asset = entry?.clip ? AssetDatabase.GetAssetPath(entry.clip) : "";
                if (asset.EndsWith(".fbx")) return asset;
                return key switch {
                    "e_hit" => SWD + "Hit/HitReact/A_MOD_SWD_Hit_F_React_Neut.fbx",
                    "e_stagger" => SWD + "Hit/HitStagger/A_MOD_SWD_Hit_F_Stagger_Neut.fbx",
                    "e_death_b" => SWD + "Death/A_MOD_SWD_Death_B_Neut.fbx",
                    "e_death_f" => SWD + "Death/A_MOD_SWD_Death_F_Neut.fbx",
                    "e_idle" => SWD + "Idle/Base/A_MOD_SWD_Idle_Base_Neut.fbx",
                    "e_rise" => SWD + "Hit/KnockDown/A_MOD_SWD_KnockDown_Exit_Neut.fbx",
                    "e_walk" => BL + "Locomotion/Walk/A_MOD_BL_Walk_F_Masc.fbx",
                    "e_run" => BL + "Locomotion/Run/A_MOD_BL_Run_F_Masc.fbx",
                    "b_idle" => Bow + "Standing/Idle/A_MOD_BOW_Stand_Idle_BowDown_Neut.fbx",
                    "b_shoot" => Bow + "Standing/Shoot/A_MOD_BOW_Stand_Shoot_Reload_Neut.fbx",
                    "k_idle" => Male + "Combat/1H/HumanM@CombatIdle1H01.fbx",
                    "l_idle" => Male + "Combat/2H/HumanM@CombatIdle2H01.fbx",
                    "k_walk" => Male + "Movement/Walk/HumanM@Walk01_Forward.fbx",
                    "k_run_F" => Male + "Movement/Run/HumanM@Run01_Forward.fbx",
                    "k_sprint_F" => Male + "Movement/Sprint/HumanM@Sprint01_Forward.fbx",
                    _ => asset
                };
            }

            foreach (var kind in R36AnimRow.Roster())
            {
                foreach (bool fallback in new[] { false, true })
                {
                    var set = new R36AnimSet(kind, kind.models[0], false, Lookup, fallback);
                    audit.AppendLine($"\n{set.id} ({kind.name}) {(fallback ? "fallback selection" : "primary selection")}, idle/walk/run rates {set.idleRate}/{set.walkRate}/{set.runRate}");
                    foreach (var slot in set.slots)
                    {
                        if (fallback && slot.fallback == null && slot.note == "primary") continue;
                        var old = Lookup(slot.old); var current = Lookup(slot.key);
                        string path = PathOf(slot.key);
                        audit.Append($"  {slot.state} -> {slot.key ?? "-"} -> {path} | {current?.clip?.length:0.000}s, natural {current?.naturalSpeed:0.00} m/s | {slot.note}");
                        if (slot.primary != slot.key) audit.Append($" (primary {slot.primary} at {PathOf(slot.primary)})");
                        if (!File.Exists(path) && slot.key != null) audit.Append(" MISSING source");
                        if (slot.tell > 0 && old?.clip && current?.clip)
                        {
                            bool prepared = set.prep != null && (slot.state == "kneel_draw" && slot.key != "b_draw" || set.id == "hurler" && slot.state == "attack");
                            float prep = prepared ? slot.tell * R36AnimSet.PreparationPart : 0;
                            float hit = R36AnimSet.Contact(current), oldHit = R36AnimSet.Contact(old);
                            R36AnimSet.Windup(hit, slot.tell - prep, out var offset, out var rate);
                            if (set.parry && slot.state == "attack")
                            {
                                float other = slot.tell == 1f ? .85f : 1f;
                                R36AnimSet.Windup(hit, other, out var otherOffset, out var otherRate);
                                audit.Append($" | alternate Warden tell {other:0.000}s -> {other:0.000}s, from {otherOffset:0.000}s at {otherRate:0.000}x");
                            }
                            audit.Append($" | {slot.old} {oldHit:0.000}s (frame {Mathf.RoundToInt(oldHit * old.clip.frameRate)}) -> {hit:0.000}s (frame {Mathf.RoundToInt(hit * current.clip.frameRate)}); prep {prep:0.000}s + wind-up from {offset:0.000}s at {rate:0.000}x; impact {slot.tell:0.000}s -> {slot.tell:0.000}s");
                        }
                        audit.AppendLine();
                    }
                    if (set.id == "regent" && !fallback)
                        for (int i = 1; i <= 6; i++)
                        {
                            string key = $"r36_combat_death{i:00}";
                            audit.AppendLine($"  preview death {i} -> {key} -> {PathOf(key)} {Lookup(key)?.clip?.length:0.000}s");
                        }
                }
            }
            File.WriteAllText(AuditPath, audit.ToString());
            report.Append(audit);
            Debug.Log("[R36Anim] wrote " + AuditPath);
        }

        // Everything below is baked once on the final equipped prefab, including the installed knight.
        static void R36GripSeats(Library lib)
        {
            foreach (var m in lib.models)
            {
                if (!m.prefab) continue;
                var probe = Object.Instantiate(m.prefab);
                try
                {
                    var rig = probe.GetComponentInChildren<Animator>(true);
                    if (!rig || !rig.isHuman) continue;
                    var parts = probe.GetComponentsInChildren<Transform>(true);
                    var weapon = parts.FirstOrDefault(t => t.name == "GM_Weapon");
                    var bow = parts.FirstOrDefault(t => t.name == "GM_Bow");
                    if (!weapon && !bow) continue;
                    m.hasGripSeat = weapon ? WeaponSegment(m, rig, weapon) : BowSegment(m, bow);
                    var surfaces = new List<Library.GripSurface>();
                    foreach (var skin in probe.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        if (!skin.enabled || !skin.sharedMesh || parts.Any(t =>
                            (t.name == "GM_Bow" || t.name == "GM_Weapon" || t.name.StartsWith("GM_Extra")) && skin.transform.IsChildOf(t))) continue;
                        foreach (bool left in new[] { false, true })
                        {
                            var hand = rig.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                            if (!hand) continue;
                            var surface = HandSurface(skin, hand, left, probe.transform);
                            if (surface != null) surfaces.Add(surface);
                        }
                    }
                    m.previewFist = surfaces.ToArray();
                    report.AppendLine($"  {m.key} grip proof: {(m.hasGripSeat ? "handle segment" : "MISSING handle")} {m.gripStart:F3} to {m.gripEnd:F3}; {surfaces.Count} posed hand patches");
                }
                finally { Object.DestroyImmediate(probe); }
            }
        }

        static Library.GripSurface HandSurface(SkinnedMeshRenderer skin, Transform hand, bool left, Transform root)
        {
            var mesh = skin.sharedMesh;
            var bones = skin.bones;
            var weights = mesh.boneWeights;
            if (weights.Length == 0 || bones.Length == 0) return null;
            var inHand = weights.Select(w => w.weight0 > 0 && bones[w.boneIndex0] &&
                (bones[w.boneIndex0] == hand || bones[w.boneIndex0].IsChildOf(hand))).ToArray();
            if (!inHand.Any(v => v)) return null;
            var tris = mesh.triangles;
            var faces = new List<int>();
            var indices = new Dictionary<int, int>();
            for (int i = 0; i < tris.Length; i += 3)
            {
                if (!inHand[tris[i]] || !inHand[tris[i+1]] || !inHand[tris[i+2]]) continue;
                for (int j = i; j < i + 3; j++)
                {
                    int original = tris[j];
                    if (!indices.TryGetValue(original, out int local))
                        indices.Add(original, local = indices.Count);
                    faces.Add(local);
                }
            }
            if (faces.Count == 0) return null;
            var patch = new Library.GripSurface {
                left = left, rendererPath = AnimationUtility.CalculateTransformPath(skin.transform, root),
                mesh = mesh, triangles = faces.ToArray(), vertices = new Vector3[indices.Count],
                influences = new int[4 * indices.Count], weights = new Vector4[indices.Count], bindposes = mesh.bindposes
            };
            var vertices = mesh.vertices;
            foreach (var pair in indices)
            {
                int i = pair.Value;
                var w = weights[pair.Key];
                patch.vertices[i] = vertices[pair.Key];
                patch.weights[i] = new Vector4(w.weight0, w.weight1, w.weight2, w.weight3);
                patch.influences[i*4] = w.boneIndex0; patch.influences[i*4+1] = w.boneIndex1;
                patch.influences[i*4+2] = w.boneIndex2; patch.influences[i*4+3] = w.boneIndex3;
            }
            return patch;
        }

        static bool WeaponSegment(Library.Model model, Animator rig, Transform weapon)
        {
            // A dressed R35 wrapper can be fully unpacked. Its entry in the original
            // equipment table still names the exact source used for the round 33 seat.
            var dress = Dressed.FirstOrDefault(d => d.key == model.key);
            var original = PrefabUtility.GetCorrespondingObjectFromOriginalSource(weapon.gameObject);
            string name = dress?.weapon != null ? Path.GetFileNameWithoutExtension(dress.weapon) :
                original ? original.name : weapon.GetComponentInChildren<MeshFilter>()?.sharedMesh?.name ?? "";
            model.staffGrip = name.Contains("_Staff");
            bool haft = model.staffGrip || new[] { "_Axe", "_Mace", "_Hammer", "_Cleaver", "_Club", "_PickAxe" }.Any(name.Contains);
            var points = new List<Vector3>();
            foreach (var mf in weapon.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var toWeapon = weapon.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                points.AddRange(mf.sharedMesh.vertices.Select(v => toWeapon.MultiplyPoint3x4(v)));
            }
            if (points.Count == 0) return false;
            Vector3 seat; Quaternion rotation;
            if (haft) SeatHaftedLong(rig, weapon.gameObject, model.staffGrip ? .4f : .22f, out seat, out rotation, out _);
            else SeatEnemySword(rig, weapon.gameObject, out seat, out rotation, out _);
            EnemyGrip(rig, out var palm, out _);
            var grip = model.weaponGripLocal = Quaternion.Inverse(rotation) * (palm - seat);
            var size = points.Aggregate(Vector3.negativeInfinity, Vector3.Max) - points.Aggregate(Vector3.positiveInfinity, Vector3.Min);
            Vector3 axis = !haft ? Vector3.up : LongAxis(size);
            float lo = points.Min(p => Vector3.Dot(p,axis)), hi = points.Max(p => Vector3.Dot(p,axis));
            float t = Vector3.Dot(grip,axis);
            float butt = Mathf.Abs(t-lo) < Mathf.Abs(t-hi) ? lo : hi;
            // SeatEnemySword places the grip 45% from crossguard to pommel.
            float end = (t - .45f * butt) / .55f;
            if (haft)
            {
                // From the seated shaft toward the head, stop at the first cross section
                // wider than the handle. Never accept the axe blade, mace head or staff finial.
                float tip = butt == lo ? hi : lo;
                float band = (hi-lo) * .04f;
                float shaftRadius = 0;
                foreach (var p in points)
                    if (Mathf.Abs(Vector3.Dot(p,axis)-t) <= band)
                        shaftRadius = Mathf.Max(shaftRadius,Vector3.ProjectOnPlane(p-grip,axis).magnitude);
                // Low-poly cylinders can have no vertices at the seat. Intersect the shaft
                // faces at that position to measure its physical width in that case.
                if (shaftRadius < .001f)
                    foreach (var mf in weapon.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (!mf.sharedMesh) continue;
                        var matrix = weapon.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                        var verts = mf.sharedMesh.vertices.Select(v => matrix.MultiplyPoint3x4(v)).ToArray();
                        foreach (var p in CrossSection(verts, mf.sharedMesh.triangles, axis, t))
                            shaftRadius = Mathf.Max(shaftRadius,Vector3.ProjectOnPlane(p-grip,axis).magnitude);
                    }
                float sign = Mathf.Sign(tip-butt);
                end = tip;
                foreach (var p in points)
                {
                    float along = Vector3.Dot(p,axis);
                    if (sign*(along-t) <= band || sign*(along-end) >= 0) continue;
                    if (Vector3.ProjectOnPlane(p-grip,axis).magnitude > Mathf.Max(.012f,1.85f*shaftRadius))
                        end = along;
                }
            }
            model.gripStart = grip + axis*(butt-t);
            model.gripEnd = grip + axis*(Mathf.Clamp(end,lo,hi)-t);
            return (model.gripStart-model.gripEnd).sqrMagnitude > 1e-8f;
        }

        static Vector3 LongAxis(Vector3 size) => size.x > size.y && size.x > size.z ? Vector3.right :
            size.y >= size.z ? Vector3.up : Vector3.forward;

        static IEnumerable<Vector3> CrossSection(Vector3[] points, int[] tris, Vector3 axis, float offset)
        {
            for (int i=0; i<tris.Length; i+=3)
                for (int j=0; j<3; j++)
                {
                    var a=points[tris[i+j]]; var b=points[tris[i+(j+1)%3]];
                    float da=Vector3.Dot(a,axis)-offset, db=Vector3.Dot(b,axis)-offset;
                    if (da*db <= 0 && Mathf.Abs(da-db)>1e-7f)
                        yield return Vector3.Lerp(a,b,da/(da-db));
                }
        }

        static bool BowSegment(Library.Model m, Transform bow)
        {
            // Sample the middle of the actual recurve stave. Optimised player rigs do not
            // have to expose the pack's U_arm_1/L_arm_1 joints.
            var marker = bow.Find(R35Looks.SeatGeometry);
            bool restoreInactive = marker && !marker.gameObject.activeSelf;
            var baked = new Mesh();
            try
            {
                // R35 merges the visible bow into the body skin. Sample the
                // duplicate only on this temporary grip probe.
                if (restoreInactive) marker.gameObject.SetActive(true);
                var skin = bow.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r =>
                    r.enabled && r.gameObject.activeInHierarchy && r.sharedMesh && !r.name.ToLowerInvariant().Contains("string"));
                Mesh mesh;
                Matrix4x4 toBow;
                if (skin)
                {
                    skin.BakeMesh(baked, true);
                    mesh = baked;
                    toBow = bow.worldToLocalMatrix * Matrix4x4.TRS(skin.transform.position,skin.transform.rotation,Vector3.one);
                }
                else
                {
                    var stave = bow.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f =>
                        f.sharedMesh && !f.name.ToLowerInvariant().Contains("string"));
                    if (!stave) return false;
                    mesh = stave.sharedMesh;
                    toBow = bow.worldToLocalMatrix * stave.transform.localToWorldMatrix;
                }
                var pts = mesh.vertices.Select(p => toBow.MultiplyPoint3x4(p)).ToArray();
                if (pts.Length == 0) return false;
                var size = pts.Aggregate(Vector3.negativeInfinity,Vector3.Max)-pts.Aggregate(Vector3.positiveInfinity,Vector3.Min);
                var axis = LongAxis(size);
                float lo=pts.Min(p=>Vector3.Dot(p,axis)), hi=pts.Max(p=>Vector3.Dot(p,axis));
                float mid = lo < 0 && hi > 0 ? 0 : (lo+hi)*.5f;
                float half = (hi-lo)*.045f;
                var tris=mesh.triangles;
                bool Centre(float t, out Vector3 centre)
                {
                    var ring=CrossSection(pts,tris,axis,t).ToArray();
                    centre=ring.Length==0 ? Vector3.zero :
                        (ring.Aggregate(Vector3.positiveInfinity,Vector3.Min)+ring.Aggregate(Vector3.negativeInfinity,Vector3.Max))*.5f;
                    return ring.Length>0;
                }
                return Centre(mid-half,out m.gripStart) && Centre(mid+half,out m.gripEnd);
            }
            finally
            {
                if (restoreInactive) marker.gameObject.SetActive(false);
                Object.DestroyImmediate(baked);
            }
        }
    }
}
