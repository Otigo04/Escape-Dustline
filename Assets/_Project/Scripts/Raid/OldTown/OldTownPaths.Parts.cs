using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // What the ways of Old Tungelheim share: their models, the ground under a landing, and marks that vanish with a roof.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class OldTownPathParts
    {
        public static readonly Color Cobble = new Color(0.486f, 0.459f, 0.424f), Cream = new Color(0.886f, 0.824f, 0.698f), Brass = new Color(0.788f, 0.6f, 0.243f), Brick = new Color(0.647f, 0.282f, 0.184f);
        public static readonly Color Signal = new Color(1f, 0.29f, 0.18f), TunnelGreen = new Color(0.498f, 1f, 0.769f), Dial = new Color(1f, 0.89f, 0.627f);

        const float Slack = 0.6f;

        static readonly RaycastHit[] hits = new RaycastHit[12];

        // forward (+z) looks this way
        public static float YawOf(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

        // The floor at a place that is expected at this height. False when there is none near it, or only one further down.
        public static bool Floor(Vector3 at, out Vector3 ground)
        {
            ground = at;
            int count = Physics.RaycastNonAlloc(at + Vector3.up * 1.6f, Vector3.down, hits, 1.6f + Slack, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
                if (hits[i].point.y > best && hits[i].collider.GetComponentInParent<Health>() == null)
                    best = hits[i].point.y;
            ground.y = best;
            // on top of something is not on the floor
            return best > at.y - Slack && best < at.y + Slack;
        }

        // The first free place to come down at. False: there is none, so nobody sets off.
        public static bool Landing(float aside, Vector3 from, Vector3 to, out Vector3 at)
        {
            Vector3 way = OldTownPathsMath.Way(from, to);
            for (int i = 0; i < OldTownPathsMath.Spots; i++)
                if (Floor(OldTownPathsMath.Spot(i, aside, way, to), out at) && ForestBodies.HasRoom(at) && QuarryModels.Clear(at, 0.75f))
                    return true;
            // somebody stands in the way: room enough all the same
            for (int i = 0; i < OldTownPathsMath.Spots; i++)
                if (Floor(OldTownPathsMath.Spot(i, aside, way, to), out at) && ForestBodies.HasRoom(at))
                    return true;
            at = to;
            return false;
        }

        // An invisible wall on the ground: nobody walks over the edge, and bullets pass above. carve: enemies walk around it.
        public static void Rail(Transform parent, string name, Vector3 center, Vector3 size, float yaw, bool carve = false)
        {
            Transform rail = QuarryModels.Empty(name, parent, center, yaw);
            rail.gameObject.AddComponent<BoxCollider>().size = size;
            if (carve)
                QuarryModels.Block(rail, Vector3.zero, size);
        }
    }

    // The things that stand on a roof but do not belong to the house (StoreyBuilding): they go when the roof is taken away.
    public sealed class RoofThings
    {
        sealed class Thing
        {
            public Vector3 At;
            public Renderer[] Renderers;
            public bool Hidden;
        }

        readonly List<Thing> things = new List<Thing>();

        public void Add(Transform thing)
        {
            if (thing != null)
                things.Add(new Thing { At = thing.position, Renderers = thing.GetComponentsInChildren<Renderer>(true) });
        }

        public void Tick()
        {
            foreach (Thing thing in things)
            {
                StoreyBuilding house = StoreyBuilding.At(thing.At);
                bool hide = house != null && house.IsFloorHidden(thing.At, Storeys.FloorOf(thing.At.y));
                if (hide == thing.Hidden)
                    continue;
                thing.Hidden = hide;
                foreach (Renderer r in thing.Renderers)
                    if (r != null)
                        r.forceRenderingOff = hide;
            }
        }
    }

    // The sounds of the ways and the clock. Until a recording is there, an older sound takes its place.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class OldTownPathSounds
    {
        public const string Leap = "roof_leap", Land = "roof_land", Cable = "zip_ride", CableEnd = "zip_end", Cloth = "awning_bounce", Stair = "tunnel_stairs";
        public const string Bell = "town_bell", Pigeons = "pigeons_up", Door = "hour_door", TramBell = "tram_bell", TramRun = "ghost_tram";

        static readonly Dictionary<string, string> standIns = new Dictionary<string, string>
        {
            { Leap, "dodge_roll" }, { Land, "step_concrete_run" }, { Cable, "ropeway_run" }, { CableEnd, "ropeway_dock" }, { Cloth, "trap_net" }, { Stair, "step_concrete_walk" },
            { Bell, "furnace_bell" }, { Pigeons, "kestrel_rise" }, { Door, "vault_door" }, { TramBell, "crossing_bell" }, { TramRun, "express_pass" }
        };

        public static IReadOnlyDictionary<string, string> StandIns => standIns;

        static string Pick(string id)
        {
            AudioService service = AudioService.Instance;
            return service == null || service.Find(id) != null || !standIns.TryGetValue(id, out string other) ? id : other;
        }

        public static void Play(string id, Vector3 at, float volume = 1f, float pitch = 1f) => Sfx.Play(Pick(id), at, volume, pitch);

        public static void PlayFlat(string id, float volume = 1f, float pitch = 1f) => Sfx.PlayFlat(Pick(id), volume, pitch);
    }
}
