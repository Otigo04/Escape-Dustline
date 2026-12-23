using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The lights come on: the great tree lights up from the bottom to the star, the carousel turns to its music, presents
    // lie under the tree, and two squads have seen it, too. Dark and still before and after.
    public sealed class MarketLights
    {
        public const float Seconds = 75f;
        // the first lights are up at once, the star last
        const float Stagger = 0.7f, Within = 14f, TurnSpeed = 24f, SquadsAfter = 6f, MusicEvery = 5f;
        static readonly string[] Lamps = { "Light_Chain_1", "Light_Chain_2", "Light_Chain_3", "Light_Star", "Light_Ring" };

        readonly List<Renderer>[] lamps = new List<Renderer>[Lamps.Length];
        readonly bool[] on = new bool[Lamps.Length];
        readonly List<SquadBrain> visitors = new List<SquadBrain>();
        readonly Transform parent;
        Transform carousel;
        Light light;
        float t, speed, nextMusic, nextCall;
        bool gifts, squads;

        public bool Running { get; private set; }

        public MarketLights(Transform owner)
        {
            parent = owner;
            var found = new List<Transform>();
            for (int i = 0; i < Lamps.Length; i++)
            {
                lamps[i] = new List<Renderer>();
                found.Clear();
                ForestModels.InScene(Lamps[i], ForestPlan.MarketTree, Within + 8f, found);
                foreach (Transform t in found)
                    lamps[i].AddRange(t.GetComponentsInChildren<Renderer>(true));
                Set(i, false);
            }
            found.Clear();
            ForestModels.InScene("Anim_Turn", ForestPlan.MarketTree, Within + 8f, found);
            if (found.Count > 0)
                carousel = found[0];
        }

        void Set(int lamp, bool lit)
        {
            on[lamp] = lit;
            foreach (Renderer r in lamps[lamp])
                if (r != null)
                    r.enabled = lit;
        }

        public void Begin(EventLoot loot)
        {
            Running = true;
            squads = false;
            t = nextMusic = 0f;
            visitors.Clear();
            ForestSounds.PlayFlat("market_lights", 0.8f);
            if (light == null && Profile.GraphicsApplier.Knobs.EffectLights != Profile.EffectLights.None)
                light = ForestModels.Lamp(parent, "Tree Light", ForestPlan.MarketTree + new Vector3(-4f, 5f, -4f), new Color(1f, 0.78f, 0.45f), 17f, 0f);
            if (gifts)
                return;
            // once a raid
            gifts = true;
            for (int i = 0; i < ForestLayout.MarketGifts.Length; i++)
            {
                Vector3 at = ForestModels.Ground(ForestLayout.MarketGifts[i]);
                Vector3 outward = at - ForestPlan.MarketTree;
                outward.y = 0f;
                Quaternion turn = Quaternion.LookRotation(outward);
                // the first and the second are to be opened, all have paper and ribbons around them
                if (i < 2)
                    loot.Make(i == 0 ? EventLoot.Weapons : EventLoot.Crate, at, turn, null);
                else
                    ForestModels.Make(i % 2 == 0 ? ForestContent.PresentsA : ForestContent.PresentsB, parent, at, turn.eulerAngles.y);
                CombatFx.Sparkle(at + Vector3.up * 0.6f);
            }
        }

        public void Tick(float dt)
        {
            t += dt;
            for (int i = 0; i < Lamps.Length; i++)
                if (!on[i] && t >= i * Stagger)
                    Set(i, true);
            float strong = Mathf.Clamp01(t / (Stagger * Lamps.Length));
            if (light != null)
                light.intensity = strong * (2.4f + 0.3f * Mathf.Sin(t * 2.1f));
            speed = Mathf.MoveTowards(speed, TurnSpeed, 8f * dt);
            Turn(dt);
            if (t >= nextMusic)
            {
                nextMusic = t + MusicEvery;
                ForestSounds.Play("market_music", ForestPlan.MarketTree + Vector3.up * 2f, 0.7f);
            }
            if (!squads && t >= SquadsAfter)
            {
                squads = true;
                foreach (Vector2 from in ForestLayout.MarketVisitors)
                    visitors.Add(EventSquads.Spawn("Squad (Market)", new[] { EnemyRoster.Rifleman, EnemyRoster.Raider, EnemyRoster.Shotgunner }, EventSquads.OutOfSight(ForestModels.Ground(from)), 0.55f, SquadRoutine.Guard, null));
                nextCall = t;
            }
            if (squads && t >= nextCall)
            {
                nextCall = t + 8f;
                foreach (SquadBrain squad in visitors)
                    if (squad != null)
                        squad.SendTo(ForestPlan.MarketTree + (squad.transform.position - ForestPlan.MarketTree).normalized * 8f);
            }
            if (t >= Seconds)
                Stop();
        }

        void Turn(float dt)
        {
            if (carousel != null && speed > 0f)
                // around the axis of the world: the parts of an imported model are turned themselves
                carousel.Rotate(Vector3.up, speed * dt, Space.World);
        }

        // Also after it is over: the carousel runs down.
        public void Rest(float dt)
        {
            if (speed <= 0f)
                return;
            speed = Mathf.MoveTowards(speed, 0f, 6f * dt);
            Turn(dt);
        }

        void Stop()
        {
            Running = false;
            for (int i = 0; i < Lamps.Length; i++)
                Set(i, false);
            if (light != null)
                light.intensity = 0f;
            ForestSounds.Play("market_lights", ForestPlan.MarketTree, 0.5f, 0.7f);
        }
    }
}
