using Dustline.Player;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // Sits on every house of Old Tungelheim next to its StoreyBuilding. What is inside (rooms, stairs, inner walls) is only
    // drawn while the player is near: the windows are painted, nobody sees it from the street. And the light behind a window
    // goes with its wall, whoever took that away. Uses forceRenderingOff only, so StoreyBuilding, OcclusionFader and
    // LightsOn keep Renderer.enabled for themselves.
    [DisallowMultipleComponent]
    public sealed class OldTownInteriors : MonoBehaviour
    {
        public const float Near = 11f;
        const float Every = 0.1f;

        [SerializeField] Rect footprint;
        [SerializeField] Renderer[] inside = new Renderer[0];
        // one wall for every light
        [SerializeField] Renderer[] lights = new Renderer[0];
        [SerializeField] Renderer[] walls = new Renderer[0];

        Transform player;
        float next;
        bool shown = true;

        public void Setup(Rect area, Renderer[] rooms, Renderer[] windowLights, Renderer[] theirWalls)
        {
            footprint = area;
            inside = rooms;
            lights = windowLights;
            walls = theirWalls;
        }

        public static bool Shows(Rect area, Vector3 at) => StoreyMath.Contains(area, Near, at);

        void Start()
        {
            // not all houses in the same frame
            next = Time.time + Random.value * Every;
            Show(false);
        }

        void LateUpdate()
        {
            if (Time.time < next)
                return;
            next = Time.time + Every;
            if (player == null)
            {
                PlayerController controller = FindAnyObjectByType<PlayerController>();
                if (controller == null)
                    return;
                player = controller.transform;
            }
            Show(Shows(footprint, player.position));
            for (int i = 0; i < lights.Length && i < walls.Length; i++)
                if (lights[i] != null)
                    lights[i].forceRenderingOff = walls[i] != null && !walls[i].enabled;
        }

        void Show(bool on)
        {
            if (on == shown)
                return;
            shown = on;
            foreach (Renderer r in inside)
                if (r != null)
                    r.forceRenderingOff = !on;
        }
    }
}
