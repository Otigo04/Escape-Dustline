using System.Collections.Generic;
using UnityEngine;
using Prop = Dustline.Raid.CheckpointLayout.Prop;

namespace Dustline.Raid
{
    // What stands in the rooms of Checkpoint Zero: the wall, The Eye, the customs hall and the houses of the village. A Room_*
    // is a whole corner with its back to the north and the east (yaw 0) or to the west and the north (yaw 270), so nothing high
    // stands between the camera and the floor. Doors, stairs, lockers and visa desks stay free. What lies on the tables of the
    // village and in its beds is a Scene, like the small things outside (Village, part of CheckpointDressing.Scenes).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CheckpointRooms
    {
        public readonly struct Room
        {
            public readonly Prop Prop;
            // who was here
            public readonly string Tale;

            public Room(Prop prop, string tale)
            {
                Prop = prop;
                Tale = tale;
            }
        }

        // x and z from the middle of the section
        static Room Wall(string section, string kind, float x, float z, float yaw, int level, string tale)
        {
            CheckpointPlan.Section s = System.Array.Find(CheckpointPlan.Sections, a => a.Id == section);
            return new Room(new Prop("Room_" + kind, s.Area.center.x + x, s.Area.center.y + z, yaw, level), tale);
        }

        // x and z from the middle of the house
        static Room House(string id, string kind, float x, float z, float yaw, string tale)
        {
            Vector3 c = CheckpointLayout.FindLandmark(id).Center;
            return new Room(new Prop("Room_" + kind, c.x + x, c.z + z, yaw), tale);
        }

        static Room[] ownRooms;
        public static Room[] All => ownRooms ??= new Room[]
        {
            // barracks: eat below, sleep above
            Wall("barracks", "Mess", -4f, 8.55f, 270f, 0, "The kitchen cooked for eighty. The pot is still set for eighty."),
            Wall("barracks", "Office", 4f, -1.5f, 0f, 0, "The sergeant wrote the rota for the next three days, eleven weeks long."),
            Wall("barracks", "Bunks", 3.5f, 9.1f, 0f, 1, "The dormitory. The bed at the window belonged to whoever had the night before."),
            Wall("barracks", "Bunks", -4.05f, 8.6f, 270f, 1, "The other side snored. There was a petition."),
            Wall("barracks", "Washroom", -4.05f, -0.5f, 270f, 1, "They washed here before they went to stand in the dust."),

            // armoury: behind bars what is heavy, above it those who count it
            Wall("armoury", "GunRacks", 3.5f, -4.25f, 0f, 0, "Handed out against a signature. The last signature is a drawing of a duck."),
            Wall("armoury", "Mess", -4.05f, 12.8f, 270f, 1, "The guards of the night shift had their own coffee and told nobody."),
            Wall("armoury", "GunRacks", 3.5f, 12.5f, 0f, 1, "The guns that were too beautiful to be used."),

            // gatehouse: the men below, the stamps above
            Wall("gatehouse", "Radio", -4.05f, 8.9f, 270f, 0, "From here the gate was opened. The button is worn, but only the one for CLOSE."),
            Wall("gatehouse", "Archive", -4.05f, 8.9f, 270f, 1, "Every application, by date. The first shelf has been read, the others were weighed."),
            Wall("gatehouse", "Interview", 3.5f, -8.1f, 0f, 1, "Purpose of your journey? One of them answered: breakfast."),

            // scanner: where luggage told on its owners
            Wall("scanner", "ScreenDesk", -4.05f, 8.9f, 270f, 0, "She saw everything that people took along. After a month she stopped asking what for."),
            Wall("scanner", "Interview", 3.5f, -4.6f, 0f, 0, "Here one explained why one needs eleven spoons."),
            Wall("scanner", "Bunks", -4.05f, 9f, 270f, 1, "Whoever had seen too many suitcases lay down here for an hour."),

            // cells: nobody was meant to stay longer than an afternoon
            Wall("cells", "Cell_A", 4.8f, -3.5f, 0f, 0, "One line for a day. After four hundred he began to draw birds between them."),
            Wall("cells", "Cell_B", 4.8f, -8.7f, 0f, 0, "Two sisters, arrested because one of them laughed at the wrong form."),
            Wall("cells", "Cell_B", -4.6f, -3.6f, 270f, 0, "He was allowed to keep the plant. It is doing well."),
            Wall("cells", "Cell_A", -4.6f, -8.8f, 270f, 1, "The bed is made. The bars are sawn through and leaned back very politely."),
            Wall("cells", "Interview", 3.5f, 0.2f, 0f, 1, "Two chairs, one lamp. The warder brought a third one, for the grandmother."),

            // signals: the voice of the border
            Wall("signals", "Archive", -4.05f, -1.45f, 270f, 0, "All announcements of the last eleven weeks. It is one sheet."),
            Wall("signals", "Mess", 3.5f, 6.9f, 0f, 0, "The telephonists ate here, with one ear at the stairs."),
            Wall("signals", "Switchboard", -4.05f, 6.7f, 270f, 1, "They connected husbands with wives and said it was a wrong number."),
            Wall("signals", "Radio", -4.05f, -0.75f, 270f, 1, "The morning announcement was read here at seven. The voice belonged to the man who also swept."),

            // The Eye: BorderPaths looks for this Room_EyeControl
            new Room(new Prop("Room_EyeControl", 16f, 46f, 270f, 1), "Five levers. Somebody has written on the wall: please leave them on, it looks friendlier."),
            new Room(new Prop("Room_Office", 19.4f, 49.9f), "Whoever went up signed the book here. The last one signed out twice, to be sure."),

            // customs hall, behind the counters
            House("hall", "Archive", 16.4f, 11.6f, 0f, "What was taken away was written down three times, once for each cupboard."),

            // the village
            House("guest_house", "GuestBeds", -3f, 2.1f, 0f, "For a family with a small child. They do not know yet which one."),
            House("cafe", "CafeCounter", -2f, 1.1f, 0f, "The cups are washed every morning, whether somebody drank from them or not."),
            House("duty_free", "DutyFreeShelves", -2f, 2f, 0f, "Everything has a price tag, and on every tag stands: for you."),
        };

        // ----- the small things in the houses -----

        // Nine beds in the guest house: two in the Room_GuestBeds, seven here (quest Fresh Sheets counts them).
        public const int Beds = 7;

        static readonly string[] quilts = { "coral", "sky", "mint", "hazard", "blossom", "cloth_b", "tent_g" };

        static void MadeBed(CheckpointDressing.Scene s, float x, float z, float yaw, string quilt)
        {
            Vector2 T(float a, float b) => new Vector2(x, z) + CheckpointLayout.Turn(new Vector2(a, b), yaw);
            Vector2 foot = T(0f, -0.3f), head = T(0f, 0.68f), board = T(0f, 0.97f), sweet = T(0.1f, 0.62f);
            s.Box(x, 0.02f, z, 0.92f, 0.3f, 1.9f, "wood_l", yaw);
            s.Box(x, 0.32f, z, 0.88f, 0.14f, 1.86f, "white", yaw);
            s.Box(foot.x, 0.34f, foot.y, 0.96f, 0.16f, 1.28f, quilt, yaw);
            s.Box(head.x, 0.46f, head.y, 0.62f, 0.11f, 0.36f, "white", yaw);
            s.Box(board.x, 0.02f, board.y, 0.96f, 0.8f, 0.06f, "wood_l", yaw);
            // a chocolate on every pillow
            s.Box(sweet.x, 0.57f, sweet.y, 0.07f, 0.03f, 0.07f, "leather", yaw + 45f);
            s.Solid(x, z, 0.94f, 1.95f, 0.6f, yaw);
        }

        public static IEnumerable<CheckpointDressing.Scene> Village()
        {
            yield return new CheckpointDressing.Scene("nine_beds", CheckpointZone.FarSide, 88f, 13f, "Nine beds. Each has a different quilt, so that everybody can say: that one is mine.", s =>
            {
                // one in the lounge for whoever comes late, four in the south bedroom, two at the back door
                MadeBed(s, 0.18f, -4.05f, 90f, quilts[0]);
                for (int i = 0; i < 3; i++)
                    MadeBed(s, 2.1f + i * 1.5f, -3.55f, 180f, quilts[3 + i]);
                MadeBed(s, 4.85f, -0.35f, 90f, quilts[1]);
                for (int i = 0; i < 2; i++)
                    MadeBed(s, 1.95f + i * 1.45f, 3.55f, 0f, quilts[i == 0 ? 2 : 6]);
                // a jug of water and a glass, and slippers
                s.Table(4.55f, 4.2f, 0.7f, 0.5f, "wood_l", 0f, 0.62f, "white");
                s.Drum(4.45f, 0.635f, 4.2f, 0.08f, 0.22f, "sky");
                s.Cup(4.7f, 0.635f, 4.25f, "glass");
                s.Shoes(2.1f, -2.35f, 0f, "mint");
                s.Shoes(3.6f, -2.3f, 0f, "coral");
                s.Shoes(5.1f, -2.3f, 0f, "sky");
            });
            // the end of the counter and the wall leave a slit
            yield return new CheckpointDressing.Scene("flour_corner", CheckpointZone.FarSide, 87.68f, -16.15f, "Flour for a hundred years, it says on the box. Somebody has crossed it out and written: for tomorrow.", s =>
            {
                s.Crate(0f, 0f, 0.6f, 0.74f, 0.8f, "wood_l");
                s.Box(-0.02f, 0.74f, 0.12f, 0.46f, 0.24f, 0.34f, "canvas", 8f);
                s.Box(0.03f, 0.74f, -0.24f, 0.42f, 0.2f, 0.28f, "cream", -10f);
                s.Solid(0f, 0f, 0.64f, 0.84f, 1f);
            });
            // behind the slot in which the gate leaf runs
            yield return new CheckpointDressing.Scene("gate_grease", CheckpointZone.TheWall, -29.05f, -5.86f, "Eleven weeks of grease for a gate that has moved once. The storeman ordered by the week.", s =>
            {
                s.Crate(0f, 0f, 0.84f, 0.8f, 0.84f, "steel_d");
                s.Drum(-0.18f, 0.8f, 0.14f, 0.16f, 0.3f, "hazard", 8);
                s.Drum(0.2f, 0.8f, -0.12f, 0.16f, 0.3f, "hazard", 8);
                s.Solid(0f, 0f, 0.86f, 0.86f, 1.1f);
            });
            yield return new CheckpointDressing.Scene("clean_cups", CheckpointZone.FarSide, 92f, -30f, "Clean cups, handles to the right. Somebody comes in the evening and puts them away, and in the morning puts them out again.", s =>
            {
                int n = 0;
                foreach (var (x, z) in new[] { (2.9f, -2.4f), (3f, 2.5f), (-3.4f, -2.7f) })
                {
                    s.Drum(x, 0.02f, z, 0.06f, 0.72f, "white", 6);
                    s.Drum(x, 0.02f, z, 0.24f, 0.04f, "white", 10);
                    s.Drum(x, 0.72f, z, 0.44f, 0.04f, "white", 12);
                    s.Solid(x, z, 0.7f, 0.7f, 0.8f);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * Mathf.PI * 0.5f + 0.78f;
                        s.Cup(x + Mathf.Sin(a) * 0.27f, 0.765f, z + Mathf.Cos(a) * 0.27f, i % 2 == 0 ? "white" : "sky");
                    }
                    s.Flowers(x, 0.76f, z, n++ == 1 ? "blossom" : "poppy", "white");
                    s.Chair(x - 0.85f, z, 270f, "white");
                    s.Chair(x + 0.85f, z, 90f, "white");
                }
            });
        }

        public static IEnumerable<Prop> Props()
        {
            foreach (Room r in All)
                yield return r.Prop;
        }
    }
}
