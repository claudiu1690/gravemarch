using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 19 (brief r19_gear, section 3): the relics' signature effects that hang off the roll and the kill. The swing ones
    /// (Oathbreaker, Champion's Greatblade, Ironoath Bulwark, Margrave's Gauntlets) live in Hero.Strike, the hit ones (Black
    /// Verdict Signet) in Skills.HitOne, Colossus Heart in Hero.TakeHit, Winter's Last Breath's damage bonus in Enemy.Hurt and
    /// the Crown's in Stats.Damage.
    public static class Relics
    {
        /// The Reeve's Spurs: each roll heals. Winter's Last Breath: the roll leaves frost for 3 s that Chills foes.
        public static void OnRoll(Hero h, Vector3 dir)
        {
            if (Gear.Relic("reeves_spurs") >= 0) h.Heal(h.HpMax * Gear.Sig("reeves_spurs") * 0.01f);
            if (Gear.Relic("winters_last_breath") >= 0)
            {
                Vector3 o = h.transform.position;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = o + dir * (1.1f * i);
                    FxPool.Play("zone_frost_tick", p + Vector3.up * 0.05f, Quaternion.identity, 0.45f, 3f);
                    for (int k = 0; k < 6; k++) Battle.After(0.15f * i + 0.5f * k, () => Skills.Area(p, 1.6f, 0f, p, null, chill: 1));
                }
            }
        }

        /// Crown of the Pale Warden (a special falls: a damage window) and Marrow Reliquary (a kill may throw a bone shard).
        public static void OnKill(Enemy e)
        {
            var k = e.kind;
            if ((k.captain || k.elite || k.warden) && Gear.Relic("crown_pale_warden") >= 0) Stats.CrownUntil = Time.time + 10f;
            if (Gear.Relic("marrow_reliquary") >= 0 && Random.value < Gear.Sig("marrow_reliquary") * 0.01f && Hero.I && Horde.I)
            {
                var t = Horde.I.Nearest(e.Pos, 12f, e);
                if (t)
                {
                    var shards = Battle.Build?.Owned("shards") ?? new OwnedSkill { def = BuildData.Skill("shards") };
                    Vector3 d = t.Pos - e.Pos; d.y = 0;
                    Missile.Fire(shards, e.Pos + Vector3.up, d.normalized, Skills.Base(Hero.I) * 0.6f, false);
                    Battle.ReportDamage("Marrow Reliquary", 0f);
                }
            }
        }

        /// Winter's Last Breath: frozen foes take more damage from everything.
        public static float FrozenTaken(Enemy e) => e.Frozen && Gear.Relic("winters_last_breath") >= 0 ? 1f + Gear.Sig("winters_last_breath") * 0.01f : 1f;
    }
}
