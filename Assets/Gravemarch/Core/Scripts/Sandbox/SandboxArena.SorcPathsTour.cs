#if GM_SANDBOX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        const string SorcPathsTourFlag = "-sorcpathstour";
        const int TourWidth = 1600, TourHeight = 900;
        static readonly (float seconds, string stamp)[] TourFrames =
        {
            (.15f, "0.15"), (.25f, "0.25"), (.6f, "0.6"), (1.2f, "1.2"), (2.5f, "2.5")
        };

        static readonly (float seconds, string stamp)[] TourHitFrames =
        {
            (.05f, "0.05"), (.20f, "0.20"), (.80f, "0.80")
        };

        static string TourImpactKey(string spell, ForkSide side) => (spell, side) switch
        {
            ("bolt", ForkSide.A) => "bolt.a.split",
            ("bolt", ForkSide.B) => "bolt.b.end",
            ("bolt", _) => "bolt.hit",
            ("hoarfrost", ForkSide.A) => "hoarfrost.a.whirl",
            ("hoarfrost", _) => "hoarfrost.flash",
            ("glacierheart", ForkSide.A) => "glacierheart.a.star",
            ("glacierheart", ForkSide.B) => "glacierheart.b.flash",
            ("glacierheart", _) => "glacierheart.burst",
            ("witchmark", ForkSide.A) => "witchmark.a.flash",
            ("witchmark", ForkSide.B) => "witchmark.b.flash",
            ("witchmark", _) => "witchmark.base.star",
            ("witchfall", ForkSide.A) => "witchfall.a.sandbox.strike",
            ("witchfall", ForkSide.B) => "witchfall.b.sandbox.burst",
            ("witchfall", _) => "witchfall.strike",
            ("redtide", ForkSide.A) => "redtide.a.flash",
            ("redtide", ForkSide.B) => "redtide.b.crash",
            ("redtide", _) => "redtide.drops",
            ("bloodstones", ForkSide.A) => "bloodstones.a.whirl",
            ("bloodstones", ForkSide.B) => "bloodstones.b.star",
            ("bloodstones", _) => "bloodstones.base.splash",
            ("spikes", ForkSide.B) => "spikes.sandbox.wave",
            ("spikes", _) => "spikes.sandbox.dust",
            ("charnelskull", ForkSide.A) => "charnelskull.a.laugh",
            ("charnelskull", ForkSide.B) => "charnelskull.b.flame",
            _ => "charnelskull.break"
        };

        static (string key, float delay) TourFlight(string spell, ForkSide side) => (spell, side) switch
        {
            ("bolt", ForkSide.A) => ("bolt.a.dart.midflight", 0f),
            ("bolt", ForkSide.B) => ("bolt.b.orb.midflight", 0f),
            ("bolt", _) => ("bolt.comet.midflight", 0f),
            ("glacierheart", ForkSide.B) => ("glacierheart.orb", .24f),
            ("glacierheart", _) => ("glacierheart.orb", .60f),
            ("witchmark", _) => ("witchmark.base.wisp", .12f),
            ("bloodstones", ForkSide.B) => ("bloodstones.b.flight", .16f),
            ("bloodstones", _) => ("bloodstones.gem", .25f),
            ("charnelskull", _) => ("charnelskull.trail", .20f),
            _ => (null, 0f)
        };

        void StartSorcPathsTour(string[] args)
        {
            int flag = Array.FindIndex(args, arg => arg.Equals(SorcPathsTourFlag, StringComparison.OrdinalIgnoreCase));
            if (flag + 1 >= args.Length || string.IsNullOrWhiteSpace(args[flag + 1]) ||
                args[flag + 1].StartsWith("-", StringComparison.Ordinal) || Application.isBatchMode)
            {
                Debug.LogError("[Tour] FAIL Supply an output directory and run a graphical player.");
                Application.Quit(1);
                return;
            }

            Application.runInBackground = true;
            // The battle owns the tour so the arena can stop its spell coroutines between states.
            battle.StartCoroutine(FinishSorcPathsTour(args[flag + 1]));
        }

        IEnumerator FinishSorcPathsTour(string folder)
        {
            int priorCaptureRate = Time.captureFramerate;
            int states = 0, failures = 0;
            Time.captureFramerate = 60;
            try
            {
                yield return RunTrial(Tour(), error =>
                {
                    failures++;
                    Debug.LogException(error);
                });
            }
            finally { Time.captureFramerate = priorCaptureRate; }

            if (failures == 0) Debug.Log($"[Tour] done {states}");
            else Debug.LogError($"[Tour] FAIL {failures} failure(s) across {states} recorded state(s)");
            Application.Quit(failures == 0 ? 0 : 1);

            IEnumerator Tour()
            {
                folder = Path.GetFullPath(folder);
                Directory.CreateDirectory(folder);
                using var report = new StreamWriter(Path.Combine(folder, "tour.tsv")) { AutoFlush = true };
                report.WriteLine("spell\tstate\tcards_taken\tcasts_made\tdamage_dealt\tfoes_hit\tfoes_killed\t" +
                    "exceptions\tmissing_fx_warnings\tfirst_cast_emphasis\tstaff_prefab\tstaff_flame_parented_alive\tstaged_foes\tpeak_sorcerer_particles\timpact_frames\tbloodstone_materials\tbolt_arcs\tbloodstone_pixels\tskull_widths_m\twitchfall_runes");
                yield return SorcResolution(TourWidth, TourHeight);

                if (!Caster || !CameraRig.I || !CameraRig.I.cam || !Horde.I || !Horde.I.isActiveAndEnabled)
                    throw new InvalidOperationException("The Sorcerer, game camera and horde must be active.");
                Hero.ClipInvulnerable = true;
                var start = Origin;
                var forward = CameraRig.I.Forward;
                using var fx = new AutoPilot.TourMissingEffects();
                var empty = new TourState();
                ClearTourState(start, empty);
                yield return new WaitForSeconds(.5f);
                VerifyTourClear("before the first spell", empty);
                if (empty.Errors.Count > 0) failures++;
                foreach (string id in PathSpellIds)
                {
                    using var sheet = new TourComparison(TourFlight(id, ForkSide.None).key != null);
                    var fork = Forks.Get(id);
                    foreach (var side in new[] { ForkSide.None, ForkSide.A, ForkSide.B })
                    {
                        var result = new TourState();
                        fx.Keys.Clear();
                        string name = side == ForkSide.None ? "Base" : "Path" + side;
                        string stem = $"{states + 1:00}_{id}_{name}";
                        var path = side == ForkSide.A ? fork?.a : fork?.b;
                        string sideName = side == ForkSide.None ? "Base" : $"{path?.name ?? name} (all cards)";
                        sheet.Labels[(int)side] = $"{byId[id].name} · {sideName}";
                        yield return RunTrial(PlayTourState(id, side, folder, stem, start, forward, result, fx.Keys, sheet),
                            error => result.Errors.Add(error.ToString()));
                        ClearTourState(start, result);
                        yield return new WaitForSeconds(.5f);
                        VerifyTourClear($"after {id} {name}", result);

                        if (result.Errors.Count > 0) failures++;
                        report.WriteLine(FormattableString.Invariant(
                            $"{id}\t{name}\t{result.Cards}\t{result.Casts}\t{result.Damage:F2}\t{result.Hit.Count}\t{result.Killed}\t{TourCell(result.Errors)}\t{TourCell(fx.Keys)}\t{TourYesNo(result.Emphasis)}\t{result.Staff}\t{TourYesNo(result.Flame)}\t{result.Foes}\t{result.PeakParticles}\t{result.HitFrames}\t{TourCell(result.GemMaterials)}\t{TourCell(result.BoltArcs)}\t{TourCell(result.GemPixels)}\t{TourCell(result.SkullWidths)}\t{result.WitchfallRunes}"));
                        states++;
                    }
                    try { sheet.Write(Path.Combine(folder, $"cmp_{id}.png")); }
                    catch (Exception error)
                    {
                        failures++;
                        Debug.LogError($"[Tour] FAIL {id} comparison: {error}");
                    }
                }
            }
        }

        sealed class TourState
        {
            internal string Cards = "", Staff = "";
            internal int Casts, Killed, Foes, PeakParticles, HitFrames, WitchfallRunes;
            internal float Damage;
            internal bool Emphasis, Flame;
            internal readonly List<string> Errors = new();
            internal readonly List<string> GemMaterials = new();
            internal readonly List<string> GemPixels = new();
            internal readonly List<string> SkullWidths = new();
            internal readonly List<string> BoltArcs = new();
            internal readonly HashSet<int> Hit = new();
            internal readonly Dictionary<GameObject, string> Effects = new();
        }

        static string TourYesNo(bool enabled) => enabled ? "yes" : "no";
        static string TourCell(IEnumerable<string> messages) =>
            string.Join(" | ", messages).Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');

        IEnumerator PlayTourState(string id, ForkSide side, string folder, string stem, Vector3 start, Vector3 forward,
            TourState result, SortedSet<string> missingFx, TourComparison sheet)
        {
            var hero = Caster;
            result.Staff = SorcererCatalogue.Current.looks[hero.body.StaffLook].sword.name;
            result.Flame = hero.body.TourStaffFlameAlive;

            var owned = byId[id].skill;
            double releasedAt = 0, impactAt = -1, flightAt = -1;
            string impactKey = TourImpactKey(id, side);
            var (flightKey, flightDelay) = TourFlight(id, side);
            var impactCentre = Vector3.zero;
            GameObject flight = null;
            GameObject witchfallRune = null;
            bool flightCaptured = flightKey == null;
            bool eliteRingSeen = false;
            bool takeEarlyBolt = (id, side) == ("bolt", ForkSide.A);
            int releaseFrame = 0;
            int comparisonCast = (id, side) == ("bolt", ForkSide.B) ? 3 : 1;
            var foes = new List<(Enemy foe, int serial, float hp)>();
            var endOfFrame = new WaitForEndOfFrame();

            void Released(string skill)
            {
                if (skill != id)
                {
                    result.Errors.Add($"Unexpected cast of {skill} during {id}.");
                    return;
                }
                releasedAt = Time.timeAsDouble;
                result.Casts++;
            }
            void FirstCast(OwnedSkill skill) { if (skill == owned) result.Emphasis = true; }
            void Played(string key, GameObject effect)
            {
                if (effect && effect != hero.gameObject) result.Effects.TryAdd(effect, key);
                if (key == "bloodstones.gem" && effect)
                    ReadTourGemMaterial(effect, side, result);
                if (key == "witchfall.base.mark")
                {
                    result.WitchfallRunes++;
                    witchfallRune = effect;
                }
                if (key is "charnelskull.skull" or "charnelskull.b.skull" && effect)
                    ReadTourSkullWidth(key, effect, result);
                bool selectedCast = takeEarlyBolt || result.Casts == comparisonCast;
                if (key == flightKey && flightAt < 0 && selectedCast && effect)
                {
                    flightAt = Time.timeAsDouble;
                    flight = effect;
                }
                if (key == impactKey && impactAt < 0 && selectedCast && effect)
                {
                    impactAt = Time.timeAsDouble;
                    impactCentre = effect.transform.position;
                }
            }
            void ArcMeasured(string arc)
            {
                string entry = $"flight={result.BoltArcs.Count + 1} {arc}";
                result.BoltArcs.Add(entry);
                Debug.Log($"[Tour] bolt {side} {entry}");
            }
            void SampleHits(Vector3 at, float amount, bool critical)
            {
                for (int i = 0; i < foes.Count; i++)
                {
                    var (foe, serial, hp) = foes[i];
                    if (!foe || foe.serial != serial || foe.hp == hp) continue;
                    if (foe.hp < hp) result.Hit.Add(serial);
                    foes[i] = (foe, serial, foe.hp);
                }
            }
            void Logged(string message, string stack, LogType type)
            {
                const string missing = "[SorcFx] Missing ";
                if (message.StartsWith(missing, StringComparison.Ordinal) && !message.StartsWith(missing + "cast ", StringComparison.Ordinal))
                    missingFx.Add(message.Substring(missing.Length));
                else if (type is LogType.Exception or LogType.Error or LogType.Assert)
                    result.Errors.Add(message + " " + stack);
            }

            GameEvents.SkillFired += Released;
            GameEvents.DamageNumber += SampleHits;
            Forks.FirstCastLit += FirstCast;
            SorcererFx.Played += Played;
            BoltFlightMeasured += ArcMeasured;
            Application.logMessageReceived += Logged;
            try
            {
                foreach (var row in rows)
                {
                    Forks.TakeSide(row.skill, ForkSide.None);
                    row.skill.side.Clear();
                    row.skill.forkFlashPlayed = row.skill.forkCuePlayed = false;
                    row.skill.Relevel();
                }
                if (side != ForkSide.None)
                {
                    var fork = Forks.Get(id);
                    var path = side == ForkSide.A ? fork?.a : fork?.b;
                    if (path == null) throw new InvalidOperationException($"Missing {id} Path {side}.");
                    var cards = path.cards.Select(card => card.id).ToList();
                    if (path.last != null) cards.Add(path.last.id);
                    Forks.DebugTake(Battle.Build, id, side, cards.ToArray());
                    owned.Relevel();
                    result.Cards = string.Join(",", cards.Where(owned.side.Contains));
                    if (Forks.Side(owned) != side || !cards.All(owned.side.Contains))
                        throw new InvalidOperationException($"Could not equip every {id} Path {side} card.");
                }

                hero.intent.Clear();
                hero.Hp = hero.HpMax * (side == ForkSide.A && id is ("bloodstones" or "redtide") ? .35f : 1f);
                PlaceProofHero(start);
                var pack = battle.StageSorcPathsTourPack(id, side, forward);
                result.Foes = pack.Count;
                Vector3 packCentre = Vector3.zero;
                foreach (var foe in pack) packCentre += foe.Pos;
                // Use the staged positions so kills and knockback cannot shift the framing.
                Vector3 cropCentre = Vector3.Lerp(start, packCentre / pack.Count, .5f) + Vector3.up * .9f;
                bool lowLife = (id, side) is ("bolt", ForkSide.A) or ("witchmark", ForkSide.B)
                    or ("witchfall", ForkSide.B) or ("bloodstones", ForkSide.B) or ("charnelskull", ForkSide.B);
                bool curseElite = (id, side) is ("witchmark", ForkSide.A) or ("witchfall", ForkSide.B);
                foreach (var foe in pack)
                {
                    if (lowLife) foe.hp = foe.maxHp * .3f;
                    if (curseElite && foe.kind.elite)
                    {
                        // Black Sky needs the cursed damage branch, with no Witchmark ground effect.
                        if (id == "witchfall") foe.curseUntil = Time.time + 5f;
                        else foe.ApplyCurse(5f);
                    }
                    foes.Add((foe, foe.serial, foe.hp));
                }

                int count = id == "bolt" ? 3 : 1;
                for (int i = 0; i < count; i++)
                {
                    double deadline = Time.timeAsDouble + 5;
                    while ((hero.state != Hero.State.Free || casting || id == "bolt" && owned.cd > 0f) &&
                        Time.timeAsDouble < deadline)
                    {
                        yield return endOfFrame;
                        CaptureFrames(cropCentre);
                    }
                    // Same CastSpell entry point as DriveSorcerer (LMB) and the numbered spell keys (1–8).
                    if ((id == "bolt" && owned.cd > 0f) || !CastSpell(owned))
                        throw new InvalidOperationException($"Cast {i + 1} was rejected.");
                    deadline = Time.timeAsDouble + 5;
                    while (result.Casts <= i && Time.timeAsDouble < deadline)
                    {
                        yield return endOfFrame;
                        CaptureFrames(cropCentre);
                    }
                    if (result.Casts <= i) throw new InvalidOperationException($"Cast {i + 1} never released.");
                }

                double frameDeadline = releasedAt + 8f;
                while ((releaseFrame < TourFrames.Length || !flightCaptured || result.HitFrames < TourHitFrames.Length) &&
                    Time.timeAsDouble < frameDeadline)
                {
                    yield return endOfFrame;
                    if ((id, side) == ("hoarfrost", ForkSide.B))
                        hero.intent.move = Time.timeAsDouble < releasedAt + .65 ? hero.transform.forward : Vector3.zero;
                    CaptureFrames(cropCentre);
                }
                int cap = side == ForkSide.None ? 300 : 450;
                if ((id, side) is ("witchmark", ForkSide.B) or ("witchfall", ForkSide.A or ForkSide.B)) cap = 449;
                if (result.PeakParticles > cap)
                    result.Errors.Add($"{result.PeakParticles} Sorcerer particles exceeded the {cap} cap.");
                if (id == "bloodstones")
                {
                    if (result.GemPixels.Count == 0) result.Errors.Add("No orbiting Bloodstones were sampled.");
                    if (result.HitFrames != TourHitFrames.Length) result.Errors.Add("Missing Bloodstones impact frames.");
                }
                int expectedRunes = (id, side) == ("witchfall", ForkSide.None) ? 1 : 0;
                if (result.WitchfallRunes != expectedRunes)
                    result.Errors.Add($"Expected {expectedRunes} Witchfall runes, saw {result.WitchfallRunes}.");
                if (id == "charnelskull" && result.SkullWidths.Count != (side == ForkSide.B ? 2 : 1))
                    result.Errors.Add("Missing Charnel Skull shell measurement.");
                // The elite rank ring is the enemy's own marker (kept in the real game), not a Sorcerer effect.
            }
            finally
            {
                GameEvents.SkillFired -= Released;
                GameEvents.DamageNumber -= SampleHits;
                Forks.FirstCastLit -= FirstCast;
                result.Damage = battle.ForkAuditionDamage;
                result.Killed = foes.Count(entry => entry.foe && entry.foe.serial == entry.serial && !entry.foe.Alive);
                Application.logMessageReceived -= Logged;
                SorcererFx.Played -= Played;
                BoltFlightMeasured -= ArcMeasured;
            }

            void CaptureFrames(Vector3 cropCentre)
            {
                double now = Time.timeAsDouble + .0001;
                eliteRingSeen |= FxPool.LiveFrom(0).Any(effect => effect.key == "rank_ring_elite");
                result.PeakParticles = Mathf.Max(result.PeakParticles, SorcererFx.CountPathParticles());
                if (result.Casts >= comparisonCast && releaseFrame < TourFrames.Length &&
                    now >= releasedAt + TourFrames[releaseFrame].seconds)
                {
                    var stamp = TourFrames[releaseFrame++].stamp;
                    if (stamp == "2.5" && witchfallRune)
                        result.Errors.Add("The Witchfall rune outlived its cast.");
                    int row = stamp == "0.15" ? 0 : flightKey != null ? -1 : stamp == "0.6" ? 1 : stamp == "1.2" ? 2 : -1;
                    WriteFrame(stamp, row, cropCentre);
                }
                if (!flightCaptured && flightAt >= 0 && now >= flightAt + flightDelay)
                {
                    var centre = flight ? Vector3.Lerp(cropCentre, flight.transform.position, .65f) : cropCentre;
                    WriteFrame("flight", 1, centre);
                    flightCaptured = true;
                }
                if (impactAt < 0 || result.HitFrames >= TourHitFrames.Length ||
                    now < impactAt + TourHitFrames[result.HitFrames].seconds) return;
                int index = result.HitFrames++;
                var impactStamp = TourHitFrames[index].stamp;
                var hitCentre = flightKey == null ? cropCentre : impactCentre;
                WriteFrame("hit_" + impactStamp, flightKey != null && index < 2 ? index + 2 : -1, hitCentre);
            }

            void WriteFrame(string stamp, int row, Vector3 centre)
            {
                WriteTourFrame(Path.Combine(folder, stem + "_" + stamp + ".png"), sheet, (int)side, row, centre,
                    id == "bloodstones" ? frame => ReadTourGemPixels(stamp, frame, result) : null);
            }
        }

        void ReadTourGemPixels(string stamp, Texture2D frame, TourState result)
        {
            foreach (var gem in TourOrbitingGems())
            foreach (var renderer in gem.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.enabled) continue;
                var point = CameraRig.I.cam.WorldToScreenPoint(renderer.bounds.center);
                int x = Mathf.FloorToInt(point.x), y = Mathf.FloorToInt(point.y);
                if (point.z <= 0f || x < 1 || y < 1 || x >= frame.width - 1 || y >= frame.height - 1) continue;
                var pixels = frame.GetPixels(x - 1, y - 1, 3, 3);
                var color = Color.clear;
                foreach (var pixel in pixels) color += pixel;
                color /= pixels.Length;
                Color.RGBToHSV(color, out float hue, out float saturation, out float value);
                hue *= 360f;
                string entry = FormattableString.Invariant(
                    $"{stamp} instance={gem.GetEntityId()} xy=({x},{y}) #{ColorUtility.ToHtmlStringRGB(color)} hsv=({hue:F1},{saturation:F2},{value:F2})");
                result.GemPixels.Add(entry);
                // Pink/magenta fails; a grey sample is usually a skeleton passing in front of the gem, so it is only logged.
                if (hue >= 280f && hue <= 345f && saturation > .25f)
                    result.Errors.Add("Magenta Bloodstone sample " + entry);
            }
        }

        static void ReadTourSkullWidth(string key, GameObject skull, TourState result)
        {
            var shell = skull.GetComponentInChildren<MeshFilter>();
            if (!shell || !shell.sharedMesh) return;
            float width = shell.sharedMesh.bounds.size.x * Mathf.Abs(shell.transform.lossyScale.x);
            string entry = FormattableString.Invariant($"{key}={width:F3}");
            result.SkullWidths.Add(entry);
            if (Mathf.Abs(width - SorcererProps.SkullWidth) > .01f)
                result.Errors.Add("Unexpected Charnel Skull width " + entry);
        }

        static void ReadTourGemMaterial(GameObject gem, ForkSide side, TourState result)
        {
            var block = new MaterialPropertyBlock();
            foreach (var renderer in gem.GetComponentsInChildren<MeshRenderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var material = materials[i];
                    if (!material) continue;
                    block.Clear();
                    renderer.GetPropertyBlock(block, i);
                    if (block.isEmpty) renderer.GetPropertyBlock(block);
                    string color = string.Join(",", SorcererFx.PathColorProperties.Append("_Emission_Color").Where(material.HasColor)
                        .Select(p => p + "=#" + ColorUtility.ToHtmlStringRGBA(block.HasColor(p) ? block.GetColor(p) : material.GetColor(p))));
                    var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    var size = Vector3.Scale(mesh.bounds.size, renderer.transform.lossyScale);
                    string entry = FormattableString.Invariant(
                        $"instance={gem.GetEntityId()} renderer={renderer.name} material={material.name} shader={material.shader.name} colour={color} max_m={Mathf.Max(size.x, size.y, size.z):F2}");
                    result.GemMaterials.Add(entry);
                    Debug.Log($"[Tour] bloodstones {side} {entry}");
                }
            }
        }

        void ClearTourState(Vector3 start, TourState result)
        {
            Caster.intent.Clear();
            ResetSorcPathsTourCast();
            foreach (var effect in result.Effects.Keys)
                if (effect) Destroy(effect);
            battle.ClearSorcPathsTourPack();
            // Clears delayed actions, zones and missiles, then returns all live FxPool entries.
            battle.ResetForkAudition();
            foreach (var row in rows) row.skill.cd = row.skill.lastCdTotal = 0f;
            PlaceProofHero(start);
        }

        void VerifyTourClear(string transition, TourState result)
        {
            var remaining = result.Effects.Where(pair => pair.Key).Select(pair => pair.Value).Distinct().ToList();
            if (stonesActive) remaining.Add("Bloodstones orbit");
            if (Enemy.All.Any(foe => foe && foe.gameObject.activeInHierarchy)) remaining.Add("foes");
            if (FxPool.LiveCount != 0)
                remaining.AddRange(FxPool.LiveFrom(0).Select(effect => "pool/" + effect.key).Distinct());
            if (remaining.Count == 0) return;
            string message = $"[Tour] FAIL lingering objects {transition}: {string.Join(", ", remaining)}";
            result.Errors.Add(message);
            Debug.LogError(message);
        }

        static void WriteTourFrame(string path, TourComparison sheet, int column, int row, Vector3 cropCentre,
            Action<Texture2D> inspect)
        {
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                if (!frame || frame.width != TourWidth || frame.height != TourHeight)
                    throw new IOException("The rendered frame is not 1600x900.");
                inspect?.Invoke(frame);
                File.WriteAllBytes(path, frame.EncodeToPNG());
                if (row >= 0)
                    sheet.Add(frame, column, row, CameraRig.I.cam.WorldToScreenPoint(cropCentre));
            }
            finally { if (frame) Destroy(frame); }
        }

        sealed class TourComparison : IDisposable
        {
            const int Width = 900, Height = 540, Caption = 36, FontSize = 24;
            readonly Texture2D sheet;
            readonly bool[,] captured;
            readonly string[] rowLabels;
            internal readonly string[] Labels = new string[3];

            internal TourComparison(bool projectile)
            {
                rowLabels = projectile ? new[] { "Release +0.15 s", "Flight / wake", "Impact +0.05 s", "Impact +0.20 s" } :
                    new[] { "Release +0.15 s", "Release +0.60 s", "Release +1.20 s" };
                sheet = new Texture2D(3 * Width, rowLabels.Length * (Height + Caption), TextureFormat.RGBA32, false);
                captured = new bool[rowLabels.Length, 3];
            }

            int RowBottom(int row) => (rowLabels.Length - 1 - row) * (Height + Caption);

            internal void Add(Texture2D frame, int column, int row, Vector3 centre)
            {
                int x = Mathf.Clamp(Mathf.RoundToInt(centre.x - Width / 2f), 0, frame.width - Width);
                int y = Mathf.Clamp(Mathf.RoundToInt(centre.y - Height / 2f), 0, frame.height - Height);
                sheet.SetPixels(column * Width, RowBottom(row), Width, Height, frame.GetPixels(x, y, Width, Height));
                captured[row, column] = true;
            }

            internal void Write(string path)
            {
                for (int row = 0; row < rowLabels.Length; row++)
                    for (int column = 0; column < 3; column++)
                        if (!captured[row, column])
                        {
                            // Leave the cell dark so the rest of the sheet can still be reviewed.
                            Debug.LogWarning($"[Tour] missing comparison frame for column {column + 1}, row {row + 1}");
                            var dark = new Color[Width * Height];
                            for (int i = 0; i < dark.Length; i++) dark[i] = new Color(.08f, .08f, .08f, 1f);
                            sheet.SetPixels(column * Width, RowBottom(row), Width, Height, dark);
                        }

                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                font.RequestCharactersInTexture(string.Concat(Labels) + string.Concat(rowLabels) + " | ", FontSize);
                var atlas = font.material.mainTexture;
                var readback = new Texture2D(atlas.width, atlas.height, TextureFormat.RGBA32, false);
                var tile = RenderTexture.GetTemporary(atlas.width, atlas.height, 0, RenderTextureFormat.ARGB32);
                var previous = RenderTexture.active;
                try
                {
                    Graphics.Blit(atlas, tile);
                    RenderTexture.active = tile;
                    readback.ReadPixels(new Rect(0, 0, atlas.width, atlas.height), 0, 0, false);
                    for (int row = 0; row < rowLabels.Length; row++)
                        for (int column = 0; column < 3; column++)
                        {
                            var caption = RenderCaption(Labels[column] + " | " + rowLabels[row], font, readback);
                            sheet.SetPixels32(column * Width, RowBottom(row) + Height, Width, Caption, caption);
                        }
                    File.WriteAllBytes(path, sheet.EncodeToPNG());
                }
                finally
                {
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(tile);
                    Destroy(readback);
                }
            }

            static Color32[] RenderCaption(string labelText, Font font, Texture2D atlas)
            {
                var background = new Color32(22, 21, 24, 255);
                var foreground = new Color32(242, 239, 233, 255);
                var pixels = new Color32[Width * Caption];
                Array.Fill(pixels, background);
                int pen = 12;
                const int baseline = 10;
                foreach (char character in labelText)
                {
                    if (!font.GetCharacterInfo(character, out var glyph, FontSize))
                        throw new IOException($"Missing caption glyph '{character}'.");
                    for (int y = 0; y < glyph.glyphHeight; y++)
                    {
                        float v = (y + .5f) / glyph.glyphHeight;
                        Vector2 left = Vector2.Lerp(glyph.uvBottomLeft, glyph.uvTopLeft, v);
                        Vector2 right = Vector2.Lerp(glyph.uvBottomRight, glyph.uvTopRight, v);
                        int py = baseline + glyph.minY + y;
                        if (py < 0 || py >= Caption) continue;
                        for (int x = 0; x < glyph.glyphWidth; x++)
                        {
                            int px = pen + glyph.minX + x;
                            if (px < 0 || px >= Width) continue;
                            Vector2 uv = Vector2.Lerp(left, right, (x + .5f) / glyph.glyphWidth);
                            int tx = Mathf.Clamp((int)(uv.x * atlas.width), 0, atlas.width - 1);
                            int ty = Mathf.Clamp((int)(uv.y * atlas.height), 0, atlas.height - 1);
                            pixels[py * Width + px] = Color32.Lerp(background, foreground, atlas.GetPixel(tx, ty).a);
                        }
                    }
                    pen += glyph.advance;
                }
                return pixels;
            }

            public void Dispose() => Destroy(sheet);
        }
    }

    public partial class Battle
    {
        internal void ClearSorcPathsTourPack()
        {
            ClearForkCrowd();
            ClearSandboxFoes();
            horde.ClearStoreCorpses();
            horde.RebuildGrid();
        }

        internal List<Enemy> StageSorcPathsTourPack(string spell, ForkSide side, Vector3 bearing)
        {
            // Keep normal Horde movement and combat active. The staged pack needs no wave refills.
            previousCap = crowdCap;
            SandboxHordeRunning = true;
            SandboxKills = SandboxRaises = 0;
            hordeStart = Time.time;
            scaleIndex = 2;
            refillAt = float.PositiveInfinity;
            var hero = Hero.I.transform;
            const int desired = 20;
            var positions = new List<Vector3>(desired);
            var best = new List<Vector3>(desired);
            bool elite = spell is "witchmark" or "witchfall" or "bloodstones" or "redtide";
            int minimum = elite ? 13 : 12;
            var heavy = (spell, side) == ("bloodstones", ForkSide.B) ? kArcher ?? kHorde : kHeavy;

            for (int turn = 0; turn < 12 && best.Count < desired; turn++)
            {
                positions.Clear();
                int angleStep = (turn + 1) / 2 * (turn % 2 == 0 ? -1 : 1);
                var forward = Quaternion.Euler(0, angleStep * 30f, 0) * bearing;
                // Reserve the first slot on the aiming line.
                Add(forward, 5.05f);
                for (int ring = 0; ring < 3 && positions.Count < desired; ring++)
                    for (int angle = -54; angle <= 54 && positions.Count < desired; angle += 18)
                        Add(Quaternion.Euler(0, angle + (ring % 2) * 9, 0) * forward, 5.1f + ring * .9f);
                if (positions.Count > best.Count)
                {
                    best.Clear();
                    best.AddRange(positions);
                }
            }
            positions = best;
            int required = positions.Count;
            if (required < minimum)
                throw new InvalidOperationException($"Could not place a {minimum}-foe pack on the walk grid.");
            // Plague Mark needs a weak first victim. Witch Hunt can find the elite from either seat.
            int eliteIndex = !elite ? -1 : (spell, side) == ("witchmark", ForkSide.B) ? required - 1 : 0;

            hero.rotation = Quaternion.LookRotation(Flat(positions[0] - hero.position));
            var pack = new List<Enemy>(required);
            for (int i = 0; i < required; i++)
            {
                var kind = i == eliteIndex ? kElite : (i % 6) switch
                {
                    3 => heavy, 5 => kRunner ?? kHorde, _ => kHorde
                };
                var foe = horde.Spawn(kind, positions[i], Look(positions[i]), false, HpMul(), DmgMul(), prewarned: true);
                if (!foe) throw new InvalidOperationException($"Could not spawn {kind.id} for the tour.");
                pack.Add(foe);
            }
            horde.RebuildGrid();
            return pack;

            void Add(Vector3 direction, float distance)
            {
                var wanted = hero.position + direction * distance;
                if (!SandboxSpot(wanted, out var point) || Flat(wanted - point).sqrMagnitude > .45f * .45f) return;
                float radius = Flat(point - hero.position).magnitude;
                if (radius < 5f || radius > 7f || positions.Any(other => Flat(other - point).sqrMagnitude < .85f * .85f))
                    return;
                positions.Add(point);
            }
        }
    }

    public partial class SorcererCombat
    {
        protected IEnumerable<GameObject> TourOrbitingGems()
        {
            if (!stonesActive || bloodstoneOrbit == null) yield break;
            foreach (var stone in bloodstoneOrbit)
                if (stone != null && stone.visual && !stone.flying) yield return stone.visual;
        }

        protected void ResetSorcPathsTourCast()
        {
            stonesActive = false;
            StopAllCoroutines();
            if (bloodstoneOrbit != null)
                foreach (var stone in bloodstoneOrbit)
                {
                    if (stone?.visual) Destroy(stone.visual);
                    if (stone?.trail) Destroy(stone.trail);
                }
            if (rayBeam) Destroy(rayBeam.gameObject);
            rayBeam = null;
            holdRayUntil = 0f;
            rayLoadStart = rayExitStart = -1f;
            casting = false;
            movingFieldCast = 0;
            boltCasts = 0;
            boltPathFlashPending = ForkSide.None;
            bloodstoneOrbit = null;
            bloodAnswerAt = undertowUntil = 0f;
            undertowXp = 0;
            rotOwner = null;
            plagueFirstCast = false;
            plagueInFlight.Clear();
            plagueLaunches.Clear();
            markedSeekers.Clear();
            SorcererFx.Reset();
        }
    }

    public partial class HeroBody
    {
        internal bool TourStaffFlameAlive => staffFlame && staffFlame.activeInHierarchy && Held &&
            staffFlame.transform.IsChildOf(Held.transform);
    }

    public partial class AutoPilot
    {
        // FxPool already routes unresolved requests to AutoPilot. Keep the receiver inactive so
        // the campaign autopilot never starts, and restore any previous receiver after the tour.
        internal sealed class TourMissingEffects : IDisposable
        {
            internal readonly SortedSet<string> Keys = new(StringComparer.Ordinal);
            readonly AutoPilot previous = I;
            readonly AutoPilot receiver;
            readonly GameObject probe;
            readonly SortedSet<string> previousKeys;

            internal TourMissingEffects()
            {
                if (!I)
                {
                    probe = new GameObject("Tour missing FX collector");
                    probe.SetActive(false);
                    I = probe.AddComponent<AutoPilot>();
                }
                receiver = I;
                previousKeys = receiver.missingStoreEffects;
                receiver.missingStoreEffects = Keys;
            }

            public void Dispose()
            {
                if (receiver) receiver.missingStoreEffects = previousKeys;
                I = previous;
                if (probe) Destroy(probe);
            }
        }
    }
}
#endif
