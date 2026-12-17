using UnityEngine;

namespace Dustline.Characters
{
    // The animation clips of the character model (Idle_/Walk_/Run_ with U, A, Aim, plus Roll and Death).
    // Lives in Resources as "CharacterClips" so builds find the clips; filled by Dustline > Build Character Clips.
    [CreateAssetMenu(menuName = "Dustline/Character Clips")]
    public class CharacterClipSet : ScriptableObject
    {
        public AnimationClip[] clips;

        public AnimationClip Get(string clipName)
        {
            if (clips != null)
                foreach (AnimationClip clip in clips)
                    if (clip != null && clip.name == clipName)
                        return clip;
            return null;
        }
    }
}
