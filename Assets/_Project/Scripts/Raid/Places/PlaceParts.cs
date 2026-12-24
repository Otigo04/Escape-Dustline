using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    public static class PlaceModels
    {
        // Only to look at: no colliders. fallback: the size of a box in its place.
        public static Transform Make(GameObject prefab, string name, Transform parent, Vector3 at, float yaw, Vector3 fallback, Color color)
        {
            Transform root = QuarryModels.Empty(name, parent, at, yaw);
            if (prefab == null)
            {
                HazardParts.Box(root, "Body", new Vector3(0f, fallback.y * 0.5f, 0f), fallback, color);
                return root;
            }
            // under the root with the turn the FBX brings along
            Transform model = Object.Instantiate(prefab, root).transform;
            model.localPosition = Vector3.zero;
            model.localRotation = prefab.transform.localRotation;
            HazardParts.DropColliders(model);
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("COL_", System.StringComparison.Ordinal))
                    r.enabled = false;
                r.renderingLayerMask |= NightFill.FillLayer;
            }
            return root;
        }

        // Solid from now on, and everybody walks around it.
        public static void Solid(Transform root, Vector3 center, Vector3 size)
        {
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            QuarryModels.Block(root, center, size);
        }

        // Null when the graphics settings want no such lights.
        public static Light Lamp(Transform parent, string name, Vector3 at, Color color, float range, float intensity) =>
            Profile.GraphicsApplier.Knobs.EffectLights == Profile.EffectLights.None ? null : ForestModels.Lamp(parent, name, at, color, range, intensity);
    }

    // Something that calls the people of the map to one place (a bell, a drill): the nearest squads that move about anyway
    // walk there and stand around. Who is in a fight stays in it, bosses and those who live in a house or a stronghold do
    // not come. Afterwards they go back by themselves (EnemyMind).
    public sealed class PlaceCall
    {
        // an alarm is looked into for some seconds only: called again before they lose interest
        const float CallEvery = 3f, Apart = 1.6f;
        const int MostSquads = 3;

        readonly List<SquadBrain> called = new List<SquadBrain>();
        Vector3 place;
        float next;

        public void Begin(Vector3 at, float within)
        {
            place = at;
            next = 0f;
            called.Clear();
            for (int i = 0; i < SquadBrain.All.Count; i++)
            {
                SquadBrain squad = SquadBrain.All[i];
                if (squad != null && !squad.Stays && Far(squad.Home) < within * within && !HasBoss(squad))
                    called.Add(squad);
            }
            called.Sort((a, b) => Far(a.Home).CompareTo(Far(b.Home)));
            if (called.Count > MostSquads)
                called.RemoveRange(MostSquads, called.Count - MostSquads);
        }

        public void Tick(float dt)
        {
            next -= dt;
            if (next > 0f)
                return;
            next = CallEvery;
            int seat = 0;
            foreach (SquadBrain squad in called)
            {
                if (squad == null)
                    continue;
                foreach (RangedEnemy member in squad.Members)
                {
                    if (member == null || member.Mind == null || member.Health == null || member.Health.IsDead)
                        continue;
                    // counted before the fight is asked for, so nobody changes his place
                    Vector3 to = place + Seat(seat++);
                    if (member.IsEngaged || member.Mind.State == MindState.Engaged || member.Mind.State == MindState.Search)
                        continue;
                    member.Mind.Alarm(QuarryModels.Stand(to, 1.5f, out Vector3 at) ? at : place);
                }
            }
        }

        public void End() => called.Clear();

        // rings of six around the middle
        public static Vector3 Seat(int number)
        {
            float a = (number % 6 + number / 6 * 0.5f) * Mathf.PI / 3f, far = Apart * (1 + number / 6);
            return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * far;
        }

        float Far(Vector3 home)
        {
            float dx = home.x - place.x, dz = home.z - place.z;
            return dx * dx + dz * dz;
        }

        static bool HasBoss(SquadBrain squad)
        {
            foreach (RangedEnemy member in squad.Members)
                if (member != null && member.Health != null && QuarryModels.IsBoss(member.Health))
                    return true;
            return false;
        }
    }

    // Something that rolls along a measured course and looks where it goes: whatever solid stands before it that the course
    // does not know (a barricade of this raid, a camp) ends the ride.
    public sealed class PlaceRide
    {
        static readonly Collider[] hits = new Collider[24];

        public readonly StreetCourse Course;
        readonly Transform body;
        float at;

        public float At => at;
        public bool Arrived => at >= Course.Length;
        public Vector3 Point => Course.Point(at);
        public Vector3 Way => Course.Way(at);

        public PlaceRide(StreetCourse course, Transform moving)
        {
            Course = course;
            body = moving;
            // barrels scattered on the road would blow up under it: they are not there today
            for (int i = Destructible.Active.Count - 1; i >= 0; i--)
            {
                Destructible one = Destructible.Active[i];
                if (one != null && one.Kind == DestructibleKind.Explosive && OnTheWay(one.transform.position))
                    one.gameObject.SetActive(false);
            }
        }

        bool OnTheWay(Vector3 p)
        {
            for (float d = 0f; d < Course.Length; d += 1f)
            {
                Vector3 to = p - Course.Point(d);
                if (Mathf.Abs(to.y) < 2f && to.x * to.x + to.z * to.z < (Course.HalfWidth + 0.8f) * (Course.HalfWidth + 0.8f))
                    return true;
            }
            return false;
        }

        // Runs over the planks and sandbags that were scattered on the road (DestructibleScatter): they are no wall.
        public void Smash(float ahead)
        {
            Vector3 way = Way, middle = Point + way * (Course.HalfLength + ahead * 0.5f) + Vector3.up * 0.8f;
            int count = Physics.OverlapBoxNonAlloc(middle, new Vector3(Course.HalfWidth, 0.7f, ahead * 0.5f), hits, Quaternion.LookRotation(way), ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Destructible one = hits[i].GetComponentInParent<Destructible>();
                if (one != null && one.Kind != DestructibleKind.Explosive)
                    one.Break();
            }
        }

        public void Move(float meters)
        {
            at = Mathf.Min(Course.Length, at + meters);
            body.SetPositionAndRotation(Point, Quaternion.LookRotation(Way));
        }

        // Something solid right before it. Bodies, the edge of the map and what lies on the ground do not count.
        public bool Blocked(float ahead)
        {
            Vector3 way = Way, middle = Point + way * (Course.HalfLength + ahead * 0.5f) + Vector3.up * 1.1f;
            int count = Physics.OverlapBoxNonAlloc(middle, new Vector3(Course.HalfWidth * 0.8f, 0.6f, ahead * 0.5f), hits, Quaternion.LookRotation(way), ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!hits[i].transform.IsChildOf(body) && !hits[i].name.StartsWith("Boundary", System.StringComparison.Ordinal) && !(hits[i] is CharacterController) && hits[i].attachedRigidbody == null && hits[i].GetComponentInParent<Health>() == null)
                    return true;
            return false;
        }

        // Somebody alive before it?
        public Health Ahead(float within)
        {
            Vector3 middle = Point, way = Way;
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health one = bodies[i];
                if (one == null || one.IsDead || !World.Storeys.Same(QuarryModels.Feet(one), middle.y))
                    continue;
                Vector3 d = one.transform.position - middle;
                float ahead = d.x * way.x + d.z * way.z, side = d.x * way.z - d.z * way.x;
                if (ahead > 0f && ahead < Course.HalfLength + within && Mathf.Abs(side) < Course.HalfWidth + 0.5f)
                    return one;
            }
            return null;
        }
    }
}
