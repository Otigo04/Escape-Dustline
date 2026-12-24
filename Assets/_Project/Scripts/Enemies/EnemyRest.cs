using Dustline.Characters;
using UnityEngine;

namespace Dustline.Enemies
{
    // What somebody off duty notices and how long he needs, without Unity objects.
    public static class RestRules
    {
        // share of his sight: he looks at his cards, not at the door
        public static float Sight(RestPose pose) => pose == RestPose.Stand ? 1f : pose == RestPose.Sleep ? 0f : pose == RestPose.Search || pose == RestPose.Train ? 0.6f : 0.7f;

        // a sleeper wakes up when somebody stands this close
        public const float WakesAt = 2.6f;

        // Seconds from the first sight of the player to the first shot, on top of the windup: whoever opens a door gets it.
        public static float Startle(RestPose pose)
        {
            switch (pose)
            {
                case RestPose.Sleep: return 2.4f;
                case RestPose.Sit:
                case RestPose.Cards: return 1.4f;
                case RestPose.Search:
                case RestPose.Train: return 1.1f;
                default: return 0.7f;
            }
        }

        // How long he needs to get up; until then he does not walk.
        public static float GetUp(RestPose pose) => pose == RestPose.Sleep ? 1.3f : pose == RestPose.Stand ? 0f : pose == RestPose.Search ? 0.35f : 0.6f;
    }

    // An enemy who is busy with something else when the raid starts: sits by the fire, plays cards, sleeps, searches a cupboard
    // (Raid/Indoors, Raid/Forts). As soon as his mind has something to do he gets up, once and for all, and needs a moment
    // before he shoots. RangedEnemy asks for his senses, EnemyAvatar shows the pose.
    public sealed class EnemyRest : MonoBehaviour
    {
        RestPose pose;
        RestPoser poser;
        float weight = 1f, phase;
        bool up, startled;
        // on top of RestRules.Startle, for beginners
        float patience;

        // hides: notices nobody as long as this is true (the player is not in his house yet)
        public System.Func<bool> Unaware { get; set; }
        // share of his sight on top of the pose: talks to somebody
        public float Attention { get; set; } = 1f;

        public RestPose Pose => pose;
        public bool Resting => !up;
        // still getting up
        public bool Holds => up && weight > 0.25f;

        public static EnemyRest Settle(RangedEnemy enemy, RestPose pose, float extraPatience = 0f)
        {
            var rest = enemy.gameObject.AddComponent<EnemyRest>();
            rest.pose = pose;
            rest.patience = extraPatience;
            rest.phase = Random.value * 20f;
            enemy.Rest = rest;
            if (enemy.TryGetComponent(out EnemyAvatar avatar))
                avatar.Show(rest);
            return rest;
        }

        // How far he sees with normal eyes reaching this far.
        public float Sight(float range) => up ? range : Unaware != null && Unaware() ? 0f : pose == RestPose.Sleep ? Mathf.Min(range, RestRules.WakesAt) : range * RestRules.Sight(pose) * Attention;

        public void Rise() => up = true;

        // The seconds before his first shot, once.
        public float Startle()
        {
            if (startled)
                return 0f;
            startled = true;
            return RestRules.Startle(pose) + patience;
        }

        // Called by EnemyAvatar around the animation of this frame.
        public void Before(CharacterVisual visual) => visual.SetSearching(!up && pose == RestPose.Search);

        public void After(CharacterVisual visual, float dt)
        {
            if (up)
                weight = Mathf.MoveTowards(weight, 0f, dt / Mathf.Max(0.05f, RestRules.GetUp(pose)));
            if (weight <= 0f || !RestPoser.HasPose(pose))
                return;
            poser ??= new RestPoser(visual.transform, pose, phase);
            poser.Apply(weight, Time.time);
        }
    }
}
