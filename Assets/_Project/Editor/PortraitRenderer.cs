using System.IO;
using Dustline.Characters;
using Dustline.Hub;
using Dustline.Profile;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Dustline.EditorTools
{
    // Photographs the head of every NPC for the dialogs: Resources/Portraits/<npc id>.png.
    // Run again after changing an NPC's look (HubLayout) or the character model. Drawn portraits are left alone.
    public static class PortraitRenderer
    {
        const string Folder = "Assets/_Project/Resources/Portraits";
        const int Size = 256;
        static readonly string[] Drawn = { "elder", "quartermaster", "weapon_dealer", "armor_dealer", "scrap_dealer", "tailor" };

        [MenuItem("Dustline/Render NPC Portraits")]
        public static void Render()
        {
            var config = Resources.Load<HubConfig>("HubConfig");
            var cosmetics = Resources.Load<CosmeticCatalog>("CosmeticCatalog");
            Directory.CreateDirectory(Folder);

            foreach (HubLayout.Npc npc in HubLayout.Npcs)
                Shoot(npc, config.CharacterModel, cosmetics);
            foreach (HubLayout.Npc npc in HubLayout.Staff)
                Shoot(npc, config.CharacterModel, cosmetics);

            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles(Folder, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
                if (importer == null || (!importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed))
                    continue;

                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }

        static void Shoot(HubLayout.Npc npc, GameObject model, CosmeticCatalog cosmetics)
        {
            if (System.Array.IndexOf(Drawn, npc.Id) >= 0)
                return;
            Scene stage = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                var holder = new GameObject("Portrait");
                SceneManager.MoveGameObjectToScene(holder, stage);
                CharacterVisual visual = CharacterVisual.Create(model, holder.transform);
                visual.SetExtras(npc.Extras ?? new string[0]);
                visual.Apply(new Appearance
                {
                    skinTone = npc.SkinTone,
                    hairColor = npc.HairColor,
                    hair = npc.Hair,
                    hat = npc.Hat,
                    top = npc.Top,
                    pants = npc.Pants,
                    backpack = string.Empty
                }, cosmetics);
                visual.Tick(0.1f, 0f, false, false);

                Transform head = null;
                foreach (Transform t in holder.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Head")
                        head = t;

                Bounds bounds = new Bounds(head.position, Vector3.one * 0.3f);
                foreach (Renderer r in head.GetComponentsInChildren<Renderer>(false))
                    bounds.Encapsulate(r.bounds);

                AddLight(stage, new Vector3(35f, 205f, 0f), 1.25f);
                AddLight(stage, new Vector3(10f, 130f, 0f), 0.5f);

                var cameraObject = new GameObject("Camera");
                SceneManager.MoveGameObjectToScene(cameraObject, stage);
                var camera = cameraObject.AddComponent<Camera>();
                camera.scene = stage;
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x) * 1.12f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.13f, 0.15f, 0.22f, 1f);
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = 20f;
                // a little from the side, so nose and hat read
                Vector3 direction = Quaternion.Euler(6f, 18f, 0f) * Vector3.forward;
                camera.transform.position = bounds.center + direction * 4f;
                camera.transform.rotation = Quaternion.LookRotation(-direction);
                camera.targetTexture = target;

                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (RenderPipeline.SupportsRenderRequest(camera, request))
                    RenderPipeline.SubmitRenderRequest(camera, request);
                else
                    camera.Render();

                RenderTexture.active = target;
                var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                picture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                picture.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes($"{Folder}/{npc.Id}.png", picture.EncodeToPNG());
                Object.DestroyImmediate(picture);
                camera.targetTexture = null;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(stage);
                target.Release();
                Object.DestroyImmediate(target);
            }
        }

        static void AddLight(Scene stage, Vector3 angles, float intensity)
        {
            var go = new GameObject("Light");
            SceneManager.MoveGameObjectToScene(go, stage);
            go.transform.rotation = Quaternion.Euler(angles);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = new Color(1f, 0.95f, 0.87f);
        }
    }
}
