#if GM_SANDBOX
using System;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class GM
    {
        void StartSandbox()
        {
            // Boot still provides the normal camera, audio and combat resources.
            // The arena supplies its own HUD and never opens the campaign screens.
            if (GMUIRoot.Instance) GMUIRoot.Instance.gameObject.SetActive(false);
            HeroKit.Configure(Array.Empty<string>());
            Hero.LegacyAnim = false;
            Hero.RunVariant = "c";
            campaign = new Campaign();
            campaign.build.level = 15;
            campaign.build.attack.mastery = true; // Cleave is the weapon's mastery.
            campaign.build.attack.Relevel();
            foreach (var id in SandboxArena.Hotbar)
                AutoPilotStep8Knight.HoldForTest(campaign.build, id);
            EquipSandboxWeapon(Weapons.KnightGreatswordItem);
            Battle.Quiet = true;
            Hero.ClipInvulnerable = true;
            StartCoroutine(Load("Battle_ColdHarrow", () =>
            {
                StartBattle();
                battle.gameObject.AddComponent<SandboxArena>().Begin(battle);
            }));
        }

        internal void EquipSandboxWeapon(string id)
        {
            if (id != Weapons.KnightGreatswordItem)
                throw new ArgumentException("The Knight sandbox equips the greatsword.", nameof(id));
            if (Gear.Worn(GearSlot.Weapon)?.id == id) return;
            var piece = Gear.Resolve(id, "equip") ?? Gear.NewPiece(id, 0, "Knight sandbox");
            if (!Gear.Equip(piece.uid)) throw new InvalidOperationException("Could not equip the Knight's greatsword.");
            if (battle && Hero.I) GearInBattle();
        }
    }

    public partial class Hero
    {
        OwnedSkill sandboxRequest, reportedWait;

        internal void SandboxFire(OwnedSkill skill)
        {
            string id = skill.def.id;
            if (Dead) { SandboxCastTrace.Skip(id, "Hero is down"); return; }
            if (id == "harvest")
            {
                Abilities.TestFire(this, skill, transform.forward);
                return;
            }
            if (queuedTechnique != null)
            {
                SandboxCastTrace.Skip(id, "Queued: " + queuedTechnique.def.name);
                return;
            }
            if (state == State.Dodge || Time.time < afterRoll || Stepping)
            {
                SandboxCastTrace.Skip(id, "Movement lock");
                return;
            }
            sandboxRequest = queuedTechnique = skill;
            // TryStartAction consumes the request in the normal free or animation cancel window.
        }

        internal void TraceQueueWait()
        {
            if (reportedWait == queuedTechnique) return;
            reportedWait = queuedTechnique;
            SandboxCastTrace.Skip(queuedTechnique.def.id, "Animation lock (queued)");
        }

        internal void SandboxStopAuto()
        {
            Techniques.ClearQueue();
            if (queuedTechnique == null || queuedTechnique == sandboxRequest) return;
            SandboxCastTrace.Skip(queuedTechnique.def.id, "Auto switched off", nameof(SandboxStopAuto));
            queuedTechnique = reportedWait = null;
        }

        internal void SandboxRevive()
        {
            Hp = HpMax;
            ToFree(.15f);
            Publish();
        }
    }

    public partial class Battle
    {
        internal void PrepareSandbox()
        {
            // Quiet keeps the director, rewards and end conditions asleep. Install just
            // the real Purge captain's rules so its arrival, guard AI and calls can run.
            ConfigurePurge();
            GameState.ObjectiveText = "";
            nav?.TickFlow(Hero.I.transform.position);
        }

        internal void ClearSandboxFoes()
        {
            ResetSandboxHorde();
            pendingCalls.Clear();
            captainSlain = true;
            purgeCaptain = null;
            GameState.CaptainCame = false;
            GameState.BossName = null;
            GameState.Boss01 = -1f;
            Array.Clear(purgeGuardRank, 0, purgeGuardRank.Length);
            sweeping = true;
            try { horde.KillAll(true); }
            finally { sweeping = false; }
        }

        bool SandboxSpot(Vector3 desired, out Vector3 spot)
        {
            spot = desired;
            if (nav == null) return false;
            return nav.Snap(desired, 2f, out spot) && nav.Reached(spot) && PurgeBodyFits(spot)
                && Flat(spot - Hero.I.transform.position).sqrMagnitude >= 1.5f * 1.5f;
        }

        internal int RespawnSandboxCrowd()
        {
            ClearSandboxFoes();
            var hero = Hero.I.transform;
            int count = 0;
            for (int i = 0; i < 80 && count < 20; i++)
            {
                // A forward group for the leap and a close ring for strikes.
                float angle = i < 6 ? -20f + i * 8f : (i - 6) * 137.5f;
                float distance = i < 6 ? 6f + i % 2 : 2f + (i % 5) * .65f;
                var offset = Quaternion.Euler(0, angle, 0) * hero.forward * distance;
                if (SandboxSpot(hero.position + offset, out var p) &&
                    horde.Spawn(kHorde, p, Look(p), false, HpMul(), DmgMul())) count++;
            }
            return count;
        }

        internal string SpawnSandboxCaptain()
        {
            if (purgeCaptain && purgeCaptain.Alive && !captainSlain) return "Captain already on the field";
            if (pendingCalls.Count > 0) return "Captain's last wave is still rising";
            var hero = Hero.I.transform;
            for (int i = 0; i < 16; i++)
            {
                var offset = Quaternion.Euler(0, i * 22.5f, 0) * hero.forward * 9f;
                if (!SandboxSpot(hero.position + offset, out purgeGate)) continue;
                if (LiveBodies() + 3 > crowdCap) return "Clear space for the captain and guards";
                ArriveSandboxCaptain();
                return "Captain and guards have arrived";
            }
            return "No clear ground for the captain";
        }

        void ArriveSandboxCaptain()
        {
            for (int slot = 0; slot < purgeGuardRank.Length; slot++)
            {
                var oldGuard = purgeGuardRank[slot];
                if (oldGuard && oldGuard.purgeGuardSlot == slot + 1) oldGuard.purgeGuardSlot = 0;
                purgeGuardRank[slot] = null;
            }
            rallyMoveUntil = 0;
            callsQueued = callsRaised = 0;
            captainSlain = false;
            ArrivePurgeCaptain();
        }

        internal bool SandboxCaptainSummoning => purgeCaptain && HoldingPurgeSummon(purgeCaptain);
    }
}
#endif
