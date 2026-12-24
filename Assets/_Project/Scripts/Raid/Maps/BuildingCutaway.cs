using Dustline.CameraRig;
using Dustline.Player;
using UnityEngine;

namespace Dustline.Raid
{
    // Opens a building while the player stands in it: the roof goes, the two walls on the camera side turn to ghosts,
    // the far walls and the room stay solid. The fading itself is done by the camera's OcclusionFader.
    // Set up by the suburbs builder with the building's footprint and its merged roof, wall and inside renderers.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class BuildingCutaway : MonoBehaviour
    {
        // none: whoever leans on the wall from outside must not open the house
        const float Margin = 0f;

        [SerializeField] Vector3 center;
        [SerializeField] float yaw;
        [SerializeField] Vector2 size;
        [SerializeField] Renderer roof;
        [SerializeField] Renderer front, back, left, right;
        [SerializeField] Renderer inside;
        // more pieces of the roof (its lit windows), they go with it
        [SerializeField] Renderer[] roofParts = new Renderer[0];

        // the closed rooms of the building, if its floor plan is known: one he cannot see into stays dark
        [SerializeField] RoomArea[] rooms = new RoomArea[0];

        static Transform player;
        static OcclusionFader fader;
        static Camera cam;
        bool open;

        public void Setup(Vector3 footprintCenter, float footprintYaw, Vector2 footprintSize, Renderer roofRenderer,
            Renderer frontWall, Renderer backWall, Renderer leftWall, Renderer rightWall, Renderer room,
            params Renderer[] moreRoof)
        {
            center = footprintCenter;
            yaw = footprintYaw;
            size = footprintSize;
            roof = roofRenderer;
            front = frontWall;
            back = backWall;
            left = leftWall;
            right = rightWall;
            inside = room;
            roofParts = moreRoof;
        }

        // Called by the builder of a map after Setup, for buildings with inner walls.
        public void SetRooms(params RoomArea[] closedRooms) => rooms = closedRooms ?? new RoomArea[0];

        public System.Collections.Generic.IReadOnlyList<RoomArea> Rooms => rooms;

        // true while the player stands inside and the roof is gone (SuburbsLife hides the window glow then)
        public bool IsOpen => open;
        public Vector3 Center => center;
        public float Yaw => yaw;
        public Vector2 Size => size;
        public Renderer Roof => roof;
        public Renderer Room => inside;

        // True if a player standing here opens the building.
        public bool Contains(Vector3 point) => CutawayMath.Inside(center, yaw, size, point, Margin);

        public Renderer Wall(WallSide side)
        {
            switch (side)
            {
                case WallSide.Front: return front;
                case WallSide.Back: return back;
                case WallSide.Left: return left;
                default: return right;
            }
        }

        void Update()
        {
            if (player == null)
            {
                PlayerController controller = FindAnyObjectByType<PlayerController>();
                player = controller != null ? controller.transform : null;
            }

            if (cam == null || fader == null)
            {
                cam = Camera.main;
                fader = cam != null ? cam.GetComponent<OcclusionFader>() : null;
            }

            if (player == null || fader == null)
                return;

            bool inNow = CutawayMath.Inside(center, yaw, size, player.position, Margin);
            if (inNow == open)
                return;

            open = inNow;
            if (!open)
            {
                fader.Release(this);
                return;
            }

            var near = CutawayMath.NearSides(yaw, -cam.transform.forward);
            var ghosted = new System.Collections.Generic.List<Renderer>();
            var keep = new System.Collections.Generic.List<Renderer> { inside };
            foreach (WallSide side in new[] { WallSide.Front, WallSide.Back, WallSide.Left, WallSide.Right })
                (near.Contains(side) ? ghosted : keep).Add(Wall(side));
            var gone = new System.Collections.Generic.List<Renderer>(roofParts) { roof };
            fader.Hold(this, gone, ghosted, keep);
        }

        void OnDisable()
        {
            if (open && fader != null)
                fader.Release(this);
            open = false;
        }
    }
}
