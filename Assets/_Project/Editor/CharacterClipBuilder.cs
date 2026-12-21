using System.Collections.Generic;
using Dustline.Characters;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // After every export of Character.fbx from Blender: sets the clip names and loops, and puts the clips into
    // Resources/CharacterClips.asset (the game plays them through a PlayableGraph).
    public static class CharacterClipBuilder
    {
        const string ModelPath = "Assets/_Project/Art/Models/Character.fbx";
        const string SetPath = "Assets/_Project/Resources/CharacterClips.asset";

        [MenuItem("Dustline/Build Character Clips")]
        public static void Build()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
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
                bool loop = clipName.StartsWith("Idle") || clipName.StartsWith("Walk") || clipName.StartsWith("Run") || clipName.StartsWith("Search");
                d.name = clipName;
                d.loopTime = loop;
                d.loopPose = loop;
                clips.Add(d);
            }

            importer.clipAnimations = clips.ToArray();
            importer.SaveAndReimport();

            var set = AssetDatabase.LoadAssetAtPath<CharacterClipSet>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<CharacterClipSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }

            var found = new List<AnimationClip>();
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
                if (o is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    found.Add(clip);
            set.clips = found.ToArray();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"Character clips: {found.Count}");
        }
    }
}
