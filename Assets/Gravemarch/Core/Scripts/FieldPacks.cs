using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class Battle
    {
        internal sealed class FieldPack
        {
            internal int id;
            internal Vector3 home;
            internal bool patrol, alert, returning, captain, marching;
            internal bool placeGuard, namedPost, entryPack;
            internal float lastSeen, relayAt;
            internal readonly List<Enemy> members = new(4);
            internal int Living
            {
                get
                {
                    int count = 0;
                    foreach (var e in members) if (e && e.pack == this && e.Alive) count++;
                    return count;
                }
            }
        }

        internal BattlePlan.PackSettings PackRules => purge ? purgePackRules : BattlePlan.Current.Packs;
        internal readonly List<FieldPack> field = new();
        readonly List<Vector3> fieldCells = new();
        readonly RaycastHit[] fieldHits = new RaycastHit[32];
        FieldPack captainPack;
        Enemy fieldCaptain;
        int packSerial;
        float nextRefill, nextSight, lastClear = -1f;
        internal int PlacedTotal { get; private set; }
        internal int PlacedDead { get; private set; }
        internal int FieldIdle
        {
            get
            {
                int n = 0;
                foreach (var pack in field) if (!pack.alert && !pack.returning) n += pack.Living;
                return n;
            }
        }
        internal int FieldChasing
        {
            get
            {
                int n = 0;
                foreach (var pack in field) if (pack.alert) n += pack.Living;
                return n;
            }
        }
        internal Vector3 CaptainHome => captainPack != null ? captainPack.home : captainSpot;
        internal int LargestPull { get; private set; }
        internal int FieldGapCount { get; private set; }
        internal float ShortestGap { get; private set; } = float.PositiveInfinity;
        internal float LongestGap { get; private set; }
        internal float GapSum { get; private set; }

        void FieldLog(System.FormattableString message) =>
            Debug.Log((purge ? "[Purge] " : "[B1] ") + System.FormattableString.Invariant(message));

        void PlaceField()
        {
            if (AutoPilot.I && AutoPilot.Seed >= 0) Random.InitState(AutoPilot.Seed);
            nextRefill = PackRules.refillEvery;
            if (nav == null) { Debug.LogError("[B1] no walk grid for placed packs"); return; }
            for (int i = 0; i < nav.w * nav.h; i++)
                if (nav.IsWalk(i) && nav.Reached(nav.Centre(i))) fieldCells.Add(nav.Centre(i));
            // Twelve homes, including the marked Captain and his two guards. Reserve his site
            // after composing the three foreground packs. Half the homes have a walk track.
            var near = new (Vector3 home, Vector3 leg, Vector3 spread)[3];
            var reserved = new List<Vector3>(3);
            for (int layout = 0; layout < 12 && reserved.Count < 3; layout++)
            {
                reserved.Clear();
                for (int side = 0; side < near.Length; side++)
                {
                    if (!FindPackSite(side == 0 ? 2 : 1, side, true, false, false, layout % 2 == 0 ? 1 : -1,
                        reserved, out near[side])) break;
                    reserved.Add(near[side].home);
                }
            }
            if (reserved.Count < 3) Debug.LogError($"[B1] incomplete foreground on {provinceName} corner {startCorner}");
            int pairs = PackRules.initialBodies - PackRules.homes - 2;
            for (int i = 0; i < PackRules.homes; i++)
            {
                bool captain = i == 3;
                bool pair = !captain && pairs > 0 && (i == 0 || i >= 4 && (i % 2 == 0 || PackRules.homes - i <= pairs));
                if (pair) pairs--;
                bool walks = i < 3 || i >= 4 && i < 10 && i % 2 == 0;
                int size = captain ? 3 : pair ? 2 : 1;
                if (i < reserved.Count) SpawnPack(near[i], size, i, walks, captain, false);
                else if (!PlacePack(size, walks, captain, false))
                    Debug.LogError($"[B1] no legal initial pack {i} on {provinceName} corner {startCorner}");
            }
            FieldLog($"start packs={field.Count} placed={PlacedTotal} idle={FieldIdle} captain={CaptainHome:F2}");
        }

        bool PlacePack(int size, bool walks, bool captain, bool refill)
        {
            return FindPackSite(size, -1, walks, captain, refill, 1, null, out var site) &&
                SpawnPack(site, size, -1, walks, captain, refill);
        }

        bool FindPackSite(int size, int foreground, bool walks, bool captain, bool refill, int mirror,
            List<Vector3> reserved, out (Vector3 home, Vector3 leg, Vector3 spread) site, Vector3? fixedHome = null)
        {
            site = default;
            if (fieldCells.Count == 0) return false;
            Vector3 hero = Hero.I.transform.position, ahead = Hero.I.transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, ahead);
            Vector3 best = default, leg = default, wing = default;
            float bestScore = float.NegativeInfinity;
            var rig = CameraRig.I;
            Quaternion rotation = Quaternion.Euler(rig.highPitch, Hero.I.transform.eulerAngles.y, 0);
            Vector3 eye = heroStart + Vector3.up - 1.2f * ahead - rotation * Vector3.forward * rig.highDistMin;
            float slope = Mathf.Tan(rig.highFov * .5f * Mathf.Deg2Rad);
            bool Framed(Vector3 p)
            {
                var v = Quaternion.Inverse(rotation) * (p - eye);
                return v.z > 0 && Mathf.Abs(v.x) < v.z * slope * (16f / 9f) * .96f &&
                    Mathf.Abs(v.y) < v.z * slope * .97f;
            }
            bool Readable(Vector3 p) => Framed(p + Vector3.up * .1f) && Framed(p + Vector3.up * 1.75f) &&
                FieldLine(eye, p + Vector3.up * 1.25f, true);

            int trials = foreground == 2 ? 4800 : foreground >= 0 ? 1600 : 420;
            if (fixedHome.HasValue) trials = 20;
            for (int tr = 0; tr < trials; tr++)
            {
                Vector3 home;
                if (fixedHome.HasValue) home = fixedHome.Value;
                else if (foreground >= 0)
                {
                    float x = foreground == 2 ? Random.Range(1.7f, 4.5f) : (foreground == 0 ? -1 : 1) * Random.Range(8.3f, 10.7f);
                    float z = foreground == 2 ? Random.Range(7.1f, 9.1f) : Random.Range(-2.5f, 2f);
                    if (purge)
                    {
                        float lateral = Mathf.Max(8.3f, PackRules.spacing * .5f);
                        x = (foreground == 0 ? -1 : 1) * Random.Range(lateral, 10.5f);
                        z = Random.Range(2.5f, 4.8f);
                    }
                    home = heroStart + ahead * z + right * (x * mirror);
                }
                else if (captain && tr < 40) home = captainSpot + right * Random.Range(-2f, 2f) + ahead * Random.Range(-2f, 2f);
                else if (refill && tr < 60 && sources.Count > 0) home = sources[Random.Range(0, sources.Count)];
                else home = fieldCells[Random.Range(0, fieldCells.Count)];
                if (!GroundOpening(ref home)) continue;
                if (purge && (!PurgeHomeClear(home) || foreground >= 0 && Flat(home - heroStart).sqrMagnitude > 121f)) continue;
                if (purge && BattlePlan.Current.Number == 1 && size >= 3 &&
                    Flat(home - heroStart).sqrMagnitude < purgeOuterDistance * purgeOuterDistance) continue;
                float clearance = 100f;
                foreach (var other in field) if (other.Living > 0) clearance = Mathf.Min(clearance, Flat(other.home - home).magnitude);
                if (reserved != null) foreach (var point in reserved) clearance = Mathf.Min(clearance, Flat(point - home).magnitude);
                if (clearance < PackRules.spacing) continue;

                Vector3 direction = Quaternion.AngleAxis(Random.Range(-180f, 180f), Vector3.up) * ahead;
                if (foreground < 2 && foreground >= 0)
                    direction = Quaternion.AngleAxis(Random.Range(-26f, 26f), Vector3.up) * ahead * (tr % 4 == 0 ? -1 : 1);
                Vector3 delta = walks ? direction * Random.Range(PackRules.minLeg, PackRules.maxLeg) : Vector3.zero;
                Vector3 spread = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.up) * right * 1.45f;
                bool legal = true;
                for (int m = 0; m < size && legal; m++)
                {
                    var offset = PackOffset(spread, m);
                    Vector3 a = home + offset, b = a + delta;
                    if (purge && (!PurgeHomeClear(a) || !PurgeHomeClear(b))) { legal = false; break; }
                    if (purge && BattlePlan.Current.Number == 1 && size > 2)
                    {
                        var track = Flat(b - a);
                        float t = track.sqrMagnitude > 0 ? Mathf.Clamp01(Vector3.Dot(heroStart - a, track) / track.sqrMagnitude) : 0f;
                        if (Flat(a + t * track - heroStart).sqrMagnitude < purgeOuterDistance * purgeOuterDistance)
                        { legal = false; break; }
                    }
                    if (!nav.IsWalk(a) || !nav.IsWalk(b) || !nav.Reached(a) || !FieldClear(a, b)) { legal = false; break; }
                    a.y = nav.Height(a, home.y);
                    b.y = nav.Height(b, home.y);
                    if (refill)
                    {
                        var cam = GM.I.cam;
                        if (Flat(a - hero).magnitude < PackRules.refillDistance ||
                            OnScreen(cam, a) || OnScreen(cam, a + cam.transform.right) || OnScreen(cam, a - cam.transform.right))
                            legal = false;
                    }
                    else
                    {
                        Vector3 d = Flat(b - a);
                        float t = d.sqrMagnitude > 0 ? Mathf.Clamp01(Vector3.Dot(hero - a, d) / d.sqrMagnitude) : 0;
                        if (Flat(a + t * d - hero).magnitude <= (foreground >= 0 ? PackRules.sight + .16f : 13f)) legal = false;
                        // Keep both directions of a near patrol outside its forward detection cone
                        // while the hero stands at entry. Stationary figures face out across the field.
                        if (walks && legal)
                            for (int k = 0; k <= 8 && legal; k++)
                            {
                                Vector3 p = Vector3.Lerp(a, b, k / 8f);
                                Vector3 toHero = Flat(hero - p);
                                if (toHero.magnitude < PackRules.frontSight + .1f &&
                                    Mathf.Abs(Vector3.Dot(d.normalized, toHero.normalized)) >= PackRules.coneCos - .02f) legal = false;
                            }
                        if (foreground >= 0 && legal)
                        {
                            // Feet and chest at five seconds, plus a visible starting silhouette.
                            float walkingTime = foreground == 2 ? 1.35f : 5f;
                            Vector3 five = Vector3.MoveTowards(a, b, PackRules.walkSpeed * kHorde.speed * walkingTime);
                            legal = Readable(a) && Readable(five) && (foreground != 2 ||
                                Vector3.Angle(ahead, Flat(five - hero)) < 40f);
                        }
                    }
                }
                if (!legal) continue;
                float score = Mathf.Min(20f, clearance) + Random.Range(0f, 3f);
                if (purge)
                    score -= 3f * Mathf.Abs(size - SizeAtDistance(home));
                if (captain) score -= Mathf.Min(60, Flat(home - captainSpot).magnitude);
                if (foreground >= 0 || captain && tr < 40) score = 1000;
                if (score > bestScore) { bestScore = score; best = home; leg = delta; wing = spread; }
                if (score >= 1000 || fixedHome.HasValue) break;
            }
            if (float.IsNegativeInfinity(bestScore)) return false;
            site = (best, leg, wing);
            return true;
        }

        bool SpawnPack((Vector3 home, Vector3 leg, Vector3 spread) site, int size, int foreground, bool walks, bool captain, bool refill,
            EnemyKind[] roster = null)
        {
            var (best, leg, wing) = site;
            var hero = Hero.I.transform.position;
            var pack = new FieldPack { id = ++packSerial, home = best, patrol = walks, captain = captain };
            field.Add(pack);
            if (captain) captainPack = pack;
            for (int m = 0; m < size; m++)
            {
                Vector3 p = best + PackOffset(wing, m);
                p.y = nav.Height(p, best.y);
                var face = walks ? leg : FlatV(p - hero);
                var kind = roster != null ? roster[m] : captain && m == 0 ? kCaptain : kHorde;
                Horde.NextTell = .8f;
                var e = horde.Spawn(kind, p, Quaternion.LookRotation(face), refill && !purge, HpMul(), DmgMul());
                if (!e) { Debug.LogError($"[B1] missing model for {kind.name}"); continue; }
                if (captain && m == 0) fieldCaptain = e;
                e.pack = pack; e.openingGroup = pack.id;
                e.wanderHome = p; e.patrolEnd = p + leg; e.wanderGoal = e.patrolEnd; e.pauseUntil = -1;
                if (kind == kHorde) e.xpWorth = PackRules.soldierXp;
                pack.members.Add(e); PlacedTotal++;
                if (!refill || purge)
                {
                    e.state = Enemy.State.Wander;
                    if (foreground == 2) PauseLook(e, 3.65f);
                    else if (walks) e.anim.Move(PackRules.walkSpeed * kind.speed);
                    else PauseLook(e);
                }
                if (purge && refill) AuditSecondLine(e);
                if (AutoPilot.I) FieldLog($"place id={e.serial} pack={pack.id} kind={kind.id} refill={refill} distance={Flat(p - hero).magnitude:F2} visible={OnScreen(GM.I.cam, p)} home={best:F2} leg={leg.magnitude:F2}");
            }
            return pack.Living == size;
        }

        static Vector3 PackOffset(Vector3 wing, int i)
        {
            if (i == 0) return Vector3.zero;
            if (i == 1) return wing;
            if (i == 2) return -wing;
            var forward = Vector3.Cross(Vector3.up, wing);
            if (i == 3) return forward;
            if (i == 4) return -forward;
            // Additional ranks alternate left and right, clear of the first five bodies.
            int row = (i - 5) / 4 + 1;
            return wing * ((i & 1) == 1 ? row : -row) + forward * ((i - 5) % 4 < 2 ? row : -row);
        }

        bool FieldLine(Vector3 a, Vector3 b, bool view = false)
        {
            Vector3 line = b - a;
            int hits = Physics.RaycastNonAlloc(a, line.normalized, fieldHits, line.magnitude, Horde.GroundMask, QueryTriggerInteraction.Ignore);
            if (hits == fieldHits.Length) return false;
            for (int i = 0; i < hits; i++)
            {
                var name = fieldHits[i].collider.name;
                if (view && name.StartsWith("B_", System.StringComparison.Ordinal) &&
                    !name.StartsWith("B_Solid_", System.StringComparison.Ordinal)) continue;
                return false;
            }
            return true;
        }

        bool PackSees(Enemy e, Vector3 hero, bool hunt)
        {
            Vector3 toward = Flat(hero - e.Pos);
            if (hunt && toward.sqrMagnitude > PackRules.sight * PackRules.sight &&
                (toward.sqrMagnitude > PackRules.frontSight * PackRules.frontSight ||
                 Vector3.Dot(e.transform.forward, toward.normalized) < PackRules.coneCos)) return false;
            return FieldLine(e.Pos + Vector3.up * 1.25f, hero + Vector3.up * 1.25f);
        }

        void PullPack(Enemy first, string cause)
        {
            var pack = first.pack;
            if (purge && cause != "last" && !FieldVisible(first.Pos)) return;
            if (pack != null && pack.alert && first.state == Enemy.State.Wander) { FieldStartle(first, cause); return; }
            if (pack == null || pack.alert || !first.Alive || over || endPhase != 0 || duelPhase != 0) return;
            bool combatWasQuiet = FieldChasing == 0;
            pack.alert = true; pack.returning = false;
            if (purge && pack.placeGuard && places && places.CampAlive > 0 && places.reliquary != null &&
                Flat(first.Pos - places.reliquary.pos).sqrMagnitude < 64f)
            {
                // Release FieldPlaces' fixed-post constraint. Each squad still owns its alert.
                places.SendMessage("WakeCamp", SendMessageOptions.RequireReceiver);
            }
            pack.lastSeen = OpeningAge; pack.relayAt = OpeningAge + StartleLength;
            foreach (var e in pack.members)
            {
                if (!e || e.pack != pack || !e.Alive) continue;
                e.returningHome = false;
                e.routeHome.Clear();
            }
            var n = pack.Living;
            if (!purge || QuietPurge) LargestPull = Mathf.Max(LargestPull, n);

            AutoPilot.I?.FieldPulled(pack);
            if (AutoPilot.I)
            {
                FieldLog($"aggro pack={pack.id} size={n} cause={cause} age={OpeningAge:F3} clock={time:F3}");
                if (combatWasQuiet && lastClear >= 0 && (!purge || QuietPurge))
                {
                    float gap = OpeningAge - lastClear;
                    FieldGapCount++; GapSum += gap;
                    if (gap > 8f) gapsOverEight++;
                    ShortestGap = Mathf.Min(ShortestGap, gap); LongestGap = Mathf.Max(LongestGap, gap);
                    FieldLog($"gap {gap:F3}");
                }
            }
            lastClear = -1;
            FieldStartle(first, cause);
        }

        void FieldStartle(Enemy e, string cause)
        {
            if (e.state == Enemy.State.Rising) return;
            if (purge)
            {
                bool visible = FieldVisible(e.Pos);
                if (!e.pack.marching && !visible) return;
                e.SleepFieldAnimation(false);
                if (AutoPilot.I) FieldLog($"startle id={e.serial} pack={e.pack.id} cause={cause} visible={visible} last={e.pack.marching}");
            }
            Startle(e, cause, OpeningAge);
            if (purge)
            {
                if (!e.pack.marching && !FieldVisible(e.Pos)) offscreenWakes++;
                if (AutoPilot.I && QuietPurge)
                {
                    int chasing = 0;
                    foreach (var body in Enemy.All)
                        if (body && body.Alive && body.state != Enemy.State.Wander && body.state != Enemy.State.Rising) chasing++;
                    quietChasingPeak = Mathf.Max(quietChasingPeak, chasing);
                }
            }
            openingBodies.Add((e, e.serial));
        }

        internal void WakeField(string cause)
        {
            if (!purge || lastMarch || !captainSlain || GameState.FieldLeft > 8) return;
            lastMarch = true;
            FieldLog($"last count={GameState.FieldLeft} age={OpeningAge:F3} packs={GameState.LastPacks.Count}");
            SendLastPack(cause);
        }

        void SendLastPack(string cause)
        {
            foreach (var pack in field)
            {
                if (pack.marching || pack.Living == 0) continue;
                pack.marching = true;
                foreach (var e in pack.members)
                {
                    if (!e || e.pack != pack || !e.Alive) continue;
                    if (!pack.alert || e.state == Enemy.State.Wander) PullPack(e, cause);
                    break;
                }
                FieldLog($"lastPack pack={pack.id} age={OpeningAge:F3}");
                lastPackDelay = 2f;
                return;
            }
        }

        void TickField(float dt, float age)
        {
            Vector3 hero = Hero.I.transform.position;
            bool sense = age >= nextSight;
            if (sense) nextSight = age + .12f;
            for (int i = field.Count - 1; i >= 0; i--)
            {
                var pack = field[i];
                if (pack.Living == 0) { field.RemoveAt(i); continue; }
                bool seen = false, far = false, allHome = true;
                foreach (var e in pack.members)
                {
                    if (!e || e.pack != pack || !e.Alive || e.state == Enemy.State.Rising) continue;
                    float bodyDt = dt;
                    if (purge)
                    {
                        e.fieldTickDt += dt;
                        if (e.FarStanding(hero) && ((Time.frameCount + e.serial) & 3) != 0) continue;
                        bodyDt = e.fieldTickDt;
                        e.fieldTickDt = 0;
                    }
                    if (pack.returning)
                    {
                        if (e.returningHome) ReturnFieldBody(e, dt);
                        allHome &= !e.returningHome;
                    }
                    else if (pack.alert)
                    {
                        if (e.state == Enemy.State.Wander && age >= pack.relayAt && (!purge || pack.marching || FieldVisible(e.Pos))) FieldStartle(e, "partner");
                        if (sense && !pack.captain && !pack.marching)
                        {
                            seen |= PackSees(e, hero, false);
                            far |= Flat(e.Pos - pack.home).sqrMagnitude >= PackRules.leash * PackRules.leash;
                        }
                    }
                    else if (sense && PackSees(e, hero, true)) PullPack(e, "sight");
                    else if (e.state == Enemy.State.Wander) FieldWander(e, pack.patrol, bodyDt, age);
                }
                if (pack.returning && allHome) pack.returning = false;
                if (!sense || !pack.alert || pack.captain || pack.marching) continue;
                if (seen) pack.lastSeen = age;
                if (far || age - pack.lastSeen >= PackRules.loseSight) LeashPack(pack);
            }
        }

        void FieldWander(Enemy e, bool patrol, float dt, float age)
        {
            if (e.pauseUntil > age) return;
            if (!patrol) { PauseLook(e); return; }
            if (e.pauseUntil >= 0)
            {
                e.wanderGoal = Flat(e.Pos - e.wanderHome).sqrMagnitude < 1f ? e.patrolEnd : e.wanderHome;
                e.pauseUntil = -1; e.anim.Stop(.09f);
            }
            if (StepFieldBody(e, e.wanderGoal, PackRules.walkSpeed * e.kind.speed, dt)) PauseLook(e);
        }

        internal bool FieldClear(Vector3 a, Vector3 b)
        {
            if (!nav.Clear(a, b)) return false;
            Vector3 delta = Flat(b - a), step = delta.normalized * .001f;
            bool CrossesWalk(float x, float y)
            {
                float hi = Mathf.Max(x, y);
                for (int edge = Mathf.FloorToInt(Mathf.Min(x, y)) + 1; edge < hi; edge++)
                {
                    var p = a + delta * ((edge - x) / (y - x));
                    if (!nav.IsWalk(p - step) || !nav.IsWalk(p + step)) return false;
                }
                return true;
            }
            return CrossesWalk((a.x - nav.origin.x) / NavGrid.Cell, (b.x - nav.origin.x) / NavGrid.Cell) &&
                   CrossesWalk((a.z - nav.origin.z) / NavGrid.Cell, (b.z - nav.origin.z) / NavGrid.Cell);
        }

        bool StepFieldBody(Enemy e, Vector3 dest, float speed, float dt)
        {
            var d = Flat(dest - e.Pos);
            if (d.sqrMagnitude < .015f) return true;
            var p = e.Pos + Vector3.ClampMagnitude(d, speed * dt);
            if (!nav.IsWalk(p)) return false;
            p.y = nav.Height(p, e.groundY); e.groundY = p.y;
            var face = Quaternion.LookRotation(d);
            var rotation = Quaternion.RotateTowards(e.transform.rotation, face, 200f * dt);
            if (!e.returningHome && Flat(p - heroStart).sqrMagnitude < PackRules.frontSight * PackRules.frontSight)
            {
                // At an entry-side turnaround the actor looks out across the field as it turns.
                // Both leg headings can be safe while the shorter 180-degree rotation scans the entry.
                float yaw = e.transform.eulerAngles.y;
                float clockwise = Mathf.Repeat(face.eulerAngles.y - yaw, 360f);
                Vector3 entry = heroStart - p;
                float toEntry = Mathf.Repeat(Mathf.Atan2(entry.x, entry.z) * Mathf.Rad2Deg - yaw, 360f);
                float turn = toEntry < clockwise ? clockwise - 360f : clockwise;
                rotation = Quaternion.Euler(0f, yaw + Mathf.Clamp(turn, -200f * dt, 200f * dt), 0f);
            }
            e.transform.SetPositionAndRotation(p, rotation);
            e.anim.Move(speed);
            return false;
        }

        void LeashPack(FieldPack pack)
        {
            pack.alert = false; pack.returning = true;
            foreach (var e in pack.members)
            {
                if (!e || e.pack != pack || !e.Alive) continue;
                e.ReleaseToken(); e.TellGlow(-1); e.anim.Stop(.1f);
                if (e.aimFx) { FxPool.Stop(e.aimFx, 0); e.aimFx = null; }
                e.state = Enemy.State.Wander; e.vel = e.knock = Vector3.zero;
                openingBodies.RemoveAll(life => life.body == e && life.life == e.serial);
                e.returningHome = true; e.routeStep = 0;
                FieldRoute(e.Pos, e.wanderHome, e.routeHome);
            }
            if (purge && FieldChasing == 0) lastClear = OpeningAge;
            if (AutoPilot.I) FieldLog($"leash pack={pack.id} age={OpeningAge:F3}");
        }

        void ReturnFieldBody(Enemy e, float dt)
        {
            if (e.routeStep >= e.routeHome.Count)
            {
                if (Flat(e.Pos - e.wanderHome).sqrMagnitude > .04f)
                { e.routeStep = 0; FieldRoute(e.Pos, e.wanderHome, e.routeHome); return; }
                e.returningHome = false;
                float before = e.hp;
                e.hp += .5f * (e.maxHp - e.hp);
                if (AutoPilot.I) FieldLog($"home id={e.serial} hpBefore={before:F2} hpAfter={e.hp:F2} maxHp={e.maxHp:F2}");
                PauseLook(e); return;
            }
            if (StepFieldBody(e, e.routeHome[e.routeStep], e.kind.speed, dt)) e.routeStep++;
        }

        // A separate search keeps the live hero-centred horde flow intact when a pack walks home.
        int[] fieldParents, fieldQueue;
        internal bool FieldRoute(Vector3 start, Vector3 goal, List<Vector3> route)
        {
            route.Clear();
            if (!nav.Snap(start, 2f, out start) || !nav.Snap(goal, 2f, out goal)) return false;
            if (FieldClear(start, goal)) { route.Add(goal); return true; }
            int count = nav.w * nav.h;
            fieldParents ??= new int[count]; fieldQueue ??= new int[count];
            System.Array.Fill(fieldParents, -1);
            int first = nav.Index(start), last = nav.Index(goal), head = 0, tail = 1;
            fieldParents[first] = first; fieldQueue[0] = first;
            while (head < tail && fieldParents[last] < 0)
            {
                int at = fieldQueue[head++], x = at % nav.w, z = at / nav.w;
                for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int xx = x + dx, zz = z + dz, next = zz * nav.w + xx;
                    if (xx < 0 || zz < 0 || xx >= nav.w || zz >= nav.h || fieldParents[next] >= 0 || !nav.IsWalk(next)) continue;
                    if (dx != 0 && dz != 0 && (!nav.IsWalk(at + dx) || !nav.IsWalk(at + dz * nav.w))) continue;
                    fieldParents[next] = at; fieldQueue[tail++] = next;
                }
            }
            if (fieldParents[last] < 0) return false;
            route.Add(goal);
            for (int i = last; i != first; i = fieldParents[i]) route.Add(nav.Centre(i));
            route.Reverse(); return true;
        }

        void RefillField()
        {
            if (time >= duration || time < nextRefill) return;
            nextRefill += PackRules.refillEvery;
            if (FieldIdle >= PackRules.refillBelow) return;
            int low = time >= 240 ? 3 : time >= 120 ? 2 : 1;
            int size = Random.Range(low, low + 2);
            if (LiveBodies() + size > PackRules.cap) return;
            PlacePack(size, Random.value < .5f, false, true);
        }

        void FieldBodyKilled(Enemy e)
        {
            PlacedDead++;
            if (purge) PurgeRollDeath();
            if (e.pack.Living == 0 && FieldChasing == 0 && (!purge || e.pack.alert)) lastClear = OpeningAge;
        }

        void AnnounceFieldCaptain(BattlePlan.Beat beat)
        {
            beat.complete = true; beat.heraldAt = time; beat.where = CaptainHome;
            bool alive = fieldCaptain && fieldCaptain.pack == captainPack && fieldCaptain.Alive;
            var p = alive ? fieldCaptain.Pos : CaptainHome;
            var offset = Flat(p - centre);
            string side = Mathf.Abs(offset.x) > Mathf.Abs(offset.z) ? (offset.x > 0 ? "east" : "west") : (offset.z > 0 ? "north" : "south");
            if (!alive)
            {
                GameEvents.Banner?.Invoke("THE CAPTAIN HAS FALLEN", $"His post on the {side} side is empty.");
                return;
            }
            GameEvents.Herald?.Invoke("captain", p);
            GameEvents.Banner?.Invoke(kCaptain.name.ToUpperInvariant(), $"Look to the {side} side of the field.");
            if (AutoPilot.I) FieldLog($"captain clock={time:F2} side={side} home={CaptainHome:F2} pos={p:F2}");
        }
    }
}
