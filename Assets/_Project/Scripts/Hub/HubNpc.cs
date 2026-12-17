using Dustline.Characters;
using Dustline.Profile;
using UnityEngine;

namespace Dustline.Hub
{
    // A character standing at its place in the hub. It breathes, and turns toward the player who comes close.
    public class HubNpc : MonoBehaviour
    {
        const float NoticeRange = 5.5f;

        CharacterVisual visual;

        public HubPlace Place { get; private set; }
        Transform player;
        float restYaw;

        public static HubNpc Create(HubLayout.Npc data, Vector3 position, GameObject characterModel, CosmeticCatalog cosmetics, Transform player, Font font)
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

            npc.CreateNameTag(data.DisplayName, font);
            return npc;
        }

        void CreateNameTag(string text, Font font)
        {
            var tag = new GameObject("Name Tag");
            tag.transform.SetParent(transform, false);
            tag.transform.localPosition = new Vector3(0f, 2.05f, 0f);
            var mesh = tag.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = font;
            mesh.fontSize = 48;
            mesh.characterSize = 0.07f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = new Color(1f, 0.95f, 0.8f);
            tag.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            nameTag = tag.transform;
        }

        Transform nameTag;

        void LateUpdate()
        {
            if (nameTag != null && Camera.main != null)
                nameTag.rotation = Camera.main.transform.rotation;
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
            visual.Tick(Time.deltaTime, 0f, false, false);
        }
    }
}
