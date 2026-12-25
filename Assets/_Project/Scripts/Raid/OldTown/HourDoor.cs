using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Which door the clock opens, and for how long. Plain rules.
    public static class HourDoorRules
    {
        public static int Doors => OldTownPlan.HourDoors.Length;

        // the door of the n-th stroke (from 1 on), one after the other and round again
        public static int DoorOf(int stroke) => (stroke - 1) % Doors;

        // since: seconds since the last stroke
        public static float Left(int door, int strikes, float since) =>
            strikes > 0 && DoorOf(strikes) == door && since < OldTownPlan.HourDoorSeconds ? OldTownPlan.HourDoorSeconds - since : 0f;

        // until this door opens the next time, 0 = is open
        public static float OpensIn(int door, int strikes, float since, float nextIn)
        {
            if (Left(door, strikes, since) > 0f)
                return 0f;
            for (int i = 0; ; i++)
                if (DoorOf(strikes + 1 + i) == door)
                    return nextIn + i * OldTownPlan.BellEvery;
        }

        // It never shuts on somebody in the doorway, and for whoever is inside it is always open.
        public static bool Open(bool time, bool wasOpen, bool inside, bool inDoorway) => time || inside || wasOpen && inDoorway;

        // a leaf that stands out of the ground no higher than this is a step
        public const float Step = 0.28f;

        // How much of a leaf of this height stands out of the ground. down: 0 shut, 1 sunk.
        public static float Standing(float height, float down) => height - (height - 0.05f) * Mathf.SmoothStep(0f, 1f, down);

        // Solid as long as it stands in the way, no matter which way it moves.
        public static bool Solid(float height, float down) => Standing(height, down) > Step;
    }

    // A door that only the town clock opens, with very good loot behind it. It sinks into the ground. The room around it is
    // built with the map (OldTownLayout.HourVaults).
    public sealed class HourDoor
    {
        const float Height = 3.2f, SinkSeconds = 1.8f, DoorwayDeep = 1.1f, OnLeaf = 0.55f;
        const float HintWithin = 3.2f, HintEvery = 9f;

        readonly int index;
        readonly OldTownLayout.Vault vault;
        readonly Transform root, leaf;
        readonly Vector3 leafRest;
        readonly BoxCollider body;
        readonly NavMeshObstacle obstacle;
        readonly Renderer[] dial;
        readonly GameObject stock;
        // 0 shut, 1 down
        float down;
        float nextHint;

        public bool IsOpen { get; private set; }
        // the clock holds it open
        public bool InTime { get; private set; }
        public Vector3 Place => vault.Door;

        public HourDoor(Transform parent, int index, EventLoot loot)
        {
            this.index = index;
            vault = OldTownLayout.HourVaults[index];
            root = QuarryModels.Empty("Hour Door " + vault.Id, parent, vault.Door, vault.Yaw);
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, Height * 0.5f, 0f);
            box.size = new Vector3(vault.Width, Height, 0.4f);
            body = box;
            obstacle = QuarryModels.Block(root, box.center, box.size);

            Transform model = OldTownModels.Make(OldTownContent.HourDoor, root, vault.Door, vault.Yaw);
            leaf = model != null ? HazardParts.Find(model, "Anim_Leaf") : null;
            if (model == null)
            {
                leaf = QuarryModels.Empty("Anim_Leaf", root, vault.Door, vault.Yaw);
                HazardParts.Box(leaf, "Plate", new Vector3(0f, Height * 0.5f, 0f), new Vector3(vault.Width - 0.04f, Height, 0.24f), OldTownPathParts.Cobble * 0.55f);
                foreach (float y in new[] { 0.5f, 2.7f })
                    HazardParts.Box(leaf, "Band", new Vector3(0f, y, -0.14f), new Vector3(vault.Width - 0.2f, 0.16f, 0.06f), OldTownPathParts.Brass);
                HazardParts.Box(leaf, "Light_Dial", new Vector3(0f, 1.65f, -0.15f), new Vector3(0.9f, 0.9f, 0.05f), OldTownPathParts.Dial, true);
            }
            leafRest = leaf != null ? leaf.localPosition : Vector3.zero;
            Transform light = HazardParts.Find(root, "Light_Dial");
            dial = light != null ? light.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            QuarryModels.Switch(dial, false);
            // the stone frame stays when the leaf is down
            foreach (float side in new[] { -1f, 1f })
                OldTownPathParts.Rail(root, "Frame", vault.Inside(side * (vault.Width * 0.5f - 0.16f), 0f) + Vector3.up * Height * 0.5f, new Vector3(0.32f, Height, 0.5f), vault.Yaw, true);

            // not there until the door is open: nobody reaches through it
            stock = QuarryModels.Empty("Hour Loot", root, vault.Door, vault.Yaw).gameObject;
            float deep = vault.Depth - 0.55f;
            loot.Make(EventLoot.Weapons, vault.Inside(-0.75f, deep), Quaternion.Euler(0f, vault.Yaw, 0f), stock.transform);
            loot.Make(EventLoot.Crate, vault.Inside(0.75f, deep), Quaternion.Euler(0f, vault.Yaw, 0f), stock.transform);
            stock.SetActive(false);
        }

        public void Tick(float dt, TownClock clock, Health player)
        {
            InTime = HourDoorRules.Left(index, clock.Strikes, clock.Since) > 0f;
            Look(out bool inside, out bool doorway, out bool onLeaf);
            bool open = HourDoorRules.Open(InTime, IsOpen, inside, doorway);
            if (open != IsOpen)
            {
                IsOpen = open;
                OldTownPathSounds.Play(OldTownPathSounds.Door, vault.Door + Vector3.up);
                QuarryModels.Switch(dial, open);
            }
            Hint(clock, player);

            // it never comes up below somebody: then it goes down again
            float target = IsOpen || onLeaf && !HourDoorRules.Solid(Height, down) ? 1f : 0f;
            if (down == target)
                return;
            down = Mathf.MoveTowards(down, target, dt / SinkSeconds);
            float standing = HourDoorRules.Standing(Height, down);
            if (leaf != null)
                leaf.position = leaf.parent.TransformPoint(leafRest) + Vector3.down * (Height - standing);
            // the box sinks with the leaf: bullets fly over it, nobody walks through it
            body.center = new Vector3(0f, standing * 0.5f, 0f);
            body.size = new Vector3(vault.Width, standing, body.size.z);
            bool solid = HourDoorRules.Solid(Height, down);
            if (body.enabled != solid)
                body.enabled = obstacle.enabled = solid;
            // the loot shows as soon as one can look in
            bool shut = down < (IsOpen ? 0.35f : 0.65f);
            if (stock.activeSelf == shut)
                stock.SetActive(!shut);
        }

        // Anybody counts, also an enemy who ran in after the player.
        void Look(out bool inside, out bool doorway, out bool onLeaf)
        {
            inside = doorway = onLeaf = false;
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health someone = bodies[i];
                if (someone == null || someone.IsDead || !World.Storeys.Same(QuarryModels.Feet(someone), vault.Door.y))
                    continue;
                Vector3 local = Quaternion.Euler(0f, -vault.Yaw, 0f) * (someone.transform.position - vault.Door);
                if (Mathf.Abs(local.x) > vault.Width * 0.5f + 0.1f)
                    continue;
                doorway |= Mathf.Abs(local.z) <= DoorwayDeep;
                onLeaf |= Mathf.Abs(local.z) <= OnLeaf;
                inside |= local.z > 0.3f && local.z < vault.Depth + 0.1f;
            }
        }

        void Hint(TownClock clock, Health player)
        {
            if (IsOpen || player.IsDead || Time.time < nextHint || !World.Storeys.Same(QuarryModels.Feet(player), vault.Door.y))
                return;
            Vector3 d = player.transform.position - vault.Door;
            if (d.x * d.x + d.z * d.z > HintWithin * HintWithin)
                return;
            nextHint = Time.time + HintEvery;
            float wait = HourDoorRules.OpensIn(index, clock.Strikes, clock.Since, clock.NextIn);
            BarkBubbles.Show(root, 2.2f, "THE CLOCK OPENS IT IN " + ExitRules.Clock(wait), OldTownPathParts.Dial, false);
        }
    }
}
