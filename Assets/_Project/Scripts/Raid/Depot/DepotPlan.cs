using UnityEngine;

namespace Dustline.Raid
{
    public enum DepotZone { Forecourt, GoodsShed, MarshallingYard, Station, CoalYard, Nordstern, TownSquare, Roundhouse }

    // The through tracks, all along x from edge to edge. Freight: slow, may be ridden. Main: the express, kills.
    // Platform: the passenger track at the station, the 4:15 leaves from here.
    public enum DepotTrack { Freight, Main, Platform }

    // The numbers of Tungelheim Depot that the layout, the trains, the boss and the models share (contract, see
    // docs/superpowers/specs/2026-12-22-rail-depot-design.md). Everything else about the map is in DepotLayout.
    // Meters, centered on (0, 0), +z is north, the camera looks from (-x, -z).
    public static class DepotPlan
    {
        public const string MapId = "depot";
        public const string SceneName = "Raid_Depot";
        public const float Half = 88f;

        // z of the middle of each through track; the tracks are straight
        public const float FreightZ = -20f, MainZ = 4f, PlatformZ = 11f;
        // a train is up to this wide, and whoever stands this close to the middle of a track is hit
        public const float TrainWidth = 3f;
        // height of a wagon floor and of the station platform: one step up, no storey of its own
        public const float DeckHeight = 1f;
        // top of the rails (Depot_Track_Straight): every vehicle stands this high, so its floor is at DeckHeight + RailTop
        public const float RailTop = 0.12f;

        // The platform of the station: its south edge lies along the platform track.
        public static readonly Rect StationPlatform = new Rect(-36f, 12.8f, 72f, 6.2f);
        // The two level crossings (x), with barriers on both sides of all three tracks.
        public const float CrossingWest = -30f, CrossingEast = 44f;

        // The marshalling yard: sidings along x between these ends, wagons on them are moved during the raid.
        public static readonly float[] SidingZ = { -36f, -43f, -50f, -57f, -64f };
        public const float SidingFrom = 4f, SidingTo = 70f;

        // The roundhouse: a turntable with stalls around it, the arena of the Switchman.
        public static readonly Vector3 Turntable = new Vector3(52f, 0f, 46f);
        public const float TurntableRadius = 9f;
        // free yard around the turntable, and the mouths of the stalls
        public const float ArenaRadius = 19f;
        public const int Stalls = 8;
        public const float StallDepth = 15f;
        public static readonly Vector3 BossHome = new Vector3(52f, 0f, 46f);
        public const float BossLeash = 30f;

        // Direction of a stall from the turntable, in degrees like Quaternion.Euler(0, a, 0) * forward. A half circle that
        // opens to the south west, toward the camera, so no stall hides the arena.
        public static float StallAngle(int stall) => -45f + stall * (180f / (Stalls - 1));

        public static Vector3 StallDirection(int stall) => Quaternion.Euler(0f, StallAngle(stall), 0f) * Vector3.forward;

        public static Vector3 StallMouth(int stall) => Turntable + StallDirection(stall) * ArenaRadius;

        public static float ZOf(DepotTrack track) => track == DepotTrack.Freight ? FreightZ : track == DepotTrack.Main ? MainZ : PlatformZ;
    }
}
