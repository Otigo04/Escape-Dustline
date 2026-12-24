using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    // One event of Valeria or the Suburbs. Its director starts it, ticks it as long as the raid runs (also when it is over:
    // something may still be on its way) and shows its line under the raid clock.
    public abstract class PlaceEvent
    {
        protected readonly PlaceDirector on;

        protected PlaceEvent(PlaceDirector director) => on = director;

        public bool Running { get; protected set; }
        // Where it happens now, for both maps.
        public abstract Vector3 Place { get; }
        // where one can stand and look at it
        public virtual Vector3 Beside => Place + new Vector3(-6f, 0f, -6f);
        public virtual string Hud => "";
        public virtual bool HudAlarm => false;

        // False: its place is taken for this whole raid (a stronghold stands there), another event comes instead.
        public virtual bool Possible => true;

        // False: not now (somebody stands there, or it has been already), nothing has happened.
        public abstract bool Begin(Health player);
        public abstract void Tick(float dt, Health player);
        // The raid is over: no sound, no warning, nothing moves.
        public virtual void Stop() => Running = false;
        public virtual void Destroy() { }

        protected static float Flat(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        protected static string Line(string what, float left) => left > 0f ? what + ExitRules.Clock(left) : "";
    }
}
