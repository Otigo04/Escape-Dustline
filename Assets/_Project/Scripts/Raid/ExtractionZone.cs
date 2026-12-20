using UnityEngine;

namespace Dustline.Raid
{
    // The way out. The player has to stand inside for a few seconds, leaving resets the progress.
    public class ExtractionZone : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] float radius = 2.5f;
        [SerializeField, Min(0.1f)] float holdSeconds = 3f;
        [SerializeField] Transform visual;

        float heldFor;

        // Closed for now, for example until the tutorial is through.
        public bool Locked { get; set; }

        public float Radius => radius;
        // The skill tree (Escape artist) makes it up to 40 % shorter.
        public float HoldSeconds => holdSeconds * (Save.GameSession.Current != null ? Save.GameSession.Current.Tree.ExtractionMultiplier : 1f);
        public bool PlayerInside { get; private set; }

        // 0 to 1, how far the extraction has come.
        public float Progress01 => Mathf.Clamp01(heldFor / HoldSeconds);

        void Awake() => ApplyVisualScale();

        void OnValidate() => ApplyVisualScale();

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.State != RaidState.Running || manager.Player == null || manager.Player.IsDead || Locked)
            {
                PlayerInside = false;
                heldFor = 0f;
                return;
            }

            Vector3 offset = manager.Player.transform.position - transform.position;
            offset.y = 0f;
            PlayerInside = offset.sqrMagnitude <= radius * radius;

            if (!PlayerInside)
            {
                heldFor = 0f;
                return;
            }

            heldFor += Time.deltaTime;
            if (heldFor >= HoldSeconds)
            {
                heldFor = HoldSeconds;
                manager.Extract();
            }
        }

        void ApplyVisualScale()
        {
            if (visual != null)
                visual.localScale = new Vector3(radius * 2f, visual.localScale.y, radius * 2f);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
