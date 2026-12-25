using Dustline.Combat;
using Dustline.Fx;
using Dustline.Player;
using UnityEngine;

namespace Dustline.Raid
{
    // A searchlight of Signal Mountain: turns the placed model and lays its light on the ground. Can be shot out.
    public sealed class SignalLamp : MonoBehaviour
    {
        const float LampHealth = 60f, GlassRadius = 0.52f, GlassFront = 0.84f, Lift = 0.09f, ShowWithin = 60f;
        const int Around = 28;

        BeamSweep sweep;
        Transform turn, tilt;
        Quaternion turnRest, tiltRest;
        Vector3 rest;
        Renderer[] glass = new Renderer[0];
        MeshRenderer cone, spot, edge;
        Mesh coneMesh, spotMesh, edgeMesh;
        readonly Vector3[] coneRing = new Vector3[Around * 2], spotRing = new Vector3[Around * 2], edgeRing = new Vector3[Around * 2];
        float time, seen, ground;
        bool dead, lit = true, red = true;

        public bool Dead => dead;
        public Vector3 Spot { get; private set; }

        public static SignalLamp Add(Transform placed, SignalLayout.Spot data)
        {
            Vector2[] path = SignalBeams.Path(data);
            if (path == null)
                return null;
            var made = placed.gameObject.AddComponent<SignalLamp>();
            made.Build(data, path);
            return made;
        }

        void Build(SignalLayout.Spot data, Vector2[] path)
        {
            sweep = new BeamSweep(path, SignalBeams.Speed);
            time = Mathf.Repeat(data.X * 1.7f + data.Z * 0.9f, sweep.Period);
            ground = data.Position.y;
            turn = HazardParts.Find(transform, "Anim_Turn");
            tilt = HazardParts.Find(transform, "Anim_Tilt");
            // the model looks to its front (-z)
            rest = Quaternion.Euler(0f, data.Yaw, 0f) * Vector3.back;
            if (turn != null)
                turnRest = turn.rotation;
            if (tilt != null)
                tiltRest = tilt.rotation;
            Transform beam = HazardParts.Find(transform, "Light_Beam");
            if (beam != null)
            {
                glass = beam.GetComponentsInChildren<Renderer>(true);
                // the builder folds the lights of a piece out of its moving parts: the glass belongs to the head, or it stays behind
                if (tilt != null)
                    beam.SetParent(tilt, true);
            }

            var prop = gameObject.AddComponent<Destructible>();
            // what stays is the tower: only the head breaks
            prop.Configure(DestructibleKind.Wood, LampHealth, turn, new Color(0.75f, 0.85f, 0.9f), 0f);
            prop.Broken += OnBroken;
            coneMesh = BorderLight.Tube("Signal Cone", Around, 1f, 0.12f);
            spotMesh = BorderLight.Tube("Signal Spot", Around, 1f, 1f);
            edgeMesh = BorderLight.Tube("Signal Edge", Around, 1f, 1f);
            // these lie in the world, so not below the model
            cone = BorderLight.Shape("Signal Cone", transform.parent, coneMesh, null);
            spot = BorderLight.Shape("Signal Spot", transform.parent, spotMesh, null);
            edge = BorderLight.Shape("Signal Edge", transform.parent, edgeMesh, null);
            foreach (MeshRenderer part in new[] { cone, spot, edge })
                part.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Tint(false);
        }

        void Tint(bool alarm)
        {
            if (red == alarm)
                return;
            red = alarm;
            Color c = alarm ? BorderLight.Caught : BorderLight.Beam;
            cone.sharedMaterial = BorderLight.Glow(new Color(c.r, c.g, c.b, 0.13f));
            spot.sharedMaterial = BorderLight.Glow(new Color(c.r, c.g, c.b, 0.24f));
            edge.sharedMaterial = BorderLight.Glow(new Color(c.r, c.g, c.b, 0.8f));
        }

        // True in the moment it has found the player.
        public bool Tick(float dt, Health player, bool on)
        {
            if (dead)
                return false;
            if (lit != on)
            {
                lit = on;
                QuarryModels.Switch(glass, on);
            }
            if (!on)
            {
                Show(false);
                return false;
            }
            // it stays on whom it is just finding
            time += seen > 0f ? dt * 0.35f : dt;
            Vector2 at = sweep.At(time);
            Spot = new Vector3(at.x, ground, at.y);
            Vector3 body = player.transform.position, d = body - Spot;
            d.y = 0f;
            // from another level it is only seen when one looks down on it: always from above, never from below
            bool shown = d.sqrMagnitude < ShowWithin * ShowWithin && QuarryModels.Feet(player) > ground - 2f;
            Show(shown);
            if (!shown)
            {
                seen = 0f;
                return false;
            }
            bool has = !player.IsDead && d.sqrMagnitude < SignalBeams.Radius * SignalBeams.Radius && World.Storeys.Same(QuarryModels.Feet(player), ground) && Sees(player);
            float before = seen;
            seen = has ? seen + dt : Mathf.Max(0f, seen - dt * 1.3f);
            Tint(seen > 0f);
            Lay();
            return before < SignalBeams.CaughtAfter && seen >= SignalBeams.CaughtAfter;
        }

        Vector3 Source => tilt != null ? tilt.position : transform.position + Vector3.up * 4.5f;

        bool Sees(Health player)
        {
            // a roll is too quick for it
            if (player.TryGetComponent(out DodgeAbility dodge) && dodge.IsDodging)
                return false;
            Vector3 body = player.transform.position, to = Source - body;
            return !Physics.Raycast(body, to.normalized, out RaycastHit hit, to.magnitude - 2f, ~0, QueryTriggerInteraction.Ignore) || hit.collider.transform.IsChildOf(transform) || hit.collider.GetComponentInParent<Health>() != null;
        }

        void Lay()
        {
            Vector3 way = Spot - Source, flat = new Vector3(way.x, 0f, way.z);
            Quaternion around = Quaternion.FromToRotation(rest, flat.normalized);
            // a half turn has no axis of its own
            if (Vector3.Dot(rest, flat.normalized) < -0.999f)
                around = Quaternion.Euler(0f, 180f, 0f);
            if (turn != null)
                turn.rotation = around * turnRest;
            if (tilt != null)
                tilt.rotation = Quaternion.AngleAxis(Vector3.Angle(flat, way), Vector3.Cross(flat, way).normalized) * around * tiltRest;
            Vector3 from = Source + way.normalized * GlassFront, side = Vector3.Cross(way, Vector3.up).normalized, up = Vector3.Cross(side, way).normalized;
            for (int i = 0; i < Around; i++)
            {
                float a = i * Mathf.PI * 2f / Around, x = Mathf.Cos(a), z = Mathf.Sin(a);
                Vector3 rim = Spot + (side * x + flat.normalized * z) * SignalBeams.Radius + Vector3.up * Lift;
                coneRing[i * 2] = from + (side * x + up * z) * GlassRadius;
                coneRing[i * 2 + 1] = rim;
                spotRing[i * 2] = Spot + Vector3.up * Lift;
                spotRing[i * 2 + 1] = rim;
                edgeRing[i * 2] = Vector3.Lerp(rim, Spot + Vector3.up * Lift, 0.08f) + Vector3.up * 0.01f;
                edgeRing[i * 2 + 1] = rim + Vector3.up * 0.01f;
            }
            BorderLight.Set(coneMesh, coneRing);
            BorderLight.Set(spotMesh, spotRing);
            BorderLight.Set(edgeMesh, edgeRing);
        }

        void Show(bool on)
        {
            if (cone.enabled != on)
                cone.enabled = spot.enabled = edge.enabled = on;
        }

        void OnBroken(Destructible broken)
        {
            Vector3 at = Source;
            dead = true;
            Show(false);
            BorderSounds.Play(BorderSounds.LampBreak, at);
            CombatFx.Sparkle(at);
        }

        void OnDestroy()
        {
            foreach (Mesh mesh in new[] { coneMesh, spotMesh, edgeMesh })
                if (mesh != null)
                    Destroy(mesh);
        }
    }
}
