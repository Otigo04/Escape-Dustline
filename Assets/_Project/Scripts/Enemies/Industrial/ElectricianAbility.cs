using UnityEngine;

namespace Dustline.Enemies
{
    // The Electrician puts a tesla coil next to the player that takes the ground away until it is shot.
    public class ElectricianAbility : LobAbility
    {
        protected override string Line => "Coil out!";
        protected override Color Tint => AbilityFx.Current;
        protected override float Short => 1.2f;
        protected override LobbedHazard Make(GameObject withModel) => LobbedHazard.Create<TeslaCoil>(Self, withModel);
    }
}
