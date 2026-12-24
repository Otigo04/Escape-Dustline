using UnityEngine;

namespace Dustline.Raid
{
    // A spot a map keeps free of scattered destructibles (DestructibleScatter): a doorway, a scripted scene, a narrow
    // bridge. Placed by hand; radius in meters.
    public class ScatterBlocker : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] float radius = 4f;
        public float Radius => radius;

        // for what is put up when the raid starts
        public void Setup(float meters) => radius = meters;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
