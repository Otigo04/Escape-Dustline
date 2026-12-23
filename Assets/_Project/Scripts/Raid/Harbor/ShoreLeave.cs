using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // Last orders, sailors: every neon sign of Anchor Street comes on and beats in time, the jukebox plays, and the enemies
    // there put their weapons away and dance for thirty seconds, each until a shot hits him or somebody next to him. The
    // safe behind the bar of the karaoke bar stands open. The music covers shots.
    public sealed class ShoreLeave
    {
        public const float Seconds = 45f, DanceFrom = 2f, DanceSeconds = 30f, Beat = 0.5f;
        // a shot wakes those this close as well
        public const float WakeWithin = 5f;
        const float SongEvery = 8f, HushWithin = 32f, LightsWithin = 5f;

        // the till of the bar. Ids of the item catalog.
        static readonly string[] Till = { "silver_coins", "gold_ring", "vinyl_record", "old_watch" };

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");
        static readonly Color[] colors = { HarborModels.Pink, HarborModels.Neon, HarborModels.Amber, new Color(0.71f, 0.55f, 1f) };

        readonly HarborSafe safe;
        readonly HarborSky sky = new HarborSky(new Color(0.78f, 0.6f, 0.95f), 0.45f);
        readonly List<Renderer> lamps = new List<Renderer>();
        readonly List<bool> were = new List<bool>();
        readonly List<SailorDance> dancers = new List<SailorDance>();
        readonly MaterialPropertyBlock[] blocks = new MaterialPropertyBlock[4];
        float t, nextSong;
        int beat;
        bool danced;

        public bool Running { get; private set; }
        public float Left => Running ? Mathf.Max(0f, Seconds - t) : 0f;
        public int Dancing => dancers.Count;
        static Vector3 Place => HarborEventPlan.Spot(HarborEvent.ShoreLeave);

        public ShoreLeave(Transform parent) => safe = new HarborSafe(parent);

        public static IEnumerable<string> Things() => Till;

        // a second time (cheats) they dance again, the safe is filled once a raid
        public bool Begin(EventLoot loot)
        {
            Running = true;
            danced = false;
            t = nextSong = 0f;
            beat = -1;
            Collect();
            for (int i = 0; i < blocks.Length; i++)
            {
                blocks[i] ??= new MaterialPropertyBlock();
                blocks[i].SetColor(BaseColor, colors[i]);
                blocks[i].SetColor(Emission, colors[i] * 2.2f);
            }
            HarborSounds.Play(HarborSounds.NeonOn, Place);
            NoiseBus.MuteAround(Place, HushWithin, Seconds);
            safe.Open(loot, Till);
            return true;
        }

        void Collect()
        {
            if (lamps.Count > 0)
                return;
            Rect street = HarborLayout.Grown(HarborPlan.AnchorStreet, LightsWithin);
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (!r.name.StartsWith("Light_Neon", System.StringComparison.Ordinal) || !street.Contains(HarborLayout.Flat(r.bounds.center)))
                    continue;
                lamps.Add(r);
                were.Add(r.enabled);
            }
        }

        public void Tick(float dt)
        {
            safe.Tick(dt);
            sky.Tick(dt, Running);
            if (!Running)
                return;
            t += dt;
            if (t >= nextSong && t < Seconds - 4f)
            {
                nextSong = t + SongEvery;
                HarborSounds.Play(HarborSounds.JukeboxSong, Place + Vector3.up);
            }
            int now = Mathf.FloorToInt(t / Beat);
            if (now != beat)
            {
                beat = now;
                Flash();
            }
            if (!danced && t >= DanceFrom)
            {
                danced = true;
                AskToDance();
            }
            for (int i = dancers.Count - 1; i >= 0; i--)
                if (dancers[i] == null || !dancers[i].On)
                    dancers.RemoveAt(i);
            if (t >= Seconds)
                End();
        }

        // The signs flicker on one after the other, then they beat.
        void Flash()
        {
            for (int i = 0; i < lamps.Count; i++)
            {
                if (lamps[i] == null)
                    continue;
                lamps[i].enabled = t > DanceFrom || (beat + i) % 3 != 0;
                lamps[i].SetPropertyBlock(blocks[(beat + i) % blocks.Length]);
            }
        }

        void AskToDance()
        {
            foreach (RangedEnemy enemy in RangedEnemy.Active)
            {
                if (enemy == null || enemy.Health == null || enemy.Health.IsDead || QuarryModels.IsBoss(enemy.Health) || !HarborPlan.AnchorStreet.Contains(HarborLayout.Flat(enemy.transform.position)))
                    continue;
                if (!enemy.TryGetComponent(out SailorDance dance))
                    dance = enemy.gameObject.AddComponent<SailorDance>();
                dance.Begin(DanceSeconds, Beat, this);
                dancers.Add(dance);
            }
        }

        // One of them was hit.
        public void Woken(Vector3 at)
        {
            for (int i = dancers.Count - 1; i >= 0; i--)
                if (i < dancers.Count && dancers[i] != null && (dancers[i].transform.position - at).sqrMagnitude < WakeWithin * WakeWithin)
                    dancers[i].End();
        }

        void End()
        {
            Running = false;
            Stop();
        }

        public void Stop()
        {
            for (int i = 0; i < lamps.Count; i++)
                if (lamps[i] != null)
                {
                    lamps[i].SetPropertyBlock(null);
                    lamps[i].enabled = were[i];
                }
            foreach (SailorDance dance in dancers)
                if (dance != null)
                    dance.End();
            dancers.Clear();
        }

        public void Destroy() => sky.Destroy();
    }

    // An enemy that dances: he neither walks nor shoots, his weapon is gone, he hops, turns and throws his arms up in time.
    // After the figure has been posed (EnemyAvatar).
    [DefaultExecutionOrder(300)]
    public sealed class SailorDance : MonoBehaviour
    {
        Health health;
        CharacterVisual visual;
        Transform armL, armR, handL, handR;
        ShoreLeave party;
        Vector3 rest;
        float until, beat, start, step;
        readonly List<GameObject> hidden = new List<GameObject>();

        public bool On { get; private set; }

        public void Begin(float seconds, float beatSeconds, ShoreLeave of)
        {
            if (On)
                return;
            health = GetComponent<Health>();
            visual = TryGetComponent(out EnemyAvatar avatar) ? avatar.Visual : null;
            party = of;
            beat = beatSeconds;
            until = Time.time + seconds;
            start = Time.time;
            // no two of them dance alike
            step = Mathf.Repeat(transform.position.x * 0.37f + transform.position.z * 0.61f, 1f);
            On = enabled = true;
            if (health != null)
                health.Damaged += OnHit;
            if (visual == null)
                return;
            rest = visual.transform.localPosition;
            armL = HazardParts.Find(visual.transform, "ArmL");
            armR = HazardParts.Find(visual.transform, "ArmR");
            handL = visual.HandL;
            handR = visual.HandHold;
            hidden.Clear();
            if (handR != null)
                foreach (Transform held in handR)
                    if (held.gameObject.activeSelf)
                    {
                        held.gameObject.SetActive(false);
                        hidden.Add(held.gameObject);
                    }
        }

        void OnHit(Health body, DamageInfo hit)
        {
            Vector3 at = transform.position;
            End();
            party?.Woken(at);
        }

        void LateUpdate()
        {
            if (!On)
                return;
            if (Time.time >= until || health == null || health.IsDead)
            {
                End();
                return;
            }
            KnockbackReceiver.Stun(gameObject, 0.25f);
            float b = (Time.time - start) / beat;
            // four beats to one side, four to the other, and a full turn at the end of each eight
            float side = Mathf.Repeat(b, 8f) < 4f ? 1f : -1f, turn = Mathf.Repeat(b + step * 8f, 16f);
            transform.Rotate(0f, (turn > 14f ? 360f / (2f * beat) : 40f * side) * Time.deltaTime, 0f);
            if (visual == null)
                return;
            float hop = Mathf.Abs(Mathf.Sin((b + step * 0.3f) * Mathf.PI));
            visual.transform.localPosition = rest + Vector3.up * (hop * 0.16f);
            visual.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(b * Mathf.PI) * 9f);
            float wave = Mathf.Sin(b * Mathf.PI) * 0.5f;
            Raise(armL, handL, -0.55f + wave);
            Raise(armR, handR, 0.55f + wave);
        }

        // Points the arm up, whatever pose it was in, so nothing adds up from frame to frame.
        void Raise(Transform arm, Transform hand, float lean)
        {
            if (arm == null || hand == null)
                return;
            Vector3 now = hand.position - arm.position, want = transform.up * 1.2f + transform.right * lean + transform.forward * 0.25f;
            if (now.sqrMagnitude > 0.0001f)
                arm.rotation = Quaternion.FromToRotation(now, want) * arm.rotation;
        }

        public void End()
        {
            if (!On)
                return;
            On = enabled = false;
            if (health != null)
                health.Damaged -= OnHit;
            if (visual != null)
            {
                visual.transform.localPosition = rest;
                visual.transform.localRotation = Quaternion.identity;
            }
            foreach (GameObject held in hidden)
                if (held != null)
                    held.SetActive(true);
            hidden.Clear();
        }

        void OnDestroy() => End();
    }

    // The safe behind the bar of The Drowned Note. Shut from the start of the raid until last orders are called; what is in
    // it lies there only from then on, so nobody can reach through the door.
    public sealed class HarborSafe
    {
        const float Width = 1.1f, Height = 1.3f, Depth = 0.8f, Sheet = 0.09f, OpenSeconds = 1.1f, OpenDegrees = 115f;

        readonly Transform root, door;
        readonly GameObject red, green;
        readonly float yaw;
        float swing;

        public bool IsOpen { get; private set; }

        public HarborSafe(Transform parent)
        {
            (Vector3 at, float turned) = HarborLayout.SafeSpot;
            yaw = turned;
            root = QuarryModels.Empty("Karaoke Safe", parent, at, yaw);
            Color body = HarborModels.Dark, front = HarborModels.Teal;
            HazardParts.Box(root, "Back", new Vector3(0f, Height * 0.5f, Depth * 0.5f - Sheet * 0.5f), new Vector3(Width, Height, Sheet), body);
            foreach (float side in new[] { -1f, 1f })
                HazardParts.Box(root, "Side", new Vector3(side * (Width - Sheet) * 0.5f, Height * 0.5f - 0.01f, -0.01f), new Vector3(Sheet, Height - 0.03f, Depth - 0.05f), body);
            HazardParts.Box(root, "Top", new Vector3(0f, Height - Sheet * 0.5f, 0f), new Vector3(Width - 0.01f, Sheet, Depth - 0.02f), body);
            HazardParts.Box(root, "Shelf", new Vector3(0f, Height * 0.5f, 0.02f), new Vector3(Width - Sheet * 2f, 0.04f, Depth - 0.2f), HarborModels.Steel);
            HazardParts.Box(root, "Gold", new Vector3(-0.15f, Height * 0.5f + 0.08f, 0.1f), new Vector3(0.4f, 0.12f, 0.24f), HarborModels.Banana);
            door = QuarryModels.Empty("Door", root, root.TransformPoint(new Vector3(-Width * 0.5f + 0.02f, 0f, -Depth * 0.5f)), yaw);
            HazardParts.Box(door, "Leaf", new Vector3(Width * 0.5f - 0.02f, Height * 0.5f, 0f), new Vector3(Width - 0.06f, Height - 0.1f, 0.1f), front);
            HazardParts.Box(door, "Wheel", new Vector3(Width * 0.55f, Height * 0.55f, -0.09f), new Vector3(0.3f, 0.06f, 0.07f), HarborModels.Banana);
            HazardParts.Box(door, "Wheel", new Vector3(Width * 0.55f, Height * 0.55f, -0.1f), new Vector3(0.06f, 0.3f, 0.07f), HarborModels.Banana);
            red = HazardParts.Box(root, "Lock Red", new Vector3(0.3f, Height + 0.05f, -Depth * 0.35f), new Vector3(0.14f, 0.1f, 0.1f), HarborModels.Red, true).gameObject;
            green = HazardParts.Box(root, "Lock Green", new Vector3(0.3f, Height + 0.05f, -Depth * 0.35f), new Vector3(0.14f, 0.1f, 0.1f), HarborModels.Green, true).gameObject;
            green.SetActive(false);
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * (Height * 0.5f);
            box.size = new Vector3(Width, Height, Depth);
            QuarryModels.Block(root, box.center, box.size);
            CheckpointModels.NoShadow(root);
        }

        // Once a raid.
        public void Open(EventLoot loot, string[] till)
        {
            if (IsOpen)
                return;
            IsOpen = true;
            red.SetActive(false);
            green.SetActive(true);
            HarborSounds.Play(HarborSounds.SafeOpen, root.position);
            // on the threshold: the block of the safe would keep a hand away from its back
            loot.Make(EventLoot.Weapons, root.TransformPoint(new Vector3(0f, 0f, -0.12f)), Quaternion.Euler(0f, yaw, 0f), null);
            Vector3 before = root.TransformPoint(new Vector3(0f, 0f, -Depth * 0.5f - 0.9f));
            LuggageLook.Spill(QuarryModels.Stand(before, 1f, out Vector3 at) ? at : before, till);
        }

        public void Tick(float dt)
        {
            if (!IsOpen || swing >= 1f)
                return;
            swing = Mathf.MoveTowards(swing, 1f, dt / OpenSeconds);
            door.localRotation = Quaternion.Euler(0f, OpenDegrees * Mathf.SmoothStep(0f, 1f, swing), 0f);
        }
    }
}
