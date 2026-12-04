using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.FX;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed class LooksEffects : MonoBehaviour
    {
        public static LooksEffects Current { get; private set; }
        internal IReadOnlyList<Enemy> Subjects => actors.skeletons;
        internal Transform Knight => Hero.transform;
        internal bool RawReference { get; set; }
        internal static readonly string[] Order = {
            "rimesweep", "shatterblow", "markingthrust", "headsmansleap", "rendingflurry",
            "bonebreaker", "gravequake", "harvest", "cleave", "rimestomp", "doomingblow", "warcry",
            "gravecircle", "bulwark", "aegis", "light1", "light2", "finisher", "heavy", "contact", "fallback", "fallbackwave"
        };
        readonly List<(double at, Action play)> pending = new();
        readonly List<GameObject> raw = new();
        LooksViewer viewer;
        LooksActors actors;
        Hero Hero => actors.hero;
        Transform inactive;
        AnimationClip clip;
        float clipStart, contactDelay;
        double began;
        bool frozen;
        int selection = -1;
        bool colours;
        public string Title => colours ? "Spell colours at 4 m and 15 m" : selection < 0 ? "" : Order[selection] switch {
            "light1" => "Greatsword light 1", "light2" => "Greatsword light 2", "finisher" => "Greatsword finisher",
            "heavy" => "Greatsword heavy", "fallback" => "Greatsword fallback slash and impact",
            "fallbackwave" => "Greatsword fallback full-circle finisher", "cleave" => "Weapon Attack (Cleave)", "contact" => "Skeleton contact",
            "rimestomp" => "Rime Stomp", "doomingblow" => "Dooming Blow", "warcry" => "War Cry",
            var key => BuildData.Skill(key).name
        };

        internal void Init(LooksViewer owner, LooksActors cast)
        {
            Current = this; viewer = owner; actors = cast;
            inactive = new GameObject("Preparing source effects").transform;
            inactive.SetParent(transform, false); inactive.gameObject.SetActive(false);
            if (!KnightFx.Begin()) throw new InvalidOperationException("Knight FX catalogue failed validation.");
        }

        internal void Schedule(float seconds, Action action) => pending.Add((Time.timeAsDouble + seconds, action));

        internal void Tick()
        {
            if (frozen && clip)
                Hero.body.anim.SampleEnemyPose(-1, clip, Mathf.Min(clip.length, clipStart + (float)(Time.timeAsDouble - began)));
            while (pending.Count > 0)
            {
                int next = 0;
                for (int i = 1; i < pending.Count; ++i) if (pending[i].at < pending[next].at) next = i;
                if (pending[next].at > Time.timeAsDouble + .00001) break;
                var entry = pending[next]; pending.RemoveAt(next); entry.play();
            }
            FxPool.Tick();
        }

        internal void Clear()
        {
            pending.Clear();
            foreach (var go in raw) if (go) { go.SetActive(false); Destroy(go); }
            raw.Clear();
            foreach (var item in FxPool.LiveFrom(0)) if (item.go) item.go.SetActive(false);
            FxPool.Clear();
            if (actors != null)
            {
                Hero.body.anim.Stop(0);
                foreach (var graph in actors.idleGraphs) if (graph.enabled) graph.Stop(0);
            }
            clip = null;
        }

        internal void Replay()
        {
            if (colours) ColourTest();
            else if (selection >= 0) StartEffect(selection, false);
        }

        internal void Step(bool previous)
        {
            int index = selection < 0 ? (previous ? Order.Length - 1 : 0) : (selection + (previous ? -1 : 1) + Order.Length) % Order.Length;
            StartEffect(index, false);
        }

        internal int StartEffect(int index, bool shot)
        {
            Clear();
            colours = false; selection = index; frozen = shot; began = Time.timeAsDouble;
            string key = Order[index];
            Vector3 from = Hero.transform.position;
            Enemy foe = actors.skeletons.OrderBy(e => (e.Pos - from).sqrMagnitude).First();
            Vector3 aim = KnightFx.Flat(foe.Pos - from).normalized;
            if (aim == Vector3.zero) aim = Hero.transform.forward;
            Hero.transform.rotation = Quaternion.LookRotation(aim);
            var rot = Quaternion.LookRotation(aim);
            var hit = shot ? actors.skeletons.Where(e => e && e.Alive).OrderBy(e => (e.Pos-from).sqrMagnitude).ToArray() : new[] { foe };
            var take = Techniques.ById.TryGetValue(key, out var row) ? row.Selected(WeaponType.Greatsword) : null;
            var move = Weapons.Greatsword.combo.Append(Weapons.Greatsword.heavy).FirstOrDefault(m => m.name == key);
            if (key == "cleave") move = Weapons.Greatsword.combo[2];
            string clipKey = take?.key ?? move?.clip;
            clip = clipKey == null ? null : Library.AnimClip(clipKey);
            clipStart = take?.from ?? move?.start ?? 0;
            float contact = take?.hit ?? (move == null ? 0f : move.hitAt > 0 ? move.hitAt : Library.Clip(move.clip).hit);
            contactDelay = Mathf.Max(0, contact - clipStart);
            if (clip && !shot) Hero.body.anim.Play(clip, .06f, 1, clipStart);
            if (clip) Schedule(clip.length - clipStart, () => Hero.body.anim.Stop(.12f));
            void AtContact(Action action) => Schedule(contactDelay, action);
            void Swing(int cut = 0) => KnightFx.Swing(Hero, key, aim, cut);
            void Hits(int cut = 0) => KnightFx.Hits(key, hit, from, aim, cut);
            Vector3 Plant() => Hero.TryKnightBlade(out _, out var tip) ?
                Gravemarch.Core.Hero.KnightPlant(new Hero.WeaponContact(tip), from, aim) : from + aim * 1.2f;
            void ChestMark() => Contact(foe, aim);

            switch (key)
            {
                case "rimesweep":
                    Schedule(contactDelay - KnightFx.Lead(key), () => Swing());
                    AtContact(() => { Hits(); KnightFx.RimeWake(from, aim, 3.4f, 200, 3f); });
                    break;
                case "shatterblow":
                    Schedule(contactDelay - KnightFx.Lead(key), () => Swing());
                    AtContact(() => { KnightFx.ShatterGround(Plant(), aim); Hits(); KnightFx.ShatterBurst(foe.Pos, aim); });
                    break;
                case "markingthrust":
                    Schedule(contactDelay - KnightFx.Lead(key), () => Swing());
                    AtContact(() => { if (Hero.TryKnightBlade(out _, out var tip)) KnightFx.MarkingTip(tip, aim); Hits(); });
                    break;
                case "headsmansleap":
                    AtContact(() => { var at = Plant(); KnightFx.LeapLanding(at, aim); KnightFx.Hits(key, hit, at, aim); });
                    break;
                case "rendingflurry":
                    Schedule(contactDelay - KnightFx.Lead(key), () => Swing());
                    AtContact(() => Hits());
                    Schedule(take.more[0] - clipStart - KnightFx.Lead(key), () => Swing(1));
                    Schedule(take.more[0] - clipStart, () => Hits(1));
                    break;
                case "bonebreaker":
                    AtContact(() => { KnightFx.Boot(Hero.KnightBoot(from, aim), aim); Hits(); });
                    break;
                case "gravequake":
                    AtContact(() => {
                        var at = Plant(); var yaw = Quaternion.Euler(0, KnightFx.RandomRange(0,360), 0);
                        KnightFx.QuakePlant(at, yaw);
                        KnightFx.QuakeSpikes(at, from, yaw, hit, false); Hits();
                        Schedule(.4f, () => KnightFx.QuakeSpikes(at, from, yaw * Quaternion.Euler(0,36,0), hit, true));
                    });
                    break;
                case "harvest":
                    AtContact(() => { KnightFx.HarvestSpin(Hero, from, aim); Hits(); });
                    break;
                case "cleave":
                    Schedule(contactDelay - KnightFx.Lead(key), () => Swing());
                    AtContact(() => {
                        Hits();
                        for (int i = 0; i < 3; i++)
                        {
                            var centre = from + aim * (2.5f + i * 3.4f);
                            Schedule(.12f * i, () => KnightFx.CleaveGround(centre, aim, 2.4f));
                        }
                    });
                    break;
                case "rimestomp":
                    AtContact(() => {
                        if (RawReference)
                        {
                            Raw(Library.Fx("gs_dust_wave"), from, Quaternion.identity, new Vector3(3,.35f,3));
                            Raw(viewer.ice, foe.Pos + Vector3.up, rot, Vector3.one * (.34f * .55f));
                        }
                        else { KnightEffects.FrostDust(from, 3); KnightEffects.IceChips(foe.Pos + Vector3.up, aim); }
                    });
                    break;
                case "doomingblow":
                    AtContact(() => {
                        if (RawReference) Raw(Library.Fx("curse_hit"), foe.Pos + Vector3.up, Quaternion.identity, Vector3.one * .46f);
                        else KnightFx.Doom(foe.Pos + Vector3.up, foe.transform, 2f, foe.MarkerPoint);
                    });
                    break;
                case "warcry":
                    AtContact(() => {
                        if (RawReference) Raw(Library.Fx("burst_hex"), from + Vector3.up * 1.2f, rot, Vector3.one * .48f);
                        else KnightFx.WarCry(from + Vector3.up * 1.2f, 4f);
                    });
                    break;
                case "gravecircle":
                    float circle = SkillTracks.Radius(new OwnedSkill { def = BuildData.Skill(key) }) / 4f;
                    Common("zone_hex", from, circle, 3f, Hero.transform);
                    for (int i = 0; i < 6; ++i) Schedule(.15f + i * .5f,
                        () => Common("zone_hex_tick", Hero.transform.position + Vector3.up * .02f, circle, 1.5f));
                    Schedule(3f, () => Common("zone_hex_end", Hero.transform.position + Vector3.up * .02f, circle, 2));
                    break;
                case "bulwark":
                case "aegis":
                    bool iron = key == "bulwark";
                    var ward = Common(iron ? "ward_iron" : "ward_blood", from, 1, 30f, Hero.transform);
                    Schedule(1.6f, () => {
                        if (RawReference) ward.SetActive(false); else FxPool.Stop(ward, 0);
                        var p = Hero.transform.position;
                        if (iron) Common("ward_iron_end", p + Vector3.up * .1f, 1, 2);
                        Common(iron ? "burst_iron" : "burst_blood", p + Vector3.up * (iron ? .5f : .8f), iron ? SkillTracks.Radius(new OwnedSkill { def = BuildData.Skill(key) }) / 1.5f : 1, 1.5f);
                    });
                    break;
                case "contact": ChestMark(); break;
                case "fallbackwave":
                    float reach = Weapons.Greatsword.combo[2].reach;
                    if (RawReference) Raw(Library.Fx("k_wave"), from + Vector3.up * .6f, rot, Vector3.one * (reach * .4f * .9f));
                    else FxPool.Play("k_wave", from + Vector3.up * .6f, rot, reach * .4f, .9f);
                    break;
                case "fallback":
                    var slashAt = from + Vector3.up * 1.05f + aim * .5f;
                    var slashRot = rot * Quaternion.Euler(0, 0, Library.Clip(Weapons.Greatsword.combo[0].clip).slashRoll);
                    var impactAt = foe.Pos + Vector3.up * 1.1f;
                    if (RawReference)
                    {
                        Raw(Library.Fx("k_slash"), slashAt, slashRot, Vector3.one * 1.25f);
                        Raw(Library.Fx("k_hit"), impactAt, Quaternion.identity, Vector3.one * .495f);
                    }
                    else
                    {
                        FxPool.Play("k_slash", slashAt, slashRot, 1.25f, .8f, new Color(.85f,.82f,.72f));
                        FxPool.Play("k_hit", impactAt, Quaternion.identity, .495f, .6f, new Color(1,.62f,.25f));
                    }
                    break;
                default:
                    AtContact(() => {
                        if (RawReference)
                        {
                            if (!GMFxBlade.GreatswordTrail(Hero.transform, Finish.Tempered, Color.gray))
                                Raw(Library.Fx("swing_greatsword"), from + Vector3.up, rot, Vector3.one * move.reach);
                            if (key == "heavy") Raw(Library.Fx("gs_dust_wave"), from, rot, Vector3.one * move.reach);
                        }
                        else WeaponFx.Swing(new SwingCall { type = WeaponType.Greatsword, move = key, hero = Hero.transform,
                            origin = from, aim = aim, shape = move.shape, reach = move.reach, arc = move.arc,
                            roll = Library.Clip(move.clip).slashRoll, dir = Math.Sign(Library.Clip(move.clip).sideways), rarity = -1, hits = 1 });
                        ChestMark();
                    });
                    break;
            }
            Tick();
            return Mathf.CeilToInt(contactDelay * 60);
        }

        internal void ColourTest()
        {
            Clear();
            colours = true;
            Vector3 at = Hero.transform.position;
            Vector3 forward = CameraRig.I.Forward, right = CameraRig.I.Right;
            var rotation = Quaternion.LookRotation(right);
            foreach (float distance in new[] { 4f, 15f })
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 p = at + forward * distance + right * ((i - 1) * 2.5f - .6f);
                    p.y = Horde.GroundY(p, at.y) + .75f;
                    string key = new[] { "missile_frost", "missile_hex", "ray_blood" }[i];
                    var line = FxPool.Play(key, p, rotation, 1, 1.2f);
                    // The two missile prefabs normally receive their velocity from the combat resolver.
                    if (i < 2)
                        for (int step = 1; step <= 24; step++)
                        {
                            Vector3 sample = p + right * (.06f * step);
                            Schedule(step / 60f, () => { if (line) line.transform.position = sample; });
                        }
                }
            }
        }

        internal void WithoutEffects(Action render)
        {
            if (!RawReference) { FxPool.CaptureWithoutEffects(render); return; }
            var visible = new List<Renderer>();
            var lights = new List<Light>();
            try
            {
                foreach (var go in raw)
                {
                    if (!go) continue;
                    foreach (var r in go.GetComponentsInChildren<Renderer>())
                        if (r.enabled && !r.forceRenderingOff) { visible.Add(r); r.forceRenderingOff = true; }
                    foreach (var l in go.GetComponentsInChildren<Light>())
                        if (l.enabled) { lights.Add(l); l.enabled = false; }
                }
                FxPool.CaptureWithoutEffects(render);
            }
            finally
            {
                foreach (var r in visible) r.forceRenderingOff = false;
                foreach (var l in lights) l.enabled = true;
            }
        }

        void Contact(Enemy foe, Vector3 aim)
        {
            if (!frozen)
            {
                foe.PlayGesture(foe.moves.legacy ? "e_hit" : foe.moves.hits[0]);
                Schedule(.32f, () => foe.anim.Stop(.10f));
            }
            Vector3 chest = foe.Pos + Vector3.up * 1.1f;
            if (!RawReference)
                WeaponFx.Hit(new HitCall { type = WeaponType.Greatsword, rarity = -1, at = chest, dir = aim, first = true });
            else
            {
                var rot = Quaternion.LookRotation(aim);
                Raw(Library.Fx("hit_spark"), chest, rot, Vector3.one);
                Raw(Library.Fx("hit_gs_push"), chest - Vector3.up * 1.05f, rot, Vector3.one);
            }
        }

        GameObject Common(string key, Vector3 at, float scale, float life, Transform follow = null)
        {
            if (!RawReference)
            {
                if (key == "burst_iron") return FxPool.PlayKnightPart(key,at,Quaternion.identity,scale,life);
                if (key == "ward_blood") return KnightFx.AegisShell(at,follow);
                if (key == "burst_blood") { KnightFx.AegisBreak(at,SkillTracks.Radius(new OwnedSkill {def = BuildData.Skill("aegis")})); return null; }
                return FxPool.Play(key, at, Quaternion.identity, scale, life, default, follow);
            }
            var prefab = key switch {
                "ward_blood" => viewer.bloodWard, "burst_blood" => viewer.bloodBurst, _ => Library.Fx(key)
            };
            var go = Raw(prefab, at, Quaternion.identity, Vector3.one * scale);
            if (follow) go.AddComponent<FxFollow>().target = follow;
            return go;
        }

        internal GameObject SpawnOwned(KnightFxSources.Source source, Vector3 at, Quaternion rotation,
            Vector3 scale, float life, Action<KnightFxMotion> place)
        {
            var prefab = source.prefab;

            // Reuse the production blade/foot/ground placement. No painted renderers or configured emitters
            // are registered with this motion component on an authored instance.
            return Raw(prefab, at, rotation, scale, go => {
                var motion = go.AddComponent<KnightFxMotion>();
                motion.Begin();
                place?.Invoke(motion);
            },source.key);
        }

        GameObject Raw(GameObject prefab, Vector3 at, Quaternion rotation, Vector3 scale, Action<GameObject> seat = null, string role = null)
        {
            if (!prefab) throw new InvalidOperationException("Missing authored effect in Looks catalogue.");
            var go = Instantiate(prefab, at, rotation, inactive);
            go.SetActive(false);
            foreach (var script in go.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(script);
            foreach (var audio in go.GetComponentsInChildren<AudioSource>(true)) audio.enabled = false;
            foreach (var light in go.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (var layer in go.GetComponentsInChildren<Renderer>(true))
                if (FxPool.DisallowedGroundLayer(role ?? prefab.name,layer) || layer.name.IndexOf("rune",StringComparison.OrdinalIgnoreCase) >= 0)
                    layer.enabled = false;
            go.transform.SetParent(null, true);
            go.transform.localScale = Vector3.Scale(prefab.transform.localScale, scale);
            seat?.Invoke(go);
            go.SetActive(true);
            raw.Add(go);
            // Some pack assets are fired explicitly. Never independently start birth/death subemitters.
            var systems = go.GetComponentsInChildren<ParticleSystem>();
            var subs = new HashSet<ParticleSystem>();
            foreach (var ps in systems)
            {
                var module = ps.subEmitters;
                for (int i = 0; i < module.subEmittersCount; i++) subs.Add(module.GetSubEmitterSystem(i));
            }
            // Instantiate is the pack demo's trigger. A fully command-driven asset needs one play
            // signal. Leave mixed auto/manual systems to their authored animation and subemitter events.
            if (!systems.Any(ps => !subs.Contains(ps) && ps.main.playOnAwake))
                foreach (var ps in systems) if (!ps.isPlaying && !subs.Contains(ps)) ps.Play(false);
            return go;
        }

        void OnDestroy() { if (Current == this) Current = null; }
    }
}
