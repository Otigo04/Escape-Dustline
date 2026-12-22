using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Dustline.Raid
{
    // Plays the moves of a wolf (Forest_Wolf.fbx, keyed by tools/blender/wolf/make_wolf.py). The gaits run by the distance
    // covered, so the paws stay where they are put down; the moves of an attack run by the time since they began. The head
    // follows the prey while the body circles.
    public sealed class WolfVisual : MonoBehaviour
    {
        // the order of the clips on the prefab (WolfBuilder)
        public static readonly string[] ClipNames = { "Idle", "Walk", "Trot", "Run", "Stalk", "Crouch", "Leap", "Hit", "Death", "Howl" };
        const int Idle = 0, Walk = 1, Trot = 2, Run = 3, Stalk = 4, Crouch = 5, Leap = 6, Hit = 7, Death = 8, Howl = 9;

        // meters of one cycle at size 1, the same numbers as in make_wolf.py
        public const float WalkStride = 1.12f, TrotStride = 1.7f, RunStride = 2.95f, StalkStride = 0.9f;

        const float FadeSeconds = 0.12f;
        const float HitSeconds = 0.32f;
        const float LookMost = 75f, LookPerSecond = 260f;

        [SerializeField] Animator animator;
        [SerializeField] AnimationClip[] clips = new AnimationClip[0];
        [SerializeField] Renderer body;
        [SerializeField] Transform neck, head;
        [SerializeField, Min(0.1f)] float size = 1f;

        readonly float[] weights = new float[10], wanted = new float[10], lengths = new float[10];
        readonly AnimationClipPlayable[] players = new AnimationClipPlayable[10];
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        float phase, idleTime, hitAt = float.NegativeInfinity, diedAt, look;
        bool dead, frozen;

        void Awake()
        {
            if (animator == null || clips.Length < ClipNames.Length)
                return;
            animator.cullingMode = AnimatorCullingMode.CullCompletely;
            graph = PlayableGraph.Create("Wolf");
            mixer = AnimationMixerPlayable.Create(graph, clips.Length);
            for (int i = 0; i < ClipNames.Length; i++)
            {
                if (clips[i] == null)
                    continue;
                players[i] = AnimationClipPlayable.Create(graph, clips[i]);
                players[i].SetSpeed(0d);
                lengths[i] = clips[i].length;
                graph.Connect(players[i], 0, mixer, i);
            }
            AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(mixer);
            weights[Idle] = 1f;
            mixer.SetInputWeight(Idle, 1f);
            idleTime = Random.Range(0f, 3f);
            graph.Play();
        }

        void OnDestroy()
        {
            if (graph.IsValid())
                graph.Destroy();
        }

        public void Flinch() => hitAt = Time.time;

        public void Die()
        {
            dead = true;
            diedAt = Time.time;
        }

        // Which gaits carry this speed: weights of idle, walk, trot and run. Pure, for the tests.
        public static Vector4 Gaits(float speed)
        {
            if (speed <= WolfRules.WalkSpeed)
            {
                float t = Mathf.InverseLerp(0.1f, WolfRules.WalkSpeed * 0.6f, speed);
                return new Vector4(1f - t, t, 0f, 0f);
            }
            if (speed <= WolfRules.TrotSpeed)
            {
                float t = Mathf.InverseLerp(WolfRules.WalkSpeed, WolfRules.TrotSpeed * 0.85f, speed);
                return new Vector4(0f, 1f - t, t, 0f);
            }
            float r = Mathf.InverseLerp(WolfRules.TrotSpeed * 1.1f, WolfRules.RunSpeed * 0.75f, speed);
            return new Vector4(0f, 0f, 1f - r, r);
        }

        // speed over the ground, the move and the seconds since it began.
        public void Tick(float dt, float speed, WolfState state, float since)
        {
            if (frozen || !graph.IsValid())
                return;

            float now = Time.time;
            for (int i = 0; i < wanted.Length; i++)
                wanted[i] = 0f;
            float fade = dt / FadeSeconds;
            Vector4 gait = Gaits(speed / size);
            if (dead)
            {
                wanted[Death] = 1f;
                Put(Death, now - diedAt);
                // the body lies still: the last picture stays, nothing left to work out
                frozen = now - diedAt > lengths[Death] + 0.5f;
            }
            else if (state == WolfState.Crouch)
            {
                wanted[Crouch] = 1f;
                Put(Crouch, since);
            }
            else if (state == WolfState.Leap)
            {
                wanted[Leap] = 1f;
                fade *= 2.5f;
                Put(Leap, since);
            }
            else if (state == WolfState.Howl)
            {
                wanted[Howl] = 1f;
                Put(Howl, since);
            }
            else if (state == WolfState.Recover && since < lengths[Leap] - WolfRules.LeapSeconds)
            {
                // the landing belongs to the leap
                wanted[Leap] = 1f;
                Put(Leap, WolfRules.LeapSeconds + since);
            }
            else if (state == WolfState.Stalk)
                wanted[Stalk] = 1f;
            else
            {
                float hit = now - hitAt < HitSeconds ? 0.8f : 0f;
                wanted[Hit] = hit;
                wanted[Idle] = gait.x * (1f - hit);
                wanted[Walk] = gait.y * (1f - hit);
                wanted[Trot] = gait.z * (1f - hit);
                wanted[Run] = gait.w * (1f - hit);
                if (hit > 0f)
                    fade *= 2f;
            }

            float stride = state == WolfState.Stalk ? StalkStride : gait.y * WalkStride + gait.z * TrotStride + gait.w * RunStride + gait.x * WalkStride;
            phase = Mathf.Repeat(phase + dt * speed / (stride * size), 1f);
            idleTime += dt;
            Put(Idle, Mathf.Repeat(idleTime, Mathf.Max(0.1f, lengths[Idle])));
            for (int i = Walk; i <= Stalk; i++)
                Put(i, phase * lengths[i]);
            Put(Hit, now - hitAt);

            float sum = 0f;
            for (int i = 0; i < weights.Length; i++)
            {
                weights[i] = Mathf.MoveTowards(weights[i], wanted[i], fade);
                sum += weights[i];
            }
            for (int i = 0; i < weights.Length && sum > 0f; i++)
                mixer.SetInputWeight(i, weights[i] / sum);
        }

        void Put(int clip, float time)
        {
            if (players[clip].IsValid())
                players[clip].SetTime(Mathf.Clamp(time, 0f, lengths[clip]));
        }

        // After the animation: turns the head to a point, at most this far to the side. on false: back to straight.
        public void LookAt(bool on, Vector3 point, float dt)
        {
            float want = 0f;
            if (on && !dead)
            {
                Vector3 to = point - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.2f)
                {
                    want = Vector3.SignedAngle(transform.forward, to, Vector3.up);
                    // behind it: it does not break its neck
                    want = Mathf.Abs(want) > 140f ? 0f : Mathf.Clamp(want, -LookMost, LookMost);
                }
            }
            look = Mathf.MoveTowards(look, want, LookPerSecond * dt);
            // out of the picture nothing writes the bones, the turn would add up
            if (Mathf.Abs(look) < 0.5f || neck == null || head == null || frozen || body == null || !body.isVisible)
                return;
            neck.rotation = Quaternion.AngleAxis(look * 0.5f, Vector3.up) * neck.rotation;
            head.rotation = Quaternion.AngleAxis(look * 0.5f, Vector3.up) * head.rotation;
        }
    }
}
