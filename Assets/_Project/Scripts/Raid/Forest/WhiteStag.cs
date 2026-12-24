using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // The white stag: glowing prints begin near the player and lead to a clearing where it stands. Who comes quietly finds
    // the best loot of the map where it stood; a shot near by scares it off, and there is only a plain crate.
    public sealed class WhiteStag
    {
        public const float Seconds = 150f;
        const float FirstPrint = 8f, NearEnough = 5.5f, ShyWithin = 28f, RunSeconds = 3f, RunSpeed = 10f;
        public const float Farthest = 112f, Nearest = 22f;

        enum Mood { Gone, Waits, Runs }

        readonly Transform root;
        readonly Transform body;
        readonly NavMeshPath path = new NavMeshPath();
        Mesh mesh;
        PlayerWeapon weapon;
        Mood mood;
        Vector3 way;
        float ends, ran, runs, looks;
        static readonly RaycastHit[] ahead = new RaycastHit[8];
        bool shot;

        public Vector3 Place { get; private set; }
        public Vector3 TrailStart { get; private set; }
        public bool Running => mood != Mood.Gone;

        public WhiteStag(Transform parent)
        {
            root = new GameObject("White Stag").transform;
            root.SetParent(parent, false);
            mesh = Model();
            MeshRenderer view = HazardParts.Box(root, "Stag", Vector3.zero, Vector3.one, new Color(0.86f, 0.97f, 1f), true);
            view.GetComponent<MeshFilter>().sharedMesh = mesh;
            body = view.transform;
            if (Profile.GraphicsApplier.Knobs.EffectLights != Profile.EffectLights.None)
                ForestModels.Lamp(root, "Stag Glow", new Vector3(0f, 2f, 0f), new Color(0.62f, 0.93f, 1f), 9f, 2f);
            root.gameObject.SetActive(false);
        }

        // One mesh of boxes: length along z, head in front.
        static Mesh Model()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Box(Vector3 middle, Vector3 size, float pitch = 0f, float roll = 0f)
            {
                Quaternion turn = Quaternion.Euler(pitch, 0f, roll);
                for (int axis = 0; axis < 3; axis++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                        n[axis] = side;
                        u[(axis + 1) % 3] = 1f;
                        v[(axis + 2) % 3] = side;
                        int first = vertices.Count;
                        for (int k = 0; k < 4; k++)
                        {
                            Vector3 corner = n + u * (k == 1 || k == 2 ? 1f : -1f) + v * (k >= 2 ? 1f : -1f);
                            vertices.Add(middle + turn * Vector3.Scale(corner * 0.5f, size));
                        }
                        triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                    }
            }
            Box(new Vector3(0f, 1.3f, 0f), new Vector3(0.5f, 0.6f, 1.4f));
            Box(new Vector3(0f, 1.75f, 0.78f), new Vector3(0.28f, 0.85f, 0.32f), 28f);
            Box(new Vector3(0f, 2.15f, 1.15f), new Vector3(0.24f, 0.26f, 0.55f), 12f);
            Box(new Vector3(0f, 1.5f, -0.75f), new Vector3(0.14f, 0.25f, 0.12f));
            foreach (float x in new[] { -0.17f, 0.17f })
            {
                Box(new Vector3(x, 0.52f, 0.52f), new Vector3(0.12f, 1.05f, 0.14f));
                Box(new Vector3(x, 0.52f, -0.52f), new Vector3(0.12f, 1.05f, 0.14f));
                float s = Mathf.Sign(x);
                Box(new Vector3(x * 2f, 2.65f, 0.95f), new Vector3(0.07f, 0.9f, 0.07f), -8f, -s * 32f);
                Box(new Vector3(x * 3.6f, 2.95f, 1f), new Vector3(0.06f, 0.5f, 0.06f), 0f, s * 12f);
                Box(new Vector3(x * 1.9f, 2.75f, 1.15f), new Vector3(0.06f, 0.42f, 0.06f), 40f);
            }
            var made = new Mesh { name = "White Stag" };
            made.SetVertices(vertices);
            made.SetTriangles(triangles, 0);
            made.RecalculateNormals();
            made.RecalculateBounds();
            return made;
        }

        // False: no clearing one can walk to from here.
        public bool Begin(Vector3 player, System.Random random)
        {
            SnowTracks tracks = SnowTracks.Current;
            if (tracks == null || !NavMesh.SamplePosition(player, out NavMeshHit from, 4f, NavMesh.AllAreas))
                return false;
            int first = random.Next(ForestLayout.StagPlaces.Length);
            for (int i = 0; i < ForestLayout.StagPlaces.Length; i++)
            {
                Vector2 at = ForestLayout.StagPlaces[(first + i) % ForestLayout.StagPlaces.Length];
                float far = (at - new Vector2(player.x, player.z)).magnitude;
                if (far < Nearest || far > Farthest || !NavMesh.SamplePosition(new Vector3(at.x, 0f, at.y), out NavMeshHit to, 4f, NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    continue;
                Place = new Vector3(to.position.x, 0f, to.position.z);
                Lead(tracks, path.corners);
                root.SetPositionAndRotation(Place, Quaternion.LookRotation(Flat(TrailStart - Place)));
                body.localPosition = Vector3.zero;
                root.gameObject.SetActive(true);
                mood = Mood.Waits;
                ends = Time.time + Seconds;
                ForestSounds.Play("stag_call", TrailStart);
                return true;
            }
            return false;
        }

        // Prints from a few steps before the player to the stag, close enough together that the storage holds them all.
        void Lead(SnowTracks tracks, Vector3[] corners)
        {
            float length = 0f;
            for (int i = 1; i < corners.Length; i++)
                length += Vector3.Distance(corners[i - 1], corners[i]);
            float step = Mathf.Max(1.1f, (length - FirstPrint) / (SnowTrackLog.StagPart - 2)), next = FirstPrint, gone = 0f;
            TrailStart = Place;
            bool any = false;
            for (int i = 1; i < corners.Length; i++)
            {
                Vector3 leg = corners[i] - corners[i - 1];
                float span = leg.magnitude;
                while (next <= gone + span && span > 0.01f)
                {
                    Vector3 at = corners[i - 1] + leg * ((next - gone) / span);
                    tracks.Step(at, Mathf.Atan2(leg.x, leg.z) * Mathf.Rad2Deg, TrackKind.Stag, 1f);
                    if (!any)
                        TrailStart = new Vector3(at.x, 0f, at.z);
                    any = true;
                    next += step;
                }
                gone += span;
            }
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 0.01f ? Vector3.forward : v.normalized;
        }

        public void Tick(float dt, Health player, EventLoot loot)
        {
            if (weapon == null && player.TryGetComponent(out weapon))
                weapon.Fired += OnFired;
            Vector3 to = player.transform.position - Place;
            to.y = 0f;
            if (mood == Mood.Waits)
            {
                bool scared = shot && to.sqrMagnitude < ShyWithin * ShyWithin;
                if (scared || to.sqrMagnitude < NearEnough * NearEnough)
                {
                    LootContainer made = loot.Make(scared ? EventLoot.Crate : EventLoot.Weapons, Place, Quaternion.LookRotation(Flat(to)), null);
                    if (scared && made != null)
                        made.SetBonus(null, 0, 0);
                    if (!scared)
                        CombatFx.Sparkle(Place + Vector3.up);
                    Flee(to);
                }
                else if (Time.time > ends)
                    Flee(to);
                else
                {
                    // breathes, and looks up when somebody comes
                    looks = Mathf.MoveTowards(looks, to.sqrMagnitude < 15f * 15f ? 1f : 0f, dt);
                    body.localPosition = new Vector3(0f, 0.02f * Mathf.Sin(Time.time * 1.7f), 0f);
                    root.rotation = Quaternion.Slerp(root.rotation, Quaternion.LookRotation(Flat(to)), looks * dt * 1.5f);
                }
            }
            else if (mood == Mood.Runs)
            {
                ran += dt;
                // in leaps, and smaller and smaller: it goes up in glitter
                root.position += way * (RunSpeed * dt);
                body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(ran * 7f)) * 0.7f, 0f);
                root.localScale = Vector3.one * Mathf.Clamp01((runs - ran) / 0.8f);
                if (ran >= runs)
                    Stop();
            }
            shot = false;
        }

        void Flee(Vector3 toPlayer)
        {
            mood = Mood.Runs;
            ran = 0f;
            // away from him, through a gap between the trees; where there is none it is gone sooner
            Vector3 away = -Flat(toPlayer);
            float free = 0f;
            for (int i = 0; i < 11 && free < RunSeconds * RunSpeed; i++)
            {
                Vector3 look = Quaternion.Euler(0f, (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 16f, 0f) * away;
                float far = Free(look, RunSeconds * RunSpeed);
                if (i > 0 && far <= free)
                    continue;
                free = far;
                way = look;
            }
            runs = Mathf.Max(0.8f, free / RunSpeed);
            root.rotation = Quaternion.LookRotation(way);
            ForestSounds.Play("stag_call", Place, 0.8f, 1.2f);
            ForestPuffs.Burst(Place, 1f, ForestPuffs.Glow, 14, 1.3f);
        }

        // How far it gets this way before something stands there; people do not count.
        float Free(Vector3 look, float far)
        {
            const float Body = 0.5f;
            int count = Physics.SphereCastNonAlloc(Place + Vector3.up * 1.1f, Body, look, ahead, far, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!(ahead[i].collider is CharacterController) && ahead[i].normal.y < 0.6f)
                    far = Mathf.Min(far, ahead[i].distance);
            return far;
        }

        void OnFired() => shot = true;

        public void Stop()
        {
            mood = Mood.Gone;
            root.localScale = Vector3.one;
            root.gameObject.SetActive(false);
            SnowTracks.Current?.Log.Forget(TrackKind.Stag);
        }

        public void Destroy()
        {
            if (weapon != null)
                weapon.Fired -= OnFired;
            Object.Destroy(mesh);
            mesh = null;
        }
    }
}
