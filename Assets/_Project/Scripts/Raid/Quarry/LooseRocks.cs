using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;
using Mark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The loose rocks on the edges: a few shots or a blast, and one tips over, falls to the level below and rolls on through
    // whoever stands in the red lane (RockRoll). Where it stops it lies as cover. Made and driven by QuarryDirector.
    public sealed class LooseRocks : MonoBehaviour
    {
        const float HitReach = 1.35f, LaneWidth = 2.6f, Shove = 11f;
        const float WobbleSeconds = 0.45f;
        const float ClearRadius = QuarryLayout.LooseRockRadius + 0.7f;

        enum Stage { Loose, Rolls, Lands, Lies }

        sealed class Rock
        {
            public QuarryLayout.LooseRockSpot Data;
            public Transform Root, Model;
            public Destructible Prop;
            public SphereCollider Body;
            public Stage Stage;
            public float T, Wobble;
            public RockRoll Roll;
            public HazardZone Hand;
            public Mark Lane;
            public readonly HashSet<Health> Struck = new HashSet<Health>();
        }

        Rock[] rocks;

        public static LooseRocks Create(Transform parent)
        {
            var go = new GameObject("Loose Rocks");
            go.transform.SetParent(parent, false);
            var made = go.AddComponent<LooseRocks>();
            made.rocks = new Rock[QuarryLayout.LooseRocks.Length];
            for (int i = 0; i < made.rocks.Length; i++)
                made.rocks[i] = made.Build(QuarryLayout.LooseRocks[i], i);
            return made;
        }

        Rock Build(QuarryLayout.LooseRockSpot data, int index)
        {
            const float R = QuarryLayout.LooseRockRadius;
            var rock = new Rock { Data = data, Roll = new RockRoll(data.Position, data.Impact, data.Landing) };
            rock.Root = QuarryModels.Empty("Loose Rock", transform, data.Position);
            // the first child belongs to Destructible, which hides what breaks: this one does not break, it leaves
            Transform nothing = QuarryModels.Empty("Nothing", rock.Root, data.Position);
            // turns around its middle, the model stands on its foot
            rock.Model = QuarryModels.Empty("Model", rock.Root, data.Position + Vector3.up * R);
            if (QuarryModels.Make(QuarryContent.LooseRock, rock.Model, data.Position, index * 67f) == null)
            {
                HazardParts.Box(rock.Model, "Stone", Vector3.zero, new Vector3(1.5f, 1.3f, 1.4f), QuarryModels.Stone);
                HazardParts.Box(rock.Model, "Stone", Vector3.zero, new Vector3(1.4f, 1.4f, 1.3f), QuarryModels.StoneDark).transform.localRotation = Quaternion.Euler(35f, 40f, 20f);
            }
            rock.Body = rock.Root.gameObject.AddComponent<SphereCollider>();
            rock.Body.center = Vector3.up * R;
            rock.Body.radius = R;
            rock.Prop = rock.Root.gameObject.AddComponent<Destructible>();
            // counts like wood: every bullet in full, a blast double
            rock.Prop.Configure(DestructibleKind.Wood, RockRoll.Hits, nothing, QuarryModels.Stone, 0f);
            rock.Prop.Damaged += (prop, info) => rock.Wobble = WobbleSeconds;
            rock.Prop.Broken += prop => Break(rock);
            rock.Hand = QuarryModels.Hand(rock.Root, "Rock");
            return rock;
        }

        static void Break(Rock rock)
        {
            if (rock.Stage != Stage.Loose)
                return;
            rock.Stage = Stage.Rolls;
            rock.T = 0f;
            // whoever shot it loose gets what it runs over
            rock.Hand.CreditsPlayer = KillCredit.IsPlayerKill(rock.Prop.LastDamage);
            rock.Lane = Mark.Lane(AbilityFx.Danger);
            Audio.Sfx.Play(QuarrySounds.RockCrack, rock.Data.Position);
            QuarryPuffs.Burst(rock.Data.Position, 1f, QuarryPuffs.Dust, 8);
        }

        public void Tick(float dt)
        {
            foreach (Rock rock in rocks)
                switch (rock.Stage)
                {
                    case Stage.Loose:
                        if (rock.Wobble > 0f)
                            Shake(rock, dt);
                        break;
                    case Stage.Rolls:
                        Roll(rock, dt);
                        break;
                    case Stage.Lands:
                        // solid as soon as nobody stands in it
                        if (QuarryModels.Clear(rock.Data.Landing, ClearRadius))
                            Settle(rock);
                        break;
                }
        }

        // The closer it is to falling, the further it leans over the edge.
        static void Shake(Rock rock, float dt)
        {
            rock.Wobble = Mathf.Max(0f, rock.Wobble - dt);
            float given = 1f - rock.Prop.Current / rock.Prop.Max;
            float lean = given * 9f + Mathf.Sin(rock.Wobble * 46f) * 7f * rock.Wobble / WobbleSeconds;
            rock.Model.rotation = Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, rock.Data.Down));
        }

        static void Roll(Rock rock, float dt)
        {
            const float Lands = RockRoll.TipSeconds + RockRoll.FallSeconds;
            float before = rock.T;
            rock.T += dt;
            Vector3 was = rock.Root.position, at = rock.Roll.At(rock.T);
            rock.Root.position = at;
            float turn = rock.T < RockRoll.TipSeconds ? 14f * dt : new Vector2(at.x - was.x, at.z - was.z).magnitude / QuarryLayout.LooseRockRadius * Mathf.Rad2Deg;
            rock.Model.Rotate(Vector3.Cross(Vector3.up, rock.Data.Down), turn, Space.World);

            Vector3 lane = rock.Data.Landing - rock.Data.Impact;
            if (rock.T < Lands || RockRoll.Hurts(rock.T))
                rock.Lane.ShowLane(rock.Data.Impact - rock.Data.Down, lane, LaneWidth, lane.magnitude + 1f + QuarryLayout.LooseRockRadius, rock.T / Lands);
            else
                rock.Lane.Hide();

            if (before < Lands && rock.T >= Lands)
            {
                Audio.Sfx.Play(QuarrySounds.RockRoll, at);
                NoiseBus.Emit(at, NoiseBus.EnemyShot);
                CombatFx.Shake(0.35f * QuarryModels.Near(at, 20f));
                QuarryPuffs.Burst(at, 1.2f, QuarryPuffs.Dust, 14, 1.6f);
            }
            if (RockRoll.Hurts(rock.T))
                Strike(rock, at);
            if (!RockRoll.Done(rock.T))
                return;
            rock.Lane.Destroy();
            rock.Lane = null;
            rock.Stage = Stage.Lands;
        }

        // Everybody in the way once.
        static void Strike(Rock rock, Vector3 at)
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || !World.Storeys.Same(QuarryModels.Feet(body), rock.Data.Landing.y))
                    continue;
                Vector3 d = body.transform.position - at;
                d.y = 0f;
                if (d.sqrMagnitude > HitReach * HitReach || !rock.Struck.Add(body))
                    continue;
                bool boss = QuarryModels.IsBoss(body);
                if (!rock.Hand.Strike(body, boss ? RockRoll.BossDamage : RockRoll.Damage) || body == null || body.IsDead || boss)
                    continue;
                // forward and out of the lane
                Vector3 right = Vector3.Cross(Vector3.up, rock.Data.Down);
                KnockbackReceiver.Throw(body.gameObject, (rock.Data.Down + right * (Vector3.Dot(right, d) < 0f ? -1.3f : 1.3f)).normalized * Shove);
            }
        }

        static void Settle(Rock rock)
        {
            rock.Stage = Stage.Lies;
            rock.Root.position = rock.Data.Landing;
            rock.Body.enabled = true;
            QuarryModels.Block(rock.Root, Vector3.up * QuarryLayout.LooseRockRadius, Vector3.one * (QuarryLayout.LooseRockRadius * 1.7f));
            QuarryPuffs.Burst(rock.Data.Landing, 1f, QuarryPuffs.Dust, 5);
        }

        void OnDestroy()
        {
            if (rocks == null)
                return;
            foreach (Rock rock in rocks)
                rock?.Lane?.Destroy();
        }
    }
}
