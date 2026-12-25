using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Profile;
using UnityEngine;

namespace Dustline.Characters
{
    // A fallen character goes limp (raiders, scavengers and bosses, EnemyAvatar): the bones follow a RagdollSim, the owner
    // follows the hips, so the loot is where the body is. When it lies still the simulation ends and the pose stays.
    // Only a few at a time (GraphicsKnobs.Ragdolls), whoever finds no place dies with the ordinary clip.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CharacterRagdoll
    {
        // a boss begins to fall in his own way first; with the ordinary clip, which is over sooner, only for a moment
        public const float BossDelay = 0.6f, PlainBossDelay = 0.2f;
        const float MostSeconds = 0.05f;
        const float PelletKick = 1.7f, HeadHeight = 0.14f, SameStorey = 2.2f;

        static readonly List<CharacterRagdoll> active = new List<CharacterRagdoll>();
        static readonly World ground = new World();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active.Clear();

        public static int Active => active.Count;

        struct Bone
        {
            public Transform T;
            public Quaternion Start;
        }

        readonly Transform owner;
        readonly CharacterVisual visual;
        readonly float weight;
        readonly bool boss;
        readonly Transform[] joints = new Transform[RagdollSim.Count];
        readonly Vector3[] points = new Vector3[RagdollSim.Count], last = new Vector3[RagdollSim.Count];
        Bone pelvis, spine, chest, neck, head, armL, armR, elbowL, elbowR, legL, legR, kneeL, kneeR;
        Vector3 armLWay, armRWay, elbowLWay, elbowRWay, legLWay, legRWay, kneeLWay, kneeRWay;
        Quaternion hipFrame, chestFrame, headFrame;
        RagdollSim sim;
        float wait, over;
        Vector3 shove, shoveAt;

        // The bones follow the simulation (or lie where it left them), the clips are off.
        public bool Limp => sim != null;
        public bool Settled => sim != null && sim.Settled;

        // Null if there are enough already or the model has no such bones.
        public static CharacterRagdoll Begin(Transform owner, CharacterVisual visual, Vector3 velocity, in DamageInfo hit, Enemies.HitWeight.Share share, bool boss)
        {
            active.RemoveAll(r => r.owner == null);
            if (visual == null || active.Count >= GraphicsApplier.Knobs.Ragdolls + (boss ? 1 : 0))
                return null;
            var doll = new CharacterRagdoll(owner, visual, share.Blast, boss);
            if (!doll.FindJoints())
                return null;
            doll.Read(doll.last);
            Shove(owner, hit, share, out doll.shove, out doll.shoveAt);
            doll.wait = !boss ? 0f : visual.HasMoves ? BossDelay : PlainBossDelay;
            if (!boss)
                doll.Loosen(velocity, null, 0f);
            active.Add(doll);
            return doll;
        }

        CharacterRagdoll(Transform owner, CharacterVisual visual, float weight, bool boss)
        {
            this.owner = owner;
            this.visual = visual;
            this.weight = weight;
            this.boss = boss;
        }

        // A blast close by: those who are falling fly, those who lie still stay there.
        public static void Blast(Vector3 at, float radius)
        {
            foreach (CharacterRagdoll doll in active)
            {
                if (doll.sim == null || doll.owner == null || doll.weight <= 0f)
                    continue;
                Vector3 body = doll.sim.Points[RagdollSim.Pelvis], offset = body - at;
                if (Mathf.Abs(offset.y) > SameStorey)
                    continue;
                offset.y = 0f;
                float speed = BlastMath.ThrowSpeed(offset.magnitude, radius) * doll.weight;
                if (speed > 0f)
                    doll.sim.Throw(BlastMath.ThrowDirection(at, body, -doll.owner.forward) * (speed * 0.75f));
            }
        }

        // Which way and how hard the last hit pushes (m/s).
        static void Shove(Transform owner, in DamageInfo hit, Enemies.HitWeight.Share share, out Vector3 velocity, out Vector3 at)
        {
            at = hit.HitPoint;
            velocity = Vector3.zero;
            // the blast itself throws him (Blast)
            if (hit.Has(DamageFlags.Explosive) || hit.Source == null || hit.Source == owner.gameObject)
                return;
            Vector3 way = owner.position - hit.Source.transform.position;
            way.y = 0f;
            if (way.sqrMagnitude < 0.01f)
                return;
            velocity = way.normalized * Kick(hit.Amount, hit.Weapon != null && hit.Weapon.Pellets > 1, share.Bullet);
        }

        // Speed from a bullet: a pistol tips him over, a shotgun knocks him back. bullet: HitWeight, 0.45 for ordinary bodies.
        public static float Kick(float damage, bool pellets, float bullet)
        {
            float speed = Mathf.Clamp(1.5f + damage * 0.035f, 1.5f, 4f) * (pellets ? PelletKick : 1f);
            return speed * Mathf.Lerp(0.15f, 1f, bullet / 0.45f);
        }

        // Every frame after the figure was posed. dt: also runs while the raid stands still on the death screen.
        public void Tick(float dt)
        {
            if (owner == null || over > 0f)
                return;
            if (sim == null)
            {
                Read(points);
                wait -= dt;
                if (wait <= 0f && dt > 0f)
                    Loosen(Vector3.zero, last, dt);
                System.Array.Copy(points, last, points.Length);
                return;
            }

            sim.Tick(Mathf.Min(dt, MostSeconds));
            Follow();
            Pose();
            if (!sim.Settled)
                return;
            over = 1f;
            active.Remove(this);
        }

        public void End() => active.Remove(this);

        // ----- from the figure to the balls -----

        bool FindJoints()
        {
            var bones = new Dictionary<string, Transform>();
            foreach (Transform t in visual.GetComponentsInChildren<Transform>(true))
                if (!bones.ContainsKey(t.name))
                    bones[t.name] = t;
            string[] names = { "Pelvis", "Neck", "Head", "ArmL", "ArmR", "ElbowL", "ElbowR", "HandL", "HandR", "LegL", "LegR", "KneeL", "KneeR", "FootL", "FootR" };
            for (int i = 0; i < names.Length; i++)
                if (!bones.TryGetValue(names[i], out joints[i]))
                    return false;
            if (!bones.TryGetValue("Spine", out spine.T) || !bones.TryGetValue("Chest", out chest.T))
                return false;
            pelvis.T = joints[RagdollSim.Pelvis];
            neck.T = joints[RagdollSim.Neck];
            head.T = joints[RagdollSim.Head];
            armL.T = joints[RagdollSim.ShoulderL];
            armR.T = joints[RagdollSim.ShoulderR];
            elbowL.T = joints[RagdollSim.ElbowL];
            elbowR.T = joints[RagdollSim.ElbowR];
            legL.T = joints[RagdollSim.HipL];
            legR.T = joints[RagdollSim.HipR];
            kneeL.T = joints[RagdollSim.KneeL];
            kneeR.T = joints[RagdollSim.KneeR];
            return true;
        }

        float Size => visual.transform.lossyScale.y;

        void Read(Vector3[] to)
        {
            for (int i = 0; i < to.Length; i++)
                to[i] = joints[i].position;
            // the head is a ball over its joint
            Vector3 up = to[RagdollSim.Head] - to[RagdollSim.Neck];
            to[RagdollSim.Head] += up.normalized * (HeadHeight * Size);
        }

        void Loosen(Vector3 velocity, Vector3[] earlier, float dt)
        {
            Read(points);
            sim = new RagdollSim(points, Size, ground, boss ? Belly() : 0f);
            for (int i = 0; i < points.Length; i++)
                sim.SetSpeed(i, earlier != null ? (points[i] - earlier[i]) / dt : velocity * 0.7f);
            if (shove != Vector3.zero)
                sim.Hit(shove, shoveAt);

            // the frames as the figure stands, not as the balls were moved out of a wall
            hipFrame = Frame(points, RagdollSim.HipL, RagdollSim.HipR, RagdollSim.Pelvis, RagdollSim.Neck);
            chestFrame = Frame(points, RagdollSim.ShoulderL, RagdollSim.ShoulderR, RagdollSim.Pelvis, RagdollSim.Neck);
            headFrame = Frame(points, RagdollSim.ShoulderL, RagdollSim.ShoulderR, RagdollSim.Neck, RagdollSim.Head);
            Keep(ref pelvis);
            Keep(ref spine);
            Keep(ref chest);
            Keep(ref neck);
            Keep(ref head);
            Keep(ref armL);
            Keep(ref armR);
            Keep(ref elbowL);
            Keep(ref elbowR);
            Keep(ref legL);
            Keep(ref legR);
            Keep(ref kneeL);
            Keep(ref kneeR);
            armLWay = Way(points, RagdollSim.ShoulderL, RagdollSim.ElbowL);
            armRWay = Way(points, RagdollSim.ShoulderR, RagdollSim.ElbowR);
            elbowLWay = Way(points, RagdollSim.ElbowL, RagdollSim.HandL);
            elbowRWay = Way(points, RagdollSim.ElbowR, RagdollSim.HandR);
            legLWay = Way(points, RagdollSim.HipL, RagdollSim.KneeL);
            legRWay = Way(points, RagdollSim.HipR, RagdollSim.KneeR);
            kneeLWay = Way(points, RagdollSim.KneeL, RagdollSim.FootL);
            kneeRWay = Way(points, RagdollSim.KneeR, RagdollSim.FootR);
            startAbove = ground.Ground(owner.position, 0.3f, out float y) ? owner.position.y - y : (float?)null;
        }

        float? startAbove;

        static void Keep(ref Bone bone) => bone.Start = bone.T.rotation;

        static Vector3 Way(Vector3[] p, int from, int to) => (p[to] - p[from]).normalized;

        static Quaternion Frame(Vector3[] p, int left, int right, int low, int high)
        {
            Vector3 up = p[high] - p[low], ahead = Vector3.Cross(p[right] - p[left], up);
            return ahead.sqrMagnitude < 1e-8f ? Quaternion.identity : Quaternion.LookRotation(ahead, up);
        }

        // How thick the trunk of this figure is (some bosses are barrels): most of its vertices are inside of it.
        float Belly()
        {
            Vector3 low = points[RagdollSim.Pelvis], axis = (points[RagdollSim.Neck] - low).normalized;
            var far = new List<float>();
            foreach (SkinnedMeshRenderer r in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Mesh mesh = r.sharedMesh;
                if (mesh == null || !mesh.isReadable)
                    continue;
                Transform[] bones = r.bones;
                Matrix4x4[] binds = mesh.bindposes;
                var trunk = new bool[bones.Length];
                var place = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    trunk[i] = bones[i] != null && InTrunk(bones[i]);
                    if (trunk[i])
                        place[i] = bones[i].localToWorldMatrix * binds[i];
                }
                Vector3[] vertices = mesh.vertices;
                BoneWeight[] weights = mesh.boneWeights;
                for (int i = 0; i < weights.Length; i++)
                    if (trunk[weights[i].boneIndex0])
                        far.Add(Vector3.ProjectOnPlane(place[weights[i].boneIndex0].MultiplyPoint3x4(vertices[i]) - low, axis).magnitude);
            }
            if (far.Count == 0)
                return 0f;
            far.Sort();
            return Mathf.Min(far[(int)(far.Count * 0.6f)], 0.45f * Size);
        }

        bool InTrunk(Transform t)
        {
            for (; t != null && t != visual.transform; t = t.parent)
            {
                if (t == armL.T || t == armR.T || t == legL.T || t == legR.T || t == neck.T)
                    return false;
                if (t == pelvis.T)
                    return true;
            }
            return false;
        }

        // ----- and back -----

        // The owner goes along with the hips: whoever searches the body finds it there.
        void Follow()
        {
            Vector3 hips = sim.Points[RagdollSim.Pelvis], at = owner.position;
            at.x = hips.x;
            at.z = hips.z;
            if (startAbove.HasValue && ground.Ground(hips, 0.3f, out float y))
                at.y = y + startAbove.Value;
            owner.position = at;
        }

        void Pose()
        {
            Vector3[] p = sim.Points;
            Quaternion hips = Frame(p, RagdollSim.HipL, RagdollSim.HipR, RagdollSim.Pelvis, RagdollSim.Neck) * Quaternion.Inverse(hipFrame);
            Quaternion top = Frame(p, RagdollSim.ShoulderL, RagdollSim.ShoulderR, RagdollSim.Pelvis, RagdollSim.Neck) * Quaternion.Inverse(chestFrame);
            Quaternion skull = Frame(p, RagdollSim.ShoulderL, RagdollSim.ShoulderR, RagdollSim.Neck, RagdollSim.Head) * Quaternion.Inverse(headFrame);
            pelvis.T.SetPositionAndRotation(p[RagdollSim.Pelvis], hips * pelvis.Start);
            spine.T.rotation = Quaternion.Slerp(hips, top, 0.5f) * spine.Start;
            chest.T.rotation = top * chest.Start;
            neck.T.rotation = Quaternion.Slerp(top, skull, 0.5f) * neck.Start;
            head.T.rotation = skull * head.Start;
            Limb(armL, elbowL, armLWay, elbowLWay, top, RagdollSim.ShoulderL, RagdollSim.ElbowL, RagdollSim.HandL);
            Limb(armR, elbowR, armRWay, elbowRWay, top, RagdollSim.ShoulderR, RagdollSim.ElbowR, RagdollSim.HandR);
            Limb(legL, kneeL, legLWay, kneeLWay, hips, RagdollSim.HipL, RagdollSim.KneeL, RagdollSim.FootL);
            Limb(legR, kneeR, legRWay, kneeRWay, hips, RagdollSim.HipR, RagdollSim.KneeR, RagdollSim.FootR);
        }

        // Upper and lower half of an arm or a leg: turned with the trunk, then the shortest way to where it points.
        void Limb(in Bone upper, in Bone lower, Vector3 upperWay, Vector3 lowerWay, Quaternion trunk, int a, int b, int c)
        {
            Quaternion first = Quaternion.FromToRotation(trunk * upperWay, sim.Points[b] - sim.Points[a]) * trunk;
            upper.T.rotation = first * upper.Start;
            lower.T.rotation = Quaternion.FromToRotation(first * lowerWay, sim.Points[c] - sim.Points[b]) * first * lower.Start;
        }

        // ----- the scene -----

        // Everything solid but bodies, the living and the dead.
        sealed class World : RagdollSim.IWorld
        {
            const float Skin = 0.012f, Down = 12f;
            readonly RaycastHit[] hits = new RaycastHit[16];

            public bool Sweep(Vector3 from, Vector3 to, float radius, out Vector3 at, out Vector3 normal)
            {
                at = to;
                normal = Vector3.up;
                Vector3 way = to - from;
                float length = way.magnitude;
                if (length < 1e-5f)
                    return false;
                way /= length;
                int count = Physics.SphereCastNonAlloc(from, radius, way, hits, length + Skin, ~0, QueryTriggerInteraction.Ignore);
                int nearest = Nearest(count, true);
                if (nearest < 0)
                    return false;
                at = from + way * Mathf.Max(0f, hits[nearest].distance - Skin);
                normal = hits[nearest].normal;
                return true;
            }

            public bool Ground(Vector3 point, float above, out float y)
            {
                int count = Physics.RaycastNonAlloc(point + Vector3.up * above, Vector3.down, hits, Down, ~0, QueryTriggerInteraction.Ignore);
                int nearest = Nearest(count, false);
                // the floors are drawn a little above what people stand on
                y = nearest >= 0 ? hits[nearest].point.y + Dustline.Raid.MapFloor.Top : 0f;
                return nearest >= 0;
            }

            int Nearest(int count, bool sweep)
            {
                int best = -1;
                for (int i = 0; i < count; i++)
                    // zero: it began inside of it
                    if ((best < 0 || hits[i].distance < hits[best].distance) && (!sweep || hits[i].distance > 0f)
                        && hits[i].collider.GetComponentInParent<Health>() == null)
                        best = i;
                return best;
            }
        }
    }
}
