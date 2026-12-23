using Dustline.Combat;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // One of the two skiffs, what one sees and hears of it: it leans into the bend, lifts its bow, throws up a bow wave and
    // draws a wake. Bullets go through it, it cannot be broken. Where it is decides its BoatDrive.
    public sealed class HarborBoat : MonoBehaviour
    {
        // the floor of the boat over the water, where one stands without a wheel in the model
        const float Floor = 0.35f, StandsBehindWheel = 0.7f, StandsAt = -0.7f;
        const float BowAt = 2.1f, SternAt = -2.4f;
        const float WakeFrom = 1.2f, EngineEvery = 1.6f, SplashEvery = 0.35f;

        Transform model, wheel, motor;
        Quaternion wheelRest, motorRest;
        TrailRenderer wake;
        ParticleSystem spray;
        Vector3 seat;
        float lean, lift, nextEngine, nextSplash, before, phase;

        public BoatDrive Drive { get; private set; }
        // the landing it belongs to while nobody drives it
        public int Home { get; set; }
        // another one lies at the landing, it waits beside it
        public bool Second { get; set; }
        public bool Ridden { get; set; }
        internal BoatPilot Pilot { get; set; }

        public Vector3 Seat => transform.TransformPoint(seat);

        public static HarborBoat Create(Transform parent, int landing)
        {
            Vector3 water = HarborPlan.Landings[landing].Water;
            Transform root = QuarryModels.Empty("Harbor Boat", parent, new Vector3(water.x, HarborPlan.WaterY, water.z));
            var made = root.gameObject.AddComponent<HarborBoat>();
            made.Home = landing;
            made.Drive = new BoatDrive(BoatMooring.Flat(water), BoatBerth.Yaw(landing, 0f));
            made.phase = landing * 1.7f;
            made.Build();
            made.Show(0f, false);
            return made;
        }

        void Build()
        {
            model = HarborModels.Make(HarborContent.Skiff, transform, transform.position, 0f);
            if (model == null)
            {
                model = QuarryModels.Empty(HarborContent.Skiff, transform, transform.position);
                HazardParts.Box(model, "Hull", new Vector3(0f, 0.1f, -0.3f), new Vector3(1.8f, 0.5f, 4.2f), HarborModels.Teal);
                HazardParts.Box(model, "Bow", new Vector3(0f, 0.15f, 1.7f), new Vector3(1.2f, 0.5f, 1.2f), HarborModels.Teal).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                HazardParts.Box(model, "Desk", new Vector3(0f, 0.75f, 0.3f), new Vector3(0.7f, 0.9f, 0.35f), HarborModels.White);
                HazardParts.Box(model, "Motor", new Vector3(0f, 0.6f, -2.4f), new Vector3(0.45f, 0.8f, 0.45f), HarborModels.Dark);
            }
            gameObject.AddComponent<CameraRig.StaysSolid>();
            wheel = HarborModels.Part(model, "Anim_Wheel");
            motor = HarborModels.Part(model, "Anim_Motor");
            if (wheel != null)
                wheelRest = wheel.localRotation;
            if (motor != null)
                motorRest = motor.localRotation;
            Transform place = HarborModels.Part(model, "Seat");
            seat = place != null && !place.TryGetComponent(out Renderer _) ? transform.InverseTransformPoint(place.position) :
                new Vector3(0f, Floor, wheel != null ? Mathf.Clamp(transform.InverseTransformPoint(wheel.position).z - StandsBehindWheel, -1.8f, 1.2f) : StandsAt);

            var trail = new GameObject("Wake");
            trail.transform.SetParent(transform, false);
            wake = trail.AddComponent<TrailRenderer>();
            wake.sharedMaterial = AbilityFx.Clear(new Color(1f, 1f, 1f, 0.55f));
            wake.alignment = LineAlignment.TransformZ;
            wake.time = 1.7f;
            wake.minVertexDistance = 0.5f;
            wake.widthCurve = new AnimationCurve(new Keyframe(0f, 0.8f), new Keyframe(0.35f, 1.9f), new Keyframe(1f, 3f));
            wake.startColor = new Color(0.92f, 0.98f, 1f, 0.7f);
            wake.endColor = new Color(0.92f, 0.98f, 1f, 0f);
            wake.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            wake.receiveShadows = false;
            wake.emitting = false;

            spray = AbilityFx.Puffs("Bow Wave", transform, false, HarborModels.Spray, 0.75f, 0.55f, 0f, 36);
            spray.transform.localPosition = new Vector3(0f, 0.1f, BowAt);
            ParticleSystem.ShapeModule shape = spray.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.4f, 0.1f, 0.6f);
            ParticleSystem.MainModule main = spray.main;
            main.gravityModifier = 0.5f;
            ParticleSystem.VelocityOverLifetimeModule up = spray.velocityOverLifetime;
            up.enabled = true;
            up.space = ParticleSystemSimulationSpace.World;
            up.x = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            up.y = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            up.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            spray.Play();
        }

        // After its BoatDrive moved it. engine: the motor runs.
        public void Show(float dt, bool engine)
        {
            float pace = Drive.Pace, share = Mathf.Clamp01(pace / BoatDrive.Speed), t = Time.time + phase;
            float gains = dt > 0f ? (pace - before) / dt : 0f;
            before = pace;
            lean = Mathf.Lerp(lean, -Drive.Turning / 210f * 13f * share, 1f - Mathf.Exp(-7f * dt));
            lift = Mathf.Lerp(lift, share * 3.5f + Mathf.Clamp(gains, -10f, 10f) * 0.45f, 1f - Mathf.Exp(-5f * dt));
            float calm = Mathf.Lerp(1f, 0.45f, share), bob = Mathf.Sin(t * 1.7f) * 0.04f * calm + Mathf.Sin(t * 13f) * 0.012f * share;
            transform.SetPositionAndRotation(new Vector3(Drive.Position.x, HarborPlan.WaterY + bob + 0.07f * share, Drive.Position.y),
                Quaternion.Euler(-lift + Mathf.Sin(t * 1.3f) * 1.2f * calm, Drive.Yaw, lean + Mathf.Sin(t * 1.1f) * 1.8f * calm));
            if (wheel != null)
                wheel.localRotation = wheelRest * Quaternion.AngleAxis(-Drive.Turning * 0.35f, Vector3.forward);
            if (motor != null)
                motor.localRotation = motorRest * Quaternion.AngleAxis(-Drive.Turning * 0.12f, Vector3.up);

            wake.transform.SetPositionAndRotation(new Vector3(Drive.Position.x, HarborPlan.WaterY + 0.09f, Drive.Position.y) + transform.forward * SternAt, Quaternion.LookRotation(Vector3.up, Vector3.forward));
            wake.emitting = pace > WakeFrom;
            ParticleSystem.EmissionModule emission = spray.emission;
            emission.rateOverTime = pace > WakeFrom ? 34f * share : 0f;

            if (Drive.Bump > 2.5f && Time.time >= nextSplash)
            {
                nextSplash = Time.time + SplashEvery;
                Vector3 at = transform.position + transform.forward * BowAt;
                QuarryPuffs.Burst(at, 0.9f, HarborModels.Spray, 6, 1.4f);
                HarborPathSounds.Play(HarborPathSounds.BoatBump, at, Mathf.Clamp01(Drive.Bump / 8f));
                if (Ridden)
                    Fx.CombatFx.Shake(0.12f * Mathf.Clamp01(Drive.Bump / BoatDrive.Speed));
            }
            if (engine && Time.time >= nextEngine)
            {
                nextEngine = Time.time + EngineEvery;
                HarborPathSounds.Play(HarborPathSounds.BoatEngine, transform.position, Mathf.Lerp(0.3f, 0.65f, share), Mathf.Lerp(0.85f, 1.15f, share));
            }
        }
    }

    // The player at the wheel: gets in, drives, moors, gets out. The stick is the one he walks with, so it follows the camera.
    public sealed class BoatRide : OldTownTravel
    {
        const float InSeconds = 0.4f, OutSeconds = 0.45f, HopHeight = 0.9f, Overtakes = 5f;

        enum Phase { In, Drive, Moor, Out }

        readonly HarborBoats boats;
        readonly Vector3 start;
        Health body;
        Player.PlayerController controller;
        BoatMooring mooring;
        Phase phase;
        float time, moorSeconds, fromYaw;
        Vector2 fromAt;
        Vector3 ashore;
        int landing = -1;
        bool over;

        public HarborBoat Boat { get; }
        // the landing whose sign shows, -1 = none
        public int Offered => phase == Phase.Drive && Steers ? mooring.Offered : -1;
        public bool Steers => !over && body != null && !body.IsDead;

        internal BoatRide(HarborBoats boats, HarborBoat boat, int from, Vector3 feet)
        {
            this.boats = boats;
            Boat = boat;
            start = feet;
            Feet = feet;
            mooring = new BoatMooring(from);
        }

        public override void Begun(Health player)
        {
            body = player;
            player.TryGetComponent(out controller);
            HarborPathSounds.Play(HarborPathSounds.BoatStart, Boat.transform.position);
        }

        public override bool Advance(float dt)
        {
            time += dt;
            Vector2 steer = Vector2.zero;
            // also when the raid is over (the controller is switched off) or a window is open: it runs out
            if (Steers && controller != null && controller.enabled && controller.InputEnabled)
                steer = BoatMooring.Flat(controller.MoveDirection);
            switch (phase)
            {
                case Phase.In:
                    Boat.Drive.Tick(dt, Vector2.zero, boats.Water);
                    Boat.Show(dt, true);
                    Feet = Hop(start, Boat.Seat, time / InSeconds);
                    if (time >= InSeconds)
                        Next(Phase.Drive);
                    break;
                case Phase.Drive:
                    Boat.Drive.Tick(dt, steer, boats.Water);
                    Boat.Show(dt, true);
                    Feet = Boat.Seat;
                    int wants = Steers ? mooring.Tick(dt, Boat.Drive.Position, Boat.Drive.Pace, steer) : -1;
                    if (wants >= 0)
                        Moor(wants);
                    break;
                case Phase.Moor:
                    float u = Mathf.Clamp01(time / moorSeconds), s = Mathf.SmoothStep(0f, 1f, u);
                    Boat.Drive.Put(Vector2.Lerp(fromAt, BoatMooring.Flat(HarborPlan.Landings[landing].Water), s), Mathf.LerpAngle(fromYaw, BoatBerth.Yaw(landing, fromYaw), s));
                    Boat.Show(dt, false);
                    Feet = Boat.Seat;
                    if (u >= 1f)
                    {
                        // dead on arrival: he stays aboard
                        if (!Steers)
                            Next(Phase.Drive);
                        else
                            Next(Phase.Out);
                    }
                    break;
                default:
                    Boat.Show(dt, false);
                    Feet = Hop(Boat.Seat, ashore, time / OutSeconds);
                    if (time < OutSeconds)
                        break;
                    Feet = ashore;
                    boats.Arrived(landing);
                    return false;
            }
            if (controller != null)
                controller.CarriedFacing = phase == Phase.Out ? ashore - Boat.Seat : Boat.transform.forward;
            return true;
        }

        void Next(Phase to)
        {
            phase = to;
            time = 0f;
        }

        void Moor(int at)
        {
            HarborPlan.Landing data = HarborPlan.Landings[at];
            if (!boats.Water.Free(BoatMooring.Flat(data.Water)) || !Shore(data, out ashore))
            {
                // something is in the way right now: further on, he may try again
                mooring = new BoatMooring(at);
                Fx.BarkBubbles.Show(Boat.transform, 2.6f, "NO ROOM HERE", HarborModels.Red, true);
                return;
            }
            landing = at;
            fromAt = Boat.Drive.Position;
            fromYaw = Boat.Drive.Yaw;
            moorSeconds = Mathf.Max(0.35f, (fromAt - BoatMooring.Flat(data.Water)).magnitude / Overtakes, Mathf.Abs(Mathf.DeltaAngle(fromYaw, BoatBerth.Yaw(at, fromYaw))) / 150f);
            HarborPathSounds.Play(HarborPathSounds.BoatMoor, data.Water);
            Next(Phase.Moor);
        }

        static bool Shore(HarborPlan.Landing data, out Vector3 at)
        {
            Vector3 water = data.Water;
            water.y = data.Land.y;
            return OldTownPathParts.Landing(0f, water, data.Land, out at) || QuarryModels.Stand(data.Land, 3f, out at) && ForestBodies.HasRoom(at);
        }

        static Vector3 Hop(Vector3 from, Vector3 to, float u)
        {
            u = Mathf.Clamp01(u);
            Vector3 at = Vector3.Lerp(from, to, u);
            at.y += HopHeight * 4f * u * (1f - u);
            return at;
        }

        public override void Over()
        {
            if (over)
                return;
            over = true;
            if (controller != null)
                controller.CarriedFacing = Vector3.zero;
            boats.Leave(this, landing);
        }
    }
}
