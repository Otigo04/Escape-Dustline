using Dustline.Characters;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Hub
{
    // A character standing at its place in the hub. It breathes, and turns toward the player who comes close.
    // Its name is on the sign of its place (CampSigns).
    public class HubNpc : MonoBehaviour
    {
        const float NoticeRange = 5.5f;

        CharacterVisual visual;

        public HubPlace Place { get; private set; }
        Transform player;
        float restYaw;

        public static HubNpc Create(HubLayout.Npc data, Vector3 position, GameObject characterModel, CosmeticCatalog cosmetics, Transform player)
        {
            var go = new GameObject($"NPC {data.DisplayName}");
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // facing the camera side
            var npc = go.AddComponent<HubNpc>();
            npc.player = player;
            npc.Place = data.Place;
            npc.restYaw = 180f;

            npc.visual = CharacterVisual.Create(characterModel, go.transform);
            npc.visual.SetExtras(data.Extras ?? new string[0]);
            npc.visual.Apply(new Appearance
            {
                skinTone = data.SkinTone,
                hairColor = data.HairColor,
                hair = data.Hair,
                hat = data.Hat,
                top = data.Top,
                pants = data.Pants,
                backpack = string.Empty
            }, cosmetics);

            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.height = 1.75f;
            capsule.radius = 0.4f;
            capsule.center = new Vector3(0f, 0.88f, 0f);

            return npc;
        }

        // The owner of a camp one visits: their own clothes and gear.
        public void Dress(GameState owner, CosmeticCatalog cosmetics)
        {
            ItemDefinition weapon = owner.Equipment.WeaponItem;
            visual.SetWeapon(weapon != null ? weapon.WorldModel : null, GearLooks.TwoHanded(weapon), null, GearLooks.MuzzleModel(owner.Equipment));
            visual.SetGear(owner.Equipment);
            visual.Apply(owner.Wardrobe.Look, cosmetics);
        }

        // Moves the character, for one who belongs to a building that was moved or turned.
        public void Stand(Vector3 position, float yaw)
        {
            transform.position = position;
            restYaw = 180f + yaw;
        }

        void Update()
        {
            float yaw = restYaw;
            if (player != null)
            {
                Vector3 toPlayer = player.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.magnitude < NoticeRange && toPlayer.sqrMagnitude > 0.01f)
                    yaw = Quaternion.LookRotation(toPlayer).eulerAngles.y;
            }

            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, yaw, 0f), 240f * Time.deltaTime);
            // breathing is only worth its CPU while the character is on screen
            if (CampCulling.InView(transform.position))
                visual.Tick(Time.deltaTime, 0f, false, false);
        }
    }
}
