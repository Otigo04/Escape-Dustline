using System.Collections.Generic;
using UnityEngine;
using Road = Dustline.Raid.SuburbsLayout.Road;
using Exit = Dustline.Raid.ValeriaLayout.Exit;

namespace Dustline.Raid
{
    // Everything fixed about Kestrel Quarry, as plain data: 176 x 176 m, centered on (0, 0), three open levels. The numbers
    // shared with the mechanics, the boss and the models are in QuarryPlan; design and zone table:
    // docs/superpowers/specs/2026-12-23-kestrel-quarry-design.md. Built by Dustline > Build Kestrel Quarry, checked by
    // QuarryCheck. This part: ground, ways, starts, exits and what the mechanics use. Buildings, people, loot and props are
    // in QuarryLayout.Content.cs, the small things in QuarryDressing.
    // Every Vector3 lies on the ground of its level unless it says otherwise.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class QuarryLayout
    {
        public const string MapId = QuarryPlan.MapId;
        public const float Half = QuarryPlan.Half;
        public const float BossLeash = QuarryPlan.BossLeash;

        static Vector2 V(float x, float z) => new Vector2(x, z);
        public static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        public static Vector2 Turn(Vector2 v, float yaw) => HarvestLayout.Turn(v, yaw);

        // the place on the ground, ramps included (the bed of the lake is not: BedAt)
        public static Vector3 On(float x, float z) => new Vector3(x, QuarryPlan.GroundAt(x, z), z);
        public static Vector3 On(Vector2 p) => On(p.x, p.y);
        public static int LevelOf(Vector3 p) => World.Storeys.FloorOf(p.y);

        // ----- starts and exits -----

        // One of these is rolled per raid (RaidSpawns), the first is PlayerStart. All on the pit floor: inside the gate, the
        // south edge, below the garage road, the east edge under the rim, the lake shore, the corner behind the haul road.
        public static readonly Vector2[] PlayerStarts = { V(-79f, -72f), V(-34f, -84f), V(34f, -84f), V(84f, -40f), V(-84f, -30f), V(-83.6f, 14f) };
        public static readonly Vector3 PlayerStart = On(PlayerStarts[0]);
        public static readonly Vector3 BossHome = QuarryPlan.BossHome;

        public const string GateExit = "quarry_gate", TruckExit = "stone_truck", RimExit = "rim_trail";

        public static readonly Exit[] Exits =
        {
            new Exit(GateExit, "Quarry Gate", -82f, -80f, ExitRule.Always, 0f, 0f, 90f),
            // a haul truck comes for you, and everybody hears it
            new Exit(TruckExit, "Stone Truck", 76f, -80f, ExitRule.CallIn, 0f, 0f, 90f),
            // on the rim, open once two ways are blasted free
            new Exit(RimExit, "Rim Trail", -82f, 80f, ExitRule.TwoBlasts, 0f, 0f, 160f),
        };
        // Exit has no height of its own
        public static Vector3 ExitPosition(Exit exit) => On(exit.Position.x, exit.Position.z);

        // the way the stone truck drives in from the east edge, last point = where it stops beside its exit
        public static readonly Vector3[] StoneTruckWay = { On(112f, -73f), On(90f, -73f), On(79f, -73.6f) };

        // where reinforcements walk in (RaidEscalation): four on the pit floor and the terrace, three on the rim
        public static readonly Vector2[] ReinforcementSpots = { V(-85.4f, -70.4f), V(85f, -73f), V(4f, -85f), V(-85.4f, 29f), V(85f, 10f), V(20f, 84f), V(-84f, 70f) };

        // ----- blasts -----

        public readonly struct BlastSite
        {
            public readonly string Id;
            // the middle of the red zone, on the lower level
            public readonly Vector3 Center;
            // QuarryKit piece, its foot and turn; Size = what it closes (x across the way, z along it, before the turn)
            public readonly string Rubble;
            public readonly Vector3 RubbleAt;
            public readonly float Yaw;
            public readonly Vector3 Size;
            // the levels it hurts on
            public readonly int LevelLow, LevelHigh;
            // the charges in the rock, one per hole, at the height of a man
            public readonly Vector3[] Charges;

            public BlastSite(string id, Vector3 center, string rubble, Vector3 rubbleAt, float yaw, Vector3 size, int levelLow, int levelHigh, params Vector3[] charges)
            {
                Id = id;
                Center = center;
                Rubble = rubble;
                RubbleAt = rubbleAt;
                Yaw = yaw;
                Size = size;
                LevelLow = levelLow;
                LevelHigh = levelHigh;
                Charges = charges;
            }

            public bool Touches(int level) => level >= LevelLow && level <= LevelHigh;
        }

        public const float BlastRadius = 9f;
        public const string NorthCut = "north_cut", EastCut = "east_cut", FalconCut = "falcon_cut", VeinCut = "vein";

        public static readonly BlastSite[] BlastSites =
        {
            RampSite(NorthCut), RampSite(EastCut), RampSite(FalconCut),
            // the mouth of the gorge
            new BlastSite(VeinCut, new Vector3(11f, 4f, 45f), "Quarry_Rubble_Gorge", new Vector3(11f, 4f, 47.5f), 0f, new Vector3(14f, 4.5f, 3f), 1, 1,
                new Vector3(3f, 5.4f, 45.8f), new Vector3(19f, 5.4f, 45.8f)),
        };

        static BlastSite RampSite(string id)
        {
            QuarryPlan.Ramp ramp = FindRamp(id);
            Vector3 middle = (ramp.From + ramp.To) * 0.5f;
            middle.y = ramp.From.y;
            Vector3 way = (ramp.To - ramp.From).normalized;
            float yaw = Yaw(way);
            Vector2 right = Turn(new Vector2(1f, 0f), yaw);
            var side = new Vector3(right.x, 0f, right.y);
            // beside the foot of the ramp, in the cliff it leads up to
            Vector3 top = ramp.To - Vector3.up * 2.6f - new Vector3(way.x, 0f, way.z).normalized * 0.2f;
            return new BlastSite(id, middle, "Quarry_Rubble_Ramp", middle, yaw, new Vector3(ramp.Width, 5f, 16f), LevelOf(ramp.From), LevelOf(ramp.To),
                top - side * (ramp.Width * 0.5f + 1.2f), top + side * (ramp.Width * 0.5f + 1.2f));
        }

        public static QuarryPlan.Ramp FindRamp(string id) => System.Array.Find(QuarryPlan.Ramps, r => r.Id == id);

        static float Yaw(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

        // A box one holds to fire the charge of a site early: in sight of it, outside its red zone.
        public readonly struct BlastBoxSpot
        {
            public readonly string Site;
            public readonly Vector3 Position;
            public readonly float Yaw;

            public BlastBoxSpot(string site, float x, float z, float yaw)
            {
                Site = site;
                Position = On(x, z);
                Yaw = yaw;
            }
        }

        public static readonly BlastBoxSpot[] BlastBoxes =
        {
            new BlastBoxSpot(NorthCut, -20.6f, 3.4f, 35f), new BlastBoxSpot(EastCut, 13f, -0.6f, 35f), new BlastBoxSpot(FalconCut, -30.6f, 30.8f, 35f), new BlastBoxSpot(VeinCut, 23f, 37.4f, 35f)
        };

        // the horns on their poles (Quarry_Siren stands in the scene, Light_Siren flashes)
        public static readonly Vector3[] Sirens = { On(-24f, -44f), On(20f, 32f), On(-27f, 56.4f), On(54f, -5f) };

        // ----- loose rocks -----

        // A boulder behind the edge of a level. Shot loose it falls over the edge along Down and rolls to Landing: twelve
        // meters on the level below that nothing else stands on. The berm has a gap here, its collider has not.
        public readonly struct LooseRockSpot
        {
            public readonly Vector3 Position;
            public readonly Vector3 Down;
            // where it hits the lower level, and where it comes to rest
            public readonly Vector3 Impact, Landing;

            public LooseRockSpot(float x, float z, float downX, float downZ)
            {
                Position = On(x, z);
                Down = new Vector3(downX, 0f, downZ);
                Vector3 foot = Position + Down * 3.4f;
                Impact = On(foot.x, foot.z);
                Vector3 end = foot + Down * (LooseRockRoll - 1f);
                Landing = On(end.x, end.z);
            }
        }

        public const float LooseRockRoll = 12f, LooseRockRadius = 0.9f;

        public static readonly LooseRockSpot[] LooseRocks =
        {
            // the terrace over the pit
            new LooseRockSpot(-52f, 21.4f, 0f, -1f), new LooseRockSpot(-28f, 21.4f, 0f, -1f), new LooseRockSpot(25.4f, 5f, -1f, 0f), new LooseRockSpot(38f, -28.6f, 0f, -1f),
            // the rim over the terrace
            new LooseRockSpot(-72f, 47.4f, 0f, -1f), new LooseRockSpot(-22f, 47.4f, 0f, -1f), new LooseRockSpot(51.4f, 29f, -1f, 0f), new LooseRockSpot(51.4f, -7f, -1f, 0f),
        };

        // ----- the falcons -----

        // Where they sit: not on the ground but on what stands there. More perches than birds.
        public static readonly Vector3[] Perches =
        {
            new Vector3(-58f, 4.7f, 20.5f), new Vector3(-34f, 4.7f, 20.5f), new Vector3(2f, 4.7f, 20.5f), new Vector3(24.5f, 4.7f, -4f), new Vector3(24.5f, 4.7f, 14f),
            new Vector3(-68f, 8.7f, 46.5f), new Vector3(-30f, 8.7f, 46.5f), new Vector3(28f, 8.7f, 46.5f), new Vector3(50.5f, 8.7f, 20f), new Vector3(50.5f, 8.7f, 40f), new Vector3(66f, 8.7f, -29.5f),
            // the head of the great stone falcon
            QuarryPlan.Statue + Vector3.up * 14f,
        };

        // One of these hides the crate of the raid, a falcon circles over it.
        public static readonly Vector3[] FalconCaches = { On(20.6f, 16.6f), On(-52f, -47f), On(-85f, 43f), On(46.4f, -27.4f), On(84.6f, -26f), On(-44f, 84.4f) };
        public const float FalconCircleRadius = 6f, FalconCircleHeight = 9f;

        // ----- machines -----

        // the crusher stands behind the end of the belt with its mouth to -x
        public static readonly Vector3 Crusher = new Vector3(QuarryPlan.BeltTo.x + 4.5f, 0f, QuarryPlan.BeltTo.z);
        // between the jaws: who is carried here is hit; and where the player is thrown to
        public static readonly Vector3 CrusherJaws = new Vector3(57f, 0f, -56f), CrusherThrow = On(53f, -51.6f);
        // the lever of the control hut (Quarry_ControlHut, its front looks to -z)
        public static readonly Vector3 CrusherLever = On(56.95f, -47.5f);
        public const float CrusherLeverYaw = 180f;

        // the winch house of the ropeway lies behind Ropeway[0], the unloading frame behind the last point; the masts carry the
        // cable where it bends (one on the terrace, one in the pit). Their ropes hang CableLane beside the middle, buckets go down
        // on the side towards -x and come back on the other.
        public const float CableLane = 1.7f, CableMastYaw = 330f;
        public static readonly Vector3[] CableMasts = { On(-51.3f, 42.9f), On(-35.6f, 17f) };

        // ----- the great truck -----

        // The haul road from the rim to the pit floor, the lane of the runaway truck: five meters wide and kept free.
        public static readonly Vector3[] HaulRoad =
        {
            On(68f, 50f), On(74f, 36f), On(70f, 16f), On(62f, -8f), On(57f, -20f), QuarryPlan.Ramps[1].To, QuarryPlan.Ramps[1].From, On(30f, -17f), On(29f, -10f), On(29f, 14f), On(25f, 22.6f), On(16f, 26.4f),
            On(-20f, 26.4f), On(-56f, 26f), On(-65f, 24f), QuarryPlan.Ramps[0].To, QuarryPlan.Ramps[0].From, On(-72f, -6f), On(-77f, -20f), On(-77f, -40f)
        };
        public const float HaulLane = 5.4f;

        // ----- the lake -----

        // The water lies a hand below the shore, the bed falls away to the middle. Drained it stands DrainDepth lower.
        public const float WaterLevel = -0.14f, LakeDepth = 2f, DrainDepth = 1.5f;

        // the ground below the water: 0 on the shore, -LakeDepth in the middle
        public static float BedAt(float x, float z)
        {
            float share = QuarryPlan.LakeShare(x, z);
            return share >= 1f ? 0f : -LakeDepth * (1f - share * share);
        }

        // On the ground of the lake: an old truck, its cabin looks out of the water, and the crate one gets to while it is drained.
        public static readonly Vector3 LakeTruck = new Vector3(-48f, BedAt(-48f, -28f), -28f), LakeCrate = new Vector3(-43f, BedAt(-43f, -31.4f), -31.4f);
        public const float LakeTruckYaw = 62f;

        // ----- the events -----

        // Fire in the Hole: the charges in their order, then the vein of gold that is left in the wall behind the last one.
        public static readonly Vector3[] ChargeChain = { On(-32.5f, 41.4f), On(-28f, 41.4f), On(-23.5f, 41.4f), On(-19f, 41.4f), On(-14.5f, 41.4f), On(-10f, 41.4f), On(-5.5f, 41.4f), On(-1f, 41.4f) };
        public static readonly Vector3 ChainSeam = On(-1f, 44.4f);

        // Lunch Break: where they sit and stand around the canteen
        public static readonly Vector3[] LunchSeats =
        {
            On(-17f, 60.6f), On(-14f, 61f), On(-11f, 61f), On(-8f, 61f), On(-5f, 60.6f), On(-19.4f, 62f), On(-20f, 65f), On(-15.4f, 57f), On(-9.4f, 57f), On(-6f, 57.4f), On(-12f, 57f), On(-19f, 58f)
        };

        // Falcon Hour: the hidden camp is at one of these, far from every start
        public static readonly Vector3[] FalconCamps = { On(77f, -10f), On(-80f, 32f), On(26f, 76f) };

        // ----- the arena -----

        public readonly struct ArenaRockSpot
        {
            public readonly Vector3 Position;
            public readonly float Yaw;

            public ArenaRockSpot(float x, float z, float yaw)
            {
                Position = On(x, z);
                Yaw = yaw;
            }
        }

        // cover against the Powderman, in a ring around BossHome
        public static readonly ArenaRockSpot[] ArenaRocks =
        {
            new ArenaRockSpot(58.6f, 62f, 70f), new ArenaRockSpot(65f, 56f, 10f), new ArenaRockSpot(74.6f, 58f, 320f), new ArenaRockSpot(78f, 67.4f, 95f), new ArenaRockSpot(72f, 75.4f, 20f), new ArenaRockSpot(61.4f, 73.6f, 320f)
        };

        // ----- ways -----

        // for the ground: worn by trucks (Street) or boots (Path); the haul road is one of them
        public static readonly Road[] Roads =
        {
            new Road("haul_rim", RoadKind.Street, 7f, 68f, 50f, 74f, 36f, 70f, 16f, 62f, -8f, 57f, -20f, 50f, -20f),
            new Road("haul_terrace", RoadKind.Street, 7f, 34f, -20f, 30f, -17f, 29f, -10f, 29f, 14f, 25f, 22.6f, 16f, 26.4f, -20f, 26.4f, -56f, 26f, -65f, 24f, -68f, 20f),
            new Road("haul_pit", RoadKind.Street, 7f, -68f, 4f, -72f, -6f, -77f, -20f, -77f, -40f, -74f, -56f, -76f, -68f, -88f, -74f, -112f, -75f),
            // past the garage to the crusher and out in the east
            new Road("pit_road", RoadKind.Street, 6f, -76f, -67f, -56f, -70.4f, -30f, -74f, 4f, -77.6f, 40f, -75.4f, 60f, -73.6f, 79f, -73.6f, 112f, -73f),
            new Road("wheel_road", RoadKind.Street, 5f, -18f, -75.6f, -17f, -60f, -18f, -46f, -12f, -38f, -8.6f, -32f, -8.4f, -26f, -7f, -20f, 2f, -17f, 8f, -14f),
            new Road("crusher_road", RoadKind.Street, 5f, 30f, -76f, 27f, -66f, 26.4f, -58f),
            new Road("north_path", RoadKind.Path, 3f, -7.4f, -20f, -8f, -8f, -8f, 4f),
            new Road("shore_path", RoadKind.Path, 2.6f, -19f, -46f, -30f, -47.6f, -46f, -48f, -60f, -46f, -75f, -47f),
            new Road("north_shore", RoadKind.Path, 2.6f, -8f, -8f, -24f, -6f, -44f, -7f, -60f, -4f, -71f, -4f),
            // the rim: from the magazine past the canteen to the ropeway and the trail down the back
            new Road("rim_road", RoadKind.Street, 4.6f, 52f, 64f, 34f, 65f, 20f, 64f, 6f, 62.4f, -1f, 54.6f, -20f, 52f, -40f, 52.4f, -52.4f, 55.6f),
            new Road("rim_trail", RoadKind.Path, 3f, -52.4f, 55.6f, -52f, 66f, -57f, 73f, -72f, 78f, -82f, 80f, -112f, 82f),
            new Road("falcon_top", RoadKind.Path, 3f, -40f, 46f, -40f, 52.4f),
            new Road("statue_path", RoadKind.Path, 3f, 29f, 0.6f, 38f, -0.4f, 45f, 3f, 45.6f, 14f),
            new Road("vein_path", RoadKind.Path, 3f, 11f, 26.4f, 11f, 46f),
        };
    }
}
