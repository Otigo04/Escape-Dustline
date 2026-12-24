using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Characters
{
    // What somebody with nothing to do looks like.
    public enum RestPose { Stand, Sit, Cards, Sleep, Search, Train }

    // Sitting, lying and training for characters that have no clip for it: turns a few bones on top of the ordinary animation,
    // right after CharacterVisual.Tick (the next one writes them again). All turns are in the space of the character and go
    // down the skeleton, a child after its parent. The poses were set in Blender on the same model.
    public sealed class RestPoser
    {
        readonly struct Turn
        {
            public readonly string Bone;
            public readonly Vector3 Angles;

            public Turn(string bone, float x, float y, float z)
            {
                Bone = bone;
                Angles = new Vector3(x, y, z);
            }
        }

        sealed class Pose
        {
            // how the hips move, in metres of the model
            public Vector3 Hips;
            public Turn[] Turns;
        }

        // how low somebody sits: on something 0.45 m high
        static readonly Pose sit = new Pose
        {
            Hips = new Vector3(0f, -0.17f, -0.05f),
            Turns = new[]
            {
                new Turn("Spine", 9f, 0f, 0f), new Turn("Head", 6f, 0f, 0f), new Turn("ArmL", -38f, 0f, 6f), new Turn("ArmR", -34f, 0f, -6f),
                new Turn("LegL", -86f, 0f, 6f), new Turn("LegR", -80f, 0f, -7f), new Turn("KneeL", 82f, 0f, 0f), new Turn("KneeR", 74f, 0f, 0f)
            }
        };

        static readonly Pose cards = new Pose
        {
            Hips = new Vector3(0f, -0.17f, -0.05f),
            Turns = new[]
            {
                new Turn("Spine", 14f, 0f, 0f), new Turn("Head", 10f, 0f, 0f), new Turn("ArmL", -62f, 0f, -14f), new Turn("ArmR", -62f, 0f, 14f),
                new Turn("LegL", -86f, 0f, 8f), new Turn("LegR", -84f, 0f, -8f), new Turn("KneeL", 84f, 0f, 0f), new Turn("KneeR", 80f, 0f, 0f)
            }
        };

        // on the back, the feet to the front
        static readonly Pose sleep = new Pose
        {
            Hips = new Vector3(0f, -0.42f, 0f),
            Turns = new[]
            {
                new Turn("Pelvis", -90f, 0f, 0f), new Turn("Head", 14f, 0f, 0f), new Turn("ArmL", 0f, 0f, 18f), new Turn("ArmR", -30f, 0f, -10f),
                new Turn("LegR", -28f, 0f, 0f), new Turn("KneeR", 50f, 0f, 0f)
            }
        };

        // fists up, knees soft
        static readonly Pose train = new Pose
        {
            Hips = new Vector3(0f, -0.03f, 0f),
            Turns = new[]
            {
                new Turn("Spine", 6f, 0f, 0f), new Turn("ArmL", -52f, 0f, -8f), new Turn("ArmR", -52f, 0f, 8f), new Turn("ElbowL", -62f, 0f, 0f), new Turn("ElbowR", -62f, 0f, 0f)
            }
        };

        static Pose Of(RestPose pose)
        {
            switch (pose)
            {
                case RestPose.Sit: return sit;
                case RestPose.Cards: return cards;
                case RestPose.Sleep: return sleep;
                case RestPose.Train: return train;
                default: return null;
            }
        }

        // Standing and searching are ordinary animations.
        public static bool HasPose(RestPose pose) => Of(pose) != null;

        // For the test against the bones of the model.
        public static IEnumerable<string> Bones(RestPose pose)
        {
            Pose p = Of(pose);
            if (p == null)
                yield break;
            yield return "Pelvis";
            foreach (Turn turn in p.Turns)
                yield return turn.Bone;
        }

        readonly Transform root;
        readonly Transform pelvis;
        readonly Pose shape;
        readonly RestPose kind;
        readonly Transform[] bones;
        readonly float offset;

        public RestPoser(Transform visual, RestPose pose, float phase)
        {
            root = visual;
            kind = pose;
            shape = Of(pose);
            offset = phase;
            if (shape == null)
                return;
            var byName = new Dictionary<string, Transform>();
            foreach (Transform t in visual.GetComponentsInChildren<Transform>(true))
                if (!byName.ContainsKey(t.name))
                    byName[t.name] = t;
            byName.TryGetValue("Pelvis", out pelvis);
            bones = new Transform[shape.Turns.Length];
            for (int i = 0; i < bones.Length; i++)
                byName.TryGetValue(shape.Turns[i].Bone, out bones[i]);
        }

        // weight: 1 = all the way in the pose, 0 = as the animation has it.
        public void Apply(float weight, float time)
        {
            if (shape == null || pelvis == null || weight <= 0.001f)
                return;
            float w = Mathf.SmoothStep(0f, 1f, weight);
            pelvis.position += root.TransformVector(shape.Hips * w);
            Quaternion facing = root.rotation, back = Quaternion.Inverse(facing);
            float t = time + offset;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null)
                    bones[i].rotation = facing * Quaternion.Euler((shape.Turns[i].Angles + Life(shape.Turns[i].Bone, t)) * w) * back * bones[i].rotation;
        }

        // Nobody is a statue: breathing, a card played, blows at the dummy.
        Vector3 Life(string bone, float t)
        {
            switch (kind)
            {
                case RestPose.Train:
                    float blow = Mathf.Sin(t * 5.2f);
                    if (bone == "ArmL") return new Vector3(-34f * Mathf.Max(0f, blow), 0f, 0f);
                    if (bone == "ElbowL") return new Vector3(52f * Mathf.Max(0f, blow), 0f, 0f);
                    if (bone == "ArmR") return new Vector3(-34f * Mathf.Max(0f, -blow), 0f, 0f);
                    if (bone == "ElbowR") return new Vector3(52f * Mathf.Max(0f, -blow), 0f, 0f);
                    return bone == "Spine" ? new Vector3(0f, 9f * blow, 0f) : Vector3.zero;
                case RestPose.Cards:
                    if (bone == "ArmR") return new Vector3(-16f * Mathf.Max(0f, Mathf.Sin(t * 0.9f) - 0.6f) * 2.5f, 0f, 0f);
                    return bone == "Head" ? new Vector3(0f, 12f * Mathf.Sin(t * 0.6f), 0f) : Vector3.zero;
                case RestPose.Sit:
                    return bone == "Head" ? new Vector3(3f * Mathf.Sin(t * 0.7f), 16f * Mathf.Sin(t * 0.37f), 0f) : bone == "Spine" ? new Vector3(1.6f * Mathf.Sin(t * 1.5f), 0f, 0f) : Vector3.zero;
                default:
                    return bone == "ArmR" ? new Vector3(2.4f * Mathf.Sin(t * 1.3f), 0f, 0f) : Vector3.zero;
            }
        }
    }
}
