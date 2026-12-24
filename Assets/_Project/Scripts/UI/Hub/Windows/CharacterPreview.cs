using Dustline.Characters;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;

namespace Dustline.UI
{
    // A live 3D view of the player's character for menus. It lives far away from the hub and renders into a texture.
    public class CharacterPreview
    {
        readonly GameObject root;
        readonly Camera camera;
        readonly CharacterVisual visual;
        readonly RenderTexture texture;
        readonly GameState state;
        readonly CosmeticCatalog catalog;
        float yaw = 25f;

        public Texture Texture => texture;

        public CharacterPreview(GameObject model, GameState state, CosmeticCatalog catalog)
        {
            this.state = state;
            this.catalog = catalog;

            root = new GameObject("Character Preview") { hideFlags = HideFlags.DontSave };
            root.transform.position = new Vector3(2000f, 0f, 2000f);

            visual = CharacterVisual.Create(model, root.transform);
            visual.Turntable = true;
            Refresh();

            texture = new RenderTexture(640, 840, 24, RenderTextureFormat.ARGB32) { name = "Character Preview" };
            texture.antiAliasing = 4;

            var camObject = new GameObject("Preview Camera");
            camObject.transform.SetParent(root.transform, false);
            camObject.transform.localPosition = new Vector3(0f, 1.05f, 4.6f);
            camObject.transform.localRotation = Quaternion.Euler(4f, 180f, 0f);
            camera = camObject.AddComponent<Camera>();
            camera.fieldOfView = 24f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 20f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            camera.targetTexture = texture;
            camera.cullingMask = ~0;
        }

        // Applies the current look, armor and weapon. showHelmet false: the hat and hair below a worn helmet are seen.
        public void Refresh(bool showHelmet = true)
        {
            visual.HideHelmet = !showHelmet;
            visual.SetGear(state.Equipment);
            visual.Apply(state.Wardrobe.Look, catalog);
            var weapon = state.Equipment.WeaponItem;
            visual.SetWeapon(weapon != null ? weapon.WorldModel : null, GearLooks.TwoHanded(weapon),
                Mastery.WeaponMastery.SkinOf(state, weapon), GearLooks.MuzzleModel(state.Equipment));
        }

        public void Rotate(float degrees) => yaw += degrees;

        // Call every frame while the preview is shown.
        public void Tick(float dt)
        {
            visual.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            visual.Tick(dt, 0f, false, state.Equipment.WeaponItem != null);
        }

        public void Dispose()
        {
            if (texture != null)
            {
                camera.targetTexture = null;
                texture.Release();
                Object.Destroy(texture);
            }

            if (root != null)
                Object.Destroy(root);
        }
    }
}
