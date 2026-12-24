using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // One thing on the map that can be used once in a raid (LifeThing): stand at it until the ring is full (HoldSpot). It
    // is solid, and the NavMesh leads around it.
    public sealed class UsefulThing : MonoBehaviour
    {
        // of the player's full health
        public const float Drink = 0.2f, WarmUpTo = 0.6f;
        public const float WarmPerSecond = 1.5f, FireSeconds = 45f, WarmWithin = 3f;
        public const float SongSeconds = 9.6f, LureRadius = 24f, LureEvery = 4f;
        public const int Songs = 2;
        const float PumpSeconds = 2.6f, Ring = 1.7f, TickWithin = 45f;

        LifeThing kind;
        HoldSpot spot;
        Transform moving;
        Quaternion rest;
        GameObject glow;
        Light flame;
        System.Func<Vector3, bool> call;
        float started, nextSong, nextLure, nextWarm;
        bool used, running;

        public LifeThing Kind => kind;
        public bool Used => used;

        public static string ModelOf(LifeThing kind)
        {
            switch (kind)
            {
                case LifeThing.Radio: return LifeContent.Radio;
                case LifeThing.Pump: return LifeContent.Pump;
                case LifeThing.Music: return LifeContent.Music;
                default: return LifeContent.Fire;
            }
        }

        public static string HintOf(LifeThing kind)
        {
            switch (kind)
            {
                case LifeThing.Radio: return "CALL A SUPPLY DROP";
                case LifeThing.Pump: return "DRINK";
                case LifeThing.Music: return "PLAY A RECORD, LURE THEM";
                default: return "LIGHT THE FIRE";
            }
        }

        static float HoldOf(LifeThing kind) => kind == LifeThing.Radio ? 4f : kind == LifeThing.Pump ? 2f : 1.5f;

        // Half the width of the solid middle.
        static float SolidOf(LifeThing kind) => kind == LifeThing.Fire ? 0.62f : 0.5f;

        // Null without the model. call: sends the plane to a place near this one, false when there is none.
        public static UsefulThing Create(LifeContent content, LifeThing kind, Vector3 at, float yaw, Transform parent, System.Func<Vector3, bool> call)
        {
            GameObject prefab = content.Get(ModelOf(kind));
            if (prefab == null)
                return null;
            var go = new GameObject("Useful " + kind);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Transform model = Instantiate(prefab, go.transform).transform;
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                r.renderingLayerMask |= NightFill.FillLayer;

            var made = go.AddComponent<UsefulThing>();
            made.kind = kind;
            made.call = call;
            made.spot = new HoldSpot(go.transform, at, Ring, HoldOf(kind), HintOf(kind));
            made.moving = HazardParts.Find(model, kind == LifeThing.Radio ? "Anim_Dish" : kind == LifeThing.Pump ? "Anim_Handle" : "Anim_Disc");
            if (made.moving != null)
                made.rest = made.moving.localRotation;
            Transform lamp = HazardParts.Find(model, "Glow_On");
            if (lamp != null)
            {
                made.glow = lamp.gameObject;
                made.glow.SetActive(false);
            }
            made.Stand();
            return made;
        }

        void Stand()
        {
            float half = SolidOf(kind), height = kind == LifeThing.Fire ? 0.4f : 1.1f;
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, height * 0.5f, 0f);
            box.size = new Vector3(half * 2f, height, half * 2f);
            var obstacle = gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = box.center;
            obstacle.size = box.size;
            obstacle.carving = true;
        }

        public void Tick(float dt, Health player)
        {
            if (!running && (player.transform.position - transform.position).sqrMagnitude > TickWithin * TickWithin)
                return;
            // full of health nobody is thirsty, and the drink would be wasted
            bool usable = !used && (kind != LifeThing.Pump || player.Fraction < 0.99f);
            if (spot.Tick(dt, player, usable))
                Use(player);
            if (running)
                Run(player);
        }

        void Use(Health player)
        {
            if (kind == LifeThing.Radio && !call(transform.position))
            {
                // nothing is spent: another try later
                BarkBubbles.Show(transform, 2f, "NO ANSWER", QuarryModels.Amber, false);
                return;
            }
            used = running = true;
            started = nextSong = nextLure = nextWarm = Time.time;
            if (glow != null)
                glow.SetActive(true);
            switch (kind)
            {
                case LifeThing.Pump:
                    player.Heal(player.Max * Drink);
                    Audio.Sfx.Play("splash_body", transform.position, 0.5f, 1.3f);
                    break;
                case LifeThing.Fire:
                    Audio.Sfx.Play("field_fire", transform.position, 0.5f);
                    if (Profile.GraphicsApplier.Knobs.EffectLights != Profile.EffectLights.None)
                        flame = ForestModels.Lamp(transform, "Fire Light", transform.position + Vector3.up * 1.1f, new Color(1f, 0.6f, 0.28f), 9f, 2.4f);
                    break;
            }
        }

        void Run(Health player)
        {
            float t = Time.time - started;
            switch (kind)
            {
                case LifeThing.Radio:
                    if (moving != null)
                        moving.localRotation = rest * Quaternion.Euler(0f, Mathf.Sin(t * 0.7f) * 50f, 0f);
                    // the lamp stays on: it has been used
                    if (t > SupplyPlane.Lead + SupplyPlane.FallSeconds)
                        running = false;
                    break;
                case LifeThing.Pump:
                    if (moving != null)
                        moving.localRotation = rest * Quaternion.Euler(t < PumpSeconds ? Mathf.Sin(t * 7f) * 22f : 0f, 0f, 0f);
                    running = t < PumpSeconds;
                    break;
                case LifeThing.Music:
                    if (moving != null)
                        moving.Rotate(0f, 270f * Time.deltaTime, 0f, Space.Self);
                    running = t < SongSeconds * Songs;
                    if (!running)
                        break;
                    if (Time.time >= nextSong)
                    {
                        nextSong += SongSeconds;
                        Audio.Sfx.Play("jukebox_song", transform.position + Vector3.up);
                    }
                    if (Time.time >= nextLure)
                    {
                        nextLure += LureEvery;
                        NoiseBus.Emit(transform.position, LureRadius);
                    }
                    break;
                default:
                    running = t < FireSeconds;
                    if (flame != null)
                        flame.intensity = running ? 2.2f + 0.5f * LifeMath.Flicker(Time.time, 5) : 0f;
                    if (!running)
                    {
                        if (glow != null)
                            glow.SetActive(false);
                        if (flame != null)
                            Destroy(flame.gameObject);
                        break;
                    }
                    if (Time.time < nextWarm)
                        break;
                    nextWarm = Time.time + 1f;
                    Warm(player);
                    break;
            }
        }

        void Warm(Health player)
        {
            float missing = player.Max * WarmUpTo - player.Current;
            if (missing > 0f && (player.transform.position - transform.position).sqrMagnitude < WarmWithin * WarmWithin)
                player.Heal(Mathf.Min(missing, WarmPerSecond));
        }
    }
}
