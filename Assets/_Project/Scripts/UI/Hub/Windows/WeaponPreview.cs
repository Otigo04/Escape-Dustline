using Dustline.Loot;
using Dustline.Mastery;
using UnityEngine;

namespace Dustline.UI
{
    // A live 3D view of one weapon with a skin on. Like CharacterPreview it stands far away and renders into a texture.
    public sealed class WeaponPreview
    {
        const float Fov = 20f;

        readonly GameObject root;
        readonly Transform turntable;
        readonly Camera camera;
        readonly RenderTexture texture;
        GameObject model;
        float yaw = 90f;
        float idle;

        public RenderTexture Texture => texture;

        public WeaponPreview()
        {
            root = new GameObject("Weapon Preview") { hideFlags = HideFlags.DontSave };
            root.transform.position = new Vector3(2000f, 0f, 2200f);
            turntable = new GameObject("Turntable").transform;
            turntable.SetParent(root.transform, false);

            texture = new RenderTexture(1000, 400, 24, RenderTextureFormat.ARGB32) { name = "Weapon Preview", antiAliasing = 4 };

            var camObject = new GameObject("Preview Camera");
            camObject.transform.SetParent(root.transform, false);
            camera = camObject.AddComponent<Camera>();
            camera.fieldOfView = Fov;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 20f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            camera.targetTexture = texture;
        }

        public void Show(ItemDefinition weapon, WeaponSkin skin)
        {
            Discard(model);
            model = null;
            if (weapon == null || weapon.WorldModel == null)
                return;

            turntable.localRotation = Quaternion.identity;
            model = Object.Instantiate(weapon.WorldModel, turntable);
            WeaponSkins.Apply(model, skin);

            // centred on the turntable, and as big as the picture allows at every angle
            var bounds = new Bounds();
            bool first = true;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (first)
                    bounds = r.bounds;
                else
                    bounds.Encapsulate(r.bounds);
                first = false;
            }
            model.transform.position += turntable.position - bounds.center;
            float tan = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            float distance = Mathf.Max(bounds.size.y * 0.5f / tan, bounds.size.z * 0.5f / (tan * texture.width / texture.height)) * 1.12f + bounds.size.x;
            camera.transform.localRotation = Quaternion.Euler(10f, 180f, 0f);
            camera.transform.localPosition = camera.transform.localRotation * Vector3.back * distance;
            Turn();
        }

        public void Rotate(float degrees)
        {
            yaw += degrees;
            idle = -2f;
        }

        // Call every frame while it is shown: sways until the player turns it.
        public void Tick(float dt)
        {
            idle += dt;
            Turn();
        }

        void Turn() => turntable.localRotation = Quaternion.Euler(0f, yaw + (idle > 0f ? Mathf.Sin(idle * 0.8f) * 22f : 0f), 0f);

        public void Dispose()
        {
            camera.targetTexture = null;
            texture.Release();
            Discard(texture);
            Discard(root);
        }

        static void Discard(Object thing)
        {
            if (thing == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(thing);
            else
                Object.DestroyImmediate(thing);
        }
    }
}
