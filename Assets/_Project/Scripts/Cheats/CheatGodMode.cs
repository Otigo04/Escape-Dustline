using UnityEngine;

namespace Dustline.Cheats
{
    // Makes the player unhurtable while god mode is on. Added to the player by the cheat menu.
    public sealed class CheatGodMode : MonoBehaviour, Dustline.Combat.IInvulnerable
    {
        public bool IsInvulnerable => CheatFlags.GodMode;
    }
}
