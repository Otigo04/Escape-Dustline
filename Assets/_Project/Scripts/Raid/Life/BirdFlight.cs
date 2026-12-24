using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // Seven birds in a wedge that cross the sky above the player now and then. One flock, used again and again.
    public sealed class BirdFlight : MonoBehaviour
    {
        const int Birds = 7;
        // below the camera, above the roofs
        const float Height = 8.5f, Speed = 7.5f, Ahead = 42f, Call = 0.35f;

        readonly Transform[] bodies = new Transform[Birds], left = new Transform[Birds], right = new Transform[Birds];
        Vector3 from, way, side;
        float flown;
        bool called;

        public bool Flying => gameObject.activeSelf;

        // Null without the model.
        public static BirdFlight Create(LifeContent content, Transform parent)
        {
            GameObject prefab = content.Get(LifeContent.Bird);
            if (prefab == null)
                return null;
            var go = new GameObject("Bird Flight");
            go.transform.SetParent(parent, false);
            var made = go.AddComponent<BirdFlight>();
            for (int i = 0; i < Birds; i++)
            {
                Transform bird = Instantiate(prefab, go.transform).transform;
                bird.name = "Bird";
                made.bodies[i] = bird;
                made.left[i] = HazardParts.Find(bird, "Anim_Wing_L");
                made.right[i] = HazardParts.Find(bird, "Anim_Wing_R");
                foreach (Renderer r in bird.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.renderingLayerMask |= NightFill.FillLayer;
                }
            }
            go.SetActive(false);
            return made;
        }

        public void Cross(Vector3 over, float yaw)
        {
            way = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            side = Vector3.Cross(Vector3.up, way);
            from = new Vector3(over.x, over.y + Height, over.z) - way * Ahead;
            flown = 0f;
            called = false;
            gameObject.SetActive(true);
            Pose();
        }

        void Update()
        {
            flown += Speed * Time.deltaTime;
            if (!called && flown > Ahead * 0.8f)
            {
                called = true;
                Audio.Sfx.Play("kestrel_call", from + way * flown, Call, 0.85f);
            }
            if (flown > Ahead * 2.2f)
                gameObject.SetActive(false);
            else
                Pose();
        }

        void Pose()
        {
            Quaternion ahead = Quaternion.LookRotation(way);
            for (int i = 0; i < Birds; i++)
            {
                Vector2 place = LifePlan.InWedge(i);
                float sway = Mathf.Sin(Time.time * 0.8f + i * 1.9f);
                bodies[i].SetPositionAndRotation(from + way * (flown + place.y) + side * (place.x + sway * 0.18f) + Vector3.up * (sway * 0.25f), ahead);
                float flap = LifePlan.Flap(Time.time, i);
                if (left[i] != null)
                    left[i].localRotation = Quaternion.Euler(0f, 0f, -flap);
                if (right[i] != null)
                    right[i].localRotation = Quaternion.Euler(0f, 0f, flap);
            }
        }
    }
}
