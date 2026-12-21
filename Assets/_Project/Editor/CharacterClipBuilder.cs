using System.Collections.Generic;
using Dustline.Characters;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // After every export of Character.fbx from Blender: sets the clip names and loops, and puts the clips into
    // Resources/CharacterClips.asset (the game plays them through a PlayableGraph). The same for the clips of the three bosses
    // (BossClips.fbx, tools/blender/render_boss_anim.py), which only have the skeleton of Character.fbx.
    public static class CharacterClipBuilder
    {
        const string ModelPath = "Assets/_Project/Art/Models/Character.fbx";
        const string SetPath = "Assets/_Project/Resources/CharacterClips.asset";
        const string BossModelPath = "Assets/_Project/Art/Models/BossClips.fbx";
        const string BossSetPath = "Assets/_Project/Resources/BossClips.asset";

        [MenuItem("Dustline/Build Character Clips")]
        public static void Build() =>
            Build(ModelPath, SetPath, n => n.StartsWith("Idle") || n.StartsWith("Walk") || n.StartsWith("Run") || n.StartsWith("Search"));

        // Also part of Build Industrial Enemies.
        [MenuItem("Dustline/Build Boss Clips")]
        public static void BuildBosses() =>
            Build(BossModelPath, BossSetPath, n => n.EndsWith("_Idle") || n.EndsWith("_Aim") || n.EndsWith("_Walk") || n.EndsWith("_Link") || n.EndsWith("_Run"));

        static void Build(string modelPath, string setPath, System.Predicate<string> looped)
        {
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"{modelPath} is missing.");
                return;
            }
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            // the feet and the hands on the gun are placed exactly, so the clips keep more precision than the default 0.5
            importer.animationRotationError = 0.1f;
            importer.animationPositionError = 0.1f;
            importer.SaveAndReimport();
            var clips = new List<ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation d in importer.defaultClipAnimations)
            {
                if (d.name.StartsWith("__preview__"))
                    continue;
                string clipName = d.name.Contains("|") ? d.name.Substring(d.name.IndexOf('|') + 1) : d.name;
                bool loop = looped(clipName);
                d.name = clipName;
                d.loopTime = loop;
                d.loopPose = loop;
                clips.Add(d);
            }

            importer.clipAnimations = clips.ToArray();
            importer.SaveAndReimport();

            var set = AssetDatabase.LoadAssetAtPath<CharacterClipSet>(setPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<CharacterClipSet>();
                AssetDatabase.CreateAsset(set, setPath);
            }

            var found = new List<AnimationClip>();
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(modelPath))
                if (o is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    found.Add(clip);
            set.clips = found.ToArray();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"{set.name}: {found.Count} clips");
        }
    }
}
