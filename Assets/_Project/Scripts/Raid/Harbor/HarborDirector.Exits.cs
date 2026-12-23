using UnityEngine;

namespace Dustline.Raid
{
    // What picks the player up at an exit on the water. Only a picture without colliders: the exit alone decides, and the
    // player stays where he stands.
    // The pilot boat lies off the mole as soon as the lamp of the lighthouse burns. The night submarine rises out of the
    // water while somebody calls it, and dives when he leaves.
    public sealed class ExitBoat
    {
        const float PilotSeconds = 9f, Depth = 4.2f;

        // where they lie (the water next to the exit), and where the pilot boat comes from
        public static readonly Vector3 PilotAt = new Vector3(-92f, HarborPlan.WaterY, 11.6f), PilotFrom = new Vector3(-150f, HarborPlan.WaterY, -10f);
        public static readonly Vector3 SubAt = new Vector3(-105f, HarborPlan.WaterY, -40f);

        readonly ExtractionZone exit;
        readonly Transform boat, hatch;
        readonly bool dives;
        float u, nextRun;

        ExitBoat(ExtractionZone exit, Transform boat, bool dives)
        {
            this.exit = exit;
            this.boat = boat;
            this.dives = dives;
            hatch = HarborModels.Part(boat, "Anim_Hatch");
            boat.gameObject.SetActive(false);
        }

        public static ExitBoat Pilot(Transform parent, ExtractionZone exit)
        {
            Transform boat = HarborModels.Make(HarborContent.PilotBoat, parent, PilotFrom, 90f);
            if (boat == null)
            {
                boat = QuarryModels.Empty("Pilot Boat", parent, PilotFrom, 90f);
                HazardParts.Box(boat, "Hull", new Vector3(0f, 0.4f, 0f), new Vector3(2.8f, 1.2f, 9f), HarborModels.Coral);
                HazardParts.Box(boat, "Cabin", new Vector3(0f, 1.9f, 0.6f), new Vector3(2f, 1.8f, 3f), HarborModels.White);
                HazardParts.Box(boat, "Lamp", new Vector3(0f, 3f, 0.6f), new Vector3(0.3f, 0.3f, 0.3f), HarborModels.Amber, true);
            }
            return new ExitBoat(exit, boat, false);
        }

        public static ExitBoat Submarine(Transform parent, ExtractionZone exit)
        {
            Transform boat = HarborModels.Make(HarborContent.NightSub, parent, SubAt, 90f);
            if (boat == null)
            {
                boat = QuarryModels.Empty("Night Submarine", parent, SubAt, 90f);
                HazardParts.Box(boat, "Hull", new Vector3(0f, 0.1f, 0f), new Vector3(2.6f, 1.8f, 16f), HarborModels.Dark);
                HazardParts.Box(boat, "Tower", new Vector3(0f, 1.8f, 0f), new Vector3(1.5f, 2f, 3f), HarborModels.Dark);
                HazardParts.Box(boat, "Lamp", new Vector3(0f, 2.95f, 0f), new Vector3(0.25f, 0.25f, 0.25f), HarborModels.Green, true);
            }
            return new ExitBoat(exit, boat, true);
        }

        public void Tick(float dt)
        {
            if (exit == null || boat == null)
                return;
            // the ghost liner takes her place for a while, the exit works all the same
            bool here = exit.IsOpen && (dives ? exit.PlayerInside : !HarborTraffic.Blocked(PilotAt, 3f));
            if (dives && here && Time.time >= nextRun)
            {
                nextRun = Time.time + 4f;
                HarborSounds.Play(HarborSounds.SubRise, SubAt, 0.8f, 0.9f);
                HarborSpray.Ring(SubAt, 2.5f, 6, 1.6f);
            }
            // there a little before the time is up
            float was = u;
            u = Mathf.MoveTowards(u, here ? 1f : 0f, dt / (dives ? Mathf.Max(1f, exit.HoldSeconds * 0.8f) : PilotSeconds));
            if (!dives && was <= 0f && u > 0f)
                HarborSounds.Play(HarborSounds.PilotBoat, PilotAt, 0.9f);
            if (boat.gameObject.activeSelf != u > 0f)
                boat.gameObject.SetActive(u > 0f);
            if (u <= 0f)
                return;
            float soft = 1f - (1f - u) * (1f - u), sway = Mathf.Sin(Time.time * 1.3f) * 1.5f, bob = Mathf.Sin(Time.time * 1.7f) * 0.06f;
            if (dives)
            {
                boat.SetPositionAndRotation(SubAt + Vector3.up * (bob - (1f - soft) * Depth), Quaternion.Euler((1f - soft) * -9f, 90f, sway * 0.5f));
                if (hatch != null)
                    hatch.localRotation = Quaternion.Euler(-100f * Mathf.InverseLerp(0.8f, 1f, u), 0f, 0f);
            }
            else
            {
                Vector3 at = Vector3.Lerp(PilotFrom, PilotAt, soft);
                Quaternion ahead = Quaternion.LookRotation(PilotAt - PilotFrom);
                boat.SetPositionAndRotation(at + Vector3.up * bob, Quaternion.Slerp(ahead, Quaternion.Euler(0f, 90f, 0f), u * u) * Quaternion.Euler(0f, 0f, sway));
            }
        }
    }
}
