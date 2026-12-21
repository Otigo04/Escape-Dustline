using UnityEngine;

namespace Dustline.Enemies
{
    // The Gasser throws a canister that leaves a green cloud and drives the player out of cover.
    public class GasserAbility : LobAbility
    {
        protected override string Line => "Gas! Gas!";
        protected override Color Tint => AbilityFx.Gas;
        protected override LobbedHazard Make(GameObject withModel) => LobbedHazard.Create<GasCloud>(Self, withModel);
    }
}
