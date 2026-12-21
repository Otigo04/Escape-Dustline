using UnityEngine;

namespace Dustline.Raid
{
    // The floor height of the raid maps. The kit's buildings (make_suburbs_kit.py) are modelled with a 10 cm floor slab
    // (top at 0.10) while their furniture, the player, the enemies, the containers and every prop stand on the ground
    // (y = 0): everything indoors sank into the slab. The builders now lower the slab, and what lies on it (rugs, mats,
    // hay), so the floor's top is at Top, just above the ground; containers and indoor props stand at Top.
    public static class MapFloor
    {
        // where the floor of every building ends up, and where containers and indoor props stand
        public const float Top = 0.02f;
        // the top of the slab as the kit models it
        public const float ModelFloorTop = 0.1f;
        public const float Drop = ModelFloorTop - Top;
        const float Tolerance = 0.03f;

        // The floor slab of a building model: a part named Floor* whose top is the model's floor top (the pavilion's
        // raised wooden deck is not a floor to lower).
        public static bool IsModelFloor(string name, float top) =>
            name.StartsWith("Floor") && Mathf.Abs(top - ModelFloorTop) < Tolerance;

        // A part that lies on the model's floor (a rug, the gym's mats and lines, hay in the barn) moves down with it.
        public static bool RestsOnModelFloor(float bottom) => Mathf.Abs(bottom - ModelFloorTop) < Tolerance;

        // How far a part of a building model moves down, 0 if it stays.
        public static float DropFor(string name, float bottom, float top) =>
            IsModelFloor(name, top) || RestsOnModelFloor(bottom) ? Drop : 0f;

        // the height a container or prop stands at: on the floor inside a building, on the ground outside
        public static float StandHeight(bool indoors) => indoors ? Top : 0f;
    }
}
