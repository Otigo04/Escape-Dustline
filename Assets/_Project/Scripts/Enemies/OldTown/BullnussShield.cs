using System;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The closed walnut shell in front of him: something solid of its own, so bullets end on it and never reach him. Whoever
    // hit it is told to the boss. It stands beside him, not under him, and lets every body through.
    public sealed class BullnussShield : MonoBehaviour
    {
        const float Endless = 1e8f;
        // so far before his middle that it covers BullnussMath.ShellHalfAngle to each side and nothing of his back
        const float Before = 0.72f, Radius = 0.92f;
        static readonly Color Iron = new Color(0.3f, 0.31f, 0.33f);

        CapsuleCollider hull;

        public static BullnussShield Create(Action<DamageInfo> hit)
        {
            var go = new GameObject("Bullnuss Shield");
            go.SetActive(false);
            var shield = go.AddComponent<BullnussShield>();
            shield.hull = go.AddComponent<CapsuleCollider>();
            shield.hull.radius = Radius;
            shield.hull.height = 3.6f;
            var skin = new GameObject("Skin").transform;
            skin.SetParent(go.transform, false);
            // a prop that never breaks: the bullets already know how to hit one
            var prop = go.AddComponent<Destructible>();
            prop.Configure(DestructibleKind.Sandbag, Endless, skin, Iron, 0f);
            prop.Damaged += (_, info) => hit(info);
            return shield;
        }

        // ground: under his feet.
        public void Hold(Vector3 ground, Vector3 forward)
        {
            transform.SetPositionAndRotation(ground + forward * Before + Vector3.up * 1.8f, Quaternion.LookRotation(forward));
            if (gameObject.activeSelf)
                return;
            gameObject.SetActive(true);
            foreach (Health body in Health.Active)
                foreach (Collider c in body.GetComponentsInChildren<Collider>())
                    Physics.IgnoreCollision(hull, c);
        }

        public void Drop()
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }
    }
}
