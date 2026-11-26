using UnityEngine;

/// Gravemarch World: sits on the root of a Battle_<Province> scene and lists its named markers, so Core does not have
/// to search by name. The markers are also plain named Transforms under "Markers" (HeroStart, Gate, CaptainSpot,
/// Spawn_Edge_01.., Spawn_Grave_01..). Every marker is on the ground (y = 0) and its forward is the facing.
public class BattleMarkers : MonoBehaviour
{
    public string provinceId;
    public string provinceName;
    public Vector3 centre;                 // middle of the playable field
    public float radius = 33f;             // spawn code can treat the field as a disc of this radius round the centre
    public Vector2 halfExtents = new Vector2(35f, 35f);   // the field is a square with cut corners, +-35 m
    public Transform heroStart;            // forward = the way the hero faces at the start
    public Transform gate;                 // the faction's gate (the landmark); forward points into the field
    public Transform captainSpot;          // where the captain/boss stands; forward points at the hero start
    public Transform[] edgeSpawns = new Transform[0];    // mouths on the rim; forward points into the field
    public Transform[] graveSpawns = new Transform[0];   // burst points inside the field (open graves, spirit pools)

    // (lead, additive 2026-11-17) MARCH battles. kind = "March": the hero fights along `route` (ordered waypoints on the
    // road, first near heroStart, last at the site) and ends at `site`. kind = "Hold": the arena battle as before.
    public string kind = "Hold";
    public Transform[] route = new Transform[0];         // forward of each waypoint points along the road
    public Transform site;                               // the province's site at the march's end (shrine, crypt door...)
    public Transform[] ambushSpawns = new Transform[0];  // spawn points beside the road (ruins, reeds, graves); Core picks ones ahead of the hero

    // (Core C / World, additive 2026-11-23, round 26) ARENA battles (kind = "Arena", Keep Terrace). Read by GM by name.
    // stairSpawns: the mouth at the top of each stair (on the ward line), forward into the terrace, in the order north (the far
    // side), east, south (the hero's side), west. stairFeet: the landing at the foot of each stair, 7.5 m below, same order.
    // archerSpots: on the far (north) side of the terrace, 3.5 m inside the parapet, facing the hero start.
    public Transform[] stairSpawns = new Transform[0], stairFeet = new Transform[0], archerSpots = new Transform[0];

    // (Core C / World, additive 2026-11-23, round 27) spec r27 section 4: start corners and road direction, seeded by province.
    // startCorners (Hold fields): three places the hero may start, each forward facing into the field (Cold Harrow, Gallows
    // Heath: south-west, south-east, north; Vesper Abbey as a circle: its start and two beside it).
    // roadEndStart / roadEndSite (March roads): the march run backwards. roadEndStart is the hero's start at the far end
    // (on the site's island, forward pointing down the road); roadEndSite is the landing at the near end, the reversed march's
    // site (forward pointing back up the road, at the hero). Reverse `route` for the waypoints.
    public Transform[] startCorners = new Transform[0];
    public Transform roadEndStart, roadEndSite;
    // round 27: Gallows Heath's 8 seeded slots for the shrines, the Warden, the Reliquary and the altar (FieldPlaces may use them).
    public Transform[] placeSlots = new Transform[0];
    // round 27: the Pale Keep (Keep Terrace, boss dressing): where the Regent sits (on the dais, facing the yard), his throne
    // (3 m beyond the edge), and the three Oath-bearers' spots in the order left, right, near.
    public Transform bossSeat, throne;
    public Transform[] oathSpots = new Transform[0];

    // (Core C / World, additive 2026-11-24, round 31) The Rounds (spec r31_rounds_spec.md sections 2 and 4), on every Hold field
    // (Cold Harrow, Gallows Heath, Vesper Abbey): placeSlots holds 8 slots; placeMiddle is the one of them for the Warden (on the
    // road's midpoint). gateA / gateB stand 1.5 m inside each gate on the edge line, forward into the field (the Lord and the
    // last surge come in there); holdGateA / holdGateB are the gate pieces: Open() swings or lifts them in 2 s. The field's
    // edge barrier behind a gate stays shut: the hero never leaves the field.
    public Transform placeMiddle;
    public Transform gateA, gateB;
    public HoldGate holdGateA, holdGateB;

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.3f); if (heroStart) Gizmos.DrawRay(heroStart.position + Vector3.up, heroStart.forward * 3f);
        Gizmos.color = new Color(0.3f, 0.8f, 1f); foreach (var t in edgeSpawns) if (t) Gizmos.DrawWireSphere(t.position + Vector3.up, 1f);
        Gizmos.color = new Color(0.4f, 1f, 0.5f); foreach (var t in graveSpawns) if (t) Gizmos.DrawWireSphere(t.position + Vector3.up, 0.8f);
    }
}
