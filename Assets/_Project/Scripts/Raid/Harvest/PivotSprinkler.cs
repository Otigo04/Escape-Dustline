using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Profile;
using UnityEngine;

namespace Dustline.Raid
{
    // The irrigation arm of the pivot field: finds the PivotArm of the scene and turns it slowly. On the night shift it
    // turns faster and sprays: mud slows whoever walks under it, the water puts out fires, and enemies come to look.
    [DefaultExecutionOrder(490)]
    public sealed class PivotSprinkler : MonoBehaviour
    {
        public const string ArmName = "PivotArm";
        public const float Length = 24f;
        public const float SlowTurn = 1.2f, FastTurn = 5f;
        public const float ShiftSeconds = 70f;
        public const float MudShare = 0.4f;
        // the wet strip lies mostly behind the arm
        const float Ahead = 1.5f, Behind = 4f;
        const float NoiseRadius = 24f;
        const int MostSprays = 6;

        Transform arm;
        ParticleSystem[] sprays;
        float turn = SlowTurn;
        bool taken;
        float until = float.NegativeInfinity;
        float nextWater, nextNoise, nextSound;

        public bool HasArm => arm != null;
        public bool Raining => Time.time < until;

        void Start()
        {
            foreach (Transform t in FindObjectsByType<Transform>())
                if (t.name.StartsWith(ArmName, System.StringComparison.Ordinal) && (t.parent == null || !t.parent.name.StartsWith(ArmName, System.StringComparison.Ordinal)))
                {
                    arm = t;
                    break;
                }
        }

        // Seconds it runs, 0 without an arm in the scene.
        public float Run()
        {
            if (arm == null || Raining)
                return 0f;
            until = Time.time + ShiftSeconds;
            nextNoise = Time.time;
            Audio.Sfx.Play("pivot_start", arm.position);
            if (sprays == null)
                BuildSprays();
            Spray(true);
            return ShiftSeconds;
        }

        void BuildSprays()
        {
            FxAssets fx = FxAssets.Load();
            sprays = new ParticleSystem[fx != null ? MostSprays : 0];
            if (fx == null)
                return;
            int found = 0;
            Transform[] parts = arm.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < parts.Length && found < MostSprays; i++)
                if (parts[i] != arm && parts[i].name.StartsWith("Spray", System.StringComparison.Ordinal))
                    sprays[found++] = MakeSpray(parts[i].position, fx);
            // a model without marked nozzles
            for (; found < MostSprays; found++)
                sprays[found] = MakeSpray(arm.position + arm.forward * (Length * (found + 0.7f) / MostSprays) + Vector3.up * 3.4f, fx);
        }

        ParticleSystem MakeSpray(Vector3 at, FxAssets fx)
        {
            ParticleSystem spray = AmbientParticles.Create(arm, "Sprinkler", at, 16f * GraphicsApplier.Knobs.ParticleDensity, 1.1f, -3.4f, 0.55f,
                new Color(0.78f, 0.9f, 1f, 0.42f), new Vector3(3f, 0.2f, 3f), fx.smoke);
            ParticleSystem.MainModule main = spray.main;
            main.prewarm = false;
            main.maxParticles = 24;
            return spray;
        }

        void Spray(bool on)
        {
            foreach (ParticleSystem spray in sprays)
            {
                if (spray == null)
                    continue;
                ParticleSystem.EmissionModule emission = spray.emission;
                emission.enabled = on;
            }
        }

        void Update()
        {
            if (arm == null)
                return;
            if (!taken)
            {
                // a jerk, on which HarvestAmbience leaves the arm to this script
                taken = true;
                arm.Rotate(Vector3.up, 0.5f, Space.World);
            }
            turn = Mathf.MoveTowards(turn, Raining ? FastTurn : SlowTurn, Time.deltaTime * 1.5f);
            arm.Rotate(Vector3.up, turn * Time.deltaTime, Space.World);
            if (sprays == null)
                return;
            if (!Raining)
            {
                if (!float.IsNegativeInfinity(until))
                {
                    until = float.NegativeInfinity;
                    Spray(false);
                }
                return;
            }

            if (Time.time >= nextWater)
            {
                nextWater = Time.time + 0.5f;
                for (float at = 3f; at < Length; at += 4f)
                    Wheat.Extinguish(arm.position + arm.forward * at, 3f);
            }
            if (Time.time >= nextSound)
            {
                nextSound = Time.time + 2.5f;
                Audio.Sfx.Play("sprinkler", arm.position + arm.forward * 12f, 0.7f);
            }
            // only while it starts up, or they would stand there all the time
            if (Time.time >= nextNoise && until - Time.time > ShiftSeconds - 14f)
            {
                nextNoise = Time.time + 6f;
                NoiseBus.Emit(arm.position + arm.forward * 12f, NoiseRadius);
            }
        }

        // After everybody has walked: takes a part of the step back.
        void LateUpdate()
        {
            if (arm == null || !Raining || Time.deltaTime <= 0f)
                return;
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || !Wet(body.transform.position) || !body.TryGetComponent(out CharacterController feet) || !feet.enabled)
                    continue;
                Vector3 step = feet.velocity;
                step.y = 0f;
                if (step.sqrMagnitude > 0.01f)
                    feet.Move(step * (-MudShare * Time.deltaTime));
            }
        }

        public bool Wet(Vector3 at)
        {
            if (arm == null || at.y > 2.6f)
                return false;
            Vector3 d = at - arm.position;
            d.y = 0f;
            float along = Vector3.Dot(d, arm.forward), side = Vector3.Dot(d, arm.right);
            // it turns clockwise, so its right side is ahead
            return along > 1.5f && along < Length + 1f && side < Ahead && side > -Behind;
        }
    }
}
