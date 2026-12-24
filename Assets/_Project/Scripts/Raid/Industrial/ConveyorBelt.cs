using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    // A running belt: pushes whoever stands on it along its length, without damage. The player walks 3.1 m/s, so he gets
    // anywhere against it. Arrows show the way it runs; without power it stands still.
    [RequireComponent(typeof(HazardZone))]
    public sealed class ConveyorBelt : MonoBehaviour
    {
        const float ArrowEvery = 2.4f;
        // the top of the belt above the floor
        const float Top = 0.5f;

        [SerializeField] bool reversed;

        HazardZone zone;
        Transform[] arrows;
        Vector3 direction;
        float from, length, travel;
        bool alongX;
        bool built;

        public Vector3 Direction => direction;

        public void Setup(IndustrialLayout.Hazard data, bool runsBack = false)
        {
            reversed = runsBack;
            GetComponent<HazardZone>().Setup(data);
        }

        void Start()
        {
            zone = GetComponent<HazardZone>();
            Rect area = zone.Area;
            alongX = area.width >= area.height;
            // the two belts of a hall run against each other
            bool back = reversed || (area.center.y > -36f && alongX);
            direction = (alongX ? Vector3.right : Vector3.forward) * (back ? -1f : 1f);
            from = alongX ? area.xMin : area.yMin;
            length = alongX ? area.width : area.height;
        }

        void Update()
        {
            if (!zone.Near)
            {
                if (built && arrows[0].gameObject.activeSelf)
                    ShowArrows(false);
                return;
            }
            if (!built)
                Build();
            else if (!arrows[0].gameObject.activeSelf)
                ShowArrows(true);
            if (!zone.Powered)
                return;

            travel = Mathf.Repeat(travel + HazardMath.BeltSpeed * Time.deltaTime, ArrowEvery);
            PlaceArrows();

            Vector3 push = (direction * HazardMath.BeltSpeed + Vector3.down * 0.5f) * Time.deltaTime;
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || !zone.Contains(body.transform.position))
                    continue;
                if (body.TryGetComponent(out CharacterController controller) && controller.enabled)
                    controller.Move(push);
            }
        }

        void Build()
        {
            built = true;
            int count = Mathf.Max(1, Mathf.FloorToInt(length / ArrowEvery));
            arrows = new Transform[count];
            Quaternion turn = Quaternion.LookRotation(direction);
            for (int i = 0; i < count; i++)
            {
                var arrow = new GameObject("Belt Arrow").transform;
                arrow.SetParent(transform, false);
                arrow.rotation = turn;
                HazardParts.Box(arrow, "Left", new Vector3(-0.2f, 0f, 0f), new Vector3(0.12f, 0.02f, 0.62f), HazardParts.Yellow, true).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                HazardParts.Box(arrow, "Right", new Vector3(0.2f, 0f, 0f), new Vector3(0.12f, 0.02f, 0.62f), HazardParts.Yellow, true).transform.localRotation = Quaternion.Euler(0f, -45f, 0f);
                arrows[i] = arrow;
            }
            PlaceArrows();
        }

        void ShowArrows(bool on)
        {
            foreach (Transform arrow in arrows)
                arrow.gameObject.SetActive(on);
        }

        void PlaceArrows()
        {
            Rect area = zone.Area;
            bool forward = alongX ? direction.x > 0f : direction.z > 0f;
            for (int i = 0; i < arrows.Length; i++)
            {
                float way = i * ArrowEvery + travel;
                float at = forward ? from + way : from + length - way;
                at = Mathf.Clamp(at, from + 0.4f, from + length - 0.4f);
                float y = zone.GroundY + Top + 0.03f;
                arrows[i].position = alongX ? new Vector3(at, y, area.center.y) : new Vector3(area.center.x, y, at);
            }
        }
    }
}
