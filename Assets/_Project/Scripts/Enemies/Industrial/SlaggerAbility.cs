using UnityEngine;

namespace Dustline.Enemies
{
    // The Slagger hurls molten slag in an arc. He cannot do it up close and has no gun: run at him.
    public class SlaggerAbility : LobAbility
    {
        protected override string Line => "Hot metal!";
        protected override Color Tint => AbilityFx.Heat;
        protected override LobbedHazard Make(GameObject withModel) => LobbedHazard.Create<SlagPool>(Self, withModel);
    }
}
