#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;

namespace Gravemarch.FX
{
    // Isolated player exhibits. Only the stress and sound modes modify live loadouts. Sound
    // requests and Bolt Storm projectiles must come from the normal skill implementations.
    public sealed class GMStep8LookProof : MonoBehaviour
    {
        string folder, mode;
        float deadline;
        static string Arg(string flag) => GMMapUi.Argument(flag);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            string mode=Arg("-lookproof");
            if (mode==null) return;
            string dir=Arg("-autotest");
            if (Application.isEditor || !GMMapShots.Isolated(dir) || !GMMapShots.Isolated(Arg("-savedir"))) {
                Debug.LogError("[LookProof] Isolated player, autotest directory and savedir required");
                Application.Quit(2); return;
            }
            var go=new GameObject("Step 8 Look player proof");
            DontDestroyOnLoad(go);
            var proof=go.AddComponent<GMStep8LookProof>();
            proof.mode=mode; proof.folder=Directory.CreateDirectory(dir).FullName;
            proof.deadline=Time.realtimeSinceStartup+(mode=="sound" ? 1800 : 720);
            Application.runInBackground=true;
        }
        void OnEnable() => Application.logMessageReceived += FailOnException;
        void OnDisable() => Application.logMessageReceived -= FailOnException;
        void FailOnException(string message,string stack,LogType type)
        {
            if (type==LogType.Exception) Application.Quit(2);
        }
        void Update()
        {
            if (Time.realtimeSinceStartup<deadline) return;
            enabled=false; Debug.LogError("[LookProof] timeout "+mode);Application.Quit(2);
        }
        IEnumerator Start()
        {
            while (!Hero.I || !Battle.I || !Horde.I || GM.I.LoadingScene || GameState.Flow!=FlowState.Battle || Battle.I.time<.5f)
                yield return null;
            Hero.ClipInvulnerable=true;
            switch (mode) {
                case "ui": AutoPilot.I.StopAllCoroutines(); yield return UI(); break;
                case "effects": AutoPilot.I.StopAllCoroutines(); yield return Effects(); break;
                case "storm": yield return Storm(); break;
                case "sound": yield return Sound(); break;
                case "video":
                    if (Battle.I.taken!=3) throw new InvalidOperationException("Expected battle four");
                    Debug.Log("[LookProof] battle=4 hero="+HeroKit.Current.id+" video=30s");
                    yield break; // R36SoundVideo owns frame-locked video, PCM and exit.
                default: throw new ArgumentException("Unknown -lookproof "+mode);
            }
            Debug.Log($"[LookProof] complete {mode} {HeroKit.Current.id} {Screen.width}x{Screen.height}");
            Application.Quit(0);
        }
        IEnumerator Photo(string name)
        {
            yield return new WaitForEndOfFrame();
            var t=ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(folder,name+".png"),t.EncodeToPNG()); }
            finally { Destroy(t); }
        }

        static readonly string[] Knight="rimesweep shatterblow markingthrust headsmansleap rendingflurry bonebreaker gravequake".Split(' ');
        static readonly string[] Sorcerer={"glyph","bloodray","redtide","lance","witchmark","shards"};
        static void Belt(IEnumerable<string> ids,bool mastery)
        {
            var b=Battle.Build;
            b.skills.Clear();
            foreach (var id in ids.Take(Build.MaxSlots)) {
                var def=BuildData.Skill(id) ?? throw new InvalidOperationException(id);
                if (!HeroKit.CanDeal(def)) throw new InvalidOperationException("Wrong hero for "+id);
                var skill=new OwnedSkill{def=def,mastery=mastery && !Forks.UsesForks(id)};
                b.skills.Add(skill);
                if (mastery && Forks.UsesForks(id)) Forks.DebugTake(b, id, ForkSide.A);
                skill.Relevel();
            }
        }
        // The Build Sheet's round 39 labels (section titles, Domain rows, the tiles' stat rows) report TMP overflow
        // while reading whole in the round 39 pause shots: log them all ([LookFit]) and check the sheet shots by eye at
        // both sizes; fail only on the hero heading, which step 8 writes.
        static void SheetFits(GMBuildSheet sheet)
        {
            Fits(sheet,false);
            var header=sheet.transform.Find("Label_Header");
            if (header) Fits(header,true);
        }
        static void Fits(Component parent,bool strict=true)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var t in parent.GetComponentsInChildren<TMP_Text>()) {
                t.ForceMeshUpdate();
                if (!t.isTextOverflowing && !t.isTextTruncated) continue;
                Debug.Log("[LookFit] overflow "+t.name+" / "+t.text);
                if (strict) throw new InvalidOperationException("Text overflow: "+t.name+" / "+t.text);
            }
        }
        IEnumerator Hand(List<CardView> cards,string name)
        {
            if (cards.Count!=3) throw new InvalidOperationException("Expected three cards for "+name);
            GM.I.OfferChoice(cards,_=>{});
            yield return new WaitForSecondsRealtime(1.4f);
            foreach (var c in GMUIRoot.Instance.levelUp.cards.Where(c=>c.gameObject.activeInHierarchy)) Fits(c);
            yield return Photo(name);
            GameRequests.ChooseCard.Invoke(0);
        }
        IEnumerator UI()
        {
            var rng=new System.Random(8037);
            var b=new Build();
            bool mage=HeroKit.Current.ranged;
            var ids=mage ? Sorcerer : Knight;
            var domains=Build.AllowedDomains;var points=Stats.Points;
            try {
                Build.AllowedDomains=BuildData.Domains;Stats.Points=BuildData.Domains.ToDictionary(d=>d,_=>1);
                var offers=b.RollOffers(rng,40,CardKind.NewSkill);
                yield return Hand(ids.Take(3).Select(id=>offers.Single(o=>o.skill?.id==id).view).ToList(),"new_hand");
                var attack=b.attack;
                // The attack's tracks belong to the hero lanes (the Staff Bolt's to the Sorcerer lane). Before that
                // merge the attack hands are skipped and logged; the rest of the UI proof still runs.
                if (!mage)
                {
                    ForkStateProof();
                    yield return ForkHands(rng);
                }
                bool tracks=SkillTracks.Get(attack)!=null;
                var small=new List<CardView>(); var major=new List<CardView>();
                if (!tracks) Debug.Log("[LookProof] attack hands skipped: no tracks for "+attack.def.id+" until its lane is merged");
                else if (mage) {
                    var seen=new HashSet<string>();
                    for(int i=0;i<50;i++) {
                        var big=b.RollOffers(rng,40,CardKind.Mastery).FirstOrDefault(o=>o.skill==attack.def) ??
                            b.RollOffers(rng,40,CardKind.Evolution).FirstOrDefault(o=>o.skill==attack.def);
                        var pick=big ?? b.RollOffers(rng,40,CardKind.SkillLevel).FirstOrDefault(o=>o.skill==attack.def);
                        if (pick==null) break;
                        if(seen.Add(pick.view.subtitle)) (big!=null ? major : small).Add(pick.view);
                        b.Apply(pick);
                    }
                    yield return Hand(small.Take(3).ToList(),"attack_hand");
                    string foreign=mage ? "Marshal's" : "bolt";
                    foreach (var card in small.Concat(major)) {
                        if (card.title!=attack.def.name || card.icon!=Library.Icon(attack.def.icon) || !card.noDomain ||
                            (card.title+" "+card.subtitle+" "+card.effect).IndexOf(foreign,StringComparison.OrdinalIgnoreCase)>=0)
                            throw new InvalidOperationException("Wrong hero attack card: "+card.title+" / "+card.subtitle);
                    }
                    yield return Hand(major.Where(c=>GMCard.CardTag(c)=="CAPSTONE" || c.kind==CardKind.Evolution)
                        .Concat(major.Where(c=>GMCard.CardTag(c)=="MASTERY")).Take(3).ToList(),"major_hand");
                    var extra=major.Where(c=>c.subtitle=="Shockwave" || c.subtitle=="Bursting Bolt").ToList();
                    if (extra.Count>0) yield return Hand(extra.Concat(small.Take(2)).ToList(),"attack_extra");
                }
                b.level=8;
                var fervour=b.RollOffers(rng,40,CardKind.Passive).Single(o=>o.passive?.id=="fervour").view;
                if (fervour.subtitle!="Faster attacks") throw new InvalidOperationException("Fervour text: "+fervour.subtitle);
                var filler=tracks ? small.Take(2).ToList() : ids.Skip(1).Take(2).Select(id=>offers.Single(o=>o.skill?.id==id).view).ToList();
                yield return Hand(new[]{fervour}.Concat(filler).ToList(),"fervour");
                Battle.Build.attack=attack;
                Belt(ids,true); Battle.Build.FillViews(GameState.Skills,true);
                yield return null;
                yield return Photo("belt");
                GameRequests.Pause.Invoke(); yield return new WaitForSecondsRealtime(.45f);
                var sheet=GMUIRoot.Instance.pause.sheet;sheet.Refresh();SheetFits(sheet);
                yield return Photo("sheet");
                var slot=GMUIRoot.Instance.battle.slots.First(s=>s && s.Current!=null);
                slot.OnPointerEnter(null); Fits(GMSkillTip.Instance.panel); yield return Photo("belt_tip"); slot.OnPointerExit(null);
                if (!mage) {
                    GameRequests.Resume.Invoke();
                    Belt(Knight.Skip(6).Append("bulwark"),true);
                    Battle.Build.FillViews(GameState.Skills,true);
                    yield return new WaitForSecondsRealtime(.2f);
                    yield return Photo("belt_wave2");
                }
                // Capture the changed neutral treatment with the same hover and field underneath.
                // The stock round 39 pause capture has a closed tooltip.
                GameRequests.Resume.Invoke();
                Belt(ids.Take(5).Append("bulwark"),true); Battle.Build.FillViews(GameState.Skills,true);
                GameRequests.Pause.Invoke(); yield return new WaitForSecondsRealtime(.3f);
                var shared=BuildData.Skill("bulwark");
                var neutral=GMUIRoot.Instance.battle.slots.Single(s=>s && s.Current?.id=="bulwark");
                neutral.OnPointerEnter(null); Fits(GMSkillTip.Instance.panel); yield return Photo("neutral_tip");
                // Disabling noDomain exercises the same gem, backdrop and tip colours used in the old scripts.
                var authored=shared.noDomain;
                try {
                    shared.noDomain=false;
                    neutral.Set(neutral.Current,neutral.Current.key);
                    neutral.OnPointerEnter(null); yield return Photo("neutral_tip_previous_colours");
                } finally { shared.noDomain=authored; neutral.OnPointerExit(null); }
            } finally { Build.AllowedDomains=domains;Stats.Points=points; }
        }

        static void ForkStateProof()
        {
            const string proof = "lookproof.fork";
            float move = Stats.MoveSpeed, attackSpeed = Stats.AttackSpeed;
            float guard = Forks.DamageTaken, healing = Forks.Healing, rate = Forks.CooldownRate;
            var marked = new GameObject("Fork mark proof");
            marked.SetActive(false);
            var foe = marked.AddComponent<Enemy>();
            try
            {
                Forks.Guard(proof, .8f, 1f);
                Forks.Haste(proof, 1.15f, 1f);
                Forks.Fury(proof, 1.2f, 1f);
                Forks.Quicken(proof, 1.3f, 1f);
                Forks.Mend(proof, 1.25f, 1f);
                Forks.Untouchable(proof, 1f);
                Forks.Expose(foe, proof, 2f, 1f, true, "shatterblow");
                Forks.CritMark(foe, proof, 1f, "cleave");

                Check(Mathf.Approximately(Forks.DamageTaken, guard * .8f), "Guard");
                Check(Mathf.Approximately(Stats.MoveSpeed, move * 1.15f), "Haste");
                Check(Mathf.Approximately(Stats.AttackSpeed, attackSpeed * 1.2f), "Fury");
                Check(Mathf.Approximately(Forks.CooldownRate, rate * 1.3f), "Quicken");
                Check(Mathf.Approximately(Forks.Healing, healing * 1.25f), "Mend");
                Check(Forks.IsUntouchable && Hero.I.Invulnerable, "Untouchable");
                Check(Forks.HitMultiplier(foe, "cleave") == 1f && Forks.HitMultiplier(foe, "shatterblow") == 2f &&
                    Forks.HitMultiplier(foe, "shatterblow") == 1f, "Expose routing and consumption");
                Check(Forks.ForcesCrit(foe, "cleave") && !Forks.ForcesCrit(foe, "shatterblow"), "CritMark routing");

                var build = new Build();
                Forks.DebugTake(build, "cleave", ForkSide.A, "relentless");
                Forks.DebugTake(build, "gravecircle", ForkSide.B, "hungryground");
                Check(Forks.FirstCast(build.attack) && !Forks.FirstCast(build.attack), "FirstCast");
                var json = JsonUtility.ToJson(Carry.Capture(build));
                var restored = new Build();
                JsonUtility.FromJson<Carry>(json).Restore(restored);
                Check(restored.attack.fork == ForkSide.A && restored.attack.side.SetEquals(new[] { "cleave.a.relentless" }) &&
                    !Forks.FirstCast(restored.attack), "carry attack");
                var circle = restored.Owned("gravecircle");
                Check(circle?.fork == ForkSide.B && circle.side.SetEquals(new[] { "gravecircle.b.hungryground" }) &&
                    Forks.FirstCast(circle), "carry skill");
            }
            finally
            {
                Forks.Guard(proof, 1f, 0f);
                Forks.Haste(proof, 1f, 0f);
                Forks.Fury(proof, 1f, 0f);
                Forks.Quicken(proof, 1f, 0f);
                Forks.Mend(proof, 1f, 0f);
                Forks.Untouchable(proof, 0f);
                Destroy(marked);
            }
            Debug.Log("[LookProof] Fork modifiers and v7 carry round trip checked.");

            static void Check(bool passed, string name)
            {
                if (!passed) throw new InvalidOperationException("Fork proof failed: " + name);
            }
        }

        IEnumerator ForkHands(System.Random rng)
        {
            int forks = 0, sideCards = 0;
            foreach (var definition in Forks.Defs)
            {
                var demo = new Build();
                if (definition.skill != demo.attack.def.id)
                    demo.skills.Add(new OwnedSkill { def = BuildData.Skill(definition.skill) });
                var skill = demo.Owned(definition.skill);
                int remaining = Forks.Gate - 1;
                foreach (var track in SkillTracks.Get(skill).tracks)
                {
                    int take = Math.Min(remaining, track.cap);
                    skill.up[track.index] = take;
                    remaining -= take;
                }
                if (demo.RollOffers(rng, only: CardKind.Fork).Any(o => o.kind == CardKind.Fork))
                    throw new InvalidOperationException("Fork available before its gate: " + definition.skill);
                var open = SkillTracks.Get(skill).tracks.First(track => skill.up[track.index] < track.cap);
                skill.up[open.index]++;
                skill.Relevel();

                var filtered = demo.RollOffers(rng, only: CardKind.Fork);
                if (filtered.Count != 3 || filtered[0].fork != ForkSide.A || filtered[1].fork != ForkSide.B || !filtered[2].filler)
                    throw new InvalidOperationException("Missing fork pair with its Field Dressing fallback for " + definition.skill);
                var hand = Enumerable.Range(0, 256).Select(_ => demo.RollOffers(rng))
                    .FirstOrDefault(offers => offers.Count == 3 && offers[0].kind == CardKind.Fork &&
                        offers[2].kind == CardKind.NewSkill && offers[2].skill != skill.def);
                if (hand == null) throw new InvalidOperationException("Unable to stage a fork with a normal card for " + definition.skill);
                demo.Apply(hand[2]);
                if (skill.fork != ForkSide.None || demo.RollOffers(rng, only: CardKind.Fork)[0].kind != CardKind.Fork)
                    throw new InvalidOperationException("Passing a pair closed a side: " + definition.skill);
                var views = hand.Select(o => o.view).ToList();
                if (definition.skill is "cleave" or "rimestomp" or "bonebreaker")
                    yield return Hand(views, "fork_" + definition.skill);
                else yield return ForkFit(views);
                forks += 2;

                foreach (var fork in hand.Take(2))
                {
                    skill.fork = ForkSide.None;
                    skill.side.Clear();
                    demo.Apply(fork);
                    demo.Apply(hand[fork.fork == ForkSide.A ? 1 : 0]);
                    if (skill.fork != fork.fork || demo.RollOffers(rng, only: CardKind.Fork)[0].kind == CardKind.Fork)
                        throw new InvalidOperationException("Closed side reopened for " + definition.skill);
                    var current = Forks.PickedSide(skill);
                    var offered = new List<CardView>();
                    for (int i = 0; i < current.cards.Length + (current.last != null ? 1 : 0); i++)
                    {
                        var side = demo.RollOffers(rng, only: CardKind.Side).FirstOrDefault(o => o.skill == skill.def);
                        if (side == null || i < current.cards.Length && side.sideCard == current.last ||
                            i == current.cards.Length && side.sideCard != current.last)
                            throw new InvalidOperationException("Wrong side card order for " + definition.skill);
                        offered.Add(side.view);
                        demo.Apply(side);
                    }
                    if (demo.RollOffers(rng, only: CardKind.Side).Any(o => o.skill == skill.def))
                        throw new InvalidOperationException("A taken side card returned: " + definition.skill);
                    while (offered.Count > 0)
                    {
                        int shown = Math.Min(3, offered.Count);
                        yield return ForkFit(offered.GetRange(0, shown));
                        offered.RemoveRange(0, shown);
                        sideCards += shown;
                    }
                }
            }
            if (forks != 30 || sideCards != 92)
                throw new InvalidOperationException($"Expected 30 fork cards and 92 side cards, got {forks} and {sideCards}.");
            Debug.Log($"[LookFit] checked {forks} fork cards and {sideCards} side cards.");
        }

        IEnumerator ForkFit(List<CardView> cards)
        {
            GM.I.OfferChoice(cards, _ => { });
            yield return null;
            foreach (var card in GMUIRoot.Instance.levelUp.cards.Take(cards.Count)) Fits(card);
            GameRequests.ChooseCard.Invoke(0);
        }

        static Enemy Body(EnemyKind kind,Vector3 p)
        {
            var hp=Hero.I.transform.position;
            if (NavGrid.I!=null && NavGrid.I.Snap(p,4,out var ground)) p=ground;
            return Horde.I.Spawn(kind,p,Quaternion.LookRotation(Vector3.ProjectOnPlane(hp-p,Vector3.up).normalized),false,100,.01f);
        }
        static void Crowd(int target)
        {
            var hp=Hero.I.transform.position;int have=Enemy.All.Count(e=>e && e.Alive);
            for(int i=have;i<target;i++) {
                float angle=i*2.399963f;
                if (!Body(Battle.I.kHorde,hp+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*(3+i%6)))
                    throw new InvalidOperationException("Could not stage body "+i);
            }
        }
        IEnumerator Storm()
        {
            var attack=Battle.Build.attack;
            if (attack.def.id!="bolt" || SkillTracks.Get(attack)==null) throw new InvalidOperationException("Merge the Sorcerer lane before Storm");
            attack.mastery=attack.capstone=attack.evolved=true; attack.up[SkillTracks.Extra]=1; attack.Relevel();
            int peak=0,frames=0,volley=0,maxBodies=0;
            var frameMs=new List<float>();
            float start=Battle.I.time;
            while (Battle.I && !Battle.I.over && Battle.I.time-start<25f) {
                yield return null;
                if (GameState.Flow!=FlowState.Battle) continue;
                Crowd(110);
                int bodies=Enemy.All.Count(e=>e && e.Alive);
                if (bodies<110) continue;
                maxBodies=Math.Max(maxBodies,bodies);
                frameMs.Add(Time.unscaledDeltaTime*1000);
                frames++; peak=Math.Max(peak,FxPool.LiveCount);
                int bolts=0;
                foreach (var item in FxPool.LiveFrom(0)) if (item.key=="bolt") bolts++;
                volley=Math.Max(volley,bolts);
            }
            frameMs.Sort();
            if (frames>0) Debug.Log(FormattableString.Invariant($"[LookFrameTime] storm crowdMax={maxBodies} meanMs={frameMs.Average():F3} p99Ms={frameMs[(int)((frames-1)*.99)]:F3}"));
            Debug.Log($"[LookStress] frames110={frames} maxBolts={volley} fxPeak={peak} budget={FxPool.Budget}");
            if (frames<30 || volley<3 || FxPool.Budget!=220 || peak>=FxPool.Budget)
                throw new InvalidOperationException("Missing live Bolt Storm or pool headroom");
        }
        IEnumerator Sound()
        {
            var ids=HeroKit.Current.ranged ? Sorcerer : Knight;
            var attack=Battle.Build.attack;
            if (Forks.UsesForks(attack.def.id))
                Forks.DebugTake(Battle.Build, attack.def.id, ForkSide.B, "longreach", "breakingwave", "quickverdict", "last");
            else
            {
                attack.mastery=attack.capstone=attack.evolved=true;
                attack.up[SkillTracks.Extra]=1;
            }
            attack.Relevel();
            Belt(ids,true);
            float start=Battle.I.time;
            while (Battle.I && !Battle.I.over && Battle.I.time-start<35) yield return null;
            if (!HeroKit.Current.ranged && Battle.I && !Battle.I.over) Belt(Knight.Skip(6),true);
            float last=start;
            while (Battle.I && !Battle.I.over) {
                last=Battle.I.time;
                yield return null;
            }
            Debug.Log("[LookSound] hero="+HeroKit.Current.id+" holdSeconds="+(last-start));
            GMAudio.CloseCaptureLog();
        }

        // Includes existing and tiered section 9 effects. Tests exercise the same serialized lookup that gameplay uses.
        static readonly string[] EffectsList=("swing_sword swing_axe swing_greatsword mace_ring k_wave crack crack_evo "+
            "t_rime_arc frost_hit zone_frost t_shatter_chop t_shatter_ice burst_frost t_mark_prick sword_thrust curse_hit curse_mark "+
            "t_leap_dash t_leap_slash burst_hex k_slash_blood hit_axe_blood bleed_drip t_bone_kick hit_gs_push bone_hit "+
            "t_quake_ring bone_burst gs_dust_wave harvest harvest_t2 harvest_t3 t_stomp_ring frozen_snap t_doom_hit "+
            "t_cry_ring t_cry_aura bone_chips bolt_cast bolt bolt_hit bolt_burst "+
            "lance_cast missile_frost missile_frost_t2 missile_frost_t3 missile_frost_evo nova_frost frost_cast zone_frost_tick zone_frost_end "+
            "hex_cast missile_hex bone_cast missile_bone glyph_set glyph_go ray_blood blood_cast burst_blood tide_push tide_pull "+
            "ward_iron ward_iron_t2 ward_iron_end burst_iron zone_hex zone_hex_t2 zone_hex_t3 zone_hex_tick zone_hex_end "+
            "ward_blood ward_blood_t2 ward_blood_t3").Split(' ');

        IEnumerator Effects()
        {
            var cam=GM.I.cam;var hero=Hero.I.transform;
            Vector3 ahead=Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized;
            Vector3 right=Vector3.Cross(Vector3.up,ahead);
            var captain=Body(Battle.I.kCaptain,hero.position-right*2.5f+ahead*2);
            var enraged=Body(Battle.I.kHorde,hero.position+right*2.5f+ahead*2);
            enraged.enraged=true;GMFxPursuit.Enrage(enraged);
            var ground=GMFxGround.Light(hero.position+right*5,6,false);
            yield return new WaitForSecondsRealtime(.6f);
            Vector3 battleCam=cam.transform.position;Quaternion battleRot=cam.transform.rotation;
            float fov=cam.fieldOfView;
            var rig=cam.GetComponent<CameraRig>(); if(rig) rig.enabled=false;
            GM.I.enabled=false;Time.timeScale=0;
            foreach (var key in EffectsList) {
                bool low=key.Contains("ring") || key.Contains("zone") || key.Contains("ward") || key.Contains("burst") ||
                    key.Contains("stomp") || key.StartsWith("glyph") || key.StartsWith("tide") || key.Contains("harvest") || key.Contains("crack");
                Vector3 pos=hero.position+ahead*1.25f+Vector3.up*(low ? .08f : 1f);
                if (key is "ray_blood" or "tide_push" or "burst_blood") pos=hero.position+Vector3.up*(key=="ray_blood" ? 1.1f : .08f);
                var go=FxPool.Play(key,pos,Quaternion.LookRotation(ahead),key=="burst_blood" ? 3 : 1,10);
                if(!go) throw new InvalidOperationException("Unregistered FX "+key);
                var systems=go.GetComponentsInChildren<ParticleSystem>();
                float best=.14f,bestArea=0;int peak=0;
                var particles=new ParticleSystem.Particle[systems.Length==0 ? 0 : systems.Max(p=>p.main.maxParticles)];
                // Rank samples by visible particle area and opacity. A burst of newly born,
                // zero-size particles is often the frame with the largest particle count.
                foreach(var p in systems) { p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);p.useAutoRandomSeed=false;p.randomSeed=8037; }
                foreach(float t in new[]{.035f,.06f,.09f,.14f,.21f,.32f,.45f,.55f,.85f,1.2f}) {
                    int count=0; float area=0;
                    foreach(var p in systems) {
                        p.Simulate(t,false,true);
                        int n=p.GetParticles(particles); count+=n;
                        for(int j=0;j<n;j++) {
                            var size=particles[j].GetCurrentSize3D(p);
                            area+=Mathf.Max(size.x*size.y,size.x*size.z,size.y*size.z)*particles[j].GetCurrentColor(p).a/255f;
                        }
                    }
                    if(area>bestArea) {bestArea=area;peak=count;best=t;}
                }
                foreach(var p in systems) p.Simulate(best,false,true);
                cam.transform.SetPositionAndRotation(battleCam,battleRot);cam.fieldOfView=fov;
                yield return Photo(key+"_battle");
                var rot=Quaternion.LookRotation(ahead)*Quaternion.Euler(29,0,0);
                cam.transform.SetPositionAndRotation(pos-rot*Vector3.forward*(key=="ray_blood" ? 13 : 7),rot);cam.fieldOfView=42;
                yield return Photo(key+"_close");
                Debug.Log($"[LookFrame] {key} time={best:F2} particles={peak} systems={systems.Length} captain={captain.name}");
                go.SetActive(false);FxPool.Stop(go,0);FxPool.Tick();
            }
            GMFxGround.Fade(ground);Time.timeScale=1;
        }
    }
}
#endif
