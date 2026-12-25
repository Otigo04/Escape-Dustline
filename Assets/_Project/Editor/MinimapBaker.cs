using System.Collections.Generic;
using System.IO;
using Dustline.CameraRig;
using Dustline.Core;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Raid;
using Dustline.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.EditorTools
{
    // Dustline > Bake Minimaps: renders each raid map once from straight above (orthographic, turned like the game
    // camera) into Resources/Minimap/<scene>.png plus a MinimapData asset. Enemies, containers, loot, the player and
    // the exit flares are left out (forceRenderingOff is not saved, the scenes stay untouched). Run again after map changes.
    public static class MinimapBaker
    {
        const string Folder = "Assets/_Project/Resources/" + MinimapData.Folder;
        const int Resolution = 1024;
        const float Margin = 4f;
        static readonly string[] Scenes = { SceneNames.Raid, SceneNames.RaidSuburbs, SceneNames.RaidHarvest, SceneNames.RaidIndustrial, SceneNames.RaidDepot, SceneNames.RaidForest, SceneNames.RaidQuarry, SceneNames.RaidOldTown, SceneNames.RaidCheckpoint, SceneNames.RaidHarbor, SceneNames.RaidMine, SceneNames.RaidTutorial };

        [MenuItem("Dustline/Bake Minimaps")]
        public static void BakeAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Bake Minimaps: stop Play Mode first.");
                return;
            }

            Directory.CreateDirectory(Folder);
            foreach (string scene in Scenes)
                Bake(scene);
            AssetDatabase.SaveAssets();
        }

        // one map only, without touching the others (Dustline > Build Valeria uses it)
        public static void BakeOne(string sceneName)
        {
            Directory.CreateDirectory(Folder);
            Bake(sceneName);
            AssetDatabase.SaveAssets();
        }

        static void Bake(string sceneName)
        {
            Scene scene = SceneManager.GetSceneByName(sceneName);
            bool opened = false;
            if (!scene.isLoaded)
            {
                string path = $"Assets/_Project/Scenes/{sceneName}.unity";
                if (!File.Exists(path))
                {
                    Debug.LogWarning($"Bake Minimaps: {path} is not built yet, skipped.");
                    return;
                }

                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                opened = true;
            }

            var hidden = new List<Renderer>();
            var lights = new List<Light>();
            try
            {
                HideOthers(scene, hidden, lights);
                Bounds bounds = MapBounds(scene, sceneName);
                var center = new Vector2(bounds.center.x, bounds.center.z);
                float yaw = CameraYaw(scene);
                // the picture is turned like the camera, so it must hold the turned playable square
                float size = MinimapMath.FitSize(new Vector2(bounds.extents.x, bounds.extents.z), yaw) + Margin * 2f;

                Texture2D picture = Render(center, size, yaw);
                string png = $"{Folder}/{sceneName}.png";
                File.WriteAllBytes(png, picture.EncodeToPNG());
                Object.DestroyImmediate(picture);
                AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceUpdate);
                var importer = (TextureImporter)AssetImporter.GetAtPath(png);
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = Resolution;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.SaveAndReimport();

                string assetPath = $"{Folder}/{sceneName}.asset";
                var data = AssetDatabase.LoadAssetAtPath<MinimapData>(assetPath);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<MinimapData>();
                    AssetDatabase.CreateAsset(data, assetPath);
                }

                data.Map = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
                data.Center = center;
                data.Size = size;
                data.Yaw = yaw;
                EditorUtility.SetDirty(data);
                Debug.Log($"Minimap {sceneName}: center {center}, size {size:0.#} m, yaw {yaw:0.#}");
            }
            finally
            {
                foreach (Renderer r in hidden)
                    if (r != null)
                        r.forceRenderingOff = false;
                foreach (Light l in lights)
                    if (l != null)
                        l.enabled = true;
                if (opened)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        // Leaves out what the map must not show, and every other open scene.
        static void HideOthers(Scene target, List<Renderer> hidden, List<Light> lights)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded)
                    continue;

                foreach (GameObject root in s.GetRootGameObjects())
                {
                    if (s != target)
                    {
                        Hide(root.GetComponentsInChildren<Renderer>(true), hidden);
                        foreach (Light l in root.GetComponentsInChildren<Light>(true))
                            if (l.enabled)
                            {
                                l.enabled = false;
                                lights.Add(l);
                            }
                        continue;
                    }

                    HideUnder<RangedEnemy>(root, hidden);
                    HideUnder<LootContainer>(root, hidden);
                    HideUnder<LootPickup>(root, hidden);
                    HideUnder<PlayerController>(root, hidden);
                    HideUnder<ExtractionZone>(root, hidden);
                    HideUnder<ExtractionFlare>(root, hidden);
                    Hide(root.GetComponentsInChildren<ParticleSystemRenderer>(true), hidden);
                    if (target.name == SceneNames.RaidIndustrial || target.name == SceneNames.RaidOldTown || target.name == SceneNames.RaidCheckpoint || target.name == SceneNames.RaidHarbor)
                        HideUpperStoreys(root, hidden);
                }
            }
        }

        // The map shows floor plans: roofs and upper storeys (parts named Roof, L1, L2 or ending in _Roof, _L1, _L2) stay out.
        static void HideUpperStoreys(GameObject root, List<Renderer> hidden)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (IsUpperStorey(t.name))
                    Hide(t.GetComponentsInChildren<Renderer>(true), hidden);
        }

        public static bool IsUpperStorey(string name)
        {
            foreach (string part in new[] { "Roof", "L1", "L2" })
                if (name == part || name.EndsWith("_" + part, System.StringComparison.Ordinal))
                    return true;
            return false;
        }

        static void HideUnder<T>(GameObject root, List<Renderer> hidden) where T : Component
        {
            foreach (T c in root.GetComponentsInChildren<T>(true))
                Hide(c.GetComponentsInChildren<Renderer>(true), hidden);
        }

        static void Hide(IEnumerable<Renderer> renderers, List<Renderer> hidden)
        {
            foreach (Renderer r in renderers)
                if (!r.forceRenderingOff)
                {
                    r.forceRenderingOff = true;
                    hidden.Add(r);
                }
        }

        // The playable area: Suburbs, Valeria and the Industrial Zone from their layouts, else the "Raid Bounds" walls (the tutorial map), else the "Ground..." renderers.
        static Bounds MapBounds(Scene scene, string sceneName)
        {
            if (sceneName == SceneNames.RaidSuburbs)
                return new Bounds(Vector3.zero, new Vector3(SuburbsLayout.Half * 2f, 1f, SuburbsLayout.Half * 2f));
            if (sceneName == SceneNames.Raid)
                return new Bounds(Vector3.zero, new Vector3(ValeriaLayout.Half * 2f, 1f, ValeriaLayout.Half * 2f));

            if (sceneName == SceneNames.RaidIndustrial)
                return new Bounds(Vector3.zero, new Vector3(IndustrialLayout.Half * 2f, 1f, IndustrialLayout.Half * 2f));
            if (sceneName == SceneNames.RaidHarvest)
                return new Bounds(Vector3.zero, new Vector3(HarvestLayout.Half * 2f, 1f, HarvestLayout.Half * 2f));
            if (sceneName == SceneNames.RaidDepot)
                return new Bounds(Vector3.zero, new Vector3(DepotLayout.Half * 2f, 1f, DepotLayout.Half * 2f));
            if (sceneName == SceneNames.RaidForest)
                return new Bounds(Vector3.zero, new Vector3(ForestLayout.Half * 2f, 1f, ForestLayout.Half * 2f));
            if (sceneName == SceneNames.RaidMine)
                return new Bounds(Vector3.zero, new Vector3(MineLayout.Half * 2f, 1f, MineLayout.Half * 2f));
            if (sceneName == SceneNames.RaidQuarry)
                return new Bounds(Vector3.zero, new Vector3(QuarryLayout.Half * 2f, 1f, QuarryLayout.Half * 2f));
            // the town only, the map of the tunnel is drawn by the game (TunnelMap)
            if (sceneName == SceneNames.RaidOldTown)
                return new Bounds(Vector3.zero, new Vector3(OldTownLayout.Half * 2f, 1f, OldTownLayout.Half * 2f));
            // wider than deep
            if (sceneName == SceneNames.RaidCheckpoint)
                return new Bounds(Vector3.zero, new Vector3(CheckpointLayout.HalfX * 2f, 1f, CheckpointLayout.HalfZ * 2f));
            if (sceneName == SceneNames.RaidHarbor)
                return new Bounds(Vector3.zero, new Vector3(HarborLayout.HalfX * 2f, 1f, HarborLayout.HalfZ * 2f));

            bool any = false;
            var bounds = new Bounds();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != "Raid Bounds")
                    continue;
                foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
                {
                    if (any)
                        bounds.Encapsulate(c.bounds);
                    else
                        bounds = c.bounds;
                    any = true;
                }
            }

            if (any)
                return bounds;

            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.gameObject.name.StartsWith("Ground") || r.bounds.size.x < 20f)
                        continue;
                    if (any)
                        bounds.Encapsulate(r.bounds);
                    else
                        bounds = r.bounds;
                    any = true;
                }

            if (!any)
                foreach (ExtractionZone zone in Object.FindObjectsByType<ExtractionZone>())
                    if (zone.gameObject.scene == scene)
                    {
                        if (any)
                            bounds.Encapsulate(zone.transform.position);
                        else
                            bounds = new Bounds(zone.transform.position, Vector3.one * 40f);
                        any = true;
                    }

            return bounds;
        }

        static float CameraYaw(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                IsometricFollowCamera cam = root.GetComponentInChildren<IsometricFollowCamera>(true);
                if (cam != null)
                    return cam.transform.eulerAngles.y;
            }

            return 45f;
        }

        static Texture2D Render(Vector2 center, float size, float yaw)
        {
            var go = new GameObject("Minimap Bake Camera") { hideFlags = HideFlags.HideAndDontSave };
            var rt = RenderTexture.GetTemporary(Resolution, Resolution, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                Camera cam = go.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = size * 0.5f;
                cam.transform.SetPositionAndRotation(new Vector3(center.x, 150f, center.y), Quaternion.Euler(90f, yaw, 0f));
                cam.nearClipPlane = 1f;
                cam.farClipPlane = 300f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.12f, 0.13f, 0.12f);
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(Resolution, Resolution, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Resolution, Resolution), 0, 0);
                RenderTexture.active = previous;

                // a little flatter and darker than the world, so the markers stand out
                Color[] pixels = tex.GetPixels();
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color c = pixels[i];
                    float grey = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                    c = Color.Lerp(c, new Color(grey, grey, grey), 0.3f) * 0.85f;
                    c.a = 1f;
                    pixels[i] = c;
                }

                tex.SetPixels(pixels);
                tex.Apply();
                return tex;
            }
            finally
            {
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(go);
            }
        }
    }
}
