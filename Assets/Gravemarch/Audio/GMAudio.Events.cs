using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    public sealed partial class GMAudio
    {
        public enum MusicSlot { Menu, ConquestMap, Battle, LordDuel, Victory, Defeat }
        FlowState previousFlow, cardOrigin;
        string step = "step.dirt", sparse;
        float sparseAt, nextDeath, nearestDistance, lastPickup = -2f;
        int nearbyDeaths, pickupStreak, clusteredDeaths;
        Vector3 nearestBody;
        bool nearestDemon;
        Enemy runeCaster;
        readonly bool traceMusic = Array.IndexOf(Environment.GetCommandLineArgs(), "-soundlog") >= 0;
        readonly StringBuilder musicSamples = new StringBuilder();
        float battleStart, nextMusicSample;

        void HookEvents()
        {
            previousFlow = GameState.Flow;
            GameEvents.FlowChanged += Flow;
            GameEvents.SkillFired += Skill;
            GameEvents.LevelUpOffered += Offer;
            GameEvents.RunEnded += Result;
            GameEvents.GearFound += GearFound;
            Battle.RegentRuneTell += RuneTell;
            Battle.RegentRuneStrike += RuneStrike;
            Battle.RegentLunge += Lunge;
            foreach (MusicSlot slot in Enum.GetValues(typeof(MusicSlot)))
            {
                int i = (int)slot;
                if (bank.music == null || i >= bank.music.Length || !bank.music[i]) continue;
                string id = "music." + slot;
                float db = slot switch
                {
                    MusicSlot.ConquestMap => -22f,
                    MusicSlot.Battle or MusicSlot.LordDuel => -8f,
                    _ => -16f
                };
                cues.Add(id, new CueState { cue = new SoundCue { id = id, bus = SoundBus.Music,
                    variants = new[] { bank.music[i] }, variantDb = new[] { db }, pitch = 1,
                    priority = 0, loop = i < (int)MusicSlot.Victory, maxVoices = 1 } });
            }
            Music(MusicSlot.Menu);
        }

        void UnhookEvents()
        {
            GameEvents.FlowChanged -= Flow;
            GameEvents.SkillFired -= Skill;
            GameEvents.LevelUpOffered -= Offer;
            GameEvents.RunEnded -= Result;
            GameEvents.GearFound -= GearFound;
            Battle.RegentRuneTell -= RuneTell;
            Battle.RegentRuneStrike -= RuneStrike;
            Battle.RegentLunge -= Lunge;
        }

        void Music(MusicSlot slot)
        {
            cues.TryGetValue("music." + slot, out var track);
            if (track != null && musicVoice.state != null && musicVoice.source.loop &&
                musicVoice.source.clip == track.cue.variants[0]) return;
            if (musicVoice.state != null) Release(musicVoice);
            if (track == null || RegentEnding.Active) return;
            var cue = track.cue;
            StartVoice(musicVoice, track, default, cue.variants[0], cue.pitch, cue.variantDb[0], cue.loop);
            track.played++;
            track.sessionPlayed++;
#if GM_DEBUG
            CueStarted?.Invoke(cue.id, 0f);
#endif
        }

        void SampleMusic()
        {
            if (!traceMusic || battleName == null || Now < nextMusicSample) return;
            nextMusicSample = battleStart + Mathf.Floor(Now - battleStart) + 1f;
            var src = musicVoice.source;
            bank.mixer.GetFloat("MusicVolume", out float musicDb);
            bank.mixer.GetFloat("MasterVolume", out float masterDb);
            float linear = src.isPlaying && !src.isVirtual && !src.mute && !AudioListener.pause
                ? src.volume * Gain(musicDb + masterDb) * AudioListener.volume : 0f;
            musicSamples.AppendLine(FormattableString.Invariant(
                $"music t={Now-battleStart:F2} cue={musicVoice.state?.cue.id ?? "none"} playhead={src.time:F2} playing={src.isPlaying} virtual={src.isVirtual} source={src.volume:F4} musicDb={musicDb:F2} masterDb={masterDb:F2} effectiveDb={(linear > 0 ? 20f*Mathf.Log10(linear) : float.NegativeInfinity):F2} sfx={active} alive={(Horde.I ? Horde.I.Alive : 0)} story={storyVoices} hush={Now < hushUntil} sigil={sigilDuckUntil > 0} pressed={Now < pressedDuckUntil} flow={GameState.Flow} ending={RegentEnding.Active}"));
        }

        void StopBus(SoundBus bus)
        {
            foreach (var v in voices)
                if (v.state != null && v.state.cue.bus == bus) Release(v);
        }

        void StopCue(string id)
        {
            foreach (var v in voices)
                if (v.state != null && v.state.cue.id == id) Release(v);
        }

        void Flow(FlowState flow)
        {
            if (previousFlow == flow) return;
            if (flow == FlowState.LevelUp) cardOrigin = previousFlow;
            bool picked = previousFlow == FlowState.LevelUp && flow == cardOrigin &&
                          (flow == FlowState.Battle || flow == FlowState.ConquestMap);
            previousFlow = flow;
            if (picked) return; // The picker already sounded the control that accepted the choice.
            if (flow == FlowState.ConquestMap)
            {
                CloseBattle("left for map");
                StopBus(SoundBus.SFX);
                Landscape("map");
                Music(MusicSlot.ConquestMap);
            }
            else if (flow == FlowState.Title || flow == FlowState.CreateHero)
            {
                CloseBattle("left for menu");
                StopBus(SoundBus.SFX);
                Landscape(null);
                Music(MusicSlot.Menu);
            }
        }

        static void Skill(string id) => Play(id);
        static void Offer(List<CardView> cards)
        {
            if (cards != null && cards.Count > 0 && string.IsNullOrEmpty(GameState.ChoiceKind)) Play("level");
        }
        static void GearFound(GearView piece, bool inBattle) { if (piece != null) Play("loot"); }
        // The ground line and queued title have different lifetimes. Each presenter calls
        // its hook when the message is displayed, after any replacement or queue delay.
        public static void GroundShown(string kind)
        {
            switch (kind)
            {
                case "captain": case "warden": case "altar": case "reliquary": Play("banner." + kind); break;
                case "shrine": case "shrine1": case "shrine2": case "shrine3": case "shrine_extra": case "shrine_failed":
                    Play("banner.shrine"); break;
            }
        }

        public static void BannerShown(string title)
        {
            switch (title)
            {
                case "THE CAPTAIN RISES": Play("banner.captain"); break;
                case "THE WARDEN RISES": Play("banner.warden"); break;
                case "A SHRINE WAKES": case "THE SHRINE IS YOURS": case "THE SHRINE FADES": case "THE SHRINE":
                    Play("banner.shrine"); break;
                case "THE ALTAR WAKES": Play("banner.altar"); break;
                case "THE RELIQUARY'S GUARD": Play("banner.reliquary"); break;
            }
        }

        public static void LordEntrance()
        {
            if (!instance || !instance.enabled) return;
            instance.Music(MusicSlot.LordDuel);
            Play("lord");
        }

        void RuneTell(Enemy caster, Vector3 point)
        {
            if (!caster || caster.state != Enemy.State.Tell) return;
            runeCaster = caster;
            Play("regent.runes");
        }
        void RuneStrike(Enemy caster, Vector3 point)
        {
            StopCue("regent.runes");
            runeCaster = null;
            Play("regent.burst");
        }
        static void Lunge(Enemy caster, Vector3 point)
        {
            if (caster && caster.state == Enemy.State.Tell) Play("regent.lunge");
        }

        public static void HeroStep() { if (instance) Play(instance.step); }

        float PickupPitch(float now)
        {
            pickupStreak = now - lastPickup < 1f ? Mathf.Min(5, pickupStreak + 1) : 0;
            lastPickup = now;
            return pickupStreak * 0.035f;
        }

        public static void Death(Enemy enemy)
        {
            // round 35 (Ending): sound the primed bell on the damage frame, even if Battle.Update already ran.
            if (enemy && enemy.kind?.id=="regent" && Battle.I) Battle.I.SoundRegentImpact(enemy);
            if (!instance || !instance.enabled || !Hero.I) return;
            if (enemy.kind.id == "oathbearer") { Play("standard.falls"); return; }
            if (enemy.kind.elite || enemy.kind.captain || enemy.kind.warden || enemy.kind.boss)
            { Play("elite.death", enemy.Pos); return; }
            instance.QueueDeath(enemy);
        }

        void QueueDeath(Enemy enemy)
        {
            Vector3 delta = enemy.Pos - Hero.I.transform.position;
            float d = delta.x * delta.x + delta.z * delta.z;
            if (d >= 23f * 23f) return;
            if (nearbyDeaths == 0) { nextDeath = Now + 0.2f; nearestDistance = float.PositiveInfinity; }
            nearbyDeaths++;
            if (d >= nearestDistance) return;
            nearestDistance = d;
            nearestBody = enemy.Pos;
            nearestDemon = Battle.IsHostBody(enemy);
        }

        void EmitDeaths()
        {
            if (nearbyDeaths == 0) return;
            clusteredDeaths += nearbyDeaths - 1;
            string id = nearbyDeaths >= 10 ? (nearestDemon ? "death.demons" : "death.many") :
                (nearestDemon ? "death.demon" : "death.bone");
            nearbyDeaths = 0;
            Play(id, nearestBody);
        }

        void TickBattleAudio()
        {
            if (nearbyDeaths > 0 && Now >= nextDeath) EmitDeaths();
            if (cues["regent.runes"].active > 0 &&
                (!runeCaster || !runeCaster.Alive || runeCaster.curAttack != "rune_ring" || runeCaster.state != Enemy.State.Tell))
            {
                StopCue("regent.runes");
                runeCaster = null;
            }
            if (sparse != null && Now >= sparseAt)
            {
                Play(sparse);
                sparseAt = Now + 18f + (float)random.NextDouble() * 25f;
            }
        }

        void Landscape(string land)
        {
            StopBus(SoundBus.Ambience);
            sparse = null;
            if (land == null) return;
            string bed = land switch { "rimewatch" => "harrow", "keep" => "heath", "terrace" => "abbey", _ => land };
            Play("amb." + bed, boostDb: land == "keep" ? -3f : 0f);
            switch (land)
            {
                case "rimewatch": step = "step.gravel"; sparse = "land.chain"; Play("amb.cinderWind"); break;
                case "keep": step = "step.gravel"; sparse = "land.bell"; Play("amb.mapDrone", boostDb: -6f); break;
                case "terrace": step = "step.gravel"; sparse = "land.chain"; break;
                case "heath": step = "step.grass"; sparse = "land.chain"; break;
                case "abbey": step = "step.gravel"; sparse = "land.bell"; Play("amb.abbeyInsects"); break;
                case "marsh": step = "step.mud"; sparse = "land.water"; break;
                case "cinder": step = "step.gravel"; Play("amb.cinderWind"); break;
                case "map": Play("amb.mapDrone"); break;
                default: step = "step.dirt"; sparse = "land.crow"; break;
            }
            sparseAt = Now + 8f + (float)random.NextDouble() * 14f;
        }

        public static void BeginBattle(string province)
        {
            if (!instance || !instance.enabled) return;
            instance.Begin(province);
        }

        void Begin(string province)
        {
            CloseBattle("restarted");
            if (musicVoice.state != null) Release(musicVoice);
            battleStart = nextMusicSample = Now;
            musicSamples.Clear();
            foreach (var voice in voices) if (voice.state != null) Release(voice);
            foreach (var s in cues.Values)
            {
                s.next = 0f;
                s.played = s.dropped = s.peak = 0;
            }
            string scene = SceneManager.GetActiveScene().name;
            battleName = province + " (" + scene + ")";
            peak = clusteredDeaths = nearbyDeaths = 0;
            lastPickup = -2f;
            hushUntil = sigilDuckUntil = pressedDuckUntil = 0;
            string land = scene switch
            {
                "Battle_GallowsHeath" => "heath", "Battle_Blackfen" => "marsh", "Battle_Cinderwick" or "Battle_RedwaterGate" => "cinder",
                "Battle_VesperAbbey" => "abbey", "Battle_PaleKeep" => "keep",
                "Battle_KeepTerrace" => "terrace", "Battle_Rimewatch" => "rimewatch",
                _ => "harrow"
            };
            Landscape(land);
            Music(MusicSlot.Battle);
        }

        void Result(RunResult result)
        {
            if (battleName == null) return;
            // CloseBattle discards the pending death batch. Only dispatched sounds count.
            StopBus(SoundBus.SFX);
            Landscape(null);
            Play(result.won ? "victory" : "defeat");
            Music(result.won ? MusicSlot.Victory : MusicSlot.Defeat);
            CloseBattle(result.won ? "victory" : "defeat");
        }

        static string LogRoot()
        {
            var args = Environment.GetCommandLineArgs();
            // Round 34 (Core A): the per-battle sound log is written only for test runs: -soundlog <dir>, -autotest <dir> or
            // -savedir <dir>. A normal player run writes no file (never %LOCALAPPDATA%).
            int s = Array.IndexOf(args, "-soundlog");
            if (s >= 0 && s + 1 < args.Length && !args[s + 1].StartsWith("-")) return args[s + 1];
#if GM_DEBUG
            int video = Array.IndexOf(args, "-soundvideo");
            if (video >= 0 && video + 1 < args.Length && !args[video + 1].StartsWith("-"))
                return Path.Combine(args[video + 1], "sound");
#endif
            foreach (string flag in new[] { "-autotest", "-savedir" })
            {
                int i = Array.IndexOf(args, flag);
                if (i >= 0 && i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                    return Path.Combine(args[i + 1], "sound");
            }
            return null;
        }

        /// Round 34 (Core A): every cue's plays over the whole run (title, map and battles), test runs only (same folder as
        /// the battle logs), so cues that only sound outside a battle (menus, the conquest map) are proven too.
        void WriteSessionLog()
        {
            string root = LogRoot();
            if (root == null || cues.Count == 0) return;
            var report = new StringBuilder();
            report.AppendLine("[GMAudio] whole run");
            report.AppendLine("cue | plays | peak voices | budget / distance drops");
            foreach (var entry in cues) report.AppendLine($"{entry.Key} | {entry.Value.sessionPlayed} | {entry.Value.sessionPeak} | {entry.Value.sessionDropped}");
            try { Directory.CreateDirectory(root); File.WriteAllText(Path.Combine(root, "session.log"), report.ToString()); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            { Debug.LogWarning("[GMAudio] Could not write the session log: " + e.Message); }
        }

        void CloseBattle(string reason)
        {
            if (battleName == null) return;
            foreach (var contact in pendingContacts) { contact.pendingContact = false; Drop(contact); }
            pendingContacts.Clear();
            nearbyDeaths = 0; // A queued crowd death belongs to the field being left.
            runeCaster = null;
            var report = new StringBuilder();
            report.AppendLine("[GMAudio] " + battleName + " / " + reason);
            report.AppendLine($"Peak voices: {peak}/{PoolSize} (SFX pool, music reserved separately); nearby deaths folded into a shared cue: {clusteredDeaths}");
            report.AppendLine("cue | plays | peak voices | budget / distance drops");
            foreach (var entry in cues)
            {
                var s = entry.Value;
                report.AppendLine($"{entry.Key} | {s.played} | {s.peak} | {s.dropped}");
            }
            if (traceMusic) report.Append(musicSamples);
            LastBattleLog = report.ToString();
            battleName = null;
            string root = LogRoot();
            if (root == null) return; // normal play: no sound log file, no log spam
            Debug.Log(LastBattleLog);
            try
            {
                Directory.CreateDirectory(root);
                string file = "battle_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fffffff") + ".log";
                File.WriteAllText(Path.Combine(root, file), LastBattleLog);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            { Debug.LogWarning("[GMAudio] Could not write separate battle log: " + e.Message); }
        }
    }
}
