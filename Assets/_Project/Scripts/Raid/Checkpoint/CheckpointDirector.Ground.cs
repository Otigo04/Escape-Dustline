using Dustline.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Where something may come down on this map, by its plan alone: on open ground, never in the wall or the wire at its
    // foot, the river, a mine field, a house, the vault or the place that is kept free for the boss.
    public static class CheckpointGround
    {
        // away from the edge of the map, and from the banks of the river
        const float Edge = 4f, Bank = 1f;
        const float SpiralStep = 1.5f, SpiralReach = 30f;
        const int PerTurn = 12;
        public const int SpiralPoints = 1 + PerTurn * (int)(SpiralReach / SpiralStep);

        // room: how far away all of that has to be
        public static bool Open(float x, float z, float room = 1f)
        {
            if (Mathf.Abs(x) > CheckpointPlan.HalfX - Edge || Mathf.Abs(z) > CheckpointPlan.HalfZ - Edge)
                return false;
            if (x > CheckpointPlan.WallWest - room && x < CheckpointPlan.ApronEast + room)
                return false;
            if (x > CheckpointPlan.RiverWest - Bank - room && x < CheckpointPlan.RiverEast + Bank + room || Within(CheckpointPlan.Bridge, x, z, room))
                return false;
            float bx = x - CheckpointPlan.BossHome.x, bz = z - CheckpointPlan.BossHome.z, far = CheckpointPlan.ArenaRadius + room;
            if (bx * bx + bz * bz < far * far)
                return false;
            foreach (Rect field in CheckpointPlan.MineFields)
                if (Within(field, x, z, room))
                    return false;
            foreach (CheckpointLayout.Landmark landmark in CheckpointLayout.Landmarks)
                if (landmark.Id != "plaza" && Within(landmark.Area, x, z, room))
                    return false;
            return !Within(CheckpointLayout.VaultSpot.Area, x, z, room);
        }

        static bool Within(Rect r, float x, float z, float room) => x > r.xMin - room && x < r.xMax + room && z > r.yMin - room && z < r.yMax + room;

        // Point i of a spiral around a place, 0 is the place itself.
        public static Vector3 Around(Vector3 at, int i)
        {
            if (i <= 0)
                return new Vector3(at.x, 0f, at.z);
            int turn = (i - 1) / PerTurn;
            float a = ((i - 1) % PerTurn + turn * 0.5f) / PerTurn * Mathf.PI * 2f, far = (turn + 1) * SpiralStep;
            return new Vector3(at.x + Mathf.Cos(a) * far, 0f, at.z + Mathf.Sin(a) * far);
        }

        // The nearest open place. There is one within reach of every point of the map.
        public static bool Nearest(Vector3 wanted, float room, out Vector3 at)
        {
            for (int i = 0; i < SpiralPoints; i++)
            {
                at = Around(wanted, i);
                if (Open(at.x, at.z, room))
                    return true;
            }
            at = new Vector3(wanted.x, 0f, wanted.z);
            return false;
        }

        // On one of the ways through the wall, give or take room? Lightning strikes the wire, but never there.
        public static bool InPassage(float z, float room)
        {
            foreach (CheckpointPlan.Passage passage in CheckpointPlan.Passages)
                if (Mathf.Abs(z - passage.Z) < passage.Width * 0.5f + room)
                    return true;
            return false;
        }
    }

    // The same in the scene: a place that also can be walked to from the start of the map, so nothing worth taking lands
    // where nobody gets it.
    public sealed class CheckpointLanding
    {
        const int MostPaths = 8;

        readonly Vector3 home;
        readonly NavMeshPath path = new NavMeshPath();

        public CheckpointLanding()
        {
            Vector3 start = CheckpointLayout.PlayerStart;
            home = NavMesh.SamplePosition(start, out NavMeshHit hit, 6f, NavMesh.AllAreas) ? hit.position : start;
        }

        public Vector3 Find(Vector3 wanted, float room = 1f)
        {
            int paths = 0;
            Vector3 second = default;
            bool any = false;
            for (int i = 0; i < CheckpointGround.SpiralPoints && paths < MostPaths; i++)
            {
                Vector3 at = CheckpointGround.Around(wanted, i);
                if (!CheckpointGround.Open(at.x, at.z, room) || !QuarryModels.Stand(at, 1f, out Vector3 ground) || ground.y > 1f || !CheckpointGround.Open(ground.x, ground.z, room * 0.5f))
                    continue;
                if (!any)
                {
                    any = true;
                    second = ground;
                }
                paths++;
                if (NavMesh.CalculatePath(home, ground, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                    return ground;
            }
            // no way found from the start (a gate that is shut, a car in the way): at least a place one can stand on
            if (any)
                return second;
            CheckpointGround.Nearest(wanted, room, out Vector3 plain);
            return plain;
        }
    }

    // Hits in a circle in the name of an event, on one storey. The boss loses little and never his last bit (HazardZone).
    public static class CheckpointHits
    {
        public static void Circle(HazardZone hand, Vector3 at, float radius, float enemy, float player, float shove, float stun = 0f)
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || !World.Storeys.Same(QuarryModels.Feet(body), at.y))
                    continue;
                Vector3 d = body.transform.position - at;
                d.y = 0f;
                if (d.sqrMagnitude > radius * radius)
                    continue;
                bool boss = QuarryModels.IsBoss(body);
                if (!hand.Strike(body, body.Team == Team.Player ? player : boss ? Mathf.Min(enemy, 60f) : enemy) || body == null || body.IsDead)
                    continue;
                if (stun > 0f && body.Team != Team.Player)
                    StunStatus.Apply(body, stun);
                if (shove > 0f && !boss)
                    Fx.KnockbackReceiver.Throw(body.gameObject, BlastMath.ThrowDirection(at, body.transform.position, Vector3.back) * shove);
            }
            Destructible.BlastAll(at + Vector3.up * 0.2f, enemy, radius, hand.gameObject);
        }

        // Enemies that stare into the light: they neither walk nor shoot for a moment.
        public static void Dazzle(Vector3 at, float radius, float seconds)
        {
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || body.Team == Team.Player || !World.Storeys.Same(QuarryModels.Feet(body), at.y))
                    continue;
                Vector3 d = body.transform.position - at;
                if (d.x * d.x + d.z * d.z <= radius * radius)
                    StunStatus.Apply(body, seconds);
            }
        }
    }

    // Something an event puts up on a storey of the wall: it hides with that storey (StoreyBuilding), else it would hang in
    // the air beside whoever stands below.
    public sealed class StoreyThing
    {
        readonly Vector3 at;
        readonly int floor;
        readonly Renderer[] renderers;
        World.StoreyBuilding building;
        bool looked, hidden;

        public StoreyThing(Transform root)
        {
            at = root.position;
            floor = World.Storeys.FloorOf(at.y);
            renderers = root.GetComponentsInChildren<Renderer>(true);
        }

        public void Tick()
        {
            if (!looked)
            {
                looked = true;
                building = World.StoreyBuilding.At(at);
            }
            bool hide = building != null && building.IsFloorHidden(at, floor);
            if (hide == hidden)
                return;
            hidden = hide;
            foreach (Renderer r in renderers)
                if (r != null)
                    r.forceRenderingOff = hide;
        }
    }
}
