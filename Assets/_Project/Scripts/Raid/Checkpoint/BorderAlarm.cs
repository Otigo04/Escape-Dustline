using System;
using System.Collections.Generic;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The alarm of the border: siren, red light, the gate falls (BorderGate) and the guns on the wall wake up (WallTurret).
    // It calls nobody: no enemy is made, and nobody hears of the player by it. Made and driven by BorderPaths.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class BorderAlarm : MonoBehaviour
    {
        const float SirenEvery = 6.5f, BeaconTurn = 260f, LightRange = 15f;

        static BorderAlarm current;
        public static BorderAlarm Current => current;

        readonly AlarmClock clock = new AlarmClock();
        readonly List<Transform> beacons = new List<Transform>();
        readonly List<GameObject> lit = new List<GameObject>();
        Light glow;
        Mesh fan;
        float nextSiren;

        public bool Ringing => clock.Ringing;
        // lights, alarm and guns are switched off
        public bool Silenced => clock.Silent;
        public float SilentLeft => clock.SilentLeft;
        // seconds it still rings
        public float Left => clock.Ringing ? clock.Left : 0f;
        // has it rung in this raid?
        public bool HasRung { get; private set; }
        // where the player was found out
        public Vector3 RaisedAt { get; private set; }
        public bool CanRaise => clock.CanRaise;
        // true: it begins to ring, false: it is over
        public event Action<bool> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        public static BorderAlarm Create(Transform parent, RoofThings things)
        {
            var go = new GameObject("Border Alarm");
            go.transform.SetParent(parent, false);
            var made = go.AddComponent<BorderAlarm>();
            made.Build(things);
            return made;
        }

        void Awake() => current = this;

        void OnDestroy()
        {
            if (fan != null)
                Destroy(fan);
            if (current == this)
                current = null;
        }

        void Build(RoofThings things)
        {
            fan = Enemies.AbilityFx.Sector(34f);
            // on both edges of the wall, on the pylons of the gate and on the parapet beside every gun
            Beacon(new Vector3(-29.85f, 9.86f, 6.45f), things);
            Beacon(new Vector3(-29.85f, 9.86f, -6.45f), things);
            Beacon(new Vector3(-16.25f, 9.26f, 7f), things);
            foreach (Vector3 gun in CheckpointPlan.WallTurrets)
                Beacon(new Vector3(gun.x < -23f ? -29.75f : -16.25f, 9.26f, gun.z + 1.8f), things);
            // one real lamp for all of them, it goes where the player is
            glow = ForestModels.Lamp(transform, "Alarm Light", Vector3.zero, BorderLight.Caught, LightRange, 0f);
            glow.enabled = false;
        }

        void Beacon(Vector3 at, RoofThings things)
        {
            Transform root = QuarryModels.Empty("Alarm Beacon", transform, at);
            HazardParts.Box(root, "Foot", new Vector3(0f, -0.2f, 0f), new Vector3(0.3f, 0.12f, 0.3f), CheckpointModels.Steel);
            HazardParts.Box(root, "Glass", Vector3.zero, new Vector3(0.24f, 0.3f, 0.24f), HazardParts.Red);
            Transform turning = QuarryModels.Empty("Turning", root, at);
            HazardParts.Box(turning, "Bulb", Vector3.zero, new Vector3(0.3f, 0.34f, 0.3f), BorderLight.Caught, true);
            for (int i = 0; i < 2; i++)
            {
                Transform ray = BorderLight.Shape("Ray", turning, fan, BorderLight.Glow(new Color(1f, 0.16f, 0.08f, 0.3f))).transform;
                ray.localRotation = Quaternion.Euler(0f, i * 180f, 0f);
                ray.localScale = new Vector3(6f, 1f, 6f);
            }
            things.Add(root);
            turning.gameObject.SetActive(false);
            beacons.Add(turning);
            lit.Add(turning.gameObject);
        }

        // ---------- for everybody ----------

        // Somebody was found out here. Nothing happens while it rings, right after it, or while it is silenced.
        public void Raise(Vector3 at)
        {
            if (!clock.Raise())
                return;
            RaisedAt = at;
            HasRung = true;
            nextSiren = 0f;
            RaidEscalation.Announce("BORDER ALARM. THE GATE IS FALLING, THE WALL GUNS ARE AWAKE");
            CombatFx.Shake(0.35f);
            Ring(true);
        }

        // Searchlights, alarm and guns are off for this long.
        public void Silence(float seconds)
        {
            bool rang = clock.Ringing;
            clock.Silence(seconds);
            if (rang && !clock.Ringing)
                Ring(false);
        }

        // ---------- driven by BorderPaths ----------

        public void Tick(float dt, Vector3 player)
        {
            bool rang = clock.Ringing;
            clock.Tick(dt);
            if (rang && !clock.Ringing)
                Ring(false);
            if (!clock.Ringing)
                return;
            if (Time.time >= nextSiren)
            {
                nextSiren = Time.time + SirenEvery;
                BorderSounds.PlayFlat(BorderSounds.Siren, 0.75f * Mathf.Clamp01(1.3f - Mathf.Abs(player.x + 23f) / 110f));
            }
            foreach (Transform beacon in beacons)
                beacon.Rotate(0f, BeaconTurn * dt, 0f, Space.World);
            glow.transform.position = new Vector3(player.x, player.y + 5f, player.z);
            float beat = Mathf.Max(0f, Mathf.Sin(Time.time * 5.2f));
            glow.intensity = 14f * beat * Mathf.Clamp01(1.4f - Mathf.Abs(player.x + 23f) / 60f);
        }

        void Ring(bool on)
        {
            foreach (GameObject lamp in lit)
                lamp.SetActive(on);
            glow.enabled = on;
            if (!on)
                BorderSounds.PlayFlat(BorderSounds.AllClear, 0.5f);
            Changed?.Invoke(on);
        }

        // The raid is over.
        public void Stop()
        {
            foreach (GameObject lamp in lit)
                lamp.SetActive(false);
            glow.enabled = false;
        }
    }
}
