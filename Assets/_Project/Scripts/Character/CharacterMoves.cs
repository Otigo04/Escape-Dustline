using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Dustline.Characters
{
    // Clips of its own over the ordinary ones, for the few characters that need them (the bosses): the legs and hips and
    // everything above them each have their own weights, so a boss can shoot while he walks. Made by
    // CharacterVisual.AddMoves; whoever asked for it writes weights and times in BeforePose.
    public sealed class CharacterMoves
    {
        // weight and time (seconds) of every clip, in the order of the names. The weights of a half should add up to 1.
        public readonly float[] Upper, Lower, Times, Lengths;

        // right before the clips are played (seconds since the last frame), and right after everything has its place
        public System.Action<float> BeforePose, AfterPose;

        readonly AnimationClipPlayable[] upperClips, lowerClips;
        readonly AnimationMixerPlayable upperMixer, lowerMixer;

        internal CharacterMoves(PlayableGraph graph, AnimationLayerMixerPlayable layers, int firstLayer, AvatarMask lowerBody, AvatarMask upperBody,
            CharacterClipSet set, IReadOnlyList<string> names)
        {
            int count = names.Count;
            Upper = new float[count];
            Lower = new float[count];
            Times = new float[count];
            Lengths = new float[count];
            upperClips = new AnimationClipPlayable[count];
            lowerClips = new AnimationClipPlayable[count];
            lowerMixer = AnimationMixerPlayable.Create(graph, count);
            upperMixer = AnimationMixerPlayable.Create(graph, count);
            for (int i = 0; i < count; i++)
            {
                // no name: this character has no such move
                AnimationClip clip = string.IsNullOrEmpty(names[i]) ? null : set.Get(names[i]);
                if (clip == null)
                {
                    if (!string.IsNullOrEmpty(names[i]))
                        Debug.LogError($"Clip '{names[i]}' is missing: run Dustline > Build Boss Clips.");
                    continue;
                }

                Lengths[i] = Mathf.Max(clip.length, 0.01f);
                lowerClips[i] = Add(graph, clip, lowerMixer, i);
                upperClips[i] = Add(graph, clip, upperMixer, i);
            }

            layers.SetInputCount(firstLayer + 2);
            graph.Connect(lowerMixer, 0, layers, firstLayer);
            graph.Connect(upperMixer, 0, layers, firstLayer + 1);
            layers.SetLayerMaskFromAvatarMask((uint)firstLayer, lowerBody);
            layers.SetLayerMaskFromAvatarMask((uint)(firstLayer + 1), upperBody);
            layers.SetInputWeight(firstLayer, 1f);
            layers.SetInputWeight(firstLayer + 1, 1f);
        }

        public bool Has(int index) => Lengths[index] > 0f;

        static AnimationClipPlayable Add(PlayableGraph graph, AnimationClip clip, AnimationMixerPlayable mixer, int index)
        {
            AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetSpeed(0.0);
            playable.SetApplyFootIK(false);
            graph.Connect(playable, 0, mixer, index);
            mixer.SetInputWeight(index, 0f);
            return playable;
        }

        internal void Write(float dt)
        {
            BeforePose?.Invoke(dt);
            for (int i = 0; i < Lengths.Length; i++)
            {
                if (Lengths[i] <= 0f)
                    continue;
                lowerMixer.SetInputWeight(i, Lower[i]);
                upperMixer.SetInputWeight(i, Upper[i]);
                if (Lower[i] > 0.0005f)
                    lowerClips[i].SetTime(Times[i]);
                if (Upper[i] > 0.0005f)
                    upperClips[i].SetTime(Times[i]);
            }
        }
    }
}
