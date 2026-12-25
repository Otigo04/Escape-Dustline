using UnityEngine;

namespace Dustline.Enemies
{
    // Where an enemy aims: it leads a moving player by its velocity, as far as the bullet needs to get there. lead 1 hits a
    // player who keeps running the same way, 0 aims where the player stands (scavengers). A player who changes direction
    // after the telegraph is still missed: that is the skill the fight asks for (balance: docs/next-session.md).
    public static class EnemyAim
    {
        // The point to shoot at, on the ground plane (y of the target). extraSeconds: time before the bullet leaves (a locked
        // marksman shot). Solves the intercept by a few fixed-point steps, enough for bullets faster than the player.
        public static Vector3 LeadPoint(Vector3 origin, Vector3 target, Vector3 targetVelocity, float bulletSpeed, float lead, float extraSeconds = 0f)
        {
            targetVelocity.y = 0f;
            if (lead <= 0f || bulletSpeed <= 0.01f || targetVelocity.sqrMagnitude < 0.0001f)
                return target;

            Vector3 flat = target - origin;
            flat.y = 0f;
            float time = flat.magnitude / bulletSpeed + extraSeconds;
            Vector3 aim = target;
            for (int i = 0; i < 4; i++)
            {
                aim = target + targetVelocity * (time * lead);
                Vector3 to = aim - origin;
                to.y = 0f;
                time = to.magnitude / bulletSpeed + extraSeconds;
            }

            return aim;
        }

        // Where the line to the player starts for the question whether both can hit each other: the middle of a body of ordinary
        // size on the same floor. From the middle of a Loader (1.34 m) the line went over a casting line (1.1 m) which his
        // own pellets clear and the player's rounds, 15 cm thick at 1.04 m, do not: he stood behind it and could not be hit.
        public static Vector3 ShotFrom(Vector3 middle, float scale) => middle - Vector3.up * (Dustline.World.Storeys.CentreHeight * Mathf.Max(0f, scale - 1f));

        // The lead an enemy uses for one shot: its skill with some error (noise 0.3 = about 30 % off), never below 0.
        public static float RollLead(float lead, float noise, System.Func<float> gaussian)
        {
            if (lead <= 0f)
                return 0f;
            return Mathf.Max(0f, lead * (1f + gaussian() * noise));
        }

        // A normal distributed random number (Box-Muller), mean 0, deviation 1.
        public static float Gaussian()
        {
            float u = Mathf.Max(1e-6f, Random.value);
            float v = Random.value;
            return Mathf.Sqrt(-2f * Mathf.Log(u)) * Mathf.Cos(2f * Mathf.PI * v);
        }
    }
}
