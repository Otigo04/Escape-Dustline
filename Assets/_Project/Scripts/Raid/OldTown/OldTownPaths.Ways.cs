using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    // A way that begins at a mark: whoever pushes against it is taken along (RoofJump, ZipCable, AwningDrop, TunnelStairs).
    public abstract class OldTownWay
    {
        public readonly Vector3 From, To;
        readonly float halfWidth, seconds;
        WayLatch latch;

        protected OldTownWay(Vector3 from, Vector3 to, float halfWidth, float seconds)
        {
            From = from;
            To = to;
            this.halfWidth = halfWidth;
            this.seconds = seconds;
        }

        // slower: he stands in an open exit and may only want to stay there
        public bool Asked(float dt, Vector3 feet, Vector3 move, bool hesitate) =>
            latch.Tick(dt, OldTownPathsMath.Wants(feet, move, From, To, halfWidth), hesitate ? Mathf.Max(seconds, 0.9f) : seconds);

        public void Shut() => latch.Shut();

        // Null when there is no room on the other side.
        public abstract OldTownTravel Begin(Vector3 feet, Health player);
    }

    // Somebody on the way: decides where his feet are until he arrives. He cannot steer, but he can be hit.
    public abstract class OldTownTravel
    {
        public Vector3 Feet { get; protected set; }

        // False: he has arrived, Feet is where he stands.
        public abstract bool Advance(float dt);

        public virtual void Begun(Health player) { }

        // Also called when the raid is left in the middle of it.
        public virtual void Over() { }

        // What happens to him when he dies on the way. By default he flies on and comes down.
        public virtual OldTownTravel Fallen() => this;
    }

    // Drops straight down to the ground: whoever dies on a cable.
    public sealed class OldTownFall : OldTownTravel
    {
        readonly float ground;
        float speed;

        public OldTownFall(Vector3 feet)
        {
            Feet = feet;
            ground = Mathf.Min(feet.y, World.Storeys.GroundAt(feet, 0f));
        }

        public override bool Advance(float dt)
        {
            speed += 14f * dt;
            Vector3 at = Feet;
            at.y = Mathf.Max(ground, at.y - speed * dt);
            Feet = at;
            return at.y > ground;
        }
    }
}
