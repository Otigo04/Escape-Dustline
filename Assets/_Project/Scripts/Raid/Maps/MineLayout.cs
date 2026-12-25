using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;
using Exit = Dustline.Raid.ValeriaLayout.Exit;
using Member = Dustline.Raid.SuburbsLayout.Member;
using Prop = Dustline.Raid.ValeriaLayout.Prop;

namespace Dustline.Raid
{
    // Everything fixed about Hollow Mine that MinePlan does not say: starts, exits, who waits there, loot, what stands in the
    // chambers. One level at height 0. Built by Dustline > Build Hollow Mine, checked by MineCheck; the small things, frames,
    // rails and lamps are in MineDressing, the rock is in MineWalls.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MineLayout
    {
        public const string MapId = MinePlan.MapId;
        public const float Half = MinePlan.Half;
        public const float BossLeash = MinePlan.BossLeash;
        // the prefab of the Lampman (MineEnemyBuilder)
        public const string BossPrefab = "Enemy_Lampman";

        static Vector2 V(float x, float z) => new Vector2(x, z);
        public static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        public static Vector2 Turn(Vector2 v, float yaw) => HarvestLayout.Turn(v, yaw);
        public static Vector3 On(float x, float z) => new Vector3(x, 0f, z);
        public static Vector3 On(Vector2 p) => new Vector3(p.x, 0f, p.y);

        // ----- starts and exits -----

        // One of these is rolled per raid (RaidSpawns), the first is PlayerStart. All of them in tunnels, so the chambers can be lived in.
        public static readonly Vector2[] PlayerStarts = { V(-61.6f, -27f), V(15.4f, -51.8f), V(-59.6f, 27f), V(60.6f, -25.6f), V(-33.6f, 46f), V(-26.6f, -5.4f) };
        public static readonly Vector3 PlayerStart = On(PlayerStarts[0]);
        public static readonly Vector3 BossHome = MinePlan.BossHome;

        public const string LiftExit = "mine_lift", AditExit = "mine_adit", DrainExit = "mine_drain";

        public static readonly Exit[] Exits =
        {
            // in front of the gate of the cage; the bell is heard all over the mine
            new Exit(LiftExit, "The Lift", 2f, 5.8f, ExitRule.CallIn, 0f, 0f, 90f),
            new Exit(AditExit, "Old Adit", 61.8f, -48f, ExitRule.Always, 0f, 0f, 90f),
            new Exit(DrainExit, "Drainage Tunnel", -61.4f, -8.6f, ExitRule.OpensAfter, 240f, 0f, 90f),
        };

        // ----- the locked rooms -----

        // The powder store has one way in. LockPlan puts its door across the whole tunnel here.
        public static readonly Vector3 PowderDoor = On(0.76f, 59.33f);

        // Where the office of the lamp master may stand (KeyPlan, mine_lamp_key), and how much room it needs.
        public static readonly Vector2[] Huts = { V(-61f, -49f), V(-53f, -42.5f) };
        public const float HutRoom = 4.2f;

        // CrystalSong.Places again: that class asks the shaders, and the checks here run without Unity. MineLayoutTests compares them.
        public static readonly Vector3[] Rare = { On(47f, -43f), On(55f, -55f), On(45f, -52f), On(54f, -41f) };

        // ----- types -----

        public sealed class Squad
        {
            public readonly string Id;
            public readonly MineZone Zone;
            public readonly Vector3 Position;
            public readonly bool Boss;
            public readonly Member[] Members;
            public SquadRoutine Routine { get; private set; } = SquadRoutine.Guard;
            public Vector3[] Waypoints { get; private set; } = new Vector3[0];

            public Squad(string id, MineZone zone, float x, float z, bool boss, params Member[] members)
            {
                Id = id;
                Zone = zone;
                Position = On(x, z);
                Boss = boss;
                Members = members;
            }

            public Squad Camp()
            {
                Routine = SquadRoutine.Camp;
                return this;
            }

            public Squad Patrol(params float[] xz)
            {
                Routine = SquadRoutine.Patrol;
                Waypoints = new Vector3[xz.Length / 2];
                for (int i = 0; i < Waypoints.Length; i++)
                    Waypoints[i] = On(xz[i * 2], xz[i * 2 + 1]);
                return this;
            }
        }

        public readonly struct ContainerSpot
        {
            public readonly string Model;
            public readonly MineZone Zone;
            public readonly float X, Z, Yaw;
            // only in raids that roll this variant (RaidVariety), null = always there
            public readonly string Variant;

            public ContainerSpot(string model, MineZone zone, float x, float z, float yaw = 0f, string variant = null)
            {
                Model = model;
                Zone = zone;
                X = x;
                Z = z;
                Yaw = yaw;
                Variant = variant;
            }

            public Vector2 At => new Vector2(X, Z);
            public Vector3 Position => On(X, Z);
        }

        static Member M(string prefab, int count = 1) => new Member(prefab, count);
        static ContainerSpot C(string model, MineZone zone, float x, float z, float yaw = 0f, string variant = null) => new ContainerSpot(model, zone, x, z, yaw, variant);
        static Prop P(string piece, float x, float z, float yaw = 0f) => new Prop("Mine_" + piece, x, z, yaw);

        // ----- who waits there -----

        // More than a raid keeps (EnemyRange takes squads away down to 20 to 26). Nobody comes later.
        public static readonly Squad[] Squads =
        {
            new Squad("lamp_thieves", MineZone.LampRoom, -55.6f, -47.6f, false, M(EnemyRoster.Scavenger, 2), M(EnemyRoster.Raider)).Camp(),
            new Squad("yard_crew", MineZone.CartYard, -11f, -41f, false, M(EnemyRoster.Raider), M(EnemyRoster.Shotgunner)),
            new Squad("haulage", MineZone.CartYard, -11f, -27f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Stormer)).Patrol(-10.8f, -29f, -10f, -16f, -10.8f, -29f, -8.8f, -37f),
            new Squad("crystal_diggers", MineZone.CrystalGrotto, 50f, -48.4f, false, M(EnemyRoster.Tank), M(EnemyRoster.Raider, 2)),
            new Squad("adit_watch", MineZone.CrystalGrotto, 60f, -43f, false, M(EnemyRoster.Marksman)),
            new Squad("lift_guard", MineZone.LiftHall, 6f, -1f, false, M(EnemyRoster.Rifleman, 2), M(EnemyRoster.Tank)),
            new Squad("bell_ringers", MineZone.LiftHall, -7f, 6.4f, false, M(EnemyRoster.Raider, 2), M(EnemyRoster.Marksman)),
            new Squad("lake_fishers", MineZone.BlackLake, -42f, -8f, false, M(EnemyRoster.Scavenger), M(EnemyRoster.Raider)).Camp(),
            new Squad("shore_round", MineZone.BlackLake, -46f, 14.4f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Shotgunner)).Patrol(-46f, 14.4f, -39.6f, 5f, -40.6f, -4f, -39.6f, 5f),
            new Squad("choir", MineZone.Chapel, 53.4f, -4.6f, false, M(EnemyRoster.Raider, 2), M(EnemyRoster.Bomber)).Camp(),
            new Squad("bone_diggers", MineZone.BoneGallery, -12f, 38f, false, M(EnemyRoster.Bomber), M(EnemyRoster.Raider)),
            new Squad("mill_crew", MineZone.OreMill, -52f, 50f, false, M(EnemyRoster.Tank), M(EnemyRoster.Shotgunner), M(EnemyRoster.Raider)),
            // the two mouths of the Great Dark
            new Squad("dark_gate", MineZone.GreatDark, 15.4f, 22.6f, false, M(EnemyRoster.Marksman), M(EnemyRoster.Tank)),
            new Squad("chapel_gate", MineZone.GreatDark, 55.6f, 11.4f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Rifleman)),
            new Squad("lampman", MineZone.GreatDark, MinePlan.BossHome.x, MinePlan.BossHome.z, true, M(BossPrefab)),
        };

        // ----- loot -----

        public const string LakeStash = "stash_lake", GrottoStash = "stash_grotto";
        public static readonly MapVariant[] Variants = { new MapVariant(LakeStash, 0.5f, "stash"), new MapVariant(GrottoStash, 0.5f, "stash") };

        public static readonly ContainerSpot[] Containers =
        {
            // what the miners left behind on the last day
            C("Footlocker", MineZone.LampRoom, -64.2f, -53f, 90f), C("Toolbox", MineZone.LampRoom, -59.4f, -55f), C("DuffelBag", MineZone.LampRoom, -54.6f, -49.6f, 20f), C("MedicalBox", MineZone.LampRoom, -48f, -42.6f),
            C("ScrapPile", MineZone.LampRoom, -50.6f, -53.6f), C("Suitcase", MineZone.LampRoom, -59.8f, -44.2f),

            C("Toolbox", MineZone.CartYard, -13f, -50.6f), C("ScrapPile", MineZone.CartYard, 6f, -45.4f), C("SupplyCrate", MineZone.CartYard, -17.6f, -43.6f, 90f), C("AmmoCan", MineZone.CartYard, -1.4f, -51.6f),
            C("Footlocker", MineZone.CartYard, 1f, -47.8f), C("WeaponCase", MineZone.CartYard, -10.4f, -37f, 0f),

            C("SupplyCrate", MineZone.CrystalGrotto, 47.4f, -50.4f, 90f), C("Toolbox", MineZone.CrystalGrotto, 52.4f, -52.8f), C("WeaponCase", MineZone.CrystalGrotto, 53f, -38.6f), C("DuffelBag", MineZone.CrystalGrotto, 57.6f, -53.6f, 40f),
            C("MedicalBox", MineZone.CrystalGrotto, 43.6f, -45.8f), C("ScrapPile", MineZone.CrystalGrotto, 57f, -44f),

            C("AmmoCan", MineZone.LiftHall, 7.6f, 1.8f), C("SupplyCrate", MineZone.LiftHall, 11f, 3.2f, 90f), C("MedicalBox", MineZone.LiftHall, 6.6f, -7.6f), C("DuffelBag", MineZone.LiftHall, -10.4f, 3f, 70f),
            C("WeaponCase", MineZone.LiftHall, -3.6f, 9.6f), C("Suitcase", MineZone.LiftHall, 3f, -8.6f),

            C("DuffelBag", MineZone.BlackLake, -41.6f, 1f), C("SupplyCrate", MineZone.BlackLake, -42f, 11.6f, 20f), C("Footlocker", MineZone.BlackLake, -51f, 15.4f), C("Toolbox", MineZone.BlackLake, -46.4f, -11f),
            C("ScrapPile", MineZone.BlackLake, -58.6f, -10.6f), C("MedicalBox", MineZone.BlackLake, -37f, 3.4f),
            C("WeaponCase", MineZone.BlackLake, -43f, 6.6f, 90f, LakeStash), C("SupplyCrate", MineZone.BlackLake, -44.8f, 9.4f, 30f, LakeStash),
            C("WeaponCase", MineZone.CrystalGrotto, 48.6f, -56.4f, 0f, GrottoStash), C("SupplyCrate", MineZone.CrystalGrotto, 51f, -57f, 0f, GrottoStash),

            C("MedicalBox", MineZone.Chapel, 52.8f, 1.8f), C("Suitcase", MineZone.Chapel, 44f, 0.6f), C("DuffelBag", MineZone.Chapel, 53.8f, -9.4f), C("SupplyCrate", MineZone.Chapel, 42.6f, -10f, 45f),
            C("Footlocker", MineZone.Chapel, 58.4f, -3f, 90f), C("WeaponCase", MineZone.Chapel, 47.6f, -13.6f),

            C("ScrapPile", MineZone.BoneGallery, -14.6f, 34.4f), C("Toolbox", MineZone.BoneGallery, -20.6f, 43.4f), C("WeaponCase", MineZone.BoneGallery, -14f, 46.4f), C("AmmoCan", MineZone.BoneGallery, -18.6f, 34.6f),
            C("DuffelBag", MineZone.BoneGallery, -4f, 39f), C("SupplyCrate", MineZone.BoneGallery, -24.8f, 40f, 90f),

            // behind the locked door
            C("ArmoredCrate", MineZone.PowderStore, 8.4f, 65.4f, 0f), C("WeaponCase", MineZone.PowderStore, 7.8f, 62.4f, 90f), C("WeaponCase", MineZone.PowderStore, 5.6f, 60.4f), C("AmmoCan", MineZone.PowderStore, 3.6f, 63f), C("AmmoCan", MineZone.PowderStore, 4.8f, 65.6f),

            C("Toolbox", MineZone.OreMill, -56.6f, 55f), C("ScrapPile", MineZone.OreMill, -48f, 51.6f), C("SupplyCrate", MineZone.OreMill, -61.8f, 50.4f, 90f), C("WeaponCase", MineZone.OreMill, -49f, 41f), C("Footlocker", MineZone.OreMill, -48.8f, 57f, 90f),
            C("AmmoCan", MineZone.OreMill, -58.6f, 47f),

            // before the arena, nothing stands in it
            C("AmmoCan", MineZone.GreatDark, 12f, 21.8f), C("ArmoredCrate", MineZone.GreatDark, 21f, 26.2f, 55f), C("MedicalBox", MineZone.GreatDark, 53.6f, 8f), C("WeaponCase", MineZone.GreatDark, 56.8f, 14.8f, 90f),
        };

        // ----- what stands in the chambers -----

        public static readonly Prop[] Props =
        {
            // the lamp room: every morning a lamp and a tag for each man, every evening he counted the tags
            P("TagBoard", -63.4f, -43f), P("LampShelf", -65.6f, -44.9f, 270f), P("LampShelf", -47f, -45f, 90f), P("Bench", -57.6f, -53.6f), P("Bench", -54.8f, -52.4f, 8f), P("Locker", -66.1f, -46.8f, 270f), P("Locker", -66.2f, -47.8f, 270f),
            P("Locker", -66.2f, -48.8f, 270f), P("Locker", -66f, -49.8f, 270f), P("Tools", -62.4f, -54.4f, 200f), P("Crates", -53.6f, -55.4f), P("LampFloor", -56.2f, -52.6f), P("LampFloor", -61.2f, -43.6f),

            // the yard: carts beside the rails, the winch that pulled them up
            P("Winch", -17f, -40.6f, 20f), P("CartOre", 0.8f, -36.6f), P("CartOre", 3f, -37f, 6f), P("CartTipped", 9f, -41.4f, 60f), P("Crates", -9.6f, -52f, 10f), P("OrePile", 3.4f, -51.6f), P("Tools", -2f, -35.8f), P("Cart", 9.8f, -44.6f, 100f),
            P("RailEnd", -36.86f, -54.27f, 252f), P("RailEnd", -2.67f, -3.16f, 21f),

            // the grotto: they followed the light and forgot the coal
            P("CrystalBig", 43.4f, -41.4f, 20f), P("CrystalBig", 54.4f, -58.4f, 140f), P("CrystalBig", 45f, -57f, 260f), P("CrystalBig", 60.6f, -55.4f, 75f), P("CrystalBig", 49.6f, -37.6f, 310f),
            P("CrystalMid", 46.4f, -40f), P("CrystalMid", 42f, -44f, 90f), P("CrystalMid", 57.4f, -59f, 40f), P("CrystalMid", 47.6f, -58.8f, 200f), P("CrystalMid", 63.4f, -53.6f, 130f), P("CrystalMid", 52f, -36.4f, 250f), P("CrystalMid", 54.4f, -48.6f, 60f),
            P("CrystalSmall", 45.4f, -42.6f), P("CrystalSmall", 51.8f, -58.4f), P("CrystalSmall", 59.4f, -57.4f), P("CrystalSmall", 55.4f, -49.8f), P("CrystalSmall", 47f, -56f), P("CrystalSmall", 62.4f, -40.6f),
            P("Tools", 50.4f, -51f, 160f), P("Cart", 55.4f, -52f, 30f), P("AditGate", 65.7f, -48f, 90f),

            // the lift hall
            P("Lift", MinePlan.Lift.x, MinePlan.Lift.z), P("Bell", 5f, 8.4f), P("Winch", -8.4f, -5.4f, 25f), P("Bench", 9f, -6.6f, 40f), P("Crates", 11.4f, 5.4f), P("Tools", -11f, 5.6f, 270f), P("Cart", 0.6f, -7.4f, 14f),

            // the lake: nobody knows how deep it is, the boat came back alone
            P("Boat", -44.6f, 3.4f, 12f), P("DrainGate", -65.2f, -7.4f, 270f), P("Pump", -43.4f, -12f, 20f), P("Pipe_4", -46f, -9.2f, 320f), P("LampFloor", -45.4f, 6f), P("Planks_4", -44.4f, -3.4f, 6f), P("Crates", -39f, 9.4f, 30f),

            // the chapel of Saint Barbara: the candles still burn, and nobody says who lights them
            P("Altar", 48f, 2f), P("Barbara", 48f, 3.7f), P("Candles", 46f, 2.6f), P("Candles", 50f, 2.6f), P("Candles", 46.8f, 0.9f), P("Candles", 49.4f, 0.8f), P("Candles", 48f, -15.4f),
            P("Pew", 46f, -1.6f, 180f), P("Pew", 50f, -1.6f, 180f), P("Pew", 46f, -3.4f, 180f), P("Pew", 50f, -3.4f, 180f), P("Pew", 46f, -8.6f, 180f), P("Pew", 50f, -8.8f, 186f), P("Pew", 46f, -10.6f, 180f), P("Pew", 50.4f, -11f, 200f),

            // the gallery: something older than the mine lies in the wall
            P("Fossil", -20f, 48f, 346f), P("Bones", -10f, 33.8f, 30f), P("Bones", -17f, 37f, 100f), P("Bones", -7f, 42.6f, 200f), P("Crates", -22.6f, 35.8f), P("Tools", -3f, 36.2f, 90f), P("LampFloor", -17f, 45.6f), P("LampFloor", -23.4f, 44.6f), P("Planks_4", -19.6f, 40.6f, 80f),

            // the powder store
            P("PowderKegs", 10f, 64.4f, 90f), P("PowderKegs", 6f, 66.5f), P("PowderKegs", 2.8f, 65.4f, 330f), P("Crates", 9.4f, 60.4f, 20f), P("LampFloor", 7.4f, 63.4f),

            // the mill: it stamped day and night, then it stopped in the middle of a beat
            P("StampMill", -53.4f, 58.6f), P("Conveyor", -46.8f, 55.6f), P("OrePile", -60f, 55f), P("OrePile", -43.6f, 54.2f), P("CartOre", -59.4f, 43.6f, 20f), P("Cart", -57f, 41.6f, 80f), P("Tools", -62.8f, 47.6f, 270f), P("Post", -49.6f, 60.4f),
        };

        // ----- lookups -----

        // Loot_Tier1 or 2 added to a container of the zone, 0 = none.
        public static int LootTier(MineZone zone)
        {
            switch (zone)
            {
                case MineZone.LampRoom:
                case MineZone.CartYard: return 0;
                case MineZone.CrystalGrotto:
                case MineZone.PowderStore:
                case MineZone.OreMill:
                case MineZone.GreatDark: return 2;
                default: return 1;
            }
        }

        // How hard a zone is for veterans and champions (SquadTiers).
        public static float Difficulty(MineZone zone)
        {
            switch (zone)
            {
                case MineZone.LampRoom: return 0.5f;
                case MineZone.CartYard:
                case MineZone.BlackLake: return 0.6f;
                case MineZone.PowderStore:
                case MineZone.GreatDark: return 0.9f;
                default: return 0.7f;
            }
        }

        // the squad of a SquadBrain in the scene ("Squad <id>")
        public static Squad FindSquad(string brainName) => System.Array.Find(Squads, s => brainName == "Squad " + s.Id);

        public static IEnumerable<Vector3> BossHomes()
        {
            foreach (Squad squad in Squads)
                if (squad.Boss)
                    yield return squad.Position;
        }
    }
}
