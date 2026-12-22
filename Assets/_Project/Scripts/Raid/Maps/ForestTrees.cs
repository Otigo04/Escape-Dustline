using UnityEngine;

namespace Dustline.Raid
{
    // The crowns of Blackpine Forest: many renderers with a few shared meshes and one material. Each gets the same property
    // block, which takes it out of the SRP batcher, so that all crowns of one shape are drawn together (GPU instancing). Only the
    // cells around the player are switched on, so nobody has to look through a thousand trees (culling, OcclusionFader).
    // The trunks and their colliders are not in here, they always stand. Set up by ForestBuilder.
    public sealed class ForestTrees : MonoBehaviour
    {
        public const float CellSize = 22f;
        // from the player to the middle of a cell: half a screen, half a cell, a tall tree and what one runs in a second
        const float ShowWithin = 46f, HideBeyond = 52f, LookEvery = 0.5f;

        static readonly int Shade = Shader.PropertyToID("_ForestCrown");

        // one per cell, named by nothing; the middle is its position
        [SerializeField] GameObject[] cells = new GameObject[0];

        MaterialPropertyBlock block;
        Transform player;
        float next;

        public void Setup(GameObject[] made) => cells = made;

        void Start()
        {
            block = new MaterialPropertyBlock();
            block.SetFloat(Shade, 1f);
            foreach (GameObject cell in cells)
                Mark(cell);
        }

        // also after a cell was away: a crown that was seen through has lost its block
        void Mark(GameObject cell)
        {
            foreach (MeshRenderer r in cell.GetComponentsInChildren<MeshRenderer>(true))
                r.SetPropertyBlock(block);
        }

        void Update()
        {
            if (Time.time < next)
                return;
            next = Time.time + LookEvery;
            if (player == null)
            {
                var controller = FindAnyObjectByType<Player.PlayerController>();
                if (controller == null)
                    return;
                player = controller.transform;
            }

            Vector3 at = player.position;
            foreach (GameObject cell in cells)
            {
                Vector3 to = cell.transform.position - at;
                float far = to.x * to.x + to.z * to.z;
                if (cell.activeSelf ? far <= HideBeyond * HideBeyond : far > ShowWithin * ShowWithin)
                    continue;
                bool show = !cell.activeSelf;
                if (show)
                    Mark(cell);
                cell.SetActive(show);
            }
        }
    }
}
