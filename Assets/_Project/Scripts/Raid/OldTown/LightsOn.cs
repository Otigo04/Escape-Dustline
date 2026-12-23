using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // The lights are on: for a minute there is power in the town. Every window and lantern glows, and the shutters of the
    // three lock-up shops go up, with loot behind them (once a raid). Before and after only some windows are lit, the
    // lanterns only at night.
    public sealed class LightsOn
    {
        public const float Seconds = 60f;
        // one window in so many is always warm
        const int LitOneIn = 3;
        // the light runs through the town from the market outwards
        const float Spread = 40f;

        sealed class Lamp
        {
            public Renderer Renderer;
            public bool Lantern, Always;
            // seconds after the power came
            public float After;
        }

        readonly List<Lamp> lamps = new List<Lamp>();
        readonly Shutter[] shutters = new Shutter[OldTownLayout.Shutters.Length];
        float t;

        public bool Running { get; private set; }
        public float Left => Running ? Mathf.Max(0f, Seconds - t) : 0f;

        public LightsOn(Transform parent)
        {
            Vector3 middle = OldTownLayout.FindEvent(OldTownEventPlan.SpotOf(OldTownEvent.LightsOn)).Position;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                bool window = r.name.StartsWith("Light_Window", System.StringComparison.Ordinal), lantern = !window && r.name.StartsWith("Light_", System.StringComparison.Ordinal) && OldTownModels.Under(r.transform, "Town_Lantern");
                Vector3 at = r.bounds.center;
                if (!window && !lantern || OldTownPlan.InTunnel(at) || OldTownModels.Under(r.transform, "Town_Tram"))
                    continue;
                lamps.Add(new Lamp { Renderer = r, Lantern = lantern, Always = window && AlwaysLit(at), After = new Vector2(at.x - middle.x, at.z - middle.z).magnitude / Spread });
            }
            for (int i = 0; i < shutters.Length; i++)
                shutters[i] = new Shutter(parent, OldTownLayout.Shutters[i]);
            Rest();
        }

        // The same windows in every raid.
        public static bool AlwaysLit(Vector3 at) => Mathf.Abs(Mathf.RoundToInt(at.x * 7f) + Mathf.RoundToInt(at.y * 13f) + Mathf.RoundToInt(at.z * 5f)) % LitOneIn == 0;

        void Rest()
        {
            bool night = NightLights.On(DayNightCycle.CurrentDarkness);
            foreach (Lamp lamp in lamps)
                Set(lamp, lamp.Lantern ? night : lamp.Always);
        }

        static void Set(Lamp lamp, bool on)
        {
            if (lamp.Renderer != null && lamp.Renderer.enabled != on)
                lamp.Renderer.enabled = on;
        }

        public void Begin(EventLoot loot)
        {
            t = 0f;
            Running = true;
            OldTownSounds.PlayFlat("town_power_on", 0.8f);
            for (int i = 0; i < shutters.Length; i++)
                shutters[i].Stock(loot, i == 1 ? EventLoot.Weapons : EventLoot.Crate);
        }

        // The nearest shutter, for the marker on the map.
        public static OldTownLayout.Vault Nearest(Vector3 player)
        {
            OldTownLayout.Vault best = OldTownLayout.Shutters[0];
            foreach (OldTownLayout.Vault vault in OldTownLayout.Shutters)
                if ((vault.Door - player).sqrMagnitude < (best.Door - player).sqrMagnitude)
                    best = vault;
            return best;
        }

        // Every frame, also afterwards: a shutter stays up as long as the player is in there.
        public void Tick(float dt, Health player)
        {
            if (Running)
            {
                float before = t;
                t += dt;
                foreach (Lamp lamp in lamps)
                    if (before <= lamp.After && t > lamp.After)
                        Set(lamp, true);
                if (t >= Seconds)
                {
                    Running = false;
                    OldTownSounds.PlayFlat("town_power_off", 0.8f);
                    Rest();
                }
            }
            foreach (Shutter shutter in shutters)
                shutter.Tick(dt, Running, player);
        }
    }

    // A rolling shutter in the opening of a strong room (OldTownLayout.Vault). Never comes down on somebody inside.
    public sealed class Shutter
    {
        const float Height = 3.1f, RollSeconds = 1.6f, Slat = 0.24f;
        // in front of the opening it does not close either
        const float Threshold = 1.2f;

        readonly OldTownLayout.Vault vault;
        readonly Transform leaf;
        readonly Collider block;
        readonly NavMeshObstacle obstacle;
        bool stocked, up;
        // 0 shut, 1 rolled up
        float open;

        public Shutter(Transform parent, OldTownLayout.Vault vault)
        {
            this.vault = vault;
            Transform root = QuarryModels.Empty("Shutter " + vault.Id, parent, vault.Door, vault.Yaw);
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, Height * 0.5f, 0f);
            box.size = new Vector3(vault.Width, Height, 0.2f);
            block = box;
            obstacle = QuarryModels.Block(root, box.center, box.size);
            // hangs from its upper edge and shrinks into the box up there
            leaf = QuarryModels.Empty("Leaf", root, vault.Door + Vector3.up * Height, vault.Yaw);
            int slats = Mathf.CeilToInt(Height / Slat);
            for (int i = 0; i < slats; i++)
                HazardParts.Box(leaf, "Slat", new Vector3(0f, -(i + 0.5f) * Height / slats, i % 2 * 0.02f), new Vector3(vault.Width - 0.04f, Height / slats, 0.08f), i % 2 == 0 ? HazardParts.Steel : OldTownModels.Iron);
            HazardParts.Box(root, "Shutter Box", new Vector3(0f, Height + 0.13f, -0.14f), new Vector3(vault.Width + 0.2f, 0.3f, 0.32f), OldTownModels.TramRed);
        }

        public void Stock(EventLoot loot, string kind)
        {
            // once a raid
            if (stocked)
                return;
            stocked = true;
            loot.Make(kind, vault.Loot, Quaternion.Euler(0f, vault.Yaw + 180f, 0f), null);
        }

        // Is somebody inside, or, as long as it is up, under the shutter? From inside it always opens.
        public static bool Holds(OldTownLayout.Vault vault, bool up, Vector3 at, float feet)
        {
            if (!World.Storeys.Same(feet, vault.Door.y))
                return false;
            Vector3 d = at - vault.Door;
            return vault.Area.Contains(new Vector2(at.x, at.z)) || up && d.x * d.x + d.z * d.z < Threshold * Threshold;
        }

        public void Tick(float dt, bool power, Health player)
        {
            bool now = power || player != null && !player.IsDead && Holds(vault, up, player.transform.position, QuarryModels.Feet(player));
            if (now != up)
            {
                up = now;
                OldTownSounds.Play("shutter_roll", vault.Door + Vector3.up * 1.5f);
            }
            float target = up ? 1f : 0f;
            if (open == target)
                return;
            open = Mathf.MoveTowards(open, target, dt / RollSeconds);
            leaf.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.06f, Mathf.SmoothStep(0f, 1f, open)), 1f);
            bool shut = open < 0.6f;
            if (block.enabled != shut)
                block.enabled = obstacle.enabled = shut;
        }
    }
}
