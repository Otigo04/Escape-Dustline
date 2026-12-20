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

        // Moves the character, for one who belongs to a building that was moved or turned.
        public void Stand(Vector3 position, float yaw)
        {
            transform.position = position;
            restYaw = 180f + yaw;
        }

        // Name above the head. The glyphs are rasterized at double size and scaled down (crisp when the camera is zoomed in),
        // and a dark copy behind the text keeps it readable on bright roofs and awnings.
        void CreateNameTag(string text, Font font)
        {
            var tag = new GameObject("Name Tag");
            tag.transform.SetParent(transform, false);
            tag.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            AddTagText(tag.transform, "Shadow", text, font, new Color(0.05f, 0.04f, 0.03f, 0.9f), new Vector3(0.02f, -0.02f, 0.01f));
            AddTagText(tag.transform, "Text", text, font, new Color(1f, 0.95f, 0.8f), Vector3.zero);
            nameTag = tag.transform;
        }

        static void AddTagText(Transform parent, string objectName, string text, Font font, Color color, Vector3 offset)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = font;
            mesh.fontSize = 96;
            mesh.characterSize = 0.035f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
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
            // breathing is only worth its CPU while the character is on screen
            if (CampCulling.InView(transform.position))
                visual.Tick(Time.deltaTime, 0f, false, false);
        }
    }
}
