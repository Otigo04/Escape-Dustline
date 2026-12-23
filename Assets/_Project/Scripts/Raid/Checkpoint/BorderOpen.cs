using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;
using Mark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The border is open for sixty seconds: a tired voice says so, every lamp turns green, the gate goes up, the barriers
    // too, searchlights and guns sleep, and the strong room with the retained valuables stands open (CheckpointLayout.
    // VaultSpot). A green carpet on the road shows the way and how long it lasts. The vault never closes on anybody.
    public sealed class BorderOpen
    {
        public const float Seconds = 60f, LastCall = 10f;
        const float LampsWithin = 48f, ArmDegrees = 78f, ArmSeconds = 1.5f, CarpetFrom = -46f, CarpetTo = -8f, CarpetWidth = 5f, ChimeEvery = 5f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");

        // What was taken from people here. Ids of the item catalog.
        static readonly string[] Retained = { "gold_ring", "pearl_necklace", "old_watch", "silver_cutlery" };

        sealed class Arm
        {
            public Transform Part;
            public Quaternion Shut, Up;
        }

        readonly Transform parent;
        readonly Shutter door;
        readonly Mark carpet;
        readonly List<Renderer> lamps = new List<Renderer>();
        readonly List<Arm> arms = new List<Arm>();
        MaterialPropertyBlock green;
        float t, open, nextChime;
        bool stocked, collected;

        public bool Running { get; private set; }
        public float Left => Running ? Mathf.Max(0f, Seconds - t) : 0f;
        public static Vector3 Place => CheckpointLayout.VaultSpot.Door;
        public static Vector3 Beside => CheckpointLayout.VaultSpot.Inside(0f, -4f);

        public BorderOpen(Transform parent)
        {
            this.parent = parent;
            door = new Shutter(parent, CheckpointLayout.VaultSpot);
            carpet = Mark.Lane(CheckpointModels.Green);
        }

        public static IEnumerable<string> Things() => Retained;

        // The lamps and barriers around the gate, looked up once.
        void Collect()
        {
            if (collected)
                return;
            collected = true;
            var gate = new Vector3(CheckpointPlan.WallWest, 0f, 0f);
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                // not the mines, the X-ray screen and the searchlights: those mean something else
                if (!r.name.StartsWith("Light_", System.StringComparison.Ordinal) || r.name.StartsWith("Light_Blink", System.StringComparison.Ordinal) ||
                    r.name.StartsWith("Light_Scan", System.StringComparison.Ordinal) || r.name.StartsWith("Light_Lamp", System.StringComparison.Ordinal))
                    continue;
                Vector3 d = r.bounds.center - gate;
                if (d.x * d.x + d.z * d.z < LampsWithin * LampsWithin)
                    lamps.Add(r);
            }
            var found = new List<Transform>();
            ForestModels.InScene("Anim_Arm", gate, LampsWithin, found);
            foreach (Transform arm in found)
            {
                Renderer look = arm.GetComponentInChildren<Renderer>();
                if (look == null)
                    continue;
                // whichever way round it was built: up is where its middle rises
                Quaternion shut = arm.localRotation;
                arm.localRotation = shut * Quaternion.Euler(0f, 0f, ArmDegrees);
                float one = look.bounds.center.y;
                arm.localRotation = shut * Quaternion.Euler(0f, 0f, -ArmDegrees);
                float other = look.bounds.center.y;
                arm.localRotation = shut;
                arms.Add(new Arm { Part = arm, Shut = shut, Up = shut * Quaternion.Euler(0f, 0f, one > other ? ArmDegrees : -ArmDegrees) });
            }
        }

        public bool Begin(EventLoot loot)
        {
            Collect();
            t = nextChime = 0f;
            Running = true;
            if (BorderAlarm.Current != null)
                BorderAlarm.Current.Silence(Seconds);
            if (BorderGate.Current != null)
                BorderGate.Current.ForceOpen(Seconds);
            green ??= new MaterialPropertyBlock();
            green.SetColor(BaseColor, CheckpointModels.Green);
            green.SetColor(Emission, CheckpointModels.Green * 2f);
            foreach (Renderer lamp in lamps)
                if (lamp != null)
                    lamp.SetPropertyBlock(green);
            CheckpointSounds.PlayFlat(CheckpointSounds.BorderVoice, 0.8f, 0.8f);
            CheckpointSounds.Play(CheckpointSounds.VaultOpen, Place);
            // once a raid; a second time (cheats) only opens it again
            if (!stocked)
            {
                stocked = true;
                door.Stock(loot, EventLoot.Weapons);
                Vector3 beside = CheckpointLayout.VaultSpot.Beside;
                loot.Make(EventLoot.Crate, beside, Quaternion.Euler(0f, CheckpointLayout.VaultSpot.Yaw + 90f, 0f), null);
                LuggageLook.Spill(CheckpointLayout.VaultSpot.Inside(0.5f, 1.3f), Retained);
            }
            return true;
        }

        // Every frame, also afterwards: the vault stays open as long as the player is in there.
        public void Tick(float dt, Health player)
        {
            door.Tick(dt, Running, player);
            float target = Running && t < Seconds - ArmSeconds ? 1f : 0f;
            if (open != target)
            {
                open = Mathf.MoveTowards(open, target, dt / ArmSeconds);
                foreach (Arm arm in arms)
                    if (arm.Part != null)
                        arm.Part.localRotation = Quaternion.Slerp(arm.Shut, arm.Up, Mathf.SmoothStep(0f, 1f, open));
            }
            if (!Running)
                return;
            t += dt;
            // runs out like sand, and blinks in the last seconds
            if (Left > LastCall || Mathf.Repeat(t, 0.6f) < 0.4f)
                carpet.ShowLane(new Vector3(CarpetFrom, 0f, 0f), Vector3.right, CarpetWidth, CarpetTo - CarpetFrom, Left / Seconds);
            else
                carpet.Hide();
            if (t >= nextChime)
            {
                nextChime = t + (Left > LastCall ? ChimeEvery : 1f);
                CheckpointSounds.Play(CheckpointSounds.BorderChime, new Vector3(CheckpointPlan.WallWest, 4f, 0f), 0.7f, Left > LastCall ? 1f : 1.3f);
            }
            if (t >= Seconds)
                End();
        }

        void End()
        {
            Running = false;
            carpet.Hide();
            foreach (Renderer lamp in lamps)
                if (lamp != null)
                    lamp.SetPropertyBlock(null);
        }

        public void Stop() => carpet.Hide();

        public void Destroy() => carpet.Destroy();
    }
}
