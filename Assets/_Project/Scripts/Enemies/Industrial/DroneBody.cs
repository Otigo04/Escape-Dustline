using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // The body of the Spotter Drone: a model that hovers over the figure (which is only a capsule), sways and turns its
    // rotors. It keeps an eye on the player: after a few seconds in sight it calls the nearest squad to him. The line to
    // the player turns from yellow to red until then.
    public class DroneBody : EnemyAbility
    {
        [SerializeField] GameObject model;
        [SerializeField, Min(0f)] float hover = 0.9f;
        [SerializeField, Min(0.1f)] float spotSeconds = 2.5f;
        [SerializeField, Min(1f)] float callRadius = 30f;

        const float CallEvery = 16f;
        const float RotorSpeed = 1400f;

        static readonly Color Watching = new Color(1f, 0.8f, 0.2f);

        Transform body;
        readonly Transform[] rotors = new Transform[4];
        LineRenderer beam;
        GroundMark cone;
        float seen, nextCall, phase;
        Vector3 lastPosition;
        Vector2 lean;
        bool red;

        protected override void Awake()
        {
            base.Awake();
            phase = Random.Range(0f, 6f);
            lastPosition = transform.position;
            body = new GameObject("Drone").transform;
            body.SetParent(transform, false);
            body.localPosition = Vector3.up * hover;
            if (model != null)
            {
                GameObject instance = Instantiate(model, body);
                foreach (Collider c in instance.GetComponentsInChildren<Collider>())
                    Destroy(c);
                foreach (Transform t in instance.GetComponentsInChildren<Transform>())
                    for (int i = 0; i < rotors.Length; i++)
                        if (t.name == RotorNames[i])
                            rotors[i] = t;
            }
            else
            {
                EnemyAccents.Part(body, "Hull", PrimitiveType.Cube, Vector3.zero, new Vector3(0.5f, 0.2f, 0.6f), new Color(0.32f, 0.35f, 0.38f));
                EnemyAccents.Part(body, "Eye", PrimitiveType.Sphere, new Vector3(0f, -0.06f, 0.32f), Vector3.one * 0.17f, AbilityFx.Danger, glow: true);
                for (int i = 0; i < rotors.Length; i++)
                    rotors[i] = EnemyAccents.Part(body, RotorNames[i], PrimitiveType.Cube, new Vector3(i % 2 == 0 ? -0.4f : 0.4f, 0.12f, i < 2 ? -0.4f : 0.4f),
                        new Vector3(0.5f, 0.02f, 0.07f), new Color(0.12f, 0.12f, 0.13f));
            }
            Flash?.Refresh();
        }

        static readonly string[] RotorNames = { "Anim_Rotor_0", "Anim_Rotor_1", "Anim_Rotor_2", "Anim_Rotor_3" };

        protected override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            bool watching = clearShot && Self.TargetIsPlayer && Time.time >= nextCall && AbilityFx.OnScreen(transform.position);
            seen = watching ? seen + dt : Mathf.Max(0f, seen - dt);
            if (!watching)
            {
                HideBeam();
                return false;
            }

            beam ??= AbilityFx.Line("Beam", transform, Watching, 0.05f, 2);
            cone ??= Keep(GroundMark.Disc(AbilityFx.Danger));
            bool nowRed = seen > spotSeconds * 0.6f;
            if (nowRed != red)
            {
                red = nowRed;
                beam.sharedMaterial = EnemyAccents.MaterialFor(red ? AbilityFx.Danger : Watching);
            }
            // the last part blinks
            beam.enabled = !red || Mathf.Repeat(Time.time, 0.2f) < 0.13f;
            beam.SetPosition(0, body.position);
            beam.SetPosition(1, target.transform.position);
            cone.ShowDisc(AbilityFx.GroundUnder(target.transform), 0.9f, seen / spotSeconds);

            if (seen >= spotSeconds)
            {
                seen = 0f;
                nextCall = Time.time + CallEvery;
                HideBeam();
                AbilityFx.Shout(Self, "TARGET MARKED", AbilityFx.Danger);
                Call(target.transform.position);
            }
            return false;
        }

        // The nearest squad that is not already in the fight comes to look.
        void Call(Vector3 player)
        {
            SquadBrain best = null;
            float nearest = callRadius;
            foreach (SquadBrain squad in FindObjectsByType<SquadBrain>())
            {
                if (squad.Alive(out bool idle) == 0 || !idle || (squad.Faction != Self.Faction && Factions.Hostile(squad.Faction, Self.Faction)))
                    continue;
                foreach (RangedEnemy member in squad.Members)
                {
                    if (member == null || member == Self || member.Health == null || member.Health.IsDead)
                        continue;
                    float distance = BossMath.FlatDistance(member.transform.position, player);
                    if (distance < nearest)
                    {
                        nearest = distance;
                        best = squad;
                    }
                }
            }
            if (best != null)
                best.SendTo(player);
        }

        void HideBeam()
        {
            if (beam != null)
                beam.enabled = false;
            cone?.Hide();
        }

        protected override void Dead()
        {
            HideBeam();
            // it drops out of the air; RangedEnemy removes it a moment later
            CombatFx.Splinters(body.position, DestructibleKind.Wood, new Color(0.35f, 0.38f, 0.42f));
        }

        protected override void Update()
        {
            base.Update();
            float dt = Time.deltaTime;
            if (Body.IsDead)
            {
                body.localPosition += Vector3.down * (5f * dt);
                body.Rotate(260f * dt, 90f * dt, 0f, Space.Self);
                return;
            }
            if (!Fighting)
                HideBeam();
            if (body.gameObject.activeSelf == Self.Asleep)
                body.gameObject.SetActive(!Self.Asleep);
            if (Self.Asleep)
                return;

            // leans into the way it flies
            Vector3 moved = dt > 0f ? transform.InverseTransformDirection(transform.position - lastPosition) / dt : Vector3.zero;
            lastPosition = transform.position;
            lean = Vector2.Lerp(lean, new Vector2(Mathf.Clamp(moved.x, -5f, 5f), Mathf.Clamp(moved.z, -5f, 5f)) * 4f, 6f * dt);
            body.localPosition = new Vector3(0f, hover + Mathf.Sin(Time.time * 2.3f + phase) * 0.1f, 0f);
            body.localRotation = Quaternion.Euler(lean.y, 0f, -lean.x);
            for (int i = 0; i < rotors.Length; i++)
                if (rotors[i] != null)
                    rotors[i].Rotate(Vector3.up, (i % 2 == 0 ? RotorSpeed : -RotorSpeed) * dt, Space.World);
        }
    }
}
