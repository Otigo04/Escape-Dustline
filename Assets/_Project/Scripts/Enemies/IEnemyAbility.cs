using Dustline.Combat;

namespace Dustline.Enemies
{
    // A special way of fighting on top of RangedEnemy (a component next to it, found in Awake). Without one the enemy
    // fights as always.
    public interface IEnemyAbility
    {
        // Every frame while the enemy fights and the target is on its storey (not while it is thrown by a blast).
        // clearShot: the player can see the enemy, and nothing solid stands between it and the target.
        // True: the ability runs this frame. RangedEnemy then neither walks nor shoots; to walk, call self.AbilityMove
        // inside this method (once), without it the enemy stands still. Gravity goes on either way.
        bool Tick(RangedEnemy self, Health target, float distance, bool clearShot, float dt);
    }
}
