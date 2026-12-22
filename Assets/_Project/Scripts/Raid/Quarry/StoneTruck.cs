using UnityEngine;

namespace Dustline.Raid
{
    // The haul truck of the call-in exit: drives up while somebody waits for it and backs out when he leaves. Only a picture
    // without colliders: the exit alone decides, and the player stays where he stands.
    public sealed class StoneTruck
    {
        readonly ExtractionZone exit;
        readonly Transform truck;
        readonly float length;
        float u;

        public StoneTruck(Transform parent, ExtractionZone exit)
        {
            this.exit = exit;
            Vector3[] way = QuarryLayout.StoneTruckWay;
            for (int i = 1; i < way.Length; i++)
                length += (way[i] - way[i - 1]).magnitude;
            truck = QuarryModels.Make(QuarryContent.HaulTruck, parent, way[0], 0f);
            if (truck != null)
                truck.gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (exit == null || truck == null)
                return;
            bool called = exit.PlayerInside && exit.IsOpen;
            if (called && u <= 0f)
                Audio.Sfx.Play(QuarrySounds.TruckEngine, exit.transform.position);
            // there a little before the time is up
            u = Mathf.MoveTowards(u, called ? 1f : 0f, dt / Mathf.Max(1f, exit.HoldSeconds * 0.85f));
            if (truck.gameObject.activeSelf != u > 0f)
                truck.gameObject.SetActive(u > 0f);
            if (u <= 0f)
                return;
            float s = length * (1f - (1f - u) * (1f - u));
            Vector3 at = Along(s), way = Along(s + 0.5f) - Along(s - 0.5f);
            way.y = 0f;
            truck.SetPositionAndRotation(at, way.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(way) : truck.rotation);
        }

        Vector3 Along(float s)
        {
            Vector3[] way = QuarryLayout.StoneTruckWay;
            for (int i = 1; i < way.Length; i++)
            {
                float piece = (way[i] - way[i - 1]).magnitude;
                if (s <= piece || i == way.Length - 1)
                    return way[i - 1] + (way[i] - way[i - 1]) * (s / piece);
                s -= piece;
            }
            return way[0];
        }
    }
}
