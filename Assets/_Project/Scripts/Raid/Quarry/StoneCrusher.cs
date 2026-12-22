using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // The stone crusher and its belt. Rests until somebody pulls the lever at the control hut, then the belt carries whoever
    // and whatever is on it into the jaws. Enemies do not come out again, the player is thrown aside after one bite. Bodies
    // and loot are laid down beside the jaws, so nothing worth searching is lost. Made and driven by QuarryDirector.
    public sealed class StoneCrusher : MonoBehaviour
    {
        public const float HoldSeconds = 1f;
        // low enough to step on for everybody (step height 0.3); the model is sunk by the rest
        const float BeltTop = 0.24f, ModelTop = 0.35f;
        const float EnemyBite = 400f, ThrowForce = 14f;
        const float CleatEvery = 2f, JawWay = 0.45f;
        const float NoiseEvery = 6f, NoiseRadius = 22f;
        // where things are laid down: before the jaws, on the side of the control hut
        const float ShedAt = 53.6f;

        readonly CrusherClock clock = new CrusherClock();
        readonly List<Transform> jaws = new List<Transform>();
        readonly List<Vector3> jawRest = new List<Vector3>();
        Renderer[] warn;
        Transform cleats, handle;
        Quaternion handleRest;
        HoldSpot lever;
        HazardZone hand;
        float travel, nextNoise, nextSound;
        int shed;

        public CrusherPhase Phase => clock.Phase;

        public static StoneCrusher Create(Transform parent)
        {
            var go = new GameObject("Stone Crusher");
            go.transform.SetParent(parent, false);
            var made = go.AddComponent<StoneCrusher>();
            made.Build();
            return made;
        }

        void Build()
        {
            hand = QuarryModels.Hand(transform, "Crusher Jaws");
            BuildBelt();
            var found = new List<Transform>();
            ForestModels.InScene("Anim_Jaw", QuarryLayout.Crusher, 9f, found);
            foreach (Transform jaw in found)
                if (jaw.parent == null || !jaw.parent.name.StartsWith("Anim_Jaw", System.StringComparison.Ordinal))
                {
                    jaws.Add(jaw);
                    jawRest.Add(jaw.position);
                }
            warn = QuarryModels.Lamps("Light_Warn", QuarryLayout.Crusher, 9f);
            QuarryModels.Switch(warn, false);

            Quaternion looks = Quaternion.Euler(0f, QuarryLayout.CrusherLeverYaw, 0f);
            Transform post = QuarryModels.Empty("Crusher Lever", transform, QuarryLayout.CrusherLever, QuarryLayout.CrusherLeverYaw);
            // the lever of the control hut, a plain one without the model
            found.Clear();
            ForestModels.InScene("Anim_Lever", QuarryLayout.CrusherLever, 1.5f, found);
            if (found.Count > 0)
                handle = found[0];
            else
            {
                HazardParts.Box(post, "Box", new Vector3(0f, 0.95f, 0f), new Vector3(0.45f, 0.6f, 0.22f), QuarryModels.Yellow);
                handle = HazardParts.Box(post, "Handle", new Vector3(0f, 1.15f, 0f), new Vector3(0.09f, 0.55f, 0.09f), HazardParts.Red).transform;
            }
            handleRest = handle.rotation;
            lever = new HoldSpot(post, QuarryLayout.CrusherLever + looks * Vector3.forward * 0.95f, 1.2f, HoldSeconds, "STARTS THE CRUSHER");
        }

        void BuildBelt()
        {
            Vector3 from = QuarryPlan.BeltFrom, to = QuarryPlan.BeltTo;
            float length = to.x - from.x;
            const float Piece = 8f;
            int pieces = Mathf.FloorToInt(length / Piece);
            // the head covers the first meters that no whole piece fills
            float start = to.x - pieces * Piece;
            bool plain = false;
            for (int i = 0; i < pieces; i++)
                plain |= QuarryModels.Make(QuarryContent.Belt, transform, new Vector3(start + Piece * (i + 0.5f), BeltTop - ModelTop, from.z), 90f) == null;
            QuarryModels.Make(QuarryContent.BeltHead, transform, new Vector3(start - 0.75f, 0f, from.z), 90f);
            Transform bed = QuarryModels.Empty("Belt Bed", transform, new Vector3((from.x + to.x) * 0.5f, 0f, from.z));
            if (plain)
                HazardParts.Box(bed, "Belt", new Vector3(0f, BeltTop * 0.5f, 0f), new Vector3(length, BeltTop, QuarryPlan.BeltWidth), HazardParts.Dark);

            // a flat bed with slanted edges
            bed.gameObject.AddComponent<BoxCollider>().size = new Vector3(length, BeltTop, QuarryPlan.BeltWidth - 0.2f);
            bed.GetComponent<BoxCollider>().center = Vector3.up * (BeltTop * 0.5f);
            for (int side = -1; side <= 1; side += 2)
            {
                Transform edge = QuarryModels.Empty("Edge", bed, Vector3.zero);
                edge.localPosition = new Vector3(0f, BeltTop * 0.5f - 0.1f, side * (QuarryPlan.BeltWidth * 0.5f + 0.1f));
                edge.localRotation = Quaternion.Euler(side * 30f, 0f, 0f);
                edge.gameObject.AddComponent<BoxCollider>().size = new Vector3(length, 0.1f, 0.6f);
            }

            cleats = HazardParts.Box(transform, "Belt Cleats", from, Vector3.one, new Color(0.3f, 0.29f, 0.27f)).transform;
            cleats.GetComponent<MeshFilter>().sharedMesh = Cleats(Mathf.FloorToInt((length - 0.4f) / CleatEvery));
        }

        // All cross bars of the belt as one mesh, it only moves back and forth by one gap.
        static Mesh Cleats(int count)
        {
            const float Half = 0.07f, Top = BeltTop + 0.03f;
            float side = QuarryPlan.BeltWidth * 0.5f - 0.25f;
            var vertices = new Vector3[count * 4];
            var normals = new Vector3[count * 4];
            var triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                float x = 0.2f + i * CleatEvery;
                int v = i * 4, t = i * 6;
                vertices[v] = new Vector3(x - Half, Top, -side);
                vertices[v + 1] = new Vector3(x - Half, Top, side);
                vertices[v + 2] = new Vector3(x + Half, Top, side);
                vertices[v + 3] = new Vector3(x + Half, Top, -side);
                for (int k = 0; k < 4; k++)
                    normals[v + k] = Vector3.up;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = "Belt Cleats", vertices = vertices, normals = normals, uv = new Vector2[count * 4], triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        void OnDestroy()
        {
            if (cleats != null)
                Destroy(cleats.GetComponent<MeshFilter>().sharedMesh);
        }

        // As if somebody had pulled the lever.
        public bool Pull(bool byPlayer)
        {
            if (!clock.Pull())
                return false;
            hand.CreditsPlayer = byPlayer;
            nextNoise = nextSound = 0f;
            Audio.Sfx.Play(QuarrySounds.Lever, QuarryLayout.CrusherLever);
            Audio.Sfx.Play(QuarrySounds.CrusherStart, QuarryLayout.Crusher);
            return true;
        }

        public void Tick(float dt, Health player)
        {
            if (lever.Tick(dt, player, clock.Phase == CrusherPhase.Rest))
                Pull(true);
            bool on = clock.Phase == CrusherPhase.Warn || clock.Runs;
            // pulled towards whoever stands before the hut
            handle.rotation = Quaternion.Euler(on ? -45f : Mathf.Lerp(0f, -45f, lever.Progress), 0f, 0f) * handleRest;
            bool bites = clock.Tick(dt);
            QuarryModels.Switch(warn, on && Mathf.Repeat(Time.time, 0.5f) < 0.25f);
            if (clock.Phase == CrusherPhase.Rest)
                return;
            float shut = clock.Shut * JawWay;
            for (int i = 0; i < jaws.Count; i++)
                if (jaws[i] != null)
                    // towards the middle, whichever side it stands on
                    jaws[i].position = jawRest[i] + Vector3.forward * (Mathf.Sign(QuarryLayout.Crusher.z - jawRest[i].z) * shut);
            if (!clock.Runs)
                return;

            travel = Mathf.Repeat(travel + CrusherClock.BeltSpeed * dt, CleatEvery);
            cleats.position = QuarryPlan.BeltFrom + Vector3.right * travel;
            if (Time.time >= nextSound)
            {
                nextSound = Time.time + 1.6f;
                Audio.Sfx.Play(QuarrySounds.CrusherRun, QuarryLayout.CrusherJaws, 0.7f);
            }
            if (Time.time >= nextNoise)
            {
                // whoever hears it comes to have a look, to the middle of the belt
                nextNoise = Time.time + NoiseEvery;
                NoiseBus.Emit((QuarryPlan.BeltFrom + QuarryPlan.BeltTo) * 0.5f, NoiseRadius);
            }
            Carry(dt);
            if (bites)
                Bite();
        }

        void Carry(float dt)
        {
            Vector3 step = Vector3.right * (CrusherClock.BeltSpeed * dt);
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || !CrusherClock.OnBelt(body.transform.position, QuarryModels.Feet(body)))
                    continue;
                if (body.TryGetComponent(out CharacterController controller) && controller.enabled)
                    controller.Move(step + Vector3.down * (0.5f * dt));
            }

            var containers = LootContainer.Active;
            for (int i = 0; i < containers.Count; i++)
                if (containers[i] != null && containers[i].IsCorpse)
                    CarryThing(containers[i].transform, containers[i].GroundHeight, step);
            var pickups = LootPickup.Active;
            for (int i = 0; i < pickups.Count; i++)
                if (pickups[i] != null)
                    CarryThing(pickups[i].transform, pickups[i].transform.position.y - 0.4f, step);
        }

        // Dead things ride as far as the jaws, there they slide off to the side.
        void CarryThing(Transform thing, float foot, Vector3 step)
        {
            Vector3 p = thing.position;
            if (!CrusherClock.OnBelt(p, foot))
                return;
            if (p.x < ShedAt)
            {
                thing.position = p + step;
                return;
            }
            // side by side, not in one heap
            int place = shed++ % 6;
            thing.position = new Vector3(ShedAt - place % 3 * 1.3f, p.y - Mathf.Clamp(foot, 0f, BeltTop), p.z + (QuarryPlan.BeltFrom.z - p.z) + QuarryPlan.BeltWidth * 0.5f + 0.9f + place / 3 * 1.1f);
        }

        void Bite()
        {
            CombatFx.Shake(0.3f * QuarryModels.Near(QuarryLayout.CrusherJaws, 14f));
            Audio.Sfx.Play(QuarrySounds.CrusherBite, QuarryLayout.CrusherJaws, 0.8f);
            QuarryPuffs.Burst(QuarryLayout.CrusherJaws + Vector3.up * 1.2f, 0.9f, QuarryPuffs.Dust, 4);
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || !CrusherClock.InJaws(body.transform.position, QuarryModels.Feet(body)))
                    continue;
                bool boss = QuarryModels.IsBoss(body);
                hand.Strike(body, body.Team == Team.Player || boss ? CrusherClock.BlowDamage : EnemyBite);
                if (body == null || body.IsDead)
                    continue;
                // whoever lives through it is thrown out to the side, a dodge does not keep him in there
                Vector3 away = QuarryLayout.CrusherThrow - body.transform.position;
                away.y = 0f;
                KnockbackReceiver.Throw(body.gameObject, away.normalized * ThrowForce);
            }
        }

        public void Stop() => QuarryModels.Switch(warn, false);
    }
}
