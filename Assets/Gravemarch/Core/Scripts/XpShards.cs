using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravemarch.Core
{
    // Storm strikes fix (2026-12-09)
    internal sealed class XpShards : MonoBehaviour
    {
        const int Capacity = 150;
        const float Reach = 3.5f;
        static readonly int ColorLight = Shader.PropertyToID("_ColorLight");
        static readonly Color AmberLight = new(1.05f, .62f, .22f);

        sealed class Shard
        {
            public Transform visual;
            public MeshRenderer facets;
            public TrailRenderer trail;
            public Vector3 ground, launch;
            public float duration, elapsed, pullAt, phase;
            public int amount;
        }

        readonly List<Shard> field = new(Capacity);
        readonly Stack<Shard> pool = new(Capacity);
        Battle battle;
        readonly MaterialPropertyBlock glint = new();
        Material crystal, streak;
        Mesh gem;
        int line, battleNumber, target, levelStart;
        long gained;
        double factor, xpFraction;
        bool namedBattle;
        int namedTarget, issued, escortXp;
        double escortWorth, expectedEscortXp;
        bool sweeping;

        internal int NamedWorth { get; private set; }
        internal bool KeepVictory { get; private set; }
        // Difficulty polish (2026-12-09)
        internal static event Action<Hero> PickedUp;
        // Test bots only (2026-12-19): the live field and a read-only list of shards still on the ground.
        internal static XpShards Live { get; private set; }

        internal int GroundShards(List<Vector3> into)
        {
            into.Clear();
            if (sweeping) return 0;
            foreach (var shard in field) if (shard.duration <= 0f) into.Add(shard.ground);
            return into.Count;
        }

        internal void Begin(Battle owner, int battleLine, int level, double xpFactor, int namedWorth)
        {
            battle = owner;
            Live = this;
            line = battleLine;
            battleNumber = MarchWaves.BattleNumber;
            target = MarchWaves.ExperienceTarget(battleNumber);
            levelStart = level;
            factor = xpFactor;
            NamedWorth = namedWorth;
            namedBattle = MarchWaves.Current.HasNamedWave;
            if (namedBattle)
            {
                namedTarget = MarchWaves.Storm ? Mathf.RoundToInt(target * MarchWaves.StormDensity) : target;
                escortWorth = MarchWaves.NamedEscortWorth(namedTarget);
                // Use half the enrage window as the reference for an ordinary named clear.
                expectedEscortXp = escortWorth * MarchWaves.ExpectedNamedEscortKills / 2d;
            }
            Battle.Finished = (Action<RunResult>)Report + Battle.Finished;

            crystal = new Material(Shader.Find("Gravemarch/FX/Facet")) { name = "XP shard amber" };
            crystal.SetColor(ColorLight, AmberLight);
            crystal.SetColor("_ColorMid", new Color(.67f, .28f, .06f));
            crystal.SetColor("_ColorDark", new Color(.28f, .09f, .025f));
            crystal.SetColor("_RimColor", new Color(.45f, .23f, .07f));
            streak = new Material(Shader.Find("Gravemarch/FX/Sprite")) { name = "XP pickup streak" };
            streak.SetColor("_ColorCore", new Color(1.2f, .68f, .25f));
            streak.SetFloat("_Alpha", .55f);
            gem = MakeGem();
        }

        // One shared mesh with a skewed crown and six facets around its middle.
        static Mesh MakeGem()
        {
            const int Sides = 6;
            var vertices = new Vector3[Sides * 2 + 2];
            var colors = new Color32[vertices.Length];
            var triangles = new int[Sides * 12];
            vertices[^2] = new Vector3(.14f, .60f, -.09f);
            vertices[^1] = new Vector3(-.08f, -.59f, .05f);
            int triangle = 0;
            for (int i = 0; i < Sides; i++)
            {
                float angle = i * (2f * Mathf.PI / Sides);
                var radial = new Vector3(Mathf.Cos(angle) * .42f, 0f, Mathf.Sin(angle) * .32f);
                int next = (i + 1) % Sides, crown = i + Sides, nextCrown = next + Sides;
                vertices[i] = radial + Vector3.down * .18f;
                vertices[crown] = radial * .84f + new Vector3(.04f, .25f, -.035f);
                triangles[triangle++] = i; triangles[triangle++] = crown; triangles[triangle++] = next;
                triangles[triangle++] = next; triangles[triangle++] = crown; triangles[triangle++] = nextCrown;
                triangles[triangle++] = crown; triangles[triangle++] = vertices.Length - 2; triangles[triangle++] = nextCrown;
                triangles[triangle++] = next; triangles[triangle++] = vertices.Length - 1; triangles[triangle++] = i;
            }
            Array.Fill(colors, new Color32(255, 255, 255, 255));
            var mesh = new Mesh { name = "XP shard crystal", vertices = vertices, colors32 = colors, triangles = triangles };
            mesh.UploadMeshData(true);
            return mesh;
        }

        internal void Drop(Enemy foe, int worth, bool allowUndertow = true)
        {
            if (worth <= 0) return;
            // The quota waves in named battles have a smaller premium for tougher units.
            double unitWorth = namedBattle ? 1d + .10d * Math.Min(worth - 1, 4) : worth;
            DropScaled(foe, unitWorth * factor, allowUndertow);
        }

        internal void DropNamedEscort(Enemy foe) => escortXp += DropScaled(foe, escortWorth, allowUndertow: true);

        internal void DropNamedFoe(Enemy foe)
        {
            // Count every issued shard, including those still on the ground. The bounty absorbs
            // most of the variance in escort XP and always pays at least a tenth of the target.
            double clearTarget = namedTarget + (escortXp - expectedEscortXp) / 3d;
            DropScaled(foe, Math.Max(namedTarget * .10d, clearTarget - issued), allowUndertow: false);
        }

        int DropScaled(Enemy foe, double worth, bool allowUndertow)
        {
            if (sweeping) return 0;
            // Round with a carry so fractional kills retain their total worth.
            double scaled = worth + xpFraction;
            int amount = (int)Math.Floor(scaled + .5d);
            xpFraction = scaled - amount;
            if (amount <= 0) return 0;
            issued += amount;

            Vector3 at = foe.Pos;
            var sorcerer = SorcererCombat.Active;
            float pullAt = allowUndertow && sorcerer ? sorcerer.MarchShardPullAt(at) : 0f;
            at.y = Horde.GroundY(at, at.y) + .28f;
            if (field.Count == Capacity)
            {
                Shard nearest = null;
                float distance = float.PositiveInfinity;
                foreach (var existing in field)
                {
                    float candidate = (existing.visual.position - at).sqrMagnitude;
                    if (candidate >= distance) continue;
                    nearest = existing;
                    distance = candidate;
                }
                nearest.amount += amount;
                if (pullAt > 0f && (nearest.pullAt <= 0f || pullAt < nearest.pullAt)) nearest.pullAt = pullAt;
                Size(nearest);
                return amount;
            }

            var shard = pool.Count > 0 ? pool.Pop() : Create();
            shard.amount = amount;
            shard.ground = at;
            shard.pullAt = pullAt;
            shard.duration = shard.elapsed = 0f;
            shard.phase = at.x * 2.37f + at.z * 1.76f;
            shard.visual.position = at;
            Animate(shard, Time.time);
            Size(shard);
            shard.visual.gameObject.SetActive(true);
            field.Add(shard);
            return amount;
        }

        Shard Create()
        {
            var go = new GameObject("XP shard");
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            var shard = new Shard { visual = go.transform };
            go.AddComponent<MeshFilter>().sharedMesh = gem;
            var face = shard.facets = go.AddComponent<MeshRenderer>();
            face.sharedMaterial = crystal;
            face.shadowCastingMode = ShadowCastingMode.Off;
            face.receiveShadows = false;
            var trail = shard.trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = streak;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.time = .10f;
            trail.minVertexDistance = .04f;
            trail.endWidth = .015f;
            trail.endColor = new Color(1f, 1f, 1f, 0f);
            trail.emitting = false;
            return shard;
        }

        static void Size(Shard shard)
        {
            float width = shard.amount < 4 ? .25f : shard.amount < 30 ? .36f : .54f;
            shard.visual.localScale = new Vector3(width, width * 1.15f, width);
            shard.trail.startWidth = width * .4f;
        }

        void Animate(Shard shard, float now)
        {
            shard.visual.rotation = Quaternion.Euler(22f, now * 68f + shard.phase * Mathf.Rad2Deg, -14f);
            float shine = Mathf.Pow(.5f + .5f * Mathf.Sin(now * 3.2f + shard.phase), 6f);
            glint.SetColor(ColorLight, Color.Lerp(AmberLight, new Color(1.9f, 1.18f, .49f), shine));
            shard.facets.SetPropertyBlock(glint);
        }

        internal int SettleKeepVictory(Hero hero)
        {
            KeepVictory = true;
            BeginSweep(hero.transform.position + Vector3.up);
            int amount = 0;
            foreach (var shard in field) amount += shard.amount;
            return amount;
        }

        void BeginSweep(Vector3 chest)
        {
            sweeping = true;
            foreach (var shard in field)
            {
                float duration = KeepVictory ? .24f : Mathf.Lerp(.24f, .78f,
                    Mathf.Clamp01(Vector3.Distance(shard.visual.position, chest) / 40f));
                Launch(shard, duration);
            }
        }

        static void Launch(Shard shard, float duration)
        {
            shard.launch = shard.visual.position;
            shard.duration = duration;
            shard.elapsed = 0f;
            if (shard.trail) shard.trail.emitting = true;
        }

        internal int Tick(Hero hero, float dt, bool victory, out bool arrived)
        {
            arrived = false;
            if (field.Count == 0) return 0;
            Vector3 feet = hero.transform.position, chest = feet + Vector3.up;
            if (victory && !sweeping) BeginSweep(chest);
            float now = Time.time;
            int xp = 0;
            for (int i = field.Count - 1; i >= 0; i--)
            {
                var shard = field[i];
                Animate(shard, now);
                if (shard.duration <= 0f)
                {
                    bool pulled = shard.pullAt > 0f && now >= shard.pullAt;
                    if (!pulled && (feet - shard.ground).sqrMagnitude > Reach * Reach)
                    {
                        float bob = .05f * Mathf.Sin(now * 6f + shard.ground.x);
                        shard.visual.position = shard.ground + Vector3.up * bob;
                        continue;
                    }
                    Launch(shard, .24f);
                }

                shard.elapsed += dt;
                float t = Mathf.Clamp01(shard.elapsed / shard.duration);
                shard.visual.position = Vector3.Lerp(shard.launch, chest, t * t)
                    + Vector3.up * (.22f * Mathf.Sin(Mathf.PI * t));
                if (t < 1f) continue;

                arrived = true;
                if (!KeepVictory) xp += shard.amount;
                Recycle(i, shard);
                PickedUp?.Invoke(hero);
            }
            return xp;
        }

        void Recycle(int index, Shard shard)
        {
            if (shard.trail)
            {
                shard.trail.emitting = false;
                shard.trail.Clear();
            }
            shard.visual.gameObject.SetActive(false);
            int last = field.Count - 1;
            field[index] = field[last];
            field.RemoveAt(last);
            pool.Push(shard);
        }

        internal void Credit(int xp) => gained += xp;

        void Report(RunResult result)
        {
            if (Battle.I != battle) return;
            Battle.Finished -= Report;
            int missed = KeepVictory ? 0 : field.Count;
            Debug.Log($"[XpBattle] line={line} xpGained={gained} levelStart={levelStart} levelEnd={result.level} shardsMissed={missed} battle={battleNumber} target={target}");
        }

        void OnDestroy()
        {
            Battle.Finished -= Report;
            if (Live == this) Live = null;
            if (crystal) Destroy(crystal);
            if (streak) Destroy(streak);
            if (gem) Destroy(gem);
        }
    }

    public partial class SorcererCombat
    {
        // Undertow still pulls eligible drops after its one-second delay, through the shard pickup.
        internal float MarchShardPullAt(Vector3 position) =>
            Time.time < undertowUntil && Caster && !Caster.Dead && (position - Origin).sqrMagnitude <= 64f
                ? undertowUntil : 0f;
    }
}
