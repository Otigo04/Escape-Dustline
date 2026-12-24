using UnityEngine;

namespace Dustline.Enemies
{
    // How far a hit pushes a body. Seven bullets a second used to push every enemy back about as fast as it walks: a boss
    // under fire never got any closer. Now a boss walks on through the bullets and stands in a blast, a tank gives way a
    // little, and everybody else is held up but not nailed to the spot. Plain C#, used by KnockbackReceiver.
    public static class HitWeight
    {
        public readonly struct Share
        {
            // factor on the shove of a bullet and on the throw of a blast
            public readonly float Bullet, Blast;

            public Share(float bullet, float blast)
            {
                Bullet = bullet;
                Blast = blast;
            }
        }

        public static readonly Share Full = new Share(1f, 1f);
        static readonly Share boss = new Share(0.06f, 0f);
        static readonly Share tank = new Share(0.2f, 0.5f);
        static readonly Share elite = new Share(0.3f, 0.75f);
        static readonly Share ordinary = new Share(0.45f, 1f);

        public static Share For(EnemyRank rank, EnemyRole role, EnemyTier tier) =>
            rank == EnemyRank.Boss ? boss : role == EnemyRole.Tank ? tank : tier != EnemyTier.Standard ? elite : ordinary;

        public static Share Of(GameObject body) =>
            body != null && body.TryGetComponent(out RangedEnemy enemy) && enemy.Definition != null
                ? For(enemy.Definition.Rank, enemy.Definition.Role, enemy.Tier)
                : Full;

        // The speed (m/s) at which a steady stream of hits pushes a body back: shove per hit, seconds between the hits.
        public static float Drift(float shove, float interval, float damping) => shove / Mathf.Max(0.01f, damping) / Mathf.Max(0.01f, interval);
    }
}
